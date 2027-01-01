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

/// <summary>
/// Smarts that name what a route takes from a request.
/// </summary>
public static partial class TakingSmarts
{
    /// <summary>
    /// GET route that takes nothing from a request.
    /// </summary>
    public static TakingRoute<ValueTuple> Taking(this Get route) =>
        new TakingRoute<ValueTuple>(route, new EmptyRequestValue());

    /// <summary>
    /// GET route that takes a value from each request.
    /// </summary>
    public static TakingRoute<T> Taking<T>(this Get route, IRequestValue<T> value) =>
        new TakingRoute<T>(route, value);

    /// <summary>
    /// GET route that takes two values from each request.
    /// </summary>
    public static TakingRoute<(T0, T1)> Taking<T0, T1>(
        this Get route,
        IRequestValue<T0> first,
        IRequestValue<T1> second
    ) =>
        new TakingRoute<(T0, T1)>(
            route,
            new JoinedRequestValue<T0, T1>(first, second)
        );

    /// <summary>
    /// GET route that takes three values from each request.
    /// </summary>
    public static TakingRoute<(T0, T1, T2)> Taking<T0, T1, T2>(
        this Get route,
        IRequestValue<T0> first,
        IRequestValue<T1> second,
        IRequestValue<T2> third
    ) =>
        new TakingRoute<(T0, T1, T2)>(
            route,
            new JoinedRequestValue<T0, T1, T2>(first, second, third)
        );

    /// <summary>
    /// GET route that takes four values from each request.
    /// </summary>
    public static TakingRoute<(T0, T1, T2, T3)> Taking<T0, T1, T2, T3>(
        this Get route,
        IRequestValue<T0> first,
        IRequestValue<T1> second,
        IRequestValue<T2> third,
        IRequestValue<T3> fourth
    ) =>
        new TakingRoute<(T0, T1, T2, T3)>(
            route,
            new JoinedRequestValue<T0, T1, T2, T3>(first, second, third, fourth)
        );

