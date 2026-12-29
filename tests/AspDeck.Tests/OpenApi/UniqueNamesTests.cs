using AspDeck.OpenApi;
using Xunit;

namespace AspDeck.Tests.OpenApi;

public sealed class UniqueNamesTests
{
    [Theory]
    [InlineData("Shop Tea", "Shop Tea")]
    [InlineData("Shop Shop Shop", "Shop Shop2 Shop3")]
    [InlineData("Shop Shop Shop2", "Shop Shop2 Shop22")]
    [InlineData("Shop2 Shop Shop", "Shop2 Shop Shop3")]
    public void NumberWhatCameBefore(string names, string uniqueNames) =>
        Assert.Equal(
            uniqueNames,
            string.Join(
                ' ',
                new UniqueNames(
                    names.Split(' ')
                )
            )
        );
}
