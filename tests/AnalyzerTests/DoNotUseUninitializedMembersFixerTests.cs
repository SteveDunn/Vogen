using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;
using Vogen.Diagnostics;
using Vogen.Rules.UninitializedMemberFixers;
using VerifyCS = AnalyzerTests.Verifiers.CSharpCodeFixVerifier<
    Vogen.Rules.DoNotUseUninitializedMembersAnalyzer,
    Vogen.Rules.UninitializedMemberFixers.UninitializedMemberCodeFixProvider>;

namespace AnalyzerTests;

public sealed class DoNotUseUninitializedMembersFixerTests
{
    private static DiagnosticResult ExpectedDiagnostic(string memberName, string voTypeName, int markupLocation = 0) =>
        VerifyCS.Diagnostic(RuleIdentifiers.PropertyOfValueObjectShouldBeInitialized)
            .WithSeverity(DiagnosticSeverity.Info)
            .WithLocation(markupLocation)
            .WithArguments(memberName, voTypeName);

    private static VerifyCS.Test CreateCodeFixTest(
        string testCode,
        string fixedCode,
        string equivalenceKey,
        params DiagnosticResult[] expectedDiagnostics)
    {
        var test = new VerifyCS.Test
        {
            ReferenceAssemblies = References.Net90AndOurs.Value,
            CompilerDiagnostics = CompilerDiagnostics.Errors,
            CodeActionEquivalenceKey = equivalenceKey,
            TestState =
            {
                Sources = { testCode }
            },
            FixedState =
            {
                Sources = { fixedCode }
            }
        };

        test.ExpectedDiagnostics.AddRange(expectedDiagnostics);
        return test;
    }

    [Fact]
    public async Task CodeFix_Adds_Required_Modifier_To_Property()
    {
        const string code = """
                            using Vogen;
                            [ValueObject<int>] public readonly partial struct MyVO;
                            public sealed class C
                            {
                                public MyVO {|#0:P|} { get; set; }
                            }
                            """;
        const string fixedCode = """
                                 using Vogen;
                                 [ValueObject<int>] public readonly partial struct MyVO;
                                 public sealed class C
                                 {
                                     public required MyVO P { get; set; }
                                 }
                                 """;

        await CreateCodeFixTest(
                code,
                fixedCode,
                UninitializedMemberCodeFixProvider.MakeRequiredEquivalenceKey,
                ExpectedDiagnostic("P", "MyVO"))
            .RunAsync();
    }

    [Fact]
    public async Task CodeFix_Adds_Required_Modifier_To_Public_Field()
    {
        const string code = """
                            using Vogen;
                            [ValueObject<int>] public readonly partial struct MyVO;
                            public sealed class C
                            {
                                public MyVO {|#0:F|};
                            }
                            """;
        const string fixedCode = """
                                 using Vogen;
                                 [ValueObject<int>] public readonly partial struct MyVO;
                                 public sealed class C
                                 {
                                     public required MyVO F;
                                 }
                                 """;

        await CreateCodeFixTest(
                code,
                fixedCode,
                UninitializedMemberCodeFixProvider.MakeRequiredEquivalenceKey,
                ExpectedDiagnostic("F", "MyVO"))
            .RunAsync();
    }

    [Fact]
    public async Task CodeFix_Preserves_Attribute_Trivia_When_Adding_Required()
    {
        const string code = """
                            using System;
                            using Vogen;
                            [ValueObject<int>] public readonly partial struct MyVO;
                            public sealed class C
                            {
                                [Obsolete]
                                public MyVO {|#0:P|} { get; set; }
                            }
                            """;
        const string fixedCode = """
                                 using System;
                                 using Vogen;
                                 [ValueObject<int>] public readonly partial struct MyVO;
                                 public sealed class C
                                 {
                                     [Obsolete]
                                     public required MyVO P { get; set; }
                                 }
                                 """;

        await CreateCodeFixTest(
                code,
                fixedCode,
                UninitializedMemberCodeFixProvider.MakeRequiredEquivalenceKey,
                ExpectedDiagnostic("P", "MyVO"))
            .RunAsync();
    }

