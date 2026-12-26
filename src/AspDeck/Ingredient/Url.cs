namespace AspDeck.Ingredient;

/// <summary>
/// URL an app listens on.
/// </summary>
public sealed class Url: IngredientEnvelope
{
    /// <summary>
    /// URL an app listens on, given as a Uri.
    /// </summary>
    public Url(Uri url) : base(
        new AsIngredient(app =>
        {
            app.Urls.Add(url.ToString());
            return app;
        })
    )
    { }

    /// <summary>
    /// URL an app listens on, given as text.
    /// </summary>
    public Url(string url) : this(new Uri(url))
    { }
}