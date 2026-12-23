using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;

namespace Chrononuensis.Generators.Testing;

public class PeriodGeneratorTests
{
    private static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.CSharp12);
    private static readonly MetadataReference[] References = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
        .Split(Path.PathSeparator)
        .Append(typeof(PeriodDefinition<>).Assembly.Location)
        .Append(typeof(ICalendarPeriod).Assembly.Location)
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .Select(path => MetadataReference.CreateFromFile(path))
        .ToArray();

    [Test]
    public void AcademicTermSample_GeneratesCompilesAndExecutes()
    {
        var sample = File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "Sample", "Program.cs"));
        var result = Generate(sample, OutputKind.ConsoleApplication);
        Assert.That(result.Diagnostics, Is.Empty);
        Assert.That(result.GeneratedSources, Has.Length.EqualTo(1));
        Assert.That(result.GeneratedSources[0].HintName, Is.EqualTo("AcademicPeriods.AcademicTerm.Period.g.cs"));
        Assert.That(result.GeneratedSources[0].SourceText.ToString(), Does.Contain("#nullable enable"));
        using var stream = new MemoryStream();
        var compilation = result.Output.Emit(stream);
        Assert.That(compilation.Success, Is.True, string.Join(Environment.NewLine, compilation.Diagnostics));
        Assert.That(compilation.Diagnostics.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Warning), Is.Empty);

        var consumer = Assembly.Load(stream.ToArray());
        Assert.That(() => consumer.EntryPoint!.Invoke(null, null), Throws.Nothing);
    }

    [TestCase("bad-name")]
    [TestCase("class")]
    [TestCase("Value")]
    [TestCase("@Escaped")]
    [TestCase("")]
    public void InvalidName_ReportsDiagnosticWithSourceLocation(string name)
    {
        var result = Generate($$"""
            using Chrononuensis;
            public readonly record struct Components(int Year, int Term);
            public static class Schema
            {
                [GeneratePeriod("{{name}}")]
                public static PeriodDefinition<Components> Definition { get; } = null!;
            }
            """);
        AssertDiagnostic(result, "CHRONO100", "name");
    }

    [Test]
    public void NullPeriodName_ReportsInvalidName()
    {
        var result = Generate("""
            using Chrononuensis;
            public readonly record struct Components(int Year, int Term);
            public static class Schema
            {
                [GeneratePeriod(null!)]
                public static PeriodDefinition<Components> Definition { get; } = null!;
            }
            """);
        AssertDiagnostic(result, "CHRONO100", "name");
    }

    [TestCase("[GeneratePeriod(\"Invalid\")] public PeriodDefinition<Components> Definition { get; } = null!;")]
    [TestCase("[GeneratePeriod(\"Invalid\")] public static int Definition => 1;")]
    [TestCase("[GeneratePeriod(\"Invalid\")] public static PeriodDefinition<Components> Definition { get; set; } = null!;")]
    [TestCase("[GeneratePeriod(\"Invalid\")] private static PeriodDefinition<Components> Definition { get; } = null!;")]
    [TestCase("[GeneratePeriod(\"Invalid\")] public static PeriodDefinition<Components>? Definition { get; } = null;")]
    public void InvalidDefinitionProperty_ReportsDiagnostic(string member)
    {
        var result = Generate($$"""
            #nullable enable
            using Chrononuensis;
            public readonly record struct Components(int Year, int Term);
            public class Schema
            {
                {{member}}
            }
            """);
        AssertDiagnostic(result, "CHRONO101", "get-only property");
    }

    [TestCase("public class Schema<T>")]
    [TestCase("file class Schema")]
    public void UnsupportedContainingType_ReportsDiagnostic(string declaration)
    {
        var result = Generate($$"""
            using Chrononuensis;
            public readonly record struct Components(int Year, int Term);
            {{declaration}}
            {
                [GeneratePeriod("Invalid")]
                public static PeriodDefinition<Components> Definition { get; } = null!;
            }
            """);
        AssertDiagnostic(result, "CHRONO102", "top-level type");
    }

    [Test]
    public void DuplicatePeriodNames_ReportsEachLocationWithoutGeneratingDuplicateTypes()
    {
        var result = Generate("""
            using Chrononuensis;
            public readonly record struct Components(int Year, int Term);
            public static class Schema
            {
                [GeneratePeriod("Term")]
                public static PeriodDefinition<Components> First { get; } = null!;
                [GeneratePeriod("Term")]
                public static PeriodDefinition<Components> Second { get; } = null!;
            }
            """);
        Assert.That(result.Diagnostics.Select(diagnostic => diagnostic.Id), Is.EqualTo(new[] { "CHRONO103", "CHRONO103" }));
        Assert.That(result.Diagnostics.Select(diagnostic => diagnostic.Location.SourceSpan.Start).Distinct().Count(), Is.EqualTo(2));
        Assert.That(result.GeneratedSources, Is.Empty);
    }

    [Test]
    public void ExistingTypeName_ReportsCollision()
    {
        var result = Generate("""
            using Chrononuensis;
            namespace Existing;
            public readonly record struct Components(int Year, int Term);
            public readonly struct Term { }
            public static class Schema
            {
                [GeneratePeriod("Term")]
                public static PeriodDefinition<Components> Definition { get; } = null!;
            }
            """);
        AssertDiagnostic(result, "CHRONO103", "Existing.Term");
    }

    [Test]
    public void IndependentNamespacesAndInternalComponentTypes_GenerateWithoutCollisions()
    {
        var result = Generate("""
            #nullable enable
            using Chrononuensis;
            namespace First
            {
                internal readonly record struct Components(int Year, string? Season);
                internal static class Schema
                {
                    [GeneratePeriod("Term")]
                    internal static PeriodDefinition<Components> Definition { get; } = null!;
                }
            }
            namespace Second
            {
                public readonly record struct Components(int Year, DayOfWeek Day);
                public static class Schema
                {
                    [GeneratePeriod("Term")]
                    public static PeriodDefinition<Components> Definition { get; } = null!;
                }
            }
            """);
        Assert.That(result.Diagnostics, Is.Empty);
        Assert.That(result.GeneratedSources.Select(source => source.HintName), Is.EquivalentTo(new[] { "First.Term.Period.g.cs", "Second.Term.Period.g.cs" }));
        Assert.That(result.GeneratedSources.Single(source => source.HintName.StartsWith("First", StringComparison.Ordinal)).SourceText.ToString(), Does.Contain("internal readonly struct"));
        Assert.That(result.GeneratedSources.Single(source => source.HintName.StartsWith("Second", StringComparison.Ordinal)).SourceText.ToString(), Does.Contain("public readonly struct"));
        Assert.That(result.Output.GetDiagnostics().Where(diagnostic => diagnostic.Severity is DiagnosticSeverity.Error or DiagnosticSeverity.Warning), Is.Empty);
    }

    [Test]
    public void GlobalNamespaceAndKeywordEscapedNamespace_GenerateCorrectly()
    {
        var result = Generate("""
            using Chrononuensis;
            public readonly record struct Components(int Year, int Term);
            public static class GlobalSchema
            {
                [GeneratePeriod("GlobalTerm")]
                public static PeriodDefinition<Components> Definition { get; } = null!;
            }
            namespace @event
            {
                public static class Schema
                {
                    [GeneratePeriod("NamedTerm")]
                    public static PeriodDefinition<Components> @class { get; } = null!;
                    [GeneratePeriod("École")]
                    public static PeriodDefinition<Components> International { get; } = null!;
                }
            }
            """);
        Assert.That(result.Diagnostics, Is.Empty);
        Assert.That(result.GeneratedSources, Has.Length.EqualTo(3));
        Assert.That(result.Output.GetDiagnostics().Where(diagnostic => diagnostic.Severity is DiagnosticSeverity.Error or DiagnosticSeverity.Warning), Is.Empty);
    }

    [Test]
    public void UnannotatedDefinitions_DoNotGenerateTypes()
    {
        var result = Generate("""
            using Chrononuensis;
            public readonly record struct Components(int Year, int Term);
            public static class Schema
            {
                public static PeriodDefinition<Components> Definition { get; } = null!;
            }
            """);
        Assert.That(result.Diagnostics, Is.Empty);
        Assert.That(result.GeneratedSources, Is.Empty);
    }

    private static void AssertDiagnostic(Generation result, string id, string message)
    {
        Assert.That(result.GeneratedSources, Is.Empty);
        Assert.That(result.Diagnostics, Has.Length.EqualTo(1));
        var diagnostic = result.Diagnostics[0];
        Assert.That(diagnostic.Id, Is.EqualTo(id));
        Assert.That(diagnostic.Severity, Is.EqualTo(DiagnosticSeverity.Error));
        Assert.That(diagnostic.GetMessage(), Does.Contain(message).IgnoreCase);
        Assert.That(diagnostic.Location.IsInSource, Is.True);
    }

    private static Generation Generate(string source, OutputKind outputKind = OutputKind.DynamicallyLinkedLibrary)
    {
        var compilation = CSharpCompilation.Create("Consumer_" + Guid.NewGuid().ToString("N"),
            [CSharpSyntaxTree.ParseText(source, ParseOptions), CSharpSyntaxTree.ParseText("global using System;", ParseOptions)], References,
            new CSharpCompilationOptions(outputKind, nullableContextOptions: NullableContextOptions.Enable));
        GeneratorDriver driver = CSharpGeneratorDriver.Create([new PeriodGenerator().AsSourceGenerator()], parseOptions: ParseOptions);
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics);
        var result = driver.GetRunResult().Results.Single();
        Assert.That(result.Exception, Is.Null);
        return new(output, diagnostics.ToArray(), result.GeneratedSources.ToArray());
    }

    private sealed record Generation(Compilation Output, Diagnostic[] Diagnostics, GeneratedSourceResult[] GeneratedSources);
}
