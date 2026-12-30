using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;
using Vogen.Diagnostics;
using VerifyCS = AnalyzerTests.Verifiers.CSharpAnalyzerVerifier<Vogen.Rules.DoNotUseUninitializedMembersAnalyzer>;

namespace AnalyzerTests;

public sealed class DoNotUseUninitializedMembersAnalyzerTests
{
    public static readonly TheoryData<string> AllVogenDeclarations =
    [
        "partial class",
        "partial struct",
        "readonly partial struct",
        "partial record class",
        "partial record struct",
        "readonly partial record struct"
    ];

    private static VerifyCS.Test CreateAnalyzerTest(
        string testCode,
        params DiagnosticResult[] expectedDiagnostics)
    {
        var test = new VerifyCS.Test
        {
            ReferenceAssemblies = References.Net90AndOurs.Value,
            CompilerDiagnostics = CompilerDiagnostics.Errors,
            TestState =
            {
                Sources = { testCode }
            }
        };

        test.ExpectedDiagnostics.AddRange(expectedDiagnostics);
        return test;
    }

    private static VerifyCS.Test CreateMultiFileAnalyzerTest(
        string[] sources,
        params DiagnosticResult[] expectedDiagnostics)
    {
        var test = new VerifyCS.Test
        {
            ReferenceAssemblies = References.Net90AndOurs.Value,
            CompilerDiagnostics = CompilerDiagnostics.Errors,
        };

        foreach (var source in sources)
        {
            test.TestState.Sources.Add(source);
        }

        test.ExpectedDiagnostics.AddRange(expectedDiagnostics);
        return test;
    }

    private static DiagnosticResult ExpectedDiagnostic(string memberName, string voTypeName, int markupLocation = 0) =>
        VerifyCS.Diagnostic(RuleIdentifiers.PropertyOfValueObjectShouldBeInitialized)
            .WithSeverity(DiagnosticSeverity.Info)
            .WithLocation(markupLocation)
            .WithArguments(memberName, voTypeName);

    [Fact]
    public async Task NoDiagnosticsForEmptyCode()
    {
        await VerifyCS.VerifyAnalyzerAsync(string.Empty);
    }

    [Theory]
    [MemberData(nameof(AllVogenDeclarations))]
    public async Task Reports_AutoProperty_Without_Initializer(string vogenTypeDeclaration)
    {
        var code = $$"""
                     using Vogen;
                     [ValueObject<int>] public {{vogenTypeDeclaration}} MyVO;
                     public sealed class C
                     {
                         public MyVO {|#0:SomeProperty|} { get; set; }
                     }
                     """;

        await CreateAnalyzerTest(code, ExpectedDiagnostic("SomeProperty", "MyVO")).RunAsync();
    }

    [Theory]
    [MemberData(nameof(AllVogenDeclarations))]
    public async Task Reports_Multiple_Uninitialized_Properties(string vogenTypeDeclaration)
    {
        var code = $$"""
                     using Vogen;
                     [ValueObject<int>] public {{vogenTypeDeclaration}} MyVo;
                     [ValueObject<string>] public {{vogenTypeDeclaration}} MyOtherVo;
                     public sealed class C
                     {
                         public MyVo {|#0:First|} { get; set; }
                         public MyOtherVo {|#1:Second|} { get; set; }
                     }
                     """;

        await CreateAnalyzerTest(
            code,
            ExpectedDiagnostic("First", "MyVo", 0),
            ExpectedDiagnostic("Second", "MyOtherVo", 1)).RunAsync();
    }

    [Theory]
    [MemberData(nameof(AllVogenDeclarations))]
    public async Task Reports_Field_Without_Initializer(string vogenTypeDeclaration)
    {
        var code = $$"""
                     using Vogen;
                     [ValueObject<int>] public {{vogenTypeDeclaration}} MyVO;
                     public sealed class C
                     {
                         public MyVO {|#0:_field|};
                     }
                     """;

        await CreateAnalyzerTest(code, ExpectedDiagnostic("_field", "MyVO")).RunAsync();
    }

