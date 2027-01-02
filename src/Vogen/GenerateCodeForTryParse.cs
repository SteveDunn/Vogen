using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Vogen;

public static class GenerateCodeForTryParse
{

    public static string GenerateAnyHoistedTryParseMethods(VoWorkItem item)
    {
        if (item.ParsingInformation.UnderlyingIsAString)
        {
            return item.Config.ParsableForStrings is ParsableForStrings.GenerateMethods or ParsableForStrings.GenerateMethodsAndInterface
                ? BuildTryParseMethodForAString(item)
                : string.Empty;
        }

        if (item.Config.ParsableForPrimitives is not (ParsableForPrimitives.HoistMethods or ParsableForPrimitives.HoistMethodsAndInterfaces))
        {
            return string.Empty;
        }
        
        INamedTypeSymbol primitiveSymbol = item.UnderlyingType;

        try
        {
            List<IMethodSymbol> methodsToWrite = FilterOutUserSuppliedMethods(
                item.ParsingInformation.TryParseMethodsOnThePrimitive,
                item.UserProvidedOverloads.TryParseMethods,
                item).ToList();

            StringBuilder sb = new StringBuilder();
                
            foreach (var eachSymbol in methodsToWrite)
            {
                BuildHoistedTryParseMethod(eachSymbol, sb, item);
            }

            if (item.Config.ParsableForPrimitives == ParsableForPrimitives.HoistMethodsAndInterfaces &&
                item.ParsingInformation.IParsableIsAvailable &&
                item.LanguageVersion >= LanguageVersion.CSharp11)
            {
                BuildExplicitParsableTryParseMethodsIfNeeded(methodsToWrite, sb, item);
            }

            return sb.ToString();
        }
        catch (Exception e)
        {
            throw new InvalidOperationException($"Cannot parse {primitiveSymbol} - {e}", e);
        }
        
        // We're given the TryParse methods on the primitive, and we want to filter out
        // any matching methods that the user has supplied.
        // We want to include any TryParse methods that result in either the underlying primitive,
        // or the wrapper.
        static IEnumerable<IMethodSymbol> FilterOutUserSuppliedMethods(
            List<IMethodSymbol> parseMethodsOnThePrimitive,
            UserProvidedTryParseMethods parseMethodsOnTheVo, 
            VoWorkItem vo)
        {
            foreach (var eachParseMethodOnThePrimitive in parseMethodsOnThePrimitive)
            {
                if (!parseMethodsOnTheVo.Contains(eachParseMethodOnThePrimitive, vo))
                {
                    yield return eachParseMethodOnThePrimitive;
                }
            }
        }
    }

    private static string BuildTryParseMethodForAString(VoWorkItem item)
    {
        if (UserHasSuppliedTheirOwn(item))
        {
            return string.Empty;
        }

        string wrapperBang = item.Nullable.BangForWrapper;
        
        return
            $$"""
              /// <summary>
              /// </summary>
              /// <returns>
              /// True if the value passes any validation (after running any optional normalization).
              /// </returns>
              public static global::System.Boolean TryParse({{Util.GenerateNotNullWhenTrueAttribute()}} global::System.String{{item.Nullable.QuestionMarkForOtherReferences}} s, global::System.IFormatProvider{{item.Nullable.QuestionMarkForOtherReferences}} provider, {{Util.GenerateMaybeNullWhenFalse()}} out {{item.VoTypeName}} result) 
              {
                  if(s is null)
                  {
                     result = default{{wrapperBang}};
                     return false;
                  }

                  {{Util.GenerateCallToNormalizeMethodIfNeeded(item, "s")}}
                  {{GenerateCallToValidationIfNeeded(item, "s")}}
                  result = new {{item.VoTypeName}}(s);
                  return true;
              }
              """;
    }

