using AspDeck.Testing;

namespace AspDeck.Tests.Host;

/// <summary>
/// Answers to the last of several identical requests, sent one after another.
/// </summary>
// The requests have no body.
public sealed class RepeatingAnswers(int count, IAnswers inner) : AnswersEnvelope(async request =>
    {
        foreach (var _ in Enumerable.Range(1, count - 1))
            await inner.Answer(
                Copy(request)
            );
        return await inner.Answer(request);
    }
)
{
    private static HttpRequestMessage Copy(HttpRequestMessage request)
    {
        var copy = new HttpRequestMessage(request.Method, request.RequestUri);
        foreach (var header in request.Headers)
            copy.Headers.Add(header.Key, header.Value);
        return copy;
    }
}
