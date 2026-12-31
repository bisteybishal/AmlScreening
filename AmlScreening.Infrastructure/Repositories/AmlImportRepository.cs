using AmlScreening.Application.Common;
using AmlScreening.Application.Interface;
using AmlScreening.Application.Interface.Provider;
using AmlScreening.Domain.Entities;
using AmlScreening.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace AmlScreening.Infrastructure.Repositories;

public sealed class AmlImportRepository : IAmlImportRepository
{
    private readonly AmlScreeningDbContext _db;
    private readonly ICurrentUserContext _currentUser;
    private readonly IConfiguration _configuration;
    public AmlImportRepository(AmlScreeningDbContext db, ICurrentUserContext currentUser, IConfiguration configuration)
    {
        _db = db;
        _currentUser = currentUser;
        _configuration = configuration;
    }
    // SAVE EXTERNAL AML SOURCE
    public async Task<int> SaveAsync(string sourceCode, IReadOnlyList<AmlRecord> records, CancellationToken cancellationToken = default)
    {
        EnsureSignedIn();
        sourceCode = sourceCode?.Trim().ToUpperInvariant() ?? string.Empty;

        // SOURCE VALIDATION

        if (sourceCode is not ("UN" or "EU"))
        {
            throw new ArgumentException("Unsupported AML source.", nameof(sourceCode));
        }

        var watchlist = await ResolveVendorSourceAsync(sourceCode, cancellationToken);

        if (records == null)
        {
            throw new ArgumentNullException(nameof(records));
        }


        var now = DateTime.UtcNow;


        // -----------------------------------------------------
        // CLEAN INCOMING DATA
        // -----------------------------------------------------

        var incoming =
            records

                .Where(
                    record =>
                        !string.IsNullOrWhiteSpace(
                            record.FullName)

                        &&

                        !string.IsNullOrWhiteSpace(
                            record.ReferenceNo))

                .GroupBy(
                    record =>
                        record.ReferenceNo.Trim(),

                    StringComparer
                        .OrdinalIgnoreCase)

                .Select(
                    group =>
                        group.First())

                .ToList();


        if (incoming.Count == 0)
        {
            return 0;
        }


        // -----------------------------------------------------
        // GET EXISTING GLOBAL RECORDS
        // -----------------------------------------------------

        /*
         * IgnoreQueryFilters is intentional.
         *
         * Normal AML query:
         *
         * PartnerId = CurrentPartner
         * OR
         * PartnerId IS NULL
         *
         * But during synchronization we need
         * only the GLOBAL records belonging
         * to this source.
         */

        var existing = await _db.AmlRecords.IgnoreQueryFilters()
                .Where(
                    record => record.IsGlobal &&
                        //record.SourceName == sourceCode
                        record.SourceId == watchlist.SourceId &&
                        record.DeleteFg == "N")
                .ToListAsync(cancellationToken);


        // EXISTING LOOKUP

        var existingByReference =
            existing

                .GroupBy(
                    record =>
                        record.ReferenceNo,

                    StringComparer
                        .OrdinalIgnoreCase)

                .ToDictionary(
                    group =>
                        group.Key,

                    group =>
                        group.First(),

                    StringComparer
                        .OrdinalIgnoreCase);


        var incomingReferences =
            new HashSet<string>(
                StringComparer
                    .OrdinalIgnoreCase);


        // INSERT / UPDATE

        foreach (var sourceRecord in incoming)
        {
            cancellationToken
                .ThrowIfCancellationRequested();


            var referenceNo =
                sourceRecord
                    .ReferenceNo
                    .Trim();


            incomingReferences.Add(
                referenceNo);


            var fullName =
                sourceRecord
                    .FullName
                    .Trim();


            var normalizedName =
                AmlNameNormalizer
                    .Normalize(
                        fullName);


            var namePrefix =
                AmlNameNormalizer
                    .GetPrefix(
                        fullName);



            // UPDATE EXISTING GLOBAL RECORD

            if (existingByReference
                .TryGetValue(
                    referenceNo,
                    out var existingRecord))
            {
                existingRecord.RecordType =
                    NormalizeRequired(
                        sourceRecord.RecordType,
                        "UNKNOWN");


                existingRecord.FullName =
                    fullName;


                existingRecord.DateOfBirth =
                    sourceRecord.DateOfBirth;


                existingRecord.Country =
                    NullIfWhiteSpace(
                        sourceRecord.Country);


                existingRecord.Nationality =
                    NullIfWhiteSpace(
                        sourceRecord.Nationality);


                /*
                 * Always use the selected provider code.
                 *
                 * Do not trust SourceName coming
                 * from XML/provider mapper.
                 */
                existingRecord.SourceId = watchlist.SourceId;

                existingRecord.SourceName =
                    sourceCode;


                existingRecord.Remarks =
                    NullIfWhiteSpace(
                        sourceRecord.Remarks);


                existingRecord.NormalizedName =
                    normalizedName;


                existingRecord.NamePrefix =
                    namePrefix;


                existingRecord.SourceUpdatedDate =
                    sourceRecord
                        .SourceUpdatedDate;


                existingRecord.LastSyncDate =
                    now;


                existingRecord.IsActive =
                    true;


                existingRecord.UpdatedDate =
                    now;


                existingRecord.UpdatedBy =
                    _currentUser.Username;


                continue;
            }


            // INSERT NEW GLOBAL RECORD

            var newRecord =
                new AmlRecord
                {
                    /*
                     * NULL means:
                     * global UN/EU record.
                     */

                    PartnerId = _currentUser.PartnerId,

                    BranchId = _currentUser.BranchId,



                    /*
                     * This is only audit information.
                     *
                     * It does NOT make the record
                     * Partner-owned.
                     */

                    CreatedByUserId =
                        _currentUser.UserId,


                    RecordType =
                        NormalizeRequired(
                            sourceRecord.RecordType,
                            "UNKNOWN"),


                    FullName =
                        fullName,


                    DateOfBirth =
                        sourceRecord.DateOfBirth,


                    Country =
                        NullIfWhiteSpace(
                            sourceRecord.Country),


                    Nationality =
                        NullIfWhiteSpace(
                            sourceRecord.Nationality),


                    ReferenceNo =
                        referenceNo,

                    SourceId=watchlist.SourceId,
                    SourceName =
                        sourceCode,


                    Remarks =
                        NullIfWhiteSpace(
                            sourceRecord.Remarks),


                    NormalizedName =
                        normalizedName,


                    NamePrefix =
                        namePrefix,


                    LastSyncDate =
                        now,


                    SourceUpdatedDate =
                        sourceRecord
                            .SourceUpdatedDate,


                    IsActive =
                        true,


                    CreatedDate =
                        now,


                    CreatedBy =
                        _currentUser.Username,
                    IsGlobal = true,


                    DeleteFg =
                        "N"
                };


            _db.AmlRecords.Add(
                newRecord);
        }


        // -----------------------------------------------------
        // DEACTIVATE RECORDS REMOVED FROM SOURCE
        // -----------------------------------------------------

        /*
         * Example:
         *
         * yesterday UN had:
         *
         * REF001
         * REF002
         * REF003
         *
         * today:
         *
         * REF001
         * REF003
         *
         * REF002 is not physically deleted.
         * It becomes inactive.
         */

        foreach (var existingRecord in existing)
        {
            if (incomingReferences.Contains(
                    existingRecord.ReferenceNo))
            {
                continue;
            }


            existingRecord.IsActive =
                false;


            existingRecord.LastSyncDate =
                now;


            existingRecord.UpdatedDate =
                now;


            existingRecord.UpdatedBy =
                _currentUser.Username;
        }


        // -----------------------------------------------------
        // SAVE
        // -----------------------------------------------------

        await _db.SaveChangesAsync(
            cancellationToken);


        return incoming.Count;
    }
    // AUTHENTICATION
    private void EnsureSignedIn()
    {
        if (!_currentUser.IsAuthenticated
            ||
            _currentUser.UserId <= 0)
        {
            throw new UnauthorizedAccessException(
                "Login required.");
        }
    }
    // HELPERS
    private static string? NullIfWhiteSpace(string? value)
    {
        return string.IsNullOrWhiteSpace(
                value)

            ? null

            : value.Trim();
    }
    private static string NormalizeRequired(string? value, string defaultValue)
    {
        return string.IsNullOrWhiteSpace(
                value)

            ? defaultValue

            : value.Trim();
    }

