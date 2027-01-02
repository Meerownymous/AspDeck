using AspDeck.Http;

namespace AspDeck.Route;

/// <summary>
/// Route that answers DELETE requests.
/// </summary>
public sealed class Delete(string pattern, IHttpAnswer[] answers) : RouteEnvelope(
    new HttpMethodRoute("DELETE", pattern, answers)
)
{
    private readonly (string Pattern, IHttpAnswer[] Answers) patternAndAnswers = (pattern, answers);

    /// <summary>
    /// Route that doesn't have an answer yet.
    /// </summary>
    public Delete(string pattern) : this(pattern, Array.Empty<IHttpAnswer>())
    { }

    /// <summary>
    /// Route with the given answer.
    /// </summary>
    public Delete(string pattern, IHttpAnswer answer) : this(pattern, new[] { answer })
    { }

    /// <summary>
    /// The given route with the answer added.
    /// </summary>
    public Delete(Delete route, IHttpAnswer answer) : this(
        route.patternAndAnswers.Pattern,
        [.. route.patternAndAnswers.Answers, answer]
    )
    { }

    /// <summary>
    /// Route that answers with the result of a function.
    /// </summary>
    // A parameter gets the value with its name from the path.
    public Delete(string pattern, Delegate answer) : this(pattern, new AsHttpAnswer(answer))
    { }
}