    /// <summary>
    /// GET route that takes five values from each request.
    /// </summary>
    public static TakingRoute<(T0, T1, T2, T3, T4)> Taking<T0, T1, T2, T3, T4>(
        this Get route,
        IRequestValue<T0> first,
        IRequestValue<T1> second,
        IRequestValue<T2> third,
        IRequestValue<T3> fourth,
        IRequestValue<T4> fifth
    ) =>
        new TakingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new JoinedRequestValue<T0, T1, T2, T3, T4>(first, second, third, fourth, fifth)
        );

    /// <summary>
    /// POST route that takes nothing from a request.
    /// </summary>
    public static TakingRoute<ValueTuple> Taking(this Post route) =>
        new TakingRoute<ValueTuple>(route, new EmptyRequestValue());

    /// <summary>
    /// POST route that takes a value from each request.
    /// </summary>
    public static TakingRoute<T> Taking<T>(this Post route, IRequestValue<T> value) =>
        new TakingRoute<T>(route, value);

    /// <summary>
    /// POST route that takes two values from each request.
    /// </summary>
    public static TakingRoute<(T0, T1)> Taking<T0, T1>(
        this Post route,
        IRequestValue<T0> first,
        IRequestValue<T1> second
    ) =>
        new TakingRoute<(T0, T1)>(
            route,
            new JoinedRequestValue<T0, T1>(first, second)
        );

    /// <summary>
    /// POST route that takes three values from each request.
    /// </summary>
    public static TakingRoute<(T0, T1, T2)> Taking<T0, T1, T2>(
        this Post route,
        IRequestValue<T0> first,
        IRequestValue<T1> second,
        IRequestValue<T2> third
    ) =>
        new TakingRoute<(T0, T1, T2)>(
            route,
            new JoinedRequestValue<T0, T1, T2>(first, second, third)
        );

    /// <summary>
    /// POST route that takes four values from each request.
    /// </summary>
    public static TakingRoute<(T0, T1, T2, T3)> Taking<T0, T1, T2, T3>(
        this Post route,
        IRequestValue<T0> first,
        IRequestValue<T1> second,
        IRequestValue<T2> third,
        IRequestValue<T3> fourth
    ) =>
        new TakingRoute<(T0, T1, T2, T3)>(
            route,
            new JoinedRequestValue<T0, T1, T2, T3>(first, second, third, fourth)
        );

    /// <summary>
    /// POST route that takes five values from each request.
    /// </summary>
    public static TakingRoute<(T0, T1, T2, T3, T4)> Taking<T0, T1, T2, T3, T4>(
        this Post route,
        IRequestValue<T0> first,
        IRequestValue<T1> second,
        IRequestValue<T2> third,
        IRequestValue<T3> fourth,
        IRequestValue<T4> fifth
    ) =>
        new TakingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new JoinedRequestValue<T0, T1, T2, T3, T4>(first, second, third, fourth, fifth)
        );

    /// <summary>
    /// PUT route that takes nothing from a request.
    /// </summary>
    public static TakingRoute<ValueTuple> Taking(this Put route) =>
        new TakingRoute<ValueTuple>(route, new EmptyRequestValue());

    /// <summary>
    /// PUT route that takes a value from each request.
    /// </summary>
    public static TakingRoute<T> Taking<T>(this Put route, IRequestValue<T> value) =>
        new TakingRoute<T>(route, value);

    /// <summary>
    /// PUT route that takes two values from each request.
    /// </summary>
    public static TakingRoute<(T0, T1)> Taking<T0, T1>(
        this Put route,
        IRequestValue<T0> first,
        IRequestValue<T1> second
    ) =>
        new TakingRoute<(T0, T1)>(
            route,
            new JoinedRequestValue<T0, T1>(first, second)
        );

    /// <summary>
    /// PUT route that takes three values from each request.
    /// </summary>
    public static TakingRoute<(T0, T1, T2)> Taking<T0, T1, T2>(
        this Put route,
        IRequestValue<T0> first,
        IRequestValue<T1> second,
        IRequestValue<T2> third
    ) =>
        new TakingRoute<(T0, T1, T2)>(
            route,
            new JoinedRequestValue<T0, T1, T2>(first, second, third)
        );

    /// <summary>
    /// PUT route that takes four values from each request.
    /// </summary>
    public static TakingRoute<(T0, T1, T2, T3)> Taking<T0, T1, T2, T3>(
        this Put route,
        IRequestValue<T0> first,
        IRequestValue<T1> second,
        IRequestValue<T2> third,
        IRequestValue<T3> fourth
    ) =>
        new TakingRoute<(T0, T1, T2, T3)>(
            route,
            new JoinedRequestValue<T0, T1, T2, T3>(first, second, third, fourth)
        );

    /// <summary>
    /// PUT route that takes five values from each request.
    /// </summary>
    public static TakingRoute<(T0, T1, T2, T3, T4)> Taking<T0, T1, T2, T3, T4>(
        this Put route,
        IRequestValue<T0> first,
        IRequestValue<T1> second,
        IRequestValue<T2> third,
        IRequestValue<T3> fourth,
        IRequestValue<T4> fifth
    ) =>
        new TakingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new JoinedRequestValue<T0, T1, T2, T3, T4>(first, second, third, fourth, fifth)
        );

    /// <summary>
    /// PATCH route that takes nothing from a request.
    /// </summary>
    public static TakingRoute<ValueTuple> Taking(this Patch route) =>
        new TakingRoute<ValueTuple>(route, new EmptyRequestValue());

    /// <summary>
    /// PATCH route that takes a value from each request.
    /// </summary>
    public static TakingRoute<T> Taking<T>(this Patch route, IRequestValue<T> value) =>
        new TakingRoute<T>(route, value);

    /// <summary>
    /// PATCH route that takes two values from each request.
    /// </summary>
    public static TakingRoute<(T0, T1)> Taking<T0, T1>(
        this Patch route,
        IRequestValue<T0> first,
        IRequestValue<T1> second
    ) =>
        new TakingRoute<(T0, T1)>(
            route,
            new JoinedRequestValue<T0, T1>(first, second)
        );

    /// <summary>
    /// PATCH route that takes three values from each request.
    /// </summary>
    public static TakingRoute<(T0, T1, T2)> Taking<T0, T1, T2>(
        this Patch route,
        IRequestValue<T0> first,
        IRequestValue<T1> second,
        IRequestValue<T2> third
    ) =>
        new TakingRoute<(T0, T1, T2)>(
            route,
            new JoinedRequestValue<T0, T1, T2>(first, second, third)
        );

    /// <summary>
    /// PATCH route that takes four values from each request.
    /// </summary>
    public static TakingRoute<(T0, T1, T2, T3)> Taking<T0, T1, T2, T3>(
        this Patch route,
        IRequestValue<T0> first,
        IRequestValue<T1> second,
        IRequestValue<T2> third,
        IRequestValue<T3> fourth
    ) =>
        new TakingRoute<(T0, T1, T2, T3)>(
            route,
            new JoinedRequestValue<T0, T1, T2, T3>(first, second, third, fourth)
        );

    /// <summary>
    /// PATCH route that takes five values from each request.
    /// </summary>
    public static TakingRoute<(T0, T1, T2, T3, T4)> Taking<T0, T1, T2, T3, T4>(
        this Patch route,
        IRequestValue<T0> first,
        IRequestValue<T1> second,
        IRequestValue<T2> third,
        IRequestValue<T3> fourth,
        IRequestValue<T4> fifth
    ) =>
        new TakingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new JoinedRequestValue<T0, T1, T2, T3, T4>(first, second, third, fourth, fifth)
        );

    /// <summary>
    /// DELETE route that takes nothing from a request.
    /// </summary>
    public static TakingRoute<ValueTuple> Taking(this Delete route) =>
        new TakingRoute<ValueTuple>(route, new EmptyRequestValue());

    /// <summary>
    /// DELETE route that takes a value from each request.
    /// </summary>
    public static TakingRoute<T> Taking<T>(this Delete route, IRequestValue<T> value) =>
        new TakingRoute<T>(route, value);

    /// <summary>
    /// DELETE route that takes two values from each request.
    /// </summary>
    public static TakingRoute<(T0, T1)> Taking<T0, T1>(
        this Delete route,
        IRequestValue<T0> first,
        IRequestValue<T1> second
    ) =>
        new TakingRoute<(T0, T1)>(
            route,
            new JoinedRequestValue<T0, T1>(first, second)
        );

    /// <summary>
    /// DELETE route that takes three values from each request.
    /// </summary>
    public static TakingRoute<(T0, T1, T2)> Taking<T0, T1, T2>(
        this Delete route,
        IRequestValue<T0> first,
        IRequestValue<T1> second,
        IRequestValue<T2> third
    ) =>
        new TakingRoute<(T0, T1, T2)>(
            route,
            new JoinedRequestValue<T0, T1, T2>(first, second, third)
        );

    /// <summary>
    /// DELETE route that takes four values from each request.
    /// </summary>
    public static TakingRoute<(T0, T1, T2, T3)> Taking<T0, T1, T2, T3>(
        this Delete route,
        IRequestValue<T0> first,
        IRequestValue<T1> second,
        IRequestValue<T2> third,
        IRequestValue<T3> fourth
    ) =>
        new TakingRoute<(T0, T1, T2, T3)>(
            route,
            new JoinedRequestValue<T0, T1, T2, T3>(first, second, third, fourth)
        );

    /// <summary>
    /// DELETE route that takes five values from each request.
    /// </summary>
    public static TakingRoute<(T0, T1, T2, T3, T4)> Taking<T0, T1, T2, T3, T4>(
        this Delete route,
        IRequestValue<T0> first,
        IRequestValue<T1> second,
        IRequestValue<T2> third,
        IRequestValue<T3> fourth,
        IRequestValue<T4> fifth
    ) =>
        new TakingRoute<(T0, T1, T2, T3, T4)>(
            route,
            new JoinedRequestValue<T0, T1, T2, T3, T4>(first, second, third, fourth, fifth)
        );
}
