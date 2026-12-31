using AmlScreening.Application.Models;
using AmlScreening.Application.Models.Dashboard;
using AmlScreening.Domain.Entities;

namespace AmlScreening.Portal.ViewModels;

public sealed class DashboardViewModel
{
    // =====================================================
    // LOGGED-IN USER INFORMATION
    // =====================================================

    public string FullName { get; set; } = "User";

    public string Username { get; set; } = "User";

    public string RoleName { get; set; } = "User";


    // =====================================================
    // EXISTING AML PERMISSIONS
    // =====================================================

    public bool CanViewAmlRecords { get; set; }

    public bool CanViewAlerts { get; set; }

    public bool CanViewCases { get; set; }


    // =====================================================
    // EXISTING AML RECORD SUMMARY
    // =====================================================

    public AmlRecordSummary Summary { get; set; } =
        new();


    public IReadOnlyList<AmlRecord> RecentRecords
    {
        get;
        set;
    } = Array.Empty<AmlRecord>();


    // =====================================================
    // EXISTING ALERT AND CASE INFORMATION
    // =====================================================

    public int OpenAlertCount { get; set; }

    public int OpenCaseCount { get; set; }


    // =====================================================
    // DASHBOARD REPORTING FILTER
    // =====================================================

    public string SelectedPeriod { get; set; } =
        DashboardPeriods.Today;


    public DashboardFilter Filter { get; set; } =
        new();


    public DateTime Today { get; set; }


    public string PeriodName =>
        DashboardPeriods.DisplayName(SelectedPeriod);


    public string DisplayPeriod =>
        Filter.FromDate != default &&
        Filter.ToDate != default
            ? Filter.DisplayPeriod
            : string.Empty;


    // =====================================================
    // DASHBOARD ANALYTICS
    // =====================================================

    public DashboardAnalyticsResult Analytics
    {
        get;
        set;
    } = new();


    // =====================================================
    // EFFECTIVE ANALYTICS PERMISSIONS
    // =====================================================

    public bool CanViewTransactions =>
        Analytics.CanViewTransactions;


    public bool CanViewCustomerKyc =>
        Analytics.CanViewCustomerKyc;


    public bool CanReviewCustomerKyc =>
        Analytics.CanReviewCustomerKyc;


    public bool HasAnalyticsAccess =>
        Analytics.Success &&
        Analytics.Response.HasAnalyticsAccess;


    // =====================================================
    // TRANSACTION INFORMATION
    // =====================================================

    public TransactionAnalytics? Transactions =>
        Analytics.Transactions;


    public long TransactionCount =>
        Transactions?.TotalTransactions ?? 0;


    public long ReviewCount =>
        Transactions?.ReviewRequired ?? 0;


    public long PreliminaryCompleteCount =>
        Transactions?.PreliminaryComplete ?? 0;


    public long TtrMatchCount =>
        Transactions?.TtrMatched ?? 0;


    public long OfacMatchCount =>
        Transactions?.OfacMatched ?? 0;


    public decimal? TransactionGrowth =>
        Transactions?.TransactionGrowth;


    public decimal? ReviewRate =>
        Analytics.HasTransactionData
            ? Transactions?.ReviewRate
            : null;


    // =====================================================
    // CUSTOMER KYC INFORMATION
    // =====================================================

    public CustomerKycAnalytics? CustomerKyc =>
        Analytics.CustomerKyc;


    public long TotalKycScreenings =>
        CustomerKyc?.TotalKycScreenings ?? 0;


    public long KycNoMatchCount =>
        CustomerKyc?.NoMatch ?? 0;


    public long KycCompletedCount =>
        CustomerKyc?.Completed ?? 0;


    public long KycPendingCount =>
        CustomerKyc?.PendingReview ?? 0;


    public long KycProcessingCount =>
        CustomerKyc?.Processing ?? 0;


    public decimal? KycGrowth =>
        CustomerKyc?.KycGrowth;


    // =====================================================
    // CHART INFORMATION
    // =====================================================

    public IReadOnlyList<TransactionTrend>
        TransactionTrends =>
            Analytics.TransactionTrends;


    public IReadOnlyList<CustomerKycTrend>
        CustomerKycTrends =>
            Analytics.CustomerKycTrends;


    // =====================================================
    // OUTSTANDING WORKLOAD
    // =====================================================

    public PendingWorkSummary? PendingWork =>
        Analytics.PendingWork;


    public long PendingKycReview =>
        PendingWork?.PendingKycReview ?? 0;


    public long TotalPendingWork =>
        PendingWork?.TotalPendingWork ?? 0;


    public bool HasPendingWork =>
        Analytics.HasPendingWork;


    // =====================================================
    // SMART ASSISTANT
    // =====================================================

    public IReadOnlyList<DashboardInsight> Insights
    {
        get;
        set;
    } = Array.Empty<DashboardInsight>();


    public string SmartSummary { get; set; } =
        string.Empty;


    public bool HasInsights =>
        Insights.Count > 0;


    public int ImportantInsightCount =>
        Insights.Count(x =>
            x.Severity ==
                DashboardInsightSeverity.Attention ||

            x.Severity ==
                DashboardInsightSeverity.Warning);


    public IEnumerable<DashboardInsight> TopInsights =>
        Insights.Take(4);


    // =====================================================
    // REPORT GENERATION INFORMATION
    // =====================================================

    public DateTime? LastUpdatedNepal =>
        Analytics.Response.GeneratedAtNepal;


    public string LastUpdatedText =>
        LastUpdatedNepal?.ToString(
            "dd MMM yyyy, hh:mm tt")
        ?? "Unavailable";


    // =====================================================
    // VALIDATION AND ERROR INFORMATION
    // =====================================================

    public string? ErrorMessage { get; set; }

    public string? FilterError { get; set; }

    public string? AnalyticsError { get; set; }
}