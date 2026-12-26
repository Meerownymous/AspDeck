using AspDeck.Pipe;
using Microsoft.AspNetCore.Builder;

namespace AspDeck.Host;

/// <summary>
/// Pipe that changes an app builder only if a condition holds.
/// </summary>
public sealed class ConditionalBuilderPipe(
    Func<WebApplicationBuilder,bool> condition, 
    IPipe<WebApplicationBuilder> consequence
) : PipeEnvelope<WebApplicationBuilder>(
    new ConditionalPipe<WebApplicationBuilder>(condition, consequence)
)
{ }