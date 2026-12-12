![BlazorMVU banner](.github/banner.png)

# BlazorMVU
A Model-View-Update (MVU) pattern implementation for Blazor.
---

[![Atypical-Consulting - BlazorMVU](https://img.shields.io/static/v1?label=Atypical-Consulting&message=BlazorMVU&color=blue&logo=github)](https://github.com/Atypical-Consulting/BlazorMVU "Go to GitHub repo")
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](https://opensource.org/licenses/MIT)
[![.NET 11](https://img.shields.io/badge/.NET-11.0-purple?logo=dotnet)](https://dotnet.microsoft.com/en-us/download/dotnet/11.0)
[![stars - BlazorMVU](https://img.shields.io/github/stars/Atypical-Consulting/BlazorMVU?style=social)](https://github.com/Atypical-Consulting/BlazorMVU)
[![forks - BlazorMVU](https://img.shields.io/github/forks/Atypical-Consulting/BlazorMVU?style=social)](https://github.com/Atypical-Consulting/BlazorMVU)

[![GitHub tag](https://img.shields.io/github/tag/Atypical-Consulting/BlazorMVU?include_prereleases=&sort=semver&color=blue)](https://github.com/Atypical-Consulting/BlazorMVU/releases/)
[![issues - BlazorMVU](https://img.shields.io/github/issues/Atypical-Consulting/BlazorMVU)](https://github.com/Atypical-Consulting/BlazorMVU/issues)
[![GitHub pull requests](https://img.shields.io/github/issues-pr/Atypical-Consulting/BlazorMVU)](https://github.com/Atypical-Consulting/BlazorMVU/pulls)
[![GitHub contributors](https://img.shields.io/github/contributors/Atypical-Consulting/BlazorMVU)](https://github.com/Atypical-Consulting/BlazorMVU/graphs/contributors)
[![GitHub last commit](https://img.shields.io/github/last-commit/Atypical-Consulting/BlazorMVU)](https://github.com/Atypical-Consulting/BlazorMVU/commits/main)

---

## Table of Contents

* [Introduction](#introduction)
* [The Problem](#the-problem)
* [The Solution](#the-solution)
* [Features](#features)
* [The demo](#the-demo)
* [Tech Stack](#tech-stack)
* [Roadmap](#roadmap)
* [Installation](#installation)
* [Usage](#usage)
* [Architecture](#architecture)
* [Project Structure](#project-structure)
* [Running the Tests](#running-the-tests)
* [Stats](#stats)
* [Contributing](#contributing)
* [License](#license)
* [Contact](#contact)
* [Acknowledgements](#acknowledgements)

## Introduction

**BlazorMVU** is a library that implements the Model-View-Update (MVU) pattern for Blazor. It provides a structured way to organize your Blazor components and manage their state, making your code more understandable and easier to maintain.

![The BlazorMVU demo](./assets/demo.png)

Demo: This Blazor project is deployed on [GitHub Pages](https://atypical-consulting.github.io/BlazorMVU/)


## The Problem

The Elm architecture, or Model-View-Update (MVU), is a simple yet powerful pattern for structuring applications. It has gained popularity due to its simplicity, maintainability, and robustness. However, despite its advantages, the Elm architecture has not been widely adopted in the Blazor community.

Blazor, as a framework, is flexible and allows for various design patterns to be implemented, including MVU. However, there hasn't been a straightforward way to implement the Elm architecture in Blazor — leaving developers to manage complex component state with ad-hoc patterns that are hard to test and reason about.

## The Solution

**BlazorMVU** brings the benefits of the Elm architecture to the Blazor community. By providing a library that implements the MVU pattern, we make it easier for developers to structure their Blazor applications in a way that is easy to understand, maintain, and test.

By reducing the complexity associated with state management and UI updates, developers can focus more on the business logic of their applications, leading to more robust and reliable software.

## Features

- **One base class.** Inherit `MvuComponent<TModel, TMsg>` and override `Init` and `Update`. Override `InitWithCmd` and `UpdateWithCmd` instead when a step has side effects.
- **Safe dispatch.** `Dispatch` can be called from any thread. Each update runs alone on the renderer's dispatcher, so no update is lost.
- **Commands (`Cmd<TMsg>`)** for side effects. They run after the new model is committed, and their token is cancelled when the component goes away:
  - `Cmd.OfTask`, plus an overload that maps both success and failure to messages
  - `Cmd.OfMsg`, `Cmd.OfFunc`, `Cmd.OfEffect`
  - `Cmd.Batch`
  - `Cmd.Delay`, `Cmd.DelayMsg`
- **Subscriptions (`Sub<TMsg>`)** for outside events. The component diffs them by key after each update: a timer that is still wanted keeps running, a new one starts, a removed one stops.
  - `Sub.Timer`, `Sub.Every`, `Sub.Timeout`
  - `Sub.OnKeyDown`, `Sub.OnKeyUp`, `Sub.OnWindowResize`, `Sub.OnMouseMove`, `Sub.OnVisibilityChange` and `Sub.OnOnlineStatusChange`, all through a small JS module that ships in the package
  - `Sub.Custom` for anything else
- **Middleware** around each update. Built in:
  - `Logger`, `ConsoleLogger`, `Timing`
  - `Filter`, `ErrorHandler`
  - `Debounce` and `Throttle`
  - `Persist`
- **Time travel.** `EnableTimeTravel` records every state. `TravelTo(i)` shows a past state and pauses subscriptions. Dispatching from there branches the history.
- **Persistence.** `StatePersistence<TModel>` saves to `localStorage` or `sessionStorage`. Saves are debounced, failures never throw, and serialization uses a source-generated `JsonTypeInfo`.
- **Prerendering.** Override `PersistPrerenderedState` and the state computed on the server is reused on the client instead of running `Init` again.
- **Testable.** Timers, delays and middleware read the `TimeProvider` registered in DI, so a test can advance a `FakeTimeProvider`.
- **Trimming and Native AOT compatible** (`IsTrimmable`, `IsAotCompatible`).

## The demo

The [demo](https://atypical-consulting.github.io/BlazorMVU/) has thirteen examples. Each one shows the running component next to its own source:

| Group | Examples |
|---|---|
| Basics | Counter, text reverser, password form, todo list |
| Commands | Fetch on init, fetch with errors and retry, shopping cart |
| Subscriptions | Stopwatch (timer), browser events (keys, resize, tab visibility, network) |
| Composition | Parent and children |
| Tooling | Time travel (pixel canvas with a history slider), middleware (debounced search with a live log), persistence (notes that survive a reload) |

The UI is built with [DaisyBlazor](https://github.com/phmatray/daisyblazor) (Tailwind CSS v4 and daisyUI v5) and has light and dark themes.

## Tech Stack

| Layer | Technology |
|-------|-----------|
| Runtime | .NET 11 (SDK pinned in `global.json`) |
| UI | Blazor WebAssembly, AOT-compiled on publish; DaisyBlazor for the demo |
| Language | C# 15 |
| Testing | xUnit v3, bUnit, Shouldly and FakeTimeProvider on Microsoft.Testing.Platform |
| Build | [Isotope](https://github.com/Atypical-Consulting/Isotope) (`build.cs`), Central Package Management, MinVer |
| CI/CD | GitHub Actions: CI on every PR, NuGet release by release-please, demo on GitHub Pages |

## Roadmap

- **First NuGet release**: merge the release-please PR for `v2.0.0` to publish `BlazorMVU` and `BlazorMVU.Templates`
- **Blazor Web App template**: a `dotnet new` template with interactive render modes and prerendering
- **Child components**: a helper to embed a child's model and messages in the parent's (`Cmd.Map`, `Sub.Map`)
- **DevTools panel**: a reusable time-travel panel component instead of the demo's own

> **Want to contribute?** Pick any roadmap item and open a PR. See [CONTRIBUTING.md](./CONTRIBUTING.md) for guidelines.

## Stats

![Alt](https://repobeats.axiom.co/api/embed/26eb4f8ccaa87d22a857066599225c9f542a4070.svg "Repobeats analytics image")

[![Star history](https://api.star-history.com/svg?repos=Atypical-Consulting/BlazorMVU&type=Date)](https://star-history.com/#Atypical-Consulting/BlazorMVU&Date)

## Installation

```bash
dotnet add package BlazorMVU
```

Or start a new app from the template:

```bash
dotnet new install BlazorMVU.Templates
dotnet new blazormvu -o MyApp
```

> [!NOTE]
> Version 2.0.0 is the first release published on NuGet.org. Until it is out, build from source: clone the repository and add a project reference to `src/BlazorMVU.Core/BlazorMVU.Core.csproj`.

## Usage

### A component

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

### Commands

Return a command with the new model. Both outcomes of an async call come back as messages:

```csharp
public sealed record Model(Forecast? Forecast, bool IsLoading, string? Error);

public abstract record Msg
{
  public sealed record Fetch : Msg;
  public sealed record Received(Forecast Forecast) : Msg;
  public sealed record Failed(string Error) : Msg;
}

protected override Model Init() => new(null, false, null);

protected override (Model, Cmd<Msg>) UpdateWithCmd(Msg msg, Model model) => msg switch
{
  Msg.Fetch when !model.IsLoading => (
    model with { IsLoading = true, Error = null },
    Cmd.OfTask<Forecast, Msg>(Api.GetForecastAsync, f => new Msg.Received(f), e => new Msg.Failed(e.Message))),
  Msg.Received m => (model with { Forecast = m.Forecast, IsLoading = false }, Cmd.None<Msg>()),
  Msg.Failed m => (model with { IsLoading = false, Error = m.Error }, Cmd.None<Msg>()),
  _ => (model, Cmd.None<Msg>())
};
```

To start a load with the component, override `InitWithCmd` instead of `Init`.

### Subscriptions

Return the subscriptions the current model needs. The timer below runs only while the stopwatch runs. It gets the time in its message, so `Update` stays pure:

```csharp
protected override Sub<Msg> Subscriptions(Model model) => model.IsRunning
  ? Sub.Timer<Msg>(TimeSpan.FromMilliseconds(50), now => new Msg.Tick(now), "display")
  : Sub.None<Msg>();
```

Browser events work the same way:

```csharp
protected override Sub<Msg> Subscriptions(Model model) => Sub.Batch(
  Sub.OnKeyDown<Msg>(key => new Msg.KeyPressed(key)),
  Sub.OnWindowResize<Msg>((width, height) => new Msg.Resized(width, height)));
```

### Middleware

```csharp
protected override void OnInitialized()
{
  UseMiddleware(
    Middleware.Debounce<Model, Msg>(TimeSpan.FromMilliseconds(300), msg => msg is Msg.RunSearch, Time),
    Middleware.ConsoleLogger<Model, Msg>());

  base.OnInitialized();
}
```

A middleware is a function of the dispatch context and `next`. Skip `next()` to drop the message. After `next()` returns, `context.NewModel` holds the updated state.

### Persistence

```csharp
[JsonSerializable(typeof(Model))]
internal sealed partial class AppJson : JsonSerializerContext;

protected override void OnInitialized()
{
  _persistence = new StatePersistence<Model>(JS, "notes", AppJson.Default.Model);
  UseMiddleware(Middleware.Persist<Model, Msg>(_persistence)); // saves after each change
  base.OnInitialized();
}

protected override (Model, Cmd<Msg>) InitWithCmd() => (
  Model.Empty,
  Cmd.OfTask<Msg>(async ct => new Msg.Restored(await _persistence!.LoadAsync(ct))));
```

### Time travel

```razor
<PixelCanvas EnableTimeTravel="true" TimeTravelMaxHistory="200" />
```

Inside the component, `Debugger.History` lists every state with the message that produced it. `TravelTo(index)` shows a past state, and `ResumeTimeTravel()` continues from the state on screen. The demo's time-travel example draws its history panel from these.

### Testing

Register a `FakeTimeProvider`. Timers, delays and the timed middleware then advance only when the test says so:

```csharp
var clock = new FakeTimeProvider();
Services.AddSingleton<TimeProvider>(clock);

var cut = Render<Stopwatch>();
cut.Find("button").Click(); // Start
clock.Advance(TimeSpan.FromSeconds(1));

cut.WaitForAssertion(() => cut.Find("[role=timer]").TextContent.ShouldBe("00:01.00"));
```

## Architecture

```
          ┌────────────── Dispatch(msg) ◀──────────────┐
          ▼                                            │
   ┌─────────────┐   (msg, model)   ┌──────────────┐   │
   │ Middleware  │ ───────────────▶ │    Update    │   │
   │ log/debounce│                 │  (pure fn)   │   │
   └─────────────┘                  └──────┬───────┘   │
                                  new model│ + Cmd     │
                    ┌──────────────────────┼───────────┤
                    ▼                      ▼           │
             ┌────────────┐        ┌─────────────┐     │
             │    View    │        │  Commands   │ ────┤ messages
             │  (Razor)   │        │ async, delay│     │
             └────────────┘        └─────────────┘     │
                                   ┌─────────────┐     │
             Subscriptions(model) ▶│Subscriptions│ ────┘
             diffed by key         │timer/browser│
                                   └─────────────┘
```

- **Model**: an immutable record, the whole state of the component
- **Message**: what happened, usually an abstract record with one case per event
- **Update**: `(msg, model) → model`, or `(model, Cmd)` when a side effect is needed
- **View**: the Razor markup, a function of the model
- **Cmd**: side effects that report back with messages
- **Sub**: outside event sources, chosen from the model

### Project Structure

```
BlazorMVU/
├── build.cs                     # The build: dotnet run build.cs -- test pack
├── src/
│   ├── BlazorMVU.Core/          # The library (NuGet package BlazorMVU)
│   │   ├── MvuComponent.cs      # Base component: dispatch, commands, subscription diff
│   │   ├── Cmd.cs, Sub.cs       # Commands and subscriptions
│   │   ├── Middleware.cs        # Dispatch pipeline and built-in middleware
│   │   ├── BrowserSubscription.cs, wwwroot/blazormvu.js  # Browser events
│   │   ├── StatePersistence.cs  # localStorage / sessionStorage
│   │   ├── TimeTravel.cs        # State history
│   │   └── MvuResult.cs         # Result type
│   ├── BlazorMVU.Demo/          # The demo (DaisyBlazor), one example per file pair in Examples/
│   ├── BlazorMVU.Templates/     # Packs templates/ as BlazorMVU.Templates
│   └── BlazorMVU.Tests/         # Library and demo tests
├── templates/blazormvu/         # Source of `dotnet new blazormvu`
├── Directory.Build.props        # Shared settings and package metadata
├── Directory.Packages.props     # Package versions
└── BlazorMVU.slnx
```

## Running the Tests

```bash
dotnet test                 # or: dotnet run build.cs -- test
```

The tests run on Microsoft.Testing.Platform, which `global.json` enables. CI also collects code coverage.

## Contributing

Contributions are welcome! Please read the [CONTRIBUTION GUIDELINES](https://github.com/Atypical-Consulting/BlazorMVU/blob/dev/CONTRIBUTING.md) first.

## License

This project is licensed under the terms of the MIT license. If you use this library in your project, please consider adding a link to this repository in your project's README.

This project is maintained by [Atypical Consulting](https://www.atypical.consulting/). If you need help with this project, please contact us from this repository by opening an issue.

## Contact

You can contact us by opening an issue on this repository.

## Acknowledgements

* [All Contributors](../../contributors)
* [Atypical Consulting](https://www.atypical.consulting/)

## Contributors

[![Contributors](https://contrib.rocks/image?repo=Atypical-Consulting/BlazorMVU)](https://github.com/Atypical-Consulting/BlazorMVU/graphs/contributors)

---

Built with care by [Atypical Consulting](https://atypical.garry-ai.cloud) — opinionated, production-grade open source.
