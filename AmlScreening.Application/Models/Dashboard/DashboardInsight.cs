namespace AmlScreening.Application.Models.Dashboard;


// =========================================================
// INSIGHT SEVERITY
// =========================================================

public enum DashboardInsightSeverity
{
    Information = 1,

    Success = 2,

    Warning = 3,

    Attention = 4
}


// =========================================================
// INSIGHT CATEGORY
// =========================================================

public enum DashboardInsightCategory
{
    General = 1,

    Transaction = 2,

    CustomerKyc = 3,

    Screening = 4,

    PendingWork = 5,

    Performance = 6
}


// =========================================================
// SMART ASSISTANT INSIGHT
// =========================================================

public sealed class DashboardInsight
{
    public string Code { get; set; } =
        string.Empty;


    public string Title { get; set; } =
        string.Empty;


    public string Description { get; set; } =
        string.Empty;


    public DashboardInsightSeverity Severity
    {
        get;
        set;
    } = DashboardInsightSeverity.Information;


    public DashboardInsightCategory Category
    {
        get;
        set;
    } = DashboardInsightCategory.General;


    // Lower value = higher display priority

    public int Priority { get; set; } = 100;


    // =====================================================
    // OPTIONAL NAVIGATION
    // =====================================================

    public string? ActionText { get; set; }

    public string? ControllerName { get; set; }

    public string? ActionName { get; set; }


    public bool HasAction =>
        !string.IsNullOrWhiteSpace(ActionText) &&
        !string.IsNullOrWhiteSpace(ControllerName) &&
        !string.IsNullOrWhiteSpace(ActionName);


    // =====================================================
    // DISPLAY ICON
    // =====================================================

    public string Icon => Severity switch
    {
        DashboardInsightSeverity.Attention =>
            "bi-exclamation-octagon",

        DashboardInsightSeverity.Warning =>
            "bi-exclamation-triangle",

        DashboardInsightSeverity.Success =>
            "bi-check-circle",

        _ =>
            "bi-info-circle"
    };


    // =====================================================
    // DISPLAY STYLE
    // =====================================================

    public string Style => Severity switch
    {
        DashboardInsightSeverity.Attention =>
            "attention",

        DashboardInsightSeverity.Warning =>
            "warning",

        DashboardInsightSeverity.Success =>
            "success",

        _ =>
            "information"
    };
}