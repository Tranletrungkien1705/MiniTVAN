using Microsoft.EntityFrameworkCore;
using MiniTVAN.Models;

namespace MiniTVAN.Data;

/// <summary>
/// Phần mở rộng DbContext cho phân hệ Gói cước Định kỳ &amp; Tự gia hạn TVAN / CA / HĐĐT.
/// </summary>
public partial class AppDbContext
{
    public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();
    public DbSet<BillingSchedule> BillingSchedules => Set<BillingSchedule>();
    public DbSet<RecurringRunHistory> RecurringRunHistories => Set<RecurringRunHistory>();

    private void OnModelCreatingRecurringBilling(ModelBuilder b)
    {
        b.Entity<SubscriptionPlan>(e =>
        {
            e.Property(x => x.UnitPrice).HasPrecision(18, 2);
            e.Property(x => x.VatRate).HasPrecision(9, 2);
            e.HasIndex(x => new { x.OrgId, x.PlanCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<BillingSchedule>(e =>
        {
            e.Property(x => x.UnitPrice).HasPrecision(18, 2);
            e.Property(x => x.DiscountPercent).HasPrecision(9, 2);
            e.Property(x => x.VatRate).HasPrecision(9, 2);
            e.Property(x => x.NetAmount).HasPrecision(18, 2);
            e.Property(x => x.VatAmount).HasPrecision(18, 2);
            e.Property(x => x.GrossAmount).HasPrecision(18, 2);
            e.Property(x => x.TotalBilledAmount).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.ScheduleCode }).IsUnique();
            e.HasIndex(x => new { x.OrgId, x.Status, x.NextBillingDate });
            e.HasOne(x => x.Nnt).WithMany().HasForeignKey(x => x.NntId);
            e.HasOne(x => x.Plan).WithMany().HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.SetNull);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<RecurringRunHistory>(e =>
        {
            e.Property(x => x.AmountBeforeVat).HasPrecision(18, 2);
            e.Property(x => x.VatAmount).HasPrecision(18, 2);
            e.Property(x => x.TotalAmount).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.RunCode }).IsUnique();
            e.HasIndex(x => new { x.OrgId, x.BillingScheduleId, x.ExecutedAt });
            e.HasOne(x => x.BillingSchedule).WithMany().HasForeignKey(x => x.BillingScheduleId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
    }
}
