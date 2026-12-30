namespace Vogen.IntegrationTests.TestTypes.StructVos;

[ValueObject(conversions: Conversions.None, underlyingType: typeof(uint))]
public partial struct UIntVo { }

[ValueObject(conversions: Conversions.TypeConverter, underlyingType: typeof(uint))]
public partial struct NoJsonUIntVo { }

[ValueObject(conversions: Conversions.NewtonsoftJson, underlyingType: typeof(uint))]
public partial struct NewtonsoftJsonUIntVo { }

[ValueObject(conversions: Conversions.SystemTextJson, underlyingType: typeof(uint))]
public partial struct SystemTextJsonUIntVo { }

[ValueObject(conversions: Conversions.EfCoreValueConverter, underlyingType: typeof(uint))]
public partial struct EfCoreUIntVo { }

[ValueObject(conversions: Conversions.DapperTypeHandler, underlyingType: typeof(uint))]
public partial struct DapperUIntVo { }

[ValueObject(conversions: Conversions.LinqToDbValueConverter, underlyingType: typeof(uint))]
public partial struct LinqToDbUIntVo { }
