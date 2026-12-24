using Microsoft.EntityFrameworkCore;
using MiniTVAN.Models;

namespace MiniTVAN.Data;

public partial class AppDbContext : DbContext
{
    private readonly Guid _orgId;
    private readonly ITenantContext _tenant;
    public AppDbContext(DbContextOptions<AppDbContext> options, ITenantContext tenant) : base(options) => (_orgId, _tenant) = (tenant.OrgId, tenant);

    public DbSet<Org> Orgs => Set<Org>();
    public DbSet<Nnt> Nnts => Set<Nnt>();
    public DbSet<NntCks> NntCks => Set<NntCks>();
    public DbSet<NetworkRegistration> NetworkRegistrations => Set<NetworkRegistration>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceDtl> InvoiceDtls => Set<InvoiceDtl>();
    public DbSet<TvanMediaBundle> TvanMediaBundles => Set<TvanMediaBundle>();
    public DbSet<TempInvoice> TempInvoices => Set<TempInvoice>();
    public DbSet<ServicePackage> ServicePackages => Set<ServicePackage>();
    public DbSet<PackageOrder> PackageOrders => Set<PackageOrder>();
    public DbSet<DmsInvoice> DmsInvoices => Set<DmsInvoice>();
    public DbSet<InvoiceTemplateConfig> InvoiceTemplateConfigs => Set<InvoiceTemplateConfig>();
    public DbSet<InvoiceInput> InvoiceInputs => Set<InvoiceInput>();
    public DbSet<PasswordResetRequest> PasswordResetRequests => Set<PasswordResetRequest>();
    public DbSet<UserActivationLog> UserActivationLogs => Set<UserActivationLog>();
    public DbSet<PaymentOrderVnp> PaymentOrderVnps => Set<PaymentOrderVnp>();
    public DbSet<CustomerNnt> CustomerNnts => Set<CustomerNnt>();
    public DbSet<InvoiceImportRow> InvoiceImportRows => Set<InvoiceImportRow>();
    public DbSet<InvoiceTempGroup> InvoiceTempGroups => Set<InvoiceTempGroup>();
    public DbSet<MstInvoiceNntType> MstInvoiceNntTypes => Set<MstInvoiceNntType>();
    public DbSet<DmsSignLog> DmsSignLogs => Set<DmsSignLog>();
    public DbSet<MstProvince> MstProvinces => Set<MstProvince>();
    public DbSet<MstDistrict> MstDistricts => Set<MstDistrict>();
    public DbSet<MstInvoiceType> MstInvoiceTypes => Set<MstInvoiceType>();
    public DbSet<PrdProductId> PrdProductIds => Set<PrdProductId>();
    public DbSet<InvoiceLicense> InvoiceLicenses => Set<InvoiceLicense>();
    public DbSet<PrmPromotion> PrmPromotions => Set<PrmPromotion>();
    public DbSet<PrmPromotionPrm> PrmPromotionPrms => Set<PrmPromotionPrm>();
    public DbSet<PrmPromotionPrmSpec> PrmPromotionPrmSpecs => Set<PrmPromotionPrmSpec>();
    public DbSet<TranMessage> Messages => Set<TranMessage>();
    public DbSet<TvanTransmissionQueueItem> TvanTransmissionQueue => Set<TvanTransmissionQueueItem>();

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
        b.Entity<TempInvoice>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.TInvoiceCode }).IsUnique();
            e.HasOne(x => x.Nnt).WithMany().HasForeignKey(x => x.NntId);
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
            e.HasIndex(x => new { x.NntId, x.ExternalRef }).IsUnique();   // gửi lại cùng docRef không ra hóa đơn thứ hai
            e.HasIndex(x => x.TctCode).IsUnique();          // mã tra cứu GLOBAL (xuyên tenant)
            e.HasIndex(x => new { x.OrgId, x.NntId });
            e.HasOne(x => x.Nnt).WithMany().HasForeignKey(x => x.NntId);
            e.HasMany(x => x.Details).WithOne(d => d.Invoice).HasForeignKey(d => d.InvoiceId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<TvanMediaBundle>(e => { e.HasIndex(x => new { x.OrgId, x.Scope }).IsUnique(); e.HasQueryFilter(x => x.OrgId == _orgId); });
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
        b.Entity<ServicePackage>(e =>
        {
            e.Property(x => x.UnitPrice).HasPrecision(18, 2);
            e.Property(x => x.VatRate).HasPrecision(9, 2);
            e.HasIndex(x => new { x.OrgId, x.PackageCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<PackageOrder>(e =>
        {
            e.Property(x => x.UnitPrice).HasPrecision(18, 2);
            e.Property(x => x.SubTotal).HasPrecision(18, 2);
            e.Property(x => x.DiscountAmount).HasPrecision(18, 2);
            e.Property(x => x.VatRate).HasPrecision(9, 2);
            e.Property(x => x.VatAmount).HasPrecision(18, 2);
            e.Property(x => x.TotalPrice).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.OrderCode }).IsUnique();
            e.HasOne(x => x.Nnt).WithMany().HasForeignKey(x => x.NntId);
            e.HasOne(x => x.Package).WithMany().HasForeignKey(x => x.PackageId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<DmsInvoice>(e =>
        {
            e.Property(x => x.TotalAmountWithoutVat).HasPrecision(18, 2);
            e.Property(x => x.VatRate).HasPrecision(9, 2);
            e.Property(x => x.TotalVatAmount).HasPrecision(18, 2);
            e.Property(x => x.TotalAmount).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.TransactionId }).IsUnique();
            e.HasOne(x => x.Nnt).WithMany().HasForeignKey(x => x.NntId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InvoiceTemplateConfig>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.TemplateCode }).IsUnique();
            e.HasIndex(x => new { x.OrgId, x.TaxCode, x.InvoiceTemplate, x.InvoiceSeries }).IsUnique();
            e.HasOne(x => x.Nnt).WithMany().HasForeignKey(x => x.NntId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InvoiceInput>(e =>
        {
            e.Property(x => x.CurrencyRate).HasPrecision(18, 4);
            e.Property(x => x.TotalValInvoice).HasPrecision(18, 2);
            e.Property(x => x.TotalValVat).HasPrecision(18, 2);
            e.Property(x => x.TotalValPmt).HasPrecision(18, 2);
            e.Property(x => x.ValGoodsNotTaxable).HasPrecision(18, 2);
            e.Property(x => x.ValGoodsNotChargeTax).HasPrecision(18, 2);
            e.Property(x => x.ValGoodsVat5).HasPrecision(18, 2);
            e.Property(x => x.ValVat5).HasPrecision(18, 2);
            e.Property(x => x.ValGoodsVat8).HasPrecision(18, 2);
            e.Property(x => x.ValVat8).HasPrecision(18, 2);
            e.Property(x => x.ValGoodsVat10).HasPrecision(18, 2);
            e.Property(x => x.ValVat10).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.InvoiceCode }).IsUnique();
            e.HasOne(x => x.Nnt).WithMany().HasForeignKey(x => x.NntId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<PasswordResetRequest>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.Email, x.ResetCode });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<UserActivationLog>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.Mst });
            e.HasIndex(x => new { x.OrgId, x.Uuid });
            e.HasOne(x => x.Nnt).WithMany().HasForeignKey(x => x.NntId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<PaymentOrderVnp>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.VnpTxnRef });
            e.HasOne(x => x.PackageOrder).WithMany().HasForeignKey(x => x.PackageOrderId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<CustomerNnt>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.Mst, x.CustomerNntCode }).IsUnique();
            e.HasOne(x => x.Nnt).WithMany().HasForeignKey(x => x.NntId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InvoiceImportRow>(e =>
        {
            e.Property(x => x.CurrencyRate).HasPrecision(18, 4);
            e.Property(x => x.UnitPrice).HasPrecision(18, 2);
            e.Property(x => x.Qty).HasPrecision(18, 4);
            e.Property(x => x.ValInvoice).HasPrecision(18, 2);
            e.Property(x => x.ValTax).HasPrecision(18, 2);
            e.Property(x => x.DiscountRate).HasPrecision(9, 2);
            e.Property(x => x.ValDiscount).HasPrecision(18, 2);
            e.Property(x => x.ValGoodsNotDeclareTax).HasPrecision(18, 2);
            e.Property(x => x.ValGoodsNotTaxable).HasPrecision(18, 2);
            e.Property(x => x.ValGoodsNotChargeTax).HasPrecision(18, 2);
            e.Property(x => x.ValGoodsVat5).HasPrecision(18, 2);
            e.Property(x => x.ValVat5).HasPrecision(18, 2);
            e.Property(x => x.ValGoodsVat8).HasPrecision(18, 2);
            e.Property(x => x.ValVat8).HasPrecision(18, 2);
            e.Property(x => x.ValGoodsVat10).HasPrecision(18, 2);
            e.Property(x => x.ValVat10).HasPrecision(18, 2);
            e.Property(x => x.TotalValInvoice).HasPrecision(18, 2);
            e.Property(x => x.TotalValVat).HasPrecision(18, 2);
            e.Property(x => x.TotalValPmt).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.BatchCode, x.InvoiceCode });
            e.HasOne(x => x.Nnt).WithMany().HasForeignKey(x => x.NntId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InvoiceTempGroup>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.InvoiceTGroupCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstInvoiceNntType>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.InvoiceNntTypeCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<DmsSignLog>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.OsDmsRefNo });
            e.HasIndex(x => new { x.OrgId, x.InvoiceCode });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstProvince>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ProvinceCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstDistrict>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DistrictCode }).IsUnique();
            e.HasIndex(x => new { x.OrgId, x.ProvinceCode });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstInvoiceType>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.InvoiceType }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<PrdProductId>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ProductId }).IsUnique();
            e.HasIndex(x => new { x.OrgId, x.SpecCode });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InvoiceLicense>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.Mst }).IsUnique();
            e.HasOne(x => x.Nnt).WithMany().HasForeignKey(x => x.NntId);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<PrmPromotion>(e =>
        {
            e.Property(x => x.BudgetVal).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.PrmCodeSys }).IsUnique();
            e.HasMany(x => x.Items).WithOne(i => i.Promotion).HasForeignKey(i => i.PrmPromotionId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Specs).WithOne(s => s.Promotion).HasForeignKey(s => s.PrmPromotionId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<PrmPromotionPrm>(e =>
        {
            e.Property(x => x.Qty).HasPrecision(18, 4);
            e.Property(x => x.UpDc).HasPrecision(18, 2);
            e.Property(x => x.UpRateDc).HasPrecision(9, 2);
            e.Property(x => x.UpDcMax).HasPrecision(18, 2);
            e.Property(x => x.ValOrdDc).HasPrecision(18, 2);
            e.Property(x => x.ValOrdRateDc).HasPrecision(9, 2);
            e.Property(x => x.ValOrdDcMax).HasPrecision(18, 2);
            e.Property(x => x.ExchangeRate).HasPrecision(18, 4);
            e.Property(x => x.SetCountOrd).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.PrmCodeSys, x.Idx });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<PrmPromotionPrmSpec>(e =>
        {
            e.Property(x => x.UVatRate).HasPrecision(9, 2);
            e.HasIndex(x => new { x.OrgId, x.PrmCodeSys, x.Idx });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<TvanTransmissionQueueItem>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.MTDiep });
            e.HasIndex(x => new { x.OrgId, x.Status, x.ResponseCode });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        OnModelCreatingTurboB(b);
        OnModelCreatingTurboBWave2(b);
        OnModelCreatingTurboBWave3(b);
        OnModelCreatingTurboBWave4(b);
        OnModelCreatingTurboBWave5(b);
        OnModelCreatingWave9(b);
        OnModelCreatingExtended(b);
        OnModelCreatingRecurringBilling(b);
        OnModelCreatingWebhooks(b);
    }

    public override int SaveChanges() { StampOrg(); return base.SaveChanges(); }
    public override Task<int> SaveChangesAsync(CancellationToken ct = default) { StampOrg(); return base.SaveChangesAsync(ct); }
    private void StampOrg()
    {
        foreach (var e in ChangeTracker.Entries<IOrgOwned>())
            if (e.State == EntityState.Added) e.Entity.OrgId = _tenant.OrgId;   // không nhận mã tổ chức từ thân yêu cầu
            else if (e.State == EntityState.Modified && e.Property(x => x.OrgId).IsModified) e.Entity.OrgId = e.Property(x => x.OrgId).OriginalValue;
    }
}
