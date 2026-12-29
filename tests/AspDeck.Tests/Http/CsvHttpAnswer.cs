using AspDeck.Http;
using AspDeck.Tests.Route;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace AspDeck.Tests.Http;

/// <summary>
/// Orders as CSV.
/// </summary>
public sealed class CsvHttpAnswer(IAsyncEnumerable<Order> orders) : HttpAnswerEnvelope(
    new AsHttpAnswer(
        async (CancellationToken cancel) =>
            TypedResults.Text(
                string.Join(
                    "\n",
                    await orders
                        .Select(order => $"{order.Id}")
                        .ToListAsync(cancel)
                ),
                "text/csv"
            ),
        endpoint => endpoint.Produces<string>(200, "text/csv")
    )
);
