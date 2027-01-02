using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Analyzer.Utilities.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Vogen.Diagnostics;
// ReSharper disable NullableWarningSuppressionIsUsed

namespace Vogen;

internal static class BuildWorkItems
{
    public static VoWorkItem? TryBuild(VoTarget target,
        SourceProductionContext context,
        VogenConfiguration? globalConfig,
        LanguageVersion languageVersion,
        VogenKnownSymbols vogenKnownSymbols,
        Compilation compilation)
    {
        TypeDeclarationSyntax voTypeSyntax = target.VoSyntaxInformation;
        
        bool showNullAnnotations = ShouldShowNullAnnotations(compilation, target);

        INamedTypeSymbol voSymbolInformation = target.VoSymbolInformation;

        if (target.DataForAttributes.Length == 0) return null;

        ImmutableArray<AttributeData> allAttributes = voSymbolInformation.GetAttributes();

        if (target.DataForAttributes.Length != 1)
        {
            context.ReportDiagnostic(DiagnosticsCatalogue.DuplicateTypesFound(voTypeSyntax.GetLocation(), voSymbolInformation.Name));
            return null;
        }
        
        if (!voTypeSyntax.Modifiers.Any(SyntaxKind.PartialKeyword))
        {
            context.ReportDiagnostic(DiagnosticsCatalogue.TypeShouldBePartial(voTypeSyntax.GetLocation(), voSymbolInformation.Name));
            return null;
        }
        
        if (voSymbolInformation.IsAbstract)
        {
            context.ReportDiagnostic(DiagnosticsCatalogue.TypeCannotBeAbstract(voSymbolInformation));
        }

        if (ReportErrorsForAnyUserConstructors(context, voSymbolInformation))
        {
            return null;
        }

        AttributeData voAttribute = target.DataForAttributes[0];

        // Build the configuration but only log issues as diagnostics if they would cause additional compilation errors,
        // such as incorrect exceptions, or invalid customizations. For other issues, there are separate analyzers.
        var localBuildResult = BuildConfigurationFromAttributes.TryBuildFromValueObjectAttribute(voAttribute);
        foreach (var diagnostic in localBuildResult.Diagnostics)
        {
            context.ReportDiagnostic(diagnostic);
        }

        VogenConfiguration? localConfig = localBuildResult.ResultingConfiguration;
        
        if (localConfig is null)
        {
            return null;
        }

        var config = CombineConfigurations.CombineAndResolveAnythingUnspecified(
            localConfig,
            globalConfig,
            funcForDefaultUnderlyingType: () => vogenKnownSymbols.Int32);

        if (DuplicateCastOperatorsSpecified(config))
        {
            context.ReportDiagnostic(DiagnosticsCatalogue.BothImplicitAndExplicitCastsSpecified(target.VoSymbolInformation));
            return null;
        }

        ReportErrorIfNestedType(context, voSymbolInformation, target.NestingInfo);

        if (config.UnderlyingType is null)
        {
            return null;
        }

        INamedTypeSymbol underlyingType = config.UnderlyingType;

        if (config.NumericsGeneration == NumericsGeneration.Generate)
        {
            var ibase = vogenKnownSymbols.INumberBaseOfT;
            if (ibase is not null && !underlyingType.DerivesFromOrImplementsAnyConstructionOf(ibase))
            {
                context.ReportDiagnostic(DiagnosticsCatalogue.NumericsGenerationNotApplicable(voSymbolInformation, underlyingType));
            }
        }

        bool hasActiveDefaultComparison = config.StringDefaultComparison is not StringComparisonDefault.Unspecified
            and not StringComparisonDefault.Omit;

        if (hasActiveDefaultComparison && underlyingType.SpecialType != Microsoft.CodeAnalysis.SpecialType.System_String)
        {
            context.ReportDiagnostic(DiagnosticsCatalogue.StringDefaultComparisonNotApplicable(voSymbolInformation, underlyingType));
        }

        IEnumerable<InstanceProperties> instanceProperties =
            TryBuildInstanceProperties(allAttributes, voSymbolInformation, context, underlyingType, vogenKnownSymbols).ToList();

        UserProvidedOverloads userProvidedOverloads =
            DiscoverUserProvidedOverloads.Discover(voSymbolInformation, underlyingType);

        UserProvidedPartials userProvidedPartials =
            DiscoverUserProvidedPartials.Discover(voSymbolInformation, underlyingType);

        ThrowIfAnyToStringOverrideOnRecordIsUnsealed(target, context, userProvidedOverloads.ToStringOverloads);

        MethodDeclarationSyntax? validateMethod = null;
        MethodDeclarationSyntax? normalizeInputMethod = null;

        // add any validator or normalize methods it finds
        foreach (var memberDeclarationSyntax in voTypeSyntax.Members)
        {
            if (memberDeclarationSyntax is MethodDeclarationSyntax mds)
            {
                string? methodName = mds.Identifier.Value?.ToString();

                if (TryHandleValidateMethod(methodName, mds, context, compilation))
                {
                    validateMethod = mds;
                }

                if (TryHandleNormalizeMethod(methodName, mds, context, config, target))
                {
                    normalizeInputMethod = mds;
                }
            }
        }

        ReportErrorIfVoTypeIsSameAsUnderlyingType(context, voSymbolInformation, config);

        ReportErrorIfUnderlyingTypeIsCollection(context, config, voSymbolInformation);

        bool isWrapperAValueType = voTypeSyntax switch
        {
            ClassDeclarationSyntax => false,
            StructDeclarationSyntax => true,
            RecordDeclarationSyntax rds when rds.IsKind(SyntaxKind.RecordDeclaration) => false,
            RecordDeclarationSyntax rds when rds.IsKind(SyntaxKind.RecordStructDeclaration) => true,
            _ => false
        };

        var isTheUnderlyingAValueType = IsUnderlyingAValueType(config);
        return new VoWorkItem
        {
            Nullable = new(showNullAnnotations, !isWrapperAValueType, !isTheUnderlyingAValueType),
            LanguageVersion = languageVersion,
            InstanceProperties = instanceProperties.ToList(),
            TypeToAugment = voTypeSyntax,
            
            IsTheUnderlyingAValueType = isTheUnderlyingAValueType,
            IsTheWrapperAValueType = isWrapperAValueType,
            
            ParsingInformation = BuildParsingInformation(voSymbolInformation, underlyingType, vogenKnownSymbols, languageVersion),
            //FormattableInformation = BuildFormattableInformation(underlyingType, vogenKnownSymbols),
            ToStringInformation = BuildToStringInformation(underlyingType),
            Config = config,
            
            UserProvidedOverloads = userProvidedOverloads,
            UserProvidedPartials = userProvidedPartials,
            
            UnderlyingType = underlyingType,
            ValidateMethod = validateMethod,
            NormalizeInputMethod = normalizeInputMethod,
            FullAliasedNamespace = voSymbolInformation.FullAliasedNamespace(),
            FullUnaliasedNamespace = voSymbolInformation.FullUnalisaedNamespace(),
            IsSealed = voSymbolInformation.IsSealed,
            AccessibilityKeyword = voSymbolInformation.IsInternal() ? "internal" : "public",
            DefaultValidationExceptionSymbol = vogenKnownSymbols.ValueObjectValidationException,
            
            WrapperType = voSymbolInformation,
        };
    }

