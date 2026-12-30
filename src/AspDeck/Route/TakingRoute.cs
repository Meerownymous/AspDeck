using AspDeck.Http;

namespace AspDeck.Route;

/// <summary>
/// Route that takes a value from each request and passes it to a method.
/// </summary>
// The app doesn't start if one of these routes has no method.
public sealed class TakingRoute<T> : RouteEnvelope
{
    private readonly Func<IHttpAnswer, IRoute> answerAsRoute;
    private readonly IRequestValue<T> value;

    private TakingRoute(Func<IHttpAnswer, IRoute> answerAsRoute, IRequestValue<T> value, IHttpAnswer answer) : base(
        answerAsRoute(answer)
    )
    {
        this.answerAsRoute = answerAsRoute;
        this.value = value;
    }

    private TakingRoute(Func<IHttpAnswer, IRoute> answerAsRoute, IRequestValue<T> value) : this(
        answerAsRoute,
        value,
        new MissingHttpAnswer("It takes values and has no method. Name one with .Responding(…).")
    )
    { }

    /// <summary>
    /// GET route that takes the value.
    /// </summary>
    public TakingRoute(Get route, IRequestValue<T> value) : this(answer => new Get(route, answer), value)
    { }

    /// <summary>
    /// POST route that takes the value.
    /// </summary>
    public TakingRoute(Post route, IRequestValue<T> value) : this(answer => new Post(route, answer), value)
    { }

    /// <summary>
    /// PUT route that takes the value.
    /// </summary>
    public TakingRoute(Put route, IRequestValue<T> value) : this(answer => new Put(route, answer), value)
    { }

    /// <summary>
    /// PATCH route that takes the value.
    /// </summary>
    public TakingRoute(Patch route, IRequestValue<T> value) : this(answer => new Patch(route, answer), value)
    { }

    /// <summary>
    /// DELETE route that takes the value.
    /// </summary>
    public TakingRoute(Delete route, IRequestValue<T> value) : this(answer => new Delete(route, answer), value)
    { }

    /// <summary>
    /// The given route with the answer added.
    /// </summary>
    public TakingRoute(TakingRoute<T> route, IHttpAnswer answer) : this(
        route.answerAsRoute,
        route.value,
        answer
    )
    { }

    /// <summary>
    /// Value that the given route takes.
    /// </summary>
    public sealed class TakenValue(TakingRoute<T> route) : RequestValueEnvelope<T>(route.value);
}
