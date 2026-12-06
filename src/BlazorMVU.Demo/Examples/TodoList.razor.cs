using System.Collections.Immutable;
using Microsoft.AspNetCore.Components;

namespace BlazorMVU.Demo.Examples;

public partial class TodoList
{
    // Each todo has an id: two tasks with the same text stay two different tasks.
    public sealed record Todo(int Id, string Text, bool Done);

    public enum Filter { All, Active, Done }

    public sealed record Model(ImmutableList<Todo> Todos, string Draft, Filter Filter, int NextId)
    {
        public bool CanAdd => !string.IsNullOrWhiteSpace(Draft);
        public int Remaining => Todos.Count(t => !t.Done);

        public ImmutableList<Todo> Visible => Filter switch
        {
            Filter.Active => Todos.RemoveAll(t => t.Done),
            Filter.Done => Todos.RemoveAll(t => !t.Done),
            _ => Todos
        };
    }

    public abstract record Msg
    {
        public sealed record DraftChanged(string Text) : Msg;
        public sealed record Add : Msg;
        public sealed record Toggle(int Id) : Msg;
        public sealed record Delete(int Id) : Msg;
        public sealed record SetFilter(Filter Filter) : Msg;
        public sealed record ClearDone : Msg;
    }

    /// <summary>Initial tasks. Read once, by Init.</summary>
    [Parameter]
    public IReadOnlyList<string> InitialTodos { get; set; } = ["Read the MVU guide", "Write an Update function", "Ship it"];

    protected override Model Init() => new(
        InitialTodos.Select((text, i) => new Todo(i + 1, text, false)).ToImmutableList(),
        Draft: "",
        Filter.All,
        NextId: InitialTodos.Count + 1);

    protected override Model Update(Msg msg, Model model) => msg switch
    {
        Msg.DraftChanged m => model with { Draft = m.Text },
        Msg.Add when model.CanAdd => model with
        {
            Todos = model.Todos.Add(new Todo(model.NextId, model.Draft.Trim(), false)),
            Draft = "",
            NextId = model.NextId + 1
        },
        Msg.Toggle m => model with { Todos = model.Todos.Select(t => t.Id == m.Id ? t with { Done = !t.Done } : t).ToImmutableList() },
        Msg.Delete m => model with { Todos = model.Todos.RemoveAll(t => t.Id == m.Id) },
        Msg.SetFilter m => model with { Filter = m.Filter },
        Msg.ClearDone => model with { Todos = model.Todos.RemoveAll(t => t.Done) },
        _ => model
    };
}
