# A logout is a POST

## Decision

An `OpenIdLogin` adds a second path that ends its login. `/login` has `/logout`, and `/staff/login` has `/staff/logout`. Any
other path has `/logout` below it. Everyone may call it.

The path answers a `POST` alone:

```html
<form method="post" action="/logout?returnUrl=/bye">
    <button>Log out</button>
</form>
```

It removes the cookie of its own login and leads to the provider, which ends its session and sends the person back.

## Why

We do not want another website to log our user out by a link or an image. A browser leaves our cookie out of a `POST` from
there, and without the cookie the path changes nothing.

We do not want the next person at a shared computer to come in through the session of the provider.

## Consequences

- The cookie keeps the ID token, for a provider asks the person without it. The cookie grows by its size.
- `returnUrl` follows the rule of the [login](0019-a-login-at-a-provider-has-its-own-path.md).
- The provider has to know `/logout/callback`.
- If the provider offers no logout or is unreachable, the login of the app still ends.
- A logout at the provider leaves the login of the app.
- Two logins at one provider share its session, and each keeps its own cookie.
- A page on a subdomain counts as the same website for a cookie. The check of
  [ADR 0021](0021-a-rule-says-which-requests-pass.md) turns its `POST` down.

## Rejected

- A link to `/logout`: a browser sends our cookie along if another website links there.
- A logout that the provider calls in the browser: every website could call it too.
