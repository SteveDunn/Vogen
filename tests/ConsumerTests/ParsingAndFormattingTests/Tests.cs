using System.Globalization;
#pragma warning disable CS8625 // Cannot convert null literal to non-nullable reference type.
#pragma warning disable CS8602 // Dereference of a possibly null reference.

namespace ConsumerTests.ParsingAndFormattingTests;

public class Tests
{
    [Fact]
    [UseCulture("en-GB")]
    public void Integers()
    {
        {
            StructIntVoNoValidation.Parse("1024").Should().Be(StructIntVoNoValidation.From(1024));
            StructIntVoNoValidation.Parse("1,024", NumberStyles.AllowThousands).Should().Be(StructIntVoNoValidation.From(1024));
            
            StructIntVoNoValidation.TryParse("1024", out var ivo).Should().BeTrue();
            ivo.Value.Should().Be(1024);
        }
        {
            StructIntVoNoValidation.TryParse("1,000", NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out var ivo).Should().BeTrue();
            ivo.Value.Should().Be(1000);
        }

        
        {
            ClassIntVoNoValidation.Parse("1024").Should().Be(ClassIntVoNoValidation.From(1024));
            ClassIntVoNoValidation.Parse("1,024", NumberStyles.AllowThousands).Should().Be(ClassIntVoNoValidation.From(1024));
            
            ClassIntVoNoValidation.TryParse("1024", out var ivo).Should().BeTrue();
            ivo.Value.Should().Be(1024);
        }
        {
            ClassIntVoNoValidation.TryParse("1,000", NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out var ivo).Should().BeTrue();
            ivo.Value.Should().Be(1000);
        }

        
        {
            RecordClassIntVoNoValidation.Parse("1024").Should().Be(RecordClassIntVoNoValidation.From(1024));
            RecordClassIntVoNoValidation.Parse("1,024", NumberStyles.AllowThousands).Should().Be(RecordClassIntVoNoValidation.From(1024));
            
            RecordClassIntVoNoValidation.TryParse("1024", out var ivo).Should().BeTrue();
            ivo.Value.Should().Be(1024);
        }
        {
            RecordClassIntVoNoValidation.TryParse("1,000", NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out var ivo).Should().BeTrue();
            ivo.Value.Should().Be(1000);
        }

        {
            RecordStructIntVoNoValidation.Parse("1024").Should().Be(RecordStructIntVoNoValidation.From(1024));
            RecordStructIntVoNoValidation.Parse("1,024", NumberStyles.AllowThousands).Should().Be(RecordStructIntVoNoValidation.From(1024));
            
            RecordStructIntVoNoValidation.TryParse("1024", out var ivo).Should().BeTrue();
            ivo.Value.Should().Be(1024);
        }
        {
            RecordStructIntVoNoValidation.TryParse("1,000", NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out var ivo).Should().BeTrue();
            ivo.Value.Should().Be(1000);
        }
    }

    [Fact]
    public void Decimals()
    {
        {
            DecimalVo.Parse("1024.56", NumberStyles.Any, CultureInfo.InvariantCulture).Should().Be(DecimalVo.From(1024.56m));
        }

        {
            DecimalVo.TryParse("1024.56", NumberStyles.Any, CultureInfo.InvariantCulture, out var ivo).Should().BeTrue();
            ivo.Value.Should().Be(1024.56m);
        }

        {
            DecimalVo.TryParse("1,000.25", NumberStyles.Number, CultureInfo.InvariantCulture, out var ivo).Should().BeTrue();
            ivo.Value.Should().Be(1000.25m);
        }

        {
            DecimalVo.TryParse("1.000,25", NumberStyles.Number, new CultureInfo("de"), out var ivo).Should().BeTrue();
            ivo.Value.Should().Be(1000.25m);
        }
    }

    [Fact]
    public void Bytes()
    {
        ByteVo.Parse("12").Should().Be(ByteVo.From(12));
        ByteVo.TryParse("12", out var ivo).Should().BeTrue();
        ivo.Value.Should().Be(12);
    }

