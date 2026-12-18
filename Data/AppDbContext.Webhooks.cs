using Microsoft.EntityFrameworkCore;
using MiniTVAN.Models;

namespace MiniTVAN.Data;

/// <summary>
/// Phần mở rộng DbContext cho Webhook Endpoints, Deliveries, Delivery Attempts &amp; Dead Letter Queue.
/// </summary>
public partial class AppDbContext
{
    public DbSet<WebhookEndpoint> WebhookEndpoints => Set<WebhookEndpoint>();
    public DbSet<WebhookDelivery> WebhookDeliveries => Set<WebhookDelivery>();
    public DbSet<WebhookDeliveryAttempt> WebhookDeliveryAttempts => Set<WebhookDeliveryAttempt>();
    public DbSet<WebhookDeadLetter> WebhookDeadLetters => Set<WebhookDeadLetter>();

    private void OnModelCreatingWebhooks(ModelBuilder b)
    {
        b.Entity<WebhookEndpoint>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.OrgId, x.EndpointCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<WebhookDelivery>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.OrgId, x.AppCode, x.Status });
            e.HasIndex(x => new { x.OrgId, x.DeliveryCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<WebhookDeliveryAttempt>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DeliveryId, x.AttemptNo });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<WebhookDeadLetter>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.OrgId, x.DeliveryId });
            e.HasIndex(x => new { x.OrgId, x.Status });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
    }
}
