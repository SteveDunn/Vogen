using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace Vogen;

internal static class ParsableInterfaceHelpers
{
    public static bool IsParseMethodAlreadySatisfied(
        VoWorkItem item,
        INamedTypeSymbol? openInterface,
        ITypeSymbol? inputParameterType,
        List<IMethodSymbol> hoistedPublicParseMethods)
    {
        if (openInterface is null || inputParameterType is null)
        {
            return true;
        }

        INamedTypeSymbol? formatProviderType = item.ParsingInformation.IFormatProviderType;
        if (formatProviderType is null)
        {
            return true;
        }

        // 1. Already satisfied by a user-provided public static Parse method returning the wrapper type.
        if (HasPublicStaticParseMethod(item.WrapperType, inputParameterType, formatProviderType))
        {
            return true;
        }

        // 2. Already satisfied by an explicit implementation or interface default implementation on the wrapper type.
        if (HasInterfaceMemberImplementation(item.WrapperType, openInterface, "Parse"))
        {
            return true;
        }

        // 3. Already satisfied by a public hoisted Parse method emitted by Vogen,
        //    provided that public method is actually the underlying type's implementation of this interface member
        //    (not a separate public overload coexisting with a distinct explicit implementation).
        ISymbol? underlyingImplementation = FindUnderlyingInterfaceMemberImplementation(
            item.UnderlyingType,
            openInterface,
            "Parse");

        if (underlyingImplementation is not null)
        {
            foreach (IMethodSymbol hoisted in hoistedPublicParseMethods)
            {
                if (SymbolEqualityComparer.Default.Equals(hoisted, underlyingImplementation) &&
                    MatchesParseSignature(hoisted, inputParameterType, formatProviderType))
                {
                    return true;
                }
            }
        }

        return false;
    }

