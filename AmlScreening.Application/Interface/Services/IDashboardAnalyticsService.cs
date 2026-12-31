using AmlScreening.Application.Models.Dashboard;
using System;
using System.Collections.Generic;
using System.Text;

namespace AmlScreening.Application.Interface.Services
{
    public interface IDashboardAnalyticsService
    {
        DateTime GetToday();
        DashboardFilter BuildFilter(string? period, DateTime? fromDate = null, DateTime? toDate = null);
        string? ValidateFilter(string? period, DashboardFilter filter);
        Task<DashboardAnalyticsResult> GetAnalyticsAsync(DashboardFilter filter, CancellationToken cancellationToken);
    }
}
