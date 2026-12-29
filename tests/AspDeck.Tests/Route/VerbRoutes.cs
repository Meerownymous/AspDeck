using AspDeck.CaseAnswer;
using AspDeck.Http;
using AspDeck.Route;

namespace AspDeck.Tests.Route;

/// <summary>
/// Routes of each verb at /none, /one/1, /two/1/2 and /three/1/2/3 that answer with the verb and the numbers.
/// </summary>
public sealed class VerbRoutes() : RouteEnvelope(
    new JoinedRoute(
        new Get("/none")
            .Taking()
            .Responding(() => "GET", new Ok()),
        new Get("/one/{first}")
            .Taking(new RouteValue<int>("first"))
            .Responding(first => $"GET {first}", new Ok()),
        new Get("/two/{first}/{second}")
            .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
            .Responding((first, second) => $"GET {first} {second}", new Ok()),
        new Get("/three/{first}/{second}/{third}")
            .Taking(
                new RouteValue<int>("first"),
                new RouteValue<int>("second"),
                new RouteValue<int>("third")
            ).Responding((first, second, third) => $"GET {first} {second} {third}", new Ok()),
        new Post("/none")
            .Taking()
            .Responding(() => "POST", new Ok()),
        new Post("/one/{first}")
            .Taking(new RouteValue<int>("first"))
            .Responding(first => $"POST {first}", new Ok()),
        new Post("/two/{first}/{second}")
            .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
            .Responding((first, second) => $"POST {first} {second}", new Ok()),
        new Post("/three/{first}/{second}/{third}")
            .Taking(
                new RouteValue<int>("first"),
                new RouteValue<int>("second"),
                new RouteValue<int>("third")
            ).Responding((first, second, third) => $"POST {first} {second} {third}", new Ok()),
        new Put("/none")
            .Taking()
            .Responding(() => "PUT", new Ok()),
        new Put("/one/{first}")
            .Taking(new RouteValue<int>("first"))
            .Responding(first => $"PUT {first}", new Ok()),
        new Put("/two/{first}/{second}")
            .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
            .Responding((first, second) => $"PUT {first} {second}", new Ok()),
        new Put("/three/{first}/{second}/{third}")
            .Taking(
                new RouteValue<int>("first"),
                new RouteValue<int>("second"),
                new RouteValue<int>("third")
            ).Responding((first, second, third) => $"PUT {first} {second} {third}", new Ok()),
        new Patch("/none")
            .Taking()
            .Responding(() => "PATCH", new Ok()),
        new Patch("/one/{first}")
            .Taking(new RouteValue<int>("first"))
            .Responding(first => $"PATCH {first}", new Ok()),
        new Patch("/two/{first}/{second}")
            .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
            .Responding((first, second) => $"PATCH {first} {second}", new Ok()),
        new Patch("/three/{first}/{second}/{third}")
            .Taking(
                new RouteValue<int>("first"),
                new RouteValue<int>("second"),
                new RouteValue<int>("third")
            ).Responding((first, second, third) => $"PATCH {first} {second} {third}", new Ok()),
        new Delete("/none")
            .Taking()
            .Responding(() => "DELETE", new Ok()),
        new Delete("/one/{first}")
            .Taking(new RouteValue<int>("first"))
            .Responding(first => $"DELETE {first}", new Ok()),
        new Delete("/two/{first}/{second}")
            .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
            .Responding((first, second) => $"DELETE {first} {second}", new Ok()),
        new Delete("/three/{first}/{second}/{third}")
            .Taking(
                new RouteValue<int>("first"),
                new RouteValue<int>("second"),
                new RouteValue<int>("third")
            ).Responding((first, second, third) => $"DELETE {first} {second} {third}", new Ok())
    )
);
