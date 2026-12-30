# A package of its own needs a foreign one

## Decision

`AspDeck` holds every ingredient that .NET alone can serve. Its one foreign package is `OneOf`, by
[ADR 0049](0049-a-route-names-an-answer-for-each-outcome.md). An ingredient that needs a further package lives in a package
of its own:

| Package | Holds |
| --- | --- |
| `AspDeck` | the app, routes, Basic Auth, cycles, jobs and the rest |
| `AspDeck.OpenId` | login with OpenID Connect |
| `AspDeck.OpenApi` | description of the API |
| `AspDeck.Azure` | logging to Azure |
| `AspDeck.Eluvion` | [an answer with a use case](0050-a-package-answers-with-a-use-case.md) of Eluvion |
| `AspDeck.Testing` | an app run in memory for a test, with a user the test names, and turns and jobs in memory |

## Why

We do not want an app without Azure to carry a package for Azure. A flaw in such a package then reaches only the apps
that use it.

## Consequences

- A new ingredient goes to `AspDeck` unless it needs a foreign package.
- A login made for tests stays out of the app that goes live.
- All packages share one version.

## Rejected

- One package for all: each app would carry three packages it may never use.
- One package for each topic: more packages to add and publish, with nothing gained.
