namespace AspDeck.Http;

/// <summary>
/// Five values of a request combined into one.
/// </summary>
public sealed class JoinedRequestValue<T0, T1, T2, T3, T4>(
    IRequestValue<T0> first,
    IRequestValue<T1> second,
    IRequestValue<T2> third,
    IRequestValue<T3> fourth,
    IRequestValue<T4> fifth
) : RequestValueEnvelope<(T0, T1, T2, T3, T4)>(
    new MethodRequestValue<((T0, T1, T2, T3), T4), (T0, T1, T2, T3, T4)>(
        new JoinedRequestValue<(T0, T1, T2, T3), T4>(
            new JoinedRequestValue<T0, T1, T2, T3>(first, second, third, fourth),
            fifth
        ),
        values => (values.Item1.Item1, values.Item1.Item2, values.Item1.Item3, values.Item1.Item4, values.Item2)
    )
);
