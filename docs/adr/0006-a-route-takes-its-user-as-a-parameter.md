# A route takes its user as a parameter

## Decision

A route that needs the logged-in person takes a `User` as a parameter:

```csharp
new Get("/orders", (User user) =>
    orders.ByOwner(user.Id)
)
```

`User` is a record of AspDeck. AspDeck computes its `Id`, a `Guid`, from the provider and the provider's key for the
person. The same login gives the same `Id` every time.

`User` also has a `Name` and an `Email`. If the login leaves one out, it is an empty text.

## Format

| Part | Where it comes from |
| --- | --- |
| key | the claim `NameIdentifier`, or `sub` |
| provider | the issuer of that claim. If the claim has no issuer of its own, the `AuthenticationType` of the login |
| `Id` | the first 16 bytes of HMAC-SHA256 over the key, with the provider as its secret, both in UTF-8 |

The bytes are in the order of RFC 9562, and its bits for version 8 and the variant replace those of the hash.

## Why

To save an order under its owner, an app would otherwise need a table that maps logins to ids. A `Guid` also fits the
entities of Apia.

## Consequences

- Apps store these ids, so AspDeck must never compute them differently.
- A person who logs in with Google and Microsoft is two users.
- Two `BasicAuthLogin` with the same client id have the same user, because both have the provider `AspDeck.BasicAuth`.
- A user without a key gets 500.
- In a `Closed`, the user comes from its login. Elsewhere, it comes from the first login with a key.
- A `User` is a service of its request, so no singleton can take one.
- An app doesn't start if an open route takes a `User`. With a policy that needs no login, it still starts.

## Rejected

- A decorator that gives its routes a function `user()`: it fails outside a request.
- A `BindAsync` in `User`: a record is data.
- The id of the person in the path: a forgotten check shows the orders of others.
- `ClaimsPrincipal`: each provider names the key and the email differently.
