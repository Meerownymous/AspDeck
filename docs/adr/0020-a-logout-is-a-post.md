# A logout is a POST

## Decision

The route with a `LogoutAnswer` has to be a `Post`. With a `Get`, the app
[doesn't start](0002-an-app-put-together-wrong-does-not-start.md). A page logs out with a
[form](../logins.md#log-in-at-a-provider).

The logout also ends the session at the provider.

## Why

Another website could log our user out with a link or an image. The browser leaves our cookie out of a `POST` from
there, and without the cookie the route changes nothing.

At a shared computer, the next person could get in with the open session at the provider.

## Consequences

- Without the ID token, a provider asks the person first. So the cookie keeps the token, and grows by its size.
- If you log out at the provider, you stay logged in to the app.
- Two logins at one provider share its session, but each has its own cookie.
- For a cookie, a page on a subdomain belongs to the same website. The check of [ADR
  0021](0021-a-rule-says-which-requests-pass.md) refuses its `POST`.

## Rejected

- A link to `/logout`: if another website linked there, the browser would send our cookie along.
- A logout that the provider calls in the browser: every website could call it.
