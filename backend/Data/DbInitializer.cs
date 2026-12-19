using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace PaymentGateway.Api.Data;

public static partial class DbInitializer
{
    [GeneratedRegex(@"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex GoBatchRegex();

    public static async Task InitializeAsync(SqlConnectionFactory factory, string sqlFilePath, ILogger logger)
    {
        if (!File.Exists(sqlFilePath))
        {
            logger.LogWarning("SQL init script not found at {Path}", sqlFilePath);
            return;
        }

        var script = await File.ReadAllTextAsync(sqlFilePath);
        var batches = GoBatchRegex().Split(script);

        await using var conn = factory.CreateConnection();
        await conn.OpenAsync();

        foreach (var batch in batches)
        {
            var trimmed = batch.Trim();
            if (string.IsNullOrEmpty(trimmed)) continue;

            await using var cmd = new SqlCommand(trimmed, conn);
            await cmd.ExecuteNonQueryAsync();
        }
    }
}
