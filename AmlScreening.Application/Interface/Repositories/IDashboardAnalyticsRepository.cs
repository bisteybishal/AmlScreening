using AmlScreening.Application.Models.Dashboard;

namespace AmlScreening.Application.Interface.Repositories;

public interface IDashboardAnalyticsRepository
{
    /// <summary>
    /// Retrieves dashboard analytics for the authenticated
    /// user's organization and permitted data scope.
    /// </summary>

    Task<DashboardAnalyticsResult> GetAnalyticsAsync(
        DashboardFilter filter,
        CancellationToken cancellationToken = default);
}