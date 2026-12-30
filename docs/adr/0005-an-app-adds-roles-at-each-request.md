# An app adds roles at each request

## Decision

The roles of a person come from the login provider. An app can add a function for more roles. AspDeck calls it at each
request on a route that needs a role. The roles of the provider come with the login and stay until the next one.

```csharp
new Roles(user => team.Roles(user.Id))
new Roles(team.RolesOf)
```

A route needs a role if the `NeedsRole` of its [`IAccess`](0004-a-route-is-closed-until-it-is-opened.md) says so, or if
it has an `[Authorize]` with roles. AspDeck calls the function once per request, and
[cancels it if the request ends first](0032-a-call-takes-its-cancellation-token.md).

## Why

If the app takes a role away, it is gone at the next click. An admin who leaves the team would otherwise keep their
rights until the login ends.

## Consequences

- A request on such a route costs the app one more read.
- An app with a second `Roles` doesn't start.
- A cookie that the app makes from the user on such a route keeps these roles.
- An `IAccess` of an app needs the new `NeedsRole`. Otherwise AspDeck cannot tell which route needs a role.
- A policy that checks a role in a function only sees the roles of the login.
- If the read is too expensive, the app puts a cache behind its function.
- With Google as its provider, an app needs its own function, because Google sends no roles.

## Rejected

- The app's roles in the cookie: a role taken away would last for hours or days.
- Only the roles of the provider: an app couldn't give roles by itself.
