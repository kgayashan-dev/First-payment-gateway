using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PaymentGateway.Api.Data;
using PaymentGateway.Api.Models;
using Stripe.Checkout;

namespace PaymentGateway.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CheckoutController(AppDbContext db, IConfiguration config) : ControllerBase
{
    public record CreateCheckoutRequest(int ProductId, int Quantity = 1);

    [HttpPost]
    public async Task<IActionResult> CreateSession([FromBody] CreateCheckoutRequest request, CancellationToken ct)
    {
        if (request.Quantity is < 1 or > 100)
        {
            return BadRequest(new { error = "Quantity must be between 1 and 100." });
        }

        var product = await db.Products.FindAsync([request.ProductId], ct);
        if (product is null)
        {
            return NotFound(new { error = "Product not found." });
        }

        var frontendBaseUrl = config["Frontend:BaseUrl"] ?? "http://localhost:3000";

        var order = new Order
        {
            ProductId = product.Id,
            Quantity = request.Quantity,
            AmountCents = product.PriceCents * request.Quantity,
            Currency = product.Currency,
            Status = "PENDING"
        };

        db.Orders.Add(order);
        await db.SaveChangesAsync(ct);

        var options = new SessionCreateOptions
        {
            Mode = "payment",
            SuccessUrl = $"{frontendBaseUrl}/success?session_id={{CHECKOUT_SESSION_ID}}",
            CancelUrl = $"{frontendBaseUrl}/cancel?order_id={order.Id}",
            Metadata = new Dictionary<string, string>
            {
                ["orderId"] = order.Id.ToString()
            },
            LineItems =
            [
                new SessionLineItemOptions
                {
                    Quantity = request.Quantity,
                    PriceData = new SessionLineItemPriceDataOptions
                    {
                        Currency = product.Currency,
                        UnitAmount = product.PriceCents,
                        ProductData = new SessionLineItemPriceDataProductDataOptions
                        {
                            Name = product.Name,
                            Description = product.Description
                        }
                    }
                }
            ]
        };

        var service = new SessionService();
        var session = await service.CreateAsync(options, cancellationToken: ct);

        order.StripeSessionId = session.Id;
        await db.SaveChangesAsync(ct);

        return Ok(new
        {
            orderId = order.Id,
            checkoutUrl = session.Url
        });
    }

    [HttpGet("session/{sessionId}")]
    public async Task<IActionResult> GetOrderBySession(string sessionId, CancellationToken ct)
    {
        var order = await db.Orders
            .Include(o => o.Product)
            .FirstOrDefaultAsync(o => o.StripeSessionId == sessionId, ct);

        if (order is null)
        {
            return NotFound(new { error = "Order not found." });
        }

        return Ok(new
        {
            order.Id,
            order.Status,
            order.AmountCents,
            order.Currency,
            order.Quantity,
            order.CreatedAtUtc,
            order.PaidAtUtc,
            ProductName = order.Product?.Name
        });
    }
}
