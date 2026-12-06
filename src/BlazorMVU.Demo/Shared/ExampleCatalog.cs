using BlazorMVU.Demo.Examples;
using DaisyBlazor;

namespace BlazorMVU.Demo.Shared;

/// <summary>One live example: its page, its component and what it teaches.</summary>
public sealed record ExampleInfo(
    string Slug,
    string Title,
    string Group,
    string Icon,
    Type Component,
    string Summary,
    string[] Features,
    string[] Files)
{
    public string Href => $"examples/{Slug}";
}

public static class ExampleCatalog
{
    private const string Basics = "Basics";
    private const string Effects = "Commands";
    private const string Events = "Subscriptions";
    private const string Composition = "Composition";
    private const string Tooling = "Tooling";

    public static readonly IReadOnlyList<ExampleInfo> All =
    [
        new("counter", "Counter", Basics, Icons.Material.Filled.Calculate, typeof(Counter),
            "The smallest MVU component: a model, two messages and a pure Update.",
            ["Init", "Update", "enum messages"], ["Counter.razor", "Counter.razor.cs"]),

        new("reverser", "Text reverser", Basics, Icons.Material.Filled.SwapHoriz, typeof(Reverser),
            "Derived values live on the model, so the view only reads.",
            ["derived state", "input events"], ["Reverser.razor", "Reverser.razor.cs"]),

        new("password", "Password form", Basics, Icons.Material.Filled.Lock, typeof(PasswordForm),
            "Validation is a function of the model: no flags to keep in sync.",
            ["validation", "derived state"], ["PasswordForm.razor", "PasswordForm.razor.cs"]),

        new("todo", "Todo list", Basics, Icons.Material.Filled.Checklist, typeof(TodoList),
            "Lists keyed by id, filters, and initial state from a parameter.",
            ["immutable lists", "parameters", "filters"], ["TodoList.razor", "TodoList.razor.cs"]),

        new("fetch-text", "Fetch on init", Effects, Icons.Material.Filled.Cloud, typeof(FetchText),
            "InitWithCmd starts a load; the component hands its state to a template.",
            ["InitWithCmd", "Cmd.OfTask", "RenderFragment<T>"], ["FetchText.razor", "FetchText.razor.cs"]),

        new("weather", "Fetch with errors", Effects, Icons.Material.Filled.Refresh, typeof(Weather),
            "Success and failure both come back as messages; Update decides what to show.",
            ["Cmd.OfTask", "errors as messages", "loading state"], ["Weather.razor", "Weather.razor.cs"]),

        new("cart", "Shopping cart", Effects, Icons.Material.Filled.ShoppingCart, typeof(ShoppingCart),
            "Several async commands, a coupon checked by a fake API and a derived total.",
            ["Cmd.OfTask", "Cmd.Batch", "derived totals"], ["ShoppingCart.razor", "ShoppingCart.razor.cs"]),

        new("stopwatch", "Stopwatch", Events, Icons.Material.Filled.Timer, typeof(Stopwatch),
            "A timer subscription that exists only while the stopwatch runs. Time arrives in messages, so Update stays pure.",
            ["Sub.Timer", "pure Update"], ["Stopwatch.razor", "Stopwatch.razor.cs"]),

        new("browser", "Browser events", Events, Icons.Material.Filled.Keyboard, typeof(BrowserEvents),
            "Keyboard, window size, tab visibility and network status as subscriptions.",
            ["Sub.OnKeyDown", "Sub.OnWindowResize", "Sub.OnVisibilityChange", "Sub.OnOnlineStatusChange"],
            ["BrowserEvents.razor", "BrowserEvents.razor.cs"]),

        new("parent-child", "Parent and children", Composition, Icons.Material.Filled.AccountTree, typeof(ParentChild),
            "Children report through EventCallback; the parent broadcasts through parameters.",
            ["EventCallback", "parameters", "OnParametersSet"],
            ["ParentChild.razor", "ParentChild.razor.cs", "CounterChild.razor", "CounterChild.razor.cs"]),

        new("time-travel", "Time travel", Tooling, Icons.Material.Filled.History, typeof(TimeTravel),
            "Every state is recorded. Scrub back, then act to branch from the past.",
            ["EnableTimeTravel", "TravelTo", "ResumeTimeTravel"], ["TimeTravel.razor", "TimeTravel.razor.cs"]),

        new("middleware", "Middleware", Tooling, Icons.Material.Filled.FilterList, typeof(Search),
            "Search-as-you-type with a debounce, plus a logger and a timer around every update.",
            ["Middleware.Debounce", "Middleware.Logger", "Middleware.Timing"], ["Search.razor", "Search.razor.cs"]),

        new("persistence", "Persistence", Tooling, Icons.Material.Filled.Save, typeof(Notes),
            "Notes saved to localStorage after each change and loaded on start. Reload the page to check.",
            ["StatePersistence", "Middleware.Persist", "JsonSerializerContext"], ["Notes.razor", "Notes.razor.cs"]),
    ];

    public static IEnumerable<IGrouping<string, ExampleInfo>> Groups => All.GroupBy(e => e.Group);

    public static ExampleInfo? Find(string slug) => All.FirstOrDefault(e => e.Slug == slug);
}
