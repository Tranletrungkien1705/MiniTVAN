using Microsoft.EntityFrameworkCore;
using MiniTVAN.Models;

namespace MiniTVAN.Data;

public partial class AppDbContext
{
    public DbSet<MstDealer> MstDealers => Set<MstDealer>();
    public DbSet<NntServiceStopRequest> NntServiceStopRequests => Set<NntServiceStopRequest>();
    public DbSet<MstGuiTongHopInfo> MstGuiTongHopInfos => Set<MstGuiTongHopInfo>();
    public DbSet<MstNotifyType> MstNotifyTypes => Set<MstNotifyType>();
    public DbSet<MstManageNotify> MstManageNotifies => Set<MstManageNotify>();
    public DbSet<MapUserInNotifyType> MapUserInNotifyTypes => Set<MapUserInNotifyType>();
    public DbSet<NotifyNotifyDtl> NotifyNotifyDtls => Set<NotifyNotifyDtl>();
    public DbSet<UserNotificationSetting> UserNotificationSettings => Set<UserNotificationSetting>();
    public DbSet<UserNotificationSettingItem> UserNotificationSettingItems => Set<UserNotificationSettingItem>();
    public DbSet<RptInvoiceForDashboard> RptInvoiceForDashboards => Set<RptInvoiceForDashboard>();

    private void OnModelCreatingTurboBWave2(ModelBuilder b)
    {
        b.Entity<MstDealer>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DLCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<NntServiceStopRequest>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.MST, x.ReqStopDate });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<MstGuiTongHopInfo>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.LKDLieu, x.KDLieu, x.BSLThu });
            e.HasIndex(x => new { x.OrgId, x.MessageSentCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<MstNotifyType>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.NotifyType }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<MstManageNotify>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.UserCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<MapUserInNotifyType>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.UserCode, x.NotifyType }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<NotifyNotifyDtl>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.NotifyNo, x.UserCode }).IsUnique();
            e.HasIndex(x => new { x.OrgId, x.UserCode, x.FlagRead });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<UserNotificationSetting>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.UserCode }).IsUnique();
            e.HasMany(x => x.Items).WithOne(i => i.Setting).HasForeignKey(i => i.SettingId).OnDelete(DeleteBehavior.Cascade);
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<UserNotificationSettingItem>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.SettingId, x.SolutionCode, x.TypeCode });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<RptInvoiceForDashboard>(e =>
        {
            e.Property(x => x.TotalAmontAfterVAT).HasPrecision(18, 2);
            e.HasIndex(x => new { x.OrgId, x.MST, x.ReportType }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
    }
}
