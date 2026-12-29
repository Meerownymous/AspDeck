# Production

This page has the details of an app on a server. The [tea shop guide](tea-shop.md#the-shop-moves-to-a-server) shows them together.

## HTTPS

`Https` redirects each request over HTTP to the same page over HTTPS, except for
[`/health`](#health-checks). Files, routes, the login and unknown paths are all
[behind it](adr/0024-a-request-over-http-goes-to-https.md):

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
| 443 | a proxy has the certificate. Without an [ingredient for the proxy](#behind-a-proxy) the app logs a warning at the start |

**Behind a proxy that takes HTTPS off, `Https` alone redirects forever**, for each request reaches the app over HTTP. A
[`ReverseProxy`](#behind-a-proxy) beside it ends that.

Once all works, we let the browser stay for a year, on the subdomains too:

```csharp
new Https()
    .For(TimeSpan.FromDays(365))
    .WithSubdomains()
```

| What to know | Why |
| --- | --- |
| **`.WithSubdomains()` is safe only if every subdomain has HTTPS** | a browser no longer opens `http://old.shop.example`, also if another team runs it |
| a browser keeps to it until the time is over | a shorter span reaches it only at its next visit over HTTPS |
| `.For(TimeSpan.Zero)` is the way back | the browser forgets the rule at its next visit over HTTPS. Any other span below a second keeps the app from starting |

`new Https(new HstsMaxAge(TimeSpan.FromDays(365)).InProduction())` does so in one environment alone, and `new Subdomains()`
goes the same way. Both live in `AspDeck.Feature`. A test of such an app asks for a whole address, such as
`https://localhost/orders`, for `/orders` alone goes over HTTP.

## Behind a proxy

A proxy is a server that takes the requests of visitors and hands them on to our app, such as nginx. The app then sees
the address of the proxy, and HTTP where the visitor uses HTTPS. `ReverseProxy` gives it the real protocol, host and IP address:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    // nginx runs on the same machine.
    new ReverseProxy("127.0.0.1"),
    new Https(),
    new Routes(
        new Closed(
            // The user comes back to https://shop.example.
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

The app ignores these headers from [every sender it does not name](adr/0025-an-app-names-its-proxy.md). We name what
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
needs that name in the list too.

ASP.NET has a variable that believes every sender, `ASPNETCORE_FORWARDEDHEADERS_ENABLED`. Both ingredients switch it off,
and the app logs a warning at the start if it was on.

## No start with a warning

Some things look wrong at the start, and the app still runs. It logs a warning for each. With a `StopAtWarnings` it
[does not start](adr/0039-a-start-tells-what-looks-wrong.md), so we notice while we put a new version on the server:

```csharp
new WebApp(
    new Url("https://localhost:5002"),
    new StopAtWarnings(),
    new Https(),
    new Routes(new Get("/orders", () => "Two green teas"))
)
```

| Warning | What ends it |
| --- | --- |
| `Https` knows no port | an HTTPS address, the setting `HTTPS_PORT`, a `ReverseProxy` or an `UncheckedReverseProxy` |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` is on beside one of these two | we remove the variable. Some hosters set it for us, and there we leave `StopAtWarnings` out |

ASP.NET knows the addresses only once the app listens, so the app stops a moment after that.

A warning of our own takes a text and a function, and `StopAtWarnings` reads it too:

```csharp
new StartWarning(
    "The disk is almost full.",
    _ => new DriveInfo("/").AvailableFreeSpace < 1_000_000_000
)
```

## Health checks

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

An app that hangs gives no answer, so the hoster restarts it. A check of our own answers 503 once something fails. A
second `Health` has its own path and its own checks:

```csharp
new Health(),
new Health("/ready")
    .Check(
        "disk",
        () => new DriveInfo("/").AvailableFreeSpace > 1_000_000_000
    )
    // The check stops as soon as its time is over.
    .Check("database", cancel => database.Answers(cancel))
    // Each check has five seconds, in place of three.
    .Within(TimeSpan.FromSeconds(5))
```

| A check is | Example |
| --- | --- |
| a function that waits, with or without the signal `cancel` | `.Check("database", database.Answers)` |
| a function that answers at once | `.Check("disk", () => disk.HasSpace())` |
| an `IHealthCheck` of ASP.NET, so checks from NuGet fit | `.Check("redis", new RedisHealthCheck("localhost"))` |

C# cannot choose between two methods of one name, with and without `cancel`. There we write a lambda. A `ValueTask` becomes
a `Task` by `.AsTask()`.

As the app grows, a check gets a class of its own. `IDatabase` is an interface of our own:

```csharp
public sealed class DatabaseHealthCheck(IDatabase database)
    : HealthCheckEnvelope(cancel => database.Answers(cancel));
```

```csharp
new Health("/ready")
    .Check("database", new DatabaseHealthCheck(database))
```

A check that throws or takes longer than its time counts as failed. The answer is `Healthy`, `Degraded` or `Unhealthy`
alone, and the log has the name of the check and the reason. `HealthCheckEnvelope` lives in `AspDeck.Check`, and
`HealthCheckTimeout`, the feature behind `.Within(…)`, in `AspDeck.Feature`.

**A check added by `AddHealthChecks` of ASP.NET counts at each path**, also at `/health`. One that belongs to a single path
goes into its `Health`. If it has a time limit of its own, `.Within(…)` leaves it alone.

Two `Health` with one path, two checks with one name in one of them, or a time of zero or above 49 days keep the app
[from starting](adr/0002-an-app-put-together-wrong-does-not-start.md).

Which checks belong at a path depends on what our hoster does with a 503 there:

| What the hoster does | Which checks we name |
| --- | --- |
| restarts the app, as a `livenessProbe` of Kubernetes | none, or those a restart mends |
| sends visitors to another server, as a `readinessProbe` | those that fail on one server alone, such as its disk |
| tells us by mail | all, the database too |

A restart mends no database that is down, and [takes the app away as well](adr/0026-a-hoster-asks-at-health.md).

What to set at the hoster:

| Setting | Value |
| --- | --- |
| address | `/health` or a path of ours, over HTTP or HTTPS. `Https` does not redirect it |
| time limit | two seconds more than our checks have, so the app answers first and the log has the reason |
| host | one from our setting `AllowedHosts`, or the app answers 400 |

Everyone can ask such a path. Requests at the same time share one run of the checks, and a caller who leaves does not end it.
A check that ignores its signal goes on after its time. Until it ends it fails at once, and no second run starts at that path.

## Limit requests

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
[does not start](adr/0002-an-app-put-together-wrong-does-not-start.md).

| Who sends the request | What it counts for |
| --- | --- |
| a user, on a route that asks for their login | the user, at every address and in each `Closed` that knows them by the same `Id` |
| anyone on a route without a login, or with a wrong password | the IP address |
| a visitor with IPv6 | the network of 64 bits, for one visitor often has a whole one |
| a sender without an address, as at a Unix socket | one limit for all such senders |
| whoever gets past the proxy of an `UncheckedReverseProxy` | any address they write, so the limit does not hold them |

**An address that has used up its limit gets 429 ahead of the login**, so nobody guesses passwords there without end.
Many guesses at the very same moment get no further: as many logins as the limit has requests are checked at a time, and
the others at the address wait for them. A right login makes room for the next, a wrong one uses up a request.
People in one office often share an address: [they wait too](adr/0029-a-caller-has-a-limit-of-requests.md)
once requests to open routes or with a wrong password have used it up. We [choose](#users-at-a-used-up-address) if we want that.

**Behind a proxy we name it, or all visitors share one limit**, for the app then sees the address of the proxy alone. A
[`ReverseProxy`](#behind-a-proxy) gives each visitor their own address.

| Request | Does it count? |
| --- | --- |
| a route, an unknown path, the `FallbackPage`, `/login` and `/logout` | yes |
| a file of `StaticFiles` | no |
| the path of a `Health` | no, so a hoster never gets 429 |
| the question a browser asks ahead of a call from another website | no |
| a redirect of `Https` | no |

A page of a website in [`AllowedOrigins`](frontend.md#call-the-app-from-another-website) can read the 429 and its
`Retry-After`. Each server counts by itself, so two servers allow twice the number. The log names a caller once in each
span.

### Users at a used-up address

`.UsersBypassAddressLimit()` lets a user with a valid login pass even if the address has used up its limit:

```csharp
new RequestLimit(100, TimeSpan.FromMinutes(1))
    .UsersBypassAddressLimit()
```

Both ways have a risk, so we choose:

| | The risk |
| --- | --- |
| without it | one person or script in an office makes all colleagues wait, also those with a login |
| with it | someone at the address may try twice as many passwords in a span, and sees which one is right |

**A used-up address gets no endless login checks.** It has as many more as the limit has requests, here 100. Each check that lets
nobody pass uses one: a wrong password, a request without a login to a closed route, or a user beyond their own limit. After
the last one the address gets 429 ahead of the login again, and its users wait until the next span. A login for the whole
app has to answer `Fail` to a wrong password, for its `NoResult` counts as a request without one.

`new AddressLimitBypass()` is the feature behind it, in `AspDeck.Feature`.

### Limit single routes

A costly route, or one that takes passwords, gets a limit of its own:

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

It works with and without a `RequestLimit`, in groups, and inside or around a `Closed`. The caller is the same as in the table
above.

| What to know | Why |
| --- | --- |
| a request counts for each limit around its route and for the `RequestLimit` | one that a limit refuses still counts for the others |
| `Retry-After` names the longest wait | the next request then passes all of them |
| an address that has used up the limit of a route gets 429 there ahead of the login | nobody guesses passwords there without end. `.UsersBypassAddressLimit()` leaves this as it is |
| the paths of an `OpenIdLogin`, such as `/login`, count for the `RequestLimit` alone | they stand outside [every block around a `Closed`](adr/0017-a-closed-takes-its-login.md) |
| a route with a `ShortCircuit()` has no limit | ASP.NET answers it ahead of everything else |

## Compression

Text repeats itself, so it shrinks well. `ResponseCompression` sends it compressed to each browser that asks for it, and
every browser does. **Alone it does nothing over HTTPS.** There we ask for it with `.AlsoOverHttps()`, once we have read
[what an attacker needs](#what-an-attacker-needs):

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    // Pages, scripts and JSON travel compressed.
    new ResponseCompression()
        .AlsoOverHttps(),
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
| JSON, HTML, JavaScript, CSS, SVG and other text | compressed with Brotli or gzip, as the browser wishes |
| pictures, fonts, videos and archives, most of which are compressed already | plain |
| a part of a file, and events of the server (`text/event-stream`) | plain |
| any answer to a program that asks for no compression | plain |
| the answer to an exception | plain |
| any answer over HTTPS without `.AlsoOverHttps()` | plain |

HTTPS is what the browser of the visitor uses. Behind a proxy that takes HTTPS off, the app needs a
[`ReverseProxy`](#behind-a-proxy), or it sees HTTP and compresses.

### What an attacker needs

**A compressed answer can give a secret away, also over HTTPS.** Developers know this attack as BREACH. It needs all of
these:

- The answer is compressed.
- It holds a secret, such as a token.
- It repeats a text of the request.
- The attacker sees how long the answer is, as in an open Wi-Fi, and makes the browser of the user ask again and again.

| Step | Example |
| --- | --- |
| An answer holds a secret and the word of the request | `/search?word=tea` answers with `tea` and a token |
| A page of the attacker lets the user's browser search for one guess after another | `/search?word=token=a`, then `token=b` |
| The attacker reads the length of each answer on the line | the shortest one had the right guess |

`Uncompressed` leaves such routes plain, also beside `.AlsoOverHttps()`:

```csharp
new Routes(
    new Get("/orders", () => orders.All()),
    new Uncompressed(
        // Answers with the word and a secret token.
        new Get("/search", (string word) => search.Page(word))
    )
)
```

`new ResponseCompression(new HttpsCompression().InProduction())` asks for it in one environment alone. If our proxy
compresses already, as nginx can, this ingredient is [needless](adr/0028-an-app-compresses-text-over-https.md).
