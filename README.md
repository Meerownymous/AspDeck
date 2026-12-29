# AspDeck

AspDeck is a library for ASP.NET. We write a web app as a list of objects, and each object is one thing the app has.

```csharp
var app =
    new WebApp(
        new Url("http://localhost:5001"),
        new StaticFiles(),
        new Routes(
            new Get("/products", () => products),
            new Closed(
                new OpenIdLogin(settings.Section("Login")),
                new Get("/orders", (User user) => orders.Of(user.Id))
            )
        )
    );

await app.RunAsync();
```

This app has an address, the files of a frontend, a route for everyone and a route that needs a login. (We leave out
where `products`, `orders` and `settings` come from. Below we build an app like this from the first line.)

## Why AspDeck

In plain ASP.NET, the code for a login is in several places. We add services, then middleware (code that runs for every
request), and then we mark the routes:

```csharp
builder.Services.AddAuthentication().AddCookie();
builder.Services.AddAuthorization();
// ...
app.UseAuthentication();
app.UseAuthorization();
// ...
app.MapGet("/orders", () => "Two green teas").RequireAuthorization();
app.MapGet("/invoices", () => "One invoice");
```

Everyone can read `/invoices` here. Maybe we want that, or maybe we forgot `RequireAuthorization()`. The app starts in
both cases. ASP.NET has ways to avoid this, for example route groups, but we have to remember to use them.

In AspDeck the login goes around the routes:

```csharp
new Closed(
    new OpenIdLogin(settings.Section("Login")),
    new Get("/orders", () => "Two green teas"),
    new Get("/invoices", () => "One invoice")
)
```

Now both routes need the login, and so does the next one we add there. The login also brings the services and the
middleware it needs. We can write the parts of an app in any order, and AspDeck runs them in the right one. Many
mistakes stop the app right at the start. For example, if the password is missing in the settings, or if there are two
error handlers, we get an exception that says so.

The same objects still work when the app is big. When the list is too long, we move some routes into a class and use
this class like a single route. A class can hold other classes, so a hundred routes can still be a short list. We do not
have to rewrite the app with controllers.

A few protections are always on. Callers never see the details of an exception, and JSON with missing values gets an
error before our code runs. If people log in with a cookie, another website cannot use this cookie to change something
in our app.

AspDeck uses normal ASP.NET inside, so we can still add its middleware and services. It needs .NET 10. It has not
reached version 1.0, so names can still change.

## Install

Version 0.7.0 is not on NuGet yet. The package you find there is 0.6.0, and it works differently from this page. For now
we get the code from GitHub and create our project next to it:

```bash
git clone https://github.com/Meerownymous/AspDeck.git
dotnet new web -n TeaShop
dotnet add TeaShop reference AspDeck/src/AspDeck/AspDeck.csproj
cd TeaShop
```

The classes of AspDeck are in a few namespaces. We put them into a file `Usings.cs`, so we do not have to repeat them:

```csharp
global using AspDeck;
global using AspDeck.Access;
global using AspDeck.Ingredient;
global using AspDeck.Login;
global using AspDeck.Route;
global using AspDeck.Setting;
```

## Start an app

Let's build a small tea shop. Open `Program.cs`, delete what is there and type this:

```csharp
var app =
    new WebApp(
        new Url("http://localhost:5001"),
        new Routes(
            new Get("/", () => "Welcome to the tea shop")
        )
    );

await app.RunAsync();
```

Start it with `dotnet run`. Then open a second terminal and ask for the page:

```bash
$ curl http://localhost:5001
Welcome to the tea shop
```

`Url` and `Routes` are ingredients. This is our word for the things in the list of a `WebApp`. A `Get` is a route: when
a `GET` request comes in for its path, it runs the function and sends back the result.

After each change below, stop the app with Ctrl+C and start it again.

## Return some data

The shop needs products. We add a file `Product.cs` with a record:

