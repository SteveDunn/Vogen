using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Vogen;

internal static class GenerateCodeForParse
{
    public static string GenerateAnyHoistedParseMethods(VoWorkItem item)
    {
        if (item.ParsingInformation.UnderlyingIsAString)
        {
            StringBuilder sb = new StringBuilder();
            
            bool configSaysGenerate = item.Config.ParsableForStrings is ParsableForStrings.GenerateMethodsAndInterface or ParsableForStrings.GenerateMethods;
            if (configSaysGenerate)
            {
                sb.Append(BuildParseWithFormatProviderMethodForAString(item));
            }

            return sb.ToString();
        }
        
        if (item.Config.ParsableForPrimitives is not (ParsableForPrimitives.HoistMethods or ParsableForPrimitives.HoistMethodsAndInterfaces))
        {
            return string.Empty;
        }

        INamedTypeSymbol primitiveSymbol = item.UnderlyingType;

        try
        {
            var methodsToWrite = 
                FilterOutUserSuppliedParseMethods(item.ParsingInformation.ParseMethodsOnThePrimitive, item.UserProvidedOverloads.ParseMethods).ToList();

            StringBuilder sb = new StringBuilder();
                
            foreach (var eachSymbol in methodsToWrite)
            {
                BuildParseMethod(eachSymbol, sb, item);
            }

            if (item.Config.ParsableForPrimitives == ParsableForPrimitives.HoistMethodsAndInterfaces &&
                item.ParsingInformation.IParsableIsAvailable &&
                item.LanguageVersion >= LanguageVersion.CSharp11)
            {
                BuildExplicitParsableParseMethodsIfNeeded(methodsToWrite, sb, item);
            }

            return sb.ToString();
        }
        catch (Exception e)
        {
            throw new InvalidOperationException($"Cannot parse {primitiveSymbol} - {e}", e);
        }

        static IEnumerable<IMethodSymbol> FilterOutUserSuppliedParseMethods(
            List<IMethodSymbol> parseMethodsOnThePrimitive, 
            UserProvidedParseMethods parseMethodsOnTheVo)
        {
            foreach (var eachParseMethodOnThePrimitive in parseMethodsOnThePrimitive)
            {
                if (!parseMethodsOnTheVo.Contains(eachParseMethodOnThePrimitive))
                {
                    yield return eachParseMethodOnThePrimitive;
                }
            }
        }
    }

    private static string BuildParseWithFormatProviderMethodForAString(VoWorkItem item)
    {
        var matches = GetUserSuppliedParseWithFormatProviderMethodMatches(item);
        
        if (matches == UserSuppliedParseMethods.ExactMatch)
        {
            return string.Empty;
        }

        bool needsExplicitImplementation = matches == UserSuppliedParseMethods.PartialMatchesButDifferentReturnType;
        
        string methodDecl = needsExplicitImplementation ? $"static {item.VoTypeName} global::System.IParsable<{item.VoTypeName}>.Parse" : $"public static {item.VoTypeName} Parse";

        string underlyingBang = item.Nullable.BangForUnderlying;

        var qmForOtherRefTypes = item.Nullable.QuestionMarkForOtherReferences;
        
        return $$"""

                 /// <summary>
                 /// </summary>
                 /// <returns>
                 /// The value created via the <see cref="From(global::System.String)"/> method.
                 /// </returns>
                 /// <exception cref="{{item.ValidationExceptionFullName}}">Thrown when the value can be parsed, but is not valid.</exception>
                 {{methodDecl}}(global::System.String s, global::System.IFormatProvider{{qmForOtherRefTypes}} provider) 
                 {
                     return From(s{{underlyingBang}});
                 }
                 """;
    }

    private static UserSuppliedParseMethods GetUserSuppliedParseWithFormatProviderMethodMatches(VoWorkItem item)
    {
        var allStaticParseMethods = item.UserProvidedOverloads.ParseMethods.Where(
            m => m.IsStatic &&
                 m.Parameters.Length == 2 &&
                 m.Parameters[0].Type.SpecialType == SpecialType.System_String &&
                 SymbolEqualityComparer.Default.Equals(m.Parameters[1].Type, item.ParsingInformation.IFormatProviderType)).ToList();

        if (allStaticParseMethods.Count == 0) return UserSuppliedParseMethods.NoMatches;

        return allStaticParseMethods.Any(m => SymbolEqualityComparer.Default.Equals(m.ReturnType, item.WrapperType))
            ? UserSuppliedParseMethods.ExactMatch
            : UserSuppliedParseMethods.PartialMatchesButDifferentReturnType;
    }

    [Flags]
    enum UserSuppliedParseMethods
    {
        NoMatches,
        ExactMatch,
        PartialMatchesButDifferentReturnType
    }

