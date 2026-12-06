using System.Security.Cryptography;
using Microsoft.AspNetCore.Components;

namespace BlazorMVU.Demo.Examples;

public partial class Weather
{
    public sealed record Forecast(int TemperatureC, int Humidity, string Summary);

    // The last forecast stays visible while a new one loads or after a failure.
    public sealed record Model(Forecast? Forecast, bool IsLoading, string? Error);

    public abstract record Msg
    {
        public sealed record Fetch : Msg;
        public sealed record Received(Forecast Forecast) : Msg;
        public sealed record Failed(string Error) : Msg;
    }

    /// <summary>The weather API. A fake that fails one call in three, unless a test supplies another.</summary>
    [Parameter] public Func<CancellationToken, Task<Forecast>> LoadForecast { get; set; } = FakeApiAsync;

    protected override Model Init() => new(null, false, null);

    protected override (Model, Cmd<Msg>) UpdateWithCmd(Msg msg, Model model) => msg switch
    {
        // Ignore clicks while a request is in flight: one request at a time.
        Msg.Fetch when !model.IsLoading => (
            model with { IsLoading = true, Error = null },
            Cmd.OfTask<Forecast, Msg>(LoadForecast, f => new Msg.Received(f), e => new Msg.Failed(e.Message))),
        Msg.Received m => (model with { Forecast = m.Forecast, IsLoading = false }, Cmd.None<Msg>()),
        Msg.Failed m => (model with { IsLoading = false, Error = m.Error }, Cmd.None<Msg>()),
        _ => (model, Cmd.None<Msg>())
    };

    private static async Task<Forecast> FakeApiAsync(CancellationToken ct)
    {
        await Task.Delay(800, ct);
        if (RandomNumberGenerator.GetInt32(3) == 0)
        {
            throw new HttpRequestException("The weather service timed out.");
        }

        string[] skies = ["Sunny", "Cloudy", "Showers", "Windy"];
        return new Forecast(RandomNumberGenerator.GetInt32(-5, 31), RandomNumberGenerator.GetInt32(30, 95), skies[RandomNumberGenerator.GetInt32(skies.Length)]);
    }
}
