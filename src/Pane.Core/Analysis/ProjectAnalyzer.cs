using System.Reflection;
using Pane.Parsing;
using Pane.Resolution;
using Pane.Verification;

namespace Pane.Analysis;

public static class ProjectAnalyzer
{
    public static ProjectAnalyzerBuilder ForProject(string projectDirectory)
        => new(projectDirectory);
}

public class ProjectAnalyzerBuilder
{
    private readonly string _projectDir;
    private readonly List<Assembly> _assemblies = new();
    private Dictionary<string, Type>? _explicitMappings;

    public ProjectAnalyzerBuilder(string projectDir) => _projectDir = projectDir;

    public ProjectAnalyzerBuilder WithAssemblies(params Assembly[] assemblies)
    {
        _assemblies.AddRange(assemblies);
        return this;
    }

    public ProjectAnalyzerBuilder WithExplicitMappings(Dictionary<string, Type> mappings)
    {
        _explicitMappings = mappings;
        return this;
    }

    public ProjectAnalysisReport AnalyzeAll()
    {
        var xamlFiles = Directory.GetFiles(_projectDir, "*.xaml", SearchOption.AllDirectories);
        var resolver = new DataContextResolver(_assemblies);
        if (_explicitMappings is not null)
            resolver.WithExplicitMappings(_explicitMappings);

        var reports = new List<AnalysisReport>();
        var unresolved = new List<string>();

        foreach (var xamlFile in xamlFiles)
        {
            var xamlInfo = XamlFileInfo.FromFile(xamlFile);
            var vmType = resolver.Resolve(xamlInfo);

            if (vmType is null)
            {
                unresolved.Add(xamlFile);
                continue;
            }

            var xamlContent = File.ReadAllText(xamlFile);
            var extractor = new XamlBindingExtractor();
            var bindings = extractor.ExtractFromString(xamlContent);
            var verifier = new PropertyPathVerifier();
            var results = verifier.VerifyAll(vmType, bindings);
            reports.Add(new AnalysisReport(xamlFile, vmType, bindings, results));
        }

        return new ProjectAnalysisReport(reports, unresolved);
    }
}
