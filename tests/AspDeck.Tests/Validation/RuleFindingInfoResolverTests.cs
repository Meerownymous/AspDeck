using System.ComponentModel.DataAnnotations;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Http;
using AspDeck.Tests.Todos;
using AspDeck.Validation;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Validation;
using Xunit;

namespace AspDeck.Tests.Validation;

public sealed class RuleFindingInfoResolverTests
{
    [Theory]
    [ClassData(typeof(RuledRecords))]
    public async Task ValidatesRecordOfFunctionAndMethod(string records, string body, string expected)
    {
        var answers =
            new PostedParcelAnswers(
                body,
                new Routes(
                    new CompiledRoute(new NewOrderCode(records))
                )
            );

        Assert.All(
            await Task.WhenAll(
                answers.Answer("/function"),
                answers.Answer("/method")
            ),
            answer => Assert.Contains(expected, answer.Body)
        );
    }

    [Theory]
    [InlineData("tea", false)]
    [InlineData("order", false)]
    [InlineData("request", false)]
    [InlineData("ruledTea", true)]
    [InlineData("ruledOrder", true)]
    [InlineData("skippedOrder", false)]
    public void KnowsParameterWithRuleAlone(string parameter, bool expected)
    {
        var function =
            (
                string tea,
                NewTodo order,
                HttpContext request,
                [MinLength(3)] string ruledTea,
                OrderedTea ruledOrder,
                [SkipValidation] OrderedTea skippedOrder
            ) => 1;

        Assert.Equal(
            expected,
            new RuleFindingInfoResolver(_ => false)
                .TryGetValidatableParameterInfo(
                    function.Method
                        .GetParameters()
                        .Single(known => known.Name == parameter),
                    out _
                )
        );
    }
}
