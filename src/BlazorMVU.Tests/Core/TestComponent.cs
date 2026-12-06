using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace BlazorMVU.Tests.Core;

/// <summary>
/// A component whose init, update and subscriptions come from the test, so each test states
/// exactly the behavior it checks. It renders the model as text.
/// </summary>
public sealed class TestComponent : MvuComponent<int, string>
{
    [Parameter] public Func<(int, Cmd<string>)> OnInit { get; set; } = () => (0, Cmd.None<string>());
    [Parameter] public Func<string, int, (int, Cmd<string>)> OnUpdate { get; set; } = (_, m) => (m, Cmd.None<string>());
    [Parameter] public Func<int, Sub<string>> OnSubscriptions { get; set; } = _ => Sub.None<string>();
    [Parameter] public MvuMiddleware<int, string>[] Middlewares { get; set; } = [];
    [Parameter] public PrerenderState<int>? Prerender { get; set; }

    public List<string> Received { get; } = [];

    protected override void OnInitialized()
    {
        UseMiddleware(Middlewares);
        base.OnInitialized();
    }

    protected override (int Model, Cmd<string> Cmd) InitWithCmd() => OnInit();

    protected override (int Model, Cmd<string> Cmd) UpdateWithCmd(string msg, int model)
    {
        Received.Add(msg);
        return OnUpdate(msg, model);
    }

    protected override Sub<string> Subscriptions(int model) => OnSubscriptions(model);

    protected override PrerenderState<int>? PersistPrerenderedState => Prerender;

    public void Send(string msg) => Dispatch(msg);

    protected override void BuildRenderTree(RenderTreeBuilder builder) =>
        builder.AddContent(0, State);
}

/// <summary>Counts messages: "inc" adds one, "add:n" adds n, anything else is ignored.</summary>
internal static class Counter
{
    public static (int, Cmd<string>) Update(string msg, int model) => msg switch
    {
        "inc" => (model + 1, Cmd.None<string>()),
        _ when msg.StartsWith("add:", StringComparison.Ordinal) => (model + int.Parse(msg[4..]), Cmd.None<string>()),
        _ => (model, Cmd.None<string>())
    };
}
