using System.Reflection;
using Pane.Generator.Templates;
using Pane.Parsing;
using Pane.Resolution;

namespace Pane.Generator;

public class TestGenerator
{
    /// <summary>プロジェクト内の全XAMLからテストファイルを生成</summary>
    public GenerationResult Generate(Options options)
    {
        var projectDir = GetProjectDirectory(options.ProjectPath);
        var assemblies = LoadAssemblies(options.AssemblyPaths);
        var resolver = new DataContextResolver(assemblies);
        var extractor = new XamlBindingExtractor();

        var xamlFiles = Directory.GetFiles(projectDir, "*.xaml", SearchOption.AllDirectories);
        var generatedPaths = new List<string>();
        var warnings = new List<string>();
        var skipped = 0;

        var projectName = File.Exists(options.ProjectPath)
            ? Path.GetFileNameWithoutExtension(options.ProjectPath)
            : Path.GetFileName(projectDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        var testNamespace = options.TestNamespace
            ?? projectName + ".Tests.Generated";

        Directory.CreateDirectory(options.OutputDirectory);

        foreach (var xamlFile in xamlFiles)
        {
            var xamlInfo = XamlFileInfo.FromFile(xamlFile);
            var vmType = resolver.Resolve(xamlInfo);

            if (vmType is null)
            {
                warnings.Add($"Could not resolve ViewModel for: {xamlFile}");
                skipped++;
                continue;
            }

            var bindings = extractor.Extract(xamlFile);
            var relativePath = Path.GetRelativePath(projectDir, xamlFile);
            var relativeDir = Path.GetDirectoryName(relativePath) ?? "";
            var prefix = relativeDir.Length > 0
                ? relativeDir.Replace(Path.DirectorySeparatorChar, '_').Replace(Path.AltDirectorySeparatorChar, '_') + "_"
                : "";
            var className = prefix + Path.GetFileNameWithoutExtension(xamlFile) + "BindingTests";
            var outputPath = Path.Combine(options.OutputDirectory, className + ".cs");

            if (File.Exists(outputPath) && !options.Overwrite)
            {
                warnings.Add($"Skipping existing file (use --overwrite): {outputPath}");
                skipped++;
                continue;
            }

            var model = new LiteTestModel
            {
                XamlRelativePath = relativePath,
                XamlAbsolutePath = relativePath,
                ViewModelFullName = vmType.FullName!.Replace('+', '.'),
                TestNamespace = testNamespace,
                TestClassName = className,
                Version = "0.0.4",
                PropertyBindings = bindings
                    .Where(b => b.IsRootVmValidationTarget && b.TargetProperty != "Command")
                    .Select(b => b.Path)
                    .Distinct()
                    .ToList(),
                CommandBindings = bindings
                    .Where(b => b.IsRootVmValidationTarget && b.TargetProperty == "Command")
                    .Select(b => b.Path)
                    .Distinct()
                    .ToList(),
                ConverterKeys = bindings
                    .Where(b => b.ConverterKey is not null)
                    .Select(b => b.ConverterKey!)
                    .Distinct()
                    .ToList(),
            };

            var code = LiteTestTemplate.Generate(model);
            File.WriteAllText(outputPath, code);
            generatedPaths.Add(outputPath);
        }

        return new GenerationResult
        {
            GeneratedFiles = generatedPaths.Count,
            SkippedFiles = skipped,
            GeneratedPaths = generatedPaths,
            Warnings = warnings,
        };
    }

    private static string GetProjectDirectory(string projectPath)
    {
        if (Directory.Exists(projectPath))
            return projectPath;
        if (File.Exists(projectPath))
            return Path.GetDirectoryName(projectPath)!;
        throw new DirectoryNotFoundException($"Project path not found: {projectPath}");
    }

    private static List<Assembly> LoadAssemblies(List<string> paths)
    {
        var assemblies = new List<Assembly>();
        foreach (var path in paths)
        {
            assemblies.Add(Assembly.LoadFrom(path));
        }
        return assemblies;
    }
}

public class GenerationResult
{
    public int GeneratedFiles { get; init; }
    public int SkippedFiles { get; init; }
    public List<string> GeneratedPaths { get; init; } = new();
    public List<string> Warnings { get; init; } = new();
}
