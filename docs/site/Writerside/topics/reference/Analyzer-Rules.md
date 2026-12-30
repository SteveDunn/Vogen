# Analyzer Rules

Vogen emits diagnostics from both its source generator and its Roslyn analyzers. Errors (`VOGxxx`) prevent code generation or flag prohibited usage; warnings and informational diagnostics advise on configuration, potential bugs, or recommended patterns.

> **Note:** Source-generator `Error` diagnostics are marked `NotConfigurable` and cannot be suppressed via `#pragma warning disable` or `.editorconfig`. Standalone analyzer diagnostics and `Warning`/`Info` diagnostics can be configured or suppressed using standard Roslyn mechanisms.

| ID | Severity | Description |
|----|----------|-------------|
| VOG001 | Error | Types cannot be nested |
| VOG002 | Error | Invalid underlying type (same as value object) |
| VOG003 | Error | Underlying type cannot be a collection |
| VOG004 | Error | Validation method returns incorrect type |
| VOG005 | Error | Validation method must be static |
| VOG006 | Error | `Instance` attribute cannot have null name |
| VOG007 | Error | `Instance` attribute cannot have null value |
| VOG008 | Error | Cannot have user-defined constructors |
| VOG009 | Error | Using `default` of Value Objects is prohibited |
| VOG010 | Error | Using `new` to create Value Objects is prohibited |
| VOG011 | Error | Invalid `Conversions` |
| VOG012 | Error | Custom exception must derive from `System.Exception` |
| VOG013 | Error | Custom exception must have a public `string` constructor |
| VOG014 | Error | `NormalizeInput` must be static |
| VOG015 | Error | `NormalizeInput` returns incorrect type |
| VOG016 | Error | `NormalizeInput` accepts wrong type |
| VOG017 | Error | Types cannot be abstract |
| VOG019 | Error | Invalid `Customizations` |
| VOG020 | Error | `ToString` overrides on records should be sealed |
| VOG021 | Error | Value Objects should be declared in partial types |
| VOG022 | Error | Invalid `DeserializationStrictness` |
| VOG023 | Error | `Instance` attribute has value that cannot be converted |
| VOG024 | Error | Duplicate Value Object found |
| VOG025 | Error | Using reflection to create Value Objects is prohibited |
| VOG026 | Warning | Do not derive from a Vogen attribute |
| VOG027 | Error | Instance fields should be declared as `public` and `static` |
| VOG028 | Info | `NormalizeInput` should take the same primitive type as the value object |
| VOG029 | Error | Explicitly specify the type of primitive being wrapped |
| VOG031 | Error | Types referenced in conversion markers must be value objects |
| VOG032 | Warning | Value objects should not throw exceptions |
| VOG033 | Info | Use `readonly struct` instead of `struct` |
| VOG034 | Error | Comparing primitives with value objects in EF Core expressions |
| VOG035 | Error | Value object referenced in a conversion marker must explicitly specify its primitive type |
| VOG036 | Error | Both implicit and explicit casts specified |
| VOG037 | Warning | `NumericsGeneration.Generate` has no effect |
| VOG038 | Info | Value Object member should be initialized |
| VOG039 | Warning | `StringDefaultComparison` has no effect |
| VOG040 | Error | Calling `GetValueOrDefault()` on a nullable Value Object is prohibited |
| VOG041 | Error | NormalizeParsed method must be static |
| VOG042 | Error | NormalizeParsed method must return a string |
| VOG043 | Error | NormalizeParsed method must take one string parameter |

---

## VOG001: Types cannot be nested

**Severity:** Error (not configurable)

A type decorated with `[ValueObject]` is declared inside another class, struct, or record. Vogen does not support nested value object types.

```c#
// Bad
public class Outer
{
    [ValueObject<int>]
    public partial struct CustomerId;
}

// Good
[ValueObject<int>]
public partial struct CustomerId;
```

**How to fix:** Move the value object type out of its containing type so it is a top-level type in a namespace.

## VOG002: Invalid underlying type

**Severity:** Error (not configurable)

A value object specifies itself as its own underlying type.

```c#
// Bad
[ValueObject<CustomerId>]
public partial struct CustomerId;

// Good
[ValueObject<int>]
public partial struct CustomerId;
```

