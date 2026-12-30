
        public partial class DapperTypeHandler : global::Dapper.SqlMapper.TypeHandler<VOTYPE>
        {
            public override void SetValue(global::System.Data.IDbDataParameter parameter, VOTYPE value)
            {
                parameter.DbType = global::System.Data.DbType.UInt32;
                parameter.Value = value.Value;
            }

            public override VOTYPE Parse(object value)
            {
                return value switch
                {
                    global::System.UInt32 uintValue => VOTYPE.__Deserialize(uintValue),
                    global::System.UInt16 ushortValue => VOTYPE.__Deserialize(ushortValue),
                    global::System.Byte byteValue => VOTYPE.__Deserialize(byteValue),
                    global::System.Int32 intValue when intValue >= 0 => VOTYPE.__Deserialize((global::System.UInt32)intValue),
                    global::System.Int64 longValue when longValue >= 0 && longValue <= global::System.UInt32.MaxValue => VOTYPE.__Deserialize((global::System.UInt32)longValue),
                    global::System.Decimal decimalValue when decimalValue >= 0 && decimalValue <= global::System.UInt32.MaxValue && decimalValue % 1 == 0 => VOTYPE.__Deserialize((global::System.UInt32)decimalValue),
                    global::System.Double doubleValue when doubleValue >= 0 && doubleValue <= global::System.UInt32.MaxValue && doubleValue % 1 == 0 => VOTYPE.__Deserialize((global::System.UInt32)doubleValue),
                    global::System.String stringValue when !global::System.String.IsNullOrEmpty(stringValue) && global::System.UInt32.TryParse(stringValue, out var result) => VOTYPE.__Deserialize(result),
                    _ => throw new global::System.InvalidCastException($"Unable to cast object of type {value.GetType()} to VOTYPE"),
                };
            }
        }