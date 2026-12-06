# BlazorMVU

The Model-View-Update (Elm) architecture for Blazor. A component holds one immutable model. The markup renders it. Every change goes through a pure `Update` function. Side effects are commands, and outside events are subscriptions.

```razor
@inherits MvuComponent<int, Counter.Msg>

<button @onclick="@(() => Dispatch(Msg.Decrement))">−</button>
<output>@State</output>
<button @onclick="@(() => Dispatch(Msg.Increment))">+</button>

@code {
  public enum Msg { Increment, Decrement }

  protected override int Init() => 0;

  protected override int Update(Msg msg, int model) => msg switch
  {
    Msg.Increment => model + 1,
    Msg.Decrement => model - 1,
    _ => model
  };
}
```

## What is in the box

- `MvuComponent<TModel, TMsg>`: dispatch from any thread, with each update running alone on the renderer's dispatcher
- `Cmd<TMsg>`: async tasks (success and failure as messages), batches and delays, all cancelled when the component is disposed
- `Sub<TMsg>`:
  - timers and timeouts
  - browser events: keys, resize, mouse, tab visibility, network status
  - custom sources
  
  They are diffed by key after each update, so running ones are not restarted.
- Middleware: logging, timing, filter, error handler, debounce, throttle, persistence
- Time travel: state history, scrub back, branch from the past
- `StatePersistence<TModel>`: `localStorage` or `sessionStorage`, debounced, with source-generated JSON
- Prerendered state handed to the client
- `TimeProvider` support for deterministic tests
- Trimming and Native AOT compatible

Start a new app with the template:

```bash
dotnet new install BlazorMVU.Templates
dotnet new blazormvu -o MyApp
```

Documentation, the live demo and the source are on [GitHub](https://github.com/Atypical-Consulting/BlazorMVU).