    private static bool DuplicateCastOperatorsSpecified(VogenConfiguration config)
    {
        var sag = config.StaticAbstractsGeneration;
        var explicitFromPrimitive = config.FromPrimitiveCasting == CastOperator.Explicit || sag.HasFlag(StaticAbstractsGeneration.ExplicitCastFromPrimitive);
        var implicitFromPrimitive = config.FromPrimitiveCasting == CastOperator.Implicit || sag.HasFlag(StaticAbstractsGeneration.ImplicitCastFromPrimitive);

        var explicitToPrimitive = config.ToPrimitiveCasting == CastOperator.Explicit || sag.HasFlag(StaticAbstractsGeneration.ExplicitCastToPrimitive);
        var implicitToPrimitive = config.ToPrimitiveCasting == CastOperator.Implicit || sag.HasFlag(StaticAbstractsGeneration.ImplicitCastToPrimitive);
        
        return (explicitFromPrimitive && implicitFromPrimitive) || (explicitToPrimitive && implicitToPrimitive);
    }

    private static bool ShouldShowNullAnnotations(Compilation compilation, VoTarget target)
    {
        SemanticModel sm = compilation.GetSemanticModel(target.VoSyntaxInformation.SyntaxTree);
        NullableContext nullableContext = sm.GetNullableContext(target.VoSyntaxInformation.GetLocation().SourceSpan.Start);
        
        if (nullableContext.HasFlag(NullableContext.AnnotationsContextInherited))
        {
            return (compilation.Options as CSharpCompilationOptions)!.NullableContextOptions.HasFlag(NullableContextOptions.Enable);
        }

        return nullableContext.HasFlag(NullableContext.AnnotationsEnabled);
    }

