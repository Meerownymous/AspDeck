namespace AspDeck.Http;

/// <summary>
/// Four values of a request combined into one.
/// </summary>
public sealed class JoinedRequestValue<T0, T1, T2, T3>(
    IRequestValue<T0> first,
    IRequestValue<T1> second,
    IRequestValue<T2> third,
    IRequestValue<T3> fourth
) : RequestValueEnvelope<(T0, T1, T2, T3)>(
    new MethodRequestValue<((T0, T1, T2), T3), (T0, T1, T2, T3)>(
        new JoinedRequestValue<(T0, T1, T2), T3>(
            new JoinedRequestValue<T0, T1, T2>(first, second, third),
            fourth
        ),
        values => (values.Item1.Item1, values.Item1.Item2, values.Item1.Item3, values.Item2)
    )
);
