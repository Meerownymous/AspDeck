# A route is closed until it is opened

## Decision

In an app with a login, a route answers people who are logged in. `Open` around routes changes who may use them, and
takes an `IAccess` that says so:

```csharp
new Open(
    new RoleAccess("editor", "admin"),
    new Post("/articles", (NewArticle article) => …)
)
```

`EveryoneAccess` opens a route to people without a login. An app without a login has no closed routes. An app writes an
`IAccess` of its own for a rule AspDeck lacks.

## Why

We want a forgotten line to lock a route. A locked route shows at the first call, and an open one shows the data of
others without anyone noticing.

## Consequences

- The `bool` for authentication on `Get`, `Post` and the others goes.
- A role is one form of access among others.
- An `Open` for a role in an app without a login keeps the app from starting, by
  [ADR 0002](0002-an-app-put-together-wrong-does-not-start.md).

## Rejected

- A wrapper that protects routes: a forgotten one leaves data open.
- Names of roles alone in `Open`: every other rule would need a second wrapper.
