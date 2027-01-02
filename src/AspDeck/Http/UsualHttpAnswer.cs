using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using OneOf;
using Replycate;

namespace AspDeck.Http;

/// <summary>
/// Answer with the result of a function, and the usual one to an outcome of Replycate.
/// </summary>
// An outcome is a refusal, a good outcome of Replycate, or a OneOf with one of them. Any other result goes to ASP.NET as it
// is, and so does a request that ASP.NET refuses. It throws when its endpoint is built if a case has no answer.
public sealed class UsualHttpAnswer(Delegate function) : HttpAnswerEnvelope(
    () => function,
    endpoint =>
    {
        foreach (var outcome in Outcomes(function.Method))
        {
            var answer = new UsualCaseAnswer(_ => outcome);
            IEndpointConventionBuilder conventions = endpoint;
            conventions.Add(builder =>
            {
                ForgetResult(outcome, builder.Metadata);
                answer.Describe<object>(builder);
                builder.FilterFactories.Add((_, next) => Answered(answer, next));
            });
        }
    }
)
{
    private static IEnumerable<Type> Outcomes(MethodInfo function) =>
        new[] { Awaited(function.ReturnType) }
            .Where(result =>
                Cases(result)
                    .Append(result)
                    .Any(IsOfReplycate)
            );

    private static Type Awaited(Type result) =>
        IsMadeOf(typeof(Task<>), result) || IsMadeOf(typeof(ValueTask<>), result)
            ? result.GenericTypeArguments[0]
            : result;

    private static bool IsMadeOf(Type open, Type result) =>
        result.IsGenericType && result.GetGenericTypeDefinition() == open;

    private static IEnumerable<Type> Cases(Type result) =>
        result.IsAssignableTo(typeof(IOneOf))
            ? new[] { result, result.BaseType }
                .OfType<Type>()
                .SelectMany(union => union.GenericTypeArguments)
            : [];

    private static bool IsOfReplycate(Type outcome) =>
        outcome.IsAssignableTo(typeof(IRefusal)) || outcome.Assembly == typeof(IRefusal).Assembly;

    private static EndpointFilterDelegate Answered(ICaseAnswer answer, EndpointFilterDelegate next) =>
        async context =>
        {
            var refused = context.HttpContext.Response.StatusCode == StatusCodes.Status400BadRequest;
            var result = await next(context);
            return refused ? result : answer.Result(result);
        };

    private static void ForgetResult(Type outcome, IList<object> metadata)
    {
        foreach (var described in
            metadata
                .OfType<IProducesResponseTypeMetadata>()
                .Where(described => described.Type == outcome)
                .ToArray()
        )
            metadata.Remove(described);
    }
}
