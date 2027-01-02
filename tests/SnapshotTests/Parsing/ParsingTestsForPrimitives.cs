using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp;
using Shared;
using Vogen;

namespace SnapshotTests.Parsing;

public class ParsingTestsForPrimitives
{
    [Fact]
    public Task Generates_IParsable()
    {
        return RunTest(
            """
            using Vogen;

            namespace Whatever;

            [ValueObject<int>]
            public partial struct MyClass
            {
            }

            """);
    }

    [Fact]
    public Task Skips_user_provided_Parse_method()
    {
        return RunTest(
            """
            using Vogen;
            using System;

            namespace Whatever;

            [ValueObject<int>]
            public partial struct MyClass
            {
                public static MyClass Parse(string s, IFormatProvider provider)
                {
                    throw new NotImplementedException();
                }
            }

            """);
    }

    [Fact]
    public Task Skip_user_provided_multiple_Parse_methods()
    {
        return RunTest(
            """
            using Vogen;
            using System;

            namespace Whatever;

            [ValueObject<int>]
            public partial struct MyClass
            {
                public static MyClass Parse(string s, IFormatProvider provider)
                {
                    throw new NotImplementedException();
                }
                
                public static MyClass Parse(string s, System.Globalization.NumberStyles style, System.IFormatProvider provider) 
                {
                    throw new NotImplementedException();
                }
            }

            """);
    }
    
    [Fact]
    public Task Skips_user_provided_Parse_method_with_one_parameter()
    {
        return RunTest(
            """
            using Vogen;
            using System;

            namespace Whatever;

            [ValueObject<int>]
            public partial struct MyClass
            {
                public static MyClass Parse(string s)
                {
                    throw new NotImplementedException();
                }
            }

            """);
    }

    [Fact]
    public Task Skip_user_provided_expression_bodied_method_with_one_parameter()
    {
        return RunTest(
            """
            using Vogen;
            using System;

            namespace Whatever;

            [ValueObject<int>]
            public partial struct MyClass
            {
                public static MyClass Parse(string s) => throw new NotImplementedException();
            }

            """);
    }

    [Fact]
    public Task Does_not_generate_IParsable_in_versions_of_dotnet_prior_to_7()
    {
        return RunTest(
            """
            using Vogen;
            using System;

            namespace Whatever;

            [ValueObject(typeof(int))]
            public partial class MyVo
            {
            }
            """);
    }

    [Fact]
    public Task Generates_IParsable_for_a_class_wrapping_an_int()
    {
        return RunTest(
            """
            using Vogen;
            using System;

            namespace Whatever;

            [ValueObject(typeof(int))]
            public partial class MyVo
            {
            }
            """);
    }

    // Even when Parse/TryParse on the primitive are implemented explicitly (e.g. bool's IParsable/ISpanParsable),
    // Vogen hoists the interfaces via explicit static interface implementations forwarding through a constrained type parameter.
    [Fact]
    public Task Generates_IParsable_for_bool_wrapper_with_explicit_implementation()
    {
        return RunTest(
            """
            using Vogen;
            using System;

            namespace Whatever;

            [ValueObject(typeof(bool))]
            public partial class MyVo
            {
            }
            """);
    }

    [Fact]
    public Task Generates_explicit_IParsable_ISpanParsable_and_IUtf8SpanParsable_for_explicit_only_underlying_type()
    {
        return new SnapshotRunner<ValueObjectGenerator>()
            .WithSource("""
                        #nullable enable
                        using System;
                        using System.Diagnostics.CodeAnalysis;
                        using System.Text;
                        using Vogen;

                        namespace Whatever;

                        public readonly struct ExplicitOnly : IParsable<ExplicitOnly>, ISpanParsable<ExplicitOnly>, IUtf8SpanParsable<ExplicitOnly>
                        {
                            public int Value { get; }
                            public ExplicitOnly(int value) => Value = value;

                            static ExplicitOnly IParsable<ExplicitOnly>.Parse(string s, IFormatProvider? provider) =>
                                new(int.Parse(s, provider));

                            static bool IParsable<ExplicitOnly>.TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, [MaybeNullWhen(false)] out ExplicitOnly result)
                            {
                                if (int.TryParse(s, provider, out var v))
                                {
                                    result = new(v);
                                    return true;
                                }

                                result = default;
                                return false;
                            }

                            static ExplicitOnly ISpanParsable<ExplicitOnly>.Parse(ReadOnlySpan<char> s, IFormatProvider? provider) =>
                                new(int.Parse(s, provider));

                            static bool ISpanParsable<ExplicitOnly>.TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, [MaybeNullWhen(false)] out ExplicitOnly result)
                            {
                                if (int.TryParse(s, provider, out var v))
                                {
                                    result = new(v);
                                    return true;
                                }

                                result = default;
                                return false;
                            }

                            static ExplicitOnly IUtf8SpanParsable<ExplicitOnly>.Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider) =>
                                new(int.Parse(Encoding.UTF8.GetString(utf8Text), provider));

                            static bool IUtf8SpanParsable<ExplicitOnly>.TryParse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider, [MaybeNullWhen(false)] out ExplicitOnly result)
                            {
                                if (int.TryParse(Encoding.UTF8.GetString(utf8Text), provider, out var v))
                                {
                                    result = new(v);
                                    return true;
                                }

                                result = default;
                                return false;
                            }
                        }

                        [ValueObject<ExplicitOnly>]
                        public readonly partial record struct MyVo;
                        """)
            .RunOnNet8AndGreater();
    }

