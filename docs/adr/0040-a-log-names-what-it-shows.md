# An app names what its log may show

## Decision

A `RedactedLog` keeps the data of a request out of the lines of AspDeck and ASP.NET. For its own values, an app names
the fields to show:

```csharp
new RedactedLog()
    .Showing<Customer>(customer => new { customer.Id })
```

It changes a line before any target gets it, whoever added that target. Without it, every line stays as it is.

## Why

Somebody adds a birthday to `Customer` and doesn't think of the log. The birthday would then show up there.

## Consequences

- A line of ASP.NET with a path or query is left out, so the log has no list of requests.
- AspDeck knows the names of harmless values in ASP.NET, such as `StatusCode`. Any other value becomes `[redacted]`.
- A line of an `HttpClient` counts as one of ASP.NET.
- A category that begins with `AspDeck.` belongs to AspDeck, so an app uses another namespace.
- Tags and baggage of an activity stay out of the scopes.
- It works with any logger factory. If an app sets its factory later, it doesn't start.
- A text, an exception and a value inside another one
  [still get through](../errors-and-logs.md#personal-data-stays-out-of-the-log).
- If the function throws, the log shows `[redacted]`.

## Rejected

- The app names the hidden fields: a new field would show until somebody hides it.
- An attribute on the field: the log would read it by reflection.
- A decorator around each target: a level set for one target would no longer find it.
- Built in for every app: while we develop, we want to see the path.
