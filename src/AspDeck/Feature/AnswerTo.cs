using Microsoft.Extensions.DependencyInjection;
using Replycate;

namespace AspDeck.Feature;

/// <summary>
/// Feature that sets the answer of the whole app to one kind of refusal.
/// </summary>
// An answer to NoSuch also counts for each NoSuch<T>.
public sealed class AnswerTo<TRefusal>(ICaseAnswer answer) : FeatureEnvelope<IServiceCollection>(
    (services, _) => services.AddKeyedSingleton<ICaseAnswer>(typeof(TRefusal), answer)
) where TRefusal : IRefusal;
