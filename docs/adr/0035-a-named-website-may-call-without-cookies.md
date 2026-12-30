# A named website may call without cookies

## Decision

With `WithoutCookies`, no page of the websites in [`AllowedOrigins`](0027-an-app-names-the-websites-that-may-call-it.md)
can act with the cookie of a login:

```csharp
new AllowedOrigins("https://www.shop.example")
    .WithoutCookies()
```

If one of their pages sends a change, the built-in [check](0021-a-rule-says-which-requests-pass.md) only lets it pass if
no browser added a login to it:

| Request of a named website | Answer |
| --- | --- |
| has a cookie | 403 |
| is a form, plain text or an empty `POST`, and has an `Authorization` | 403 |
| any other | passes |

## Why

A partner should be able to send us a wish from their page, but without acting for our user.

CORS on its own doesn't stop a form. From a subdomain, a browser sends the form with our cookie. From anywhere, it sends
the form with a password that the user has typed in.

## Consequences

- A request without a login can do what any stranger may do.
- If a script sets `Authorization` itself, it passes with JSON. The browser asks the app first, and doesn't add a login
  of its own.
- The same script gets 403 for a form or an empty `POST`, because they look like those of a browser.
- The check doesn't see a login by a certificate or a Windows account.
- A [login](0034-a-login-leads-back-to-a-named-website.md) does not lead back to such a website.

## Rejected

- No change from such a page: it couldn't use an open route.
- Every change from such a page: a form there would act for our user.