    [SkippableIfBuiltWithNoValidationFlagFact]
    public void Bools()
    {
        StructBoolVo.Parse("True").Should().Be(StructBoolVo.From(true));
        
        {
            StructBoolVo.TryParse("True", out var ivo).Should().BeTrue();
            ivo.Value.Should().Be(true);
        }

        {
            StructBoolVo.TryParse("TrueDat", out var ivo).Should().BeFalse();
            Func<bool> a = () => ivo.Value;
            a.Should().ThrowExactly<ValueObjectValidationException>().WithMessage("Use of uninitialized Value Object*");
        }
        
        ClassBoolVo.Parse("True").Should().Be(ClassBoolVo.From(true));
        
        {
            ClassBoolVo.TryParse("True", out var ivo).Should().BeTrue();
            ivo.Value.Should().Be(true);
        }
        
        {
            ClassBoolVo.TryParse("TrueDat", out var ivo).Should().BeFalse();
            Func<bool> a = () => ivo.Value;
            a.Should().NotThrow<ValueObjectValidationException>();
            ivo.Should().Be(null);
        }

        RecordClassBoolVo.Parse("True").Should().Be(RecordClassBoolVo.From(true));
        
        {
            RecordClassBoolVo.TryParse("True", out var ivo).Should().BeTrue();
            ivo.Value.Should().Be(true);
        }
        
        {
            RecordClassBoolVo.TryParse("TrueDat", out var ivo).Should().BeFalse();
            Func<bool> a = () => ivo.Value;
            a.Should().NotThrow<ValueObjectValidationException>();
            ivo.Should().Be(null);
        }
        
        RecordStructBoolVo.Parse("True").Should().Be(RecordStructBoolVo.From(true));
        
        {
            RecordStructBoolVo.TryParse("True", out var ivo).Should().BeTrue();
            ivo.Value.Should().Be(true);
        }
        {
            RecordStructBoolVo.TryParse("TrueDat", out var ivo).Should().BeFalse();
            Func<bool> a = () => ivo.Value;
            a.Should().ThrowExactly<ValueObjectValidationException>().WithMessage("Use of uninitialized Value Object*");
        }
    }

    [Fact]
    public void Chars()
    {
        CharVo.Parse("a").Should().Be(CharVo.From('a'));
        CharVo.TryParse("a", out var ivo).Should().BeTrue();
        ivo.Value.Should().Be('a');
    }

    [Fact]
    public void Double()
    {
        DoubleVo.Parse("123.45", NumberStyles.Any, CultureInfo.InvariantCulture).Should().Be(DoubleVo.From(123.45d));
        DoubleVo.TryParse("123.45", NumberStyles.Any, CultureInfo.InvariantCulture, out var ivo).Should().BeTrue();
        ivo.Value.Should().Be(123.45);
    }

    [SkippableIfBuiltWithNoValidationFlagFact]
    public void When_parsing_fails_for_structs()
    {
        {
            Action a = () => StructIntVo.Parse("fifty");

            a.Should().ThrowExactly<FormatException>();
        }

        {
            StructIntVo.TryParse("fifty", out var ivo).Should().BeFalse();

            Action a = () => _ = ivo.Value;

            a.Should().ThrowExactly<ValueObjectValidationException>().WithMessage("Use of uninitialized Value Object*");
        }
    }

    [SkippableIfBuiltWithNoValidationFlagFact]
    public void When_parsing_fails_for_record_structs()
    {
        {
            Action a = () => RecordStructIntVo.Parse("fifty");

            a.Should().ThrowExactly<FormatException>();
        }

        {
            RecordStructIntVo.TryParse("fifty", out var ivo).Should().BeFalse();

            Action a = () => _ = ivo.Value;

            a.Should().ThrowExactly<ValueObjectValidationException>().WithMessage("Use of uninitialized Value Object*");
        }
    }

    [Fact]
    public void When_parsing_fails_for_classes()
    {
        {
            Action a = () => ClassIntVo.Parse("fifty");

            a.Should().ThrowExactly<FormatException>();
        }

        {
            ClassIntVo.TryParse("fifty", out var ivo).Should().BeFalse();

            ivo.Should().BeNull();
        }
    }

