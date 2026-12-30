using System;

namespace Vogen;

/// <summary>
/// Represents a marker for Newtonsoft.Json converter generation.
/// </summary>
/// <typeparam name="T">The type of the value object.</typeparam>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public class NewtonsoftJsonConverterAttribute<T> : ConversionMarkerAttribute
{
}
