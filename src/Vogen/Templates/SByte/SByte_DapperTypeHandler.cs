
        public partial class DapperTypeHandler : global::Dapper.SqlMapper.TypeHandler<VOTYPE>
        {
            public override void SetValue(global::System.Data.IDbDataParameter parameter, VOTYPE value)
            {
                parameter.DbType = global::System.Data.DbType.SByte;
                parameter.Value = value.Value;
            }

            public override VOTYPE Parse(object value)
            {
                return value switch
                {
                    global::System.SByte sbyteValue => VOTYPE.__Deserialize(sbyteValue),
                    global::System.Int16 shortValue when shortValue >= global::System.SByte.MinValue && shortValue <= global::System.SByte.MaxValue => VOTYPE.__Deserialize((global::System.SByte)shortValue),
                    global::System.Int32 intValue when intValue >= global::System.SByte.MinValue && intValue <= global::System.SByte.MaxValue => VOTYPE.__Deserialize((global::System.SByte)intValue),
                    global::System.Int64 longValue when longValue >= global::System.SByte.MinValue && longValue <= global::System.SByte.MaxValue => VOTYPE.__Deserialize((global::System.SByte)longValue),
                    global::System.Decimal decimalValue when decimalValue >= global::System.SByte.MinValue && decimalValue <= global::System.SByte.MaxValue && decimalValue % 1 == 0 => VOTYPE.__Deserialize((global::System.SByte)decimalValue),
                    global::System.String stringValue when !global::System.String.IsNullOrEmpty(stringValue) && global::System.SByte.TryParse(stringValue, out var result) => VOTYPE.__Deserialize(result),
                    _ => throw new global::System.InvalidCastException($"Unable to cast object of type {value.GetType()} to VOTYPE"),
                };
            }
        }