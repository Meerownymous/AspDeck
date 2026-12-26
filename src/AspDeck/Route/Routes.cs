using AspDeck.Ingredient;
using AspDeck.Pipe;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace AspDeck.Route;

/// <summary>
/// Routes of an app.
/// </summary>
public sealed class Routes(params IPipe<IEndpointRouteBuilder>[] routes) :
    IngredientEnvelope(
        new AsIngredient(
            app =>
            {
                app.UseRouting()
                    .UseEndpoints(endpoints =>
                        new JoinedPipe<IEndpointRouteBuilder>(routes)
                            .Yield(endpoints)
                    );
                return app;
            }
        )
    );