    [Theory]
    [MemberData(nameof(AllVogenDeclarations))]
    public async Task Reports_Only_Uninitialized_Variable_In_MultiVariable_Field_Declaration(string vogenTypeDeclaration)
    {
        var code = $$"""
                     using Vogen;
                     [ValueObject<int>] public {{vogenTypeDeclaration}} MyVO
                     {
                         public static MyVO From(int v) => default;
                     }
                     public sealed class C
                     {
                         public MyVO _initialized = MyVO.From(1), {|#0:_uninitialized|};
                     }
                     """;

        await CreateAnalyzerTest(code, ExpectedDiagnostic("_uninitialized", "MyVO")).RunAsync();
    }

    [Theory]
    [MemberData(nameof(AllVogenDeclarations))]
    public async Task Reports_When_Constructor_Does_Not_Assign(string vogenTypeDeclaration)
    {
        var code = $$"""
                     using Vogen;
                     [ValueObject<int>] public {{vogenTypeDeclaration}} MyVO;
                     public sealed class C
                     {
                         public MyVO {|#0:P|} { get; set; }
                         public C() { }
                     }
                     """;

        await CreateAnalyzerTest(code, ExpectedDiagnostic("P", "MyVO")).RunAsync();
    }

    [Theory]
    [MemberData(nameof(AllVogenDeclarations))]
    public async Task Reports_Get_Only_AutoProperty_Not_Assigned_In_Constructor(string vogenTypeDeclaration)
    {
        var code = $$"""
                     using Vogen;
                     [ValueObject<int>] public {{vogenTypeDeclaration}} MyVO;
                     public sealed class C
                     {
                         public MyVO {|#0:P|} { get; }
                     }
                     """;

        await CreateAnalyzerTest(code, ExpectedDiagnostic("P", "MyVO")).RunAsync();
    }

    [Theory]
    [MemberData(nameof(AllVogenDeclarations))]
    public async Task Does_Not_Report_Get_Only_AutoProperty_Assigned_In_Constructor(string vogenTypeDeclaration)
    {
        var code = $$"""
                     using Vogen;
                     [ValueObject<int>] public {{vogenTypeDeclaration}} MyVO;
                     public sealed class C
                     {
                         public C(MyVO vo) { P = vo; }
                         public MyVO P { get; }
                     }
                     """;

        await CreateAnalyzerTest(code).RunAsync();
    }

    [Theory]
    [MemberData(nameof(AllVogenDeclarations))]
    public async Task Reports_Init_Only_Property_Without_Required_Or_Initializer(string vogenTypeDeclaration)
    {
        var code = $$"""
                     using Vogen;
                     [ValueObject<int>] public {{vogenTypeDeclaration}} MyVO;
                     public sealed class C
                     {
                         public MyVO {|#0:P|} { get; init; }
                     }
                     """;

        await CreateAnalyzerTest(code, ExpectedDiagnostic("P", "MyVO")).RunAsync();
    }

    [Theory]
    [MemberData(nameof(AllVogenDeclarations))]
    public async Task Reports_When_Struct_Property_Is_Uninitialized(string vogenTypeDeclaration)
    {
        var code = $$"""
                     using Vogen;
                     [ValueObject<int>] public {{vogenTypeDeclaration}} MyVO;
                     public struct ContainerStruct
                     {
                         public MyVO {|#0:SomeProperty|} { get; set; }
                     }
                     """;

        await CreateAnalyzerTest(code, ExpectedDiagnostic("SomeProperty", "MyVO")).RunAsync();
    }

