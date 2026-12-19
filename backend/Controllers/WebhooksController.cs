using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using PaymentGateway.Api.Data;

namespace PaymentGateway.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class WebhooksController(SqlConnectionFactory db, IConfiguration config, ILogger<WebhooksController> logger) : ControllerBase
{
    [HttpPost("payhere")]
    public async Task<IActionResult> HandlePayHereNotify([FromForm] IFormCollection form, CancellationToken ct)
    {
        var merchantSecret = config["PayHere:MerchantSecret"];
        if (string.IsNullOrWhiteSpace(merchantSecret))
        {
            return StatusCode(500, new { error = "PayHere:MerchantSecret is not configured." });
        }

        var merchantId = form["merchant_id"].ToString();
        var orderIdRaw = form["order_id"].ToString();
        var paymentId = form["payment_id"].ToString();
        var payhereAmount = form["payhere_amount"].ToString();
        var payhereCurrency = form["payhere_currency"].ToString();
        var statusCode = form["status_code"].ToString();
        var md5sig = form["md5sig"].ToString();

        var localSig = Md5Upper(
            $"{merchantId}{orderIdRaw}{payhereAmount}{payhereCurrency}{statusCode}{Md5Upper(merchantSecret)}");

        if (!string.Equals(localSig, md5sig, StringComparison.OrdinalIgnoreCase))
        {
            logger.LogWarning("Invalid PayHere md5sig for order {OrderId}", orderIdRaw);
            return BadRequest(new { error = "Invalid signature." });
        }

        if (!Guid.TryParse(orderIdRaw, out var orderId))
        {
            return BadRequest(new { error = "Invalid order_id." });
        }

        var eventKey = $"{orderId}:{paymentId}:{statusCode}";

        await using var conn = db.CreateConnection();
        await conn.OpenAsync(ct);

        await using var cmd = new SqlCommand("dbo.sp_ProcessPayHereWebhook", conn)
        {
            CommandType = CommandType.StoredProcedure
        };
        cmd.Parameters.AddWithValue("@GatewayEventKey", eventKey);
        cmd.Parameters.AddWithValue("@OrderId", orderId);
        cmd.Parameters.AddWithValue("@PaymentId", paymentId);
        cmd.Parameters.AddWithValue("@StatusCode", statusCode);

        var isDuplicateParam = new SqlParameter("@IsDuplicate", SqlDbType.Bit)
        {
            Direction = ParameterDirection.Output
        };
        cmd.Parameters.Add(isDuplicateParam);

        await cmd.ExecuteNonQueryAsync(ct);

        var isDuplicate = (bool)isDuplicateParam.Value;
        return Ok(new { received = true, duplicate = isDuplicate });
    }

    private static string Md5Upper(string input)
    {
        var bytes = MD5.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes);
    }
}
