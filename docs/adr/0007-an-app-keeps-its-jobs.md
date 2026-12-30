# An app stores its own jobs

## Decision

AspDeck does work outside a request in two ways. A `Cycle` [repeats work](0031-a-cycle-runs-as-the-app-starts.md) after
a fixed pause. `Jobs` do work that survives a restart. AspDeck declares the
[interface `IBacklog`](0045-a-job-ends-once-its-work-is-done.md), and the app keeps the jobs in its own storage.

The constructor of `Jobs` takes an object that says
[what happens after a job fails](0046-a-failed-job-waits-by-a-list-of-pauses.md). Without one, AspDeck tries again after
growing pauses. After a fixed number of tries, the job counts as failed. It stays stored, and the log reports an error.

## Why

If the app stopped right after it saved an order, the customer would never get the email. An app with Apia saves the
order and the job in one commit.

## Consequences

- A job may run twice if the app stops in the middle of it. An email can arrive twice. So can a payment, even with a
  single try.
- An app without storage can only use cycles.
- A test uses the `RamBacklog` from the package `AspDeck.Testing`. AspDeck itself has none, so no app loses jobs by
  accident.

## Rejected

- Jobs in the memory of the process: a restart loses them.
- A storage for jobs in AspDeck: it could not share a commit with the order.
- One fixed behaviour for failed jobs: an email and a payment need different ones.
