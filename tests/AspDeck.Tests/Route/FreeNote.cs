using System.Text.Json;

namespace AspDeck.Tests.Route;

/// <summary>
/// Note with any JSON as its content, including null.
/// </summary>
public sealed record FreeNote(string Author, JsonElement Content);
