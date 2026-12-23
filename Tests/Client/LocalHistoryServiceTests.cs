using Client.Services;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;
using Shared.Models;

namespace Tests.ClientTests;

public class LocalHistoryServiceTests
{
    private readonly FakeJsRuntime _js = new();
    private readonly LocalHistoryService _service;

    public LocalHistoryServiceTests()
    {
        _service = new LocalHistoryService(_js, NullLogger<LocalHistoryService>.Instance);
    }

    [Fact]
    public async Task GetHistoryAsync_returns_empty_list_when_nothing_is_stored()
    {
        var history = await _service.GetHistoryAsync();

        history.Should().BeEmpty();
        _service.IsEnabled.Should().BeTrue();
    }

    [Fact]
    public async Task SaveEntryAsync_puts_the_newest_entry_first_and_stores_it()
    {
        var first = NewEntry("rocket", "banana");
        var second = NewEntry("cloud", "fast");

        await _service.SaveEntryAsync(first);
        await _service.SaveEntryAsync(second);

        var reloaded = await new LocalHistoryService(_js, NullLogger<LocalHistoryService>.Instance).GetHistoryAsync();
        reloaded.Select(e => e.Id).Should().Equal(second.Id, first.Id);
        reloaded[1].Words.Should().Equal("rocket", "banana");
    }

    [Fact]
    public async Task Stored_json_uses_the_spec_format()
    {
        await _service.SaveEntryAsync(NewEntry("rocket"));

        var json = _js.Storage[LocalHistoryService.StorageKey];
        json.Should().Contain("\"id\":").And.Contain("\"words\":[\"rocket\"]")
            .And.Contain("\"ideas\":").And.Contain("\"text\":").And.Contain("\"generatedAt\":")
            .And.Contain("\"createdAt\":");
    }

    [Fact]
    public async Task AppendIdeaAsync_adds_the_idea_to_the_same_entry()
    {
        var entry = NewEntry("rocket");
        await _service.SaveEntryAsync(entry);

        var added = await _service.AppendIdeaAsync(entry.Id, new IdeaRecord("Second idea", DateTimeOffset.UtcNow));

        added.Should().BeTrue();
        var reloaded = await new LocalHistoryService(_js, NullLogger<LocalHistoryService>.Instance).GetHistoryAsync();
        reloaded.Should().ContainSingle();
        reloaded[0].Ideas.Select(i => i.Text).Should().Equal("First idea", "Second idea");
    }

    [Fact]
    public async Task AppendIdeaAsync_returns_false_for_an_unknown_entry()
    {
        var added = await _service.AppendIdeaAsync(Guid.NewGuid(), new IdeaRecord("Idea", DateTimeOffset.UtcNow));

        added.Should().BeFalse();
        _js.SetItemCalls.Should().Be(0);
    }

    [Fact]
    public async Task JS_failure_turns_history_off_and_keeps_entries_in_memory()
    {
        _js.Failure = new JSException("localStorage is not available");

        var history = await _service.GetHistoryAsync();
        var entry = NewEntry("rocket");
        await _service.SaveEntryAsync(entry);
        var added = await _service.AppendIdeaAsync(entry.Id, new IdeaRecord("Second idea", DateTimeOffset.UtcNow));

        history.Should().BeEmpty();
        _service.IsEnabled.Should().BeFalse();
        added.Should().BeTrue();
        _service.Entries.Should().ContainSingle().Which.Ideas.Should().HaveCount(2);
    }

    [Fact]
    public async Task Broken_json_in_storage_gives_empty_history_and_is_overwritten_on_save()
    {
        _js.Storage[LocalHistoryService.StorageKey] = "{ not json";

        var history = await _service.GetHistoryAsync();
        await _service.SaveEntryAsync(NewEntry("rocket"));

        history.Should().BeEmpty();
        _service.IsEnabled.Should().BeTrue();
        var reloaded = await new LocalHistoryService(_js, NullLogger<LocalHistoryService>.Instance).GetHistoryAsync();
        reloaded.Should().ContainSingle();
    }

    [Fact]
    public async Task Old_entries_without_condition_still_load()
    {
        _js.Storage[LocalHistoryService.StorageKey] =
            """[{"id":"7f0c3a52-6a4f-4c43-9b8e-2f4f8d7f1a01","words":["rocket"],"ideas":[{"text":"Old idea","generatedAt":"2026-01-01T10:00:00+00:00"}],"createdAt":"2026-01-01T10:00:00+00:00"}]""";

        var history = await _service.GetHistoryAsync();

        var entry = history.Should().ContainSingle().Subject;
        entry.Words.Should().Equal("rocket");
        entry.Condition.Should().BeNull();
        entry.Ideas.Should().ContainSingle().Which.Text.Should().Be("Old idea");
    }

    [Fact]
    public async Task Condition_is_saved_and_loaded_with_the_entry()
    {
        var entry = new HistoryEntry
        {
            Words = ["rocket"],
            Condition = "Only software products",
            Ideas = [new IdeaRecord("Idea", DateTimeOffset.UtcNow)]
        };

        await _service.SaveEntryAsync(entry);

        _js.Storage[LocalHistoryService.StorageKey].Should().Contain("\"condition\":\"Only software products\"");
        var reloaded = await new LocalHistoryService(_js, NullLogger<LocalHistoryService>.Instance).GetHistoryAsync();
        reloaded.Should().ContainSingle().Which.Condition.Should().Be("Only software products");
    }

    private static HistoryEntry NewEntry(params string[] words) => new()
    {
        Words = words,
        Ideas = [new IdeaRecord("First idea", DateTimeOffset.UtcNow)]
    };
}
