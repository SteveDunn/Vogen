namespace Vogen.IntegrationTests.TestTypes.StructVos;

[ValueObject(conversions: Conversions.None, underlyingType: typeof(TimeSpan))]
public partial struct TimeSpanVo { }

[ValueObject(conversions: Conversions.TypeConverter, underlyingType: typeof(TimeSpan))]
public partial struct NoJsonTimeSpanVo { }

[ValueObject(conversions: Conversions.NewtonsoftJson, underlyingType: typeof(TimeSpan))]
public partial struct NewtonsoftJsonTimeSpanVo { }

[ValueObject(conversions: Conversions.SystemTextJson, underlyingType: typeof(TimeSpan))]
public partial struct SystemTextJsonTimeSpanVo { }

[ValueObject(conversions: Conversions.EfCoreValueConverter, underlyingType: typeof(TimeSpan))]
public partial struct EfCoreTimeSpanVo { }

[ValueObject(conversions: Conversions.DapperTypeHandler, underlyingType: typeof(TimeSpan))]
public partial struct DapperTimeSpanVo { }

[ValueObject(conversions: Conversions.LinqToDbValueConverter, underlyingType: typeof(TimeSpan))]
public partial struct LinqToDbTimeSpanVo { }
