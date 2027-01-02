# Frontend

This page has the details for an app that shows pages in the browser. The [tea shop guide](tea-shop.md#a-page-loads-without-a-login) adds the first page.

## Serve files

A frontend is the part of the app that runs in the browser: pages, scripts and pictures. Put its files into the folder
`wwwroot` of your project. One line serves them. It says which path the files are under, and which folder they are in:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    // GET / returns wwwroot/index.html.
    new StaticFiles("/", "wwwroot"),
    new Routes(
        new Closed(
            new BasicAuthLogin(settings.Section("Login")),
            new Get("/orders", () => "Two green teas")
        )
    )
)
```

**Don't put anything secret into this folder, because everyone can read it**, even if the app has a login. That includes
`appsettings.json` and source maps such as `app.js.map`.

If a file and a route have the same path, the file wins. So
[use each path for only one of them](adr/0022-a-file-goes-ahead-of-the-login.md):

| File in `wwwroot` | Route | What happens |
| --- | --- | --- |
| `about.html` | `new Get("/about.html", …)` | the app doesn't start, and the message tells you the file and the route |
| `teas/index.html` | `new Get("/teas", …)` | the same |
| `teas/green.html` | `new Get("/teas/{name}", …)` | the app starts, and `/teas/green.html` returns the file |
| `about.html` | `new Post("/about.html", …)` | both work |

The app only checks this when it starts. If you add a file later, it wins and you get no warning.

An app can have several folders, each under its own path:

```csharp
new StaticFiles("/", "wwwroot"),
// GET /assets/app.js returns dist/app.js.
new StaticFiles("/assets", "dist")
```

If a request fits both, only the one with the longer path answers. So `/assets/tea.js` never comes from
`wwwroot/assets/tea.js`, even if `dist` has no such file. The order of the lines doesn't matter.

`StaticFiles` doesn't serve the paths below. If no route has such a path and the app has no
[`FallbackPage`](#answer-unknown-paths-with-the-page), it returns 404:

| Path | Example |
| --- | --- |
| a file or folder whose name begins with a dot, except `.well-known` | `/.env`, `/.git/config.txt` |
| a file with an extension that ASP.NET doesn't know | `/orders.db` |
| a folder without an `index.html` | `/pictures/` |
| a path with two slashes in a row, or with a backslash | `//assets/app.js` |

The app looks for the folder in three places, and uses the first one that exists:

| Place | When the folder is there |
| --- | --- |
| the folder where you start the app | on your own machine with `dotnet run` |
| next to the program | after `dotnet publish`. A project with `Sdk="Microsoft.NET.Sdk.Web"` only copies `wwwroot` |
| the project, wherever you start the app | after you build such a project, and only for `wwwroot` |

For any other folder or project, add `<None Include="dist/**" CopyToOutputDirectory="PreserveNewest" />` to the
project, with the name of your folder.

