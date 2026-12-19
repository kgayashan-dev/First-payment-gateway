using Microsoft.EntityFrameworkCore;
using PaymentGateway.Api.Models;

namespace PaymentGateway.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<WebhookEvent> WebhookEvents => Set<WebhookEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Order>()
            .HasIndex(o => o.StripeSessionId);

        modelBuilder.Entity<WebhookEvent>()
            .HasIndex(w => w.StripeEventId)
            .IsUnique();

        modelBuilder.Entity<Product>().HasData(
            new Product
            {
                Id = 1,
                Name = "Starter Plan",
                Description = "Essential access for individual developers.",
                PriceCents = 1900,
                Currency = "usd"
            },
            new Product
            {
                Id = 2,
                Name = "Pro Plan",
                Description = "Priority support, webhooks, and team seats.",
                PriceCents = 4900,
                Currency = "usd"
            },
            new Product
            {
                Id = 3,
                Name = "Enterprise Audit",
                Description = "Full architecture review and dedicated SLA.",
                PriceCents = 19900,
                Currency = "usd"
            }
        );
    }
}