    private static ParsingInformation BuildParsingInformation(
        INamedTypeSymbol wrapperType,
        INamedTypeSymbol underlyingType,
        VogenKnownSymbols vogenKnownSymbols,
        LanguageVersion languageVersion)
    {
        bool canHoistIParsable = CanHoistGenericParsableInterface(
            underlyingType,
            vogenKnownSymbols.IParsableOfT,
            languageVersion,
            out bool publiclyImplementsIParsable);

        bool canHoistISpanParsable = CanHoistGenericParsableInterface(
            underlyingType,
            vogenKnownSymbols.ISpanParsableOfT,
            languageVersion,
            out _);

        bool canHoistIUtf8SpanParsable = CanHoistGenericParsableInterface(
            underlyingType,
            vogenKnownSymbols.IUtf8SpanParsableOfT,
            languageVersion,
            out _);

        Compilation compilation = vogenKnownSymbols.Compilation;
        INamedTypeSymbol? readOnlySpanOfT = vogenKnownSymbols.ReadOnlySpanOfT;

        ParsingInformation parsingInformation = new()
        {
            UnderlyingIsAString = underlyingType.SpecialType == SpecialType.System_String,
            IParsableIsAvailable = vogenKnownSymbols.IParsableOfT is not null,
            IFormatProviderType = vogenKnownSymbols.IFormatProvider,
            IParsableOfT = vogenKnownSymbols.IParsableOfT,
            ISpanParsableOfT = vogenKnownSymbols.ISpanParsableOfT,
            IUtf8SpanParsableOfT = vogenKnownSymbols.IUtf8SpanParsableOfT,
            StringType = compilation.GetSpecialType(SpecialType.System_String),
            ReadOnlySpanOfCharType = readOnlySpanOfT?.Construct(compilation.GetSpecialType(SpecialType.System_Char)),
            ReadOnlySpanOfByteType = readOnlySpanOfT?.Construct(compilation.GetSpecialType(SpecialType.System_Byte)),
            HasNotNullWhenAttribute = vogenKnownSymbols.NotNullWhenAttribute is { } notNullWhen &&
                                      compilation.IsSymbolAccessibleWithin(notNullWhen, wrapperType),
            HasMaybeNullWhenAttribute = vogenKnownSymbols.MaybeNullWhenAttribute is { } maybeNullWhen &&
                                        compilation.IsSymbolAccessibleWithin(maybeNullWhen, wrapperType),
            UnderlyingDerivesFromISpanParsable = canHoistISpanParsable,
            UnderlyingDerivesFromIParsable = canHoistIParsable,
            UnderlyingDerivesFromIUtf8SpanParsable = canHoistIUtf8SpanParsable,
            UnderlyingPubliclyImplementsIParsable = publiclyImplementsIParsable,
            
            TryParseMethodsOnThePrimitive = MethodDiscovery.FindTryParseMethodsOnThePrimitive(underlyingType).ToList(),
            ParseMethodsOnThePrimitive = MethodDiscovery.FindParseMethodsOnThePrimitive(underlyingType).ToList(),
        };
        
        return parsingInformation;
    }


    private static ToStringInformation BuildToStringInformation(INamedTypeSymbol underlyingType)
    {
        ToStringInformation info = new()
        {
            ToStringMethodsOnThePrimitive = MethodDiscovery.FindToStringMethodsOnThePrimitive(underlyingType).ToList(),
            
            UnderlyingTypeHasADefaultToStringMethod = underlyingType.GetMembers().OfType<IMethodSymbol>().Any(m => m is { Name: "ToString", Parameters.Length: 0 })
        };
        
        return info;
    }