    [Fact]
    public Task Generates_explicit_IParsable_and_ISpanParsable_for_static_DIM_interface_underlying_type()
    {
        return new SnapshotRunner<ValueObjectGenerator>()
            .WithSource("""
                        #nullable enable
                        using System;
                        using System.Diagnostics.CodeAnalysis;
                        using Vogen;

                        namespace Whatever;

                        public interface INotation<TSelf> : ISpanParsable<TSelf>
                            where TSelf : INotation<TSelf>
                        {
                            static abstract TSelf Parse(ReadOnlySpan<char> s);
                            static abstract bool TryParse(ReadOnlySpan<char> s, [MaybeNullWhen(false)] out TSelf result);

                            static TSelf IParsable<TSelf>.Parse(string s, IFormatProvider? provider) =>
                                TSelf.Parse(s.AsSpan());

                            static bool IParsable<TSelf>.TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, [MaybeNullWhen(false)] out TSelf result)
                            {
                                if (s is null)
                                {
                                    result = default;
                                    return false;
                                }

                                return TSelf.TryParse(s.AsSpan(), out result);
                            }

                            static TSelf ISpanParsable<TSelf>.Parse(ReadOnlySpan<char> s, IFormatProvider? provider) =>
                                TSelf.Parse(s);

                            static bool ISpanParsable<TSelf>.TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, [MaybeNullWhen(false)] out TSelf result) =>
                                TSelf.TryParse(s, out result);
                        }

                        public readonly record struct GlobalName(string Raw) : INotation<GlobalName>
                        {
                            public static GlobalName Parse(ReadOnlySpan<char> s) => new(s.ToString());

                            public static bool TryParse(ReadOnlySpan<char> s, [MaybeNullWhen(false)] out GlobalName result)
                            {
                                if (s.IsEmpty)
                                {
                                    result = default;
                                    return false;
                                }

                                result = new(s.ToString());
                                return true;
                            }
                        }

                        [ValueObject<GlobalName>]
                        public readonly partial record struct ScopeName;
                        """)
            .RunOnNet8AndGreater();
    }

    [Fact]
    public Task Generates_explicit_IParsable_for_class_wrapping_reference_type_with_validation_and_normalization()
    {
        return new SnapshotRunner<ValueObjectGenerator>()
            .WithSource("""
                        #nullable enable
                        using System;
                        using System.Diagnostics.CodeAnalysis;
                        using Vogen;

                        namespace Whatever;

                        public sealed class ExplicitRef : IParsable<ExplicitRef>
                        {
                            public string Value { get; }
                            public ExplicitRef(string value) => Value = value;

                            static ExplicitRef IParsable<ExplicitRef>.Parse(string s, IFormatProvider? provider) => new(s);

                            static bool IParsable<ExplicitRef>.TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, [MaybeNullWhen(false)] out ExplicitRef result)
                            {
                                if (string.IsNullOrEmpty(s))
                                {
                                    result = default;
                                    return false;
                                }

                                result = new(s);
                                return true;
                            }
                        }

                        [ValueObject<ExplicitRef>]
                        public partial class MyVo
                        {
                            private static ExplicitRef NormalizeInput(ExplicitRef input) => new(input.Value.Trim());
                            private static Validation Validate(ExplicitRef input) =>
                                input.Value.Length > 0 ? Validation.Ok : Validation.Invalid("cannot be empty");
                        }
                        """)
            .RunOnNet8AndGreater();
    }

