using Microsoft.Extensions.Options;
using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;

namespace AmlScreening.SearchWorker
{
    public sealed class AmlSearchWorker : BackgroundService
    {
        private readonly AmlSearchQueueRepository _repository;
        private readonly ElasticBulkService _elasticService;
        private readonly ElasticSyncOptions _options;
        private readonly ILogger<AmlSearchWorker> _logger;
        public AmlSearchWorker(AmlSearchQueueRepository repository,ElasticBulkService elasticService, IOptions<ElasticSyncOptions> options, ILogger<AmlSearchWorker> logger)
        {
            _repository = repository;
            _elasticService = elasticService;
            _options = options.Value;
            _logger = logger;
        }
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("AML Elasticsearch synchronization started.");
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var processed = await ProcessBatchAsync(stoppingToken);
                    if (processed == 0)
                    {
                        await Task.Delay(TimeSpan.FromSeconds(_options.PollIntervalSeconds), stoppingToken);
                    }
                }

                catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "AML Search Synchronization Failed.");
                    await Task.Delay(TimeSpan.FromSeconds(_options.FailureIntervalSeconds), stoppingToken);

                }

            }
            _logger.LogInformation("AML Elasticsearch synchronization stopped.");
        }
        private async Task<int> ProcessBatchAsync(CancellationToken cancellationToken)
        {
            await using var connection = await _repository.OpenAsync(cancellationToken);
            var acquired = await _repository.TryAcquireLockAsync(connection, cancellationToken);
            if (!acquired)
            {
                return 0;
            }
            try
            {
                var pending = await _repository.ReadBatchAsync(connection, _options.BatchSize, cancellationToken);
                if (pending.Count == 0)
                {
                    return 0;
                }
                var latestRecords = pending.GroupBy(x => x.DocumentId).Select(g => g.OrderByDescending(x => x.EventId).First()).ToList();
                var successfulDocuments = await _elasticService.SynchronizeAsync(latestRecords, cancellationToken);
                var successfulEventIds = pending.Where(x => successfulDocuments.Contains(x.DocumentId)).Select(x => x.EventId).ToArray();
                if (successfulEventIds.Length > 0)
                {
                    await _repository.CompleteAsync(connection, successfulEventIds, cancellationToken);
                }
                _logger.LogInformation("AML Synchronization processed {Completed} of{Total} events.", successfulEventIds.Length, pending.Count);
                if (successfulEventIds.Length != pending.Count)
                {
                    throw new InvalidOperationException(
                        "Some Elasticsearch operations failed. " +
                        "Unsuccessful events remain queued.");
                }


                return successfulEventIds.Length;

            }
            finally
            {
                if (connection.State ==
                    System.Data.ConnectionState.Open)
                {
                    try
                    {
                        await _repository.ReleaseLockAsync(
                            connection);
                    }
                    catch (Exception exception)
                    {
                        Microsoft.Data.SqlClient.SqlConnection
                            .ClearPool(connection);

                        _logger.LogWarning(
                            exception,
                            "Could not release synchronization lock.");
                    }
                }
            }

        }
    }
}
