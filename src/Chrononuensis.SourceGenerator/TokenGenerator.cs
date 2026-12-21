using System;
using System.Linq;
using System.Text;
using Chrononuensis.SourceGenerator.Definitions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using Scriban;
using YamlDotNet.Serialization.NamingConventions;
using YamlDotNet.Serialization;
using System.Diagnostics;

namespace Chrononuensis.SourceGenerator;

[Generator]
public class TokenGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        //if (!Debugger.IsAttached)
        //    Debugger.Launch();

        var yamlFiles = context.AdditionalTextsProvider
            .Where(file => file.Path.EndsWith(".yml"))
            .Collect();

        context.RegisterSourceOutput(yamlFiles, (ctx, additionalTexts) =>
        {
            foreach (var textFile in additionalTexts)
            {
                if (textFile.Path.EndsWith("tokens.yml", StringComparison.OrdinalIgnoreCase))
                {
                    var yamlContent = textFile.GetText(ctx.CancellationToken)?.ToString();
                    try
                    {
                        var tokens = ParseYaml(yamlContent);

                        var generatedCode = GenerateTokenMapper(tokens.ToArray());
                        ctx.AddSource("TokenMapper.g.cs", SourceText.From(generatedCode, Encoding.UTF8));

                        generatedCode = GenerateParserFactory(tokens.ToArray());
                        ctx.AddSource("ParserFactory.g.cs", SourceText.From(generatedCode, Encoding.UTF8));

                        foreach (var tokenDef in tokens)
                        {
                            generatedCode = GenerateIToken(tokenDef.Group);
                            ctx.AddSource($"I{tokenDef.Group}Token.g.cs", SourceText.From(generatedCode, Encoding.UTF8));

                            foreach (var tokenMember in tokenDef.Members.Distinct(new TokenMemberComparer()))
                            {
                                generatedCode = GenerateToken(tokenDef.Group, tokenMember);
                                ctx.AddSource($"{tokenMember.Name}{tokenDef.Group}Token.g.cs", SourceText.From(generatedCode, Encoding.UTF8));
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

    private static List<TokenDefinition> ParseYaml(string? yamlContent)
    {
        var deserializer = new DeserializerBuilder().WithNamingConvention(CamelCaseNamingConvention.Instance).Build();
        if (string.IsNullOrWhiteSpace(yamlContent))
            throw new ArgumentException("Token schema is empty.");
        var definitions = deserializer.Deserialize<List<TokenDefinition>>(yamlContent!);
        if (definitions is null || definitions.Count == 0)
            throw new ArgumentException("Token schema must contain at least one group.");
        var groups = new HashSet<string>();
        var patterns = new HashSet<string>();
        foreach (var definition in definitions)
        {
            if (definition is null || !SyntaxFacts.IsValidIdentifier(definition.Group) || !groups.Add(definition.Group))
                throw new ArgumentException("Each token group must have a unique, valid name.");
            ValidateMembers(definition, patterns);
        }
        return definitions;
    }

    private static void ValidateMembers(TokenDefinition definition, HashSet<string> patterns)
    {
        if (definition.Members is null || definition.Members.Count == 0)
            throw new ArgumentException($"Token group '{definition.Group}' requires members.");
        foreach (var member in definition.Members)
        {
            if (member is null || !SyntaxFacts.IsValidIdentifier(member.Name) || string.IsNullOrWhiteSpace(member.Pattern))
                throw new ArgumentException($"Token group '{definition.Group}' requires valid member names and patterns.");
            if (!patterns.Add(member.Pattern))
                throw new ArgumentException($"Duplicate token pattern '{member.Pattern}' in group '{definition.Group}'.");
        }
    }

    internal string GenerateToken(string group, TokenMember token)
    {
        string templateContent;
        var assembly = typeof(TokenGenerator).Assembly;
        var ns = typeof(TokenGenerator).Namespace;
        using (var stream = assembly.GetManifestResourceStream($"{ns}.Templates.Token.scriban-cs"))
        using (var reader = new StreamReader(stream))
            templateContent = reader.ReadToEnd();

        var scribanTemplate = Template.Parse(templateContent);
        var output = scribanTemplate.Render(new
        {
            group,
            token,
        });

        return output;
    }

    internal string GenerateIToken(string group)
    {
        string templateContent;
        var assembly = typeof(TokenGenerator).Assembly;
        var ns = typeof(TokenGenerator).Namespace;
        using (var stream = assembly.GetManifestResourceStream($"{ns}.Templates.IToken.scriban-cs"))
        using (var reader = new StreamReader(stream))
            templateContent = reader.ReadToEnd();

        var scribanTemplate = Template.Parse(templateContent);
        var output = scribanTemplate.Render(new
        {
            group,
        });

        return output;
    }

    internal string GenerateTokenMapper(TokenDefinition[] tokens)
    {
        string templateContent;
        var assembly = typeof(TokenGenerator).Assembly;
        var ns = typeof(TokenGenerator).Namespace;
        using (var stream = assembly.GetManifestResourceStream($"{ns}.Templates.TokenMapper.scriban-cs"))
        using (var reader = new StreamReader(stream))
            templateContent = reader.ReadToEnd();

        var scribanTemplate = Template.Parse(templateContent);
        var output = scribanTemplate.Render(new
        {
            tokens,
        });

        return output;
    }

    internal string GenerateParserFactory(TokenDefinition[] tokens)
    {
        string templateContent;
        var assembly = typeof(TokenGenerator).Assembly;
        var ns = typeof(TokenGenerator).Namespace;
        using (var stream = assembly.GetManifestResourceStream($"{ns}.Templates.ParserFactory.scriban-cs"))
        using (var reader = new StreamReader(stream))
            templateContent = reader.ReadToEnd();

        var scribanTemplate = Template.Parse(templateContent);
        var output = scribanTemplate.Render(new
        {
            tokens,
        });

        return output;
    }
}
