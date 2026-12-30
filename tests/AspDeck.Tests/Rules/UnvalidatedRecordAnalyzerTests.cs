using AspDeck.Rules;
using Xunit;

namespace AspDeck.Tests.Rules;

public sealed class UnvalidatedRecordAnalyzerTests
{
    [Theory]
    [InlineData(
        "public sealed record NewCrate([Range(1, 99)] int Count);",
        "new Post(\"/crates\").Taking(new JsonBody<NewCrate>()).Responding(crate => 1, new Ok200())"
    )]
    [InlineData(
        "public sealed record NewCrate([Range(1, 99)] int Count);",
        "new Post(\"/crates\").Taking(new JsonBody<List<NewCrate>>()).Responding(crate => 1, new Ok200())"
    )]
    [InlineData(
        "public sealed record NewCrate([Range(1, 99)] int Count);",
        "new Post(\"/crates\").Taking(new JsonBody<NewCrate[]>()).Responding(crate => 1, new Ok200())"
    )]
    [InlineData(
        "public sealed record NewCrate([Range(1, 99)] int Count);",
        "new Put(\"/crates/{id}\").Taking(new RouteValue<Guid>(\"id\"), new JsonBody<NewCrate>()).Responding((id, crate) => 1, new Ok200())"
    )]
    [InlineData(
        "public sealed record NewCrate([Range(1, 99)] int Count);",
        "new Post(\"/crates\", (NewCrate crate) => 1)"
    )]
    [InlineData(
        "public sealed record NewCrate([Range(1, 99)] int Count);",
        "new Put(\"/crates\", (IReadOnlyList<NewCrate> crates) => 1)"
    )]
    [InlineData(
        "public sealed record NewCrate([Range(1, 99)] int Count);",
        "new Patch(\"/crates\", (NewCrate crate) => 1)"
    )]
    [InlineData(
        "public sealed record NewCrate([Range(1, 99)] int Count);",
        "new HttpMethodRoute(\"QUERY\", \"/crates\", ([FromBody] NewCrate crate) => 1)"
    )]
    [InlineData(
        "public sealed record NewCrate([Range(1, 99)] int Count);",
        "new Post(\"/crates\", new AsHttpAnswer((NewCrate crate) => 1))"
    )]
    [InlineData(
        "public sealed record NewCrate([Range(1, 99)] int Count);",
        "new Get(\"/crates\", ([FromBody] NewCrate crate) => 1)"
    )]
    [InlineData(
        "public sealed record NewCrate([Range(1, 99)] int Count);",
        "new Get(\"/crates\", ([AsParameters] NewCrate crate) => 1)"
    )]
    [InlineData(
        "public sealed record NewCrate([Range(1, 99)] int Count);",
        "new Get(\"/crates\").Taking(new ParameterRequestValue<int>(keep => ([AsParameters] NewCrate crate, HttpContext request) => keep(request, crate.Count))).Responding(count => count, new Ok200())"
    )]
    [InlineData(
        "public sealed record NewCrate([property: Range(1, 99)] int Count);",
        "new Post(\"/crates\").Taking(new JsonBody<NewCrate>()).Responding(crate => 1, new Ok200())"
    )]
    [InlineData(
        "public readonly record struct NewCrate([Range(1, 99)] int Count);",
        "new Post(\"/crates\", (NewCrate? crate) => 1)"
    )]
    [InlineData(
        "public sealed class NewCrate { [Required] public string Item { get; set; } = \"\"; }",
        "new Post(\"/crates\").Taking(new JsonBody<NewCrate>()).Responding(crate => 1, new Ok200())"
    )]
    [InlineData(
        "public sealed class EvenAttribute : RangeAttribute { public EvenAttribute() : base(2, 98) { } } public sealed record NewCrate([Even] int Count);",
        "new Post(\"/crates\").Taking(new JsonBody<NewCrate>()).Responding(crate => 1, new Ok200())"
    )]
    [InlineData(
        "public sealed record NewCrate(int Count) : IValidatableObject { public IEnumerable<ValidationResult> Validate(ValidationContext context) => []; }",
        "new Post(\"/crates\").Taking(new JsonBody<NewCrate>()).Responding(crate => 1, new Ok200())"
    )]
    [InlineData(
        "public sealed class FairAttribute : ValidationAttribute { } [Fair] public sealed record NewCrate(int Count);",
        "new Post(\"/crates\").Taking(new JsonBody<NewCrate>()).Responding(crate => 1, new Ok200())"
    )]
    [InlineData(
        "[ValidatableType] public record Box([Range(1, 99)] int Count); public sealed record NewCrate(int Count) : Box(Count);",
        "new Post(\"/crates\").Taking(new JsonBody<NewCrate>()).Responding(crate => 1, new Ok200())"
    )]
    [InlineData(
        "[ValidatableType] public sealed record Tea([Range(1, 99)] int Count); public sealed record NewCrate(Tea Tea);",
        "new Post(\"/crates\").Taking(new JsonBody<NewCrate>()).Responding(crate => 1, new Ok200())"
    )]
    [InlineData(
        "[ValidatableType] sealed record NewCrate([Range(1, 99)] int Count);",
        "new Post(\"/crates\").Taking(new JsonBody<NewCrate>()).Responding(crate => 1, new Ok200())"
    )]
    [InlineData(
        "public sealed record NewCrate([Range(1, 99)] int Count) { public static ValueTask<NewCrate> BindAsync(HttpContext request) => new(new NewCrate(1)); }",
        "new Get(\"/crates\", (NewCrate crate) => 1)"
    )]
    [InlineData(
        "sealed record Tea([Range(1, 99)] int Count); sealed record NewCrate(Tea Tea);",
        "new Post(\"/crates\", (NewCrate crate) => 1)"
    )]
    [InlineData(
        "[ValidatableType] sealed record Cart(NewCrate Crate); public sealed record NewCrate([Range(1, 99)] int Count);",
        "new Post(\"/crates\", (NewCrate crate) => 1)"
    )]
    [InlineData(
        "[ValidatableType, JsonDerivedType(typeof(NewCrate), \"crate\")] public record Box; sealed record NewCrate([Range(1, 99)] int Count) : Box;",
        "new Post(\"/crates\", (NewCrate crate) => 1)"
    )]
    [InlineData(
        "public sealed record NewCrate([Range(1, 99)] int Count); public sealed class Crates : List<NewCrate>;",
        "new Post(\"/crates\").Taking(new JsonBody<Crates>()).Responding(crate => 1, new Ok200())"
    )]
    [InlineData(
        "public readonly record struct NewCrate([Range(1, 99)] int Count);",
        "new Post(\"/crates\").Taking(new JsonBody<List<NewCrate?>>()).Responding(crate => 1, new Ok200())"
    )]
    [InlineData(
        "public sealed record NewCrate([Range(1, 99)] int Count) { public static NewCrate TryParse(string text) => new(1); }",
        "new Post(\"/crates\").Taking(new JsonBody<NewCrate>()).Responding(crate => 1, new Ok200())"
    )]
    [InlineData(
        "[JsonDerivedType(typeof(Card), \"card\")] public interface IPay; public sealed record Card([Range(1, 99)] int Digits) : IPay; public sealed record NewCrate(IPay Pay);",
        "new Post(\"/crates\").Taking(new JsonBody<NewCrate>()).Responding(crate => 1, new Ok200())"
    )]
    [InlineData(
        "public sealed record NewCrate([Range(1, 99)] int Count); [ValidatableType, JsonDerivedType(typeof(Secret), \"secret\")] public record Box; sealed record Secret(NewCrate Crate) : Box;",
        "new Post(\"/crates\").Taking(new JsonBody<NewCrate>()).Responding(crate => 1, new Ok200())"
    )]
    public void WarnsOfUncheckedRule(string records, string route)
    {
        Assert.Equal(
            [
                "ASP.NET checks no rule in 'NewCrate'. "
                + "Mark it with [ValidatableType], as a public record or class, and call AddValidation."
            ],
            new ReportedMessages(
                new UnvalidatedRecordAnalyzer(),
                new RouteCode(route, records)
            )
        );
    }

