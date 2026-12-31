namespace AmlScreening.Application.Models.Dashboard;

public sealed class TransactionTrend
{
    // =====================================================
    // REPORTING DATE
    // =====================================================

    public DateTime ReportDate { get; set; }


    // =====================================================
    // DAILY TRANSACTION INFORMATION
    // =====================================================

    public long TotalTransactions { get; set; }

    public long PreliminaryComplete { get; set; }

    public long ReviewRequired { get; set; }

    public long TtrMatched { get; set; }

    public long OfacMatched { get; set; }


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
    // DAILY REVIEW RATE
    // =====================================================

    public decimal? ReviewRate =>
        TotalTransactions > 0
            ? Math.Round(
                ReviewRequired * 100m / TotalTransactions,
                2,
                MidpointRounding.AwayFromZero)
            : null;
}