    [Fact]
    public Task Skips_explicit_IParsable_members_already_provided_by_user()
    {
        return new SnapshotRunner<ValueObjectGenerator>()
            .WithSource("""
                        #nullable enable
                        using System;
                        using System.Diagnostics.CodeAnalysis;
                        using Vogen;

                        namespace Whatever;

                        public readonly struct ExplicitOnly : IParsable<ExplicitOnly>
                        {
                            public int Value { get; }
                            public ExplicitOnly(int value) => Value = value;

                            static ExplicitOnly IParsable<ExplicitOnly>.Parse(string s, IFormatProvider? provider) => new(int.Parse(s, provider));

                            static bool IParsable<ExplicitOnly>.TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, [MaybeNullWhen(false)] out ExplicitOnly result)
                            {
                                if (int.TryParse(s, provider, out var v))
                                {
                                    result = new(v);
                                    return true;
                                }

                                result = default;
                                return false;
                            }
                        }

                        [ValueObject<ExplicitOnly>]
                        public partial struct VoWithPublicUserParse
                        {
                            public static VoWithPublicUserParse Parse(string s, IFormatProvider? provider) => throw new NotImplementedException();
                        }

                        [ValueObject<ExplicitOnly>]
                        public partial struct VoWithExplicitUserTryParse : IParsable<VoWithExplicitUserTryParse>
                        {
                            static bool IParsable<VoWithExplicitUserTryParse>.TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, [MaybeNullWhen(false)] out VoWithExplicitUserTryParse result)
                            {
                                result = default;
                                return false;
                            }
                        }
                        """)
            .IgnoreInitialCompilationErrors()
            .RunOnNet8AndGreater();
    }

    [Fact]
    public Task Mixed_public_and_explicit_IParsable_members_only_emits_explicit_for_non_public_members()
    {
        return new SnapshotRunner<ValueObjectGenerator>()
            .WithSource("""
                        #nullable enable
                        using System;
                        using System.Diagnostics.CodeAnalysis;
                        using Vogen;

                        namespace Whatever;

                        public readonly struct MixedParsable : IParsable<MixedParsable>
                        {
                            public int Value { get; }
                            public MixedParsable(int value) => Value = value;

                            public static MixedParsable Parse(string s, IFormatProvider? provider) => new(int.Parse(s, provider));

                            static bool IParsable<MixedParsable>.TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, [MaybeNullWhen(false)] out MixedParsable result)
                            {
                                if (int.TryParse(s, provider, out var v))
                                {
                                    result = new(v);
                                    return true;
                                }

                                result = default;
                                return false;
                            }
                        }

                        [ValueObject<MixedParsable>]
                        public partial struct MyVo;
                        """)
            .RunOnNet8AndGreater();
    }

    [Fact]
    public Task Respects_ParsableForPrimitives_HoistMethods_and_GenerateNothing_for_explicit_IParsable()
    {
        return new SnapshotRunner<ValueObjectGenerator>()
            .WithSource("""
                        #nullable enable
                        using Vogen;

                        namespace Whatever;

                        [ValueObject<bool>(parsableForPrimitives: ParsableForPrimitives.HoistMethods)]
                        public partial struct HoistMethodsOnlyBool;

                        [ValueObject<bool>(parsableForPrimitives: ParsableForPrimitives.GenerateNothing)]
                        public partial struct GenerateNothingBool;
                        """)
            .RunOnNet8AndGreater();
    }

    [Fact]
    public Task Does_not_emit_explicit_IParsable_when_language_version_is_below_CSharp11()
    {
        return new SnapshotRunner<ValueObjectGenerator>()
            .WithLanguageVersion(LanguageVersion.CSharp10)
            .WithSource("""
                        using Vogen;

                        namespace Whatever;

                        [ValueObject(typeof(bool))]
                        public partial struct BoolVoCSharp10
                        {
                        }

                        [ValueObject(typeof(int))]
                        public partial struct IntVoCSharp10
                        {
                        }
                        """)
            .RunOn(TargetFramework.Net8_0);
    }

    [Fact]
    public Task Does_not_emit_explicit_IParsable_for_interface_underlying_type()
    {
        return new SnapshotRunner<ValueObjectGenerator>()
            .WithSource("""
                        #nullable enable
                        using System;
                        using System.Diagnostics.CodeAnalysis;
                        using Vogen;

                        namespace Whatever;

                        public interface IMyParsable : IParsable<IMyParsable>
                        {
                            static IMyParsable IParsable<IMyParsable>.Parse(string s, IFormatProvider? provider) =>
                                throw new NotImplementedException();

                            static bool IParsable<IMyParsable>.TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, [MaybeNullWhen(false)] out IMyParsable result)
                            {
                                result = default;
                                return false;
                            }
                        }

                        [ValueObject<IMyParsable>(conversions: Conversions.None, fromPrimitiveCasting: CastOperator.None, toPrimitiveCasting: CastOperator.None)]
                        public partial class MyVo;
                        """)
            .RunOnNet8AndGreater();
    }

