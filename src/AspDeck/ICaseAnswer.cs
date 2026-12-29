using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace AspDeck;

/// <summary>
/// Answer to one case of an outcome.
/// </summary>
public interface ICaseAnswer
{
    /// <summary>
    /// Result for the value of the case.
    /// </summary>
    IResult Result<T>(T value);

    /// <summary>
    /// Adds the status and the body to the description of the given endpoint.
    /// </summary>
    void Describe<T>(EndpointBuilder endpoint);
}
