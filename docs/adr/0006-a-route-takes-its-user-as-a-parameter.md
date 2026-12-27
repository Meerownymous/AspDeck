# A route takes its user as a parameter

## Decision

A route that needs the person who is logged in names a `User` among its parameters:

```csharp
new Get("/orders", (User user) =>
    orders.ByOwner(user.Id)
)
```

`User` is a record of AspDeck. AspDeck computes its `Id`, a `Guid`, from the provider and the key the provider knows the
person by. The same login gives the same `Id` every time.

`User` also has a `Name` and an `Email`. One the login leaves out is an empty text.

## Format

| Part | Where it comes from |
| --- | --- |
| key | the claim `NameIdentifier`, or `sub` |
| provider | the issuer of that claim. If it has none of its own, the `AuthenticationType` of the login |
| `Id` | the first 16 bytes of HMAC-SHA256 over the key, with the provider as its secret, both in UTF-8 |

The bytes are in the order of RFC 9562, and its bits for version 8 and the variant replace those of the hash.

## Why

We want an app to save an order under its owner without a table that maps logins to ids. A `Guid` fits the entities of
Apia.

## Consequences

- An app stores these ids, so the way AspDeck computes them stays as it is for good.
- A person who logs in with Google once and with Microsoft once is two users.
- Two `BasicAuth` with one client id have the same user, for their provider is `AspDeck.BasicAuth`.
- A user without a key gets 500.
- In a `Closed`, its login names the user. Elsewhere the first login with a key does.
- A policy without a login passes the start, and its caller gets 500.
- An app does not start if its `Routes` have an open route with a `User`.

## Rejected

- A decorator that hands a function `user()` to its routes: it fails outside a request, and reads hidden global state.
- The id of the person in the path: a forgotten check shows the orders of others.
- `ClaimsPrincipal`: each provider names the key and the email in its own way.
