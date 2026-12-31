namespace AmlScreening.Infrastructure.Configuration
{
    public sealed class AmlElasticSearchOptions
    {
        public const string SectionName = "AmlElasticSearch";
        public bool Enabled { get; set; }
        public string Url { get; set; } = "https://localhost:9200/";
        public string IndexName { get; set; } = "aml-records";
        public string ApiKey { get; set; } = string.Empty;
        public string CertificatePath { get; set; } = string.Empty;
        public int TimeoutMilliseconds { get; set; } = 900;
        public int MaximumCandidates { get; set; } = 500;
    }
}
