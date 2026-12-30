using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Vogen.Types;

namespace Vogen;

internal class GenerateCodeForNewtonsoftJsonConverters
{
    private const string _nameSuffix = "NewtonsoftJsonConverter";

    /// <summary>
    /// For each marker class, write a separate file containing a partial class with a manifest property
    /// and a nested Newtonsoft.Json converter class for each marked value object.
    /// </summary>
    /// <param name="context">The source production context.</param>
    /// <param name="compilation">The current compilation.</param>
    /// <param name="markers">All discovered conversion markers.</param>
    public static void GenerateForMarkerClasses(SourceProductionContext context, Compilation compilation, MarkersCollection markers)
    {
        if (!compilation.IsAtLeastCSharp12())
        {
            return;
        }

        foreach (var each in markers.GetByKind(ConversionMarkerKind.NewtonsoftJson))
        {
            GenerateForMarkerClass(context, each);
        }
    }

    private static void GenerateForMarkerClass(SourceProductionContext context, MarkerAndAttributes marker)
    {
        var markerClassSymbol = marker.Symbol;

        string pns = markerClassSymbol.FullUnalisaedNamespace();

        string ns = pns.Length == 0 ? "" : $"namespace {pns};";

        var isPublic = markerClassSymbol.DeclaredAccessibility.HasFlag(Accessibility.Public);
        var accessor = isPublic ? "public" : "internal";

        var sourceCode = $$"""
                  {{GeneratedCodeSegments.Preamble}}

                  {{ns}}

                  {{accessor}} partial class {{markerClassSymbol.Name}}
                  {
                     {{GenerateManifest()}}
                     {{GenerateConverters()}}
                  }

                  """;

        string filename = Util.GetLegalFilenameForMarkerClass(markerClassSymbol, ConversionMarkerKind.NewtonsoftJson);

        Util.AddSourceToContext(filename, context, Util.FormatSource(sourceCode));

        return;

        string GenerateManifest()
        {
            return
                $$"""
                  {{accessor}} static global::Newtonsoft.Json.JsonConverter[] NewtonsoftJsonConverters => new global::Newtonsoft.Json.JsonConverter[]
                  {
                      {{GenerateEach()}}
                  };
                  """;

            string GenerateEach()
            {
                string?[] names = marker.Attributes
                    .Where(x => x.Marker?.Kind is ConversionMarkerKind.NewtonsoftJson)
                    .Select(x =>
                    {
                        if (x.Marker is null)
                        {
                            return null;
                        }

                        string wrapperNameShort = x.Marker.VoSymbol.Name;

                        return $"new {wrapperNameShort}{_nameSuffix}()";
                    })
                    .ToArray();

                return string.Join(", ", names);
            }
        }

        string GenerateConverters()
        {
            StringBuilder sb = new();

            foreach (MarkerPropertiesAndDiagnostics eachAttr in marker.Attributes.Where(
                         m => m.Marker?.Kind is ConversionMarkerKind.NewtonsoftJson))
            {
                // ReSharper disable NullableWarningSuppressionIsUsed
                string generatedSource = GenerateSource(eachAttr.Marker!.VoSymbol, eachAttr.Marker!.UnderlyingTypeSymbol, "public");
                // ReSharper restore NullableWarningSuppressionIsUsed

                sb.AppendLine(
                    $$"""
                          {{generatedSource}}
                      """);
            }

            return sb.ToString();
        }
    }

    private static string GenerateSource(INamedTypeSymbol wrapperSymbol, INamedTypeSymbol underlyingType, string accessor)
    {
        string underlyingFullName = underlyingType.FullNameWithGlobalAlias();
        var wrapperNames = new EscapedSymbolNames(wrapperSymbol);

        EscapedSymbolFullName wrapperFullName = wrapperNames.FullName;

        var className = $"{wrapperNames.ShortName}{_nameSuffix}";

        string readJsonBody = underlyingType.IsValueType
            ? $"""
               var result = serializer.Deserialize<{underlyingFullName}?>(reader);
               return result.HasValue ? Deserialize(result.Value) : null;
               """
            : $"""
               var result = serializer.Deserialize<{underlyingFullName}>(reader);
               return result is not null ? Deserialize(result) : null;
               """;

        return
            $$"""
              {{accessor}} partial class {{className}} : global::Newtonsoft.Json.JsonConverter
              {
                  public override bool CanConvert(global::System.Type objectType)
                  {
                      return objectType == typeof({{wrapperFullName}});
                  }

                  public override void WriteJson(global::Newtonsoft.Json.JsonWriter writer, object? value, global::Newtonsoft.Json.JsonSerializer serializer)
                  {
                      var id = (({{wrapperFullName}})value!).Value;
                      serializer.Serialize(writer, id);
                  }

                  public override object? ReadJson(global::Newtonsoft.Json.JsonReader reader, global::System.Type objectType, object? existingValue, global::Newtonsoft.Json.JsonSerializer serializer)
                  {
                      {{readJsonBody}}
                  }

                  static {{wrapperFullName}} Deserialize({{underlyingFullName}} value) => UnsafeDeserialize(default!, value);

                  [global::System.Runtime.CompilerServices.UnsafeAccessor(global::System.Runtime.CompilerServices.UnsafeAccessorKind.StaticMethod, Name = "__Deserialize")]
                  static extern {{wrapperFullName}} UnsafeDeserialize({{wrapperFullName}} @this, {{underlyingFullName}} value);
              }
              """;
    }
}
