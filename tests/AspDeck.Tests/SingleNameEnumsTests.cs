using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using AspDeck.Tests.Http;
using Xunit;

namespace AspDeck.Tests;

public sealed class SingleNameEnumsTests
{
    [Fact]
    public void RefusesListAfterUseOfEqualOptions()
    {
        var options = new JsonSerializerOptions { TypeInfoResolver = new DefaultJsonTypeInfoResolver() };
        options.Converters.Add(new SingleNameEnums(options, new JsonStringEnumConverter()));
        JsonSerializer.Serialize(Color.Orange, new JsonSerializerOptions(options));

        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Color>("\"Orange,Yellow\"", options));
    }

    [Theory]
    [InlineData(Color.Orange, "{\"ORANGE\":1}")]
    [InlineData(Color.Striped, "{\"black, white\":1}")]
    public void WritesKeyAsOptionsWant(Color color, string expected)
    {
        var options =
            new JsonSerializerOptions
            {
                DictionaryKeyPolicy = JsonNamingPolicy.SnakeCaseUpper,
                TypeInfoResolver = new DefaultJsonTypeInfoResolver()
            };
        options.Converters.Add(new SingleNameEnums(options, new JsonStringEnumConverter()));

        Assert.Equal(
            expected,
            JsonSerializer.Serialize(new Dictionary<Color, int> { [color] = 1 }, options)
        );
    }
}
