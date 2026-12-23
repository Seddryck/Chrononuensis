using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using System.Collections.Immutable;
using System.Text;

namespace Chrononuensis.Generators;

/// <summary>Generates named calendar values from consumer-defined period definition properties.</summary>
[Generator(LanguageNames.CSharp)]
public sealed class PeriodGenerator : IIncrementalGenerator
{
    private const string AttributeName = "Chrononuensis.GeneratePeriodAttribute";
    private const string DefinitionName = "Chrononuensis.PeriodDefinition`1";

    private static readonly DiagnosticDescriptor InvalidName = new("CHRONO100", "Invalid generated period name",
        "'{0}' is not a valid, available C# period type name", "PeriodGenerator", DiagnosticSeverity.Error, true);

    private static readonly DiagnosticDescriptor InvalidProperty = new("CHRONO101", "Invalid period definition property",
        "'{0}' must be an accessible static get-only property of type PeriodDefinition<T> with a non-nullable return type", "PeriodGenerator", DiagnosticSeverity.Error, true);

    private static readonly DiagnosticDescriptor InvalidSchema = new("CHRONO102", "Inaccessible or unsupported period schema",
        "'{0}' must be declared in an accessible non-generic top-level type and use an accessible component struct", "PeriodGenerator", DiagnosticSeverity.Error, true);

    private static readonly DiagnosticDescriptor NameCollision = new("CHRONO103", "Generated period name collision",
        "The period type '{0}' is already declared or requested; choose a unique name in this namespace", "PeriodGenerator", DiagnosticSeverity.Error, true);

    private static readonly SymbolDisplayFormat QualifiedFormat = SymbolDisplayFormat.FullyQualifiedFormat
        .WithMiscellaneousOptions(SymbolDisplayFormat.FullyQualifiedFormat.MiscellaneousOptions
            | SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var candidates = context.SyntaxProvider.ForAttributeWithMetadataName(AttributeName,
            static (node, _) => node is PropertyDeclarationSyntax,
            static (attributeContext, cancellationToken) => Analyze(attributeContext, cancellationToken));
        context.RegisterSourceOutput(candidates.Collect(), static (output, items) => Emit(output, items));
    }

    private static Candidate Analyze(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken)
    {
        var property = (IPropertySymbol)context.TargetSymbol;
        var attribute = context.Attributes[0];
        var location = attribute.ApplicationSyntaxReference?.GetSyntax(cancellationToken).GetLocation() ?? property.Locations[0];
        var name = attribute.ConstructorArguments.FirstOrDefault().Value as string;
        if (!IsValidName(name))
            return Candidate.Failure(Diagnostic.Create(InvalidName, location, name ?? ""));

        var compilation = context.SemanticModel.Compilation;
        if (!IsDefinitionProperty(property, compilation, out var components))
            return Candidate.Failure(Diagnostic.Create(InvalidProperty, location, property.Name));

        if (!IsAccessibleSchema(property.ContainingType, components!, compilation))
            return Candidate.Failure(Diagnostic.Create(InvalidSchema, location, property.Name));

        var containingNamespace = property.ContainingNamespace;
        var namespaceName = containingNamespace.IsGlobalNamespace ? "" : containingNamespace.ToDisplayString(QualifiedFormat).Substring("global::".Length);
        var qualifiedName = namespaceName.Length == 0 ? name! : $"{namespaceName.Replace("@", "")}.{name}";
        if (containingNamespace.GetMembers(name!).Any() || compilation.GetTypeByMetadataName(qualifiedName) is not null)
            return Candidate.Failure(Diagnostic.Create(NameCollision, location, qualifiedName));

        var specification = new Specification(name!, namespaceName, qualifiedName,
            components!.ToDisplayString(QualifiedFormat), $"{property.ContainingType.ToDisplayString(QualifiedFormat)}.@{property.Name}",
            IsPublicType(components) ? "public" : "internal", location);
        return Candidate.Success(specification);
    }

    private static bool IsValidName(string? name)
        => !string.IsNullOrEmpty(name) && SyntaxFacts.IsValidIdentifier(name) && name![0] != '@'
            && SyntaxFacts.GetKeywordKind(name) == SyntaxKind.None && !PeriodSource.IsReservedName(name);