```csharp
public sealed record Product(int Id, string Name, decimal Price);
```

In `Program.cs` we make two of them and add two routes:

```csharp
Product[] products =
[
    new(1, "Green tea", 4.50m),
    new(2, "Earl Grey", 3.90m)
];

var app =
    new WebApp(
        new Url("http://localhost:5001"),
        new Routes(
            new Get("/", () => "Welcome to the tea shop"),
            new Get("/products", () => products),
            new Get("/products/{id}", (int id) =>
                products.Any(tea => tea.Id == id)
                    ? Results.Ok(products.First(tea => tea.Id == id))
                    : Results.NotFound()
            )
        )
    );
```

The `{id}` in the path goes into the parameter `id`, because they have the same name. An object comes back as JSON:

```bash
$ curl http://localhost:5001/products/1
{"id":1,"name":"Green tea","price":4.50}
```

If we want another status code, we return one of the `Results` of ASP.NET. Here `/products/7` gets a 404.

## Take an order

Now somebody wants to buy tea. The browser sends us JSON, and we want it as a C# object. We need three small classes, so
we add a file `Orders.cs`:

```csharp
using System.Collections.Concurrent;

public sealed record NewOrder(int ProductId, int Count);

public sealed record Order(Guid Id, int ProductId, int Count);

public sealed class Orders
{
    private readonly ConcurrentQueue<Order> orders = new();

    public Order Add(NewOrder order)
    {
        var added =
            new Order(Guid.NewGuid(), order.ProductId, order.Count);
        orders.Enqueue(added);
        return added;
    }

    public Order[] All() => orders.ToArray();
}
```

This keeps the orders in memory, and they are gone after a restart. In your own app you can use any database here.

In `Program.cs` we create the `Orders` above the app:

```csharp
var orders = new Orders();
```

And we add two routes at the end of the `Routes`:

```csharp
new Get("/orders", () => orders.All()),
new Post("/orders", (NewOrder order) => orders.Add(order))
```

A `Post` reads the JSON from the request and makes a `NewOrder` from it. Let's try it, and forget the product:

```bash
$ curl http://localhost:5001/orders --json '{"count": 2}'
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "productId": ["The value is missing."] }
}
```

(`curl` prints this in one line.) We did not write any code for this check. If a value may be missing, give it a default
in the record, such as `string? Note = null`.

There are also `Put`, `Patch` and `Delete`. [Routes](docs/routes.md) shows them, and what the JSON check does not see.

## Move routes into a class

We have five routes now, and `Program.cs` starts to get long. So we move the order routes into their own class,
`OrderRoutes.cs`:

```csharp
public sealed class OrderRoutes(Orders orders) : RouteEnvelope(
    new RouteGroup("/orders",
        new Get("/", () => orders.All()),
        new Post("/", (NewOrder order) => orders.Add(order))
    )
);
```

The `RouteGroup` puts `/orders` in front of each path inside. `RouteEnvelope` is a base class. We give it a route, and
then our class is a route too. (The `orders` in the first line is the parameter of the constructor.)

The products get the same, in `ProductRoutes.cs`:

```csharp
public sealed class ProductRoutes(params Product[] products)
    : RouteEnvelope(
        new RouteGroup("/products",
            new Get("/", () => products),
            new Get("/{id}", (int id) =>
                products.Any(tea => tea.Id == id)
                    ? Results.Ok(products.First(tea => tea.Id == id))
                    : Results.NotFound()
            )
        )
    );
```

`Program.cs` is short again. We also remove the welcome text, because a real page will come there later:

```csharp
var orders = new Orders();

var app =
    new WebApp(
        new Url("http://localhost:5001"),
        new Routes(
            new ProductRoutes(
                new Product(1, "Green tea", 4.50m),
                new Product(2, "Earl Grey", 3.90m)
            ),
            new OrderRoutes(orders)
        )
    );

await app.RunAsync();
```

## Add a login

