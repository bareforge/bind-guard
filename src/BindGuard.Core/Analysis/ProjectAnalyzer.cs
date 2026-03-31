using System.Reflection;
using System.Xml.Linq;
using BindGuard.Parsing;
using BindGuard.Resolution;
using BindGuard.Verification;

namespace BindGuard.Analysis;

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
    private bool _verifyConverters;
    private readonly List<string> _additionalResourcePaths = new();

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

    /// <summary>コンバーター検証を有効にする</summary>
    public ProjectAnalyzerBuilder WithConverterVerification()
    {
        _verifyConverters = true;
        return this;
    }

    /// <summary>追加のリソースファイルパス（App.xaml等）を指定</summary>
    public ProjectAnalyzerBuilder WithResourceFile(string xamlFilePath)
    {
        _additionalResourcePaths.Add(xamlFilePath);
        return this;
    }

    public ProjectAnalysisReport AnalyzeAll()
    {
        var projectDir = Path.GetFullPath(_projectDir);
        var xamlFiles = Directory.GetFiles(projectDir, "*.xaml", SearchOption.AllDirectories);
        var resolver = new DataContextResolver(_assemblies);
        if (_explicitMappings is not null)
            resolver.WithExplicitMappings(_explicitMappings);

        var warnings = new List<string>();

        // コンバーター検証用: プロジェクト全体のリソースマップを構築
        ConverterVerifier? converterVerifier = null;
        XamlResourceMap? projectResourceMap = null;
        if (_verifyConverters)
        {
            converterVerifier = new ConverterVerifier(_assemblies);
            // プロジェクトディレクトリからApp.xaml等を自動取得
            projectResourceMap = XamlResourceMap.FromProject(projectDir);
            // 追加リソースファイルをマージ
            foreach (var resPath in _additionalResourcePaths)
            {
                // 相対パスはプロジェクトディレクトリから解決
                var resolvedPath = Path.IsPathRooted(resPath)
                    ? resPath
                    : Path.Combine(projectDir, resPath);
                try
                {
                    var additional = XamlResourceMap.FromXamlWithMergedDictionaries(resolvedPath);
                    projectResourceMap = projectResourceMap.Merge(additional);
                }
                catch (Exception ex)
                {
                    warnings.Add($"Failed to parse resource file '{resolvedPath}': {ex.Message}");
                }
            }
        }

        var reports = new List<AnalysisReport>();
        var unresolved = new List<string>();

        foreach (var xamlFile in xamlFiles)
        {
            try
            {
                // Skip non-View XAML files (ResourceDictionary, files without x:Class)
                if (IsNonViewXaml(xamlFile))
                    continue;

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

                // コンバーター検証時はXAMLローカルリソースもマージ（MergedDictionariesも解決）
                XamlResourceMap? combinedResourceMap = null;
                if (_verifyConverters && converterVerifier is not null && projectResourceMap is not null)
                {
                    var localMap = XamlResourceMap.FromXamlWithMergedDictionaries(xamlFile);
                    combinedResourceMap = projectResourceMap.Merge(localMap);
                }

                var verifier = new PropertyPathVerifier();
                var results = verifier.VerifyAll(vmType, bindings, converterVerifier, combinedResourceMap);
                reports.Add(new AnalysisReport(xamlFile, vmType, bindings, results));
            }
            catch (Exception)
            {
                // File failed to parse or analyze; treat as unresolved rather than crashing
                unresolved.Add(xamlFile);
            }
        }

        return new ProjectAnalysisReport(reports, unresolved, warnings);
    }

    private static bool IsNonViewXaml(string xamlFilePath)
    {
        try
        {
            var doc = XDocument.Load(xamlFilePath);
            var root = doc.Root;
            if (root is null) return true;

            // Skip ResourceDictionary files
            if (root.Name.LocalName == "ResourceDictionary")
                return true;

            // Skip files without x:Class (they can't have a ViewModel)
            var xNs = (XNamespace)"http://schemas.microsoft.com/winfx/2006/xaml";
            if (root.Attribute(xNs + "Class") is null)
                return true;

            return false;
        }
        catch
        {
            // If we can't parse, let the main loop handle it
            return false;
        }
    }
}
