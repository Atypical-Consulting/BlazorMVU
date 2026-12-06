using System.Collections.Immutable;

namespace BlazorMVU.Demo.Examples;

public partial class ParentChild
{
    private static readonly (string Id, int Start)[] Children = [("A", 0), ("B", 10), ("C", 100)];

    // Each broadcast gets a new version, so sending the same value twice still reaches the children.
    public sealed record Broadcast(int Value, int Version);

    public sealed record Model(int Total, int ToBroadcast, Broadcast? LastBroadcast, ImmutableList<string> Log);

    public abstract record Msg
    {
        public sealed record ChildSent(string ChildId, int Value) : Msg;
        public sealed record BroadcastValueChanged(int Value) : Msg;
        public sealed record Broadcast : Msg;
    }

    protected override Model Init() => new(0, 5, null, []);

    protected override Model Update(Msg msg, Model model) => msg switch
    {
        Msg.ChildSent m => model with
        {
            Total = model.Total + m.Value,
            Log = model.Log.Add($"{m.ChildId} → parent: {m.Value}").TakeLast(8).ToImmutableList()
        },
        Msg.BroadcastValueChanged m => model with { ToBroadcast = m.Value },
        Msg.Broadcast => model with
        {
            LastBroadcast = new Broadcast(model.ToBroadcast, (model.LastBroadcast?.Version ?? 0) + 1),
            Log = model.Log.Add($"parent → all: {model.ToBroadcast}").TakeLast(8).ToImmutableList()
        },
        _ => model
    };
}
