using System;
using Vogen;

[assembly: VogenDefaults(conversions: Conversions.SystemTextJson,
#if OMIT_FACTORY
    systemTextJsonConverterFactoryGeneration: SystemTextJsonConverterFactoryGeneration.Omit)]
#else
    systemTextJsonConverterFactoryGeneration: SystemTextJsonConverterFactoryGeneration.Generate)]
#endif

[ValueObject(typeof(Guid))]
public readonly partial struct AccountId
{
    private static Validation Validate(Guid value) =>
        value == Guid.Empty ? Validation.Invalid("Must not be empty") : Validation.Ok;
}

[ValueObject(typeof(int))]
public readonly partial struct NumericId { }