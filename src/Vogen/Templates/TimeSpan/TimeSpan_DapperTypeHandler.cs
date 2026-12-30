
        public partial class DapperTypeHandler : global::Dapper.SqlMapper.TypeHandler<VOTYPE>
        {
            public override void SetValue(global::System.Data.IDbDataParameter parameter, VOTYPE value)
            {
                parameter.DbType = global::System.Data.DbType.Time;
                parameter.Value = value.Value;
            }

            public override VOTYPE Parse(object value)
            {
                return value switch
                {
                    global::System.TimeSpan tsValue => VOTYPE.__Deserialize(tsValue),
                    global::System.String stringValue when
                        !global::System.String.IsNullOrEmpty(stringValue) &&
                        global::System.TimeSpan.TryParse(stringValue, global::System.Globalization.CultureInfo.InvariantCulture, out var result) => VOTYPE.__Deserialize(result),
                    _ => throw new global::System.InvalidCastException($"Unable to cast object of type {value.GetType()} to VOTYPE"),
                };
            }
        }