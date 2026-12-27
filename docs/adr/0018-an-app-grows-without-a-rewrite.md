# An app grows without a rewrite

## Decision

AspDeck joins the strengths of minimal and complex approaches. A minimal one starts in a few lines, and a complex one
gives each part a name, its dependencies and its rules.

A new feature of AspDeck follows three rules:

| Who uses it | What holds |
| --- | --- |
| a simple app | the feature takes one more line at most |
| a complex app | it composes the same objects into larger ones |
| an app without the feature | it notices nothing of it |

A route shows the way. Each line below is an `IRoute`, and an app may stop at any of them:

```csharp
new Get("/orders", () => orders.All())
new RouteGroup("/orders", new Get("/", () => orders.All()))
new OrderRoutes(orders)
new Closed(login, new OrderRoutes(orders))
```

## Why

We do not want a team to choose between a quick start and a structure that lasts. An app that began with one route would
otherwise be written again once it has fifty.

## Consequences

- A design is shown in its simple and its complex form before it is built.
- A feature that breaks a rule names the reason in its own ADR.
- Protection that every app needs is built in, by [ADR 0009](0009-an-app-has-protection-built-in.md). It is the exception
  to the third rule.
- An example starts small and gives its parts names as it grows.

## Rejected

- A second set of classes for large apps: an app would have to move from one to the other.
- Minimal alone: each large app would find its own structure for its routes.
