using Newtonsoft.Json;
using NewtonsoftJsonExample.Converters;
using NewtonsoftJsonExample.Dtos;

var settings = new JsonSerializerSettings();
foreach (var converter in VogenNewtonsoftJsonConverters.NewtonsoftJsonConverters)
{
    settings.Converters.Add(converter);
}

var order = new OrderDto
{
    OrderId = OrderId.From(Guid.NewGuid()),
    CustomerId = CustomerId.From(42),
    CustomerName = CustomerName.From("Ada Lovelace")
};

var json = JsonConvert.SerializeObject(order, Formatting.Indented, settings);
Console.WriteLine("Serialized:");
Console.WriteLine(json);

var roundTripped = JsonConvert.DeserializeObject<OrderDto>(json, settings)!;
Console.WriteLine();
Console.WriteLine("Deserialized:");
Console.WriteLine($"OrderId: {roundTripped.OrderId}, CustomerId: {roundTripped.CustomerId}, CustomerName: {roundTripped.CustomerName}");
