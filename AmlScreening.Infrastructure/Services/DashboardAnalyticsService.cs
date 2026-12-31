using AmlScreening.Application.Interface;
using AmlScreening.Application.Interface.Repositories;
using AmlScreening.Application.Interface.Services;
using AmlScreening.Application.Models.Dashboard;
using System;
using System.Collections.Generic;
using System.Text;

namespace AmlScreening.Infrastructure.Services
{
    public sealed class DashboardAnalyticsService : IDashboardAnalyticsService
    {
        private readonly IDashboardAnalyticsRepository _repository;
        private readonly ICurrentUserContext _currentUser;

        public DashboardAnalyticsService(IDashboardAnalyticsRepository repository, ICurrentUserContext currentUser)
        {
            _repository = repository;
            _currentUser = currentUser;
        }
        public DateTime GetToday()
        {
            return DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromMinutes(345)).Date;
        }
        public DashboardFilter BuildFilter(string? period, DateTime? fromDate, DateTime? toDate)
        {
            var selectedPeriod = DashboardPeriods.Normalize(period);
            var today = GetToday();
            var firstdayofMonth = new DateTime(today.Year, today.Month, 1);
            return selectedPeriod switch
            {
                DashboardPeriods.Today => new DashboardFilter
                {
                    FromDate = today,
                    ToDate = today
                },
                DashboardPeriods.Yesterday => new DashboardFilter
                {
                    FromDate = today.AddDays(-1),
                    ToDate = today.AddDays(-1)
                },
                DashboardPeriods.Last7Days => new DashboardFilter
                {
                    FromDate = today.AddDays(-6),
                    ToDate = today
                },
                DashboardPeriods.Last30Days => new DashboardFilter
                {
                    FromDate = today.AddDays(-29),
                    ToDate = today
                },
                DashboardPeriods.ThisMonth => new DashboardFilter
                {
                    FromDate = firstdayofMonth,
                    ToDate = today
                },
                DashboardPeriods.PreviousMonth => new DashboardFilter
                {
                    FromDate = firstdayofMonth.AddMonths(-1),
                    ToDate = firstdayofMonth.AddDays(-1)
                },
                DashboardPeriods.Custom => new DashboardFilter
                {
                    FromDate = fromDate?.Date ?? default,
                    ToDate = toDate?.Date ?? default
                },
                _ => new DashboardFilter()


            };
        }

        public string? ValidateFilter(string? period, DashboardFilter filter)
        {
            if (!DashboardPeriods.IsValid(period))
            {
                return "Please select a valid reporting period.";
            }
            // VALIDATE EMPTY DATES

            if (filter is null ||
                filter.FromDate == default ||
                filter.ToDate == default)
            {
                return "Please select both From Date and To Date.";
            }


            if (filter.FromDate.Date > filter.ToDate.Date)
            {
                return "The start date cannot be later than the end date.";
            }


            if (filter.ToDate.Date > GetToday())
            {
                return "Future dates are not allowed.";
            }


            if (filter.FromDate.Date <
                new DateTime(1900, 1, 1))
            {
                return "Please select a valid reporting date.";
            }


            // Existing DashboardFilter uses NumberofDays

            if (filter.NumberofDays > 366)
            {
                return "Please select a period of 366 days or less.";
            }


            return null;
        }
        // LOAD DASHBOARD ANALYTICS
        public async Task<DashboardAnalyticsResult> GetAnalyticsAsync(DashboardFilter filter,CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();


            // AUTHENTICATION

            if (!_currentUser.IsAuthenticated)
            {
                return DashboardAnalyticsResult.Failure(
                    1010,
                    "Your session is unavailable. Please sign in again.");
            }


            // PARTNER VALIDATION

            if (_currentUser.PartnerId <= 0)
            {
                return DashboardAnalyticsResult.Failure(
                    1001,
                    "Invalid partner information.");
            }


            // USER VALIDATION

            if (_currentUser.UserId <= 0)
            {
                return DashboardAnalyticsResult.Failure(
                    1002,
                    "Invalid user information.");
            }


            // DATE VALIDATION

            var validationError =
                ValidateFilter(
                    DashboardPeriods.Custom,
                    filter);


            if (!string.IsNullOrWhiteSpace(validationError))
            {
                return DashboardAnalyticsResult.Failure(
                    1004,
                    validationError);
            }


            // VERIFY EXISTING MENU PERMISSIONS

            var canViewTransactions =
                _currentUser.HasPermission(
                    AppPermissions.Transactions.View);


            var canViewCustomerKyc =
                _currentUser.HasPermission(
                    AppPermissions.CustomerKyc.View);


            var canReviewCustomerKyc =
                _currentUser.HasPermission(
                    AppPermissions.CustomerKyc.Review);


            if (!canViewTransactions &&
                !canViewCustomerKyc &&
                !canReviewCustomerKyc)
            {
                return DashboardAnalyticsResult.Failure(
                    1009,
                    "No screening analytics are available for your permissions.");
            }


            // LOAD ANALYTICS FROM EXISTING REPOSITORY

            var result =
                await _repository.GetAnalyticsAsync(
                    filter,
                    cancellationToken);


            if (!result.Success)
            {
                return result;
            }


            // VERIFY REPORTING PERIOD RETURNED BY SQL

            if (result.Response.FromDate?.Date !=
                    filter.FromDate.Date ||

                result.Response.ToDate?.Date !=
                    filter.ToDate.Date)
            {
                return DashboardAnalyticsResult.Failure(
                    1014,
                    "The reporting period could not be verified.");
            }


            // VERIFY TRANSACTION TREND

            if (result.CanViewTransactions &&
                result.TransactionTrends.Count !=
                    filter.NumberofDays)
            {
                return DashboardAnalyticsResult.Failure(
                    1015,
                    "Transaction trend information is incomplete.");
            }


            // VERIFY KYC TREND

            if (result.CanViewCustomerKyc &&
                result.CustomerKycTrends.Count !=
                    filter.NumberofDays)
            {
                return DashboardAnalyticsResult.Failure(
                    1016,
                    "Customer KYC trend information is incomplete.");
            }


            return result;
        }
    }

}