    [Theory]
    [MemberData(nameof(AllVogenDeclarations))]
    public async Task Reports_When_Any_Constructor_Does_Not_Assign(string vogenTypeDeclaration)
    {
        var code = $$"""
                     using Vogen;
                     [ValueObject<int>] public {{vogenTypeDeclaration}} MyVO;
                     public sealed class C
                     {
                         public MyVO {|#0:P|} { get; set; }
                         public C(MyVO p) { P = p; }
                         public C(int x) { }
                     }
                     """;

        await CreateAnalyzerTest(code, ExpectedDiagnostic("P", "MyVO")).RunAsync();
    }

    [Theory]
    [MemberData(nameof(AllVogenDeclarations))]
    public async Task Reports_Static_Property_Without_StaticCtor(string vogenTypeDeclaration)
    {
        var code = $$"""
                     using Vogen;
                     [ValueObject<int>] public {{vogenTypeDeclaration}} MyVO;
                     public static class Holder
                     {
                         public static MyVO {|#0:Current|} { get; set; }
                     }
                     """;

        await CreateAnalyzerTest(code, ExpectedDiagnostic("Current", "MyVO")).RunAsync();
    }

    [Theory]
    [MemberData(nameof(AllVogenDeclarations))]
    public async Task Does_Not_Report_When_Required(string vogenTypeDeclaration)
    {
        var code = $$"""
                     using Vogen;
                     [ValueObject<int>] public {{vogenTypeDeclaration}} MyVO;
                     public sealed class C
                     {
                         public required MyVO P { get; set; }
                     }
                     """;

        await CreateAnalyzerTest(code).RunAsync();
    }

    [Theory]
    [MemberData(nameof(AllVogenDeclarations))]
    public async Task Does_Not_Report_When_Annotated_With_MayBeUninitialized(string vogenTypeDeclaration)
    {
        var code = $$"""
                     using Vogen;
                     [ValueObject<int>] public {{vogenTypeDeclaration}} MyVO;
                     public sealed class C
                     {
                         [MayBeUninitialized]
                         public MyVO P { get; set; }

                         [MayBeUninitialized]
                         private MyVO _f;
                     }
                     """;

        await CreateAnalyzerTest(code).RunAsync();
    }

    [Theory]
    [MemberData(nameof(AllVogenDeclarations))]
    public async Task Does_Not_Report_When_Interface_Is_Annotated_With_MayBeUninitialized(string vogenTypeDeclaration)
    {
        var code = $$"""
                     using Vogen;
                     public interface IC
                     {
                         [MayBeUninitialized]
                         MyVO P { get; set; }
                     }

                     [ValueObject<int>] public {{vogenTypeDeclaration}} MyVO;
                     public sealed class C : IC
                     {
                         public MyVO P { get; set; }
                     }
                     """;

        await CreateAnalyzerTest(code).RunAsync();
    }

    [Theory]
    [MemberData(nameof(AllVogenDeclarations))]
    public async Task Does_Not_Report_When_Base_Property_Is_Annotated_With_MayBeUninitialized(string vogenTypeDeclaration)
    {
        var code = $$"""
                     using Vogen;
                     [ValueObject<int>] public {{vogenTypeDeclaration}} MyVO;
                     public abstract class Base
                     {
                         [MayBeUninitialized]
                         public abstract MyVO P { get; set; }
                     }
                     public sealed class Derived : Base
                     {
                         public override MyVO P { get; set; }
                     }
                     """;

        await CreateAnalyzerTest(code).RunAsync();
    }

    [Theory]
    [MemberData(nameof(AllVogenDeclarations))]
    public async Task Does_Not_Report_When_Nullable(string vogenTypeDeclaration)
    {
        var code = $$"""
                     #nullable enable
                     using Vogen;
                     [ValueObject<int>] public {{vogenTypeDeclaration}} MyVO;
                     public sealed class C
                     {
                         public MyVO? P { get; set; }
                         public MyVO? F;
                     }
                     """;

        await CreateAnalyzerTest(code).RunAsync();
    }