    private static void BuildParseMethod(IMethodSymbol methodSymbol, StringBuilder sb, VoWorkItem item)
    {
        string parameters = BuildParametersForParse(methodSymbol, item);
        string parameterNames = BuildParameterNamesForParse(methodSymbol);
        string staticOrNot = methodSymbol.IsStatic ? "static " : string.Empty;

        var inheritDocRef = methodSymbol.OriginalDefinition.ToString()!
            .Replace("<", "{")
            .Replace(">", "}");

        var ret =
            $$"""
          
              /// <inheritdoc cref="{{inheritDocRef}}"/>
              /// <summary>
              /// </summary>
              /// <returns>
              /// The value created by calling the Parse method on the primitive.
              /// </returns>
              /// <exception cref="{{item.ValidationExceptionFullName}}">Thrown when the value can be parsed, but is not valid.</exception>
              public {{staticOrNot}}{{item.VoTypeName}} Parse({{parameters}}) 
              {
                  var r = {{item.UnderlyingTypeFullNameWithGlobalAlias}}.Parse({{parameterNames}});
                  return From(r{{item.Nullable.BangForUnderlying}});
              }
              """;

        sb.AppendLine(ret);
    }

    private static void BuildExplicitParsableParseMethodsIfNeeded(
        List<IMethodSymbol> hoistedPublicParseMethods,
        StringBuilder sb,
        VoWorkItem item)
    {
        ParsingInformation parsingInfo = item.ParsingInformation;

        if (parsingInfo.UnderlyingDerivesFromIParsable &&
            !ParsableInterfaceHelpers.IsParseMethodAlreadySatisfied(
                item,
                parsingInfo.IParsableOfT,
                parsingInfo.StringType,
                hoistedPublicParseMethods))
        {
            BuildExplicitParseMethod(
                sb,
                item,
                interfaceFullName: "global::System.IParsable",
                inputType: "global::System.String",
                inputParamName: "s");
        }

        if (parsingInfo.UnderlyingDerivesFromISpanParsable &&
            !ParsableInterfaceHelpers.IsParseMethodAlreadySatisfied(
                item,
                parsingInfo.ISpanParsableOfT,
                parsingInfo.ReadOnlySpanOfCharType,
                hoistedPublicParseMethods))
        {
            BuildExplicitParseMethod(
                sb,
                item,
                interfaceFullName: "global::System.ISpanParsable",
                inputType: "global::System.ReadOnlySpan<global::System.Char>",
                inputParamName: "s");
        }

        if (parsingInfo.UnderlyingDerivesFromIUtf8SpanParsable &&
            !ParsableInterfaceHelpers.IsParseMethodAlreadySatisfied(
                item,
                parsingInfo.IUtf8SpanParsableOfT,
                parsingInfo.ReadOnlySpanOfByteType,
                hoistedPublicParseMethods))
        {
            BuildExplicitParseMethod(
                sb,
                item,
                interfaceFullName: "global::System.IUtf8SpanParsable",
                inputType: "global::System.ReadOnlySpan<global::System.Byte>",
                inputParamName: "utf8Text");
        }
    }

    private static void BuildExplicitParseMethod(
        StringBuilder sb,
        VoWorkItem item,
        string interfaceFullName,
        string inputType,
        string inputParamName)
    {
        string qm = item.Nullable.QuestionMarkForOtherReferences;
        string voName = item.VoTypeName;
        string underlying = item.UnderlyingTypeFullNameWithGlobalAlias;

        var ret =
            $$"""

              /// <inheritdoc />
              static {{voName}} {{interfaceFullName}}<{{voName}}>.Parse({{inputType}} {{inputParamName}}, global::System.IFormatProvider{{qm}} provider)
              {
                  var r = __Parse<{{underlying}}>({{inputParamName}}, provider);
                  return From(r);

                  static __T __Parse<__T>({{inputType}} __{{inputParamName}}, global::System.IFormatProvider{{qm}} __provider)
                      where __T : {{interfaceFullName}}<__T> =>
                      __T.Parse(__{{inputParamName}}, __provider);
              }
              """;

        sb.AppendLine(ret);
    }
    
    private static string BuildParametersForParse(IMethodSymbol methodSymbol, VoWorkItem item)
    {
        var parametersLength = methodSymbol.Parameters.Length;
        
        List<string> l = new(parametersLength);

        for (var index = 0; index < parametersLength; index++)
        {
            IParameterSymbol eachParameter = methodSymbol.Parameters[index];
                
            string refKind = BuildRefKind(eachParameter.RefKind);

            string type = eachParameter.Type.ToDisplayString(
                item.Nullable.IsEnabled ? DisplayFormats.SymbolFormatWhenNullabilityIsOn : DisplayFormats.SymbolFormatWhenNullabilityIsOff);

            string name = Util.EscapeKeywordsIfRequired(eachParameter.Name);

            l.Add($"{refKind}{type} {name}");
        }

        return string.Join(", ", l);
    }

    private static string BuildRefKind(RefKind refKind) =>
        refKind switch
        {
            RefKind.In => "in ",
            RefKind.Out => "out ",
            RefKind.Ref => "ref ",
            _ => ""
        };

    private static string BuildParameterNamesForParse(IMethodSymbol methodSymbol)
    {
        var parametersLength = methodSymbol.Parameters.Length;
        
        List<string> l = new(parametersLength);
        
        for (var index = 0; index < parametersLength; index++)
        {
            var eachParameter = methodSymbol.Parameters[index];
            l.Add($"{eachParameter.Name}");
        }

        return string.Join(", ", l);
    }
}