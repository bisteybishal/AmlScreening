namespace AmlScreening.Application.Models.Dashboard;

public sealed class TransactionAnalytics
{
    // =====================================================
    // TRANSACTION SUMMARY
    // =====================================================

    public long TotalTransactions { get; set; }

    public long PreliminaryComplete { get; set; }

    public long ReviewRequired { get; set; }

    public long OtherScreeningStatus { get; set; }


    // =====================================================
    // SCREENING MATCH INFORMATION
    // =====================================================

    public long TtrMatched { get; set; }

    public long OfacMatched { get; set; }

    public long BothMatched { get; set; }


    // =====================================================
    // CURRENT PERIOD PERFORMANCE
    // =====================================================

    public decimal ReviewRate { get; set; }


    // =====================================================
    // PREVIOUS PERIOD PERFORMANCE
    // =====================================================

    public long PreviousTransactions { get; set; }

    public long PreviousReviewRequired { get; set; }

    public decimal PreviousReviewRate { get; set; }

    public decimal? TransactionGrowth { get; set; }


    // =====================================================
    // CALCULATED PROPERTIES
    // =====================================================

    public bool HasData =>
        TotalTransactions > 0;


    public bool HasPreviousData =>
        PreviousTransactions > 0;


    public long TransactionDifference =>
        TotalTransactions - PreviousTransactions;


    public long ReviewDifference =>
        ReviewRequired - PreviousReviewRequired;


    public decimal? ReviewRateDifference =>
        HasData && HasPreviousData
            ? ReviewRate - PreviousReviewRate
            : null;


    // =====================================================
    // MATCH DISTRIBUTION
    // =====================================================

    public long TtrOnly =>
        TtrMatched - BothMatched;


    public long OfacOnly =>
        OfacMatched - BothMatched;


    public long TotalMatchedTransactions =>
        TtrMatched + (OfacMatched - BothMatched);


    // =====================================================
    // PERCENTAGES
    // =====================================================

    public decimal? PreliminaryCompleteRate =>
        CalculatePercentage(
            PreliminaryComplete,
            TotalTransactions);


    public decimal? TtrMatchRate =>
        CalculatePercentage(
            TtrMatched,
            TotalTransactions);


    public decimal? OfacMatchRate =>
        CalculatePercentage(
            OfacMatched,
            TotalTransactions);


    public decimal? TotalMatchRate =>
        CalculatePercentage(
            TotalMatchedTransactions,
            TotalTransactions);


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