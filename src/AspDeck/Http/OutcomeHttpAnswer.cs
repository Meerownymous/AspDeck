using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace AspDeck.Http;

/// <summary>
/// Answer that turns the outcome of a request into a result.
/// </summary>
// If the outcome is an IResult, or still has to be awaited, such as a Task or a ValueTask, it throws when its route is
// mapped.
public sealed class OutcomeHttpAnswer<TOutcome>(
    IRequestValue<TOutcome> outcome,
    Func<TOutcome, IResult> outcomeAsResult,
    Action<EndpointBuilder> describe
) : HttpAnswerEnvelope(
    () =>
    {
        RefuseUnreadableOutcome();
        return
            async Task<IResult> (HttpContext request) =>
                (await outcome.Value(request))
                    .Match(
                        outcomeAsResult,
                        refused =>
                            request.Response.HasStarted
                                ? Results.Empty
                                : Results.StatusCode(refused.Status)
                    );
    },
    endpoint =>
    {
        IEndpointConventionBuilder conventions = endpoint;
        outcome.Configure(endpoint);
        conventions.Add(describe);
    }
)
{
    private static void RefuseUnreadableOutcome()
    {
        if (typeof(TOutcome).IsAssignableTo(typeof(Task)))
            throw new InvalidOperationException(
                "Its outcome is itself a Task. If the method returns nothing, name an answer without a body, such as NoContent204."
            );
        if (
            typeof(TOutcome).GetMethods()
                .Any(method => method.Name == "GetAwaiter")
        )
            throw new InvalidOperationException("Its outcome is still to be awaited, such as a ValueTask. Let its method give a Task.");
        if (typeof(TOutcome).IsAssignableTo(typeof(IResult)))
            throw new InvalidOperationException(
                "Its method gives a result of ASP.NET. Hand the function to the route itself, without .Taking(…)."
            );
    }
}
