using System.Net;
using LokataAdministrative2.Services.AdminClient;
using NUnit.Framework;

namespace LokataAdministrative2.Tests
{
    public class AdminClientTests
    {
        [Test]
        public async Task Declining_deletes_that_account()
        {
            var api = new FakeHandler();
            await new AdminClient(api.CreateClient()).DeleteRequest("a1", "t");

            Assert.That(api.Requests.Single().Method, Is.EqualTo(HttpMethod.Delete));
            Assert.That(api.Requests.Single().RequestUri!.AbsolutePath, Is.EqualTo("/api/admin/a1"));
        }

        [Test]
        public void A_refused_decline_is_an_error()
            => Assert.ThrowsAsync<HttpRequestException>(() => new AdminClient(new FakeHandler(HttpStatusCode.Unauthorized).CreateClient()).DeleteRequest("a1", "t"));
    }
}
