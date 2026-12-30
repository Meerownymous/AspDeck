# An app brings what its servers share

## Decision

An app that runs on several servers hands its ingredients an object for what the servers share. A
[`Cycle`](0044-a-cycle-keeps-its-turn-for-its-pause.md) and a [`JobWorker`](0047-servers-take-turns-at-jobs-of-a-kind.md)
take one that says whose turn it is. A login takes one that keeps the
keys of its cookies. Each is optional, and without it an ingredient works for one server. The keys are an
[`IXmlRepository`](0036-an-interface-names-a-concept.md) of ASP.NET, and AspDeck declares the interface `ITurns`.

```csharp
new Cycle("reminders", TimeSpan.FromDays(1), () => …)

new Cycle("reminders", TimeSpan.FromDays(1), () => …)
    .WithTurns(new PostgresTurns(database))
```

## Why

We do not want a customer to get two reminders if the app runs on two servers. The app alone knows a place that all its
servers reach, such as its database.

## Consequences

- A [`RequestLimit`](0029-a-caller-has-a-limit-of-requests.md) shares nothing.
- An app in a container names a lasting place for its keys, even on one server. Otherwise each deployment logs everyone
  out.
- Each login with keys has a data protection of its own, so two may share keys. That of the app stays.
- A second server reads a cookie if its login has the same keys, path, authority and client id.
- An app loads the keys as it starts. If it cannot, it logs the reason and starts.
- `FolderLoginKeys` writes plain text. Whoever reads or adds a key can log in as anyone.

## Rejected

- One server alone: a second one would later change the constructors.
- A lock for Postgres in AspDeck: every app would depend on one database.
- Keys for the one data protection of the app: two logins could name two places.