    [Theory]
    [InlineData(
        "[ValidatableType] public sealed record NewCrate([Range(1, 99)] int Count);",
        "new Post(\"/crates\").Taking(new JsonBody<NewCrate>()).Responding(crate => 1, new Ok200())"
    )]
    [InlineData(
        "[ValidatableType] public sealed record NewCrate([Range(1, 99)] int Count);",
        "new Post(\"/crates\", (NewCrate crate) => 1)"
    )]
    [InlineData(
        "[ValidatableType] public sealed record NewCrate([Range(1, 99)] int Count);",
        "new Post(\"/crates\").Taking(new JsonBody<List<NewCrate>>()).Responding(crate => 1, new Ok200())"
    )]
    [InlineData(
        "public sealed record NewCrate([Display(Name = \"Pieces\")] int Count);",
        "new Post(\"/crates\").Taking(new JsonBody<NewCrate>()).Responding(crate => 1, new Ok200())"
    )]
    [InlineData(
        "public sealed record NewCrate([Range(1, 99)] int Count); [ValidatableType] public sealed record Cart(NewCrate Crate);",
        "new Post(\"/crates\").Taking(new JsonBody<NewCrate>()).Responding(crate => 1, new Ok200())"
    )]
    [InlineData(
        "public sealed record NewCrate([Range(1, 99)] int Count); public sealed record Shelf(NewCrate Crate); [ValidatableType] public sealed record Cart(IReadOnlyList<Shelf> Shelves);",
        "new Post(\"/crates\").Taking(new JsonBody<NewCrate>()).Responding(crate => 1, new Ok200())"
    )]
    [InlineData(
        "public record NewCrate([Range(1, 99)] int Count); [ValidatableType] public sealed record Cart(int Count) : NewCrate(Count);",
        "new Post(\"/crates\").Taking(new JsonBody<NewCrate>()).Responding(crate => 1, new Ok200())"
    )]
    [InlineData(
        "[ValidatableType, JsonDerivedType(typeof(NewCrate), \"crate\")] public record Box; public sealed record NewCrate([Range(1, 99)] int Count) : Box;",
        "new Post(\"/crates\").Taking(new JsonBody<NewCrate>()).Responding(crate => 1, new Ok200())"
    )]
    [InlineData(
        "public sealed record Pallet<T>([Range(1, 99)] int Count); [ValidatableType] public sealed record Cart(Pallet<int> Pallet);",
        "new Post(\"/crates\").Taking(new JsonBody<Pallet<int>>()).Responding(crate => 1, new Ok200())"
    )]
    [InlineData(
        "public sealed record NewCrate([SkipValidation, Range(1, 99)] int Count);",
        "new Post(\"/crates\").Taking(new JsonBody<NewCrate>()).Responding(crate => 1, new Ok200())"
    )]
    [InlineData(
        "public sealed record NewCrate([property: JsonIgnore, Range(1, 99)] int Count = 1);",
        "new Post(\"/crates\").Taking(new JsonBody<NewCrate>()).Responding(crate => 1, new Ok200())"
    )]
    [InlineData(
        "public sealed record NewCrate([Range(1, 99)] int Count) { public static bool TryParse(string text, out NewCrate crate) { crate = new NewCrate(1); return true; } }",
        "new Get(\"/crates/{crate}\", (NewCrate crate) => 1)"
    )]
    [InlineData(
        "public sealed class ShopOptions { [Required] public string Name { get; set; } = \"\"; }",
        "new Get(\"/crates\", (ShopOptions options) => 1)"
    )]
    [InlineData(
        "public sealed class ShopOptions { [Required] public string Name { get; set; } = \"\"; }",
        "new Post(\"/crates\", ([FromServices] ShopOptions options) => 1)"
    )]
    [InlineData(
        "",
        "new Post(\"/crates/{count}\", ([Range(1, 99)] int count) => 1)"
    )]
    [InlineData(
        "public sealed record Node(Node[] Nodes, List<Node> Others);",
        "new Post(\"/crates\").Taking(new JsonBody<Node>()).Responding(crate => 1, new Ok200())"
    )]
    [InlineData(
        "[ValidatableType] public sealed record NewCrate([Range(1, 99)] int Count); public sealed class Crates : List<NewCrate>;",
        "new Post(\"/crates\").Taking(new JsonBody<Crates>()).Responding(crate => 1, new Ok200())"
    )]
    [InlineData(
        "public sealed record NewCrate([Range(1, 99)] int Count); [ValidatableType] public sealed class Crates : List<NewCrate>;",
        "new Post(\"/crates\").Taking(new JsonBody<NewCrate>()).Responding(crate => 1, new Ok200())"
    )]
    [InlineData(
        "[ValidatableType] public sealed record Cart(IPay Pay); [JsonDerivedType(typeof(NewCrate), \"crate\")] public interface IPay; public sealed record NewCrate([Range(1, 99)] int Count) : IPay;",
        "new Post(\"/crates\").Taking(new JsonBody<NewCrate>()).Responding(crate => 1, new Ok200())"
    )]
    [InlineData(
        "public sealed class NoteAttribute : Attribute; public sealed class ShopOptions { [Required] public string Name { get; set; } = \"\"; }",
        "new Get(\"/crates\", ([Note] ShopOptions options) => 1)"
    )]
    [InlineData(
        "public sealed record Node<T>(T Item, Node<List<T>>[] Nodes, List<Node<List<T>>> Others);",
        "new Post(\"/crates\").Taking(new JsonBody<Node<int>>()).Responding(crate => 1, new Ok200())"
    )]
    [InlineData(
        "public interface IPay { [Range(1, 99)] int Digits { get; } } public sealed record NewCrate(IPay Pay);",
        "new Post(\"/crates\", (NewCrate crate) => 1)"
    )]
    public void LetsOtherValuePass(string records, string route)
    {
        Assert.Empty(
            new ReportedMessages(
                new UnvalidatedRecordAnalyzer(),
                new RouteCode(route, records)
            )
        );
    }

    [Theory]
    [InlineData("NewParcel", 0)]
    [InlineData("ParcelAddress", 0)]
    [InlineData("UnmarkedParcel", 1)]
    public void KnowsMarksOfOtherProject(string record, int warnings)
    {
        Assert.Equal(
            warnings,
            new ReportedMessages(
                new UnvalidatedRecordAnalyzer(),
                new RouteCode($"new Post(\"/\", (AspDeck.Tests.Http.{record} parcel) => 1)")
            ).Count()
        );
    }

    [Theory]
    [InlineData("new Post(\"/crates\", (NewCrate crate) => 1)", "crate")]
    [InlineData("new Post(\"/crates\").Taking(new JsonBody<NewCrate>()).Responding(crate => 1, new Ok200())", "new JsonBody<NewCrate>()")]
    public void WarnsAtValue(string route, string place)
    {
        Assert.Equal(
            [place],
            new ReportedDiagnostics(
                new UnvalidatedRecordAnalyzer(),
                new RouteCode(route, "public sealed record NewCrate([Range(1, 99)] int Count);")
            ).Select(diagnostic =>
                $"{diagnostic.Location.SourceTree}"
                    .Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length)
            )
        );
    }
}