    [Fact]
    public Task Dual_public_and_explicit_IParsable_on_underlying_type_preserves_both_paths()
    {
        return new SnapshotRunner<ValueObjectGenerator>()
            .WithSource("""
                        #nullable enable
                        using System;
                        using System.Diagnostics.CodeAnalysis;
                        using Vogen;

                        namespace Whatever;

                        public readonly record struct DualParsable(int Value) : IParsable<DualParsable>
                        {
                            public static DualParsable Parse(string s, IFormatProvider? provider) => new(1);
                            static DualParsable IParsable<DualParsable>.Parse(string s, IFormatProvider? provider) => new(2);

                            public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, [MaybeNullWhen(false)] out DualParsable result)
                            {
                                result = new(1);
                                return s is not null;
                            }

                            static bool IParsable<DualParsable>.TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, [MaybeNullWhen(false)] out DualParsable result)
                            {
                                result = new(2);
                                return s is not null;
                            }
                        }

                        [ValueObject<DualParsable>(conversions: Conversions.None)]
                        public partial struct DualVo;
                        """)
            .RunOnNet8AndGreater();
    }

    [Fact]
    public Task Ref_returning_Parse_on_wrapper_still_emits_explicit_IParsable()
    {
        return new SnapshotRunner<ValueObjectGenerator>()
            .WithSource("""
                        #nullable enable
                        using System;
                        using Vogen;

                        namespace Whatever;

                        [ValueObject<bool>(conversions: Conversions.None)]
                        public partial struct RefParseVo
                        {
                            public static ref RefParseVo Parse(string s, IFormatProvider? provider) =>
                                throw new NotImplementedException();
                        }
                        """)
            .RunOnNet8AndGreater();
    }

    [Fact]
    public Task Does_not_emit_IParsable_for_nullable_TSelf_underlying_type()
    {
        return new SnapshotRunner<ValueObjectGenerator>()
            .WithSource("""
                        #nullable enable
                        using System;
                        using System.Diagnostics.CodeAnalysis;
                        using Vogen;

                        namespace Whatever;

                        public sealed class NullableSelf : IParsable<NullableSelf?>
                        {
                            static NullableSelf? IParsable<NullableSelf?>.Parse(string s, IFormatProvider? provider) => null;

                            static bool IParsable<NullableSelf?>.TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, [MaybeNullWhen(false)] out NullableSelf? result)
                            {
                                result = null;
                                return true;
                            }
                        }

                        [ValueObject<NullableSelf>(conversions: Conversions.None)]
                        public partial class VoNullableSelf;
                        """)
            .RunOnNet8AndGreater();
    }

    [Fact]
    public Task Wrapper_named_provider_with_validation_and_normalization_compiles_cleanly()
    {
        return new SnapshotRunner<ValueObjectGenerator>()
            .WithSource("""
                        #nullable enable
                        using Vogen;

                        namespace Whatever;

                        [ValueObject<bool>(conversions: Conversions.None)]
                        public partial struct @provider
                        {
                            private static bool NormalizeInput(bool value) => value;
                            private static Validation Validate(bool value) => Validation.Ok;
                        }
                        """)
            .RunOnNet8AndGreater();
    }

    [Fact]
    public Task Skip_user_provided_TryParse_method()
    {
        return RunTest(
            """
            using Vogen;
            using System;

            namespace Whatever;

            [ValueObject<int>]
            public partial struct MyClass2
            {
                public static bool TryParse(string input, out MyClass2 s) => throw new NotImplementedException();
            }

            """);
    }

    [Fact]
    public Task Ignores_TryParse_where_last_parameter_is_not_out()
    {
        return RunTest(
            """
            using Vogen;
            using System;

            namespace Whatever;

            [ValueObject<int>]
            public partial struct MyClass2
            {
                public static bool TryParse(string input, MyClass2 s) => throw new NotImplementedException();
            }

            """);
    }

    private static Task RunTest(string source) =>
        new SnapshotRunner<ValueObjectGenerator>()
            .WithSource(source)
            .RunOnAllFrameworks();
        
}