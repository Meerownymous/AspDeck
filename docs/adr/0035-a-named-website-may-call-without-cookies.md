# A named website may call without cookies

## Decision

`WithoutCookies` lets no page of the websites in
[`AllowedOrigins`](0027-an-app-names-the-websites-that-may-call-it.md) act with the cookie of a login:

```csharp
new AllowedOrigins("https://www.shop.example")
    .WithoutCookies()
```

The built-in [rule](0021-a-rule-says-which-requests-pass.md) lets a change by their pages pass if no browser added a login to
it. A `LoginlessRequestAllowingRule` decides:

| Request of a named website | Answer |
| --- | --- |
| has a cookie | 403 |
| is a form, plain text or an empty `POST`, and has an `Authorization` | 403 |
| any other | passes |

## Why

We want a partner to send us a wish from their page, without acting for our user.

CORS alone does not stop a form. A browser sends it with our cookie from a subdomain, and with a typed password from
everywhere.

## Consequences

- A request without a login does what any stranger may do.
- A script that sets `Authorization` itself passes with JSON. The browser asks ahead of it, and adds no login of its own.
- The same script gets 403 for a form or an empty `POST`, which look like those of a browser.
- A login by a certificate or a Windows account is not seen.
- A [login](0034-a-login-leads-back-to-a-named-website.md) does not lead back to such a website.

## Rejected

- No change by such a page: an open route would be closed to it.
- Every change by such a page: a form there would act for our user.
