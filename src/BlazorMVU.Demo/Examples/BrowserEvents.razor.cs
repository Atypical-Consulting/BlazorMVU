using System.Collections.Immutable;

namespace BlazorMVU.Demo.Examples;

public partial class BrowserEvents
{
    public sealed record WindowSize(int Width, int Height);

    public sealed record Model(bool Listening, WindowSize? Size, bool? Visible, int HiddenCount, bool? Online, ImmutableList<string> Keys);

    public abstract record Msg
    {
        public sealed record ToggleListening : Msg;
        public sealed record KeyPressed(string Key) : Msg;
        public sealed record Resized(int Width, int Height) : Msg;
        public sealed record VisibilityChanged(bool Visible) : Msg;
        public sealed record OnlineChanged(bool Online) : Msg;
    }

    protected override Model Init() => new(true, null, null, 0, null, []);

    // Turning the toggle off unsubscribes from every browser event; turning it on subscribes again.
    protected override Sub<Msg> Subscriptions(Model model) => model.Listening
        ? Sub.Batch(
            Sub.OnKeyDown<Msg>(key => new Msg.KeyPressed(key)),
            Sub.OnWindowResize<Msg>((w, h) => new Msg.Resized(w, h)),
            Sub.OnVisibilityChange<Msg>(visible => new Msg.VisibilityChanged(visible)),
            Sub.OnOnlineStatusChange<Msg>(online => new Msg.OnlineChanged(online)))
        : Sub.None<Msg>();

    protected override Model Update(Msg msg, Model model) => msg switch
    {
        Msg.ToggleListening => model with { Listening = !model.Listening },
        Msg.KeyPressed m => model with { Keys = model.Keys.Add(m.Key).TakeLast(12).ToImmutableList() },
        Msg.Resized m => model with { Size = new WindowSize(m.Width, m.Height) },
        Msg.VisibilityChanged { Visible: false } when model.Visible != false => model with { Visible = false, HiddenCount = model.HiddenCount + 1 },
        Msg.VisibilityChanged m => model with { Visible = m.Visible },
        Msg.OnlineChanged m => model with { Online = m.Online },
        _ => model
    };
}
