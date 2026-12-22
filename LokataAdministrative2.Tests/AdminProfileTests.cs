using System.Net;
using LokataAdministrative2.Models.Users;
using LokataAdministrative2.Services.AdminClient;
using NUnit.Framework;

namespace LokataAdministrative2.Tests
{
    public class AdminProfileTests
    {
        private static AdminDto Profile(string? password) => new() { Id = "a1", Username = "ana", Password = password };

        private static Task<string?> Save(string? password, FakeHandler save, FakeHandler signIn)
            => AdminProfile.SaveAsync(Profile(password), new AdminClient(save.CreateClient()), new AdminAuthClient(signIn.CreateClient()), "t");

        [Test]
        public async Task The_profile_is_loaded_by_the_login_not_by_name()
        {
            var api = new FakeHandler(json: """{"id":"a1","firstName":"Ana"}""");
            var own = await new AdminClient(api.CreateClient()).GetOwnAccount("t");

            Assert.Multiple(() =>
            {
                Assert.That(own.Id, Is.EqualTo("a1"));
                Assert.That(api.Requests.Single().RequestUri!.AbsolutePath, Is.EqualTo("/api/admin/me"));
                Assert.That(api.Requests.Single().Headers.Authorization?.ToString(), Is.EqualTo("Bearer t"));
            });
        }

        [Test]
        public void A_profile_that_cannot_be_loaded_is_an_error()
            => Assert.ThrowsAsync<HttpRequestException>(() => new AdminClient(new FakeHandler(HttpStatusCode.Unauthorized).CreateClient()).GetOwnAccount("t"));

        [TestCase(HttpStatusCode.Forbidden)]
        [TestCase(HttpStatusCode.NotFound)]
        public void A_refused_save_is_an_error_and_does_not_sign_in(HttpStatusCode refusal)
        {
            var signIn = new FakeHandler(json: "new-token");
            Assert.ThrowsAsync<HttpRequestException>(() => Save("new-password", new FakeHandler(refusal), signIn));
            Assert.That(signIn.Requests, Is.Empty);
        }

        [Test]
        public async Task A_new_password_signs_in_again()
            => Assert.That(await Save("new-password", new FakeHandler(), new FakeHandler(json: "new-token")), Is.EqualTo("new-token"));

        [TestCase(null)]
        [TestCase("")]
        public async Task A_blank_password_keeps_the_current_login(string? password)
        {
            var (save, signIn) = (new FakeHandler(), new FakeHandler(HttpStatusCode.BadRequest, "Wrong password."));
            Assert.That(await Save(password, save, signIn), Is.Null);
            Assert.That(save.Requests, Has.Count.EqualTo(1));
            Assert.That(signIn.Requests, Is.Empty);
        }

        [Test]
        public async Task A_failed_sign_in_never_becomes_the_login()
            => Assert.That(await Save("new-password", new FakeHandler(), new FakeHandler(HttpStatusCode.BadRequest, "Wrong password.")), Is.Null);
    }
}