    [Fact]
    public void When_parsing_fails_for_record_classes()
    {
        {
            Action a = () => RecordClassIntVo.Parse("fifty");

            a.Should().ThrowExactly<FormatException>();
        }

        {
            RecordClassIntVo.TryParse("fifty", out var ivo).Should().BeFalse();

            ivo.Should().BeNull();
        }
    }

    [Fact]
    public void When_parsing_succeeds_but_fails_validation_an_exception_is_thrown()
    {
        Action a = () => StructIntVo.Parse("100");

        a.Should().ThrowExactly<ValueObjectValidationException>().WithMessage("must be less than 100");
    }

    [SkippableIfBuiltWithNoValidationFlagFact]
    public void When_try_parse_succeeds_but_fails_validation_a_default_instance_exists_and_try_parse()
    {
        StructIntVo.TryParse("100", out var sut).Should().BeFalse();
        
        Func<int> f = () => sut.Value;
        f.Should().ThrowExactly<ValueObjectValidationException>().WithMessage("Use of uninitialized Value Object*");
    }

    [SkippableIfBuiltWithNoValidationFlagFact]
    public void Try_parse_calls_the_provided_normalize_method()
    {
        {
            // the normalization halves the number, so it passes validation.
            StructIntVoWithNormalization.TryParse("120", out var sut).Should().BeTrue();
            sut.Value.Should().Be(60);
        }

        {
            // the normalization halves the number, but it's so big to start with that it fails validation.
            StructIntVoWithNormalization.TryParse("200", out var sut).Should().BeFalse();

            Func<int> f = () => sut.Value;
            f.Should().ThrowExactly<ValueObjectValidationException>().WithMessage("Use of uninitialized Value Object*");
        }
    }

    [Fact]
    public void With_own_instance_parse_method_it_still_generates_static_method()
    {
        // doesn't really make much sense as an instance method, but
        // we still want to test it.
        var instance = VoWithOwnInstanceParseMethod.From("123");
        instance.Parse("123").Value.Should().Be("321");
    }

    [Fact]
    public void With_own_static_parse_method_it_still_generates_static_method()
    {
        VoStringWithOwnStaticParseMethod.Parse("123").Value.Should().Be("321");
    }

    [Fact]
    public void With_own_static_parse_method_and_format_provider_it_uses_the_one_provided()
    {
        VoStringWithOwnStaticParseMethodWithFormatProvider.Parse("123", CultureInfo.InvariantCulture).Value.Should().Be("321");
    }

    [Fact]
    public void Bool_and_char_wrappers_implement_IParsable_and_ISpanParsable()
    {
        ParseViaIParsable<StructBoolVo>("True").Value.Should().BeTrue();
        TryParseViaIParsable<StructBoolVo>("False", out var b1).Should().BeTrue();
        b1.Value.Should().BeFalse();
        TryParseViaIParsable<StructBoolVo>("not-a-bool", out _).Should().BeFalse();

        ParseViaISpanParsable<ClassBoolVo>("True".AsSpan()).Value.Should().BeTrue();
        TryParseViaISpanParsable<ClassBoolVo>("not-a-bool".AsSpan(), out var b2).Should().BeFalse();
        b2.Should().BeNull();

        ParseViaIParsable<CharVo>("z").Value.Should().Be('z');
        ParseViaISpanParsable<CharVo>("q".AsSpan()).Value.Should().Be('q');
        ParseViaIUtf8SpanParsable<CharVo>("x"u8).Value.Should().Be('x');
        TryParseViaIUtf8SpanParsable<CharVo>("xy"u8, out _).Should().BeFalse();
    }

