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
}