using AspDeck.CaseAnswer;
using AspDeck.Http;
using AspDeck.Route;
using Xunit;

namespace AspDeck.Tests.Route;

/// <summary>
/// Paths below /shelf with none to three numbers, each with a route that names a method with a Task of a text.
/// </summary>
public sealed class NamedMethodRoutes : TheoryData<string, IRoute>
{
    public NamedMethodRoutes()
    {
        Add(
            "/shelf",
            new Get("/shelf")
                .Taking()
                .Responding(Shelf, new Ok())
        );
        Add(
            "/shelf",
            new Get("/shelf")
                .Taking()
                .Responding(ShelfCancellable, new Ok())
        );
        Add(
            "/shelf/1",
            new Get("/shelf/{first}")
                .Taking(new RouteValue<int>("first"))
                .Responding(ShelfOf, new Ok())
        );
        Add(
            "/shelf/1",
            new Get("/shelf/{first}")
                .Taking(new RouteValue<int>("first"))
                .Responding(ShelfOfCancellable, new Ok())
        );
        Add(
            "/shelf/1/2",
            new Get("/shelf/{first}/{second}")
                .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
                .Responding(ShelfOfTwo, new Ok())
        );
        Add(
            "/shelf/1/2",
            new Get("/shelf/{first}/{second}")
                .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
                .Responding(ShelfOfTwoCancellable, new Ok())
        );
        Add(
            "/shelf/1/2/3",
            new Get("/shelf/{first}/{second}/{third}")
                .Taking(
                    new RouteValue<int>("first"),
                    new RouteValue<int>("second"),
                    new RouteValue<int>("third")
                ).Responding(ShelfOfThree, new Ok())
        );
        Add(
            "/shelf/1/2/3",
            new Get("/shelf/{first}/{second}/{third}")
                .Taking(
                    new RouteValue<int>("first"),
                    new RouteValue<int>("second"),
                    new RouteValue<int>("third")
                ).Responding(ShelfOfThreeCancellable, new Ok())
        );

        static Task<string> Shelf() =>
            Task.FromResult("shelf");

        static Task<string> ShelfCancellable(CancellationToken cancel) =>
            Task.FromResult(cancel.CanBeCanceled ? "shelf" : "no token");

        static Task<string> ShelfOf(int first) =>
            Task.FromResult($"shelf {first}");

        static Task<string> ShelfOfCancellable(int first, CancellationToken cancel) =>
            Task.FromResult(cancel.CanBeCanceled ? $"shelf {first}" : "no token");

        static Task<string> ShelfOfTwo(int first, int second) =>
            Task.FromResult($"shelf {first} {second}");

        static Task<string> ShelfOfTwoCancellable(int first, int second, CancellationToken cancel) =>
            Task.FromResult(cancel.CanBeCanceled ? $"shelf {first} {second}" : "no token");

        static Task<string> ShelfOfThree(int first, int second, int third) =>
            Task.FromResult($"shelf {first} {second} {third}");

        static Task<string> ShelfOfThreeCancellable(int first, int second, int third, CancellationToken cancel) =>
            Task.FromResult(cancel.CanBeCanceled ? $"shelf {first} {second} {third}" : "no token");
    }
}