    [Fact]
    public void Explicit_only_underlying_type_hoists_IParsable_ISpanParsable_and_IUtf8SpanParsable_with_normalization_and_validation()
    {
        // Normalization halves 120 -> 60 (< 100, valid)
        ParseViaIParsable<ExplicitOnlyStructVo>("120").Value.Number.Should().Be(60);
        ParseViaISpanParsable<ExplicitOnlyStructVo>("120".AsSpan()).Value.Number.Should().Be(60);
        ParseViaIUtf8SpanParsable<ExplicitOnlyStructVo>("120"u8).Value.Number.Should().Be(60);

        TryParseViaIParsable<ExplicitOnlyStructVo>("120", out var s1).Should().BeTrue();
        s1.Value.Number.Should().Be(60);

        TryParseViaISpanParsable<ExplicitOnlyStructVo>("120".AsSpan(), out var s2).Should().BeTrue();
        s2.Value.Number.Should().Be(60);

        TryParseViaIUtf8SpanParsable<ExplicitOnlyStructVo>("120"u8, out var s3).Should().BeTrue();
        s3.Value.Number.Should().Be(60);

        // 200 -> normalized to 100 -> fails validation (< 100)
        Action parseInvalid = () => ParseViaIParsable<ExplicitOnlyStructVo>("200");
        parseInvalid.Should().ThrowExactly<ValueObjectValidationException>().WithMessage("must be less than 100");

        TryParseViaIParsable<ExplicitOnlyStructVo>("200", out _).Should().BeFalse();

        // Unparsable input throws FormatException on Parse and returns false/null on class TryParse
        Action parseBadFormat = () => ParseViaIParsable<ExplicitOnlyClassVo>("abc");
        parseBadFormat.Should().ThrowExactly<FormatException>();

        TryParseViaIParsable<ExplicitOnlyClassVo>("200", out var failedClass).Should().BeFalse();
        failedClass.Should().BeNull();
    }

    [SkippableIfBuiltWithNoValidationFlagFact]
    public void Explicit_IParsable_TryParse_validation_failure_leaves_struct_uninitialized()
    {
        TryParseViaIParsable<ExplicitOnlyStructVo>("200", out var failedStruct).Should().BeFalse();
        Func<ExplicitOnlyUnderlying> accessUninitialized = () => failedStruct.Value;
        accessUninitialized.Should().ThrowExactly<ValueObjectValidationException>().WithMessage("Use of uninitialized Value Object*");
    }

    [Fact]
    public void Dual_public_and_explicit_underlying_preserves_distinct_dispatch_paths()
    {
        // Public hoisted methods delegate to underlying's public methods (returns 1).
        DualPublicAndExplicitVo.Parse("x", null).Value.Number.Should().Be(1);
        DualPublicAndExplicitVo.TryParse("x", null, out var direct).Should().BeTrue();
        direct.Value.Number.Should().Be(1);

        // Generic IParsable<T> calls delegate to underlying's explicit IParsable<T> implementation (returns 2).
        ParseViaIParsable<DualPublicAndExplicitVo>("x").Value.Number.Should().Be(2);
        TryParseViaIParsable<DualPublicAndExplicitVo>("x", out var viaInterface).Should().BeTrue();
        viaInterface.Value.Number.Should().Be(2);
    }

    [Fact]
    public void Utf8_only_explicit_and_Complex_hoist_IUtf8SpanParsable()
    {
        ParseViaIUtf8SpanParsable<Utf8OnlyExplicitVo>("99"u8).Value.Number.Should().Be(99);
        TryParseViaIUtf8SpanParsable<Utf8OnlyExplicitVo>("99"u8, out var u).Should().BeTrue();
        u.Value.Number.Should().Be(99);
        TryParseViaIUtf8SpanParsable<Utf8OnlyExplicitVo>("nope"u8, out _).Should().BeFalse();

        ParseViaIUtf8SpanParsable<ComplexVo>("<3; 4>"u8).Value.Should().Be(new System.Numerics.Complex(3, 4));
        TryParseViaIUtf8SpanParsable<ComplexVo>("<3; 4>"u8, out var c).Should().BeTrue();
        c.Value.Should().Be(new System.Numerics.Complex(3, 4));

        // StringVoWithNoParsable must compile cleanly and NOT implement IParsable or ISpanParsable
        StringVoWithNoParsable.From("abc").Value.Should().Be("abc");
        Array.Exists(
                typeof(StringVoWithNoParsable).GetInterfaces(),
                i => i.IsGenericType &&
                     (i.GetGenericTypeDefinition() == typeof(IParsable<>) ||
                      i.GetGenericTypeDefinition() == typeof(ISpanParsable<>)))
            .Should().BeFalse();
    }

