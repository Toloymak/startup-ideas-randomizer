using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Shared.Models;

namespace Client.Services;

/// <summary>
/// Keeps the idea history in the browser localStorage under the key <see cref="StorageKey"/>.
/// The newest entry is first.
/// If localStorage cannot be used, history is turned off: the service logs the error once,
/// keeps the history in memory only for this session and never throws to the page.
/// </summary>
/// <remarks>Call it only after the first render: JS interop is not available during prerender.</remarks>
public sealed class LocalHistoryService(IJSRuntime js, ILogger<LocalHistoryService> logger)
{
    public const string StorageKey = "sir-history";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private List<HistoryEntry> _entries = [];

    /// <summary>False when localStorage failed. History then lives only in memory.</summary>
    public bool IsEnabled { get; private set; } = true;

    /// <summary>The last known history, newest entry first.</summary>
    public IReadOnlyList<HistoryEntry> Entries => _entries;

    /// <summary>Reads the history from localStorage. Returns a copy, newest entry first.</summary>
    public async Task<IReadOnlyList<HistoryEntry>> GetHistoryAsync()
    {
        await ReloadAsync();
        return _entries.ToList();
    }

    /// <summary>Adds a new entry for a new word set at the top. An entry with the same id is replaced.</summary>
    public async Task SaveEntryAsync(HistoryEntry entry)
    {
        await ReloadAsync();
        _entries.RemoveAll(e => e.Id == entry.Id);
        _entries.Insert(0, entry);
        await PersistAsync();
    }

    /// <summary>Adds an idea to an existing entry (same word set, generated again).</summary>
    /// <returns>False when no entry has this id.</returns>
    public async Task<bool> AppendIdeaAsync(Guid entryId, IdeaRecord idea)
    {
        await ReloadAsync();
        var entry = _entries.Find(e => e.Id == entryId);
        if (entry is null)
        {
            logger.LogWarning("History entry {EntryId} was not found; the idea is not saved.", entryId);
            return false;
        }

        entry.Ideas.Add(idea);
        await PersistAsync();
        return true;
    }

    private async Task ReloadAsync()
    {
        if (!IsEnabled)
            return;

        string? json;
        try
        {
            json = await js.InvokeAsync<string?>("localStorage.getItem", StorageKey);
        }
        catch (Exception ex) when (IsStorageFailure(ex))
        {
            TurnOff(ex);
            return;
        }

        if (string.IsNullOrWhiteSpace(json))
        {
            _entries = [];
            return;
        }

        try
        {
            _entries = JsonSerializer.Deserialize<List<HistoryEntry>>(json, JsonOptions) ?? [];
        }
        catch (JsonException ex)
        {
            // Keep what we have in memory. The next save writes valid data over the broken value.
            logger.LogWarning(ex, "Saved history in localStorage key '{StorageKey}' is not valid JSON.", StorageKey);
        }
    }

    private async Task PersistAsync()
    {
        if (!IsEnabled)
            return;

        try
        {
            var json = JsonSerializer.Serialize(_entries, JsonOptions);
            await js.InvokeVoidAsync("localStorage.setItem", StorageKey, json);
        }
        catch (Exception ex) when (IsStorageFailure(ex))
        {
            TurnOff(ex);
        }
    }

    private void TurnOff(Exception ex)
    {
        IsEnabled = false;
        logger.LogWarning(ex, "localStorage is not available. History is turned off for this session.");
    }

    /// <summary>
    /// Errors that mean "localStorage cannot be used": the browser blocks it or it is full (JSException),
    /// the circuit is gone (JSDisconnectedException), JS is not available yet (InvalidOperationException),
    /// or the JS call timed out (OperationCanceledException).
    /// </summary>
    private static bool IsStorageFailure(Exception ex) =>
        ex is JSException or JSDisconnectedException or InvalidOperationException or OperationCanceledException;
}
