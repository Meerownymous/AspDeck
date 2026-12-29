# A login leads back to a named website

## Decision

The `returnUrl` of a login and a logout may name a page of a website in
[`AllowedOrigins`](0027-an-app-names-the-websites-that-may-call-it.md):

```html
<a href="/login?returnUrl=https://www.shop.example/cart">Log in</a>
```

Scheme, host and port have to be those of a named website. The redirect begins with the origin as the app names it, and the
path of the `returnUrl` follows.

Every other address leads to `/`. So does one with a user name, a `\` or a control character.

## Why

We want a user to come back to the page they left, also if the frontend has an address of its own.

## Consequences

- A website [without cookies](0035-a-named-website-may-call-without-cookies.md) is left out, for its pages have no use for a login.
- A named website that redirects anywhere leads our user anywhere too.
- A logout from a page on another domain leads back and changes nothing, for the browser keeps the cookie back.
- The provider knows the callback of the app alone, as before.

## Rejected

- A comparison by the beginning of the address: `https://www.shop.example.thief.example` would pass.
- A list of its own for the way back: a frontend would be named twice.
- The `returnUrl` as it came: a browser may read another host in it than .NET does.
