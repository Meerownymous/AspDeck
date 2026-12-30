using AspDeck.Http;

namespace AspDeck.Route;

/// <summary>
/// Route that answers POST requests.
/// </summary>
// The app doesn't start if one of these routes has no answer or more than one.
public sealed class Post(string pattern, IHttpAnswer[] answers) : RouteEnvelope(
    new HttpMethodRoute("POST", pattern, answers)
)
{
    private readonly (string Pattern, IHttpAnswer[] Answers) patternAndAnswers = (pattern, answers);

    /// <summary>
    /// Route that doesn't have an answer yet.
    /// </summary>
    public Post(string pattern) : this(pattern, Array.Empty<IHttpAnswer>())
    { }

    /// <summary>
    /// Route with the given answer.
    /// </summary>
    public Post(string pattern, IHttpAnswer answer) : this(pattern, new[] { answer })
    { }

    /// <summary>
    /// The given route with the answer added.
    /// </summary>
    public Post(Post route, IHttpAnswer answer) : this(
        route.patternAndAnswers.Pattern,
        [.. route.patternAndAnswers.Answers, answer]
    )
    { }

    /// <summary>
    /// Route that answers with the result of a function.
    /// </summary>
    // A parameter that is a record gets the JSON body: (NewOrder order) => …
    public Post(string pattern, Delegate answer) : this(pattern, new AsHttpAnswer(answer))
    { }
}
