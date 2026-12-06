using System.Collections.Immutable;

namespace BlazorMVU.Demo.Examples;

public partial class Search
{
    private static readonly string[] Types =
    [
        "List<T>", "Dictionary<TKey, TValue>", "HashSet<T>", "Queue<T>", "Stack<T>", "LinkedList<T>",
        "ImmutableList<T>", "ImmutableArray<T>", "ImmutableDictionary<TKey, TValue>", "FrozenSet<T>",
        "Task", "Task<T>", "ValueTask", "TaskCompletionSource", "CancellationToken", "PeriodicTimer",
        "Span<T>", "Memory<T>", "ArrayPool<T>", "StringBuilder", "Regex", "JsonSerializer",
        "HttpClient", "TimeProvider", "DateTimeOffset", "TimeSpan", "Guid", "Uri", "Lock", "Channel<T>",
    ];

    public sealed record Model(string Query, ImmutableList<string> Results, bool Searching, int Keystrokes, int SearchesSent);

    public abstract record Msg
    {
        public sealed record QueryChanged(string Query) : Msg;
        public sealed record RunSearch(string Query) : Msg;
        public sealed record Found(string Query, ImmutableList<string> Results) : Msg;
    }

    private ImmutableList<string> _log = [];

    protected override void OnInitialized()
    {
        // Middleware runs around every update, in this order.
        UseMiddleware(
            // Only the last RunSearch of a burst gets through: one search per pause in typing.
            Middleware.Debounce<Model, Msg>(TimeSpan.FromMilliseconds(300), msg => msg is Msg.RunSearch, Time),
            Middleware.Timing<Model, Msg>((msg, took) => Log($"  {msg.GetType().Name} took {took.TotalMilliseconds:0.00} ms")),
            Middleware.Logger<Model, Msg>(Log, msg => msg.ToString() ?? "", model => $"{model.Results.Count} result(s)"));

        base.OnInitialized();
    }

    private void Log(string line)
    {
        _log = _log.Add(line).TakeLast(40).ToImmutableList();
        _ = InvokeAsync(StateHasChanged);
    }

    protected override Model Init() => new("", [], false, 0, 0);

    protected override (Model, Cmd<Msg>) UpdateWithCmd(Msg msg, Model model) => msg switch
    {
        // The text box updates at once; the search request goes through the debounce.
        Msg.QueryChanged m => (model with { Query = m.Query, Keystrokes = model.Keystrokes + 1 }, Cmd.OfMsg<Msg>(new Msg.RunSearch(m.Query))),
        Msg.RunSearch m when m.Query.Trim() == "" => (model with { Results = [], Searching = false }, Cmd.None<Msg>()),
        Msg.RunSearch m => (model with { Searching = true, SearchesSent = model.SearchesSent + 1 }, Cmd.OfTask<Msg>(ct => FindAsync(m.Query, ct))),
        // Ignore answers to an older query.
        Msg.Found m when m.Query == model.Query => (model with { Results = m.Results, Searching = false }, Cmd.None<Msg>()),
        _ => (model, Cmd.None<Msg>())
    };

    private static async Task<Msg> FindAsync(string query, CancellationToken ct)
    {
        await Task.Delay(150, ct); // a fake search API
        var results = Types.Where(t => t.Contains(query.Trim(), StringComparison.OrdinalIgnoreCase)).ToImmutableList();
        return new Msg.Found(query, results);
    }
}
