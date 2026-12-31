using AmlScreening.Domain.Constants;
using System.Globalization;

namespace AmlScreening.Portal.ViewModels;

public static class RuleWords
{
    // =====================================================
    // APPROVAL STATUS
    // =====================================================

    public static string Status(string? status)
    {
        return status?.Trim().ToUpperInvariant() switch
        {
            "APPROVED" => "Approved",

            "PENDING" => "Awaiting Approval",

            "REJECTED" => "Rejected",

            "RETURNED" => "Changes Requested",

            "SUPERSEDED" => "Replaced",

            "EXPIRED" => "Expired",

            "RETIRED" => "Retired",

            null or "" => "Not Available",

            _ => status
        };
    }


    // =====================================================
    // RECOMMENDED ACTION
    // =====================================================

    public static string Decision(string? action)
    {
        return action?.Trim().ToUpperInvariant() switch
        {
            "ALLOW" =>
                "Allow the payment, subject to other screening checks.",

            "REVIEW" =>
                "Ask a compliance officer to review the payment.",

            "BLOCK" =>
                "Block the payment.",

            _ =>
                "Check the configured action with the rule owner."
        };
    }


    // =====================================================
    // SHORT ACTION NAME
    // =====================================================

    public static string ActionName(string? action)
    {
        return action?.Trim().ToUpperInvariant() switch
        {
            "ALLOW" => "Allow",

            "REVIEW" => "Manual Review",

            "BLOCK" => "Block",

            _ => "Not Available"
        };
    }


    // =====================================================
    // RULE TYPE NAME
    // =====================================================

    public static string TypeName(
        string? ruleCode,
        string? ruleType)
    {
        var code =
            ruleCode?.Trim().ToUpperInvariant();

        var type =
            ComplianceRuleTypes.Normalize(ruleType);

        if (type == ComplianceRuleTypes.Velocity)
        {
            return "Transaction Frequency";
        }

        if (type == ComplianceRuleTypes.AmountThreshold)
        {
            return code switch
            {
                "TTR_SENDER_DAY" =>
                    "Daily Sender Limit",

                "TTR_RECEIVER_DAY" =>
                    "Daily Receiver Limit",

                "TTR_SINGLE" =>
                    "Single Transaction Limit",

                _ =>
                    "Transaction Amount"
            };
        }

        return "Other Rule";
    }


    // =====================================================
    // AMOUNT FORMATTING
    // =====================================================

    public static string Amount(
        decimal? amount,
        string? currency)
    {
        if (!amount.HasValue ||
            amount.Value <= 0 ||
            string.IsNullOrWhiteSpace(currency))
        {
            return "Not Configured";
        }

        var formattedAmount =
            amount.Value.ToString(
                "N2",
                CultureInfo.InvariantCulture);

        return
            $"{currency.Trim().ToUpperInvariant()} " +
            $"{formattedAmount}";
    }


    // =====================================================
    // DATE FORMATTING
    // =====================================================

    public static string Date(DateTime? date)
    {
        if (!date.HasValue ||
            date.Value == default)
        {
            return "Not Recorded";
        }

        return date.Value.ToString(
            "dd MMM yyyy HH:mm",
            CultureInfo.InvariantCulture);
    }


    // =====================================================
    // TIME PERIOD FORMATTING
    // =====================================================

    public static string Period(int? minutes)
    {
        if (!minutes.HasValue || minutes.Value <= 0)
        {
            return "Not Configured";
        }

        var value = minutes.Value;

        if (value % 1440 == 0)
        {
            var days = value / 1440;

            return days == 1
                ? "1 day"
                : $"{days} days";
        }

        if (value % 60 == 0)
        {
            var hours = value / 60;

            return hours == 1
                ? "1 hour"
                : $"{hours} hours";
        }

        return value == 1
            ? "1 minute"
            : $"{value} minutes";
    }


    // =====================================================
    // USER FRIENDLY RULE DESCRIPTION
    // =====================================================

