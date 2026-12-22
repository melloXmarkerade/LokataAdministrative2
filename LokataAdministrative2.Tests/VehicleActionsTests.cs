using System.Net;
using System.Text.Json;
using LokataAdministrative2.Models;
using LokataAdministrative2.Models.Citation;
using LokataAdministrative2.Services;
using LokataAdministrative2.Services.Review;
using NUnit.Framework;

namespace LokataAdministrative2.Tests
{
    public class VehicleActionsTests
    {
        private static VehicleDto Impounded() => new()
        {
            Id = "v", TctNo = "T1", IsImpounded = true, Status = "Unsettled", Location = new() { ImpoundingArea = "Old" }
        };

        private static FakeHandler Tickets() => new(json: JsonSerializer.Serialize(new CitationDto { Id = "c", TctNo = "T1" }));

        private static FakeHandler Refused() => new(HttpStatusCode.Unauthorized);

        private static Task Claim(VehicleDto vehicle, FakeHandler tickets, FakeHandler vehicles)
            => VehicleActions.ClaimAsync(vehicle, new CitationClient(tickets.CreateClient()), new VehicleClient(vehicles.CreateClient()), "t", TimeSpan.Zero);

        [Test]
        public async Task Claiming_saves_the_ticket_and_releases_the_vehicle()
        {
            var (vehicle, tickets, vehicles) = (Impounded(), Tickets(), new FakeHandler());
            await Claim(vehicle, tickets, vehicles);
            Assert.That(tickets.Requests.Select(r => r.Method), Is.EqualTo(new[] { HttpMethod.Get, HttpMethod.Put }));
            Assert.That(vehicles.Requests.Select(r => r.Method), Is.EqualTo(new[] { HttpMethod.Put }));
            Assert.That((vehicle.IsImpounded, vehicle.Status), Is.EqualTo((false, "Settled")));
        }

        [Test]
        public void Claiming_when_the_ticket_cannot_be_loaded_changes_nothing()
        {
            var (vehicle, vehicles) = (Impounded(), new FakeHandler());
            Assert.ThrowsAsync<HttpRequestException>(() => Claim(vehicle, Refused(), vehicles));
            Assert.That((vehicle.IsImpounded, vehicle.Status, vehicles.Requests.Count), Is.EqualTo((true, "Unsettled", 0)));
        }

        [Test]
        public void Claiming_when_the_vehicle_is_refused_keeps_it_impounded()
        {
            var vehicle = Impounded();
            Assert.ThrowsAsync<HttpRequestException>(() => Claim(vehicle, Tickets(), Refused()));
            Assert.That((vehicle.IsImpounded, vehicle.Status), Is.EqualTo((true, "Unsettled")));
        }

        [Test]
        public void Moving_a_vehicle_that_is_refused_keeps_the_old_area()
        {
            var vehicle = Impounded();
            Assert.ThrowsAsync<HttpRequestException>(() => VehicleActions.MoveAsync(
                vehicle, new() { ImpoundingArea = "New" }, new VehicleClient(Refused().CreateClient()), "t"));
            Assert.That(vehicle.Location!.ImpoundingArea, Is.EqualTo("Old"));
        }

        [Test]
        public void Correcting_the_apprehension_date_corrects_the_impound_date()
        {
            var ticket = new CitationDto { PlaceApprehended = new() { Date = "2027-03-01" }, VehicleDescription = new() { DateImpounded = "2026-03-01" } };
            VehicleActions.MatchImpoundDate(ticket);
            Assert.That(ticket.VehicleDescription.DateImpounded, Is.EqualTo("2027-03-01"));
        }

        [Test]
        public void An_empty_apprehension_date_keeps_the_impound_date()
        {
            var ticket = new CitationDto { PlaceApprehended = new() { Date = "" }, VehicleDescription = new() { DateImpounded = "2026-03-01" } };
            VehicleActions.MatchImpoundDate(ticket);
            Assert.That(ticket.VehicleDescription.DateImpounded, Is.EqualTo("2026-03-01"));
        }

        [Test]
        public async Task Driver_without_an_account_comes_back_as_null()
        {
            var http = new FakeHandler(HttpStatusCode.NoContent, "").CreateClient();
            Assert.That(await new UserClient(http).GetRequestById("N01", "t"), Is.Null);
        }
    }
}
