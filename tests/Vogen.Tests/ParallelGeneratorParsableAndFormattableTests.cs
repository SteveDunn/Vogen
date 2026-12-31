using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Reflection;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;
using Xunit;

namespace Vogen.Tests;

public class ParallelGeneratorParsableAndFormattableTests
{
    [Fact]
    public void Hoists_IParsable_ISpanParsable_IFormattable_and_ISpanFormattable_when_underlying_members_are_generated_in_parallel()
    {
        const string userSource = """
                                  #nullable enable
                                  using System;
                                  using System.Diagnostics.CodeAnalysis;
                                  using Vogen;

                                  namespace Whatever;

                                  public interface INotation<TSelf> : ISpanParsable<TSelf>, ISpanFormattable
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

                                  public readonly partial record struct GlobalName(string Raw) : INotation<GlobalName>;

                                  [ValueObject<GlobalName>(conversions: Conversions.None)]
                                  public readonly partial record struct ScopeName;

                                  public static class Usage
                                  {
                                      public static T ParseGeneric<T>(string s) where T : ISpanParsable<T> => T.Parse(s, null);
                                      public static bool TryParseGeneric<T>(ReadOnlySpan<char> s, out T? result) where T : ISpanParsable<T> => T.TryParse(s, null, out result);
                                      public static string FormatGeneric<T>(T value) where T : ISpanFormattable
                                      {
                                          Span<char> buf = stackalloc char[16];
                                          if (!value.TryFormat(buf, out int written, default, null))
                                          {
                                              throw new InvalidOperationException("TryFormat failed");
                                          }
                                          return new string(buf.Slice(0, written)) + "|" + value.ToString(null, null);
                                      }

                                      public static string Exercise()
                                      {
                                          var parsed = ParseGeneric<ScopeName>("A.B");
                                          if (!TryParseGeneric<ScopeName>("C.D".AsSpan(), out var spanParsed))
                                          {
                                              throw new InvalidOperationException("TryParse failed");
                                          }

                                          return FormatGeneric(parsed) + ";" + FormatGeneric(spanParsed);
                                      }
                                  }
                                  """;

        (Compilation outputCompilation, string generatedVoSource) = RunParallelGenerators(
            userSource,
            "Whatever",
            "ScopeName");

        // Verify the true parallel-generator fallback emitted explicit IFormattable and ISpanFormattable members.
        generatedVoSource.Should().Contain("global::System.IFormattable.ToString(");
        generatedVoSource.Should().Contain("global::System.ISpanFormattable.TryFormat(");
        generatedVoSource.Should().Contain("global::System.IParsable<ScopeName>.Parse(");
        generatedVoSource.Should().Contain("global::System.ISpanParsable<ScopeName>.TryParse(");

        // Execute the compiled assembly at runtime to verify dispatch works end-to-end.
        string result = InvokeStaticMethod<string>(outputCompilation, "Whatever.Usage", "Exercise");
        result.Should().Be("A.B|A.B;C.D|C.D");
    }

    [Fact]
    public void Parallel_generator_formatting_fallback_compiles_in_namespace_containing_System()
    {
        const string userSource = """
                                  #nullable enable
                                  using System;
                                  using System.Diagnostics.CodeAnalysis;
                                  using Vogen;

                                  namespace MyApp.System;

                                  public interface INotation<TSelf> : ISpanParsable<TSelf>, ISpanFormattable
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

                                  public readonly partial record struct GlobalName(string Raw) : INotation<GlobalName>;

                                  [ValueObject<GlobalName>(conversions: Conversions.None)]
                                  public readonly partial record struct ScopeName;
                                  """;

        (_, string generatedVoSource) = RunParallelGenerators(
            userSource,
            "MyApp.System",
            "ScopeName");

        generatedVoSource.Should().Contain("(Value as global::System.ISpanFormattable)!");
        generatedVoSource.Should().Contain("(Value as global::System.IFormattable)!");
    }

