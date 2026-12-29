# Settings

This page shows how an app reads its settings. The [README](../README.md#a-login-closes-routes) reads the first ones.

## Read a value

> **Ada:** As a user, I want my data behind a secret nobody finds in the code.\
> **Dev:** As a developer, I want to change a value without a new build.

`appsettings.json` holds the values of an app:

```json
{
  "Shop": { "Url": "http://localhost:5001" },
  "Orders": { "Limit": 10 }
}
```

`AppSettings` reads each by its name. A colon leads into a nested object:

```csharp
var settings = new AppSettings();
// Without this setting the limit is 5.
var limit = settings.Value("Orders:Limit", 5);

new WebApp(
    new Url(settings.Value("Shop:Url")),
    new Routes(
        new Get("/orders/limit", () => limit)
    )
)
```

`settings.Value<int>("Orders:Limit")` reads a number without a fallback. An exception names a missing value.

A name may hold several values:

| In the file | How we read it |
| --- | --- |
| `"Countries": ["DE", "AT"]` | `settings.Values<string>("Orders:Countries")` |
| `"Limits": { "Ada": 3, "Bob": 10 }` | `settings.ValueMap<int>("Orders:Limits")["Bob"]` |

Several places can hold a setting:

| What holds, the first one that has the value | How it spells `Orders:Limit` |
| --- | --- |
| an environment variable | `Orders__Limit` |
| a user secret, in development alone | `Orders:Limit` |
| `appsettings.Production.json`, for the environment the app runs in | a nested object |
| `appsettings.json` | a nested object |

Lists and maps of several places join entry by entry.

An app on a builder of its own hands it over: `new AppSettings(builder)`.

An ingredient of our own [takes an `ISettings`](adr/0013-an-ingredient-reads-its-settings-by-name.md).
`settings.Section("Orders")` hands it the values below one name, and a test hands it a `GivenSettings`:

```csharp
new GivenSettings(("Orders:Limit", "3"))
```

A use case takes the value itself, such as `limit` above. Its constructor then shows what it needs.

`AppSettings`, `GivenSettings` and `Section` live in `AspDeck.Setting`.
