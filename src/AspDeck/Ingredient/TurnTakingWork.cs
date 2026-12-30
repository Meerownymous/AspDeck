using AspDeck.Feature;
using AspDeck.Host;
using AspDeck.LogLine;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TurnFeature = AspDeck.IFeature<System.Collections.Generic.IList<AspDeck.ITurns>>;

namespace AspDeck.Ingredient;

/// <summary>
/// Work that an app repeats, on one server at a time if it has turns.
/// </summary>
// The work returns the pause that comes after it. It gets two signals: the first when the app stops or the turn is lost,
// the second only when the app stops. A turn lasts for the given time after the work, and at least a minute while the work
// runs. Slow work keeps its turn. If it doesn't get the turn, it asks again after a minute, or after the pause if that is
// shorter. If there are two features with turns, the last one wins.
public sealed class TurnTakingWork(
    (string Title, string TurnName) names,
    (TimeSpan Pause, TimeSpan TurnAfterWork, TimeProvider Clock) timing,
    TurnFeature[] turnFeatures,
    Func<IServiceProvider, ILogger> servicesAsLogger,
    Func<CancellationToken, Task> waitAtFirst,
    Func<ILogger, Func<CancellationToken, CancellationToken, Task<TimeSpan>>> loggerAsWork
) : IngredientEnvelope(
    new AsIngredient(builder =>
    {
        var allTurns = new List<ITurns>();
        new JoinedFeature<IList<ITurns>>(turnFeatures)
            .Configure(allTurns, builder.Environment);
        builder.Services.AddSingleton<IHostedService>(services =>
        {
            var logger =
                new FallbackPrintingLogger(
                    servicesAsLogger(services)
                );
            return
                new RepeatedWork(
                    waitAtFirst,
                    WorkAsNextPause(
                        names,
                        loggerAsWork(logger),
                        timing,
                        allTurns,
                        logger
                    ),
                    timing.Clock,
                    services.GetRequiredService<IHostApplicationLifetime>()
                );
        });
    })
)
{
    private const int MIN_TURN_MINUTES = 1;
    private const int TAKES_PER_TURN = 3;
    private const int MAX_ANSWER_SECONDS = 10;

    private static Func<CancellationToken, Task<TimeSpan>> WorkAsNextPause(
        (string Title, string TurnName) names,
        Func<CancellationToken, CancellationToken, Task<TimeSpan>> work,
        (TimeSpan Pause, TimeSpan TurnAfterWork, TimeProvider Clock) timing,
        IReadOnlyList<ITurns> allTurns,
        ILogger logger
    )
    {
        var holder = Guid.NewGuid();
        return
            allTurns is [.., var turns]
                ? cancel =>
                    WorkInTurn(
                        names.Title,
                        work,
                        timing,
                        (span, stop) =>
                            TakeTurn(
                                names.Title,
                                cancelTake => turns.Take(names.TurnName, holder, span, cancelTake),
                                timing.Clock,
                                logger,
                                stop
                            ),
                        logger,
                        cancel
                    )
                : cancel => work(cancel, cancel);
    }

    private static async Task<TimeSpan> WorkInTurn(
        string title,
        Func<CancellationToken, CancellationToken, Task<TimeSpan>> work,
        (TimeSpan Pause, TimeSpan TurnAfterWork, TimeProvider Clock) timing,
        Func<TimeSpan, CancellationToken, Task<TurnAnswer>> take,
        ILogger logger,
        CancellationToken cancel
    )
    {
        var shortestTurn = TimeSpan.FromMinutes(MIN_TURN_MINUTES);
        var span = timing.TurnAfterWork > shortestTurn ? timing.TurnAfterWork : shortestTurn;
        var nextPause = timing.Pause < shortestTurn ? timing.Pause : shortestTurn;
        var taken = await take(span, cancel) == TurnAnswer.Taken;
        if (cancel.IsCancellationRequested)
            await take(TimeSpan.Zero, CancellationToken.None);
        else if (taken)
        {
            nextPause =
                await WorkAndKeepTurn(
                    title,
                    work,
                    stop => Task.Delay(span / TAKES_PER_TURN, timing.Clock, stop),
                    stop => take(span, stop),
                    logger,
                    cancel
                );
            await take(timing.TurnAfterWork, CancellationToken.None);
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

    private enum TurnAnswer
    {
        Taken,
        Refused,
        Unknown
    }
}
