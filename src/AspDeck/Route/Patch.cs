using AspDeck.Http;

namespace AspDeck.Route;

/// <summary>
/// Route that answers PATCH requests.
/// </summary>
// An app does not start with one that has no answer or several.
public sealed class Patch(string pattern, IHttpAnswer[] answers) : RouteEnvelope(
    new HttpMethodRoute("PATCH", pattern, answers)
)
{
    private readonly (string Pattern, IHttpAnswer[] Answers) patternAndAnswers = (pattern, answers);

    /// <summary>
    /// Route that still lacks its answer.
    /// </summary>
    public Patch(string pattern) : this(pattern, Array.Empty<IHttpAnswer>())
    { }

    /// <summary>
    /// Route that gives the answer.
    /// </summary>
    public Patch(string pattern, IHttpAnswer answer) : this(pattern, new[] { answer })
    { }

    /// <summary>
    /// Given route with the answer added.
    /// </summary>
    public Patch(Patch route, IHttpAnswer answer) : this(
        route.patternAndAnswers.Pattern,
        [.. route.patternAndAnswers.Answers, answer]
    )
    { }

    /// <summary>
    /// Route that answers with the result of a function.
    /// </summary>
    // A record among the parameters takes the JSON body: "/orders/{id}", (Guid id, NewOrder order) => …
    public Patch(string pattern, Delegate answer) : this(pattern, new AsHttpAnswer(answer))
    { }
}
