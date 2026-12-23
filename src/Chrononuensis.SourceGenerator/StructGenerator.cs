using System.Text;
using Chrononuensis.SourceGenerator.Definitions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using Scriban;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace Chrononuensis.SourceGenerator;

[Generator]
public class StructGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        //if (!Debugger.IsAttached)
        //    Debugger.Launch();

        var calendarPeriods = context.SyntaxProvider.ForAttributeWithMetadataName(
            "Chrononuensis.GenerateCalendarPeriodMethodsAttribute",
            static (_, _) => true,
            static (attributeContext, _) => attributeContext.TargetSymbol.Name);

        context.RegisterSourceOutput(calendarPeriods, static (ctx, name) =>
            ctx.AddSource($"{name}.Period.Methods.g.cs", SourceText.From(GeneratePeriodMethods(name), Encoding.UTF8)));

        var yamlFiles = context.AdditionalTextsProvider
            .Where(file => file.Path.EndsWith(".yml"))
            .Collect();

        context.RegisterSourceOutput(yamlFiles, (ctx, additionalTexts) =>
        {
            foreach (var textFile in additionalTexts)
            {
                if (textFile.Path.EndsWith("structs.yml", StringComparison.OrdinalIgnoreCase))
                {
                    var yamlContent = textFile.GetText(ctx.CancellationToken)?.ToString();
                    try
                    {
                        var structs = ParseYaml(yamlContent);

                        foreach (var structDefinition in structs)
                        {
                            try
                            {
                                var generatedCode = GenerateStruct(structDefinition);
                                ctx.AddSource($"{structDefinition.Name}.g.cs", SourceText.From(generatedCode, Encoding.UTF8));
                            }
                            catch (Exception ex)
                            {
                                ctx.ReportDiagnostic(Diagnostic.Create(new DiagnosticDescriptor(
                                    "CHRONO002",
                                    "Source Generator Error",
                                    $"Error generating {structDefinition.Name}.g.cs: {ex.Message}",
                                    "ChronoYamlGenerator",
                                    DiagnosticSeverity.Error,
                                    true), Location.None));
                            }

                            try
                            {
                                var generatedCode = GenerateExtension(structDefinition);
                                ctx.AddSource($"{structDefinition.Name}Extension.g.cs", SourceText.From(generatedCode, Encoding.UTF8));
                            }
                            catch (Exception ex)
                            {
                                ctx.ReportDiagnostic(Diagnostic.Create(new DiagnosticDescriptor(
                                    "CHRONO003",
                                    "Source Generator Error",
                                    $"Error generating {structDefinition.Name}Extension.g.cs: {ex.Message}",
                                    "ChronoYamlGenerator",
                                    DiagnosticSeverity.Error,
                                    true), Location.None));
                            }

                            try
                            {
                                if (structDefinition.Period is not null)
                                {
                                    var generatedCode = GeneratePeriod(structDefinition);
                                    ctx.AddSource($"{structDefinition.Name}.Period.g.cs", SourceText.From(generatedCode, Encoding.UTF8));
                                }
                            }
                            catch (Exception ex)
                            {
                                ctx.ReportDiagnostic(Diagnostic.Create(new DiagnosticDescriptor(
                                    "CHRONO005",
                                    "Source Generator Error",
                                    $"Error generating {structDefinition.Name}.Period.g.cs: {ex.Message}",
                                    "ChronoYamlGenerator",
                                    DiagnosticSeverity.Error,
                                    true), Location.None));
                            }

                            try
                            {
                                if (structDefinition.Period is not null)
                                {
                                    var generatedCode = GeneratePeriodMethods(structDefinition);
                                    ctx.AddSource($"{structDefinition.Name}.Period.Methods.g.cs", SourceText.From(generatedCode, Encoding.UTF8));
                                }
                            }
                            catch (Exception ex)
                            {
                                ctx.ReportDiagnostic(Diagnostic.Create(new DiagnosticDescriptor(
                                    "CHRONO006",
                                    "Source Generator Error",
                                    $"Error generating {structDefinition.Name}.Period.Methods.g.cs: {ex.Message}",
                                    "ChronoYamlGenerator",
                                    DiagnosticSeverity.Error,
                                    true), Location.None));
                            }

                            try
                            {
                                var generatedCode = GenerateParser(structDefinition);
                                ctx.AddSource($"{structDefinition.Name}Parser.g.cs", SourceText.From(generatedCode, Encoding.UTF8));
                            }
                            catch (Exception ex)
                            {
                                ctx.ReportDiagnostic(Diagnostic.Create(new DiagnosticDescriptor(
                                    "CHRONO004",
                                    "Source Generator Error",
                                    $"Error generating {structDefinition.Name}Parser.g.cs: {ex.Message}",
                                    "ChronoYamlGenerator",
                                    DiagnosticSeverity.Error,
                                    true), Location.None));
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        ctx.ReportDiagnostic(Diagnostic.Create(new DiagnosticDescriptor(
                            "CHRONO001",
                            "YAML Parsing Error",
                            "Error parsing YAML file '{0}': {1}",
                            "ChronoYamlGenerator",
                            DiagnosticSeverity.Error,
                            true), Location.None, textFile.Path, ex.Message));
                    }
                }
            }
        });
    }

    private static List<StructDefinition> ParseYaml(string? yamlContent)
    {
        var deserializer = new DeserializerBuilder().WithNamingConvention(CamelCaseNamingConvention.Instance).Build();
        if (string.IsNullOrWhiteSpace(yamlContent))
            throw new ArgumentException("Struct schema is empty.");
        var definitions = deserializer.Deserialize<List<StructDefinition>>(yamlContent!);
        if (definitions is null || definitions.Count == 0)
            throw new ArgumentException("Struct schema must contain at least one definition.");
        var names = new HashSet<string>();
        foreach (var definition in definitions)
        {
            if (definition is null || !SyntaxFacts.IsValidIdentifier(definition.Name) || !names.Add(definition.Name))
                throw new ArgumentException("Each struct must have a unique, valid name.");
            ValidateParts(definition);
            ValidatePeriod(definition);
        }
        return definitions;
    }

    private static void ValidateParts(StructDefinition definition)
    {
        if (definition.Parts is null || definition.Parts.Count is < 1 or > 2)
            throw new ArgumentException($"Struct '{definition.Name}' requires one or two parts.");
        if (string.IsNullOrWhiteSpace(definition.Default))
            throw new ArgumentException($"Struct '{definition.Name}' requires a default format.");

        var partNames = new HashSet<string>();
        foreach (var part in definition.Parts)
        {
            if (part is null || !SyntaxFacts.IsValidIdentifier(part.Name) || !partNames.Add(part.Name))
                throw new ArgumentException($"Struct '{definition.Name}' requires unique, valid part names.");
            if (part.Type != "int")
                throw new ArgumentException($"Struct '{definition.Name}' requires int part types.");
            ValidatePartBounds(definition.Name, part);
        }
    }

    private static void ValidatePartBounds(string structName, StructPart part)
    {
        var hasMaximum = part.Max.HasValue || !string.IsNullOrWhiteSpace(part.MaxF);
        if (part.Min.HasValue != hasMaximum || part.Min > part.Max || part.Modulo <= 0)
            throw new ArgumentException($"Struct '{structName}' has invalid bounds or modulo for '{part.Name}'.");
    }

    private static void ValidatePeriod(StructDefinition definition)
    {
        if (definition.Period is not { } period)
            return;
        if (period.ByYear is { } count)
        {
            if (count <= 0 || 12 % count != 0 || definition.Parts.Count != 2)
                throw new ArgumentException($"Struct '{definition.Name}' requires valid periods per year.");
            return;
        }
        ValidateDateBounds(definition.Name, period);
    }

    private static void ValidateDateBounds(string structName, StructPeriod period)
    {
        var hasYear = !string.IsNullOrWhiteSpace(period.Year);
        var hasStart = !string.IsNullOrWhiteSpace(period.First) || hasYear;
        var hasEnd = !string.IsNullOrWhiteSpace(period.EndExclusive) || hasYear;
        if (!hasStart || !hasEnd || period.YearDuration <= 0)
            throw new ArgumentException($"Struct '{structName}' requires valid period bounds.");
    }

    internal static string GenerateStruct(StructDefinition structDefinition)
    {
        string templateContent;
        var assembly = typeof(StructGenerator).Assembly;
        var ns = typeof(StructGenerator).Namespace;
        using (var stream = assembly.GetManifestResourceStream($"{ns}.Templates.Struct.scriban-cs"))
        using (var reader = new StreamReader(stream))
            templateContent = reader.ReadToEnd();

        var scribanTemplate = Template.Parse(templateContent);
        var output = scribanTemplate.Render(new
        {
            struct_name = structDefinition.Name,
            is_period = structDefinition.Period is not null,
            parts = structDefinition.Parts.Select(p => new
            {
                name = p.Name,
                type = p.Type,
                min = p.Min,
                max = p.Max,
                max_f = p.MaxF,
                modulo = p.Modulo
            }).ToList()
        });

        return output;
    }

    internal static string GenerateParser(StructDefinition structDefinition)
    {
        string templateContent;
        var assembly = typeof(StructGenerator).Assembly;
        var ns = typeof(StructGenerator).Namespace;
        using (var stream = assembly.GetManifestResourceStream($"{ns}.Templates.Parser.scriban-cs"))
        using (var reader = new StreamReader(stream))
            templateContent = reader.ReadToEnd();

        var scribanTemplate = Template.Parse(templateContent);
        var output = scribanTemplate.Render(new
        {
            struct_name = structDefinition.Name,
            @default = structDefinition.Default,
            parts = structDefinition.Parts.Select(p => new
            {
                name = p.Name,
                type = p.Type,
                min = p.Min,
                max = p.Max,
                max_f = p.MaxF,
                modulo = p.Modulo
            }).ToList()
        });

        return output;
    }

    internal static string GenerateExtension(StructDefinition structDefinition)
    {
        string templateContent;
        var assembly = typeof(StructGenerator).Assembly;
        var ns = typeof(StructGenerator).Namespace;
        using (var stream = assembly.GetManifestResourceStream($"{ns}.Templates.Extension.scriban-cs"))
        using (var reader = new StreamReader(stream))
            templateContent = reader.ReadToEnd();

        var scribanTemplate = Template.Parse(templateContent);
        var output = scribanTemplate.Render(new
        {
            struct_name = structDefinition.Name,
            @default = structDefinition.Default,
            parts = structDefinition.Parts.Select(p => new
            {
                name = p.Name,
                type = p.Type,
                min = p.Min,
                max = p.Max,
                max_f = p.MaxF,
                modulo = p.Modulo
            }).ToList()
        });

        return output;
    }

    internal static string GeneratePeriod(StructDefinition structDefinition)
    {
        if (structDefinition.Period == null)
            throw new ArgumentException("Period is required", nameof(structDefinition));

        string templateContent;
        var assembly = typeof(StructGenerator).Assembly;
        var ns = typeof(StructGenerator).Namespace;
        using (var stream = assembly.GetManifestResourceStream($"{ns}.Templates.Period.scriban-cs"))
        using (var reader = new StreamReader(stream))
            templateContent = reader.ReadToEnd();

        var scribanTemplate = Template.Parse(templateContent);
        var part = structDefinition.Parts?.ElementAtOrDefault(1);
        var output = scribanTemplate.Render(new
        {
            struct_name = structDefinition.Name,
            part = part?.Name,
            by_year = structDefinition.Period.ByYear,
            first = structDefinition.Period.First,
            end_exclusive = structDefinition.Period.EndExclusive,
            year = new
            {
                value = structDefinition.Period.Year,
                duration = structDefinition.Period.YearDuration
            }
        });

        return output;
    }

    internal static string GeneratePeriodMethods(StructDefinition structDefinition)
    {
        if (structDefinition.Period == null)
            throw new ArgumentException("Period is required", nameof(structDefinition));

        return GeneratePeriodMethods(structDefinition.Name);
    }

    private static string GeneratePeriodMethods(string name)
    {
        string templateContent;
        var assembly = typeof(StructGenerator).Assembly;
        var ns = typeof(StructGenerator).Namespace;
        using (var stream = assembly.GetManifestResourceStream($"{ns}.Templates.Period.Methods.scriban-cs"))
        using (var reader = new StreamReader(stream))
            templateContent = reader.ReadToEnd();

        var scribanTemplate = Template.Parse(templateContent);
        var output = scribanTemplate.Render(new
        {
            struct_name = name,
        });

        return output;
    }
}
