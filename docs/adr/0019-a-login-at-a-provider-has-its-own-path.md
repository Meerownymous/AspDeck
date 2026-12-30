# A login at a provider has its own path

## Decision

An `OpenIdLogin` adds a path to the app that takes you to its provider. The path is `/login`, or the one you name:

```csharp
new OpenIdLogin("/staff/login", settings.Section("Staff"))
```

Everyone can open this path. `?returnUrl=/orders` names the page to come back to, in the app or on a [named
website](0034-a-login-leads-back-to-a-named-website.md). The provider answers at `/callback` below the path. A cookie
then keeps the person logged in.

Every other route in the `Closed` returns 401 without a login and 403 without access.

## Why

A script that asks for data can't use the login page of a provider. With a 401, each page decides when to send a person
to the login.

If customers and staff share a provider, customers must not get into the routes of the staff.

## Consequences

- The cookie is named after the path, so a new path logs everyone out.
- If two logins have the same path, the app [doesn't start](0002-an-app-put-together-wrong-does-not-start.md).
- If the provider refuses a login, the app returns 401, and the log has the reason.
- The provider posts its answer, so the code in it never gets into the request log. Browsers need HTTPS for that.
- Roles come from the claim `roles` of the ID token, or from the one in `RolesFrom`.

## Rejected

- A redirect to the provider from each closed route: a script can't follow it.
- The path as a setting: you wouldn't see it in the app's routes any more.
- Roles from the access token, where Keycloak puts them: each provider has its own format.
