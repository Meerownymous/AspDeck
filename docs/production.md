# Production

This page explains what you can set up when your app runs on a server. The
[tea shop guide](tea-shop.md#the-shop-moves-to-a-server) shows it all together in one app.

## HTTPS

`Https` redirects each request over HTTP to the same page over HTTPS. Files, routes, the login and unknown paths
[are all redirected](adr/0024-a-request-over-http-goes-to-https.md):

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    // HTTPS needs a certificate. On your own machine,
    // `dotnet dev-certs https --trust` creates one.
    new Url("https://localhost:5002"),
    // http://localhost:5001/orders redirects to
    // https://localhost:5002/orders.
    new Https(),
    new Routes(new Get("/orders", () => "Two green teas"))
)
```

An answer over HTTPS also tells the browser to use only HTTPS for the next 30 days. This is called HSTS.
AspDeck doesn't do this for `localhost`, `127.0.0.1` and `[::1]`, so your other projects on `http://localhost` still load.

The redirect goes to the first of these ports that exists:

| Port | When you need it |
| --- | --- |
| the port in the setting `HTTPS_PORT`, or in the environment variable `ASPNETCORE_HTTPS_PORT` | browsers use a different port than the app |
| the lowest port among the HTTPS addresses of the app | the app has its own certificate |
| 443 | a proxy has the certificate. Without an [ingredient for the proxy](#behind-a-proxy), the app logs a warning when it starts |

**If your proxy removes HTTPS, `Https` on its own redirects forever**, because each request reaches the app over HTTP. Add a
[`ReverseProxy`](#behind-a-proxy) to fix that.

If a route also has to answer over HTTP, write `.Unredirected()` behind it. You need this for
[your hoster](#let-the-hoster-in).

When everything works, you can tell browsers to use only HTTPS for a year, on the subdomains too:

```csharp
new Https()
    .For(TimeSpan.FromDays(365))
    .WithSubdomains()
```

| What to know | Why |
| --- | --- |
| **`.WithSubdomains()` is only safe if every subdomain has HTTPS** | browsers no longer open `http://old.shop.example`, even if another team runs it |
| a browser follows the rule until the time is over | if you choose a shorter time, the browser only learns about it at its next visit over HTTPS |
| `.For(TimeSpan.Zero)` takes the rule back | the browser forgets the rule at its next visit over HTTPS. With any other time below a second, the app doesn't start |

If you only want this in production, write `new Https(new HstsMaxAge(TimeSpan.FromDays(365)).InProduction())`.
`new Subdomains()` works the same way. Both classes are in `AspDeck.Feature`.

If you test an app with `Https`, use the full address, such as `https://localhost/orders`. A test that only asks for
`/orders` uses HTTP.

## Behind a proxy

A proxy is a server, such as nginx, that receives the requests of visitors and forwards them to your app. The app then
sees the address of the proxy. It may also see HTTP although the visitor uses HTTPS. With `ReverseProxy`, the app knows the
real protocol, host and IP address of the visitor:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    // nginx runs on the same machine.
    new ReverseProxy("127.0.0.1"),
    new Https(),
    new Routes(
        new Closed(
            // After the login, the user comes back
            // to https://shop.example.
            new OpenIdLogin(settings.Section("Login")),
            new Get("/orders", () => "Two green teas")
        )
    )
)
```

The proxy sends this information to the app in headers. A visitor can send the same headers, and nginx forwards them
unless it sets them itself. So nginx has to set every one of them:

```nginx
location / {
    proxy_pass http://127.0.0.1:5001;
    proxy_set_header Host $host;
    proxy_set_header X-Forwarded-Host $host;
    proxy_set_header X-Forwarded-Proto $scheme;
    proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
}
```

If there is a second nginx behind the first one, it has to forward what the first one wrote. In the second one, use
`$http_x_forwarded_proto` instead of `$scheme`. For `X-Forwarded-Host`, use `$http_x_forwarded_host` instead of `$host`.

The app only trusts these headers if they come from a proxy that you list, and
[ignores them from everyone else](adr/0025-an-app-names-its-proxy.md). What you write depends on where your proxy is:

| Where the proxy is | What you write |
| --- | --- |
| on the same machine | `new ReverseProxy("127.0.0.1")` |
| at a fixed address | `new ReverseProxy("10.0.0.4")` |
| in its own network, which is common with containers | `new ReverseProxy("10.0.1.0/24")` |
| behind another proxy | `new ReverseProxy("10.0.0.4", "10.0.1.0/24")`, with both proxies |
| at a different address on each server | `new ReverseProxy(settings.Values<string>("Proxies"))` |
| at an address you can't find out, for example on Azure App Service | `new UncheckedReverseProxy()` |
| at a Unix socket, which has no address | `new UncheckedReverseProxy()` |

**An `UncheckedReverseProxy` believes everyone who reaches the app.** Only use it if nobody can reach the app without going
through the proxy:

| What someone can forge | Who can do it |
| --- | --- |
| the IP address and the protocol | anyone who gets past the proxy. If the proxy doesn't set these headers, every visitor can do it |
| the host | anyone who gets past the proxy, with the header `Host` |

An `UncheckedReverseProxy` ignores `X-Forwarded-Host`, so your proxy has to forward the original `Host`.

The app uses the host to decide where a login and a link lead. So list your own hosts in the setting `AllowedHosts`:

```json
{ "AllowedHosts": "shop.example;localhost" }
```

The app then ignores any other host in `X-Forwarded-Host`. If a request has any other `Host`, it gets 400. If your proxy
changes the `Host`, add that name to the list too.

ASP.NET has an environment variable that makes the app trust every sender: `ASPNETCORE_FORWARDEDHEADERS_ENABLED`. Both
ingredients turn this off. If the variable was on, the app logs a warning when it starts.

## Don't start with a warning

When the app starts, it logs a warning for each thing that looks wrong, and then it runs anyway. If you add
`StopAtWarnings`, the app [doesn't start](adr/0039-a-start-tells-what-looks-wrong.md). You then notice the problem while
you deploy a new version:

```csharp
new WebApp(
    new Url("https://localhost:5002"),
    new StopAtWarnings(),
    new Https(),
    new Routes(new Get("/orders", () => "Two green teas"))
)
```

| Warning | How to fix it |
| --- | --- |
| `Https` doesn't know the port | add an HTTPS address, the setting `HTTPS_PORT`, a `ReverseProxy` or an `UncheckedReverseProxy` |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` is on, and the app has a `ReverseProxy` or an `UncheckedReverseProxy` | remove the variable. Some hosters set it for you. In that case, leave out `StopAtWarnings` |

ASP.NET only knows its addresses after the app has started to listen. So the app listens for a moment before it stops.

You can also add your own warning, with a text and a function that checks for the problem. `StopAtWarnings` stops the app
for this one too:

```csharp
new StartWarning(
    "The disk is almost full.",
    _ => new DriveInfo("/").AvailableFreeSpace < 1_000_000_000
)
```

## Health checks

A hoster is where your app runs, such as Azure or Kubernetes. It regularly asks the app if it still works. You give it a
route, and a `HealthAnswer` answers there:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    new Https(),
    new RequestLimit(100, TimeSpan.FromMinutes(1)),
    new Routes(
        // GET /health returns 200.
        new Get("/health", new HealthAnswer())
            .Unredirected()
            .Unlimited(),
        new Get("/orders", () => "Two green teas")
    )
)
```

If the app hangs, it doesn't answer, and the hoster restarts it. You can also add your own checks. If one of them fails, the
answer is 503:

```csharp
new Get("/health", new HealthAnswer()),
new Get("/health/ready",
    new HealthAnswer(
        new NamedCheck("disk", () => disk.HasSpace()),
        // cancel tells the check to stop when its time is over.
        new NamedCheck("database",
            cancel => database.Answers(cancel)
        )
    ).Within(TimeSpan.FromSeconds(5))
)
```

`.Within(…)` gives each check of this answer five seconds instead of three.

| A check can be | Example |
| --- | --- |
| an async function, with or without the parameter `cancel` | `new NamedCheck("database", database.Answers)` |
| a function that returns its result directly | `new NamedCheck("disk", () => disk.HasSpace())` |
| an `IHealthCheck` of ASP.NET, so you can use checks from NuGet | `new NamedCheck("redis", new RedisHealthCheck("localhost"))` |

If a class has two methods with the same name, one with `cancel` and one without, C# can't choose between them. Write a
lambda in that case. If your method returns a `ValueTask`, turn it into a `Task` with `.AsTask()`.

As the app grows, you can move a check into its own class. `IDatabase` is an interface that we wrote ourselves:

```csharp
public sealed class DatabaseHealthCheck(IDatabase database)
    : HealthCheckEnvelope(cancel => database.Answers(cancel));
```

```csharp
new NamedCheck("database", new DatabaseHealthCheck(database))
```

| What to know | Why |
| --- | --- |
| a check fails if it throws an exception or takes too long | the log has the name of the check and the reason |
| the answer only says `Healthy`, `Degraded` or `Unhealthy` | a stranger may read it |
| a check that you add with `AddHealthChecks` of ASP.NET counts for every `HealthAnswer` | ASP.NET has one list for the whole app. For a check at one path, write a `NamedCheck` |
| `.Within(…)` doesn't change a check of ASP.NET with its own time limit | that limit was set for this check |

`HealthAnswer`, `NamedCheck` and `HealthCheckEnvelope` are in `AspDeck.Check`. `HealthCheckTimeout`, the feature behind
`.Within(…)`, is in `AspDeck.Feature`.

In these cases, the app [doesn't start](adr/0002-an-app-put-together-wrong-does-not-start.md):

- Another route has the path of a `HealthAnswer`.
- Two checks in one `HealthAnswer` have the same name.
- The time limit is zero or above 49 days.

### Let the hoster in

The route of a `HealthAnswer` is a route like any other, so you see in the app
[who may call it](adr/0026-a-hoster-asks-at-a-route.md):

| If the app has | Write this, so that the hoster gets its answer |
| --- | --- |
| a `Closed` | put the route outside of it |
| a fallback policy of ASP.NET | `new Open(new EveryoneAccess(), new Get("/health", …))` |
| `Https`, and the hoster asks over HTTP | `.Unredirected()` behind the route. Its path can't have a parameter |
| a `RequestLimit` | `.Unlimited()` behind the route |

**If you forget `.Unredirected()`, a hoster over HTTP gets a 307.** Some hosters take that for a healthy app, even if a
check fails.

Which checks you add to a path depends on what your hoster does when it gets a 503 there:

| What the hoster does | Which checks to add |
| --- | --- |
| restarts the app, like a `livenessProbe` of Kubernetes | none, or only checks for problems that a restart fixes |
| sends visitors to another server, like a `readinessProbe` | checks for problems that only affect one server, such as a full disk |
| sends you an email | all of them, including the database |

If the database is down, a restart doesn't fix it. It only takes your app down as well.

This is what you set at the hoster:

| Setting | Value |
| --- | --- |
| address | the path of your route, over HTTP or HTTPS |
| time limit | two seconds more than your checks have. The app then answers in time, and you find the reason in the log |
| host | a host from your setting `AllowedHosts`. With any other host, the app answers 400 |

If several requests come in at the same time, the checks only run once for all of them. They keep running even if one of the
callers disconnects.

If a check ignores `cancel`, it keeps running after its time is over. Until it ends, AspDeck doesn't start it again at that
path, and every new request sees it as failed right away.

## Limit requests

With `RequestLimit`, you choose how many requests a user may send in a span of time. Each user has their own count:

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

If a user sends more requests, they get 429. The header `Retry-After` says in how many seconds they can try again.

The minute begins with the first request. A caller can send many requests just before it ends and just after, so up to
twice the number may arrive in a short time. If the number or the span isn't above zero, the app
[doesn't start](adr/0002-an-app-put-together-wrong-does-not-start.md).

| Who sends the request | Who it counts for |
| --- | --- |
| a user, on a route that asks for their login | the user, no matter which address they use. The count is shared by every `Closed` that gives them the same `Id` |
| anyone on a route without a login, or anyone with a wrong password | their IP address |
| a visitor with IPv6 | their network of 64 bits, because one visitor often has a whole network |
| a sender without an address, for example at a Unix socket | all senders without an address together |
| anyone who gets past the proxy of an `UncheckedReverseProxy` | any address they make up, so the limit doesn't stop them |

**When an address has used up its limit, it gets 429 before the app checks any login.** So nobody can keep guessing
passwords from there.

It doesn't help to send many guesses at the very same moment either. For each address, the app checks at most as many logins
at a time as the limit has requests. The others wait. A correct login makes room for the next one, and a wrong one uses up a
request.

People in one office often share an address. Requests to open routes and wrong passwords can use up its limit, and then
[everyone there has to wait](adr/0029-a-caller-has-a-limit-of-requests.md). You can [choose](#let-users-past-the-limit-of-their-address) if
you want that.

**If your app is behind a proxy, you have to tell the app about it. Otherwise all visitors share one limit**, because the app
only sees the address of the proxy. With a [`ReverseProxy`](#behind-a-proxy), the app knows the address of each visitor.

| Request | Does it count? |
| --- | --- |
| a route, an unknown path, the `FallbackPage`, `/login` and `/logout` | yes |
| a file of `StaticFiles` | no |
| a route with `.Unlimited()`, such as the one for [your hoster](#let-the-hoster-in) | no |
| the preflight request, which a browser sends before it calls the app from another website | no |
| a redirect of `Https` | no |

If a website is in [`AllowedOrigins`](frontend.md#call-the-app-from-another-website), its pages can read the 429 and
`Retry-After`. Each server counts for itself, so two servers allow twice as many requests. If a caller goes over the limit,
you find them in the log once per span.

### Let users past the limit of their address

With `.UsersBypassAddressLimit()`, users with a valid login get through even if their address has used up its limit:

```csharp
new RequestLimit(100, TimeSpan.FromMinutes(1))
    .UsersBypassAddressLimit()
```

Both ways have a risk, so you have to choose:

| | The risk |
| --- | --- |
| without it | one person or script in an office can make all colleagues wait, even those with a login |
| with it | someone at the address can try twice as many passwords in a span, and can see which one is right |

**The app still limits the login checks for such an address.** It gets as many extra checks as the limit has requests, here
100. Each of these uses up one check:

- a wrong password
- a request without a login to a closed route
- a request of a user who is over their own limit

When all checks are used up, the address gets 429 before the login again, and its users have to wait until the next span.

If you wrote a login for the whole app, it has to return `Fail` for a wrong password. If it returns `NoResult`, AspDeck treats
the request as one without a login.

The feature behind this is `new AddressLimitBypass()` in `AspDeck.Feature`.

### Limit single routes

You can give a route its own limit, for example if it is expensive or takes passwords:

```csharp
new Routes(
    new Get("/report", () => reports.Yearly())
        .Limited(10, TimeSpan.FromMinutes(1)),
    // These two share one count.
    new Limited(
        20,
        TimeSpan.FromMinutes(1),
        new Post("/login", (Password password) => …),
        new Post("/orders", (NewOrder order) => …)
    )
)
```

This works with and without a `RequestLimit`, in groups, and inside or around a `Closed`. The app counts callers as in the
first table of [Limit requests](#limit-requests).

| What to know | Why |
| --- | --- |
| a request counts for each limit around its route and for the `RequestLimit` | if one limit refuses a request, it still counts for the others |
| `Retry-After` has the longest wait of all limits | after that time, the next request passes all of them |
| when an address has used up the limit of a route, it gets 429 there before the login | nobody can keep guessing passwords there. `.UsersBypassAddressLimit()` doesn't change this |
| the paths of an `OpenIdLogin`, such as `/login`, only count for the `RequestLimit` | they are outside of [every block around a `Closed`](adr/0017-a-closed-takes-its-login.md) |
| a route with a `ShortCircuit()` has no limit | ASP.NET answers it before everything else |

## Compression

Text repeats itself a lot, so it gets much smaller when you compress it. `ResponseCompression` sends compressed text to each
browser that asks for it, and every browser does.

**On its own, it does nothing over HTTPS.** You turn that on with `.AlsoOverHttps()`. Read
[what an attacker needs](#what-an-attacker-needs) before you do:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    // The app sends pages, scripts and JSON compressed.
    new ResponseCompression()
        .AlsoOverHttps(),
    new StaticFiles(),
    new Routes(new Get("/orders", () => orders.All()))
)
```

| Answer | Uncompressed | Compressed | Time the app needs to compress it |
| --- | --- | --- | --- |
| JSON of 8 orders | 1.0 KB | 0.4 KB | ⏱️ 0.01 ms |
| JSON of 250 orders | 31 KB | 9 KB | ⏱️ 0.1 ms |
| a script of 83 KB | 83 KB | 27 KB | ⏱️ 0.4 ms |

We measured this with Brotli on an Apple laptop. We also calculated how long the script takes over 10 Mbit/s: ⏱️ 21 ms
instead of 66 ms.

| Answer | How the app sends it |
| --- | --- |
| JSON, HTML, JavaScript, CSS, SVG and other text | compressed with Brotli or gzip, depending on what the browser asks for |
| pictures, fonts, videos and archives, because most of them are already compressed | uncompressed |
| a part of a file, and server-sent events (`text/event-stream`) | uncompressed |
| any answer to a program that doesn't ask for compression | uncompressed |
| the answer to an exception | uncompressed |
| any answer over HTTPS without `.AlsoOverHttps()` | uncompressed |

What counts is whether the visitor's browser uses HTTPS. If your proxy removes HTTPS, the app needs a
[`ReverseProxy`](#behind-a-proxy). Without it, the app sees HTTP and compresses the answer.

### What an attacker needs

**A compressed answer can reveal a secret, even over HTTPS.** This attack is called BREACH. It only works if all of these
are true:

- The answer is compressed.
- It contains a secret, such as a token.
- It repeats some text from the request.
- The attacker can see how long the answer is, for example in an open Wi-Fi.
- The attacker can make the user's browser send the request again and again.

| Step | Example |
| --- | --- |
| An answer contains a secret and the word from the request | `/search?word=tea` returns `tea` and a token |
| A page of the attacker makes the user's browser search for one guess after another | `/search?word=token=a`, then `token=b` |
| The attacker looks at the length of each answer in the network | the shortest answer had the right guess |

Put such routes into `Uncompressed`. The app then never compresses them, even with `.AlsoOverHttps()`:

```csharp
new Routes(
    new Get("/orders", () => orders.All()),
    new Uncompressed(
        // The page has the word and a secret token.
        new Get("/search", (string word) => search.Page(word))
    )
)
```

If you only want compression over HTTPS in production, write
`new ResponseCompression(new HttpsCompression().InProduction())`. If your proxy already compresses, as nginx can,
[you don't need this ingredient](adr/0028-an-app-compresses-text-over-https.md).
