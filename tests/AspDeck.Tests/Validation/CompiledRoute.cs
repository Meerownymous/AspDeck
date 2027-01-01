using System.Reflection;
using AspDeck.Route;
using AspDeck.Tests.Rules;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.Extensions.DependencyInjection;
using Tonga;

namespace AspDeck.Tests.Validation;

/// <summary>
/// Route that a piece of C# declares as the class ShopRoute.
/// </summary>
public sealed class CompiledRoute(IText code) : RouteEnvelope(
    endpoints =>
    {
        using var services =
            new ServiceCollection()
                .AddSingleton(
                    typeof(IRoute),
                    Compiled(
                        new CodeCompilationScalar(code)
                            .Value()
                    ).GetTypes()
                        .Single(known => known.Name == "ShopRoute")
                ).BuildServiceProvider();
        services
            .GetRequiredService<IRoute>()
            .Map(endpoints);
    }
)
{
    private static Assembly Compiled(CSharpCompilation compilation)
    {
        using var bytes = new MemoryStream();
        var outcome = compilation.Emit(bytes);
        return
            outcome.Success
                ? Assembly.Load(bytes.ToArray())
                : throw new InvalidOperationException(string.Join("\n", outcome.Diagnostics));
    }
}
