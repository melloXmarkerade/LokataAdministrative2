using System.Globalization;
using System.Text.Json;
using LokataAdministrative2.Models;
using LokataAdministrative2.Models.Users;

namespace LokataAdministrative2.Services.Dashboard
{
    /// <summary>
    /// The numbers on the dashboard. A null list means it could not be loaded, and gives a null
    /// count so the page never shows 0 for something it doesn't know.
    /// </summary>
    public static class DashboardSummary
    {
        /// <summary>Returns null instead of throwing, so one failed list doesn't take down the page.</summary>
        public static async Task<List<T>?> TryLoad<T>(Func<Task<List<T>>> load)
        {
            try
            {
                return await load();
            }
            catch (Exception ex) when (ex is HttpRequestException or JsonException or TaskCanceledException)
            {
                return null;
            }
        }

        public static int? UnsettledTickets(List<CitationDto>? tickets) => tickets?.Count(ticket => !ticket.IsSettled);

        public static int? ImpoundedVehicles(List<VehicleDto>? vehicles) => vehicles?.Count(vehicle => vehicle.IsImpounded);

        public static int? RequirementsToReview(List<UserRequirement>? submissions)
            => submissions?.Count(submission => submission.Requirements?.Any(IsWaiting) ?? false);

        public static int? ReceiptsToReview(List<UserReceipt>? receipts) => receipts?.Count(receipt => IsWaiting(receipt.Receipt));

        public static List<CitationDto> Latest(List<CitationDto>? tickets, int count)
            => tickets?.OrderByDescending(ticket => RecordedOn(ticket)).Take(count).ToList() ?? new();

        private static bool IsWaiting(FileRequirement? file) => file is { IsApproved: false, IsDeclined: false };

        private static DateTime RecordedOn(CitationDto ticket)
            => DateTime.TryParse(ticket.DateRecord, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : DateTime.MinValue;
    }
}
