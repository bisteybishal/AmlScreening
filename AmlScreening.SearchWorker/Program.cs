using AmlScreening.SearchWorker;
using Microsoft.Extensions.Options;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;

var builder =
    Host.CreateApplicationBuilder(args);


// =====================================================
// WINDOWS SERVICE
// =====================================================

builder.Services.AddWindowsService(options =>
{
    options.ServiceName =
        "AML Screening Search Worker";
});


// =====================================================
// ELASTICSEARCH CONFIGURATION
// =====================================================

builder.Services
    .AddOptions<ElasticSyncOptions>()

    .Bind(
        builder.Configuration.GetSection(
            ElasticSyncOptions.SectionName))

    .Validate(options =>

        !options.Enabled ||

        (
            Uri.TryCreate(
                options.Url,
                UriKind.Absolute,
                out var uri)

            && uri.Scheme == Uri.UriSchemeHttps

            && !string.IsNullOrWhiteSpace(
                options.ApiKey)

            && options.IndexName ==
                "aml-records-v1"

            && options.BatchSize >= 1

            && options.BatchSize <= 1000

            && options.PollIntervalSeconds >= 1

            && options.FailureIntervalSeconds >= 1

            && options.TimeoutSeconds >= 1

            && options.TimeoutSeconds <= 120

            && File.Exists(
                options.CertificatePath)
        ),

        "Invalid Elasticsearch synchronization configuration.")

    .ValidateOnStart();


// =====================================================
// ELASTICSEARCH HTTP CLIENT
// =====================================================

builder.Services
    .AddHttpClient(
        "ElasticSync",

        (serviceProvider, client) =>
        {
            var options =
                serviceProvider
                    .GetRequiredService<
                        IOptions<ElasticSyncOptions>>()
                    .Value;


            client.BaseAddress =
                new Uri(options.Url);


            client.Timeout =
                TimeSpan.FromSeconds(
                    options.TimeoutSeconds);
        })

    .ConfigurePrimaryHttpMessageHandler(
        serviceProvider =>
        {
            var options =
                serviceProvider
                    .GetRequiredService<
                        IOptions<ElasticSyncOptions>>()
                    .Value;


            var certificate =
                X509CertificateLoader.LoadCertificateFromFile(
                    options.CertificatePath);


            var chainPolicy =
                new X509ChainPolicy
                {
                    TrustMode =
                        X509ChainTrustMode.CustomRootTrust,

                    RevocationMode =
                        builder.Environment.IsDevelopment()

                            ? X509RevocationMode.NoCheck

                            : X509RevocationMode.Online
                };


            chainPolicy.CustomTrustStore.Add(
                certificate);


            return new SocketsHttpHandler
            {
                AllowAutoRedirect = false,

                PooledConnectionLifetime =
                    TimeSpan.FromMinutes(5),

                SslOptions =
                    new SslClientAuthenticationOptions
                    {
                        CertificateChainPolicy =
                            chainPolicy
                    }
            };
        });


// =====================================================
// WORKER REGISTRATION
// =====================================================

var enabled =
    builder.Configuration.GetValue<bool>(
        "ElasticSync:Enabled");


if (enabled)
{
    builder.Services.AddSingleton<
        AmlSearchQueueRepository>();


    builder.Services.AddSingleton<
        ElasticBulkService>();


    builder.Services.AddHostedService<
        AmlSearchWorker>();
}
else
{
    Console.WriteLine(
        "Elasticsearch synchronization is disabled.");
}


// =====================================================
// START WORKER
// =====================================================

var host = builder.Build();

await host.RunAsync();