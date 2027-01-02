using AspDeck.Role;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that adds the roles a function finds for a request, beside those of any other one.
/// </summary>
public sealed class RoleAddingIngredient(Func<HttpContext, Task<string[]>> requestAsRoles) : IngredientEnvelope(
    new AsIngredient(builder =>
        builder.Services
            .AddSingleton(new RoleSource(requestAsRoles))
            .AddTransient<IPolicyEvaluator>(services =>
                services.GetServices<RoleSource>()
                    .Aggregate<RoleSource, IPolicyEvaluator>(
                        ActivatorUtilities.CreateInstance<PolicyEvaluator>(services),
                        (evaluator, source) => new RoleAddingPolicyEvaluator(source.RequestAsRoles, evaluator)
                    )
            )
    )
)
{
    private sealed record RoleSource(Func<HttpContext, Task<string[]>> RequestAsRoles);
}
