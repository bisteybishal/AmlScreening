using AmlScreening.Application.Interface.Services;
using AmlScreening.Application.Models.Dashboard;

namespace AmlScreening.Infrastructure.Services
{
    public sealed class DashboardInsightService : IDashboardInsightService
    {
        public IReadOnlyList<DashboardInsight> GenerateInsights(DashboardAnalyticsResult analytics)
        {
            var insights = new List<DashboardInsight>();
            if (analytics == null || !analytics.Success)
            {
                return insights;
            }
            if (analytics.CanReviewCustomerKyc && analytics.PendingWork is not null)
            {
                AddPendingWorkInsights(insights, analytics.PendingWork);
            }
            if (analytics.CanViewTransactions && analytics.Transactions is not null)
            {
                AddTransactionInsights(insights, analytics.Transactions);
            }
            if (analytics.CanViewCustomerKyc && analytics.CustomerKyc is not null)
            {
                AddCustomerKycInsights(insights, analytics.CustomerKyc,analytics.CanReviewCustomerKyc);
            }
            return insights.OrderBy(x => x.Priority).ThenBy(x => x.Code).ToList();
        }

       
        private static void AddTransactionInsights(List<DashboardInsight> insights, TransactionAnalytics transactions)
        {
            if (transactions.TotalTransactions == 0)
            {
                insights.Add(new DashboardInsight
                {
                    Code = "TXN_NO_DATA",
                    Title = "No transactions received",
                    Description = "No transactions were recorded during " + "the selected reporting period.",
                    Severity = DashboardInsightSeverity.Information,
                    Category = DashboardInsightCategory.Transaction,
                    Priority = 90
                });
                if (transactions.PreviousTransactions > 0)
                {
                    AddTransactionGrowthInsight(insights, transactions);
                }
                return;

            }
            if (transactions.ReviewRequired > 0)
            {
                insights.Add(new DashboardInsight
                {
                    Code = "TXN_REVIEW_REQUIRED",
                    Title = "Transactions require review",
                    Description =
                    $"{transactions.ReviewRequired:N0} of " +
                    $"{transactions.TotalTransactions:N0} " +
                    "transactions have a review-required " +
                    $"screening result " +
                    $"({transactions.ReviewRate:N2}%).",
                    Severity = DashboardInsightSeverity.Warning,
                    Category = DashboardInsightCategory.Transaction,
                    Priority = 20,
                    ActionText = "View Transactions",
                    ControllerName = "Transactions",
                    ActionName = "Index"
                });
            }
            if (transactions.OfacMatched > 0)
            {
                insights.Add(new DashboardInsight
                {
                    Code = "OFAC_MATCH",
                    Title = "Potential OFAC matches detected",
                    Description =
                    $"{transactions.OfacMatched:N0} " +
                    "transactions have potential OFAC matches. " +
                    "Review the available screening details " +
                    "before reaching a conclusion.",
                    Severity = DashboardInsightSeverity.Attention,
                    Category = DashboardInsightCategory.Screening,
                    Priority = 10,
                    ActionText = "View Transactions",
                    ControllerName = "Transactions",
                    ActionName = "Index"
                });
            }
            if(transactions.TtrMatched > 0)
            {
                insights.Add(new DashboardInsight
                {
                    Code = "TTR_MATCH",
                    Title = "Transactions threshold matches",
                    Description =$"{transactions.TtrMatched:N0} transactions " +  "matched configured transaction threshold " + "conditions during the selected period.",
                    Severity = DashboardInsightSeverity.Information,
                    Category = DashboardInsightCategory.Screening,
                    Priority = 40,
                    ActionText = "View Transactions",
                    ControllerName = "Transactions",
                    ActionName = "Index"
                });
            }
            if(transactions.BothMatched > 0)
            {
                insights.Add(new DashboardInsight
                {
                    Code = "BOTH_MATCH",
                    Title = "Overlapping screening matches",
                    Description =
                    $"{transactions.BothMatched:N0} " +
                    "transactions matched both TTR and " +
                    "OFAC screening conditions. " +
                    "These transactions are already included " +
                    "in both individual match totals.",
                    Severity = DashboardInsightSeverity.Information,
                    Category = DashboardInsightCategory.Screening,
                    Priority = 25,
                   
                });
            }
            if(transactions.OtherScreeningStatus > 0)
            {
                insights.Add(new DashboardInsight
                {
                    Code = "OTHER_SCREENING_STATUS",
                    Title = "Additional screening outcomes",
                    Description =
                    $"{transactions.OtherScreeningStatus:N0} " +
                    "transactions have screening statuses " +
                    "outside the standard dashboard categories.",
                    Severity = DashboardInsightSeverity.Information,
                    Category = DashboardInsightCategory.Screening,
                    Priority = 30,
                    ActionText = "View Transactions",
                    ControllerName = "Transactions",
                    ActionName = "Index"
                });
            }
            AddTransactionGrowthInsight(
            insights,
            transactions);


            AddReviewRateInsight(
                insights,
                transactions);
        }


