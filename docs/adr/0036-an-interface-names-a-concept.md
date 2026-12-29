# An interface names a concept

## Decision

AspDeck keeps few interfaces. Each one names a concept that gives an app its structure, such as an `IRoute`, an `ILogin`
or an `IIngredient`.

An ingredient with one question takes a function:

```csharp
new Roles(team.RolesOf)
new AllowedRequests(request => request.Request.Headers.Origin == "https://partner.example")
```

Where a contract of ASP.NET fits, AspDeck takes that one. The keys of a login are an `IXmlRepository`:

```csharp
new OpenIdLogin(settings.Section("Login"), new FolderLoginKeys("/data/login-keys"))
```

## Why

We do not want a developer to learn a new interface before a colleague's role counts in the app. They know
functions, and the contracts of ASP.NET have ready classes and documentation.

## Consequences

- A ready class fits too: `RedisXmlRepository` of ASP.NET keeps the keys of a login.
- An app hands over a lambda or a method of its own class.
- C# cannot choose between two methods of one name, with and without `cancel`. The app writes a lambda, or one method with
  an optional `cancel`.
- `XmlRepositoryEnvelope` makes an `IXmlRepository` of two functions. It has the name of the contract, as each envelope does.
- `IHealthCheck` stays an interface of AspDeck, for [that of ASP.NET](0026-a-hoster-asks-at-health.md) asks for more than
  a check needs.

## Rejected

- An interface for each question: an app with roles, exceptions and keys would learn three words for three calls.
- A function for a login or a route: it has several members, and an app names many of them.
