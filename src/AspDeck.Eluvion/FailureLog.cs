using System.Data.Common;
using AspDeck.Ingredient;
using AspDeck.LogLine;
using Eluvion.Effect;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AspDeck.Eluvion;

/// <summary>
/// Effect that writes the kinds of a failure into the log of the app that has it as an ingredient.
/// </summary>
// The line is an error such as "The memory health failed: PostgresException 28P01". It has the class of the exception and of
// each one inside it, and the SQL state of a DbException, but never a message. If no app has the FailureLog yet, the effect
// throws, and that exception has the kinds. The app doesn't start if the name is empty or if the FailureLog is already in an
// app.
public sealed class FailureLog : EffectEnvelope<Exception>, IIngredient
{
    private readonly IIngredient inner;

    /// <summary>
    /// Log for failures of the given name.
    /// </summary>
    public FailureLog(string name) : this(name, new TaskCompletionSource<ILogger>())
    { }

    private FailureLog(string name, TaskCompletionSource<ILogger> logger) : base(failure =>
        LoggerOrThrow(name, failure, logger.Task)
            .LogError(
                "The {Work} failed: {Kinds}",
                name,
                Kinds(failure)
            )
    )
    {
        inner =
            new AsIngredient(
                _ => RefuseEmptyName(name),
                Place.Address,
                app => OpenOrThrow(name, app.Services, logger)
            );
    }

    public void Configure(WebApplicationBuilder builder) => inner.Configure(builder);

    public void Configure(WebApplication app, Place place) => inner.Configure(app, place);

    private static ILogger LoggerOrThrow(string name, Exception failure, Task<ILogger> logger) =>
        logger.IsCompletedSuccessfully
            ? logger.Result
            : throw new InvalidOperationException(
                $"The {name} failed: {Kinds(failure)}. No app has its {nameof(FailureLog)} yet, so the log doesn't show it. "
                + $"Add the {nameof(FailureLog)} to the ingredients of the app."
            );

    private static void RefuseEmptyName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidOperationException(
                $"A {nameof(FailureLog)} has no name. Name what fails, such as \"memory health\"."
            );
    }

    private static void OpenOrThrow(string name, IServiceProvider services, TaskCompletionSource<ILogger> logger)
    {
        if (logger.TrySetResult(new FallbackPrintingLogger(services.GetRequiredService<ILogger<FailureLog>>())) is false)
            throw new InvalidOperationException(
                $"The {nameof(FailureLog)} of the {name} is already in an app. Add it only once, and make a new one for each app."
            );
    }

    private static string Kinds(Exception failure) =>
        string.Join(
            ", ",
            WithInner(failure)
                .Select(Kind)
                .Distinct()
        );

    private static IEnumerable<Exception> WithInner(Exception failure) =>
        new[] { failure }
            .OfType<AggregateException>()
            .SelectMany(several => several.InnerExceptions)
            .Union(
                new[] { failure.InnerException }
                    .OfType<Exception>()
            ).SelectMany(WithInner)
            .Prepend(failure);

    private static string Kind(Exception failure) =>
        string.Join(
            " ",
            new[] { failure }
                .OfType<DbException>()
                .Select(refusal => refusal.SqlState)
                .OfType<string>()
                .Prepend(failure.GetType().Name)
        );
}
