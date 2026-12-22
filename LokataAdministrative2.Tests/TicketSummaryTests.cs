using LokataAdministrative2.Models;
using LokataAdministrative2.Services.Tickets;
using NUnit.Framework;

namespace LokataAdministrative2.Tests
{
    public class TicketSummaryTests
    {
        private static UserViolationDto Violation(string? name, double fine) => new() { Name = name, Fine = fine };

        [Test]
        public void Join_SkipsMissingParts()
            => Assert.That(TicketSummary.Join(", ", "Rizal St.", null, " ", "Poblacion"), Is.EqualTo("Rizal St., Poblacion"));

        [Test]
        public void Join_SaysSoWhenNothingIsFilledIn()
            => Assert.That(TicketSummary.Join(", ", null, ""), Is.EqualTo("Not recorded"));

        [Test]
        public void Violations_NamesTheFirstAndCountsTheRest()
        {
            var one = new List<UserViolationDto> { Violation("No helmet", 1500) };
            var three = new List<UserViolationDto> { Violation("No helmet", 1500), Violation("Overloading", 500), Violation(null, 0) };

            Assert.That(TicketSummary.Violations(null), Is.EqualTo("None"));
            Assert.That(TicketSummary.Violations(one), Is.EqualTo("No helmet"));
            Assert.That(TicketSummary.Violations(three), Is.EqualTo("No helmet and 2 more"));
        }

        [Test]
        public void TotalFine_AddsEveryViolation()
        {
            var violations = new List<UserViolationDto> { Violation("No helmet", 1500), Violation("Overloading", 500) };

            Assert.That(TicketSummary.TotalFine(violations), Is.EqualTo(2000));
            Assert.That(TicketSummary.TotalFine(null), Is.Zero);
        }

        [Test]
        public void Items_ListsEverythingConfiscated()
        {
            Assert.That(TicketSummary.Items(new List<string> { "Motor Vehicle", "Driver's License" }), Is.EqualTo("Motor vehicle, driver's license"));
            Assert.That(TicketSummary.Items(new List<string>()), Is.EqualTo("None"));
        }

        [Test]
        public void LicenseType_UsesTheWordingOfTheForm()
        {
            Assert.That(TicketSummary.LicenseType("Professional"), Is.EqualTo("Professional"));
            Assert.That(TicketSummary.LicenseType("UnProfessional"), Is.EqualTo("Non-Professional"));
            Assert.That(TicketSummary.LicenseType(null), Is.Empty);
        }

        [Test]
        public void FillMissingParts_KeepsWhatIsThereAndFillsTheRest()
        {
            var address = new AddressDto();
            var ticket = TicketSummary.FillMissingParts(new CitationDto { Address = address });

            Assert.That(ticket.Address, Is.SameAs(address));
            Assert.That(ticket.VehicleDescription, Is.Not.Null);
            Assert.That(ticket.PlaceApprehended, Is.Not.Null);
            Assert.That(ticket.ApprehendingOfficer, Is.Not.Null);
            Assert.That(ticket.Violations, Is.Empty);
            Assert.That(ticket.ItemConfiscated, Is.Empty);
        }
    }
}
