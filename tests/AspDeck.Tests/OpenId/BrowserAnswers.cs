using System.Net;
using System.Net.Http.Headers;
using AspDeck.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Hosting;

namespace AspDeck.Tests.OpenId;

/// <summary>
/// Answers of a browser that keeps cookies, follows redirects and submits forms.
/// </summary>
// It follows up to 20 redirects in a row. The app is at https://shop.example, and the provider is at
// https://provider.example.
public sealed class BrowserAnswers(IHost app, IHost provider, CookieContainer cookies) : AnswersEnvelope(async request =>
    {
        var url = new Uri(new Uri("https://shop.example"), $"{request.RequestUri}");
        var response = await Response(request, url, app, provider, cookies);
        var redirects = 0;
        while (response.Headers.Location is { } location && redirects < MAX_REDIRECTS)
        {
            redirects++;
            url = new Uri(url, location);
            var form = await response.Content.ReadAsStringAsync();
            response =
                await Response(
                    NextRequest(response.StatusCode, form),
                    url,
                    app,
                    provider,
                    cookies
                );
        }
        return
            new Answer(
                response.StatusCode,
                await response.Content.ReadAsStringAsync()
            );
    }
)
{
    private const int MAX_REDIRECTS = 20;

    /// <summary>
    /// Answers of a browser that has no cookies yet.
    /// </summary>
    public BrowserAnswers(IHost app, IHost provider) : this(app, provider, new CookieContainer())
    { }

    private static async Task<HttpResponseMessage> Response(
        HttpRequestMessage request,
        Uri url,
        IHost app,
        IHost provider,
        CookieContainer cookies
    )
    {
        using var client =
            new HttpMessageInvoker(
                (url.Host == "provider.example" ? provider : app)
                    .GetTestServer()
                    .CreateHandler()
            );
        request.RequestUri = url;
        request.Headers.TryAddWithoutValidation(
            "Cookie",
            cookies.GetCookieHeader(url)
        );
        var response = await client.SendAsync(request, CancellationToken.None);
        foreach (
            var cookie in
            response.Headers
                .Where(header => header.Key == "Set-Cookie")
                .SelectMany(header => header.Value)
        )
            cookies.SetCookies(url, cookie);
        return response;
    }

    private static HttpRequestMessage NextRequest(HttpStatusCode status, string form) =>
        status == HttpStatusCode.OK
            ? new HttpRequestMessage
            {
                Method = HttpMethod.Post,
                Headers = { { "Sec-Fetch-Site", "cross-site" }, { "Origin", "https://provider.example" } },
                Content = new StringContent(form, new MediaTypeHeaderValue("application/x-www-form-urlencoded"))
            }
            : new HttpRequestMessage();
}
