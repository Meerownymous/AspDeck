using AspDeck.Http;
using AspDeck.Route;

namespace AspDeck.Tests.Route;

/// <summary>
/// Routes for each verb that answer with the verb and up to five numbers from the path, such as /two/1/2.
/// </summary>
public sealed class VerbRoutes() : RouteEnvelope(
    new JoinedRoute(
        new RouteGroup("/none",
            new Get("/")
                .Taking()
                .Responding(() => "GET", new Ok200()),
            new Post("/")
                .Taking()
                .Responding(() => "POST", new Ok200()),
            new Put("/")
                .Taking()
                .Responding(() => "PUT", new Ok200()),
            new Patch("/")
                .Taking()
                .Responding(() => "PATCH", new Ok200()),
            new Delete("/")
                .Taking()
                .Responding(() => "DELETE", new Ok200())
        ),
        new RouteGroup("/one",
            new Get("/{first}")
                .Taking(new RouteValue<int>("first"))
                .Responding(first => $"GET {first}", new Ok200()),
            new Post("/{first}")
                .Taking(new RouteValue<int>("first"))
                .Responding(first => $"POST {first}", new Ok200()),
            new Put("/{first}")
                .Taking(new RouteValue<int>("first"))
                .Responding(first => $"PUT {first}", new Ok200()),
            new Patch("/{first}")
                .Taking(new RouteValue<int>("first"))
                .Responding(first => $"PATCH {first}", new Ok200()),
            new Delete("/{first}")
                .Taking(new RouteValue<int>("first"))
                .Responding(first => $"DELETE {first}", new Ok200())
        ),
        new RouteGroup("/two",
            new Get("/{first}/{second}")
                .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
                .Responding((first, second) => $"GET {first} {second}", new Ok200()),
            new Post("/{first}/{second}")
                .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
                .Responding((first, second) => $"POST {first} {second}", new Ok200()),
            new Put("/{first}/{second}")
                .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
                .Responding((first, second) => $"PUT {first} {second}", new Ok200()),
            new Patch("/{first}/{second}")
                .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
                .Responding((first, second) => $"PATCH {first} {second}", new Ok200()),
            new Delete("/{first}/{second}")
                .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
                .Responding((first, second) => $"DELETE {first} {second}", new Ok200())
        ),
        new RouteGroup("/three",
            new Get("/{first}/{second}/{third}")
                .Taking(
                    new RouteValue<int>("first"),
                    new RouteValue<int>("second"),
                    new RouteValue<int>("third")
                ).Responding((first, second, third) => $"GET {first} {second} {third}", new Ok200()),
            new Post("/{first}/{second}/{third}")
                .Taking(
                    new RouteValue<int>("first"),
                    new RouteValue<int>("second"),
                    new RouteValue<int>("third")
                ).Responding((first, second, third) => $"POST {first} {second} {third}", new Ok200()),
            new Put("/{first}/{second}/{third}")
                .Taking(
                    new RouteValue<int>("first"),
                    new RouteValue<int>("second"),
                    new RouteValue<int>("third")
                ).Responding((first, second, third) => $"PUT {first} {second} {third}", new Ok200()),
            new Patch("/{first}/{second}/{third}")
                .Taking(
                    new RouteValue<int>("first"),
                    new RouteValue<int>("second"),
                    new RouteValue<int>("third")
                ).Responding((first, second, third) => $"PATCH {first} {second} {third}", new Ok200()),
            new Delete("/{first}/{second}/{third}")
                .Taking(
                    new RouteValue<int>("first"),
                    new RouteValue<int>("second"),
                    new RouteValue<int>("third")
                ).Responding((first, second, third) => $"DELETE {first} {second} {third}", new Ok200())
        ),
        new RouteGroup("/four",
            new Get("/{first}/{second}/{third}/{fourth}")
                .Taking(
                    new RouteValue<int>("first"),
                    new RouteValue<int>("second"),
                    new RouteValue<int>("third"),
                    new RouteValue<int>("fourth")
                ).Responding((first, second, third, fourth) => $"GET {first} {second} {third} {fourth}", new Ok200()),
            new Post("/{first}/{second}/{third}/{fourth}")
                .Taking(
                    new RouteValue<int>("first"),
                    new RouteValue<int>("second"),
                    new RouteValue<int>("third"),
                    new RouteValue<int>("fourth")
                ).Responding((first, second, third, fourth) => $"POST {first} {second} {third} {fourth}", new Ok200()),
            new Put("/{first}/{second}/{third}/{fourth}")
                .Taking(
                    new RouteValue<int>("first"),
                    new RouteValue<int>("second"),
                    new RouteValue<int>("third"),
                    new RouteValue<int>("fourth")
                ).Responding((first, second, third, fourth) => $"PUT {first} {second} {third} {fourth}", new Ok200()),
            new Patch("/{first}/{second}/{third}/{fourth}")
                .Taking(
                    new RouteValue<int>("first"),
                    new RouteValue<int>("second"),
                    new RouteValue<int>("third"),
                    new RouteValue<int>("fourth")
                ).Responding((first, second, third, fourth) => $"PATCH {first} {second} {third} {fourth}", new Ok200()),
            new Delete("/{first}/{second}/{third}/{fourth}")
                .Taking(
                    new RouteValue<int>("first"),
                    new RouteValue<int>("second"),
                    new RouteValue<int>("third"),
                    new RouteValue<int>("fourth")
                ).Responding((first, second, third, fourth) => $"DELETE {first} {second} {third} {fourth}", new Ok200())
        ),
        new RouteGroup("/five",
            new Get("/{first}/{second}/{third}/{fourth}/{fifth}")
                .Taking(
                    new RouteValue<int>("first"),
                    new RouteValue<int>("second"),
                    new RouteValue<int>("third"),
                    new RouteValue<int>("fourth"),
                    new RouteValue<int>("fifth")
                ).Responding((first, second, third, fourth, fifth) => $"GET {first} {second} {third} {fourth} {fifth}", new Ok200()),
            new Post("/{first}/{second}/{third}/{fourth}/{fifth}")
                .Taking(
                    new RouteValue<int>("first"),
                    new RouteValue<int>("second"),
                    new RouteValue<int>("third"),
                    new RouteValue<int>("fourth"),
                    new RouteValue<int>("fifth")
                ).Responding((first, second, third, fourth, fifth) => $"POST {first} {second} {third} {fourth} {fifth}", new Ok200()),
            new Put("/{first}/{second}/{third}/{fourth}/{fifth}")
                .Taking(
                    new RouteValue<int>("first"),
                    new RouteValue<int>("second"),
                    new RouteValue<int>("third"),
                    new RouteValue<int>("fourth"),
                    new RouteValue<int>("fifth")
                ).Responding((first, second, third, fourth, fifth) => $"PUT {first} {second} {third} {fourth} {fifth}", new Ok200()),
            new Patch("/{first}/{second}/{third}/{fourth}/{fifth}")
                .Taking(
                    new RouteValue<int>("first"),
                    new RouteValue<int>("second"),
                    new RouteValue<int>("third"),
                    new RouteValue<int>("fourth"),
                    new RouteValue<int>("fifth")
                ).Responding((first, second, third, fourth, fifth) => $"PATCH {first} {second} {third} {fourth} {fifth}", new Ok200()),
            new Delete("/{first}/{second}/{third}/{fourth}/{fifth}")
                .Taking(
                    new RouteValue<int>("first"),
                    new RouteValue<int>("second"),
                    new RouteValue<int>("third"),
                    new RouteValue<int>("fourth"),
                    new RouteValue<int>("fifth")
                ).Responding((first, second, third, fourth, fifth) => $"DELETE {first} {second} {third} {fourth} {fifth}", new Ok200())
        )
    )
);