At the moment everyone can read all orders. We start with the simplest login there is, basic authentication: the caller
sends a name and a password with each request.

In `Program.cs` we put a `Closed` around the order routes and give it the login:

```csharp
new Routes(
    new ProductRoutes(
        new Product(1, "Green tea", 4.50m),
        new Product(2, "Earl Grey", 3.90m)
    ),
    new Closed(
        new BasicAuthLogin(settings.Section("Login")),
        new OrderRoutes(orders)
    )
)
```

The `settings` come from one more line above the app:

```csharp
var settings = new AppSettings();
```

The name and the password should not be in our code. The login reads them from the settings `Login:ClientId` and
`Login:Secret`. On our own machine we save them with the user secrets of .NET, which are in a file outside the project:

```bash
dotnet user-secrets init
dotnet user-secrets set "Login:ClientId" "anna"
dotnet user-secrets set "Login:Secret" "i-like-green-tea"
```

On a server we use the environment variables `Login__ClientId` and `Login__Secret`. A setting can also be in other
[places](docs/settings.md).

Without the password we get a 401 now. With it we see the orders:

```bash
$ curl -i http://localhost:5001/orders
HTTP/1.1 401 Unauthorized

$ curl -u anna:i-like-green-tea http://localhost:5001/orders
[]
```

If we forget one of the two settings, the app does not start.

