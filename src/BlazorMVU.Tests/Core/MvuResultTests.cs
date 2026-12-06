namespace BlazorMVU.Tests.Core;

public class MvuResultTests
{
    [Fact]
    public void A_null_success_is_still_a_success()
    {
        var result = MvuResult.Success<string?>(null);

        result.IsSuccess.ShouldBeTrue();
        result.Map(v => v is null).Value.ShouldBeTrue();
        result.Match(_ => "ok", _ => "failed").ShouldBe("ok");
    }

    [Fact]
    public void Map_skips_a_failure()
    {
        var result = MvuResult.Failure<int>("nope").Map(v => v + 1);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Message.ShouldBe("nope");
    }

    [Fact]
    public void Try_captures_the_exception()
    {
        MvuResult.Try<int>(() => throw new FormatException()).Error.ShouldBeOfType<FormatException>();
    }
}
