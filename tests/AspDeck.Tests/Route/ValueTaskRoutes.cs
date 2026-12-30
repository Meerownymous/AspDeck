using AspDeck.CaseAnswer;
using AspDeck.Http;
using AspDeck.Route;
using Xunit;

namespace AspDeck.Tests.Route;

/// <summary>
/// Routes that each call a method with a ValueTask.
/// </summary>
public sealed class ValueTaskRoutes : TheoryData<IRoute>
{
    public ValueTaskRoutes()
    {
        Add(
            new Delete("/shelf")
                .Taking()
                .Responding(
                    () => ValueTask.CompletedTask,
                    new NoContent()
                )
        );
        Add(
            new Delete("/shelf/{first}")
                .Taking(new RouteValue<int>("first"))
                .Responding(
                    _ => ValueTask.CompletedTask,
                    new NoContent()
                )
        );
        Add(
            new Delete("/shelf/{first}/{second}")
                .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
                .Responding(
                    (_, _) => ValueTask.CompletedTask,
                    new NoContent()
                )
        );
        Add(
            new Delete("/shelf/{first}/{second}/{third}")
                .Taking(
                    new RouteValue<int>("first"),
                    new RouteValue<int>("second"),
                    new RouteValue<int>("third")
                ).Responding(
                    (_, _, _) => ValueTask.CompletedTask,
                    new NoContent()
                )
        );
        Add(
            new Delete("/shelf")
                .Taking()
                .Responding(new MemoryStream().DisposeAsync, new NoContent())
        );
        Add(
            new Delete("/shelf")
                .Taking()
                .Responding(() => ValueTask.FromResult("shelf"), new NoContent())
        );
    }
}
