using Microsoft.AspNetCore.Http;

namespace AspDeck.Http;

/// <summary>
/// Result with a status and, as JSON, only what the declared class of the value shows.
/// </summary>
// A value of a derived class keeps its further values to itself. If the value is declared as object, everything goes out.
public sealed class DeclaredJsonResult<T>(T value, int status) : IResult
{
    public Task ExecuteAsync(HttpContext httpContext)
    {
        httpContext.Response.StatusCode = status;
        return httpContext.Response.WriteAsJsonAsync(value, httpContext.RequestAborted);
    }
}
