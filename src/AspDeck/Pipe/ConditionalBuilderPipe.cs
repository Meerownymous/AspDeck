using Microsoft.AspNetCore.Builder;

namespace AspDeck.Pipe;

/// <summary>
/// Pipe that changes an app builder only if a condition holds.
/// </summary>
public sealed class ConditionalBuilderPipe(
    Func<WebApplicationBuilder,bool> condition, 
    IPipe<WebApplicationBuilder> inner
) : PipeEnvelope<WebApplicationBuilder>(
    new ConditionalPipe<WebApplicationBuilder>(condition, inner)
)
{ }