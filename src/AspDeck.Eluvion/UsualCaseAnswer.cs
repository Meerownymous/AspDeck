using System.Collections.Concurrent;
using AspDeck.Http;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Replycate;

namespace AspDeck.Eluvion;

/// <summary>
/// Answer that the whole app gives to a refusal, with the content of the refusal.
/// </summary>
// NoSuch gets a 404, Unacceptable a 422, Forbidden a 403, Conflict and Incomplete a 409, unless the app has its own answer. If
// a refusal has no answer, it throws when its endpoint is built.
public sealed class UsualCaseAnswer : ICaseAnswer
{
    private readonly (Type Refusal, int Status)[] usualStatuses =
    [
        (typeof(NoSuch), StatusCodes.Status404NotFound),
        (typeof(Unacceptable), StatusCodes.Status422UnprocessableEntity),
        (typeof(Forbidden), StatusCodes.Status403Forbidden),
        (typeof(Conflict), StatusCodes.Status409Conflict),
        (typeof(Incomplete), StatusCodes.Status409Conflict)
    ];

    private readonly ConcurrentDictionary<Type, Type[]> namesByRefusal = new();

    public IResult Result<T>(T value) =>
        new ServiceResult(services =>
            AnswerOrThrow(typeof(T), services)
                .Result(value)
        );

    public void Describe<T>(EndpointBuilder endpoint) =>
        AnswerOrThrow(typeof(T), endpoint.ApplicationServices)
            .Describe<T>(endpoint);

    private ICaseAnswer AnswerOrThrow(Type refusal, IServiceProvider services)
    {
        var names = namesByRefusal.GetOrAdd(refusal, Names);
        return
            names
                .SelectMany(name =>
                    services
                        .GetKeyedServices<ICaseAnswer>(name)
                        .Reverse()
                ).Concat(
                    usualStatuses
                        .Where(usual => names.Contains(usual.Refusal))
                        .Select(usual => new ContentCaseAnswer(usual.Status))
                ).Take(1)
                .ToArray() is [var answer]
                    ? new ContentGivingCaseAnswer(answer)
                    : throw new InvalidOperationException(
                        $"The refusal {Code(refusal)} has no answer. Name one at the route, or for the whole app: "
                        + $"new RefusalAnswers(new AnswerTo<{Code(refusal)}>(new Conflict409()))."
                    );
    }

    private static Type[] Names(Type refusal) =>
        Enumerable
            .Repeat(refusal, 1)
            .Append(
                refusal.Assembly.GetType($"{refusal.FullName}".Split('`')[0])
            ).OfType<Type>()
            .Distinct()
            .ToArray();

    private static string Code(Type refusal) =>
        refusal.IsGenericType
            ? $"{refusal.Name.Split('`')[0]}<{string.Join(", ", refusal.GenericTypeArguments.Select(Code))}>"
            : refusal.Name;

    private sealed class ServiceResult(Func<IServiceProvider, IResult> servicesAsResult) : IResult
    {
        public Task ExecuteAsync(HttpContext httpContext) =>
            servicesAsResult(httpContext.RequestServices)
                .ExecuteAsync(httpContext);
    }
}
