using Microsoft.EntityFrameworkCore;
using MiniTVAN.Models;

namespace MiniTVAN.Data;

public partial class AppDbContext
{
    public DbSet<SendMailTemplateLog> SendMailTemplateLogs => Set<SendMailTemplateLog>();
    public DbSet<HistRegisterTemplateConfig> HistRegisterTemplateConfigs => Set<HistRegisterTemplateConfig>();
    public DbSet<MstVatRate> MstVatRates => Set<MstVatRate>();
    public DbSet<TempInvoiceSortColumn> TempInvoiceSortColumns => Set<TempInvoiceSortColumn>();
    public DbSet<MstColumnConfig> MstColumnConfigs => Set<MstColumnConfig>();

    private void OnModelCreatingTurboBWave5(ModelBuilder b)
    {
        b.Entity<SendMailTemplateLog>(e =>
        {
            e.Property(x => x.OrderTotal).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.MailLogCode }).IsUnique();
            e.HasIndex(x => new { x.OrgId, x.TemplateType, x.CreatedAt });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<HistRegisterTemplateConfig>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.TemplateCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<MstVatRate>(e =>
        {
            e.Property(x => x.VATRate).HasPrecision(9, 2);
            e.HasIndex(x => new { x.OrgId, x.VATRateCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<TempInvoiceSortColumn>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.TInvoiceCode, x.VATMode, x.ColumnCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<MstColumnConfig>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.TableName, x.ColumnName }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
    }
}
