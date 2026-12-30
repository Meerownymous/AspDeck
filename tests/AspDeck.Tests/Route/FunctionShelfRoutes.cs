using AspDeck.Http;
using AspDeck.Route;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace AspDeck.Tests.Route;

/// <summary>
/// Paths below /shelf with zero to five numbers, each with a route that answers its only outcome with a function.
/// </summary>
public sealed class FunctionShelfRoutes : TheoryData<string, IRoute>
{
    public FunctionShelfRoutes()
    {
        Add(
            "/shelf",
            new Get("/shelf")
                .Taking()
                .Responding(
                    () => "shelf",
                    shelf => TypedResults.Ok(shelf)
                )
        );
        Add(
            "/shelf",
            new Get("/shelf")
                .Taking()
                .Responding(
                    () => Task.FromResult("shelf"),
                    shelf => TypedResults.Ok(shelf)
                )
        );
        Add(
            "/shelf",
            new Get("/shelf")
                .Taking()
                .Responding(
                    async () =>
                    {
                        await Task.Yield();
                        return "shelf";
                    },
                    shelf => TypedResults.Ok(shelf)
                )
        );
        Add(
            "/shelf",
            new Get("/shelf")
                .Taking()
                .Responding(
                    cancel => Task.FromResult(cancel.CanBeCanceled ? "shelf" : "no token"),
                    shelf => TypedResults.Ok(shelf)
                )
        );
        Add(
            "/shelf/1",
            new Get("/shelf/{first}")
                .Taking(new RouteValue<int>("first"))
                .Responding(
                    first => $"shelf {first}",
                    shelf => TypedResults.Ok(shelf)
                )
        );
        Add(
            "/shelf/1",
            new Get("/shelf/{first}")
                .Taking(new RouteValue<int>("first"))
                .Responding(
                    first => Task.FromResult($"shelf {first}"),
                    shelf => TypedResults.Ok(shelf)
                )
        );
        Add(
            "/shelf/1",
            new Get("/shelf/{first}")
                .Taking(new RouteValue<int>("first"))
                .Responding(
                    async first =>
                    {
                        await Task.Yield();
                        return $"shelf {first}";
                    },
                    shelf => TypedResults.Ok(shelf)
                )
        );
        Add(
            "/shelf/1",
            new Get("/shelf/{first}")
                .Taking(new RouteValue<int>("first"))
                .Responding(
                    (first, cancel) => Task.FromResult(cancel.CanBeCanceled ? $"shelf {first}" : "no token"),
                    shelf => TypedResults.Ok(shelf)
                )
        );
        Add(
            "/shelf/1/2",
            new Get("/shelf/{first}/{second}")
                .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
                .Responding(
                    (first, second) => $"shelf {first} {second}",
                    shelf => TypedResults.Ok(shelf)
                )
        );
        Add(
            "/shelf/1/2",
            new Get("/shelf/{first}/{second}")
                .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
                .Responding(
                    (first, second) => Task.FromResult($"shelf {first} {second}"),
                    shelf => TypedResults.Ok(shelf)
                )
        );
        Add(
            "/shelf/1/2",
            new Get("/shelf/{first}/{second}")
                .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
                .Responding(
                    async (first, second) =>
                    {
                        await Task.Yield();
                        return $"shelf {first} {second}";
                    },
                    shelf => TypedResults.Ok(shelf)
                )
        );
        Add(
            "/shelf/1/2",
            new Get("/shelf/{first}/{second}")
                .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
                .Responding(
                    (first, second, cancel) =>
                        Task.FromResult(cancel.CanBeCanceled ? $"shelf {first} {second}" : "no token"),
                    shelf => TypedResults.Ok(shelf)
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
                    shelf => TypedResults.Ok(shelf)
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
                    shelf => TypedResults.Ok(shelf)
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
                    async (first, second, third) =>
                    {
                        await Task.Yield();
                        return $"shelf {first} {second} {third}";
                    },
                    shelf => TypedResults.Ok(shelf)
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
                        Task.FromResult(cancel.CanBeCanceled ? $"shelf {first} {second} {third}" : "no token"),
                    shelf => TypedResults.Ok(shelf)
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
                    shelf => TypedResults.Ok(shelf)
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
                    shelf => TypedResults.Ok(shelf)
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
                    async (first, second, third, fourth) =>
                    {
                        await Task.Yield();
                        return $"shelf {first} {second} {third} {fourth}";
                    },
                    shelf => TypedResults.Ok(shelf)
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
                        Task.FromResult(cancel.CanBeCanceled ? $"shelf {first} {second} {third} {fourth}" : "no token"),
                    shelf => TypedResults.Ok(shelf)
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
                    shelf => TypedResults.Ok(shelf)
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
                    shelf => TypedResults.Ok(shelf)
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
                    async (first, second, third, fourth, fifth) =>
                    {
                        await Task.Yield();
                        return $"shelf {first} {second} {third} {fourth} {fifth}";
                    },
                    shelf => TypedResults.Ok(shelf)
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
                        Task.FromResult(cancel.CanBeCanceled ? $"shelf {first} {second} {third} {fourth} {fifth}" : "no token"),
                    shelf => TypedResults.Ok(shelf)
                )
        );
    }
}