    public static string Check(
        string? code,
        string? type,
        decimal? amount,
        string? currency,
        int? count,
        int? minutes)
    {
        var ruleCode =
            code?.Trim().ToUpperInvariant();

        var ruleType =
            ComplianceRuleTypes.Normalize(type);


        // ================================================
        // VELOCITY RULE
        // ================================================

        if (ruleType == ComplianceRuleTypes.Velocity)
        {
            if (count is null or <= 0 ||
                minutes is null or <= 0)
            {
                return
                    "The transaction frequency configuration " +
                    "is incomplete.";
            }

            var transactionText =
                count == 1
                    ? "transaction"
                    : "transactions";

            return
                $"The partner records {count} or more " +
                $"{transactionText} within {Period(minutes)}.";
        }


        // ================================================
        // AMOUNT THRESHOLD RULE
        // ================================================

        if (ruleType == ComplianceRuleTypes.AmountThreshold)
        {
            if (amount is null or <= 0 ||
                string.IsNullOrWhiteSpace(currency))
            {
                return
                    "The transaction amount configuration " +
                    "is incomplete.";
            }

            var limit = Amount(amount, currency);


            switch (ruleCode)
            {
                case "TTR_RECEIVER_DAY":

                    return
                        $"A receiver gets at least {limit} " +
                        "in two or more payments " +
                        "on the same day.";


                case "TTR_SENDER_DAY":

                    return
                        $"A sender sends at least {limit} " +
                        "in two or more payments " +
                        "on the same day.";


                case "TTR_SINGLE":

                    return
                        $"A single payment reaches " +
                        $"{limit} or more.";


                default:

                    return
                        $"An individual transaction reaches " +
                        $"{limit} or more.";
            }
        }


        return
            "View the rule configuration for more information.";
    }


    // =====================================================
    // PRACTICAL EXAMPLE
    // =====================================================

    public static string Example(
        string? code,
        string? type,
        decimal? amount,
        string? currency,
        int? count,
        int? minutes)
    {
        var ruleCode =
            code?.Trim().ToUpperInvariant();

        var ruleType =
            ComplianceRuleTypes.Normalize(type);


        if (ruleType == ComplianceRuleTypes.Velocity)
        {
            if (count is null or <= 0 ||
                minutes is null or <= 0)
            {
                return string.Empty;
            }

            return
                $"If the partner records {count} " +
                $"{(count == 1 ? "transaction" : "transactions")} " +
                $"within {Period(minutes)}, " +
                "the configured transaction count is reached.";
        }


        if (ruleType != ComplianceRuleTypes.AmountThreshold ||
            amount is null or <= 0 ||
            string.IsNullOrWhiteSpace(currency))
        {
            return string.Empty;
        }


        var threshold = amount.Value;

        var totalAmount = Amount(threshold, currency);


        if (ruleCode is "TTR_RECEIVER_DAY" or "TTR_SENDER_DAY")
        {
            if (threshold < 0.02m)
            {
                return string.Empty;
            }

            var firstPayment =
                decimal.Round(threshold / 2, 2);

            var secondPayment =
                threshold - firstPayment;


            var firstAmount =
                Amount(firstPayment, currency);

            var secondAmount =
                Amount(secondPayment, currency);


            if (ruleCode == "TTR_RECEIVER_DAY")
            {
                return
                    $"A receiver receives {firstAmount} " +
                    $"in the morning and {secondAmount} " +
                    "in the afternoon. " +
                    $"The total received is {totalAmount}, " +
                    "which reaches the daily limit.";
            }


            return
                $"A sender sends {firstAmount} " +
                $"in the morning and {secondAmount} " +
                "in the afternoon. " +
                $"The total sent is {totalAmount}, " +
                "which reaches the daily limit.";
        }


        return
            $"A customer makes a single payment of " +
            $"{totalAmount}. This reaches the configured " +
            "transaction limit.";
    }
}