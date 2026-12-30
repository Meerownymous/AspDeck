# A logout is a POST

## Decision

An `OpenIdLogin` adds a second path that logs you out. For `/login` it is `/logout`, and for `/staff/login` it is
`/staff/logout`. Any other path gets `/logout` below it. Everyone may call it.

The path only accepts a `POST`:

```html
<form method="post" action="/logout?returnUrl=/bye">
    <button>Log out</button>
</form>
```

It removes the cookie of its own login and sends the person to the provider. The provider ends its session and sends
them back.

## Why

Another website could log our user out with a link or an image. The browser leaves our cookie out of a `POST` from
there, and without the cookie the path changes nothing.

At a shared computer, the next person could get in with the open session at the provider.

## Consequences

- Without the ID token, a provider asks the person first. So the cookie keeps the token, and grows by its size.
- `returnUrl` follows the rule of the [login](0019-a-login-at-a-provider-has-its-own-path.md).
- The provider has to know `/logout/callback`.
- If the provider has no logout or can't be reached, the login of the app still ends.
- If you log out at the provider, you stay logged in to the app.
- Two logins at one provider share its session, but each has its own cookie.
- For a cookie, a page on a subdomain belongs to the same website. The check of [ADR
  0021](0021-a-rule-says-which-requests-pass.md) refuses its `POST`.

## Rejected

- A link to `/logout`: if another website linked there, the browser would send our cookie along.
- A logout that the provider calls in the browser: every website could call it.
