using AspDeck.Eluvion;
using AspDeck.Http;
using AspDeck.Route;
using Eluvion;

public sealed class SpoonRoutes(IUseCase<int, string> search) : RouteEnvelope(
    new Get("/spoons/{size}",
        search
            .Taking(new RouteValue<int>("size"), size => size > 9 ? 9 : size)
    )
);
