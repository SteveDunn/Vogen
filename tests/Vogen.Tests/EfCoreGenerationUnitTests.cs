using System;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Vogen.Generators.Conversions;
using Xunit;

namespace Vogen.Tests;

public class EfCoreGenerationUnitTests
{
    [Theory]
    [InlineData(true, typeof(uint), "System.UInt32")]
    [InlineData(false, typeof(uint), "System.UInt32")]
    [InlineData(true, typeof(string), "System.String")]
    [InlineData(false, typeof(string), "System.String")]
    public void Inner_converter_and_comparer_expose_public_static_methods_for_known_primitives(
        bool isValueType,
        Type underlyingClrType,
        string expectedUnderlyingType)
    {
        var voDeclaration = isValueType
            ? "public readonly partial struct MyVo;"
            : "public partial class MyVo;";

        var compilation = CreateCompilation(voDeclaration);
        var underlyingSymbol = compilation.GetTypeByMetadataName(underlyingClrType.FullName!)!;
        var voSymbol = compilation.GetTypeByMetadataName("MyVo")!;

        var generated = GenerateEfCoreTypes.GenerateInner(underlyingSymbol, isValueType, voSymbol);

        generated.Should().Contain($"ValueConverter<MyVo, {expectedUnderlyingType}>");
        generated.Should().Contain("value => Deserialize(value)");
        generated.Should().Contain($"public static MyVo Deserialize({expectedUnderlyingType} value) => MyVo.__Deserialize(value);");
        generated.Should().NotContain("value => MyVo.__Deserialize(value)");

        generated.Should().Contain("(left, right) => DoCompare(left, right)");
        generated.Should().Contain("instance => DoGetHashCode(instance)");
        generated.Should().Contain("public static bool DoCompare(MyVo left, MyVo right)");
        generated.Should().Contain("public static int DoGetHashCode(MyVo instance)");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Inner_converter_and_comparer_expose_public_static_methods_for_custom_underlying_types(bool isValueType)
    {
        var voDeclaration = isValueType
            ? "public readonly partial struct MyVo;"
            : "public partial class MyVo;";

        var compilation = CreateCompilation(
            "public record CustomKey(int A, string B);",
            voDeclaration);
        var underlyingSymbol = compilation.GetTypeByMetadataName("CustomKey")!;
        var voSymbol = compilation.GetTypeByMetadataName("MyVo")!;

        var generated = GenerateEfCoreTypes.GenerateInner(underlyingSymbol, isValueType, voSymbol);

        generated.Should().Contain("ValueConverter<MyVo, global::System.String>");
        generated.Should().Contain("text => Deserialize(global::System.Text.Json.JsonSerializer.Deserialize<CustomKey>");
        generated.Should().Contain("public static MyVo Deserialize(CustomKey value) => MyVo.__Deserialize(value);");
        generated.Should().NotContain("text => MyVo.__Deserialize(");

        generated.Should().Contain("(left, right) => DoCompare(left, right)");
        generated.Should().Contain("instance => DoGetHashCode(instance)");
        generated.Should().Contain("public static bool DoCompare(MyVo left, MyVo right)");
        generated.Should().Contain("public static int DoGetHashCode(MyVo instance)");
    }

    [Theory]
    [InlineData(true, typeof(uint), "System.UInt32")]
    [InlineData(false, typeof(string), "System.String")]
    public void Marker_converter_and_comparer_expose_public_static_methods_for_known_primitives(
        bool isValueType,
        Type underlyingClrType,
        string expectedUnderlyingType)
    {
        var voDeclaration = isValueType
            ? "public readonly partial struct MyVo;"
            : "public partial class MyVo;";

        var compilation = CreateCompilation(
            voDeclaration,
            "public partial class EfCoreConverters;");
        var underlyingSymbol = compilation.GetTypeByMetadataName(underlyingClrType.FullName!)!;
        var voSymbol = compilation.GetTypeByMetadataName("MyVo")!;
        var markerSymbol = compilation.GetTypeByMetadataName("EfCoreConverters")!;

        var props = new MarkerAttributeProperties(ConversionMarkerKind.EFCore, voSymbol, underlyingSymbol, markerSymbol);
        var generated = GenerateEfCoreTypes.GenerateBodyForAMarkerClass(props);

        generated.Should().Contain($"ValueConverter<MyVo, {expectedUnderlyingType}>");
        generated.Should().Contain("value => Deserialize(value)");
        generated.Should().Contain($"public static MyVo Deserialize({expectedUnderlyingType} value) => UnsafeDeserialize(default, value);");

        generated.Should().Contain("(left, right) => DoCompare(left, right)");
        generated.Should().Contain("instance => DoGetHashCode(instance)");
        generated.Should().Contain("public static bool DoCompare(MyVo left, MyVo right)");
        generated.Should().Contain("public static int DoGetHashCode(MyVo instance)");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Marker_converter_and_comparer_expose_public_static_methods_for_custom_underlying_types(bool isValueType)
    {
        var voDeclaration = isValueType
            ? "public readonly partial struct MyVo;"
            : "public partial class MyVo;";

        var compilation = CreateCompilation(
            "public record CustomKey(int A, string B);",
            voDeclaration,
            "public partial class EfCoreConverters;");
        var underlyingSymbol = compilation.GetTypeByMetadataName("CustomKey")!;
        var voSymbol = compilation.GetTypeByMetadataName("MyVo")!;
        var markerSymbol = compilation.GetTypeByMetadataName("EfCoreConverters")!;

        var props = new MarkerAttributeProperties(ConversionMarkerKind.EFCore, voSymbol, underlyingSymbol, markerSymbol);
        var generated = GenerateEfCoreTypes.GenerateBodyForAMarkerClass(props);

        generated.Should().Contain("ValueConverter<MyVo, global::System.String>");
        generated.Should().Contain("text => Deserialize(global::System.Text.Json.JsonSerializer.Deserialize<CustomKey>");
        generated.Should().Contain("public static MyVo Deserialize(CustomKey value) => Call__Deserialize(default, value);");
        generated.Should().NotContain("ProxyForCall__Deserialize");

        generated.Should().Contain("(left, right) => DoCompare(left, right)");
        generated.Should().Contain("instance => DoGetHashCode(instance)");
        generated.Should().Contain("public static bool DoCompare(MyVo left, MyVo right)");
        generated.Should().Contain("public static int DoGetHashCode(MyVo instance)");
    }

    private static CSharpCompilation CreateCompilation(params string[] sources)
    {
        var trees = new SyntaxTree[sources.Length];
        for (int i = 0; i < sources.Length; i++)
        {
            trees[i] = CSharpSyntaxTree.ParseText(sources[i]);
        }

        return CSharpCompilation.Create(
            "TestAssembly",
            trees,
            [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)]);
    }
}
