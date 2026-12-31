using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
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
                                      public static bool TryFormatGeneric<T>(T value, Span<char> dest, out int written) where T : ISpanFormattable => value.TryFormat(dest, out written, default, null);

                                      public static ScopeName Exercise()
                                      {
                                          var parsed = ParseGeneric<ScopeName>("A.B");
                                          _ = TryParseGeneric<ScopeName>("A.B".AsSpan(), out _);
                                          Span<char> buf = stackalloc char[16];
                                          _ = TryFormatGeneric(parsed, buf, out _);
                                          return parsed;
                                      }
                                  }
                                  """;

        var parseOptions = new CSharpParseOptions(LanguageVersion.CSharp12);
        SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(userSource, parseOptions);

        string trustedPlatformAssemblies = (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!;
        var references = trustedPlatformAssemblies
            .Split(Path.PathSeparator)
            .Select(path => MetadataReference.CreateFromFile(path))
            .Cast<MetadataReference>()
            .Append(MetadataReference.CreateFromFile(typeof(ValueObjectAttribute).Assembly.Location))
            .ToList();

        var compilation = CSharpCompilation.Create(
            assemblyName: "ParallelGeneratorTest",
            syntaxTrees: [syntaxTree],
            references: references,
            options: new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));

        // Run Vogen alongside a second generator that synthesizes GlobalName's Parse/TryParse/TryFormat/ToString in parallel.
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [new ValueObjectGenerator().AsSourceGenerator(), new MockNotationGenerator().AsSourceGenerator()],
            parseOptions: parseOptions);

        driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation outputCompilation, out ImmutableArray<Diagnostic> generatorDiagnostics);

        generatorDiagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();

        ImmutableArray<Diagnostic> compilationDiagnostics = outputCompilation.GetDiagnostics();
        compilationDiagnostics
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .Should()
            .BeEmpty();
    }

    private sealed class MockNotationGenerator : IIncrementalGenerator
    {
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
            context.RegisterPostInitializationOutput(static ctx =>
            {
                ctx.AddSource(
                    "GlobalName.Notation.g.cs",
                    """
                    #nullable enable
                    using System;
                    using System.Diagnostics.CodeAnalysis;

                    namespace Whatever;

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
