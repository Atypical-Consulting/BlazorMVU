namespace BlazorMVU.Tests.Core;

/// <summary>A bUnit context with a fake clock, so timers and delays advance only when a test says so.</summary>
public abstract class MvuTestContext : BunitContext
{
    protected FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));

    protected MvuTestContext()
    {
        Services.AddSingleton<TimeProvider>(Clock);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    protected IRenderedComponent<TestComponent> RenderTest(
        Func<string, int, (int, Cmd<string>)>? update = null,
        Func<(int, Cmd<string>)>? init = null,
        Func<int, Sub<string>>? subscriptions = null,
        params MvuMiddleware<int, string>[] middlewares) =>
        Render<TestComponent>(p =>
        {
            p.Add(c => c.OnUpdate, update ?? Counter.Update);
            if (init is not null) p.Add(c => c.OnInit, init);
            if (subscriptions is not null) p.Add(c => c.OnSubscriptions, subscriptions);
            p.Add(c => c.Middlewares, middlewares);
        });

    protected static void Send(IRenderedComponent<TestComponent> cut, string msg) => cut.Instance.Send(msg);
}
