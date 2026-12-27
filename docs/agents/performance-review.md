# Performance review

The repo's profile for the `performance-review` skill of the Home repo. A review takes about two minutes.

## Backends

| Backend | Infrastructure | Start | Skip signal |
| --- | --- | --- | --- |
| an app in memory (`TestedApp`) | none | none | none |

## Seams

A fix lands in one of these interfaces: `IIngredient`, `IRoute`, `ILogin`, `IAccess`, `IFeature`.

## Priced-in costs

| Source | Cost | Bound |
| --- | --- | --- |
| [ADR 0002](../adr/0002-an-app-put-together-wrong-does-not-start.md), Consequences | "`Routes` checks each path once its groups are complete" | no change raises the start per route, and #75 lowers it |
| [ADR 0005](../adr/0005-an-app-adds-roles-at-each-request.md), Consequences | "A request on such a route costs one more read in the app." | one read |
| [ADR 0015](../adr/0015-a-log-for-azure-names-the-console-beside-it.md), Consequences | "An app on Azure stops two seconds later" | two seconds, on Azure alone |
| pull request #76 | a closed route checks its caller twice | about 5 µs a request |

## Harness home

- Project: a console project `perf` in a copy of the repo in the scratchpad, one copy for the base and one for the
  branch. It references `AspDeck` and `AspDeck.Testing`.
- Run command: `dotnet build -c Release`, then the built `perf.dll`. It runs anywhere.
- Log: `LogLevel.Warning`, or the console sets the pace.

## Cases

| Case | Sizes |
| --- | --- |
| start with plain `Get` routes, up to the first answer | 10, 300 |
| start with the routes in one `Closed` | 10, 300 |
| start with a `Closed` and a login for each route | 50 |
| requests to an open route, a closed one, and a closed one without a login | concurrency 1, 8, 64 |

## Known traps

- The first starts compile .NET itself. Warm up with a few small apps.
- Starts and requests in one run break the time limit. Run them apart.
- One run misleads. Run base and branch in turn, twice.

## Defaults

- Repeats: three starts, and four rounds of 20,000 requests after one to warm up.
- Budget per case: 20 seconds.
- Worse than the base: outside the spread in both runs.
