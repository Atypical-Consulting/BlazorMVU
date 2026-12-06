namespace BlazorMVU;

/// <summary>
/// An external event source the component listens to while <c>Subscriptions(model)</c> returns it.
/// After every update the component compares the new set with the running one by key: unchanged
/// subscriptions keep running (their message mapping is refreshed), new ones start and the ones
/// that disappeared are stopped.
/// </summary>
/// <typeparam name="TMsg">The type of message this subscription can produce.</typeparam>
public abstract record Sub<TMsg>
{
    /// <summary>No subscription.</summary>
    public sealed record None : Sub<TMsg>;

    /// <summary>Several subscriptions running together.</summary>
    /// <param name="Subscriptions">The subscriptions.</param>
    public sealed record Batch(IReadOnlyList<Sub<TMsg>> Subscriptions) : Sub<TMsg>;

    /// <summary>Fires at a regular interval.</summary>
    /// <param name="Interval">The interval between ticks.</param>
    /// <param name="ToMsg">Maps the tick time (UTC) to a message.</param>
    /// <param name="Id">Identity of the timer. Defaults to its interval.</param>
    public sealed record Timer(TimeSpan Interval, Func<DateTimeOffset, TMsg> ToMsg, string? Id = null) : Sub<TMsg>;

    /// <summary>Fires once after a delay, as long as it stays subscribed.</summary>
    /// <param name="Delay">The delay before firing.</param>
    /// <param name="Message">The message to dispatch.</param>
    /// <param name="Id">Identity of the timeout. Defaults to its delay.</param>
    public sealed record Timeout(TimeSpan Delay, TMsg Message, string? Id = null) : Sub<TMsg>;

    /// <summary>Browser window resize, as (width, height) in CSS pixels.</summary>
    public sealed record OnWindowResize(Func<int, int, TMsg> ToMsg) : Sub<TMsg>;

    /// <summary>Browser <c>keydown</c>, as the <c>KeyboardEvent.key</c> value.</summary>
    public sealed record OnKeyDown(Func<string, TMsg> ToMsg) : Sub<TMsg>;

    /// <summary>Browser <c>keyup</c>, as the <c>KeyboardEvent.key</c> value.</summary>
    public sealed record OnKeyUp(Func<string, TMsg> ToMsg) : Sub<TMsg>;

    /// <summary>Mouse position in the viewport, at most once per animation frame.</summary>
    public sealed record OnMouseMove(Func<double, double, TMsg> ToMsg) : Sub<TMsg>;

    /// <summary>Page visibility: <see langword="true"/> when the tab is visible.</summary>
    public sealed record OnVisibilityChange(Func<bool, TMsg> ToMsg) : Sub<TMsg>;

    /// <summary>Network status: <see langword="true"/> when the browser is online.</summary>
    public sealed record OnOnlineStatusChange(Func<bool, TMsg> ToMsg) : Sub<TMsg>;

    /// <summary>A subscription with your own setup and teardown.</summary>
    /// <param name="Subscribe">Starts listening, calls the dispatch callback for each event, and returns the teardown.</param>
    /// <param name="Id">Identity of the subscription.</param>
    public sealed record Custom(
        Func<Action<TMsg>, CancellationToken, IDisposable> Subscribe,
        string Id) : Sub<TMsg>;

    private Sub() { }

    /// <summary>The identity used to diff subscriptions between updates.</summary>
    internal string Key => this switch
    {
        Timer t => $"timer:{t.Id ?? t.Interval.ToString()}",
        Timeout t => $"timeout:{t.Id ?? t.Delay.ToString()}",
        Custom c => $"custom:{c.Id}",
        _ => GetType().Name
    };

    /// <summary>The browser event name handled by the JS module, or <see langword="null"/>.</summary>
    internal string? BrowserEvent => this switch
    {
        OnWindowResize => "resize",
        OnKeyDown => "keydown",
        OnKeyUp => "keyup",
        OnMouseMove => "mousemove",
        OnVisibilityChange => "visibilitychange",
        OnOnlineStatusChange => "online",
        _ => null
    };

    /// <summary>Flattens batches into leaf subscriptions.</summary>
    internal IEnumerable<Sub<TMsg>> Flatten() => this switch
    {
        None => [],
        Batch b => b.Subscriptions.SelectMany(s => s.Flatten()),
        _ => [this]
    };
}

/// <summary>
/// Factory methods for <see cref="Sub{TMsg}"/>.
/// </summary>
public static class Sub
{
    /// <summary>No subscription.</summary>
    public static Sub<TMsg> None<TMsg>() => new Sub<TMsg>.None();

    /// <summary>Several subscriptions running together.</summary>
    public static Sub<TMsg> Batch<TMsg>(params IEnumerable<Sub<TMsg>> subscriptions) =>
        new Sub<TMsg>.Batch(subscriptions.ToList());

    /// <summary>Fires at a regular interval with the tick time.</summary>
    public static Sub<TMsg> Timer<TMsg>(TimeSpan interval, Func<DateTimeOffset, TMsg> toMsg, string? id = null) =>
        new Sub<TMsg>.Timer(interval, toMsg, id);

    /// <summary>Fires the same message at a regular interval.</summary>
    public static Sub<TMsg> Every<TMsg>(TimeSpan interval, TMsg msg, string? id = null) =>
        new Sub<TMsg>.Timer(interval, _ => msg, id);

    /// <summary>Fires once after a delay, as long as it stays subscribed.</summary>
    public static Sub<TMsg> Timeout<TMsg>(TimeSpan delay, TMsg msg, string? id = null) =>
        new Sub<TMsg>.Timeout(delay, msg, id);

    /// <summary>Browser window resize.</summary>
    public static Sub<TMsg> OnWindowResize<TMsg>(Func<int, int, TMsg> toMsg) => new Sub<TMsg>.OnWindowResize(toMsg);

    /// <summary>Browser <c>keydown</c>.</summary>
    public static Sub<TMsg> OnKeyDown<TMsg>(Func<string, TMsg> toMsg) => new Sub<TMsg>.OnKeyDown(toMsg);

    /// <summary>Browser <c>keyup</c>.</summary>
    public static Sub<TMsg> OnKeyUp<TMsg>(Func<string, TMsg> toMsg) => new Sub<TMsg>.OnKeyUp(toMsg);

    /// <summary>Mouse position in the viewport.</summary>
    public static Sub<TMsg> OnMouseMove<TMsg>(Func<double, double, TMsg> toMsg) => new Sub<TMsg>.OnMouseMove(toMsg);

    /// <summary>Page visibility.</summary>
    public static Sub<TMsg> OnVisibilityChange<TMsg>(Func<bool, TMsg> toMsg) => new Sub<TMsg>.OnVisibilityChange(toMsg);

    /// <summary>Network status.</summary>
    public static Sub<TMsg> OnOnlineStatusChange<TMsg>(Func<bool, TMsg> toMsg) => new Sub<TMsg>.OnOnlineStatusChange(toMsg);

    /// <summary>A subscription with your own setup and teardown.</summary>
    public static Sub<TMsg> Custom<TMsg>(Func<Action<TMsg>, CancellationToken, IDisposable> subscribe, string id) =>
        new Sub<TMsg>.Custom(subscribe, id);
}
