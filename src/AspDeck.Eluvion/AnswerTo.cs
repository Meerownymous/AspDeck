using AspDeck.Feature;
using Eluvion;
using Microsoft.Extensions.DependencyInjection;
using Replycate;

namespace AspDeck.Eluvion;

/// <summary>
/// Feature that sets the answer of the whole app to one kind of refusal.
/// </summary>
// An answer to NoSuch also counts for each NoSuch<T>, unless that one has its own. If a refusal gets several answers, the last
// one counts.
public sealed class AnswerTo<TRefusal>(ICaseAnswer answer) : FeatureEnvelope<IServiceCollection>(
    (services, _) => services.AddKeyedSingleton<ICaseAnswer>(typeof(TRefusal), answer)
) where TRefusal : IRefusal;
