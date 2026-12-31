using AmlScreening.Application.Common;
using AmlScreening.Application.Interface;
using AmlScreening.Application.Services;
using AmlScreening.Infrastructure.Configuration;
using DocumentFormat.OpenXml.Spreadsheet;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.ComponentModel.Design.Serialization;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;

namespace AmlScreening.Infrastructure.Services
{
    public sealed class AmlElasticSearchService : IAmlElasticSearchService
    {
        private readonly IHttpClientFactory _clientFactory;
        private readonly ICurrentUserContext _context;
        private readonly AmlElasticSearchOptions _options;
        private readonly ILogger<AmlElasticSearchService> _logger;

        public AmlElasticSearchService(IHttpClientFactory clientFactory, ICurrentUserContext context, IOptions<AmlElasticSearchOptions> options, ILogger<AmlElasticSearchService> logger)
        {
            _clientFactory = clientFactory;
            _context = context;
            _options = options.Value;
            _logger = logger;
        }
        public  Task<AmlElasticSearchResult?> SearchIdsAsync(string search, string? recordType, bool? isActive, CancellationToken cancellationToken = default)
        {
            return  ValidateCoreAsync(search, recordType, isActive, Screening: false, cancellationToken: cancellationToken);
        }

        public  Task<AmlElasticSearchResult?> SearchScreeningNameAsync(string name, CancellationToken cancellationToken = default)
        {
            return  ValidateCoreAsync(name,
                recordtype: null,
                isActive: true,
                Screening: true,
                cancellationToken:cancellationToken);
        }

        private async Task<AmlElasticSearchResult?> ValidateCoreAsync(string search, string? recordtype, bool? isActive, bool Screening, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            //permission validation
            var permission = Screening ? AppPermissions.Screening.View : AppPermissions.Aml.View;
            if (!_context.IsAuthenticated || _context.UserId <= 0 || _context.PartnerId <= 0 || !_context.HasPermission(permission))
            {
                throw new UnauthorizedAccessException();
            }
            //elasticsearch configuration
            if (!_options.Enabled || string.IsNullOrWhiteSpace(_options.ApiKey) || !File.Exists(_options.CertificatePath))
            {
                return null;
            }
            //search validation
            if (search.Length < 3)
            {
                return null;
            }
            if (search.Length > 250)
            {
                throw new ArgumentException("Search text must not exceed 250 characters.", nameof(search));
            }
            var normalizedName = AmlNameNormalizer.Normalize(search);
            if (string.IsNullOrWhiteSpace(normalizedName))
            {
                return new AmlElasticSearchResult();
            }
            try
            {
                var filters = BuildFilters(recordtype, isActive);
                // search conditions
                var searchCondition = BuildSearchConditions(search, normalizedName, Screening);
                //maximum elasticsearch condition
                var maximumCandidates = Math.Clamp(_options.MaximumCandidates, 25, 1000);
                // elasticsearch requestbody
                var body = new
                {
                    size = maximumCandidates + 1,
                    track_total_hits = false,
                    _source = new[] { "id" },
                    query = new
                    {
                        @bool = new
                        {
                            filter = filters,
                            minimum_should_match = 1,
                            should = searchCondition

                        }
                    },
                    sort = new object[]
                    {
                        new{_score="desc"},
                        new{id="asc"}
                    }
                };
                // 4.8 HTTP Client
                using var client = _clientFactory.CreateClient("AmlElasticReader");
                using var request = new HttpRequestMessage(HttpMethod.Post, $"{_options.IndexName}/_search");
                request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("ApiKey", _options.ApiKey);
                request.Content = JsonContent.Create(body);
                // 4.9 Send Elasticsearch request
                using var response = await client.SendAsync(request, cancellationToken);
                // 4.10 HTTP response validation
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("AML Elasticsearch returned HTTP {Status}. " + "SQL fallback will be used.", (int)response.StatusCode);
                    return null;
                }
                //read response
                await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
                var root = document.RootElement;

                // 4.12 Check Elasticsearch timeout

                if (root.GetProperty("timed_out").GetBoolean())
                {
                    _logger.LogWarning("AML Elasticsearch search timed out.");

                    return null;
                }
                // cehck failed shards
                var failedshards = root.GetProperty("_shards").GetProperty("failed").GetInt32();
                if (failedshards > 0)
                {
                    _logger.LogWarning("AML Elasticsearch returned {FailedShards} " + "failed shards.", failedshards);
                    return null;
                }
                // Extract Elasticsearch hits
                var hits = root.GetProperty("hits").GetProperty("hits");

                var ids = new List<int>();

                foreach (var hit in hits.EnumerateArray())
                {
                    cancellationToken
                        .ThrowIfCancellationRequested();

                    var id = hit
                        .GetProperty("_source")
                        .GetProperty("id")
                        .GetInt32();

                    if (id > 0)
                    {
                        ids.Add(id);
                    }
                }
                // 4.15 Remove duplicate IDs
                var distinctIds = ids
                    .Distinct()
                    .Take(maximumCandidates)
                    .ToArray();

                // 4.16 Final result

                return new AmlElasticSearchResult
                {
                    RecordIds = distinctIds,

                    IsTruncated =
                        hits.GetArrayLength() > maximumCandidates
                };
            }

