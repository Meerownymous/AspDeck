# A feature changes an ingredient

## Decision

An ingredient takes features behind its other values. An `IFeature<TOptions>` changes the options of ASP.NET that the
ingredient is made of, and knows the environment of the app:

```csharp
new OnError(
    new NoLogging()
        .InDevelopment()
)
```

`InDevelopment()`, `InProduction()` and `In(…)` stand around a feature and keep it to one environment.

## Why

We want to silence the log at our own desk and keep it in production, without an ingredient for each case. A value of a
feature, such as a level, stays with that feature.

## Consequences

- A feature for the options of another ingredient does not compile.
- Two features for the log in one environment keep the app from starting, by
  [ADR 0002](0002-an-app-put-together-wrong-does-not-start.md).
- `NoLogging` holds for an answered exception. ASP.NET still logs one whose answer fails or has begun already.
- A feature for the log also turns off the other diagnostics of ASP.NET for an answered exception.
- A [smart](0033-a-smart-fits-what-it-extends.md) makes a new ingredient of one that stands, with a further feature.
- A feature of `FallbackPage` adds to a list of paths and results, for ASP.NET has no options for that.
- An app writes an `IFeature` of its own for a change AspDeck lacks.

## Rejected

- A `bool` or a level in the constructor: each new wish would add a parameter.
- `new InDevelopment(new NoLogging())`: C# asks for the options as a type argument there.
- An interface for the features of each ingredient: `InDevelopment` would be written once for each.
