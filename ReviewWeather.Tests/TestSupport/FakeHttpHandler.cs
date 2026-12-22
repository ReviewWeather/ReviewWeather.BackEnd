using System.Net;
using System.Text;

namespace ReviewWeather.Tests.TestSupport;

/// <summary>Answers every HTTP request itself, so the real Octokit client runs without the internet.</summary>
public class FakeHttpHandler(Func<HttpResponseMessage> respond) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var response = respond();
        response.RequestMessage = request;

        return Task.FromResult(response);
    }

    public static HttpResponseMessage Json(HttpStatusCode status, string json) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
}