    [Fact]
    public async Task Does_Not_Report_When_Explicit_System_Nullable_Struct()
    {
        var code = """
                   using System;
                   using Vogen;
                   [ValueObject<int>] public readonly partial struct MyVO;
                   public sealed class C
                   {
                       public Nullable<MyVO> P { get; set; }
                       public Nullable<MyVO> F;
                   }
                   """;

        await CreateAnalyzerTest(code).RunAsync();
    }

    [Theory]
    [MemberData(nameof(AllVogenDeclarations))]
    public async Task Does_Not_Report_When_Inline_Initialized(string vogenTypeDeclaration)
    {
        var code = $$"""
                     using Vogen;
                     [ValueObject<int>] public {{vogenTypeDeclaration}} MyVO
                     {
                         public static MyVO From(int v) => default;
                     }
                     public sealed class C
                     {
                         public MyVO P { get; set; } = MyVO.From(0);
                     }
                     """;

        await CreateAnalyzerTest(code).RunAsync();
    }

    [Theory]
    [MemberData(nameof(AllVogenDeclarations))]
    public async Task Does_Not_Report_When_Inline_Initialized_Field(string vogenTypeDeclaration)
    {
        var code = $$"""
                     using Vogen;
                     [ValueObject<int>] public {{vogenTypeDeclaration}} MyVO
                     {
                         public static MyVO From(int v) => default;
                     }
                     public sealed class C
                     {
                         public readonly MyVO _field = MyVO.From(0);
                     }
                     """;

        await CreateAnalyzerTest(code).RunAsync();
    }

    [Theory]
    [MemberData(nameof(AllVogenDeclarations))]
    public async Task Does_Not_Report_When_Inside_A_Value_Object(string vogenTypeDeclaration)
    {
        var code = $$"""
                     using Vogen;
                     [ValueObject<int>] public {{vogenTypeDeclaration}} MyVO;
                     [ValueObject<int>]
                     public partial class OuterVo
                     {
                         public MyVO Inner { get; set; }
                         private MyVO _innerField;
                     }
                     """;

        await CreateAnalyzerTest(code).RunAsync();
    }

    [Theory]
    [MemberData(nameof(AllVogenDeclarations))]
    public async Task Does_Not_Report_When_Assigned_In_Every_Constructor_Including_Chained(string vogenTypeDeclaration)
    {
        var code = $$"""
                     using Vogen;
                     [ValueObject<int>] public {{vogenTypeDeclaration}} MyVO;
                     public sealed class C
                     {
                         public MyVO P { get; set; }
                         public C(MyVO p) { P = p; }
                         public C(int x) : this(default(MyVO)) { }
                     }
                     """;

        await CreateAnalyzerTest(code).RunAsync();
    }

    [Theory]
    [MemberData(nameof(AllVogenDeclarations))]
    public async Task Does_Not_Report_When_Assigned_In_Expression_Bodied_Constructor(string vogenTypeDeclaration)
    {
        var code = $$"""
                     using Vogen;
                     [ValueObject<int>] public {{vogenTypeDeclaration}} MyVO;
                     public sealed class C
                     {
                         public MyVO P { get; set; }
                         public C(MyVO p) => P = p;
                     }
                     """;

        await CreateAnalyzerTest(code).RunAsync();
    }

    [Theory]
    [MemberData(nameof(AllVogenDeclarations))]
    public async Task Does_Not_Report_When_Assigned_In_Every_Static_Constructor(string vogenTypeDeclaration)
    {
        var code = $$"""
                     using Vogen;
                     [ValueObject<int>] public {{vogenTypeDeclaration}} MyVO;
                     public sealed class C
                     {
                         public static MyVO P { get; set; }
                         static C()
                         {
                             P = default(MyVO);
                         }
                     }
                     """;

        await CreateAnalyzerTest(code).RunAsync();
    }

