# An app builds each route once

## Decision

An app builds the endpoints of `Routes` while it is configured,
[after every ingredient](0054-an-app-builds-its-routes-last.md). It checks them and gives the same ones to ASP.NET. The
`CompositeEndpointDataSource` of ASP.NET keeps them, and builds them again if one of its sources reports a change.

`HttpMethodRoute` checks the function of its [answer](0048-a-route-takes-its-answer-as-an-object.md) with
`RequestDelegateFactory.InferMetadata`. That reads the parameters and compiles nothing.

## Why

ASP.NET compiles a function each time somebody looks at its endpoint. Every test would wait until each route is built
four times, and an app in production would be offline just as long.

## Consequences

- An app [refuses](0002-an-app-put-together-wrong-does-not-start.md) the same routes as before.
- `InferMetadata` misses a value that JSON cannot read or write, but the one build finds it. If that build fails,
  `Routes` checks each function in full, so the message can name the route at fault.
- Each convention runs once.
- If an `HttpMethodRoute` is mapped without `Routes`, such a value only shows when ASP.NET builds the route.

## Measured

.NET 10 on an Apple laptop, in memory, in a Release build.

| One look at 300 plain `Get` | Time |
| --- | --- |
| the check in `HttpMethodRoute`, a full build | 150 ms |
| the check of the paths in `Routes`, a second build | 140 ms |
| the authorization of ASP.NET, a third build | 140 ms |
| the first request, a fourth build | 140 ms |
| `InferMetadata` instead of the first build | 3 ms |

| Start up to the first answer | Four builds | One build |
| --- | --- | --- |
| 10 plain `Get` | 21 ms | 7 ms |
| 300 plain `Get` | 610 ms | 150 ms |
| 300 `Get` in one `Closed` | 595 ms | 158 ms |
| 50 `Get`, each in a `Closed` with its own login | 110 ms | 34 ms |

## Rejected

- Only `InferMetadata`: the message for such a value would name no route.
- One finished `RequestDelegate` for each function: the filters of a group would never run.
- Keeping the endpoints of other ingredients too: `MapControllers` looks for its own source and would add a second one.
