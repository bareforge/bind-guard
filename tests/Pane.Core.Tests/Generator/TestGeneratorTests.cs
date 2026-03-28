using Pane.Generator;
using Pane.Tests.TestFixtures;

namespace Pane.Tests.Generator;

public class TestGeneratorTests
{
    [Fact]
    public void Generate_SimpleFixtures_ProducesTestFile()
    {
        var outputDir = Path.Combine(Path.GetTempPath(), "pane-gen-test-" + Guid.NewGuid().ToString("N")[..8]);
        try
        {
            var options = new Options
            {
                ProjectPath = "TestFixtures",
                OutputDirectory = outputDir,
                AssemblyPaths = new() { typeof(SimpleViewModel).Assembly.Location },
            };

            var generator = new TestGenerator();
            var result = generator.Generate(options);

            Assert.True(result.GeneratedFiles > 0);
            foreach (var path in result.GeneratedPaths)
            {
                var content = File.ReadAllText(path);
                Assert.Contains("PaneAssert.ForXaml", content);
                Assert.Contains("[Fact]", content);
            }
        }
        finally
        {
            if (Directory.Exists(outputDir))
                Directory.Delete(outputDir, true);
        }
    }
}
