using AspDeck.Http;
using AspDeck.Route;

namespace AspDeck.Tests.Route;

/// <summary>
/// Routes for each verb that answer with the verb and up to five numbers from the path, such as /two/1/2.
/// </summary>
public sealed class VerbRoutes() : RouteEnvelope(
    new JoinedRoute(
        new Get("/none")
            .Taking()
            .Responding(() => "GET", new Ok200()),
        new Get("/one/{first}")
            .Taking(new RouteValue<int>("first"))
            .Responding(first => $"GET {first}", new Ok200()),
        new Get("/two/{first}/{second}")
            .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
            .Responding((first, second) => $"GET {first} {second}", new Ok200()),
        new Get("/three/{first}/{second}/{third}")
            .Taking(
                new RouteValue<int>("first"),
                new RouteValue<int>("second"),
                new RouteValue<int>("third")
            ).Responding((first, second, third) => $"GET {first} {second} {third}", new Ok200()),
        new Get("/four/{first}/{second}/{third}/{fourth}")
            .Taking(
                new RouteValue<int>("first"),
                new RouteValue<int>("second"),
                new RouteValue<int>("third"),
                new RouteValue<int>("fourth")
            ).Responding((first, second, third, fourth) => $"GET {first} {second} {third} {fourth}", new Ok200()),
        new Get("/five/{first}/{second}/{third}/{fourth}/{fifth}")
            .Taking(
                new RouteValue<int>("first"),
                new RouteValue<int>("second"),
                new RouteValue<int>("third"),
                new RouteValue<int>("fourth"),
                new RouteValue<int>("fifth")
            ).Responding((first, second, third, fourth, fifth) => $"GET {first} {second} {third} {fourth} {fifth}", new Ok200()),
        new Post("/none")
            .Taking()
            .Responding(() => "POST", new Ok200()),
        new Post("/one/{first}")
            .Taking(new RouteValue<int>("first"))
            .Responding(first => $"POST {first}", new Ok200()),
        new Post("/two/{first}/{second}")
            .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
            .Responding((first, second) => $"POST {first} {second}", new Ok200()),
        new Post("/three/{first}/{second}/{third}")
            .Taking(
                new RouteValue<int>("first"),
                new RouteValue<int>("second"),
                new RouteValue<int>("third")
            ).Responding((first, second, third) => $"POST {first} {second} {third}", new Ok200()),
        new Post("/four/{first}/{second}/{third}/{fourth}")
            .Taking(
                new RouteValue<int>("first"),
                new RouteValue<int>("second"),
                new RouteValue<int>("third"),
                new RouteValue<int>("fourth")
            ).Responding((first, second, third, fourth) => $"POST {first} {second} {third} {fourth}", new Ok200()),
        new Post("/five/{first}/{second}/{third}/{fourth}/{fifth}")
            .Taking(
                new RouteValue<int>("first"),
                new RouteValue<int>("second"),
                new RouteValue<int>("third"),
                new RouteValue<int>("fourth"),
                new RouteValue<int>("fifth")
            ).Responding((first, second, third, fourth, fifth) => $"POST {first} {second} {third} {fourth} {fifth}", new Ok200()),
        new Put("/none")
            .Taking()
            .Responding(() => "PUT", new Ok200()),
        new Put("/one/{first}")
            .Taking(new RouteValue<int>("first"))
            .Responding(first => $"PUT {first}", new Ok200()),
        new Put("/two/{first}/{second}")
            .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
            .Responding((first, second) => $"PUT {first} {second}", new Ok200()),
        new Put("/three/{first}/{second}/{third}")
            .Taking(
                new RouteValue<int>("first"),
                new RouteValue<int>("second"),
                new RouteValue<int>("third")
            ).Responding((first, second, third) => $"PUT {first} {second} {third}", new Ok200()),
        new Put("/four/{first}/{second}/{third}/{fourth}")
            .Taking(
                new RouteValue<int>("first"),
                new RouteValue<int>("second"),
                new RouteValue<int>("third"),
                new RouteValue<int>("fourth")
            ).Responding((first, second, third, fourth) => $"PUT {first} {second} {third} {fourth}", new Ok200()),
        new Put("/five/{first}/{second}/{third}/{fourth}/{fifth}")
            .Taking(
                new RouteValue<int>("first"),
                new RouteValue<int>("second"),
                new RouteValue<int>("third"),
                new RouteValue<int>("fourth"),
                new RouteValue<int>("fifth")
            ).Responding((first, second, third, fourth, fifth) => $"PUT {first} {second} {third} {fourth} {fifth}", new Ok200()),
        new Patch("/none")
            .Taking()
            .Responding(() => "PATCH", new Ok200()),
        new Patch("/one/{first}")
            .Taking(new RouteValue<int>("first"))
            .Responding(first => $"PATCH {first}", new Ok200()),
        new Patch("/two/{first}/{second}")
            .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
            .Responding((first, second) => $"PATCH {first} {second}", new Ok200()),
        new Patch("/three/{first}/{second}/{third}")
            .Taking(
                new RouteValue<int>("first"),
                new RouteValue<int>("second"),
                new RouteValue<int>("third")
            ).Responding((first, second, third) => $"PATCH {first} {second} {third}", new Ok200()),
        new Patch("/four/{first}/{second}/{third}/{fourth}")
            .Taking(
                new RouteValue<int>("first"),
                new RouteValue<int>("second"),
                new RouteValue<int>("third"),
                new RouteValue<int>("fourth")
            ).Responding((first, second, third, fourth) => $"PATCH {first} {second} {third} {fourth}", new Ok200()),
        new Patch("/five/{first}/{second}/{third}/{fourth}/{fifth}")
            .Taking(
                new RouteValue<int>("first"),
                new RouteValue<int>("second"),
                new RouteValue<int>("third"),
                new RouteValue<int>("fourth"),
                new RouteValue<int>("fifth")
            ).Responding((first, second, third, fourth, fifth) => $"PATCH {first} {second} {third} {fourth} {fifth}", new Ok200()),
        new Delete("/none")
            .Taking()
            .Responding(() => "DELETE", new Ok200()),
        new Delete("/one/{first}")
            .Taking(new RouteValue<int>("first"))
            .Responding(first => $"DELETE {first}", new Ok200()),
        new Delete("/two/{first}/{second}")
            .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
            .Responding((first, second) => $"DELETE {first} {second}", new Ok200()),
        new Delete("/three/{first}/{second}/{third}")
            .Taking(
                new RouteValue<int>("first"),
                new RouteValue<int>("second"),
                new RouteValue<int>("third")
            ).Responding((first, second, third) => $"DELETE {first} {second} {third}", new Ok200()),
        new Delete("/four/{first}/{second}/{third}/{fourth}")
            .Taking(
                new RouteValue<int>("first"),
                new RouteValue<int>("second"),
                new RouteValue<int>("third"),
                new RouteValue<int>("fourth")
            ).Responding((first, second, third, fourth) => $"DELETE {first} {second} {third} {fourth}", new Ok200()),
        new Delete("/five/{first}/{second}/{third}/{fourth}/{fifth}")
            .Taking(
                new RouteValue<int>("first"),
                new RouteValue<int>("second"),
                new RouteValue<int>("third"),
                new RouteValue<int>("fourth"),
                new RouteValue<int>("fifth")
            ).Responding((first, second, third, fourth, fifth) => $"DELETE {first} {second} {third} {fourth} {fifth}", new Ok200())
    )
);
