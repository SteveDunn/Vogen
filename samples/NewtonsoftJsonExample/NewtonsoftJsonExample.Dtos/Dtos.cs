using Vogen;

[assembly: VogenDefaults(conversions: Conversions.None)]

namespace NewtonsoftJsonExample.Dtos;

[ValueObject<int>]
public readonly partial struct CustomerId;

[ValueObject<string>]
public readonly partial struct CustomerName;

[ValueObject<Guid>]
public readonly partial struct OrderId;

public class OrderDto
{
    public required OrderId OrderId { get; set; }
    public required CustomerId CustomerId { get; set; }
    public required CustomerName CustomerName { get; set; }
}
