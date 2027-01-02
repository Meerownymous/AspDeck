# Logins, users and roles

This page explains how you decide who gets into your app. If you have no login yet, start with the
[README](../README.md#closing-a-route), which adds a first one.

## Close routes

```csharp
var settings = new AppSettings();

new WebApp(
    new Url("http://localhost:5001"),
    new Routes(
        // Everyone may see the products.
        new Get("/products", () => "Green tea"),
        new Closed(
            // Reads the settings Login:ClientId
            // and Login:Secret.
            new BasicAuthLogin(settings.Section("Login")),
            // Only this client may see the orders.
            new Get("/orders", () => "Two green teas")
        )
    )
)
```

All routes inside a `Closed` need a login, and its first argument says which one. With `BasicAuthLogin`, each request has to
send a client id and a secret. A client is a program or a person that calls the app. Without the right id and secret, every
route inside returns 401. This is how you send them:

```bash
curl -u "shop-frontend:my secret" http://localhost:5001/orders
```

| Where you put a `Closed` | What happens |
| --- | --- |
| around all routes | if you forget to open a route, it [stays closed](adr/0004-a-route-is-closed-until-it-is-opened.md) |
| next to another `Closed` | each one only lets in [callers of its own login](adr/0017-a-closed-takes-its-login.md) |
| inside another `Closed` | the app [doesn't start](adr/0002-an-app-put-together-wrong-does-not-start.md) |
| around a route with an `[AllowAnonymous]` | the app doesn't start |

If you have a route group of ASP.NET inside `Routes`, you can also call its `RequireAuthorization()`
[in another ingredient](routes.md#routes-of-aspnet).

Basic authentication sends the secret with each request, so your app needs HTTPS in production. If one of the two settings is
missing, the app doesn't start.

## Let programs in with an API key

> **Ada:** As a user, I want the stock of the shop to be up to date.\
> **Dev:** As a developer, I want my warehouse program to send the stock, and nobody else.

An API key is a long random text that a program sends with each request. An `ApiKeyLogin` takes the name of the program, and
reads the key from the setting with that name:

```csharp
// Keys:Warehouse and Keys:Till have a key each.
var keys = settings.Section("Keys");

new Routes(
    new Closed(
        new ApiKeyLogin("Warehouse", keys),
        new Put("/stock", (Stock stock) => shelf.Fill(stock))
    ),
    new Closed(
        new ApiKeyLogin("Till", keys),
        new Get("/prices", () => shelf.Prices())
    )
)
```

`Stock` and `shelf` are our own. The program sends its key in the header `Authorization`:

```bash
curl http://localhost:5001/prices \
    -H "Authorization: Bearer 3kf9…"
```

`openssl rand -base64 32` makes a good key. Keep it in a [user secret or an environment variable](settings.md#read-a-value).

| What happens | When |
| --- | --- |
| the app doesn't start | a key is missing or empty, begins or ends with whitespace, or belongs to two programs |
| the caller gets 401 | the key is missing or wrong, or it belongs to another `Closed` |
| both programs can use the routes | you put their logins into a [`JoinedLogin`](#several-logins-for-the-same-routes) |

The request sends the key itself, so your app needs HTTPS in production. Everyone can read the script of a web page, so a key
doesn't belong there.

## Log in at a provider

A provider is a service where people already have an account, such as Microsoft or Keycloak. Your app talks to it with
OpenID Connect. This login has its own package:

```bash
dotnet add package AspDeck.OpenId
```

```csharp
// Reads Login:Authority, Login:ClientId and Login:Secret.
var login = new OpenIdLogin(settings.Section("Login"));

new Routes(
    new RouteGroup("/login",
        new Get("/", new LoginAnswer(login)),
        new Post("/callback", new LoginCallbackAnswer(login))
    ),
    new RouteGroup("/logout",
        new Post("/", new LogoutAnswer(login)),
        new Get("/callback", new LogoutCallbackAnswer(login))
    ),
    new Closed(login, new Get("/orders", () => "Two green teas"))
)
```

The login needs four routes, and you choose their paths. They are open to everyone:

| Answer | Who asks for it |
| --- | --- |
| `LoginAnswer` | a user who wants to log in |
| `LoginCallbackAnswer` | the provider, which sends the user back after the login |
| `LogoutAnswer` | a user who wants to log out |
| `LogoutCallbackAnswer` | the provider, which sends the user back after the logout |

Link to the login from a page, and say where the user should go after it:

```html
<a href="/login?returnUrl=/orders">Log in</a>
```

The user logs in at the provider and comes back to `/orders`. A cookie keeps them logged in until they close the browser or
stay away for 14 days. Without that cookie, every route in the `Closed` [returns
401](adr/0019-a-closed-route-does-not-redirect.md).

The `returnUrl` can be a page of your app or of a [website that you allow](frontend.md#call-the-app-from-another-website).
With any other address, the user goes to `/`.

| Setting | What it is |
| --- | --- |
| `Authority` | the address of the provider, such as `https://login.microsoftonline.com/{tenant}/v2.0`. It needs HTTPS, unless the provider runs on your own machine |
| `ClientId` | the id that the provider gave your app |
| `Secret` | the secret that the provider gave your app |

The provider has to know where to send users after the login. Enter the address of your app there, followed by the path of
the `LoginCallbackAnswer`, here `/login/callback`.

AspDeck reads the roles of a user from the claim `roles`. Microsoft already uses this name. In Keycloak, add a mapper with
that name to the ID token.

If your provider uses a different name, set it with `RolesFrom`:

```csharp
// The roles are in the claim "groups".
new OpenIdLogin(settings.Section("Login"))
    .RolesFrom("groups")
```

You can also read the name from the settings, here from `Login:Roles`:

```csharp
new OpenIdLogin(settings.Section("Login"))
    .RolesFrom(settings.Value("Login:Roles"))
```

You can also pass it as a [feature](errors-and-logs.md#features):
`new OpenIdLogin(settings.Section("Login"), new RolesClaim("groups"))`. If you change the name, it takes effect when a user
logs in the next time.

With this form, users log out of your app and of the provider:

```html
<form method="post" action="/logout">
    <button>Log out</button>
</form>
```

After that, they come back to `/` or to the page in `returnUrl`. You need a form, because a link to `/logout` doesn't log
anyone out. Otherwise, [another website could log your users out with a link](adr/0020-a-logout-is-a-post.md).

The provider also has to know where to send users after the logout. Enter the address of your app there, followed by
the path of the `LogoutCallbackAnswer`, here `/logout/callback`.

The app doesn't start if something is wrong with these routes. The message shows the line to write:

| What is wrong | What to write |
| --- | --- |
| one of the four routes is missing | the route from the message |
| an answer has two paths | one of them |
| a path has a value, such as `/{shop}/login` | a fixed path, because the provider has to know it |
| one of the routes is in a `Closed` | the route next to the `Closed`, because nobody is logged in yet |
| another route has the path of a callback | another path for one of them |

A provider sends a user back with a `POST`, so the code of the login never gets into a log of URLs. If the provider refuses
a login, the `LoginCallbackAnswer` returns 401, and the log has the reason.

If you set the response mode `query` with a [feature](errors-and-logs.md#features), the user comes back with a `GET`. Then
the `LoginCallbackAnswer` needs a `Get`. If your provider may do both, write a `Get` and a `Post` with the same path.

If your app has customers and staff, give it two logins. The second one needs a name, which also names its cookie:

```csharp
var login = new OpenIdLogin(settings.Section("Login"));
var staff = new OpenIdLogin("staff", settings.Section("Staff"));

new Routes(
    new RouteGroup("/login",
        new Get("/", new LoginAnswer(login)),
        new Post("/callback", new LoginCallbackAnswer(login))
    ),
    new RouteGroup("/logout",
        new Post("/", new LogoutAnswer(login)),
        new Get("/callback", new LogoutCallbackAnswer(login))
    ),
    new Closed(login,
        new Get("/orders", (User user) => orders.Of(user))
    ),
    new RouteGroup("/staff",
        new RouteGroup("/login",
            new Get("/", new LoginAnswer(staff)),
            new Post("/callback", new LoginCallbackAnswer(staff))
        ),
        new RouteGroup("/logout",
            new Post("/", new LogoutAnswer(staff)),
            new Get("/callback", new LogoutCallbackAnswer(staff))
        ),
        new Closed(staff,
            new Get("/orders", () => orders.All())
        )
    )
)
```

If you change a path later, nobody is logged out. If you change the name, everyone has to log in again.

Users can only come back from the provider over HTTPS, although some browsers accept `http://localhost`. If your app is
behind a proxy, [tell the app about it](production.md#behind-a-proxy). Otherwise the provider sends users back to an HTTP
address.

## Several logins for the same routes

> **Ada:** As a user, I want to read the orders in my browser and also with a script.\
> **Dev:** As a developer, I want to write each route only once, no matter who calls it.

A `JoinedLogin` combines several logins into one. A caller only needs one of them to get in:

```csharp
new Closed(
    new JoinedLogin(
        // People log in at the provider.
        // This login also needs its four routes.
        login,
        // A script sends a client id and a secret.
        // The app sees it as a separate user.
        new BasicAuthLogin(settings.Section("Script"))
    ),
    new Get("/orders", (User user) => orders.Of(user))
)
```

What you write depends on your routes:

| You want | You write |
| --- | --- |
| the same routes for several logins | one `Closed` with a `JoinedLogin` |
| different routes for each login | [a `Closed` for each login](#log-in-at-a-provider) |
| some routes for both logins, and more routes for one of them | both of the above, with the same login object |

Here, customers and admins can see the orders, but only admins can see the reports:

```csharp
var admin = new BasicAuthLogin(settings.Section("Admin"));

new Routes(
    new Closed(
        new JoinedLogin(
            new BasicAuthLogin(settings.Section("Customer")),
            admin
        ),
        new Get("/orders", (User user) => orders.Of(user))
    ),
    // We use the same object again,
    // so the app adds this login only once.
    new Closed(admin,
        new Get("/reports", () => orders.Report())
    )
)
```

| What happens | When |
| --- | --- |
| the app doesn't start | the `JoinedLogin` has no login |
| the log lists each `BasicAuthLogin` that refused the caller | none of them knows the client id and the secret |
| the log lists each `ApiKeyLogin` that refused the caller | none of them knows the API key |
| the app takes the user of the last login, with the roles from all of these logins | someone uses two logins at once |
| the browser asks for a name and a password when a route returns 401 | one of the logins is a `BasicAuthLogin`, even if there is an `OpenIdLogin` too |

## Keep people logged in after a deployment

> **Ada:** As a user, I want to stay logged in when the app gets a new version.\
> **Dev:** As a developer, I want every server of my app to know who is logged in.

ASP.NET encrypts the login cookie with keys, and it stores these keys on the machine. A new container starts without them, so
everyone is logged out. You can give `OpenIdLogin` an object that stores the keys in a place you choose:

```csharp
new OpenIdLogin(
    settings.Section("Login"),
    // This folder is still there after the container is gone.
    new FolderLoginKeys("/data/login-keys")
)
```

If several servers have the same keys, login name and settings, they accept each other's logins. A user can even start to log
in on one server and finish on another. If your app has two logins, they
[can share the keys](adr/0008-an-app-brings-what-its-servers-share.md) or have separate ones.

**Anyone who can read or change this folder can log in as anyone, with every role.** `FolderLoginKeys` doesn't encrypt the
keys, so you have to protect the folder:

| What you have to do | Why |
| --- | --- |
| Keep the folder out of the repo, the image and unprotected backups | anyone with a copy of a key can get into the app |
| Run all servers under the same account | on Linux and macOS, no other account can read the files |
| On Windows, only give that account access to the folder | the files have the same permissions as the folder |

If two servers start at the same moment and there are no keys yet, each server creates its own key. They may then refuse each
other's cookies for a day. So start only one server the very first time.

If your app has a database, you can store the keys there. `IDatabase` is an interface that we wrote ourselves:

```csharp
public sealed class DatabaseLoginKeys(IDatabase database)
    : XmlRepositoryEnvelope(
        // Returns all keys as a string[], in any order.
        () => database.LoginKeys(),
        // Each key is XML with about 1,000 characters and
        // has a unique name. Don't limit the column's length.
        (name, key) => database.AddLoginKey(name, key)
    );
```

If the app can't read the keys when it starts, it logs the reason and starts anyway. Until the keys are back, `/login`
returns 500, and the routes that need this login return 401.

`FolderLoginKeys` and `XmlRepositoryEnvelope` are in `AspDeck.LoginKey`.

`OpenIdLogin` takes any `IXmlRepository` of ASP.NET, so you can also use an existing class. This one comes with the package
`Microsoft.AspNetCore.DataProtection.StackExchangeRedis`:

```csharp
new OpenIdLogin(
    settings.Section("Login"),
    new RedisXmlRepository(() => redis.GetDatabase(), "login-keys")
)
```

## The user

If you want to know who sends a request, add a `User` to the parameters of your function. This works for routes in a
`Closed`:

```csharp
new Closed(
    new BasicAuthLogin(settings.Section("Login")),
    // GET /me returns the user as JSON.
    new Get("/me", (User user) => user),
    // POST /orders saves the order for this user.
    new Post("/orders",
        (User user, NewOrder order) =>
            orders.Save(user.Id, order.Item)
    )
)
```

`orders` is an object that we wrote ourselves. A user has three values:

| Value | What it is |
| --- | --- |
| `Id` | a `Guid`, [the same at every login](adr/0006-a-route-takes-its-user-as-a-parameter.md) with one provider |
| `Name` | the name, or an empty text. With `BasicAuthLogin` it is the client id, and with `ApiKeyLogin` the name of the program |
| `Email` | the email address, or an empty text. With `BasicAuthLogin` and `ApiKeyLogin` it is always empty |

If a person logs in at two providers, the app sees two users. If two `BasicAuthLogin` have the same client id, they share one
user, and so do two `ApiKeyLogin` with the same name. If a route takes a `User` but is open to everyone, the app
[doesn't start](adr/0002-an-app-put-together-wrong-does-not-start.md).

In a route with `.Taking(…)`, you get the user with [`new LoggedInUser()`](routes.md#an-answer-for-each-outcome).

## Open routes

> **Ada:** As a user, I want to read the help before I log in.\
> **Dev:** As a developer, I want to close all routes and only open a few of them.

Put `Open` around the routes that you want to open. It takes an access, which is the rule that says who may use them.
`EveryoneAccess` lets every caller in, both people and programs:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    new Routes(
        new Closed(
            new BasicAuthLogin(settings.Section("Login")),
            new RouteGroup("/orders",
                // GET /orders needs the login.
                new Get("/", () => "Two green teas"),
                // GET /orders/help is open to everyone.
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
    // The app also calls this for callers without a login.
    // cancel stops the check when the user leaves the page.
    Task<bool> Allows(
        ClaimsPrincipal caller,
        CancellationToken cancel = default
    );

    // The app calls this when it starts.
    bool NeedsLogin();

    // If true, the caller also has the roles that
    // your app adds with Roles.
    bool NeedsRole();
}
```

For any other rule, write your own access. Its function can return a `bool` or a `Task<bool>`:

```csharp
public sealed class ClientAccess(string clientId) : AccessEnvelope(
    caller => caller.HasClaim(ClaimTypes.Name, clientId)
);
```

If your rule needs a database, add `cancel` to the function. The database call then stops when the user leaves the page.
`ITeam` is an interface that we wrote ourselves:

```csharp
public sealed class MemberAccess(ITeam team) : AccessEnvelope(
    (caller, cancel) => team.Includes(caller, cancel)
);
```

`AccessEnvelope` takes up to three functions:

| What the function says | If you leave it out |
| --- | --- |
| whether the caller is allowed | you can't leave it out |
| whether the access needs a login | it needs a login |
| whether the access checks a role | it doesn't check a role |

If your app has no login and your own access refuses a caller, the caller gets 500.

With `new Open(new ClientAccess("shop-frontend"), …)`, every other client gets 403, and a caller without a login gets 401. If
there are several `Open` around a route,
[each of them has to let the caller in](adr/0004-a-route-is-closed-until-it-is-opened.md). An `IAccess` in the metadata of
a route opens nothing, because only an `Open` asks it.

| Routes without any login around them | What happens |
| --- | --- |
| without an `Open` | they are open to everyone |
| in an `Open` whose access needs a login | the app doesn't start |

`EveryoneAccess` and `AccessEnvelope` are in `AspDeck.Access`, and `ClaimTypes` is in `System.Security.Claims`.

## Roles

> **Ada:** As an editor, I want to write articles, and the admins should take care of the settings.\
> **Dev:** As a developer, I want to see right at the route who may use it.

A role is a name for what a user may do, such as `editor`. `RoleAccess` lets a user in if they have at least one of the roles
in its list:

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

`NewArticle` and `Theme` are records that we wrote ourselves. The roles come from the `login`, for example from an
`OpenIdLogin`. A `BasicAuthLogin` and an `ApiKeyLogin` have no roles, so their clients get 403 here. A
[`NamedRole`](#a-role-for-one-client) changes that.

| Login | Caller without a login | User without the role |
| --- | --- | --- |
| `BasicAuthLogin`, `ApiKeyLogin` | 401 | 403 |
| `OpenIdLogin` | 401 | 403 |
| a cookie of ASP.NET, on a route whose function takes or returns a record | 401 | 403 |
| a cookie of ASP.NET, on any other route | a redirect to its login page | a redirect to its page for denied access |

## A role for one client

> **Ada:** As the owner of the shop, I want to change the settings with my own login.\
> **Dev:** As a developer, I want to say in one line who the admin is.

`NamedRole` gives a role to the client with this name. Put it into the list of your app, next to the `Routes`:

```csharp
new NamedRole("admin", settings.Value("Admin:ClientId"))
```

The name is the `ClientId` of a `BasicAuthLogin`, the client name of an `ApiKeyLogin` or the user of a `TestLogin`. An app
can have several `NamedRole`, also for the same role, and `Roles` next to them.

| What happens | Result |
| --- | --- |
| the name differs in upper and lower case | the client doesn't get the role |
| the setting is missing or empty | the app doesn't start, and the error names the setting |
| a person from an `OpenIdLogin` has the same name | they don't get the role, because people can choose their name at many providers |
| a `BasicAuthLogin` and an `ApiKeyLogin` have a client with this name | both clients get the role |

People from a provider get their roles from the provider, or from [`Roles`](#roles-from-your-own-app) by their `Id`.

## Roles from your own app

> **Ada:** As a user, I don't want a former admin to change my settings.\
> **Dev:** As a developer, I want my app to check its own roles at each request.

If your app stores the roles of its users itself, add them with `Roles`. A user then has these roles and the ones from the
login:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    // We wrote team ourselves. Its method returns
    // a Task<string[]> or a string[].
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

Check the `Id` of a user here, not the `Name`. Two logins can have different users with the same name, and a name doesn't say
which login it comes from.

The app calls this function [at each request](adr/0005-an-app-adds-roles-at-each-request.md) to a route that needs a role. It
doesn't call it for other routes. If `team` takes a role away from a user, the role is gone at their next click.

If you use a policy of ASP.NET that checks a role in its own function, the app can't see that. It then doesn't ask `team` for
roles.

When the user leaves the page, nobody needs the answer any more. Add `cancel` to your function and pass it on to the
database. The database call then stops together with the request:

```csharp
new Roles((user, cancel) => team.Roles(user.Id, cancel))
```

As the app grows, you can move this work into its own class. Then you pass its method to `Roles`:

```csharp
// Task<string[]> RolesOf(
//     User user, CancellationToken cancel = default)
new Roles(team.RolesOf)
```

A method without `cancel` works too. If the class has two methods with that name, one with `cancel` and one without, C# can't
choose between them. Write a lambda in that case. If it takes too long to read the roles at each request, add a cache to
`team`.

## Requests from other websites

Another website can show a form that sends a request to your app. The browser may add the user's cookie to that request, so it
looks as if the user sent it. The same happens with a password that a person typed in for a `BasicAuthLogin`. This attack is
called CSRF.

If your app has a login with a cookie or a `BasicAuthLogin`, it has a
[built-in check against this attack](adr/0021-a-rule-says-which-requests-pass.md):

| Who sends a `POST`, `PUT`, `PATCH` or `DELETE` | What happens |
| --- | --- |
| a page of your app | it passes |
| a page of another website, even if only the subdomain or the port is different | it gets 403, unless the website is in [`AllowedOrigins`](frontend.md#call-the-app-from-another-website). `WithoutCookies` has more rules |
| a program such as `curl` | it passes, because there is no browser that adds a login |

A `GET` passes from everywhere, so your `Get` routes must never change anything.

The check reads the headers `Sec-Fetch-Site` and `Origin`, which no web page can forge. If `Sec-Fetch-Site` is missing, it
compares `Origin` with `Host`. So if your app is behind a proxy, [tell the app about it](production.md#behind-a-proxy).

Maybe a partner sends you orders from their website. With `AllowedRequests`, you write a function that says which requests may
pass as well. The built-in check still protects you from everyone else:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    new AllowedRequests(request =>
        request.Request.Headers.Origin
            == "https://partner.example"
    ),
    new Routes(
        new Post("/orders", (NewOrder order) => orders.Add(order))
    )
)
```

The partner's page can then act as the user who is logged in. The function can also be async. The app only calls it for
requests that it would otherwise refuse.

`AllowedRequests` turns the check on in every app, even in one without a cookie login. It can only let more requests pass. If
you want to refuse more requests, write your own [middleware](middleware.md).
