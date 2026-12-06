using System.Text.Json.Serialization;

namespace BlazorMVU.Tests.Core;

public sealed record Saved(int Count);

[JsonSerializable(typeof(Saved))]
[JsonSerializable(typeof(int))]
internal sealed partial class TestJson : JsonSerializerContext;

public class PersistenceTests : MvuTestContext
{
    private StatePersistence<Saved> Create(TimeSpan? debounce = null) =>
        new(JSInterop.JSRuntime, "k", TestJson.Default.Saved, new PersistenceOptions { SaveDebounce = debounce ?? TimeSpan.Zero });

    [Fact]
    public async Task Load_reads_and_deserializes_the_saved_model()
    {
        JSInterop.Setup<string?>("localStorage.getItem", "blazormvu_k").SetResult("""{"Count":3}""");

        (await Create().LoadAsync(Xunit.TestContext.Current.CancellationToken)).ShouldBe(new Saved(3));
    }

    [Fact]
    public async Task Load_returns_null_and_reports_unreadable_data()
    {
        JSInterop.Setup<string?>("localStorage.getItem", "blazormvu_k").SetResult("not json");
        var persistence = Create();
        Exception? error = null;
        persistence.OnError += e => error = e;

        (await persistence.LoadAsync(Xunit.TestContext.Current.CancellationToken)).ShouldBeNull();
        error.ShouldNotBeNull();
    }

    [Fact]
    public async Task Dispose_writes_a_queued_save()
    {
        var persistence = Create(TimeSpan.FromHours(1));

        persistence.QueueSave(new Saved(1));
        persistence.QueueSave(new Saved(2));
        await persistence.DisposeAsync();

        JSInterop.VerifyInvoke("localStorage.setItem").Arguments.ShouldBe(["blazormvu_k", """{"Count":2}"""]);
    }

    [Fact]
    public void The_persist_middleware_saves_after_a_change()
    {
        var persistence = new StatePersistence<int>(JSInterop.JSRuntime, "n", TestJson.Default.Int32, new PersistenceOptions { SaveDebounce = TimeSpan.Zero });
        var cut = RenderTest(middlewares: Middleware.Persist<int, string>(persistence));

        Send(cut, "ignored");
        Send(cut, "inc");

        cut.WaitForAssertion(() => JSInterop.VerifyInvoke("localStorage.setItem").Arguments.ShouldBe(["blazormvu_n", "1"]));
    }

    [Fact]
    public void A_prerendered_state_is_restored_without_running_init()
    {
        var state = AddBunitPersistentComponentState();
        state.Persist("counter", "42");

        var cut = Render<TestComponent>(p => p
            .Add(c => c.Prerender, new PrerenderState<int>("counter", TestJson.Default.Int32))
            .Add(c => c.OnInit, () => (0, Cmd.OfMsg("inc"))));

        cut.Markup.ShouldBe("42");
        cut.Instance.Received.ShouldBeEmpty();
    }
}
