using Application.Dictionary;
using FluentAssertions;
using Server.Common;

namespace Tests;

public class WordTypesParserTests
{
    [Theory]
    [InlineData("noun", WordTypes.Noun)]
    [InlineData("noun,verb", WordTypes.Noun | WordTypes.Verb)]
    [InlineData(" Adjective , NOUN ", WordTypes.Adjective | WordTypes.Noun)]
    [InlineData("noun,verb,adjective", WordTypes.All)]
    [InlineData("", WordTypes.All)]
    [InlineData("pizza", WordTypes.All)]
    [InlineData("pizza,verb", WordTypes.Verb)]
    [InlineData(null, WordTypes.All)]
    public void Parse_csv_string(string? input, WordTypes expected) =>
        WordTypesParser.Parse(input).Should().Be(expected);

    [Fact]
    public void Parse_list_with_csv_items() =>
        WordTypesParser.Parse(["noun", "verb,adjective"]).Should().Be(WordTypes.All);

    [Fact]
    public void Parse_null_list_returns_all() =>
        WordTypesParser.Parse((IEnumerable<string>?)null).Should().Be(WordTypes.All);
}
