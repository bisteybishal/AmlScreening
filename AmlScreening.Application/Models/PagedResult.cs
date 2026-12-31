using System;
using System.Collections.Generic;
using System.Text;

namespace AmlScreening.Application.Models
{
    public sealed class PagedResult<T>
    {
        public IReadOnlyList<T> Items { get; init; }
            = Array.Empty<T>();

        public int TotalCount { get; init; }

        public int PageNumber { get; init; }

        public int PageSize { get; init; }

        public int TotalPages =>
            PageSize <= 0
                ? 0
                : (int)Math.Ceiling(
                    TotalCount / (double)PageSize);
        // AML Instant Search

        public bool UsedElasticSearch { get; init; }
        public bool UsedSqlFallback { get; init; }
        public bool SearchTruncated { get; init; }
    }
}
