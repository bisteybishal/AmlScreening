namespace AmlScreening.Application.Models.Dashboard;

public sealed class CustomerKycAnalytics
{
    // =====================================================
    // KYC SCREENING SUMMARY
    // =====================================================

    public long TotalKycScreenings { get; set; }

    public long NoMatch { get; set; }

    public long Completed { get; set; }

    public long PendingReview { get; set; }

    public long Processing { get; set; }

    public long OtherStatus { get; set; }


    // =====================================================
    // PREVIOUS PERIOD
    // =====================================================

    public long PreviousKycScreenings { get; set; }

    public decimal? KycGrowth { get; set; }


    // =====================================================
    // CALCULATED PROPERTIES
    // =====================================================

    public bool HasData =>
        TotalKycScreenings > 0;


    public bool HasPreviousData =>
        PreviousKycScreenings > 0;


    public long ScreeningDifference =>
        TotalKycScreenings - PreviousKycScreenings;


    // =====================================================
    // KYC PERFORMANCE PERCENTAGES
    // =====================================================

    public decimal? NoMatchRate =>
        CalculatePercentage(
            NoMatch,
            TotalKycScreenings);


    public decimal? CompletedRate =>
        CalculatePercentage(
            Completed,
            TotalKycScreenings);


    public decimal? PendingReviewRate =>
        CalculatePercentage(
            PendingReview,
            TotalKycScreenings);


    public decimal? ProcessingRate =>
        CalculatePercentage(
            Processing,
            TotalKycScreenings);


    public decimal? OtherStatusRate =>
        CalculatePercentage(
            OtherStatus,
            TotalKycScreenings);


    // =====================================================
    // HELPER METHOD
    // =====================================================

    private static decimal? CalculatePercentage(
        long count,
        long total)
    {
        if (total <= 0)
        {
            return null;
        }

        return Math.Round(
            count * 100m / total,
            2,
            MidpointRounding.AwayFromZero);
    }
}