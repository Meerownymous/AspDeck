# The example shop

This page shows you around [examples/Shop](../examples/Shop/Program.cs), a small app that uses many ingredients of
AspDeck. It keeps its data in memory, so everything is gone after a restart.

The guide [The Tea Shop Grows](tea-shop.md) builds another shop, one step at a time.

## Start it

> **Ada:** As a user, I want to buy tea.\
> **Dev:** As a developer, I want to see the parts of AspDeck work together before I build with them.

```bash
git clone https://github.com/Meerownymous/AspDeck.git
cd AspDeck
dotnet run --project examples/Shop
```

Open http://localhost:5002, and you see two teas. When you order for the first time, the browser asks for a name and a
password:

| Name | Password | What they may do |
| --- | --- | --- |
| `ada` | `example-only` | order tea and see their own orders |
| `admin` | `example-only` | the same, and also change how many pieces fit on the shelf |

The browser remembers the password until you close it. If you want to use both logins at the same time, log in as
`admin` in a private window.

**These passwords are made for this example.** They are in `appsettings.Development.json`, which is only read in
development. In production, the shop doesn't start until you set your own passwords.

## What happens

- When you order, the shop takes the pieces from the shelf and writes an email. You see the email in the console within
  a second.
- Every minute, the shop refills the shelf up to the size that the admin chose.
- If you order more pieces than there are on the shelf, the shop refuses the order.

## Find each part

| What you want to see | Where it is |
| --- | --- |
| how the page, the files, the routes and the protection of the app fit together | `TeaShop` in [Program.cs](../examples/Shop/Program.cs) |
| a route that returns a list | `/products` in the same class |
| routes for the logged-in user, with an answer for each outcome and the address of a new order | [OrderRoutes.cs](../examples/Shop/OrderRoutes.cs) |
| routes that only users with a certain role can use | [ShelfSizeRoutes.cs](../examples/Shop/ShelfSizeRoutes.cs), in the `Open` of `TeaShop` |
| [two logins for the same routes](logins.md#several-logins-for-the-same-routes) | the `JoinedLogin` in `TeaShop` |
| middleware around some routes | [UnstoredRoutes.cs](../examples/Shop/UnstoredRoutes.cs) |
| a [cycle](cycles.md) | [ShelfRefill.cs](../examples/Shop/ShelfRefill.cs) |
| [jobs](jobs.md) with retries | [MailDelivery.cs](../examples/Shop/MailDelivery.cs) |
| where these jobs are stored | [RamMailBacklog.cs](../examples/Shop/RamMailBacklog.cs) |
| tests for all of this, which don't need a port | [Shop.Tests](../examples/Shop.Tests/TeaShopTests.cs) |

## What it leaves out

You find every part of AspDeck in the [reference](reference.md). These are the larger ones that the shop doesn't use:

| Part | Why |
| --- | --- |
| [`OpenIdLogin`](logins.md#log-in-at-a-provider) and its login keys | you would need an account at a provider |
| [`Https`, `ReverseProxy`](production.md) | you would need a certificate or a proxy |
| [`AllowedOrigins`](frontend.md#call-the-app-from-another-website) | the page comes from the shop itself |
| [`FallbackPage`](frontend.md#answer-unknown-paths-with-the-page) | the shop has only one page |
| [`Log`, `RedactedLog`](errors-and-logs.md) | on your own computer, the console output of ASP.NET is enough |
| [`ITurns`](cycles.md#take-turns-on-several-servers) | the shop runs on one server |
