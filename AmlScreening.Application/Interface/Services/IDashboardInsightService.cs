using AmlScreening.Application.Models.Dashboard;

namespace AmlScreening.Application.Interface.Services;

public interface IDashboardInsightService
{
    // =====================================================
    // GENERATE SMART INSIGHTS
    // =====================================================

    IReadOnlyList<DashboardInsight> GenerateInsights(
        DashboardAnalyticsResult analytics);


    // =====================================================
    // GENERATE SIMPLE DASHBOARD SUMMARY
    // =====================================================

    string GenerateSummary(
        DashboardAnalyticsResult analytics);
}