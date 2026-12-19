using System.Data;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using PaymentGateway.Api.Data;
using PaymentGateway.Api.Models;

namespace PaymentGateway.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CheckoutController(SqlConnectionFactory db, IConfiguration config) : ControllerBase
{
    public record CreateCheckoutRequest(
        int ProductId,
        int Quantity = 1,
        string FirstName = "Test",
        string LastName = "User",
        string Email = "test@example.com",
        string Phone = "0771234567",
        string Address = "No. 1, Galle Road",
        string City = "Colombo",
        string Country = "Sri Lanka");

    [HttpPost]
    public async Task<IActionResult> CreateCheckout([FromBody] CreateCheckoutRequest request, CancellationToken ct)
    {
        if (request.Quantity is < 1 or > 100)
        {
            return BadRequest(new { error = "Quantity must be between 1 and 100." });
        }

        var merchantId = config["PayHere:MerchantId"];
        var merchantSecret = config["PayHere:MerchantSecret"];
        if (string.IsNullOrWhiteSpace(merchantId) || string.IsNullOrWhiteSpace(merchantSecret))
        {
            return StatusCode(500, new { error = "PayHere:MerchantId and PayHere:MerchantSecret must be configured." });
        }

        await using var conn = db.CreateConnection();
        await conn.OpenAsync(ct);

        Product? product = null;
        await using (var getProductCmd = new SqlCommand("dbo.sp_GetProductById", conn)
        {
            CommandType = CommandType.StoredProcedure
        })
        {
            getProductCmd.Parameters.AddWithValue("@ProductId", request.ProductId);
            await using var reader = await getProductCmd.ExecuteReaderAsync(ct);
            if (await reader.ReadAsync(ct))
            {
                product = new Product
                {
                    Id = reader.GetInt32(reader.GetOrdinal("Id")),
                    Name = reader.GetString(reader.GetOrdinal("Name")),
                    Description = reader.GetString(reader.GetOrdinal("Description")),
                    PriceCents = reader.GetInt64(reader.GetOrdinal("PriceCents")),
                    Currency = reader.GetString(reader.GetOrdinal("Currency"))
                };
            }
        }

        if (product is null)
        {
            return NotFound(new { error = "Product not found." });
        }

        var orderId = Guid.NewGuid();
        var amountCents = product.PriceCents * request.Quantity;
        var currency = product.Currency.ToUpperInvariant();

        await using (var createOrderCmd = new SqlCommand("dbo.sp_CreateOrder", conn)
        {
            CommandType = CommandType.StoredProcedure
        })
        {
            createOrderCmd.Parameters.AddWithValue("@OrderId", orderId);
            createOrderCmd.Parameters.AddWithValue("@ProductId", product.Id);
            createOrderCmd.Parameters.AddWithValue("@Quantity", request.Quantity);
            createOrderCmd.Parameters.AddWithValue("@AmountCents", amountCents);
            createOrderCmd.Parameters.AddWithValue("@Currency", currency);
            await createOrderCmd.ExecuteNonQueryAsync(ct);
        }

        var frontendBaseUrl = config["Frontend:BaseUrl"] ?? "http://localhost:3000";
        var checkoutUrl = config["PayHere:CheckoutUrl"] ?? "https://sandbox.payhere.lk/pay/checkout";
        var notifyUrl = config["PayHere:NotifyUrl"] ?? "http://localhost:5216/api/webhooks/payhere";

        var orderIdStr = orderId.ToString();
        var formattedAmount = (amountCents / 100.0m).ToString("0.00", CultureInfo.InvariantCulture);
        var secretHash = Md5Upper(merchantSecret);
        var hash = Md5Upper($"{merchantId}{orderIdStr}{formattedAmount}{currency}{secretHash}");

        return Ok(new
        {
            orderId,
            checkoutUrl,
            fields = new Dictionary<string, string>
            {
                ["merchant_id"] = merchantId,
                ["return_url"] = $"{frontendBaseUrl}/success?order_id={orderIdStr}",
                ["cancel_url"] = $"{frontendBaseUrl}/cancel?order_id={orderIdStr}",
                ["notify_url"] = notifyUrl,
                ["order_id"] = orderIdStr,
                ["items"] = $"{product.Name} x {request.Quantity}",
                ["currency"] = currency,
                ["amount"] = formattedAmount,
                ["first_name"] = request.FirstName,
                ["last_name"] = request.LastName,
                ["email"] = request.Email,
                ["phone"] = request.Phone,
                ["address"] = request.Address,
                ["city"] = request.City,
                ["country"] = request.Country,
                ["hash"] = hash
            }
        });
    }

    [HttpGet("orders/{orderId:guid}")]
    public async Task<IActionResult> GetOrder(Guid orderId, CancellationToken ct)
    {
        await using var conn = db.CreateConnection();
        await conn.OpenAsync(ct);

        await using var cmd = new SqlCommand("dbo.sp_GetOrderById", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        cmd.Parameters.AddWithValue("@OrderId", orderId);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct))
        {
            return NotFound(new { error = "Order not found." });
        }

        var payHereIdOrd = reader.GetOrdinal("PayHerePaymentId");
        var paidAtOrd = reader.GetOrdinal("PaidAtUtc");

        return Ok(new
        {
            Id = reader.GetGuid(reader.GetOrdinal("Id")),
            Status = reader.GetString(reader.GetOrdinal("Status")),
            AmountCents = reader.GetInt64(reader.GetOrdinal("AmountCents")),
            Currency = reader.GetString(reader.GetOrdinal("Currency")),
            Quantity = reader.GetInt32(reader.GetOrdinal("Quantity")),
            PayHerePaymentId = reader.IsDBNull(payHereIdOrd) ? null : reader.GetString(payHereIdOrd),
            CreatedAtUtc = reader.GetDateTime(reader.GetOrdinal("CreatedAtUtc")),
            PaidAtUtc = reader.IsDBNull(paidAtOrd) ? (DateTime?)null : reader.GetDateTime(paidAtOrd),
            ProductName = reader.GetString(reader.GetOrdinal("ProductName"))
        });
    }

    private static string Md5Upper(string input)
    {
        var bytes = MD5.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes);
    }
}
