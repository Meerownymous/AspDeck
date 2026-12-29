# An app adds roles at each request

## Decision

The roles of a person come from the login provider. An app may add a function of its own, and its roles count too. AspDeck
calls it at each request on a route that needs a role. The roles of the provider come with the login and stay
until the next one.

```csharp
new Roles(user => team.Roles(user.Id))
new Roles(team.RolesOf)
```

A route needs a role by an [`IAccess`](0004-a-route-is-closed-until-it-is-opened.md) whose `NeedsRole` says so, or by an
`[Authorize]` with roles. AspDeck asks once a request, [until it ends](0032-a-call-takes-its-cancellation-token.md).

## Why

We want a role an app takes away to be gone at the next click. An admin who leaves the team would otherwise keep their
rights until the login ends.

## Consequences

- A request on such a route costs one more read in the app.
- A second `Roles` keeps an app from starting.
- A cookie the app makes of the user on such a route keeps these roles.
- An `IAccess` of an app needs the new `NeedsRole`. AspDeck cannot tell otherwise which route needs a role.
- A policy that checks a role in a function sees those of the login alone.
- An app that finds the read too dear puts a cache behind its function.
- An app with Google as provider needs a function of its own for roles, for Google sends none.

## Rejected

- The app's roles in the cookie: a role taken away would last for hours or days.
- The roles of the provider alone: an app could not give roles by itself.
