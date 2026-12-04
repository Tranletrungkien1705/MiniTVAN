using Microsoft.EntityFrameworkCore;
using MiniTVAN.Models;

namespace MiniTVAN.Data;

public partial class AppDbContext
{
    public DbSet<InvoiceGthItem> InvoiceGthItems => Set<InvoiceGthItem>();
    public DbSet<SysUserAccount> SysUserAccounts => Set<SysUserAccount>();
    public DbSet<SysGroup> SysGroups => Set<SysGroup>();
    public DbSet<SysObject> SysObjects => Set<SysObject>();
    public DbSet<SysAccess> SysAccesses => Set<SysAccess>();
    public DbSet<SysUserInGroup> SysUserInGroups => Set<SysUserInGroup>();
    public DbSet<SysMenuFunction> SysMenuFunctions => Set<SysMenuFunction>();
    public DbSet<MstDistrict> MstDistricts => Set<MstDistrict>();
    public DbSet<MstGovTaxId> MstGovTaxIds => Set<MstGovTaxId>();
    public DbSet<RptSvInvoiceSummary01> RptSvInvoiceSummary01s => Set<RptSvInvoiceSummary01>();

    private void OnModelCreatingTurboB(ModelBuilder b)
    {
        b.Entity<InvoiceGthItem>(e =>
        {
            e.Property(x => x.IidtlQty).HasPrecision(18, 4);
            e.Property(x => x.TotalValInvoice).HasPrecision(18, 2);
            e.Property(x => x.TotalValVAT).HasPrecision(18, 2);
            e.Property(x => x.TotalValPmt).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.InvoiceCode }).IsUnique();
            e.HasIndex(x => new { x.OrgId, x.LKDLieu, x.KDLieu });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<SysUserAccount>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.UserCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<SysGroup>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.GroupCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<SysObject>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ObjectCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<SysAccess>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.GroupCode, x.ObjectCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<SysUserInGroup>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.GroupCode, x.UserCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<SysMenuFunction>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.MenuCode, x.FunctionCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<MstDistrict>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DistrictCode }).IsUnique();
            e.HasIndex(x => new { x.OrgId, x.ProvinceCode });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<MstGovTaxId>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.GovTaxID }).IsUnique();
            e.HasIndex(x => new { x.OrgId, x.ProvinceCode, x.DistrictCode });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<RptSvInvoiceSummary01>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.Month, x.MST, x.FormNo, x.Sign }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
    }
}
