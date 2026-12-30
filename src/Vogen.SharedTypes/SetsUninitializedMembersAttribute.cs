using System;

namespace Vogen;

/// <summary>
/// Marks a constructor as initializing all Value Object members on the containing type,
/// suppressing analyzer rule VOG038 for constructors that initialize members indirectly
/// (for example, via a helper method).
/// </summary>
/// <remarks>
/// This serves a similar purpose to <c>System.Diagnostics.CodeAnalysis.SetsRequiredMembersAttribute</c>,
/// yielding initialization responsibility for Value Object members to the constructor author.
/// </remarks>
[AttributeUsage(AttributeTargets.Constructor, AllowMultiple = false, Inherited = false)]
public sealed class SetsUninitializedMembersAttribute : Attribute
{
}
