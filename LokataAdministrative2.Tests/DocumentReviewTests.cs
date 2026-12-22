using LokataAdministrative2.Models.Users;
using LokataAdministrative2.Services.Review;
using NUnit.Framework;

namespace LokataAdministrative2.Tests
{
    public class DocumentReviewTests
    {
        [Test]
        public void Copy_keeps_every_file_and_earlier_decisions()
        {
            var saved = new UserRequirement
            {
                Id = "d", TctNo = "T1", LicenseNo = "N01", Email = "e", DateSubmitted = "s",
                Requirements = new()
                {
                    new() { FileName = "OR", FileUrl = "u1", IsApproved = true },
                    new() { FileName = "CR", FileUrl = "u2" }
                }
            };

            var copy = DocumentReview.Copy(saved);
            copy.Requirements![1].IsDeclined = true;

            Assert.That((copy.Id, copy.TctNo, copy.LicenseNo, copy.Email, copy.DateSubmitted), Is.EqualTo(("d", "T1", "N01", "e", "s")));
            Assert.That(copy.Requirements.Select(r => (r.FileName, r.FileUrl)), Is.EqualTo(new[] { ("OR", "u1"), ("CR", "u2") }));
            Assert.That(copy.Requirements[0].IsApproved, Is.True);
            Assert.That(saved.Requirements[1].IsDeclined, Is.False);
        }

        [Test]
        public void Can_send_when_any_document_is_decided()
        {
            static UserRequirement With(params FileRequirement[] files) => new() { Requirements = files.ToList() };

            Assert.That(DocumentReview.CanSend(With(new FileRequirement { IsDeclined = true })), Is.True);
            Assert.That(DocumentReview.CanSend(With(new FileRequirement { IsApproved = true }, new FileRequirement())), Is.True);
            Assert.That(DocumentReview.CanSend(With(new FileRequirement())), Is.False);
            Assert.That(DocumentReview.CanSend(new UserRequirement()), Is.False);
        }
    }
}
