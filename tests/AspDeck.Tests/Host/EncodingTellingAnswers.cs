using System.IO.Compression;
using AspDeck.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Hosting;
using Tonga.Text;

namespace AspDeck.Tests.Host;

/// <summary>
/// Answers of a running host that name how each one is compressed, such as "br: Green tea".
/// </summary>
public sealed class EncodingTellingAnswers(string acceptedEncodings, IHost host) : AnswersEnvelope(async request =>
    {
        using var client = host.GetTestClient();
        request.Headers.TryAddWithoutValidation("Accept-Encoding", acceptedEncodings);
        using var response = await client.SendAsync(request);
        var encoding =
            new Joined(
                ", ",
                response.Content.Headers.ContentEncoding.DefaultIfEmpty("plain")
            ).Str();
        using var text =
            new StreamReader(
                Decompressed(encoding, await response.Content.ReadAsStreamAsync())
            );
        return new Answer(response.StatusCode, $"{encoding}: {await text.ReadToEndAsync()}");
    }
)
{
    private static Stream Decompressed(string encoding, Stream body) =>
        encoding switch
        {
            "br" => new BrotliStream(body, CompressionMode.Decompress),
            "gzip" => new GZipStream(body, CompressionMode.Decompress),
            _ => body
        };
}
