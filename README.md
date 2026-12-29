# AspDeck

A web app for ASP.NET, composed of objects.

We list what an app has, and the list is the app. A setup file that grows with every feature becomes a few objects we
can read, name and use again.

AspDeck joins the strengths of minimal and complex approaches: an app starts with one route and
[grows into named parts without a rewrite](docs/adr/0018-an-app-grows-without-a-rewrite.md).

```bash
dotnet add package AspDeck
```

This page describes the code of `main`, on its way to version 0.7.0. Version 0.6.0 on NuGet has a different API.

## An app is the list of what it has

> **Ada:** As a user, I want to open an address and get an answer.\
> **Dev:** As a developer, I want to see at one glance what the app has.

```csharp
using AspDeck;
using AspDeck.Ingredient;
using AspDeck.Route;
using Microsoft.Extensions.Hosting;

await
    new WebApp(
        // The app listens on this address.
        new Url("http://localhost:5001"),
        new Routes(
            // GET /hello answers with a text.
            new Get("/hello", () => "Hello!")
        )
    ).RunAsync();
```

`Url` and `Routes` are ingredients: pieces an app is put together from. They work in any order, for each one
[names the place where it acts](docs/adr/0001-an-ingredient-names-its-place.md).

`RunAsync()` runs the app until we stop it. `StartAsync()` starts it and goes on, as a test needs it.

## A route turns values into a result

> **Ada:** As a user, I want to see one of my orders.\
> **Dev:** As a developer, I want a route to say what it answers and nothing about HTTP.

```csharp
public sealed record Order(Guid Id, string Item);
```

```csharp
new Routes(
    // GET /orders/{id} answers with the order as JSON.
    new Get(
        "/orders/{id}",
        (Guid id) => new Order(id, "Green tea")
    )
)
```

The parameter `id` takes the value of `{id}` in the path. The function may answer at once or with a `Task`.

## A route takes what a request sends as a record

> **Ada:** As a user, I want to order something, change it and cancel it.\
> **Dev:** As a developer, I want what the user sends as a value of my own.

The body of a request is the JSON it brings along. A record of our own names its values:

```csharp
public sealed record NewOrder(string Item);
```

```csharp
new Routes(
    // POST /orders reads {"item": "Green tea"} as a NewOrder.
    new Post(
        "/orders",
        (NewOrder order) => new Order(Guid.NewGuid(), order.Item)
    ),
    // PUT /orders/{id} takes the id from the path
    // and the order from the body.
    new Put(
        "/orders/{id}",
        (Guid id, NewOrder order) => new Order(id, order.Item)
    ),
    // DELETE /orders/{id} takes the id alone.
    new Delete("/orders/{id}", (Guid id) => $"Cancelled {id}")
)
```

`Patch` has the form of `Put`, for a change to a part of an order. A record among the parameters of `Post`, `Put` and
`Patch` takes the body.

`Get` and `Delete` take values of the path. The compiler
[warns](docs/adr/0011-an-app-brings-its-analyzer.md) of a record only a body could fill, and the app
[does not start](docs/adr/0002-an-app-put-together-wrong-does-not-start.md) with one.

## A missing value never reaches a route

> **Ada:** As a user, I want to know what I forgot to fill in.\
> **Dev:** As a developer, I want each value of my record filled.

An app has this [built in](docs/adr/0009-an-app-has-protection-built-in.md). An enum joins our order:

```csharp
public enum Size { Small, Large }

public sealed record NewOrder(
    string Item,
    int Count,
    Size Size,
    // An order without a note is fine.
    string? Note = null
);
```

`{"item": null, "size": "Huge"}` gets 400, and the answer names each value at fault:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "item": ["The value is missing."],
    "count": ["The value is missing."],
    "size": ["The value cannot be read."]
  }
}
```

A value with a default, such as `Note`, may be missing. An enum is read and written by its name. The answer names a
hundred values at most.

If we want other rules, we add a `Json`. It starts from the strict ones and changes what we name:

```csharp
// We let null stand in for a text.
new Json(options => options.RespectNullableAnnotations = false)
```

.NET does not check what a list holds, so `["Green tea", null]` still reaches a route as a `string[]`. A result follows
the same rules: null in its `string` gets 500. JSON code made by the
compiler, a `JsonSerializerContext`, leaves out the check of a `struct`.

## A group puts routes under one path

> **Ada:** As a user, I want all my settings in one place.\
> **Dev:** As a developer, I want to write a shared path once.

```csharp
new Routes(
    new RouteGroup("/settings",
        // GET /settings/theme answers with a text.
        new Get("/theme", () => "dark"),
        // A group may hold further groups.
        new RouteGroup("/mail",
            // GET /settings/mail/sender answers with a text.
            new Get("/sender", () => "Ada")
        )
    ),
    new Get("/hello", () => "Hello!")
)
```

A `RouteGroup` is a route itself, so it works wherever a single route does. A value in its path, such as
`/orders/{id}`, reaches each route inside.

## Middleware names the place where it runs

> **Ada:** As a user, I do not want another website to show my orders in a frame.\
> **Dev:** As a developer, I want one piece of code to act on many requests.

Middleware is such a piece: a step on the way of a request to its route.

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    new Routes(new Get("/orders", () => "Green tea")),
    new AsIngredient(
        // It runs ahead of the routes, wherever it stands in the list.
        Place.BeforeFiles,
        app => app.Use((context, next) =>
        {
            // The browser keeps this answer out of every frame.
            context.Response.Headers.XFrameOptions = "DENY";
            return next(context);
        })
    )
)
```

Middleware picks one of three places, and a request passes them in this order:

