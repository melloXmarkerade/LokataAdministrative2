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
