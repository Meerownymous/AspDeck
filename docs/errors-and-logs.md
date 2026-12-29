# Errors and logs

This page says what happens if something fails. The [README](../README.md#an-error-shows-no-details-to-the-user) has the short form.

## Answers to an exception

An app has this [built in](adr/0009-an-app-has-protection-built-in.md). If a route or middleware throws, the app
logs the exception and answers 500:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.6.1",
  "title": "An error occurred while processing your request.",
  "status": 500
}
```

If we want another answer, we add an `OnError`. It makes an answer of the exception, and the log stays:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    new Routes(
        new Get(
            "/orders",
            string () => throw new TimeoutException()
        )
    ),
    // The user reads this text, with status 503.
    new OnError(exception =>
        Results.Text("Please try again.", statusCode: 503)
    )
)
```

`Results` comes from `Microsoft.AspNetCore.Http`. If our own answer throws too, the built-in one steps in.
An app with two `OnError` [does not start](adr/0002-an-app-put-together-wrong-does-not-start.md).

## Features

> **Ada:** As a user, I want an app that people keep an eye on.\
> **Dev:** As a developer, I want a quiet log at my desk and a loud one in production.

A feature is a small change to an ingredient. `OnError` takes features behind its answer, or alone if the built-in
answer is fine:

```csharp
new OnError(
    // At our own desk the log stays quiet.
    new NoLogging()
        .InDevelopment(),
    // In production each exception is critical.
    new Logging(LogLevel.Critical)
        .InProduction()
)
```

`InDevelopment()` and `InProduction()` keep a feature to one environment, and `In("Staging")` names any other. Without a
feature `OnError` logs as an error. If two such features hold in one environment, the app
[does not start](adr/0012-a-feature-changes-an-ingredient.md).

Features live in `AspDeck.Feature`, and `LogLevel` comes from `Microsoft.Extensions.Logging`.

## Where the log goes

> **Ada:** As a user, I want an app back soon after it failed.\
> **Dev:** As a developer, I want to read why it failed, where I look for it.

A target is where the lines of a log go. `Log` takes each one as a feature, so an environment may have its own:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    new Routes(new Get("/hello", () => "Hello!")),
    new Log(
        // The console has the log everywhere.
        new ConsoleTarget(),
        // At our own desk an attached debugger has it too.
        new ProviderTarget(() => new DebugLoggerProvider())
            .InDevelopment()
    )
)
```

The targets we name [replace those of ASP.NET](adr/0014-a-log-goes-to-named-targets.md), and an app without a
`Log` keeps them. A log never falls silent unnoticed, with or without a `Log`:

| What goes wrong | What we see |
| --- | --- |
| no target writes in the environment | the app does not start, and the exception names the environment |
| a `LogLevel` of `None` turns the log off | the app starts, with a warning on the error output |
| the app does not start | each working target has the reason |
| the log fails too | the error output has both reasons |

A setting we read ahead of the app reaches no log. A function reads it inside the app:

```csharp
new Url(() => settings.Value("Shop:Url"))
```

An app on Azure App Service adds the `AzureTarget` of the package `AspDeck.Azure`, which comes with version
0.7.0. Until then we [take the code from GitHub](../README.md#install):

```csharp
new Log(
    // The console has the log at our own desk too.
    new ConsoleTarget(),
    // The files behind the log stream of Azure have it as well.
    new AzureTarget()
)
```

`AzureTarget` writes on Azure alone, once we turn on "Application logging" there. Without the console beside it the app
[does not start](adr/0015-a-log-for-azure-names-the-console-beside-it.md) elsewhere. An app on Azure takes two
seconds longer to stop, so its last lines arrive.

| Target | Where it writes |
| --- | --- |
| `ConsoleTarget` | the console |
| `AzureTarget` | the files and blobs of Azure App Service |
| `ProviderTarget` | any `ILoggerProvider` of .NET, such as `DebugLoggerProvider` of `Microsoft.Extensions.Logging.Debug` |

## Personal data stays out of the log

> **Ada:** As a user, I want nobody to read in a log what I ordered.\
> **Dev:** As a developer, I want a log I can show to others.

ASP.NET writes the path and the query of each request, and AspDeck an IP address or a user in some lines. With a
`LogWithoutPersonalData` they stay out, at every target. Our own lines may have personal data too, such as a whole
customer. We name the fields that may be seen:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    new Routes(new Get("/hello", () => "Hello!")),
    new LogWithoutPersonalData()
        // Of a customer the log has the id alone.
        .Showing<Customer>(customer => new { customer.Id })
)
```

A line with `{Customer}` then ends in `{ Id = 7 }`. A field we add later stays hidden until we name it. `Showing` also
finds a customer in a list, in a scope and in a class that inherits from it. For one environment we write the
constructor form:

```csharp
new LogWithoutPersonalData(
    new ShownFields<Customer>(customer => new { customer.Id })
        .InProduction()
)
```

| Line | What the log has |
| --- | --- |
| ASP.NET or an `HttpClient`, with a path, a query or an address | nothing |
| ASP.NET or an `HttpClient`, with another value that may come from a request | the line, with `[hidden]` for the value |
| ASP.NET, with a method of the HTTP standard, a status or the pattern of a route | the whole line |
| `RequestCheck` | method and pattern of the route: `The app refused POST /orders/{id} of another website.` |
| `RequestLimit` | the kind of caller: `One user has used up its limit and gets 429 for the next 60 seconds.` |
| our own, with a value that `Showing` names | the named fields, or `[hidden]` if the function throws |
| our own, with any other value | the whole line |

**Some personal data still gets through.** The log cannot see it, so we check these ourselves:

| What gets through | Example | What helps |
| --- | --- | --- |
| a single text | `log.LogInformation("Mail to {Mail}", customer.Mail)` | log the customer, or its id |
| a text we put together | `log.LogInformation($"Order of {customer}")` | a pattern with `{Customer}` |
| a value inside another one | an `Order` with a `Customer`, a map, a list in a list | `.Showing<Order>(…)` |
| the text of an exception | `throw new InvalidOperationException($"No tea for {customer}")`, or the value of a request in one of ASP.NET | an exception with an id |
| an id that a caller sends, on old settings | `TraceId` with the propagator from before .NET 10 | the standard propagator |
| the fields of an object that a library takes apart | `[LogProperties] Customer customer` | the customer as a value of the pattern |
| a line of another library | the SQL of a database | its own settings |
| the reason why a login of our own fails | `AuthenticateResult.Fail($"{name} is unknown")` | a reason without the name |
| a line written past the log of the app | a logger from `LoggerFactory.Create` or from a service provider we build ourselves, `Console.WriteLine` | the `ILogger` of the app |
| a scope we push straight to an `IExternalScopeProvider` | `scopes.Push(customer)` | `BeginScope` of the `ILogger` |
| what ASP.NET writes to files of its own | `AddW3CLogging` | leave it out |
| the bytes of a connection, under a name of ours | `UseConnectionLogging("wire")` | `UseConnectionLogging()`, which writes no bytes then |

[The decision](adr/0037-a-log-names-what-it-shows.md) has the reasons.
