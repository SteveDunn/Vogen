namespace Vogen.IntegrationTests.TestTypes.StructVos;

[ValueObject(conversions: Conversions.None, underlyingType: typeof(ushort))]
public partial struct UShortVo { }

[ValueObject(conversions: Conversions.TypeConverter, underlyingType: typeof(ushort))]
public partial struct NoJsonUShortVo { }

[ValueObject(conversions: Conversions.NewtonsoftJson, underlyingType: typeof(ushort))]
public partial struct NewtonsoftJsonUShortVo { }

[ValueObject(conversions: Conversions.SystemTextJson, underlyingType: typeof(ushort))]
public partial struct SystemTextJsonUShortVo { }

[ValueObject(conversions: Conversions.EfCoreValueConverter, underlyingType: typeof(ushort))]
public partial struct EfCoreUShortVo { }

[ValueObject(conversions: Conversions.DapperTypeHandler, underlyingType: typeof(ushort))]
public partial struct DapperUShortVo { }

[ValueObject(conversions: Conversions.LinqToDbValueConverter, underlyingType: typeof(ushort))]
public partial struct LinqToDbUShortVo { }
