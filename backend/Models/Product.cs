namespace PaymentGateway.Api.Models;

public class Product
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string Description { get; set; }
    public long PriceCents { get; set; }
    public string Currency { get; set; } = "usd";
}
