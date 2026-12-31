using System;
using System.Linq;
using System.Text;
using Analyzer.Utilities.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Vogen.Generators;

namespace Vogen;

public static class GenerateCodeForTryFormat
{
    public static string GenerateInterfaceDefinitionsIfNeeded(string precedingText, GenerationParameters parameters)
    {
        StringBuilder sb = new StringBuilder();

        if(parameters.WorkItem.UnderlyingType.Implements(parameters.VogenKnownSymbols.IFormattable))
        {
            sb.Append($"{precedingText} global::System.IFormattable");
        }
        
        if(parameters.WorkItem.UnderlyingType.Implements(parameters.VogenKnownSymbols.ISpanFormattable))
        {
            sb.Append($"{precedingText} global::System.ISpanFormattable");
        }

        if(parameters.WorkItem.UnderlyingType.Implements(parameters.VogenKnownSymbols.IUtf8SpanFormattable))
        {
            sb.Append($"{precedingText} global::System.IUtf8SpanFormattable");
        }

        return sb.ToString() ;
    }

    enum FormattableType
    {
        ToString,
        TryFormat
    }

    public static string GenerateAnyHoistedTryFormatMethods(GenerationParameters parameters)
    {
        StringBuilder sb = new StringBuilder();
        bool supportsNullableAnnotations = parameters.WorkItem.LanguageVersion >= LanguageVersion.CSharp8;
        sb.AppendLine(supportsNullableAnnotations ? "#nullable enable" : "#nullable disable");

        BuildFor(sb, parameters, parameters.VogenKnownSymbols.IFormattable, FormattableType.ToString );
        BuildFor(sb, parameters, parameters.VogenKnownSymbols.ISpanFormattable, FormattableType.TryFormat);
        BuildFor(sb, parameters, parameters.VogenKnownSymbols.IUtf8SpanFormattable, FormattableType.TryFormat);
        
        sb.AppendLine("#nullable restore");

        // don't worry about IFormattable, as that is a `ToString` that is hoisted separately.
        return sb.ToString();
    }

    private static void BuildFor(StringBuilder sb,
        GenerationParameters parameters,
        INamedTypeSymbol? interfaceSymbol,
        FormattableType formattableType)
    {
        var primitiveSymbol = parameters.WorkItem.UnderlyingType;
        var wrapperSymbol = parameters.WorkItem.WrapperType;
        
        if (!primitiveSymbol.Implements(interfaceSymbol)) return;
        if (wrapperSymbol.Implements(interfaceSymbol)) return;

        foreach (var eachInterfaceMethod in interfaceSymbol.GetJustMethods())
        {
            var primitiveMethod = primitiveSymbol.FindImplementationForInterfaceMember(eachInterfaceMethod) as IMethodSymbol;
            bool forceExplicit = primitiveMethod is null;

            if (forceExplicit && WrapperAlreadyImplementsFormattableMember(wrapperSymbol, eachInterfaceMethod))
            {
                continue;
            }

            string hoistMethodFromPrimitive = Hoisting.HoistMethodFromPrimitive(
                primitiveMethod ?? eachInterfaceMethod, 
                interfaceSymbol!,
                (valueAccessor, parameterNames) =>
                {
                    if (formattableType is FormattableType.ToString)
                    {
                        return $"""return IsInitialized() ? {valueAccessor}.ToString({parameterNames}) : "[UNINITIALIZED]";""";
                    }


                    if (formattableType is FormattableType.TryFormat)
                    {
                        return $"return IsInitialized() ? {valueAccessor}.TryFormat({parameterNames}) : true;";
                    }

                    return "return default!";
                },
                signatureSource: parameters.WorkItem.LanguageVersion >= LanguageVersion.CSharp8 ? eachInterfaceMethod : null,
                forceExplicit: forceExplicit);
            
            sb.AppendLine(hoistMethodFromPrimitive);
        }
    }

    private static bool WrapperAlreadyImplementsFormattableMember(
        INamedTypeSymbol wrapperSymbol,
        IMethodSymbol interfaceMethod)
    {
        if (wrapperSymbol.FindImplementationForInterfaceMember(interfaceMethod) is not null)
        {
            return true;
        }

        // Check public instance methods on the wrapper and its base types.
        for (INamedTypeSymbol? current = wrapperSymbol;
             current is not null && current.SpecialType is not (SpecialType.System_Object or SpecialType.System_ValueType);
             current = current.BaseType)
        {
            foreach (IMethodSymbol method in current.GetMembers(interfaceMethod.Name).OfType<IMethodSymbol>())
            {
                if (method.IsStatic ||
                    method.IsGenericMethod ||
                    method.IsImplicitlyDeclared ||
                    method.DeclaredAccessibility != Accessibility.Public ||
                    method.RefKind != RefKind.None)
                {
                    continue;
                }

                if (MatchesFormattableSignature(method, interfaceMethod))
                {
                    return true;
                }
            }
        }

        // Check explicit interface implementations declared on the wrapper (including when the user omitted
        // the interface from their partial declaration so ExplicitInterfaceImplementations is not yet bound).
        string qualifiedSuffix = $".{interfaceMethod.ContainingType.Name}.{interfaceMethod.Name}";
        string shortExplicitName = $"{interfaceMethod.ContainingType.Name}.{interfaceMethod.Name}";

        foreach (IMethodSymbol method in wrapperSymbol.GetMembers().OfType<IMethodSymbol>())
        {
            if (method.IsStatic || method.MethodKind != MethodKind.ExplicitInterfaceImplementation)
            {
                continue;
            }

            if (method.ExplicitInterfaceImplementations.Any(
                    impl => SymbolEqualityComparer.Default.Equals(impl, interfaceMethod)))
            {
                return true;
            }

            if (method.ExplicitInterfaceImplementations.IsEmpty &&
                (method.Name.Equals(shortExplicitName, StringComparison.Ordinal) ||
                 method.Name.EndsWith(qualifiedSuffix, StringComparison.Ordinal)) &&
                MatchesFormattableSignature(method, interfaceMethod))
            {
                return true;
            }
        }

        return false;
    }

    private static bool MatchesFormattableSignature(IMethodSymbol candidate, IMethodSymbol interfaceMethod)
    {
        if (!SymbolEqualityComparer.Default.Equals(candidate.ReturnType, interfaceMethod.ReturnType) ||
            candidate.Parameters.Length != interfaceMethod.Parameters.Length)
        {
            return false;
        }

        for (int i = 0; i < interfaceMethod.Parameters.Length; i++)
        {
            IParameterSymbol candidateParam = candidate.Parameters[i];
            IParameterSymbol interfaceParam = interfaceMethod.Parameters[i];

            if (candidateParam.RefKind != interfaceParam.RefKind ||
                candidateParam.IsParams != interfaceParam.IsParams ||
                !SymbolEqualityComparer.Default.Equals(candidateParam.Type, interfaceParam.Type))
            {
                return false;
            }
        }

        return true;
    }
}