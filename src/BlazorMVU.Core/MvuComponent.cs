using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace BlazorMVU;

/// <summary>
/// Opt-in persistence of the model across prerendering, so an interactive render resumes from the
/// prerendered state instead of running <c>InitWithCmd</c> (and its commands) a second time.
/// </summary>
/// <param name="Key">Unique key of this component's state on the page.</param>
/// <param name="TypeInfo">JSON metadata for the model, from a <c>JsonSerializerContext</c>.</param>
public sealed record PrerenderState<TModel>(string Key, JsonTypeInfo<TModel> TypeInfo);

/// <summary>
/// Base class for a Blazor component written in the Model-View-Update (Elm) style.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Override <see cref="Init"/> and <see cref="Update"/>, or their <c>WithCmd</c> versions to request side effects.</item>
/// <item>Every update runs on the renderer's dispatcher, one message at a time, whatever thread the message came from.</item>
/// <item>An exception thrown by <c>Update</c>, a middleware or a command reaches the nearest <c>ErrorBoundary</c>.</item>
/// <item>The component re-renders only when the model changed.</item>
/// </list>
/// </remarks>
/// <typeparam name="TModel">The type of the component's state.</typeparam>
/// <typeparam name="TMsg">The type of messages it handles.</typeparam>
public abstract class MvuComponent<TModel, TMsg> : ComponentBase, IAsyncDisposable
    where TModel : notnull
{
    private readonly List<MvuMiddleware<TModel, TMsg>> _middlewares = [];
    private readonly Dictionary<string, ActiveSub> _subscriptions = [];
    private readonly CancellationTokenSource _cts = new();
    private Task<IJSObjectReference>? _jsModule;
    private PersistingComponentStateSubscription? _prerenderSubscription;
    private bool _rendered;
    private bool _disposed;

    [Inject] private IServiceProvider Services { get; set; } = default!;

    /// <summary>The current state. It changes only through <see cref="Dispatch"/> and time travel.</summary>
    public TModel State { get; private set; } = default!;

    /// <summary>The time-travel debugger, when <see cref="EnableTimeTravel"/> is set.</summary>
    public TimeTravelDebugger<TModel, TMsg>? Debugger { get; private set; }

    /// <summary>Records every state for time-travel debugging. Read once, at initialization.</summary>
    [Parameter]
    public bool EnableTimeTravel { get; set; }

    /// <summary>Maximum number of states kept by the time-travel debugger.</summary>
    [Parameter]
    public int TimeTravelMaxHistory { get; set; } = 100;

    /// <summary>Clock for timer subscriptions. Resolved from DI, else the system clock.</summary>
    protected TimeProvider Time => field ??= Services.GetService<TimeProvider>() ?? TimeProvider.System;

    /// <summary>Returns the initial state. Override this or <see cref="InitWithCmd"/>.</summary>
    protected virtual TModel Init() =>
        throw new NotImplementedException($"{GetType().Name} must override Init() or InitWithCmd().");

    /// <summary>Returns the initial state and the commands to run once it is set.</summary>
    protected virtual (TModel Model, Cmd<TMsg> Cmd) InitWithCmd() => (Init(), Cmd.None<TMsg>());

    /// <summary>Returns the state after <paramref name="msg"/>. Keep it pure. Override this or <see cref="UpdateWithCmd"/>.</summary>
    protected virtual TModel Update(TMsg msg, TModel model) =>
        throw new NotImplementedException($"{GetType().Name} must override Update() or UpdateWithCmd().");

    /// <summary>Returns the state after <paramref name="msg"/> and the commands to run once it is set.</summary>
    protected virtual (TModel Model, Cmd<TMsg> Cmd) UpdateWithCmd(TMsg msg, TModel model) =>
        (Update(msg, model), Cmd.None<TMsg>());

    /// <summary>Returns the event sources to listen to in state <paramref name="model"/>.</summary>
    protected virtual Sub<TMsg> Subscriptions(TModel model) => Sub.None<TMsg>();

    /// <summary>Opt in to <see cref="PrerenderState{TModel}"/> to carry the model across prerendering.</summary>
    protected virtual PrerenderState<TModel>? PersistPrerenderedState => null;

    /// <summary>
    /// Sends a message to <see cref="Update"/>. Safe to call from any thread: the update is
    /// marshalled to the renderer's dispatcher.
    /// </summary>
    protected void Dispatch(TMsg msg)
    {
        if (_disposed) return;
        _ = InvokeAsync(() => RunPipelineAsync(msg));
    }

    /// <summary>Adds middleware to the dispatch pipeline. Call it before <c>base.OnInitialized()</c>.</summary>
    protected void UseMiddleware(params MvuMiddleware<TModel, TMsg>[] middlewares) => _middlewares.AddRange(middlewares);

    /// <inheritdoc/>
    protected override void OnInitialized()
    {
        if (EnableTimeTravel)
        {
            Debugger = new TimeTravelDebugger<TModel, TMsg>(TimeTravelMaxHistory);
        }

        Cmd<TMsg> cmd;
        if (TryRestorePrerenderedState(out var restored))
        {
            State = restored;
            cmd = Cmd.None<TMsg>(); // the prerender already ran the init commands
        }
        else
        {
            (State, cmd) = InitWithCmd();
        }

        Debugger?.RecordInitialState(State);
        RefreshSubscriptions();
        RunCommand(cmd);
    }

    /// <inheritdoc/>
    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender)
        {
            _rendered = true;
            RefreshSubscriptions(); // browser subscriptions need JS interop, available from now on
        }
    }

    /// <summary>Shows the recorded state at <paramref name="index"/>. External events are paused until a new message is dispatched or <see cref="ResumeTimeTravel"/> is called.</summary>
    public void TravelTo(int index)
    {
        if (Debugger is not { } debugger || index < 0 || index >= debugger.History.Count) return;
        debugger.GoTo(index);
        State = debugger.History[index].State;
        RefreshSubscriptions();
        StateHasChanged();
    }

    /// <summary>Continues from the state on screen, discarding the states after it.</summary>
    public void ResumeTimeTravel()
    {
        if (Debugger is not { IsPaused: true }) return;
        Debugger.Resume();
        RefreshSubscriptions();
        StateHasChanged();
    }

    private async Task RunPipelineAsync(TMsg msg)
    {
        try
        {
            var context = new DispatchContext<TModel, TMsg>(msg, State);
            await Middleware.Run(_middlewares, 0, context, () => InvokeAsync(() => Commit(context)));
        }
        catch (Exception ex)
        {
            await ReportAsync(ex);
        }
    }

    private void Commit(DispatchContext<TModel, TMsg> context)
    {
        if (_disposed) return;

        var previous = State;
        var (model, cmd) = UpdateWithCmd(context.Message, previous);

        context.PreviousModel = previous;
        context.NewModel = model;
        context.Updated = true;

        var wasPaused = Debugger?.IsPaused == true;
        State = model;
        Debugger?.RecordState(model, context.Message);

        if (wasPaused || !EqualityComparer<TModel>.Default.Equals(previous, model))
        {
            RefreshSubscriptions();
            StateHasChanged();
        }

        RunCommand(cmd);
    }

    private void RunCommand(Cmd<TMsg> cmd)
    {
        switch (cmd)
        {
            case Cmd<TMsg>.None:
                return;
            case Cmd<TMsg>.Batch batch:
                foreach (var c in batch.Commands) RunCommand(c);
                return;
            case Cmd<TMsg>.OfMsg ofMsg:
                Dispatch(ofMsg.Message);
                return;
            case Cmd<TMsg>.OfFunc ofFunc:
                Dispatch(ofFunc.Func());
                return;
            case Cmd<TMsg>.OfEffect ofEffect:
                ofEffect.Effect();
                return;
            default:
                _ = RunAsyncCommand(cmd);
                return;
        }
    }

    private async Task RunAsyncCommand(Cmd<TMsg> cmd)
    {
        var ct = _cts.Token;
        try
        {
            switch (cmd)
            {
                case Cmd<TMsg>.OfTask ofTask:
                    Dispatch(await ofTask.Task(ct));
                    break;
                case Cmd<TMsg>.OfTaskOption ofTaskOption:
                    if (await ofTaskOption.Task(ct) is { } msg) Dispatch(msg);
                    break;
                case Cmd<TMsg>.OfTaskUnit ofTaskUnit:
                    await ofTaskUnit.Task(ct);
                    break;
                case Cmd<TMsg>.Delay delay:
                    await Task.Delay(delay.Duration, Time, ct);
                    await InvokeAsync(() => RunCommand(delay.Command));
                    break;
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // The component was disposed.
        }
        catch (Exception ex)
        {
            await ReportAsync(ex);
        }
    }

    private void RefreshSubscriptions()
    {
        // Subscriptions are paused while time travel shows a past state.
        var wanted = Debugger?.IsPaused == true
            ? []
            : Subscriptions(State).Flatten().ToList();

        var keys = new HashSet<string>();
        foreach (var sub in wanted)
        {
            var key = sub.Key;
            for (var n = 2; !keys.Add(key); n++) key = $"{sub.Key}#{n}";

            if (_subscriptions.TryGetValue(key, out var active))
            {
                active.Current = sub; // keep it running, with the latest message mapping
            }
            else if (sub.BrowserEvent is null || _rendered)
            {
                _subscriptions[key] = Start(sub);
            }
            else
            {
                keys.Remove(key); // started after the first render
            }
        }

        foreach (var key in _subscriptions.Keys.Where(k => !keys.Contains(k)).ToList())
        {
            _subscriptions[key].Dispose();
            _subscriptions.Remove(key);
        }
    }

    private ActiveSub Start(Sub<TMsg> sub)
    {
        var active = new ActiveSub(sub);

        switch (sub)
        {
            case Sub<TMsg>.Timer timer:
                active.Handle = Time.CreateTimer(
                    _ => { if (active.Current is Sub<TMsg>.Timer t) Dispatch(t.ToMsg(Time.GetUtcNow())); },
                    null, timer.Interval, timer.Interval);
                break;

            case Sub<TMsg>.Timeout timeout:
                active.Handle = Time.CreateTimer(
                    _ => { if (active.Current is Sub<TMsg>.Timeout t) Dispatch(t.Message); },
                    null, timeout.Delay, System.Threading.Timeout.InfiniteTimeSpan);
                break;

            case Sub<TMsg>.Custom custom:
                active.Handle = custom.Subscribe(Dispatch, _cts.Token);
                break;

            case { BrowserEvent: { } kind }:
                _jsModule ??= ImportModuleAsync();
                var browser = new BrowserSubscription(_jsModule, kind, args => OnBrowserEvent(active, args));
                active.Handle = browser;
                _ = ObserveAsync(browser.Attached);
                break;
        }

        return active;
    }

    private async Task<IJSObjectReference> ImportModuleAsync()
    {
        try
        {
            return await Services.GetRequiredService<IJSRuntime>()
                .InvokeAsync<IJSObjectReference>("import", BrowserSubscription.ModulePath);
        }
        catch (JSException ex)
        {
            throw new InvalidOperationException(
                $"BlazorMVU could not load {BrowserSubscription.ModulePath}, needed by browser subscriptions.", ex);
        }
    }

    private void OnBrowserEvent(ActiveSub active, object[] args)
    {
        var msg = active.Current switch
        {
            Sub<TMsg>.OnKeyDown s => s.ToMsg((string)args[0]),
            Sub<TMsg>.OnKeyUp s => s.ToMsg((string)args[0]),
            Sub<TMsg>.OnWindowResize s => s.ToMsg((int)(double)args[0], (int)(double)args[1]),
            Sub<TMsg>.OnMouseMove s => s.ToMsg((double)args[0], (double)args[1]),
            Sub<TMsg>.OnVisibilityChange s => s.ToMsg((bool)args[0]),
            Sub<TMsg>.OnOnlineStatusChange s => s.ToMsg((bool)args[0]),
            _ => default
        };

        if (msg is not null) Dispatch(msg);
    }

    private async Task ObserveAsync(Task task)
    {
        try
        {
            await task;
        }
        catch (Exception ex)
        {
            await ReportAsync(ex);
        }
    }

    private async Task ReportAsync(Exception ex)
    {
        if (_disposed) return;
        try
        {
            await InvokeAsync(() => DispatchExceptionAsync(ex));
        }
        catch (ObjectDisposedException)
        {
            // The renderer is gone.
        }
    }

    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Only a string is persisted; the model is serialized with its JsonTypeInfo.")]
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Only a string is persisted; the model is serialized with its JsonTypeInfo.")]
    private bool TryRestorePrerenderedState(out TModel model)
    {
        model = default!;
        if (PersistPrerenderedState is not { } options
            || Services.GetService<PersistentComponentState>() is not { } store)
        {
            return false;
        }

        _prerenderSubscription = store.RegisterOnPersisting(() =>
        {
            store.PersistAsJson(options.Key, JsonSerializer.Serialize(State, options.TypeInfo));
            return Task.CompletedTask;
        });

        if (store.TryTakeFromJson<string>(options.Key, out var json) && json is not null
            && JsonSerializer.Deserialize(json, options.TypeInfo) is { } restored)
        {
            model = restored;
            return true;
        }

        return false;
    }

    /// <inheritdoc/>
    public virtual ValueTask DisposeAsync()
    {
        if (_disposed) return ValueTask.CompletedTask;
        _disposed = true;

        _cts.Cancel();
        foreach (var active in _subscriptions.Values) active.Dispose();
        _subscriptions.Clear();
        _prerenderSubscription?.Dispose();

        GC.SuppressFinalize(this);
        return ValueTask.CompletedTask;
    }

    private sealed class ActiveSub(Sub<TMsg> current) : IDisposable
    {
        public Sub<TMsg> Current { get; set; } = current;
        public IDisposable? Handle { get; set; }
        public void Dispose() => Handle?.Dispose();
    }
}
