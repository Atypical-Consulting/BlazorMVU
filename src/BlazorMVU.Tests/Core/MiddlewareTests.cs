namespace BlazorMVU.Tests.Core;

public class MiddlewareTests : MvuTestContext
{
    [Fact]
    public void Debounce_lets_only_the_last_message_of_a_burst_through()
    {
        var cut = RenderTest(middlewares: Middleware.Debounce<int, string>(TimeSpan.FromMilliseconds(300), time: Clock));

        Send(cut, "add:1");
        Send(cut, "add:2");
        Send(cut, "add:3");
        Clock.Advance(TimeSpan.FromMilliseconds(300));

        cut.WaitForAssertion(() => cut.Markup.ShouldBe("3"));
        cut.Instance.Received.ShouldBe(["add:3"]);
    }

    [Fact]
    public void Debounce_passes_messages_it_does_not_select()
    {
        var cut = RenderTest(middlewares: Middleware.Debounce<int, string>(TimeSpan.FromSeconds(1), msg => msg != "inc", Clock));

        Send(cut, "inc");

        cut.WaitForAssertion(() => cut.Markup.ShouldBe("1"));
    }

    [Fact]
    public void Throttle_drops_messages_inside_the_interval()
    {
        var cut = RenderTest(middlewares: Middleware.Throttle<int, string>(TimeSpan.FromSeconds(1), time: Clock));

        Send(cut, "inc");
        Send(cut, "inc");
        cut.WaitForAssertion(() => cut.Markup.ShouldBe("1"));

        Clock.Advance(TimeSpan.FromSeconds(1));
        Send(cut, "inc");
        cut.WaitForAssertion(() => cut.Markup.ShouldBe("2"));
    }

    [Fact]
    public void Filter_drops_rejected_messages()
    {
        var cut = RenderTest(middlewares: Middleware.Filter<int, string>((msg, _) => msg != "add:100"));

        Send(cut, "add:100");
        Send(cut, "inc");

        cut.WaitForAssertion(() => cut.Markup.ShouldBe("1"));
    }

    [Fact]
    public void Logger_sees_the_state_before_and_after()
    {
        var lines = new List<string>();
        var cut = RenderTest(middlewares: Middleware.Logger<int, string>(lines.Add));

        Send(cut, "inc");

        cut.WaitForAssertion(() => lines.ShouldBe(["[MVU] inc", "[MVU]   0 -> 1"]));
    }

    [Fact]
    public void ErrorHandler_catches_an_exception_from_update()
    {
        Exception? caught = null;
        var cut = RenderTest(
            (msg, model) => msg == "crash" ? throw new InvalidOperationException("bad") : Counter.Update(msg, model),
            middlewares: Middleware.ErrorHandler<int, string>((ex, _) => caught = ex));

        Send(cut, "crash");
        Send(cut, "inc");

        cut.WaitForAssertion(() => cut.Markup.ShouldBe("1"));
        caught.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public void Middleware_runs_in_the_order_given()
    {
        var order = new List<string>();
        MvuMiddleware<int, string> Tag(string name) => async (_, next) => { order.Add($"{name}>"); await next(); order.Add($"<{name}"); };
        var cut = RenderTest(middlewares: [Tag("a"), Tag("b")]);

        Send(cut, "inc");

        cut.WaitForAssertion(() => order.ShouldBe(["a>", "b>", "<b", "<a"]));
    }
}
