# A feature changes an ingredient

## Decision

An ingredient takes features after its other values. An `IFeature<TOptions>` changes the ASP.NET options that the
ingredient is made of, and knows the environment of the app:

```csharp
new OnError(
    new NoLogging()
        .InDevelopment()
)
```

`InDevelopment()`, `InProduction()` and `In(…)` wrap a feature and limit it to one environment.

## Why

You may want to silence the log on your own machine and keep it in production. Without features, we would need an
ingredient for each case. A value of a feature, such as a level, stays with that feature.

## Consequences

- A feature for the options of another ingredient does not compile.
- If two features change the log in one environment, the app does not start, by
  [ADR 0002](0002-an-app-put-together-wrong-does-not-start.md).
- `NoLogging` works for an exception that gets an answer. If the answer fails or has already begun, ASP.NET still logs
  the exception.
- A feature for the log also turns off the other diagnostics of ASP.NET for an exception that gets an answer.
- A [smart](0033-a-smart-fits-what-it-extends.md) makes a new ingredient from an existing one and adds a feature.
- A feature of `FallbackPage` adds to a list of paths and results, because ASP.NET has no options for that.
- If AspDeck lacks a change, an app writes its own `IFeature`.

## Rejected

- A `bool` or a level in the constructor: each new wish would add a parameter.
- `new InDevelopment(new NoLogging())`: C# asks for the options as a type argument there.
- An interface for the features of each ingredient: we would have to write `InDevelopment` once for each.
