using AspDeck;
using AspDeck.Ingredient;
using AspDeck.Retry;

namespace Shop;

/// <summary>
/// Delivery of waiting emails, with four tries for each.
/// </summary>
public sealed class MailDelivery(
    IBacklog<Mail> mails,
    Func<Mail, CancellationToken, Task> send,
    TimeProvider clock
) : IngredientEnvelope(
    new Jobs<Mail>(
        "mails",
        mails,
        send,
        TimeSpan.FromSeconds(1),
        clock
    ).WithRetries(
        new GrowingPauses(
            TimeSpan.FromSeconds(5),
            4
        )
    )
);
