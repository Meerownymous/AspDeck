using AspDeck.Host;
using AspDeck.Ingredient;
using AspDeck.Testing;
using Microsoft.AspNetCore.Builder;
using Tonga;

namespace AspDeck.Tests.Host;

/// <summary>
/// App that runs in a directory with the given texts as its files.
/// </summary>
public sealed class FrontendApp(
    IScalar<DirectoryInfo> directory,
    (string Path, string Text)[] files,
    params IIngredient[] ingredients
) : HostEnvelope(
    () =>
        new TestedApp(
            () =>
            {
                WriteFiles(directory.Value(), files);
                return WebApplication.CreateBuilder(
                    new WebApplicationOptions { ContentRootPath = directory.Value().FullName }
                );
            },
            ingredients
        )
)
{
    private static void WriteFiles(DirectoryInfo directory, (string Path, string Text)[] files)
    {
        foreach (var file in files)
        {
            var target = new FileInfo($"{directory.FullName}/{file.Path}");
            Directory.CreateDirectory($"{target.DirectoryName}");
            File.WriteAllText(target.FullName, file.Text);
        }
    }
}
