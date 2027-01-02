using System.Collections.Generic;
using System.Text;

namespace Vogen;

public static class GenerateCodeForIParsableInterfaceDeclarations
{
    private static readonly string[] _allInterfacesForAString = ["IParsable"]; 
    
    public static string GenerateIfNeeded(string precedingText, VoWorkItem item)
    {
        var parsingInformation = item.ParsingInformation;

        if (!parsingInformation.IParsableIsAvailable)
        {
            return string.Empty;
        }

        bool isUnderlyingAString = item.ParsingInformation.UnderlyingIsAString;
        
        if (isUnderlyingAString && item.Config.ParsableForStrings != ParsableForStrings.GenerateMethodsAndInterface)
        {
            return string.Empty;
        }

        if (!isUnderlyingAString)
        {
            if (item.Config.ParsableForPrimitives != ParsableForPrimitives.HoistMethodsAndInterfaces)
            {
                return string.Empty;
            }
        }
        
        StringBuilder sb = new StringBuilder();

        IEnumerable<string> interfaces = isUnderlyingAString
            ? _allInterfacesForAString
            : GetInterfacesImplementedOnThePrimitive(item.ParsingInformation);
        
        foreach (var i in interfaces)
        {
            sb.Append($"{precedingText} global::System.{i}<{item.TypeToAugment.Identifier}>");
        }
        
        return sb.ToString() ;
    }

    /// <summary>
    /// Gets the parsable interfaces implemented by the underlying type (publicly, explicitly, or via static default interface methods).
    /// </summary>
    /// <param name="parsingInformation"></param>
    /// <returns></returns>
    private static IEnumerable<string> GetInterfacesImplementedOnThePrimitive(ParsingInformation parsingInformation)
    {
        if (parsingInformation.UnderlyingDerivesFromIParsable || parsingInformation.UnderlyingIsAString)
        {
            yield return "IParsable"; 
        }

        if (parsingInformation.UnderlyingDerivesFromISpanParsable)
        {
            yield return "ISpanParsable"; 
        }

        if (parsingInformation.UnderlyingDerivesFromIUtf8SpanParsable)
        {
            yield return "IUtf8SpanParsable"; 
        }
    }
    
}