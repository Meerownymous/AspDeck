namespace AspDeck.OpenApi;

/// <summary>
/// Smarts that set an option of a description.
/// </summary>
public static class OpenApiDescriptionSmarts
{
    /// <summary>
    /// Description that has each closed route too.
    /// </summary>
    public static OpenApiDescription WithClosed(this OpenApiDescription description) =>
        new OpenApiDescription(description, new ShownClosedRoutes());
}
