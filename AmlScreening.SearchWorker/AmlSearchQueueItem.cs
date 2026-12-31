using System;
using System.Collections.Generic;
using System.Text;

namespace AmlScreening.SearchWorker
{
    public sealed class AmlSearchQueueItem
    {
        public long EventId { get; set; }

        public int RecordId { get; set; }

        public int PartnerId { get; set; }
        public bool IsGlobal { get; set; }

        public bool ShouldDelete { get; set; }

        public string? FullName { get; set; }

        public string? NormalizedName { get; set; }

        public string? ReferenceNo { get; set; }

        public string? SourceName { get; set; }

        public string? RecordType { get; set; }

        public bool? IsActive { get; set; }

        public string DocumentId =>
            $"{PartnerId}-{RecordId}";
    }
}
