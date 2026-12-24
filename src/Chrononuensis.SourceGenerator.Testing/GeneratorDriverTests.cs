using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using NUnit.Framework;

namespace Chrononuensis.SourceGenerator.Testing;

public class GeneratorDriverTests
{
    private static readonly string SourceDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "FullPackageSources");
    private static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.CSharp12);

    [Test]
    public void ProductionSchemas_GenerateAndCompileAllSources()
    {
        var trees = Directory.GetFiles(SourceDirectory, "*.cs", SearchOption.AllDirectories)
            .Select(path => CSharpSyntaxTree.ParseText(File.ReadAllText(path), ParseOptions, path))
            .Append(CSharpSyntaxTree.ParseText("""
                global using System;
                global using System.Collections.Generic;
                global using System.IO;
                global using System.Linq;
                global using System.Net.Http;
                global using System.Threading;
                global using System.Threading.Tasks;
                """, ParseOptions));
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Append(typeof(global::Chrononuensis.ICalendarPeriod).Assembly.Location)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(path => MetadataReference.CreateFromFile(path));
        // Compile against the real domain assembly, under the same friend
        // assembly identity as the production convenience package.
        var compilation = CSharpCompilation.Create("Chrononuensis", trees, references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        var files = Directory.GetFiles(SourceDirectory, "*.yml")
            .Select(path => new SchemaFile(path, File.ReadAllText(path))).ToArray();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            [new StructGenerator().AsSourceGenerator(), new TokenGenerator().AsSourceGenerator(), new SymbolCharsGenerator().AsSourceGenerator()],
            files, ParseOptions);

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics);
        Assert.That(diagnostics, Is.Empty);
        var results = driver.GetRunResult().Results;
        Assert.That(results, Has.Length.EqualTo(3));
        Assert.That(results.All(result => result.Exception is null && result.GeneratedSources.Length > 0), Is.True);
        Assert.That(results.SelectMany(result => result.GeneratedSources).Select(source => source.HintName),
            Does.Contain("YearMonth.g.cs").And.Contain("ParserFactory.g.cs").And.Contain("Lexer.g.cs")
                .And.Contain("FiscalPeriod.Period.Methods.g.cs").And.Contain("RetailPeriod.Period.Methods.g.cs"));
        using var assembly = new MemoryStream();
        var emitted = output.Emit(assembly);
        Assert.That(emitted.Success, Is.True, string.Join(Environment.NewLine, emitted.Diagnostics));
    }

    [TestCase("Structs.yml", "[", "Error parsing YAML file")]
    [TestCase("Structs.yml", "- name: Example", "parts")]
    [TestCase("Structs.yml", "- name: Example\n  parts: [{ name: Value, type: int }]", "default")]
    [TestCase("Structs.yml", "", "schema")]
    [TestCase("Structs.yml", "[]", "definition")]
    [TestCase("Structs.yml", "- name: Example\n  default: x\n  parts: [{ name: Value }]", "types")]
    [TestCase("Structs.yml", "- name: Example\n  default: x\n  parts: [{ name: Value, type: int }]\n  period: {}", "period bounds")]
    [TestCase("Structs.yml", "- name: null", "name")]
    [TestCase("Structs.yml", "- name: bad-name", "name")]
    [TestCase("Structs.yml", "- name: Example\n  default: x\n  parts: [{ name: Value, type: int, min: 1 }]", "bounds")]
    [TestCase("Structs.yml", "- name: Example\n  default: x\n  parts: [{ name: Value, type: int, min: 5, max: 1 }]", "bounds")]
    [TestCase("Tokens.yml", "[", "Error parsing YAML file")]
    [TestCase("Tokens.yml", "- group: null", "name")]
    [TestCase("Tokens.yml", "- group: bad-name", "name")]
    [TestCase("Tokens.yml", "- group: Example\n  members: [{ name: null, pattern: x }]", "names")]
    [TestCase("Tokens.yml", "- group: Example", "members")]
    [TestCase("Tokens.yml", "- group: Example\n  members: [{ name: Digit }]", "pattern")]
    [TestCase("Tokens.yml", "- group: Example\n  members: [{ name: Digit, pattern: x }, { name: Extra, pattern: x }]", "Duplicate token pattern")]
    [TestCase("Tokens.yml", "- group: First\n  members: [{ name: Digit, pattern: x }]\n- group: Second\n  members: [{ name: Digit, pattern: x }]", "Duplicate token pattern")]
    [TestCase("Tokens.yml", "", "schema")]
    [TestCase("Tokens.yml", "[]", "group")]
    public void InvalidSchema_ReportsActionableDiagnostic(string name, string yaml, string expectedMessage)
    {
        var generator = name == "Structs.yml"
            ? new StructGenerator().AsSourceGenerator()
            : new TokenGenerator().AsSourceGenerator();
        var driver = CSharpGeneratorDriver.Create([generator], [new SchemaFile(name, yaml)])
            .RunGenerators(CSharpCompilation.Create("InvalidSchema"));
        var result = driver.GetRunResult().Results.Single();
        Assert.That(result.Exception, Is.Null);
        Assert.That(result.GeneratedSources, Is.Empty);
        Assert.That(result.Diagnostics, Has.Length.EqualTo(1));
        Assert.That(result.Diagnostics.Single().Id, Is.EqualTo("CHRONO001"));
        Assert.That(result.Diagnostics.Single().Severity, Is.EqualTo(DiagnosticSeverity.Error));
        Assert.That(result.Diagnostics.Single().GetMessage(), Does.Contain(name).And.Contain(expectedMessage).IgnoreCase);
    }

    private sealed class SchemaFile(string path, string content) : AdditionalText
    {
        public override string Path => path;
        public override SourceText GetText(CancellationToken cancellationToken = default) => SourceText.From(content);
    }
}