    private async Task<AmlWatchlistSource> ResolveVendorSourceAsync(string sourceCode, CancellationToken cancellationToken)
    {
        EnsureSignedIn();
        if (!_currentUser.HasPermission(AppPermissions.AmlSource.Sync))
        {
            throw new UnauthorizedAccessException("Watchlist synchronization permission is required.");
        }
        var configuredPartner = _configuration["AmlVendor:PartnerId"];
        var configuredUser = _configuration["AmlVendor:UserId"];

        if (!int.TryParse(configuredPartner, out var vendorPartnerId) || vendorPartnerId <= 0 || !long.TryParse(configuredUser, out var vendorUserId) ||
            vendorUserId <= 0 || _currentUser.PartnerId != vendorPartnerId || _currentUser.UserId != vendorUserId)
        {
            throw new UnauthorizedAccessException("Only the configured vendor account can update shared watchlists.");
        }
        var source = await _db.AmlWatchlistSources.AsNoTracking().SingleOrDefaultAsync(
           x => x.SourceCode == sourceCode &&
           x.SourceOwner == "VENDOR" &&
           x.IsGlobal &&
           x.IsActive, cancellationToken
            );
        if (source == null)
        {
            throw new InvalidOperationException("Vendor watchlist source is unavailable.");
        }
        return source;
    }
}