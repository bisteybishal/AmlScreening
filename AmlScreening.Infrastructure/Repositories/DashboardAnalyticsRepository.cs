using AmlScreening.Application.Interface;
using AmlScreening.Application.Interface.Repositories;
using AmlScreening.Application.Models.Dashboard;
using AmlScreening.Infrastructure.Persistence;
using Dapper;
using System.Data;

namespace AmlScreening.Infrastructure.Repositories;

public sealed class DashboardAnalyticsRepository : IDashboardAnalyticsRepository
{
    // =====================================================
    // DEPENDENCIES
    // =====================================================

    private readonly IDBConnectionFactory _connectionFactory;

    private readonly ICurrentUserContext _currentUser;


    // =====================================================
    // STORED PROCEDURE
    // =====================================================

    private const string GetAnalyticsProcedure ="dbo.usp_Dashboard_GetAnalytics";


    // =====================================================
    // CONSTRUCTOR
    // =====================================================

    public DashboardAnalyticsRepository(
        IDBConnectionFactory connectionFactory,
        ICurrentUserContext currentUser)
    {
        _connectionFactory = connectionFactory;
        _currentUser = currentUser;
    }


    // =====================================================
    // GET DASHBOARD ANALYTICS
    // =====================================================

    public async Task<DashboardAnalyticsResult>
        GetAnalyticsAsync(
            DashboardFilter filter,
            CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();


        // =================================================
        // 1. AUTHENTICATION VALIDATION
        // =================================================

        if (!_currentUser.IsAuthenticated)
        {
            return DashboardAnalyticsResult.Failure(
                1010,
                "Your session is unavailable. Please sign in again.");
        }


        // =================================================
        // 2. CURRENT PARTNER VALIDATION
        // =================================================

        var partnerId = _currentUser.PartnerId;

        if (partnerId <= 0)
        {
            return DashboardAnalyticsResult.Failure(
                1001,
                "Invalid partner information.");
        }


        // =================================================
        // 3. CURRENT USER VALIDATION
        // =================================================

        var userId = _currentUser.UserId;

        if (userId <= 0)
        {
            return DashboardAnalyticsResult.Failure(
                1002,
                "Invalid user information.");
        }


        // =================================================
        // 4. DATE FILTER VALIDATION
        // =================================================

        if (filter is null ||
            filter.FromDate == default ||
            filter.ToDate == default)
        {
            return DashboardAnalyticsResult.Failure(
                1004,
                "Please select a valid date range.");
        }


        var fromDate = filter.FromDate.Date;

        var toDate = filter.ToDate.Date;


        if (fromDate > toDate)
        {
            return DashboardAnalyticsResult.Failure(
                1005,
                "From date cannot be greater than to date.");
        }


        if (filter.NumberofDays > 366)
        {
            return DashboardAnalyticsResult.Failure(
                1007,
                "Please select a period of 366 days or less.");
        }


        if (fromDate < new DateTime(1900, 1, 1))
        {
            return DashboardAnalyticsResult.Failure(
                1008,
                "Invalid reporting date.");
        }


        // =================================================
        // 5. RETRIEVE EXISTING USER PERMISSIONS
        // =================================================

        var canViewTransactions =
            _currentUser.HasPermission(
                AppPermissions.Transactions.View);


        var canViewCustomerKyc =
            _currentUser.HasPermission(
                AppPermissions.CustomerKyc.View);


        var canReviewCustomerKyc =
            _currentUser.HasPermission(
                AppPermissions.CustomerKyc.Review);


        // =================================================
        // 6. CHECK DASHBOARD ANALYTICS ACCESS
        // =================================================

        if (!canViewTransactions &&
            !canViewCustomerKyc &&
            !canReviewCustomerKyc)
        {
            return DashboardAnalyticsResult.Failure(
                1009,
                "No screening analytics are available for your permissions.");
        }


        // =================================================
        // 7. PREPARE STORED PROCEDURE PARAMETERS
        // =================================================

        var parameters = new DynamicParameters();


        parameters.Add(
            "@PartnerId",
            partnerId,
            DbType.Int32);


        parameters.Add(
            "@UserId",
            userId,
            DbType.Int64);


        parameters.Add(
            "@FromDate",
            fromDate,
            DbType.Date);


        parameters.Add(
            "@ToDate",
            toDate,
            DbType.Date);


        parameters.Add(
            "@CanViewTransactions",
            canViewTransactions,
            DbType.Boolean);


        parameters.Add(
            "@CanViewCustomerKyc",
            canViewCustomerKyc,
            DbType.Boolean);


        parameters.Add(
            "@CanReviewCustomerKyc",
            canReviewCustomerKyc,
            DbType.Boolean);


        // =================================================
        // 8. CREATE DATABASE CONNECTION
        // =================================================

        await using var connection =
            _connectionFactory.CreateConnection();


        // =================================================
        // 9. PREPARE COMMAND
        // =================================================

        var command = new CommandDefinition(
            commandText: GetAnalyticsProcedure,
            parameters: parameters,
            commandType: CommandType.StoredProcedure,
            commandTimeout: 30,
            cancellationToken: cancellationToken);


        // =================================================
        // 10. EXECUTE STORED PROCEDURE
        // =================================================

        using var results =
            await connection.QueryMultipleAsync(command);


        // =================================================
        // 11. RESULT SET 1
        // PROCEDURE RESPONSE
        // =================================================

        var response =
            await results.ReadSingleAsync<DashboardResponse>();


        // =================================================
        // 12. HANDLE SQL VALIDATION FAILURE
        // =================================================

        if (!response.Success)
        {
            return new DashboardAnalyticsResult
            {
                Response = response
            };
        }


        // =================================================
        // 13. EFFECTIVE PERMISSION VALIDATION
        // =================================================

        if (response.CanViewTransactions &&
            !canViewTransactions)
        {
            return DashboardAnalyticsResult.Failure(
                1003,
                "Your dashboard permissions could not be verified.");
        }


        if (response.CanViewCustomerKyc &&
            !canViewCustomerKyc)
        {
            return DashboardAnalyticsResult.Failure(
                1003,
                "Your dashboard permissions could not be verified.");
        }


        if (response.CanReviewCustomerKyc &&
            !canReviewCustomerKyc)
        {
            return DashboardAnalyticsResult.Failure(
                1003,
                "Your dashboard permissions could not be verified.");
        }


        if (!response.HasAnalyticsAccess)
        {
            return DashboardAnalyticsResult.Failure(
                1009,
                "No screening analytics are available for your permissions.");
        }


        // =================================================
        // 14. RESULT SET 2
        // TRANSACTION SUMMARY
        // =================================================

        var transactionSummary =
            await results
                .ReadSingleOrDefaultAsync<TransactionAnalytics>();


        // =================================================
        // 15. RESULT SET 3
        // CUSTOMER KYC SUMMARY
        // =================================================

        var customerKycSummary =
            await results
                .ReadSingleOrDefaultAsync<CustomerKycAnalytics>();


        // =================================================
        // 16. RESULT SET 4
        // TRANSACTION DAILY TREND
        // =================================================

        var transactionTrends =
            (await results.ReadAsync<TransactionTrend>())
            .AsList();


        // =================================================
        // 17. RESULT SET 5
        // CUSTOMER KYC DAILY TREND
        // =================================================

        var customerKycTrends =
            (await results.ReadAsync<CustomerKycTrend>())
            .AsList();


        // =================================================
        // 18. RESULT SET 6
        // PENDING WORK SUMMARY
        // =================================================

        var pendingWork =
            await results
                .ReadSingleOrDefaultAsync<PendingWorkSummary>();


        // =================================================
        // 19. VERIFY REQUIRED RESULT SETS
        // =================================================

        if (response.CanViewTransactions &&
            transactionSummary is null)
        {
            return DashboardAnalyticsResult.Failure(
                1011,
                "Transaction analytics could not be loaded.");
        }


        if (response.CanViewKycAnalytics &&
            customerKycSummary is null)
        {
            return DashboardAnalyticsResult.Failure(
                1012,
                "Customer KYC analytics could not be loaded.");
        }


        if (response.CanReviewCustomerKyc &&
            pendingWork is null)
        {
            return DashboardAnalyticsResult.Failure(
                1013,
                "Pending work information could not be loaded.");
        }


        // =================================================
        // 20. RETURN AUTHORIZED DASHBOARD INFORMATION
        // =================================================

        return new DashboardAnalyticsResult
        {
            Response = response,

            Transactions =
                response.CanViewTransactions
                    ? transactionSummary
                    : null,

            CustomerKyc =
                response.CanViewKycAnalytics
                    ? customerKycSummary
                    : null,

            TransactionTrends =
                response.CanViewTransactions
                    ? transactionTrends
                    : Array.Empty<TransactionTrend>(),

            CustomerKycTrends =
                response.CanViewKycAnalytics
                    ? customerKycTrends
                    : Array.Empty<CustomerKycTrend>(),

            PendingWork =
                response.CanReviewCustomerKyc
                    ? pendingWork
                    : null
        };
    }
}