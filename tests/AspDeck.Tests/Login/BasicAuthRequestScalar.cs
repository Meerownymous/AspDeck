using System.Net.Http.Headers;
using System.Text;
using Tonga.Scalar;

namespace AspDeck.Tests.Login;

/// <summary>
/// Request of a client that logs in with Basic Auth.
/// </summary>
public sealed class BasicAuthRequestScalar(string method, string path, string client) : ScalarEnvelope<HttpRequestMessage>(() =>
{
    var request = new HttpRequestMessage(new HttpMethod(method), path);
    request.Headers.Authorization =
        new AuthenticationHeaderValue("Basic",
            Convert.ToBase64String(Encoding.UTF8.GetBytes(client))
        );
    return request;
});
