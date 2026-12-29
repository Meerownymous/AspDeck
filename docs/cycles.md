# Cycles

This page has the details of work that repeats. The [README](../README.md#a-cycle-repeats-work-by-itself) shows a first cycle.

## Repeat work

> **Ada:** As a user, I want an old invitation to be gone, so nobody uses it by mistake.\
> **Dev:** As a developer, I want to clean up every ten minutes without a second program.

A `Cycle` has a name, a pause and the work it repeats:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    new Routes(new Get("/hello", () => "Hello!")),
    // invitations is an object of our own.
    new Cycle(
        "old invitations",
        TimeSpan.FromMinutes(10),
        () => invitations.RemoveOld()
    )
)
```

The work runs as soon as the app has started, and again ten minutes after it ended. Two runs never overlap. An app may have
several cycles, and each runs by itself.

| What happens | What the cycle does |
| --- | --- |
| the work throws | the log has an error with the name, and the next run comes after the pause |
| the app stops during a pause | the pause ends at once |
| the app stops during the work | the app waits for it, as long as the `ShutdownTimeout` of ASP.NET says: 30 seconds for the whole app |
| the app runs on two servers | each of them does the work |
| the pause is below a millisecond or above 49 days | the app [does not start](adr/0002-an-app-put-together-wrong-does-not-start.md) |

Work that takes long asks for the signal of a stop. It hands the signal on and ends early:

```csharp
new Cycle(
    "old invitations",
    TimeSpan.FromMinutes(10),
    cancel => invitations.RemoveOld(cancel)
)
```

The function gives a `Task`, or does its work before it returns. A `ValueTask` becomes one by `.AsTask()`, or the
cycle does not wait for it.

**Each start of the app runs the work**, [whatever the pause](adr/0031-a-cycle-runs-as-the-app-starts.md). A daily
reminder notes that it was sent, or a new version of the app sends it again.

As the app grows, the cycle gets a name and what it needs:

```csharp
public sealed class InvitationCleanup(
    IInvitations invitations
) : IngredientEnvelope(
    new Cycle(
        "old invitations",
        TimeSpan.FromMinutes(10),
        cancel => invitations.RemoveOld(cancel)
    )
);
```

An app then lists `new InvitationCleanup(invitations)`. A `Cycle` whose work takes the signal
also takes a `TimeProvider`, so a test waits for no pause.
