using AmlScreening.Application.Common;
using AmlScreening.Application.Interface;
using AmlScreening.Application.Interface.Repositories;
using AmlScreening.Application.Models;
using AmlScreening.Application.Services;
using AmlScreening.Domain.Entities;
using AmlScreening.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Microsoft.Identity.Client;
using Microsoft.IdentityModel.Tokens;

namespace AmlScreening.Infrastructure.Repositories;

public sealed class AmlRecordRepository : IAmlRecordRepository
{
    private readonly AmlScreeningDbContext _dbContext;
    private readonly ICurrentUserContext _currentUser;
    private readonly IAmlElasticSearchService _elasticSearch;
    public AmlRecordRepository(AmlScreeningDbContext dbContext, ICurrentUserContext currentUser, IAmlElasticSearchService elasticSearch)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _elasticSearch = elasticSearch;
    }

    public async Task<ScreeningMatches> FindMatchNameAsync(
     string name,
     CancellationToken cancellationToken = default)
    {
        // 1. Validate signed-in user
        EnsureSignedIn();

        if (!_currentUser.HasPermission(
            AppPermissions.Screening.View))
        {
            throw new UnauthorizedAccessException();
        }

        cancellationToken.ThrowIfCancellationRequested();

        // 2. Validate search name
        var originalName = name?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(originalName))
        {
            return new ScreeningMatches(
                Array.Empty<AmlRecord>(),
                false,
                false);
        }

        if (originalName.Length > 200)
        {
            throw new ArgumentException(
                "Search name must not exceed 200 characters.",
                nameof(name));
        }

        // 3. Normalize name
        var normalizedName =
            AmlNameNormalizer.Normalize(originalName);

        if (string.IsNullOrWhiteSpace(normalizedName))
        {
            return new ScreeningMatches(
                Array.Empty<AmlRecord>(),
                false,
                false);
        }

        // 4. Global and authorized partner records
        var query = PartnerQuery(tracking: false)
            .Where(x => x.IsActive);

        // 5. Common database projection
        static IQueryable<AmlRecord> Project(
            IQueryable<AmlRecord> records)
        {
            return records.Select(x => new AmlRecord
            {
                Id = x.Id,
                PartnerId = x.PartnerId,
                BranchId = x.BranchId,
                CreatedByUserId = x.CreatedByUserId,

                IsGlobal = x.IsGlobal,
                IsActive = x.IsActive,

                FullName = x.FullName,
                RecordType = x.RecordType,
                SourceName = x.SourceName,

                DateOfBirth = x.DateOfBirth,
                Country = x.Country,
                Nationality = x.Nationality,

                Remarks = x.Remarks,
                ReferenceNo = x.ReferenceNo,

                HasPhoto = x.Photo != null
            });
        }

        // 6. Single or two-character search
        if (normalizedName.Length < 3)
        {
            var shortQuery = query
                .Where(x =>
                    (x.NormalizedName != null &&
                     x.NormalizedName.StartsWith(normalizedName))
                    ||
                    (x.NormalizedName == null &&
                     x.FullName.StartsWith(originalName)))
                .OrderBy(x => x.FullName)
                .ThenBy(x => x.Id)
                .Take(51);

            var shortRecords = await Project(shortQuery)
                .ToListAsync(cancellationToken);

            return new ScreeningMatches(
                shortRecords,
                true,
                false);
        }

        // 7. Elasticsearch fuzzy search
        var elasticResult =
            await _elasticSearch.SearchScreeningNameAsync(
                originalName,
                cancellationToken);

        var candidateIds = elasticResult?.RecordIds
            .Distinct()
            .ToArray() ?? Array.Empty<int>();

        // 8. Standard SQL matching
        var sqlQuery = query
            .Where(x =>
                (x.NormalizedName != null &&
                 x.NormalizedName.Contains(normalizedName))
                ||
                (x.NormalizedName == null &&
                 x.FullName.Contains(originalName)))
            .OrderByDescending(x =>
                x.NormalizedName == normalizedName ||
                x.FullName == originalName)
            .ThenBy(x => x.FullName)
            .ThenBy(x => x.Id)
            .Take(51);

        var sqlRecords = await Project(sqlQuery)
            .ToListAsync(cancellationToken);

        // 9. SQL fallback or no Elasticsearch candidates
        if (candidateIds.Length == 0)
        {
            return new ScreeningMatches(
                sqlRecords,
                elasticResult is null,
                elasticResult?.IsTruncated == true);
        }

        // 10. Verify Elasticsearch IDs against authorized SQL
        var verifiedRecords = await Project(
                query.Where(x => candidateIds.Contains(x.Id)))
            .ToDictionaryAsync(
                x => x.Id,
                cancellationToken);

        // 11. Preserve Elasticsearch ranking
        var rankedRecords = candidateIds
            .Where(id => verifiedRecords.ContainsKey(id))
            .Select(id => verifiedRecords[id]);

        // 12. Combine results without duplicates
        var finalRecords = rankedRecords
            .Concat(sqlRecords)
            .DistinctBy(x => x.Id)
            .OrderByDescending(x =>
                AmlNameNormalizer.Normalize(x.FullName)
                == normalizedName)
            .Take(51)
            .ToArray();

        // 13. Return final results
        return new ScreeningMatches(
            finalRecords,
            false,
            elasticResult!.IsTruncated);
    }
    public async Task<PagedResult<AmlRecord>> GetPageAsync(string? search, string? recordType, bool? isActive, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        EnsureSignedIn();
        if (!_currentUser.HasPermission(AppPermissions.Aml.View))
        {
            throw new UnauthorizedAccessException();
        }
        pageNumber = Math.Max(pageNumber, 1);
        pageSize = Math.Clamp(pageSize, 1, 50);
        var partnerId = _currentUser.PartnerId;
        var type = recordType?.Trim() ?? string.Empty;
        var term = search?.Trim() ?? string.Empty;
        if (term.Length > 200)
        {
            throw new ArgumentException("Search cannot exceed 200 characters.");
        }
        // EXISTING AUTHORIZED SQL QUERY
        var query = PartnerQuery(tracking: false);
        // Search
        if (!string.IsNullOrWhiteSpace(type))
        {
            query = query.Where(x => x.RecordType == type);
        }
        if (isActive.HasValue)
        {
            query = query.Where(x => x.IsActive == isActive.Value);
        }
        // ELASTICSEARCH CANDIDATE RETRIEVAL
        AmlElasticSearchResult? elasticResult = null;
        var attemptedElasticSearch = term.Length >= 3;
        if (attemptedElasticSearch)
        {
            elasticResult = await _elasticSearch.SearchIdsAsync(term, type, isActive, cancellationToken);
        }
        // VERIFIED FUZZY CANDIDATES
        var rankedIds = Array.Empty<int>();
        if (elasticResult is not null && elasticResult.RecordIds.Count > 0)
        {
            var candidatesIds = elasticResult.RecordIds.Where(id => id > 0).Distinct().ToArray();
            var verifiedIds = await query.Where(x => candidatesIds.Contains(x.Id)).Select(x => x.Id).ToListAsync(cancellationToken);
            var allowedIds = verifiedIds.ToHashSet();
            rankedIds = candidatesIds.Where(id => allowedIds.Contains(id)).ToArray();
        }
        // ORDINARY SQL MATCHING
        var sqlquery = query;
        if (!string.IsNullOrWhiteSpace(term))
        {
            sqlquery = sqlquery.Where(x => x.FullName.Contains(term) || x.ReferenceNo.Contains(term) || x.SourceName.Contains(term));
        }
        // Avoid duplicate rows appearing in both groups.
        if (rankedIds.Length > 0)
        {
            sqlquery = sqlquery.Where(x => !rankedIds.Contains(x.Id));
        }
        // TOTAL MATCHING RECORDS
        var sqlCount = await sqlquery.CountAsync(cancellationToken);
        var totalRecords = checked(sqlCount + rankedIds.Length);
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalRecords / (double)pageSize));
        pageNumber = Math.Clamp(pageNumber, 1, totalPages);
        var skip = (pageNumber - 1) * pageSize;
        var records = new List<AmlRecord>(pageSize);

        // PAGE ELASTICSEARCH MATCHES FIRST
        if (skip < rankedIds.Length)
        {
            var pageIds = rankedIds
                .Skip(skip)
                .Take(pageSize)
                .ToArray();


            var elasticRows =
                await SelectListColumns(
                    query.Where(x => pageIds.Contains(x.Id)))
                .ToListAsync(cancellationToken);


            var rowLookup =
                elasticRows.ToDictionary(x => x.Id);


            foreach (var id in pageIds)
            {
                if (rowLookup.TryGetValue(
                        id,
                        out var record))
                {
                    records.Add(record);
                }
            }
        }
        // FILL REMAINING PAGE WITH SQL MATCHES

        var remaining = pageSize - records.Count;

        if (remaining > 0 && sqlCount > 0)
        {
            var sqlSkip = Math.Max(
                0,
                skip - rankedIds.Length);

            var orderedSqlQuery = sqlquery

                .OrderByDescending(x =>
                    x.CreatedDate)

                .ThenByDescending(x =>
                    x.Id);

            var sqlRows =
                await SelectListColumns(
                    orderedSqlQuery
                        .Skip(sqlSkip)
                        .Take(remaining))

                .ToListAsync(cancellationToken);

            records.AddRange(sqlRows);
        }

        // PAGINATED RESPONSE
        return new PagedResult<AmlRecord>
        {
            Items = records,

            TotalCount = totalRecords,

            PageNumber = pageNumber,

            PageSize = pageSize,

            UsedElasticSearch =
                    elasticResult != null,

            UsedSqlFallback =
                    attemptedElasticSearch &&
                    elasticResult == null,

            SearchTruncated =
                    elasticResult?.IsTruncated ?? false
        };
    }
    public async Task<AmlRecordSummary> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var query = await DashboardRecordQuery()
        .GroupBy(x => 1)
        .Select(g => new AmlRecordSummary
        {
            TotalRecords = g.Count(),
            ActiveRecords = g.Count(x => x.IsActive),
            IndividualRecords = g.Count(x => x.RecordType == "Individual"),
            EntityRecords = g.Count(x => x.RecordType == "Entity"),
            CountriesCovered = g.Where(x => x.Country != null && x.Country != "").Select(x => x.Country).Distinct().Count()

        }).SingleOrDefaultAsync(cancellationToken);
        return query ?? new AmlRecordSummary();

    }

    public async Task<IReadOnlyList<AmlRecord>> GetRecentAsync(int maximumRecords, CancellationToken cancellationToken = default)
    {
        var take = Math.Clamp(maximumRecords, 1, 50);
        return await DashboardRecordQuery()
            .OrderByDescending(record => record.CreatedDate)
            .ThenByDescending(record => record.Id)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> ReferenceExistsAsync(string referenceNo, string sourceName, int? excludedId = null, CancellationToken cancellationToken = default)
    {
        EnsureSignedIn();
        if (string.IsNullOrWhiteSpace(referenceNo) || string.IsNullOrWhiteSpace(sourceName))
        {
            return false;
        }
        var reference = referenceNo.Trim();
        var source = await ResolveClientSourceAsync(sourceName, cancellationToken);

        var partnerId = _currentUser.PartnerId;

        return await _dbContext.AmlRecords.AsNoTracking().AnyAsync(
            x => !x.IsGlobal &&
            x.PartnerId == partnerId &&
            x.DeleteFg == "N" &&
        (
        x.SourceId == source.SourceId ||
        (x.SourceId == null &&
        x.SourceName == source.SourceName
        )
        ) && x.ReferenceNo == reference && (
        !excludedId.HasValue || x.Id != excludedId.Value), cancellationToken);
    }
    public async Task<AmlRecord?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await PartnerQuery(tracking: false).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);


    }

    public async Task<int> CreateAsync(AmlRecord record, CancellationToken cancellationToken = default)
    {
        EnsureCanManage();
        ArgumentNullException.ThrowIfNull(record);

        if (record.Id != 0)
        {
            throw new ArgumentException("A new AML record must not have an existing ID.", nameof(record));
        }

        record.FullName = record.FullName?.Trim() ?? string.Empty;
        record.ReferenceNo = record.ReferenceNo?.Trim() ?? string.Empty;

        var watchlistSource = await ResolveClientSourceAsync(record.SourceName, cancellationToken);
        record.SourceId = watchlistSource.SourceId;
        record.SourceName = watchlistSource.SourceName;
        record.NormalizedName = AmlNameNormalizer.Normalize(record.FullName);
        record.NamePrefix = AmlNameNormalizer.GetPrefix(record.FullName);

        if (string.IsNullOrWhiteSpace(record.NormalizedName))
        {
            throw new ArgumentException("AML record name is required.");
        }


        if (string.IsNullOrWhiteSpace(record.ReferenceNo))
        {
            var source = record.SourceName?.Trim().Replace(" ", "_").ToUpperInvariant();
            source = source.Length > 50 ? source[..50] : source;

            var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmssfff");
            var unique = Guid.NewGuid().ToString("N")[..12].ToUpperInvariant();
            record.ReferenceNo = $"{source}-{timestamp}-{unique}";
        }

        // Ownership comes from the authenticated user.
        record.PartnerId = _currentUser.PartnerId;
        record.BranchId = _currentUser.BranchId;
        record.CreatedByUserId = _currentUser.UserId;

        record.IsGlobal = false;
        //record.IsGlobal = _currentUser.IsAdmin;

        // This method handles ordinary manual partner records.
        // Global feed records are created by AmlImportRepository.

        record.CreatedBy = _currentUser.Username;
        record.CreatedDate = DateTime.UtcNow;
        record.UpdatedBy = null;
        record.UpdatedDate = null;
        record.DeleteFg = "N";
        record.DeleteBy = null;
        record.DeleteDate = null;

        _dbContext.AmlRecords.Add(record);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return record.Id;
    }

    public async Task<bool> UpdateAsync(AmlRecord record, CancellationToken cancellationToken = default)
    {
        EnsureCanManage();
        ArgumentNullException.ThrowIfNull(record);

        // Being allowed to view a global record does not grant permission
        // to edit it through the ordinary manual-record form.
        var existing = await PrivatePartnerRecords(tracking: true)
            .FirstOrDefaultAsync(
                x => x.Id == record.Id,
                cancellationToken);

        if (existing == null)
        {
            return false;
        }

        if (record.RowVersion is not { Length: 8 })
        {
            throw new ArgumentException(
                "The record version is missing or invalid. Reload the page.");
        }

        var fullName = record.FullName?.Trim() ?? string.Empty;
        var normalizedName = AmlNameNormalizer.Normalize(fullName);

        if (string.IsNullOrWhiteSpace(normalizedName))
        {
            throw new ArgumentException("AML record name is required.");
        }

        _dbContext.Entry(existing)
            .Property(x => x.RowVersion)
            .OriginalValue = record.RowVersion;

        existing.RecordType = record.RecordType;
        existing.FullName = fullName;
        existing.DateOfBirth = record.DateOfBirth;
        existing.Gender = record.Gender;
        existing.Country = record.Country;
        existing.Nationality = record.Nationality;
        existing.ReferenceNo = record.ReferenceNo.Trim();

        var watchlistSource = await ResolveClientSourceAsync(record.SourceName, cancellationToken);
        existing.SourceId = watchlistSource.SourceId;
        existing.SourceName = watchlistSource.SourceName;
        existing.Remarks = record.Remarks;
        existing.IsActive = record.IsActive;
        existing.NormalizedName = normalizedName;
        existing.NamePrefix = AmlNameNormalizer.GetPrefix(fullName);
        existing.UpdatedDate = DateTime.UtcNow;
        existing.UpdatedBy = _currentUser.Username;
        existing.Aliases = record.Aliases;
        existing.Occupation = record.Occupation;
        existing.Position = record.Position;
        existing.PoliticalParties = record.PoliticalParties;
        existing.SocialMediaLinks = record.SocialMediaLinks;
        existing.Description = record.Description;

        // Do not change PartnerId, BranchId, CreatedByUserId or IsGlobal.

        try
        {
            return await _dbContext.SaveChangesAsync(cancellationToken) > 0;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        EnsureCanManage();

        var record = await PrivatePartnerRecords(tracking: true)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (record == null)
        {
            return false;
        }

        record.DeleteFg = "Y";
        record.DeleteDate = DateTime.UtcNow;
        record.DeleteBy = _currentUser.Username;
        record.IsActive = false;

        try
        {
            return await _dbContext.SaveChangesAsync(cancellationToken) > 0;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }

    public Task<AmlRecord?> GetPhotoAsync(int id, CancellationToken cancellationToken = default)
    {
        return PartnerQuery(tracking: false)
            .Where(x => x.Id == id && x.IsActive)
            .Select(x => new AmlRecord
            {
                Id = x.Id,
                PartnerId = x.PartnerId,
                BranchId = x.BranchId,
                IsGlobal = x.IsGlobal,
                Photo = x.Photo,
                PhotoContentType = x.PhotoContentType
            })
            .FirstOrDefaultAsync(cancellationToken);
    }
    public async Task<IReadOnlyList<AmlRecord>> FindKycCandidatesAsync(string name, string screeningType, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(screeningType))
        {
            return [];
        }
        const int maxsafeCandidates = 10000;
        var source = screeningType.Trim();
        var query = PartnerQuery(false)
            .Where(x => x.IsActive
                && x.SourceName == source);
        var count = await query.CountAsync(cancellationToken);
        if (count > maxsafeCandidates)
        {
            throw new InvalidOperationException(
                $"AML source '{source}' contains too many records " +
                "for safe screening.");
        }
        return await query
            .OrderBy(x => x.FullName)
            .ThenBy(x => x.Id)
            .Select(x => new AmlRecord
            {
                Id = x.Id,
                FullName = x.FullName,
                NormalizedName = x.NormalizedName,
                NamePrefix = x.NamePrefix,
                DateOfBirth = x.DateOfBirth,
                Country = x.Country,
                Gender = x.Gender,
                SourceName = x.SourceName,
                ReferenceNo = x.ReferenceNo
            }).ToListAsync(cancellationToken);
    }

    // GET AUTHORIZED CLIENT SOURCES
    public async Task<IReadOnlyList<string>> GetClientSourcesAsync(CancellationToken cancellationToken = default)
    {
        EnsureCanManage();
        return await _dbContext.AmlWatchlistSources.AsNoTracking()
            .Where(x => x.IsActive && !x.IsGlobal && x.SourceOwner == "CLIENT")
            .OrderBy(x => x.DisplayOrder).ThenBy(x => x.SourceName).Select(x => x.SourceName).ToListAsync(cancellationToken);
    }

    // VALIDATE CLIENT SOURCE

    public async Task<bool> IsValidClientSourceAsync(string sourceName, CancellationToken cancellationToken = default)
    {
        EnsureCanManage();
        if (string.IsNullOrWhiteSpace(sourceName))
        {
            return false;
        }
        var source = sourceName.Trim();
        return await _dbContext.AmlWatchlistSources.AsNoTracking().AnyAsync(x => x.SourceName == source && x.SourceOwner == "CLIENT" && !x.IsGlobal && x.IsActive, cancellationToken);
    }
    private IQueryable<AmlRecord> PartnerQuery(bool tracking)
    {
        EnsureSignedIn();
        var partnerid = _currentUser.PartnerId;


        IQueryable<AmlRecord> query =
            tracking
                ? _dbContext.AmlRecords
                : _dbContext.AmlRecords.AsNoTracking();


        return query.Where(x =>
                    x.DeleteFg == "N" &&
                    (
                             x.IsGlobal ||
                        x.PartnerId == partnerid
                    ));
    }

    private IQueryable<AmlRecord> PrivatePartnerRecords(bool tracking)
    {
        EnsureSignedIn();

        IQueryable<AmlRecord> query = tracking
            ? _dbContext.AmlRecords
            : _dbContext.AmlRecords.AsNoTracking();

        return query.Where(x =>
            x.DeleteFg == "N" &&
            !x.IsGlobal &&
            x.PartnerId == _currentUser.PartnerId);
    }
    private void EnsureSignedIn()
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId <= 0 || _currentUser.PartnerId <= 0 || _currentUser.BranchId <= 0)
        {
            throw new UnauthorizedAccessException(
                "A valid login is required.");
        }
    }

    private void EnsureCanManage()
    {
        EnsureSignedIn();


        if (!_currentUser.HasPermission(AppPermissions.Aml.Manage))
        {
            throw new UnauthorizedAccessException(
                "AML management permission is required.");
        }
    }
    // DASHBOARD RECORD SCOPE
    private IQueryable<AmlRecord> DashboardRecordQuery()
    {
        EnsureSignedIn();

        var partnerId = _currentUser.PartnerId;

        return _dbContext.AmlRecords
            .AsNoTracking()
            .Where(x =>
                x.DeleteFg == "N" &&
                (
                    x.IsGlobal ||
                    x.PartnerId == partnerId
                ));
    }

    // AML LIST COLUMNS
    private static IQueryable<AmlRecord> SelectListColumns(IQueryable<AmlRecord> query)
    {
        return query.Select(x => new AmlRecord
        {
            Id = x.Id,

            PartnerId = x.PartnerId,

            BranchId = x.BranchId,

            IsGlobal = x.IsGlobal,

            FullName = x.FullName,

            ReferenceNo = x.ReferenceNo,

            RecordType = x.RecordType,

            DateOfBirth = x.DateOfBirth,

            Country = x.Country,

            Nationality = x.Nationality,
            SourceId = x.SourceId,

            SourceName = x.SourceName,

            IsActive = x.IsActive,

            CreatedDate = x.CreatedDate


        });
    }

    // RESOLVE PRIVATE SOURCE

    private async Task<AmlWatchlistSource> ResolveClientSourceAsync(
        string sourceName,
        CancellationToken cancellationToken)
    {
        EnsureCanManage();

        if (string.IsNullOrWhiteSpace(sourceName))
        {
            throw new ArgumentException(
                "Please select a watchlist source.");
        }

        var source = sourceName.Trim();

        var result = await _dbContext
            .AmlWatchlistSources

            .AsNoTracking()

            .Where(x =>
                x.SourceName == source &&
                x.SourceOwner == "CLIENT" &&
                !x.IsGlobal &&
                x.IsActive)

            .Take(2)

            .ToListAsync(cancellationToken);


        if (result.Count != 1)
        {
            throw new InvalidOperationException(
                "The selected watchlist source is unavailable or ambiguous.");
        }


        return result[0];
    }

}
