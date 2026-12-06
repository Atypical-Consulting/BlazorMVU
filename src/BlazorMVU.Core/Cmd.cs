namespace BlazorMVU;

/// <summary>
/// A side effect requested by <c>Init</c> or <c>Update</c>. The component runs it after the new
/// model is committed; any message it produces goes back through <c>Dispatch</c>.
/// </summary>
/// <typeparam name="TMsg">The type of message this command can produce.</typeparam>
public abstract record Cmd<TMsg>
{
    /// <summary>A command that does nothing.</summary>
    public sealed record None : Cmd<TMsg>;

    /// <summary>Several commands, all started at once.</summary>
    /// <param name="Commands">The commands to start.</param>
    public sealed record Batch(IReadOnlyList<Cmd<TMsg>> Commands) : Cmd<TMsg>;

    /// <summary>An async operation whose result is dispatched as a message.</summary>
    /// <param name="Task">The operation. Its token is cancelled when the component is disposed.</param>
    public sealed record OfTask(Func<CancellationToken, Task<TMsg>> Task) : Cmd<TMsg>;

    /// <summary>An async operation that may produce a message; <see langword="null"/> dispatches nothing.</summary>
    /// <param name="Task">The operation. Its token is cancelled when the component is disposed.</param>
    public sealed record OfTaskOption(Func<CancellationToken, Task<TMsg?>> Task) : Cmd<TMsg>;

    /// <summary>An async operation that produces no message.</summary>
    /// <param name="Task">The operation. Its token is cancelled when the component is disposed.</param>
    public sealed record OfTaskUnit(Func<CancellationToken, Task> Task) : Cmd<TMsg>;

    /// <summary>Dispatches a message right after the current update.</summary>
    /// <param name="Message">The message to dispatch.</param>
    public sealed record OfMsg(TMsg Message) : Cmd<TMsg>;

    /// <summary>Runs a synchronous function and dispatches its result.</summary>
    /// <param name="Func">The function that produces a message.</param>
    public sealed record OfFunc(Func<TMsg> Func) : Cmd<TMsg>;

    /// <summary>Runs a synchronous side effect that produces no message.</summary>
    /// <param name="Effect">The side effect.</param>
    public sealed record OfEffect(Action Effect) : Cmd<TMsg>;

    /// <summary>Runs another command after a delay.</summary>
    /// <param name="Duration">The delay.</param>
    /// <param name="Command">The command to run after the delay.</param>
    public sealed record Delay(TimeSpan Duration, Cmd<TMsg> Command) : Cmd<TMsg>;

    private Cmd() { }
}

/// <summary>
/// Factory methods for <see cref="Cmd{TMsg}"/>.
/// </summary>
public static class Cmd
{
    /// <summary>A command that does nothing.</summary>
    public static Cmd<TMsg> None<TMsg>() => new Cmd<TMsg>.None();

    /// <summary>Starts several commands at once.</summary>
    public static Cmd<TMsg> Batch<TMsg>(params IEnumerable<Cmd<TMsg>> commands) =>
        new Cmd<TMsg>.Batch(commands.ToList());

    /// <summary>Runs an async operation and dispatches its result.</summary>
    public static Cmd<TMsg> OfTask<TMsg>(Func<CancellationToken, Task<TMsg>> task) =>
        new Cmd<TMsg>.OfTask(task);

    /// <summary>
    /// Runs an async operation and turns both outcomes into messages, so a failure is handled
    /// by <c>Update</c> instead of escaping the component.
    /// </summary>
    /// <param name="task">The operation.</param>
    /// <param name="ofSuccess">Maps the result to a message.</param>
    /// <param name="ofError">Maps an exception to a message. Cancellation is not mapped.</param>
    public static Cmd<TMsg> OfTask<T, TMsg>(
        Func<CancellationToken, Task<T>> task,
        Func<T, TMsg> ofSuccess,
        Func<Exception, TMsg> ofError) =>
        new Cmd<TMsg>.OfTask(async ct =>
        {
            try
            {
                return ofSuccess(await task(ct));
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                return ofError(ex);
            }
        });

    /// <summary>Runs an async operation that may produce a message.</summary>
    public static Cmd<TMsg> OfTaskOption<TMsg>(Func<CancellationToken, Task<TMsg?>> task) =>
        new Cmd<TMsg>.OfTaskOption(task);

    /// <summary>Runs an async operation that produces no message.</summary>
    public static Cmd<TMsg> OfTaskUnit<TMsg>(Func<CancellationToken, Task> task) =>
        new Cmd<TMsg>.OfTaskUnit(task);

    /// <summary>Dispatches a message right after the current update.</summary>
    public static Cmd<TMsg> OfMsg<TMsg>(TMsg msg) => new Cmd<TMsg>.OfMsg(msg);

    /// <summary>Runs a synchronous function and dispatches its result.</summary>
    public static Cmd<TMsg> OfFunc<TMsg>(Func<TMsg> func) => new Cmd<TMsg>.OfFunc(func);

    /// <summary>Runs a synchronous side effect that produces no message.</summary>
    public static Cmd<TMsg> OfEffect<TMsg>(Action effect) => new Cmd<TMsg>.OfEffect(effect);

    /// <summary>Runs another command after a delay.</summary>
    public static Cmd<TMsg> Delay<TMsg>(TimeSpan delay, Cmd<TMsg> command) =>
        new Cmd<TMsg>.Delay(delay, command);

    /// <summary>Dispatches a message after a delay.</summary>
    public static Cmd<TMsg> DelayMsg<TMsg>(TimeSpan delay, TMsg msg) =>
        new Cmd<TMsg>.Delay(delay, OfMsg(msg));
}