    [Theory]
    [MemberData(nameof(AllVogenDeclarations))]
    public async Task Does_Not_Report_When_Constructor_Is_Annotated_With_SetsUninitializedMembers(string vogenTypeDeclaration)
    {
        var code = $$"""
                     using Vogen;
                     [ValueObject<int>] public {{vogenTypeDeclaration}} MyVO;
                     public sealed class C
                     {
                         public MyVO P { get; set; }
                         [SetsUninitializedMembers]
                         public C(int x) { }
                     }
                     """;

        await CreateAnalyzerTest(code).RunAsync();
    }

    [Theory]
    [MemberData(nameof(AllVogenDeclarations))]
    public async Task Does_Not_Report_For_Type_Without_ValueObject_Attribute(string vogenTypeDeclaration)
    {
        var code = $$"""
                     public {{vogenTypeDeclaration}} PlainStruct;
                     public sealed class C
                     {
                         public PlainStruct P { get; set; }
                     }
                     """;

        await CreateAnalyzerTest(code).RunAsync();
    }

    [Theory]
    [MemberData(nameof(AllVogenDeclarations))]
    public async Task Does_Not_Report_For_Positional_Record_Property(string vogenTypeDeclaration)
    {
        var code = $$"""
                     using Vogen;
                     [ValueObject<int>] public {{vogenTypeDeclaration}} MyVO;
                     public record R(MyVO P);
                     """;

        await CreateAnalyzerTest(code).RunAsync();
    }

    [Theory]
    [MemberData(nameof(AllVogenDeclarations))]
    public async Task Does_Not_Report_For_Record_With_Constructor_Assigning_Property(string vogenTypeDeclaration)
    {
        var code = $$"""
                     using Vogen;
                     [ValueObject<int>] public {{vogenTypeDeclaration}} MyVO;
                     public record R
                     {
                         public MyVO P { get; set; }
                         public R(MyVO p) { P = p; }
                     }
                     """;

        await CreateAnalyzerTest(code).RunAsync();
    }

    [Theory]
    [MemberData(nameof(AllVogenDeclarations))]
    public async Task Reports_For_Record_Without_Constructor_Assigning_Property(string vogenTypeDeclaration)
    {
        var code = $$"""
                     using Vogen;
                     [ValueObject<int>] public {{vogenTypeDeclaration}} MyVO;
                     public record R
                     {
                         public MyVO {|#0:P|} { get; set; }
                     }
                     """;

        await CreateAnalyzerTest(code, ExpectedDiagnostic("P", "MyVO")).RunAsync();
    }

    [Theory]
    [MemberData(nameof(AllVogenDeclarations))]
    public async Task Does_Not_Report_For_Computed_Properties(string vogenTypeDeclaration)
    {
        var code = $$"""
                     using Vogen;
                     [ValueObject<int>] public {{vogenTypeDeclaration}} MyVO
                     {
                         public static MyVO From(int v) => default;
                     }
                     public sealed class C
                     {
                         public MyVO ExpressionBodied => MyVO.From(0);
                         public MyVO BlockGetter { get { return MyVO.From(0); } }
                         public MyVO ExpressionGetter { get => MyVO.From(0); }
                     }
                     """;

        await CreateAnalyzerTest(code).RunAsync();
    }

    [Theory]
    [MemberData(nameof(AllVogenDeclarations))]
    public async Task Does_Not_Report_For_Property_With_Assigned_Backing_Field(string vogenTypeDeclaration)
    {
        var code = $$"""
                     using Vogen;
                     [ValueObject<int>] public {{vogenTypeDeclaration}} MyVO
                     {
                         public static MyVO From(int v) => default;
                     }
                     public sealed class C
                     {
                         private MyVO _backingField;

                         public MyVO Property
                         {
                             get => _backingField;
                             set => _backingField = value;
                         }

                         public C()
                         {
                             _backingField = MyVO.From(0);
                         }
                     }
                     """;

        await CreateAnalyzerTest(code).RunAsync();
    }

