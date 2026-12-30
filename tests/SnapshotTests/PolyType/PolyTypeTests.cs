using System.Threading.Tasks;
using Shared;
using Vogen;

namespace SnapshotTests.PolyType;

public class PolyTypeTests
{
    [Fact]
    public async Task PolyType_support_is_not_generated_without_PolyType_reference()
    {
        var source =
            """
            using System;
            using Vogen;
            
            namespace Whatever;
            
            [ValueObject<int>]
            public partial struct MyId;
            """;

        await new SnapshotRunner<ValueObjectGenerator>()
            .WithSource(source)
            .RunOn(TargetFramework.Net8_0);
    }

    [Fact]
    public async Task PolyType_support_is_generated_with_PolyType_reference()
    {
        var source =
            """
            using System;
            using Vogen;

            // Simulate having PolyType available by defining the attribute
            namespace PolyType
            {
                public class TypeShapeAttribute : System.Attribute
                {
                    public System.Type Marshaler { get; set; }
                    public TypeShapeKind Kind { get; set; }
                }
                
                public enum TypeShapeKind
                {
                    None
                }
                
                public interface IMarshaler<T, TUnderlying>
                {
                    TUnderlying Marshal(T value);
                    T Unmarshal(TUnderlying value);
                }
            }
            
            [ValueObject<int>]
            public partial struct MyId;
            """;

        await new SnapshotRunner<ValueObjectGenerator>()
            .WithSource(source)
            .RunOn(TargetFramework.Net8_0);
    }

    /// <summary>
    /// A class value object over a value type has to hand a null back and forth. The underlying type cannot carry it, so
    /// the surrogate is the nullable underlying type.
    /// </summary>
    [Fact]
    public async Task PolyType_marshaler_of_a_reference_type_value_object_over_a_value_type_allows_nulls()
    {
        var source =
            """
            #nullable enable

            using System;
            using Vogen;

            namespace PolyType
            {
                public class TypeShapeAttribute : System.Attribute
                {
                    public System.Type? Marshaler { get; set; }
                    public TypeShapeKind Kind { get; set; }
                }

                public enum TypeShapeKind
                {
                    None
                }

                public interface IMarshaler<T, TUnderlying>
                {
                    TUnderlying? Marshal(T? value);
                    T? Unmarshal(TUnderlying? value);
                }
            }

            [ValueObject<int>]
            public partial class MyId;
            """;

        await new SnapshotRunner<ValueObjectGenerator>()
            .WithSource(source)
            .RunOn(TargetFramework.Net8_0);
    }

    /// <summary>
    /// A class value object over a reference type has to hand a null back and forth as well. The underlying type already
    /// carries the null, so the surrogate stays the underlying type.
    /// </summary>
    [Fact]
    public async Task PolyType_marshaler_of_a_reference_type_value_object_over_a_reference_type_allows_nulls()
    {
        var source =
            """
            #nullable enable

            using System;
            using Vogen;

            namespace PolyType
            {
                public class TypeShapeAttribute : System.Attribute
                {
                    public System.Type? Marshaler { get; set; }
                    public TypeShapeKind Kind { get; set; }
                }

                public enum TypeShapeKind
                {
                    None
                }

                public interface IMarshaler<T, TUnderlying>
                {
                    TUnderlying? Marshal(T? value);
                    T? Unmarshal(TUnderlying? value);
                }
            }

            [ValueObject<string>]
            public partial class MyString;
            """;

        await new SnapshotRunner<ValueObjectGenerator>()
            .WithSource(source)
            .RunOn(TargetFramework.Net8_0);
    }

    /// <summary>
    /// Compiles the generated marshalers against the real PolyType package. The interface is nullable in both
    /// directions, so this fails to compile if the generated signatures or bodies cannot carry a null.
    /// </summary>
    [Fact]
    public async Task PolyType_marshalers_compile_against_the_real_PolyType_package()
    {
        var source =
            """
            #nullable enable

            using System;
            using Vogen;

            [ValueObject<int>]
            public partial class IntId;

            [ValueObject<string>]
            public partial class StringId;

            [ValueObject<int>]
            public partial struct StructId;
            """;

        await new SnapshotRunner<ValueObjectGenerator>()
            .WithSource(source)
            .WithPackage(new NuGetPackage("PolyType", "1.0.0", "lib/netstandard2.0/"))
            .RunOn(TargetFramework.Net8_0);
    }

    /// <summary>
    /// A struct value object keeps the non-nullable marshaler from before this change.
    /// </summary>
    [Fact]
    public async Task PolyType_marshaler_of_a_value_type_value_object_is_unchanged()
    {
        var source =
            """
            #nullable enable

            using System;
            using Vogen;

            namespace PolyType
            {
                public class TypeShapeAttribute : System.Attribute
                {
                    public System.Type? Marshaler { get; set; }
                    public TypeShapeKind Kind { get; set; }
                }

                public enum TypeShapeKind
                {
                    None
                }

                public interface IMarshaler<T, TUnderlying>
                {
                    TUnderlying? Marshal(T? value);
                    T? Unmarshal(TUnderlying? value);
                }
            }

            [ValueObject<int>]
            public partial struct MyId;
            """;

        await new SnapshotRunner<ValueObjectGenerator>()
            .WithSource(source)
            .RunOn(TargetFramework.Net8_0);
    }
}