Basic authentication sends the password with every request, and without HTTPS other people in the network can read it.
So use it only with HTTPS when the app is online. It is made for programs. If people type the password into a browser,
the browser keeps it, and another website can use it to send changes to our app.
[One more ingredient](docs/logins.md#requests-from-other-websites) stops that.

## Know who is logged in

Everyone should see only their own orders. A route can ask for the `User`, just like it asks for an `id`. We change
`OrderRoutes`:

```csharp
public sealed class OrderRoutes(Orders orders) : RouteEnvelope(
    new RouteGroup("/orders",
        new Get("/", (User user) => orders.Of(user.Id)),
        new Post("/", (User user, NewOrder order) =>
            orders.Add(user.Id, order)
        )
    )
);
```

A `User` has an `Id`, a `Name` and an `Email`. The `Id` is a `Guid`. With the same login it is always the same for one
person. In `Orders.cs` we save it with the order:

```csharp
public sealed record Order(
    Guid Id, Guid UserId, int ProductId, int Count
);
```

The class `Orders` gets a new `Add` and one more method, `Of`:

```csharp
public Order Add(Guid userId, NewOrder order)
{
    var added =
        new Order(
            Guid.NewGuid(), userId, order.ProductId, order.Count
        );
    orders.Enqueue(added);
    return added;
}

public Order[] Of(Guid userId) =>
    orders.Where(order => order.UserId == userId).ToArray();
```

We order something as Anna, and then it is in the list:

```bash
$ curl -u anna:i-like-green-tea http://localhost:5001/orders \
    --json '{"productId": 1, "count": 2}'
$ curl -u anna:i-like-green-tea http://localhost:5001/orders
```

There is only one password, so Anna is our only user for now. That changes later, when people log in with their own
account.

Try to move the `OrderRoutes` out of the `Closed`. The app does not start, and we see why:

```
The route HTTP: GET /orders/ takes a User and is open for everyone.
Put a Closed with a login around it, or leave the User out.
```

## Write a test

We want to be sure that the orders stay closed. For the test we need the same routes as in the app, so we put them all
into one class, `ShopRoutes.cs`:

```csharp
public sealed class ShopRoutes(ILogin login, Orders orders)
    : RouteEnvelope(
        new JoinedRoute(
            new ProductRoutes(
                new Product(1, "Green tea", 4.50m),
                new Product(2, "Earl Grey", 3.90m)
            ),
            new Closed(login, new OrderRoutes(orders))
        )
    );
```

The `JoinedRoute` makes one route out of several. In `Program.cs` the routes are now short:

```csharp
new Routes(
    new ShopRoutes(
        new BasicAuthLogin(settings.Section("Login")),
        orders
    )
)
```

Next to `TeaShop` we create a test project. We use xUnit here, but any test framework works:

```bash
cd ..
dotnet new xunit -n TeaShop.Tests
dotnet add TeaShop.Tests reference TeaShop/TeaShop.csproj
dotnet add TeaShop.Tests reference AspDeck/src/AspDeck.Testing/AspDeck.Testing.csproj
```

This goes into `TeaShop.Tests/ShopRoutesTests.cs`:

```csharp
using System.Net;
using AspDeck.Login;
using AspDeck.Route;
using AspDeck.Setting;
using AspDeck.Testing;

public sealed class ShopRoutesTests
{
    private readonly Routes routes =
        new(
            new ShopRoutes(
                new BasicAuthLogin(
                    new GivenSettings(
                        ("ClientId", "anna"),
                        ("Secret", "just-for-the-test")
                    )
                ),
                new Orders()
            )
        );

    [Fact]
    public async Task ClosesOrders() =>
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (
                await new HostAnswers(new TestedApp(routes))
                    .Answer("/orders")
            ).Status
        );

    [Fact]
    public async Task ShowsOrdersToUser() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "[]"),
            await new HostAnswers(
                new TestedApp(new TestLogin("ben"), routes)
            ).Answer("/orders")
        );
}
```

`TestedApp` takes the same ingredients as `WebApp`, but it runs in memory and opens no port. `TestLogin` takes the place
of the login in each `Closed`, so the second test needs no password. The first test has no `TestLogin` and is a
stranger.

Run the tests and go back into the project of the shop:

```bash
dotnet test TeaShop.Tests
cd TeaShop
```

A test can also [send other requests or look at headers](docs/tests.md).

## Give some users more rights

The people who pack the tea have to see all orders. We give them the role `staff`, and we add a route for them to
`OrderRoutes`:

```csharp
public sealed class OrderRoutes(Orders orders) : RouteEnvelope(
    new RouteGroup("/orders",
        new Get("/", (User user) => orders.Of(user.Id)),
        new Post("/", (User user, NewOrder order) =>
            orders.Add(user.Id, order)
        ),
        new Open(
            new RoleAccess("staff"),
            new Get("/all", () => orders.All())
        )
    )
);
```

`Open` says who may use the routes inside. Here it is every user with the role `staff`. All other users get a 403.

Basic authentication knows nothing about roles. So we add an ingredient that does. It goes into the `WebApp`, for
example after the `Url`:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    new Roles(user => user.Name == "anna" ? ["staff"] : []),
    new Routes(
        new ShopRoutes(
            new BasicAuthLogin(settings.Section("Login")),
            orders
        )
    )
)
```

In a real app this function would ask the database. AspDeck calls it for each request to a route that needs a role. If
Anna leaves the team and we take her role away, her next request gets a 403.

In a test we write `new TestLogin("ben", "staff")`.

If one route in the `Closed` should be open for everyone, we put it into an `Open` with an `EveryoneAccess`. We can also
[write a rule of our own](docs/logins.md#open-routes).

## Add a frontend

Now we add a page. We create a folder `wwwroot` in `TeaShop` and put an `index.html` into it:

```html
<!doctype html>
<title>Tea shop</title>
<h1>Tea shop</h1>
<ul id="products"></ul>
<script>
    fetch("/products")
        .then(answer => answer.json())
        .then(products => {
            for (const product of products) {
                const item = document.createElement("li");
                item.textContent = product.name;
                document.querySelector("#products").append(item);
            }
        });
