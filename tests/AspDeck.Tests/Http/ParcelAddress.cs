using System.ComponentModel.DataAnnotations;

namespace AspDeck.Tests.Http;

/// <summary>
/// Address with a short town.
/// </summary>
public sealed record ParcelAddress([StringLength(10)] string Town);
