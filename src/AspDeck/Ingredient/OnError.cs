using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that logs an exception and answers with the result of a function.
/// </summary>
public sealed class OnError(Func<Exception, IResult> exceptionAsAnswer) : IngredientEnvelope(
    new AsIngredient(
        Place.OnError,
        app =>
            app.UseExceptionHandler(
                new ExceptionHandlerOptions
                {
                    ExceptionHandler = context =>
                        exceptionAsAnswer(
                            context.Features.GetRequiredFeature<IExceptionHandlerFeature>().Error
                        ).ExecuteAsync(context)
                }
            )
    )
)
{
    /// <summary>
    /// Answers 500 without details.
    /// </summary>
    public OnError() : this(_ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError))
    { }
}
