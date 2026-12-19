using Microsoft.Data.SqlClient;

namespace PaymentGateway.Api.Data;

public class SqlConnectionFactory(IConfiguration config)
{
    private readonly string _connectionString = config.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is required.");

    public SqlConnection CreateConnection() => new(_connectionString);
}
