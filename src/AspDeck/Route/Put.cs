using AspDeck.Http;

namespace AspDeck.Route;

/// <summary>
/// Route that answers PUT requests.
/// </summary>
public sealed class Put(string pattern, IHttpAnswer[] answers) : RouteEnvelope(
    new HttpMethodRoute("PUT", pattern, answers)
)
{
    private readonly (string Pattern, IHttpAnswer[] Answers) patternAndAnswers = (pattern, answers);

    /// <summary>
    /// Route that doesn't have an answer yet.
    /// </summary>
    public Put(string pattern) : this(pattern, Array.Empty<IHttpAnswer>())
    { }

    /// <summary>
    /// Route with the given answer.
    /// </summary>
    public Put(string pattern, IHttpAnswer answer) : this(pattern, new[] { answer })
    { }

    /// <summary>
    /// The given route with the answer added.
    /// </summary>
    public Put(Put route, IHttpAnswer answer) : this(
        route.patternAndAnswers.Pattern,
        [.. route.patternAndAnswers.Answers, answer]
    )
    { }

    /// <summary>
    /// Route that answers with the result of a function.
    /// </summary>
    // A parameter that is a record gets the JSON body.
    public Put(string pattern, Delegate answer) : this(pattern, new AsHttpAnswer(answer))
    { }
}
