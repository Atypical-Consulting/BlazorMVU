using Microsoft.JSInterop;

namespace BlazorMVU.Tests.Core;

public class SubscriptionTests : MvuTestContext
{
    [Fact]
    public void A_timer_ticks_with_the_clock()
    {
        var cut = RenderTest(subscriptions: _ => Sub.Every(TimeSpan.FromSeconds(1), "inc"));

        for (var i = 0; i < 3; i++) Clock.Advance(TimeSpan.FromSeconds(1));

        cut.WaitForAssertion(() => cut.Markup.ShouldBe("3"));
    }

    [Fact]
    public void A_timer_stops_when_it_is_no_longer_returned()
    {
        var cut = RenderTest(subscriptions: model => model < 2 ? Sub.Every(TimeSpan.FromSeconds(1), "inc") : Sub.None<string>());

        for (var i = 0; i < 5; i++)
        {
            Clock.Advance(TimeSpan.FromSeconds(1));
            cut.WaitForState(() => true);
        }

        cut.WaitForAssertion(() => cut.Markup.ShouldBe("2"));
    }

    [Fact]
    public void An_unchanged_subscription_keeps_running_across_updates()
    {
        int started = 0, stopped = 0;
        var sub = Sub.Custom<string>((_, _) => { started++; return new Teardown(() => stopped++); }, "socket");
        var cut = RenderTest(subscriptions: model => model < 3 ? sub : Sub.None<string>());

        Send(cut, "inc");
        Send(cut, "inc");
        cut.WaitForAssertion(() => cut.Markup.ShouldBe("2"));
        (started, stopped).ShouldBe((1, 0));

        Send(cut, "inc");
        cut.WaitForAssertion(() => (started, stopped).ShouldBe((1, 1)));
    }

    [Fact]
    public void A_custom_subscription_dispatches_into_the_component()
    {
        Action<string>? dispatch = null;
        var cut = RenderTest(subscriptions: _ => Sub.Custom<string>((d, _) => { dispatch = d; return new Teardown(() => { }); }, "push"));

        dispatch!("add:4");

        cut.WaitForAssertion(() => cut.Markup.ShouldBe("4"));
    }

    [Fact]
    public async Task Disposing_the_component_stops_its_subscriptions()
    {
        var stopped = false;
        RenderTest(subscriptions: _ => Sub.Custom<string>((_, _) => new Teardown(() => stopped = true), "s"));

        await DisposeComponentsAsync();

        stopped.ShouldBeTrue();
    }

    [Fact]
    public void A_browser_event_reaches_update_through_the_js_module()
    {
        var module = JSInterop.SetupModule("./_content/BlazorMVU/blazormvu.js");
        module.SetupModule("subscribe", _ => true);
        var cut = RenderTest(subscriptions: _ => Sub.OnKeyDown<string>(key => $"add:{key}"));

        cut.WaitForAssertion(() => module.Invocations["subscribe"].Count.ShouldBe(1));
        var invocation = module.Invocations["subscribe"].Single();
        invocation.Arguments[0].ShouldBe("keydown");
        var listener = (DotNetObjectReference<BrowserEventListener>)invocation.Arguments[1]!;
        listener.Value.OnString("7");

        cut.WaitForAssertion(() => cut.Markup.ShouldBe("7"));
    }

    private sealed class Teardown(Action onDispose) : IDisposable
    {
        public void Dispose() => onDispose();
    }
}
