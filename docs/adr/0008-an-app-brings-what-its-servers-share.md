# An app provides what its servers share

## Decision

An app that runs on several servers gives its ingredients an object for what the servers share. A
[`Cycle`](0044-a-cycle-keeps-its-turn-for-its-pause.md) and [`Jobs`](0047-servers-take-turns-at-jobs-of-a-kind.md) take
one that says whose turn it is. A login takes one that stores the keys of its cookies. Each is optional, and without it
an ingredient works for one server. The keys are an [`IXmlRepository`](0036-an-interface-names-a-concept.md) of ASP.NET,
and AspDeck declares the interface `ITurns`.

```csharp
new Cycle("reminders", TimeSpan.FromDays(1), () => …)

new Cycle(
    "reminders",
    TimeSpan.FromDays(1),
    () => …,
    new PostgresTurns(database)
)
```

## Why

If the app runs on two servers, a customer could get two reminders. Only the app knows a place that all its servers can
reach, such as its database.

## Consequences

- A [`RequestLimit`](0029-a-caller-has-a-limit-of-requests.md) shares nothing.
- An app in a container needs a permanent place for its keys, even on one server. Otherwise each deployment logs
  everyone out.
- Each login with keys has its own data protection, so two logins may share keys. The data protection of the app stays
  as it is.
- A second server can read a cookie if its login has the same keys, path, authority and client id.
- An app loads the keys when it starts. If it cannot, it logs the reason and starts anyway.
- `FolderLoginKeys` writes plain text. Anyone who can read or add a key can log in as anyone.

## Rejected

- Support for only one server: a second one would change the constructors later.
- A lock for Postgres in AspDeck: every app would depend on one database.
- Keys for the one data protection of the app: two logins could name two places.
