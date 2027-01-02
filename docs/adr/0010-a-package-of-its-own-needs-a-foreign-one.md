# An ingredient only gets its own package if it needs a foreign one

## Decision

`AspDeck` contains every ingredient that needs nothing but .NET. Its one foreign package is `OneOf`, by
[ADR 0049](0049-a-route-names-an-answer-for-each-outcome.md). If an ingredient needs another foreign package, it goes
into a package of its own:

| Package | Contains |
| --- | --- |
| `AspDeck` | the app, routes, Basic Auth, cycles, jobs and the rest |
| `AspDeck.OpenId` | login with OpenID Connect |
| `AspDeck.OpenApi` | description of the API |
| `AspDeck.Azure` | logging to Azure |
| `AspDeck.Eluvion` | [an answer with a use case](0050-a-package-answers-with-a-use-case.md) of Eluvion |
| `AspDeck.Testing` | an app that runs in memory for a test, with a user the test chooses, and with turns and jobs in memory |
| `AspDeck.Snippers.Harsh`, `AspDeck.Snippers.Tolerant` | the [rules for the style of routes](0011-an-app-brings-its-analyzer.md), as an error or as a warning |

## Why

An app that doesn't use Azure shouldn't need a package for Azure. If such a package has a flaw, it only reaches the apps
that use it.

## Consequences

- A new ingredient goes into `AspDeck` unless it needs a foreign package.
- A login made for tests stays out of the app that goes live.
- All packages share one version.

## Rejected

- One package for everything: each app would carry three packages it may never use.
- One package for each topic: we would have more packages to add and publish, and gain nothing.
