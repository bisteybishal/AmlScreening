using AmlScreening.Application.Interface.Repositories;
using AmlScreening.Domain.Entities;

namespace AmlScreening.Portal.ViewModels
{
    public sealed class ScreeningSearchResultsViewModel
    {
        public string SearchName { get; set; }
            = string.Empty;

        public IReadOnlyList<AmlRecord> Results { get; set; }
            = Array.Empty<AmlRecord>();

        public bool HasMore { get; set; }

        public bool HasResults =>
            Results.Count > 0;

        public bool SqlOnly { get; private set; }

        public bool Truncated { get; private set; }

        public bool IsShortSearch =>
            SearchName.Trim().Length < 3;

        public string? Warning { get; private set; }

        public void SetMatches(ScreeningMatches matches)
        {
            ArgumentNullException.ThrowIfNull(matches);

            Results = matches.records
                .Take(50)
                .ToList();

            HasMore = matches.records.Count > 50;

            SqlOnly = matches.sqlQuery;

            Truncated = matches.Truncated;

            Warning = null;

            // Short-name suggestions
            if (IsShortSearch)
            {
                return;
            }

            // Actual Elasticsearch fallback
            if (SqlOnly)
            {
                Warning =
                    "Only standard name search was performed. " +
                    "Names with different spellings may be missed. " +
                    "Please verify before making a clearance decision.";
            }
            else if (Truncated)
            {
                Warning =
                    "The search reached its matching limit. " +
                    "Please enter a more specific name " +
                    "before making a decision.";
            }
        }
    }
}