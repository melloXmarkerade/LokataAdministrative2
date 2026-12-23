using System.Net;
using CurrieTechnologies.Razor.SweetAlert2;
using LokataAdministrative2.Services;
using LokataAdministrative2.Services.AdminClient;
using LokataAdministrative2.Services.ViolationsClient;
using Microsoft.JSInterop;
using NUnit.Framework;

namespace LokataAdministrative2.Tests
{
    /// <summary>A change the API refuses must never look saved.</summary>
    public class SavingTests
    {
        private static IEnumerable<TestCaseData> Changes()
        {
            yield return Change("New ticket", client => new CitationClient(client).PostRequest(new(), "t"));
            yield return Change("Delete ticket", client => new CitationClient(client).DeleteRequest("1", "t"));
            yield return Change("New vehicle", client => new VehicleClient(client).PostRequest(new(), "t"));
            yield return Change("Delete vehicle", client => new VehicleClient(client).DeleteRequest("1", "t"));
            yield return Change("New storage rate", client => new StorageRateClient(client).PostRequest(new(), "t"));
            yield return Change("Edit storage rate", client => new StorageRateClient(client).PutRequest(new(), "t"));
            yield return Change("Delete storage rate", client => new StorageRateClient(client).DeleteRequest("1", "t"));
            yield return Change("New towing rate", client => new TowingRatesClient(client).PostRequest(new(), "t"));
            yield return Change("Edit towing rate", client => new TowingRatesClient(client).PutRequest(new(), "t"));
            yield return Change("Delete towing rate", client => new TowingRatesClient(client).DeleteRequest("1", "t"));
            yield return Change("New payment channel", client => new PaymentChannelClient(client).PostRequest(new(), "t"));
            yield return Change("Edit payment channel", client => new PaymentChannelClient(client).PutRequest(new(), "t"));
            yield return Change("Delete payment channel", client => new PaymentChannelClient(client).DeleteRequest("1", "t"));
            yield return Change("New requirement", client => new RequirementClient(client).PostRequest(new(), "t"));
            yield return Change("Edit requirement", client => new RequirementClient(client).PutRequest(new(), "t"));
            yield return Change("Delete requirement", client => new RequirementClient(client).DeleteRequest("1", "t"));
            yield return Change("New violation", client => new ViolationClient(client).PostRequest(new(), "t"));
            yield return Change("Edit violation", client => new ViolationClient(client).PutRequest(new(), "t"));
            yield return Change("Delete violation", client => new ViolationClient(client).DeleteRequest("1", "t"));
            yield return Change("New admin", client => new AdminClient(client).PostRequest(new(), "t"));
            yield return Change("New notification", client => new NotificationClient(client).PostRequest(new(), "t"));
            yield return Change("New submitted receipt", client => new UserRecSubmissionClient(client).PostRequest(new(), "t"));
            yield return Change("Delete submitted receipt", client => new UserRecSubmissionClient(client).DeleteRequest("1", "t"));
            yield return Change("New submitted requirements", client => new UserReqSubmissionClient(client).PostRequest(new(), "t"));
            yield return Change("Delete submitted requirements", client => new UserReqSubmissionClient(client).DeleteRequest("1", "t"));
        }

        private static TestCaseData Change(string name, Func<HttpClient, Task> change) => new TestCaseData(change).SetArgDisplayNames(name);

        [TestCaseSource(nameof(Changes))]
        public void A_refused_change_throws(Func<HttpClient, Task> change)
            => Assert.ThrowsAsync<HttpRequestException>(() => change(new FakeHandler(HttpStatusCode.InternalServerError).CreateClient()));

        [Test]
        public async Task Deleting_submitted_requirements_uses_their_address()
        {
            var api = new FakeHandler();
            await new UserReqSubmissionClient(api.CreateClient()).DeleteRequest("7", "t");
            Assert.That(api.Requests.Single().RequestUri!.AbsolutePath, Is.EqualTo("/api/usersubmission/requirements/7"));
        }

        [Test]
        public async Task A_saved_change_shows_no_error()
        {
            var browser = new Browser();
            Assert.That(await new SweetAlertService(browser).Saved(() => Task.CompletedTask), Is.True);
            Assert.That(browser.Alerts, Is.Empty);
        }

        [Test]
        public async Task A_refused_change_shows_the_error()
        {
            var browser = new Browser();
            Assert.That(await new SweetAlertService(browser).Saved(() => throw new HttpRequestException(), "Not sent").WaitAsync(TimeSpan.FromSeconds(5)), Is.False);
            Assert.That(browser.Alerts.Single(), Does.Contain("Not sent"));
        }

        /// <summary>Records the pop-ups that would be shown, and closes them right away.</summary>
        private class Browser : IJSRuntime
        {
            public List<string> Alerts { get; } = new();

            public ValueTask<T> InvokeAsync<T>(string identifier, object?[]? args) => InvokeAsync<T>(identifier, CancellationToken.None, args);

            public ValueTask<T> InvokeAsync<T>(string identifier, CancellationToken cancellationToken, object?[]? args)
            {
                Alerts.Add(string.Join(" ", (args ?? Array.Empty<object?>()).Select(a => System.Text.Json.JsonSerializer.Serialize(a))));
                if (args is [Guid alert, ..])
                    SweetAlertService.ReceiveFireResult(alert.ToString(), new SweetAlertResult());
                return ValueTask.FromResult(default(T)!);
            }
        }
    }
}
