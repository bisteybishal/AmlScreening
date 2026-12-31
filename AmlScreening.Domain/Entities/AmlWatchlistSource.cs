using System;
using System.Collections.Generic;
using System.Text;

namespace AmlScreening.Domain.Entities
{
    public sealed class AmlWatchlistSource
    {
        //Primary Key
        public int SourceId { get; set; }
        // source information
        public string SourceCode { get; set; } = string.Empty;
        public string SourceName { get; set; } = string.Empty;
        public string? Description { get; set; }
        //SourceOwnership
        public string SourceOwner { get; set; } = string.Empty;
        public bool IsGlobal { get; set; }
        // Import configuration

        public string ImportMode { get; set; } = string.Empty;

        // Status
        public bool IsActive { get; set; }
        public int DisplayOrder { get; set; }

        // Audit information

        public DateTime CreatedDate { get; set; }

        public string CreatedBy { get; set; } = string.Empty;
        public DateTime? UpdatedDate { get; set; }
        public string? UpdatedBy { get; set; }
        // Concurrency
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();
        // Navigation property
        public ICollection<AmlRecord> AmlRecords { get; set; } = new List<AmlRecord>();
    }
}