            // 4.17 Browser request cancellation
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }

            // 4.18 Elasticsearch failure and SQL fallback

            catch (Exception ex) when (
                ex is HttpRequestException
                or OperationCanceledException
                or JsonException
                or InvalidOperationException
                or IOException
                or KeyNotFoundException
                or CryptographicException
                or FormatException)
            {
                _logger.LogWarning(
                    "AML Elasticsearch unavailable. " +
                    "SQL fallback will be used. " +
                    "Error type {ErrorType}.",
                    ex.GetType().Name);

                return null;
            }
        }
        // 5. GLOBAL AND PRIVATE PARTNER FILTERS

        private List<object> BuildFilters(string? recordType, bool? isActive)
        {
            var filters = new List<object>
            {
                new
                {
                    @bool = new
                    {
                        should = new object[]
                        {
                            // Vendor master records

                            new
                            {
                                term = new
                                {
                                    isGlobal = true
                                }
                            },

                            // Current partner private records

                            new
                            {
                                @bool = new
                                {
                                    filter = new object[]
                                    {
                                        new
                                        {
                                            term = new
                                            {
                                                isGlobal = false
                                            }
                                        },

                                        new
                                        {
                                            term = new
                                            {
                                                partnerId =
                                                    _context.PartnerId
                                            }
                                        }
                                    }
                                }
                            }
                        },

                        minimum_should_match = 1
                    }
                }
            };

            // Record type filter

            if (!string.IsNullOrWhiteSpace(recordType))
            {
                filters.Add(new
                {
                    term = new
                    {
                        recordType = recordType.Trim()
                    }
                });
            }

            // Active status filter

            if (isActive.HasValue)
            {
                filters.Add(new
                {
                    term = new
                    {
                        isActive = isActive.Value
                    }
                });
            }

            return filters;
        }
        // 6. NAME SEARCH CONDITIONS

        private static List<object> BuildSearchConditions(
            string search,
            string normalizedName,
            bool screening)
        {
            var conditions = new List<object>();

            // 6.1 Exact full name

            conditions.Add(new
            {
                term = new Dictionary<string, object>
                {
                    ["fullName.exact"] = new
                    {
                        value = search.ToLowerInvariant(),
                        boost = 20
                    }
                }
            });

            // 6.2 Exact word arrangement

            conditions.Add(new
            {
                match_phrase = new
                {
                    fullName = new
                    {
                        query = search,
                        boost = 10
                    }
                }
            });

            // 6.3 Same words in different order

            conditions.Add(new
            {
                match = new
                {
                    normalizedName = new
                    {
                        query = normalizedName,

                        @operator = "and",

                        boost = 8
                    }
                }
            });

            // 6.4 Fuzzy spelling variations

            conditions.Add(new
            {
                match = new
                {
                    normalizedName = new
                    {
                        query = normalizedName,

                        fuzziness = "AUTO",

                        prefix_length = 1,

                        max_expansions = 25,

                        @operator = "and",

                        boost = 4
                    }
                }
            });

            // 6.5 AML Records management only

            if (!screening)
            {
                // Reference number

                conditions.Add(new
                {
                    term = new
                    {
                        referenceNo = new
                        {
                            value = search.ToLowerInvariant(),

                            boost = 20
                        }
                    }
                });

                // Partial name while typing

                conditions.Add(new
                {
                    match_phrase_prefix = new
                    {
                        fullName = new
                        {
                            query = search,

                            max_expansions = 25,

                            boost = 5
                        }
                    }
                });

                // Source name

                conditions.Add(new
                {
                    match = new
                    {
                        sourceName = new
                        {
                            query = search,

                            @operator = "and",

                            boost = 2
                        }
                    }
                });
            }

            return conditions;
        }
    }

}