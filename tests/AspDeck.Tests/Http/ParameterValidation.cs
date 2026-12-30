using AspDeck.Ingredient;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Tests.Http;

/// <summary>
/// Validation that ASP.NET has for the parameters of a route.
/// </summary>
public sealed class ParameterValidation() : IngredientEnvelope(
    new AsIngredient(app => app.Services.AddValidation())
);
