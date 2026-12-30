# ValueObjectAttribute

`ValueObjectAttribute` marks a `partial` class or struct as a Vogen value object so that the source generator can augment it with equality, creation barriers, validation, and any configured conversions.

Vogen also provides a few related attributes for assembly-wide defaults, predefined instances, and cross-project converter generation. All attributes live in the `Vogen` namespace.

## `ValueObjectAttribute` and `ValueObjectAttribute<T>`

Both the non-generic and generic forms can be applied once to a `class` or `struct` (`[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = false)]`):

* **`ValueObjectAttribute<T>`** (C# 11+): Inherits from `ValueObjectAttribute` and supplies `typeof(T)` as the underlying primitive type.
* **`ValueObjectAttribute`**: Takes an optional `underlyingType` parameter (useful on older C# versions or when passing `typeof(...)` explicitly).

<note>
Both classes expose two constructor overloads for binary compatibility: the original overload with optional default values, and a second overload that adds <code>stringDefaultComparison</code> without parameter defaults.
</note>

### Usage Examples

Using the generic attribute (recommended on C# 11+):

```c#
[ValueObject<int>]
public readonly partial struct CustomerId { }
```

With configuration parameters:

```c#
[ValueObject<string>(
    conversions: Conversions.SystemTextJson | Conversions.TypeConverter,
    throws: typeof(MyValidationException),
    toPrimitiveCasting: CastOperator.Implicit,
    fromPrimitiveCasting: CastOperator.None)]
public readonly partial struct EmailAddress { }
```

Using the non-generic attribute:

```c#
[ValueObject(underlyingType: typeof(int))]
public readonly partial struct OrderId { }
```

Using the `stringDefaultComparison` overload (all parameters are required on this overload because it has no default parameter values):

```c#
[ValueObject<string>(
    Conversions.Default,
    null,
    Customizations.None,
    DeserializationStrictness.AllowValidAndKnownInstances,
    DebuggerAttributeGeneration.Default,
    ComparisonGeneration.Default,
    StringComparersGeneration.Unspecified,
    CastOperator.Unspecified,
    CastOperator.Unspecified,
    ParsableForStrings.Unspecified,
    ParsableForPrimitives.Unspecified,
    TryFromGeneration.Unspecified,
    IsInitializedMethodGeneration.Unspecified,
    PrimitiveEqualityGeneration.Unspecified,
    NumericsGeneration.Unspecified,
    StringComparisonDefault.OrdinalIgnoreCase)]
public readonly partial struct CaseInsensitiveCode { }
```

### Constructor Parameters

For parameters whose attribute default is `Unspecified` or `Default`, Vogen merges the attribute value with any assembly-level [`VogenDefaultsAttribute`](#vogendefaultsattribute) and finally falls back to the resolved default listed below. See [Configuration](Configuration.md) for more detail on each option.

| Parameter | Type | Attribute Default | Resolved Default | Description |
| --- | --- | --- | --- | --- |
| `underlyingType` *(non-generic only)* | `Type?` | `null` | `typeof(int)` | The type of the primitive being wrapped. Omitted on `ValueObjectAttribute<T>`, which passes `typeof(T)`. |
| `conversions` | `Conversions` | `Conversions.Unspecified` | `Conversions.Default` | Conversion code to generate (type converters, `System.Text.Json`, `Newtonsoft.Json`, Dapper, EF Core, etc.). See [Integrations](Integration.md). |
| `throws` | `Type?` | `null` | `typeof(ValueObjectValidationException)` | Exception type thrown when validation fails. |
| `customizations` | `Customizations` | `Customizations.None` | `Customizations.None` | Flags for small opt-in behaviors (e.g., `AddFactoryMethodForGuids`, `GenerateLinqPadToDump`, `ManuallyRegisterBsonSerializers`, `TreatNumberAsStringInSystemTextJson`). |
| `deserializationStrictness` | `DeserializationStrictness` | `DeserializationStrictness.AllowValidAndKnownInstances` | `DeserializationStrictness.AllowValidAndKnownInstances` | Controls how strict deserialization is (e.g., allowing known instances, running `Validate`, or disallowing nulls in `System.Text.Json`). |
| `debuggerAttributes` | `DebuggerAttributeGeneration` | `DebuggerAttributeGeneration.Default` | `DebuggerAttributeGeneration.Full` | Level of debugger attributes generated (`DebuggerDisplay` and debugger proxy type). Useful for IDEs that do not support all of them. |
| `comparison` | `ComparisonGeneration` | `ComparisonGeneration.Default` | `ComparisonGeneration.UseUnderlying` | Controls comparison code generation, such as hoisting `IComparable` implementations from the primitive. |
| `stringComparers` | `StringComparersGeneration` | `StringComparersGeneration.Unspecified` | `StringComparersGeneration.Omit` | Controls generation of string comparer code. |
| `toPrimitiveCasting` | `CastOperator` | `CastOperator.Unspecified` | `CastOperator.Explicit` | Controls cast operator generation from the value object to the primitive (`Explicit`, `Implicit`, or `None`). |
| `fromPrimitiveCasting` | `CastOperator` | `CastOperator.Unspecified` | `CastOperator.Explicit` | Controls cast operator generation from the primitive to the value object (`Explicit`, `Implicit`, or `None`). |
| `parsableForStrings` | `ParsableForStrings` | `ParsableForStrings.Unspecified` | `ParsableForStrings.GenerateMethodsAndInterface` | Controls generation of `IParsable` methods and interface for string parsing. |
| `parsableForPrimitives` | `ParsableForPrimitives` | `ParsableForPrimitives.Unspecified` | `ParsableForPrimitives.HoistMethodsAndInterfaces` | Controls hoisting/generation of `Parse` and `TryParse` methods and interfaces from primitives. |
| `tryFromGeneration` | `TryFromGeneration` | `TryFromGeneration.Unspecified` | `TryFromGeneration.GenerateBoolAndErrorOrMethods` | Controls which `TryFrom` method overloads are generated. |
| `isInitializedMethodGeneration` | `IsInitializedMethodGeneration` | `IsInitializedMethodGeneration.Unspecified` | `IsInitializedMethodGeneration.Generate` | Controls whether an `IsInitialized()` method is generated. |
| `primitiveEqualityGeneration` | `PrimitiveEqualityGeneration` | `PrimitiveEqualityGeneration.Unspecified` | `PrimitiveEqualityGeneration.GenerateOperatorsAndMethods` | Controls whether equality operators and methods for comparing directly to the underlying primitive (e.g., `vo == 123`) are generated. |
| `numericsGeneration` | `NumericsGeneration` | `NumericsGeneration.Unspecified` | `NumericsGeneration.Omit` | Controls generation of numeric interfaces (`INumber<T>` or `INumberBase<T>` depending on the underlying type). Requires C# 11+. |
| `stringDefaultComparison` *(overload only)* | `StringComparisonDefault` | *(no default)* | `StringComparisonDefault.Omit` | Default string comparison used for `==`, `Equals`, and `GetHashCode` on string-backed value objects (`Ordinal`, `OrdinalIgnoreCase`, `CurrentCulture`, `CurrentCultureIgnoreCase`, `InvariantCulture`, `InvariantCultureIgnoreCase`, or `Omit`). |

## Other Vogen Attributes

### `VogenDefaultsAttribute`

Applied once at the assembly level (`[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false)]`) to configure default values for all value objects in a project:

```c#
[assembly: VogenDefaults(
    underlyingType: typeof(int),
    conversions: Conversions.Default,
    throws: typeof(ValueObjectValidationException))]
```

It shares most parameters with `ValueObjectAttribute` (excluding `comparison` and `stringComparers`), has explicit attribute defaults on `toPrimitiveCasting` (`CastOperator.Explicit`), `fromPrimitiveCasting` (`CastOperator.Explicit`), `parsableForStrings` (`ParsableForStrings.GenerateMethodsAndInterface`), and `parsableForPrimitives` (`ParsableForPrimitives.HoistMethodsAndInterfaces`), and adds the following assembly-only parameters:

| Parameter | Type | Attribute Default | Resolved Default | Description |
| --- | --- | --- | --- | --- |
| `disableStackTraceRecordingInDebug` | `bool` | `false` | `false` | Disables recording a stack trace in Debug builds when a value object is created in an uninitialized state. |
| `systemTextJsonConverterFactoryGeneration` | `SystemTextJsonConverterFactoryGeneration` | `SystemTextJsonConverterFactoryGeneration.Unspecified` | `SystemTextJsonConverterFactoryGeneration.Generate` | Controls generation of the `System.Text.Json` converter factory (useful for AOT/trimmed scenarios). |
| `staticAbstractsGeneration` | `StaticAbstractsGeneration` | `StaticAbstractsGeneration.Unspecified` | `StaticAbstractsGeneration.Omit` | Controls generation of static abstract interfaces. |
| `openApiSchemaCustomizations` | `OpenApiSchemaCustomizations` | `OpenApiSchemaCustomizations.Unspecified` | `OpenApiSchemaCustomizations.Omit` | Controls generation of OpenAPI helpers such as a Swashbuckle schema filter. |
| `explicitlySpecifyTypeInValueObject` | `bool` | `false` | `false` | Requires every `ValueObject` attribute to explicitly specify the primitive type. |

Like `ValueObjectAttribute`, `VogenDefaultsAttribute` also provides a second constructor overload that adds `stringDefaultComparison` (`StringComparisonDefault`, no default parameter value, resolved default `Omit`).

See [Configuration](Configuration.md) for a full walkthrough of assembly-level defaults.

### `InstanceAttribute`

Applied to a value object `class` or `struct` to declare predefined named instances. It can be applied multiple times (`[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = true)]`).

Constructor:

```c#
public InstanceAttribute(string name, object value, string tripleSlashComment = "")
```

| Parameter / Property | Type | Default | Description |
| --- | --- | --- | --- |
| `name` / `Name` | `string` | *(required)* | Name of the generated static instance member. |
| `value` / `Value` | `object` | *(required)* | Underlying primitive value for the instance. |
| `tripleSlashComment` / `TripleSlashComment` | `string` | `""` | Optional XML documentation comment emitted on the generated member. |

Example:

```c#
[ValueObject<int>]
[Instance("Unspecified", -1, "Represents an unspecified age.")]
[Instance("Minimum", 0)]
public readonly partial struct Age { }
```

### Cross-Project Conversion Marker Attributes

When you want generated serializers or converters to live in a separate project from your domain value objects, apply one or more marker attributes to a `partial class` (`[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]`). All marker attributes inherit from `ConversionMarkerAttribute`.

| Attribute | Base Type | Description |
| --- | --- | --- |
| `ConversionMarkerAttribute` | `Attribute` | Base marker attribute class for cross-project conversion generation. |
| `EfCoreConverterAttribute<T>` | `ConversionMarkerAttribute` | Generates an Entity Framework Core value converter for value object `T`. |
| `MessagePackAttribute<T>` | `ConversionMarkerAttribute` | Generates a MessagePack formatter for value object `T`. |
| `BsonSerializerAttribute<T>` | `ConversionMarkerAttribute` | Generates a BSON serializer for value object `T`. |
| `OpenApiMarkerAttribute<T>` | `ConversionMarkerAttribute` | Generates an OpenAPI schema registration for value object `T` (OpenAPI version 2.0 and greater only). |

Example:

```c#
[BsonSerializer<Domain.Name>]
[MessagePack<Domain.Name>]
[EfCoreConverter<Domain.Name>]
[OpenApiMarker<Domain.Name>]
public partial class Conversions;
```

See [Integrations](Integration.md#conversion-code-in-a-different-project) for complete usage and registration examples.

### `MayBeUninitializedAttribute` and `SetsUninitializedMembersAttribute`

Attributes used to configure initialization checks for analyzer rule [`VOG038`](Analyzer-Rules.md#vog038-value-object-member-should-be-initialized):

| Attribute | Target | Description |
| --- | --- | --- |
| `MayBeUninitializedAttribute` | `Field`, `Property` | Suppresses `VOG038` on a value object field or property that is intentionally populated dynamically (for example, by an EF Core interceptor). When placed on an interface or base property, suppression flows down to implementing and overriding properties. |
| `SetsUninitializedMembersAttribute` | `Constructor` | Marks a constructor as initializing all value object members on the containing type (analogous to `SetsRequiredMembersAttribute`), suppressing `VOG038` when members are assigned indirectly via helper methods. |

Example:

```c#
public interface IAuditable
{
    [MayBeUninitialized]
    DateModifiedVo DateModified { get; }
}

public class DbEntity : IAuditable
{
    public DateModifiedVo DateModified { get; private init; }
}
```