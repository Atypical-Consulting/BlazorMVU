using System.Collections.Immutable;

namespace BlazorMVU.Demo.Examples;

public partial class Stopwatch
{
    public sealed record LapTime(TimeSpan Split, TimeSpan Total);

    // Time arrives in messages, so Update never reads the clock and stays pure (and testable).
    public sealed record Model(TimeSpan Banked, DateTimeOffset? RunningSince, DateTimeOffset Now, ImmutableList<LapTime> Laps)
    {
        public bool IsRunning => RunningSince is not null;
        public TimeSpan Elapsed => Banked + (RunningSince is { } since ? Now - since : TimeSpan.Zero);
    }

    public abstract record Msg
    {
        public sealed record Start(DateTimeOffset At) : Msg;
        public sealed record Stop(DateTimeOffset At) : Msg;
        public sealed record Lap(DateTimeOffset At) : Msg;
        public sealed record Tick(DateTimeOffset At) : Msg;
        public sealed record Reset : Msg;
    }

    protected override Model Init() => new(TimeSpan.Zero, null, default, []);

    // The timer exists only while the stopwatch runs. It keeps running across updates:
    // the component diffs subscriptions by key instead of recreating them.
    protected override Sub<Msg> Subscriptions(Model model) => model.IsRunning
        ? Sub.Timer<Msg>(TimeSpan.FromMilliseconds(47), now => new Msg.Tick(now), "display")
        : Sub.None<Msg>();

    protected override Model Update(Msg msg, Model model) => msg switch
    {
        Msg.Start m when !model.IsRunning => model with { RunningSince = m.At, Now = m.At },
        Msg.Tick m when model.IsRunning => model with { Now = m.At },
        Msg.Stop m when model.IsRunning => model with { Banked = (model with { Now = m.At }).Elapsed, RunningSince = null, Now = m.At },
        Msg.Lap m when model.IsRunning => RecordLap(model with { Now = m.At }),
        Msg.Reset when !model.IsRunning => Init(),
        _ => model
    };

    private static Model RecordLap(Model model)
    {
        var total = model.Elapsed;
        var previous = model.Laps.Count > 0 ? model.Laps[^1].Total : TimeSpan.Zero;
        return model with { Laps = model.Laps.Add(new LapTime(total - previous, total)) };
    }
}
