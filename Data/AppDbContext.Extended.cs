using Microsoft.EntityFrameworkCore;
using MiniTVAN.Models;

namespace MiniTVAN.Data;

/// <summary>
/// Phần mở rộng DbContext cho hệ sinh thái ToolGenNetWork (14 controller) &amp; 17 controller TVAN bổ sung.
/// </summary>
public partial class AppDbContext
{
    public DbSet<MstSvMstNetwork> MstSvMstNetworks => Set<MstSvMstNetwork>();
    public DbSet<MstSvOrgInNetwork> MstSvOrgInNetworks => Set<MstSvOrgInNetwork>();
    public DbSet<NetworkProvisionJob> NetworkProvisionJobs => Set<NetworkProvisionJob>();
    public DbSet<SysSolution> SysSolutions => Set<SysSolution>();
    public DbSet<SeqCounter> SeqCounters => Set<SeqCounter>();
    public DbSet<SysUserLicense> SysUserLicenses => Set<SysUserLicense>();
    public DbSet<MstGovIdType> MstGovIdTypes => Set<MstGovIdType>();
    public DbSet<MstPaymentMethod> MstPaymentMethods => Set<MstPaymentMethod>();
    public DbSet<InosBizMeta> InosBizMetas => Set<InosBizMeta>();
    public DbSet<MstTvanInteg> MstTvanIntegs => Set<MstTvanInteg>();
    public DbSet<MstOrganization> MstOrganizations => Set<MstOrganization>();
    public DbSet<MstOrganizationTcgp> MstOrganizationTcgps => Set<MstOrganizationTcgp>();
    public DbSet<MstOrganizationTctn> MstOrganizationTctns => Set<MstOrganizationTctn>();
    public DbSet<MstTypeCode> MstTypeCodes => Set<MstTypeCode>();
    public DbSet<MstMessageTemplate> MstMessageTemplates => Set<MstMessageTemplate>();
    public DbSet<MstDynamicComma> MstDynamicCommas => Set<MstDynamicComma>();
    public DbSet<MstSortColumnInvoice> MstSortColumnInvoices => Set<MstSortColumnInvoice>();
    public DbSet<LogTctTransaction> LogTctTransactions => Set<LogTctTransaction>();
    public DbSet<ExternalTvanSyncLog> ExternalTvanSyncLogs => Set<ExternalTvanSyncLog>();
    public DbSet<MstOrderRecord> MstOrderRecords => Set<MstOrderRecord>();
    public DbSet<OsEfyTvanConfig> OsEfyTvanConfigs => Set<OsEfyTvanConfig>();

    private void OnModelCreatingExtended(ModelBuilder b)
    {
        b.Entity<MstSvMstNetwork>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.NetworkID }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstSvOrgInNetwork>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.NetworkID, x.MST });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<NetworkProvisionJob>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.JobCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SysSolution>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.SolutionCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SeqCounter>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.SeqKey }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<SysUserLicense>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.UserCode, x.MST }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstGovIdType>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.GovIDType }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstPaymentMethod>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.PaymentMethodCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<InosBizMeta>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.Category, x.Code }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstTvanInteg>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.OrgCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstOrganization>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.OrganizationCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstOrganizationTcgp>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.MST }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstOrganizationTctn>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.MST }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstTypeCode>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.TypeCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstMessageTemplate>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.MessageTplCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstDynamicComma>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.OrgCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstSortColumnInvoice>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.NetworkID, x.ColumnCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<LogTctTransaction>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.MessageRefCode }).IsUnique();
            e.HasIndex(x => new { x.OrgId, x.MSTSeller, x.TypeCode });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<ExternalTvanSyncLog>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.Provider, x.CreatedAt });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<MstOrderRecord>(e =>
        {
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.OrderNo }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
        b.Entity<OsEfyTvanConfig>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ConfigCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
    }
}
