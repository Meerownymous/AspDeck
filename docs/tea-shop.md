# The Tea Shop Grows

This guide goes on where the [README](../README.md) ends. We add one thing at a time,
until the shop runs on a server. After each change, stop the app with Ctrl+C and start it again.

Each step opens with what two people want from it: Ada, who uses the shop, and Dev, who builds it.

## A class keeps the order routes together

> **Ada:** As a user, I want a mistake in my orders fixed on the same day.\
> **Dev:** As a developer, I want to find everything about orders in one file.

We have five routes, and `Program.cs` starts to get long. So we move the order routes into their own class,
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

In `Program.cs` it takes the place of the two order routes:

```csharp
new Closed(
    new BasicAuthLogin(settings.Section("Login")),
    new OrderRoutes(orders)
)
```

## A route names an answer for each outcome

> **Ada:** As a user, I want to hear if the shop does not have a tea.\
> **Dev:** As a developer, I want the build to fail if I forget an answer.

The products get their own classes too. If we search for a tea by its number, there are two outcomes: we find it, or there
is no such tea. A new file `Products.cs` says so, and `Product.cs` stays:

```csharp
using OneOf;

public sealed record NoSuchProduct(int Id);

public sealed class Products(params Product[] products)
{
    public Product[] All() => products;

    public OneOf<Product, NoSuchProduct> Search(int id) =>
        products.Any(tea => tea.Id == id)
            ? products.First(tea => tea.Id == id)
            : new NoSuchProduct(id);
}
```

`OneOf<Product, NoSuchProduct>` means: the result is one of these two, a `Product` or a `NoSuchProduct`. `OneOf` comes with
AspDeck. `Search` just returns one or the other, and it knows nothing about HTTP.

The status codes are in the route. This is `ProductRoutes.cs`:

```csharp
using AspDeck.Http;

public sealed class ProductRoutes(Products products) : RouteEnvelope(
    new RouteGroup("/products",
        new Get("/", () => products.All()),
        new Get("/{id}")
            .Taking(new RouteValue<int>("id"))
            .Responding(products.Search, new Ok200(), new NotFound404())
    )
);
```

`AspDeck.Http` has `RouteValue` and the answers. The second route takes the `id` from the path and gives it to `Search`. We
write `products.Search` without parentheses, because AspDeck calls it for us at each request.

