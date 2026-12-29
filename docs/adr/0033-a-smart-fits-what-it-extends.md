# A smart fits what it extends

## Decision

An option of one class is a smart on that class, and gives back that class:

```csharp
public static AllowedOrigins WithoutCookies(this AllowedOrigins origins) =>
    new AllowedOrigins(origins, new NoCookies());
```

The class has a constructor for it, which takes an object of its own class and further parts, such as
[features](0012-a-feature-changes-an-ingredient.md). The new object has all parts of the old one, and the old one stays as it is.

A behaviour for every object of an interface is a smart on that interface, with a class of its name. `.InProduction()`
fits every `IFeature`, and `.Section("…")` every `ISettings`.

## Why

We want the compiler to refuse a smart on an object it does not fit. `new Url("…").WithoutCookies()` does not compile.

## Consequences

- An option comes in two forms, as an argument and as a smart.
- Smarts of a class chain in any order. If two change the same value, the last one counts.
- An option stands ahead of a smart on the interface, for that one gives back the interface.
- A class of our own around an `OpenIdLogin` sets its options inside.
- Two logins of an app keep their features apart.
- A feature of a login may change what keeps it safe, so an app reviews its own ones.

## Rejected

- A smart on the interface for an option: it compiles on the wrong object, and only the start fails.
- A public method on the class: its interface has none.