**How to fix:** Specify a valid primitive or wrapped underlying type instead of the value object type itself.

## VOG003: Underlying type cannot be a collection

**Severity:** Error (not configurable)

The underlying type of a value object is a collection type, which is not supported by Vogen.

**How to fix:** Change the underlying type to a single non-collection value (for example, `int`, `string`, `Guid`, or a custom non-collection type).

## VOG004: Validation returns incorrect type

**Severity:** Error (not configurable)

The `Validate` method on a value object does not return `Vogen.Validation`.

```c#
// Bad
private static bool Validate(int input) => input > 0;

// Good
private static Validation Validate(int input) =>
    input > 0 ? Validation.Ok : Validation.Invalid("Must be positive.");
```

**How to fix:** Change the return type of `Validate` to `Validation` and return `Validation.Ok` or `Validation.Invalid(...)`.

## VOG005: Validation must be static

**Severity:** Error (not configurable)

The `Validate` method on a value object is an instance method rather than `static`.

```c#
// Bad
private Validation Validate(int input) =>
    input > 0 ? Validation.Ok : Validation.Invalid("Must be positive.");

// Good
private static Validation Validate(int input) =>
    input > 0 ? Validation.Ok : Validation.Invalid("Must be positive.");
```

**How to fix:** Add the `static` modifier to the `Validate` method. A code fix (`Make method static`) is also offered via the companion informational diagnostic `AddStaticToExistingValidationMethod`.

## VOG006: Instance attribute cannot have null name

**Severity:** Error (not configurable)

An `[Instance]` attribute on a value object passes `null` as its `name` argument.

```c#
// Bad
[ValueObject<int>]
[Instance(name: null, value: 0)]
public partial struct CustomerId;

// Good
[ValueObject<int>]
[Instance(name: "Unspecified", value: 0)]
public partial struct CustomerId;
```

**How to fix:** Provide a valid non-null C# identifier name for the instance.

## VOG007: Instance attribute cannot have null value

**Severity:** Error (not configurable)

An `[Instance]` attribute on a value object passes `null` as its `value` argument.

```c#
// Bad
[ValueObject<string>]
[Instance(name: "Empty", value: null)]
public partial struct Name;

// Good
[ValueObject<string>]
[Instance(name: "Empty", value: "")]
public partial struct Name;
```

**How to fix:** Provide a non-null value matching (or convertible to) the underlying type.

## VOG008: Cannot have user-defined constructors

**Severity:** Error (not configurable)

A value object defines one or more user constructors. Vogen requires all creation to go through the generated factory methods (such as `From` or `TryFrom`) so that normalization and validation always run.

```c#
// Bad
[ValueObject<int>]
public partial struct CustomerId
{
    public CustomerId(int value) => Value = value;
}

// Good
[ValueObject<int>]
public partial struct CustomerId;

var id = CustomerId.From(42);
```

**How to fix:** Remove the user-defined constructor and construct instances using `From(...)` or `TryFrom(...)`.

## VOG009: Using `default` of Value Objects is prohibited

**Severity:** Error

A value object is created with `default` or `default(MyVo)`, which bypasses normalization and validation and produces an uninitialized instance.

```c#
// Bad
CustomerId id = default;
CustomerId id2 = default(CustomerId);

// Good
CustomerId id = CustomerId.From(1);
```

**How to fix:** Use `From(...)`, `TryFrom(...)`, or a predefined `[Instance]` member instead of `default`. For optional values, use a nullable value object (`CustomerId?`).

**Suppression:** If you intentionally need to suppress this rule, use `#pragma warning disable VOG009` or set `dotnet_diagnostic.VOG009.severity = none` in `.editorconfig`.

## VOG010: Using `new` to create Value Objects is prohibited

**Severity:** Error

A value object is constructed with `new MyVo(...)`, which bypasses normalization and validation.

```c#
// Bad
var id = new CustomerId();

// Good
var id = CustomerId.From(1);
```

