# An ingredient reads its settings by name

## Decision

An app creates one `AppSettings` and passes it to its ingredients as `ISettings`. An ingredient reads each value by
name, and its doc comment lists the names:

```csharp
new OpenIdLogin(settings.Section("Login"))
```

A use case takes the value itself, such as `settings.Value<int>("Orders:Limit")`.

`AppSettings` has the same order as ASP.NET: environment variables, user secrets, `appsettings.{Environment}.json`,
`appsettings.json`. User secrets only count in development. Like `WebApp`, it ignores the command line unless the app
passes it a builder.

## Why

If a login needs four values, you don't want to pass them one by one. A test passes `GivenSettings`.

A use case shows in its constructor what it needs, and knows nothing about AspDeck.

## Consequences

- If a setting of an ingredient is missing, the app does not start, by
  [ADR 0002](0002-an-app-put-together-wrong-does-not-start.md).
- `ISettings` has generic members, so its envelope takes another `ISettings` and no functions.
- An exception names the setting and leaves out its value, because it may be a secret.
- .NET merges lists and maps from two files entry by entry, so a shorter list only replaces the first entries.
- A number with a comma, such as `1,5`, is refused. .NET would read it as 15.

## Rejected

- Single values for each ingredient: a login would have a long constructor.
- `IConfiguration` of .NET: it returns null for a missing value.
- `ISettings` in a use case: you would only notice a missing value at a request.
- User secrets in every environment: an app that you run as production would use the secrets of development.
