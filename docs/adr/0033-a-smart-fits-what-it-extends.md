# A smart fits what it extends

## Decision

An option of one class is a smart on that class, and returns that class:

```csharp
public static AllowedOrigins WithoutCookies(this AllowedOrigins origins) =>
    new AllowedOrigins(origins, new NoCookies());
```

The class has a constructor for it. It takes an object of the same class and further parts, such as
[features](0012-a-feature-changes-an-ingredient.md). The new object has all parts of the old one, and the old one
doesn't change.

A behaviour for every object of an interface is a smart on that interface, with a class of the same name.
`.InProduction()` fits every `IFeature`, and `.Section("…")` fits every `ISettings`.

## Why

If a smart doesn't fit an object, the compiler should refuse it. `new Url("…").WithoutCookies()` does not compile.

## Consequences

- You can set an option in two ways, as an argument and as a smart.
- You can chain the smarts of a class in any order. If two change the same value, the last one counts.
- An option comes before a smart on the interface, because that one returns the interface.
- If we write our own class around an `OpenIdLogin`, it sets the options inside.
- If an app has two logins, each one keeps its own features.
- A feature of a login may change what keeps it safe, so an app reviews the ones it writes.

## Rejected

- A smart on the interface for an option: it compiles on the wrong object, and only the start fails.
- A public method on the class: its interface doesn't have it.