    [Fact]
    public void Parallel_generator_formatting_fallback_respects_user_provided_ToString_and_TryFormat()
    {
        const string userSource = """
                                  #nullable enable
                                  using System;
                                  using System.Diagnostics.CodeAnalysis;
                                  using Vogen;

                                  namespace Whatever;

                                  public interface INotation<TSelf> : ISpanParsable<TSelf>, ISpanFormattable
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

                                  public readonly partial record struct GlobalName(string Raw) : INotation<GlobalName>;

                                  [ValueObject<GlobalName>(conversions: Conversions.None)]
                                  public readonly partial record struct ScopeName
                                  {
                                      public string ToString(string? format, IFormatProvider? formatProvider) => "USER_TOSTRING";

                                      public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
                                      {
                                          const string text = "USER_TRYFORMAT";
                                          text.AsSpan().CopyTo(destination);
                                          charsWritten = text.Length;
                                          return true;
                                      }
                                  }

                                  public static class Usage
                                  {
                                      public static string Exercise()
                                      {
                                          var vo = ScopeName.From(new GlobalName("UNDERLYING"));
                                          string formatted = ((IFormattable)vo).ToString(null, null);
                                          Span<char> buf = stackalloc char[32];
                                          ((ISpanFormattable)vo).TryFormat(buf, out int written, default, null);
                                          return formatted + "|" + new string(buf.Slice(0, written));
                                      }
                                  }
                                  """;

        (Compilation outputCompilation, string generatedVoSource) = RunParallelGenerators(
            userSource,
            "Whatever",
            "ScopeName");

        generatedVoSource.Should().NotContain("global::System.IFormattable.ToString(");
        generatedVoSource.Should().NotContain("global::System.ISpanFormattable.TryFormat(");

        string result = InvokeStaticMethod<string>(outputCompilation, "Whatever.Usage", "Exercise");
        result.Should().Be("USER_TOSTRING|USER_TRYFORMAT");
    }

    [Fact]
    public void Cross_assembly_protected_internal_Parse_and_TryParse_are_not_hoisted_publicly()
    {
        const string externalAssemblySource = """
                                              #nullable enable
                                              using System;
                                              using System.Diagnostics.CodeAnalysis;

                                              namespace ExternalLib;

                                              public class ExternalExplicit : IParsable<ExternalExplicit>
                                              {
                                                  public string Raw { get; }
                                                  public ExternalExplicit(string raw) => Raw = raw;

                                                  protected internal static ExternalExplicit Parse(string s, IFormatProvider? provider) => new("prot:" + s);
                                                  protected internal static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, [MaybeNullWhen(false)] out ExternalExplicit result)
                                                  {
                                                      if (s is null) { result = null; return false; }
                                                      result = new("prot:" + s);
                                                      return true;
                                                  }

                                                  static ExternalExplicit IParsable<ExternalExplicit>.Parse(string s, IFormatProvider? provider) => new("explicit:" + s);
                                                  static bool IParsable<ExternalExplicit>.TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, [MaybeNullWhen(false)] out ExternalExplicit result)
                                                  {
                                                      if (s is null) { result = null; return false; }
                                                      result = new("explicit:" + s);
                                                      return true;
                                                  }
                                              }
                                              """;

        var parseOptions = new CSharpParseOptions(LanguageVersion.CSharp12);
        List<MetadataReference> baseReferences = GetBaseReferences();

        var externalCompilation = CSharpCompilation.Create(
            assemblyName: "ExternalLib",
            syntaxTrees: [CSharpSyntaxTree.ParseText(externalAssemblySource, parseOptions)],
            references: baseReferences,
            options: new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));

        using var externalStream = new MemoryStream();
        EmitResult externalEmit = externalCompilation.Emit(externalStream);
        externalEmit.Success.Should().BeTrue();
        externalStream.Position = 0;
        MetadataReference externalRef = MetadataReference.CreateFromImage(externalStream.ToArray());

        const string consumerSource = """
                                      #nullable enable
                                      using System;
                                      using ExternalLib;
                                      using Vogen;

                                      namespace ConsumerApp;

                                      [ValueObject<ExternalExplicit>(conversions: Conversions.None)]
                                      public partial class WrappedExternal;

                                      public static class Usage
                                      {
                                          public static T ParseGeneric<T>(string s) where T : IParsable<T> => T.Parse(s, null);
                                          public static string Exercise() => ParseGeneric<WrappedExternal>("ok").Value.Raw;
                                      }
                                      """;