    [Theory]
    [MemberData(nameof(AllVogenDeclarations))]
    public async Task Does_Not_Report_For_Property_With_Inline_Initialized_Backing_Field(string vogenTypeDeclaration)
    {
        var code = $$"""
                     using Vogen;
                     [ValueObject<int>] public {{vogenTypeDeclaration}} MyVO
                     {
                         public static MyVO From(int v) => default;
                     }
                     public sealed class C
                     {
                         private MyVO _backingField = MyVO.From(0);

                         public MyVO Property
                         {
                             get => _backingField;
                             set => _backingField = value;
                         }
                     }
                     """;

        await CreateAnalyzerTest(code).RunAsync();
    }

    [Theory]
    [MemberData(nameof(AllVogenDeclarations))]
    public async Task Does_Not_Report_When_Manual_Backing_Field_Is_Assigned_Via_Property_In_Constructor(string vogenTypeDeclaration)
    {
        var code = $$"""
                     using Vogen;
                     [ValueObject<int>] public {{vogenTypeDeclaration}} MyVO
                     {
                         public static MyVO From(int v) => default;
                     }
                     public sealed class C
                     {
                         private MyVO _backingField;

                         public MyVO Property
                         {
                             get => _backingField;
                             set => _backingField = value;
                         }

                         public C()
                         {
                             Property = MyVO.From(0);
                         }
                     }
                     """;

        await CreateAnalyzerTest(code).RunAsync();
    }

    [Theory]
    [MemberData(nameof(AllVogenDeclarations))]
    public async Task Does_Not_Report_When_Manual_Backing_Field_Is_Wrapped_By_Required_Property(string vogenTypeDeclaration)
    {
        var code = $$"""
                     using Vogen;
                     [ValueObject<int>] public {{vogenTypeDeclaration}} MyVO;
                     public sealed class C
                     {
                         private MyVO _backingField;

                         public required MyVO Property
                         {
                             get => _backingField;
                             set => _backingField = value;
                         }
                     }
                     """;

        await CreateAnalyzerTest(code).RunAsync();
    }

    [Fact]
    public async Task Does_Not_Report_When_Constructor_Is_In_Another_Partial_File()
    {
        const string file1 = """
                             using Vogen;
                             [ValueObject<int>] public readonly partial struct MyVO;
                             public partial class C
                             {
                                 public MyVO P { get; set; }
                             }
                             """;

        const string file2 = """
                             public partial class C
                             {
                                 public C(MyVO p)
                                 {
                                     P = p;
                                 }
                             }
                             """;

        await CreateMultiFileAnalyzerTest([file1, file2]).RunAsync();
    }

    [Fact]
    public async Task Does_Not_Report_When_Base_Constructor_In_Another_File_Assigns_Overridden_Property()
    {
        const string file1 = """
                             using Vogen;
                             [ValueObject<int>] public readonly partial struct MyVO;
                             public class Base
                             {
                                 public virtual MyVO P { get; set; }
                                 protected Base(MyVO p) { P = p; }
                             }
                             """;

        const string file2 = """
                             public class Derived : Base
                             {
                                 public override MyVO P { get; set; }
                                 public Derived(MyVO p) : base(p) { }
                             }
                             """;

        await CreateMultiFileAnalyzerTest([file1, file2]).RunAsync();
    }

    [Fact]
    public async Task Reports_When_Constructor_Assigns_Only_On_Other_Instance()
    {
        const string code = """
                            using Vogen;
                            [ValueObject<int>] public readonly partial struct MyVO;
                            public sealed class C
                            {
                                public MyVO {|#0:P|} { get; set; }
                                public C(C other, MyVO p) { other.P = p; }
                            }
                            """;

        await CreateAnalyzerTest(code, ExpectedDiagnostic("P", "MyVO")).RunAsync();
    }

