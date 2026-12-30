# The example shop

This page leads through [examples/Shop](../examples/Shop/Program.cs), a small app with many ingredients of AspDeck. It
keeps its data in memory, so a restart empties it.

The guide [The Tea Shop Grows](tea-shop.md) builds another shop, one step at a time.

## Start it

> **Ada:** As a user, I want to buy tea.\
> **Dev:** As a developer, I want to see the parts of AspDeck work together before I build with them.

```bash
git clone https://github.com/Meerownymous/AspDeck.git
cd AspDeck
dotnet run --project examples/Shop
```

We open http://localhost:5002 and see two teas. The browser asks for a name and a password at the first order:

| Name | Password | What they may do |
| --- | --- | --- |
| `ada` | `example-only` | order, and see their own orders |
| `admin` | `example-only` | the same, and change how many pieces a full shelf has |

A browser keeps the password until we close it. We log in as `admin` in a private window, to have both at once.

**These passwords are made for this example.** They are in `appsettings.Development.json`, so the shop does not start
in production without its own.

## What happens

- An order takes pieces from the shelf and leaves a mail. The console shows the mail a second later at most.
- A refill comes every minute, up to the size that the admin chose.
- The shop refuses an order for more pieces than the shelf has.

## Find each part

| We want to see | Where it is |
| --- | --- |
| the page, files and routes side by side, the protection of the app | `TeaShop` in [Program.cs](../examples/Shop/Program.cs) |
| a route that hands on a list | `/products` in the same class |
| routes for the logged-in user, with an answer for each outcome and the address of a new order | [OrderRoutes.cs](../examples/Shop/OrderRoutes.cs) |
| routes for a role | [ShelfSizeRoutes.cs](../examples/Shop/ShelfSizeRoutes.cs), in the `Open` of `TeaShop` |
| [two logins for the same routes](logins.md#several-logins-for-the-same-routes) | the `JoinedLogin` in `TeaShop` |
| middleware around some routes | [UnstoredRoutes.cs](../examples/Shop/UnstoredRoutes.cs) |
| a [cycle](cycles.md) | [ShelfRefill.cs](../examples/Shop/ShelfRefill.cs) |
| [jobs](jobs.md) with retries | [MailDelivery.cs](../examples/Shop/MailDelivery.cs) |
| the storage of its jobs | [RamMailBacklog.cs](../examples/Shop/RamMailBacklog.cs) |
| tests of all this without a port | [Shop.Tests](../examples/Shop.Tests/TeaShopTests.cs) |

## What it leaves out

The [reference](reference.md) has every part. These are the larger ones that the shop does without:

| Part | Why |
| --- | --- |
| [`OpenIdLogin`](logins.md#log-in-at-a-provider) and its login keys | it needs an account at a provider |
| [`Https`, `ReverseProxy`](production.md) | they need a certificate or a proxy |
| [`AllowedOrigins`](frontend.md#call-the-app-from-another-website) | the page comes from the shop itself |
| [`FallbackPage`](frontend.md#answer-unknown-paths-with-the-page) | the shop has one page |
| [`Log`, `RedactedLog`](errors-and-logs.md) | the console of ASP.NET is enough at our own desk |
| [`WithTurns`](cycles.md#take-turns-on-several-servers) | the shop runs on one server |