    private static bool CanHoistGenericParsableInterface(
        INamedTypeSymbol underlyingType,
        INamedTypeSymbol? openGeneric,
        LanguageVersion languageVersion,
        out bool isPubliclyImplemented)
    {
        if (openGeneric is null)
        {
            isPubliclyImplemented = false;
            return false;
        }

        INamedTypeSymbol closedGeneric = openGeneric.Construct(underlyingType);
        isPubliclyImplemented = MethodDiscovery.DoesPrimitivePubliclyImplementThisInterface(underlyingType, closedGeneric);

        // Static abstract interface members (IParsable<T>, ISpanParsable<T>, IUtf8SpanParsable<T>)
        // require C# 11 or later.
        if (languageVersion < LanguageVersion.CSharp11)
        {
            return false;
        }

        // Do not hoist when the underlying type implements IParsable<T?> (annotated nullable TSelf),
        // which is incompatible with Vogen's non-null underlying invariant and would trigger CS8631.
        INamedTypeSymbol? implementedInterface = underlyingType.AllInterfaces
            .FirstOrDefault(i => SymbolEqualityComparer.Default.Equals(i, closedGeneric));

        if (implementedInterface is null ||
            (implementedInterface.TypeArguments.Length == 1 &&
             implementedInterface.TypeArguments[0].NullableAnnotation == NullableAnnotation.Annotated))
        {
            isPubliclyImplemented = false;
            return false;
        }

        if (isPubliclyImplemented)
        {
            return true;
        }

        // Explicit interface implementations and static default interface methods require C# 11+
        // constrained generic forwarding (`where __T : IParsable<__T>`), and only concrete types
        // (structs/classes) are guaranteed to be valid type arguments for static abstract interfaces
        // (interfaces with unimplemented static abstract members trigger CS8920).
        return underlyingType.TypeKind is TypeKind.Class or TypeKind.Struct;
    }

    private static void ThrowIfAnyToStringOverrideOnRecordIsUnsealed(VoTarget target,
        SourceProductionContext context,
        UserProvidedToStringMethods infos)
    {
        foreach (IMethodSymbol info in infos)
        {
            // only report on implementations withing the value object itself, and not any derived methods.
            var voSymbol = target.VoSymbolInformation;
            
            if (!SymbolEqualityComparer.Default.Equals(info.ContainingType, voSymbol))
            {
                continue;
            }
            
            if(voSymbol.IsRecordClass() && !info.IsSealed)
            {
                context.ReportDiagnostic(
                    DiagnosticsCatalogue.RecordToStringOverloadShouldBeSealed(
                        info.Locations[0],
                        voSymbol.Name));
            }
        }
    }

    private static bool IsUnderlyingAValueType(VogenConfiguration config)
    {
        bool isValueType = true;
        if (config.UnderlyingType is not null)
        {
            isValueType = config.UnderlyingType.IsValueType;
        }

        return isValueType;
    }

    private static void ReportErrorIfUnderlyingTypeIsCollection(SourceProductionContext context,
        VogenConfiguration config,
        INamedTypeSymbol voSymbolInformation)
    {
        if (config.UnderlyingType.ImplementsInterfaceOrBaseClass(typeof(ICollection)))
        {
            context.ReportDiagnostic(
                DiagnosticsCatalogue.UnderlyingTypeCannotBeCollection(voSymbolInformation, config.UnderlyingType!));
        }
    }

    private static void ReportErrorIfVoTypeIsSameAsUnderlyingType(SourceProductionContext context,
        INamedTypeSymbol voSymbolInformation, VogenConfiguration config)
    {
        if (SymbolEqualityComparer.Default.Equals(voSymbolInformation, config.UnderlyingType))
        {
            context.ReportDiagnostic(DiagnosticsCatalogue.UnderlyingTypeMustNotBeSameAsValueObjectType(voSymbolInformation));
        }
    }

    private static void ReportErrorIfNestedType(
        SourceProductionContext context,
        INamedTypeSymbol voSymbolInformation,
        NestingInfo nestingInfo)
    {
        if(nestingInfo.IsNested)
        {
            context.ReportDiagnostic(DiagnosticsCatalogue.TypeCannotBeNested(voSymbolInformation, nestingInfo.ContainingType));
        }
    }

