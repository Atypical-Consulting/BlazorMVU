# 🤝 Contributing to BlazorMVU

Thank you for considering a contribution to BlazorMVU!  
This guide will help you get from "I want to help" to "my PR is merged" as smoothly as possible.

---

## 📋 Table of Contents

- [Code of Conduct](#code-of-conduct)
- [Ways to Contribute](#ways-to-contribute)
- [Getting Started](#getting-started)
- [Development Workflow](#development-workflow)
- [Coding Standards](#coding-standards)
- [Testing](#testing)
- [Submitting a Pull Request](#submitting-a-pull-request)
- [Releasing](#releasing)
- [Issue Labels](#issue-labels)

---

## Code of Conduct

Be kind. Be constructive. We're all here to build something useful together.  
Discriminatory, harassing, or otherwise harmful behaviour will not be tolerated.

---

## Ways to Contribute

| Type | Description |
|---|---|
| 🐛 Bug report | Found something broken? Open an issue |
| 💡 Feature request | Have an idea? Open an issue with `[feature]` in the title |
| 📝 Documentation | Fix typos, improve examples, add guides |
| ✅ Tests | Improve coverage, add edge cases |
| 🔧 Code | Fix bugs, implement new features from the backlog |
| 🎨 Demo | Add a new MVU example to the demo app |

---

## Getting Started

### Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) (the version is pinned in `global.json`)
- Git

### Clone & Build

```bash
git clone https://github.com/Atypical-Consulting/BlazorMVU.git
cd BlazorMVU
dotnet build
```

The first build of the demo downloads the Tailwind CSS CLI (used by DaisyBlazor), so it needs network access.

### The build script

`build.cs` is the build CI runs, written with [Isotope](https://github.com/Atypical-Consulting/Isotope). Run it with no arguments to list its targets:

```bash
dotnet run build.cs                  # list the targets
dotnet run build.cs -- test          # restore, compile, test
dotnet run build.cs -- test pack     # what CI runs: also packs BlazorMVU and BlazorMVU.Templates into artifacts/
dotnet run build.cs -- publish-demo  # the AOT-compiled demo (needs: dotnet workload install wasm-tools)
```

### Run the Demo

```bash
dotnet run --project src/BlazorMVU.Demo
```

### Run the Tests

```bash
dotnet test
```

---

## Development Workflow

1. **Fork** the repository
2. **Create a branch** from `dev` (not `main`):
   ```bash
   git checkout dev
   git pull origin dev
   git checkout -b feat/my-feature
   ```
3. **Make your changes** (see coding standards below)
4. **Run the tests** to verify nothing is broken
5. **Commit** using [Conventional Commits](#conventional-commits)
6. **Push** to your fork and open a PR against `dev`

> ⚠️ PRs targeting `main` directly will be redirected to `dev`.

---

## Conventional Commits

We follow the [Conventional Commits](https://www.conventionalcommits.org/) specification.

```
feat: add Sub.Debounce subscription type
fix: resolve double-render on rapid dispatch
docs: improve MvuComponent XML summary
test: add bUnit test for Cmd.Batch ordering
chore: update .NET SDK to 11.0.101
```

This keeps the changelog clean and makes releases easier to generate.

---

## Coding Standards

- **Language version:** C# 15 (the .NET 11 default)
- **Warnings are errors** (`Directory.Build.props`), and package versions live in `Directory.Packages.props`
- **Nullable:** enabled — no `#nullable disable` without a good reason
- **Namespaces:** `BlazorMVU` (root) — match the folder structure
- **Records over classes** for Model state (immutability first)
- **No mutable state** in the `Update` function
- **XML doc comments** on all public API surface

### Style

We use the default .NET `EditorConfig` style. Run `dotnet format` before committing:

```bash
dotnet format
```

---

## Testing

Tests live in `src/BlazorMVU.Tests` and use:
- **xUnit v3** for unit tests
- **bUnit** for component tests
- **Shouldly** for readable assertions
- **FakeTimeProvider** for anything timed: register it as the `TimeProvider` and advance it, never `Task.Delay` in a test

### What to test

- **New feature?** Add at least one happy-path test and one edge-case test.
- **Bug fix?** Add a regression test that would have caught the bug.
- **New `Cmd` or `Sub` type?** Test that the side effect fires and returns the expected message.
- **New demo example?** Add it to `ExampleCatalog`; the catalog test renders every entry and checks its source ships.

---

## Submitting a Pull Request

### Checklist

- [ ] Branch is based on `dev`
- [ ] `dotnet build` passes with no warnings
- [ ] `dotnet test` passes (all tests green)
- [ ] `dotnet format --verify-no-changes` passes
- [ ] PR description explains *what* and *why* (not just *how*)
- [ ] New public APIs have XML doc comments

### PR Title Format

```
feat: add Cmd.Race for competing async commands
fix: correct Sub.Timer cancellation on dispose
docs: add time-travel debugging tutorial
```

### What Happens After You Submit

1. CI runs automatically (build + tests)
2. A maintainer reviews your PR (usually within a few days)
3. We may request changes — please don't take this personally, it's how we keep quality high
4. Once approved, we squash-merge into `dev`

---

## Releasing

Releases are cut by [release-please](https://github.com/googleapis/release-please) ([ADR 0003](docs/adr/0003-release-with-release-please.md)). On every push to `main`, the Release workflow keeps a release PR open that bumps the version from the Conventional Commits since the last release and updates `CHANGELOG.md`. The first release is `v2.0.0`. Merging that PR tags `vX.Y.Z`, and versions come from that tag ([MinVer](https://github.com/adamralph/minver)).

The same workflow run then tests and packs, and pushes `BlazorMVU` and `BlazorMVU.Templates` to NuGet.org with [Trusted Publishing](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing): no API key is stored, GitHub's OIDC token is exchanged for a short-lived one. It needs, once:

- a trusted publishing policy on nuget.org for `Atypical-Consulting/BlazorMVU` and the workflow file `release.yml`
- the `NUGET_USER` repository secret, set to the nuget.org profile name that owns the policy

Untagged builds get a `-preview` version.

---

## Issue Labels

| Label | Meaning |
|---|---|
| `good first issue` | Small, well-scoped — great for newcomers |
| `help wanted` | We want community input on this |
| `bug` | Something is broken |
| `enhancement` | New feature or improvement |
| `documentation` | Docs-only change |
| `question` | Needs clarification before work starts |

---

## Questions?

Open an issue or start a [Discussion](https://github.com/Atypical-Consulting/BlazorMVU/discussions).  
We're friendly, we promise. 🙂

---

_Maintained by [Atypical Consulting](https://atypical.garry-ai.cloud) — opinionated, production-grade open source._
