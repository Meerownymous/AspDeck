# A route takes its user as a parameter

## Decision

A route that needs the person who is logged in names a `User` among its parameters:

```csharp
new Get("/orders", (User user) =>
    ordersByOwner.Yield(user.Id)
)
```

`User` is a record of AspDeck. AspDeck computes its `Id`, a `Guid`, from the provider and the key the provider knows the
person by. The same login gives the same `Id` every time.

## Why

We want an app to save an order under its owner without a table that maps logins to ids. A `Guid` fits the entities of
Apia.

## Consequences

- An app stores these ids, so the way AspDeck computes them stays as it is for good.
- A person who logs in with Google once and with Microsoft once is two users.
- An app does not start if a route takes a `User` and is open for everyone.

## Rejected

- A decorator that hands a function `user()` to its routes: it fails outside a request, and reads hidden global state.
- The id of the person in the path: a forgotten check shows the orders of others.
- `ClaimsPrincipal`: each provider names the key and the email in its own way.
