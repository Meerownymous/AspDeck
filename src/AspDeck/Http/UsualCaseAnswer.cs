using System.Collections.Concurrent;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using OneOf;
using Replycate;

namespace AspDeck.Http;

/// <summary>
/// Answer that the whole app gives to an outcome, or to each case of a OneOf.
/// </summary>
// A good outcome gets its answer from GoodCaseAnswer. A refusal gets its content with a 404 for NoSuch, 422 for Unacceptable, 403
// for Forbidden, 409 for Conflict and Incomplete, 410 for Expired, 429 for TooMany and 503 for Unavailable, unless the app has its
// own answer. It throws when its endpoint is built if a refusal has no answer or if two cases would be the good one.
public sealed class UsualCaseAnswer(Func<Type, Type> classAsDeclared) : ICaseAnswer
{
    private readonly (Type Refusal, int Status)[] usualStatuses =
    [
        (typeof(NoSuch), StatusCodes.Status404NotFound),
        (typeof(Unacceptable), StatusCodes.Status422UnprocessableEntity),
        (typeof(Forbidden), StatusCodes.Status403Forbidden),
        (typeof(Conflict), StatusCodes.Status409Conflict),
        (typeof(Incomplete), StatusCodes.Status409Conflict),
        (typeof(Expired), StatusCodes.Status410Gone),
        (typeof(TooMany), StatusCodes.Status429TooManyRequests),
        (typeof(Unavailable), StatusCodes.Status503ServiceUnavailable)
    ];

    private readonly ConcurrentDictionary<Type, Type[]> namesByRefusal = new();

    /// <summary>
    /// Answer to an outcome of the class that the route declares.
    /// </summary>
    public UsualCaseAnswer() : this(declared => declared)
    { }

    public IResult Result<T>(T value) =>
        new ServiceResult(services =>
            Enumerable
                .Repeat(value, 1)
                .OfType<IOneOf>()
                .Select(outcome =>
                    AnswerOrThrow(
                        Cases(classAsDeclared(typeof(T)))[outcome.Index],
                        services
                    ).Result(outcome.Value)
                ).Concat(
                    Enumerable
                        .Repeat(value, 1)
                        .Select(outcome =>
                            AnswerOrThrow(
                                classAsDeclared(typeof(T)),
                                services
                            ).Result(outcome)
                        )
                ).First()
        );

    public void Describe<T>(EndpointBuilder endpoint)
    {
        var cases = Cases(classAsDeclared(typeof(T)));
        RefuseSecondGoodCase(cases);
        foreach (var declared in cases)
            AnswerOrThrow(declared, endpoint.ApplicationServices)
                .Describe<IRefusal>(endpoint);
    }

    private ICaseAnswer AnswerOrThrow(Type declared, IServiceProvider services) =>
        declared.IsAssignableTo(typeof(IRefusal))
            ? RefusalAnswerOrThrow(declared, services)
            : new GoodCaseAnswer(declared);

    private ICaseAnswer RefusalAnswerOrThrow(Type refusal, IServiceProvider services)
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
                    ? new ContentGivingCaseAnswer(answer, _ => refusal)
                    : throw new InvalidOperationException(
                        $"The refusal {Code(refusal)} has no answer. Name one at the route, or for the whole app: "
                        + $"new RefusalAnswers(new AnswerTo<{Code(refusal)}>(new Conflict409()))."
                    );
    }

    private static void RefuseSecondGoodCase(Type[] cases)
    {
        if (cases
                .Where(declared => declared.IsAssignableTo(typeof(IRefusal)) is false)
                .Where(declared => declared.Assembly != typeof(IRefusal).Assembly)
                .Take(2)
                .ToArray() is [var good, var second]
        )
            throw new InvalidOperationException(
                $"The outcome {Code(second)} has no usual answer, because {Code(good)} is the good one already. "
                + "Name an answer for each outcome with .Responding(…)."
            );
    }

    private static Type[] Cases(Type outcome) =>
        outcome.IsAssignableTo(typeof(IOneOf)) is false
            ? [outcome]
            : outcome.Assembly == typeof(IOneOf).Assembly
                ? outcome.GenericTypeArguments
                : throw new InvalidOperationException(
                    $"The outcome {Code(outcome)} derives from OneOfBase. Return the OneOf itself."
                );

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
