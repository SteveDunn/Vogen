using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Vogen.Diagnostics;

namespace Vogen.Rules;

/// <summary>
/// An analyzer that reports when a field or property whose type is a Vogen Value Object is non-nullable,
/// not marked <c>required</c>, not annotated with <see cref="MayBeUninitializedAttribute"/>, and is not
/// initialized inline or in every constructor — which can lead to uninitialized Value Object instances
/// at runtime.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class DoNotUseUninitializedMembersAnalyzer : DiagnosticAnalyzer
{
    // ReSharper disable once ArrangeObjectCreationWhenTypeEvident - current bug in Roslyn analyzer means it
    // won't find this and will report:
    // "error RS2002: Rule 'XYZ123' is part of the next unshipped analyzer release, but is not a supported diagnostic for any analyzer"
    private static readonly DiagnosticDescriptor _rule = new DiagnosticDescriptor(
        RuleIdentifiers.PropertyOfValueObjectShouldBeInitialized,
        "Value Object member should be initialized",
        "Member '{0}' of Value Object type '{1}' is not nullable, not required, and is not initialized - this may result in an uninitialized Value Object at runtime",
        RuleCategories.Usage,
        DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description:
        "A field or property whose type is a Value Object is not nullable, not marked 'required', and is not " +
        "initialized inline or in all constructors. Creating an instance of the containing type without " +
        "initializing this member will produce an invalid (uninitialized) Value Object. Make the member nullable, " +
        "add the 'required' modifier, initialize it inline or in every constructor, or decorate it with [MayBeUninitialized].");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(_rule);

    public override void Initialize(AnalysisContext context)
    {
        // Use Analyze | ReportDiagnostics so that user code inside Blazor/Razor-generated C# files is
        // also checked. Non-Razor generated files are filtered out via VoFilter.IsInCodeThatShouldNotBeAnalyzed.
        context.ConfigureGeneratedCodeAnalysis(
            GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(OnCompilationStart);
    }

    private static void OnCompilationStart(CompilationStartAnalysisContext context)
    {
        var vogenTargetCache = new ConcurrentDictionary<INamedTypeSymbol, bool>(SymbolEqualityComparer.Default);
        var mayBeUninitializedAttribute =
            context.Compilation.GetTypeByMetadataName("Vogen.MayBeUninitializedAttribute");
        var setsUninitializedMembersAttribute =
            context.Compilation.GetTypeByMetadataName("Vogen.SetsUninitializedMembersAttribute");

        context.RegisterSymbolStartAction(
            symbolStartContext => OnNamedTypeStart(
                symbolStartContext,
                vogenTargetCache,
                mayBeUninitializedAttribute,
                setsUninitializedMembersAttribute),
            SymbolKind.NamedType);
    }

    private static void OnNamedTypeStart(
        SymbolStartAnalysisContext context,
        ConcurrentDictionary<INamedTypeSymbol, bool> vogenTargetCache,
        INamedTypeSymbol? mayBeUninitializedAttribute,
        INamedTypeSymbol? setsUninitializedMembersAttribute)
    {
        if (context.Symbol is not INamedTypeSymbol namedType)
        {
            return;
        }

        if (namedType.TypeKind is not (TypeKind.Class or TypeKind.Struct or TypeKind.Interface))
        {
            return;
        }

        // Skip Value Objects themselves — avoid flagging VO internals.
        if (IsVogenValueObject(namedType, vogenTargetCache))
        {
            return;
        }

        // Fast bail-out: only register per-type actions if this type actually declares a non-nullable VO member.
        if (!HasAnyPotentialValueObjectMember(namedType, vogenTargetCache))
        {
            return;
        }

        var candidateMembers = new ConcurrentBag<CandidateMember>();
        var constructorSummaries = new ConcurrentDictionary<IMethodSymbol, ConstructorSummary>(SymbolEqualityComparer.Default);
        var fieldToWrappingProperties = new ConcurrentDictionary<IFieldSymbol, ConcurrentBag<IPropertySymbol>>(SymbolEqualityComparer.Default);
        var mayBeUninitializedBackingFields = new ConcurrentDictionary<IFieldSymbol, byte>(SymbolEqualityComparer.Default);

        context.RegisterSyntaxNodeAction(
            ctx => CollectPropertyCandidate(
                ctx,
                namedType,
                vogenTargetCache,
                mayBeUninitializedAttribute,
                candidateMembers),
            SyntaxKind.PropertyDeclaration);

        context.RegisterSyntaxNodeAction(
            ctx => CollectFieldCandidates(
                ctx,
                namedType,
                vogenTargetCache,
                mayBeUninitializedAttribute,
                candidateMembers),
            SyntaxKind.FieldDeclaration);

        context.RegisterOperationBlockAction(
            ctx => AnalyzeOperationBlock(
                ctx,
                namedType,
                vogenTargetCache,
                mayBeUninitializedAttribute,
                constructorSummaries,
                fieldToWrappingProperties,
                mayBeUninitializedBackingFields));

        context.RegisterSymbolEndAction(
            ctx => ReportUninitializedMembers(
                ctx,
                namedType,
                candidateMembers,
                constructorSummaries,
                fieldToWrappingProperties,
                mayBeUninitializedBackingFields,
                mayBeUninitializedAttribute,
                setsUninitializedMembersAttribute));
    }

    private static bool HasAnyPotentialValueObjectMember(
        INamedTypeSymbol namedType,
        ConcurrentDictionary<INamedTypeSymbol, bool> vogenTargetCache)
    {
        foreach (var member in namedType.GetMembers())
        {
            switch (member)
            {
                case IPropertySymbol property
                    when !property.IsRequired &&
                         !property.IsIndexer &&
                         !property.IsAbstract &&
                         !property.IsExtern &&
                         TryGetNonNullableValueObjectType(property.Type, property.NullableAnnotation, vogenTargetCache, out _):
                    return true;

                case IFieldSymbol field
                    when !field.IsRequired &&
                         !field.IsConst &&
                         !field.IsImplicitlyDeclared &&
                         TryGetNonNullableValueObjectType(field.Type, field.NullableAnnotation, vogenTargetCache, out _):
                    return true;
            }
        }

        return false;
    }

    private sealed class CandidateMember
    {
        public CandidateMember(ISymbol memberSymbol, string memberTypeName, Location location)
        {
            MemberSymbol = memberSymbol;
            MemberTypeName = memberTypeName;
            Location = location;
        }

        public ISymbol MemberSymbol { get; }
        public string MemberTypeName { get; }
        public Location Location { get; }
    }

    private sealed class ConstructorSummary
    {
        public ConstructorSummary(
            ImmutableHashSet<ISymbol> assignedMembers,
            bool alwaysThrows,
            IMethodSymbol? chainedConstructor)
        {
            AssignedMembers = assignedMembers;
            AlwaysThrows = alwaysThrows;
            ChainedConstructor = chainedConstructor;
        }

        public ImmutableHashSet<ISymbol> AssignedMembers { get; }
        public bool AlwaysThrows { get; }
        public IMethodSymbol? ChainedConstructor { get; }
    }

    private static void CollectPropertyCandidate(
        SyntaxNodeAnalysisContext ctx,
        INamedTypeSymbol owningType,
        ConcurrentDictionary<INamedTypeSymbol, bool> vogenTargetCache,
        INamedTypeSymbol? mayBeUninitializedAttribute,
        ConcurrentBag<CandidateMember> candidateMembers)
    {
        if (VoFilter.IsInCodeThatShouldNotBeAnalyzed(ctx.Node))
        {
            return;
        }

        var propertyDeclarationSyntax = (PropertyDeclarationSyntax) ctx.Node;

        // Properties with an explicit initializer or expression body cannot be left uninitialized.
        if (propertyDeclarationSyntax.Initializer is not null ||
            propertyDeclarationSyntax.ExpressionBody is not null ||
            propertyDeclarationSyntax.AccessorList is null)
        {
            return;
        }

        // Fast syntax checks before hitting the semantic model.
        if (propertyDeclarationSyntax.Modifiers.Any(SyntaxKind.RequiredKeyword) ||
            propertyDeclarationSyntax.Modifiers.Any(SyntaxKind.AbstractKeyword) ||
            propertyDeclarationSyntax.Modifiers.Any(SyntaxKind.ExternKeyword) ||
            propertyDeclarationSyntax.Type is NullableTypeSyntax)
        {
            return;
        }

        // Skip partial property defining declarations (C# 13+); the implementing part defines any storage.
        if (propertyDeclarationSyntax.Modifiers.Any(SyntaxKind.PartialKeyword) &&
            HasOnlySemicolonAccessors(propertyDeclarationSyntax))
        {
            return;
        }

        if (ctx.SemanticModel.GetDeclaredSymbol(propertyDeclarationSyntax, ctx.CancellationToken) is not IPropertySymbol property)
        {
            return;
        }

        // Ignore members belonging to nested types; each nested type has its own SymbolStartAction.
        if (!SymbolEqualityComparer.Default.Equals(property.ContainingType, owningType))
        {
            return;
        }

        if (property.IsRequired || property.IsIndexer || property.IsAbstract || property.IsExtern)
        {
            return;
        }

        if (!TryGetNonNullableValueObjectType(property.Type, property.NullableAnnotation, vogenTargetCache, out var memberTypeSymbol))
        {
            return;
        }

        // Only properties with a compiler-generated backing field (auto-properties and C# 14 field-backed
        // properties) hold their own storage. Computed, forwarding, and manual-backing-field properties
        // do not have their own uninitialized storage (any manual backing field is analyzed separately).
        if (!HasCompilerGeneratedBackingField(property, owningType))
        {
            return;
        }

        if (IsAnnotatedWithMayBeUninitialized(property, mayBeUninitializedAttribute))
        {
            return;
        }

        var location = property.Locations.FirstOrDefault() ?? propertyDeclarationSyntax.Identifier.GetLocation();
        candidateMembers.Add(new CandidateMember(property, memberTypeSymbol.Name, location));
    }

    private static void CollectFieldCandidates(
        SyntaxNodeAnalysisContext ctx,
        INamedTypeSymbol owningType,
        ConcurrentDictionary<INamedTypeSymbol, bool> vogenTargetCache,
        INamedTypeSymbol? mayBeUninitializedAttribute,
        ConcurrentBag<CandidateMember> candidateMembers)
    {
        if (VoFilter.IsInCodeThatShouldNotBeAnalyzed(ctx.Node))
        {
            return;
        }

        var fieldDeclarationSyntax = (FieldDeclarationSyntax) ctx.Node;

        // Fast syntax checks shared by all declarators in this field declaration.
        if (fieldDeclarationSyntax.Modifiers.Any(SyntaxKind.ConstKeyword) ||
            fieldDeclarationSyntax.Modifiers.Any(SyntaxKind.RequiredKeyword) ||
            fieldDeclarationSyntax.Declaration.Type is NullableTypeSyntax)
        {
            return;
        }

        foreach (var variableDeclarator in fieldDeclarationSyntax.Declaration.Variables)
        {
            // Fields with an inline initializer are safe.
            if (variableDeclarator.Initializer is not null)
            {
                continue;
            }

            if (ctx.SemanticModel.GetDeclaredSymbol(variableDeclarator, ctx.CancellationToken) is not IFieldSymbol field)
            {
                continue;
            }

            // Ignore members belonging to nested types; each nested type has its own SymbolStartAction.
            if (!SymbolEqualityComparer.Default.Equals(field.ContainingType, owningType))
            {
                continue;
            }

            if (field.IsRequired || field.IsConst || field.IsImplicitlyDeclared)
            {
                continue;
            }

            if (!TryGetNonNullableValueObjectType(field.Type, field.NullableAnnotation, vogenTargetCache, out var memberTypeSymbol))
            {
                continue;
            }

            if (HasAttribute(field, mayBeUninitializedAttribute))
            {
                continue;
            }

            var location = field.Locations.FirstOrDefault() ?? variableDeclarator.Identifier.GetLocation();
            candidateMembers.Add(new CandidateMember(field, memberTypeSymbol.Name, location));
        }
    }

    private static void AnalyzeOperationBlock(
        OperationBlockAnalysisContext ctx,
        INamedTypeSymbol owningType,
        ConcurrentDictionary<INamedTypeSymbol, bool> vogenTargetCache,
        INamedTypeSymbol? mayBeUninitializedAttribute,
        ConcurrentDictionary<IMethodSymbol, ConstructorSummary> constructorSummaries,
        ConcurrentDictionary<IFieldSymbol, ConcurrentBag<IPropertySymbol>> fieldToWrappingProperties,
        ConcurrentDictionary<IFieldSymbol, byte> mayBeUninitializedBackingFields)
    {
        if (ctx.OwningSymbol is not IMethodSymbol methodSymbol)
        {
            return;
        }

        // Ignore operations belonging to nested types; each nested type has its own SymbolStartAction.
        if (!SymbolEqualityComparer.Default.Equals(methodSymbol.ContainingType, owningType))
        {
            return;
        }

        if (methodSymbol.MethodKind is MethodKind.Constructor or MethodKind.StaticConstructor)
        {
            bool isStaticConstructor = methodSymbol.MethodKind == MethodKind.StaticConstructor;
            IMethodSymbol? chainedConstructor = null;
            var overallFlow = FlowState.Empty;
            bool hasBody = false;

            foreach (var operationBlock in ctx.OperationBlocks)
            {
                if (operationBlock is IConstructorBodyOperation ctorBody)
                {
                    chainedConstructor ??= ExtractChainedConstructor(ctorBody.Initializer);
                    var body = ctorBody.BlockBody ?? ctorBody.ExpressionBody;
                    if (body is not null)
                    {
                        hasBody = true;
                        overallFlow = AnalyzeOperation(body, isStaticConstructor);
                    }
                }
                else if (ExtractChainedConstructor(operationBlock) is { } target)
                {
                    chainedConstructor ??= target;
                }
                else if (operationBlock is IBlockOperation block)
                {
                    hasBody = true;
                    overallFlow = AnalyzeOperation(block, isStaticConstructor);
                }
            }

            var assignedMembers = ImmutableHashSet<ISymbol>.Empty.WithComparer(SymbolEqualityComparer.Default);
            bool alwaysThrows = false;

            if (hasBody)
            {
                var definite = overallFlow.GetDefinitelyAssignedOnNormalExit();
                if (definite is null)
                {
                    alwaysThrows = true;
                }
                else
                {
                    assignedMembers = definite;
                }
            }

            constructorSummaries[methodSymbol] = new ConstructorSummary(assignedMembers, alwaysThrows, chainedConstructor);
            return;
        }

        if (methodSymbol.MethodKind == MethodKind.PropertySet &&
            methodSymbol.AssociatedSymbol is IPropertySymbol setterProperty)
        {
            if (setterProperty.Type is not INamedTypeSymbol propType ||
                !IsVogenValueObject(propType, vogenTargetCache))
            {
                return;
            }

            foreach (var operationBlock in ctx.OperationBlocks)
            {
                var body = operationBlock switch
                {
                    IMethodBodyOperation methodBody => methodBody.BlockBody ?? methodBody.ExpressionBody,
                    IBlockOperation block => block,
                    _ => null
                };

                if (body is null)
                {
                    continue;
                }

                var flow = AnalyzeOperation(body, setterProperty.IsStatic);
                var assigned = flow.GetDefinitelyAssignedOnNormalExit();
                if (assigned is null)
                {
                    continue;
                }

                foreach (var assignedSymbol in assigned)
                {
                    if (assignedSymbol is IFieldSymbol backingField &&
                        !backingField.IsImplicitlyDeclared &&
                        SymbolEqualityComparer.Default.Equals(backingField.ContainingType, owningType))
                    {
                        var bag = fieldToWrappingProperties.GetOrAdd(backingField, _ => new ConcurrentBag<IPropertySymbol>());
                        bag.Add(setterProperty);
                    }
                }
            }

            return;
        }

        if (methodSymbol.MethodKind == MethodKind.PropertyGet &&
            methodSymbol.AssociatedSymbol is IPropertySymbol getterProperty &&
            mayBeUninitializedAttribute is not null &&
            IsAnnotatedWithMayBeUninitialized(getterProperty, mayBeUninitializedAttribute))
        {
            foreach (var operationBlock in ctx.OperationBlocks)
            {
                foreach (var descendant in operationBlock.DescendantsAndSelf())
                {
                    if (descendant is IFieldReferenceOperation fieldRef &&
                        !fieldRef.Field.IsImplicitlyDeclared &&
                        IsTargetInstanceValid(fieldRef.Instance, getterProperty.IsStatic) &&
                        SymbolEqualityComparer.Default.Equals(fieldRef.Field.ContainingType, owningType))
                    {
                        mayBeUninitializedBackingFields.TryAdd(fieldRef.Field, 0);
                    }
                }
            }
        }
    }

    private static IMethodSymbol? ExtractChainedConstructor(IOperation? operation)
    {
        if (operation is null)
        {
            return null;
        }

        if (operation is IExpressionStatementOperation exprStmt)
        {
            operation = exprStmt.Operation;
        }

        if (operation is IInvocationOperation { TargetMethod: { MethodKind: MethodKind.Constructor } target })
        {
            return target;
        }

        return null;
    }

    private static void ReportUninitializedMembers(
        SymbolAnalysisContext ctx,
        INamedTypeSymbol owningType,
        ConcurrentBag<CandidateMember> candidateMembers,
        ConcurrentDictionary<IMethodSymbol, ConstructorSummary> constructorSummaries,
        ConcurrentDictionary<IFieldSymbol, ConcurrentBag<IPropertySymbol>> fieldToWrappingProperties,
        ConcurrentDictionary<IFieldSymbol, byte> mayBeUninitializedBackingFields,
        INamedTypeSymbol? mayBeUninitializedAttribute,
        INamedTypeSymbol? setsUninitializedMembersAttribute)
    {
        foreach (var candidate in candidateMembers)
        {
            List<IPropertySymbol>? wrappingProperties = null;

            if (candidate.MemberSymbol is IFieldSymbol field)
            {
                if (mayBeUninitializedBackingFields.ContainsKey(field))
                {
                    continue;
                }

                if (fieldToWrappingProperties.TryGetValue(field, out var propBag))
                {
                    wrappingProperties = propBag.ToList();

                    if (wrappingProperties.Any(p =>
                            p.IsRequired || IsAnnotatedWithMayBeUninitialized(p, mayBeUninitializedAttribute)))
                    {
                        continue;
                    }
                }
            }

            if (IsMemberSafelyInitialized(
                    owningType,
                    candidate.MemberSymbol,
                    wrappingProperties,
                    constructorSummaries,
                    setsUninitializedMembersAttribute))
            {
                continue;
            }

            ctx.ReportDiagnostic(
                Diagnostic.Create(
                    _rule,
                    candidate.Location,
                    candidate.MemberSymbol.Name,
                    candidate.MemberTypeName));
        }
    }

    private static bool IsMemberSafelyInitialized(
        INamedTypeSymbol containingType,
        ISymbol member,
        List<IPropertySymbol>? wrappingProperties,
        ConcurrentDictionary<IMethodSymbol, ConstructorSummary> constructorSummaries,
        INamedTypeSymbol? setsUninitializedMembersAttribute)
    {
        if (member.IsStatic)
        {
            var staticConstructors = containingType.StaticConstructors;
            if (staticConstructors.IsDefaultOrEmpty)
            {
                return false;
            }

            var staticVisited = new Dictionary<IMethodSymbol, bool>(SymbolEqualityComparer.Default);
            foreach (var ctor in staticConstructors)
            {
                if (!ConstructorAssignsMember(
                        ctor,
                        member,
                        wrappingProperties,
                        constructorSummaries,
                        setsUninitializedMembersAttribute,
                        staticVisited))
                {
                    return false;
                }
            }

            return true;
        }

        var constructors = containingType.InstanceConstructors;
        if (constructors.IsDefaultOrEmpty)
        {
            return false;
        }

        var visited = new Dictionary<IMethodSymbol, bool>(SymbolEqualityComparer.Default);
        bool hasAnyRelevantConstructor = false;

        foreach (var ctor in constructors)
        {
            // Synthesized record copy constructors (`protected R(R original)`) copy all fields and
            // auto-properties from the original instance, so they do not leave members uninitialized.
            if (IsSynthesizedRecordCopyConstructor(ctor, containingType))
            {
                continue;
            }

            hasAnyRelevantConstructor = true;

            if (!ConstructorAssignsMember(
                    ctor,
                    member,
                    wrappingProperties,
                    constructorSummaries,
                    setsUninitializedMembersAttribute,
                    visited))
            {
                return false;
            }
        }

        return hasAnyRelevantConstructor;
    }

    private static bool IsSynthesizedRecordCopyConstructor(IMethodSymbol ctor, INamedTypeSymbol containingType) =>
        ctor.IsImplicitlyDeclared &&
        containingType.IsRecord &&
        ctor.Parameters.Length == 1 &&
        SymbolEqualityComparer.Default.Equals(ctor.Parameters[0].Type, containingType);

    private static bool ConstructorAssignsMember(
        IMethodSymbol constructor,
        ISymbol member,
        List<IPropertySymbol>? wrappingProperties,
        ConcurrentDictionary<IMethodSymbol, ConstructorSummary> constructorSummaries,
        INamedTypeSymbol? setsUninitializedMembersAttribute,
        Dictionary<IMethodSymbol, bool> visited)
    {
        if (visited.TryGetValue(constructor, out var cachedResult))
        {
            return cachedResult;
        }

        // Guard against cycles in invalid user code (e.g. `C() : this(1)` / `C(int) : this()`).
        visited[constructor] = false;

        var result = ConstructorAssignsMemberCore(
            constructor,
            member,
            wrappingProperties,
            constructorSummaries,
            setsUninitializedMembersAttribute,
            visited);

        visited[constructor] = result;
        return result;
    }

    private static bool ConstructorAssignsMemberCore(
        IMethodSymbol constructor,
        ISymbol member,
        List<IPropertySymbol>? wrappingProperties,
        ConcurrentDictionary<IMethodSymbol, ConstructorSummary> constructorSummaries,
        INamedTypeSymbol? setsUninitializedMembersAttribute,
        Dictionary<IMethodSymbol, bool> visited)
    {
        // Escape hatch for constructors that initialize members via helper methods or dynamic logic.
        if (HasAttribute(constructor, setsUninitializedMembersAttribute))
        {
            return true;
        }

        if (constructorSummaries.TryGetValue(constructor, out var summary))
        {
            if (summary.AlwaysThrows)
            {
                return true;
            }

            foreach (var assignedSymbol in summary.AssignedMembers)
            {
                if (MatchesMember(assignedSymbol, member, wrappingProperties))
                {
                    return true;
                }
            }

            if (summary.ChainedConstructor is not null &&
                ConstructorAssignsMember(
                    summary.ChainedConstructor,
                    member,
                    wrappingProperties,
                    constructorSummaries,
                    setsUninitializedMembersAttribute,
                    visited))
            {
                return true;
            }

            return false;
        }

        // Fallback for `: base(...)` constructors (outside the current type's SymbolStartAction)
        // when analyzing an overriding property initialized by a base constructor.
        if (member is IPropertySymbol { OverriddenProperty: not null } overridingProperty &&
            !constructor.DeclaringSyntaxReferences.IsDefaultOrEmpty)
        {
            return BaseConstructorSyntaxAssignsProperty(constructor, overridingProperty);
        }

        return false;
    }

    private static bool BaseConstructorSyntaxAssignsProperty(
        IMethodSymbol baseConstructor,
        IPropertySymbol overridingProperty)
    {
        var propertyName = overridingProperty.Name;

        foreach (var syntaxRef in baseConstructor.DeclaringSyntaxReferences)
        {
            if (syntaxRef.GetSyntax() is not ConstructorDeclarationSyntax ctorSyntax)
            {
                continue;
            }

            SyntaxNode? body = (SyntaxNode?) ctorSyntax.Body ?? ctorSyntax.ExpressionBody;
            if (body is null)
            {
                continue;
            }

            foreach (var assignment in body.DescendantNodes(n => n is not AnonymousFunctionExpressionSyntax and not LocalFunctionStatementSyntax)
                         .OfType<AssignmentExpressionSyntax>())
            {
                if (assignment.Left is IdentifierNameSyntax id && id.Identifier.ValueText == propertyName)
                {
                    return true;
                }

                if (assignment.Left is MemberAccessExpressionSyntax
                    {
                        Expression: ThisExpressionSyntax,
                        Name: IdentifierNameSyntax memberId
                    } && memberId.Identifier.ValueText == propertyName)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool HasOnlySemicolonAccessors(PropertyDeclarationSyntax propertyDeclarationSyntax)
    {
        if (propertyDeclarationSyntax.AccessorList is null)
        {
            return false;
        }

        foreach (var accessor in propertyDeclarationSyntax.AccessorList.Accessors)
        {
            if (accessor.Body is not null || accessor.ExpressionBody is not null)
            {
                return false;
            }
        }

        return true;
    }

    private static bool HasCompilerGeneratedBackingField(IPropertySymbol property, INamedTypeSymbol containingType)
    {
        foreach (var member in containingType.GetMembers())
        {
            if (member is IFieldSymbol { IsImplicitlyDeclared: true } field &&
                SymbolEqualityComparer.Default.Equals(field.AssociatedSymbol, property))
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryGetNonNullableValueObjectType(
        ITypeSymbol memberType,
        NullableAnnotation nullableAnnotation,
        ConcurrentDictionary<INamedTypeSymbol, bool> vogenTargetCache,
        out INamedTypeSymbol namedMemberType)
    {
        namedMemberType = null!;

        if (nullableAnnotation == NullableAnnotation.Annotated)
        {
            return false;
        }

        if (memberType is not INamedTypeSymbol namedType)
        {
            return false;
        }

        // Skip Nullable<T> (e.g. MyVo? or System.Nullable<MyVo> for struct value objects).
        if (namedType.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
        {
            return false;
        }

        if (!IsVogenValueObject(namedType, vogenTargetCache))
        {
            return false;
        }

        namedMemberType = namedType;
        return true;
    }

    private static bool IsVogenValueObject(
        INamedTypeSymbol typeSymbol,
        ConcurrentDictionary<INamedTypeSymbol, bool> vogenTargetCache) =>
        vogenTargetCache.GetOrAdd(typeSymbol, VoFilter.IsTarget);

    private static bool HasAttribute(ISymbol symbol, INamedTypeSymbol? attributeType)
    {
        if (attributeType is null)
        {
            return false;
        }

        foreach (var attribute in symbol.GetAttributes())
        {
            if (SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, attributeType))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsAnnotatedWithMayBeUninitialized(
        ISymbol memberSymbol,
        INamedTypeSymbol? mayBeUninitializedAttribute)
    {
        if (mayBeUninitializedAttribute is null)
        {
            return false;
        }

        if (HasAttribute(memberSymbol, mayBeUninitializedAttribute))
        {
            return true;
        }

        if (memberSymbol is not IPropertySymbol propertySymbol)
        {
            return false;
        }

        if (propertySymbol.OverriddenProperty is not null &&
            IsAnnotatedWithMayBeUninitialized(propertySymbol.OverriddenProperty, mayBeUninitializedAttribute))
        {
            return true;
        }

        var containingType = propertySymbol.ContainingType;
        if (containingType is null)
        {
            return false;
        }

        foreach (var iface in containingType.AllInterfaces)
        {
            foreach (var interfaceMember in iface.GetMembers())
            {
                if (interfaceMember is not IPropertySymbol interfaceProperty)
                {
                    continue;
                }

                if (!HasAttribute(interfaceProperty, mayBeUninitializedAttribute))
                {
                    continue;
                }

                var implementation = containingType.FindImplementationForInterfaceMember(interfaceProperty);
                if (SymbolEqualityComparer.Default.Equals(implementation, propertySymbol))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private readonly struct FlowState
    {
        private static readonly ImmutableHashSet<ISymbol> _emptySet =
            ImmutableHashSet<ISymbol>.Empty.WithComparer(SymbolEqualityComparer.Default);

        public static readonly FlowState Empty = new(_emptySet, null);
        public static readonly FlowState Throw = new(null, null);
        public static readonly FlowState Return = new(null, _emptySet);

        /// <summary>
        /// Members definitely assigned on all paths that fall through the end of the operation,
        /// or <c>null</c> if the end of the operation is unreachable (always throws or returns).
        /// </summary>
        public ImmutableHashSet<ISymbol>? FallThrough { get; }

        /// <summary>
        /// Members definitely assigned at every <c>return</c> statement encountered within the operation,
        /// or <c>null</c> if no <c>return</c> statement is reachable within the operation.
        /// </summary>
        public ImmutableHashSet<ISymbol>? EarlyReturn { get; }

        public FlowState(ImmutableHashSet<ISymbol>? fallThrough, ImmutableHashSet<ISymbol>? earlyReturn)
        {
            FallThrough = fallThrough;
            EarlyReturn = earlyReturn;
        }

        public static FlowState Assigned(IEnumerable<ISymbol> symbols) =>
            new(_emptySet.Union(symbols), null);

        public static FlowState Sequence(FlowState first, FlowState second)
        {
            if (first.FallThrough is null)
            {
                return first;
            }

            var secondEarly = second.EarlyReturn is null
                ? null
                : first.FallThrough.Union(second.EarlyReturn);

            var combinedEarly = IntersectNullable(first.EarlyReturn, secondEarly);

            var combinedFall = second.FallThrough is null
                ? null
                : first.FallThrough.Union(second.FallThrough);

            return new FlowState(combinedFall, combinedEarly);
        }

        public static FlowState Branch(FlowState first, FlowState second) =>
            new(
                IntersectNullable(first.FallThrough, second.FallThrough),
                IntersectNullable(first.EarlyReturn, second.EarlyReturn));

        public static FlowState WithFinally(FlowState tryAndCatches, FlowState finallyFlow)
        {
            if (finallyFlow.FallThrough is null)
            {
                // `finally` always throws (C# forbids `return` inside `finally`).
                return Throw;
            }

            var fall = tryAndCatches.FallThrough is null
                ? null
                : tryAndCatches.FallThrough.Union(finallyFlow.FallThrough);

            var early = tryAndCatches.EarlyReturn is null
                ? null
                : tryAndCatches.EarlyReturn.Union(finallyFlow.FallThrough);

            return new FlowState(fall, early);
        }

        /// <summary>
        /// Returns the set of members definitely assigned on all normal exits (falling off the end
        /// or executing <c>return</c>), or <c>null</c> if the operation always throws.
        /// </summary>
        public ImmutableHashSet<ISymbol>? GetDefinitelyAssignedOnNormalExit() =>
            IntersectNullable(FallThrough, EarlyReturn);

        private static ImmutableHashSet<ISymbol>? IntersectNullable(
            ImmutableHashSet<ISymbol>? left,
            ImmutableHashSet<ISymbol>? right)
        {
            if (left is null)
            {
                return right;
            }

            if (right is null)
            {
                return left;
            }

            return left.Intersect(right);
        }
    }

    private static FlowState AnalyzeOperation(IOperation? operation, bool isStaticContext)
    {
        if (operation is null)
        {
            return FlowState.Empty;
        }

        switch (operation)
        {
            // Never treat assignments inside lambdas or local functions as executing during construction.
            case IAnonymousFunctionOperation:
            case ILocalFunctionOperation:
                return FlowState.Empty;

            case IBlockOperation block:
                return AnalyzeSequence(block.Operations, isStaticContext);

            case IExpressionStatementOperation exprStmt:
                return AnalyzeOperation(exprStmt.Operation, isStaticContext);

            case IThrowOperation:
                return FlowState.Throw;

            case IReturnOperation returnOp:
                return returnOp.ReturnedValue is not null
                    ? FlowState.Sequence(AnalyzeOperation(returnOp.ReturnedValue, isStaticContext), FlowState.Return)
                    : FlowState.Return;

            case IAssignmentOperation assignment:
            {
                var valueFlow = AnalyzeOperation(assignment.Value, isStaticContext);
                if (valueFlow.FallThrough is null)
                {
                    return valueFlow;
                }

                var targets = CollectAssignedTargetSymbols(assignment.Target, isStaticContext);
                if (targets is null || targets.Count == 0)
                {
                    return valueFlow;
                }

                return FlowState.Sequence(valueFlow, FlowState.Assigned(targets));
            }

            case IConditionalOperation conditional:
            {
                var condFlow = AnalyzeOperation(conditional.Condition, isStaticContext);
                var whenTrue = AnalyzeOperation(conditional.WhenTrue, isStaticContext);
                var whenFalse = AnalyzeOperation(conditional.WhenFalse, isStaticContext);
                return FlowState.Sequence(condFlow, FlowState.Branch(whenTrue, whenFalse));
            }

            case ISwitchOperation switchOp:
                return AnalyzeSwitchOperation(switchOp, isStaticContext);

            case ITryOperation tryOp:
                return AnalyzeTryOperation(tryOp, isStaticContext);

            case IUsingOperation usingOp:
                return FlowState.Sequence(
                    AnalyzeOperation(usingOp.Resources, isStaticContext),
                    AnalyzeOperation(usingOp.Body, isStaticContext));

            case IUsingDeclarationOperation usingDecl:
                return AnalyzeOperation(usingDecl.DeclarationGroup, isStaticContext);

            case ILockOperation lockOp:
                return FlowState.Sequence(
                    AnalyzeOperation(lockOp.LockedValue, isStaticContext),
                    AnalyzeOperation(lockOp.Body, isStaticContext));

            case IVariableDeclarationGroupOperation declGroup:
                return AnalyzeSequence(declGroup.Declarations, isStaticContext);

            case IVariableDeclarationOperation decl:
            {
                var state = AnalyzeOperation(decl.Initializer, isStaticContext);
                return FlowState.Sequence(state, AnalyzeSequence(decl.Declarators, isStaticContext));
            }

            case IVariableDeclaratorOperation declarator:
                return AnalyzeOperation(declarator.Initializer, isStaticContext);

            case IVariableInitializerOperation initializer:
                return AnalyzeOperation(initializer.Value, isStaticContext);

            case IInvocationOperation invocation:
                return FlowState.Sequence(
                    AnalyzeOperation(invocation.Instance, isStaticContext),
                    AnalyzeArguments(invocation.Arguments, isStaticContext));

            case IObjectCreationOperation creation:
                return FlowState.Sequence(
                    AnalyzeArguments(creation.Arguments, isStaticContext),
                    AnalyzeOperation(creation.Initializer, isStaticContext));

            case IBinaryOperation binary:
            {
                var left = AnalyzeOperation(binary.LeftOperand, isStaticContext);
                if (binary.OperatorKind is BinaryOperatorKind.ConditionalAnd or BinaryOperatorKind.ConditionalOr)
                {
                    return left;
                }

                return FlowState.Sequence(left, AnalyzeOperation(binary.RightOperand, isStaticContext));
            }

            case ICoalesceOperation coalesce:
                return AnalyzeOperation(coalesce.Value, isStaticContext);

            case IConversionOperation conversion:
                return AnalyzeOperation(conversion.Operand, isStaticContext);

            case IParenthesizedOperation parenthesized:
                return AnalyzeOperation(parenthesized.Operand, isStaticContext);

            case ILabeledOperation labeled:
                return AnalyzeOperation(labeled.Operation, isStaticContext);

            default:
                return FlowState.Empty;
        }
    }

    private static FlowState AnalyzeSequence<TOperation>(
        ImmutableArray<TOperation> operations,
        bool isStaticContext)
        where TOperation : IOperation
    {
        var current = FlowState.Empty;
        foreach (var op in operations)
        {
            if (current.FallThrough is null)
            {
                break;
            }

            current = FlowState.Sequence(current, AnalyzeOperation(op, isStaticContext));
        }

        return current;
    }

    private static FlowState AnalyzeArguments(
        ImmutableArray<IArgumentOperation> arguments,
        bool isStaticContext)
    {
        var current = FlowState.Empty;
        foreach (var argument in arguments)
        {
            if (current.FallThrough is null)
            {
                break;
            }

            if (argument.Parameter?.RefKind == RefKind.Out)
            {
                var targets = CollectAssignedTargetSymbols(argument.Value, isStaticContext);
                if (targets is not null && targets.Count > 0)
                {
                    current = FlowState.Sequence(current, FlowState.Assigned(targets));
                    continue;
                }
            }

            current = FlowState.Sequence(current, AnalyzeOperation(argument.Value, isStaticContext));
        }

        return current;
    }

    private static FlowState AnalyzeSwitchOperation(ISwitchOperation switchOp, bool isStaticContext)
    {
        var valueFlow = AnalyzeOperation(switchOp.Value, isStaticContext);
        if (switchOp.Cases.IsDefaultOrEmpty)
        {
            return valueFlow;
        }

        bool hasDefaultCase = false;
        FlowState? combined = null;

        foreach (var switchCase in switchOp.Cases)
        {
            if (switchCase.Clauses.Any(c =>
                    c is IDefaultCaseClauseOperation ||
                    c is IPatternCaseClauseOperation { Pattern: IDiscardPatternOperation, Guard: null }))
            {
                hasDefaultCase = true;
            }

            var caseFlow = AnalyzeSequence(switchCase.Body, isStaticContext);
            combined = combined.HasValue
                ? FlowState.Branch(combined.Value, caseFlow)
                : caseFlow;
        }

        if (!hasDefaultCase)
        {
            combined = FlowState.Branch(combined ?? FlowState.Empty, FlowState.Empty);
        }

        return FlowState.Sequence(valueFlow, combined ?? FlowState.Empty);
    }

    private static FlowState AnalyzeTryOperation(ITryOperation tryOp, bool isStaticContext)
    {
        var state = AnalyzeOperation(tryOp.Body, isStaticContext);
        foreach (var catchClause in tryOp.Catches)
        {
            var catchFlow = AnalyzeOperation(catchClause.Handler, isStaticContext);
            state = FlowState.Branch(state, catchFlow);
        }

        if (tryOp.Finally is not null)
        {
            var finallyFlow = AnalyzeOperation(tryOp.Finally, isStaticContext);
            state = FlowState.WithFinally(state, finallyFlow);
        }

        return state;
    }

    private static List<ISymbol>? CollectAssignedTargetSymbols(IOperation target, bool isStaticContext)
    {
        List<ISymbol>? result = null;
        CollectCore(target, isStaticContext, ref result);
        return result;

        static void CollectCore(IOperation node, bool isStatic, ref List<ISymbol>? symbols)
        {
            switch (node)
            {
                case ITupleOperation tuple:
                    foreach (var element in tuple.Elements)
                    {
                        CollectCore(element, isStatic, ref symbols);
                    }

                    break;

                case IPropertyReferenceOperation propRef:
                    if (IsTargetInstanceValid(propRef.Instance, isStatic))
                    {
                        symbols ??= new List<ISymbol>(1);
                        symbols.Add(propRef.Property);
                    }

                    break;

                case IFieldReferenceOperation fieldRef:
                    if (IsTargetInstanceValid(fieldRef.Instance, isStatic))
                    {
                        symbols ??= new List<ISymbol>(1);
                        symbols.Add(fieldRef.Field);
                    }

                    break;
            }
        }
    }

    private static bool IsTargetInstanceValid(IOperation? instance, bool isStaticContext)
    {
        if (isStaticContext)
        {
            return instance is null;
        }

        return instance is IInstanceReferenceOperation
        {
            ReferenceKind: InstanceReferenceKind.ContainingTypeInstance
        };
    }

    private static bool MatchesMember(
        ISymbol targetSymbol,
        ISymbol member,
        List<IPropertySymbol>? wrappingProperties)
    {
        if (SymbolEqualityComparer.Default.Equals(targetSymbol, member))
        {
            return true;
        }

        // Handle assignments to a property that wraps a manual backing field.
        if (wrappingProperties is not null && targetSymbol is IPropertySymbol targetProperty)
        {
            foreach (var wrappingProperty in wrappingProperties)
            {
                if (SymbolEqualityComparer.Default.Equals(targetProperty, wrappingProperty) ||
                    OverridesProperty(wrappingProperty, targetProperty))
                {
                    return true;
                }
            }
        }

        // Handle assignments to a base virtual property from `: base(...)` when analyzing an overriding property.
        if (member is IPropertySymbol memberProperty && targetSymbol is IPropertySymbol assignedProperty)
        {
            if (OverridesProperty(memberProperty, assignedProperty))
            {
                return true;
            }
        }

        // Handle direct assignments to the compiler-generated backing field of an auto-property or `field`-backed property.
        if (targetSymbol is IFieldSymbol fieldSymbol &&
            fieldSymbol.AssociatedSymbol is IPropertySymbol associatedProperty &&
            SymbolEqualityComparer.Default.Equals(associatedProperty, member))
        {
            return true;
        }

        return false;
    }

    private static bool OverridesProperty(IPropertySymbol derivedProperty, IPropertySymbol baseProperty)
    {
        var current = derivedProperty.OverriddenProperty;
        while (current is not null)
        {
            if (SymbolEqualityComparer.Default.Equals(current, baseProperty))
            {
                return true;
            }

            current = current.OverriddenProperty;
        }

        return false;
    }
}
