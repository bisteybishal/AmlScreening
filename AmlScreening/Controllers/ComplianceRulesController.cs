using AmlScreening.Application.Interface.Repositories;
using AmlScreening.Application.Interface.Services;
using AmlScreening.Application.Security;
using AmlScreening.Domain.Constants;
using AmlScreening.Domain.Entities.Compliance;
using AmlScreening.Portal.Services;
using AmlScreening.Portal.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Text.RegularExpressions;

namespace AmlScreening.Portal.Controllers;

[Authorize(Policy = AppPermissions.Compliance.View)]
public sealed class ComplianceRulesController : Controller
{
    private readonly IComplianceRuleRepository _repository;
    private readonly IErrorLogService _errorLogService;
    private const string Pending = "PENDING";
    private const string Approved = "APPROVED";
    private const string Returned = "RETURNED";
    private const string Rejected = "REJECTED";


    public ComplianceRulesController(IComplianceRuleRepository repository, IErrorLogService errorLogService)
    {
        _repository = repository;
        _errorLogService = errorLogService;
    }
    // INDEX
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = GetCurrentUserId();

        var rules = await _repository.GetAllAsync();

        var canManage = HasManagePermission();

        var canApprove = HasApprovePermission();

        var model = rules.Select(rule =>
        {
            var item = MapToViewModel(rule);

            var isPending = IsPending(rule);

            var isMaker = rule.MakerUserId == userId;

            // Existing Index.cshtml handles approved
            // version creation separately.

            item.CanEdit =
                canManage &&
               ( isPending || IsReturned(rule)) &&
                isMaker;

            item.CanDelete =
                canManage &&
                isPending &&
                isMaker;

            item.CanApprove =
                canApprove &&
                isPending &&
                rule.MakerUserId.HasValue &&
                !isMaker;

            return item;

        }).ToList();

