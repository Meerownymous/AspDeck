using AspDeck.Http;
using AspDeck.Route;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace AspDeck.Tests.Route;

/// <summary>
/// Paths below /shelf with none to three numbers, each with a route whose only outcome a function answers.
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
    }
}
