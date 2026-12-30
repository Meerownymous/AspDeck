# An app grows without a rewrite

## Decision

AspDeck combines the strengths of minimal and complex approaches. With a minimal one, you start in a few lines. A
complex one gives each part a name, its dependencies and its rules.

A new feature of AspDeck follows three rules:

| Who uses it | What must be true |
| --- | --- |
| a simple app | the feature takes one more line at most |
| a complex app | it composes the same objects into larger ones |
| an app without the feature | it does not notice the feature |

Routes are an example. Each line below is an `IRoute`, and an app can stop at any of them:

```csharp
new Get("/orders", () => orders.All())
new RouteGroup("/orders", new Get("/", () => orders.All()))
new OrderRoutes(orders)
new Closed(login, new OrderRoutes(orders))
```

## Why

A team should not have to choose between a quick start and a structure that lasts. If an app starts with one route, you
would otherwise have to rewrite it when it has fifty.

## Consequences

- We show a design in its simple and its complex form before we build it.
- If a feature breaks a rule, its own ADR gives the reason.
- Protection that every app needs is built in, by [ADR 0009](0009-an-app-has-protection-built-in.md). It is the
  exception to the third rule.
- An example starts small and gives its parts names as it grows.

## Rejected

- A second set of classes for large apps: an app would have to move from one set to the other.
- Only the minimal approach: each large app would have to find its own structure for its routes.
