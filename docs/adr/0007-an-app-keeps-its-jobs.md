# An app keeps its jobs

## Decision

AspDeck does work outside a request in two forms. A `Cycle` [repeats work](0031-a-cycle-runs-as-the-app-starts.md) after a fixed pause. `Jobs` do work that
survives a restart. AspDeck declares the [interface `IBacklog`](0045-a-job-ends-once-its-work-is-done.md), and the app keeps the jobs in its own storage.

The constructor of `Jobs` takes an object that says [how failed jobs go on](0046-a-failed-job-waits-by-a-list-of-pauses.md). Without one, AspDeck tries again after
growing pauses. After a fixed number of tries the job counts as failed. It stays stored, and the log reports an error.

## Why

We want no order without its mail if the app stops between the two. An app with Apia saves the order and the job in one
commit.

## Consequences

- A job may run twice if the app stops in the middle of it. A mail can arrive twice, and a payment with a single try too.
- An app without storage has cycles alone.
- A test takes the `RamBacklog` of the package `AspDeck.Testing`. AspDeck itself has none, so no app loses jobs by accident.

## Rejected

- Jobs in the memory of the process: a restart loses them.
- A storage for jobs in AspDeck: it could not share a commit with the order.
- One fixed behaviour for failed jobs: a mail and a payment need different ones.
