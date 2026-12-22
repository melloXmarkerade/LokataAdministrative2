using System.Net;
using System.Text;

namespace LokataAdministrative2.Tests
{
    /// <summary>Stands in for the API: records every request and gives a fixed answer.</summary>
    public class FakeHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode status;
        private readonly string json;

        public List<HttpRequestMessage> Requests { get; } = new();

        public FakeHandler(HttpStatusCode status = HttpStatusCode.OK, string json = "null")
        {
            this.status = status;
            this.json = json;
        }

        public HttpClient CreateClient() => new(this) { BaseAddress = new Uri("http://test/") };

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
        }
    }
}