The app [doesn't start](adr/0002-an-app-put-together-wrong-does-not-start.md) in these cases, and the message names the
ingredient:

| Mistake | What to do |
| --- | --- |
| there is no such folder | If a tool such as Vite builds it, run the tool before you start the app. A file that comes into the folder later is served right away. |
| the program itself is in the folder, as in `new StaticFiles("/", ".")` | Name a folder that only has files for everyone. Otherwise everyone could read your settings. |
| the path doesn't begin with a slash | Write `/assets`, not `assets`. |
| two `StaticFiles` have the same path | Give one of them another path. |

## Show new files after a deployment

> **Ada:** As a user, I want to see the new page without clearing my browser.\
> **Dev:** As a developer, I want the browser to load a file only once if it never changes.

A browser keeps each file, but asks the app each time whether it is still the same. So your users see a new page right
after a deployment. If the file hasn't changed, the app only sends a short 304 without the file.

Tools such as Vite give a script a new name whenever it changes, such as `/assets/app.3f2a.js`. The browser can keep such
a file and never ask again:

```csharp
new StaticFiles("/", "wwwroot")
    .Cached("/assets", TimeSpan.FromDays(365))
```

You can also write it in the constructor: `new StaticFiles("/", "wwwroot", new CachedFiles("/assets", TimeSpan.FromDays(365)))`. You can add
several of these paths. If two of them match a file, the last one counts. **If a browser keeps a file for a year, it doesn't
see your changes to it.** So keep `index.html` out of such a path.

The path has to begin with a slash, or the app doesn't start. It only matches whole parts: `/assets` matches
`/assets/app.js`, but it doesn't match `/assets-old/app.js`. It is the whole path in the browser,
so for `new StaticFiles("/assets", "dist")` it begins with `/assets` too, or the app doesn't start.

## Answer unknown paths with the page

> **Ada:** As a user, I want to reload my order and send its link to a friend.\
> **Dev:** As a developer, I want the frontend to draw its own pages.

Many frontends have a single file, `index.html`, and draw a page such as `/orders/7` in the browser. The app has no route
for that path, so you get a 404 when you reload the page. A `FallbackPage` returns a file for each unknown path below the
one you name. Here it is `index.html`, and the frontend draws the page:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    new StaticFiles("/", "wwwroot"),
    // GET /orders/7 returns wwwroot/index.html.
    // Unknown paths below /api still return 404.
    new FallbackPage("/", "index.html")
        .Except("/api"),
    new Routes(
        // GET /api/orders returns the orders.
        new Get("/api/orders", () => "Two green teas")
    )
)
```

Everyone can load the page, even if the app has a login. If a file or a route matches the path, the app uses that first:

| Request | Answer |
| --- | --- |
| `GET` of a closed route | 401 or 403, the same as without the page |
| `GET` of a path that only has a `Post` | 405 |
| `POST` to an unknown path | 404 |
| `GET /app.js` or `/users/a.b` if there is no such file: the part after the last slash has a dot | 404 |
| `GET /.git/config`: a part begins with a dot | 404 |
| any method at a wrong path such as `/api/ordres` | 404, because of the `.Except("/api")` above. Without it, a `GET` returns the page |
| a change that a page of another website sends to an unknown path, if the app has a login | [403](logins.md#requests-from-other-websites) |

If the script on your page expects errors as JSON, you can choose the answer:

```csharp
new FallbackPage("/", "index.html")
    .Except(
        "/api",
        Results.Problem(
            statusCode: 404,
            title: "No such address"
        )
    )
```

The app uses this one object for every request. That works with `Results.Json`, `Results.Text` and `Results.Problem`.
**It doesn't work with a stream in `Results.Stream`, because the first request uses it up.** You can add several `Except`.
If two of them match a path, the last one counts. In the constructor you write `new FallbackPage("/", "index.html", new ExceptedPath("/api"))`.

In the page, start the path of each file with a slash: `<script src="/app.js">`. With only `app.js`, the browser would look
for `/orders/app.js` here.

An app with two frontends has a page for each one:

```csharp
new StaticFiles("/", "wwwroot"),
new StaticFiles("/admin", "admin"),
new FallbackPage("/", "index.html")
    .Except("/api"),
// GET /admin/users/7 returns admin/index.html.
new FallbackPage("/admin", "index.html")
```

Of several pages, only the one with the longest path answers. The app finds the file like this:

| `StaticFiles` of the app | Folder of the file |
| --- | --- |
| some serve the path of the page, as `/` and `/admin` do here | the one with the longest path |
| none serves it, as with `new StaticFiles("/assets", "dist")` and a page at `/` | the only one that has the file |

The app [doesn't start](adr/0002-an-app-put-together-wrong-does-not-start.md) without such a file or without
`StaticFiles`. The same goes for an `.Except(…)` that isn't below the path of its page, and for two pages with the same
path.

## Call the app from another website

When a page calls another website, the browser doesn't let the page read the answer. With `AllowedOrigins` you list the
websites whose pages may call your app. Developers know this as CORS:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    // Pages of the shop may call this app from a browser.
    new AllowedOrigins("https://www.shop.example"),
    new Routes(new Get("/orders", () => "Two green teas"))
)
```

