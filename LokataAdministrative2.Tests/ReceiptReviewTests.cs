using System.Net;
using LokataAdministrative2.Models;
using LokataAdministrative2.Models.Users;
using LokataAdministrative2.Services;
using LokataAdministrative2.Services.AdminClient;
using LokataAdministrative2.Services.Review;
using NUnit.Framework;
using static LokataAdministrative2.Services.Review.ReceiptReview;

namespace LokataAdministrative2.Tests
{
    public class ReceiptReviewTests
    {
        private static CitationDto Ticket(bool impounded) => new() { TctNo = "T1", VehicleDescription = new() { IsImpounded = impounded } };

        private static UserRequirement Docs(params bool[] approved) => new()
        {
            Id = "d",
            Requirements = approved.Select(a => new FileRequirement { FileUrl = "u", IsApproved = a }).ToList()
        };

        private static UserReceipt File(bool approved = false, bool declined = false, string tctNo = "T1")
            => new() { TctNo = tctNo, Receipt = new() { FileUrl = "u", IsApproved = approved, IsDeclined = declined } };

        [Test]
        public void Approve_rules()
        {
            Assert.That(CheckApprove(File(), Ticket(false), null), Is.EqualTo(ApproveBlock.None));
            Assert.That(CheckApprove(File(), Ticket(true), Docs(true, true)), Is.EqualTo(ApproveBlock.None));
            Assert.That(CheckApprove(File(), Ticket(true), Docs(true, false)), Is.EqualTo(ApproveBlock.DocumentsNotApproved));
            Assert.That(CheckApprove(File(), Ticket(true), null), Is.EqualTo(ApproveBlock.DocumentsMissing));
            Assert.That(CheckApprove(File(), Ticket(true), new UserRequirement { Id = null }), Is.EqualTo(ApproveBlock.DocumentsMissing));
            Assert.That(CheckApprove(File(), Ticket(true), Docs()), Is.EqualTo(ApproveBlock.DocumentsMissing));
            Assert.That(CheckApprove(File(), null, Docs(true)), Is.EqualTo(ApproveBlock.TicketMissing));
            Assert.That(CheckApprove(File(), new CitationDto(), Docs(true)), Is.EqualTo(ApproveBlock.TicketMissing));
            Assert.That(CheckApprove(new UserReceipt { TctNo = "T1", Receipt = new() }, Ticket(false), null), Is.EqualTo(ApproveBlock.NoFile));
            Assert.That(CheckApprove(new UserReceipt { TctNo = "T1" }, Ticket(false), null), Is.EqualTo(ApproveBlock.NoFile));
        }

        [Test]
        public void Only_an_approved_receipt_without_impounded_vehicle_settles()
        {
            Assert.That(SettlesTicket(File(approved: true), Ticket(false)), Is.True);
            Assert.That(SettlesTicket(File(declined: true), Ticket(false)), Is.False);
            Assert.That(SettlesTicket(File(approved: true), Ticket(true)), Is.False);
            Assert.That(SettlesTicket(File(approved: true), null), Is.False);
            Assert.That(SettlesTicket(File(approved: true), new CitationDto()), Is.False);
        }

        [Test]
        public void A_receipt_never_decides_another_ticket()
        {
            Assert.That(CheckApprove(File(tctNo: "T2"), Ticket(false), null), Is.EqualTo(ApproveBlock.TicketMissing));
            Assert.That(SettlesTicket(File(approved: true, tctNo: "T2"), Ticket(false)), Is.False);
        }

        [Test]
        public void Deciding_on_a_copy_leaves_the_original_alone()
        {
            var original = new UserReceipt
            {
                Id = "r", TctNo = "T1", LicenseNo = "N01", Email = "e", DateSubmitted = "s",
                Receipt = new FileRequirement { FileUrl = "u", FileName = "f" }
            };
            var copy = Copy(original);
            copy.Receipt!.IsApproved = true;

            Assert.That(original.Receipt!.IsApproved, Is.False);
            Assert.That((copy.Id, copy.TctNo, copy.LicenseNo, copy.Email, copy.DateSubmitted), Is.EqualTo(("r", "T1", "N01", "e", "s")));
            Assert.That((copy.Receipt.FileUrl, copy.Receipt.FileName), Is.EqualTo(("u", "f")));
        }

        [Test]
        public void Saving_with_an_expired_login_throws()
        {
            var http = new FakeHandler(HttpStatusCode.Unauthorized).CreateClient();
            Assert.ThrowsAsync<HttpRequestException>(() => new UserRecSubmissionClient(http).PutRequest(new(), "t"));
            Assert.ThrowsAsync<HttpRequestException>(() => new CitationClient(http).PutRequest(new(), "t"));
        }

        [Test]
        public async Task Unknown_ticket_comes_back_as_null()
        {
            var http = new FakeHandler(HttpStatusCode.NoContent, "").CreateClient();
            Assert.That(await new CitationClient(http).GetByTctNo("T9", "t"), Is.Null);
        }
    }
}
