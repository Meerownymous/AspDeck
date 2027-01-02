# Settings

This page shows how an app reads its settings. In the [README](../README.md#closing-a-route), we already read the first
ones.

## Read a value

> **Ada:** As a user, I want my data to be protected by a secret that nobody can find in the code.\
> **Dev:** As a developer, I want to change a value without building the app again.

You write the settings of your app into `appsettings.json`:

```json
{
  "Shop": { "Url": "http://localhost:5001" },
  "Orders": { "Limit": 10 }
}
```

`AppSettings` reads each setting by its name. Use a colon to get to a value inside a nested object:

```csharp
var settings = new AppSettings();
// If this setting is missing, the limit is 5.
var limit = settings.Value("Orders:Limit", 5);

new WebApp(
    new Url(settings.Value("Shop:Url")),
    new Routes(new Get("/orders/limit", () => limit))
)
```

`settings.Value<int>("Orders:Limit")` reads a number without a fallback. If the value is missing, you get an exception
that tells you its name.

If only some numbers make sense, say so with `Ranged`:

```csharp
// If somebody writes 0 or 5000, the app doesn't start.
var limit =
    settings.Value("Orders:Limit", 5)
        .Ranged(1, 100)
        .Value();
```

`Ranged` works for every kind of number, and both ends belong to the range. The fallback has to be in the range too.

The exception says `The number settings.Value("Orders:Limit", 5) is outside of 1 to 100.` It shows your code instead of
the number, because a setting may be a secret. Put `Ranged` directly behind `Value`, so that you see the name of the
setting.

A setting can also have several values:

| In the file | How you read it |
| --- | --- |
| `"Countries": ["DE", "AT"]` | `settings.Values<string>("Orders:Countries")` |
| `"Limits": { "Ada": 3, "Bob": 10 }` | `settings.ValueMap<int>("Orders:Limits")["Bob"]` |

A map with the keys `0`, `1` and `2` counts as a list, so `ValueMap` throws.

You can put a setting in several places. AspDeck uses the first place in this table that has the value:

| Place | How you write `Orders:Limit` there |
| --- | --- |
| an environment variable | `Orders__Limit` |
| a user secret, only in development | `Orders:Limit` |
| `appsettings.Production.json`, or the file for the environment that your app runs in | a nested object |
| `appsettings.json` | a nested object |

If several places have the same list or map, .NET merges them entry by entry.

If your app has its own builder, pass it in: `new AppSettings(builder)`.

If a setting is missing, `settings.Value(…)` throws right where you call it. That is before the app starts, so your
[log](errors-and-logs.md) doesn't get the error. In a `LazyIngredient` from
`AspDeck.Ingredient`, the app reads the setting when it starts:

```csharp
// A wrong setting keeps the app from starting,
// and the log says which one.
new LazyIngredient(() =>
    new RequestLimit(
        settings.Value("Requests:Limit", 100),
        TimeSpan.FromMinutes(1)
    )
)
```

If you write your own ingredient, let it take an `ISettings`. With `settings.Section("Orders")`, you give it only the
settings that begin with `Orders:`. In a test, you give it a `GivenSettings`:

```csharp
new GivenSettings(("Orders:Limit", "3"))
```

A use case takes the value itself, such as `limit` above. That way, you can see in its constructor what it needs.

`AppSettings`, `GivenSettings`, `Section` and `Ranged` are in the namespace `AspDeck.Setting`.
