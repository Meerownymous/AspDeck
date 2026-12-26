using AspDeck.Ingredient;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace AspDeck.Log;

/// <summary>
/// Log of exceptions that requests throw.
/// </summary>
public sealed class ExceptionLog() :
    IngredientEnvelope(
        new AsIngredient(
            app =>
            {
                app.UseMiddleware<ExceptionLoggingMiddleware>();
                return app;
            }
        )
    )
{
    /// <summary>
    /// Middleware that logs an exception and throws it on.
    /// </summary>
    public class ExceptionLoggingMiddleware(RequestDelegate next, ILogger<ExceptionLoggingMiddleware> logger)
    {
        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await next(context);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "An unhandled exception has occurred.");
                throw;
            }
        }
    }
}