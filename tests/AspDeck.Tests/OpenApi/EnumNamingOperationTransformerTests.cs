using AspDeck.Feature;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.OpenApi;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using AspDeck.Tests.Route;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AspDeck.Tests.OpenApi;

public sealed class EnumNamingOperationTransformerTests
{
    [Theory]
    [InlineData("/query", """{"enum":["Small","Large","ExtraLarge"],"type":"string"}""")]
    [InlineData("/optional", """{"enum":["Small","Large","ExtraLarge"],"type":"string"}""")]
    [InlineData("/default", """{"enum":["Small","Large","ExtraLarge"],"type":"string","default":"ExtraLarge"}""")]
    [InlineData("/several", """{"type":"array","items":{"enum":["Small","Large","ExtraLarge"],"type":"string"}}""")]
    [InlineData("/header", """{"enum":["Small","Large","ExtraLarge"],"type":"string"}""")]
    [InlineData("/path/{size}", """{"enum":["Small","Large","ExtraLarge"],"type":"string"}""")]
    [InlineData("/named/{size}", """{"enum":["Small","Large","ExtraLarge"],"type":"string"}""")]
    public async Task NamesValuesOutsideOfBodyAsInEnum(string path, string schema) =>
        Assert.EndsWith(
            $$"""
            "schema":{{schema}}}]
            """,
            (
                await new JsonPartAnswers(
                    new HostAnswers(
                        new TestedApp(
                            new JsonRules(new CamelCaseEnums()),
                            new Routes(
                                new OpenApiRoute(),
                                new Get("/query", (CupSize size) => "tea"),
                                new Get("/optional", (CupSize? size) => "tea"),
                                new Get("/default", (CupSize size = CupSize.ExtraLarge) => "tea"),
                                new Get("/several", (CupSize[] size) => "tea"),
                                new Get("/header", ([FromHeader] CupSize size) => "tea"),
                                new Get("/path/{size}", (CupSize size) => "tea"),
                                new Get("/named/{size}")
                                    .Taking(new RouteEnum<CupSize>("size"))
                                    .Responding(size => size, new Ok200())
                            )
                        )
                    ),
                    "paths",
                    path,
                    "get",
                    "parameters"
                ).Answer("/openapi.json")
            ).Body
        );

    [Fact]
    public async Task KeepsValueOfSameNameElsewhere() =>
        Assert.EndsWith(
            """{"name":"size","in":"query","required":true,"schema":{"type":"string"}}]""",
            (
                await new JsonPartAnswers(
                    new HostAnswers(
                        new TestedApp(
                            new JsonRules(new CamelCaseEnums()),
                            new Routes(
                                new OpenApiRoute(),
                                new Get(
                                    "/cups/{size}",
                                    (CupSize size, [FromQuery(Name = "size")] string text) => "tea"
                                )
                            )
                        )
                    ),
                    "paths",
                    "/cups/{size}",
                    "get",
                    "parameters"
                ).Answer("/openapi.json")
            ).Body
        );

    [Theory]
    [InlineData("CamelCase", """["small","large","extraLarge"]""")]
    [InlineData("Strict", """["Small","Large","ExtraLarge"]""")]
    public async Task KeepsNamesOfJsonInBody(string rules, string names) =>
        Assert.Equal(
            names,
            (
                await new JsonPartAnswers(
                    new HostAnswers(
                        new TestedApp(
                            new JsonRules(
                                new CamelCaseEnums()
                                    .In(rules == "CamelCase" ? "Production" : "Staging")
                            ),
                            new Routes(
                                new OpenApiRoute(),
                                new Post("/cups", (Cup cup, [FromQuery] CupSize size) => "tea")
                            )
                        )
                    ),
                    "components",
                    "schemas",
                    "CupSize",
                    "enum"
                ).Answer("/openapi.json")
            ).Body
        );

    [Fact]
    public async Task KeepsReferenceToSameNames() =>
        Assert.Equal(
            """[{"name":"size","in":"query","required":true,"schema":{"$ref":"#/components/schemas/CupSize"}}]""",
            (
                await new DescriptionAnswers(
                    new Get("/cups", (CupSize size) => "tea"),
                    "paths",
                    "/cups",
                    "get",
                    "parameters"
                ).Answer("/openapi.json")
            ).Body
        );
}
