namespace AmlScreening.Application.Models.Dashboard;

public static class DashboardPeriods
{
    public const string Today =
        "TODAY";

    public const string Yesterday =
        "YESTERDAY";

    public const string Last7Days =
        "LAST_7_DAYS";

    public const string Last30Days =
        "LAST_30_DAYS";

    public const string ThisMonth =
        "THIS_MONTH";

    public const string PreviousMonth =
        "PREVIOUS_MONTH";

    public const string Custom =
        "CUSTOM";


    // =====================================================
    // NORMALIZE PERIOD
    // =====================================================

    public static string Normalize(string? period)
    {
        return string.IsNullOrWhiteSpace(period)
            ? Today
            : period.Trim().ToUpperInvariant();
    }


    // =====================================================
    // VALIDATE PERIOD
    // =====================================================

    public static bool IsValid(string? period)
    {
        return Normalize(period) is
            Today or
            Yesterday or
            Last7Days or
            Last30Days or
            ThisMonth or
            PreviousMonth or
            Custom;
    }


    // =====================================================
    // USER-FRIENDLY DISPLAY NAME
    // =====================================================

    public static string DisplayName(string? period)
    {
        return Normalize(period) switch
        {
            Today => "Today",

            Yesterday => "Yesterday",

            Last7Days => "Last 7 Days",

            Last30Days => "Last 30 Days",

            ThisMonth => "This Month",

            PreviousMonth => "Previous Month",

            Custom => "Custom Date Range",

            _ => "Selected Period"
        };
    }
}