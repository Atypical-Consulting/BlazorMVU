using BlazorMVU.Demo.Examples;
using BlazorMVU.Demo.Shared;
using Microsoft.AspNetCore.Components;

namespace BlazorMVU.Tests.Demo;

public class CatalogTests : DemoTestContext
{
    public static TheoryData<string> Slugs => [.. ExampleCatalog.All.Select(e => e.Slug)];

    [Theory]
    [MemberData(nameof(Slugs))]
    public void Every_example_renders_and_ships_its_source(string slug)
    {
        var example = ExampleCatalog.Find(slug)!;

        var cut = Render(builder => { builder.OpenComponent(0, example.Component); builder.CloseComponent(); });

        cut.Markup.ShouldNotBeNullOrWhiteSpace();
        example.Files.ShouldAllBe(file => ExampleSource.Read(file).Length > 50);
    }
}

public class CounterTests : DemoTestContext
{
    [Fact]
    public void Buttons_change_the_count()
    {
        var cut = Render<Counter>();

        cut.Find("[aria-label=Increment]").Click();
        cut.Find("[aria-label=Increment]").Click();
        cut.Find("[aria-label=Decrement]").Click();

        cut.Find("output").TextContent.ShouldBe("1");
    }
}

public class ReverserTests : DemoTestContext
{
    [Fact]
    public void Typing_shows_the_text_reversed()
    {
        var cut = Render<Reverser>();

        cut.Find("input").Input("héllo👋");

        cut.Find("[data-testid=reversed]").TextContent.ShouldBe("👋olléh");
    }
}

public class PasswordFormTests : DemoTestContext
{
    [Fact]
    public void Submit_is_enabled_only_when_the_form_is_valid()
    {
        var cut = Render<PasswordForm>();
        var inputs = cut.FindAll("input");
        inputs[0].Input("Ada");
        cut.FindAll("input")[1].Input("secret12");
        cut.FindAll("input")[2].Input("secret1");

        Submit(cut).HasAttribute("disabled").ShouldBeTrue();

        cut.FindAll("input")[2].Input("secret12");
        Submit(cut).HasAttribute("disabled").ShouldBeFalse();
    }

    private static AngleSharp.Dom.IElement Submit(IRenderedComponent<PasswordForm> cut) =>
        cut.FindAll("button").First(b => b.TextContent.Contains("Create account"));
}

public class TodoListTests : DemoTestContext
{
    [Fact]
    public void Items_with_the_same_text_are_independent()
    {
        var cut = Render<TodoList>(p => p.Add(c => c.InitialTodos, ["Write tests"]));

        cut.Find("input[aria-label='New task']").Input("Write tests");
        cut.Find("form").Submit();
        cut.FindAll(".todo-item input[type=checkbox]")[1].Change(true);

        cut.FindAll(".todo-item input[type=checkbox]").Select(c => c.HasAttribute("checked")).ShouldBe([false, true]);
    }
}

public class FetchTextTests : DemoTestContext
{
    [Fact]
    public void The_text_loads_on_init()
    {
        var cut = Render<FetchText>(p => p.Add(c => c.Latency, TimeSpan.Zero));

        cut.WaitForAssertion(() => cut.Find("blockquote").TextContent.ShouldContain("best of times"), Patience);
    }

    [Fact]
    public void The_caller_decides_how_the_state_looks()
    {
        var cut = Render<FetchText>(p => p
            .Add(c => c.Latency, TimeSpan.Zero)
            .Add(c => c.ChildContent, (RenderFragment<FetchText.Model>)(state => b => b.AddContent(0, state is FetchText.Model.Loaded ? "done" : "wait"))));

        cut.WaitForAssertion(() => cut.Markup.ShouldStartWith("done"), Patience);
    }
}

public class WeatherTests : DemoTestContext
{
    [Fact]
    public void A_failure_shows_an_error_and_retry_recovers()
    {
        var calls = 0;
        var cut = Render<Weather>(p => p.Add(c => c.LoadForecast, _ => ++calls == 1
            ? Task.FromException<Weather.Forecast>(new HttpRequestException("down"))
            : Task.FromResult(new Weather.Forecast(21, 40, "Sunny"))));

        cut.FindAll("button").First(b => b.TextContent.Contains("Get the forecast")).Click();
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("down"), Patience);

