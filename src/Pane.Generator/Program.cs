using Pane.Generator;

if (args.Length == 0 || args.Contains("--help"))
{
    Console.WriteLine("pane-gen — Pane XAML binding test generator");
    Console.WriteLine();
    Console.WriteLine("Usage:");
    Console.WriteLine("  pane-gen --project <path> --output <dir> [--assembly <dll>]... [--namespace <ns>] [--overwrite]");
    Console.WriteLine();
    Console.WriteLine("Options:");
    Console.WriteLine("  --project     Project directory or .csproj path");
    Console.WriteLine("  --output      Output directory for generated test files");
    Console.WriteLine("  --assembly    Assembly path containing ViewModel types (can specify multiple)");
    Console.WriteLine("  --namespace   Test namespace (default: <project>.Tests.Generated)");
    Console.WriteLine("  --overwrite   Overwrite existing files");
    return 0;
}

var projectPath = GetArg(args, "--project");
var outputDir = GetArg(args, "--output");
var assemblyPaths = GetArgs(args, "--assembly");
var testNamespace = GetArgOrNull(args, "--namespace");
var overwrite = args.Contains("--overwrite");

if (projectPath is null || outputDir is null)
{
    Console.Error.WriteLine("Error: --project and --output are required.");
    return 1;
}

var options = new Options
{
    ProjectPath = projectPath,
    OutputDirectory = outputDir,
    AssemblyPaths = assemblyPaths,
    TestNamespace = testNamespace,
    Overwrite = overwrite,
};

var generator = new TestGenerator();
var result = generator.Generate(options);

foreach (var warning in result.Warnings)
    Console.WriteLine($"WARN: {warning}");

Console.WriteLine($"Generated {result.GeneratedFiles} test file(s), skipped {result.SkippedFiles}.");

foreach (var path in result.GeneratedPaths)
    Console.WriteLine($"  → {path}");

return 0;

static string? GetArg(string[] args, string key)
{
    var idx = Array.IndexOf(args, key);
    if (idx < 0 || idx + 1 >= args.Length)
        return null;
    var value = args[idx + 1];
    if (value.StartsWith("--"))
    {
        Console.Error.WriteLine($"Error: option '{key}' requires a value.");
        Environment.Exit(1);
    }
    return value;
}

static string? GetArgOrNull(string[] args, string key) => GetArg(args, key);

static List<string> GetArgs(string[] args, string key)
{
    var values = new List<string>();
    for (var i = 0; i < args.Length - 1; i++)
    {
        if (args[i] == key)
        {
            var value = args[i + 1];
            if (value.StartsWith("--"))
            {
                Console.Error.WriteLine($"Error: option '{key}' requires a value.");
                Environment.Exit(1);
            }
            values.Add(value);
        }
    }
    return values;
}
