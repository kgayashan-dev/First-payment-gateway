using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PaymentGateway.Api.Data;
using PaymentGateway.Api.Models;
using Stripe;
using Stripe.Checkout;

namespace PaymentGateway.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class WebhooksController(AppDbContext db, IConfiguration config, ILogger<WebhooksController> logger) : ControllerBase
{
    [HttpPost("stripe")]
    public async Task<IActionResult> HandleStripeWebhook(CancellationToken ct)
    {
        var webhookSecret = config["Stripe:WebhookSecret"];
        if (string.IsNullOrWhiteSpace(webhookSecret))
        {
            return StatusCode(500, new { error = "Stripe:WebhookSecret is not configured." });
        }

        using var reader = new StreamReader(Request.Body);
        var payload = await reader.ReadToEndAsync(ct);
        var signatureHeader = Request.Headers["Stripe-Signature"].FirstOrDefault();

        Event stripeEvent;
        try
        {
            stripeEvent = EventUtility.ConstructEvent(payload, signatureHeader, webhookSecret);
        }
        catch (StripeException ex)
        {
            logger.LogWarning(ex, "Invalid Stripe webhook signature.");
            return BadRequest(new { error = "Invalid signature." });
        }

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var alreadyProcessed = await db.WebhookEvents
            .AnyAsync(w => w.StripeEventId == stripeEvent.Id, ct);

        if (alreadyProcessed)
        {
            return Ok(new { received = true, duplicate = true });
        }

        db.WebhookEvents.Add(new WebhookEvent
        {
            StripeEventId = stripeEvent.Id,
            EventType = stripeEvent.Type
        });

        switch (stripeEvent.Type)
        {
            case EventTypes.CheckoutSessionCompleted:
            {
                if (stripeEvent.Data.Object is Session session)
                {
                    var order = await db.Orders
                        .FirstOrDefaultAsync(o => o.StripeSessionId == session.Id, ct);

                    if (order is not null && order.Status != "PAID")
                    {
                        order.Status = "PAID";
                        order.StripePaymentIntentId = session.PaymentIntentId;
                        order.PaidAtUtc = DateTime.UtcNow;
                    }
                }
                break;
            }
            case EventTypes.CheckoutSessionExpired:
            {
                if (stripeEvent.Data.Object is Session session)
                {
                    var order = await db.Orders
                        .FirstOrDefaultAsync(o => o.StripeSessionId == session.Id, ct);

                    if (order is not null && order.Status == "PENDING")
                    {
                        order.Status = "CANCELLED";
                    }
                }
                break;
            }
        }

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return Ok(new { received = true });
    }
}
