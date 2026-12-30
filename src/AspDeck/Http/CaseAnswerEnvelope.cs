using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace AspDeck.Http;

/// <summary>
/// Answer to one outcome that behaves like the given one.
/// </summary>
public abstract class CaseAnswerEnvelope(ICaseAnswer inner) : ICaseAnswer
{
    public IResult Result<T>(T value) => inner.Result(value);

    public void Describe<T>(EndpointBuilder endpoint) => inner.Describe<T>(endpoint);
}
