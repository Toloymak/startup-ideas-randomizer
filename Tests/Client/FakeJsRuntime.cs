using Microsoft.JSInterop;

namespace Tests.ClientTests;

/// <summary>Fake JS runtime with an in-memory localStorage. Set <see cref="Failure"/> to make every call throw.</summary>
internal sealed class FakeJsRuntime : IJSRuntime
{
    public Dictionary<string, string> Storage { get; } = new();

    public Exception? Failure { get; set; }

    public int SetItemCalls { get; private set; }

    public int RemoveItemCalls { get; private set; }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
    {
        if (Failure is not null)
            throw Failure;

        switch (identifier)
        {
            case "localStorage.getItem":
                var key = (string)args![0]!;
                return ValueTask.FromResult((TValue)(object?)Storage.GetValueOrDefault(key)!);
            case "localStorage.setItem":
                SetItemCalls++;
                Storage[(string)args![0]!] = (string)args[1]!;
                return ValueTask.FromResult(default(TValue)!);
            case "localStorage.removeItem":
                RemoveItemCalls++;
                Storage.Remove((string)args![0]!);
                return ValueTask.FromResult(default(TValue)!);
            default:
                throw new NotSupportedException($"Unexpected JS call '{identifier}'.");
        }
    }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
        InvokeAsync<TValue>(identifier, args);

    public ValueTask<IJSObjectReference> InvokeConstructorAsync(string identifier, object?[]? args) =>
        throw new NotSupportedException();

    public ValueTask<IJSObjectReference> InvokeConstructorAsync(string identifier, CancellationToken cancellationToken, object?[]? args) =>
        throw new NotSupportedException();

    public ValueTask<TValue> GetValueAsync<TValue>(string identifier) =>
        throw new NotSupportedException();

    public ValueTask<TValue> GetValueAsync<TValue>(string identifier, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public ValueTask SetValueAsync<TValue>(string identifier, TValue value) =>
        throw new NotSupportedException();

    public ValueTask SetValueAsync<TValue>(string identifier, TValue value, CancellationToken cancellationToken) =>
        throw new NotSupportedException();
}