    [Fact]
    public async Task Reports_When_Constructor_Assigns_Only_Inside_Lambda()
    {
        const string code = """
                            using System;
                            using Vogen;
                            [ValueObject<int>] public readonly partial struct MyVO;
                            public sealed class C
                            {
                                public MyVO {|#0:P|} { get; set; }
                                public C(MyVO p)
                                {
                                    Action a = () => P = p;
                                }
                            }
                            """;

        await CreateAnalyzerTest(code, ExpectedDiagnostic("P", "MyVO")).RunAsync();
    }

    [Fact]
    public async Task Reports_When_Constructor_Assigns_Only_In_One_Branch()
    {
        const string code = """
                            using Vogen;
                            [ValueObject<int>] public readonly partial struct MyVO;
                            public sealed class C
                            {
                                public MyVO {|#0:P|} { get; set; }
                                public C(bool flag, MyVO p)
                                {
                                    if (flag)
                                    {
                                        P = p;
                                    }
                                }
                            }
                            """;

        await CreateAnalyzerTest(code, ExpectedDiagnostic("P", "MyVO")).RunAsync();
    }

    [Fact]
    public async Task Reports_When_Constructor_Can_Return_Before_Assigning()
    {
        const string code = """
                            using Vogen;
                            [ValueObject<int>] public readonly partial struct MyVO;
                            public sealed class C
                            {
                                public MyVO {|#0:P|} { get; set; }
                                public C(bool flag, MyVO p)
                                {
                                    if (flag)
                                    {
                                        return;
                                    }

                                    P = p;
                                }
                            }
                            """;

        await CreateAnalyzerTest(code, ExpectedDiagnostic("P", "MyVO")).RunAsync();
    }

    [Fact]
    public async Task Does_Not_Report_When_Constructor_Assigns_In_All_Branches_Or_Throws()
    {
        const string code = """
                            using System;
                            using Vogen;
                            [ValueObject<int>] public readonly partial struct MyVO;
                            public sealed class C
                            {
                                public MyVO P { get; set; }
                                public MyVO Q { get; set; }

                                public C(bool flag, MyVO a, MyVO b)
                                {
                                    if (flag)
                                    {
                                        P = a;
                                    }
                                    else
                                    {
                                        P = b;
                                    }

                                    if (!flag)
                                    {
                                        throw new InvalidOperationException();
                                    }

                                    Q = a;
                                }
                            }
                            """;

        await CreateAnalyzerTest(code).RunAsync();
    }

    [Fact]
    public async Task Does_Not_Report_When_Assigned_Via_Tuple_Deconstruction()
    {
        const string code = """
                            using Vogen;
                            [ValueObject<int>] public readonly partial struct MyVO;
                            public sealed class C
                            {
                                public MyVO P { get; set; }
                                public MyVO Q { get; set; }

                                public C(MyVO a, MyVO b)
                                {
                                    (P, Q) = (a, b);
                                }
                            }
                            """;

        await CreateAnalyzerTest(code).RunAsync();
    }

    [Fact]
    public async Task Does_Not_Report_In_AutoGenerated_Code()
    {
        const string code = """
                            // <auto-generated/>
                            using Vogen;
                            [ValueObject<int>] public readonly partial struct MyVO;
                            public sealed class GeneratedClass
                            {
                                public MyVO P { get; set; }
                            }
                            """;

        await CreateAnalyzerTest(code).RunAsync();
    }

    [Fact]
    public async Task Reports_Exactly_Once_For_Nested_Types()
    {
        const string code = """
                            using Vogen;
                            [ValueObject<int>] public readonly partial struct MyVO;
                            public sealed class Outer
                            {
                                public MyVO {|#0:OuterProp|} { get; set; }

                                public sealed class Inner
                                {
                                    public MyVO {|#1:InnerProp|} { get; set; }
                                }
                            }
                            """;

        await CreateAnalyzerTest(
            code,
            ExpectedDiagnostic("OuterProp", "MyVO", 0),
            ExpectedDiagnostic("InnerProp", "MyVO", 1)).RunAsync();
    }

