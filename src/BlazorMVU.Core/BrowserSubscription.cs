using Microsoft.JSInterop;

namespace BlazorMVU;

/// <summary>
/// Receives browser events from <c>blazormvu.js</c> and forwards them to a callback.
/// </summary>
internal sealed class BrowserEventListener(Action<object[]> onEvent)
{
    [JSInvokable]
    public void OnString(string value) => onEvent([value]);

    [JSInvokable]
    public void OnNumbers(double first, double second) => onEvent([first, second]);

    [JSInvokable]
    public void OnBool(bool value) => onEvent([value]);
}

/// <summary>
/// A running browser subscription. Disposing it removes the JS listener, even while it is still being attached.
/// </summary>
internal sealed class BrowserSubscription : IDisposable
{
    internal const string ModulePath = "./_content/BlazorMVU/blazormvu.js";

    private readonly DotNetObjectReference<BrowserEventListener> _listener;
    private readonly Task<IJSObjectReference?> _handle;

    public BrowserSubscription(Task<IJSObjectReference> module, string kind, Action<object[]> onEvent)
    {
        _listener = DotNetObjectReference.Create(new BrowserEventListener(onEvent));
        _handle = AttachAsync(module, kind);
    }

    private async Task<IJSObjectReference?> AttachAsync(Task<IJSObjectReference> module, string kind)
    {
        try
        {
            return await (await module).InvokeAsync<IJSObjectReference>("subscribe", kind, _listener);
        }
        catch (JSDisconnectedException)
        {
            return null;
        }
    }

    /// <summary>Completes when the listener is attached; faults if the JS call failed.</summary>
    public Task Attached => _handle;

    public void Dispose() => _ = DetachAsync();

    private async Task DetachAsync()
    {
        try
        {
            if (await _handle is { } handle)
            {
                await handle.InvokeVoidAsync("dispose");
                await handle.DisposeAsync();
            }
        }
        catch (Exception ex) when (ex is JSDisconnectedException or JSException or TaskCanceledException)
        {
            // The circuit is gone, or attaching failed (already reported through Attached).
        }
        finally
        {
            _listener.Dispose();
        }
    }
}