    public static bool IsTryParseMethodAlreadySatisfied(
        VoWorkItem item,
        INamedTypeSymbol? openInterface,
        ITypeSymbol? inputParameterType,
        List<IMethodSymbol> hoistedPublicTryParseMethods)
    {
        if (openInterface is null || inputParameterType is null)
        {
            return true;
        }

        INamedTypeSymbol? formatProviderType = item.ParsingInformation.IFormatProviderType;
        if (formatProviderType is null)
        {
            return true;
        }

        // 1. Already satisfied by a user-provided public static TryParse method with out WrapperType.
        if (HasPublicStaticTryParseMethod(item.WrapperType, inputParameterType, formatProviderType))
        {
            return true;
        }

        // 2. Already satisfied by an explicit implementation or interface default implementation on the wrapper type.
        if (HasInterfaceMemberImplementation(item.WrapperType, openInterface, "TryParse"))
        {
            return true;
        }

        // 3. Already satisfied by a public hoisted TryParse method emitted by Vogen,
        //    provided that public method is actually the underlying type's implementation of this interface member.
        ISymbol? underlyingImplementation = FindUnderlyingInterfaceMemberImplementation(
            item.UnderlyingType,
            openInterface,
            "TryParse");

        if (underlyingImplementation is not null)
        {
            foreach (IMethodSymbol hoisted in hoistedPublicTryParseMethods)
            {
                if (SymbolEqualityComparer.Default.Equals(hoisted, underlyingImplementation) &&
                    MatchesHoistedTryParseSignature(hoisted, inputParameterType, formatProviderType))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static ISymbol? FindUnderlyingInterfaceMemberImplementation(
        INamedTypeSymbol underlyingType,
        INamedTypeSymbol openInterface,
        string methodName)
    {
        INamedTypeSymbol closedInterface = openInterface.Construct(underlyingType);
        IMethodSymbol? interfaceMethod = closedInterface
            .GetMembers(methodName)
            .OfType<IMethodSymbol>()
            .FirstOrDefault();

        return interfaceMethod is null
            ? null
            : underlyingType.FindImplementationForInterfaceMember(interfaceMethod);
    }

    private static bool MatchesParseSignature(
        IMethodSymbol method,
        ITypeSymbol inputParameterType,
        INamedTypeSymbol formatProviderType) =>
        method.IsStatic &&
        !method.IsGenericMethod &&
        method.RefKind == RefKind.None &&
        method.Parameters.Length == 2 &&
        method.Parameters[0].RefKind == RefKind.None &&
        !method.Parameters[0].IsParams &&
        SymbolEqualityComparer.Default.Equals(method.Parameters[0].Type, inputParameterType) &&
        method.Parameters[1].RefKind == RefKind.None &&
        !method.Parameters[1].IsParams &&
        SymbolEqualityComparer.Default.Equals(method.Parameters[1].Type, formatProviderType);

    private static bool MatchesHoistedTryParseSignature(
        IMethodSymbol method,
        ITypeSymbol inputParameterType,
        INamedTypeSymbol formatProviderType) =>
        method.IsStatic &&
        !method.IsGenericMethod &&
        method.RefKind == RefKind.None &&
        method.Parameters.Length == 3 &&
        method.Parameters[0].RefKind == RefKind.None &&
        !method.Parameters[0].IsParams &&
        SymbolEqualityComparer.Default.Equals(method.Parameters[0].Type, inputParameterType) &&
        method.Parameters[1].RefKind == RefKind.None &&
        !method.Parameters[1].IsParams &&
        SymbolEqualityComparer.Default.Equals(method.Parameters[1].Type, formatProviderType) &&
        method.Parameters[2].RefKind == RefKind.Out;

    private static bool HasPublicStaticParseMethod(
        INamedTypeSymbol wrapperType,
        ITypeSymbol inputParameterType,
        INamedTypeSymbol formatProviderType)
    {
        for (INamedTypeSymbol? current = wrapperType;
             current is not null && current.SpecialType is not (SpecialType.System_Object or SpecialType.System_ValueType);
             current = current.BaseType)
        {
            foreach (IMethodSymbol method in current.GetMembers("Parse").OfType<IMethodSymbol>())
            {
                if (method.IsImplicitlyDeclared || method.DeclaredAccessibility != Accessibility.Public)
                {
                    continue;
                }

                if (SymbolEqualityComparer.Default.Equals(method.ReturnType, wrapperType) &&
                    MatchesParseSignature(method, inputParameterType, formatProviderType))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool HasPublicStaticTryParseMethod(
        INamedTypeSymbol wrapperType,
        ITypeSymbol inputParameterType,
        INamedTypeSymbol formatProviderType)
    {
        for (INamedTypeSymbol? current = wrapperType;
             current is not null && current.SpecialType is not (SpecialType.System_Object or SpecialType.System_ValueType);
             current = current.BaseType)
        {
            foreach (IMethodSymbol method in current.GetMembers("TryParse").OfType<IMethodSymbol>())
            {
                if (method.IsImplicitlyDeclared || method.DeclaredAccessibility != Accessibility.Public)
                {
                    continue;
                }

                if (method.ReturnType.SpecialType == SpecialType.System_Boolean &&
                    MatchesHoistedTryParseSignature(method, inputParameterType, formatProviderType) &&
                    SymbolEqualityComparer.Default.Equals(method.Parameters[2].Type, wrapperType))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool HasInterfaceMemberImplementation(
        INamedTypeSymbol wrapperType,
        INamedTypeSymbol openInterface,
        string methodName)
    {
        INamedTypeSymbol closedInterface = openInterface.Construct(wrapperType);
        IMethodSymbol? interfaceMethod = closedInterface
            .GetMembers(methodName)
            .OfType<IMethodSymbol>()
            .FirstOrDefault();

        if (interfaceMethod is null)
        {
            return false;
        }

        if (wrapperType.FindImplementationForInterfaceMember(interfaceMethod) is not null)
        {
            return true;
        }

        return wrapperType
            .GetMembers()
            .OfType<IMethodSymbol>()
            .Any(m => m.IsStatic &&
                      m.MethodKind == MethodKind.ExplicitInterfaceImplementation &&
                      m.ExplicitInterfaceImplementations.Any(
                          impl => SymbolEqualityComparer.Default.Equals(impl, interfaceMethod)));
    }
}
