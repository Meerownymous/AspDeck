# A closed route does not redirect to the login

## Decision

Without the cookie of an `OpenIdLogin`, a route in its `Closed` returns 401. It doesn't redirect to the provider. Each
page has a link to the [login](../logins.md#log-in-at-a-provider) instead.

## Why

A script that asks for data can't follow a redirect to the login page of a provider. With a 401, each page decides when
to send a person there.

## Consequences

- A person who opens a closed route in the browser sees an empty page with 401.
- A logged-in user without access gets 403.

## Rejected

- The redirect that ASP.NET does by itself: it saves a page the link, but each `fetch` fails at the provider.
- A redirect only for requests that accept HTML: a program that accepts anything would get it too.
