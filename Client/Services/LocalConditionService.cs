using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using Shared.Models;

namespace Client.Services;

/// <summary>
/// Keeps the extra condition for idea generation in the browser localStorage under the key <see cref="StorageKey"/>.
/// If localStorage cannot be used, the service logs a warning and the value lives only in the page.
/// It never throws to the page.
/// </summary>
/// <remarks>Call it only after the first render: JS interop is not available during prerender.</remarks>
public sealed class LocalConditionService(IJSRuntime js, ILogger<LocalConditionService> logger)
{
    public const string StorageKey = "sir-condition";

    /// <summary>Reads the saved condition. Returns null when nothing is saved or storage fails.</summary>
    public async Task<string?> LoadAsync()
    {
        try
        {
            var value = await js.InvokeAsync<string?>("localStorage.getItem", StorageKey);
            return IdeaCondition.Normalize(value);
        }
        catch (Exception ex) when (IsStorageFailure(ex))
        {
            logger.LogWarning(ex, "Could not read the extra condition from localStorage.");
            return null;
        }
    }

    /// <summary>Saves the trimmed condition. An empty condition removes the saved value.</summary>
    public async Task SaveAsync(string? condition)
    {
        var clean = IdeaCondition.Normalize(condition);
        try
        {
            if (clean is null)
                await js.InvokeVoidAsync("localStorage.removeItem", StorageKey);
            else
                await js.InvokeVoidAsync("localStorage.setItem", StorageKey, clean);
        }
        catch (Exception ex) when (IsStorageFailure(ex))
        {
            logger.LogWarning(ex, "Could not save the extra condition to localStorage.");
        }
    }

    // Same list as in LocalHistoryService: errors that mean "localStorage cannot be used".
    private static bool IsStorageFailure(Exception ex) =>
        ex is JSException or JSDisconnectedException or InvalidOperationException or OperationCanceledException;
}
