namespace BlazorMVU.Tests.Core;

public class CmdTests : MvuTestContext
{
    [Fact]
    public void A_command_from_init_dispatches_its_result()
    {
        var cut = RenderTest(init: () => (0, Cmd.OfTask<string>(_ => Task.FromResult("add:5"))));

        cut.WaitForAssertion(() => cut.Markup.ShouldBe("5"));
    }

    [Fact]
    public void A_batch_runs_every_command()
    {
        var cut = RenderTest((msg, model) => msg == "go"
            ? (model, Cmd.Batch(Cmd.OfMsg("add:1"), Cmd.OfMsg("add:10"), Cmd.OfFunc(() => "add:100")))
            : Counter.Update(msg, model));

        Send(cut, "go");

        cut.WaitForAssertion(() => cut.Markup.ShouldBe("111"));
    }

    [Fact]
    public void A_delay_waits_for_the_clock()
    {
        var cut = RenderTest((msg, model) => msg == "later"
            ? (model, Cmd.DelayMsg(TimeSpan.FromSeconds(1), "inc"))
            : Counter.Update(msg, model));

        Send(cut, "later");
        Clock.Advance(TimeSpan.FromMilliseconds(999));
        cut.Markup.ShouldBe("0");

        Clock.Advance(TimeSpan.FromMilliseconds(1));
        cut.WaitForAssertion(() => cut.Markup.ShouldBe("1"));
    }

    [Fact]
    public void OfTask_turns_a_failure_into_a_message()
    {
        var cut = RenderTest((msg, model) => msg switch
        {
            "load" => (model, Cmd.OfTask<int, string>(
                _ => throw new InvalidOperationException("boom"),
                n => $"add:{n}",
                e => $"error:{e.Message}")),
            _ => (model, Cmd.None<string>())
        });

        Send(cut, "load");

        cut.WaitForAssertion(() => cut.Instance.Received.ShouldBe(["load", "error:boom"]));
    }

    [Fact]
    public async Task Disposing_the_component_cancels_running_commands()
    {
        var cancelled = new TaskCompletionSource();
        RenderTest(init: () => (0, Cmd.OfTaskUnit<string>(async ct =>
        {
            ct.Register(() => cancelled.SetResult());
            await Task.Delay(Timeout.Infinite, ct);
        })));

        await DisposeComponentsAsync();

        cancelled.Task.IsCompleted.ShouldBeTrue();
    }
}
