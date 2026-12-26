using System.Net;
using System.Net.Sockets;
using Tonga.Text;

namespace AspDeck.Tests;

/// <summary>
/// Local URL with a port nobody listens on.
/// </summary>
public sealed class FreeUrl() : TextEnvelope(
    new Sticky(
        new AsText(() =>
        {
            using var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            return $"http://{listener.LocalEndpoint}";
        })
    )
);
