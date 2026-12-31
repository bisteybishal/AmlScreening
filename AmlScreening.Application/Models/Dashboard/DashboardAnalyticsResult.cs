namespace AmlScreening.Application.Models.Dashboard;

public sealed class DashboardAnalyticsResult
{
    // =====================================================
    // RESULT SET 1
    // PROCEDURE RESPONSE
    // =====================================================

    public DashboardResponse Response { get; set; } =
        new();


    // =====================================================
    // RESULT SET 2
    // TRANSACTION SUMMARY
    // =====================================================

    public TransactionAnalytics? Transactions { get; set; }


    // =====================================================
    // RESULT SET 3
    // CUSTOMER KYC SUMMARY
    // =====================================================

    public CustomerKycAnalytics? CustomerKyc { get; set; }


    // =====================================================
    // RESULT SET 4
    // TRANSACTION DAILY TREND
    // =====================================================

    public IReadOnlyList<TransactionTrend> TransactionTrends
    {
        get;
        set;
    } = Array.Empty<TransactionTrend>();


    // =====================================================
    // RESULT SET 5
    // CUSTOMER KYC DAILY TREND
    // =====================================================

    public IReadOnlyList<CustomerKycTrend> CustomerKycTrends
    {
        get;
        set;
    } = Array.Empty<CustomerKycTrend>();


    // =====================================================
    // RESULT SET 6
    // PENDING WORK
    // =====================================================

    public PendingWorkSummary? PendingWork { get; set; }


    // =====================================================
    // RESPONSE HELPERS
    // =====================================================

    public bool Success =>
        Response.Success;


    public int ResponseCode =>
        Response.ResponseCode;


    public string Message =>
        Response.Message;


    // =====================================================
    // PERMISSION HELPERS
    // =====================================================

    public bool CanViewTransactions =>
        Success &&
        Response.CanViewTransactions &&
        Transactions is not null;


    public bool CanViewCustomerKyc =>
        Success &&
        Response.CanViewKycAnalytics &&
        CustomerKyc is not null;


    public bool CanReviewCustomerKyc =>
        Success &&
        Response.CanReviewCustomerKyc &&
        PendingWork is not null;


    // =====================================================
    // DATA AVAILABILITY
    // =====================================================

    public bool HasTransactionData =>
        CanViewTransactions &&
        Transactions?.TotalTransactions > 0;


    public bool HasCustomerKycData =>
        CanViewCustomerKyc &&
        CustomerKyc?.TotalKycScreenings > 0;


    public bool HasPendingWork =>
        CanReviewCustomerKyc &&
        PendingWork?.HasPendingWork == true;


    public bool HasAnyData =>
        HasTransactionData ||
        HasCustomerKycData ||
        HasPendingWork;


    // =====================================================
    // FAILURE RESPONSE
    // =====================================================

    public static DashboardAnalyticsResult Failure(
        int responseCode,
        string message)
    {
        return new DashboardAnalyticsResult
        {
            Response = new DashboardResponse
            {
                Success = false,
                ResponseCode = responseCode,
                Message = message
            }
        };
    }
}