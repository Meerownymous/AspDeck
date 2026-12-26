# An ingredient reads its settings by name

## Decision

An app makes one `AppSettings` and hands it to its ingredients as `ISettings`. An ingredient reads each value by name,
and its doc comment lists the names:

```csharp
new OpenIdLogin(settings.Section("Login"))
```

A use case takes the value itself, such as `settings.Value<int>("Orders:Limit")`.

`AppSettings` keeps the order of ASP.NET: environment variables, user secrets, `appsettings.{Environment}.json`,
`appsettings.json`. User secrets count in development alone. Like `WebApp`, it leaves out the command line unless the
app hands it a builder.

## Why

We do not want to pass four values one by one if a login needs four. A test hands in `GivenSettings`.

A use case shows in its constructor what it needs, and knows nothing of AspDeck.

## Consequences

- An ingredient with a missing setting keeps the app from starting, by
  [ADR 0002](0002-an-app-put-together-wrong-does-not-start.md).
- `ISettings` has generic members, so its envelope takes another `ISettings` and no functions.
- An exception names the setting and leaves out its value, for it may be a secret.
- .NET joins lists and maps of two files entry by entry, so a shorter list replaces the start alone.
- A number with a comma, such as `1,5`, is refused. .NET would read it as 15.

## Rejected

- Single values for each ingredient: a login would have a long constructor.
- `IConfiguration` of .NET: it answers null for a missing value.
- `ISettings` in a use case: a missing value would show at a request.
- User secrets in every environment: an app run as production would take the secrets of development.
