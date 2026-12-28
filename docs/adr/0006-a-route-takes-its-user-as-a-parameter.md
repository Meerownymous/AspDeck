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

- An app stores these ids, so AspDeck computes them this way for good.
- A person who logs in with Google and with Microsoft is two users.
- Two `BasicAuthLogin` with one client id have the same user, by their provider `AspDeck.BasicAuth`.
- A user without a key gets 500.
- In a `Closed`, its login names the user. Elsewhere the first login with a key does.
- A `User` is a service of its request. No singleton takes one.
- An app does not start if an open route takes a `User`. A policy without a login passes the start.

## Rejected

- A decorator that hands a function `user()` to its routes: it fails outside a request.
- A `BindAsync` in `User`: a record is data.
- The id of the person in the path: a forgotten check shows the orders of others.
- `ClaimsPrincipal`: each provider names the key and the email in its own way.