Write each website as an origin: scheme, host and port. If you add a path or a `*`, the app
[doesn't start](adr/0002-an-app-put-together-wrong-does-not-start.md). You can also read the websites from your settings
with `new AllowedOrigins(settings.Values<string>("Websites"))`. That way you can allow `http://localhost:3000` only in
development.

| Website | What its pages can do |
| --- | --- |
| one that you list | They can call the app with every method and header. They also pass the [rule against other websites](logins.md#requests-from-other-websites). |
| any other, even on another subdomain or port | They can't read any answer. If the app has no login with a cookie or Basic Auth, a plain form or `POST` still reaches its routes. |

**A script on one of these websites can do everything that the logged-in user can do**, so only list websites that you
trust. If a website doesn't need your users, add `WithoutCookies`, and its pages call without the cookie of a login:

```csharp
new AllowedOrigins("https://www.shop.example")
    .WithoutCookies()
```

In the constructor you write `new AllowedOrigins(["https://www.shop.example"], new NoCookies())`. It applies to every
website in these `AllowedOrigins`:

| Request from such a page | What happens |
| --- | --- |
| a `fetch` with `credentials: "include"` | the page can't read the answer |
| a `POST`, `PUT`, `PATCH` or `DELETE` without a cookie | it passes the check against other websites |
| the same with a cookie, which a form on a subdomain sends | [403](adr/0035-a-named-website-may-call-without-cookies.md) |
| a form, plain text or an empty `POST` with the header `Authorization` | 403, because the browser may have added a password that the user typed |
| JSON with the header `Authorization` | it passes |

Which login works depends on the address of your frontend. In this example, the app is at `https://api.shop.example`:

| Login | Page at `https://www.shop.example` | Page on another domain |
| --- | --- | --- |
| `BasicAuthLogin` | works if the page sends the header `Authorization`. With `WithoutCookies`, a `POST` has to send JSON | the same |
| `ApiKeyLogin` | works if the page sends the header `Authorization`. With `WithoutCookies`, a `POST` only has to send JSON if the app also has a `BasicAuthLogin` or an `OpenIdLogin` | the same |
| `OpenIdLogin` | works if the page calls `fetch` with `credentials: "include"` | 401, because the browser doesn't send the cookie |

| What to watch out for | Why |
| --- | --- |
| Use the same scheme for the page and the app, such as `http://localhost:3000` and `http://localhost:5001`. | Otherwise the browser may not send the cookie. |
| Let a person type in the secret of a `BasicAuthLogin` or an `ApiKeyLogin`. | Everyone can read a script. |
| Two apps below a shared domain of a hoster, such as `azurewebsites.net`, count as different domains. | The browser doesn't send the cookie from one to the other. |
| Log out with a form that posts to `https://api.shop.example/logout`. | A `fetch` can't follow the redirect to the provider. |

After `/login` and `/logout`, users [come back](adr/0034-a-login-leads-back-to-a-named-website.md) to a page of a website
that you listed. This doesn't work with `WithoutCookies`. If a page on another domain logs the user out, nothing changes,
because the browser doesn't send the cookie:

```html
<form action="https://api.shop.example/login">
    <input type="hidden" name="returnUrl"
        value="https://www.shop.example/cart">
    <button>Log in</button>
</form>
```

A page can read the status, the body and a few headers such as `Content-Type`. If it needs more headers, write your own
[feature](errors-and-logs.md#features):

```csharp
public sealed class ReadableLocation()
    : FeatureEnvelope<CorsPolicy>((policy, _) =>
        {
            policy.ExposedHeaders.Add("Location");
            // Before a PUT or a request with JSON, the browser
            // asks the app whether it may send it. Now it
            // remembers the answer for ten minutes.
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

`CorsPolicy` comes from `Microsoft.AspNetCore.Cors.Infrastructure`. If your app has `Https`, the frontend has to call the
HTTPS address, because the browser
[blocks a call that is redirected](adr/0027-an-app-names-the-websites-that-may-call-it.md). The websites that you list
still pass if you also add an [`AllowedRequests`](logins.md#requests-from-other-websites).

## Describe the routes with OpenAPI

A description lists the routes of your app in a format that tools can read. The format is called OpenAPI, and it has its
own package:

```bash
dotnet add package AspDeck.OpenApi
```

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    // GET /openapi.json returns the description.
    // WithClosed adds the routes that need a login.
    new OpenApiDescription()
        .WithClosed(),
    new Routes(
        new RouteGroup("/orders",
            new Get("/{id}")
                .Taking(new RouteValue<Guid>("id"))
                .Responding(
                    orders.Search, new Ok200(), new NotFound404()
                ),
            new Closed(
                new BasicAuthLogin(settings.Section("Login")),
                new Post("/", (NewOrder order) => orders.Add(order))
            )
        )
    )
)
```

A generator can then write the client for you. This one is for TypeScript:

```bash
npx openapi-typescript http://localhost:5001/openapi.json -o api.ts
```

`OpenApiDescription` [only works in development](adr/0030-an-app-describes-its-routes.md), because a description shows
the inside of an app. You choose development with `ASPNETCORE_ENVIRONMENT=Development`. In any other environment, the path
returns 404.

If others need the description while your app is running in production, use an `OpenApiRoute` instead. It is a route, so
the `Closed` or `Open` around it decides who can read it:

```csharp
new Closed(
    new BasicAuthLogin(settings.Section("Partners")),
    // Partners read it at /openapi.json.
    new OpenApiRoute(),
    new Get("/orders", () => orders.All())
)
```

If a route needs more than the description itself, some readers may not be allowed to call it. The description leaves out
such a route until you add `.Described()`:

| Route | Is it in the description? |
| --- | --- |
| open to everyone | yes |
| in the same `Closed` or `Open` as the `OpenApiRoute` | yes |
| in another `Closed`, or in another `Open` with a role | only with `.Described()` |
| with an `[Authorize]` or a policy of ASP.NET | only with `.Described()` |

You can add `.Described()` to every route, and to a group too. Every reader then sees the route in the description, but it
doesn't let anybody call it:

```csharp
new Closed(
    new BasicAuthLogin(settings.Section("Login")),
    new Get("/prices", () => prices.All())
        .Described(),
    // Partners don't see this one.
    new Get("/wages", () => wages.All())
)
```

Inside a `RouteGroup`, a description only has the routes of that group. An app can have several descriptions:

```csharp
new RouteGroup("/partners",
    // GET /partners/openapi.json
    new OpenApiRoute(),
    new Get("/orders", () => orders.All())
)
```

If you write your own access and it needs no login, AspDeck asks it two questions. Does it let in the reader, and does it
let in a caller without claims? If one answer is no, the description leaves out its routes too.

| What the description says | Example |
| --- | --- |
| each route with its values and its answer | `id` in the path, `NewOrder` as the body, `Order` as the answer |
| which values a request [must have](routes.md#missing-and-wrong-values) | `item` and `count` are required, and `note` can be missing |
| a name for each route, made from its method and path | `getOrdersById` for `GET /orders/{id}`. A second route with this name becomes `getOrdersById2` |
| the [other statuses of a route](routes.md#an-answer-for-each-outcome) | 200 and 404 for `new Ok200(), new NotFound404()`, 201 for `Created201` |
| the login that a route needs, with 401 and 403 as possible answers | `BasicAuthLogin`, `ApiKeyLogin`, or the cookie of an `OpenIdLogin` |

The description leaves out a `User`, because no caller sends one. It also leaves out the routes of an `OpenIdLogin` and
files, because a browser asks for them. If a function returns a plain `IResult`, for example from
`Results.NotFound()`, the description says 200, whatever the function really returns.

With an attribute you can give a route another name, or keep it out of the description:

```csharp
new Get("/orders", [EndpointName("allOrders")] () => orders.All()),
new Get("/internal", [ExcludeFromDescription] () => "Green tea")
```

For everything else, write a [feature](errors-and-logs.md#features). This one sets the version, for a tool that can only
read OpenAPI 3.0:

```csharp
public sealed class OpenApi30()
    : FeatureEnvelope<OpenApiOptions>((options, _) =>
        options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_0
    );
```

You pass it in with `new OpenApiDescription(new OpenApi30())`, and an `OpenApiRoute` takes it too. The attributes come from
`Microsoft.AspNetCore.Routing`, `OpenApiOptions` from `Microsoft.AspNetCore.OpenApi` and `OpenApiSpecVersion` from
`Microsoft.OpenApi`.

If you write your own login and it reads a token, tell the description about it. Use the name that the login has in
ASP.NET, here `Token`. Without this line, the description says that the login needs a value in the header `Authorization`:

```csharp
builder.Services.AddSingleton(
    new HttpAuthenticationScheme("Token", "bearer")
);
```
