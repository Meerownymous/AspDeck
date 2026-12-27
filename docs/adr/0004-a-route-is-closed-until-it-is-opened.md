# A route is closed until it is opened

## Decision

A route in a `Closed` answers callers who are logged in, by [ADR 0017](0017-a-closed-takes-its-login.md). `Open` around
routes changes who may use them, and takes an `IAccess` that says so:

```csharp
new Open(
    new RoleAccess("editor", "admin"),
    new Post("/articles", (NewArticle article) => …)
)
```

`Open` stands around one route or a `RouteGroup`, which puts its routes under one path. Where several `Open` stand
around a route, each of them has to let the caller in.

`EveryoneAccess` opens a route to callers without a login. A route outside a `Closed` is open. An app writes an
`IAccess` of its own for a rule AspDeck lacks.

## Why

We want a forgotten line inside a `Closed` to lock a route. A locked route shows at the first call, and an open one shows the data of
others without anyone noticing.

## Consequences

- The `bool` for authentication on `Get`, `Post` and the others goes.
- A route for everyone stands outside a group for a role.
- A role is one form of access among others.
- An access says by `NeedsLogin` whether it needs a login. The app does not start if its route has none, by
  [ADR 0002](0002-an-app-put-together-wrong-does-not-start.md).

## Rejected

- A wrapper around each closed route: a forgotten one leaves data open. One `Closed` around all of them has no such gap.
- The innermost `Open` alone: a line deep in a group could open what the group closes.
- Names of roles alone in `Open`: every other rule would need a second wrapper.
- A question to `Allows` at the start: the app could hang.
