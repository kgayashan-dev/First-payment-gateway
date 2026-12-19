namespace PaymentGateway.Api.Models;

public class WebhookEvent
{
    public int Id { get; set; }
    public required string StripeEventId { get; set; }
    public required string EventType { get; set; }
    public DateTime ProcessedAtUtc { get; set; } = DateTime.UtcNow;
}
