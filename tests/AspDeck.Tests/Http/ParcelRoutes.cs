using AspDeck.CaseAnswer;
using AspDeck.Eluvion;
using AspDeck.Http;
using AspDeck.Route;
using AspDeck.Tests.Eluvion;
using Microsoft.AspNetCore.Http;

namespace AspDeck.Tests.Http;

/// <summary>
/// Routes that note a new parcel by a function, a method and a use case.
/// </summary>
public sealed class ParcelRoutes(List<NewParcel> notes) : RouteEnvelope(
    new JoinedRoute(
        new Post("/function", (NewParcel parcel) => Note(notes, parcel)),
        new Post("/method")
            .Taking(new JsonBody<NewParcel>())
            .Responding(parcel => Note(notes, parcel), new Ok()),
        new Post("/use-case",
            new WishNoting<NewParcel>(notes)
                .Taking(new JsonBody<NewParcel>())
                .Responding(TypedResults.Ok, _ => TypedResults.NotFound())
        ),
        new Post("/shops/{shop}/function", (int shop, NewParcel parcel) => Note(notes, parcel)),
        new Post("/shops/{shop}/method")
            .Taking(new RouteValue<int>("shop"), new JsonBody<NewParcel>())
            .Responding((_, parcel) => Note(notes, parcel), new Ok()),
        new Post("/shops/{shop}/use-case",
            new WishNoting<NewParcel>(notes)
                .Taking(
                    new MethodRequestValue<(int, NewParcel), NewParcel>(
                        new JoinedRequestValue<int, NewParcel>(
                            new RouteValue<int>("shop"),
                            new JsonBody<NewParcel>()
                        ),
                        values => values.Item2
                    )
                ).Responding(TypedResults.Ok, _ => TypedResults.NotFound())
        ),
        new RouteGroup("/group",
            new Post("/function", (NewParcel parcel) => Note(notes, parcel)),
            new RouteGroup("/{shop}",
                new Post("/method")
                    .Taking(new JsonBody<NewParcel>(), new RouteValue<int>("shop"))
                    .Responding((parcel, _) => Note(notes, parcel), new Ok()),
                new Post("/use-case",
                    new WishNoting<NewParcel>(notes)
                        .Taking(new JsonBody<NewParcel>())
                        .Responding(TypedResults.Ok, _ => TypedResults.NotFound())
                )
            )
        )
    )
)
{
    private static NewParcel Note(List<NewParcel> notes, NewParcel parcel)
    {
        notes.Add(parcel);
        return parcel;
    }
}
