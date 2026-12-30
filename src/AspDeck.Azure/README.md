# AspDeck.Azure

AspDeck.Azure adds `AzureTarget` to [AspDeck](https://www.nuget.org/packages/AspDeck). It writes the log of your app to the
files and blobs of Azure App Service. The package needs .NET 10.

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
        // The log goes to the console everywhere.
        new ConsoleTarget(),
        // On Azure App Service, it goes to Azure too.
        new AzureTarget()
    ),
    new Routes(
        new Get("/hello", () => "Hello!")
    )
).RunAsync();
```

## Parts

| You want | Code |
| --- | --- |
| to write to Azure only in production | `new Log(new ConsoleTarget(), new AzureTarget().InProduction())` |
| to write to Azure only in your own environment | `new Log(new ConsoleTarget(), new AzureTarget().In("Staging"))` |
| to keep the personal data of a request out of the log | `new RedactedLog()`, in addition to the `Log` |

`ConsoleTarget` is in `AspDeck.Feature`. `Log` and `RedactedLog` are in `AspDeck.Ingredient`.

## Rules

- `AzureTarget` only writes on Azure App Service, and only if you turn on "Application logging" there.
- Always add a `ConsoleTarget` too. If no target writes in the current environment, the app doesn't start.
- A `Log` replaces the targets of ASP.NET, so list every target you want.
- On Azure, the app takes two seconds longer to stop. This gives the last lines of the log time to arrive.
- The log stream may show a line twice, because it reads both the console and the file.
- App Service puts a proxy in front of your app, and you can't know its address. If your app has `Https`, add
  `new UncheckedReverseProxy()` too.
- You set the log level in the settings of ASP.NET: `Logging:LogLevel:Default`.

## Links

- [Where the log goes](https://github.com/Meerownymous/AspDeck/blob/main/docs/errors-and-logs.md#where-the-log-goes)
- [Personal data stays out of the log](https://github.com/Meerownymous/AspDeck/blob/main/docs/errors-and-logs.md#personal-data-stays-out-of-the-log)
- [Reference of all classes](https://github.com/Meerownymous/AspDeck/blob/main/docs/reference.md)
