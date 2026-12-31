namespace AmlScreening.Application.Models.Dashboard;

public sealed class PendingWorkSummary
{
    // =====================================================
    // OUTSTANDING KYC REVIEW
    // =====================================================

    public long PendingKycReview { get; set; }


    // =====================================================
    // CALCULATED PROPERTIES
    // =====================================================

    public long TotalPendingWork =>
        PendingKycReview;


    public bool HasPendingWork =>
        TotalPendingWork > 0;
}