        // =====================================================
        // TRANSACTION GROWTH ANALYSIS
        // =====================================================

        private static void AddTransactionGrowthInsight(
            List<DashboardInsight> insights,
            TransactionAnalytics transaction)
        {
            if (!transaction.TransactionGrowth.HasValue)
            {
                insights.Add(new DashboardInsight
                {
                    Code = "TXN_NO_COMPARISON",

                    Title = "Transaction activity",

                    Description =
                        $"{transaction.TotalTransactions:N0} " +
                        "transactions were recorded. " +
                        "No previous transaction volume is " +
                        "available for percentage comparison.",

                    Severity =
                        DashboardInsightSeverity.Information,

                    Category =
                        DashboardInsightCategory.Performance,

                    Priority = 85
                });

                return;
            }


            var growth =
                transaction.TransactionGrowth.Value;


            var title = growth switch
            {
                > 0 => "Transaction volume increased",

                < 0 => "Transaction volume decreased",

                _ => "Transaction volume remains unchanged"
            };


            var description = growth switch
            {
                > 0 =>
                    $"Transaction volume increased by " +
                    $"{growth:N2}% compared with the " +
                    "previous comparison period.",

                < 0 =>
                    $"Transaction volume decreased by " +
                    $"{Math.Abs(growth):N2}% compared with " +
                    "the previous comparison period.",

                _ =>
                    "Transaction volume was unchanged " +
                    "compared with the previous period."
            };


            insights.Add(new DashboardInsight
            {
                Code = "TXN_GROWTH",

                Title = title,

                Description = description,

                Severity =
                    DashboardInsightSeverity.Information,

                Category =
                    DashboardInsightCategory.Performance,

                Priority = 50
            });
        }


        // =====================================================
        // REVIEW RATE ANALYSIS
        // =====================================================

        private static void AddReviewRateInsight(
            List<DashboardInsight> insights,
            TransactionAnalytics transaction)
        {
            if (!transaction.ReviewRateDifference.HasValue)
            {
                return;
            }


            var difference =
                transaction.ReviewRateDifference.Value;


            if (difference == 0)
            {
                return;
            }


            var increased = difference > 0;


            insights.Add(new DashboardInsight
            {
                Code = "REVIEW_RATE_CHANGE",

                Title = increased
                    ? "Review rate increased"
                    : "Review rate decreased",

                Description =
                    $"The review rate changed from " +
                    $"{transaction.PreviousReviewRate:N2}% " +
                    $"to {transaction.ReviewRate:N2}%. " +
                    $"This is a change of " +
                    $"{Math.Abs(difference):N2} percentage points.",

                Severity = increased
                    ? DashboardInsightSeverity.Warning
                    : DashboardInsightSeverity.Information,

                Category =
                    DashboardInsightCategory.Performance,

                Priority = increased ? 30 : 65
            });
        }


        // =====================================================
        // CUSTOMER KYC INSIGHTS
        // =====================================================

        private static void AddCustomerKycInsights( 
            List<DashboardInsight> insights,
            CustomerKycAnalytics kyc,
            bool canReview)
        {
            // NO KYC DATA

            if (kyc.TotalKycScreenings == 0)
            {
                insights.Add(new DashboardInsight
                {
                    Code = "KYC_NO_DATA",

                    Title = "No KYC screening activity",

                    Description =
                        "No customer KYC screening attempts " +
                        "were recorded in your permitted scope " +
                        "during the selected period.",

                    Severity =
                        DashboardInsightSeverity.Information,

                    Category =
                        DashboardInsightCategory.CustomerKyc,

                    Priority = 91
                });


                AddKycGrowthInsight(
                    insights,
                    kyc);

                return;
            }


            // KYC SCREENING SUMMARY

            insights.Add(new DashboardInsight
            {
                Code = "KYC_SUMMARY",

                Title = "Customer KYC screening summary",

                Description =
                    $"{kyc.TotalKycScreenings:N0} KYC screening " +
                    "attempts were recorded. " +
                    $"{kyc.NoMatch:N0} returned no match, " +
                    $"{kyc.Completed:N0} have completed status " +
                    $"and {kyc.PendingReview:N0} are pending review.",

                Severity =
                    DashboardInsightSeverity.Information,

                Category =
                    DashboardInsightCategory.CustomerKyc,

                Priority = 60
            });


            // KYC PENDING REVIEW

            if (kyc.PendingReview > 0)
            {
                insights.Add(new DashboardInsight
                {
                    Code = "KYC_PENDING_PERIOD",

                    Title = "KYC screenings awaiting review",

                    Description =
                        $"{kyc.PendingReview:N0} KYC screenings " +
                        "created during this reporting period " +
                        "are currently awaiting review.",

                    Severity =
                        DashboardInsightSeverity.Warning,

                    Category =
                        DashboardInsightCategory.CustomerKyc,

                    Priority = 35,

                    ActionText = canReview
                        ? "View Review Queue"
                        : null,

                    ControllerName = canReview
                        ? "CustomerKycReview"
                        : null,

                    ActionName = canReview
                        ? "Index"
                        : null
                });
            }


            // PROCESSING STATUS

            if (kyc.Processing > 0)
            {
                insights.Add(new DashboardInsight
                {
                    Code = "KYC_PROCESSING",

                    Title = "KYC screening in progress",

                    Description =
                        $"{kyc.Processing:N0} KYC screening " +
                        "attempts are currently marked " +
                        "as processing.",

                    Severity =
                        DashboardInsightSeverity.Information,

                    Category =
                        DashboardInsightCategory.CustomerKyc,

                    Priority = 55
                });
            }


            // OTHER KYC STATUSES

            if (kyc.OtherStatus > 0)
            {
                insights.Add(new DashboardInsight
                {
                    Code = "KYC_OTHER_STATUS",

                    Title = "Other KYC outcomes",

                    Description =
                        $"{kyc.OtherStatus:N0} KYC screenings " +
                        "have other workflow statuses.",

                    Severity =
                        DashboardInsightSeverity.Information,

                    Category =
                        DashboardInsightCategory.CustomerKyc,

                    Priority = 70
                });
            }


            AddKycGrowthInsight(
                insights,
                kyc);
        }


