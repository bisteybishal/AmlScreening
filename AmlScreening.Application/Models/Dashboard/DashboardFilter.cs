using System;
using System.Collections.Generic;
using System.Text;

namespace AmlScreening.Application.Models.Dashboard
{
    public sealed class DashboardFilter
    {
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public int NumberofDays => (ToDate.Date - FromDate.Date).Days + 1;
        public bool IsSingleDay => FromDate.Date == ToDate.Date;
        public string DisplayPeriod => IsSingleDay ? FromDate.ToString("dd MMM yyyy") : $"{FromDate:dd MMM yyyy}-{ToDate:dd MMM yyyy}";
    }
}
