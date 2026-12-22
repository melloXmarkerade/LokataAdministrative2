using System.Globalization;
using System.Security.Claims;
using LokataAdministrative2.Models;
using LokataAdministrative2.Services.Dashboard;

namespace LokataAdministrative2.Pages
{
    public partial class Index
    {
        private const int ChartDays = 30;
        private const int AreasShown = 5;
        private const int TicketsShown = 5;

        private class Card
        {
            public string Label { get; init; } = string.Empty;
            public string Href { get; init; } = string.Empty;
            public bool Loading { get; set; } = true;
            /// <summary>Null when it could not be loaded.</summary>
            public int? Count { get; set; }
            /// <summary>What the count is part of, such as "of 22 recorded".</summary>
            public string Note { get; set; } = string.Empty;
        }

        private readonly DateTime today = DateTime.Today;
        private readonly List<Card> cards = new();
        private ClaimsPrincipal user = new(new ClaimsIdentity());
        private List<CitationDto>? tickets;
        private List<DayCount>? ticketsPerDay;
        private List<AreaCount>? vehiclesPerArea;
        private bool ticketsLoading = true;
        private bool vehiclesLoading = true;

        private string TodayText => today.ToString("dddd, d MMMM yyyy", CultureInfo.InvariantCulture);

        protected override async Task OnInitializedAsync()
        {
            user = (await stateProvider.GetAuthenticationStateAsync()).User;
            var token = await tokenProvider.GetTokenAsync();

            var loads = new List<Task>
            {
                Show(new() { Label = "Unsettled tickets", Href = "issuedticket" }, async () =>
                {
                    tickets = await DashboardSummary.TryLoad(() => citationClient.GetAllRequest(token));
                    ticketsPerDay = DashboardSummary.TicketsPerDay(tickets, today, ChartDays);
                    ticketsLoading = false;
                    return (DashboardSummary.UnsettledTickets(tickets), $"of {tickets?.Count} recorded");
                }),
                Show(new() { Label = "Impounded vehicles", Href = "impoundVehicle" }, async () =>
                {
                    var vehicles = await DashboardSummary.TryLoad(() => vehicleImpoundedClient.GetAllRequest(token));
                    vehiclesPerArea = DashboardSummary.VehiclesPerArea(vehicles, AreasShown);
                    vehiclesLoading = false;
                    return (DashboardSummary.ImpoundedVehicles(vehicles), $"of {vehicles?.Count} on record");
                })
            };

            // Each role may only read its own lists.
            if (user.IsInRole("Admin"))
            {
                loads.Add(Show(new() { Label = "Requirements to review", Href = "userrequirements" }, async () =>
                {
                    var submissions = await DashboardSummary.TryLoad(() => userRequirement.GetAllRequest(token));
                    return (DashboardSummary.RequirementsToReview(submissions), $"of {submissions?.Count} submitted");
                }));
                loads.Add(Show(new() { Label = "Receipts to review", Href = "userreceipts" }, async () =>
                {
                    var receipts = await DashboardSummary.TryLoad(() => userReceipt.GetAllRequest(token));
                    return (DashboardSummary.ReceiptsToReview(receipts), $"of {receipts?.Count} submitted");
                }));
            }

            if (user.IsInRole("SuperAdmin"))
            {
                loads.Add(Show(new() { Label = "Pending accounts", Href = "pendingaccounts" }, async () =>
                    ((await DashboardSummary.TryLoad(() => adminClient.GetAllRequest(token)))?.Count, "waiting for approval")));
            }

            StateHasChanged(); // show the cards now, before their counts arrive
            await Task.WhenAll(loads);
        }

        /// <summary>Adds the card straight away and fills in its count when it arrives.</summary>
        private async Task Show(Card card, Func<Task<(int? Count, string Note)>> load)
        {
            cards.Add(card);
            (card.Count, card.Note) = await load();
            card.Loading = false;
            StateHasChanged();
        }
    }
}