</script>
```

One more ingredient in the `WebApp` sends the files of this folder to the browser:

```csharp
new StaticFiles()
```

Restart the app and open http://localhost:5001. You should see a list with two teas.

Everyone can read the files in `wwwroot`, also without a login, so never put a secret there.

Many frontends draw their own pages in the browser, for example `/cart`. When a user reloads such a page, the app gets a
request for `/cart` and has no route for it. With `new FallbackPage()` it answers with `index.html`. But then we also
get this page, and no 404, if we make a typing mistake in the path of a `Get`.
[One more route](docs/frontend.md#answer-unknown-paths-with-the-page) helps with that.

## Log in with an account

One password for everybody is not enough for a shop. People should log in with an account they already have, for example
from Microsoft. The usual way for this is OpenID Connect. Our app sends the user to the login page of a provider, here
Microsoft. The provider checks the password, sends the user back and tells us who they are.

You need an account at a provider to try this. If you have none, keep the `BasicAuthLogin` and just read on.

This login needs one more package:

```bash
dotnet add reference ../AspDeck/src/AspDeck.OpenId/AspDeck.OpenId.csproj
```

In `Program.cs` we add `using AspDeck.OpenId;` and change the login:

```csharp
new Routes(
    new ShopRoutes(
        new OpenIdLogin(settings.Section("Login")),
        orders
    )
)
```

The routes and the tests stay as they are. But we delete the line with `Roles`. At a provider people can often choose
their own name, and we do not want a stranger who is called `anna` to see all orders. The provider can send the roles
itself, under the name `roles`. These roles are in the login cookie, so a change counts only after the next login. If we
need it at once, we keep `Roles` and check the `Id` of the user.

At the provider we register our app and get three values for the settings:

| Setting | Value |
| --- | --- |
| `Login:Authority` | the address of the provider, such as `https://login.microsoftonline.com/{tenant}/v2.0`, where `{tenant}` is the id of our company at Microsoft |
| `Login:ClientId` | the name of our app at the provider |
| `Login:Secret` | the password of our app at the provider |

We save them as before. Two of them replace the values of the old login:

```bash
dotnet user-secrets set "Login:Authority" "https://…"
dotnet user-secrets set "Login:ClientId" "…"
dotnet user-secrets set "Login:Secret" "…"
```

The provider also asks for the addresses it may send people back to. These are `/login/callback` and `/logout/callback`
of our app. They need HTTPS, so we let .NET make a certificate for our machine:

```bash
dotnet dev-certs https --trust
```

and change the address in `Program.cs`:

```csharp
new Url("https://localhost:5002")
```

The app has two new paths now, `/login` and `/logout`. We use them in `index.html`, below the list:

```html
<a href="/login?returnUrl=/">Log in</a>
<form method="post" action="/logout">
    <button>Log out</button>
</form>
```

After the login a cookie in the browser remembers the user. Open https://localhost:5002/orders, and you see your own
orders, an empty list at first.

A bad website could try to use this cookie and send an order for our user. This is called CSRF. AspDeck answers such a
request with a 403, and we do not have to do anything. It checks only `POST`, `PUT`, `PATCH` and `DELETE`, so a `Get`
should never change data.

