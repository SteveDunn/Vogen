namespace Vogen.IntegrationTests.TestTypes.StructVos;

[ValueObject(conversions: Conversions.None, underlyingType: typeof(sbyte))]
public partial struct SByteVo { }

[ValueObject(conversions: Conversions.TypeConverter, underlyingType: typeof(sbyte))]
public partial struct NoJsonSByteVo { }

[ValueObject(conversions: Conversions.NewtonsoftJson, underlyingType: typeof(sbyte))]
public partial struct NewtonsoftJsonSByteVo { }

[ValueObject(conversions: Conversions.SystemTextJson, underlyingType: typeof(sbyte))]
public partial struct SystemTextJsonSByteVo { }

[ValueObject(conversions: Conversions.EfCoreValueConverter, underlyingType: typeof(sbyte))]
public partial struct EfCoreSByteVo { }

[ValueObject(conversions: Conversions.DapperTypeHandler, underlyingType: typeof(sbyte))]
public partial struct DapperSByteVo { }

[ValueObject(conversions: Conversions.LinqToDbValueConverter, underlyingType: typeof(sbyte))]
public partial struct LinqToDbSByteVo { }