    private static bool UserHasSuppliedTheirOwn(VoWorkItem item) =>
        item.UserProvidedOverloads.TryParseMethods.Any(
            m => m.IsStatic && 
                 m.Parameters.Length == 3 && 
                 m.ReturnType.SpecialType == SpecialType.System_Boolean &&
                 m.Parameters[0].Type.SpecialType == SpecialType.System_String &&
                 SymbolEqualityComparer.Default.Equals(m.Parameters[1].Type, item.ParsingInformation.IFormatProviderType) &&
                 SymbolEqualityComparer.Default.Equals(m.Parameters[2].Type, item.WrapperType) &&
                 m.Parameters[2].RefKind == RefKind.Out);

    private static void BuildHoistedTryParseMethod(IMethodSymbol methodSymbol, StringBuilder sb, VoWorkItem item)
    {
        string parameters = BuildParametersForTryParse(methodSymbol, item);
        string parameterNames = BuildParameterNamesForTryParse(methodSymbol);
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
                  /// True if the value could a) be parsed by the underlying type, and b) passes any validation (after running any optional normalization).
                  /// </returns>
                  public {{staticOrNot}}global::System.Boolean TryParse({{parameters}}, {{Util.GenerateNotNullWhenTrueAttribute()}} out {{item.VoTypeName}} result) 
                  {
                      if({{item.UnderlyingTypeFullNameWithGlobalAlias}}.TryParse({{parameterNames}}, out var __v)) 
                      {
                          {{Util.GenerateCallToNormalizeMethodIfNeeded(item, "__v")}}
                          {{GenerateCallToValidationIfNeeded(item, "__v")}}
                          result = new {{item.VoTypeName}}(__v);
                          return true;
                      }
              
                      result = default{{item.Nullable.BangForWrapper}};
                      return false;
                  }
              """;

        sb.AppendLine(ret);
    }

    private static void BuildExplicitParsableTryParseMethodsIfNeeded(
        List<IMethodSymbol> hoistedPublicTryParseMethods,
        StringBuilder sb,
        VoWorkItem item)
    {
        ParsingInformation parsingInfo = item.ParsingInformation;

        if (parsingInfo.UnderlyingDerivesFromIParsable &&
            !ParsableInterfaceHelpers.IsTryParseMethodAlreadySatisfied(
                item,
                parsingInfo.IParsableOfT,
                parsingInfo.StringType,
                hoistedPublicTryParseMethods))
        {
            string qm = item.Nullable.QuestionMarkForOtherReferences;
            string notNullWhenAttr = parsingInfo.HasNotNullWhenAttribute
                ? "[global::System.Diagnostics.CodeAnalysis.NotNullWhen(true)] "
                : string.Empty;
            BuildExplicitTryParseMethod(
                sb,
                item,
                interfaceFullName: "global::System.IParsable",
                inputParameterPrefix: notNullWhenAttr,
                inputType: $"global::System.String{qm}",
                inputParamName: "s");
        }

        if (parsingInfo.UnderlyingDerivesFromISpanParsable &&
            !ParsableInterfaceHelpers.IsTryParseMethodAlreadySatisfied(
                item,
                parsingInfo.ISpanParsableOfT,
                parsingInfo.ReadOnlySpanOfCharType,
                hoistedPublicTryParseMethods))
        {
            BuildExplicitTryParseMethod(
                sb,
                item,
                interfaceFullName: "global::System.ISpanParsable",
                inputParameterPrefix: string.Empty,
                inputType: "global::System.ReadOnlySpan<global::System.Char>",
                inputParamName: "s");
        }

        if (parsingInfo.UnderlyingDerivesFromIUtf8SpanParsable &&
            !ParsableInterfaceHelpers.IsTryParseMethodAlreadySatisfied(
                item,
                parsingInfo.IUtf8SpanParsableOfT,
                parsingInfo.ReadOnlySpanOfByteType,
                hoistedPublicTryParseMethods))
        {
            BuildExplicitTryParseMethod(
                sb,
                item,
                interfaceFullName: "global::System.IUtf8SpanParsable",
                inputParameterPrefix: string.Empty,
                inputType: "global::System.ReadOnlySpan<global::System.Byte>",
                inputParamName: "utf8Text");
        }
    }

    private static void BuildExplicitTryParseMethod(
        StringBuilder sb,
        VoWorkItem item,
        string interfaceFullName,
        string inputParameterPrefix,
        string inputType,
        string inputParamName)
    {
        string qm = item.Nullable.QuestionMarkForOtherReferences;
        string voName = item.VoTypeName;
        string wrapperFullName = item.WrapperType.FullNameWithGlobalAlias();
        string underlying = item.UnderlyingTypeFullNameWithGlobalAlias;
        string bangForWrapper = item.Nullable.BangForWrapper;
        string maybeNullWhenAttr = item.ParsingInformation.HasMaybeNullWhenAttribute
            ? "[global::System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] "
            : string.Empty;
        string nullCheckForUnderlying = item.IsTheUnderlyingAValueType
            ? string.Empty
            : $$"""
                if (__v is null)
                {
                    result = default{{bangForWrapper}};
                    return false;
                }

                """;
        string normalizeCall = item.NormalizeInputMethod is not null
            ? $$"""
                __v = {{wrapperFullName}}.{{item.NormalizeInputMethod.Identifier.Value}}(__v);
                {{nullCheckForUnderlying}}
                """
            : string.Empty;
        string validateCall = item.ValidateMethod is not null
            ? $$"""
                var validation = {{wrapperFullName}}.{{item.ValidateMethod.Identifier.Value}}(__v);
                if (validation != global::Vogen.Validation.Ok)
                {
                    result = default{{bangForWrapper}};
                    return false;
                }

                """
            : string.Empty;

        var ret =
            $$"""

              /// <inheritdoc />
              static global::System.Boolean {{interfaceFullName}}<{{voName}}>.TryParse({{inputParameterPrefix}}{{inputType}} {{inputParamName}}, global::System.IFormatProvider{{qm}} provider, {{maybeNullWhenAttr}}out {{voName}} result)
              {
                  if (__TryParse<{{underlying}}>({{inputParamName}}, provider, out var __v))
                  {
                      {{nullCheckForUnderlying}}{{normalizeCall}}{{validateCall}}result = new {{voName}}(__v);
                      return true;
                  }

                  result = default{{bangForWrapper}};
                  return false;

                  static global::System.Boolean __TryParse<__T>({{inputParameterPrefix}}{{inputType}} __{{inputParamName}}, global::System.IFormatProvider{{qm}} __provider, {{maybeNullWhenAttr}}out __T __result)
                      where __T : {{interfaceFullName}}<__T> =>
                      __T.TryParse(__{{inputParamName}}, __provider, out __result);
              }
              """;

        sb.AppendLine(ret);
    }
    
    private static string GenerateCallToValidationIfNeeded(VoWorkItem workItem, string parameterName)
    {
        string bangForWrapper = workItem.Nullable.BangForWrapper;
        if (workItem.ValidateMethod is not null)
        {
            return $$"""
                     var validation = {{workItem.TypeToAugment.Identifier}}.{{workItem.ValidateMethod.Identifier.Value}}({{parameterName}});
                     if (validation != global::Vogen.Validation.Ok)
                     {
                         result = default{{bangForWrapper}};
                         return false;
                     }

                     """;
        }

        return string.Empty;
    }

    private static string BuildParametersForTryParse(IMethodSymbol methodSymbol, VoWorkItem item)
    {
        List<string> l = new();

        for (var index = 0; index < methodSymbol.Parameters.Length-1; index++)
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

    private static string BuildParameterNamesForTryParse(IMethodSymbol methodSymbol)
    {
        List<string> l = new();
        for (var index = 0; index < methodSymbol.Parameters.Length-1; index++)
        {
            var eachParameter = methodSymbol.Parameters[index];
            l.Add($"{eachParameter.Name}");
        }

        return string.Join(", ", l);
    }
}