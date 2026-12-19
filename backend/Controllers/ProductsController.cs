using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using PaymentGateway.Api.Data;
using PaymentGateway.Api.Models;

namespace PaymentGateway.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController(SqlConnectionFactory db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var products = new List<Product>();

        await using var conn = db.CreateConnection();
        await conn.OpenAsync(ct);

        await using var cmd = new SqlCommand("dbo.sp_GetProducts", conn)
        {
            CommandType = CommandType.StoredProcedure
        };

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            products.Add(new Product
            {
                Id = reader.GetInt32(reader.GetOrdinal("Id")),
                Name = reader.GetString(reader.GetOrdinal("Name")),
                Description = reader.GetString(reader.GetOrdinal("Description")),
                PriceCents = reader.GetInt64(reader.GetOrdinal("PriceCents")),
                Currency = reader.GetString(reader.GetOrdinal("Currency"))
            });
        }

        return Ok(products);
    }
}
