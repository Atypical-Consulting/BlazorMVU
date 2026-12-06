namespace BlazorMVU.Demo.Examples;

public partial class Counter
{
    // Messages: everything that can happen to this component.
    public enum Msg { Increment, Decrement, Reset }

    // The model is a plain int.
    protected override int Init() => 0;

    // Update is a pure function: same message + same model = same result.
    protected override int Update(Msg msg, int model) => msg switch
    {
        Msg.Increment => model + 1,
        Msg.Decrement => model - 1,
        Msg.Reset => 0,
        _ => model
    };
}
