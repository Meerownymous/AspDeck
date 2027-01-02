# An app has protection built in

## Decision

An app has four ingredients that you don't have to add:

- Error handling logs an exception and answers 500 without details, or 413.
- Strict JSON answers 400 if a request lacks a value, and names it.
- A value that breaks a [rule of its record](0055-an-app-checks-every-rule.md) gets 400.
- With a login by cookie or Basic Auth, a check refuses requests that another website sends in the name of a user.

An ingredient that the app adds for the same purpose has the last word. An `OnError` answers first, and `JsonRules` change
the strict rules. An `AllowedRequests` [adds requests that pass the check](0021-a-rule-says-which-requests-pass.md).

## Why

If the smallest app had a gap, nobody would notice until someone uses it.

## Consequences

- The built-in `OnError` is around the app's own and answers if that fails.
- AspDeck chooses the route and checks the login after `OnError`, so an exception there gets an answer too. ASP.NET does
  both before it.
- AspDeck finds the missing values itself, because .NET only names some. ASP.NET keeps each JSON body for this, a large
  one on disk.
- The constructor of an app doesn't mention these four.
- If another ingredient is missing, [ADR 0002](0002-an-app-put-together-wrong-does-not-start.md) applies. For these
  four, one setting fits every app. For a login, none does.

## Rejected

- Nothing built in: an app could go live without protection, and nothing would tell us.
- No start without the check for requests of other websites: each app would write the same line.
