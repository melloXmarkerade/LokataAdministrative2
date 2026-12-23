using System.Collections;
using System.Net;
using LokataAdministrative2.Services;
using LokataAdministrative2.Services.ViolationsClient;
using NUnit.Framework;

namespace LokataAdministrative2.Tests
{
    /// <summary>The lists that fill the rates pages and the dropdowns on the ticket forms.</summary>
    public class ListClientTests
    {
        private static IEnumerable<TestCaseData> Lists()
        {
            yield return List("Barangays", "/api/address/barangay/7", async client => await new BarangayClient(client).GetRequestByCityId("7", "t"));
            yield return List("Cities", "/api/address/city", async client => await new CityClient(client).GetAllRequest("t"));
            yield return List("Cities of a province", "/api/address/city/7", async client => await new CityClient(client).GetRequestByProvinceId("7", "t"));
            yield return List("Storage rates", "/api/storagerate", async client => await new StorageRateClient(client).GetAllRequest("t"));
            yield return List("Towing rates", "/api/towingrate", async client => await new TowingRatesClient(client).GetAllRequest("t"));
            yield return List("Violations of a category", "/api/violations/7", async client => await new ViolationClient(client).GetRequestByCategoryId("7", "t"));
            yield return List("Violation fees", "/api/violations/fees/7", async client => await new ViolationFeeClient(client).GetRequestByViolationId("7", "t"));
        }

        private static TestCaseData List(string name, string path, Func<HttpClient, Task<IList?>> load)
            => new TestCaseData(path, load).SetArgDisplayNames(name);

        [TestCaseSource(nameof(Lists))]
        public async Task Loads_every_row(string path, Func<HttpClient, Task<IList?>> load)
        {
            var api = new FakeHandler(json: "[{},{}]");

            Assert.That(await load(api.CreateClient()), Has.Count.EqualTo(2));
            Assert.That(api.Requests.Single().RequestUri!.AbsolutePath, Is.EqualTo(path));
        }

        [TestCaseSource(nameof(Lists))]
        public async Task Is_null_when_refused(string path, Func<HttpClient, Task<IList?>> load)
            => Assert.That(await load(new FakeHandler(HttpStatusCode.Unauthorized).CreateClient()), Is.Null);
    }
}
