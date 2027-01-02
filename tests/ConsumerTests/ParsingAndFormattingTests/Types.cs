using System.Linq;
// ReSharper disable RedundantRecordClassKeyword
// ReSharper disable ArrangeStaticMemberQualifier

namespace ConsumerTests.ParsingAndFormattingTests;

[ValueObject<decimal>]
public partial struct MyDecimal;


[ValueObject(typeof(int), parsableForPrimitives: ParsableForPrimitives.GenerateNothing)]
public partial struct VoNoParsableNoHoisting;

[ValueObject(typeof(int))]
public partial struct StructIntVoNoValidation;

[ValueObject(typeof(string), parsableForStrings: ParsableForStrings.GenerateMethodsAndInterface  )]
public partial struct VoWithOwnInstanceParseMethod
{
    public VoWithOwnInstanceParseMethod Parse(string s) => VoWithOwnInstanceParseMethod.From(new string(s.Reverse().ToArray()));
}

[ValueObject(typeof(string), parsableForStrings: ParsableForStrings.GenerateMethodsAndInterface  )]
public partial struct VoStringWithOwnStaticParseMethod
{
    public static VoStringWithOwnStaticParseMethod Parse(string s) => VoStringWithOwnStaticParseMethod.From(new string(s.Reverse().ToArray()));
}

[ValueObject(typeof(string), parsableForStrings: ParsableForStrings.GenerateMethodsAndInterface  )]
public partial struct VoStringWithOwnStaticParseMethodWithFormatProvider
{
    public static VoStringWithOwnStaticParseMethodWithFormatProvider Parse(string s, IFormatProvider? p) => VoStringWithOwnStaticParseMethodWithFormatProvider.From(new string(s.Reverse().ToArray()));
}

[ValueObject(typeof(string), parsableForStrings: ParsableForStrings.GenerateMethodsAndInterface  )]
public partial struct VoStringWithOwnStaticParseMethodButReturningDifferentType
{
    public static string Parse(string s, IFormatProvider _) => new(s.Reverse().ToArray());
}

[ValueObject(typeof(int), parsableForPrimitives: ParsableForPrimitives.HoistMethodsAndInterfaces  )]
public partial struct VoIntWithOwnStaticParseMethod
{
    public static VoIntWithOwnStaticParseMethod Parse(string s) => VoIntWithOwnStaticParseMethod.From(int.Parse(new string(s.Reverse().ToArray())));
}

[ValueObject(typeof(int), parsableForPrimitives: ParsableForPrimitives.HoistMethodsAndInterfaces  )]
public partial struct VoIntWithOwnStaticParseMethodWithFormatProvider
{
    public static VoIntWithOwnStaticParseMethodWithFormatProvider Parse(string s, IFormatProvider? p) =>
        VoIntWithOwnStaticParseMethodWithFormatProvider.From(int.Parse(new string(s.Reverse().ToArray())));
}

[ValueObject(typeof(int))]
public partial class ClassIntVoNoValidation;

[ValueObject(typeof(int))]
public partial class RecordClassIntVoNoValidation;

[ValueObject(typeof(int))]
public partial class RecordStructIntVoNoValidation;

[ValueObject<int>]
public partial struct StructIntVo
{
    private static Validation Validate(int input) =>
        input < 100 ? Validation.Ok : Validation.Invalid("must be less than 100");
}

[ValueObject<int>]
public partial record struct RecordStructIntVo
{
    private static Validation Validate(int input) =>
        input < 100 ? Validation.Ok : Validation.Invalid("must be less than 100");
}

[ValueObject<int>]
public partial struct StructIntVoWithNormalization
{
    private static int NormalizeInput(int n) => n / 2;
    
    private static Validation Validate(int input) =>
        input < 100 ? Validation.Ok : Validation.Invalid("must be less than 100");
}

[ValueObject<int>]
public partial class ClassIntVo
{
    private static Validation Validate(int input) =>
        input < 100 ? Validation.Ok : Validation.Invalid("must be less than 100");
}

[ValueObject<int>]
public partial record class RecordClassIntVo
{
    private static Validation Validate(int input) =>
        input < 100 ? Validation.Ok : Validation.Invalid("must be less than 100");
}

[ValueObject(typeof(byte))]
public partial struct ByteVo;

[ValueObject(typeof(bool))]
public partial struct StructBoolVo;

[ValueObject(typeof(bool))]
public partial struct RecordStructBoolVo;

[ValueObject(typeof(bool))]
public partial class ClassBoolVo;

[ValueObject(typeof(bool))]
public partial record class RecordClassBoolVo;

