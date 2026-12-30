using AspDeck.Http;

namespace AspDeck.Route;

/// <summary>
/// Route that answers PATCH requests.
/// </summary>
// The app doesn't start if one of these routes has no answer or more than one.
public sealed class Patch(string pattern, IHttpAnswer[] answers) : RouteEnvelope(
    new HttpMethodRoute("PATCH", pattern, answers)
)
{
    private readonly (string Pattern, IHttpAnswer[] Answers) patternAndAnswers = (pattern, answers);

    /// <summary>
    /// Route that doesn't have an answer yet.
    /// </summary>
    public Patch(string pattern) : this(pattern, Array.Empty<IHttpAnswer>())
    { }

    /// <summary>
    /// Route with the given answer.
    /// </summary>
    public Patch(string pattern, IHttpAnswer answer) : this(pattern, new[] { answer })
    { }

    /// <summary>
    /// The given route with the answer added.
    /// </summary>
    public Patch(Patch route, IHttpAnswer answer) : this(
        route.patternAndAnswers.Pattern,
        [.. route.patternAndAnswers.Answers, answer]
    )
    { }

    /// <summary>
    /// Route that answers with the result of a function.
    /// </summary>
    // A parameter that is a record gets the JSON body: "/orders/{id}", (Guid id, NewOrder order) => …
    public Patch(string pattern, Delegate answer) : this(pattern, new AsHttpAnswer(answer))
    { }
}
