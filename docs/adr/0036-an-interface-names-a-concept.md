# An interface names a concept

## Decision

AspDeck has only a few interfaces. Each one names a concept that gives an app its structure, such as an `IRoute`, an
`ILogin` or an `IIngredient`.

If an ingredient has one question, it takes a function:

```csharp
new Roles(team.RolesOf)
new AllowedRequests(request => request.Request.Headers.Origin == "https://partner.example")
```

If a contract of ASP.NET fits, AspDeck uses that one. The keys of a login are an `IXmlRepository`:

```csharp
new OpenIdLogin(settings.Section("Login"), new FolderLoginKeys("/data/login-keys"))
```

## Why

With an interface for everything, you'd have to learn a new one just to give a colleague a role in the app. You already
know functions, and the contracts of ASP.NET have ready classes and documentation.

## Consequences

- You can use a ready class too: `RedisXmlRepository` of ASP.NET keeps the keys of a login.
- An app passes a lambda or a method of its own class.
- If two methods have the same name, one with `cancel` and one without, C# can't choose between them. The app then
  writes a lambda, or one method with an optional `cancel`.
- `XmlRepositoryEnvelope` makes an `IXmlRepository` out of two functions. Like every envelope, it is named after its
  contract.
- A [health check](0026-a-hoster-asks-at-a-route.md) is a function or an `IHealthCheck` of ASP.NET.

## Rejected

- An interface for each question: an app with roles, exceptions and keys would have to learn three words for three
  calls.
- A function for a login or a route: each one has several members, and an app names many of them.
