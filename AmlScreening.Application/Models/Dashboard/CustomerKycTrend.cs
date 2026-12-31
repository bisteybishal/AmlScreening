namespace AmlScreening.Application.Models.Dashboard;

public sealed class CustomerKycTrend
{
    // =====================================================
    // REPORTING DATE
    // =====================================================

    public DateTime ReportDate { get; set; }


    // =====================================================
    // DAILY KYC INFORMATION
    // =====================================================

    public long TotalKycScreenings { get; set; }

    public long NoMatch { get; set; }

    public long Completed { get; set; }

    public long PendingReview { get; set; }

    public long Processing { get; set; }


    // =====================================================
    // CHART LABELS
    // =====================================================

    public string DateLabel =>
        ReportDate.ToString("dd MMM");


    public string FullDateLabel =>
        ReportDate.ToString("dd MMM yyyy");


    public string DayName =>
        ReportDate.ToString("ddd");


    // =====================================================
    // DAILY KYC REVIEW RATE
    // =====================================================

    public decimal? PendingReviewRate =>
        TotalKycScreenings > 0
            ? Math.Round(
                PendingReview * 100m / TotalKycScreenings,
                2,
                MidpointRounding.AwayFromZero)
            : null;
}