# Logins, users and roles

This page has the details of who gets into an app. The [README](../README.md#closing-a-route) adds a first login.

## Close routes

```csharp
var settings = new AppSettings();

new WebApp(
    new Url("http://localhost:5001"),
    new Routes(
        // Everyone may see the products.
        new Get("/products", () => "Green tea"),
        new Closed(
            // It reads Login:ClientId and Login:Secret.
            new BasicAuthLogin(settings.Section("Login")),
            // Only this client may see the orders.
            new Get("/orders", () => "Two green teas")
        )
    )
)
```

`Closed` says what is closed, and the login inside says how to get in. `BasicAuthLogin` asks each request for a client id and
a secret. A client is a program or a person that calls the app. A request without them gets 401 on every route inside:

```bash
curl -u "shop-frontend:my secret" http://localhost:5001/orders
```

| Where a `Closed` stands | What happens |
| --- | --- |
| around all routes | a route we forget to open [stays locked](adr/0004-a-route-is-closed-until-it-is-opened.md) |
| beside another `Closed` | each lets in [callers of its own login alone](adr/0017-a-closed-takes-its-login.md) |
| inside another `Closed` | the app [does not start](adr/0002-an-app-put-together-wrong-does-not-start.md) |
| around a route with an `[AllowAnonymous]` | the app does not start |

> **Warning:** A group of ASP.NET inside `Routes` ignores a `RequireAuthorization()` that comes later, and
> [its routes stay open without a message](routes.md#routes-of-aspnet). A `Closed` around the group closes them.

Basic authentication sends the secret along with each request, so an app in production needs HTTPS. Without its two
settings the app does not start.

## Log in at a provider

A provider is a service that knows people, such as Microsoft or Keycloak. OpenID Connect is the way to ask it. The
login lives in a package of its own:

```bash
dotnet add package AspDeck.OpenId
```

The package comes with version 0.7.0. Until then we [take the code from GitHub](../README.md#starting-from-scratch).

```csharp
new Closed(
    // It reads Login:Authority, Login:ClientId and Login:Secret.
    new OpenIdLogin(settings.Section("Login")),
    new Get("/orders", () => "Two green teas")
)
```

The app now has a path `/login`, open to everyone. A page links to it and names the way back:

```html
<a href="/login?returnUrl=/orders">Log in</a>
```

A user logs in at the provider and comes back to `/orders`. A cookie keeps them logged in until they close the browser, or stay
away for 14 days. Every other route in the `Closed` answers 401 without that cookie. A `returnUrl` leads to a
page of the app or of a [website we name](frontend.md#call-the-app-from-another-website), and any other one to `/`.

| Setting | What it holds |
| --- | --- |
| `Authority` | the address of the provider, such as `https://login.microsoftonline.com/{tenant}/v2.0`. It needs HTTPS, except on our own machine |
| `ClientId` | the name the provider gave our app |
| `Secret` | the secret the provider gave our app |

At the provider we enter the address of our app with `/login/callback` as the one to come back to. The provider sends
roles as the claim `roles`. Microsoft names it so, and in Keycloak we add a mapper with that name to the ID token.

If our provider has another name for them, `RolesFrom` says which:

```csharp
// The roles are in the claim "groups".
new OpenIdLogin(settings.Section("Login"))
    .RolesFrom("groups")
```

The name may come from the settings, here from `Login:Roles`:

```csharp
new OpenIdLogin(settings.Section("Login"))
    .RolesFrom(settings.Value("Login:Roles"))
```

As an argument it is a [feature](errors-and-logs.md#features): `new OpenIdLogin(settings.Section("Login"), new RolesClaim("groups"))`.
A new name counts from the next login on.

A form logs them out, here and at the provider:

```html
<form method="post" action="/logout">
    <button>Log out</button>
</form>
```

They come back to `/`, or to the page in `returnUrl`. A link does nothing, for
[another website could set one too](adr/0020-a-logout-is-a-post.md). At the provider we enter the address of our app
with `/logout/callback` as the one to come back to after a logout.

An app with customers and staff has two logins, each with [a path and a cookie of its
own](adr/0019-a-login-at-a-provider-has-its-own-path.md):

```csharp
new Routes(
    new Closed(
        new OpenIdLogin(settings.Section("Login")),
        new OrderRoutes(orders)
    ),
    new Closed(
        // Staff log in at /staff/login and out at /staff/logout.
        new OpenIdLogin("/staff/login", settings.Section("Staff")),
        new StaffRoutes(orders)
    )
)
```

The way back from the provider needs HTTPS, though some browsers accept `http://localhost`. An app behind a proxy
[names it](production.md#behind-a-proxy), or the way back leads to HTTP.

## Several logins for the same routes

> **Ada:** As a user, I want to read the orders in the browser and by a script.\
> **Dev:** As a developer, I want to write each route once, whoever calls it.

A `JoinedLogin` makes one login of several. Each of them lets a caller in:

```csharp
new Closed(
    new JoinedLogin(
        // People log in at the provider.
        new OpenIdLogin(settings.Section("Login")),
        // A script sends a client id and a secret. It is a
        // user of its own.
        new BasicAuthLogin(settings.Section("Script"))
    ),
    new OrderRoutes(orders)
)
```

Which form we take depends on the routes:

| We want | We write |
| --- | --- |
| the same routes for the callers of several logins | one `Closed` with a `JoinedLogin` |
| routes of its own for each login | [a `Closed` for each login](#log-in-at-a-provider) |
| some routes for both, and more for one of them | both forms, with the same login object |

Here customers and admins see the orders, and admins alone see the reports:

```csharp
var admin = new BasicAuthLogin(settings.Section("Admin"));

new Routes(
    new Closed(
        new JoinedLogin(
            new BasicAuthLogin(settings.Section("Customer")),
            admin
        ),
        new OrderRoutes(orders)
    ),
    // The same object, so the app adds this login once.
    new Closed(admin, new ReportRoutes(orders))
)
```

| What happens | When |
| --- | --- |
| the app does not start | the `JoinedLogin` has no login |
| the log names each `BasicAuthLogin` that refused the caller | none of them knows the client id and the secret |
| the user is that of the last login, with the roles that each login brings | someone comes in by two logins at once |
| the browser asks for a name and a password as soon as a route answers 401 | a `BasicAuthLogin` is among the logins, also beside an `OpenIdLogin` |

## Keep people logged in after a deployment

> **Ada:** As a user, I want to stay logged in while the app gets a new version.\
> **Dev:** As a developer, I want each server of my app to know who is logged in.

ASP.NET locks the cookie of a login with keys, and keeps them on the machine. A new container starts without them, and
everyone is logged out. An `OpenIdLogin` takes an object that keeps the keys where we say:

```csharp
new OpenIdLogin(
    settings.Section("Login"),
    // The folder outlives the container.
    new FolderLoginKeys("/data/login-keys")
)
```

Several servers with the same keys, login path and settings know each other's logins. One may finish a login that another one
began. Two logins of an app [may share the keys](adr/0008-an-app-brings-what-its-servers-share.md) or have their own.

**Whoever reads or changes this folder can log in as anyone, with every role.** `FolderLoginKeys` does not encrypt the keys:

| What we take care of | Why |
| --- | --- |
| The folder stays out of the repo, the image and open backups | each copy of a key opens the app |
| All servers run under one account | on Linux and macOS no other account can read the files |
| On Windows we limit the folder to that account | the files take the rights of the folder |

If two servers start at the same moment with no keys yet, each makes one of its own. They may refuse each other's cookies
for a day, so the very first start is one server alone.

An app with a database keeps the keys there. `IDatabase` is an interface of our own:

```csharp
public sealed class DatabaseLoginKeys(IDatabase database)
    : XmlRepositoryEnvelope(
        // All keys as a string[], in any order.
        () => database.LoginKeys(),
        // Each key is XML of about 1,000 characters, and its
        // name is its own. The column has no limit.
        (name, key) => database.AddLoginKey(name, key)
    );
```

An app that cannot read the keys at its start logs the reason and starts. `/login` then answers 500, and the routes behind it
answer 401 until the keys are back. `FolderLoginKeys` and `XmlRepositoryEnvelope` live in `AspDeck.LoginKey`.

The keys are an `IXmlRepository` of ASP.NET, so a ready class does as well. This one comes with the package
`Microsoft.AspNetCore.DataProtection.StackExchangeRedis`:

```csharp
new OpenIdLogin(
    settings.Section("Login"),
    new RedisXmlRepository(() => redis.GetDatabase(), "login-keys")
)
```

## The user

A route in a `Closed` names a `User` among its parameters:

```csharp
new Closed(
    new BasicAuthLogin(settings.Section("Login")),
    // GET /me answers with the user as JSON.
    new Get("/me", (User user) => user),
    // POST /orders saves the order under its owner.
    new Post(
        "/orders",
        (User user, NewOrder order) =>
            orders.Save(user.Id, order.Item)
    )
)
```

`orders` is an object of our own. The user has three values:

| Value | What it holds |
| --- | --- |
| `Id` | a `Guid`, [the same at every login](adr/0006-a-route-takes-its-user-as-a-parameter.md) with one provider |
| `Name` | the name, or an empty text. With `BasicAuthLogin` it is the client id |
| `Email` | the email, or an empty text. `BasicAuthLogin` knows none |

A person who logs in at two providers is two users. Two `BasicAuthLogin` with the same client id share one user.
An app [does not start](adr/0002-an-app-put-together-wrong-does-not-start.md) if a route takes a `User` and is
open for everyone.

A route with `.Taking(…)` takes the user by [`new LoggedInUser()`](routes.md#an-answer-for-each-outcome).

## Open routes

> **Ada:** As a user, I want to read the help before I log in.\
> **Dev:** As a developer, I want to name the few open routes among closed ones.

`Open` stands around routes and takes an access: the rule that says who may use them. `EveryoneAccess` lets
every caller in, a person or a program:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    new Routes(
        new Closed(
            new BasicAuthLogin(settings.Section("Login")),
            new RouteGroup("/orders",
                // GET /orders asks for the login.
                new Get("/", () => "Two green teas"),
                // GET /orders/help is open for everyone.
                new Open(
                    new EveryoneAccess(),
                    new Get("/help", () => "Ask us")
                )
            )
        )
    )
)
```

An access is an `IAccess`:

```csharp
public interface IAccess
{
    // The app asks it about callers without a login too.
    // cancel ends the check once the browser goes away.
    Task<bool> Allows(
        ClaimsPrincipal caller,
        CancellationToken cancel = default
    );

    // The app asks it as it starts.
    bool NeedsLogin();

    // If so, the caller has the roles of the app too.
    bool NeedsRole();
}
```

We write one of our own for any other rule. It may answer at once or with a `Task`:

```csharp
public sealed class ClientAccess(string clientId) : AccessEnvelope(
    caller => caller.HasClaim(ClaimTypes.Name, clientId)
);
```

If the rule asks a database, its function takes `cancel` too. The question then ends once the browser goes away.
`ITeam` is an interface of our own:

```csharp
public sealed class MemberAccess(ITeam team) : AccessEnvelope(
    (caller, cancel) => team.Includes(caller, cancel)
);
```

`AccessEnvelope` takes up to three functions:

| Function | Without it |
| --- | --- |
| whether the caller is allowed | |
| whether the access needs a login | it needs one |
| whether it asks for a role | it asks for none |

In an app without a login, an access of our own answers 500 to a caller it refuses.

`new Open(new ClientAccess("shop-frontend"), …)` answers 403 to every other client, and 401 without a login. Where
several `Open` stand around a route, [each has to let the caller in](adr/0004-a-route-is-closed-until-it-is-opened.md).

| Routes that no login covers | What happens |
| --- | --- |
| without an `Open` | they are open |
| in an `Open` whose access needs a login | the app does not start |

`EveryoneAccess` and `AccessEnvelope` live in `AspDeck.Access`, and `ClaimTypes` in `System.Security.Claims`.

## Roles

> **Ada:** As an editor, I want to write articles and leave the settings to the admins.\
> **Dev:** As a developer, I want to see beside a route who may use it.

A role is a name for what a user may do. `RoleAccess` lets in each user with at least one of the roles it names:

```csharp
new Closed(
    login,
    // Editors and admins may write articles.
    new Open(
        new RoleAccess("editor", "admin"),
        new Post("/articles", (NewArticle article) => article)
    ),
    // Only admins may change the settings.
    new Open(
        new RoleAccess("admin"),
        new RouteGroup("/settings",
            new Put("/theme", (Theme theme) => theme)
        )
    )
)
```

`NewArticle` and `Theme` are records of our own. The roles come from the `login`, such as an `OpenIdLogin`.
A `BasicAuthLogin` knows none, so its clients get 403 here.

| Login | Caller without a login | User without the role |
| --- | --- | --- |
| `BasicAuthLogin` | 401 | 403 |
| `OpenIdLogin` | 401 | 403 |
| a cookie of ASP.NET, on a route whose function takes or returns a record | 401 | 403 |
| a cookie of ASP.NET, on any other route | a redirect to its login page | a redirect to its page for denied access |

## Roles from your own app

> **Ada:** As a user, I do not want a former admin to change my settings.\
> **Dev:** As a developer, I want the roles of my own app to count at each request.

`Roles` asks our app for the roles of a user. They count beside those of the login:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    // team is an object of our own. It answers with a
    // Task<string[]>, or with a string[] at once.
    new Roles(user => team.Roles(user.Id)),
    new Routes(
        new Closed(
            login,
            new Open(
                new RoleAccess("admin"),
                new Get("/settings", () => "dark")
            )
        )
    )
)
```

The app asks [at each request](adr/0005-an-app-adds-roles-at-each-request.md) to a route that needs a role, and at
no other. A role that `team` takes away is gone at the next click. If a policy of ASP.NET checks a role in a function of
its own, the app cannot see that and asks for none.

If the browser goes away, nobody needs the answer any more. A function that takes `cancel` hands it to the database, and
the read [ends with the request](adr/0032-a-call-takes-its-cancellation-token.md):

```csharp
new Roles((user, cancel) => team.Roles(user.Id, cancel))
```

As the app grows, the work moves into a class of its own. `Roles` takes the method:

```csharp
// Task<string[]> RolesOf(
//     User user, CancellationToken cancel = default)
new Roles(team.RolesOf)
```

A method without `cancel` does as well. If there are two of that name, one with `cancel` and one without, we write the
lambda, for C# cannot choose. If the read is too dear, `team` keeps a cache.

## Requests from other websites

A browser may send a user's cookie along with a form of another website. It does the same with a
password that a person typed in for a `BasicAuthLogin`. Developers know this attack as CSRF. An app with a login by cookie
or a `BasicAuthLogin` has a [check against it built in](adr/0021-a-rule-says-which-requests-pass.md):

| Who sends a `POST`, `PUT`, `PATCH` or `DELETE` | What happens |
| --- | --- |
| a page of our app | it passes |
| a page of another website, also on another subdomain or port | 403, unless [`AllowedOrigins`](frontend.md#call-the-app-from-another-website) name it. `WithoutCookies` has more rules |
| a program such as `curl` | it passes, for no browser adds a login to it |

A `GET` passes from everywhere, so a `Get` of ours must change nothing. The check asks the headers `Sec-Fetch-Site` and
`Origin`, which no page can forge. Without the first one it compares `Origin` with `Host`, so an app behind a proxy
[names it](production.md#behind-a-proxy).

If a partner sends us orders from their website, a function names what passes too. The built-in check stays on for
everyone else:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    new AllowedRequests(request =>
        request.Request.Headers.Origin
            == "https://partner.example"
    ),
    new Routes(new OrderRoutes(orders))
)
```

The page of the partner then acts for the user who is logged in. An async function does as well, and the app asks it only
about a request that it would refuse.

`AllowedRequests` turns the check on in any app, also without a login by cookie. It only adds what passes. A rule that
refuses more is a [middleware](middleware.md) of our own.
