using AspDeck.Feature;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that logs an exception and answers with the result of a function.
/// </summary>
// It throws as it is configured if the app has another one.
public sealed class OnError(
    Func<Exception, IResult> exceptionAsAnswer,
    params IFeature<ExceptionHandlerOptions>[] features
) : IngredientEnvelope(
    new OnePerPurposeIngredient(
        "error handling",
        nameof(OnError),
        new AsIngredient(
            Place.OnError,
            app =>
            {
                var options =
                    new ExceptionHandlerOptions
                    {
                        // ASP.NET takes a 404 for a failed answer otherwise.
                        AllowStatusCode404Response = true,
                        ExceptionHandler = context =>
                            exceptionAsAnswer(
                                context.Features.GetRequiredFeature<IExceptionHandlerFeature>().Error
                            ).ExecuteAsync(context)
                    };
                new JoinedFeature<ExceptionHandlerOptions>(features)
                    .Configure(options, app.Environment);
                app.UseExceptionHandler(options);
            }
        )
    )
)
{
    /// <summary>
    /// Answers 500 without details.
    /// </summary>
    public OnError(params IFeature<ExceptionHandlerOptions>[] features) : this(
        _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError),
        features
    )
    { }
}
