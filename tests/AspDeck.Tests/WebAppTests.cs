using AspDeck.Ingredient;
using AspDeck.Route;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace AspDeck.Tests;

public sealed class WebAppTests
{
    [Fact]
    public async Task AnswersOnItsRoute()
    {
        using var app =
            new WebApp(
                new Routes(
                    new Get(
                        "/unittest",
                        async context =>
                        {
                            await context.Response.WriteAsync("success");
                            return context.Response;
                        }
                    )
                ),
                new Url("http://localhost:5001")
            );
        using var client = new HttpClient();
        try
        {
            await app.StartAsync();

            Assert.Equal(
                "success",
                await client.GetStringAsync("http://localhost:5001/unittest")
            );
        }
        finally
        {
            await app.StopAsync();
        }
    }
}
