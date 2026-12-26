using System.Text.Json;

namespace AspDeck.Tests.Route;

/// <summary>
/// Note of any JSON, null included.
/// </summary>
public sealed record FreeNote(string Author, JsonElement Content);
