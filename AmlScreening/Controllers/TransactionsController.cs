using AmlScreening.Application.Interface;
using AmlScreening.Application.Interface.Services;
using AmlScreening.Application.Security;
using AmlScreening.Domain.Entities.Compliance;
using AmlScreening.Portal.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AmlScreening.Portal.Controllers;

[Authorize(Policy = AppPermissions.Transactions.View)]
public sealed class TransactionsController : Controller
{
    private readonly IAmlWorkflowService _workflow;
    private readonly IErrorLogService _errorLogService;
    private readonly ILogger<TransactionsController> _logger;

    public TransactionsController(
        IAmlWorkflowService workflow,
        IErrorLogService errorLogService,
        ILogger<TransactionsController> logger)
    {
        _workflow = workflow;
        _logger = logger;
        _errorLogService = errorLogService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        try
        {
            var transaction = await _workflow.GetTransactionsAsync();
            return View(transaction);
        }

        catch (Exception ex)
        {
            var errorId =
                await LogErrorAsync(
                    ex,
                    nameof(Index));


            ModelState.AddModelError(
                string.Empty,
                errorId.HasValue
                    ? $"Unable to load Transactions. Error reference: {errorId}"
                    : "Transactions could not be loaded.");


            return View(Array.Empty<AmlTransaction>());
        }
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        if (id < 0)
            return BadRequest();
        try
        {
            var details = await _workflow.GetTransactionDetailsAsync(id);
            if (details == null)
                return NotFound();
            return View(
                new TransactionDetailsViewModel
                { Details = details }
                );
        }
        catch (Exception ex)
        {
            var errorId = await LogErrorAsync(
                ex,
                nameof(Details));

            TempData["ErrorMessage"] =
                errorId.HasValue
                    ? $"Unable to load transaction details. Error reference: {errorId}"
                    : "Transaction details could not be loaded.";

            return RedirectToAction(nameof(Index));
        }
    }
    // ERROR LOGGING
    private Task<long?>
        LogErrorAsync(
            Exception exception,
            string action)
    {
        return _errorLogService
            .LogAsync(
                exception,
                nameof(TransactionsController),
                action,
                User.FindFirstValue(
                    AppClaimTypes.PartnerCode));
    }
}
