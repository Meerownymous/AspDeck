# Frontend

This page has the details of an app with pages in the browser. The [tea shop guide](tea-shop.md#a-page-loads-without-a-login) adds the first page.

## Serve files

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
source maps such as `app.js.map` are no exception.

A file [goes ahead of a route](adr/0022-a-file-goes-ahead-of-the-login.md), so we
[give each path to one of them](adr/0038-a-file-leaves-a-fixed-path-to-its-route.md):

| In `wwwroot` | Beside it | What happens |
| --- | --- | --- |
| `about.html` | `new Get("/about.html", …)` | the app does not start, and the message names both |
| `teas/index.html` | `new Get("/teas", …)` | the same |
| `teas/green.html` | `new Get("/teas/{name}", …)` | the app starts, and the file answers `/teas/green.html` |
| `about.html` | `new Post("/about.html", …)` | both work |

The app looks once as it starts, so a file we add later wins without a word.

`StaticFiles` leaves a few paths to the routes. Without a route and a [`FallbackPage`](#answer-unknown-paths-with-the-page)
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
[does not start](adr/0002-an-app-put-together-wrong-does-not-start.md).

## Show new files after a deployment

> **Ada:** As a user, I want to see the new page without clearing my browser.\
> **Dev:** As a developer, I want files that never change to load once.

A browser keeps each file, and [asks at each use](adr/0037-a-browser-asks-for-each-file.md) whether it is still the same. So a
new page shows right after a deployment. The answer for an unchanged file is short: 304, without the file.

Tools such as Vite give a script a new name whenever it changes, such as `/assets/app.3f2a.js`. The browser may keep such
a file and never ask:

```csharp
new StaticFiles()
    .Cached("/assets", TimeSpan.FromDays(365))
```

As an argument it is `new StaticFiles(new CachedFiles("/assets", TimeSpan.FromDays(365)))`. Several add up, and if two fit a
file, the last one counts. **A browser that keeps a file for a year does not see a change of it**, so `index.html` stays
outside such a path.

A path begins with a slash, or the app does not start. It counts whole parts: `/assets` fits `/assets/app.js`, and leaves `/assets-old/app.js` out.

## Answer unknown paths with the page

> **Ada:** As a user, I want to reload my order and send its link to a friend.\
> **Dev:** As a developer, I want the frontend to draw its own pages.

Many frontends have one file, `index.html`, and draw a page such as `/orders/7` in the browser. The app has no route for
it, so a reload gets 404. `FallbackPage` answers with `index.html`, and the frontend draws the page:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    new StaticFiles(),
    // GET /orders/7 answers with wwwroot/index.html.
    // Any other request below /api gets 404.
    new FallbackPage()
        .Except("/api"),
    new Routes(
        // GET /api/orders answers with the orders.
        new Get("/api/orders", () => "Two green teas")
    )
)
```

Everyone can load the page, whatever login the app has. Files and routes
[go ahead of it](adr/0023-an-unknown-path-gets-the-page.md):

| Request | Answer |
| --- | --- |
| `GET` of a closed route | 401 or 403, as without the page |
| `GET` of a path that has only a `Post` | 405 |
| `POST` to an unknown path | 404 |
| `GET /app.js` or `/users/a.b` without such a file: a dot follows the last slash | 404 |
| `GET /.git/config`: a part begins with a dot | 404 |
| any method at a wrong path such as `/api/ordres` | 404 by the `.Except("/api")` above, and for a `GET` the page without it |
| a change that a page of another website sends there, in an app with a login | [403](logins.md#requests-from-other-websites) |

If the script on the page reads errors as JSON, we name the answer:

```csharp
new FallbackPage()
    .Except(
        "/api",
        Results.Problem(
            statusCode: 404,
            title: "No such address"
        )
    )
```

This one object answers every request. `Results.Json`, `Results.Text` and `Results.Problem` can do that. **A stream
handed to `Results.Stream` cannot, for the first request uses it up.** Several `Except` add up, and if two fit a path, the last one
counts. As an argument it is `new FallbackPage(new ExceptedPath("/api"))`.

The page names its files from the root, `<script src="/app.js">`, for `app.js` alone would mean `/orders/app.js` here. An
app without `StaticFiles` or `index.html` [does not start](adr/0002-an-app-put-together-wrong-does-not-start.md).

## Call the app from another website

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
[does not start](adr/0002-an-app-put-together-wrong-does-not-start.md). With
`new AllowedOrigins(settings.Values<string>("Websites"))` they come from our settings, so `http://localhost:3000` counts in
development alone.

| Website | What its pages may do |
| --- | --- |
| a named one | call with every method and header, and pass the [rule against other websites](logins.md#requests-from-other-websites) |
| any other, also on another subdomain or port | read no answer. A plain form or `POST` still reaches a route of an app without a login by cookie or Basic Auth |

**A script on a named website can do all that the logged-in user may**, so we name only websites we trust.
If a website needs no user of ours, its pages can call `WithoutCookies`:

```csharp
new AllowedOrigins("https://www.shop.example")
    .WithoutCookies()
```

As an argument it is `new AllowedOrigins(["https://www.shop.example"], new NoCookies())`. It holds for each website the
`AllowedOrigins` name:

| Request of such a page | What happens |
| --- | --- |
| a `fetch` with `credentials: "include"` | the page reads no answer |
| a `POST`, `PUT`, `PATCH` or `DELETE` without a cookie | it passes the check against other websites |
| the same with a cookie, as a form on a subdomain sends it | [403](adr/0035-a-named-website-may-call-without-cookies.md) |
| a form, plain text or an empty `POST` with the header `Authorization` | 403, for a browser may have added a typed password |
| JSON with the header `Authorization` | it passes |

Which login works depends on where the frontend is. Here the app is at `https://api.shop.example`:

| Login | Page at `https://www.shop.example` | Page on another domain |
| --- | --- | --- |
| `BasicAuthLogin` | works, if the page sends the header `Authorization`. `WithoutCookies` it changes data by JSON alone | the same |
| `OpenIdLogin` | works, if the page calls `fetch` with `credentials: "include"` | 401, for the browser keeps the cookie back |

| What we take care of | Why |
| --- | --- |
| Page and app use the same scheme, such as `http://localhost:3000` and `http://localhost:5001` | the browser may keep the cookie back otherwise |
| A person types the secret of a `BasicAuthLogin` in | everyone can read a script |
| Two apps below a shared domain of a hoster, such as `azurewebsites.net`, count as different domains | the cookie stays back between them |
| A form posts to `https://api.shop.example/logout` | a `fetch` cannot follow the way to the provider |

After `/login` and `/logout` the user [comes back](adr/0034-a-login-leads-back-to-a-named-website.md) to a page of a named
website, unless it is `WithoutCookies`. A logout from a page on another domain changes nothing, for the browser keeps the cookie
back:

```html
<form action="https://api.shop.example/login">
    <input type="hidden" name="returnUrl"
        value="https://www.shop.example/cart">
    <button>Log in</button>
</form>
```

A page can read the status, the body and a few headers such as `Content-Type`. More of them are a
[feature](errors-and-logs.md#features) of our own:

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
browser [blocks a call that is redirected](adr/0027-an-app-names-the-websites-that-may-call-it.md). The named
websites pass beside an [`AllowedRequests`](logins.md#requests-from-other-websites) too.

## Describe the routes with OpenAPI

A description lists the routes of an app in a form that tools can read. Its format is OpenAPI, and it lives in a package of
its own:

```bash
dotnet add package AspDeck.OpenApi
```

The package comes with version 0.7.0. Until then we [take the code from GitHub](../README.md#starting-from-scratch).

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    // GET /openapi.json answers with the description.
    // WithClosed adds the routes that need a login.
    new OpenApiDescription()
        .WithClosed(),
    new Routes(
        new Get("/orders/{id}",
            Results<Ok<Order>, NotFound> (Guid id) =>
                orders.WithId(id) is [var order]
                    ? TypedResults.Ok(order)
                    : TypedResults.NotFound()
        ),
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

`OpenApiDescription` is [there in development alone](adr/0030-an-app-describes-its-routes.md), for a description shows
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

A route that some reader may not call is missing until we name it:

| Route | In the description |
| --- | --- |
| open to everyone | yes |
| in the same `Closed` or `Open` as the `OpenApiRoute` | yes |
| in another `Closed`, or in another `Open` with a role | after `.Described()` |
| with an `[Authorize]` or a policy of ASP.NET | after `.Described()` |

`.Described()` fits every route, a group too. It shows the route to each reader and opens it to nobody:

```csharp
new Closed(
    new OpenIdLogin(settings.Section("Login")),
    new Get("/prices", () => prices.All())
        .Described(),
    // Partners do not learn of this one.
    new Get("/wages", () => wages.All())
)
```

Inside a `RouteGroup` a description has the routes of that group alone. An app may have several:

```csharp
new RouteGroup("/partners",
    // GET /partners/openapi.json
    new OpenApiRoute(),
    new Get("/orders", () => orders.All())
)
```

An access of our own that needs no login is asked whether it lets in the reader, and a caller without claims. If not,
its routes are missing too.

| What the description says | Example |
| --- | --- |
| each route with its values and its answer | `id` in the path, `NewOrder` as the body, `Order` as the answer |
| which values a request [must have](routes.md#missing-and-wrong-values) | `item` and `count`, and `note` may be missing |
| a name for each route, made of method and path | `getOrdersById` for `GET /orders/{id}` |
| the [other statuses of a route](routes.md#another-status-than-200) | 200 and 404 for `Results<Ok<Order>, NotFound>`, 201 for `Created<Order>` |
| the login a route needs, and 401 and 403 among its answers | `BasicAuthLogin`, or the cookie of an `OpenIdLogin` |

It leaves out a `User`, for no caller sends one. `/login`, `/logout`, `/health` and files are left out too, for a browser or a
hoster asks for them. A function that returns a plain `IResult`, as `Results.NotFound()` does, has a 200 there,
whatever it answers.

An attribute gives a route another name, or keeps it out:

```csharp
new Get("/orders", [EndpointName("allOrders")] () => orders.All()),
new Get("/internal", [ExcludeFromDescription] () => "Green tea")
```

A [feature](errors-and-logs.md#features) changes the rest, such as the version for a tool that reads OpenAPI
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
