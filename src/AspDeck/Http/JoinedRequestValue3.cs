namespace AspDeck.Http;

/// <summary>
/// Three values of a request combined into one.
/// </summary>
public sealed class JoinedRequestValue<T0, T1, T2>(
    IRequestValue<T0> first,
    IRequestValue<T1> second,
    IRequestValue<T2> third
) : RequestValueEnvelope<(T0, T1, T2)>(
    new MethodRequestValue<((T0, T1), T2), (T0, T1, T2)>(
        new JoinedRequestValue<(T0, T1), T2>(
            new JoinedRequestValue<T0, T1>(first, second),
            third
        ),
        values => (values.Item1.Item1, values.Item1.Item2, values.Item2)
    )
);
