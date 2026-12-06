namespace BlazorMVU;

/// <summary>
/// What a middleware sees of one dispatch. <see cref="PreviousModel"/> is the state before the
/// update; <see cref="NewModel"/> and <see cref="Updated"/> are filled in once <c>next()</c> has
/// run the update.
/// </summary>
/// <typeparam name="TModel">The model type.</typeparam>
/// <typeparam name="TMsg">The message type.</typeparam>
public sealed class DispatchContext<TModel, TMsg>
{
    internal DispatchContext(TMsg message, TModel previousModel)
    {
        Message = message;
        PreviousModel = previousModel;
    }

    /// <summary>The message being dispatched.</summary>
    public TMsg Message { get; }

    /// <summary>The state before the update. Refreshed when the update runs, so it is exact even after an async middleware.</summary>
    public TModel PreviousModel { get; internal set; }

    /// <summary>The state after the update, or <see langword="default"/> if the update has not run (yet).</summary>
    public TModel? NewModel { get; internal set; }

    /// <summary>Whether the update ran for this message.</summary>
    public bool Updated { get; internal set; }
}

/// <summary>
/// Runs the rest of the pipeline, ending with the update itself.
/// </summary>
public delegate Task MiddlewareNext();

/// <summary>
/// Intercepts a dispatch. Call <c>next()</c> to continue, or skip it to drop the message.
/// Middleware may await; the update itself always runs on the renderer's dispatcher.
/// </summary>
public delegate Task MvuMiddleware<TModel, TMsg>(DispatchContext<TModel, TMsg> context, MiddlewareNext next);

/// <summary>
/// Built-in middleware.
/// </summary>
public static class Middleware
{
    /// <summary>Logs each message with the state before and after the update.</summary>
    public static MvuMiddleware<TModel, TMsg> Logger<TModel, TMsg>(
        Action<string> log,
        Func<TMsg, string>? messageFormatter = null,
        Func<TModel, string>? modelFormatter = null)
    {
        string Format(TModel? model) => model is null ? "null" : modelFormatter?.Invoke(model) ?? model.ToString() ?? "";

        return async (context, next) =>
        {
            log($"[MVU] {messageFormatter?.Invoke(context.Message) ?? context.Message?.ToString()}");
            await next();
            log(context.Updated
                ? $"[MVU]   {Format(context.PreviousModel)} -> {Format(context.NewModel)}"
                : "[MVU]   (dropped)");
        };
    }

    /// <summary>Logs to the console (the browser console in WebAssembly).</summary>
    public static MvuMiddleware<TModel, TMsg> ConsoleLogger<TModel, TMsg>() =>
        Logger<TModel, TMsg>(Console.WriteLine);

    /// <summary>Measures how long the rest of the pipeline takes.</summary>
    public static MvuMiddleware<TModel, TMsg> Timing<TModel, TMsg>(Action<TMsg, TimeSpan> onTimed, TimeProvider? time = null)
    {
        var clock = time ?? TimeProvider.System;
        return async (context, next) =>
        {
            var start = clock.GetTimestamp();
            await next();
            onTimed(context.Message, clock.GetElapsedTime(start));
        };
    }

    /// <summary>Drops messages for which <paramref name="predicate"/> returns <see langword="false"/>.</summary>
    public static MvuMiddleware<TModel, TMsg> Filter<TModel, TMsg>(Func<TMsg, TModel, bool> predicate) =>
        (context, next) => predicate(context.Message, context.PreviousModel) ? next() : Task.CompletedTask;

    /// <summary>
    /// Catches exceptions from the rest of the pipeline, including <c>Update</c>. Without it they
    /// reach the nearest <c>ErrorBoundary</c>.
    /// </summary>
    public static MvuMiddleware<TModel, TMsg> ErrorHandler<TModel, TMsg>(Action<Exception, TMsg> onError) =>
        async (context, next) =>
        {
            try
            {
                await next();
            }
            catch (Exception ex)
            {
                onError(ex, context.Message);
            }
        };

    /// <summary>
    /// Waits until messages of the same type stop arriving for <paramref name="delay"/>, then lets
    /// only the last one through. Typical use: search-as-you-type.
    /// </summary>
    /// <param name="delay">The quiet period.</param>
    /// <param name="shouldDebounce">Which messages to debounce. Default: all.</param>
    /// <param name="time">Clock used for the delay. Default: system clock.</param>
    public static MvuMiddleware<TModel, TMsg> Debounce<TModel, TMsg>(
        TimeSpan delay,
        Func<TMsg, bool>? shouldDebounce = null,
        TimeProvider? time = null)
    {
        var clock = time ?? TimeProvider.System;
        var latest = new Dictionary<Type, long>();
        long counter = 0;

        return async (context, next) =>
        {
            if (context.Message is null || shouldDebounce?.Invoke(context.Message) == false)
            {
                await next();
                return;
            }

            var type = context.Message.GetType();
            long ticket;
            lock (latest)
            {
                ticket = ++counter;
                latest[type] = ticket;
            }

            await Task.Delay(delay, clock);

            lock (latest)
            {
                if (latest[type] != ticket) return; // a newer message of this type is waiting
            }

            await next();
        };
    }

    /// <summary>
    /// Lets at most one message through per <paramref name="interval"/> and drops the others.
    /// Typical use: scroll or mouse-move events.
    /// </summary>
    /// <param name="interval">The minimum time between two messages that get through.</param>
    /// <param name="shouldThrottle">Which messages to throttle. Default: all.</param>
    /// <param name="time">Clock used to measure the interval. Default: system clock.</param>
    public static MvuMiddleware<TModel, TMsg> Throttle<TModel, TMsg>(
        TimeSpan interval,
        Func<TMsg, bool>? shouldThrottle = null,
        TimeProvider? time = null)
    {
        var clock = time ?? TimeProvider.System;
        long? last = null;
        var gate = new Lock();

        return (context, next) =>
        {
            if (shouldThrottle?.Invoke(context.Message) == false)
            {
                return next();
            }

            lock (gate)
            {
                var now = clock.GetTimestamp();
                if (last is { } previous && clock.GetElapsedTime(previous, now) < interval)
                {
                    return Task.CompletedTask;
                }
                last = now;
            }

            return next();
        };
    }

    /// <summary>Saves the new state after each update that changed it (debounced, see <see cref="PersistenceOptions.SaveDebounce"/>).</summary>
    public static MvuMiddleware<TModel, TMsg> Persist<TModel, TMsg>(StatePersistence<TModel> persistence) =>
        async (context, next) =>
        {
            await next();
            if (context.Updated
                && context.NewModel is { } model
                && !EqualityComparer<TModel>.Default.Equals(context.PreviousModel, model))
            {
                persistence.QueueSave(model);
            }
        };

    /// <summary>Combines several middleware into one, run in order.</summary>
    public static MvuMiddleware<TModel, TMsg> Combine<TModel, TMsg>(params MvuMiddleware<TModel, TMsg>[] middlewares) =>
        (context, next) => Run(middlewares, 0, context, next);

    internal static Task Run<TModel, TMsg>(
        IReadOnlyList<MvuMiddleware<TModel, TMsg>> middlewares,
        int index,
        DispatchContext<TModel, TMsg> context,
        MiddlewareNext last) =>
        index >= middlewares.Count
            ? last()
            : middlewares[index](context, () => Run(middlewares, index + 1, context, last));
}
