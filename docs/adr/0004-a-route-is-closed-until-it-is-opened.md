# A route is closed until it is opened

## Decision

A route in a `Closed` only answers callers who are logged in, by [ADR 0017](0017-a-closed-takes-its-login.md). An `Open`
around routes changes who may use them. It takes an `IAccess` that says so:

```csharp
new Open(
    new RoleAccess("editor", "admin"),
    new Post("/articles", (NewArticle article) => …)
)
```

An `Open` goes around one route or a `RouteGroup`, which puts its routes under one path. If a route has several `Open`
around it, each has to let the caller in.

`EveryoneAccess` opens a route to callers without a login. A route outside a `Closed` is open. If AspDeck lacks a rule,
an app writes its own `IAccess`.

## Why

If you forget a line inside a `Closed`, the route stays locked. You notice a locked route at the first call. An open one
shows other people's data, and nobody notices.

## Consequences

- The `bool` for authentication on `Get`, `Post` and the others is gone.
- A route for everyone goes outside a group for a role.
- A role is one kind of access among others.
- An access says in `NeedsLogin` whether it needs a login. If it does and its route has none, the app does not start, by
  [ADR 0002](0002-an-app-put-together-wrong-does-not-start.md).

## Rejected

- A wrapper around each closed route: if you forget one, its data is open. One `Closed` around all has no such gap.
- Only the innermost `Open` counts: a line deep in a group could open what the group closes.
- Only names of roles in `Open`: every other rule would need a second wrapper.
- A call of `Allows` at the start: the app could hang.
