# An app writes the routes of a login

## Decision

An `OpenIdLogin` adds no path. The app writes four routes for it:

```csharp
new RouteGroup("/login",
    new Get("/", new LoginAnswer(login)),
    new Post("/callback", new LoginCallbackAnswer(login))
),
new RouteGroup("/logout",
    new Post("/", new LogoutAnswer(login)),
    new Get("/callback", new LogoutCallbackAnswer(login))
),
new Closed(login, …)
```

They are open to everyone. `?returnUrl=/orders` names the page to come back to, in the app or on a [named
website](0034-a-login-leads-back-to-a-named-website.md).

## Why

The routes of an app show each path it answers. The login reads its callback paths from them, so each path is written
once.

## Consequences

- If a route is missing, has a second path, a value in its path or a `Closed` around it, the app [doesn't
  start](0002-an-app-put-together-wrong-does-not-start.md).
- The provider posts its answer, so the code never gets into the request log. With the response mode `query`, the callback
  is a `Get`.
- The cookie is named after the login, so a route can move and nobody is logged out. A second login needs its own
  name: `new OpenIdLogin("staff", …)`.
- A closed route answers 401 and doesn't redirect, because a script can't follow a login page.
- If the provider refuses a login, the callback answers 401, and the log has the reason.

## Rejected

- One route for all four paths: the app would hide three.
- The client id as the name of the cookie: customers and staff may share a client.
- Roles from the access token: each provider has its own format.
