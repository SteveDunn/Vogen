using System;

namespace Vogen;

/// <summary>
/// Marks a field or property whose type is a Vogen Value Object as intentionally allowed to remain
/// uninitialized, suppressing analyzer rule VOG038.
/// </summary>
/// <remarks>
/// When applied to a property on an interface or base type, suppression flows down to implementing
/// and overriding properties. This is useful for members populated dynamically (for example, by an
/// EF Core interceptor or serializer).
/// </remarks>
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
public sealed class MayBeUninitializedAttribute : Attribute
{
}
