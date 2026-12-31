using AmlScreening.Domain.Entities;
using AmlScreening.Application.Models;

namespace AmlScreening.Application.Interface.Repositories;

public sealed record ScreeningMatches(IReadOnlyList<AmlRecord> records, bool sqlQuery, bool Truncated);
public interface IAmlRecordRepository
{
    Task<ScreeningMatches> FindMatchNameAsync(string name, CancellationToken cancellationToken = default);
    Task<PagedResult<AmlRecord>> GetPageAsync(string? search, string? recordType, bool? isActive, int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    Task<AmlRecordSummary> GetSummaryAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AmlRecord>> GetRecentAsync(int maximumRecords, CancellationToken cancellationToken = default);
    Task<bool> ReferenceExistsAsync(string referenceNo, string sourceName, int? excludedId = null, CancellationToken cancellationToken = default);
    Task<AmlRecord?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<int> CreateAsync(AmlRecord record, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(AmlRecord record, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
    Task<AmlRecord?> GetPhotoAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AmlRecord>> FindKycCandidatesAsync(string name, string screeningType, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> GetClientSourcesAsync(CancellationToken cancellationToken = default);
    Task<bool> IsValidClientSourceAsync(string sourceName,CancellationToken cancellationToken = default);


}