        return View(model);
    }
   
    // DETAILS - READ ONLY
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        if (id <= 0)
        {
            return BadRequest();
        }
        var rule =await _repository.GetByIdAsync(id);

        if (rule is null)
        {
            return NotFound();
        }

        var userId = GetCurrentUserId();

        var model = MapToViewModel(rule);
        // EDIT PERMISSION
        model.CanEdit =
            HasManagePermission() &&
            (
                IsApproved(rule) ||
                (
                    (IsPending(rule)|| IsReturned(rule)) &&
                    rule.MakerUserId == userId
                )
            );

        // CHECKER PERMISSION
        model.CanApprove =
            HasApprovePermission() &&
            IsPending(rule) &&
            rule.MakerUserId.HasValue &&
            rule.MakerUserId != userId;
        // RULE VERSION HISTORY
        model.RuleHistory =
            await _repository.GetRuleHistoryAsync(
                rule.RuleCode);
        return View(model);
    }
   
    // ADD GET
    [HttpGet]
    [Authorize(Policy = AppPermissions.Compliance.Manage)]
    public IActionResult Add()
    {
        return View(new ComplianceRuleViewModel
        {
            RuleType = ComplianceRuleTypes.AmountThreshold,

            Currency = "NPR",

            RiskScore = 30,

            Action = "REVIEW",

            Priority = 100
        });
    }
    
    // ADD POST
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = AppPermissions.Compliance.Manage)]
    public async Task<IActionResult> Add(ComplianceRuleViewModel model)
    {
        NormalizeRuleConfiguration(model);

        ValidateRule(model);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var rule = MapToEntity(model);

        var userId = GetCurrentUserId();

        var username = GetCurrentUsername();

        try
        {
            var createdId =
                await _repository.CreatePendingAsync(
                    rule,
                    userId,
                    username);

            if (createdId <= 0)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "The compliance rule could not be created.");

                return View(model);
            }

            TempData["SuccessMessage"] =
                "Compliance rule submitted successfully. " +
                "It is awaiting approval from another authorized user.";

            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            var errorId =
                await _errorLogService.LogAsync(
                    ex,
                    nameof(ComplianceRulesController),
                    nameof(Add));

            ModelState.AddModelError(
                string.Empty,
                errorId.HasValue
                    ? $"Unable to create compliance rule. Error reference: {errorId}"
                    : "Unable to create compliance rule.");

            return View(model);
        }
    }

    // EDIT GET
    [HttpGet]
    [Authorize(Policy = AppPermissions.Compliance.Manage)]
    public async Task<IActionResult> Edit(int id)
    {
        if (id <= 0)
        {
            return BadRequest();
        }

        var rule = await _repository.GetByIdAsync(id);

        if (rule is null)
        {
            return NotFound();
        }

        var userId = GetCurrentUserId();

        if ((IsPending(rule) || IsReturned(rule)) &&  rule.MakerUserId != userId)
        {
            return Forbid();
        }

        if (!IsPending(rule) && !IsApproved(rule) && !IsReturned(rule))
        {
            return RedirectWithError("This compliance rule cannot currently be edited.");
        }

        var model = MapToViewModel(rule);

        model.CanEdit = true;

        return View(model);
    }

    // EDIT POST
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = AppPermissions.Compliance.Manage)]
    public async Task<IActionResult> Edit(ComplianceRuleViewModel model)
    {
        if (model.Id <= 0)
        {
            return BadRequest();
        }

        var source =await _repository.GetByIdAsync(model.Id);

        if (source is null)
        {
            return NotFound();
        }

        var userId = GetCurrentUserId();

        var username = GetCurrentUsername();


        // -------------------------------------------------
        // VERIFY CURRENT DATABASE STATUS
        // -------------------------------------------------

        if (!IsPending(source) && !IsApproved(source) && !IsReturned(source))
        {
            return RedirectWithError("This compliance rule is no longer available for editing.");
        }


        // -------------------------------------------------
        // VERIFY ORIGINAL MAKER
        // -------------------------------------------------

        if ((IsPending(source) || IsReturned(source)) &&  source.MakerUserId != userId)
        {
            return Forbid();
        }


        // -------------------------------------------------
        // RESTORE TRUSTED DATABASE INFORMATION
        // -------------------------------------------------

        RestoreRuleMetadata(model, source);


        // -------------------------------------------------
        // VERIFY CONCURRENCY
        // -------------------------------------------------

        if (!RowVersionMatches(
                model.RowVersion,
                source.RowVersion))
        {
            return RedirectWithError(
                "This rule has changed since you opened it. " +
                "Please open it again.");
        }


        // -------------------------------------------------
        // NORMALIZATION AND VALIDATION
        // -------------------------------------------------

        NormalizeRuleConfiguration(model);

        ValidateRule(model);

        if (!ModelState.IsValid)
        {
            return View(model);
        }


        // -------------------------------------------------
        // CREATE CHANGED RULE
        // -------------------------------------------------

        var changedRule = MapToEntity(model);

        changedRule.Id = source.Id;

        changedRule.RuleCode = source.RuleCode;

        changedRule.RowVersion = model.RowVersion;


        try
        {
            // =============================================
            // UPDATE EXISTING PENDING VERSION
            // =============================================

            if (IsPending(source)|| IsReturned(source))
            {
               var wasReturned = IsReturned(source);
                var updated =
                    await _repository.UpdatePendingAsync(
                        changedRule,
                        userId,
                        username);

                if (!updated)
                {
                    return RedirectWithError(
                        "This pending rule has changed. " +
                        "Please open it again.");
                }

                TempData["SuccessMessage"] =
        wasReturned

            ? "The corrected compliance rule has been " +
              "resubmitted for approval."

            : "Pending compliance rule updated successfully.";
            }


            // =============================================
            // CREATE NEW PENDING VERSION
            // =============================================

            else if (IsApproved(source))
            {
                var newVersionId =
                    await _repository.CreatePendingVersionAsync(
                        source.Id,
                        changedRule,
                        userId,
                        username);

                if (newVersionId <= 0)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "Unable to create a pending version.");

                    return View(model);
                }

                TempData["SuccessMessage"] =
                    "Your changes have been submitted for approval. " +
                    "The existing approved rule remains unchanged.";
            }

            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            var errorId =
                await _errorLogService.LogAsync(
                    ex,
                    nameof(ComplianceRulesController),
                    nameof(Edit));

            ModelState.AddModelError(
                string.Empty,
                errorId.HasValue
                    ? $"Unable to update compliance rule. Error reference: {errorId}"
                    : "Unable to update compliance rule.");

            return View(model);
        }
    }

    // REVIEW
    [HttpGet]
    public async Task<IActionResult> Review(int id)
    {
        if (id <= 0)
        {
            return BadRequest();
        }

        var pending =
            await _repository.GetPendingForReviewAsync(id);

        if (pending is null)
        {
            return NotFound();
        }

        if (!IsPending(pending))
        {
            return RedirectWithError(
                "This rule is no longer awaiting approval.");
        }

        var currentUserId = GetCurrentUserId();

        var active =
            await _repository.GetActiveVersionAsync(
                pending.RuleCode);

        var isMaker =
            pending.MakerUserId == currentUserId;

        var hasApprovePermission =
            HasApprovePermission();

        var model = new ComplianceRuleReviewViewModel
        {
            ActiveRule = active,

            PendingRule = pending,

            CanApprove =
                hasApprovePermission &&
                pending.MakerUserId.HasValue &&
                !isMaker,

            ApprovalMessage =
                !pending.MakerUserId.HasValue
                    ? "The maker information is missing."
                    : isMaker
                        ? "You cannot approve your own compliance rule."
                        : !hasApprovePermission
                            ? "You do not have permission to approve rules."
                            : null
        };

        return View(model);
    }

    // APPROVE
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = AppPermissions.Compliance.Approve)]
    public async Task<IActionResult> Approve(int id,string? rowVersion)
    {
        if (id <= 0)
        {
            return RedirectWithError(
                "Invalid compliance rule.");
        }

        if (!TryReadRowVersion(rowVersion, out var bytes))
        {
            return RedirectWithError(
                "Invalid rule version. Please reload the page.");
        }

        var userId = GetCurrentUserId();

        var username = GetCurrentUsername();

        try
        {
            var pending =
                await _repository.GetPendingForReviewAsync(id);

            if (pending is null || !IsPending(pending))
            {
                return RedirectWithError(
                    "This rule is no longer awaiting approval.");
            }


            // Prevent self approval

            if (!pending.MakerUserId.HasValue ||
                pending.MakerUserId == userId)
            {
                return RedirectWithError(
                    "A different authorized checker must approve this rule.");
            }


            // Verify reviewed version

            if (!RowVersionMatches(
                    bytes,
                    pending.RowVersion))
            {
                return RedirectWithError(
                    "This rule changed after you reviewed it. " +
                    "Please review the latest version.");
            }


            // Approve through existing repository

            var approved =
                await _repository.ApproveAsync(
                    id,
                    userId,
                    username,
                    bytes);

            if (!approved)
            {
                return RedirectWithError(
                    "The rule could not be approved. " +
                    "It may have already been processed.");
            }

            TempData["SuccessMessage"] =
                "Compliance rule approved successfully.";

            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            var errorId =
               await _errorLogService.LogAsync(
                   ex,
                   nameof(ComplianceRulesController),
                   nameof(Approve));

            return RedirectWithError(
                "Unable to approve the rule. Please try again.");
        }       
    }

    // DELETE PENDING RULE
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = AppPermissions.Compliance.Manage)]
    public async Task<IActionResult> Delete(int id, string? rowVersion)
    {
        if (id <= 0)
        {
            return RedirectWithError(
                "Invalid compliance rule.");
        }

        if (!TryReadRowVersion(rowVersion, out var bytes))
        {
            return RedirectWithError(
                "Invalid rule version. Please reload the page.");
        }

        var userId = GetCurrentUserId();

        var username = GetCurrentUsername();

        try
        {
            var source =
                await _repository.GetByIdAsync(id);

            if (source is null)
            {
                return RedirectWithError(
                    "The compliance rule was not found.");
            }

            if (!IsPending(source))
            {
                return RedirectWithError(
                    "Only pending compliance rules can be deleted.");
            }

            if (source.MakerUserId != userId)
            {
                return Forbid();
            }

            if (!RowVersionMatches(
                    bytes,
                    source.RowVersion))
            {
                return RedirectWithError(
                    "The compliance rule has changed. " +
                    "Please reload the page.");
            }

            var deleted =
                await _repository.DeletePendingAsync(
                    id,
                    userId,
                    username,
                    bytes);

            if (!deleted)
            {
                return RedirectWithError(
                    "The pending rule could not be deleted.");
            }

            TempData["SuccessMessage"] =
                "Pending compliance rule deleted successfully.";

            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            var errorId =
               await _errorLogService.LogAsync(
                   ex,
                   nameof(ComplianceRulesController),
                   nameof(Delete));

            return RedirectWithError(
                "Unable to delete this rule. Please try again.");
        }
    }

    // NORMALIZE RULE CONFIGURATION
    private void NormalizeRuleConfiguration(ComplianceRuleViewModel model)
    {
        model.RuleCode =
            model.RuleCode?.Trim() ?? string.Empty;

        model.RuleName =
            model.RuleName?.Trim() ?? string.Empty;

        model.RuleType =
            ComplianceRuleTypes.Normalize(model.RuleType)
            ?? string.Empty;

        model.Action =
            model.Action?.Trim().ToUpperInvariant()
            ?? string.Empty;

        model.Currency =
            string.IsNullOrWhiteSpace(model.Currency)
                ? null
                : model.Currency.Trim().ToUpperInvariant();


        switch (model.RuleType)
        {
            case ComplianceRuleTypes.AmountThreshold:

                model.TransactionCount = null;

                model.LookbackMinutes = null;

                ModelState.Remove(
                    nameof(model.TransactionCount));

                ModelState.Remove(
                    nameof(model.LookbackMinutes));

                break;


            case ComplianceRuleTypes.Velocity:

                model.ThresholdAmount = null;

                model.Currency = null;

                ModelState.Remove(
                    nameof(model.ThresholdAmount));

                ModelState.Remove(
                    nameof(model.Currency));

                break;
        }


        // Display normalized values after validation errors.

        ModelState.Remove(nameof(model.RuleCode));

        ModelState.Remove(nameof(model.RuleName));

        ModelState.Remove(nameof(model.RuleType));

        ModelState.Remove(nameof(model.Action));

        ModelState.Remove(nameof(model.Currency));
    }

    //Request changes
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy=AppPermissions.Compliance.Approve)]
    public Task<IActionResult>RequestChanges(ComplianceRuleDecisionInput model)
    {
        return ProcessCheckerDecisionAsync(model, "REQUEST_CHANGES");
    }

    //Reject
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy =AppPermissions.Compliance.Approve)]
    public Task<IActionResult>Reject(ComplianceRuleDecisionInput model)
    {
        return ProcessCheckerDecisionAsync(model, "REJECT");
    }
    // VALIDATE RULE CONFIGURATION
    private void ValidateRule(ComplianceRuleViewModel model)
    {
        // -------------------------------------------------
        // RULE CODE
        // -------------------------------------------------

        if (string.IsNullOrWhiteSpace(model.RuleCode))
        {
            ModelState.AddModelError(
                nameof(model.RuleCode),
                "Rule code is required.");
        }
        else if (model.RuleCode.Length > 50)
        {
            ModelState.AddModelError(
                nameof(model.RuleCode),
                "Rule code cannot exceed 50 characters.");
        }


        // -------------------------------------------------
        // RULE NAME
        // -------------------------------------------------

        if (string.IsNullOrWhiteSpace(model.RuleName))
        {
            ModelState.AddModelError(
                nameof(model.RuleName),
                "Rule name is required.");
        }
        else if (model.RuleName.Length > 150)
        {
            ModelState.AddModelError(
                nameof(model.RuleName),
                "Rule name cannot exceed 150 characters.");
        }


        // -------------------------------------------------
        // RULE TYPE
        // -------------------------------------------------

        if (!ComplianceRuleTypes.IsValid(model.RuleType))
        {
            ModelState.AddModelError(
                nameof(model.RuleType),
                "Select a supported compliance rule type.");
        }


        // -------------------------------------------------
        // ACTION
        // -------------------------------------------------

        if (model.Action is not ("ALLOW" or "REVIEW" or "BLOCK"))
        {
            ModelState.AddModelError(
                nameof(model.Action),
                "Select Allow, Review or Block.");
        }


        // -------------------------------------------------
        // RISK SCORE
        // -------------------------------------------------

        if (model.RiskScore < 0 || model.RiskScore > 100)
        {
            ModelState.AddModelError(
                nameof(model.RiskScore),
                "Risk score must be between 0 and 100.");
        }


        // -------------------------------------------------
        // PRIORITY
        // -------------------------------------------------

        if (model.Priority <= 0)
        {
            ModelState.AddModelError(
                nameof(model.Priority),
                "Priority must be greater than zero.");
        }


        // -------------------------------------------------
        // RULE SPECIFIC VALIDATION
        // -------------------------------------------------

        switch (model.RuleType)
        {
            case ComplianceRuleTypes.AmountThreshold:

                ValidateAmountThreshold(model);

                break;


            case ComplianceRuleTypes.Velocity:

                ValidateVelocity(model);

                break;
        }
    }

    // VALIDATE AMOUNT THRESHOLD
    private void ValidateAmountThreshold(ComplianceRuleViewModel model)
    {
        if (!model.ThresholdAmount.HasValue ||
            model.ThresholdAmount.Value <= 0)
        {
            ModelState.AddModelError(
                nameof(model.ThresholdAmount),
                "Threshold amount must be greater than zero.");
        }
        else
        {
            var amount = model.ThresholdAmount.Value;

            if (amount > 9999999999999999.99m)
            {
                ModelState.AddModelError(
                    nameof(model.ThresholdAmount),
                    "Threshold amount exceeds the maximum supported amount.");
            }

            if (decimal.Round(amount, 2) != amount)
            {
                ModelState.AddModelError(
                    nameof(model.ThresholdAmount),
                    "Threshold amount can contain up to two decimal places.");
            }
        }

        if (string.IsNullOrWhiteSpace(model.Currency))
        {
            ModelState.AddModelError(
                nameof(model.Currency),
                "Currency is required.");
        }
        else if (!Regex.IsMatch(
                     model.Currency,
                     "^[A-Z]{3}$"))
        {
            ModelState.AddModelError(
                nameof(model.Currency),
                "Enter a three-letter currency code.");
        }
    }


    // =====================================================
    // VALIDATE VELOCITY
    // =====================================================

    private void ValidateVelocity(
        ComplianceRuleViewModel model)
    {
        if (!model.TransactionCount.HasValue ||
            model.TransactionCount.Value <= 0)
        {
            ModelState.AddModelError(
                nameof(model.TransactionCount),
                "Transaction count must be greater than zero.");
        }

        if (!model.LookbackMinutes.HasValue ||
            model.LookbackMinutes.Value <= 0)
        {
            ModelState.AddModelError(
                nameof(model.LookbackMinutes),
                "Lookback minutes must be greater than zero.");
        }
    }


    // =====================================================
    // MAP ENTITY TO VIEW MODEL
    // =====================================================

    private static ComplianceRuleViewModel MapToViewModel(
        ComplianceRule rule)
    {
        return new ComplianceRuleViewModel
        {
            Id = rule.Id,

            PartnerId = rule.PartnerId,

            RuleCode = rule.RuleCode,

            RuleName = rule.RuleName,

            RuleType =ComplianceRuleTypes.Normalize(rule.RuleType)?? rule.RuleType,

            ThresholdAmount = rule.ThresholdAmount,

            Currency = rule.Currency,

            LookbackMinutes = rule.LookbackMinutes,

            TransactionCount = rule.TransactionCount,

            RiskScore = rule.RiskScore,

            Action = rule.Action,

            RuleVersion = rule.RuleVersion,

            Priority = rule.Priority,

            ApprovalStatus = rule.ApprovalStatus,

            EffectiveFrom = rule.EffectiveFrom,

            EffectiveTo = rule.EffectiveTo,

            IsActive = rule.IsActive,

            MakerUserId = rule.MakerUserId,

            ApprovedByUserId = rule.ApprovedByUserId,

            ApprovedBy = rule.ApprovedBy,

            ApprovedDate = rule.ApprovedDate,

            RowVersion = rule.RowVersion,
            CheckerRemarks=rule.CheckerRemarks,
            ReviewedBy=rule.ReviewedBy,
            ReviewedByUserId=rule.ReviewedByUserId,
            ReviewedDate=rule.ReviewedDate
        };
    }


    // =====================================================
    // MAP VIEW MODEL TO ENTITY
    // =====================================================

    private static ComplianceRule MapToEntity(
        ComplianceRuleViewModel model)
    {
        return new ComplianceRule
        {
            RuleCode = model.RuleCode,

            RuleName = model.RuleName,

            RuleType = model.RuleType,

            ThresholdAmount = model.ThresholdAmount,

            Currency = model.Currency,

            LookbackMinutes = model.LookbackMinutes,

            TransactionCount = model.TransactionCount,

            RiskScore = model.RiskScore,

            Action = model.Action,

            Priority = model.Priority
        };
    }


    // =====================================================
    // RESTORE TRUSTED RULE INFORMATION
    // =====================================================

    private void RestoreRuleMetadata(
        ComplianceRuleViewModel model,
        ComplianceRule source)
    {
        model.Id = source.Id;

        model.RuleCode = source.RuleCode;

        model.PartnerId = source.PartnerId;

        model.RuleVersion = source.RuleVersion;

        model.ApprovalStatus = source.ApprovalStatus;

        model.MakerUserId = source.MakerUserId;

        model.ApprovedByUserId = source.ApprovedByUserId;

        model.ApprovedBy = source.ApprovedBy;

        model.ApprovedDate = source.ApprovedDate;

        model.EffectiveFrom = source.EffectiveFrom;

        model.EffectiveTo = source.EffectiveTo;

        model.IsActive = source.IsActive;

        model.CanEdit = true;

        ModelState.Remove(nameof(model.RuleCode));

        ModelState.Remove(nameof(model.ApprovalStatus));

        ModelState.Remove(nameof(model.RuleVersion));

        ModelState.Remove(nameof(model.PartnerId));

        ModelState.Remove(nameof(model.MakerUserId));
        model.CheckerRemarks = source.CheckerRemarks;
        model.ReviewedDate = source.ReviewedDate;
        model.ReviewedByUserId = source.ReviewedByUserId;
        model.ReviewedBy = source.ReviewedBy;
    }


    // =====================================================
    // ROW VERSION HELPERS
    // =====================================================

    private static bool TryReadRowVersion(
        string? value,
        out byte[] bytes)
    {
        bytes = Array.Empty<byte>();

        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        try
        {
            bytes = Convert.FromBase64String(value);

            return bytes.Length > 0;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static bool RowVersionMatches(
        byte[]? submitted,
        byte[]? current)
    {
        return submitted is { Length: > 0 } &&
               current is { Length: > 0 } &&
               submitted.SequenceEqual(current);
    }


    // =====================================================
    // STATUS HELPERS
    // =====================================================

    private static bool IsPending(ComplianceRule rule)
    {
        return string.Equals(
            rule.ApprovalStatus,
            Pending,
            StringComparison.OrdinalIgnoreCase);
    }


    private static bool IsApproved(ComplianceRule rule)
    {
        return string.Equals(
            rule.ApprovalStatus,
            Approved,
            StringComparison.OrdinalIgnoreCase);
    }


    // =====================================================
    // PERMISSION HELPERS
    // =====================================================

    private bool HasManagePermission()
    {
        return User.HasClaim(
            AppPermissions.ClaimType,
            AppPermissions.Compliance.Manage);
    }


    private bool HasApprovePermission()
    {
        return User.HasClaim(
            AppPermissions.ClaimType,
            AppPermissions.Compliance.Approve);
    }


    // =====================================================
    // CURRENT USER
    // =====================================================

    private long GetCurrentUserId()
    {
        var value =
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!long.TryParse(value, out var userId))
        {
            throw new UnauthorizedAccessException(
                "Current user id is invalid.");
        }

        return userId;
    }


    private string GetCurrentUsername()
    {
        return User.FindFirstValue(ClaimTypes.Name)
               ?? User.Identity?.Name
               ?? "Unknown";
    }


    // =====================================================
    // ERROR REDIRECTION
    // =====================================================

    private IActionResult RedirectWithError(string message)
    {
        TempData["ErrorMessage"] = message;

        return RedirectToAction(nameof(Index));
    }

    private static bool IsReturned(ComplianceRule rule)
    {
        return string.Equals(rule.ApprovalStatus, Returned, StringComparison.OrdinalIgnoreCase);
    }
    private static bool IsRejected( ComplianceRule rule)
    {
        return string.Equals(rule.ApprovalStatus,Rejected,StringComparison.OrdinalIgnoreCase);
    }
    // process checker decision
    private async Task<IActionResult>ProcessCheckerDecisionAsync(ComplianceRuleDecisionInput model,string decisionType)
    {
        if (model.Id <= 0)
        {
            return RedirectWithError("Invalid Compliance rule.");
        }
        var remarks = model.Remarks?.Trim();
        if(!ModelState.IsValid || string.IsNullOrWhiteSpace(remarks) || remarks.Length > 1000)
        {
            TempData["ErrorMessage"] ="Checker remarks are required and must " + "not exceed 1000 characters.";

            return RedirectToAction(
                nameof(Review),
                new { id = model.Id });
        }
        if (!TryReadRowVersion(
          model.RowVersion,
          out var bytes) ||
      bytes.Length != 8)
        {
            return RedirectWithError(
                "Invalid rule version. Please reload the page.");
        }
        var userId = GetCurrentUserId();
        var username = GetCurrentUsername();
        try
        {
            var pending =
           await _repository
               .GetPendingForReviewAsync(model.Id);


            if (pending is null || !IsPending(pending))
            {
                return RedirectWithError(
                    "This rule is no longer awaiting approval.");
            }


            if (!pending.MakerUserId.HasValue ||
                pending.MakerUserId == userId)
            {
                return RedirectWithError(
                    "You cannot review your own compliance rule.");
            }


            if (!RowVersionMatches(
                    bytes,
                    pending.RowVersion))
            {
                return RedirectWithError(
                    "The rule has changed. " +
                    "Please review the latest version.");
            }


            var processed =
                await _repository.CheckerDecisionAsync(
                    model.Id,
                    decisionType,
                    remarks,
                    userId,
                    username,
                    bytes);


            if (!processed)
            {
                return RedirectWithError(
                    "The rule could not be processed. " +
                    "It may have already been reviewed.");
            }


            TempData["SuccessMessage"] =
                decisionType == "REQUEST_CHANGES"

                    ? "Changes requested successfully. " +
                      "The rule has been returned to its maker."

                    : "The compliance rule proposal has been rejected.";


            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            await _errorLogService.LogAsync(
                ex,
                nameof(ComplianceRulesController),
                nameof(ProcessCheckerDecisionAsync));


            return RedirectWithError("Unable to process the checker decision.");
        }
    }
}