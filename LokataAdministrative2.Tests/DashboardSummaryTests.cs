using System.Net;
using LokataAdministrative2.Models;
using LokataAdministrative2.Models.Users;
using LokataAdministrative2.Services;
using LokataAdministrative2.Services.Dashboard;
using NUnit.Framework;

namespace LokataAdministrative2.Tests
{
    public class DashboardSummaryTests
    {
        private static FileRequirement Waiting() => new();
        private static FileRequirement Approved() => new() { IsApproved = true };
        private static FileRequirement Declined() => new() { IsDeclined = true };

        [Test]
        public void Only_unsettled_tickets_are_counted()
            => Assert.That(DashboardSummary.UnsettledTickets(new() { new(), new() { IsSettled = true }, new() }), Is.EqualTo(2));

        [Test]
        public void Claimed_vehicles_are_not_counted()
            => Assert.That(DashboardSummary.ImpoundedVehicles(new() { new() { IsImpounded = true }, new() }), Is.EqualTo(1));

        [Test]
        public void Requirements_count_once_while_any_file_is_waiting()
        {
            var submissions = new List<UserRequirement>
            {
                new() { Requirements = new() { Waiting(), Waiting(), Approved() } },
                new() { Requirements = new() { Approved(), Declined() } },
                new() { Requirements = new() },
                new() { Requirements = null }
            };

            Assert.That(DashboardSummary.RequirementsToReview(submissions), Is.EqualTo(1));
        }

        [Test]
        public void Receipts_count_only_while_waiting()
        {
            var receipts = new List<UserReceipt>
            {
                new() { Receipt = Waiting() },
                new() { Receipt = Approved() },
                new() { Receipt = Declined() },
                new() { Receipt = null }
            };

            Assert.That(DashboardSummary.ReceiptsToReview(receipts), Is.EqualTo(1));
        }

        [Test]
        public void A_list_that_was_not_loaded_has_no_count_rather_than_zero()
        {
            Assert.That(DashboardSummary.UnsettledTickets(null), Is.Null);
            Assert.That(DashboardSummary.ImpoundedVehicles(null), Is.Null);
            Assert.That(DashboardSummary.RequirementsToReview(null), Is.Null);
            Assert.That(DashboardSummary.ReceiptsToReview(null), Is.Null);
            Assert.That(DashboardSummary.UnsettledTickets(new()), Is.EqualTo(0));
        }

        [Test]
        public void Latest_tickets_come_newest_first_and_undated_ones_last()
        {
            var tickets = new List<CitationDto>
            {
                new() { TctNo = "none" },
                new() { TctNo = "old", DateRecord = "2026-01-31" },
                new() { TctNo = "bad", DateRecord = "soon" },
                new() { TctNo = "new", DateRecord = "2026-12-01" }
            };

            Assert.That(DashboardSummary.Latest(tickets, 3).Select(t => t.TctNo), Is.EqualTo(new[] { "new", "old", "none" }));
            Assert.That(DashboardSummary.Latest(null, 3), Is.Empty);
        }

        private static readonly DateTime Today = new(2026, 12, 23);

        [Test]
        public void Tickets_are_counted_on_the_day_they_were_recorded()
        {
            var tickets = new List<CitationDto>
            {
                new() { DateRecord = "2026-12-23" },
                new() { DateRecord = "2026-12-23", IsSettled = true },
                new() { DateRecord = "2026-12-21" },
                new() { DateRecord = "2026-12-20" },
                new() { DateRecord = "2026-12-24" },
                new() { DateRecord = "soon" },
                new()
            };

            Assert.That(DashboardSummary.TicketsPerDay(tickets, Today, 3), Is.EqualTo(new[]
            {
                new DayCount(new(2026, 12, 21), 1, 0),
                new DayCount(new(2026, 12, 22), 0, 0),
                new DayCount(new(2026, 12, 23), 1, 1)
            }));
            Assert.That(DashboardSummary.UndatedTickets(tickets), Is.EqualTo(2));
            Assert.That(DashboardSummary.TicketsPerDay(null, Today, 3), Is.Null);
        }

        private static VehicleDto HeldAt(string? area) => new() { IsImpounded = true, Location = area is null ? null : new() { ImpoundingArea = area } };

        [Test]
        public void Held_vehicles_are_grouped_by_area_with_the_fullest_first()
        {
            var claimed = HeldAt("North");
            claimed.IsImpounded = false;
            var vehicles = new List<VehicleDto> { HeldAt("North"), claimed, HeldAt("South"), HeldAt("South"), HeldAt(null) };

            Assert.That(DashboardSummary.VehiclesPerArea(vehicles, 5), Is.EqualTo(new[]
                { new AreaCount("South", 2), new AreaCount("No area set", 1), new AreaCount("North", 1) }));
            Assert.That(DashboardSummary.VehiclesPerArea(null, 5), Is.Null);
        }

        [Test]
        public void Areas_that_do_not_fit_are_added_up_so_no_vehicle_goes_missing()
        {
            var vehicles = new[] { "A", "A", "A", "B", "B", "C", "D" }.Select(HeldAt).ToList();

            Assert.That(DashboardSummary.VehiclesPerArea(vehicles, 3), Is.EqualTo(new[]
                { new AreaCount("A", 3), new AreaCount("B", 2), new AreaCount("Other areas", 2) }));
        }

        [TestCase(0, 1, 1)]
        [TestCase(3, 1, 3)]
        [TestCase(5, 1, 5)]
        [TestCase(7, 2, 8)]
        [TestCase(23, 5, 25)]
        [TestCase(140, 50, 150)]
        public void The_chart_axis_uses_round_steps_that_fit_the_tallest_day(int max, int step, int top)
            => Assert.That(DashboardSummary.Scale(max), Is.EqualTo((step, top)));

        [Test]
        public async Task A_refused_request_loads_nothing()
        {
            var tickets = new CitationClient(new FakeHandler(HttpStatusCode.Unauthorized).CreateClient());

            Assert.That(await DashboardSummary.TryLoad(() => tickets.GetAllRequest("t")), Is.Null);
        }

        [Test]
        public async Task An_unreadable_answer_loads_nothing()
        {
            var tickets = new CitationClient(new FakeHandler(json: "<html>").CreateClient());

            Assert.That(await DashboardSummary.TryLoad(() => tickets.GetAllRequest("t")), Is.Null);
        }

        [Test]
        public async Task A_connection_failure_loads_nothing()
            => Assert.That(await DashboardSummary.TryLoad<CitationDto>(() => throw new HttpRequestException()), Is.Null);
    }
}
