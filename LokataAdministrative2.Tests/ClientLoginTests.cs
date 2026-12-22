using LokataAdministrative2.Services;
using NUnit.Framework;

namespace LokataAdministrative2.Tests
{
    public class ClientLoginTests
    {
        private static void AssertLoginSent(FakeHandler handler, int requests)
        {
            Assert.That(handler.Requests, Has.Count.EqualTo(requests));
            Assert.That(handler.Requests.Select(r => r.Headers.Authorization?.ToString()), Is.All.EqualTo("Bearer t"));
        }

        [Test]
        public async Task PaymentChannelClient_sends_login_on_every_request()
        {
            var handler = new FakeHandler();
            // A client per call, so one request can't borrow the header set by another.
            await new PaymentChannelClient(handler.CreateClient()).GetAllRequest("t");
            await new PaymentChannelClient(handler.CreateClient()).GetRequestById("1", "t");
            await new PaymentChannelClient(handler.CreateClient()).PostRequest(new(), "t");
            await new PaymentChannelClient(handler.CreateClient()).PutRequest(new(), "t");
            await new PaymentChannelClient(handler.CreateClient()).DeleteRequest("1", "t");
            AssertLoginSent(handler, 5);
        }

        [Test]
        public async Task RequirementClient_sends_login_on_every_request()
        {
            var handler = new FakeHandler();
            await new RequirementClient(handler.CreateClient()).GetAllRequest("t");
            await new RequirementClient(handler.CreateClient()).GetRequestById("1", "t");
            await new RequirementClient(handler.CreateClient()).PostRequest(new(), "t");
            await new RequirementClient(handler.CreateClient()).PutRequest(new(), "t");
            await new RequirementClient(handler.CreateClient()).DeleteRequest("1", "t");
            AssertLoginSent(handler, 5);
        }

        [Test]
        public async Task NotificationClient_sends_login()
        {
            var handler = new FakeHandler();
            await new NotificationClient(handler.CreateClient()).PostRequest(new(), "t");
            AssertLoginSent(handler, 1);
        }

        [Test]
        public async Task UserClient_sends_login()
        {
            var handler = new FakeHandler();
            await new UserClient(handler.CreateClient()).GetRequestById("N01", "t");
            AssertLoginSent(handler, 1);
        }
    }
}