        cut.FindAll("button").First(b => b.TextContent.Contains("Retry")).Click();
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("21 °C"), Patience);
        cut.Markup.ShouldNotContain("down");
    }
}

public class StopwatchTests : DemoTestContext
{
    [Fact]
    public void Elapsed_time_follows_the_clock_and_freezes_on_stop()
    {
        var cut = Render<Stopwatch>();

        cut.FindAll("button").First(b => b.TextContent.Contains("Start")).Click();
        for (var i = 0; i < 30; i++) Clock.Advance(TimeSpan.FromMilliseconds(47));
        cut.WaitForAssertion(() => cut.Find("[role=timer]").TextContent.ShouldBe("00:01.41"), Patience);

        cut.FindAll("button").First(b => b.TextContent.Contains("Stop")).Click();
        Clock.Advance(TimeSpan.FromSeconds(10));
        cut.Find("[role=timer]").TextContent.ShouldBe("00:01.41");
    }
}

public class ParentChildTests : DemoTestContext
{
    [Fact]
    public void The_same_value_can_be_broadcast_twice()
    {
        var cut = Render<ParentChild>();
        var send = () => cut.FindAll("button").First(b => b.TextContent.Contains("Send to all")).Click();

        send();
        cut.WaitForAssertion(() => cut.Find("[data-testid=count-A]").TextContent.ShouldBe("5"));
        cut.Find("[aria-label='Increment A']").Click();
        send();

        cut.WaitForAssertion(() => cut.Find("[data-testid=count-A]").TextContent.ShouldBe("5"));
    }

    [Fact]
    public void Children_report_to_the_parent()
    {
        var cut = Render<ParentChild>();

        foreach (var send in cut.FindAll("button").Where(b => b.TextContent.Contains("Send to parent")).ToList()) send.Click();

        cut.WaitForAssertion(() => cut.Find("[data-testid=total]").TextContent.ShouldBe("110"));
    }
}

public class SearchTests : DemoTestContext
{
    [Fact]
    public void Fast_typing_sends_one_search()
    {
        var cut = Render<Search>();

        foreach (var text in new[] { "t", "ta", "tas", "task" }) cut.Find("input").Input(text);
        Clock.Advance(TimeSpan.FromMilliseconds(300));

        cut.WaitForAssertion(() => cut.Find("[data-testid=searches]").TextContent.ShouldBe("1"), Patience);
        cut.Find("[data-testid=keystrokes]").TextContent.ShouldBe("4");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("TaskCompletionSource"), Patience);
    }
}

public class ShoppingCartTests : DemoTestContext
{
    [Fact]
    public void A_coupon_follows_the_cart_total()
    {
        var cut = Render<ShoppingCart>();
        cut.WaitForAssertion(() => cut.Find("[aria-label='Add Wireless mouse']"), Patience);
        cut.Find("[aria-label='Add Wireless mouse']").Click();
        cut.WaitForElement("input[aria-label='Coupon code']", Patience).Input("SAVE10");
        cut.Find("form").Submit();
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("−2.99 €"), Patience);

        cut.Find("[aria-label='Add one Wireless mouse']").Click();
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("−5.98 €"), Patience);
    }

    [Fact]
    public void An_invalid_coupon_keeps_the_cart()
    {
        var cut = Render<ShoppingCart>();
        cut.WaitForAssertion(() => cut.Find("[aria-label='Add Wireless mouse']"), Patience);
        cut.Find("[aria-label='Add Wireless mouse']").Click();
        cut.WaitForElement("input[aria-label='Coupon code']", Patience).Input("NOPE");
        cut.Find("form").Submit();

        cut.WaitForAssertion(() => cut.Markup.ShouldContain("not a valid coupon"), Patience);
        cut.Markup.ShouldContain("29.90 €");
    }
}

public class NotesTests : DemoTestContext
{
    [Fact]
    public void Saved_notes_are_restored()
    {
        JSInterop.Setup<string?>("localStorage.getItem", "blazormvu_notes")
            .SetResult("""{"Loaded":true,"Items":[{"Id":"7b1d3f0e-0000-0000-0000-000000000000","Text":"Buy milk"}],"Draft":""}""");

        var cut = Render<Notes>();

        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Buy milk"), Patience);
    }
}
