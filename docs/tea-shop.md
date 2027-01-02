# The Tea Shop Grows

This guide continues where the [README](../README.md) ends. We add one thing at a time until the shop runs on a server.
After each change, stop the app with Ctrl+C and start it again.

Each step starts with what two people want from it: Ada, who uses the shop, and Dev, who builds it.

## A route has an answer for each outcome

> **Ada:** As a user, I want to be told if the shop does not have a tea.\
> **Dev:** As a developer, I want the build to fail if I forget an answer.

The products get their own class. If we search for a tea by its number, there are two outcomes: we find it, or there is
no such tea. We write this down in a new file, `Products.cs`, and keep `Product.cs` as it is:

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

We choose the status codes in the route. In `Program.cs` we add `using AspDeck.Http;` and replace the group with the
product routes:

```csharp
new RouteGroup("/products",
    new Get("/", () => products.All()),
    new Get("/{id}")
        .Taking(new RouteValue<int>("id"))
        .Responding(products.Search, new Ok200(), new NotFound404())
)
```

`RouteValue` and the answers are in the namespace `AspDeck.Http`. The second route takes the `id` from the path and
passes it to `Search`. We write `products.Search` without parentheses, because AspDeck calls it for us on each request.

After that we list one answer for each outcome, in the same order as in the `OneOf`. If `Search` returns a `Product`,
`Ok200` sends it. If it returns a `NoSuchProduct`, `NotFound404` sends a 404. If we forget the `NotFound404`, the app
does not compile. [Routes](routes.md#an-answer-for-each-outcome) shows more values and answers.

This is our `Program.cs` now. We also remove the greeting, because we replace it with a real page later:

```csharp
using AspDeck.Http;

var products =
    new Products(
        new Product(1, "Green tea", 4.50m),
        new Product(2, "Earl Grey", 3.90m)
    );
var orders = new Orders();
var settings = new AppSettings();

var app =
    new WebApp(
        new Url("http://localhost:5001"),
        new Routes(
            new RouteGroup("/products",
                new Get("/", () => products.All()),
                new Get("/{id}")
                    .Taking(new RouteValue<int>("id"))
                    .Responding(
                        products.Search,
                        new Ok200(),
                        new NotFound404()
                    )
            ),
            new Closed(
                new BasicAuthLogin(settings.Section("Login")),
                new RouteGroup("/orders",
                    new Get("/", () => orders.All()),
                    new Post("/", (NewOrder order) => orders.Add(order))
                )
            )
        )
    );

await app.RunAsync();
```

## A route knows who is logged in

> **Ada:** As a user, I want to see my own orders, and nobody else should see them.\
> **Dev:** As a developer, I want to save each order together with its owner.

Everyone should see only their own orders. A route can ask for the `User`, just like it asks for an `id`. We change
the group with the order routes:

```csharp
new RouteGroup("/orders",
    new Get("/", (User user) => orders.Of(user)),
    new Post("/", (User user, NewOrder order) =>
        orders.Add(user, order)
    )
)
```

The `User` comes from the login, and the `NewOrder` comes from the JSON of the request. So nobody can order in someone
else's name.

A `User` has an `Id`, a `Name` and an `Email`. The `Id` is a `Guid`. As long as we keep the same login, each person
always has the same `Id`. In `Orders.cs` we save it with the order:

```csharp
public sealed record Order(
    Guid Id, Guid UserId, int ProductId, int Count
);
```

In the class `Orders` we replace the old `Add` with this one, and we add the new method `Of`:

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

Now we order something as Anna, and then we see it in the list:

```bash
$ curl -u anna:i-like-green-tea http://localhost:5001/orders \
    --json '{"productId": 1, "count": 2}'
$ curl -u anna:i-like-green-tea http://localhost:5001/orders
```

There is only one password, so Anna is our only user for now. That changes later, when people log in with their own
account.

Try to move this group out of the `Closed`. The app does not start, and we see why:

```
The route HTTP: GET /orders/ takes a User and is open for everyone.
Put a Closed with a login around it, or leave the User out.
```

## A test checks that the orders stay closed

> **Ada:** As a user, I want my orders to stay private even when the shop gets a new version.\
> **Dev:** As a developer, I want a test to fail if I open the orders by mistake.

We want to be sure that the orders stay closed. The test needs the same app as our visitors, so we move the app into a
class, `TeaShop.cs`. It lists everything the app has, just as `Program.cs` did:

```csharp
using AspDeck.Http;

public sealed class TeaShop(
    ILogin login, Products products, Orders orders
) : IngredientEnvelope(
    new JoinedIngredient(
        new Url("http://localhost:5001"),
        new Routes(
            new RouteGroup("/products",
                new Get("/", () => products.All()),
                new Get("/{id}")
                    .Taking(new RouteValue<int>("id"))
                    .Responding(
                        products.Search,
                        new Ok200(),
                        new NotFound404()
                    )
            ),
            new Closed(
                login,
                new RouteGroup("/orders",
                    new Get("/", (User user) => orders.Of(user)),
                    new Post("/", (User user, NewOrder order) =>
                        orders.Add(user, order)
                    )
                )
            )
        )
    )
);
```

`IngredientEnvelope` is a base class. We give it an ingredient, and then our class is an ingredient too. The
`JoinedIngredient` makes one ingredient out of several. From now on, we add each new part of the app to this list.

`Program.cs` only creates what the shop needs, and starts it:

```csharp
var settings = new AppSettings();

var app =
    new WebApp(
        new TeaShop(
            new BasicAuthLogin(settings.Section("Login")),
            new Products(
                new Product(1, "Green tea", 4.50m),
                new Product(2, "Earl Grey", 3.90m)
            ),
            new Orders()
        )
    );

await app.RunAsync();
```

Next to the folder `TeaShop` we create a test project. We use xUnit here, but any test framework works:

```bash
cd ..
dotnet new xunit -n TeaShop.Tests
dotnet add TeaShop.Tests reference TeaShop/TeaShop.csproj
dotnet add TeaShop.Tests package AspDeck.Testing
```

We put this into `TeaShop.Tests/TeaShopTests.cs`:

```csharp
using System.Net;
using AspDeck.Login;
using AspDeck.Setting;
using AspDeck.Testing;

public sealed class TeaShopTests
{
    private readonly TeaShop shop =
        new(
            new BasicAuthLogin(
                new GivenSettings(
                    ("ClientId", "anna"),
                    ("Secret", "just-for-the-test")
                )
            ),
            new Products(),
            new Orders()
        );

    [Fact]
    public async Task ClosesOrders() =>
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (
                await new HostAnswers(new TestedApp(shop))
                    .Answer("/orders")
            ).Status
        );

    [Fact]
    public async Task ShowsOrdersToUser() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "[]"),
            await new HostAnswers(
                new TestedApp(new TestLogin("ben"), shop)
            ).Answer("/orders")
        );
}
```

`TestedApp` takes the same ingredients as `WebApp`, but it runs in memory and opens no port. `TestLogin` replaces the
login in each `Closed`, so the second test needs no password. The first test has no `TestLogin`, so it calls the app
like a stranger who isn't logged in.

Run the tests, and then go back to the shop project:

```bash
dotnet test TeaShop.Tests
cd TeaShop
```

A test can also [send other requests or look at headers](tests.md).

## A role opens a route to the staff

> **Ada:** As a packer in the shop, I want to see all orders, so I know what to pack.\
> **Dev:** As a developer, I want to see right at the route who may use it.

The people who pack the tea have to see all orders. We give them the role `staff`, and we add a route for them to the
group with the order routes:

```csharp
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
```

`Open` says who may use the routes inside. Here it is every user with the role `staff`. All other users get a 403.

Basic authentication knows nothing about roles, so we add an ingredient that does. We put it into the list of `TeaShop`,
for example after the `Url`:

```csharp
new NamedRole("staff", "anna")
```

If the roles are in a database, we use [`Roles`](logins.md#roles-from-your-own-app) with a function instead. AspDeck calls
it on each request to a route that needs a role. If Anna leaves the team and we take her role away, her next request gets
a 403. For now she still has it:

```bash
$ curl -u anna:i-like-green-tea http://localhost:5001/orders/all
[]
```

In a test we write `new TestLogin("ben", "staff")`.

If one route in the `Closed` should be open for everyone, we put it into an `Open` with an `EveryoneAccess`. We can also
[write our own rule](logins.md#open-routes).

## A new order gets its own address

> **Ada:** As a user, I want to open my new order again, and to be told if it does not exist.\
> **Dev:** As a developer, I want to see at the route which answers it can give.

When somebody creates an order, an app usually answers with a 201 and the address of the order. We need a route for that
address. So we add `using OneOf;` and a record to `Orders.cs`, and a method to the class `Orders`:

```csharp
public sealed record NoSuchOrder(Guid Id);
```

```csharp
public OneOf<Order, NoSuchOrder> Search(User user, Guid id) =>
    Of(user).Any(order => order.Id == id)
        ? Of(user).First(order => order.Id == id)
        : new NoSuchOrder(id);
```

In `TeaShop.cs` we change the `Post` of the orders and add a `Get` after it:

```csharp
new Post("/")
    .Taking(new LoggedInUser(), new JsonBody<NewOrder>())
    .Responding(
        orders.Add,
        // A 201 with the address of the order in the header Location.
        order => TypedResults.Created($"/orders/{order.Id}", order)
    ),
// One order of this user, or a 404.
new Get("/{id}")
    .Taking(new LoggedInUser(), new RouteValue<Guid>("id"))
    .Responding(orders.Search, new Ok200(), new NotFound404()),
```

`LoggedInUser` gives the `User`, and `JsonBody` reads the JSON of the request. We list them in the same order as the
parameters of the method. AspDeck does not know the address of an order, so we write a small function that creates the
201. `TypedResults` is like `Results`, but it also tells the compiler which kind of answer it is.

Order again with `curl -i`, and you see the 201 and the `Location`. If you ask for another user's order, you get a 404
too.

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

We add one more ingredient to `TeaShop`. It sends the files in the folder `wwwroot` to the browser, and their paths
begin with `/`:

```csharp
new StaticFiles("/", "wwwroot")
```

A test runs in the folder of the test project, which has no `wwwroot`. So both tests now name the project that has it,
and the second one keeps its `TestLogin` in front of the `shop`:

```csharp
// WebApplication is in Microsoft.AspNetCore.Builder.
new TestedApp(
    () => WebApplication.CreateBuilder(
        new WebApplicationOptions { ApplicationName = "TeaShop" }
    ),
    shop
)
```

Restart the app and open http://localhost:5001. You should see a list with two teas.

**Everyone can read the files in `wwwroot`, even without a login, so never put a secret there.**

Many frontends draw their own pages in the browser, for example `/cart`. When a user reloads such a page, the app gets a
request for `/cart` and has no route for it. If our frontend works like this, we answer with `index.html`:

```csharp
new FallbackPage("/", "index.html")
```

But then our script also gets this page instead of a 404 if it asks for `/api/prodcts` by mistake. If all our routes
begin with `/api`, we [keep the page away from there](frontend.md#answer-unknown-paths-with-the-page) with
`.Except("/api")`.

## People log in with their own account

> **Ada:** As a user, I want to log in with an account I already have.\
> **Dev:** As a developer, I want to know my users without storing any passwords.

One password for everybody is not enough for a shop. People should log in with an account they already have, for example
from Microsoft. The usual way for this is OpenID Connect:

- Our app sends the user to the login page of a provider, here Microsoft
- The provider checks the password
- The provider sends the user back and tells us who they are

You need an account at a provider to try this. If you don't have one, keep the `BasicAuthLogin` and just read on.

This login needs one more package:

```bash
dotnet add package AspDeck.OpenId
```

In `Program.cs` we add `using AspDeck.OpenId;` and pass the new login to the shop:

```csharp
new TeaShop(
    new OpenIdLogin(settings.Section("Login")),
    new Products(
        new Product(1, "Green tea", 4.50m),
        new Product(2, "Earl Grey", 3.90m)
    ),
    new Orders()
)
```

`TeaShop.cs` gets the same `using`, and its first parameter is now an `OpenIdLogin login`. The login needs four routes,
so we add two groups to our `Routes`:

```csharp
new RouteGroup("/login",
    new Get("/", new LoginAnswer(login)),
    new Post("/callback", new LoginCallbackAnswer(login))
),
new RouteGroup("/logout",
    new Post("/", new LogoutAnswer(login)),
    new Get("/callback", new LogoutCallbackAnswer(login))
)
```

The two callbacks are for the provider, which sends the user back to them. If we forget one of the four routes, the app
doesn't start and shows us the missing line.

The tests need an `OpenIdLogin` too, with values that are made up:

```csharp
new OpenIdLogin(
    new GivenSettings(
        ("Authority", "https://login.example"),
        ("ClientId", "tea-shop"),
        ("Secret", "just-for-the-test")
    )
)
```

We also delete the line with `NamedRole`, because it gives no role to people from a provider. With many providers, people
can choose their own name, and we do not want a stranger who is called `anna` to see all orders. There are two safe ways
to give someone the role:

| Who knows the roles | When a change takes effect |
| --- | --- |
| the provider, which sends them under the name `roles` or [another one](logins.md#log-in-at-a-provider) | after the next login, because they are in the login cookie |
| our app, if we add `Roles` and check the `Id` of the user | at the next request |

We register our app with the provider and get three values for the settings:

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

The provider also asks us where it may send people back to. We enter the addresses `/login/callback` and
`/logout/callback` of our app. They need HTTPS, so we let .NET create a certificate for our machine:

```bash
dotnet dev-certs https --trust
```

Then we change the address in `TeaShop.cs`:

```csharp
new Url("https://localhost:5002")
```

We use `/login` and `/logout` in `index.html`, below the list:

```html
<a href="/login?returnUrl=/">Log in</a>
<form method="post" action="/logout">
    <button>Log out</button>
</form>
```

After the login, a cookie in the browser remembers the user. Open https://localhost:5002/orders, and you see your own
orders. The list is empty at first.

An app can also have [two logins](logins.md#log-in-at-a-provider), for example for customers and staff.

## Another website cannot order for our users

> **Ada:** As a user, I do not want another website to order tea in my name.\
> **Dev:** As a developer, I want my app to be safe even if I don't think of it.

A bad website could try to use the login cookie and send an order for our user. This is called CSRF, and
AspDeck [stops it by itself](logins.md#requests-from-other-websites).

A browser tells us in a header if a request comes from another website. With `curl` we can write this header ourselves.
We try it with `/logout`, because everyone can call this path (`-k` accepts the certificate we created):

```bash
curl -k -i -X POST https://localhost:5002/logout \
    -H "Sec-Fetch-Site: cross-site"
```

We get a 403. The same happens with our orders when a user is logged in. AspDeck checks only `POST`, `PUT`, `PATCH` and
`DELETE`, so a `Get` should never change data.

## A cycle repeats work by itself

> **Ada:** As the owner of the shop, I want to know during the day how many orders we have.\
> **Dev:** As a developer, I want to get this number every ten minutes without writing a second program.

Some work does not start with a request, for example cleaning up old data. A `Cycle` does such work again and again.
Here we only print the number of orders every ten minutes:

```csharp
new Cycle("count orders", TimeSpan.FromMinutes(10))
    .Doing(() =>
        Console.WriteLine($"{orders.All().Length} orders")
    )
```

The work runs for the first time right after the app starts. After each run, the app waits ten minutes. If the work
throws an exception, we find it in the log, and the next run still happens. Be careful if the work sends emails. It runs
again each time the app starts, and that includes every new version. [Long work](cycles.md) should stop when the app
stops.

## A job survives a restart

> **Ada:** As a user, I want to get an email about my order, even if the shop restarts right after it.\
> **Dev:** As a developer, I want to store the email together with the order, so I never have one without the other.

We can send the email for an order after the request is done. If the shop has a database, it can store the order
together with a job for the email. `Jobs` then does each waiting job, even after a restart:

```csharp
new Jobs<Mail>("mails", mails)
    .Doing(mail => smtp.Send(mail))
```

We write `mails` and `smtp` ourselves. The page about [jobs](jobs.md) shows the table behind `mails`. After a crash a
job can run twice, so a customer may get the same email again.

## An error shows no details to the user

> **Ada:** As a user, I want a clear answer if something fails.\
> **Dev:** As a developer, I want to read the error in the log, but nobody else should see it.

If a route throws an exception, the caller gets a 500 without any details, and we find the exception in the log. We
don't need an ingredient for this. If we want our own text, we add an `OnError`:

```csharp
new OnError(exception =>
    Results.Text("Sorry, please try again.", statusCode: 500)
)
```

The exception is still in the log. ASP.NET writes the log to the console and a few other places. If we add a `Log`, we
[choose the places](errors-and-logs.md#where-the-log-goes) ourselves, and the app writes only to those.

## The shop moves to a server

> **Ada:** As a user, I want to open the shop on my phone, at home and on the train.\
> **Dev:** As a developer, I want to put the app on a server without changing the code.

Let's say there is nginx on our server. It takes the requests from the internet over HTTPS and passes them on to our app
over HTTP. This is called a reverse proxy. The address of the app is different there, so we move it into the settings.

For our machine we add this to `appsettings.json` and leave the rest of the file as it is:

```json
"Shop": {
  "Url": "https://localhost:5002"
}
```

`TeaShop` gets the address as a new first parameter, `string url`, and uses it in its list:

```csharp
new Url(url)
```

In `Program.cs` we pass `settings.Value("Shop:Url")` to it. The tests pass `"https://localhost"`.

On the server we use environment variables:

| Variable | Value |
| --- | --- |
| `Shop__Url` | `http://localhost:5001` |
| `Login__Authority`, `Login__ClientId`, `Login__Secret` | the three values from the provider |

The provider also needs the two callback addresses with our real domain, such as `https://shop.example/login/callback`.
The next steps add what a shop on the internet needs, one ingredient at a time.

## The app behind nginx knows its visitor

> **Ada:** As a user, I want to come back to the shop after I log in.\
> **Dev:** As a developer, I want my app to work behind nginx the same way it does on my machine.

The app gets all its requests from nginx. So it sees the address of nginx, and it sees HTTP. The visitor really has
another address and uses HTTPS. The login needs these real values. Without them, the app gives the provider a wrong
address for the way back.

```csharp
// nginx runs on the same machine.
new ReverseProxy("127.0.0.1")
```

nginx can send us the real values if we put [a few lines](production.md#behind-a-proxy) into its configuration. But
anyone can send such values. So we tell the app the address of our proxy, and it trusts only that one.

We also set the environment variable `AllowedHosts` to our domain:

```bash
AllowedHosts=shop.example
```

Without it, someone could send a request with a wrong domain, and the app would use that domain in links and in the
login.

## Every page loads over HTTPS

> **Ada:** As a user, I do not want other people in my network to read my orders.\
> **Dev:** As a developer, I want every visitor to use HTTPS, even if they click on an old link.

Old links and typed addresses often begin with `http://`. One ingredient takes care of them:

```csharp
new Https()
```

If visitors come over HTTP, it sends them to the same page with HTTPS. The browser then uses only HTTPS for the next 30
days. Do not use it behind a proxy without the `ReverseProxy`, or it [redirects forever](production.md#https).

Our tests also have to use HTTPS now, so they ask for `https://localhost/orders` instead of `/orders`.

## A health check shows if the app still works

> **Ada:** As a user, I want the shop back soon if it hangs.\
> **Dev:** As a developer, I want the server to notice this and restart the app.

An app can hang and still look like it is running. So we give the server a route where it can check, next to the other
routes in `TeaShop`:

```csharp
new Get("/health", () => "ok")
    // The system may ask over HTTP,
    .Unredirected()
    // and as often as it wants.
    .Unlimited()
```

The app now sends a 200 at `/health`. If the system that runs our app gets no answer there, it can restart the app. We can
also [check something there](production.md#health-checks), for example the disk, and send a 503 if it is full.

| What to know | Why |
| --- | --- |
| do not check the database there | many systems restart the app after a 503, and a restart would not help the database |
| a check has to be fast | everyone can call `/health`, because the route is outside of the `Closed` |
| the system has to use a host name from `AllowedHosts` | with any other name it gets a 400 |

## A limit stops a caller who asks too often

> **Ada:** As a user, I want the shop to stay fast, even when someone else runs a script against it.\
> **Dev:** As a developer, I want to decide how many requests one user can send.

A script can send thousands of requests in a minute, and then the shop gets slow for everyone. We set a limit:

```csharp
// Each user can send 100 requests per minute.
new RequestLimit(100, TimeSpan.FromMinutes(1))
```

After that, the user gets a 429 until the minute is over. On routes without a login, the app counts the requests of each
IP address. There are two things we should know about this:

| Situation | What happens |
| --- | --- |
| many people share one address, for example in a big office | when the address has no requests left, everyone there has to wait, even users with a login. So don't make the number too small |
| the app is behind nginx, and we forget the `ReverseProxy` | all visitors have the address of nginx and share one limit |

The page about [production](production.md#limit-requests) lists which requests count.

## Compression makes pages load faster

> **Ada:** As a user, I want the shop to open quickly on my phone, even on a slow connection.\
> **Dev:** As a developer, I want to send smaller answers without changing my routes.

One ingredient makes text and JSON smaller. By default it does not compress anything over HTTPS, so we turn that on too:

```csharp
new ResponseCompression()
    .AlsoOverHttps()
```

| File | Size | Size with compression |
| --- | --- | --- |
| a script | 83 KB | 27 KB |
| the JSON of 250 orders | 31 KB | 9 KB |

Over HTTPS there is one risk, an attack called BREACH. Some answers contain a secret and also repeat text from the
request. An attacker can then guess the secret from the size of the answer. We put such a route into an `Uncompressed`:

```csharp
new Uncompressed(
    new Get("/search", (string word) => $"We looked for {word}")
)
```

The app then sends the answers of this route without compression. The page about [production](production.md#compression)
shows how the attack works.

## People stay logged in after an update

> **Ada:** As a user, I want to stay logged in when the shop gets a new version.\
> **Dev:** As a developer, I want to update the shop at any time of the day.

ASP.NET encrypts the login cookie with a key and saves this key on the machine. In a container we lose the key with each
new version, and all users have to log in again. So we choose a folder for the keys ourselves.

We add `using AspDeck.LoginKey;` to `Program.cs` and change the login:

```csharp
new OpenIdLogin(
    settings.Section("Login"),
    new FolderLoginKeys(settings.Value("Shop:LoginKeys"))
)
```

For our machine we put the folder into `appsettings.json`:

```json
"Shop": {
  "Url": "https://localhost:5002",
  "LoginKeys": "../login-keys"
}
```

On the server we set an environment variable. We use a folder that is still there after the container is replaced:

```bash
Shop__LoginKeys=/data/login-keys
```

**Keep this folder safe and out of git.** Whoever can read it can log in as any user. If the app cannot use the folder,
it still starts, but nobody can log in. The [log](logins.md#keep-people-logged-in-after-a-deployment) tells you why.

## A second server needs the same keys

> **Ada:** As a user, I want to use the shop while one of its servers is down.\
> **Dev:** As a developer, I want to know what changes when I add a second server.

So far, we built the shop for one server. If we start it on two, they know nothing about each other. We have to look at
a few things:

| Part | What happens with two servers |
| --- | --- |
| `Orders` | each server has its own orders in memory, so we need a database |
| `FolderLoginKeys` | both servers need the same keys. Otherwise a user who logs in on one server is a stranger on the other |
| `RequestLimit` | each server counts for itself, so a user can send twice as many requests |
| `Cycle` | each server does the work, unless they [take turns](cycles.md#take-turns-on-several-servers) |
| `Jobs` | both servers may do the same job, unless they [take turns](jobs.md#share-the-jobs-among-several-servers) |

For the keys we use a folder that both servers can reach:

```bash
Shop__LoginKeys=/mnt/shared/login-keys
```

Start [only one server the first time](logins.md#keep-people-logged-in-after-a-deployment), so that the two don't create
a key at the same moment.

## A page on another website calls the shop

> **Ada:** As a user, I want the shop to work, no matter which server its pages come from.\
> **Dev:** As a developer, I want to put my frontend on its own server.

Maybe the frontend moves to its own address later, `https://www.shop.example`, and the app stays on
`https://shop.example`. By default, a browser does not let a page read answers from another website. The other website
has to allow it. These rules are called CORS. We allow our frontend:

```csharp
new AllowedOrigins("https://www.shop.example")
```

A script on that website can then do everything the logged-in user can do, so only add websites that you trust.

The login cookie works only if both addresses are on the same domain and use HTTPS. The page also has to
[ask the browser to send it](frontend.md#call-the-app-from-another-website).

## OpenAPI describes our routes for other tools

> **Ada:** As a user, I want a page that never asks the shop for something it no longer has.\
> **Dev:** As a developer, I want a tool to write the client code of my frontend.

A frontend in TypeScript should know our routes and their data. OpenAPI is a file format for this, and there are tools
that [write the client code](frontend.md#describe-the-routes-with-openapi) from it. We need one more package:

```bash
dotnet add package AspDeck.OpenApi
```

With `using AspDeck.OpenApi;` we can add this ingredient:

```csharp
new OpenApiDescription()
    .WithClosed()
```

Now `/openapi.json` describes our routes. With `.WithClosed()` it also describes the routes behind a login. It works
only in development, because strangers should not get a list of everything we have.

## Our own ingredient adds what is missing

> **Ada:** As a user, I do not want another website to show the shop inside its own page and fool me.\
> **Dev:** As a developer, I want to use a part of ASP.NET that AspDeck does not have.

Sometimes we need something from ASP.NET that AspDeck does not have. Then we write our own ingredient. This one tells
the browser that no other website may show our shop inside a frame. We save it as `NoForeignFrames.cs`:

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

In the app we write one short line:

```csharp
new NoForeignFrames()
```

`Place.BeforeFiles` says when it runs, and there are [two more places](middleware.md) to choose from. If two of our
ingredients have the same place, AspDeck does not promise which one runs first. If the order matters, we put both into a
`JoinedIngredient`, and they run in the order we list them.

If such code should run only for some routes, we put an `Intercepted` around them. We use it to tell the browser that it
must not store the orders in its cache:

```csharp
new Closed(
    login,
    new Intercepted(
        (context, next) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return next(context);
        },
        new RouteGroup("/orders",
            // The same routes as before.
            …
        )
    )
)
```

The function can also [send an answer itself](middleware.md#middleware-around-some-routes), and then the route does not run.

If we only want to add a service of ASP.NET, we don't need a class. After this line, a route can take the service as a
parameter:

```csharp
new AsIngredient(builder => builder.Services.AddHttpClient())
```

## The whole app

This is our `TeaShop.cs` now, without the parts that not every app needs:

```csharp
using AspDeck.Http;
using AspDeck.OpenId;

public sealed class TeaShop(
    string url, OpenIdLogin login, Products products, Orders orders
) : IngredientEnvelope(
    new JoinedIngredient(
        new Url(url),
        new ReverseProxy("127.0.0.1"),
        new Https(),
        new RequestLimit(100, TimeSpan.FromMinutes(1)),
        new ResponseCompression()
            .AlsoOverHttps(),
        new NoForeignFrames(),
        new StaticFiles("/", "wwwroot"),
        new Routes(
            new Get("/health", () => "ok")
                .Unredirected()
                .Unlimited(),
            new RouteGroup("/login",
                new Get("/", new LoginAnswer(login)),
                new Post("/callback", new LoginCallbackAnswer(login))
            ),
            new RouteGroup("/logout",
                new Post("/", new LogoutAnswer(login)),
                new Get("/callback", new LogoutCallbackAnswer(login))
            ),
            new RouteGroup("/products",
                new Get("/", () => products.All()),
                new Get("/{id}")
                    .Taking(new RouteValue<int>("id"))
                    .Responding(
                        products.Search,
                        new Ok200(),
                        new NotFound404()
                    )
            ),
            new Closed(
                login,
                new RouteGroup("/orders",
                    new Get("/", (User user) => orders.Of(user)),
                    new Post("/")
                        .Taking(
                            new LoggedInUser(),
                            new JsonBody<NewOrder>()
                        ).Responding(
                            orders.Add,
                            order => TypedResults.Created(
                                $"/orders/{order.Id}", order
                            )
                        ),
                    new Get("/{id}")
                        .Taking(
                            new LoggedInUser(),
                            new RouteValue<Guid>("id")
                        ).Responding(
                            orders.Search,
                            new Ok200(),
                            new NotFound404()
                        ),
                    new Open(
                        new RoleAccess("staff"),
                        new Get("/all", () => orders.All())
                    )
                )
            )
        ),
        new Cycle("count orders", TimeSpan.FromMinutes(10))
            .Doing(() =>
                Console.WriteLine($"{orders.All().Length} orders")
            ),
        new OnError(exception =>
            Results.Text("Sorry, please try again.", statusCode: 500)
        )
    )
);
```

And this is `Program.cs`:

```csharp
using AspDeck.LoginKey;
using AspDeck.OpenId;

var settings = new AppSettings();

var app =
    new WebApp(
        new TeaShop(
            settings.Value("Shop:Url"),
            new OpenIdLogin(
                settings.Section("Login"),
                new FolderLoginKeys(settings.Value("Shop:LoginKeys"))
            ),
            new Products(
                new Product(1, "Green tea", 4.50m),
                new Product(2, "Earl Grey", 3.90m)
            ),
            new Orders()
        )
    );

await app.RunAsync();
```

When the shop grows, we add more groups, cycles and settings to the list in `TeaShop`. We don't hide them in classes, so
everyone still sees at a glance what the app does and who may use it.

## Where to Next?

The [README](../README.md#where-to-next) lists the pages for each topic.
