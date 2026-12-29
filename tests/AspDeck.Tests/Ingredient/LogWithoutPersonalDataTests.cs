using System.Collections.Concurrent;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using AspDeck.Tests.Logger;
using AspDeck.Tests.Login;
using AspDeck.Tests.LogLine;
using AspDeck.Tests.Route;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class LogWithoutPersonalDataTests
{
    [Theory]
    [InlineData("Order of {Customer}", "Order of { Id = 7 }", "Customer")]
    [InlineData("Order of {@Customer}", "Order of { Id = 7 }", "@Customer")]
    [InlineData("{{Order}} of {Customer,12}", "{Order} of   { Id = 7 }", "Customer")]
    public void WritesNamedFieldsAlone(string pattern, string text, string name)
    {
        var notes = new ConcurrentQueue<string>();
        using var app =
            new NotingApp(
                notes,
                new LogWithoutPersonalData()
                    .Showing<Customer>(customer => new { customer.Id })
            );
        app.Services
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("Shop")
            .LogInformation(pattern, new Customer(7, "ada@shop.example"));

        Assert.EndsWith(
            $$$"""
            Shop: {{{text}}} | [{"key":"{{{name}}}","value":{"id":7}},{"key":"{OriginalFormat}","value":"{{{pattern}}}"}]
            """,
            notes.Last()
        );
    }

    [Fact]
    public void WritesNamedFieldsByConstructor()
    {
        var notes = new ConcurrentQueue<string>();
        using var app =
            new NotingApp(
                notes,
                new LogWithoutPersonalData(
                    new ShownFields<Customer>(customer => customer.Id)
                )
            );
        app.Services
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("Shop")
            .LogInformation("Order of {Customer}", new Customer(7, "ada@shop.example"));

        Assert.Contains("Order of 7 |", notes.Last());
    }

    [Fact]
    public void AddsUpSeveralFunctions()
    {
        var notes = new ConcurrentQueue<string>();
        using var app =
            new NotingApp(
                notes,
                new LogWithoutPersonalData()
                    .Showing<Customer>(customer => customer.Id)
                    .Showing<Drink>(_ => "a drink")
                    .Showing<TimeSpan>(span => span.TotalDays)
            );
        app.Services
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("Shop")
            .LogInformation(
                "{Customer} {Drink} {Span} {Drink} {Nobody}",
                new Customer(7, "ada@shop.example"),
                new Coffee("Mocha", 2),
                TimeSpan.FromDays(2),
                new Coffee("Latte", 1),
                Environment.GetEnvironmentVariable("ASPDECK_UNUSED")
            );

        Assert.Contains("7 a drink 2 a drink (null) |", notes.Last());
    }

    [Fact]
    public void ShowsByLastFunction()
    {
        var notes = new ConcurrentQueue<string>();
        using var app =
            new NotingApp(
                notes,
                new LogWithoutPersonalData()
                    .Showing<Customer>(customer => customer)
                    .Showing<Customer>(customer => customer.Id)
            );
        app.Services
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("Shop")
            .LogInformation("Order of {Customer}", new Customer(7, "ada@shop.example"));

        Assert.Contains("Order of 7 |", notes.Last());
    }

    [Fact]
    public void LooksIntoLists()
    {
        var notes = new ConcurrentQueue<string>();
        var customers = new[] { new Customer(7, "ada@shop.example"), new Customer(8, "ben@shop.example") };
        using var app =
            new NotingApp(
                notes,
                new LogWithoutPersonalData()
                    .Showing<Customer>(customer => customer.Id)
            );
        app.Services
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("Shop")
            .LogInformation(
                "{List} {Query} {Mixed} {Numbers}",
                customers.ToList(),
                customers.Where(customer => customer.Id > 7),
                new object?[] { "tea", Environment.GetEnvironmentVariable("ASPDECK_UNUSED"), customers[0] },
                new[] { 1, 2 }
            );

        Assert.Contains(
            """7, 8 8 tea, (null), 7 1, 2 | [{"key":"List","value":[7,8]},{"key":"Query","value":[8]},""",
            notes.Last()
        );
    }

    [Fact]
    public void WritesGeneratedLineInItsOrder()
    {
        var notes = new ConcurrentQueue<string>();
        using var app =
            new NotingApp(
                notes,
                new LogWithoutPersonalData()
                    .Showing<Customer>(customer => customer.Id)
            );
        app.Services
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("Shop")
            .LogTeas(new Customer(7, "ada@shop.example"), 3);

        Assert.Contains("3 teas for 7 |", notes.Last());
    }

    [Fact]
    public void KeepsFormatsOfOtherValues()
    {
        var notes = new ConcurrentQueue<string>();
        using var app =
            new NotingApp(
                notes,
                new LogWithoutPersonalData()
                    .Showing<Customer>(customer => customer.Id)
            );
        app.Services
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("Shop")
            .LogInformation(
                "{Customer:D3}, {Day:yyyy-MM-dd}, {Price,8:N2}, {Tea,-6}!",
                new Customer(7, "ada@shop.example"),
                new DateOnly(2026, 12, 29),
                1234.5,
                "Chai"
            );

        Assert.Contains("Shop: 007, 2026-12-29, 1,234.50, Chai  ! |", notes.Last());
    }

    [Fact]
    public void WritesNamedFieldsInScopes()
    {
        var notes = new ConcurrentQueue<string>();
        var ada = new Customer(7, "ada@shop.example");
        using var app =
            new NotingApp(
                notes,
                new LogWithoutPersonalData()
                    .Showing<Customer>(customer => new { customer.Id })
            );
        var log =
            app.Services
                .GetRequiredService<ILoggerFactory>()
                .CreateLogger("Shop");
        log.BeginScope("Shop of {Customer}", ada);
        log.BeginScope(ada);
        log.BeginScope(new Dictionary<string, object> { ["Owner"] = ada });

        Assert.Equal(
            [
                """Shop scope: Shop of { Id = 7 } | [{"key":"Customer","value":{"id":7}},{"key":"{OriginalFormat}","value":"Shop of {Customer}"}]""",
                """Shop scope: { Id = 7 } | {"id":7}""",
                """Shop scope: Owner:{ Id = 7 } | [{"key":"Owner","value":{"id":7}}]"""
            ],
            notes.Where(note => note.StartsWith("Shop scope"))
        );
    }

    [Fact]
    public void WritesNamedFieldsInScopesOfConsole()
    {
        var notes = new ConcurrentQueue<string>();
        using var app =
            new TestedApp(
                new LogWithoutPersonalData()
                    .Showing<Customer>(customer => new { customer.Id }),
                new AsIngredient(builder =>
                    builder.Services.AddSingleton<IExternalScopeProvider>(new NotingExternalScopeProvider(notes))
                ),
                new Log(new ConsoleTarget())
            );
        app.Services
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("Shop")
            .BeginScope("Shop of {Customer}", new Customer(7, "ada@shop.example"));

        Assert.Equal("Shop of { Id = 7 }", notes.Last());
    }

    [Fact]
    public void HidesValueWhoseFunctionThrows()
    {
        var notes = new ConcurrentQueue<string>();
        using var app =
            new NotingApp(
                notes,
                new LogWithoutPersonalData()
                    .Showing<Customer>(_ => throw new TimeoutException("ada@shop.example"))
            );
        app.Services
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("Shop")
            .LogInformation("Order of {Customer}", new Customer(7, "ada@shop.example"));

        Assert.EndsWith(
            """Order of [hidden] | [{"key":"Customer","value":"[hidden]"},{"key":"{OriginalFormat}","value":"Order of {Customer}"}]""",
            notes.Last()
        );
    }

    [Fact]
    public void AsksNothingAtLevelThatIsOff()
    {
        var asked = new ConcurrentQueue<int>();
        using var app =
            new NotingApp(
                new ConcurrentQueue<string>(),
                new LogWithoutPersonalData()
                    .Showing<Customer>(customer =>
                    {
                        asked.Enqueue(customer.Id);
                        return customer.Id;
                    }),
                new AsIngredient(builder => builder.Logging.AddFilter("Tea", LogLevel.Warning))
            );
        app.Services
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("Shop")
            .LogInformation("Order of {Customer}", new Customer(7, "ada@shop.example"));
        app.Services
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("Tea")
            .LogInformation("Order of {Customer}", new Customer(8, "ben@shop.example"));

        Assert.Equal([7], asked);
    }

    [Theory]
    [InlineData(true, "The app refused POST /orders/{id} of another website. |")]
    [InlineData(false, "The app refused POST /orders/ada of the origin \"https://ben.example\". |")]
    public async Task HidesPathAndOriginOfRefusedRequest(bool hides, string text)
    {
        var notes = new ConcurrentQueue<string>();
        await new HostAnswers(
            new NotingApp(
                notes,
                new Routes(
                    new Closed(new RoleGivingCookieLogin()),
                    new Post("/orders/{id}", (string id) => id)
                ),
                hides ? new LogWithoutPersonalData() : new JoinedIngredient()
            )
        ).Answer(
            new HttpRequestMessage(HttpMethod.Post, "/orders/ada") { Headers = { { "Origin", "https://ben.example" } } }
        );

        Assert.Single(notes, note => note.Contains(text));
    }

    [Fact]
    public async Task HidesAddressAtLimit()
    {
        var notes = new ConcurrentQueue<string>();
        using var app =
            new VisitedApp(
                new RequestLimit(
                    1,
                    TimeSpan.FromMinutes(1)
                ),
                new LogWithoutPersonalData(),
                new Log(
                    new ProviderTarget(() => new ContentNotingLoggerProvider(notes))
                )
            );
        await app.StartAsync();
        await new RepeatingAnswers(2, new VisitorAnswers("203.0.113.7", app))
            .Answer("/orders");

        Assert.Single(notes, note => note.Contains(": One address has used up its limit and gets 429 for the next 60 seconds. |"));
    }

    [Theory]
    [InlineData("GET", "/orders/zoe?mail=zoe@shop.example")]
    [InlineData("GET", "/zoe/unknown?mail=zoe@shop.example")]
    [InlineData("GET", "/failure/zoe?mail=zoe@shop.example")]
    [InlineData("GET", "/number/zoe?mail=zoe@shop.example")]
    [InlineData("GET", "/closed/zoe?mail=zoe@shop.example")]
    [InlineData("POST", "/orders/zoe?mail=zoe@shop.example")]
    [InlineData("PUT", "/closed/zoe?mail=zoe@shop.example")]
    public async Task KeepsRequestOutOfEveryLine(string method, string url)
    {
        var notes = new ConcurrentQueue<string>();
        using var app =
            new NotingApp(
                notes,
                new LogWithoutPersonalData(),
                new StrictJson(),
                new AllowedOrigins("https://shop.example"),
                new Routes(
                    new Get("/orders/{name}", (string name) => name),
                    new Get("/number/{number}", (int number) => number),
                    new Get("/failure/{name}", string (string name) => throw new TimeoutException()),
                    new Closed(new RoleGivingCookieLogin(), new Get("/closed/{name}", (string name) => name))
                )
            );
        await app.StartAsync();
        await new RunningAnswers(app)
            .Answer(
                new HttpRequestMessage(new HttpMethod(method), url)
                {
                    Headers =
                    {
                        { "Origin", "https://zoe.example" },
                        { "Cookie", "name=zoe" },
                        { "Authorization", "Basic em9lOnpvZQ==" },
                        { "Accept", "text/zoe" }
                    }
                }
            );
        await app.StopAsync();

        Assert.DoesNotContain(
            notes,
            note =>
                note.Contains("zoe", StringComparison.OrdinalIgnoreCase)
                || note.Contains("em9l")
        );
    }

    [Fact]
    public async Task HidesUserAtLimit()
    {
        var notes = new ConcurrentQueue<string>();
        using var app =
            new NotingApp(
                notes,
                new RequestLimit(
                    1,
                    TimeSpan.FromMinutes(1)
                ),
                new LogWithoutPersonalData(),
                new TestLogin("ben"),
                new Routes(
                    new Closed(new RoleGivingCookieLogin(), new Get("/orders", () => "Green tea"))
                )
            );
        await app.StartAsync();
        await new RepeatingAnswers(2, new RunningAnswers(app))
            .Answer("/orders");

        Assert.Single(notes, note => note.Contains(": One user has used up its limit and gets 429 for the next 60 seconds. |"));
    }

    [Theory]
    [InlineData("Sending HTTP request {HttpMethod} {Uri}", 0)]
    [InlineData("Received HTTP response headers after {ElapsedMilliseconds}ms - {StatusCode}", 1)]
    public void LeavesOutAddressesOfHttpClient(string pattern, int lines)
    {
        var notes = new ConcurrentQueue<string>();
        using var app = new NotingApp(notes, new LogWithoutPersonalData());
        app.Services
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("System.Net.Http.HttpClient.mail.ClientHandler")
            .LogInformation(pattern, "7", "https://mail.example/ada");

        Assert.Equal(
            lines,
            notes.Count(note => note.Contains("ClientHandler"))
        );
    }

    [Fact]
    public async Task KeepsPatternOfRouteInLinesOfAspNet()
    {
        var notes = new ConcurrentQueue<string>();
        await new HostAnswers(
            new NotingApp(
                notes,
                new LogWithoutPersonalData(),
                new Routes(new Get("/orders/{name}", (string name) => name))
            )
        ).Answer("/orders/ada");

        Assert.Single(notes, note => note.Contains("Executed endpoint 'HTTP: GET /orders/{name}' |"));
    }

    [Fact]
    public async Task KeepsIdOfRequestInScopes()
    {
        var notes = new ConcurrentQueue<string>();
        await new HostAnswers(
            new NotingApp(
                notes,
                new LogWithoutPersonalData(),
                new Routes(new Get("/orders/{name}", (string name) => name))
            )
        ).Answer("/orders/ada");

        Assert.Matches(
            """^Microsoft.AspNetCore.Hosting.Diagnostics scope: RequestId:[^ ]+ \| \[\{"key":"RequestId","value":"[^"]+"\}\]$""",
            notes.Single(note => note.Contains(" scope: RequestId"))
        );
    }

    [Fact]
    public void HidesFieldsFromEveryTargetInEveryOrder()
    {
        const int TARGETS = 2;
        const int PERMUTATIONS_OF_FOUR = 4 * 3 * 2;
        var notes = new ConcurrentQueue<string>();
        foreach (
            var ingredients in
            new AllPermutations<IIngredient>(
                new LogWithoutPersonalData()
                    .Showing<Customer>(customer => customer.Id),
                new AsIngredient(builder => builder.Logging.AddProvider(new ContentNotingLoggerProvider(notes))),
                new AsIngredient(builder => builder.Services.AddSingleton<ILoggerFactory, LoggerFactory>()),
                new Log(
                    new ProviderTarget(() => new ContentNotingLoggerProvider(notes))
                )
            )
        )
        {
            using var app = new TestedApp(ingredients);
            app.Services
                .GetRequiredService<ILoggerFactory>()
                .CreateLogger("Shop")
                .LogInformation("Order of {Customer}", new Customer(7, "ada@shop.example"));
        }

        Assert.Equal(
            PERMUTATIONS_OF_FOUR * TARGETS,
            notes.Count(note => note.StartsWith("Shop: Order of 7 |"))
        );
    }

    [Fact]
    public void HidesFieldsWithoutLogIngredient()
    {
        var notes = new ConcurrentQueue<string>();
        using var app =
            new TestedApp(
                new LogWithoutPersonalData()
                    .Showing<Customer>(customer => customer.Id),
                new AsIngredient(builder => builder.Logging.AddProvider(new ContentNotingLoggerProvider(notes)))
            );
        app.Services
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("Shop")
            .LogInformation("Order of {Customer}", new Customer(7, "ada@shop.example"));

        Assert.Contains("Order of 7 |", notes.Last());
    }

    [Fact]
    public void HidesFieldsFromTargetAddedLater()
    {
        var notes = new ConcurrentQueue<string>();
        using var app =
            new TestedApp(
                new LogWithoutPersonalData()
                    .Showing<Customer>(customer => customer.Id)
            );
        var log = app.Services.GetRequiredService<ILoggerFactory>();
        log.AddProvider(new ContentNotingLoggerProvider(notes));
        log.CreateLogger("Shop")
            .LogInformation("Order of {Customer}", new Customer(7, "ada@shop.example"));

        Assert.Contains("Order of 7 |", notes.Last());
    }

    [Fact]
    public void RefusesLoggerFactoryThatComesLater()
    {
        using var app =
            new TestedApp(
                new LogWithoutPersonalData(),
                new AsIngredient(builder =>
                    builder.Host.ConfigureContainer<IServiceCollection>((_, services) =>
                        services.AddSingleton<ILoggerFactory, LoggerFactory>()
                    )
                )
            );

        Assert.Contains(
            "logs past it",
            Assert.Throws<InvalidOperationException>(() => app.Services).Message
        );
    }

    [Fact]
    public void KeepsTagsOfActivityOutOfScopes()
    {
        using var app =
            new TestedApp(
                new LogWithoutPersonalData(),
                new AsIngredient(builder =>
                    builder.Logging.Configure(options =>
                        options.ActivityTrackingOptions =
                            ActivityTrackingOptions.TraceId | ActivityTrackingOptions.Tags | ActivityTrackingOptions.Baggage
                    )
                )
            );

        Assert.Equal(
            ActivityTrackingOptions.TraceId,
            app.Services
                .GetRequiredService<IOptions<LoggerFactoryOptions>>()
                .Value.ActivityTrackingOptions
        );
    }

    [Fact]
    public async Task RefusesSecondOne()
    {
        using var app = new TestedApp(new LogWithoutPersonalData(), new LogWithoutPersonalData());

        Assert.Contains(
            "personal data in the log, and this one has 2",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }
}
