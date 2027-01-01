using Microsoft.Extensions.Logging;
using TurnFeature = AspDeck.IFeature<System.Collections.Generic.IList<AspDeck.ITurns>>;

namespace AspDeck.Ingredient;

/// <summary>
/// Work that an app does at fixed times, on one server at a time if it has turns.
/// </summary>
// A time that passes while the work runs or while the server sleeps is left out. With turns, each server asks once for each time. If it gets no
// answer, it asks again for up to an hour, or for half the time until the next run if that is shorter. The turn outlasts
// these questions, so no server does the work of another one again.
public sealed class FixedTimesWork(
    (string Title, string TurnName) names,
    Func<DateTimeOffset, IEnumerable<DateTimeOffset>> startAsTimes,
    TimeProvider clock,
    TurnFeature[] turnFeatures,
    Func<IServiceProvider, ILogger> servicesAsLogger,
    Func<DateTimeOffset, DateTimeOffset> startAsFirstRun,
    Func<DateTimeOffset, CancellationToken, Task> waitUntil,
    Func<ILogger, Func<CancellationToken, Task>> loggerAsWork
) : IngredientEnvelope(
    new TurnTakingWork(
        names,
        clock,
        turnFeatures,
        servicesAsLogger,
        _ => Task.CompletedTask,
        (logger, workInTurn) =>
        {
            var work = loggerAsWork(logger);
            var times =
                TimesAhead(startAsFirstRun, startAsTimes, clock)
                    .GetEnumerator();
            return
                cancel =>
                    WorkAtNextTime(
                        times,
                        startAsTimes,
                        waitUntil,
                        (timing, stop) =>
                            workInTurn(
                                timing,
                                async (stopWork, _) =>
                                {
                                    await work(stopWork);
                                    return TimeSpan.Zero;
                                },
                                stop
                            ),
                        clock,
                        cancel
                    );
        }
    )
)
{
    private const int MAX_TURN_MINUTES = 90;
    private const int MAX_ASKING_MINUTES = 60;
    private const int MAX_QUESTION_PAUSE_MINUTES = 1;

    private static IEnumerable<DateTimeOffset> TimesAhead(
        Func<DateTimeOffset, DateTimeOffset> startAsFirstRun,
        Func<DateTimeOffset, IEnumerable<DateTimeOffset>> startAsTimes,
        TimeProvider clock
    )
    {
        foreach (var time in
            startAsTimes(startAsFirstRun(clock.GetUtcNow()))
        )
            if (time >= clock.GetUtcNow())
                yield return time;
    }

    private static async Task<TimeSpan> WorkAtNextTime(
        IEnumerator<DateTimeOffset> times,
        Func<DateTimeOffset, IEnumerable<DateTimeOffset>> startAsTimes,
        Func<DateTimeOffset, CancellationToken, Task> waitUntil,
        Func<
            (TimeSpan TurnSpan, Func<TimeSpan> TurnAfterWork, TimeSpan PauseAfterRefusal, TimeSpan PauseWithoutAnswer),
            CancellationToken,
            Task<TimeSpan>
        > workInTurn,
        TimeProvider clock,
        CancellationToken cancel
    )
    {
        var pause = Timeout.InfiniteTimeSpan;
        if (times.MoveNext())
        {
            var time = times.Current;
            var gap = TimeToNextRun(time, startAsTimes);
            var questionPause =
                Shorter(
                    gap / 4,
                    TimeSpan.FromMinutes(MAX_QUESTION_PAUSE_MINUTES)
                );
            var lastQuestion =
                time
                + Shorter(
                    gap / 2,
                    TimeSpan.FromMinutes(MAX_ASKING_MINUTES)
                );
            var nextQuestion = time;
            do
            {
                await waitUntil(nextQuestion, cancel);
                pause =
                    clock.GetUtcNow() <= lastQuestion
                        ? await workInTurn(
                            (
                                TurnSpan(gap),
                                () =>
                                    TurnSpan(
                                        TimeToNextRun(
                                            Later(time, clock.GetUtcNow()),
                                            startAsTimes
                                        )
                                    ),
                                TimeSpan.Zero,
                                questionPause
                            ),
                            cancel
                        )
                        : TimeSpan.Zero;
                nextQuestion = clock.GetUtcNow() + pause;
            } while (pause > TimeSpan.Zero && nextQuestion <= lastQuestion);
            pause = TimeSpan.Zero;
        }
        return pause;
    }

    private static TimeSpan TimeToNextRun(
        DateTimeOffset moment,
        Func<DateTimeOffset, IEnumerable<DateTimeOffset>> startAsTimes
    ) =>
        startAsTimes(moment.AddTicks(1))
            .FirstOrDefault(DateTimeOffset.MaxValue)
            - moment;

    private static TimeSpan TurnSpan(TimeSpan gap) =>
        Shorter(
            gap / 4 * 3,
            TimeSpan.FromMinutes(MAX_TURN_MINUTES)
        );

    private static DateTimeOffset Later(DateTimeOffset one, DateTimeOffset other) => one > other ? one : other;

    private static TimeSpan Shorter(TimeSpan one, TimeSpan other) => one < other ? one : other;
}
