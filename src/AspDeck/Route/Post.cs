using AspDeck.Http;

namespace AspDeck.Route;

/// <summary>
/// Route that answers POST requests.
/// </summary>
// An app does not start with one that has no answer or several.
public sealed class Post(string pattern, IHttpAnswer[] answers) : RouteEnvelope(
    new HttpMethodRoute("POST", pattern, answers)
)
{
    private readonly (string Pattern, IHttpAnswer[] Answers) patternAndAnswers = (pattern, answers);

    /// <summary>
    /// Route that still lacks its answer.
    /// </summary>
    public Post(string pattern) : this(pattern, Array.Empty<IHttpAnswer>())
    { }

    /// <summary>
    /// Route that gives the answer.
    /// </summary>
    public Post(string pattern, IHttpAnswer answer) : this(pattern, new[] { answer })
    { }

    /// <summary>
    /// Given route with the answer added.
    /// </summary>
    public Post(Post route, IHttpAnswer answer) : this(
        route.patternAndAnswers.Pattern,
        [.. route.patternAndAnswers.Answers, answer]
    )
    { }

    /// <summary>
    /// Route that answers with the result of a function.
    /// </summary>
    // A record among the parameters takes the JSON body: (NewOrder order) => …
    public Post(string pattern, Delegate answer) : this(pattern, new AsHttpAnswer(answer))
    { }
}
