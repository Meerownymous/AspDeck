# AspDeck.Azure

AspDeck.Azure adds `AzureTarget` to [AspDeck](https://www.nuget.org/packages/AspDeck). It writes the log of an app to the
files and blobs of Azure App Service. It needs .NET 10.

```bash
dotnet add package AspDeck.Azure
```

## A whole app

```csharp
using AspDeck;
using AspDeck.Azure;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Route;
using Microsoft.Extensions.Hosting;

await new WebApp(
    new Url("http://localhost:5001"),
    new Log(
        // The console has the log everywhere.
        new ConsoleTarget(),
        // Azure App Service has it too.
        new AzureTarget()
    ),
    new Routes(
        new Get("/hello", () => "Hello!")
    )
).RunAsync();
```

## Parts

| Want | Code |
| --- | --- |
| Azure in production alone | `new Log(new ConsoleTarget(), new AzureTarget().InProduction())` |
| Azure in an environment of your own | `new Log(new ConsoleTarget(), new AzureTarget().In("Staging"))` |
| a log without personal data of a request | `new RedactedLog()`, beside the `Log` |

`ConsoleTarget` is in `AspDeck.Feature`, `Log` and `RedactedLog` in `AspDeck.Ingredient`.

## Rules

- `AzureTarget` writes on Azure App Service alone, once "Application logging" is on there.
- Name a `ConsoleTarget` beside it. Without a target that writes in its environment, an app does not start.
- A `Log` replaces the targets of ASP.NET, so name each one you want.
- An app on Azure takes two seconds longer to stop, so its last lines arrive.
- The log stream may show a line twice, from the console and from the file.
- The address of the proxy of App Service is unknown, so an app with `Https` adds `new UncheckedReverseProxy()`.
- Levels come from the settings of ASP.NET: `Logging:LogLevel:Default`.

## Links

- [Where the log goes](https://github.com/Meerownymous/AspDeck/blob/main/docs/errors-and-logs.md#where-the-log-goes)
- [Personal data stays out of the log](https://github.com/Meerownymous/AspDeck/blob/main/docs/errors-and-logs.md#personal-data-stays-out-of-the-log)
- [Reference of all classes](https://github.com/Meerownymous/AspDeck/blob/main/docs/reference.md)