    [Fact]
    public async Task CodeFix_Makes_Property_Type_Nullable()
    {
        const string code = """
                            using Vogen;
                            [ValueObject<int>] public readonly partial struct MyVO;
                            public sealed class C
                            {
                                public MyVO {|#0:P|} { get; set; }
                            }
                            """;
        const string fixedCode = """
                                 using Vogen;
                                 [ValueObject<int>] public readonly partial struct MyVO;
                                 public sealed class C
                                 {
                                     public MyVO? P { get; set; }
                                 }
                                 """;

        await CreateCodeFixTest(
                code,
                fixedCode,
                UninitializedMemberCodeFixProvider.MakeNullableEquivalenceKey,
                ExpectedDiagnostic("P", "MyVO"))
            .RunAsync();
    }

    [Fact]
    public async Task CodeFix_Makes_Field_Type_Nullable()
    {
        const string code = """
                            using Vogen;
                            [ValueObject<int>] public readonly partial struct MyVO;
                            public sealed class C
                            {
                                private MyVO {|#0:_field|};
                            }
                            """;
        const string fixedCode = """
                                 using Vogen;
                                 [ValueObject<int>] public readonly partial struct MyVO;
                                 public sealed class C
                                 {
                                     private MyVO? _field;
                                 }
                                 """;

        await CreateCodeFixTest(
                code,
                fixedCode,
                UninitializedMemberCodeFixProvider.MakeNullableEquivalenceKey,
                ExpectedDiagnostic("_field", "MyVO"))
            .RunAsync();
    }

    [Fact]
    public async Task CodeFix_Makes_Class_ValueObject_Nullable_When_Nullable_Enabled()
    {
        const string code = """
                            #nullable enable
                            using Vogen;
                            [ValueObject<int>] public partial class MyVO;
                            public sealed class C
                            {
                                public MyVO {|#0:P|} { get; set; }
                            }
                            """;
        const string fixedCode = """
                                 #nullable enable
                                 using Vogen;
                                 [ValueObject<int>] public partial class MyVO;
                                 public sealed class C
                                 {
                                     public MyVO? P { get; set; }
                                 }
                                 """;

        var test = CreateCodeFixTest(
            code,
            fixedCode,
            UninitializedMemberCodeFixProvider.MakeNullableEquivalenceKey,
            ExpectedDiagnostic("P", "MyVO"));

        test.TestState.ExpectedDiagnostics.Add(
            DiagnosticResult.CompilerError("CS8618")
                .WithSpan(6, 17, 6, 18)
                .WithSpan(6, 17, 6, 18)
                .WithArguments("property", "P"));
        test.FixedState.InheritanceMode = StateInheritanceMode.Explicit;

        await test.RunAsync();
    }

    [Fact]
    public async Task CodeFix_Does_Not_Offer_Required_For_Static_Or_GetterOnly_Or_Private_Field()
    {
        const string code = """
                            using Vogen;
                            [ValueObject<int>] public readonly partial struct MyVO;
                            public sealed class C
                            {
                                public static MyVO {|#0:StaticProp|} { get; set; }
                                public MyVO {|#1:GetterOnly|} { get; }
                                private MyVO {|#2:_privateField|};
                            }
                            """;

        var test = CreateCodeFixTest(
            code,
            code,
            UninitializedMemberCodeFixProvider.MakeRequiredEquivalenceKey,
            ExpectedDiagnostic("StaticProp", "MyVO", 0),
            ExpectedDiagnostic("GetterOnly", "MyVO", 1),
            ExpectedDiagnostic("_privateField", "MyVO", 2));

        test.NumberOfFixAllIterations = 0;
        test.NumberOfIncrementalIterations = 0;
        await test.RunAsync();
    }

    [Fact]
    public async Task CodeFix_BatchFixAll_Marks_Multiple_Members_Required()
    {
        const string code = """
                            using Vogen;
                            [ValueObject<int>] public readonly partial struct MyVO;
                            public sealed class C
                            {
                                public MyVO {|#0:First|} { get; set; }
                                public MyVO {|#1:Second|} { get; init; }
                                public MyVO {|#2:Third|};
                            }
                            """;
        const string fixedCode = """
                                 using Vogen;
                                 [ValueObject<int>] public readonly partial struct MyVO;
                                 public sealed class C
                                 {
                                     public required MyVO First { get; set; }
                                     public required MyVO Second { get; init; }
                                     public required MyVO Third;
                                 }
                                 """;

        await CreateCodeFixTest(
                code,
                fixedCode,
                UninitializedMemberCodeFixProvider.MakeRequiredEquivalenceKey,
                ExpectedDiagnostic("First", "MyVO", 0),
                ExpectedDiagnostic("Second", "MyVO", 1),
                ExpectedDiagnostic("Third", "MyVO", 2))
            .RunAsync();
    }
}
