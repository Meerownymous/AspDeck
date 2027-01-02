using AspDeck.Feature;
using AspDeck.Host;
using AspDeck.LogLine;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TurnFeature = AspDeck.IFeature<System.Collections.Generic.IList<AspDeck.ITurns>>;
using WorkInTurn = System.Func<
    (System.TimeSpan TurnSpan, System.Func<System.TimeSpan> TurnAfterWork, System.TimeSpan PauseAfterRefusal, System.TimeSpan PauseWithoutAnswer),
    System.Func<System.Threading.CancellationToken, System.Threading.CancellationToken, System.Threading.Tasks.Task<System.TimeSpan>>,
    System.Threading.CancellationToken,
    System.Threading.Tasks.Task<System.TimeSpan>
>;

namespace AspDeck.Ingredient;

/// <summary>
/// Work that an app repeats, on one server at a time if it has turns.
/// </summary>
// The work returns the pause that comes after it. It gets two signals: the first when the app stops or the turn is lost,
// the second only when the app stops. A turn lasts for the given time after the work, and at least a minute while the work
// runs. Slow work keeps its turn. If there are two features with turns, the last one wins. It throws during configuration
// if other work in the same app has turns with the same name.
public sealed class TurnTakingWork(
    (string Title, string TurnName) names,
    TimeProvider clock,
    TurnFeature[] turnFeatures,
    Func<IServiceProvider, ILogger> servicesAsLogger,
    Func<CancellationToken, Task> waitAtFirst,
    Func<ILogger, WorkInTurn, Func<CancellationToken, Task<TimeSpan>>> turnWorkAsRun
) : IngredientEnvelope(
    new AsIngredient(builder =>
    {
        var allTurns = new List<ITurns>();
        new JoinedFeature<IList<ITurns>>(turnFeatures)
            .Configure(allTurns, builder.Environment);
        if (allTurns.Count > 0)
            AddTurnOrThrow(names, builder.Services);
        builder.Services.AddSingleton<IHostedService>(services =>
        {
            var logger =
                new FallbackPrintingLogger(servicesAsLogger(services));
            return
                new RepeatedWork(
                    waitAtFirst,
                    turnWorkAsRun(
                        logger,
                        InTurn(names, clock, allTurns, logger)
                    ),
                    clock,
                    services.GetRequiredService<IHostApplicationLifetime>()
                );
        });
    })
)
{
    private const int MIN_TURN_MINUTES = 1;
    private const int MAX_QUESTION_PAUSE_MINUTES = 1;
    private const int TAKES_PER_TURN = 3;
    private const int MAX_ANSWER_SECONDS = 10;

    /// <summary>
    /// Work that an app repeats after a pause.
    /// </summary>
    // If it doesn't get the turn, it asks again after a minute, or after the pause if that is shorter.
    public TurnTakingWork(
        (string Title, string TurnName) names,
        (TimeSpan Pause, TimeSpan TurnAfterWork, TimeProvider Clock) timing,
        TurnFeature[] turnFeatures,
        Func<IServiceProvider, ILogger> servicesAsLogger,
        Func<CancellationToken, Task> waitAtFirst,
        Func<ILogger, Func<CancellationToken, CancellationToken, Task<TimeSpan>>> loggerAsWork
    ) : this(
        names,
        timing.Clock,
        turnFeatures,
        servicesAsLogger,
        waitAtFirst,
        (logger, workInTurn) =>
        {
            var work = loggerAsWork(logger);
            var longestPause = TimeSpan.FromMinutes(MAX_QUESTION_PAUSE_MINUTES);
            var questionPause = timing.Pause < longestPause ? timing.Pause : longestPause;
            return
                cancel =>
                    workInTurn(
                        (timing.TurnAfterWork, () => timing.TurnAfterWork, questionPause, questionPause),
                        work,
                        cancel
                    );
        }
    )
    { }

    private static void AddTurnOrThrow((string Title, string TurnName) names, IServiceCollection services)
    {
        if (services.Any(service => service.ServiceType == typeof(OwnedTurn) && names.TurnName.Equals(service.ServiceKey)))
            throw new InvalidOperationException(
                $"The {names.Title} has the turn \"{names.TurnName}\", and so does other work in this app. They would stop "
                + "each other from working. Give each a name of its own."
            );
        services.AddKeyedSingleton(names.TurnName, new OwnedTurn(names.Title));
    }

    private static WorkInTurn InTurn(
        (string Title, string TurnName) names,
        TimeProvider clock,
        IReadOnlyList<ITurns> allTurns,
        ILogger logger
    )
    {
        var holder = Guid.NewGuid();
        return
            allTurns is [.., var turns]
                ? (timing, work, cancel) =>
                    TakeTurnAndWork(
                        names.Title,
                        work,
                        timing,
                        (span, stop) =>
                            TakeTurn(
                                names.Title,
                                cancelTake => turns.Take(names.TurnName, holder, span, cancelTake),
                                clock,
                                logger,
                                stop
                            ),
                        clock,
                        logger,
                        cancel
                    )
                : (_, work, cancel) => work(cancel, cancel);
    }

    private static async Task<TimeSpan> TakeTurnAndWork(
        string title,
        Func<CancellationToken, CancellationToken, Task<TimeSpan>> work,
        (TimeSpan TurnSpan, Func<TimeSpan> TurnAfterWork, TimeSpan PauseAfterRefusal, TimeSpan PauseWithoutAnswer) timing,
        Func<TimeSpan, CancellationToken, Task<TurnAnswer>> take,
        TimeProvider clock,
        ILogger logger,
        CancellationToken cancel
    )
    {
        var shortestTurn = TimeSpan.FromMinutes(MIN_TURN_MINUTES);
        var span = timing.TurnSpan > shortestTurn ? timing.TurnSpan : shortestTurn;
        var answer = await take(span, cancel);
        var nextPause = answer == TurnAnswer.Unknown ? timing.PauseWithoutAnswer : timing.PauseAfterRefusal;
        if (cancel.IsCancellationRequested)
            await take(TimeSpan.Zero, CancellationToken.None);
        else if (answer == TurnAnswer.Taken)
        {
            nextPause =
                await WorkAndKeepTurn(
                    title,
                    work,
                    stop => Task.Delay(span / TAKES_PER_TURN, clock, stop),
                    stop => take(span, stop),
                    logger,
                    cancel
                );
            await take(timing.TurnAfterWork(), CancellationToken.None);
        }
        return nextPause;
    }

    private static async Task<TimeSpan> WorkAndKeepTurn(
        string title,
        Func<CancellationToken, CancellationToken, Task<TimeSpan>> work,
        Func<CancellationToken, Task> wait,
        Func<CancellationToken, Task<TurnAnswer>> retakeAsAnswer,
        ILogger logger,
        CancellationToken cancel
    )
    {
        using var workStop = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        using var workEnd = new CancellationTokenSource();
        var keptTurn =
            KeepTurn(
                title,
                wait,
                retakeAsAnswer,
                workStop,
                logger,
                workEnd.Token
            );
        try
        {
            return await work(workStop.Token, cancel);
        }
        finally
        {
            await workEnd.CancelAsync();
            await keptTurn;
        }
    }

    private static async Task KeepTurn(
        string title,
        Func<CancellationToken, Task> wait,
        Func<CancellationToken, Task<TurnAnswer>> retakeAsAnswer,
        CancellationTokenSource workStop,
        ILogger logger,
        CancellationToken cancel
    )
    {
        try
        {
            var earlierAnswer = TurnAnswer.Taken;
            var answer = TurnAnswer.Taken;
            while (answer == TurnAnswer.Taken || (answer, earlierAnswer) == (TurnAnswer.Unknown, TurnAnswer.Taken))
            {
                await wait(cancel);
                earlierAnswer = answer;
                answer = await retakeAsAnswer(cancel);
            }
            cancel.ThrowIfCancellationRequested();
            logger.LogWarning("The {Work} lost its turn, so its work was told to stop.", title);
            await SignalStop(title, workStop, logger);
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested)
        { }
    }

    private static async Task<TurnAnswer> TakeTurn(
        string title,
        Func<CancellationToken, Task<bool>> take,
        TimeProvider clock,
        ILogger logger,
        CancellationToken cancel
    )
    {
        using var takeStop = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        var answer = TurnAnswer.Unknown;
        try
        {
            answer =
                await take(takeStop.Token)
                    .WaitAsync(
                        TimeSpan.FromSeconds(MAX_ANSWER_SECONDS),
                        clock,
                        CancellationToken.None
                    )
                        ? TurnAnswer.Taken
                        : TurnAnswer.Refused;
        }
        catch (Exception) when (cancel.IsCancellationRequested)
        { }
        catch (Exception exception)
        {
            logger.LogError(exception, "The {Work} could not ask for its turn.", title);
            await SignalStop(title, takeStop, logger);
        }
        return answer;
    }

    private static async Task SignalStop(string title, CancellationTokenSource stop, ILogger logger)
    {
        try
        {
            await stop.CancelAsync();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "The {Work} got an exception as it gave the signal of a stop.", title);
        }
    }

    private sealed record OwnedTurn(string Owner);

    private enum TurnAnswer
    {
        Taken,
        Refused,
        Unknown
    }
}
