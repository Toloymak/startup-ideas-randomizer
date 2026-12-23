using System.Text;
using Application.Dictionary;
using FluentAssertions;

namespace Tests.Dictionary;

public class WordDictionaryServiceTests
{
    // Loading the lists takes a moment, so all tests share one instance (like the app does).
    private static readonly WordDictionaryService Sut = new();

    [Fact]
    public void Lists_AreLoadedAndNotEmpty()
    {
        Sut.Nouns.Should().HaveCountGreaterThan(1000);
        Sut.Verbs.Should().HaveCountGreaterThan(500);
        Sut.Adjectives.Should().HaveCountGreaterThan(500);
    }

    [Fact]
    public void Lists_ContainOnlyLowercaseLetters()
    {
        Sut.Nouns.Concat(Sut.Verbs).Concat(Sut.Adjectives)
            .Should().OnlyContain(word => word.Length > 0 && word.All(c => c >= 'a' && c <= 'z'));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(10)]
    [InlineData(WordDictionaryService.MaxCount)]
    public async Task GetRandomWordsAsync_ReturnsExactCount(int count)
    {
        var words = await Sut.GetRandomWordsAsync(count, WordTypes.All);

        words.Should().HaveCount(count);
    }

    [Fact]
    public async Task GetRandomWordsAsync_ReturnsNoDuplicates()
    {
        for (var i = 0; i < 200; i++)
        {
            var words = await Sut.GetRandomWordsAsync(WordDictionaryService.MaxCount, WordTypes.All);

            words.Should().OnlyHaveUniqueItems();
        }
    }

    [Fact]
    public async Task GetRandomWordsAsync_NounOnly_ReturnsOnlyNouns()
    {
        var words = await Sut.GetRandomWordsAsync(WordDictionaryService.MaxCount, WordTypes.Noun);

        words.Should().OnlyContain(word => Sut.Nouns.Contains(word));
    }

    [Fact]
    public async Task GetRandomWordsAsync_VerbOnly_ReturnsOnlyVerbs()
    {
        var words = await Sut.GetRandomWordsAsync(WordDictionaryService.MaxCount, WordTypes.Verb);

        words.Should().OnlyContain(word => Sut.Verbs.Contains(word));
    }

    [Fact]
    public async Task GetRandomWordsAsync_AdjectiveOnly_ReturnsOnlyAdjectives()
    {
        var words = await Sut.GetRandomWordsAsync(WordDictionaryService.MaxCount, WordTypes.Adjective);

        words.Should().OnlyContain(word => Sut.Adjectives.Contains(word));
    }

    [Fact]
    public async Task GetRandomWordsAsync_TwoTypes_ReturnsWordsFromEitherList()
    {
        var words = await Sut.GetRandomWordsAsync(WordDictionaryService.MaxCount, WordTypes.Noun | WordTypes.Verb);

        words.Should().OnlyContain(word => Sut.Nouns.Contains(word) || Sut.Verbs.Contains(word));
    }

    [Fact]
    public void Normalize_None_IsAll()
    {
        WordDictionaryService.Normalize(WordTypes.None).Should().Be(WordTypes.All);
        WordDictionaryService.Normalize((WordTypes)64).Should().Be(WordTypes.All);
        WordDictionaryService.Normalize(WordTypes.Verb).Should().Be(WordTypes.Verb);
    }

    [Fact]
    public async Task GetRandomWordsAsync_None_UsesAllLists()
    {
        var seen = new HashSet<string>();
        for (var i = 0; i < 50; i++)
            seen.UnionWith(await Sut.GetRandomWordsAsync(WordDictionaryService.MaxCount, WordTypes.None));

        var all = Sut.Nouns.Concat(Sut.Verbs).Concat(Sut.Adjectives).ToHashSet();
        seen.Should().OnlyContain(word => all.Contains(word));
        // 1000 random picks from all lists: words that are only verbs or only adjectives must show up.
        seen.Should().Contain(word => Sut.Verbs.Contains(word) && !Sut.Nouns.Contains(word));
        seen.Should().Contain(word => Sut.Adjectives.Contains(word) && !Sut.Nouns.Contains(word));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public async Task GetRandomWordsAsync_CountZeroOrLess_Throws(int count)
    {
        var act = () => Sut.GetRandomWordsAsync(count, WordTypes.All);

        await act.Should().ThrowAsync<ArgumentOutOfRangeException>();
    }

    [Theory]
    [InlineData(WordDictionaryService.MaxCount + 1)]
    [InlineData(1000)]
    [InlineData(int.MaxValue)]
    public async Task GetRandomWordsAsync_CountAboveMax_IsClampedToMax(int count)
    {
        var words = await Sut.GetRandomWordsAsync(count, WordTypes.All);

        words.Should().HaveCount(WordDictionaryService.MaxCount);
        words.Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public async Task GetRandomWordsAsync_CancelledToken_Throws()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var act = () => Sut.GetRandomWordsAsync(5, WordTypes.All, cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task GetRandomWordsAsync_ManyThreads_AllGetValidResults()
    {
        var tasks = Enumerable.Range(0, 64)
            .Select(_ => Task.Run(() => Sut.GetRandomWordsAsync(10, WordTypes.All)))
            .ToArray();

        var results = await Task.WhenAll(tasks);

        results.Should().OnlyContain(words => words.Count == 10 && words.Distinct().Count() == 10);
    }

    [Fact]
    public void LoadList_MissingResource_ThrowsWithResourceName()
    {
        var act = () => WordDictionaryService.LoadList(typeof(WordDictionaryService).Assembly, "Missing.words.txt");

        act.Should().Throw<InvalidOperationException>().WithMessage("*Missing.words.txt*");
    }

    [Fact]
    public void ReadList_EmptyContent_ThrowsWithResourceName()
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("\n  \n\n"));

        var act = () => WordDictionaryService.ReadList(stream, "empty.txt");

        act.Should().Throw<InvalidOperationException>().WithMessage("*empty.txt*");
    }

    [Fact]
    public void ReadList_SkipsEmptyLinesAndDuplicates()
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("apple\r\n\r\nbanana\napple\n"));

        var words = WordDictionaryService.ReadList(stream, "fruit.txt");

        words.Should().BeEquivalentTo(["apple", "banana"]);
    }
}
