using AspDeck.Feature;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that logs an exception and answers with the result of a function.
/// </summary>
// It throws during configuration if the app has another one.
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
                        AllowStatusCode404Response = true,
                        ExceptionHandler = context =>
                            exceptionAsAnswer(context.Features.GetRequiredFeature<IExceptionHandlerFeature>().Error)
                                .ExecuteAsync(context)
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
    /// Answers 500 without details, or the status of a body that ASP.NET refuses, such as 413.
    /// </summary>
    public OnError(params IFeature<ExceptionHandlerOptions>[] features) : this(
        exception =>
            Results.Problem(
                statusCode: exception is BadHttpRequestException refusal
                    ? refusal.StatusCode
                    : StatusCodes.Status500InternalServerError
            ),
        features
    )
    { }
}
