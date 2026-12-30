# An app builds each route once

## Decision

`Routes` builds its endpoints as the app is configured, checks them and hands ASP.NET the same ones. The
`CompositeEndpointDataSource` of ASP.NET keeps them, and builds them again if one of its sources reports a change.

`HttpMethodRoute` checks the function of its [answer](0048-a-route-takes-its-answer-as-an-object.md) with `RequestDelegateFactory.InferMetadata`, which reads its parameters and compiles
nothing.

## Why

ASP.NET compiles a function at each look at its endpoint. We do not want each test to wait for four builds of every
route, nor an app in production to be away that long.

## Consequences

- An app [refuses](0002-an-app-put-together-wrong-does-not-start.md) the same routes as before.
- `InferMetadata` misses a value that JSON cannot read or write. The one build finds it. If that build fails, `Routes`
  checks each function in full, to name the route at fault.
- Each convention runs once.
- Once `Routes` is done, a group of ASP.NET inside it ignores a further route or convention, such as
  `RequireAuthorization()`, without a message. So does `MapControllers()`. A single route throws. A `Closed` protects.
- An `HttpMethodRoute` mapped without `Routes` shows such a value only as ASP.NET builds it.

## Measured

.NET 10 on an Apple laptop, in memory, in a Release build.

| One look at 300 plain `Get` | Time |
| --- | --- |
| the check in `HttpMethodRoute`, a full build | 150 ms |
| the check of the paths in `Routes`, a second one | 140 ms |
| the authorization of ASP.NET, a third one | 140 ms |
| the first request, a fourth one | 140 ms |
| `InferMetadata` in place of the first | 3 ms |

| Start up to the first answer | Four builds | One build |
| --- | --- | --- |
| 10 plain `Get` | 21 ms | 7 ms |
| 300 plain `Get` | 610 ms | 150 ms |
| 300 `Get` in one `Closed` | 595 ms | 158 ms |
| 50 `Get`, each in a `Closed` with its own login | 110 ms | 34 ms |

## Rejected

- A message at a late change to a group: only a second build finds it.
- `InferMetadata` alone: the message for such a value would name no route.
- One finished `RequestDelegate` for each function: the filters of a group would never run.
- The endpoints of other ingredients kept too: `MapControllers` looks for its own source and would add a second one.
