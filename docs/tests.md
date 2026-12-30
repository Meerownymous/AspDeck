# Tests

This page has the details of tests in memory. The [tea shop guide](tea-shop.md#a-test-checks-that-the-orders-stay-closed) has the first ones.

## Ask an app

> **Ada:** As a user, I want an app that still works after each change.\
> **Dev:** As a developer, I want many tests at once, and none to wait for a port.

A test project adds the package `AspDeck.Testing`. It comes with version 0.7.0, and until then we [take the code from GitHub](../README.md#starting-from-scratch). Its `TestedApp` takes the same ingredients as a `WebApp`:

```csharp
// The app starts, answers GET /orders and is gone again.
Assert.Equal(
    new Answer(HttpStatusCode.OK, "[]"),
    await new HostAnswers(
        new TestedApp(new Routes(new OrderRoutes(orders)))
    ).Answer("/orders")
);
```

An `Answer` is a record of status and body, so any test framework compares it. `HostAnswers` takes every
host with the test server of ASP.NET, with or without AspDeck. Its `Answer` takes an `HttpRequestMessage` too:

```csharp
new HttpRequestMessage(HttpMethod.Delete, "/orders/7")
```

A `TestedApp` opens no port. It may keep the `Url` of the app, and several with the same one run side by side.

A test runs in the folder of the test project, which has no `wwwroot`. An app with `StaticFiles` finds the one of its own
project if we name that project, `Shop` say:

```csharp
new TestedApp(
    () => WebApplication.CreateBuilder(
        new WebApplicationOptions { ApplicationName = "Shop" }
    ),
    new StaticFiles()
)
```

If a test asks an app several times or looks at a header, it takes an `HttpClient`:

```csharp
using var app =
    new TestedApp(new Routes(new OrderRoutes(orders)));
await app.StartAsync();
using var client = app.GetTestClient();
using var response = await client.GetAsync("/orders");
var contentType = response.Content.Headers.ContentType;
```

`GetTestClient()` comes from `Microsoft.AspNetCore.TestHost`. Its client follows no redirect and keeps no cookie.

## Log in a user

> **Ada:** As a user, I want my drafts closed to everyone but editors.\
> **Dev:** As a developer, I want a test to show who may use which route.

`TestLogin` runs every request as one user with the roles we give it:

```csharp
var drafts =
    new Routes(
        new Open(
            new RoleAccess("editor"),
            new Get("/drafts", () => "Green tea")
        )
    );

// Ada is an editor and reads the drafts.
Assert.Equal(
    new Answer(HttpStatusCode.OK, "Green tea"),
    await new HostAnswers(
        new TestedApp(new TestLogin("ada", "editor"), drafts)
    ).Answer("/drafts")
);

// Bob has no role and gets 403.
Assert.Equal(
    new Answer(HttpStatusCode.Forbidden, ""),
    await new HostAnswers(
        new TestedApp(new TestLogin("bob"), drafts)
    ).Answer("/drafts")
);
```

The user also gets into each `Closed`, whatever login it takes, so a test needs no secret. To test a request without a user, we leave `TestLogin` out and keep the login of the app.

## Test a job

> **Ada:** As a user, I want a mail for my order.\
> **Dev:** As a developer, I want to see that the order stores the mail and that the mail goes out.

`RamBacklog` keeps [jobs](jobs.md) in memory, for tests alone. It takes a queue of ours and reads it anew each time
AspDeck asks for due jobs:

```csharp
var mails = new ConcurrentQueue<Mail>();
var sent = new TaskCompletionSource<Mail>();
using var app =
    new TestedApp(
        // RamOrders is ours and adds a mail to the queue for each order.
        new Routes(new OrderRoutes(new RamOrders(mails))),
        new Jobs<Mail>(
            "mails",
            new RamBacklog<Mail>(mails),
            (mail, _) =>
            {
                sent.TrySetResult(mail);
                return Task.CompletedTask;
            },
            TimeSpan.FromMilliseconds(10)
        )
    );
await app.StartAsync();
using var client = app.GetTestClient();
await client.PostAsJsonAsync("/orders", order);

Assert.Equal(
    new Mail(order.Id, "ada@tea.example", "Thank you for: Green tea"),
    await sent.Task.WaitAsync(TimeSpan.FromSeconds(10))
);
```

A test that needs no order names the jobs: `new RamBacklog<Mail>(mail, otherMail)`.

| What happens | What `RamBacklog` does |
| --- | --- |
| a job joins the queue | it is due when AspDeck asks next |
| its work is done, or its last try failed | it is never due again, and our queue still has it |
| two jobs are equal | they count as one, so a job needs an id |
| the list makes new jobs at each read, as a `Select` with `Guid.NewGuid()` does | each one is due again without end, so such a list needs a `ToArray()` |
| several jobs are due | it gives all of them, for a test has few. The longest waiting comes first, and a new job waits from the first time it is read |
| the process ends | the jobs are gone, so an app in production needs [a database](jobs.md#keep-the-jobs-in-a-database) |

Requests and `Jobs` use the queue at the same time. A `ConcurrentQueue` allows that, and a `List` does not.

The memory is never down. A test of an outage takes an `IBacklog` of its own that throws.

The examples on this page need `System.Collections.Concurrent`, `System.Net.Http.Json` and
`System.Runtime.CompilerServices` as `using`.

## Test a failed job

> **Dev:** As a developer, I want to see the second try of a mail without a wait of a minute.

`Jobs` and `RamBacklog` take the same clock. This one jumps to the end of each wait:

```csharp
public sealed class JumpingClock(DateTimeOffset start) : TimeProvider
{
    private readonly StrongBox<DateTimeOffset> now = new(start);

    public override DateTimeOffset GetUtcNow() => now.Value;

    public override ITimer CreateTimer(
        TimerCallback callback,
        object? state,
        TimeSpan dueTime,
        TimeSpan period
    )
    {
        now.Value += dueTime;
        return base.CreateTimer(callback, state, TimeSpan.Zero, period);
    }
}
```

The first try fails, and the test notes when each one comes:

```csharp
var start = new DateTimeOffset(2026, 1, 10, 0, 0, 0, TimeSpan.Zero);
var clock = new JumpingClock(start);
var tries = new ConcurrentQueue<string>();
var sent = new TaskCompletionSource();
using var app =
    new TestedApp(
        new Jobs<Mail>(
            "mails",
            new RamBacklog<Mail>(clock, mail),
            (_, _) =>
            {
                tries.Enqueue($"{clock.GetUtcNow() - start}");
                if (tries.Count == 1)
                    throw new TimeoutException();
                sent.TrySetResult();
                return Task.CompletedTask;
            },
            TimeSpan.FromSeconds(5),
            clock
        )
    );
await app.StartAsync();
await sent.Task.WaitAsync(TimeSpan.FromSeconds(10));

Assert.Equal(["00:00:00", "00:01:00"], tries);
```

The clock fits one `Cycle` or one `Jobs`, without turns and without `.AtOnce(…)`. Several waits at once would each move it on.

## Test work that several servers share

> **Ada:** As a user, I want one reminder a day, however many servers the shop has.\
> **Dev:** As a developer, I want to see that the other servers wait.

`RamTurns` keeps [turns](cycles.md#take-turns-on-several-servers) in memory, for tests alone. After the reminder, the test
asks for the turn as another server would:

```csharp
var turns = new RamTurns();
var sent = new TaskCompletionSource();
using var app =
    new TestedApp(
        new Cycle(
            "reminders",
            TimeSpan.FromDays(1),
            () => sent.TrySetResult(),
            turns
        )
    );
await app.StartAsync();
await sent.Task.WaitAsync(TimeSpan.FromSeconds(10));
await app.StopAsync();

// The app keeps the turn for a day, so another server sends nothing.
Assert.False(
    await turns.Take(
        "reminders",
        Guid.NewGuid(),
        TimeSpan.FromDays(1)
    )
);
```

Two apps with the same turns and the same backlog are two servers, and each mail goes out once:

```csharp
var sent = new ConcurrentQueue<Mail>();
var bothStarted = new TaskCompletionSource();
var allSent = new TaskCompletionSource();
var delivery =
    new Jobs<Mail>(
        "mails",
        new RamBacklog<Mail>(mail, otherMail),
        async (job, _) =>
        {
            await bothStarted.Task;
            sent.Enqueue(job);
            if (job == otherMail)
                allSent.TrySetResult();
        },
        TimeSpan.FromMilliseconds(10),
        new RamTurns()
    );
using var first = new TestedApp(delivery);
using var second = new TestedApp(delivery);
await first.StartAsync();
await second.StartAsync();
// Time for the second server to ask, while the first one works.
await Task.Delay(100);
bothStarted.SetResult();
await allSent.Task.WaitAsync(TimeSpan.FromSeconds(10));
await first.StopAsync();
await second.StopAsync();

Assert.Equal([mail, otherMail], sent);
```

`new RamTurns(clock)` ends the turns by a clock of ours. Its memory is never down, so a test of an outage takes an `ITurns`
of its own that throws. The turns are gone once the process ends, and a second server
does not see them. So an app in production keeps them in [a database](cycles.md#keep-the-turns-in-a-database).