**How to fix:** Use `From(...)` or `TryFrom(...)`. The only exception is defining a `public static` field or `public static` getter-only property inside the value object type itself (see [VOG027](#vog027-instance-fields-should-be-declared-as-public-and-static)).

**Suppression:** `#pragma warning disable VOG010` or `.editorconfig` if intentionally required.

## VOG011: Invalid `Conversions`

**Severity:** Error (not configurable)

The `conversions` argument passed to `[ValueObject]` or `[assembly: VogenDefaults]` does not match any valid `Conversions` flag combination.

**How to fix:** Use valid flags from the `Conversions` enum (for example, `Conversions.Default`, `Conversions.SystemTextJson`, `Conversions.EfCoreValueConverter`, or `Conversions.None`).

## VOG012: Custom exception must derive from `System.Exception`

**Severity:** Error (not configurable)

The type specified in `throws: typeof(...)` on `[ValueObject]` or `[assembly: VogenDefaults]` does not derive from `System.Exception`.

```c#
// Bad
[ValueObject<int>(throws: typeof(object))]
public partial struct CustomerId;

// Good
public class InvalidCustomerIdException(string message) : Exception(message);

[ValueObject<int>(throws: typeof(InvalidCustomerIdException))]
public partial struct CustomerId;
```

**How to fix:** Specify a type that inherits from `System.Exception`.

## VOG013: Custom exception must have a valid constructor

**Severity:** Error (not configurable)

The custom exception type specified in `throws: typeof(...)` does not have at least one `public` constructor taking a single `System.String` parameter.

```c#
// Bad
public class InvalidCustomerIdException : Exception { }

// Good
public class InvalidCustomerIdException : Exception
{
    public InvalidCustomerIdException(string message) : base(message) { }
}
```

**How to fix:** Add a `public` constructor with a single `string` parameter to the custom exception type.

## VOG014: `NormalizeInput` must be static

**Severity:** Error (not configurable)

The `NormalizeInput` method on a value object is an instance method rather than `static`.

```c#
// Bad
private string NormalizeInput(string input) => input.Trim();

// Good
private static string NormalizeInput(string input) => input.Trim();
```

**How to fix:** Add the `static` modifier to `NormalizeInput`. A code fix (`Make method static`) is also offered via the companion informational diagnostic `AddStaticToExistingNormalizeInputMethod`.

## VOG015: `NormalizeInput` returns incorrect type

**Severity:** Error (not configurable)

The `NormalizeInput` method does not return the value object's underlying type.

```c#
// Bad
[ValueObject<string>]
public partial struct Name
{
    private static int NormalizeInput(string input) => input.Length;
}

// Good
[ValueObject<string>]
public partial struct Name
{
    private static string NormalizeInput(string input) => input.Trim();
}
```

**How to fix:** Change the return type of `NormalizeInput` to match the underlying type.

## VOG016: `NormalizeInput` accepts wrong type

**Severity:** Error (not configurable)

The `NormalizeInput` method does not accept a single parameter of the value object's underlying type.

```c#
// Bad
[ValueObject<string>]
public partial struct Name
{
    private static string NormalizeInput(int input) => input.ToString();
}

// Good
[ValueObject<string>]
public partial struct Name
{
    private static string NormalizeInput(string input) => input.Trim();
}
```

**How to fix:** Update `NormalizeInput` to take exactly one parameter matching the underlying type.

## VOG017: Types cannot be abstract

**Severity:** Error (not configurable)

A type decorated with `[ValueObject]` is declared `abstract`. Value objects represent concrete wrapped values and cannot be abstract.

**How to fix:** Remove the `abstract` modifier from the type declaration.

## VOG019: Invalid `Customizations`

**Severity:** Error (not configurable)

The `customizations` argument passed to `[ValueObject]` or `[assembly: VogenDefaults]` does not match any valid `Customizations` flag combination.

**How to fix:** Use valid flags from the `Customizations` enum (see [Configuration](Configuration.md)).

## VOG020: `ToString` overrides on records should be sealed

**Severity:** Error (not configurable)

A `ToString()` override on a `record` value object is not marked `sealed`. Sealing it differentiates your override from the compiler-generated `ToString()` method on records.

```c#
// Bad
[ValueObject<int>]
public partial record CustomerId
{
    public override string ToString() => $"Customer-{Value}";
}

// Good
[ValueObject<int>]
public partial record CustomerId
{
    public override sealed string ToString() => $"Customer-{Value}";
}
```

**How to fix:** Add the `sealed` modifier to your `ToString()` override. See [Records — ToString](Records.md#tostring) for more information.

## VOG021: Value Objects should be declared in partial types

**Severity:** Error (not configurable)

A type decorated with `[ValueObject]` is missing the `partial` modifier, so Vogen cannot emit its generated members into the type.

```c#
// Bad
[ValueObject<int>]
public struct CustomerId;

// Good
[ValueObject<int>]
public partial struct CustomerId;
```

**How to fix:** Add the `partial` modifier to the type declaration.

## VOG022: Invalid `DeserializationStrictness`

**Severity:** Error (not configurable)

The `deserializationStrictness` argument passed to `[ValueObject]` or `[assembly: VogenDefaults]` does not match any valid `DeserializationStrictness` value.

**How to fix:** Use a valid value from the `DeserializationStrictness` enum (see [Configuration](Configuration.md)).

## VOG023: Instance attribute has value that cannot be converted

**Severity:** Error (not configurable)

The `value` argument provided in an `[Instance]` attribute cannot be converted to the value object's underlying type.

**How to fix:** Update the `value` argument in `[Instance]` so it matches or can be converted to the underlying type. Check the diagnostic message for the specific conversion failure reason.

## VOG024: Duplicate Value Object found

**Severity:** Error (not configurable)

A type decorated with `[ValueObject]` has duplicate definitions (more than one `[ValueObject]` attribute applied to the same type).

**How to fix:** Remove the duplicate attribute or type definition, or differentiate separate types using namespaces.

## VOG025: Using reflection to create Value Objects is prohibited

**Severity:** Error

Code invokes `Activator.CreateInstance<MyVo>()` or `Activator.CreateInstance(typeof(MyVo))` on a value object type, which bypasses normalization and validation.

```c#
// Bad
var id = Activator.CreateInstance<CustomerId>();
var id2 = (CustomerId)Activator.CreateInstance(typeof(CustomerId))!;

// Good
var id = CustomerId.From(1);
```

**How to fix:** Replace the `Activator.CreateInstance` call with `From(...)` or `TryFrom(...)`.

**Suppression:** `#pragma warning disable VOG025` or `.editorconfig` if intentionally required.

## VOG026: Do not derive from a Vogen attribute

**Severity:** Warning

A type derives from `Vogen.ValueObjectAttribute` or `Vogen.VogenDefaultsAttribute`. Future versions of Vogen may disallow this to enable faster attribute discovery APIs.

**How to fix:** Replace the derived attribute with a C# type alias (`using MyVo = ...;`) or apply `[ValueObject<T>]` directly.

**Suppression:** `#pragma warning disable VOG026` or `.editorconfig`.

## VOG027: Instance fields should be declared as `public` and `static`

**Severity:** Error

Inside a value object, `new` is used to initialize a field or property that is not `public static` (or, for a property, has a setter). Only `public static` fields and `public static` getter-only properties are allowed to use `new` inside a value object.

```c#
// Bad
[ValueObject<int>]
public partial struct CustomerId
{
    private static readonly CustomerId _default = new(0);
}

// Good
[ValueObject<int>]
public partial struct CustomerId
{
    public static readonly CustomerId Unspecified = new(0);
}
```

**How to fix:** Make the field `public static` (or make the property `public static` with no setter), or use `From(...)` instead.

**Suppression:** `#pragma warning disable VOG027` or `.editorconfig`.

## VOG028: `NormalizeInput` should take the same primitive type as the value object

**Severity:** Info

A value object declares a `NormalizeInput` method whose single parameter type does not match the value object's underlying type.

**How to fix:** Change the parameter type of `NormalizeInput` to match the underlying type of the value object.

**Suppression:** `#pragma warning disable VOG028` or `.editorconfig`.

## VOG029: Explicitly specify the type of primitive being wrapped

**Severity:** Error

The global configuration enables `explicitlySpecifyTypeInValueObject: true`, and a value object uses `[ValueObject]` without specifying an underlying type.

```c#
// Bad (when explicitlySpecifyTypeInValueObject: true)
[ValueObject]
public partial struct CustomerId;

// Good
[ValueObject<int>]
public partial struct CustomerId;
```

**How to fix:** Specify the underlying type explicitly using `[ValueObject<T>]` or `[ValueObject(typeof(T))]`, or disable `explicitlySpecifyTypeInValueObject` in `[assembly: VogenDefaults]`.

**Suppression:** `#pragma warning disable VOG029` or `.editorconfig`.

## VOG031: Types referenced in conversion markers must be value objects

**Severity:** Error (not configurable)

A conversion marker class references a target type that is not decorated as a Vogen value object.

**How to fix:** Ensure every type referenced in the conversion marker attribute is decorated with `[ValueObject<T>]` (or `[ValueObject]`).

## VOG032: Value objects should not throw exceptions

**Severity:** Warning

A `throw` statement or `throw` expression appears inside a value object's `Validate` or `NormalizeInput` method. Throwing from these methods can cause surprising side effects—for example, during implicit conversions or `TryFrom` calls.

```c#
// Bad
private static Validation Validate(int input)
{
    if (input <= 0) throw new ArgumentOutOfRangeException(nameof(input));
    return Validation.Ok;
}

// Good
private static Validation Validate(int input) =>
    input > 0 ? Validation.Ok : Validation.Invalid("Must be positive.");
```

**How to fix:** Return `Validation.Invalid(...)` from `Validate` instead of throwing. Let Vogen's generated code throw the configured validation exception when appropriate.

**Suppression:** `#pragma warning disable VOG032` or `.editorconfig`.

## VOG033: Use `readonly struct` instead of `struct`

**Severity:** Info

A `struct` or `record struct` value object is not declared `readonly` (checked when the C# language version is 7.2 or later). Types implementing `System.Xml.Serialization.IXmlSerializable` are excluded.

```c#
// Bad
[ValueObject<int>]
public partial struct CustomerId;

// Good
[ValueObject<int>]
public readonly partial struct CustomerId;
```

**How to fix:** Add the `readonly` modifier to the struct declaration. A code fix (`Make struct readonly`) is provided in `Vogen.CodeFixers`.

**Suppression:** `#pragma warning disable VOG033` or `.editorconfig`.

## VOG034: Comparing primitives with value objects in EF Core expressions

**Severity:** Error

In an EF Core query over a `DbSet<T>` (inside `Where`, `Single`, `SkipWhile`, `TakeWhile`, `Select`, or a LINQ query `where` clause), a value object is compared directly to an `int`. This can cause EF Core to fail when attempting to cast between the two types.

```c#
// Bad
var customer = dbContext.Customers.Where(c => c.Id == 123);

// Good
var targetId = CustomerId.From(123);
var customer = dbContext.Customers.Where(c => c.Id == targetId);
```

**How to fix:** Convert the primitive to the value object type (e.g., `CustomerId.From(123)`) and compare two value objects instead.

**Suppression:** `#pragma warning disable VOG034` or `.editorconfig`.

## VOG035: Value object referenced in a conversion marker must explicitly specify its primitive type

**Severity:** Error (not configurable)

A conversion marker class references a target value object that does not explicitly specify its underlying primitive type (e.g., it uses `[ValueObject]` instead of `[ValueObject<int>]`).

**How to fix:** Explicitly specify the underlying type on the referenced value object using `[ValueObject<T>]` or `[ValueObject(typeof(T))]`.

## VOG036: Both implicit and explicit casts specified

**Severity:** Error (not configurable)

A value object ends up with both implicit and explicit cast operators configured for casting to or from the primitive type. This commonly happens when local or global `toPrimitiveCasting`/`fromPrimitiveCasting` settings conflict with `staticAbstractsGeneration` (which defaults to explicit casting).

**How to fix:** Ensure `toPrimitiveCasting`, `fromPrimitiveCasting`, and `staticAbstractsGeneration` specify the same casting mode (all explicit or all implicit). See [issue #720](https://github.com/SteveDunn/Vogen/issues/720) for details.

## VOG037: `NumericsGeneration.Generate` has no effect

**Severity:** Warning

A value object has `NumericsGeneration.Generate` configured, but its underlying type does not implement `INumberBase<T>`. No numeric interface will be generated.

**How to fix:** Remove `NumericsGeneration.Generate` (or set it to `NumericsGeneration.Omit`) on value objects whose underlying type is not a numeric type implementing `INumberBase<T>`.

**Suppression:** `#pragma warning disable VOG037` or `.editorconfig`.

## VOG038: Value Object member should be initialized

**Severity:** Info

A field or property on a class, struct, or record (other than a value object itself) has a non-nullable value object type, is not marked `required`, is not annotated with `[MayBeUninitialized]`, and is not initialized inline or in every constructor (or static constructor for static members). Constructing the containing type without initializing the member can leave it with an uninitialized value object at runtime (common with EF Core entities and DTOs).

```c#
// Bad
public class Order
{
    public CustomerId CustomerId { get; set; }
}

// Good (any of the following)
public class Order
{
    public CustomerId? CustomerId { get; set; }          // nullable
    // or: public required CustomerId CustomerId { get; set; } // required
    // or: public CustomerId CustomerId { get; set; } = CustomerId.Unspecified; // initialized inline
    // or: assigned in every constructor (including chained : this(...) / : base(...) constructors)
    // or: [MayBeUninitialized] public CustomerId CustomerId { get; set; } // populated dynamically (e.g. EF Core interceptor)
}
```

For constructors that initialize value object members indirectly (for example, via a helper method), decorate the constructor with `[SetsUninitializedMembers]`.

`[MayBeUninitialized]` also flows down from interface properties and overridden base properties to implementing and overriding properties.

**Code fixes:**
- **Mark member as 'required'** — adds the `required` modifier when valid for the member and target C# version.
- **Make member type nullable** — changes the member's type to its nullable equivalent (`MyVo?`).

**How to fix:** Make the member nullable, add the `required` modifier, provide an inline initializer, assign it in every constructor, decorate the member with `[MayBeUninitialized]`, or decorate the constructor with `[SetsUninitializedMembers]`.

**Suppression:** `[MayBeUninitialized]`, `[SetsUninitializedMembers]`, `#pragma warning disable VOG038`, or `.editorconfig`.

## VOG039: `StringDefaultComparison` has no effect

**Severity:** Warning

A value object has `StringDefaultComparison` set (to a value other than `Unspecified` or `Omit`), but its underlying type is not `string`. `StringDefaultComparison` only applies to string-backed value objects.

**How to fix:** Remove `StringDefaultComparison` (or set it to `StringComparisonDefault.Omit`) on non-string value objects.

**Suppression:** `#pragma warning disable VOG039` or `.editorconfig`.

## VOG040: Calling `GetValueOrDefault()` on a nullable Value Object is prohibited

**Severity:** Error

Code calls the parameterless `GetValueOrDefault()` method on a `Nullable<T>` (`T?`) whose type argument is a Vogen value object. Calling `GetValueOrDefault()` returns an uninitialized value object, bypassing normalization and validation.

```c#
// Bad
CustomerId? maybeId = null;
CustomerId id = maybeId.GetValueOrDefault();

// Good
CustomerId? maybeId = null;
if (maybeId.HasValue)
{
    CustomerId id = maybeId.Value;
}
```

**How to fix:** Check `HasValue` before accessing `Value`, or use pattern matching (e.g., `if (maybeId is { } id)`).

**Suppression:** `#pragma warning disable VOG040` or `.editorconfig`.

---

## Companion Informational Diagnostics (with Code Fixes)

In addition to the numbered `VOGxxx` rules above, Vogen includes informational analyzer diagnostics that surface IDE code fixes for `Validate` and `NormalizeInput` methods:

| ID | Severity | Description | Code Fix |
|----|----------|-------------|----------|
| `AddValidationMethod` | Info | Value objects can have a `Validate` method | Add validation method |
| `AddStaticToExistingValidationMethod` | Info | `Validate` method should be `static` | Make method static |
| `FixInputTypeOfValidationMethod` | Info | `Validate` method should take the same primitive type as the value object | Fix input parameter |
| `AddNormalizeInputMethod` | Info | Value objects can have a `NormalizeInput` method | Add normalize method |
| `AddStaticToExistingNormalizeInputMethod` | Info | `NormalizeInput` method should be `static` | Make method static |
