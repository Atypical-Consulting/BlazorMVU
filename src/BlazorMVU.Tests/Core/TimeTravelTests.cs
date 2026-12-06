namespace BlazorMVU.Tests.Core;

public class TimeTravelTests : MvuTestContext
{
    private IRenderedComponent<TestComponent> RenderWithHistory(Func<int, Sub<string>>? subscriptions = null) =>
        Render<TestComponent>(p => p
            .Add(c => c.EnableTimeTravel, true)
            .Add(c => c.OnUpdate, Counter.Update)
            .Add(c => c.OnSubscriptions, subscriptions ?? (_ => Sub.None<string>())));

    [Fact]
    public void Every_state_is_recorded()
    {
        var cut = RenderWithHistory();

        Send(cut, "inc");
        Send(cut, "inc");

        cut.WaitForAssertion(() => cut.Instance.Debugger!.History.Select(h => h.State).ShouldBe([0, 1, 2]));
    }

    [Fact]
    public void Travelling_shows_a_past_state()
    {
        var cut = RenderWithHistory();
        Send(cut, "inc");
        Send(cut, "inc");
        cut.WaitForAssertion(() => cut.Markup.ShouldBe("2"));

        cut.InvokeAsync(() => cut.Instance.TravelTo(1));

        cut.Markup.ShouldBe("1");
        cut.Instance.Debugger!.IsPaused.ShouldBeTrue();
    }

    [Fact]
    public void Dispatching_in_the_past_branches_from_there()
    {
        var cut = RenderWithHistory();
        Send(cut, "inc");
        Send(cut, "inc");
        cut.WaitForAssertion(() => cut.Markup.ShouldBe("2"));
        cut.InvokeAsync(() => cut.Instance.TravelTo(0));

        Send(cut, "add:10");

        cut.WaitForAssertion(() => cut.Markup.ShouldBe("10"));
        cut.Instance.Debugger!.History.Select(h => h.State).ShouldBe([0, 10]);
        cut.Instance.Debugger.IsPaused.ShouldBeFalse();
    }

    [Fact]
    public void Subscriptions_pause_while_viewing_the_past()
    {
        var cut = RenderWithHistory(_ => Sub.Every(TimeSpan.FromSeconds(1), "inc"));
        Clock.Advance(TimeSpan.FromSeconds(1));
        cut.WaitForAssertion(() => cut.Markup.ShouldBe("1"));

        cut.InvokeAsync(() => cut.Instance.TravelTo(0));
        Clock.Advance(TimeSpan.FromSeconds(5));
        cut.Markup.ShouldBe("0");

        // Resuming continues from the state on screen and drops the states after it.
        cut.InvokeAsync(() => cut.Instance.ResumeTimeTravel());
        cut.Markup.ShouldBe("0");
        Clock.Advance(TimeSpan.FromSeconds(1));
        cut.WaitForAssertion(() => cut.Markup.ShouldBe("1"));
        cut.Instance.Debugger!.History.Select(h => h.State).ShouldBe([0, 1]);
    }
}
