using AmlScreening.Domain.Constants;
using AmlScreening.Domain.Entities.Compliance;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace AmlScreening.Portal.ViewModels;

public sealed class ComplianceRuleViewModel
{
    public int Id { get; set; }
    public int PartnerId { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    public string RuleCode { get; set; } = string.Empty;
    public string RuleName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please select a rule type.")]
    [Display(Name = "Rule Type")]
    public string RuleType { get; set; } = string.Empty;
    [Display(Name = "Threshold Amount")]
    public decimal? ThresholdAmount { get; set; }
    [Display(Name = "Currency")]
    [StringLength(3, ErrorMessage = "Currency must contain at most 3 characters.")]
    public string? Currency { get; set; }
    [Display(Name = "Lookback Minutes")]
    public int? LookbackMinutes { get; set; }
    [Display(Name = "Transaction Count")]
    public int? TransactionCount { get; set; }
    [Range(0,100,ErrorMessage = "Risk score must be between 0 and 100.")]
    [Display(Name = "Risk Score")]
    public int RiskScore { get; set; }
    [Required(ErrorMessage = "Please select an action.")]
    [Display(Name = "Action")]
    public string Action { get; set; } = string.Empty;
    [Range(1,int.MaxValue,ErrorMessage = "Priority must be greater than zero.")]
    [Display(Name = "Priority")]
    public int Priority { get; set; } = 100;
    public int RuleVersion { get; set; } = 1;
    public string ApprovalStatus { get; set; } = "PENDING";
    public long? MakerUserId { get; set; }
    public long? ApprovedByUserId { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTime? ApprovedDate { get; set; }
    public DateTime EffectiveFrom { get; set; }
    public DateTime? EffectiveTo { get; set; }
    public bool IsActive { get; set; } 
     public bool CanEdit { get; set; }
    public bool CanApprove { get; set; }
    public bool CanDelete { get; set; }

    // CHECKER REVIEW INFORMATION
    public string? CheckerRemarks { get; set; }
    public long? ReviewedByUserId { get; set; }
    public string? ReviewedBy { get; set; }
    public DateTime? ReviewedDate { get; set; }
    public IReadOnlyList<ComplianceRule> RuleHistory{get; set;} = Array.Empty<ComplianceRule>();
    public IEnumerable<SelectListItem> RuleTypeOptions =>
    new[]
    {
        new SelectListItem
        {
            Value = ComplianceRuleTypes.AmountThreshold,
            Text = "Amount Threshold"
        },

        new SelectListItem
        {
            Value = ComplianceRuleTypes.Velocity,
            Text = "Transaction Velocity"
        }
    };
}
public sealed class ComplianceRuleReviewViewModel
{
    public ComplianceRule? ActiveRule { get; set; }
    public ComplianceRule PendingRule { get; set; } = default!;
    public bool CanApprove { get; set; }
    public string? ApprovalMessage { get; set; }
}

// CHECKER DECISION INPUT


public sealed class ComplianceRuleDecisionInput
{
    [Range(1,int.MaxValue, ErrorMessage = "Invalid compliance rule.")]
    public int Id { get; set; }
    [Required(ErrorMessage = "Rule version is required.")]
    public string RowVersion { get; set; }= string.Empty;
    [Required(ErrorMessage = "Checker remarks are mandatory.")]
    [StringLength(1000,ErrorMessage = "Checker remarks cannot exceed 1000 characters.")]
    public string Remarks { get; set; } = string.Empty;
}