    [Fact]
    public void Static_DIM_interface_underlying_type_hoists_IParsable_and_ISpanParsable()
    {
        // Public 1-arg Parse/TryParse still hoisted
        StaticDimVo.Parse("Shenas.Users".AsSpan()).Value.Raw.Should().Be("Shenas.Users");
        StaticDimVo.TryParse("Shenas.Users".AsSpan(), out var direct).Should().BeTrue();
        direct.Value.Raw.Should().Be("Shenas.Users");

        // Explicit IParsable / ISpanParsable via static DIMs on IStaticDimParsable<TSelf>
        ParseViaIParsable<StaticDimVo>("Shenas.Users").Value.Raw.Should().Be("Shenas.Users");
        ParseViaISpanParsable<StaticDimVo>("Shenas.Users".AsSpan()).Value.Raw.Should().Be("Shenas.Users");

        TryParseViaIParsable<StaticDimVo>("Shenas.Users", out var r1).Should().BeTrue();
        r1.Value.Raw.Should().Be("Shenas.Users");

        TryParseViaIParsable<StaticDimVo>("invalid", out _).Should().BeFalse();
        TryParseViaIParsable<StaticDimVo>(null, out _).Should().BeFalse();

        TryParseViaISpanParsable<StaticDimVo>("Goftar.Tickets".AsSpan(), out var r2).Should().BeTrue();
        r2.Value.Raw.Should().Be("Goftar.Tickets");
    }

    [Fact]
    public void Explicit_reference_type_underlying_hoists_IParsable_with_normalization_and_validation()
    {
        ParseViaIParsable<ExplicitRefClassVo>("  hello  ").Value.Raw.Should().Be("hello");

        TryParseViaIParsable<ExplicitRefClassVo>("  world  ", out var ok).Should().BeTrue();
        ok!.Value.Raw.Should().Be("world");

        TryParseViaIParsable<ExplicitRefClassVo>("  ab  ", out var tooShort).Should().BeFalse();
        tooShort.Should().BeNull();

        TryParseViaIParsable<ExplicitRefClassVo>(null, out var nullInput).Should().BeFalse();
        nullInput.Should().BeNull();
    }

    [Fact]
    public void Mixed_public_and_explicit_IParsable_and_user_override_work_via_IParsable()
    {
        MixedParsableVo.Parse("42", CultureInfo.InvariantCulture).Value.Number.Should().Be(42);
        ParseViaIParsable<MixedParsableVo>("42").Value.Number.Should().Be(42);
        TryParseViaIParsable<MixedParsableVo>("42", out var m).Should().BeTrue();
        m.Value.Number.Should().Be(42);

        // User's public Parse multiplies by 10; explicit TryParse delegates to underlying directly.
        ParseViaIParsable<ExplicitWithUserParseOverrideVo>("7").Value.Number.Should().Be(70);
        TryParseViaIParsable<ExplicitWithUserParseOverrideVo>("7", out var u).Should().BeTrue();
        u.Value.Number.Should().Be(7);
    }

    private static T ParseViaIParsable<T>(string s) where T : IParsable<T> =>
        T.Parse(s, CultureInfo.InvariantCulture);

    private static bool TryParseViaIParsable<T>(string? s, out T? result) where T : IParsable<T> =>
        T.TryParse(s, CultureInfo.InvariantCulture, out result);

    private static T ParseViaISpanParsable<T>(ReadOnlySpan<char> s) where T : ISpanParsable<T> =>
        T.Parse(s, CultureInfo.InvariantCulture);

    private static bool TryParseViaISpanParsable<T>(ReadOnlySpan<char> s, out T? result) where T : ISpanParsable<T> =>
        T.TryParse(s, CultureInfo.InvariantCulture, out result);

    private static T ParseViaIUtf8SpanParsable<T>(ReadOnlySpan<byte> utf8) where T : IUtf8SpanParsable<T> =>
        T.Parse(utf8, CultureInfo.InvariantCulture);

    private static bool TryParseViaIUtf8SpanParsable<T>(ReadOnlySpan<byte> utf8, out T? result) where T : IUtf8SpanParsable<T> =>
        T.TryParse(utf8, CultureInfo.InvariantCulture, out result);
}