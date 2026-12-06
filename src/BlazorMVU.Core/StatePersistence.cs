using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Microsoft.JSInterop;

namespace BlazorMVU;

/// <summary>
/// Options for <see cref="StatePersistence{TModel}"/>.
/// </summary>
public sealed record PersistenceOptions
{
    /// <summary>Prefix of the storage key.</summary>
    public string KeyPrefix { get; init; } = "blazormvu_";

    /// <summary>Use <c>sessionStorage</c> instead of <c>localStorage</c>.</summary>
    public bool UseSessionStorage { get; init; }

    /// <summary>Quiet period before <see cref="StatePersistence{TModel}.QueueSave"/> writes, so bursts of updates cost one write.</summary>
    public TimeSpan SaveDebounce { get; init; } = TimeSpan.FromMilliseconds(500);
}

/// <summary>
/// Saves and loads a model in browser storage. Pair it with <see cref="Middleware.Persist{TModel, TMsg}"/>
/// to save after each update, and load it from a command in <c>InitWithCmd</c>.
/// </summary>
/// <typeparam name="TModel">The model type to persist.</typeparam>
public sealed class StatePersistence<TModel> : IAsyncDisposable
{
    private readonly IJSRuntime _js;
    private readonly JsonTypeInfo<TModel> _typeInfo;
    private readonly PersistenceOptions _options;
    private readonly string _storage;
    private CancellationTokenSource? _pendingSave;
    private TModel? _pendingState;
    private bool _hasPendingState;

    /// <summary>
    /// Creates a persistence that serializes with source-generated metadata (trimming and AOT safe).
    /// </summary>
    /// <param name="js">The JS runtime.</param>
    /// <param name="key">Storage key, appended to <see cref="PersistenceOptions.KeyPrefix"/>.</param>
    /// <param name="typeInfo">JSON metadata for the model, from a <c>JsonSerializerContext</c>.</param>
    /// <param name="options">Options.</param>
    public StatePersistence(IJSRuntime js, string key, JsonTypeInfo<TModel> typeInfo, PersistenceOptions? options = null)
    {
        _js = js;
        _typeInfo = typeInfo;
        _options = options ?? new PersistenceOptions();
        _storage = _options.UseSessionStorage ? "sessionStorage" : "localStorage";
        Key = _options.KeyPrefix + key;
    }

    /// <summary>
    /// Creates a persistence that serializes by reflection. Prefer the <see cref="JsonTypeInfo{T}"/>
    /// overload in trimmed or AOT-compiled apps.
    /// </summary>
    [RequiresUnreferencedCode("Reflection-based JSON serialization. Use the JsonTypeInfo<TModel> overload for trimmed apps.")]
    [RequiresDynamicCode("Reflection-based JSON serialization. Use the JsonTypeInfo<TModel> overload for AOT apps.")]
    public StatePersistence(IJSRuntime js, string key, PersistenceOptions? options = null)
        : this(js, key, (JsonTypeInfo<TModel>)JsonSerializerOptions.Web.GetTypeInfo(typeof(TModel)), options)
    {
    }

    /// <summary>The full storage key.</summary>
    public string Key { get; }

    /// <summary>Raised when reading or writing storage fails. Failures never throw.</summary>
    public event Action<Exception>? OnError;

    /// <summary>Loads the saved model, or <see langword="default"/> when nothing is saved or it cannot be read.</summary>
    public async Task<TModel?> LoadAsync(CancellationToken ct = default)
    {
        try
        {
            var json = await _js.InvokeAsync<string?>($"{_storage}.getItem", ct, Key);
            return string.IsNullOrEmpty(json) ? default : JsonSerializer.Deserialize(json, _typeInfo);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            OnError?.Invoke(ex);
            return default;
        }
    }

    /// <summary>Saves the model now.</summary>
    public async Task SaveAsync(TModel state, CancellationToken ct = default)
    {
        try
        {
            await _js.InvokeVoidAsync($"{_storage}.setItem", ct, Key, JsonSerializer.Serialize(state, _typeInfo));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            OnError?.Invoke(ex);
        }
    }

    /// <summary>Saves the model after <see cref="PersistenceOptions.SaveDebounce"/>; a newer call replaces it.</summary>
    public void QueueSave(TModel state)
    {
        _pendingSave?.Cancel();
        _pendingSave = new CancellationTokenSource();
        _pendingState = state;
        _hasPendingState = true;
        _ = SaveLaterAsync(_pendingSave.Token);
    }

    private async Task SaveLaterAsync(CancellationToken ct)
    {
        try
        {
            await Task.Delay(_options.SaveDebounce, ct);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        await FlushAsync();
    }

    private Task FlushAsync()
    {
        if (!_hasPendingState) return Task.CompletedTask;
        _hasPendingState = false;
        return SaveAsync(_pendingState!);
    }

    /// <summary>Removes the saved model.</summary>
    public async Task ClearAsync(CancellationToken ct = default)
    {
        _pendingSave?.Cancel();
        _hasPendingState = false;
        try
        {
            await _js.InvokeVoidAsync($"{_storage}.removeItem", ct, Key);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            OnError?.Invoke(ex);
        }
    }

    /// <summary>Writes a queued save immediately.</summary>
    public async ValueTask DisposeAsync()
    {
        _pendingSave?.Cancel();
        await FlushAsync();
    }
}
