using AspDeck.Http;
using AspDeck.Route;
using Xunit;

namespace AspDeck.Tests.Route;

/// <summary>
/// Paths below /shelf with zero to five numbers, each with a route for one way to write a method.
/// </summary>
public sealed class ShelfRoutes : TheoryData<string, IRoute>
{
    public ShelfRoutes()
    {
        Add(
            "/shelf",
            new Get("/shelf")
                .Taking()
                .Responding(
                    () => "shelf",
                    new Ok200()
                )
        );
        Add(
            "/shelf",
            new Get("/shelf")
                .Taking()
                .Responding(
                    () => Task.FromResult("shelf"),
                    new Ok200()
                )
        );
        Add(
            "/shelf",
            new Get("/shelf")
                .Taking()
                .Responding(
                    cancel =>
                        Task.FromResult(
                            cancel.CanBeCanceled ? "shelf" : "no token"
                        ),
                    new Ok200()
                )
        );
        Add(
            "/shelf/1",
            new Get("/shelf/{first}")
                .Taking(new RouteValue<int>("first"))
                .Responding(
                    first => $"shelf {first}",
                    new Ok200()
                )
        );
        Add(
            "/shelf/1",
            new Get("/shelf/{first}")
                .Taking(new RouteValue<int>("first"))
                .Responding(
                    first => Task.FromResult($"shelf {first}"),
                    new Ok200()
                )
        );
        Add(
            "/shelf/1",
            new Get("/shelf/{first}")
                .Taking(new RouteValue<int>("first"))
                .Responding(
                    (first, cancel) =>
                        Task.FromResult(
                            cancel.CanBeCanceled ? $"shelf {first}" : "no token"
                        ),
                    new Ok200()
                )
        );
        Add(
            "/shelf/1/2",
            new Get("/shelf/{first}/{second}")
                .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
                .Responding(
                    (first, second) => $"shelf {first} {second}",
                    new Ok200()
                )
        );
        Add(
            "/shelf/1/2",
            new Get("/shelf/{first}/{second}")
                .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
                .Responding(
                    (first, second) => Task.FromResult($"shelf {first} {second}"),
                    new Ok200()
                )
        );
        Add(
            "/shelf/1/2",
            new Get("/shelf/{first}/{second}")
                .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
                .Responding(
                    (first, second, cancel) =>
                        Task.FromResult(
                            cancel.CanBeCanceled ? $"shelf {first} {second}" : "no token"
                        ),
                    new Ok200()
                )
        );
        Add(
            "/shelf/1/2/3",
            new Get("/shelf/{first}/{second}/{third}")
                .Taking(
                    new RouteValue<int>("first"),
                    new RouteValue<int>("second"),
                    new RouteValue<int>("third")
                ).Responding(
                    (first, second, third) => $"shelf {first} {second} {third}",
                    new Ok200()
                )
        );
        Add(
            "/shelf/1/2/3",
            new Get("/shelf/{first}/{second}/{third}")
                .Taking(
                    new RouteValue<int>("first"),
                    new RouteValue<int>("second"),
                    new RouteValue<int>("third")
                ).Responding(
                    (first, second, third) => Task.FromResult($"shelf {first} {second} {third}"),
                    new Ok200()
                )
        );
        Add(
            "/shelf/1/2/3",
            new Get("/shelf/{first}/{second}/{third}")
                .Taking(
                    new RouteValue<int>("first"),
                    new RouteValue<int>("second"),
                    new RouteValue<int>("third")
                ).Responding(
                    (first, second, third, cancel) =>
                        Task.FromResult(
                            cancel.CanBeCanceled ? $"shelf {first} {second} {third}" : "no token"
                        ),
                    new Ok200()
                )
        );
        Add(
            "/shelf/1/2/3/4",
            new Get("/shelf/{first}/{second}/{third}/{fourth}")
                .Taking(
                    new RouteValue<int>("first"),
                    new RouteValue<int>("second"),
                    new RouteValue<int>("third"),
                    new RouteValue<int>("fourth")
                ).Responding(
                    (first, second, third, fourth) => $"shelf {first} {second} {third} {fourth}",
                    new Ok200()
                )
        );
        Add(
            "/shelf/1/2/3/4",
            new Get("/shelf/{first}/{second}/{third}/{fourth}")
                .Taking(
                    new RouteValue<int>("first"),
                    new RouteValue<int>("second"),
                    new RouteValue<int>("third"),
                    new RouteValue<int>("fourth")
                ).Responding(
                    (first, second, third, fourth) => Task.FromResult($"shelf {first} {second} {third} {fourth}"),
                    new Ok200()
                )
        );
        Add(
            "/shelf/1/2/3/4",
            new Get("/shelf/{first}/{second}/{third}/{fourth}")
                .Taking(
                    new RouteValue<int>("first"),
                    new RouteValue<int>("second"),
                    new RouteValue<int>("third"),
                    new RouteValue<int>("fourth")
                ).Responding(
                    (first, second, third, fourth, cancel) =>
                        Task.FromResult(
                            cancel.CanBeCanceled ? $"shelf {first} {second} {third} {fourth}" : "no token"
                        ),
                    new Ok200()
                )
        );
        Add(
            "/shelf/1/2/3/4/5",
            new Get("/shelf/{first}/{second}/{third}/{fourth}/{fifth}")
                .Taking(
                    new RouteValue<int>("first"),
                    new RouteValue<int>("second"),
                    new RouteValue<int>("third"),
                    new RouteValue<int>("fourth"),
                    new RouteValue<int>("fifth")
                ).Responding(
                    (first, second, third, fourth, fifth) => $"shelf {first} {second} {third} {fourth} {fifth}",
                    new Ok200()
                )
        );
        Add(
            "/shelf/1/2/3/4/5",
            new Get("/shelf/{first}/{second}/{third}/{fourth}/{fifth}")
                .Taking(
                    new RouteValue<int>("first"),
                    new RouteValue<int>("second"),
                    new RouteValue<int>("third"),
                    new RouteValue<int>("fourth"),
                    new RouteValue<int>("fifth")
                ).Responding(
                    (first, second, third, fourth, fifth) => Task.FromResult($"shelf {first} {second} {third} {fourth} {fifth}"),
                    new Ok200()
                )
        );
        Add(
            "/shelf/1/2/3/4/5",
            new Get("/shelf/{first}/{second}/{third}/{fourth}/{fifth}")
                .Taking(
                    new RouteValue<int>("first"),
                    new RouteValue<int>("second"),
                    new RouteValue<int>("third"),
                    new RouteValue<int>("fourth"),
                    new RouteValue<int>("fifth")
                ).Responding(
                    (first, second, third, fourth, fifth, cancel) =>
                        Task.FromResult(
                            cancel.CanBeCanceled ? $"shelf {first} {second} {third} {fourth} {fifth}" : "no token"
                        ),
                    new Ok200()
                )
        );
    }
}
