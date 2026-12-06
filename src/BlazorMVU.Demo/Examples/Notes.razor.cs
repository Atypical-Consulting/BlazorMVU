using System.Collections.Immutable;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace BlazorMVU.Demo.Examples;

public partial class Notes
{
    public sealed record Note(Guid Id, string Text);

    public sealed record Model(bool Loaded, ImmutableList<Note> Items, string Draft);

    public abstract record Msg
    {
        public sealed record Restored(Model? Saved) : Msg;
        public sealed record DraftChanged(string Text) : Msg;
        public sealed record Add : Msg;
        public sealed record Delete(Guid Id) : Msg;
    }

    [Inject] private IJSRuntime JS { get; set; } = default!;

    private StatePersistence<Model>? _persistence;

    protected override void OnInitialized()
    {
        // Source-generated JSON metadata keeps this trimming and AOT safe.
        _persistence = new StatePersistence<Model>(JS, "notes", NotesJson.Default.Model);
        UseMiddleware(Middleware.Persist<Model, Msg>(_persistence)); // save after every change
        base.OnInitialized();
    }

    // Loading is a command like any other: the saved model comes back as a message.
    protected override (Model, Cmd<Msg>) InitWithCmd() => (
        new Model(false, [], ""),
        Cmd.OfTask<Msg>(async ct => new Msg.Restored(await _persistence!.LoadAsync(ct))));

    protected override Model Update(Msg msg, Model model) => msg switch
    {
        Msg.Restored { Saved: { } saved } => saved with { Loaded = true },
        Msg.Restored => model with { Loaded = true, Items = [new Note(Guid.NewGuid(), "Welcome! Add a note, then reload the page.")] },
        Msg.DraftChanged m => model with { Draft = m.Text },
        Msg.Add when model.Draft.Trim() != "" => model with { Items = model.Items.Insert(0, new Note(Guid.NewGuid(), model.Draft.Trim())), Draft = "" },
        Msg.Delete m => model with { Items = model.Items.RemoveAll(n => n.Id == m.Id) },
        _ => model
    };

    public override async ValueTask DisposeAsync()
    {
        if (_persistence is not null) await _persistence.DisposeAsync(); // write a pending save
        await base.DisposeAsync();
    }
}

[JsonSerializable(typeof(Notes.Model))]
internal sealed partial class NotesJson : JsonSerializerContext;
