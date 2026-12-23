using Client.Services;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;

namespace Tests.ClientTests;

public class LocalConditionServiceTests
{
    private readonly FakeJsRuntime _js = new();
    private readonly LocalConditionService _service;

    public LocalConditionServiceTests()
    {
        _service = new LocalConditionService(_js, NullLogger<LocalConditionService>.Instance);
    }

    [Fact]
    public async Task LoadAsync_returns_null_when_nothing_is_saved()
    {
        var condition = await _service.LoadAsync();

        condition.Should().BeNull();
    }

    [Fact]
    public async Task SaveAsync_stores_the_trimmed_condition_and_LoadAsync_reads_it()
    {
        await _service.SaveAsync("  Only software products ");

        _js.Storage[LocalConditionService.StorageKey].Should().Be("Only software products");
        var loaded = await new LocalConditionService(_js, NullLogger<LocalConditionService>.Instance).LoadAsync();
        loaded.Should().Be("Only software products");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SaveAsync_with_empty_value_removes_the_saved_condition(string? value)
    {
        await _service.SaveAsync("Only software products");

        await _service.SaveAsync(value);

        _js.Storage.Should().NotContainKey(LocalConditionService.StorageKey);
        _js.RemoveItemCalls.Should().Be(1);
    }

    [Fact]
    public async Task Storage_failure_does_not_throw()
    {
        _js.Failure = new JSException("localStorage is not available");

        var save = () => _service.SaveAsync("Only software products");
        await save.Should().NotThrowAsync();
        var loaded = await _service.LoadAsync();

        loaded.Should().BeNull();
    }
}
