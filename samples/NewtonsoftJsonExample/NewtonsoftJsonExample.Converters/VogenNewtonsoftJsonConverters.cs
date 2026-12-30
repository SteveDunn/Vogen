using NewtonsoftJsonExample.Dtos;
using Vogen;

namespace NewtonsoftJsonExample.Converters;

[NewtonsoftJsonConverter<OrderId>]
[NewtonsoftJsonConverter<CustomerId>]
[NewtonsoftJsonConverter<CustomerName>]
public partial class VogenNewtonsoftJsonConverters;
