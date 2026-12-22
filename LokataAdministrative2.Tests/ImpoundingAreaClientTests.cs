using System.Net;
using LokataAdministrative2.Services;
using NUnit.Framework;

namespace LokataAdministrative2.Tests
{
    public class ImpoundingAreaClientTests
    {
        private static ImpoundingAreaClient Refused() => new(new FakeHandler(HttpStatusCode.InternalServerError).CreateClient());

        [Test]
        public async Task Areas_that_cannot_be_loaded_come_back_as_null()
            => Assert.That(await Refused().GetAllRequest("t"), Is.Null);

        [Test]
        public void Changes_that_are_not_saved_throw()
        {
            Assert.ThrowsAsync<HttpRequestException>(() => Refused().PostRequest(new(), "t"));
            Assert.ThrowsAsync<HttpRequestException>(() => Refused().PutRequest(new(), "t"));
            Assert.ThrowsAsync<HttpRequestException>(() => Refused().DeleteRequest("a1", "t"));
        }
    }
}
