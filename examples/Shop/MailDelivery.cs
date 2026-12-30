using AspDeck;
using AspDeck.Ingredient;
using AspDeck.Retry;

namespace Shop;

/// <summary>
/// Delivery of waiting mails, with four tries for each.
/// </summary>
public sealed class MailDelivery(
    IJobs<Mail> mails,
    Func<Mail, CancellationToken, Task> send,
    TimeProvider clock
) : IngredientEnvelope(
    new JobWorker<Mail>(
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
