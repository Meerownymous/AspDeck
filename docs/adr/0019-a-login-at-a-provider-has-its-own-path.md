# A login at a provider has its own path

## Decision

An `OpenIdLogin` adds a path to the app that leads to its provider. It is `/login`, or the one we name:

```csharp
new OpenIdLogin("/staff/login", settings.Section("Staff"))
```

The path is open to everyone. `?returnUrl=/orders` names the page to come back to, of the app or
of a [named website](0034-a-login-leads-back-to-a-named-website.md). The provider answers at `/callback` below the path. A cookie then keeps the person logged in.

Every other route in the `Closed` answers 401 without a login and 403 without access.

## Why

We do not want a script that asks for data to get the page of a provider. A 401 lets each page decide when to send a
person to the login.

We do not want customers in the routes of the staff if both log in at one provider.

## Consequences

- The path names the cookie, so a new path logs everyone out.
- Two logins with one path keep the app from starting, by [ADR 0002](0002-an-app-put-together-wrong-does-not-start.md).
- A login the provider refuses answers 401, and the log has the reason.
- The provider posts its answer, so the code in it stays out of the log of requests. Browsers need HTTPS for that.
- Roles come from the claim `roles` of the ID token, or the one `RolesFrom` names.

## Rejected

- A redirect to the provider from each closed route: a script cannot follow it.
- The path as a setting: the routes of an app would no longer show it.
- Roles from the access token, as Keycloak sends them: its form belongs to the provider.
