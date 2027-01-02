using AspDeck.Tests.Validation;
using Tonga.Text;

namespace AspDeck.Tests.Ingredient;

/// <summary>
/// C# code of a route that takes an order with a guest and a seat that no constructor sets.
/// </summary>
public sealed class SeatOrderCode() : TextEnvelope(
    new NewOrderCode(
        """
        #nullable enable
        public sealed record NewOrder(string Tea)
        {
            public string Guest { get; init; }
            public Seat Seat { get; init; }
            public Seat[] Spares { get; init; } = [];
            public string Label { get; init; } = Tea;
            public string? Note { get; init; }
            public int Sugars { get; init; }
        }
        public sealed class Seat { public required string Name { get; init; } public string Room { get; set; } }
        """
    )
);