| Place | What the middleware sees |
| --- | --- |
| `BeforeFiles` | every request that no earlier ingredient answers, before the app chooses its route |
| `BeforeLogin` | each request no file answers |
| `BeforeRoute` | each request that the [limit](#one-caller-cannot-slow-the-app-down) and the login let through |

The ingredients that answer earlier are `Health`, [`Https`](#a-request-over-http-goes-to-https) and
[`AllowedOrigins`](#a-frontend-on-another-website-calls-the-app). `app.Use` comes from `Microsoft.AspNetCore.Builder`.

Two ingredients at one place run in
[no promised order](docs/adr/0001-an-ingredient-names-its-place.md). `JoinedIngredient` keeps the order of those it is
given.

## A login closes routes

> **Ada:** As a user, I want my orders closed to strangers.\
> **Dev:** As a developer, I want a route locked if I forget a line.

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
| around all routes | a route we forget to open [stays locked](docs/adr/0004-a-route-is-closed-until-it-is-opened.md) |
| beside another `Closed` | each lets in [callers of its own login alone](docs/adr/0017-a-closed-takes-its-login.md) |
| inside another `Closed` | the app [does not start](docs/adr/0002-an-app-put-together-wrong-does-not-start.md) |
| around a route with an `[AllowAnonymous]` | the app does not start |

Basic authentication sends the secret along with each request, so an app in production needs HTTPS. Without its two
settings the app does not start.

## People log in at a provider

> **Ada:** As a user, I want to log in with the account I have.\
> **Dev:** As a developer, I want users without storing a password.

A provider is a service that knows people, such as Microsoft or Keycloak. OpenID Connect is the way to ask it. The
login lives in a package of its own:

```bash
dotnet add package AspDeck.OpenId
```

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

Ada logs in at the provider and comes back to `/orders`. A cookie keeps her logged in until she closes the browser, or stays
away for 14 days. Every other route in the `Closed` answers 401 without that cookie. A `returnUrl` outside the app leads to `/`.

| Setting | What it holds |
| --- | --- |
| `Authority` | the address of the provider, such as `https://login.microsoftonline.com/{tenant}/v2.0`. It needs HTTPS, except on our own machine |
| `ClientId` | the name the provider gave our app |
| `Secret` | the secret the provider gave our app |

At the provider we enter the address of our app with `/login/callback` as the one to come back to. The provider sends
roles as the claim `roles`. Microsoft names it so, and in Keycloak we add a mapper with that name to the ID token.

A form logs her out, here and at the provider:

```html
<form method="post" action="/logout">
    <button>Log out</button>
</form>
```

She comes back to `/`, or to the page in `returnUrl`. A link does nothing, for
[another website could set one too](docs/adr/0020-a-logout-is-a-post.md). At the provider we enter the address of our app
with `/logout/callback` as the one to come back to after a logout.

An app with customers and staff has two logins, each with [a path and a cookie of its
own](docs/adr/0019-a-login-at-a-provider-has-its-own-path.md):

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
[names it](#an-app-behind-a-proxy-knows-its-visitor), or the way back leads to HTTP.

## A frontend loads without a login

> **Ada:** As a user, I want to see the page with the login button before I am logged in.\
> **Dev:** As a developer, I want my frontend and my routes in one app.

A frontend is what runs in the browser: pages, scripts and pictures. We put its files into the folder `wwwroot` of our
project, and one line serves them:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    // GET / answers with wwwroot/index.html.
    new StaticFiles(),
    new Routes(
        new Closed(
            new OpenIdLogin(settings.Section("Login")),
            new Get("/orders", () => "Two green teas")
        )
    )
)
```

**We put nothing secret into this folder, for everyone can read it**, whatever login the app has. `appsettings.json` and
source maps such as `app.js.map` are no exception. A file also
[goes ahead of a route](docs/adr/0022-a-file-goes-ahead-of-the-login.md) with the same path.

`StaticFiles` leaves a few paths to the routes. Without a route and a [`FallbackPage`](#a-link-opens-a-page-of-the-frontend)
they get 404:

| Path | Example |
| --- | --- |
| a file or folder whose name begins with a dot, except `.well-known` | `/.env`, `/.git/config.txt` |
| a file whose ending ASP.NET does not know | `/orders.db` |
| a folder without an `index.html` | `/pictures/` |

The first of these folders that exists counts:

| Folder | When it is there |
| --- | --- |
| `wwwroot` where we start the app | at our own desk with `dotnet run` |
| `wwwroot` beside the program | after `dotnet publish` of a project with `Sdk="Microsoft.NET.Sdk.Web"` |
| `wwwroot` of the project, wherever we start the app | after a build of such a project |

A project with `Sdk="Microsoft.NET.Sdk"` copies the folder itself, by
`<Content Include="wwwroot/**" CopyToOutputDirectory="PreserveNewest" />`. Without a folder the app
[does not start](docs/adr/0002-an-app-put-together-wrong-does-not-start.md).

## A link opens a page of the frontend

> **Ada:** As a user, I want to reload my order and send its link to a friend.\
> **Dev:** As a developer, I want the frontend to draw its own pages.

Many frontends have one file, `index.html`, and draw a page such as `/orders/7` in the browser. The app has no route for
it, so a reload gets 404. `FallbackPage` answers with `index.html`, and the frontend draws the page:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    new StaticFiles(),
    // GET /orders/7 answers with wwwroot/index.html.
    new FallbackPage(),
    new Routes(
        // GET /api/orders answers with the orders.
        new Get("/api/orders", () => "Two green teas"),
        // Any other GET below /api gets 404.
        new Get("/api/{*path}", () => Results.NotFound())
    )
)
```

Everyone can load the page, whatever login the app has. Files and routes
[go ahead of it](docs/adr/0023-an-unknown-path-gets-the-page.md):

| Request | Answer |
| --- | --- |
| `GET` of a closed route | 401 or 403, as without the page |
| `GET` of a path that has only a `Post` | 405 |
| `POST` to an unknown path | 404 |
| `GET /app.js` or `/users/a.b` without such a file: a dot follows the last slash | 404 |
| `GET /.git/config`: a part begins with a dot | 404 |
| `GET` of a wrong path such as `/api/ordres`, without the last route above | the page, with 200 |

The page names its files from the root, `<script src="/app.js">`, for `app.js` alone would mean `/orders/app.js` here. An
app without `StaticFiles` or `index.html` [does not start](docs/adr/0002-an-app-put-together-wrong-does-not-start.md).

## A page loads faster over a slow connection

> **Ada:** As a user, I want the shop to open quickly on my phone, also on a train.\
> **Dev:** As a developer, I want small answers without a change to my routes.

Text repeats itself, so it shrinks well. `ResponseCompression` sends it compressed to each browser that asks for it, and
every browser does:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    // Pages, scripts and JSON travel compressed.
    new ResponseCompression(),
    new StaticFiles(),
    new Routes(
        new Get("/orders", () => orders.All())
    )
)
```

| Answer | Plain | Compressed | Time the app needs for it |
| --- | --- | --- | --- |
| JSON of 8 orders | 1.0 KB | 0.4 KB | ⏱️ 0.01 ms |
| JSON of 250 orders | 31 KB | 9 KB | ⏱️ 0.1 ms |
| a script of 83 KB | 83 KB | 27 KB | ⏱️ 0.4 ms |

We measured this with Brotli on an Apple laptop. Over 10 Mbit/s the script then takes ⏱️ 21 ms in place of 66 ms, by
calculation.

| Answer | How it travels |
| --- | --- |
| JSON, HTML, JavaScript, CSS, SVG and other text, also the answer to an exception | compressed with Brotli or gzip, as the browser wishes |
| pictures, fonts, videos and archives, most of which are compressed already | plain |
| a part of a file, and events of the server (`text/event-stream`) | plain |
| any answer to a program that asks for no compression | plain |

**A compressed answer can give a secret away, also over HTTPS**, if it repeats a text of the request beside the secret.
Developers know this attack as BREACH:

| Step | Example |
| --- | --- |
| An answer holds a secret and the word of the request | `/search?word=tea` answers with `tea` and a token |
| A page of the attacker lets Ada's browser search for one guess after another | `/search?word=token=a`, then `token=b` |
| The attacker reads the length of each answer on the line | the shortest one had the right guess |

`Uncompressed` leaves such routes plain, also if they fail:

```csharp
new Routes(
    new Get("/orders", () => orders.All()),
    new Uncompressed(
        // Answers with the word and a secret token.
        new Get("/search", (string word) => search.Page(word))
    )
)
```

If we want no compression over HTTPS at all, we write a [feature](#a-feature-changes-how-an-ingredient-works) of our own.
Most apps then send everything plain:

```csharp
public sealed class PlainOverHttps()
    : FeatureEnvelope<ResponseCompressionOptions>((options, _) =>
        options.EnableForHttps = false
    );
```

`new ResponseCompression(new PlainOverHttps())` takes it, and `ResponseCompressionOptions` comes from
`Microsoft.AspNetCore.ResponseCompression`. Behind a proxy it needs a
[`ReverseProxy`](#an-app-behind-a-proxy-knows-its-visitor), for the app sees HTTP otherwise. If our proxy compresses
already, as nginx can, this ingredient is
[needless](docs/adr/0028-an-app-compresses-text-over-https.md).

## A request over HTTP goes to HTTPS

> **Ada:** As a user, I do not want anyone in my network to read my orders.\
> **Dev:** As a developer, I want every page to load over HTTPS, whatever link led there.

`Https` redirects each request over HTTP to the same page over HTTPS, except for
[`/health`](#a-hoster-learns-whether-an-app-works). Files, routes, the login and unknown paths are all
[behind it](docs/adr/0024-a-request-over-http-goes-to-https.md):

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    // It needs a certificate. At our own desk
    // `dotnet dev-certs https --trust` makes one.
    new Url("https://localhost:5002"),
    // http://localhost:5001/orders leads to
    // https://localhost:5002/orders.
    new Https(),
    new Routes(new Get("/orders", () => "Two green teas"))
)
```

An answer over HTTPS also tells the browser to use HTTPS alone for the next 30 days. Developers know this as HSTS.
The hosts `localhost`, `127.0.0.1` and `[::1]` are left out, so another project on `http://localhost` still loads.

The redirect goes to the first of these ports that exists:

| Port | When we need it |
| --- | --- |
| the one in the setting `HTTPS_PORT`, or the environment variable `ASPNETCORE_HTTPS_PORT` | browsers use another port than the app |
| the lowest one among the HTTPS addresses of the app | the app has its own certificate |
| 443 | a proxy has the certificate. The app logs one warning after each start, unless we set the port |

**Behind a proxy that takes HTTPS off, `Https` alone redirects forever**, for each request reaches the app over HTTP. A
[`ReverseProxy`](#an-app-behind-a-proxy-knows-its-visitor) beside it ends that.

A longer time or the subdomains are a feature of our own. **A browser keeps to it until the time is over**, so each
subdomain needs HTTPS first:

```csharp
public sealed class YearWithSubDomains()
    : FeatureEnvelope<HstsOptions>((options, _) =>
        {
            options.MaxAge = TimeSpan.FromDays(365);
            options.IncludeSubDomains = true;
        }
    );
```

```csharp
new Https(new YearWithSubDomains().InProduction())
```

`HstsOptions` comes from `Microsoft.AspNetCore.HttpsPolicy`. A test of such an app asks for a whole address, such as
`https://localhost/orders`, for `/orders` alone goes over HTTP.

## An app behind a proxy knows its visitor

> **Ada:** As a user, I want to come back to the shop after I log in.\
> **Dev:** As a developer, I want my app to work behind nginx as it does at my desk.

A proxy is a server that takes the requests of visitors and hands them on to our app, such as nginx. The app then sees
the address of the proxy, and HTTP where Ada uses HTTPS. `ReverseProxy` gives it the real protocol, host and IP address:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    // nginx runs on the same machine.
    new ReverseProxy("127.0.0.1"),
    new Https(),
    new Routes(
        new Closed(
            // Ada comes back to https://shop.example.
            new OpenIdLogin(settings.Section("Login")),
            new Get("/orders", () => "Two green teas")
        )
    )
)
```

The proxy writes what it knows into headers. It passes on what a visitor writes there, so nginx has to set each one:

```nginx
location / {
    proxy_pass http://127.0.0.1:5001;
    proxy_set_header Host $host;
    proxy_set_header X-Forwarded-Host $host;
    proxy_set_header X-Forwarded-Proto $scheme;
    proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
}
```

A second nginx behind the first one passes on what the first one wrote: `$http_x_forwarded_proto` in place of `$scheme`, and
`$http_x_forwarded_host` in place of `$host` for `X-Forwarded-Host`.

The app ignores these headers from [every sender it does not name](docs/adr/0025-an-app-names-its-proxy.md). We name what
fits our proxy:

| Where the proxy is | What we write |
| --- | --- |
| on the same machine | `new ReverseProxy("127.0.0.1")` |
| at a fixed address | `new ReverseProxy("10.0.0.4")` |
| in a network of its own, as with containers | `new ReverseProxy("10.0.1.0/24")` |
| behind another proxy | `new ReverseProxy("10.0.0.4", "10.0.1.0/24")`, with both |
| at another address on each server | `new ReverseProxy(settings.Values<string>("Proxies"))` |
| at an address nobody tells us, as on Azure App Service | `new UncheckedReverseProxy()` |
| at a Unix socket, which has no address | `new UncheckedReverseProxy()` |

**An `UncheckedReverseProxy` believes whoever reaches the app**, so we use it only if nobody gets past the proxy:

| What someone can forge | Who can do it |
| --- | --- |
| the IP address and the protocol | whoever gets past the proxy, and every visitor if the proxy does not set these headers |
| the host | whoever gets past the proxy, by the header `Host` |

It ignores `X-Forwarded-Host`, so such a proxy has to keep the `Host`.

The host decides where a login and a link lead, so we name ours in the setting `AllowedHosts`:

```json
{ "AllowedHosts": "shop.example;localhost" }
```

The app then ignores any other host in `X-Forwarded-Host`, and answers 400 to any other `Host`. A proxy that changes `Host`
needs that name in the list too. `ASPNETCORE_FORWARDEDHEADERS_ENABLED` of ASP.NET has no effect beside these ingredients.

## A hoster learns whether an app works

> **Ada:** As a user, I want the shop back soon after it hangs.\
> **Dev:** As a developer, I want the hoster to notice and restart it.

A hoster is where our app runs, such as Azure or Kubernetes. It asks an app now and then, and `Health` answers:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    // GET /health answers 200, with or without a login.
    new Health(),
    new Https(),
    new Routes(new Get("/orders", () => "Two green teas"))
)
```

An app that hangs gives no answer, so the hoster restarts it. A check of our own answers 503 once something fails:

```csharp
new Health(
    "disk",
    () => new DriveInfo("/").AvailableFreeSpace > 1_000_000_000
)
```

A check that waits, such as for a database, takes a signal that stops it. We give it a name of its own as the app
grows. `IDatabase` is an interface of our own:

```csharp
public sealed class DatabaseHealthCheck(IDatabase database)
    : HealthCheckEnvelope(
        () => "database",
        // The check stops as soon as nobody waits for it.
        stop => database.Answers(stop)
    );
```

```csharp
new Health(
    new DatabaseHealthCheck(database),
    new AsHealthCheck(
        "disk",
        () => new DriveInfo("/").AvailableFreeSpace > 1_000_000_000
    )
)
```

A check that throws or takes longer than three seconds counts as failed. The answer is `Healthy` or `Unhealthy` alone,
and the log has the name of the check and the reason. `HealthCheckEnvelope` and
`AsHealthCheck` live in `AspDeck.Check`.

Which checks belong there depends on what our hoster does with a 503:

| What the hoster does | Which checks we name |
| --- | --- |
| restarts the app, as a `livenessProbe` of Kubernetes | none, or those a restart mends |
| sends visitors to another server, as a `readinessProbe` | those that fail on one server alone, such as its disk |
| tells us by mail | all, the database too |

A restart mends no database that is down, and [takes the app away as well](docs/adr/0026-a-hoster-asks-at-health.md). A
hoster that wants two answers asks a route of our own for the second one, such as `/ready`. Beside `Https` it has
to ask that route over HTTPS.

What to set at the hoster:

| Setting | Value |
| --- | --- |
| address | `/health` over HTTP or HTTPS, and `Https` does not redirect it |
| time limit | five seconds, so the app answers first and the log has the reason |
| host | one from our setting `AllowedHosts`, or the app answers 400 |

Everyone can ask `/health`, and each request runs each check. A check is therefore quick and cheap. One that ignores
its signal goes on after the three seconds, and the next request starts another run.

## Another website changes nothing in our app

> **Ada:** As a user, I do not want another website to order in my name.\
> **Dev:** As a developer, I want my app safe before I think of it.

A browser may send Ada's cookie along with a form of another website. Developers know this attack as CSRF. An app with a
login by cookie has a [rule against it built in](docs/adr/0021-a-rule-says-which-requests-pass.md):

| Who sends a `POST`, `PUT`, `PATCH` or `DELETE` | What happens |
| --- | --- |
| a page of our app | it passes |
| a page of another website, also on another subdomain or port | 403, unless [`AllowedOrigins`](#a-frontend-on-another-website-calls-the-app) names it |
| a program such as `curl` | it passes, for no browser adds a cookie to it |

A `GET` passes from everywhere, so a `Get` of ours must change nothing. The rule asks the headers `Sec-Fetch-Site` and
`Origin`, which no page can forge. Without the first one it compares `Origin` with `Host`, so an app behind a proxy
[names it](#an-app-behind-a-proxy-knows-its-visitor).

If a partner sends us orders from their website, we bring a rule of our own. It takes the place of the built-in one:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    new AllowedRequests(
        // The built-in rule holds for everyone else.
        new PartnerAllowingRule(new SameOriginRule())
    ),
    new Routes(new OrderRoutes(orders))
)
```

```csharp
public sealed class PartnerAllowingRule(IRequestRule inner)
    : RequestRuleEnvelope(async request =>
        request.Request.Headers.Origin == "https://partner.example"
        || await inner.Allows(request)
    );
```

`AllowedRequests` takes a function too. It holds with any login, so an app whose people type a secret into the browser for a
`BasicAuthLogin` adds `new AllowedRequests(new SameOriginRule())`. The rules live in `AspDeck.Request`.

## A frontend on another website calls the app

> **Ada:** As a user, I want the shop to work, wherever its pages come from.\
> **Dev:** As a developer, I want to host my frontend apart from my API.

A browser hides the answer from a page that calls another website. `AllowedOrigins` names the websites whose pages may call
our app. Developers know this as CORS:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    // Pages of the shop may call this app from a browser.
    new AllowedOrigins("https://www.shop.example"),
    new Routes(new Get("/orders", () => "Two green teas"))
)
```

A name is an origin: scheme, host and port. With a path or a `*` the app
[does not start](docs/adr/0002-an-app-put-together-wrong-does-not-start.md). With
`new AllowedOrigins(settings.Values<string>("Websites"))` they come from our settings, so `http://localhost:3000` counts in
development alone.

| Website | What its pages may do |
| --- | --- |
| a named one | call with every method and header, and pass the [rule against other websites](#another-website-changes-nothing-in-our-app) |
| any other, also on another subdomain or port | read no answer. A plain form or `POST` still reaches a route of an app without a login by cookie |

**A script on a named website can do all that the logged-in user may**, so we name only websites we trust.

Which login works depends on where the frontend is. Here the app is at `https://api.shop.example`:

| Login | Page at `https://www.shop.example` | Page on another domain |
| --- | --- | --- |
| `BasicAuthLogin` | works, if the page sends the header `Authorization` | the same |
| `OpenIdLogin` | works, if the page calls `fetch` with `credentials: "include"` | 401, for the browser keeps the cookie back |

| What we take care of | Why |
| --- | --- |
| Page and app use the same scheme, such as `http://localhost:3000` and `http://localhost:5001` | the browser may keep the cookie back otherwise |
| A person types the secret of a `BasicAuthLogin` in | everyone can read a script |
| Two apps below a shared domain of a hoster, such as `azurewebsites.net`, count as different domains | the cookie stays back between them |
| A form posts to `https://api.shop.example/logout` | a `fetch` cannot follow the way to the provider |

`/login` leads back to a page of the app alone. A route of ours takes Ada on to the frontend, by a link to
`https://api.shop.example/login?returnUrl=/shop`:

```csharp
new Get(
    "/shop",
    () => Results.Redirect("https://www.shop.example")
)
```

A page can read the status, the body and a few headers such as `Content-Type`. More of them are a
[feature](#a-feature-changes-how-an-ingredient-works) of our own:

```csharp
public sealed class ReadableLocation()
    : FeatureEnvelope<CorsPolicy>((policy, _) =>
        {
            policy.ExposedHeaders.Add("Location");
            // The browser asks ahead of a PUT or a JSON, and
            // now remembers the answer for ten minutes.
            policy.PreflightMaxAge = TimeSpan.FromMinutes(10);
        }
    );
```

```csharp
new AllowedOrigins(
    ["https://www.shop.example"],
    new ReadableLocation()
)
```

`CorsPolicy` comes from `Microsoft.AspNetCore.Cors.Infrastructure`. Beside `Https` the frontend calls the HTTPS address, for the
browser [blocks a call that is redirected](docs/adr/0027-an-app-names-the-websites-that-may-call-it.md). An app with an
`AllowedRequests` of its own puts an `OriginAllowingRule` into it:

```csharp
new AllowedRequests(
    new OriginAllowingRule(
        new SameOriginRule(),
        "https://www.shop.example"
    )
)
```

## One caller cannot slow the app down

> **Ada:** As a user, I want the shop to be quick, whatever a script of someone else does.\
> **Dev:** As a developer, I want to say how many requests are enough.

`RequestLimit` names a number of requests and a span of time. Each user has this limit of their own:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    // Each user may send 100 requests in a minute.
    new RequestLimit(100, TimeSpan.FromMinutes(1)),
    new Routes(
        new Get("/products", () => "Green tea"),
        new Closed(
            new BasicAuthLogin(settings.Section("Login")),
            new Get("/orders", () => "Two green teas")
        )
    )
)
```

The next request gets 429, and its header `Retry-After` says in how many seconds to try again. The minute begins with the
first request, so a caller may send twice the number around its end. Without a number and a span above zero the app
[does not start](docs/adr/0002-an-app-put-together-wrong-does-not-start.md).

| Who sends the request | What it counts for |
| --- | --- |
| a user, on a route that asks for their login | the user, at every address and in each `Closed` that knows them by the same `Id` |
| anyone on a route without a login, or with a wrong password | the IP address |
| a visitor with IPv6 | the network of 64 bits, for one visitor often has a whole one |
| a sender without an address, as at a Unix socket | one limit for all such senders |
| whoever gets past the proxy of an `UncheckedReverseProxy` | any address they write, so the limit does not hold them |

**An address that has used up its limit gets 429 ahead of the login**, so nobody guesses passwords there without end.
People in one office often share an address: [they wait too](docs/adr/0029-a-caller-has-a-limit-of-requests.md)
once requests to open routes or with a wrong password have used it up.

**Behind a proxy we name it, or all visitors share one limit**, for the app then sees the address of the proxy alone. A
[`ReverseProxy`](#an-app-behind-a-proxy-knows-its-visitor) gives each visitor their own address.

| Request | Does it count? |
| --- | --- |
| a route, an unknown path, the `FallbackPage`, `/login` and `/logout` | yes |
| a file of `StaticFiles` | no |
| `/health` | no, so a hoster never gets 429 |
| the question a browser asks ahead of a call from another website | no |
| a redirect of `Https` | no |

A page of a website in [`AllowedOrigins`](#a-frontend-on-another-website-calls-the-app) can read the 429 and its
`Retry-After`. Each server counts by itself, so two servers allow twice the number. The log names a caller once in each
span.

## A deployment leaves people logged in

> **Ada:** As a user, I want to stay logged in while the app gets a new version.\
> **Dev:** As a developer, I want each server of my app to know who is logged in.

ASP.NET locks the cookie of a login with keys, and keeps them on the machine. A new container starts without them, and
everyone is logged out. An `OpenIdLogin` takes an object that keeps the keys where we say:

```csharp
new OpenIdLogin(
    settings.Section("Login"),
    // The folder outlives the container.
    new FolderKeys("/data/login-keys")
)
```

Several servers with the same keys, login path and settings know each other's logins. One may finish a login that another one
began. Two logins of an app [may share the keys](docs/adr/0008-an-app-brings-what-its-servers-share.md) or have their own.

**Whoever reads or changes this folder can log in as anyone, with every role.** `FolderKeys` does not encrypt the keys:

| What we take care of | Why |
| --- | --- |
| The folder stays out of the repo, the image and open backups | each copy of a key opens the app |
| All servers run under one account | on Linux and macOS no other account can read the files |
| On Windows we limit the folder to that account | the files take the rights of the folder |

If two servers start at the same moment with no keys yet, each makes one of its own. They may refuse each other's cookies
for a day, so the very first start is one server alone.

An app with a database keeps the keys there. `IDatabase` is an interface of our own:

```csharp
public sealed class DatabaseKeys(IDatabase database) : KeysEnvelope(
    // All keys as a Task<string[]>, in any order.
    () => database.LoginKeys(),
    // Each key is XML of about 1,000 characters, and its
    // name is its own. The column has no limit.
    (name, key) => database.AddLoginKey(name, key)
);
```

An app that cannot read the keys at its start logs the reason and starts. `/login` then answers 500, and the routes behind it
answer 401 until the keys are back. `FolderKeys` and `KeysEnvelope` live in `AspDeck.Key`.

## A route knows who is logged in

> **Ada:** As a user, I want to see my own orders.\
> **Dev:** As a developer, I want to save an order under its owner.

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
| `Id` | a `Guid`, [the same at every login](docs/adr/0006-a-route-takes-its-user-as-a-parameter.md) with one provider |
| `Name` | the name, or an empty text. With `BasicAuthLogin` it is the client id |
| `Email` | the email, or an empty text. `BasicAuthLogin` knows none |

A person who logs in at two providers is two users. Two `BasicAuthLogin` with the same client id share one user.
An app [does not start](docs/adr/0002-an-app-put-together-wrong-does-not-start.md) if a route takes a `User` and is
open for everyone.

## An open route lets callers in without a login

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
                    new Get("/help", () => "Ask Ada")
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
    Task<bool> Allows(ClaimsPrincipal caller);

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

`AccessEnvelope` takes up to three functions:

| Function | Without it |
| --- | --- |
| whether the caller is allowed | |
| whether the access needs a login | it needs one |
| whether it asks for a role | it asks for none |

In an app without a login, an access of our own answers 500 to a caller it refuses.

`new Open(new ClientAccess("shop-frontend"), …)` answers 403 to every other client, and 401 without a login. Where
several `Open` stand around a route, [each has to let the caller in](docs/adr/0004-a-route-is-closed-until-it-is-opened.md).

| Routes that no login covers | What happens |
| --- | --- |
| without an `Open` | they are open |
| in an `Open` whose access needs a login | the app does not start |

`EveryoneAccess` and `AccessEnvelope` live in `AspDeck.Access`, and `ClaimTypes` in `System.Security.Claims`.

## A role opens routes to some users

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

## An app takes a role away at once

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

The app asks [at each request](docs/adr/0005-an-app-adds-roles-at-each-request.md) to a route that needs a role, and at
no other. A role that `team` takes away is gone at the next click. If a policy of ASP.NET checks a role in a function of
its own, the app cannot see that and asks for none.

As the app grows, the roles become an object of their own. `Roles` takes it as an `IRoleSource`:

```csharp
public sealed class TeamRoleSource(ITeam team) : RoleSourceEnvelope(
    user => team.Roles(user.Id)
);
```

If the read is too dear, we put a cache of our own around it. `RoleSourceEnvelope` lives in `AspDeck.Role`.

## An app repeats work by itself

> **Ada:** As a user, I want an old invitation to be gone, so nobody uses it by mistake.\
> **Dev:** As a developer, I want to clean up every ten minutes without a second program.

A `Cycle` has a name, a pause and the work it repeats:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    new Routes(new Get("/hello", () => "Hello!")),
    // invitations is an object of our own.
    new Cycle(
        "old invitations",
        TimeSpan.FromMinutes(10),
        () => invitations.RemoveOld()
    )
)
```

The work runs as soon as the app has started, and again ten minutes after it ended. Two runs never overlap. An app may have
several cycles, and each runs by itself.

| What happens | What the cycle does |
| --- | --- |
| the work throws | the log has an error with the name, and the next run comes after the pause |
| the app stops during a pause | the pause ends at once |
| the app stops during the work | the app waits for it, as long as the `ShutdownTimeout` of ASP.NET says: 30 seconds for the whole app |
| the app runs on two servers | each of them does the work |
| the pause is below a millisecond or above 49 days | the app [does not start](docs/adr/0002-an-app-put-together-wrong-does-not-start.md) |

Work that takes long asks for the signal of a stop. It hands the signal on and ends early:

```csharp
new Cycle(
    "old invitations",
    TimeSpan.FromMinutes(10),
    stop => invitations.RemoveOld(stop)
)
```

The function gives a `Task`, or does its work before it returns. A `ValueTask` becomes one by `.AsTask()`, or the
cycle does not wait for it.

**Each start of the app runs the work**, [whatever the pause](docs/adr/0031-a-cycle-runs-as-the-app-starts.md). A daily
reminder notes that it was sent, or a new version of the app sends it again.

As the app grows, the cycle gets a name and what it needs:

```csharp
public sealed class InvitationCleanup(
    IInvitations invitations
) : IngredientEnvelope(
    new Cycle(
        "old invitations",
        TimeSpan.FromMinutes(10),
        stop => invitations.RemoveOld(stop)
    )
);
```

An app then lists `new InvitationCleanup(invitations)`. A `Cycle` whose work takes the signal
also takes a `TimeProvider`, so a test waits for no pause.

## A tool writes the client of a frontend

> **Ada:** As a user, I want a page that never asks for something the app no longer has.\
> **Dev:** As a developer, I want the client of my frontend made from my routes.

A description lists the routes of an app in a form that tools can read. Its format is OpenAPI, and it lives in a package of
its own:

```bash
dotnet add package AspDeck.OpenApi
```

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    // GET /openapi.json answers with the description.
    new OpenApiDescription(),
    new Routes(
        new Get("/orders/{id}", (Guid id) => orders.Order(id)),
        new Closed(
            new BasicAuthLogin(settings.Section("Login")),
            new Post("/orders", (NewOrder order) => orders.Add(order))
        )
    )
)
```

A generator then writes the client, such as this one for TypeScript:

```bash
npx openapi-typescript http://localhost:5001/openapi.json -o api.ts
```

`OpenApiDescription` is [there in development alone](docs/adr/0030-an-app-describes-its-routes.md), for a description shows
the inside of an app. Development is set by `ASPNETCORE_ENVIRONMENT=Development`. Elsewhere the path gets 404.

If others need the description of the running app, we put an `OpenApiRoute` in its place. It is a route, and what stands
around it says who may read it:

```csharp
new Closed(
    new BasicAuthLogin(settings.Section("Partners")),
    // Partners read it at /openapi.json.
    new OpenApiRoute(),
    new OrderRoutes(orders)
)
```

| What the description says | Example |
| --- | --- |
| each route with its values and its answer | `id` in the path, `NewOrder` as the body, `Order` as the answer |
| which values a request [must have](#a-missing-value-never-reaches-a-route) | `item` and `count`, and `note` may be missing |
| a name for each route, made of method and path | `getOrdersById` for `GET /orders/{id}` |
| the login a route needs, and 401 and 403 among its answers | `BasicAuthLogin`, or the cookie of an `OpenIdLogin` |

It leaves out a `User`, for no caller sends one. `/login`, `/logout`, `/health` and files are left out too, for a browser or a
hoster asks for them. A function that gives `Results` tells nothing of its answer.

An attribute gives a route another name, or keeps it out:

```csharp
new Get("/orders", [EndpointName("allOrders")] () => orders.All()),
new Get("/internal", [ExcludeFromDescription] () => "Green tea")
```

A [feature](#a-feature-changes-how-an-ingredient-works) changes the rest, such as the version for a tool that reads OpenAPI
3.0 alone:

```csharp
public sealed class OpenApi30()
    : FeatureEnvelope<OpenApiOptions>((options, _) =>
        options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_0
    );
```

`new OpenApiDescription(new OpenApi30())` takes it, and so does an `OpenApiRoute`. The attributes come from
`Microsoft.AspNetCore.Routing`, `OpenApiOptions` from `Microsoft.AspNetCore.OpenApi` and `OpenApiSpecVersion` from
`Microsoft.OpenApi`.

A login of our own that reads a token says so, by its name in ASP.NET. Without this line the description names the header
`Authorization`:

```csharp
builder.Services.AddSingleton(
    new HttpAuthenticationScheme("Token", "bearer")
);
```

## An error shows nothing of the inside

> **Ada:** As a user, I want a clear answer if something fails.\
> **Dev:** As a developer, I want the error in the log and none of it in the answer.

An app has this [built in](docs/adr/0009-an-app-has-protection-built-in.md). If a route or middleware throws, the app
logs the exception and answers 500:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.6.1",
  "title": "An error occurred while processing your request.",
  "status": 500
}
```

If we want another answer, we add an `OnError`. It makes an answer of the exception, and the log stays:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    new Routes(
        new Get(
            "/orders",
            string () => throw new TimeoutException()
        )
    ),
    // The user reads this text, with status 503.
    new OnError(exception =>
        Results.Text("Please try again.", statusCode: 503)
    )
)
```

`Results` comes from `Microsoft.AspNetCore.Http`. If our own answer throws too, the built-in one steps in.
An app with two `OnError` [does not start](docs/adr/0002-an-app-put-together-wrong-does-not-start.md).

## A feature changes how an ingredient works

> **Ada:** As a user, I want an app that people keep an eye on.\
> **Dev:** As a developer, I want a quiet log at my desk and a loud one in production.

A feature is a small change to an ingredient. `OnError` takes features behind its answer, or alone if the built-in
answer is fine:

```csharp
new OnError(
    // At our own desk the log stays quiet.
    new NoLogging()
        .InDevelopment(),
    // In production each exception is critical.
    new Logging(LogLevel.Critical)
        .InProduction()
)
```

`InDevelopment()` and `InProduction()` keep a feature to one environment, and `In("Staging")` names any other. Without a
feature `OnError` logs as an error. If two such features hold in one environment, the app
[does not start](docs/adr/0012-a-feature-changes-an-ingredient.md).

Features live in `AspDeck.Feature`, and `LogLevel` comes from `Microsoft.Extensions.Logging`.

## A log goes to the targets we name

> **Ada:** As a user, I want an app back soon after it failed.\
> **Dev:** As a developer, I want to read why it failed, where I look for it.

A target is where the lines of a log go. `Log` takes each one as a feature, so an environment may have its own:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    new Routes(new Get("/hello", () => "Hello!")),
    new Log(
        // The console has the log everywhere.
        new ConsoleTarget(),
        // At our own desk an attached debugger has it too.
        new ProviderTarget(() => new DebugLoggerProvider())
            .InDevelopment()
    )
)
```

The targets we name [replace those of ASP.NET](docs/adr/0014-a-log-goes-to-named-targets.md), and an app without a
`Log` keeps them. A log never falls silent unnoticed, with or without a `Log`:

| What goes wrong | What we see |
| --- | --- |
| no target writes in the environment | the app does not start, and the exception names the environment |
| a `LogLevel` of `None` turns the log off | the app starts, with a warning on the error output |
| the app does not start | each working target has the reason |
| the log fails too | the error output has both reasons |

A setting we read ahead of the app reaches no log. A function reads it inside the app:

```csharp
new Url(() => settings.Value("Shop:Url"))
```

An app on Azure App Service adds the `AzureTarget` of the package `AspDeck.Azure`:

```csharp
new Log(
    // The console has the log at our own desk too.
    new ConsoleTarget(),
    // The files behind the log stream of Azure have it as well.
    new AzureTarget()
)
```

`AzureTarget` writes on Azure alone, once we turn on "Application logging" there. Without the console beside it the app
[does not start](docs/adr/0015-a-log-for-azure-names-the-console-beside-it.md) elsewhere. An app on Azure takes two
seconds longer to stop, so its last lines arrive.

| Target | Where it writes |
| --- | --- |
| `ConsoleTarget` | the console |
| `AzureTarget` | the files and blobs of Azure App Service |
| `ProviderTarget` | any `ILoggerProvider` of .NET, such as `DebugLoggerProvider` of `Microsoft.Extensions.Logging.Debug` |

## Settings stay outside the code

> **Ada:** As a user, I want my data behind a secret nobody finds in the code.\
> **Dev:** As a developer, I want to change a value without a new build.

`appsettings.json` holds the values of an app:

```json
{
  "Shop": { "Url": "http://localhost:5001" },
  "Orders": { "Limit": 10 }
}
```

`AppSettings` reads each by its name. A colon leads into a nested object:

```csharp
var settings = new AppSettings();
// Without this setting the limit is 5.
var limit = settings.Value("Orders:Limit", 5);

new WebApp(
    new Url(settings.Value("Shop:Url")),
    new Routes(
        new Get("/orders/limit", () => limit)
    )
)
```

`settings.Value<int>("Orders:Limit")` reads a number without a fallback. An exception names a missing value.

A name may hold several values:

| In the file | How we read it |
| --- | --- |
| `"Countries": ["DE", "AT"]` | `settings.Values<string>("Orders:Countries")` |
| `"Limits": { "Ada": 3, "Bob": 10 }` | `settings.ValueMap<int>("Orders:Limits")["Bob"]` |

Several places can hold a setting:

| What holds, the first one that has the value | How it spells `Orders:Limit` |
| --- | --- |
| an environment variable | `Orders__Limit` |
| a user secret, in development alone | `Orders:Limit` |
| `appsettings.Production.json`, for the environment the app runs in | a nested object |
| `appsettings.json` | a nested object |

Lists and maps of several places join entry by entry.

An app on a builder of its own hands it over: `new AppSettings(builder)`.

An ingredient of our own [takes an `ISettings`](docs/adr/0013-an-ingredient-reads-its-settings-by-name.md).
`settings.Section("Orders")` hands it the values below one name, and a test hands it a `GivenSettings`:

```csharp
new GivenSettings(("Orders:Limit", "3"))
```

A use case takes the value itself, such as `limit` above. Its constructor then shows what it needs.

`AppSettings`, `GivenSettings` and `Section` live in `AspDeck.Setting`.

## A part of an app becomes an object

> **Ada:** As a user, I want orders to work alike in every app.\
> **Dev:** As a developer, I want to use a part of one app in the next one.

We give the part a name. `IOrders` is an interface of our own that finds the orders:

```csharp
public interface IOrders
{
    Task<Order[]> All();
    Task<Order> Order(Guid id);
}

public sealed class OrderRoutes(IOrders orders) : RouteEnvelope(
    new RouteGroup("/orders",
        new Get("/", () => orders.All()),
        new Get("/{id}", (Guid id) => orders.Order(id))
    )
);
```

An app then lists `new OrderRoutes(orders)` in its `Routes`, beside other routes or in a `Closed`. A part that is more
than routes wears an `IngredientEnvelope`.

## A test runs an app in memory

> **Ada:** As a user, I want an app that still works after each change.\
> **Dev:** As a developer, I want many tests at once, and none to wait for a port.

A test project adds the package `AspDeck.Testing`. Its `TestedApp` takes the same ingredients as a `WebApp`:

```csharp
// The app starts, answers GET /orders and is gone again.
Assert.Equal(
    new Answer(HttpStatusCode.OK, "[]"),
    await new HostAnswers(
        new TestedApp(new Routes(new OrderRoutes(orders)))
    ).Answer("/orders")
);
```

An `Answer` is a record of status and body, so any test framework compares it. `HostAnswers` takes every
host with the test server of ASP.NET, with or without AspDeck. Its `Answer` takes an `HttpRequestMessage` too:

```csharp
new HttpRequestMessage(HttpMethod.Delete, "/orders/7")
```

A `TestedApp` opens no port. It may keep the `Url` of the app, and several with the same one run side by side.

A test runs in the folder of the test project, which has no `wwwroot`. An app with `StaticFiles` finds the one of its own
project if we name that project, `Shop` say:

```csharp
new TestedApp(
    () => WebApplication.CreateBuilder(
        new WebApplicationOptions { ApplicationName = "Shop" }
    ),
    new StaticFiles()
)
```

If a test asks an app several times or looks at a header, it takes an `HttpClient`:

```csharp
using var app =
    new TestedApp(new Routes(new OrderRoutes(orders)));
await app.StartAsync();
using var client = app.GetTestClient();
using var response = await client.GetAsync("/orders");
var contentType = response.Content.Headers.ContentType;
```

`GetTestClient()` comes from `Microsoft.AspNetCore.TestHost`. Its client follows no redirect and keeps no cookie.

## A test logs in the user it names

> **Ada:** As a user, I want my drafts closed to everyone but editors.\
> **Dev:** As a developer, I want a test to show who may use which route.

`TestLogin` runs every request as one user with the roles we give it:

```csharp
var drafts =
    new Routes(
        new Open(
            new RoleAccess("editor"),
            new Get("/drafts", () => "Green tea")
        )
    );

// Ada is an editor and reads the drafts.
Assert.Equal(
    new Answer(HttpStatusCode.OK, "Green tea"),
    await new HostAnswers(
        new TestedApp(new TestLogin("ada", "editor"), drafts)
    ).Answer("/drafts")
);

// Bob has no role and gets 403.
Assert.Equal(
    new Answer(HttpStatusCode.Forbidden, ""),
    await new HostAnswers(
        new TestedApp(new TestLogin("bob"), drafts)
    ).Answer("/drafts")
);
```

The user also gets into each `Closed`, whatever login it takes, so a test needs no secret. To test a request without a user, we leave `TestLogin` out and keep the login of the app.

---

## Ingredients

| Ingredient | What it gives an app |
| --- | --- |
| `Url` | an address to listen on, and an app may have several |
| `Routes` | routes, each a `Get`, `Post`, `Put`, `Patch`, `Delete`, an `OpenApiRoute`, or a `RouteGroup`, an `Open`, a `Closed` or an `Uncompressed` of them |
| `OpenApiDescription` | a description of the routes at `/openapi.json` in development, in `AspDeck.OpenApi` |
| `StaticFiles` | the files of `wwwroot`, open to everyone |
| `FallbackPage` | `index.html` for each path without a route, beside `StaticFiles` |
| `ResponseCompression` | compressed text and JSON for browsers that ask for it |
| `Https` | a redirect from HTTP to HTTPS, and browsers that stay there |
| `ReverseProxy` | protocol, host and IP address of the visitor, from the proxies it names |
| `UncheckedReverseProxy` | protocol and IP address of the visitor, from any sender |
| `ForwardedAddress` | protocol, host and IP address of the visitor, by options of ASP.NET, part of the two above |
| `Health` | 200 or 503 at `/health`, open to everyone |
| `Cycle` | work that repeats after a fixed pause, and an app may have several |
| `Roles` | roles of our own beside those of the login, asked at each request |
| `TestLogin` | one user with roles behind every request of a test, in `AspDeck.Testing` |
| `AllowedOrigins` | the websites whose pages may call the app |
| `RequestLimit` | 429 to a caller who sends more requests than the app allows |
| `AllowedRequests` | a rule of our own for the requests the app answers, in place of the built-in one |
| `OnError` | an answer to an exception, in place of the built-in 500 |
| `Log` | a log at the named targets, in place of those of ASP.NET |
| `FallbackOnError` | the built-in 500, also if an `OnError` fails |
| `RouteChoice` | an answer by `OnError` if the choice of a route fails, built in |
| `AccessCheck` | 401 without a login and 403 without access, inside the error handling, built in |
| `RequestCheck` | 403 to a change another website sends, with a login by cookie, built in |
| `RequiredLog` | no start without a target that writes, built in |
| `Json` | other rules for JSON, on top of the built-in strict ones |
| `StrictJson` | 400 to JSON with a missing or unreadable value, built in |
| `RefusedValuesReport` | the names of those values in that 400, part of `StrictJson` |
| `OnePerPurposeIngredient` | an ingredient for a purpose only one can serve, such as the error handling |
| `JoinedIngredient` | several ingredients as one |
| `AsIngredient` | an ingredient made of functions |

## Features

| Feature | Goes with | What it changes |
| --- | --- | --- |
| `Logging` | `OnError` | the level an exception is logged at |
| `NoLogging` | `OnError` | an answered exception stays out of the log |
| `GivenLogging` | `OnError` | a function of our own logs the exception |
| `ConsoleTarget` | `Log` | the console has the log |
| `AzureTarget` | `Log` | Azure App Service has the log |
| `ProviderTarget` | `Log` | an `ILoggerProvider` of .NET has the log |
| `JoinedFeature` | every ingredient with features | several features as one |

## Logins

| Login | How a caller gets in |
| --- | --- |
| `BasicAuthLogin` | with a client id and a secret |
| `OpenIdLogin` | at a provider with OpenID Connect, in `AspDeck.OpenId` |
| `MarkReadingLogin` | with an identity that has a `LoginMark`, for a login of our own |

A login of our own is an `ILogin`. `BasicAuthLogin` lives in `AspDeck.Login`, beside a `LoginEnvelope` that makes a login of
functions.

## Keys

| Keys | Where they are |
| --- | --- |
| `FolderKeys` | in the files of a folder, without encryption |

Keys of our own are an `IKeys`. A `KeysDataProtectionProvider` locks the cookies of a login of our own with them.

## Accesses

| Access | Whom it lets in |
| --- | --- |
| `EveryoneAccess` | everyone, with or without a login |
| `RoleAccess` | each user with at least one of the roles it names |

## Health checks

| Health check | What it tells |
| --- | --- |
| `AsHealthCheck` | what a function tells |

A check of our own is an `IHealthCheck` of `AspDeck`. The checks that an app adds by `AddHealthChecks` of ASP.NET count too, and
`Degraded` of ASP.NET gets 200.

## Request rules

| Request rule | Which requests it allows |
| --- | --- |
| `SameOriginRule` | all but a change that a browser sends for another website |
| `OriginAllowingRule` | those of the websites it names, and those another rule allows |
| `AsRequestRule` | those a function allows |

## Settings

| Settings | Where the values come from |
| --- | --- |
| `AppSettings` | environment variables, user secrets and the `appsettings` files |
| `ConfigurationSettings` | an `IConfiguration` of .NET |
| `GivenSettings` | names and values in the code |
| `SectionSettings` | other settings, below one name |
| `NonEmptySettings` | other settings, without an empty text |

[GLOSSARY.md](GLOSSARY.md) explains the words, and [docs/adr](docs/adr) holds the decisions. Both describe the next
version, 0.7.0.
