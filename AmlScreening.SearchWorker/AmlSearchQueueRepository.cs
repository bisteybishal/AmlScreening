using Dapper;
using Microsoft.Data.SqlClient;
using System.Data;

namespace AmlScreening.SearchWorker;

public sealed class AmlSearchQueueRepository
{
    private readonly string _connectionString;

    public AmlSearchQueueRepository(
        IConfiguration configuration)
    {
        _connectionString =
            configuration.GetConnectionString("AMLDatabase")
            ?? throw new InvalidOperationException(
                "AMLDatabase connection string is missing.");

        if (string.IsNullOrWhiteSpace(_connectionString))
        {
            throw new InvalidOperationException(
                "AMLDatabase connection string is empty.");
        }
    }


    public async Task<SqlConnection> OpenAsync(
        CancellationToken cancellationToken)
    {
        var connection =
            new SqlConnection(_connectionString);

        try
        {
            await connection.OpenAsync(
                cancellationToken);

            return connection;
        }
        catch
        {
            await connection.DisposeAsync();

            throw;
        }
    }


    public async Task<bool> TryAcquireLockAsync(
        SqlConnection connection,
        CancellationToken cancellationToken)
    {
        const string sql = """
            DECLARE @Result INT;

            EXEC @Result = sys.sp_getapplock
                @Resource = N'AML.Elasticsearch.PrivateSync',
                @LockMode = 'Exclusive',
                @LockOwner = 'Session',
                @LockTimeout = 0;

            SELECT @Result;
            """;

        var command = new CommandDefinition(
            sql,
            cancellationToken: cancellationToken);

        var result =
            await connection.ExecuteScalarAsync<int>(
                command);

        return result >= 0;
    }


    public async Task ReleaseLockAsync(
        SqlConnection connection)
    {
        const string sql = """
            EXEC sys.sp_releaseapplock
                @Resource = N'AML.Elasticsearch.PrivateSync',
                @LockOwner = 'Session';
            """;

        await connection.ExecuteAsync(
            new CommandDefinition(
                sql,
                commandTimeout: 5));
    }


    public async Task<IReadOnlyList<AmlSearchQueueItem>>
        ReadBatchAsync(
            SqlConnection connection,
            int batchSize,
            CancellationToken cancellationToken)
    {
        var command = new CommandDefinition(

            commandText:
                "dbo.usp_AmlSearch_ReadBatch",

            parameters: new
            {
                BatchSize = batchSize
            },

            commandType:
                CommandType.StoredProcedure,

            commandTimeout: 30,

            cancellationToken:
                cancellationToken);


        var records =
            await connection.QueryAsync<AmlSearchQueueItem>(
                command);

        return records.ToList();
    }


    public async Task CompleteAsync(
        SqlConnection connection,
        IReadOnlyCollection<long> eventIds,
        CancellationToken cancellationToken)
    {
        if (eventIds.Count == 0)
        {
            return;
        }


        const string sql = """
            DELETE FROM dbo.AmlSearchOutbox
            WHERE EventId IN @EventIds;
            """;


        var command = new CommandDefinition(

            commandText: sql,

            parameters: new
            {
                EventIds = eventIds.ToArray()
            },

            commandTimeout: 30,

            cancellationToken: cancellationToken);


        await connection.ExecuteAsync(command);
    }
}