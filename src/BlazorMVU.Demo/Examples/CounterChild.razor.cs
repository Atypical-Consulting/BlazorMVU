using Microsoft.AspNetCore.Components;

namespace BlazorMVU.Demo.Examples;

public partial class CounterChild
{
    public sealed record Model(int Count, int SeenVersion);

    public abstract record Msg
    {
        public sealed record Increment : Msg;
        public sealed record Decrement : Msg;
        public sealed record Received(ParentChild.Broadcast Broadcast) : Msg;
    }

    [Parameter] public string Label { get; set; } = "";

    /// <summary>Read once, by Init.</summary>
    [Parameter] public int InitialCount { get; set; }

    /// <summary>The parent's last broadcast. A new version overwrites the count.</summary>
    [Parameter] public ParentChild.Broadcast? Broadcast { get; set; }

    /// <summary>Raised when the user sends the count to the parent.</summary>
    [Parameter] public EventCallback<int> OnSend { get; set; }

    protected override Model Init() => new(InitialCount, 0);

    // Parameters are an input like any other: turn a new broadcast into a message.
    protected override void OnParametersSet()
    {
        if (Broadcast is { } broadcast && broadcast.Version != State.SeenVersion)
        {
            Dispatch(new Msg.Received(broadcast));
        }
    }

    protected override Model Update(Msg msg, Model model) => msg switch
    {
        Msg.Increment => model with { Count = model.Count + 1 },
        Msg.Decrement => model with { Count = model.Count - 1 },
        Msg.Received m => new Model(m.Broadcast.Value, m.Broadcast.Version),
        _ => model
    };
}
