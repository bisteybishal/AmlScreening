using System;
using System.Collections.Generic;
using System.Text;

namespace AmlScreening.Domain.Constants
{
    public class ComplianceRuleTypes
    
    {
        public const string AmountThreshold = "AmountThreshold";
        public const string Velocity = "Velocity";
        public static IReadOnlyList<string> Supported { get; } = Array.AsReadOnly(new[]
        {
            AmountThreshold,
            Velocity
        });
        public static string? Normalize(string? ruleType)
        {
            if (string.IsNullOrWhiteSpace(ruleType))
            {
                return null;
            }
            return Supported.FirstOrDefault(type => string.Equals(
                type,
                ruleType.Trim(),
                StringComparison.OrdinalIgnoreCase));

        }
        public static bool IsValid(string? ruleType)
        {
            return Normalize(ruleType) is not null;
        }
    }
}
