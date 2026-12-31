using AmlScreening.Application.Interface;
using AmlScreening.Application.Interface.Repositories;
using AmlScreening.Application.Interface.Services;
using AmlScreening.Application.Models.Dashboard;
using AmlScreening.Portal.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AmlScreening.Portal.Controllers;

[Authorize]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class DashboardController : Controller
{
    // =====================================================
    // DEPENDENCIES
    // =====================================================

    private readonly IAmlRecordRepository
        _amlRecordRepository;

    private readonly IComplianceDashboardRepository
        _complianceDashboardRepository;

    private readonly IDashboardAnalyticsService
        _analyticsService;

    private readonly IDashboardInsightService
        _insightService;

    private readonly ICurrentUserContext
        _currentUser;

    private readonly IErrorLogService
        _errorLogService;


    // =====================================================
    // CONSTRUCTOR
    // =====================================================

    public DashboardController(
        IAmlRecordRepository amlRecordRepository,
        IComplianceDashboardRepository complianceDashboardRepository,
        IDashboardAnalyticsService analyticsService,
        IDashboardInsightService insightService,
        ICurrentUserContext currentUser,
        IErrorLogService errorLogService)
    {
        _amlRecordRepository = amlRecordRepository;

        _complianceDashboardRepository =
            complianceDashboardRepository;

        _analyticsService = analyticsService;

        _insightService = insightService;

        _currentUser = currentUser;

        _errorLogService = errorLogService;
    }


    // =====================================================
    // DASHBOARD
    // =====================================================

    [HttpGet]
    public async Task<IActionResult> Index(
        string? period = DashboardPeriods.Today,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        CancellationToken cancellationToken = default)
    {
        // AUTHENTICATION

        if (!_currentUser.IsAuthenticated)
        {
            return Challenge();
        }


        // PARTNER VALIDATION

        if (_currentUser.PartnerId <= 0 ||
            _currentUser.UserId <= 0)
        {
            return Forbid();
        }


        // CREATE DASHBOARD MODEL

        var model = CreateDashboardModel();


        // REPORTING PERIOD

        model.SelectedPeriod =
            DashboardPeriods.Normalize(period);


        model.Filter =
            _analyticsService.BuildFilter(
                model.SelectedPeriod,
                fromDate,
                toDate);


        // DATE VALIDATION

        if (!ModelState.IsValid)
        {
            model.FilterError =
                "Please enter valid reporting dates.";
        }
        else
        {
            model.FilterError =
                _analyticsService.ValidateFilter(
                    model.SelectedPeriod,
                    model.Filter);
        }


        // TRANSACTION AND KYC ANALYTICS

        if (string.IsNullOrWhiteSpace(model.FilterError))
        {
            await LoadAnalyticsAsync(
                model,
                cancellationToken);
        }


        // AML REFERENCE INFORMATION

        if (model.CanViewAmlRecords)
        {
            await LoadAmlRecordsAsync(
                model,
                cancellationToken);
        }


        // EXISTING ALERTS AND CASES

        if (model.CanViewAlerts ||
            model.CanViewCases)
        {
            await LoadWorkflowSummaryAsync(
                model,
                cancellationToken);
        }


        return View(model);
    }


    // =====================================================
    // CREATE DASHBOARD MODEL
    // =====================================================

    private DashboardViewModel CreateDashboardModel()
    {
        return new DashboardViewModel
        {
            FullName =
                User.FindFirst("FullName")?.Value
                ?? User.Identity?.Name
                ?? "User",


            Username =
                User.FindFirst("Username")?.Value
                ?? User.Identity?.Name
                ?? "User",


            RoleName =
                string.Join(
                    ", ",
                    User.FindAll(ClaimTypes.Role)
                        .Select(x => x.Value)
                        .Distinct(
                            StringComparer.OrdinalIgnoreCase)),


            Today = _analyticsService.GetToday(),


            CanViewAmlRecords =
                _currentUser.HasPermission(
                    AppPermissions.Aml.View),


            CanViewAlerts =
                _currentUser.HasPermission(
                    AppPermissions.Alerts.View),


            CanViewCases =
                _currentUser.HasPermission(
                    AppPermissions.Cases.View)
        };
    }


    // =====================================================
    // LOAD DASHBOARD ANALYTICS
    // =====================================================

    private async Task LoadAnalyticsAsync(
        DashboardViewModel model,
        CancellationToken cancellationToken)
    {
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
            return;
        }


        try
        {
            var analytics =
                await _analyticsService.GetAnalyticsAsync(
                    model.Filter,
                    cancellationToken);


            if (!analytics.Success)
            {
                if (analytics.ResponseCode == 1009)
                {
                    return;
                }


                model.AnalyticsError =
                    analytics.Message;


                return;
            }


            // AUTHORIZED DASHBOARD DATA

            model.Analytics = analytics;


            // SMART ASSISTANT

            await GenerateSmartInsightsAsync(
                model,
                analytics);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            model.AnalyticsError =
                await LogDashboardErrorAsync(
                    ex,
                    nameof(LoadAnalyticsAsync),
                    "Dashboard analytics could not be loaded.");
        }
    }


    // =====================================================
    // SMART ASSISTANT
    // =====================================================

    private async Task GenerateSmartInsightsAsync(
        DashboardViewModel model,
        DashboardAnalyticsResult analytics)
    {
        try
        {
            model.Insights =
                _insightService.GenerateInsights(
                    analytics);


            model.SmartSummary =
                _insightService.GenerateSummary(
                    analytics);
        }
        catch (Exception ex)
        {
            model.Insights =
                Array.Empty<DashboardInsight>();


            model.SmartSummary =
                await LogDashboardErrorAsync(
                    ex,
                    nameof(GenerateSmartInsightsAsync),
                    "Smart insights are temporarily unavailable. " +
                    "Your dashboard statistics remain available.");
        }
    }


    // =====================================================
    // AML RECORD SUMMARY
    // =====================================================

    private async Task LoadAmlRecordsAsync(
        DashboardViewModel model,
        CancellationToken cancellationToken)
    {
        try
        {
            model.Summary =
                await _amlRecordRepository
                    .GetSummaryAsync(
                        cancellationToken);


            model.RecentRecords =
                await _amlRecordRepository
                    .GetRecentAsync(
                        5,
                        cancellationToken);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            model.CanViewAmlRecords = false;


            var message =
                await LogDashboardErrorAsync(
                    ex,
                    nameof(LoadAmlRecordsAsync),
                    "AML reference information could not be loaded.");


            AppendError(model, message);
        }
    }


    // =====================================================
    // EXISTING ALERT AND CASE SUMMARY
    // =====================================================

    private async Task LoadWorkflowSummaryAsync(
        DashboardViewModel model,
        CancellationToken cancellationToken)
    {
        try
        {
            var result =
                await _complianceDashboardRepository
                    .GetSummaryAsync(
                        _currentUser.PartnerId,
                        false,
                        model.CanViewAlerts,
                        model.CanViewCases,
                        cancellationToken);


            if (model.CanViewAlerts)
            {
                model.OpenAlertCount =
                    result.OpenAlertCount;
            }


            if (model.CanViewCases)
            {
                model.OpenCaseCount =
                    result.OpenCaseCount;
            }
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            model.CanViewAlerts = false;

            model.CanViewCases = false;


            var message =
                await LogDashboardErrorAsync(
                    ex,
                    nameof(LoadWorkflowSummaryAsync),
                    "Alert and case information could not be loaded.");


            AppendError(model, message);
        }
    }


    // =====================================================
    // EXISTING ERROR LOG SERVICE
    // =====================================================

    private async Task<string> LogDashboardErrorAsync(
        Exception exception,
        string actionName,
        string userMessage)
    {
        try
        {
            var errorId =
                await _errorLogService.LogAsync(
                    exception,
                    nameof(DashboardController),
                    actionName,
                    null);


            return errorId.HasValue
                ? $"{userMessage} Error reference: {errorId}."
                : userMessage;
        }
        catch (Exception)
        {
            // Preserve the dashboard when error logging fails.

            return userMessage;
        }
    }


    // =====================================================
    // APPEND DASHBOARD ERROR
    // =====================================================

    private static void AppendError(
        DashboardViewModel model,
        string message)
    {
        model.ErrorMessage =
            string.IsNullOrWhiteSpace(model.ErrorMessage)
                ? message
                : $"{model.ErrorMessage} {message}";
    }
}