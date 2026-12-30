using AspDeck.Ingredient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Validation;

namespace AspDeck.Tests.Validation;

/// <summary>
/// Validation of ASP.NET that an app adds itself.
/// </summary>
public sealed class AddedValidation(Action<ValidationOptions> configure) : IngredientEnvelope(
    new AsIngredient(app => app.Services.AddValidation(configure))
)
{
    /// <summary>
    /// Validation without options.
    /// </summary>
    public AddedValidation() : this(_ => { })
    { }
}