An app can also have [two logins](docs/logins.md#log-in-at-a-provider), for example for customers and staff.

## Repeat some work

Some work has no request, for example cleaning up old data. A `Cycle` does it again and again. We only print the number
of orders here, every ten minutes:

```csharp
new Cycle(
    "count orders",
    TimeSpan.FromMinutes(10),
    () => Console.WriteLine($"{orders.All().Length} orders")
)
```

The first run is right after the start, and then there is a pause of ten minutes after each run. If the work throws an
exception, we find it in the log, and the next run still comes.

Be careful if the work sends mails. It runs again each time the app starts, so also when we put a new version on the
server. If the app runs on two servers, both of them do the work. [Long work](docs/cycles.md) should also stop when the
app stops.

## Handle errors

If a route throws an exception, the caller gets a 500 without any details, and the exception is in the log. This works
without an ingredient. If we want our own text, we add an `OnError`:

```csharp
new OnError(exception =>
    Results.Text("Sorry, please try again.", statusCode: 500)
)
```

The exception is still in the log. The log goes to the console and the other usual places of ASP.NET. With a `Log` we
[choose the places](docs/errors-and-logs.md#where-the-log-goes), and then only these get it.

## Go live

We want to put the shop on a server. Let's say there is nginx on this server. It takes the requests from the internet
over HTTPS and passes them on to our app over HTTP. This is called a reverse proxy.

The address of the app is different there, so we move it into the settings. For our machine we add this to
`appsettings.json`, and leave the rest of the file as it is:

```json
"Shop": {
  "Url": "https://localhost:5002",
  "Keys": "../login-keys"
}
```

We need the folder in `Keys` a bit later. On the server we use environment variables. `Shop__Url` is
`http://localhost:5001`, `Shop__Keys` is a folder there, and we set the three values of the login. The provider also
needs the two callback addresses with our real domain.

In `Program.cs` this line replaces the old `Url`:

```csharp
new Url(settings.Value("Shop:Url"))
```

And we add these ingredients:

```csharp
new ReverseProxy("127.0.0.1"),
new Https(),
new Health(),
new RequestLimit(100, TimeSpan.FromMinutes(1)),
new ResponseCompression()
```

**ReverseProxy**: nginx can tell our app who the visitor is and that they use HTTPS. For this it needs
[a few lines](docs/production.md#behind-a-proxy) in its configuration. Anyone can send such information, so we name the
address of our proxy, and the app believes only this one. We also set the environment variable `AllowedHosts` to our
domain, such as `shop.example`. Without it, someone can send a wrong domain, and the app would use it in links and in
the login.

**Https** sends visitors who come over HTTP to the same page with HTTPS. The browser then uses only HTTPS for the next
30 days. Do not use it behind a proxy without the `ReverseProxy`, or it redirects forever.

**Health** answers at `/health` with a 200, so the system that runs our app can see if it still works. We can
[add checks](docs/production.md#health-checks), for example for the disk, and then it answers with a 503 when one of
them fails. Many systems restart the app after a 503, so do not check the database there. A restart would not help it.
Everyone can call `/health`, so a check has to be fast. It also needs a host name from `AllowedHosts`, or it gets a 400.

**RequestLimit** gives each user 100 requests per minute, and then a 429. On routes without a login it counts per IP
address. When an address has no requests left, everyone there has to wait, also users with a login. This can happen in a
big office, so do not make the number too small. Without the `ReverseProxy`, all visitors share the address of nginx and
one limit. Two servers count separately.

**ResponseCompression** makes text and JSON smaller, so pages load faster on a slow connection. It has one risk. Some
answers have a secret in them and also repeat text from the request. There an attacker can guess the secret from the
size of the answer, which is called BREACH. We put such a route
[into an `Uncompressed`](docs/production.md#compression), and it is sent as before.

There is one more thing for a server. ASP.NET locks the login cookie with a key and saves this key on the machine. In a
container the key is lost with each new version, and all users have to log in again. So we choose the folder for the
keys. We add `using AspDeck.Key;` and change the login:

```csharp
new OpenIdLogin(
    settings.Section("Login"),
    new FolderKeys(settings.Value("Shop:Keys"))
)
```

In a container this has to be a folder that stays, such as a volume. Keep it safe and out of git, because whoever can
read it can log in as any user. If the app cannot use the folder, it still starts, but nobody can log in. The
[log](docs/logins.md#keep-people-logged-in-after-a-deployment) says why.

## Call the app from another website

Maybe the frontend moves to its own address later, `https://www.shop.example`, and the app stays on
`https://shop.example`. A browser does not show a page the answers of another website, except when that website allows
it. These rules are called CORS. We allow our frontend:

```csharp
new AllowedOrigins("https://www.shop.example")
```

A script on that website can then do everything the logged-in user can do, so only name websites that you trust.

The login cookie works only if both addresses are on the same domain and use HTTPS. The page also has to
[ask the browser to send it](docs/frontend.md#call-the-app-from-another-website).

## Describe the routes

A frontend in TypeScript should know our routes and their data. OpenAPI is a file format for this, and there are tools
that [write the client code](docs/frontend.md#describe-the-routes-with-openapi) from it. We need one more project:

```bash
dotnet add reference ../AspDeck/src/AspDeck.OpenApi/AspDeck.OpenApi.csproj
```

With `using AspDeck.OpenApi;` we can add this ingredient:

```csharp
new OpenApiDescription()
```

Now `/openapi.json` describes our routes. It works only in development, because strangers should not get a list of
everything we have.

## Write your own ingredient

Sometimes we need something from ASP.NET that AspDeck does not have. Then we write an ingredient. This one tells the
browser that no other website may show our shop inside a frame. We save it as `NoForeignFrames.cs`:

```csharp
public sealed class NoForeignFrames() : IngredientEnvelope(
    new AsIngredient(
        Place.BeforeFiles,
        app => app.Use((context, next) =>
        {
            context.Response.Headers.XFrameOptions = "SAMEORIGIN";
            return next(context);
        })
    )
);
```

`IngredientEnvelope` works like `RouteEnvelope`, so in the app we write `new NoForeignFrames()`.

`Place.BeforeFiles` says when it runs, and there are [two more places](docs/middleware.md) to choose from. AspDeck
cannot know the order of two ingredients of our own with the same place. If one has to run first, we put both into a
`JoinedIngredient`.

To add only a service of ASP.NET, we do not need a class. A route can then take the service as a parameter:

```csharp
new AsIngredient(builder => builder.Services.AddHttpClient())
```

## The whole app

This is our `Program.cs` now, without the parts that not every app needs:

```csharp
using AspDeck.Key;
using AspDeck.OpenId;

var settings = new AppSettings();
var orders = new Orders();

var app =
    new WebApp(
        new Url(settings.Value("Shop:Url")),
        new ReverseProxy("127.0.0.1"),
        new Https(),
        new Health(),
        new RequestLimit(100, TimeSpan.FromMinutes(1)),
        new ResponseCompression(),
        new NoForeignFrames(),
        new StaticFiles(),
        new Routes(
            new ShopRoutes(
                new OpenIdLogin(
                    settings.Section("Login"),
                    new FolderKeys(settings.Value("Shop:Keys"))
                ),
                orders
            )
        ),
        new Cycle(
            "count orders",
            TimeSpan.FromMinutes(10),
            () => Console.WriteLine($"{orders.All().Length} orders")
        ),
        new OnError(exception =>
            Results.Text("Sorry, please try again.", statusCode: 500)
        )
    );

await app.RunAsync();
```

If we want this list shorter too, we can move the ingredients for the server into a class. It is an `IngredientEnvelope`
with a `JoinedIngredient` inside.

## More to read

| Page | What you find there |
| --- | --- |
| [Routes](docs/routes.md) | `Put`, `Patch` and `Delete`, the JSON check, groups |
| [Logins, users and roles](docs/logins.md) | both logins, keys, your own access rules, CSRF |
| [Frontend](docs/frontend.md) | files, pages, CORS, OpenAPI |
| [Production](docs/production.md) | HTTPS, proxies, health checks, limits, compression |
| [Errors and logs](docs/errors-and-logs.md) | your own answers, where the log goes, Azure |
| [Settings](docs/settings.md) | files, environment variables, user secrets |
| [Cycles](docs/cycles.md) | repeated work |
| [Tests](docs/tests.md) | requests, headers and users in a test |
| [Middleware](docs/middleware.md) | the places where your code can run |
| [Reference](docs/reference.md) | tables with all classes |
| [Glossary](GLOSSARY.md) | the words we use |
| [Decisions](docs/adr) | why things are the way they are |
