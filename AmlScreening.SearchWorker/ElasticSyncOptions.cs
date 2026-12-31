namespace AmlScreening.SearchWorker
{
    public sealed class ElasticSyncOptions
    {
        public const string SectionName = "ElasticSync";
        public bool Enabled { get; set; }
        public string Url { get; set; }= "https://localhost:9200/";
        public string IndexName { get; set; } = "aml-records-v1";
        public string ApiKey { get; set; } = string.Empty;
        public int BatchSize { get; set; } = 250;
        public int PollIntervalSeconds { get; set; } = 2;
        public int FailureIntervalSeconds { get; set; } = 15;
        public int TimeoutSeconds { get; set; } = 30;
        public string CertificatePath { get; set; } = string.Empty;
    }
}
