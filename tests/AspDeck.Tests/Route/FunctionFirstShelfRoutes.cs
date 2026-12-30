using AspDeck.Http;
using AspDeck.Route;
using Microsoft.AspNetCore.Http;
using OneOf;
using Xunit;

namespace AspDeck.Tests.Route;

/// <summary>
/// Paths below /shelf with zero to five numbers, each with a route that answers its first outcome with a function.
/// </summary>
public sealed class FunctionFirstShelfRoutes : TheoryData<string, IRoute>
{
    public FunctionFirstShelfRoutes()
    {
        Add(
            "/shelf",
            new Get("/shelf")
                .Taking()
                .Responding(
                    () => (OneOf<string, int>)"shelf",
                    shelf => TypedResults.Ok(shelf),
                    new NotFound404()
                )
        );
        Add(
            "/shelf",
            new Get("/shelf")
                .Taking()
                .Responding(
                    () => Task.FromResult<OneOf<string, int>>("shelf"),
                    shelf => TypedResults.Ok(shelf),
                    new NotFound404()
                )
        );
        Add(
            "/shelf",
            new Get("/shelf")
                .Taking()
                .Responding(
                    cancel =>
                        Task.FromResult<OneOf<string, int>>(
                            cancel.CanBeCanceled ? "shelf" : "no token"
                        ),
                    shelf => TypedResults.Ok(shelf),
                    new NotFound404()
                )
        );
        Add(
            "/shelf/1",
            new Get("/shelf/{first}")
                .Taking(new RouteValue<int>("first"))
                .Responding(
                    first => (OneOf<string, int>)$"shelf {first}",
                    shelf => TypedResults.Ok(shelf),
                    new NotFound404()
                )
        );
        Add(
            "/shelf/1",
            new Get("/shelf/{first}")
                .Taking(new RouteValue<int>("first"))
                .Responding(
                    first => Task.FromResult<OneOf<string, int>>($"shelf {first}"),
                    shelf => TypedResults.Ok(shelf),
                    new NotFound404()
                )
        );
        Add(
            "/shelf/1",
            new Get("/shelf/{first}")
                .Taking(new RouteValue<int>("first"))
                .Responding(
                    (first, cancel) =>
                        Task.FromResult<OneOf<string, int>>(
                            cancel.CanBeCanceled ? $"shelf {first}" : "no token"
                        ),
                    shelf => TypedResults.Ok(shelf),
                    new NotFound404()
                )
        );
        Add(
            "/shelf/1/2",
            new Get("/shelf/{first}/{second}")
                .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
                .Responding(
                    (first, second) => (OneOf<string, int>)$"shelf {first} {second}",
                    shelf => TypedResults.Ok(shelf),
                    new NotFound404()
                )
        );
        Add(
            "/shelf/1/2",
            new Get("/shelf/{first}/{second}")
                .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
                .Responding(
                    (first, second) => Task.FromResult<OneOf<string, int>>($"shelf {first} {second}"),
                    shelf => TypedResults.Ok(shelf),
                    new NotFound404()
                )
        );
        Add(
            "/shelf/1/2",
            new Get("/shelf/{first}/{second}")
                .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
                .Responding(
                    (first, second, cancel) =>
                        Task.FromResult<OneOf<string, int>>(
                            cancel.CanBeCanceled ? $"shelf {first} {second}" : "no token"
                        ),
                    shelf => TypedResults.Ok(shelf),
                    new NotFound404()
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
                    (first, second, third) => (OneOf<string, int>)$"shelf {first} {second} {third}",
                    shelf => TypedResults.Ok(shelf),
                    new NotFound404()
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
                    (first, second, third) => Task.FromResult<OneOf<string, int>>($"shelf {first} {second} {third}"),
                    shelf => TypedResults.Ok(shelf),
                    new NotFound404()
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
                        Task.FromResult<OneOf<string, int>>(
                            cancel.CanBeCanceled ? $"shelf {first} {second} {third}" : "no token"
                        ),
                    shelf => TypedResults.Ok(shelf),
                    new NotFound404()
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
                    (first, second, third, fourth) => (OneOf<string, int>)$"shelf {first} {second} {third} {fourth}",
                    shelf => TypedResults.Ok(shelf),
                    new NotFound404()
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
                    (first, second, third, fourth) => Task.FromResult<OneOf<string, int>>($"shelf {first} {second} {third} {fourth}"),
                    shelf => TypedResults.Ok(shelf),
                    new NotFound404()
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
                        Task.FromResult<OneOf<string, int>>(
                            cancel.CanBeCanceled ? $"shelf {first} {second} {third} {fourth}" : "no token"
                        ),
                    shelf => TypedResults.Ok(shelf),
                    new NotFound404()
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
                    (first, second, third, fourth, fifth) => (OneOf<string, int>)$"shelf {first} {second} {third} {fourth} {fifth}",
                    shelf => TypedResults.Ok(shelf),
                    new NotFound404()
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
                    (first, second, third, fourth, fifth) => Task.FromResult<OneOf<string, int>>($"shelf {first} {second} {third} {fourth} {fifth}"),
                    shelf => TypedResults.Ok(shelf),
                    new NotFound404()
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
                        Task.FromResult<OneOf<string, int>>(
                            cancel.CanBeCanceled ? $"shelf {first} {second} {third} {fourth} {fifth}" : "no token"
                        ),
                    shelf => TypedResults.Ok(shelf),
                    new NotFound404()
                )
        );
    }
}
