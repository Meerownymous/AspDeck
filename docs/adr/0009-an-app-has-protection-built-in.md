# An app has protection built in

## Decision

An app has three ingredients without naming them:

- Error handling logs an exception and answers 500 without details.
- Strict JSON answers 400 to a request that lacks a value, and names it.
- With a login by cookie or Basic Auth, a check turns down requests another website sends in the name of a user.

An ingredient of the app has the last word on its purpose: an `OnError` answers first, a `Json` changes the strict
rules, and an `AllowedRequests` [replaces the rule of the check](0021-a-rule-says-which-requests-pass.md).

## Why

We want the smallest app to be safe. Nobody notices a missing protection until someone uses the gap.

## Consequences

- The built-in `OnError` stands around the one of the app, and answers if that one fails.
- AspDeck chooses the route and checks the login behind `OnError`, so an exception there gets its answer. ASP.NET by itself
  does both ahead of it.
- AspDeck finds the missing values, for .NET names only some. ASP.NET keeps each JSON body for it, a large one on disk.
- The constructor of an app leaves these three unsaid, and the README names them.
- Every other ingredient that is missing follows [ADR 0002](0002-an-app-put-together-wrong-does-not-start.md): one setting
  fits every app for these three, and none does for a login.

## Rejected

- Nothing built in: an app could go live without protection, and nothing would tell us.
- No start without the check for requests of other websites: each app with a login would write the same line.
