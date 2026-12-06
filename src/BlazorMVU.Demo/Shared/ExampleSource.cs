using System.Collections.Concurrent;

namespace BlazorMVU.Demo.Shared;

/// <summary>Reads the example sources embedded in the assembly, so the page always shows the code that runs.</summary>
public static class ExampleSource
{
    private static readonly ConcurrentDictionary<string, string> Cache = new();

    public static string Read(string file) => Cache.GetOrAdd(file, static name =>
    {
        using var stream = typeof(ExampleSource).Assembly.GetManifestResourceStream(name);
        if (stream is null) return $"// {name} is not embedded";
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    });
}