[ValueObject(typeof(char))]
public partial struct CharVo;

[ValueObject(typeof(decimal))]
public partial struct DecimalVo;

[ValueObject(typeof(double))]
public partial struct DoubleVo;

public class C : IParsable<C>
{
    public static C Parse(string s, IFormatProvider? provider) => throw new NotImplementedException();

    public static bool TryParse(string? s, IFormatProvider? provider, out C result) => throw new NotImplementedException();
}

[ValueObject<C>]
public partial struct MyCustomVo;

public readonly record struct ExplicitOnlyUnderlying(int Number)
    : IParsable<ExplicitOnlyUnderlying>,
      ISpanParsable<ExplicitOnlyUnderlying>,
      IUtf8SpanParsable<ExplicitOnlyUnderlying>
{
    static ExplicitOnlyUnderlying IParsable<ExplicitOnlyUnderlying>.Parse(string s, IFormatProvider? provider) =>
        new(int.Parse(s, provider));

    static bool IParsable<ExplicitOnlyUnderlying>.TryParse(
        [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] string? s,
        IFormatProvider? provider,
        [System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out ExplicitOnlyUnderlying result)
    {
        if (int.TryParse(s, provider, out var n))
        {
            result = new(n);
            return true;
        }

        result = default;
        return false;
    }

    static ExplicitOnlyUnderlying ISpanParsable<ExplicitOnlyUnderlying>.Parse(ReadOnlySpan<char> s, IFormatProvider? provider) =>
        new(int.Parse(s, provider));

    static bool ISpanParsable<ExplicitOnlyUnderlying>.TryParse(
        ReadOnlySpan<char> s,
        IFormatProvider? provider,
        [System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out ExplicitOnlyUnderlying result)
    {
        if (int.TryParse(s, provider, out var n))
        {
            result = new(n);
            return true;
        }

        result = default;
        return false;
    }

    static ExplicitOnlyUnderlying IUtf8SpanParsable<ExplicitOnlyUnderlying>.Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider) =>
        new(int.Parse(utf8Text, provider));

    static bool IUtf8SpanParsable<ExplicitOnlyUnderlying>.TryParse(
        ReadOnlySpan<byte> utf8Text,
        IFormatProvider? provider,
        [System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out ExplicitOnlyUnderlying result)
    {
        if (int.TryParse(utf8Text, provider, out var n))
        {
            result = new(n);
            return true;
        }

        result = default;
        return false;
    }
}

[ValueObject<ExplicitOnlyUnderlying>(conversions: Conversions.None)]
public readonly partial record struct ExplicitOnlyStructVo
{
    private static ExplicitOnlyUnderlying NormalizeInput(ExplicitOnlyUnderlying input) => new(input.Number / 2);

    private static Validation Validate(ExplicitOnlyUnderlying input) =>
        input.Number < 100 ? Validation.Ok : Validation.Invalid("must be less than 100");
}

[ValueObject<ExplicitOnlyUnderlying>(conversions: Conversions.None)]
public partial class ExplicitOnlyClassVo
{
    private static Validation Validate(ExplicitOnlyUnderlying input) =>
        input.Number < 100 ? Validation.Ok : Validation.Invalid("must be less than 100");
}

public interface IStaticDimParsable<TSelf> : ISpanParsable<TSelf>
    where TSelf : IStaticDimParsable<TSelf>
{
    static abstract TSelf Parse(ReadOnlySpan<char> s);
    static abstract bool TryParse(ReadOnlySpan<char> s, [System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out TSelf result);

    static TSelf IParsable<TSelf>.Parse(string s, IFormatProvider? provider) =>
        TSelf.Parse(s.AsSpan());

    static bool IParsable<TSelf>.TryParse(
        [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] string? s,
        IFormatProvider? provider,
        [System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out TSelf result)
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

    static bool ISpanParsable<TSelf>.TryParse(
        ReadOnlySpan<char> s,
        IFormatProvider? provider,
        [System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out TSelf result) =>
        TSelf.TryParse(s, out result);
}

public readonly record struct StaticDimUnderlying(string Raw) : IStaticDimParsable<StaticDimUnderlying>
{
    public static StaticDimUnderlying Parse(ReadOnlySpan<char> s) =>
        TryParse(s, out var r) ? r : throw new FormatException("Invalid format.");

    public static bool TryParse(ReadOnlySpan<char> s, [System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out StaticDimUnderlying result)
    {
        if (s.IndexOf('.') <= 0 || s.IndexOf('.') == s.Length - 1)
        {
            result = default;
            return false;
        }

        result = new(s.ToString());
        return true;
    }
}

[ValueObject<StaticDimUnderlying>(conversions: Conversions.None)]
public readonly partial record struct StaticDimVo;

public sealed record ExplicitRefUnderlying(string Raw) : IParsable<ExplicitRefUnderlying>
{
    static ExplicitRefUnderlying IParsable<ExplicitRefUnderlying>.Parse(string s, IFormatProvider? provider) =>
        string.IsNullOrWhiteSpace(s) ? throw new FormatException("Empty.") : new(s);

    static bool IParsable<ExplicitRefUnderlying>.TryParse(
        [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] string? s,
        IFormatProvider? provider,
        [System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out ExplicitRefUnderlying result)
    {
        if (string.IsNullOrWhiteSpace(s))
        {
            result = default;
            return false;
        }

        result = new(s);
        return true;
    }
}

[ValueObject<ExplicitRefUnderlying>(conversions: Conversions.None)]
public partial class ExplicitRefClassVo
{
    private static ExplicitRefUnderlying NormalizeInput(ExplicitRefUnderlying input) => new(input.Raw.Trim());

    private static Validation Validate(ExplicitRefUnderlying input) =>
        input.Raw.Length >= 3 ? Validation.Ok : Validation.Invalid("too short");
}

public readonly record struct MixedParsableUnderlying(int Number) : IParsable<MixedParsableUnderlying>
{
    public static MixedParsableUnderlying Parse(string s, IFormatProvider? provider) => new(int.Parse(s, provider));

    static bool IParsable<MixedParsableUnderlying>.TryParse(
        [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] string? s,
        IFormatProvider? provider,
        [System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out MixedParsableUnderlying result)
    {
        if (int.TryParse(s, provider, out var n))
        {
            result = new(n);
            return true;
        }

        result = default;
        return false;
    }
}

[ValueObject<MixedParsableUnderlying>(conversions: Conversions.None)]
public readonly partial record struct MixedParsableVo;

[ValueObject<ExplicitOnlyUnderlying>(conversions: Conversions.None)]
public readonly partial record struct ExplicitWithUserParseOverrideVo
{
    public static ExplicitWithUserParseOverrideVo Parse(string s, IFormatProvider? provider) =>
        From(new ExplicitOnlyUnderlying(int.Parse(s, provider) * 10));
}

public readonly record struct DualPublicAndExplicitUnderlying(int Number) : IParsable<DualPublicAndExplicitUnderlying>
{
    public static DualPublicAndExplicitUnderlying Parse(string s, IFormatProvider? provider) => new(1);

    static DualPublicAndExplicitUnderlying IParsable<DualPublicAndExplicitUnderlying>.Parse(string s, IFormatProvider? provider) => new(2);

    public static bool TryParse(
        [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] string? s,
        IFormatProvider? provider,
        [System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out DualPublicAndExplicitUnderlying result)
    {
        result = new(1);
        return s is not null;
    }

    static bool IParsable<DualPublicAndExplicitUnderlying>.TryParse(
        [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] string? s,
        IFormatProvider? provider,
        [System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out DualPublicAndExplicitUnderlying result)
    {
        result = new(2);
        return s is not null;
    }
}

[ValueObject<DualPublicAndExplicitUnderlying>(conversions: Conversions.None)]
public readonly partial record struct DualPublicAndExplicitVo;

public readonly record struct Utf8OnlyExplicitUnderlying(int Number) : IUtf8SpanParsable<Utf8OnlyExplicitUnderlying>
{
    static Utf8OnlyExplicitUnderlying IUtf8SpanParsable<Utf8OnlyExplicitUnderlying>.Parse(ReadOnlySpan<byte> utf8Text, IFormatProvider? provider) =>
        new(int.Parse(utf8Text, provider));

    static bool IUtf8SpanParsable<Utf8OnlyExplicitUnderlying>.TryParse(
        ReadOnlySpan<byte> utf8Text,
        IFormatProvider? provider,
        [System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out Utf8OnlyExplicitUnderlying result)
    {
        if (int.TryParse(utf8Text, provider, out var n))
        {
            result = new(n);
            return true;
        }

        result = default;
        return false;
    }
}

[ValueObject<Utf8OnlyExplicitUnderlying>(conversions: Conversions.None)]
public readonly partial record struct Utf8OnlyExplicitVo;

[ValueObject<System.Numerics.Complex>(conversions: Conversions.None)]
public readonly partial record struct ComplexVo;

[ValueObject<string>(parsableForStrings: ParsableForStrings.GenerateNothing, conversions: Conversions.None)]
public partial struct StringVoWithNoParsable;
