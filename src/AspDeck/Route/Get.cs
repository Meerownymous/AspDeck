using AspDeck.Http;

namespace AspDeck.Route;

/// <summary>
/// Route that answers GET requests.
/// </summary>
// An app does not start with one that has no answer or several.
public sealed class Get(string pattern, IHttpAnswer[] answers) : RouteEnvelope(
    new HttpMethodRoute("GET", pattern, answers)
)
{
    private readonly (string Pattern, IHttpAnswer[] Answers) patternAndAnswers = (pattern, answers);

    /// <summary>
    /// Route that still lacks its answer.
    /// </summary>
    public Get(string pattern) : this(pattern, Array.Empty<IHttpAnswer>())
    { }

    /// <summary>
    /// Route that gives the answer.
    /// </summary>
    public Get(string pattern, IHttpAnswer answer) : this(pattern, new[] { answer })
    { }

    /// <summary>
    /// Given route with the answer added.
    /// </summary>
    public Get(Get route, IHttpAnswer answer) : this(
        route.patternAndAnswers.Pattern,
        [.. route.patternAndAnswers.Answers, answer]
    )
    { }

    /// <summary>
    /// Route that answers with the result of a function.
    /// </summary>
    // A parameter of the function takes the value of the same name in the path: "/orders/{id}", (Guid id) => …
    public Get(string pattern, Delegate answer) : this(pattern, new AsHttpAnswer(answer))
    { }

    /// <summary>
    /// Route that answers with a list, read anew at each request.
    /// </summary>
    public Get(string pattern, IAsyncEnumerable<object> list) : this(pattern, () => list)
    { }
}
