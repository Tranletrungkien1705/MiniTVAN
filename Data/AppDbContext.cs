using Microsoft.EntityFrameworkCore;
using MiniTVAN.Models;

namespace MiniTVAN.Data;

public class AppDbContext : DbContext
{
    private readonly Guid _orgId;
    public AppDbContext(DbContextOptions<AppDbContext> options, ITenantContext tenant) : base(options) => _orgId = tenant.OrgId;

    public DbSet<Org> Orgs => Set<Org>();
    public DbSet<Nnt> Nnts => Set<Nnt>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<TranMessage> Messages => Set<TranMessage>();
    public DbSet<InvoiceDtl> InvoiceDtls => Set<InvoiceDtl>();        // port 1:1 Invoice_InvoiceDtl
    public DbSet<CustomerNnt> CustomerNnts => Set<CustomerNnt>();     // port 1:1 Mst_CustomerNNT
    public DbSet<InvoiceTempInvoice> TempInvoices => Set<InvoiceTempInvoice>();  // port 1:1 Invoice_TempInvoice
    public DbSet<GuiTongHopInfo> GthInfos => Set<GuiTongHopInfo>();             // port 1:1 Mst_GuiTongHopInfo

    protected override void OnModelCreating(ModelBuilder b)
    {
        if (Database.IsNpgsql()) b.HasDefaultSchema("minitvan");
        b.Entity<Org>().HasIndex(x => x.ApiKey).IsUnique();
        b.Entity<Nnt>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.Mst }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<Invoice>(e =>
        {
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.VatRate).HasPrecision(9, 2);
            e.Ignore(x => x.VatAmount);
            e.Ignore(x => x.Total);
            e.HasIndex(x => x.TctCode).IsUnique();          // mã tra cứu GLOBAL (xuyên tenant)
            e.HasIndex(x => new { x.OrgId, x.NntId });
            e.HasOne(x => x.Nnt).WithMany().HasForeignKey(x => x.NntId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<TranMessage>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.InvoiceId });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        // Chi tiết hàng hoá — nguồn khoá chính là (InvoiceCode, Idx) nên đích ràng UNIQUE (OrgId, InvoiceId, Idx).
        b.Entity<InvoiceDtl>(e =>
        {
            e.Property(x => x.UnitPrice).HasPrecision(18, 4);
            e.Property(x => x.Qty).HasPrecision(18, 4);
            e.Property(x => x.ValInvoice).HasPrecision(18, 2);
            e.Property(x => x.ValTax).HasPrecision(18, 2);
            e.Property(x => x.ValDiscount).HasPrecision(18, 2);
            e.Property(x => x.VatRate).HasPrecision(9, 2);
            e.Property(x => x.DiscountRate).HasPrecision(9, 2);
            e.HasIndex(x => new { x.OrgId, x.InvoiceId, x.Idx }).IsUnique();
            e.HasOne(x => x.Invoice).WithMany().HasForeignKey(x => x.InvoiceId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        // Khách hàng của NNT — nguồn kiểm trùng theo (CustomerNNTCode, MST) (Master.cs:35962-35971 + :34437).
        b.Entity<CustomerNnt>(e =>
        {
            e.Ignore(x => x.CustomerNntAddressFull);           // cột ghép, không lưu (Mst_CustomerNNT.cs:69)
            e.HasIndex(x => new { x.OrgId, x.Mst, x.CustomerNntCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        // Mẫu hoá đơn — khoá nghiệp vụ nguồn là TInvoiceCode (Invoice.cs:243 `t.TInvoiceCode = '@…'`).
        b.Entity<InvoiceTempInvoice>(e =>
        {
            e.Ignore(x => x.CurrentInvoiceNo);          // cột tính, nguồn cũng tính trong SQL (Invoice.cs:190)
            e.HasIndex(x => new { x.OrgId, x.TInvoiceCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        // Log truyền nhận — khoá nghiệp vụ nguồn (LKDLieu, KDLieu, BSLThu, OrgID); OrgID nguồn đã được
        // đích thay bằng OrgId tenant nên UNIQUE đặt trên (OrgId, LkDLieu, KDLieu, BsLThu).
        b.Entity<GuiTongHopInfo>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.LkDLieu, x.KDLieu, x.BsLThu }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
    }

    public override int SaveChanges() { StampOrg(); return base.SaveChanges(); }
    public override Task<int> SaveChangesAsync(CancellationToken ct = default) { StampOrg(); return base.SaveChangesAsync(ct); }
    private void StampOrg()
    {
        foreach (var e in ChangeTracker.Entries<IOrgOwned>())
            if (e.State == EntityState.Added && e.Entity.OrgId == Guid.Empty) e.Entity.OrgId = _orgId;
    }
}
