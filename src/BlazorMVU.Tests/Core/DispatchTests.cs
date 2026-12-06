namespace BlazorMVU.Tests.Core;

public class DispatchTests : MvuTestContext
{
    [Fact]
    public void Init_sets_the_first_state()
    {
        var cut = RenderTest(init: () => (7, Cmd.None<string>()));

        cut.Markup.ShouldBe("7");
    }

    [Fact]
    public void Dispatch_runs_update_and_renders()
    {
        var cut = RenderTest();

        Send(cut, "inc");
        Send(cut, "inc");

        cut.WaitForAssertion(() => cut.Markup.ShouldBe("2"));
    }

    [Fact]
    public async Task Dispatch_from_many_threads_loses_no_update()
    {
        var cut = RenderTest();

        await Task.WhenAll(Enumerable.Range(0, 200).Select(_ => Task.Run(() => Send(cut, "inc"))));

        cut.WaitForAssertion(() => cut.Markup.ShouldBe("200"));
    }

    [Fact]
    public void An_update_that_returns_the_same_model_does_not_render()
    {
        var cut = RenderTest();
        var renders = cut.RenderCount;

        Send(cut, "ignored");

        cut.WaitForAssertion(() => cut.Instance.Received.ShouldBe(["ignored"]));
        cut.RenderCount.ShouldBe(renders);
    }
}
