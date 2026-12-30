# A login leads back to a named website

## Decision

The `returnUrl` of a login or a logout may be a page of a website in
[`AllowedOrigins`](0027-an-app-names-the-websites-that-may-call-it.md):

```html
<a href="/login?returnUrl=https://www.shop.example/cart">Log in</a>
```

Its scheme, host and port have to be the same as those of a named website. The redirect begins with the origin as the
app names it, and then comes the path of the `returnUrl`.

Every other address leads to `/`. So does one with a user name, a `\` or a control character.

## Why

A user wants to come back to the page they left, even if the frontend has its own address.

## Consequences

- This doesn't work for a website [without cookies](0035-a-named-website-may-call-without-cookies.md), because its pages
  can't use a login.
- If a named website redirects to any address, it can send our user anywhere too.
- A logout from a page on another domain leads back but changes nothing, because the browser doesn't send the cookie.
- The provider still only knows the callback of the app.

## Rejected

- Comparing only the beginning of the address: `https://www.shop.example.thief.example` would pass.
- A separate list for the way back: we'd have to name a frontend twice.
- The `returnUrl` exactly as it came: a browser may read a different host in it than .NET does.
