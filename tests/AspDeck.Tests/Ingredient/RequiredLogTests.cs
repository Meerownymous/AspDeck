using AspDeck.Feature;
using AspDeck.Ingredient;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AspDeck.Tests.Ingredient;

// The tests of one collection take turns, for the error output is shared.
[Collection("Error output")]
public sealed class RequiredLogTests
{
    [Fact]
    public async Task RefusesLogWithoutTarget()
    {
        var builder = WebApplication.CreateBuilder([]);
        builder.Logging.ClearProviders();
        await using var app = builder.Build();

        Assert.Throws<InvalidOperationException>(() =>
            new RequiredLog()
                .Configure(app, Place.Address)
        );
    }

    [Fact]
    public async Task WarnsOfLogLevelOfNone()
    {
        var standardError = Console.Error;
        using var printed = new StringWriter();
        var builder = WebApplication.CreateBuilder([]);
        builder.Configuration["Logging:LogLevel:Default"] = "None";
        // On Windows ASP.NET has an event log that None leaves on.
        new Log(new ConsoleTarget())
            .Configure(builder);
        await using var app = builder.Build();
        Console.SetError(printed);
        new RequiredLog()
            .Configure(app, Place.Address);
        Console.SetError(standardError);

        Assert.Contains("The log is turned off for AspDeck.WebApp", printed.ToString());
    }
}
