using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Vogen.Diagnostics;

namespace Vogen.Rules.UninitializedMemberFixers;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(UninitializedMemberCodeFixProvider))]
[Shared]
public sealed class UninitializedMemberCodeFixProvider : CodeFixProvider
{
    public const string MakeRequiredEquivalenceKey =
        "Vogen.Analyzers." + RuleIdentifiers.PropertyOfValueObjectShouldBeInitialized + ".MakeRequired";

    public const string MakeNullableEquivalenceKey =
        "Vogen.Analyzers." + RuleIdentifiers.PropertyOfValueObjectShouldBeInitialized + ".MakeNullable";

    public override ImmutableArray<string> FixableDiagnosticIds =>
        // ReSharper disable once UseCollectionExpression
        ImmutableArray.Create(RuleIdentifiers.PropertyOfValueObjectShouldBeInitialized);

    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return;
        }

        var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);

        foreach (var diagnostic in context.Diagnostics)
        {
            var node = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);
            var memberDeclaration = FindMemberDeclaration(node);

            if (memberDeclaration is null)
            {
                continue;
            }

            if (CanBeMarkedRequired(memberDeclaration, node, semanticModel, context.Document.Project.ParseOptions, context.CancellationToken))
            {
                context.RegisterCodeFix(
                    CodeAction.Create(
                        title: "Mark member as 'required'",
                        createChangedDocument: ct => MakeRequiredAsync(context.Document, memberDeclaration, ct),
                        equivalenceKey: MakeRequiredEquivalenceKey),
                    diagnostic);
            }

            if (CanBeMadeNullable(memberDeclaration, node, semanticModel, context.CancellationToken))
            {
                context.RegisterCodeFix(
                    CodeAction.Create(
                        title: "Make member type nullable",
                        createChangedDocument: ct => MakeNullableAsync(context.Document, memberDeclaration, ct),
                        equivalenceKey: MakeNullableEquivalenceKey),
                    diagnostic);
            }
        }
    }

    private static MemberDeclarationSyntax? FindMemberDeclaration(SyntaxNode node)
    {
        var current = node;
        while (current is not null)
        {
            if (current is PropertyDeclarationSyntax or FieldDeclarationSyntax)
            {
                return (MemberDeclarationSyntax) current;
            }

            current = current.Parent;
        }

        return null;
    }

    private static bool CanBeMarkedRequired(
        MemberDeclarationSyntax memberDeclaration,
        SyntaxNode diagnosticNode,
        SemanticModel? semanticModel,
        ParseOptions? parseOptions,
        CancellationToken cancellationToken)
    {
        if (parseOptions is CSharpParseOptions { LanguageVersion: < LanguageVersion.CSharp11 })
        {
            return false;
        }

        var modifiers = memberDeclaration.Modifiers;
        if (modifiers.Any(SyntaxKind.RequiredKeyword) ||
            modifiers.Any(SyntaxKind.StaticKeyword) ||
            modifiers.Any(SyntaxKind.ConstKeyword))
        {
            return false;
        }

        if (memberDeclaration is FieldDeclarationSyntax && modifiers.Any(SyntaxKind.ReadOnlyKeyword))
        {
            return false;
        }

        if (memberDeclaration is PropertyDeclarationSyntax propertySyntax)
        {
            if (propertySyntax.AccessorList is null)
            {
                return false;
            }

            bool hasSetterOrInit = false;
            foreach (var accessor in propertySyntax.AccessorList.Accessors)
            {
                if (accessor.IsKind(SyntaxKind.SetAccessorDeclaration) ||
                    accessor.IsKind(SyntaxKind.InitAccessorDeclaration))
                {
                    hasSetterOrInit = true;
                    break;
                }
            }

            if (!hasSetterOrInit)
            {
                return false;
            }
        }

        if (semanticModel is null)
        {
            return true;
        }

        // `required` requires RequiredMemberAttribute to exist in the compilation (NET7+ or polyfill).
        if (semanticModel.Compilation.GetTypeByMetadataName("System.Runtime.CompilerServices.RequiredMemberAttribute") is null)
        {
            return false;
        }

        var memberSymbol = GetMemberSymbol(memberDeclaration, diagnosticNode, semanticModel, cancellationToken);
        if (memberSymbol is null)
        {
            return false;
        }

        var containingType = memberSymbol.ContainingType;
        if (containingType is null ||
            containingType.IsStatic ||
            containingType.TypeKind == TypeKind.Interface)
        {
            return false;
        }

        // Required members cannot be private and must be at least as accessible as the containing type.
        if (!IsAccessibilityValidForRequired(memberSymbol.DeclaredAccessibility, containingType.DeclaredAccessibility))
        {
            return false;
        }

        if (memberSymbol is IPropertySymbol propertySymbol)
        {
            // Cannot add `required` to an override unless the overridden property is already `required`.
            if (propertySymbol.IsOverride)
            {
                return false;
            }

            if (propertySymbol.SetMethod is null ||
                !IsAccessibilityValidForRequired(propertySymbol.SetMethod.DeclaredAccessibility, containingType.DeclaredAccessibility))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsAccessibilityValidForRequired(
        Accessibility memberAccessibility,
        Accessibility containingTypeAccessibility)
    {
        // CS9032: A required member cannot be private or private protected.
        if (memberAccessibility is Accessibility.Private or Accessibility.ProtectedAndInternal or Accessibility.NotApplicable)
        {
            return false;
        }

        // CS9031: A required member cannot be less visible than the containing type.
        return containingTypeAccessibility switch
        {
            Accessibility.Public => memberAccessibility == Accessibility.Public,
            Accessibility.Protected => memberAccessibility is Accessibility.Public or Accessibility.Protected or Accessibility.ProtectedOrInternal,
            Accessibility.ProtectedOrInternal => memberAccessibility is Accessibility.Public or Accessibility.ProtectedOrInternal,
            Accessibility.Internal => memberAccessibility is Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal,
            Accessibility.ProtectedAndInternal => memberAccessibility is Accessibility.Public or Accessibility.Internal or Accessibility.Protected or Accessibility.ProtectedOrInternal,
            Accessibility.Private => true,
            _ => false
        };
    }

    private static bool CanBeMadeNullable(
        MemberDeclarationSyntax memberDeclaration,
        SyntaxNode diagnosticNode,
        SemanticModel? semanticModel,
        CancellationToken cancellationToken)
    {
        var typeSyntax = memberDeclaration switch
        {
            PropertyDeclarationSyntax property => property.Type,
            FieldDeclarationSyntax field => field.Declaration.Type,
            _ => null
        };

        if (typeSyntax is null or NullableTypeSyntax)
        {
            return false;
        }

        if (semanticModel is null)
        {
            return true;
        }

        var memberSymbol = GetMemberSymbol(memberDeclaration, diagnosticNode, semanticModel, cancellationToken);
        var memberType = memberSymbol switch
        {
            IPropertySymbol p => p.Type,
            IFieldSymbol f => f.Type,
            _ => semanticModel.GetTypeInfo(typeSyntax, cancellationToken).Type
        };

        if (memberType is null)
        {
            return true;
        }

        // Value types (structs) can always be made Nullable<T> (`T?`).
        // Reference types (classes) require nullable annotations context to avoid CS8632.
        if (memberType.IsValueType)
        {
            return true;
        }

        var nullableContext = semanticModel.GetNullableContext(memberDeclaration.SpanStart);
        return (nullableContext & NullableContext.AnnotationsEnabled) != 0;
    }

    private static ISymbol? GetMemberSymbol(
        MemberDeclarationSyntax memberDeclaration,
        SyntaxNode diagnosticNode,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        if (memberDeclaration is PropertyDeclarationSyntax property)
        {
            return semanticModel.GetDeclaredSymbol(property, cancellationToken);
        }

        if (memberDeclaration is FieldDeclarationSyntax field)
        {
            var declarator = diagnosticNode.AncestorsAndSelf().OfType<VariableDeclaratorSyntax>().FirstOrDefault()
                             ?? field.Declaration.Variables.FirstOrDefault();

            return declarator is not null
                ? semanticModel.GetDeclaredSymbol(declarator, cancellationToken)
                : null;
        }

        return null;
    }

    private static Task<Document> MakeRequiredAsync(
        Document document,
        MemberDeclarationSyntax member,
        CancellationToken cancellationToken) =>
        ReplaceMemberAsync(document, member, AddRequiredModifier(member), cancellationToken);

    private static MemberDeclarationSyntax AddRequiredModifier(MemberDeclarationSyntax member)
    {
        var modifiers = member.Modifiers;
        if (modifiers.Any(SyntaxKind.RequiredKeyword))
        {
            return member;
        }

        var requiredToken = SyntaxFactory.Token(SyntaxKind.RequiredKeyword)
            .WithTrailingTrivia(SyntaxFactory.Space);

        // Insert `required` after access modifiers (public/private/protected/internal).
        var insertIndex = 0;
        for (var i = 0; i < modifiers.Count; i++)
        {
            var kind = modifiers[i].Kind();
            if (kind
                is SyntaxKind.PublicKeyword
                or SyntaxKind.PrivateKeyword
                or SyntaxKind.ProtectedKeyword
                or SyntaxKind.InternalKeyword)
            {
                insertIndex = i + 1;
            }
        }

        if (modifiers.Count == 0)
        {
            // Transfer leading trivia from the type syntax (preserving any attribute list trivia above it).
            if (member is PropertyDeclarationSyntax property)
            {
                var leadingTrivia = property.Type.GetLeadingTrivia();
                requiredToken = requiredToken.WithLeadingTrivia(leadingTrivia);
                return property
                    .WithType(property.Type.WithLeadingTrivia(SyntaxFactory.TriviaList()))
                    .WithModifiers(SyntaxFactory.TokenList(requiredToken));
            }

            if (member is FieldDeclarationSyntax field)
            {
                var leadingTrivia = field.Declaration.Type.GetLeadingTrivia();
                requiredToken = requiredToken.WithLeadingTrivia(leadingTrivia);
                return field
                    .WithDeclaration(field.Declaration.WithType(field.Declaration.Type.WithLeadingTrivia(SyntaxFactory.TriviaList())))
                    .WithModifiers(SyntaxFactory.TokenList(requiredToken));
            }

            return member.WithModifiers(SyntaxFactory.TokenList(requiredToken));
        }

        if (insertIndex == 0)
        {
            var firstModifier = modifiers[0];
            requiredToken = requiredToken.WithLeadingTrivia(firstModifier.LeadingTrivia);
            modifiers = modifiers.Replace(firstModifier, firstModifier.WithLeadingTrivia(SyntaxFactory.TriviaList()));
        }

        var newModifiers = modifiers.Insert(insertIndex, requiredToken);
        return member.WithModifiers(newModifiers);
    }

    private static Task<Document> MakeNullableAsync(
        Document document,
        MemberDeclarationSyntax member,
        CancellationToken cancellationToken)
    {
        MemberDeclarationSyntax replacement;
        switch (member)
        {
            case PropertyDeclarationSyntax property:
                replacement = property.WithType(MakeNullableType(property.Type));
                break;
            case FieldDeclarationSyntax field:
                replacement = field.WithDeclaration(
                    field.Declaration.WithType(MakeNullableType(field.Declaration.Type)));
                break;
            default:
                return Task.FromResult(document);
        }

        return ReplaceMemberAsync(document, member, replacement, cancellationToken);
    }

    private static TypeSyntax MakeNullableType(TypeSyntax type)
    {
        if (type is NullableTypeSyntax)
        {
            return type;
        }

        return SyntaxFactory.NullableType(type.WithoutTrailingTrivia())
            .WithTrailingTrivia(type.GetTrailingTrivia());
    }

    private static async Task<Document> ReplaceMemberAsync(
        Document document,
        MemberDeclarationSyntax oldMember,
        MemberDeclarationSyntax newMember,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return document;
        }

        var newRoot = root.ReplaceNode(oldMember, newMember);
        return document.WithSyntaxRoot(newRoot);
    }
}
