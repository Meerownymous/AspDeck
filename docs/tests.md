# Tests

This page is about tests in memory. You can see the first ones in the [tea shop
guide](tea-shop.md#a-test-checks-that-the-orders-stay-closed).

## Send a request to an app

> **Ada:** As a user, I want an app that still works after each change.\
> **Dev:** As a developer, I want to run many tests at once, and none of them should wait for a port.

Add the package `AspDeck.Testing` to your test project. Its `TestedApp` takes the same ingredients as a
`WebApp`:

```csharp
// The app starts, answers GET /orders and stops again.
Assert.Equal(
    new Answer(HttpStatusCode.OK, "[]"),
    await new HostAnswers(
        new TestedApp(
            new Routes(new Get("/orders", () => orders.All()))
        )
    ).Answer("/orders")
);
```

An `Answer` is a record with a status and a body, so you can compare it in any test framework. `HostAnswers` works with
every host that uses the test server of ASP.NET, with or without AspDeck. You can also give its `Answer` method an
`HttpRequestMessage`:

```csharp
new HttpRequestMessage(HttpMethod.Delete, "/orders/7")
```

A `TestedApp` doesn't open a port. You can leave the `Url` of your app in it, and even run several apps with the same
`Url` at the same time.

A test runs in the folder of the test project, which has no `wwwroot`. If your app has `StaticFiles`, tell it the name
of its own project, for example `Shop`. Then it finds the `wwwroot` of that project:

```csharp
new TestedApp(
    () => WebApplication.CreateBuilder(
        new WebApplicationOptions { ApplicationName = "Shop" }
    ),
    new StaticFiles("/", "wwwroot")
)
```

If you want to send several requests to one app or look at a header, use an `HttpClient`:

```csharp
using var app =
    new TestedApp(
        new Routes(new Get("/orders", () => orders.All()))
    );
await app.StartAsync();
using var client = app.GetTestClient();
using var response = await client.GetAsync("/orders");
var contentType = response.Content.Headers.ContentType;
```

`GetTestClient()` comes from `Microsoft.AspNetCore.TestHost`. Its client doesn't follow redirects and doesn't keep
cookies.

## Log in a user

> **Ada:** As a user, I want only editors to see my drafts.\
> **Dev:** As a developer, I want a test that shows who may use which route.

With `TestLogin`, every request comes from one user, who has the roles you choose:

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

This user also gets into every `Closed`, no matter which login it uses, so your test needs no secret. If you want to
test a request without a user, leave `TestLogin` out and keep the login of your app.

## Test a job

> **Ada:** As a user, I want an email for my order.\
> **Dev:** As a developer, I want to see that the order stores the email and that the email goes out.

`RamBacklog` keeps [jobs](jobs.md) in memory and is only meant for tests. You give it your own queue, and it reads the
queue again each time AspDeck asks for due jobs:

```csharp
var mails = new ConcurrentQueue<Mail>();
// You write RamOrders. It adds an email to the queue for each order.
var orders = new RamOrders(mails);
var sent = new TaskCompletionSource<Mail>();
using var app =
    new TestedApp(
        new Routes(
            new Post("/orders", (Order order) => orders.Add(order))
        ),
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

If your test needs no order, you can list the jobs directly: `new RamBacklog<Mail>(mail, otherMail)`.

| What happens | What `RamBacklog` does |
| --- | --- |
| you add a job to the queue | the job is due when AspDeck asks next |
| the work of a job is done, or its last try failed | the job is never due again, but it is still in your queue |
| two jobs are equal | they count as one, so give each job an id |
| your list makes new jobs each time it is read, like a `Select` with `Guid.NewGuid()` | there are new due jobs every time, without end. Call `ToArray()` on such a list |
| several jobs are due | it returns all of them, because a test only has a few. The one that has waited longest comes first, and a new job waits from the first time it is read |
| the process ends | the jobs are gone, so an app in production needs [a database](jobs.md#keep-the-jobs-in-a-database) |

Requests and `Jobs` use the queue at the same time. A `ConcurrentQueue` is safe for that, but a `List` is not.

`RamBacklog` is never down. If you want to test an outage, write your own `IBacklog` that throws.

The examples on this page need a `using` for `System.Collections.Concurrent` and one for `System.Net.Http.Json`.

## Test a failed job

> **Dev:** As a developer, I want to see the second try of an email without waiting for a minute.

Give `Jobs` and `RamBacklog` the same clock. A `JumpingClock` starts at a time you choose and jumps to the end of each
wait. In this test, the first try fails, and we write down when each try comes:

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

Use the clock for one `Cycle` or one `Jobs`, without turns and without `.AtOnce(…)`. If several waits run at once, each
of them moves the clock forward, even one that is cancelled. A timeout ends at once. A `PeriodicTimer` only moves the
clock for its first tick.

## Test work that several servers share

> **Ada:** As a user, I want one reminder a day, no matter how many servers the shop has.\
> **Dev:** As a developer, I want to see that the other servers wait.

`RamTurns` keeps [turns](cycles.md#take-turns-on-several-servers) in memory and is only meant for tests. After the
reminder, our test asks for the turn, just as another server would:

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

Two apps with the same turns and the same backlog behave like two servers, and each email goes out once:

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
// The second server has time to ask while the first one works.
await Task.Delay(100);
bothStarted.SetResult();
await allSent.Task.WaitAsync(TimeSpan.FromSeconds(10));
await first.StopAsync();
await second.StopAsync();

Assert.Equal([mail, otherMail], sent);
```

With `new RamTurns(clock)`, the turns end by your own clock. `RamTurns` is never down, so write your own `ITurns` that
throws if you want to test an outage. The turns are gone when the process ends, and a second server doesn't see them. So
in production, keep them in [a database](cycles.md#keep-the-turns-in-a-database).