        var consumerCompilation = CSharpCompilation.Create(
            assemblyName: "ConsumerApp",
            syntaxTrees: [CSharpSyntaxTree.ParseText(consumerSource, parseOptions)],
            references: [.. baseReferences, externalRef],
            options: new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [new ValueObjectGenerator().AsSourceGenerator()],
            parseOptions: parseOptions.WithDocumentationMode(DocumentationMode.Diagnose));

        driver.RunGeneratorsAndUpdateCompilation(
            consumerCompilation,
            out Compilation outputCompilation,
            out ImmutableArray<Diagnostic> generatorDiagnostics);

        generatorDiagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
        outputCompilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();

        string generatedSource = outputCompilation.SyntaxTrees
            .Single(t => t.FilePath.Contains("WrappedExternal"))
            .ToString();

        generatedSource.Should().NotContain("public static WrappedExternal Parse(");
        generatedSource.Should().Contain("static WrappedExternal global::System.IParsable<WrappedExternal>.Parse(");
    }

    private static (Compilation OutputCompilation, string GeneratedVoSource) RunParallelGenerators(
        string userSource,
        string ns,
        string voName)
    {
        var parseOptions = new CSharpParseOptions(LanguageVersion.CSharp12, documentationMode: DocumentationMode.Diagnose);
        SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(userSource, parseOptions);

        var compilation = CSharpCompilation.Create(
            assemblyName: "ParallelGeneratorTest",
            syntaxTrees: [syntaxTree],
            references: GetBaseReferences(),
            options: new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable,
                specificDiagnosticOptions:
                [
                    new KeyValuePair<string, ReportDiagnostic>("CS1591", ReportDiagnostic.Suppress),
                ]));

        // Both generators use RegisterSourceOutput, so neither sees the other's generated trees during execution.
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators:
            [
                new ValueObjectGenerator().AsSourceGenerator(),
                new MockParallelNotationGenerator(ns).AsSourceGenerator(),
            ],
            parseOptions: parseOptions);

        driver.RunGeneratorsAndUpdateCompilation(
            compilation,
            out Compilation outputCompilation,
            out ImmutableArray<Diagnostic> generatorDiagnostics);

        generatorDiagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
        outputCompilation.GetDiagnostics()
            .Where(d => d.Severity is DiagnosticSeverity.Error or DiagnosticSeverity.Warning)
            .Should()
            .BeEmpty();

        string generatedVoSource = outputCompilation.SyntaxTrees
            .Single(t => t.FilePath.Contains(voName))
            .ToString();

        return (outputCompilation, generatedVoSource);
    }

    private static List<MetadataReference> GetBaseReferences()
    {
        string trustedPlatformAssemblies = (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!;
        return trustedPlatformAssemblies
            .Split(Path.PathSeparator)
            .Select(path => MetadataReference.CreateFromFile(path))
            .Cast<MetadataReference>()
            .Append(MetadataReference.CreateFromFile(typeof(ValueObjectAttribute).Assembly.Location))
            .ToList();
    }

    private static T InvokeStaticMethod<T>(Compilation compilation, string typeName, string methodName)
    {
        using var ms = new MemoryStream();
        EmitResult emitResult = compilation.Emit(ms);
        emitResult.Success.Should().BeTrue(
            string.Join(Environment.NewLine, emitResult.Diagnostics.Select(d => d.ToString())));

        Assembly assembly = Assembly.Load(ms.ToArray());
        Type type = assembly.GetType(typeName)!;
        MethodInfo method = type.GetMethod(methodName, BindingFlags.Public | BindingFlags.Static)!;
        return (T)method.Invoke(null, null)!;
    }

    private sealed class MockParallelNotationGenerator(string targetNamespace) : IIncrementalGenerator
    {
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            context.RegisterSourceOutput(
                context.CompilationProvider,
                (ctx, _) =>
                {
                    ctx.AddSource(
                        "GlobalName.Notation.g.cs",
                        $$"""
                          #nullable enable
                          using System;
                          using System.Diagnostics.CodeAnalysis;

                          namespace {{targetNamespace}};

                          public readonly partial record struct GlobalName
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

                              public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
                              {
                                  if (Raw.AsSpan().TryCopyTo(destination))
                                  {
                                      charsWritten = Raw.Length;
                                      return true;
                                  }

                                  charsWritten = 0;
                                  return false;
                              }

                              public string ToString(string? format, IFormatProvider? formatProvider) => Raw;
                          }
                          """);
                });
        }
    }
}