        // =====================================================
        // KYC GROWTH ANALYSIS
        // =====================================================

        private static void AddKycGrowthInsight(
            List<DashboardInsight> insights,
            CustomerKycAnalytics kyc)
        {
            if (!kyc.KycGrowth.HasValue)
            {
                return;
            }


            var growth = kyc.KycGrowth.Value;


            if (growth == 0)
            {
                return;
            }


            var direction = growth > 0
                ? "increased"
                : "decreased";


            insights.Add(new DashboardInsight
            {
                Code = "KYC_GROWTH",

                Title = "Customer KYC activity",

                Description =
                    $"KYC screening volume {direction} by " +
                    $"{Math.Abs(growth):N2}% compared with " +
                    "the previous comparison period.",

                Severity =
                    DashboardInsightSeverity.Information,

                Category =
                    DashboardInsightCategory.Performance,

                Priority = 65
            });
        }


        // =====================================================
        // OUTSTANDING WORKLOAD
        // =====================================================

        private static void AddPendingWorkInsights(
            List<DashboardInsight> insights,
            PendingWorkSummary pendingWork)
        {
            if (pendingWork.PendingKycReview > 0)
            {
                insights.Add(new DashboardInsight
                {
                    Code = "MY_PENDING_KYC",

                    Title = "KYC reviews are waiting",

                    Description =
                        $"{pendingWork.PendingKycReview:N0} " +
                        "KYC screenings are available for " +
                        "your review across all dates.",

                    Severity =
                        DashboardInsightSeverity.Warning,

                    Category =
                        DashboardInsightCategory.PendingWork,

                    Priority = 15,

                    ActionText = "Review KYC",

                    ControllerName = "CustomerKycReview",

                    ActionName = "Index"
                });

                return;
            }


            insights.Add(new DashboardInsight
            {
                Code = "KYC_QUEUE_CLEAR",

                Title = "KYC review queue is clear",

                Description =
                    "There are currently no outstanding " +
                    "KYC screenings eligible for your review.",

                Severity =
                    DashboardInsightSeverity.Success,

                Category =
                    DashboardInsightCategory.PendingWork,

                Priority = 80
            });
        }


        // =====================================================
        // SIMPLE DASHBOARD EXPLANATION
        // =====================================================

        public string GenerateSummary(
            DashboardAnalyticsResult analytics)
        {
            if (analytics is null || !analytics.Success)
            {
                return string.Empty;
            }


            var messages = new List<string>();


            // TRANSACTION SUMMARY

            if (analytics.CanViewTransactions &&
                analytics.Transactions is not null)
            {
                var transaction =
                    analytics.Transactions;


                if (transaction.TotalTransactions > 0)
                {
                    messages.Add(
                        $"{transaction.TotalTransactions:N0} " +
                        "transactions were recorded during " +
                        "the selected period.");


                    if (transaction.ReviewRequired > 0)
                    {
                        messages.Add(
                            $"{transaction.ReviewRequired:N0} " +
                            "have a review-required screening result.");
                    }
                }
                else
                {
                    messages.Add(
                        "No transactions were recorded " +
                        "during the selected period.");
                }
            }


            // KYC SUMMARY

            if (analytics.CanViewCustomerKyc &&
                analytics.CustomerKyc is not null)
            {
                var kyc = analytics.CustomerKyc;


                messages.Add(
                    $"{kyc.TotalKycScreenings:N0} KYC screening " +
                    "attempts were recorded in your permitted scope.");
            }


            // PENDING WORK

            if (analytics.CanReviewCustomerKyc &&
                analytics.PendingWork is not null &&
                analytics.PendingWork.PendingKycReview > 0)
            {
                messages.Add(
                    $"{analytics.PendingWork.PendingKycReview:N0} " +
                    "KYC screenings are waiting for your review " +
                    "across all dates.");
            }


            return string.Join(" ", messages);
        }
    }
}