    private static bool ReportErrorsForAnyUserConstructors(SourceProductionContext context, INamedTypeSymbol voSymbolInformation)
    {
        bool reported = false;

        ImmutableArray<IMethodSymbol> allConstructors = voSymbolInformation.Constructors;

        foreach (IMethodSymbol? eachConstructor in allConstructors)
        {
            if (eachConstructor.IsImplicitlyDeclared) continue;

            context.ReportDiagnostic(DiagnosticsCatalogue.CannotHaveUserConstructors(eachConstructor));
            reported = true;
        }

        return reported;
    }


    private static bool TryHandleNormalizeMethod(
        string? methodName, 
        MethodDeclarationSyntax mds,
        SourceProductionContext context, 
        VogenConfiguration config, 
        VoTarget target)
    {
        if (StringComparer.OrdinalIgnoreCase.Compare(methodName, "normalizeinput") != 0)
        {
            return false;
        }

        if (!IsMethodStatic(mds))
        {
            context.ReportDiagnostic(DiagnosticsCatalogue.NormalizeInputMethodMustBeStatic(mds));
            return false;
        }

        if (mds.ParameterList.Parameters.Count != 1)
        {
            context.ReportDiagnostic(DiagnosticsCatalogue.NormalizeInputMethodTakeOneParameterOfUnderlyingType(mds));
            return false;
        }

        if (!AreSameType(mds.ParameterList.Parameters[0].Type, config.UnderlyingType, target.SemanticModel))
        {
            context.ReportDiagnostic(DiagnosticsCatalogue.NormalizeInputMethodTakeOneParameterOfUnderlyingType(mds));
            return false;
        }

        if (!AreSameType(mds.ReturnType, config.UnderlyingType, target.SemanticModel))
        {
            context.ReportDiagnostic(DiagnosticsCatalogue.NormalizeInputMethodMustReturnUnderlyingType(mds));
            return false;
        }

        return true;
    }

    private static bool TryHandleValidateMethod(string? methodName,
        MethodDeclarationSyntax mds,
        SourceProductionContext context,
        Compilation compilation)
    {
        if (StringComparer.OrdinalIgnoreCase.Compare(methodName, "validate") != 0)
        {
            return false;
        }

        if (!IsMethodStatic(mds))
        {
            context.ReportDiagnostic(DiagnosticsCatalogue.ValidationMustBeStatic(mds));
            return false;
        }

        SemanticModel model = compilation.GetSemanticModel(mds.SyntaxTree);

        IMethodSymbol? method = model.GetDeclaredSymbol(mds);
        if (method is null)
        {
            return false;
        }
        
        if(method.ReturnType is INamedTypeSymbol s && s.EscapedFullName() != "Vogen.Validation")
        {
            context.ReportDiagnostic(DiagnosticsCatalogue.ValidationMustReturnValidationType(mds));
            return false;
        }

        return true;
    }

    private static bool AreSameType(
        TypeSyntax? typeSyntax,
        INamedTypeSymbol? expectedType,
        SemanticModel targetSemanticModel)
    {
        INamedTypeSymbol? fptSymbol = targetSemanticModel.GetSymbolInfo(typeSyntax!).Symbol as INamedTypeSymbol;
        return SymbolEqualityComparer.Default.Equals(fptSymbol, expectedType);
    }

    private static bool IsMethodStatic(MethodDeclarationSyntax mds) => mds.DescendantTokens().Any(t => t.IsKind(SyntaxKind.StaticKeyword));

    private static IEnumerable<InstanceProperties> TryBuildInstanceProperties(
        ImmutableArray<AttributeData> attributes,
        INamedTypeSymbol voClass,
        SourceProductionContext context,
        INamedTypeSymbol underlyingType,
        VogenKnownSymbols knownSymbols)
    {
        IEnumerable<AttributeData> matchingAttributes =
            attributes.Where(a => a.AttributeClass?.EscapedFullName() is "Vogen.InstanceAttribute");

        var props = BuildInstanceProperties.Build(matchingAttributes, context, voClass, underlyingType, knownSymbols);
        
        return props.Where(a => a is not null)!;
    }
}