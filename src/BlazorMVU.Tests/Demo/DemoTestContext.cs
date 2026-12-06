using DaisyBlazor;

namespace BlazorMVU.Tests.Demo;

public abstract class DemoTestContext : BunitContext
{
    protected FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));

    protected DemoTestContext()
    {
        Services.AddDaisyBlazor(o => o.DefaultButtonVariant = DaisyBlazor.Variant.Filled);
        Services.AddSingleton<TimeProvider>(Clock);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    protected static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

}
