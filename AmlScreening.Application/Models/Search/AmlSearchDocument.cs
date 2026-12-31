using System;
using System.Collections.Generic;
using System.Text;

namespace AmlScreening.Application.Models.Search
{
    public sealed class AmlSearchDocument
    {
        public int Id { get; set; }
        public int PartnerId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string NormalizedName { get; set; } = string.Empty;
        public string ReferenceNo { get; set; } = string.Empty;
        public string SourceName { get; set; } = string.Empty;
        public string RecordType { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public bool IsGlobal { get; set; }
    }
}
