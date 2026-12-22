using LokataAdministrative2.Models;
using LokataAdministrative2.Models.Citation;
using LokataAdministrative2.Services.Tickets;
using NUnit.Framework;

namespace LokataAdministrative2.Tests
{
    public class TicketImpoundTests
    {
        private static readonly StorageRateDto Storage = new() { Id = "s1", VehicleType = "Motorcycle", Fee = 100 };
        private static readonly TowingRateDto Towing = new() { Id = "t1", VehicleType = "Light vehicle", Fee = 1500 };
        private static readonly ImpoundedAreaDto Area = new() { Id = "a1", ImpoundingArea = "City Yard" };

        private static CitationDto Ticket() => new() { Id = "c1", TctNo = "TCT-1", LicenseNo = "N01" };

        [Test]
        public void Impounding_saves_the_rates_and_the_area()
        {
            var ticket = Ticket();
            TicketImpound.Impound(ticket, Storage, Towing, Area);

            Assert.Multiple(() =>
            {
                Assert.That(ticket.ItemConfiscated, Is.EqualTo(new[] { "Motor Vehicle" }));
                Assert.That(ticket.VehicleDescription!.IsImpounded, Is.True);
                Assert.That(ticket.VehicleDescription.Location, Is.SameAs(Area));
                Assert.That(ticket.VehicleDescription.TctNo, Is.EqualTo("TCT-1"));
                Assert.That(ticket.VehicleDescription.Status, Is.EqualTo("Unsettled"));
                Assert.That(ticket.PaymentSummary!.StorageRate, Is.SameAs(Storage));
                Assert.That(ticket.PaymentSummary.TowingRate, Is.SameAs(Towing));
            });
        }

        [Test]
        public void Changing_the_rates_does_not_list_the_vehicle_twice()
        {
            var ticket = Ticket();
            TicketImpound.Impound(ticket, Storage, Towing, Area);
            TicketImpound.Impound(ticket, Storage, null, Area);

            Assert.That(ticket.ItemConfiscated, Has.Count.EqualTo(1));
            Assert.That(ticket.PaymentSummary!.TowingRate, Is.Null);
        }

        [Test]
        public void Releasing_removes_every_impound_charge_and_keeps_other_items()
        {
            var ticket = Ticket();
            ticket.ItemConfiscated = new() { "Driver's License" };
            TicketImpound.Impound(ticket, Storage, Towing, Area);
            TicketImpound.Release(ticket);

            Assert.Multiple(() =>
            {
                Assert.That(ticket.ItemConfiscated, Is.EqualTo(new[] { "Driver's License" }));
                Assert.That(ticket.VehicleDescription!.IsImpounded, Is.False);
                Assert.That(ticket.VehicleDescription.Location, Is.Null);
                Assert.That(ticket.PaymentSummary!.StorageRate, Is.Null);
                Assert.That(ticket.PaymentSummary.TowingRate, Is.Null);
                Assert.That(ticket.PaymentSummary.TotalStorageFee, Is.Zero);
            });
        }

        [Test]
        public void A_storage_rate_and_an_area_are_needed_but_towing_is_optional()
        {
            Assert.That(TicketImpound.CanSave(Storage, Area), Is.True);
            Assert.That(TicketImpound.CanSave(null, Area), Is.False);
            Assert.That(TicketImpound.CanSave(Storage, null), Is.False);
        }

        [Test]
        public void Changes_to_a_copy_leave_the_ticket_alone()
        {
            var ticket = TicketSummary.FillMissingParts(Ticket());
            var date = ticket.PaymentSummary!.Date;
            var copy = TicketImpound.Copy(ticket);
            TicketImpound.Impound(copy, Storage, Towing, Area);

            Assert.That(ticket.ItemConfiscated, Is.Empty);
            Assert.That(ticket.PaymentSummary.StorageRate, Is.Null);
            Assert.That(copy.Id, Is.EqualTo("c1"));
            Assert.That((copy.PaymentSummary!.Date, copy.PaymentSummary.Date.Kind), Is.EqualTo((date, DateTimeKind.Utc)));
        }

        [Test]
        public void Describe_says_what_will_be_charged()
        {
            var ticket = Ticket();
            Assert.That(TicketImpound.Describe(ticket), Is.EqualTo("No impounding area · No storage rate · No towing fee"));

            TicketImpound.Impound(ticket, Storage, Towing, Area);
            Assert.That(TicketImpound.Describe(ticket), Is.EqualTo("City Yard · Storage ₱100.00 a day · Towing ₱1,500.00"));
        }
    }
}
