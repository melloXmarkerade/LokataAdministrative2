using LokataAdministrative2.Models;
using LokataAdministrative2.Models.Citation;

namespace LokataAdministrative2.Services.Tickets
{
    /// <summary>The one-line text shown for each part of a ticket while its details are collapsed.</summary>
    public static class TicketSummary
    {
        public const string Blank = "Not recorded";

        public static string Join(string separator, params string?[] parts)
        {
            var filled = parts.Where(part => !string.IsNullOrWhiteSpace(part)).Select(part => part!.Trim());
            var text = string.Join(separator, filled);
            return text.Length == 0 ? Blank : text;
        }

        public static string Violations(List<UserViolationDto>? violations)
        {
            if (violations is null || violations.Count == 0)
                return "None";

            var first = string.IsNullOrWhiteSpace(violations[0].Name) ? "Unnamed violation" : violations[0].Name!;
            return violations.Count == 1 ? first : $"{first} and {violations.Count - 1} more";
        }

        public static double TotalFine(List<UserViolationDto>? violations)
            => violations?.Sum(violation => violation.Fine) ?? 0;

        public static string Items(List<string>? items)
        {
            if (items is null || items.Count == 0)
                return "None";

            var text = string.Join(", ", items).ToLowerInvariant();
            return char.ToUpperInvariant(text[0]) + text[1..];
        }

        /// <summary>Anything other than "Professional" reads "Non-Professional", as the radio buttons do.</summary>
        public static string LicenseType(string? type)
            => string.IsNullOrWhiteSpace(type) ? string.Empty : type == "Professional" ? type : "Non-Professional";

        /// <summary>Lets a ticket saved without, say, a vehicle still be opened.</summary>
        public static CitationDto FillMissingParts(CitationDto ticket)
        {
            ticket.Address ??= new();
            ticket.VehicleDescription ??= new();
            ticket.PlaceApprehended ??= new();
            ticket.ApprehendingOfficer ??= new();
            ticket.Violations ??= new();
            ticket.ItemConfiscated ??= new();
            ticket.PaymentSummary ??= new() { Date = DateTime.UtcNow };
            return ticket;
        }
    }
}
