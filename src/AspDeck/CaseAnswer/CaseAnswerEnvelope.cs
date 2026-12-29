using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace AspDeck.CaseAnswer;

/// <summary>
/// Answer to one case that behaves as the given one.
/// </summary>
public abstract class CaseAnswerEnvelope(ICaseAnswer inner) : ICaseAnswer
{
    public IResult Result<T>(T value) => inner.Result(value);

    public void Describe<T>(EndpointBuilder endpoint) => inner.Describe<T>(endpoint);
}
