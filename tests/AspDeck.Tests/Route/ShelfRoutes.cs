using AspDeck.CaseAnswer;
using AspDeck.Http;
using AspDeck.Route;
using Xunit;

namespace AspDeck.Tests.Route;

/// <summary>
/// Routes below /shelf that take none to three numbers, by each form of a method.
/// </summary>
public sealed class ShelfRoutes : TheoryData<string, IRoute>
{
    public ShelfRoutes()
    {
        Add(
            "plain 0",
            new Get("/shelf")
                .Taking()
                .Responding(
                    () => $"shelf",
                    new Ok()
                )
        );
        Add(
            "task 0",
            new Get("/shelf")
                .Taking()
                .Responding(
                    () => Task.FromResult($"shelf"),
                    new Ok()
                )
        );
        Add(
            "token 0",
            new Get("/shelf")
                .Taking()
                .Responding(
                    cancel =>
                        Task.FromResult(
                            cancel.CanBeCanceled ? $"shelf" : "no token"
                        ),
                    new Ok()
                )
        );
        Add(
            "plain 1",
            new Get("/shelf/{first}")
                .Taking(new RouteValue<int>("first"))
                .Responding(
                    first => $"shelf {first}",
                    new Ok()
                )
        );
        Add(
            "task 1",
            new Get("/shelf/{first}")
                .Taking(new RouteValue<int>("first"))
                .Responding(
                    first => Task.FromResult($"shelf {first}"),
                    new Ok()
                )
        );
        Add(
            "token 1",
            new Get("/shelf/{first}")
                .Taking(new RouteValue<int>("first"))
                .Responding(
                    (first, cancel) =>
                        Task.FromResult(
                            cancel.CanBeCanceled ? $"shelf {first}" : "no token"
                        ),
                    new Ok()
                )
        );
        Add(
            "plain 2",
            new Get("/shelf/{first}/{second}")
                .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
                .Responding(
                    (first, second) => $"shelf {first} {second}",
                    new Ok()
                )
        );
        Add(
            "task 2",
            new Get("/shelf/{first}/{second}")
                .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
                .Responding(
                    (first, second) => Task.FromResult($"shelf {first} {second}"),
                    new Ok()
                )
        );
        Add(
            "token 2",
            new Get("/shelf/{first}/{second}")
                .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
                .Responding(
                    (first, second, cancel) =>
                        Task.FromResult(
                            cancel.CanBeCanceled ? $"shelf {first} {second}" : "no token"
                        ),
                    new Ok()
                )
        );
        Add(
            "plain 3",
            new Get("/shelf/{first}/{second}/{third}")
                .Taking(
                    new RouteValue<int>("first"),
                    new RouteValue<int>("second"),
                    new RouteValue<int>("third")
                ).Responding(
                    (first, second, third) => $"shelf {first} {second} {third}",
                    new Ok()
                )
        );
        Add(
            "task 3",
            new Get("/shelf/{first}/{second}/{third}")
                .Taking(
                    new RouteValue<int>("first"),
                    new RouteValue<int>("second"),
                    new RouteValue<int>("third")
                ).Responding(
                    (first, second, third) => Task.FromResult($"shelf {first} {second} {third}"),
                    new Ok()
                )
        );
        Add(
            "token 3",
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
                    new Ok()
                )
        );
    }
}