    [Fact]
    public async Task Does_Not_Report_When_Assigned_Before_Early_Return_But_Reports_Member_Assigned_After()
    {
        const string code = """
                            using Vogen;
                            [ValueObject<int>] public readonly partial struct MyVO;
                            public sealed class C
                            {
                                public MyVO AssignedBeforeReturn { get; set; }
                                public MyVO {|#0:AssignedAfterReturn|} { get; set; }

                                public C(bool flag, MyVO a, MyVO b)
                                {
                                    AssignedBeforeReturn = a;
                                    if (flag)
                                    {
                                        return;
                                    }

                                    AssignedAfterReturn = b;
                                }
                            }
                            """;

        await CreateAnalyzerTest(code, ExpectedDiagnostic("AssignedAfterReturn", "MyVO")).RunAsync();
    }

    [Fact]
    public async Task Does_Not_Report_When_Assigned_In_All_Switch_Cases_With_Default()
    {
        const string code = """
                            using System;
                            using Vogen;
                            [ValueObject<int>] public readonly partial struct MyVO;
                            public sealed class C
                            {
                                public MyVO P { get; set; }

                                public C(int x, MyVO a, MyVO b)
                                {
                                    switch (x)
                                    {
                                        case 1:
                                            P = a;
                                            break;
                                        case 2:
                                            throw new InvalidOperationException();
                                        default:
                                            P = b;
                                            break;
                                    }
                                }
                            }
                            """;

        await CreateAnalyzerTest(code).RunAsync();
    }

    [Fact]
    public async Task Does_Not_Report_When_Assigned_In_Try_Finally_Or_Catch_Rethrows()
    {
        const string code = """
                            using System;
                            using Vogen;
                            [ValueObject<int>] public readonly partial struct MyVO;
                            public sealed class C
                            {
                                public MyVO P { get; set; }
                                public MyVO Q { get; set; }

                                public C(MyVO a)
                                {
                                    try
                                    {
                                        P = a;
                                    }
                                    catch (Exception)
                                    {
                                        throw;
                                    }
                                    finally
                                    {
                                        Q = a;
                                    }
                                }
                            }
                            """;

        await CreateAnalyzerTest(code).RunAsync();
    }

    [Fact]
    public async Task Does_Not_Report_When_Assigned_Via_Out_Parameter()
    {
        const string code = """
                            using Vogen;
                            [ValueObject<int>] public readonly partial struct MyVO;
                            public sealed class C
                            {
                                private readonly MyVO _field;

                                public C(MyVO a)
                                {
                                    Init(a, out _field);
                                }

                                private static void Init(MyVO input, out MyVO target) => target = input;
                            }
                            """;

        await CreateAnalyzerTest(code).RunAsync();
    }

    [Fact]
    public async Task Does_Not_Report_When_Constructor_Always_Throws()
    {
        const string code = """
                            using System;
                            using Vogen;
                            [ValueObject<int>] public readonly partial struct MyVO;
                            public sealed class C
                            {
                                public MyVO P { get; set; }
                                public C() => throw new NotSupportedException();
                                public C(MyVO p) { P = p; }
                            }
                            """;

        await CreateAnalyzerTest(code).RunAsync();
    }

    [Fact]
    public async Task Reports_In_Razor_Generated_File()
    {
        const string code = """
                            // <auto-generated/>
                            using Vogen;
                            [ValueObject<int>] public readonly partial struct MyVO;
                            public sealed class IndexComponent
                            {
                                public MyVO {|#0:CustomerId|} { get; set; }
                            }
                            """;

        var test = new VerifyCS.Test
        {
            ReferenceAssemblies = References.Net90AndOurs.Value,
            CompilerDiagnostics = CompilerDiagnostics.Errors,
            TestState =
            {
                Sources = { ("Index.razor.g.cs", code) }
            }
        };

        test.ExpectedDiagnostics.Add(ExpectedDiagnostic("CustomerId", "MyVO"));
        await test.RunAsync();
    }
}
