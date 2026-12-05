using Microsoft.EntityFrameworkCore;
using MiniTVAN.Models;

namespace MiniTVAN.Data;

public partial class AppDbContext
{
    public DbSet<AccountSessionLog> AccountSessionLogs => Set<AccountSessionLog>();
    public DbSet<AccountPasswordReset> AccountPasswordResets => Set<AccountPasswordReset>();
    public DbSet<SupportContactTicket> SupportContactTickets => Set<SupportContactTicket>();
    public DbSet<InvoiceLicenseCreHist> InvoiceLicenseCreHists => Set<InvoiceLicenseCreHist>();
    public DbSet<InvoiceTempGroup> InvoiceTempGroups => Set<InvoiceTempGroup>();
    public DbSet<InvoiceTempGroupField> InvoiceTempGroupFields => Set<InvoiceTempGroupField>();
    public DbSet<InvoiceCustomField> InvoiceCustomFields => Set<InvoiceCustomField>();
    public DbSet<InvoiceDtlCustomField> InvoiceDtlCustomFields => Set<InvoiceDtlCustomField>();
    public DbSet<HistRegisterService> HistRegisterServices => Set<HistRegisterService>();
    public DbSet<MstGuiTongHop> MstGuiTongHops => Set<MstGuiTongHop>();

    private void OnModelCreatingTurboBWave4(ModelBuilder b)
    {
        b.Entity<AccountSessionLog>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.UserCode, x.CreatedAt });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<AccountPasswordReset>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ResetCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<SupportContactTicket>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.TicketCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<InvoiceLicenseCreHist>(e =>
        {
            e.Property(x => x.UnitPrice).HasPrecision(18, 2);
            e.Property(x => x.TotalAmount).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.MST, x.CreatedAt });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<InvoiceTempGroup>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.InvoiceTGroupCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<InvoiceTempGroupField>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.InvoiceTGroupCode, x.DBFieldName }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<InvoiceCustomField>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.InvoiceCustomFieldCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<InvoiceDtlCustomField>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.InvoiceDtlCustomFieldCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<HistRegisterService>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.HistID }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<MstGuiTongHop>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.SBTHDLieu }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
    }
}
