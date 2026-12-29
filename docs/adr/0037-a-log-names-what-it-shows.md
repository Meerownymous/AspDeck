# A log names what it shows

## Decision

A `LogWithoutPersonalData` keeps the data of a request out of the lines of AspDeck and ASP.NET. For a value of our own
the app names the fields that the log may have:

```csharp
new LogWithoutPersonalData()
    .Showing<Customer>(customer => new { customer.Id })
```

It changes a line ahead of every target, whoever adds that target. Without it each line stays as it is.

## Why

We do not want a new field, such as a birthday, to reach the log because nobody thought of it.

## Consequences

- A line of ASP.NET with a path or query is gone, so the log has no list of requests.
- AspDeck knows the names of harmless values in ASP.NET, such as `StatusCode`. Any other value is `[hidden]`.
- A line of an `HttpClient` counts as one of ASP.NET.
- A category that begins with `AspDeck.` belongs to AspDeck, so an app takes another namespace.
- Tags and baggage of an activity stay out of the scopes.
- It stands around any logger factory. An app whose factory comes later does not start.
- A text, an exception and a value inside another one [get through](../errors-and-logs.md#personal-data-stays-out-of-the-log).
- A function that throws gives `[hidden]`.

## Rejected

- Names of hidden fields: a new field would show until someone hides it.
- An attribute on the field: the log would read it by reflection.
- A decorator around each target: a level set for one target would no longer find it.
- Built in for every app: at our own desk we want to see the path.
