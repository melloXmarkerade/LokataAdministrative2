using System.Security.Claims;
using LokataAdministrative2.Models;
using LokataAdministrative2.Services.Dashboard;

namespace LokataAdministrative2.Pages
{
    public partial class Index
    {
        private class Card
        {
            public string Label { get; init; } = string.Empty;
            public string Href { get; init; } = string.Empty;
            public string Icon { get; init; } = string.Empty;
            public string Tone { get; init; } = string.Empty;
            public bool Loading { get; set; } = true;
            /// <summary>Null when it could not be loaded.</summary>
            public int? Count { get; set; }
        }

        private readonly List<Card> cards = new();
        private ClaimsPrincipal user = new(new ClaimsIdentity());
        private List<CitationDto>? tickets;
        private bool ticketsLoading = true;

        protected override async Task OnInitializedAsync()
        {
            user = (await stateProvider.GetAuthenticationStateAsync()).User;
            var token = await tokenProvider.GetTokenAsync();

            var loads = new List<Task>
            {
                Show(new() { Label = "Unsettled tickets", Href = "issuedticket", Icon = "ticket", Tone = "tone-red" }, async () =>
                {
                    tickets = await DashboardSummary.TryLoad(() => citationClient.GetAllRequest(token));
                    ticketsLoading = false;
                    return DashboardSummary.UnsettledTickets(tickets);
                }),
                Show(new() { Label = "Impounded vehicles", Href = "impoundVehicle", Icon = "car", Tone = "tone-blue" }, async () =>
                    DashboardSummary.ImpoundedVehicles(await DashboardSummary.TryLoad(() => vehicleImpoundedClient.GetAllRequest(token))))
            };

            // Each role may only read its own lists.
            if (user.IsInRole("Admin"))
            {
                loads.Add(Show(new() { Label = "Requirements to review", Href = "userrequirements", Icon = "file", Tone = "tone-amber" }, async () =>
                    DashboardSummary.RequirementsToReview(await DashboardSummary.TryLoad(() => userRequirement.GetAllRequest(token)))));
                loads.Add(Show(new() { Label = "Receipts to review", Href = "userreceipts", Icon = "receipt", Tone = "tone-amber" }, async () =>
                    DashboardSummary.ReceiptsToReview(await DashboardSummary.TryLoad(() => userReceipt.GetAllRequest(token)))));
            }

            if (user.IsInRole("SuperAdmin"))
            {
                loads.Add(Show(new() { Label = "Pending accounts", Href = "pendingaccounts", Icon = "clock", Tone = "tone-amber" }, async () =>
                    (await DashboardSummary.TryLoad(() => adminClient.GetAllRequest(token)))?.Count));
            }

            await Task.WhenAll(loads);
        }

        /// <summary>Adds the card straight away and fills in its count when it arrives.</summary>
        private async Task Show(Card card, Func<Task<int?>> count)
        {
            cards.Add(card);
            card.Count = await count();
            card.Loading = false;
            StateHasChanged();
        }
    }
}
