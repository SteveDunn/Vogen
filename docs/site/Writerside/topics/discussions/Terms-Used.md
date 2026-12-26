# Terms Used

<card-summary>
Follow a customer ID from a raw integer to a value object and back.
</card-summary>

Suppose an application stores both customer IDs and order IDs as integers.
If a method accepts an `int`, the compiler lets you pass either one.
Giving each ID its own type lets the compiler catch a mix-up at the call site.

## Value object

A type that represents a value with a specific meaning in your application.
For example, two `CustomerId` values created from the same integer compare
equal. A method expecting a `CustomerId` can now distinguish it from an
`OrderId`, even if both wrap the number `42`.

## Underlying type

The type that stores the value. In the following declaration, `CustomerId`
is the value object and `int` is its underlying type.

```c#
[ValueObject<int>]
public partial struct CustomerId
{
}
```

## Source generator

A compiler component that writes C# code during a build. The
`[ValueObject<int>]` attribute tells Vogen which type to generate code for.
The `partial` keyword lets your declaration and Vogen's generated members
form a single type. See [Your first Value Object](your-first-value-object.md).

## Factory method

A method that creates an instance. The generated `CustomerId.From(42)`
factory accepts an integer and returns a `CustomerId`. Read the `Value`
property to get the integer back, for example when writing it to a database.

## Normalization and validation

[Normalization](NormalizationTutorial.md) puts input into a consistent form.
For example, a registration plate type could use `NormalizeInput` to turn
`ab12 xyz` into `AB12 XYZ`.

[Validation](ValidationTutorial.md) checks whether the value is allowed.
A `CustomerId` could use `Validate` to reject zero and negative integers.
When you define both methods, Vogen normalizes the input before validating it.

## Pre-set value

A named instance that callers can reuse. For example, a temperature type
could expose `Centigrade.WaterFreezingPoint` so callers can use that name
instead of repeating `Centigrade.From(0.0f)`.
See [Specifying pre-set values](Specifying-pre-set-values.md).
