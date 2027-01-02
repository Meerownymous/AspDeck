# The common outcomes come from Replycate

Amends [ADR 0057](0057-a-common-outcome-has-a-usual-answer.md).

## Decision

`AspDeck.Eluvion` answers the outcomes of [Replycate](https://github.com/Meerownymous/Replycate):

| Refusal | Status |
| --- | --- |
| `NoSuch` | 404 |
| `Expired` | 410 |
| `Unacceptable` | 422 |
| `Forbidden` | 403 |
| `Conflict`, `Incomplete` | 409 |
| `TooMany` | 429 |
| `Unavailable` | 503 |

`Done` gets 200, `Created` 201 and `Accepted` 202.

## Why

Apia answers with the same refusals when something is missing or not complete yet. So a route can answer what a read
returns, and nobody has to translate it.

A 409 says that the request is fine but doesn't fit the state of the thing. That is true for an upload that still lacks a
part, and the client can try again later.

## Consequences

- A new outcome in Replycate needs an answer here, in `GoodCaseAnswer` or in `UsualCaseAnswer` and
  `UnansweredRefusalRule`.
- The package needs Eluvion 0.5.0 and Replycate 0.2.0 or later.
- `AspDeck` itself still references neither Eluvion nor Replycate. Its rule only compares names.

## Rejected

- 404 for `Incomplete`: the client couldn't tell an unfinished upload from one that doesn't exist.
- 503 for `Incomplete`: it says that the server has a problem.
- A reference from `AspDeck` to Replycate: a route without use cases needs no refusals.
