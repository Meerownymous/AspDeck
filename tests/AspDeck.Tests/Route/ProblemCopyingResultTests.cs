using System.Text;
using AspDeck.Route;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AspDeck.Tests.Route;

public sealed class ProblemCopyingResultTests
{
    [Theory]
    [InlineData("problem")]
    [InlineData("validation")]
    [InlineData("typed validation")]
    [InlineData("validation of MVC")]
    public async Task GivesEachRequestItsOwnNumber(string kind)
    {
        const int ROUNDS = 20;
        const int RACERS = 16;
        var errors = new Dictionary<string, string[]> { ["tea"] = ["cold"] };
        var result =
            new ProblemCopyingResult(
                kind switch
                {
                    "validation" => Results.ValidationProblem(errors),
                    "typed validation" => TypedResults.ValidationProblem(errors),
                    "validation of MVC" => Results.Problem(new ValidationProblemDetails(errors)),
                    _ => Results.Problem(title: "cold", statusCode: 404)
                }
            );
        await using var services =
            new ServiceCollection()
                .AddLogging()
                .AddProblemDetails(options =>
                    options.CustomizeProblemDetails = problem =>
                        problem.ProblemDetails.Extensions[$"request {problem.HttpContext.TraceIdentifier}"] = "cold"
                ).BuildServiceProvider();
        var answers = new List<string>();
        for (var round = 0; round < ROUNDS; round++)
        {
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var racers =
                Enumerable.Range(0, RACERS)
                    .Select(async racer =>
                    {
                        await gate.Task;
                        using var body = new MemoryStream();
                        var request = new DefaultHttpContext { RequestServices = services, TraceIdentifier = $"{racer}" };
                        request.Response.Body = body;
                        await result.ExecuteAsync(request);
                        return $"{racer}: {Encoding.UTF8.GetString(body.ToArray())}";
                    }).ToArray();
            gate.SetResult();
            foreach (var answer in await Task.WhenAll(racers))
                answers.Add(answer);
        }

        Assert.All(
            answers,
            answer => Assert.Matches("^(\\d+): (?!.*request.*request)\\{.*cold.*\"request \\1\":\"cold\".*\\}$", answer)
        );
    }

    [Fact]
    public async Task HandsOnOtherResults()
    {
        await using var services =
            new ServiceCollection()
                .AddLogging()
                .BuildServiceProvider();
        var request = new DefaultHttpContext { RequestServices = services };
        await new ProblemCopyingResult(
            Results.StatusCode(410)
        ).ExecuteAsync(request);

        Assert.Equal(410, request.Response.StatusCode);
    }
}
