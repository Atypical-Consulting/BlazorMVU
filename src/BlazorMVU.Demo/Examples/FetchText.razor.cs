using Microsoft.AspNetCore.Components;

namespace BlazorMVU.Demo.Examples;

public partial class FetchText
{
    // The model is a closed set of states: you cannot be loading and failed at once.
    public abstract record Model
    {
        public sealed record Loading : Model;
        public sealed record Loaded(string Text) : Model;
        public sealed record Failed(string Error) : Model;
    }

    public abstract record Msg
    {
        public sealed record Load : Msg;
        public sealed record Received(string Text) : Msg;
        public sealed record LoadFailed(string Error) : Msg;
    }

    /// <summary>How the state is rendered. Defaults to a quote, a skeleton or an error.</summary>
    [Parameter] public RenderFragment<Model>? ChildContent { get; set; }

    /// <summary>Simulated network latency.</summary>
    [Parameter] public TimeSpan Latency { get; set; } = TimeSpan.FromSeconds(1);

    // The load starts with the component: InitWithCmd returns the first state and a command.
    protected override (Model, Cmd<Msg>) InitWithCmd() => (new Model.Loading(), LoadText());

    protected override (Model, Cmd<Msg>) UpdateWithCmd(Msg msg, Model model) => msg switch
    {
        Msg.Load => (new Model.Loading(), LoadText()),
        Msg.Received m => (new Model.Loaded(m.Text), Cmd.None<Msg>()),
        Msg.LoadFailed m => (new Model.Failed(m.Error), Cmd.None<Msg>()),
        _ => (model, Cmd.None<Msg>())
    };

    // Success and failure both come back as messages.
    private Cmd<Msg> LoadText() => Cmd.OfTask<string, Msg>(
        async ct =>
        {
            await Task.Delay(Latency, ct);
            return "\"It was the best of times, it was the worst of times…\" (Charles Dickens, A Tale of Two Cities)";
        },
        text => new Msg.Received(text),
        error => new Msg.LoadFailed($"I was unable to load your book: {error.Message}"));
}
