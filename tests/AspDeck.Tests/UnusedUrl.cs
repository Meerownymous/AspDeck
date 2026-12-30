using System.Net;
using System.Net.Sockets;
using Tonga.Text;

namespace AspDeck.Tests;

/// <summary>
/// Local URL with a port that nobody listens on.
/// </summary>
public sealed class UnusedUrl() : TextEnvelope(
    new Sticky(() =>
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return $"http://{listener.LocalEndpoint}";
    })
);
