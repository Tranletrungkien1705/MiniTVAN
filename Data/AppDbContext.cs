using Microsoft.EntityFrameworkCore;
using MiniTVAN.Models;

namespace MiniTVAN.Data;

public class AppDbContext : DbContext
{
    private readonly Guid _orgId;
    public AppDbContext(DbContextOptions<AppDbContext> options, ITenantContext tenant) : base(options) => _orgId = tenant.OrgId;

    public DbSet<Org> Orgs => Set<Org>();
    public DbSet<Nnt> Nnts => Set<Nnt>();
    public DbSet<NntCks> NntCks => Set<NntCks>();
    public DbSet<NetworkRegistration> NetworkRegistrations => Set<NetworkRegistration>();
    public DbSet<MasterRegistration> MasterRegistrations => Set<MasterRegistration>();
    public DbSet<MasterSubAccount> MasterSubAccounts => Set<MasterSubAccount>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceDtl> InvoiceDtls => Set<InvoiceDtl>();
    public DbSet<TempInvoice> TempInvoices => Set<TempInvoice>();
    public DbSet<TempInvoiceItem> TempInvoiceItems => Set<TempInvoiceItem>();
    public DbSet<TranMessage> Messages => Set<TranMessage>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        if (Database.IsNpgsql()) b.HasDefaultSchema("minitvan");
        b.Entity<Org>().HasIndex(x => x.ApiKey).IsUnique();
        b.Entity<Nnt>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.Mst }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<NntCks>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.NntId, x.CaNumber }).IsUnique();
            e.HasOne(x => x.Nnt).WithMany().HasForeignKey(x => x.NntId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<NetworkRegistration>(e =>
        {
            e.Property(x => x.DiscountAmount).HasPrecision(18, 2);
            e.Property(x => x.TotalAmount).HasPrecision(18, 2);
            e.Property(x => x.TotalAmountActual).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.PaymentCode }).IsUnique();
            e.HasOne(x => x.Nnt).WithMany().HasForeignKey(x => x.NntId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MasterRegistration>(e =>
        {
            e.Property(x => x.PricePerInvoice).HasPrecision(18, 2);
            e.Property(x => x.TotalAmount).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.MasterCode }).IsUnique();
            e.HasMany(x => x.SubAccounts).WithOne(s => s.MasterRegistration).HasForeignKey(s => s.MasterRegistrationId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MasterSubAccount>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.MasterRegistrationId, x.SubTaxCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<TempInvoice>(e =>
        {
            e.Property(x => x.TotalAmountWithoutVat).HasPrecision(18, 2);
            e.Property(x => x.TotalVatAmount).HasPrecision(18, 2);
            e.Property(x => x.TotalAmount).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.TInvoiceCode }).IsUnique();
            e.HasOne(x => x.Nnt).WithMany().HasForeignKey(x => x.NntId);
            e.HasMany(x => x.Items).WithOne(it => it.TempInvoice).HasForeignKey(it => it.TempInvoiceId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<TempInvoiceItem>(e =>
        {
            e.Property(x => x.Quantity).HasPrecision(18, 4);
            e.Property(x => x.UnitPrice).HasPrecision(18, 2);
            e.Property(x => x.AmountWithoutVat).HasPrecision(18, 2);
            e.Property(x => x.VatRate).HasPrecision(9, 2);
            e.Property(x => x.VatAmount).HasPrecision(18, 2);
            e.Property(x => x.TotalAmount).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.TempInvoiceId, x.Idx });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<Invoice>(e =>
        {
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.VatRate).HasPrecision(9, 2);
            e.Property(x => x.CurrencyRate).HasPrecision(18, 4);
            e.Property(x => x.TotalValFees).HasPrecision(18, 2);
            e.Property(x => x.TotalValDiscount).HasPrecision(18, 2);
            e.Property(x => x.TotalValVatOverride).HasPrecision(18, 2);
            e.Property(x => x.TotalGiamTru20).HasPrecision(18, 2);
            e.Property(x => x.TotalValPmt).HasPrecision(18, 2);
            e.Property(x => x.ValGoodsNotDeclareTax).HasPrecision(18, 2);
            e.Property(x => x.ValGoodsNotTaxable).HasPrecision(18, 2);
            e.Property(x => x.ValGoodsNotChargeTax).HasPrecision(18, 2);
            e.Property(x => x.ValGoodsVat5).HasPrecision(18, 2);
            e.Property(x => x.ValVat5).HasPrecision(18, 2);
            e.Property(x => x.ValGoodsVat8).HasPrecision(18, 2);
            e.Property(x => x.ValVat8).HasPrecision(18, 2);
            e.Property(x => x.ValGoodsVat10).HasPrecision(18, 2);
            e.Property(x => x.ValVat10).HasPrecision(18, 2);
            e.Ignore(x => x.VatAmount);
            e.Ignore(x => x.Total);
            e.HasIndex(x => x.TctCode).IsUnique();          // mã tra cứu GLOBAL (xuyên tenant)
            e.HasIndex(x => new { x.OrgId, x.NntId });
            e.HasOne(x => x.Nnt).WithMany().HasForeignKey(x => x.NntId);
            e.HasMany(x => x.Details).WithOne(d => d.Invoice).HasForeignKey(d => d.InvoiceId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InvoiceDtl>(e =>
        {
            e.Property(x => x.Qty).HasPrecision(18, 4);
            e.Property(x => x.UnitPrice).HasPrecision(18, 2);
            e.Property(x => x.DiscountRate).HasPrecision(9, 2);
            e.Property(x => x.ValDiscount).HasPrecision(18, 2);
            e.Property(x => x.ValInvoice).HasPrecision(18, 2);
            e.Property(x => x.VatRate).HasPrecision(9, 2);
            e.Property(x => x.ValTax).HasPrecision(18, 2);
            e.Property(x => x.ValAfterTax).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.InvoiceId, x.Idx });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<TranMessage>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.InvoiceId });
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
