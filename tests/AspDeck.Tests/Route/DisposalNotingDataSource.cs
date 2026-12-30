using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Primitives;

namespace AspDeck.Tests.Route;

/// <summary>
/// No endpoints, with a note of each disposal.
/// </summary>
public sealed class DisposalNotingDataSource(ICollection<string> disposals) : EndpointDataSource, IDisposable
{
    public override IReadOnlyList<Endpoint> Endpoints => [];

    public override IChangeToken GetChangeToken() => NullChangeToken.Singleton;

    public void Dispose() => disposals.Add("disposed");
}
