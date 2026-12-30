namespace Vogen.IntegrationTests.TestTypes.StructVos;

[ValueObject(conversions: Conversions.None, underlyingType: typeof(ulong))]
public partial struct ULongVo { }

[ValueObject(conversions: Conversions.TypeConverter, underlyingType: typeof(ulong))]
public partial struct NoJsonULongVo { }

[ValueObject(conversions: Conversions.NewtonsoftJson, underlyingType: typeof(ulong))]
public partial struct NewtonsoftJsonULongVo { }

[ValueObject(conversions: Conversions.SystemTextJson, underlyingType: typeof(ulong))]
public partial struct SystemTextJsonULongVo { }

[ValueObject(conversions: Conversions.EfCoreValueConverter, underlyingType: typeof(ulong))]
public partial struct EfCoreULongVo { }

[ValueObject(conversions: Conversions.DapperTypeHandler, underlyingType: typeof(ulong))]
public partial struct DapperULongVo { }

[ValueObject(conversions: Conversions.LinqToDbValueConverter, underlyingType: typeof(ulong))]
public partial struct LinqToDbULongVo { }
