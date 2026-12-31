using System;
using System.Collections.Generic;
using System.Text;

namespace AmlScreening.Application.Services
{
    public sealed class AmlElasticSearchResult
    {
        public IReadOnlyList<int> RecordIds { get; init; } = Array.Empty<int>();
        public bool IsTruncated { get; init; }
    }
    public  interface IAmlElasticSearchService
    {
        Task<AmlElasticSearchResult?> SearchIdsAsync(string search, string? recordType, bool? isActive, CancellationToken cancellationToken=default);
        Task<AmlElasticSearchResult?> SearchScreeningNameAsync(string name, CancellationToken cancellationToken = default);
    }
}
