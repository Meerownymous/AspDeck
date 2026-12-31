# Errors and logs

This page explains what happens when something fails. The [tea shop guide](tea-shop.md#an-error-shows-no-details-to-the-user) has the short version.

## Answers to an exception

Every app has this [built in](adr/0009-an-app-has-protection-built-in.md): if a route or middleware throws, the app
logs the exception and returns 500:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.6.1",
  "title": "An error occurred while processing your request.",
  "status": 500
}
```

If ASP.NET refuses a body, for example because it is [too large](files.md#take-an-upload-as-a-stream), the client gets the
status for it, here 413.

If you want a different answer, add an `OnError`. Its function gets the exception and returns the answer. The app still
logs the exception:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    new Routes(
        new Get(
            "/orders",
            string () => throw new TimeoutException()
        )
    ),
    // The user sees this text, with status 503.
    new OnError(exception =>
        Results.Text("Please try again.", statusCode: 503)
    )
)
```

`Results` comes from `Microsoft.AspNetCore.Http`. If your own answer throws too, the app returns the built-in one.
An app with two `OnError` [doesn't start](adr/0002-an-app-put-together-wrong-does-not-start.md).

## Features

> **Ada:** As a user, I want somebody to notice when the app has a problem.\
> **Dev:** As a developer, I want a quiet log on my own machine and a loud one in production.

A feature is a small change to an ingredient. You can give `OnError` features after its answer. If the built-in answer is
fine, you only give it the features:

```csharp
new OnError(
    // On your own machine, exceptions stay out of the log.
    new NoLogging()
        .InDevelopment(),
    // In production, each exception is critical.
    new Logging(LogLevel.Critical)
        .InProduction()
)
```

`InDevelopment()` and `InProduction()` limit a feature to one environment. For any other environment, use `In("Staging")`
with its name. Without a feature, `OnError` logs each exception as an error. If two of these features apply in the same
environment, the app [doesn't start](adr/0012-a-feature-changes-an-ingredient.md).

Features are in `AspDeck.Feature`, and `LogLevel` comes from `Microsoft.Extensions.Logging`.

## Where the log goes

> **Ada:** As a user, I want the app to be back soon after it failed.\
> **Dev:** As a developer, I want to find the reason for a failure in the place where I look first.

A target is a place that the log is written to, such as the console. You give `Log` each target as a feature, so you can
choose different targets for each environment:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    new Routes(new Get("/hello", () => "Hello!")),
    new Log(
        // The app writes to the console in every environment.
        new ConsoleTarget(),
        // In development, an attached debugger gets the log too.
        new ProviderTarget(() => new DebugLoggerProvider())
            .InDevelopment()
    )
)
```

Your targets [replace those of ASP.NET](adr/0014-a-log-goes-to-named-targets.md). An app without a `Log` keeps the ones
from ASP.NET. With or without a `Log`, you always find out if the log stops working:

| What goes wrong | What you see |
| --- | --- |
| no target writes in this environment | the app doesn't start, and the exception tells you the environment |
| a `LogLevel` of `None` turns the log off | the app starts and prints a warning to the error output |
| the app doesn't start | every working target gets the reason |
| the log fails too | the error output shows both reasons |

If you read a setting before the app exists and that fails, the error doesn't reach any log. Pass a function, and the app
reads the setting itself:

```csharp
new Url(() => settings.Value("Shop:Url"))
```

If your app runs on Azure App Service, add the `AzureTarget` from the package `AspDeck.Azure`. The package comes with version
0.7.0. Until then, you can [take the code from GitHub](../README.md#starting-from-scratch):

```csharp
new Log(
    // You also see the log on your own machine.
    new ConsoleTarget(),
    // The log stream of Azure reads the files written here.
    new AzureTarget()
)
```

`AzureTarget` only writes on Azure, and only after you turn on "Application logging" there. Anywhere else, the app
[doesn't start](adr/0015-a-log-for-azure-names-the-console-beside-it.md) unless you add the console as well. An app on
Azure takes two seconds longer to stop, so that its last lines reach the log.

| Target | Where it writes |
| --- | --- |
| `ConsoleTarget` | the console |
| `AzureTarget` | the files and blobs of Azure App Service |
| `ProviderTarget` | any `ILoggerProvider` of .NET, such as `DebugLoggerProvider` from `Microsoft.Extensions.Logging.Debug` |

## Personal data stays out of the log

> **Ada:** As a user, I don't want anybody to read in a log what I ordered.\
> **Dev:** As a developer, I want a log that I can show to others.

ASP.NET logs the path and the query of each request, and some lines of AspDeck have an IP address or a user. A
`RedactedLog` keeps all of that out of every target. Your own lines may have personal data too, such as a whole customer.
You choose which fields the log may show:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    new Routes(new Get("/hello", () => "Hello!")),
    new RedactedLog()
        // The log only shows the id of a customer.
        .Showing<Customer>(customer => new { customer.Id })
)
```

A line with `{Customer}` then ends in `{ Id = 7 }`. If you add a field to the customer later, it stays hidden until you
list it here. `Showing` also works for a customer in a list or in a scope, and for a class that inherits from it. If you
only want this in one environment, use the constructor:

```csharp
new RedactedLog(
    new ShownFields<Customer>(customer => new { customer.Id })
        .InProduction()
)
```

| Line | What the log shows |
| --- | --- |
| from ASP.NET or an `HttpClient`, with a path, a query or an address | nothing |
| from ASP.NET or an `HttpClient`, with another value that may come from a request | the line, with `[redacted]` in place of the value |
| from ASP.NET, with a method of the HTTP standard, a status or the pattern of a route | the whole line |
| from `RequestCheck` | method and pattern of the route: `The app refused POST /orders/{id} of another website.` |
| from `RequestLimit` | the kind of caller: `One user has used up its limit and gets 429 for the next 60 seconds.` |
| your own, with a value that you listed with `Showing` | the fields you chose, or `[redacted]` if the function throws |
| your own, with any other value | the whole line |

**Some personal data still gets through.** The log can't recognize it, so check these cases yourself:

| What gets through | Example | What helps |
| --- | --- | --- |
| a single text | `log.LogInformation("Mail to {Mail}", customer.Mail)` | log the customer, or only the id |
| a text that you put together yourself | `log.LogInformation($"Order of {customer}")` | use a pattern with `{Customer}` |
| a value inside another one | an `Order` with a `Customer`, a map, a list in a list | add `.Showing<Order>(…)` |
| the text of an exception | `throw new InvalidOperationException($"No tea for {customer}")`, or an exception of ASP.NET with a value from the request | put an id into the exception |
| an id that the caller sends, if the app uses old settings | `TraceId` with the propagator from before .NET 10 | use the standard propagator |
| the fields of an object that a library takes apart | `[LogProperties] Customer customer` | pass the customer as a value of the pattern |
| a line from another library | the SQL of a database | change the settings of that library |
| the reason why your own login fails | `AuthenticateResult.Fail($"{name} is unknown")` | give a reason without the name |
| a line that doesn't go through the log of the app | a logger from `LoggerFactory.Create` or from a service provider that you build yourself, `Console.WriteLine` | use the `ILogger` of the app |
| a scope that you push directly to an `IExternalScopeProvider` | `scopes.Push(customer)` | use `BeginScope` of the `ILogger` |
| what ASP.NET writes to its own files | `AddW3CLogging` | leave it out |
| the bytes of a connection, if you give its log a name | `UseConnectionLogging("wire")` | call `UseConnectionLogging()`, and the log has no bytes |

You can read the reasons in [the decision](adr/0040-a-log-names-what-it-shows.md).
