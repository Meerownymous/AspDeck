using AspDeck.Http;

namespace AspDeck.Route;

/// <summary>
/// Route that answers GET requests.
/// </summary>
// The app doesn't start if one of these routes has no answer or more than one.
public sealed class Get(string pattern, IHttpAnswer[] answers) : RouteEnvelope(
    new HttpMethodRoute("GET", pattern, answers)
)
{
    private readonly (string Pattern, IHttpAnswer[] Answers) patternAndAnswers = (pattern, answers);

    /// <summary>
    /// Route that doesn't have an answer yet.
    /// </summary>
    public Get(string pattern) : this(pattern, Array.Empty<IHttpAnswer>())
    { }

    /// <summary>
    /// Route with the given answer.
    /// </summary>
    public Get(string pattern, IHttpAnswer answer) : this(pattern, new[] { answer })
    { }

    /// <summary>
    /// The given route with the answer added.
    /// </summary>
    public Get(Get route, IHttpAnswer answer) : this(
        route.patternAndAnswers.Pattern,
        [.. route.patternAndAnswers.Answers, answer]
    )
    { }

    /// <summary>
    /// Route that answers with the result of a function.
    /// </summary>
    // A parameter of the function gets the value with the same name from the path: "/orders/{id}", (Guid id) => …
    public Get(string pattern, Delegate answer) : this(pattern, new AsHttpAnswer(answer))
    { }

    /// <summary>
    /// Route that answers with a list, which is read again for each request.
    /// </summary>
    public Get(string pattern, IAsyncEnumerable<object> list) : this(pattern, () => list)
    { }
}
