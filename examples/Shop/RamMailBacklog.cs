using System.Collections.Concurrent;
using AspDeck;

namespace Shop;

/// <summary>
/// Waiting emails in memory, the longest overdue first.
/// </summary>
public sealed class RamMailBacklog(
    ConcurrentDictionary<Guid, WaitingMail> mailsByOrder,
    TimeProvider clock
) : IBacklog<Mail>
{
    public Task<IReadOnlyList<DueJob<Mail>>> DueJobs(CancellationToken cancel = default) =>
        Task.FromResult<IReadOnlyList<DueJob<Mail>>>(
            mailsByOrder.Values
                .Where(waiting => waiting.DueAt <= clock.GetUtcNow())
                .OrderBy(waiting => waiting.DueAt)
                .Select(waiting => new DueJob<Mail>(waiting.Mail, waiting.FailedTries))
                .ToArray()
        );

    public Task End(Mail mail, CancellationToken cancel = default)
    {
        mailsByOrder.TryRemove(mail.OrderId, out _);
        return Task.CompletedTask;
    }

    public Task Postpone(Mail mail, int failedTries, TimeSpan pause, CancellationToken cancel = default)
    {
        mailsByOrder[mail.OrderId] = new WaitingMail(mail, failedTries, clock.GetUtcNow() + pause);
        return Task.CompletedTask;
    }

    public Task Fail(Mail mail, CancellationToken cancel = default)
    {
        mailsByOrder[mail.OrderId] =
            mailsByOrder[mail.OrderId] with { DueAt = DateTimeOffset.MaxValue };
        return Task.CompletedTask;
    }
}
