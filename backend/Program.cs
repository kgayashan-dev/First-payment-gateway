using PaymentGateway.Api.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSingleton<SqlConnectionFactory>();

var frontendBaseUrl = builder.Configuration["Frontend:BaseUrl"] ?? "http://localhost:3000";
builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendCors", policy =>
    {
        policy.WithOrigins(frontendBaseUrl)
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("FrontendCors");
app.UseAuthorization();
app.MapControllers();

// Ensure tables and stored procedures exist on startup.
using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    var factory = scope.ServiceProvider.GetRequiredService<SqlConnectionFactory>();
    var sqlPath = Path.Combine(app.Environment.ContentRootPath, "Database", "01_SchemaAndStoredProcedures.sql");
    try
    {
        await DbInitializer.InitializeAsync(factory, sqlPath, logger);
    }
    catch (Exception ex)
    {
        logger.LogWarning(ex, "Could not initialize MSSQL schema/stored procedures on startup.");
    }
}

app.Run();