Then comes one answer for each outcome, in the same order as in the `OneOf`. `Ok200` sends the `Product`, and
`NotFound404` answers a `NoSuchProduct`. Without the `NotFound404` the app does not compile.
[Routes](routes.md#an-answer-for-each-outcome) shows more values and answers.

`Program.cs` is short again. We also remove the greeting, because a real page takes its place later:

```csharp
var orders = new Orders();
var settings = new AppSettings();

var app =
    new WebApp(
        new Url("http://localhost:5001"),
        new Routes(
            new ProductRoutes(
                new Products(
                    new Product(1, "Green tea", 4.50m),
                    new Product(2, "Earl Grey", 3.90m)
                )
            ),
            new Closed(
                new BasicAuthLogin(settings.Section("Login")),
                new OrderRoutes(orders)
            )
        )
    );

await app.RunAsync();
```

## A route knows who is logged in

> **Ada:** As a user, I want to see my own orders, and nobody else should see them.\
> **Dev:** As a developer, I want to save each order together with its owner.

Everyone should see only their own orders. A route can ask for the `User`, just like it asks for an `id`. We change
`OrderRoutes`:

```csharp
public sealed class OrderRoutes(Orders orders) : RouteEnvelope(
    new RouteGroup("/orders",
        new Get("/", (User user) => orders.Of(user)),
        new Post("/", (User user, NewOrder order) =>
            orders.Add(user, order)
        )
    )
);
```

The `User` comes from the login, and the `NewOrder` comes from the JSON of the request. So nobody can order in the name
of someone else.

A `User` has an `Id`, a `Name` and an `Email`. The `Id` is a `Guid`, and with the same login it is always the
same for one person. In `Orders.cs` we save it with the order:

```csharp
public sealed record Order(
    Guid Id, Guid UserId, int ProductId, int Count
);
```

In the class `Orders` this `Add` takes the place of the old one, and `Of` is new:

```csharp
public Order Add(User user, NewOrder order)
{
    var added =
        new Order(
            Guid.NewGuid(), user.Id, order.ProductId, order.Count
        );
    orders.Enqueue(added);
    return added;
}

public Order[] Of(User user) =>
    orders.Where(order => order.UserId == user.Id).ToArray();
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

## A test checks that the orders stay closed

> **Ada:** As a user, I want my orders to stay private when the shop gets a new version.\
> **Dev:** As a developer, I want a test to fail if I open the orders by mistake.

We want to be sure that the orders stay closed. For the test we need the same routes as in the app, so we put them all
into one class, `ShopRoutes.cs`:

```csharp
public sealed class ShopRoutes(ILogin login, Orders orders)
    : RouteEnvelope(
        new JoinedRoute(
            new ProductRoutes(
                new Products(
                    new Product(1, "Green tea", 4.50m),
                    new Product(2, "Earl Grey", 3.90m)
                )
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
dotnet add TeaShop.Tests reference \
    AspDeck/src/AspDeck.Testing/AspDeck.Testing.csproj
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

A test can also [send other requests or look at headers](tests.md).

## A role opens a route to the staff

> **Ada:** As a packer in the shop, I want to see all orders, so I know what to pack.\
> **Dev:** As a developer, I want to see next to a route who may use it.

The people who pack the tea have to see all orders. We give them the role `staff`, and we add a route for them to
`OrderRoutes`:

```csharp
public sealed class OrderRoutes(Orders orders) : RouteEnvelope(
    new RouteGroup("/orders",
        new Get("/", (User user) => orders.Of(user)),
        new Post("/", (User user, NewOrder order) =>
            orders.Add(user, order)
        ),
        // Only the staff may see the orders of everyone.
        new Open(
            new RoleAccess("staff"),
            new Get("/all", () => orders.All())
        )
    )
);
```

`Open` says who may use the routes inside. Here it is every user with the role `staff`. All other users get a 403.

Basic authentication knows nothing about roles, so we add an ingredient that does. It goes into the `WebApp`, for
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
Anna leaves the team and we take her role away, her next request gets a 403. Now she still has it:

```bash
$ curl -u anna:i-like-green-tea http://localhost:5001/orders/all
[]
```

In a test we write `new TestLogin("ben", "staff")`.

If one route in the `Closed` should be open for everyone, we put it into an `Open` with an `EveryoneAccess`. We can also
[write a rule of our own](logins.md#open-routes).

## A new order gets its own address

> **Ada:** As a user, I want to open my new order again, and to hear if it does not exist.\
> **Dev:** As a developer, I want to see at the route which answers it can give.

The usual answer to a new order is a 201, with the address of the order. That address needs a route. So `Orders.cs` gets a
`using OneOf;` and a record, and the class `Orders` gets a method:

```csharp
public sealed record NoSuchOrder(Guid Id);
```

```csharp
public OneOf<Order, NoSuchOrder> Search(User user, Guid id) =>
    Of(user).Any(order => order.Id == id)
        ? Of(user).First(order => order.Id == id)
        : new NoSuchOrder(id);
```

In `OrderRoutes.cs` we add `using AspDeck.Http;`. Then we change the `Post` and add a `Get` behind it:

```csharp
new Post("/")
    .Taking(new LoggedInUser(), new JsonBody<NewOrder>())
    .Responding(
        orders.Add,
        // 201, and the header Location has the address of the order.
        order => TypedResults.Created($"/orders/{order.Id}", order)
    ),
// One order of this user, or a 404.
new Get("/{id}")
    .Taking(new LoggedInUser(), new RouteValue<Guid>("id"))
    .Responding(orders.Search, new Ok200(), new NotFound404()),
```

`LoggedInUser` gives the `User`, and `JsonBody` reads the JSON of the request. They have the same order as the parameters
of the method. AspDeck does not know the address of an order, so a small function makes the 201. `TypedResults` is like
`Results`, but it also tells the compiler which answer it is.

Order again with `curl -i`, and you see the 201 and the `Location`. The order of another user gets a 404 too.

## A page loads without a login

> **Ada:** As a user, I want to look at the teas before I log in.\
> **Dev:** As a developer, I want my page and my routes in one app.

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

Restart the app and open http://localhost:5001, and you should see a list with two teas.

**Everyone can read the files in `wwwroot`, also without a login, so never put a secret there.**

Many frontends draw their own pages in the browser, for example `/cart`. When a user reloads such a page, the app gets a
request for `/cart` and has no route for it. If our frontend works like this, we answer with `index.html`:

```csharp
new FallbackPage()
```

But then we also get this page, and no 404, if our script asks for `/api/prodcts` by mistake. If all our routes begin
with `/api`, we [keep the page away from there](frontend.md#answer-unknown-paths-with-the-page) with `.Except("/api")`.

## People log in with their own account

> **Ada:** As a user, I want to log in with an account I already have.\
> **Dev:** As a developer, I want to know my users and store no passwords.

One password for everybody is not enough for a shop. People should log in with an account they already have, for example
from Microsoft. The usual way for this is OpenID Connect:

- Our app sends the user to the login page of a provider, here Microsoft
- The provider checks the password
- The provider sends the user back and tells us who they are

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
their own name, and we do not want a stranger who is called `anna` to see all orders. There are two safe ways to give
someone the role:

| Who knows the roles | When a change counts |
| --- | --- |
| the provider, which sends them under the name `roles` or [another one](logins.md#log-in-at-a-provider) | after the next login, because they are in the login cookie |
| our app, if we keep `Roles` and check the `Id` of the user | at the next request |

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

An app can also have [two logins](logins.md#log-in-at-a-provider), for example for customers and staff.

## Another website cannot order for our users

> **Ada:** As a user, I do not want another website to order tea in my name.\
> **Dev:** As a developer, I want my app to be safe before I think of it.

A bad website could try to use the login cookie and send an order for our user. This is called CSRF, and
AspDeck [stops it by itself](logins.md#requests-from-other-websites).

A browser tells us in a header if a request comes from another website. With `curl` we can write this header ourselves.
We try it with `/logout`, because everyone can call this path (`-k` accepts the certificate we made):

```bash
curl -k -i -X POST https://localhost:5002/logout \
    -H "Sec-Fetch-Site: cross-site"
```

The answer is a 403, and it is the same for our orders when a user is logged in. AspDeck checks only `POST`, `PUT`,
`PATCH` and `DELETE`, so a `Get` should never change data.

## A cycle repeats work by itself

> **Ada:** As the owner of the shop, I want to know during the day how many orders we have.\
> **Dev:** As a developer, I want this number every ten minutes without a second program.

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
exception, we find it in the log, and the next run still comes. Be careful if the work sends mails, because it runs
again each time the app starts, so also with each new version. [Long work](cycles.md) should stop when the app
stops.

## A job survives a restart

> **Ada:** As a user, I want a mail for my order, also if the shop restarts right after it.\
> **Dev:** As a developer, I want to store the mail together with the order, so none is without the other.

A mail for an order is work outside the request. If the shop has a database, it can store the order and a job for the
mail together. `Jobs` then do each waiting job, also after a restart:

```csharp
new Jobs<Mail>("mails", mails, mail => smtp.Send(mail))
```

`mails` and `smtp` are objects of our own. The page about [jobs](jobs.md) shows the table behind `mails`. After a
crash a job can run twice, so a customer may get the same mail again.

## An error shows no details to the user

> **Ada:** As a user, I want a clear answer if something fails.\
> **Dev:** As a developer, I want to read the error in the log, and nobody else should see it.

If a route throws an exception, the caller gets a 500 without any details, and the exception is in the log. This works
without an ingredient. If we want our own text, we add an `OnError`:

```csharp
new OnError(exception =>
    Results.Text("Sorry, please try again.", statusCode: 500)
)
```

The exception is still in the log. The log goes to the console and the other usual places of ASP.NET. With a `Log` we
[choose the places](errors-and-logs.md#where-the-log-goes), and then only these get it.

## The shop moves to a server

> **Ada:** As a user, I want to open the shop on my phone, at home and on the train.\
> **Dev:** As a developer, I want to put the app on a server without a change in the code.

Let's say there is nginx on our server. It takes the requests from the internet over HTTPS and passes them on to our app
over HTTP. This is called a reverse proxy. The address of the app is different there, so we move it into the settings.

For our machine we add this to `appsettings.json`, and leave the rest of the file as it is:

```json
"Shop": {
  "Url": "https://localhost:5002"
}
```

In `Program.cs` this line replaces the old `Url`:

```csharp
new Url(settings.Value("Shop:Url"))
```

On the server we use environment variables:

| Variable | Value |
| --- | --- |
| `Shop__Url` | `http://localhost:5001` |
| `Login__Authority`, `Login__ClientId`, `Login__Secret` | the three values from the provider |

The provider also needs the two callback addresses with our real domain, such as `https://shop.example/login/callback`.
The next steps add what a shop on the internet needs, one ingredient at a time.

## The app behind nginx knows its visitor

> **Ada:** As a user, I want to come back to the shop after I log in.\
> **Dev:** As a developer, I want my app to work behind nginx like it does on my machine.

The app gets all its requests from nginx. It sees the address of nginx and HTTP, but the visitor has another address and
uses HTTPS. The login needs the real values, or the way back from the provider leads to a wrong address.

```csharp
// nginx runs on the same machine.
new ReverseProxy("127.0.0.1")
```

nginx can send the real values along if we put [a few lines](production.md#behind-a-proxy) into its configuration.
Anyone can send such information, so we name the address of our proxy, and the app believes only this one.

We also set the environment variable `AllowedHosts` to our domain:

```bash
AllowedHosts=shop.example
```

Without it, someone can send a wrong domain, and the app would use it in links and in the login.

## Every page loads over HTTPS

> **Ada:** As a user, I do not want other people in my network to read my orders.\
> **Dev:** As a developer, I want each visitor on HTTPS, also after a click on an old link.

Old links and typed addresses often begin with `http://`. One ingredient takes care of them:

```csharp
new Https()
```

It sends visitors who come over HTTP to the same page with HTTPS. The browser then uses only HTTPS for the next 30
days. Do not use it behind a proxy without the `ReverseProxy`, or it [redirects forever](production.md#https).

## A health check shows if the app still works

> **Ada:** As a user, I want the shop back soon if it hangs.\
> **Dev:** As a developer, I want the server to notice this and restart the app.

An app can hang and still look like it is running. So we give the server an address where it can ask:

```csharp
new Health()
```

The app now answers at `/health` with a 200, and the system that runs our app can ask there. If no answer comes, it can
restart the app. We can also [add checks](production.md#health-checks), for example for the disk, and then the app
answers with a 503 when one of them fails.

| What to know | Why |
| --- | --- |
| do not check the database there | many systems restart the app after a 503, and a restart would not help the database |
| a check has to be fast | everyone can call `/health`, also without a login |
| the system asks with a host name from `AllowedHosts` | with another name it gets a 400 |

## A limit stops a caller who asks too often

> **Ada:** As a user, I want the shop to be fast, also when someone else runs a script against it.\
> **Dev:** As a developer, I want to say how many requests are enough.

A script can send thousands of requests in a minute, and then the shop gets slow for everyone. We set a limit:

```csharp
// Each user can send 100 requests per minute.
new RequestLimit(100, TimeSpan.FromMinutes(1))
```

After that the user gets a 429 until the minute is over. On routes without a login, the app counts per IP address. This
has two effects we should know:

| Situation | What happens |
| --- | --- |
| many people share one address, for example in a big office | when it has no requests left, everyone there has to wait, also users with a login. So do not make the number too small |
| the app is behind nginx, and we forget the `ReverseProxy` | all visitors have the address of nginx and share one limit |

[Production](production.md#limit-requests) says which requests count.

## Compression makes pages load faster

> **Ada:** As a user, I want the shop to open quickly on my phone, also on a slow connection.\
> **Dev:** As a developer, I want smaller answers without a change to my routes.

One ingredient makes text and JSON smaller. Alone it does nothing over HTTPS, so we ask for that too:

```csharp
new ResponseCompression()
    .AlsoOverHttps()
```

| File | Size | Size with compression |
| --- | --- | --- |
| a script | 83 KB | 27 KB |
| the JSON of 250 orders | 31 KB | 9 KB |

Over HTTPS there is one risk, which is called BREACH. Some answers have a secret in them and also repeat text from the
request. There an attacker can guess the secret from the size of the answer. We put such a route into an `Uncompressed`:

```csharp
new Uncompressed(
    new Get("/search", (string word) => $"We looked for {word}")
)
```

This route is then sent as before. [Production](production.md#compression) shows how the attack works.

## People stay logged in after an update

> **Ada:** As a user, I want to stay logged in when the shop gets a new version.\
> **Dev:** As a developer, I want to update the shop at any time of the day.

ASP.NET locks the login cookie with a key and saves this key on the machine. In a container the key is lost with each
new version, and all users have to log in again. So we choose the folder for the keys.

We add `using AspDeck.LoginKey;` to `Program.cs` and change the login:

```csharp
new OpenIdLogin(
    settings.Section("Login"),
    new FolderLoginKeys(
        settings.Value("Shop:LoginKeys")
    )
)
```

For our machine the folder goes into `appsettings.json`:

```json
"Shop": {
  "Url": "https://localhost:5002",
  "LoginKeys": "../login-keys"
}
```

On the server we set the environment variable, here to a folder that stays when the container is replaced:

```bash
Shop__LoginKeys=/data/login-keys
```

**Keep this folder safe and out of git.** Whoever can read it can log in as any user. If the app cannot use the folder,
it still starts, but nobody can log in. The
[log](logins.md#keep-people-logged-in-after-a-deployment) says why.

## A second server needs the same keys

> **Ada:** As a user, I want to use the shop while one of its servers is down.\
> **Dev:** As a developer, I want to know what changes when I add a second server.

The shop is made for one server so far. If we start it on two, each of them works alone, and we have to look at a few
things:

| Part | What happens with two servers |
| --- | --- |
| `Orders` | each server has its own orders in memory, so we need a database |
| `FolderLoginKeys` | both servers need the same keys, or a user of one is a stranger on the other |
| `RequestLimit` | each server counts by itself, so a user can send twice the number |
| `Cycle` | each server does the work, unless they [take turns](cycles.md#take-turns-on-several-servers) |
| `Jobs` | both may do the same job, unless they [take turns](jobs.md#share-the-jobs-among-several-servers) |

For the keys we use a folder that both servers can reach:

```bash
Shop__LoginKeys=/mnt/shared/login-keys
```

Start [only one server the first time](logins.md#keep-people-logged-in-after-a-deployment), so that both do not
make a key at the same moment.

## A page on another website calls the shop

> **Ada:** As a user, I want the shop to work, wherever its pages come from.\
> **Dev:** As a developer, I want to put my frontend on a server of its own.

Maybe the frontend moves to its own address later, `https://www.shop.example`, and the app stays on
`https://shop.example`. A browser does not show a page the answers of another website, except when that website allows
it. These rules are called CORS. We allow our frontend:

```csharp
new AllowedOrigins("https://www.shop.example")
```

A script on that website can then do everything the logged-in user can do, so only name websites that you trust.

The login cookie works only if both addresses are on the same domain and use HTTPS. The page also has to
[ask the browser to send it](frontend.md#call-the-app-from-another-website).

## OpenAPI describes our routes for other tools

> **Ada:** As a user, I want a page that never asks for something the shop no longer has.\
> **Dev:** As a developer, I want a tool to write the client code of my frontend.

A frontend in TypeScript should know our routes and their data. OpenAPI is a file format for this, and there are tools
that [write the client code](frontend.md#describe-the-routes-with-openapi) from it. We need one more project:

```bash
dotnet add reference \
    ../AspDeck/src/AspDeck.OpenApi/AspDeck.OpenApi.csproj
```

With `using AspDeck.OpenApi;` we can add this ingredient:

```csharp
new OpenApiDescription()
    .WithClosed()
```

Now `/openapi.json` describes our routes, and by `.WithClosed()` those behind a login too. It works only in development,
because strangers should not get a list of everything we have.

## Our own ingredient adds what is missing

> **Ada:** As a user, I do not want another website to show the shop inside its own page and fool me.\
> **Dev:** As a developer, I want to add a piece of ASP.NET that AspDeck does not have.

Sometimes we need something from ASP.NET that AspDeck does not have. Then we write an ingredient. This one tells the
browser that no other website may show our shop inside a frame. We save it as `NoForeignFrames.cs`:

```csharp
public sealed class NoForeignFrames() : IngredientEnvelope(
    new AsIngredient(
        // It runs before the files and the routes.
        Place.BeforeFiles,
        app => app.Use((context, next) =>
        {
            context.Response.Headers.XFrameOptions = "SAMEORIGIN";
            return next(context);
        })
    )
);
```

`IngredientEnvelope` works like `RouteEnvelope`, so in the app we write one short line:

```csharp
new NoForeignFrames()
```

`Place.BeforeFiles` says when it runs, and there are [two more places](middleware.md) to choose from. AspDeck
cannot know the order of two ingredients of our own with the same place. If one has to run first, we put both into a
`JoinedIngredient`.

If such code should run for some routes alone, we put an `Intercepted` around them. In `ShopRoutes` it keeps the orders
out of the cache of a browser:

```csharp
new Closed(
    login,
    new Intercepted(
        (context, next) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return next(context);
        },
        new OrderRoutes(orders)
    )
)
```

The function can also [answer by itself](middleware.md#around-some-routes).

To add only a service of ASP.NET, we do not need a class. A route can then take the service as a parameter:

```csharp
new AsIngredient(builder => builder.Services.AddHttpClient())
```

## The whole app

This is our `Program.cs` now, without the parts that not every app needs:

```csharp
using AspDeck.LoginKey;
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
        new ResponseCompression()
            .AlsoOverHttps(),
        new NoForeignFrames(),
        new StaticFiles(),
        new Routes(
            new ShopRoutes(
                new OpenIdLogin(
                    settings.Section("Login"),
                    new FolderLoginKeys(
                        settings.Value("Shop:LoginKeys")
                    )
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

## Where to Next?

The [README](../README.md#where-to-next) lists the pages for each topic.
