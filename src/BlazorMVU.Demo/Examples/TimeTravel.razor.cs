using System.Collections.Immutable;

namespace BlazorMVU.Demo.Examples;

public partial class TimeTravel
{
    private const int GridSize = 10;
    private static readonly string[] Palette = ["#6d28d9", "#db2777", "#f59e0b", "#10b981", "#0ea5e9", "#1f2937"];

    public sealed record Model(ImmutableDictionary<int, string> Cells, string Color);

    public abstract record Msg
    {
        public sealed record Paint(int Cell) : Msg;
        public sealed record PickColor(string Color) : Msg;
        public sealed record Clear : Msg;
    }

    protected override void OnInitialized()
    {
        EnableTimeTravel = true; // record every state; the panel reads Debugger
        base.OnInitialized();
    }

    protected override Model Init() => new(ImmutableDictionary<int, string>.Empty, Palette[0]);

    protected override Model Update(Msg msg, Model model) => msg switch
    {
        // Painting a cell with its own color erases it.
        Msg.Paint m when model.Cells.TryGetValue(m.Cell, out var c) && c == model.Color => model with { Cells = model.Cells.Remove(m.Cell) },
        Msg.Paint m => model with { Cells = model.Cells.SetItem(m.Cell, model.Color) },
        Msg.PickColor m => model with { Color = m.Color },
        Msg.Clear => model with { Cells = model.Cells.Clear() },
        _ => model
    };
}
