using System.Globalization;
using System.Text.Json;
using LokataAdministrative2.Models;
using LokataAdministrative2.Models.Users;

namespace LokataAdministrative2.Services.Dashboard
{
    public record DayCount(DateTime Day, int Unsettled, int Settled)
    {
        public int Total => Unsettled + Settled;
    }

    public record AreaCount(string Area, int Count);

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

        /// <summary>One entry for each of the last days up to today, oldest first, including days without tickets.</summary>
        public static List<DayCount>? TicketsPerDay(List<CitationDto>? tickets, DateTime today, int days)
        {
            if (tickets is null)
                return null;

            var byDay = tickets.ToLookup(ticket => RecordedOn(ticket).Date);

            return Enumerable.Range(0, days)
                .Select(i => today.Date.AddDays(i - days + 1))
                .Select(day => new DayCount(day, byDay[day].Count(ticket => !ticket.IsSettled), byDay[day].Count(ticket => ticket.IsSettled)))
                .ToList();
        }

        /// <summary>Tickets whose date is missing or can't be read, which no chart can place.</summary>
        public static int UndatedTickets(List<CitationDto>? tickets) => tickets?.Count(ticket => RecordedOn(ticket) == DateTime.MinValue) ?? 0;

        /// <summary>Vehicles still held, most first. Areas past the number shown are added up as "Other areas".</summary>
        public static List<AreaCount>? VehiclesPerArea(List<VehicleDto>? vehicles, int shown)
        {
            if (vehicles is null)
                return null;

            var areas = vehicles.Where(vehicle => vehicle.IsImpounded)
                .GroupBy(vehicle => string.IsNullOrWhiteSpace(vehicle.Location?.ImpoundingArea) ? "No area set" : vehicle.Location.ImpoundingArea.Trim())
                .Select(group => new AreaCount(group.Key, group.Count()))
                .OrderByDescending(area => area.Count).ThenBy(area => area.Area)
                .ToList();

            if (areas.Count <= shown)
                return areas;

            return areas.Take(shown - 1).Append(new AreaCount("Other areas", areas.Skip(shown - 1).Sum(area => area.Count))).ToList();
        }

        /// <summary>Whole-number axis steps for a chart: at most five of them, each 1, 2 or 5 times a power of ten.</summary>
        public static (int Step, int Top) Scale(int max)
        {
            var step = 1;
            for (var i = 0; max > step * 5; i++)
                step = new[] { 1, 2, 5 }[i % 3] * (int)Math.Pow(10, i / 3);

            return (step, Math.Max(1, (max + step - 1) / step) * step);
        }

        private static bool IsWaiting(FileRequirement? file) => file is { IsApproved: false, IsDeclined: false };

        private static DateTime RecordedOn(CitationDto ticket)
            => DateTime.TryParse(ticket.DateRecord, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : DateTime.MinValue;
    }
}
