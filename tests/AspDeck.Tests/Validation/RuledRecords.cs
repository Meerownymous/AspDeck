using Xunit;

namespace AspDeck.Tests.Validation;

/// <summary>
/// Records with a rule, each with a body and the answer of a route to it.
/// </summary>
public sealed class RuledRecords : TheoryData<string, string, string>
{
    public RuledRecords()
    {
        var count = "The field Count must be between 1 and 99.";
        var item = "public sealed record Item([Range(1, 99)] int Count);";
        Add(
            "public sealed record NewOrder([Range(1, 99)] int Count);",
            """{"count":5}""",
            "ran"
        );
        Add(
            "public sealed record NewOrder([Range(1, 99)] int Count);",
            """{"count":0}""",
            Errors("Count", count)
        );
        Add(
            "public sealed record NewOrder([property: Range(1, 99)] int Count);",
            """{"count":0}""",
            Errors("Count", count)
        );
        Add(
            "public sealed record NewOrder { [Range(1, 99)] public int Count { get; init; } }",
            """{"count":0}""",
            Errors("Count", count)
        );
        Add(
            "public sealed class NewOrder { [Range(1, 99)] public int Count { get; set; } }",
            """{"count":0}""",
            Errors("Count", count)
        );
        Add(
            "public sealed class NewOrder([Range(1, 99)] int count) { public int Count => count; }",
            """{"count":0}""",
            Errors("Count", count)
        );
        Add(
            "public readonly record struct NewOrder([Range(1, 99)] int Count);",
            """{"count":0}""",
            Errors("Count", count)
        );
        Add(
            "public struct NewOrder { [Range(1, 99)] public int Count { get; set; } }",
            """{"count":0}""",
            Errors("Count", count)
        );
        Add(
            "sealed record NewOrder([Range(1, 99)] int Count);",
            """{"count":0}""",
            Errors("Count", count)
        );
        Add(
            $"public sealed record NewOrder(Item Item); {item}",
            """{"item":{"count":0}}""",
            Errors("Item.Count", count)
        );
        Add(
            "sealed record NewOrder(Item Item); sealed record Item([Range(1, 99)] int Count);",
            """{"item":{"count":0}}""",
            Errors("Item.Count", count)
        );
        Add(
            $"public sealed record NewOrder(Item[] Items); {item}",
            """{"items":[{"count":1},{"count":0}]}""",
            Errors("Items[1].Count", count)
        );
        Add(
            $"public sealed record NewOrder(List<Item> Items); {item}",
            """{"items":[{"count":0}]}""",
            Errors("Items[0].Count", count)
        );
        Add(
            $"public sealed record NewOrder(IReadOnlyList<Item> Items); {item}",
            """{"items":[{"count":0}]}""",
            Errors("Items[0].Count", count)
        );
        Add(
            $"public sealed record NewOrder(IEnumerable<Item> Items); {item}",
            """{"items":[{"count":0}]}""",
            Errors("Items[0].Count", count)
        );
        Add(
            $"public sealed record NewOrder(List<Item[]> Items); {item}",
            """{"items":[[],[{"count":1},{"count":0}]]}""",
            Errors("Items[1][1].Count", count)
        );
        Add(
            $"public sealed record NewOrder(Dictionary<string, Item> Items); {item}",
            """{"items":{"tea":{"count":0}}}""",
            Errors("Items[0].Value.Count", count)
        );
        Add(
            $"public sealed record NewOrder(Page<Item> Page); public sealed record Page<T>(T Content); {item}",
            """{"page":{"content":{"count":0}}}""",
            Errors("Page.Content.Count", count)
        );
        Add(
            "public sealed record NewOrder(Item? Item); public readonly record struct Item([Range(1, 99)] int Count);",
            """{"item":{"count":0}}""",
            Errors("Item.Count", count)
        );
        Add(
            $"public sealed record NewOrder(Item Item = null); {item}",
            """{}""",
            "ran"
        );
        Add(
            "public record Box { [Range(1, 99)] public int Count { get; init; } } public sealed record NewOrder(string Tea) : Box;",
            """{"tea":"green","count":0}""",
            Errors("Count", count)
        );
        Add(
            "public record Box(int Count); public sealed record NewOrder([Range(1, 99)] int Count) : Box(Count);",
            """{"count":0}""",
            Errors("Count", count)
        );
        Add(
            "public record Box { [Range(1, 99)] public virtual int Count { get; init; } } public sealed record NewOrder : Box { public override int Count { get; init; } }",
            """{"count":0}""",
            Errors("Count", count)
        );
        Add(
            "public interface ICounted { [Range(1, 99)] int Count { get; } } public sealed record NewOrder(int Count) : ICounted;",
            """{"count":0}""",
            Errors("Count", count)
        );
        Add(
            "[JsonDerivedType(typeof(Crate), \"crate\")] public record NewOrder; public sealed record Crate([Range(1, 99)] int Count) : NewOrder;",
            """{"$type":"crate","count":0}""",
            Errors("Count", count)
        );
        Add(
            "public sealed record NewOrder(IPay Pay); [JsonDerivedType(typeof(Cash), \"cash\")] public interface IPay; sealed record Cash([Range(1, 99)] int Count) : IPay;",
            """{"pay":{"$type":"cash","count":0}}""",
            Errors("Pay.Count", count)
        );
        Add(
            "public sealed record NewOrder(int From, int To) : IValidatableObject { public IEnumerable<ValidationResult> Validate(ValidationContext context) => From > To ? [new(\"Turn them.\", [nameof(From)])] : []; }",
            """{"from":2,"to":1}""",
            Errors("From", "Turn them.")
        );
        Add(
            "public sealed class FairAttribute : ValidationAttribute { protected override ValidationResult IsValid(object value, ValidationContext context) => new(\"Unfair.\", [\"Count\"]); } [Fair] public sealed record NewOrder(int Count);",
            """{"count":0}""",
            Errors("Count", "Unfair.")
        );
        Add(
            "public sealed record NewOrder([Display(Name = \"Number of teas\"), Range(1, 99)] int Count);",
            """{"count":0}""",
            Errors("Count", "The field Number of teas must be between 1 and 99.")
        );
        Add(
            "public sealed record NewOrder(Login Login); public sealed record Login(string Secret, [property: Compare(\"Secret\")] string Again);",
            """{"login":{"secret":"a","again":"a"}}""",
            "ran"
        );
        Add(
            "public sealed record NewOrder(Login Login); public sealed record Login(string Secret, [property: Compare(\"Secret\")] string Again);",
            """{"login":{"secret":"a","again":"b"}}""",
            Errors("Login.Again", "'Again' and 'Secret' do not match.")
        );
        Add(
            "public sealed record NewOrder([Required] string Tea);",
            """{"tea":""}""",
            Errors("Tea", "The Tea field is required.")
        );
        Add(
            "public sealed record NewOrder([Range(1, 9)] int Count, string Tea, string Note = \"\");",
            """{"count":1}""",
            Errors("tea", "The value is missing.")
        );
        Add(
            "public sealed record NewOrder(int Price, int Count) { [Range(1, 99)] public int Sum => Price * Count; }",
            """{"price":100,"count":1}""",
            Errors("Sum", "The field Sum must be between 1 and 99.")
        );
        Add(
            "public sealed record NewOrder([Range(1, 99)] int Count) { public static NewOrder None => throw new Exception(); public int this[int index] => throw new Exception(); public Item First => throw new Exception(); public Item[] Rest => throw new Exception(); } public sealed record Item([Range(1, 9)] int Count);",
            """{"count":1}""",
            "ran"
        );
        Add(
            "public sealed record NewOrder(int Count) { [JsonIgnore, Range(1, 99)] public int Known { get; init; } [JsonIgnore] public Item Item { get; init; } = new(0); } public sealed record Item([Range(1, 9)] int Count);",
            """{"count":1}""",
            "ran"
        );
        Add(
            "public record Box { public int Count { get; init; } } public sealed record NewOrder([Range(1, 9)] int Teas) : Box { [Range(1, 9)] public new string Count { get; init; } = \"\"; }",
            """{"teas":1}""",
            "ran"
        );
        Add(
            "public sealed record NewOrder(int Count) { [Range(1, 9)] public int Share => 9 / Count; }",
            """{"count":0}""",
            Errors("Share", "The value cannot be read.")
        );
        Add(
            "public sealed record NewOrder(int Count) { [Range(1, 9)] public int Teas; [JsonInclude, Range(1, 9)] internal int Cups { get; init; } }",
            """{"count":1}""",
            "ran"
        );
        Add(
            "public sealed class NewOrder { public int Teas { get; set; } [Range(1, 9)] public NewOrder Self => this; }",
            """{"teas":1}""",
            Errors("Self", "The field Self must be between 1 and 9.")
        );
        Add(
            "public sealed class NewOrder { public NewOrder() { Self = this; } public NewOrder Self { get; } [Range(1, 9)] public int Count { get; set; } }",
            """{"count":1}""",
            "ran"
        );
        Add(
            "public sealed record NewOrder([Range(1, 9)] int Count, NewOrder[] Children);",
            """{"count":1,"children":[{"count":0,"children":[]}]}""",
            Errors("Children[0].Count", "The field Count must be between 1 and 9.")
        );
        Add(
            "public sealed record NewOrder(Teas Teas); public sealed class Teas : List<Cups>; public sealed class Cups : List<Teas>;",
            """{"teas":[[]]}""",
            "ran"
        );
        Add(
            "public sealed record NewOrder(JsonElement Raw, JsonNode Node, object Any, [Range(1, 9)] int Count);",
            """{"raw":{"a":[1]},"node":{"a":[1]},"any":{"a":1},"count":1}""",
            "ran"
        );
        Add(
            "public sealed class NewOrder { public System.Collections.Immutable.ImmutableArray<Item> Items { get; init; } } public sealed record Item([Range(1, 99)] int Count);",
            """{}""",
            "ran"
        );
        Add(
            "public sealed class NewOrder { public System.Collections.Immutable.ImmutableArray<Item> Items { get; init; } } public sealed record Item([Range(1, 99)] int Count);",
            """{"items":[{"count":0}]}""",
            Errors("Items[0].Count", count)
        );
        Add(
            "public class Box { [Range(1, 9)] public int Count { get; init; } } public sealed class NewOrder : Box { [Range(1, 99)] public new int Count { get; init; } }",
            """{"count":5}""",
            "ran"
        );
        Add(
            "public class Box { [Required] public virtual string Owner { get; init; } } public sealed class NewOrder : Box { [JsonIgnore] public override string Owner { get; init; } }",
            """{}""",
            "ran"
        );
        Add(
            "public sealed class NewOrder { public Item Item { get => field ?? throw new Exception(); init; } } public sealed record Item([Range(1, 99)] int Count);",
            """{}""",
            "ran"
        );
        Add(
            "public sealed class NewOrder { [JsonConstructor] internal NewOrder([Range(1, 99)] int count) => Count = count; public int Count { get; } }",
            """{"count":0}""",
            Errors("Count", count)
        );
        Add(
            "public sealed record NewOrder(List<IEnumerable<Item>> Items); public sealed record Item([Range(1, 99)] int Count);",
            """{"items":[[{"count":0}]]}""",
            Errors("Items[0][0].Count", count)
        );
        Add(
            "public sealed record NewOrder([Display(Name = \"\"), Range(1, 99)] int Count);",
            """{"count":0}""",
            Errors("Count", count)
        );
    }

    private static string Errors(string key, string message) =>
        $$"""
        "errors":{"{{key}}":["{{message}}"]}
        """;
}
