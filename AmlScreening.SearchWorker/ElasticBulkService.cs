using AmlScreening.Application.Common;
using AmlScreening.Application.Models.Search;
using Microsoft.Extensions.Options;
using System.Text;
using System.Text.Json;

namespace AmlScreening.SearchWorker
{
    public sealed class ElasticBulkService
    {
        private readonly IHttpClientFactory _clientFactory;
        private readonly ElasticSyncOptions _options;
        private static readonly JsonSerializerOptions jsonOptions = new(JsonSerializerDefaults.Web);
        public ElasticBulkService(IHttpClientFactory clientFactory,IOptions<ElasticSyncOptions> options)
        {
            _clientFactory = clientFactory;
            _options = options.Value;
        }
        public async Task<HashSet<string>>SynchronizeAsync(IReadOnlyList<AmlSearchQueueItem>records,CancellationToken cancellationToken)
        {
            var successfulDocuments=new HashSet<string>(StringComparer.Ordinal);
            if(records.Count == 0)
            {
                return successfulDocuments;
            }
            var body=new StringBuilder();
            foreach(var record in records)
            {
               if(record.PartnerId<=0 || record.RecordId <= 0)
                {
                    throw new InvalidOperationException("Invalid record Ownership");

                }
                if (record.ShouldDelete)
                {
                    var deletionAction = new
                    {
                        delete = new
                        {
                            _id = record.DocumentId
                        }
                    };
                    body.Append(JsonSerializer.Serialize(deletionAction, jsonOptions));
                    body.Append('\n');
                    continue;

                }
                var indexAction = new
                {
                    index = new
                    {
                        _id = record.DocumentId
                    }
                };
                var document = new AmlSearchDocument
                {
                    Id = record.RecordId,
                    PartnerId = record.PartnerId,
                    FullName = record.FullName ?? string.Empty,
                    NormalizedName = AmlNameNormalizer.Normalize(record.FullName),
                    ReferenceNo = record.ReferenceNo ?? string.Empty,
                    SourceName = record.SourceName ?? string.Empty,
                    RecordType = record.RecordType ?? string.Empty,
                    IsActive = record.IsActive ?? false,
                    IsGlobal = record.IsGlobal

                };
                body.Append(JsonSerializer.Serialize(indexAction, jsonOptions));
                body.Append('\n');
                body.Append(JsonSerializer.Serialize(document, jsonOptions));
                body.Append('\n');

            }
            var client=_clientFactory.CreateClient("ElasticSync");
            using var request = new HttpRequestMessage(HttpMethod.Post, $"{_options.IndexName}/_bulk");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("ApiKey", _options.ApiKey);
            request.Content=new StringContent(body.ToString(),Encoding.UTF8,"application/x-ndjson");
            using var response=await client.SendAsync(request,cancellationToken);
            if(!response.IsSuccessStatusCode)
            {
                var responseContent=await response.Content.ReadAsStringAsync(cancellationToken);
                throw new InvalidOperationException($"ElasticSearch Bulk API call failed with status code {response.StatusCode}. Response: {responseContent}");
            }
            await using var stream=await response.Content.ReadAsStreamAsync(cancellationToken);
            using var json=await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            var items=json.RootElement.GetProperty("items");
            if(items.GetArrayLength() != records.Count)
            {
                throw new InvalidOperationException("Unexpected Elasticsearch bulk response.");
            }
            var position = 0;
            foreach(var item in items.EnumerateArray())
            {
                var record = records[position ++];
                var operationName=record.ShouldDelete ? "delete" : "index";
                var operation=item.GetProperty(operationName);
                var status = operation.GetProperty("status").GetInt32();
                var documentId = operation.GetProperty("_id").GetString();
                if(documentId != record.DocumentId)
                {
                    throw new InvalidOperationException("Document ID mismatch in Elasticsearch bulk response.");
                }
                var hasError=operation.TryGetProperty("error", out _);
                var successful = status >= 200 && status < 300 && !hasError;
                var alreadyDeleted=record.ShouldDelete && status == 404 && !hasError && operation.TryGetProperty("result", out var result) && result.GetString() == "not_found";
                if(successful || alreadyDeleted)
                {
                    successfulDocuments.Add(record.DocumentId);
                }
                
            }
            return successfulDocuments;

        }
    }
}
