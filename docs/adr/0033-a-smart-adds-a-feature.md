# A smart adds a feature

## Decision

A new option of an ingredient or a login comes in two forms, as an argument and as a smart:

```csharp
new AllowedOrigins(["https://www.shop.example"], new NoCookies())
new AllowedOrigins("https://www.shop.example")
    .WithoutCookies()
```

The argument is a [feature](0012-a-feature-changes-an-ingredient.md). The smart stands around the ingredient and adds the same
feature from outside.

Such an ingredient registers a `FeatureOwner` with its name, and reads its features by an `OwnedFeature`.
A `FeaturedIngredient`
hands each feature to the owners inside it. `FeaturedLogin` does so for a login.

## Why

We want to add an option at the end of a line that stands, also around a class of our own.

## Consequences

- Smarts chain in any order. If two change the same value, the last one counts.
- A smart gives back an `IIngredient` or an `ILogin`, so each place takes it.
- An ingredient without a `FeatureOwner` takes features by its constructor alone.
- Two logins of an app keep their features apart.
- A smart compiles around any ingredient. The app [does not start](0002-an-app-put-together-wrong-does-not-start.md) if it changes
  nothing there.
- A feature of a login may change what keeps it safe, so an app reviews its own ones.

## Rejected

- A smart for `OpenIdLogin` alone: the second smart of a chain would not compile.
- An interface or a base class for each ingredient: a reader would learn one more for each.
- A method on the ingredient: its interface has none.
