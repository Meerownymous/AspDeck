namespace AspDeck.Ingredient;

/// <summary>
/// URL that an app listens on.
/// </summary>
public sealed class Url(Func<string> url) : IngredientEnvelope(
    new AsIngredient(Place.Address, app => app.Urls.Add(url()))
)
{
    /// <summary>
    /// URL that an app listens on, given as text.
    /// </summary>
    public Url(string url) : this(() => url)
    { }

    /// <summary>
    /// URL that an app listens on, given as a Uri.
    /// </summary>
    public Url(Uri url) : this(url.ToString)
    { }
}
