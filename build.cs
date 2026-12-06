// The build of this repository, run by CI and by hand: `dotnet run build.cs -- <targets>`.
// Run it without arguments to list the targets. Powered by Isotope (https://github.com/Atypical-Consulting/Isotope).
#:package Isotope.DotNet
using Isotope;

return await new RepoBuild(args).Run();

partial class RepoBuild(string[] args) : IsotopeBuild(args)
{
    string Configuration => Option("Release");   // --configuration

    [Target]
    Cmd Restore() => DotNet.Restore();

    [Target, After(nameof(Restore))]
    Cmd Compile() => DotNet.Build(configuration: Configuration, noRestore: true);

    [Target, After(nameof(Compile))]
    Cmd Test() => DotNet.Test(configuration: Configuration, noBuild: true,
        extra: ["--", "--coverage", "--coverage-output-format", "cobertura"]);

    // BlazorMVU and BlazorMVU.Templates, versioned from the latest vX.Y.Z tag (MinVer).
    [Target, After(nameof(Compile))]
    Cmd[] Pack() =>
    [
        DotNet.Pack("src/BlazorMVU.Core", Configuration, noBuild: true, output: "artifacts"),
        DotNet.Pack("src/BlazorMVU.Templates", Configuration, noBuild: true, output: "artifacts"),
    ];

    // The demo for GitHub Pages, AOT-compiled: needs `dotnet workload install wasm-tools`.
    [Target]
    Cmd PublishDemo() => DotNet.Publish("src/BlazorMVU.Demo", "Release", output: "public", extra: ["-p:GHPages=true"]);
}
