using System;
using System.Collections.Generic;
using System.Text;

namespace AmlScreening.Application.Models.Dashboard
{
    public sealed class DashboardResponse
    {
        public bool Success { get; set; }

        public int ResponseCode { get; set; }

        public string Message { get; set; } = string.Empty;
        public bool CanViewTransactions { get; set; }

        public bool CanViewCustomerKyc { get; set; }

        public bool CanReviewCustomerKyc { get; set; }
        public DateTime? FromDate { get; set; }

        public DateTime? ToDate { get; set; }

        public DateTime? GeneratedAtUtc { get; set; }
        public bool CanViewKycAnalytics =>
       CanViewCustomerKyc || CanReviewCustomerKyc;


        public bool HasAnalyticsAccess =>
            CanViewTransactions ||
            CanViewCustomerKyc ||
            CanReviewCustomerKyc;


        public DateTime? GeneratedAtNepal =>
            GeneratedAtUtc?.AddMinutes(345);

    }
}
