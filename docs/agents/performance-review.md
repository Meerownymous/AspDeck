# Performance review

The `performance-review` skill of the Home repo reads this page to learn how to measure AspDeck. A review takes
about two minutes.

## Backends

| Backend | Infrastructure | Start | Skip signal |
| --- | --- | --- | --- |
| an app in memory (`TestedApp`) | none | none | none |

## Seams

A fix goes into one of these interfaces: `IIngredient`, `IRoute`, `ILogin`, `IAccess`, `IFeature`.

## Priced-in costs

| Source | Cost | Bound |
| --- | --- | --- |
| [ADR 0041](../adr/0041-an-app-builds-each-route-once.md), Decision | "An app builds the endpoints of `Routes` while it is configured" | each route is built once, which takes about 0.5 ms |
| [ADR 0005](../adr/0005-an-app-adds-roles-at-each-request.md), Consequences | "A request on such a route costs the app one more read." | one read per request |
| [ADR 0015](../adr/0015-a-log-for-azure-names-the-console-beside-it.md), Consequences | "An app on Azure stops two seconds later" | two seconds, only on Azure |
| pull request #76 | a closed route checks twice who is calling | about 5 µs per request |

## Harness home

- Project: a console project called `perf`. Make two copies of the repo in the scratchpad, one for the base and one for
  the branch, and put the project into each. It references `AspDeck` and `AspDeck.Testing`.
- Run command: `dotnet build -c Release`, then run the built `perf.dll`. It runs anywhere.
- Log: set it to `LogLevel.Warning`. Otherwise you measure how fast the console prints.

## Cases

| Case | Sizes |
| --- | --- |
| start with plain `Get` routes, until the first answer arrives | 10, 300 |
| start with all routes in one `Closed` | 10, 300 |
| start with a `Closed` and a login for each route | 50 |
| requests to an open route, a closed one, and a closed one without a login | concurrency 1, 8, 64 |

## Known traps

- During the first starts, .NET is still compiling its own code. Start a few small apps first to warm up.
- If you measure starts and requests in one run, it takes longer than the time limit. Measure them in separate runs.
- A single run can mislead you. Run the base and the branch in turn, twice.

## Defaults

- Repeats: three starts, and four rounds of 20,000 requests after one round to warm up.
- Budget per case: 20 seconds.
- Worse than the base: a case only counts as worse if it is outside the spread in both runs.
