using System.Reflection;
using AspDeck.Http;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Http.Metadata;
using OneOf;

namespace AspDeck.Eluvion;

/// <summary>
/// Answer with a typed result for each of two outcomes.
/// </summary>
public sealed class RespondingResultHttpAnswer<TCase0, TCase1, TResult0, TResult1>(
    IRequestValue<OneOf<TCase0, TCase1>> outcome,
    Func<TCase0, TResult0> firstAsResult,
    Func<TCase1, TResult1> secondAsResult
) : HttpAnswerEnvelope(
    new OutcomeHttpAnswer<OneOf<TCase0, TCase1>>(
        outcome,
        value =>
            value.Match<IResult>(
                first => firstAsResult(first),
                second => secondAsResult(second)
            ),
        endpoint => Describe<Results<TResult0, TResult1>>(firstAsResult.Method, endpoint)
    )
)
    where TResult0 : IResult
    where TResult1 : IResult
{
    private static void Describe<TResults>(MethodInfo method, EndpointBuilder endpoint)
        where TResults : IEndpointMetadataProvider =>
        TResults.PopulateMetadata(method, endpoint);
}