    private static bool IsDefinitionProperty(IPropertySymbol property, Compilation compilation, out ITypeSymbol? components)
    {
        components = null;
        if (!property.IsStatic || property.IsAbstract || property.IsVirtual || property.IsIndexer || property.RefKind != RefKind.None || property.SetMethod is not null
            || property.GetMethod is null || !IsAssemblyAccessible(property.GetMethod.DeclaredAccessibility)
            || property.Type.NullableAnnotation == NullableAnnotation.Annotated || property.Type is not INamedTypeSymbol type)
            return false;

        var definition = compilation.GetTypeByMetadataName(DefinitionName);
        if (definition is null || !SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, definition))
            return false;

        components = type.TypeArguments[0];
        return true;
    }

    private static bool IsAccessibleSchema(INamedTypeSymbol container, ITypeSymbol components, Compilation compilation)
        => container.TypeKind is TypeKind.Class or TypeKind.Struct && container.ContainingType is null && container.Arity == 0 && !container.IsFileLocal
            && IsAssemblyAccessible(container.DeclaredAccessibility) && components.IsValueType
            && compilation.IsSymbolAccessibleWithin(components, compilation.Assembly) && !ContainsFileLocalType(components);

    private static bool IsAssemblyAccessible(Accessibility accessibility)
        => accessibility is Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal;

    private static bool ContainsFileLocalType(ITypeSymbol type)
        => type switch
        {
            INamedTypeSymbol named => named.IsFileLocal || (named.ContainingType is not null && ContainsFileLocalType(named.ContainingType))
                || named.TypeArguments.Any(ContainsFileLocalType),
            IArrayTypeSymbol array => ContainsFileLocalType(array.ElementType),
            _ => false
        };

    private static bool IsPublicType(ITypeSymbol type)
        => type switch
        {
            INamedTypeSymbol named => named.DeclaredAccessibility == Accessibility.Public
                && (named.ContainingType is null || IsPublicType(named.ContainingType)) && named.TypeArguments.All(IsPublicType),
            IArrayTypeSymbol array => IsPublicType(array.ElementType),
            _ => false
        };

    private static void Emit(SourceProductionContext context, ImmutableArray<Candidate> items)
    {
        foreach (var item in items)
            if (item.Diagnostic is not null)
                context.ReportDiagnostic(item.Diagnostic);

        foreach (var group in items.Where(item => item.Specification is not null).Select(item => item.Specification!).GroupBy(item => item.QualifiedName, StringComparer.Ordinal))
        {
            var specifications = group.ToArray();
            if (specifications.Length != 1)
            {
                foreach (var specification in specifications)
                    context.ReportDiagnostic(Diagnostic.Create(NameCollision, specification.Location, specification.QualifiedName));
                continue;
            }
            var period = specifications[0];
            context.AddSource(HintName(period.QualifiedName), SourceText.From(PeriodSource.Render(period), Encoding.UTF8));
        }
    }

    private static string HintName(string qualifiedName)
    {
        var name = new StringBuilder();
        foreach (var character in qualifiedName)
        {
            if ((character <= 127 && char.IsLetterOrDigit(character)) || character is '_' or '.')
                name.Append(character);
            else
                name.Append('-').Append(((int)character).ToString("X4", System.Globalization.CultureInfo.InvariantCulture)).Append('-');
        }
        return name.Append(".Period.g.cs").ToString();
    }

    internal sealed class Specification(string name, string namespaceName, string qualifiedName, string componentsType,
        string definitionAccess, string accessibility, Location location)
    {
        internal string Name { get; } = name;
        internal string NamespaceName { get; } = namespaceName;
        internal string QualifiedName { get; } = qualifiedName;
        internal string ComponentsType { get; } = componentsType;
        internal string DefinitionAccess { get; } = definitionAccess;
        internal string Accessibility { get; } = accessibility;
        internal Location Location { get; } = location;
    }

    private sealed class Candidate(Specification? specification, Diagnostic? diagnostic)
    {
        internal Specification? Specification { get; } = specification;
        internal Diagnostic? Diagnostic { get; } = diagnostic;
        internal static Candidate Success(Specification specification) => new(specification, null);
        internal static Candidate Failure(Diagnostic diagnostic) => new(null, diagnostic);
    }
}
