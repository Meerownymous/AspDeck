using AspDeck.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using OneOf;

namespace AspDeck.Eluvion;

/// <summary>
/// Answer with a result of ASP.NET for each of five outcomes.
/// </summary>
public sealed class RespondingResultHttpAnswer<TCase0, TCase1, TCase2, TCase3, TCase4, TResult0, TResult1, TResult2, TResult3, TResult4>(
    IRequestValue<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>> outcome,
    Func<TCase0, TResult0> firstOutcomeAsResult,
    Func<TCase1, TResult1> secondOutcomeAsResult,
    Func<TCase2, TResult2> thirdOutcomeAsResult,
    Func<TCase3, TResult3> fourthOutcomeAsResult,
    Func<TCase4, TResult4> fifthOutcomeAsResult
) : HttpAnswerEnvelope(
    new StatusListingHttpAnswer<OneOf<TCase0, TCase1, TCase2, TCase3, TCase4>, Results<TResult0, TResult1, TResult2, TResult3, TResult4>>(
        outcome,
        value =>
            value.Match<IResult>(
                first => firstOutcomeAsResult(first),
                second => secondOutcomeAsResult(second),
                third => thirdOutcomeAsResult(third),
                fourth => fourthOutcomeAsResult(fourth),
                fifth => fifthOutcomeAsResult(fifth)
            )
    )
)
    where TResult0 : IResult
    where TResult1 : IResult
    where TResult2 : IResult
    where TResult3 : IResult
    where TResult4 : IResult;
