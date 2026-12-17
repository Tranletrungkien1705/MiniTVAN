using Microsoft.EntityFrameworkCore;
using MiniTVAN.Models;

namespace MiniTVAN.Data;

public static partial class Seeder
{
    private static async Task SeedTurboBWave2Async(AppDbContext db)
    {
        await MigrateSqliteTurboBWave2Async(db);
        await MigratePostgresTurboBWave2Async(db);

        var nowStr = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        var today = DateTime.Today.ToString("yyyy-MM-dd");

        if (!await db.MstDealers.AnyAsync())
        {
            db.MstDealers.AddRange(
                new MstDealer
                {
                    DLCode = "VINATVAN",
                    NetworkID = "NET01",
                    DLLevel = "1",
                    ProvinceCode = "01",
                    DLName = "Công ty CP Công nghệ VinaTVAN",
                    DLType = "MASTER",
                    DLAddress = "Tầng 12, Toà nhà TTC, 19 Duy Tân, Cầu Giấy, Hà Nội",
                    DLPresentBy = "Nguyễn Văn Tùng",
                    DLEmail = "support@vinatvan.vn",
                    DLPhoneNo = "02473068889",
                    FlagActive = "1",
                    LogLUDTimeUTC = nowStr,
                    LogLUBy = "seed"
                },
                new MstDealer
                {
                    DLCode = "DL_HANOI",
                    DLCodeParent = "VINATVAN",
                    NetworkID = "NET01",
                    DLLevel = "2",
                    ProvinceCode = "01",
                    DLName = "Đại lý TVAN Hà Nội",
                    DLType = "AGENCY",
                    DLAddress = "Số 88 Láng Hạ, Đống Đa, Hà Nội",
                    DLPresentBy = "Trần Minh Quân",
                    DLEmail = "hanoi@tvan.vn",
                    DLPhoneNo = "02438889999",
                    FlagActive = "1",
                    LogLUDTimeUTC = nowStr,
                    LogLUBy = "seed"
                },
                new MstDealer
                {
                    DLCode = "DL_HCM",
                    DLCodeParent = "VINATVAN",
                    NetworkID = "NET01",
                    DLLevel = "2",
                    ProvinceCode = "79",
                    DLName = "Đại lý TVAN TP.HCM",
                    DLType = "AGENCY",
                    DLAddress = "256 Nguyễn Thị Minh Khai, Q.3, TP.HCM",
                    DLPresentBy = "Lê Hoàng Anh",
                    DLEmail = "hcm@tvan.vn",
                    DLPhoneNo = "02839991111",
                    FlagActive = "1",
                    LogLUDTimeUTC = nowStr,
                    LogLUBy = "seed"
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstGuiTongHopInfos.AnyAsync())
        {
            db.MstGuiTongHopInfos.AddRange(
                new MstGuiTongHopInfo
                {
                    LKDLieu = "N",
                    KDLieu = today,
                    BSLThu = "0",
                    NntOrgID = "0101243150",
                    MessageSentCode = "TD400-SENT-2026-0001",
                    XMLFilePath = "bth/2026/TD400_0101243150_0001.xml",
                    MessageTCTNCode = "TCNT-2026-88001",
                    XMLTCTNPath = "bth/2026/TCNT_88001.xml",
                    MessageStatus = "ACCEPTED",
                    MessageTCTCode = "TCT-2026-99001",
                    MessageReplyCode = "TB01-TCT-0001",
                    ReplyXMLPath = "bth/2026/TCT_Reply_99001.xml",
                    Remark = "Cơ quan thuế đã tiếp nhận và chấp nhận BTH ngày",
                    LogLUDTimeUTC = nowStr,
                    LogLUBy = "seed"
                },
                new MstGuiTongHopInfo
                {
                    LKDLieu = "T",
                    KDLieu = DateTime.Today.ToString("yyyy-MM"),
                    BSLThu = "1",
                    NntOrgID = "0101243150",
                    MessageSentCode = "TD400-SENT-2026-0002",
                    XMLFilePath = "bth/2026/TD400_0101243150_0002.xml",
                    MessageTCTNCode = "TCNT-2026-88002",
                    XMLTCTNPath = "bth/2026/TCNT_88002.xml",
                    MessageStatus = "SENT_TCT",
                    MessageTCTCode = "",
                    MessageReplyCode = "",
                    ReplyXMLPath = "",
                    Remark = "Đang chờ phản hồi thông điệp 202 từ Tổng cục Thuế",
                    LogLUDTimeUTC = nowStr,
                    LogLUBy = "seed"
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstNotifyTypes.AnyAsync())
        {
            db.MstNotifyTypes.AddRange(
                new MstNotifyType { NotifyType = "INVOICE_ISSUE", NotifyDesc = "Phát hành HĐĐT", DefaultActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstNotifyType { NotifyType = "TCT_RESULT", NotifyDesc = "Kết quả CQT trả về", DefaultActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstNotifyType { NotifyType = "EXPIRE_LICENSE", NotifyDesc = "Cảnh báo hết hạn gói", DefaultActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstNotifyType { NotifyType = "SYSTEM_ALERT", NotifyDesc = "Thông báo hệ thống", DefaultActive = "0", LogLUDTimeUTC = nowStr, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstManageNotifies.AnyAsync())
        {
            db.MstManageNotifies.AddRange(
                new MstManageNotify { UserCode = "admin@dongdo.vn", UserName = "Quản trị Đông Đô", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstManageNotify { UserCode = "ketoan@dongdo.vn", UserName = "Kế toán trưởng", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstManageNotify { UserCode = "operator@dongdo.vn", UserName = "Nhân viên vận hành", LogLUDTimeUTC = nowStr, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MapUserInNotifyTypes.AnyAsync())
        {
            db.MapUserInNotifyTypes.AddRange(
                new MapUserInNotifyType { UserCode = "admin@dongdo.vn", NotifyType = "INVOICE_ISSUE", FlagNotify = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MapUserInNotifyType { UserCode = "admin@dongdo.vn", NotifyType = "TCT_RESULT", FlagNotify = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MapUserInNotifyType { UserCode = "admin@dongdo.vn", NotifyType = "EXPIRE_LICENSE", FlagNotify = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MapUserInNotifyType { UserCode = "ketoan@dongdo.vn", NotifyType = "INVOICE_ISSUE", FlagNotify = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MapUserInNotifyType { UserCode = "ketoan@dongdo.vn", NotifyType = "TCT_RESULT", FlagNotify = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.NotifyNotifyDtls.AnyAsync())
        {
            db.NotifyNotifyDtls.AddRange(
                new NotifyNotifyDtl
                {
                    NotifyNo = "NT-2026-0001",
                    UserCode = "admin@dongdo.vn",
                    CreateDTimeUTC = DateTime.UtcNow.AddHours(-2).ToString("yyyy-MM-dd HH:mm:ss"),
                    CreateBy = "system",
                    FlagRead = "0",
                    FlagActive = "1",
                    NnNotifyDesc = "Hóa đơn 1C26TAA - 00000001 đã được Tổng cục Thuế cấp mã 0026082512345678.",
                    NnEffDateStart = today,
                    NnEffDateEnd = DateTime.Today.AddMonths(1).ToString("yyyy-MM-dd"),
                    LogLUDTimeUTC = nowStr,
                    LogLUBy = "seed"
                },
                new NotifyNotifyDtl
                {
                    NotifyNo = "NT-2026-0002",
                    UserCode = "admin@dongdo.vn",
                    CreateDTimeUTC = DateTime.UtcNow.AddDays(-1).ToString("yyyy-MM-dd HH:mm:ss"),
                    CreateBy = "system",
                    FlagRead = "1",
                    FlagActive = "1",
                    NnNotifyDesc = "Bảng tổng hợp dữ liệu hóa đơn kỳ " + today + " đã truyền thành công tới TCNT.",
                    NnEffDateStart = today,
                    NnEffDateEnd = DateTime.Today.AddMonths(1).ToString("yyyy-MM-dd"),
                    LogLUDTimeUTC = nowStr,
                    LogLUBy = "seed"
                },
                new NotifyNotifyDtl
                {
                    NotifyNo = "NT-2026-0003",
                    UserCode = "admin@dongdo.vn",
                    CreateDTimeUTC = DateTime.UtcNow.AddMinutes(-30).ToString("yyyy-MM-dd HH:mm:ss"),
                    CreateBy = "system",
                    FlagRead = "0",
                    FlagActive = "1",
                    NnNotifyDesc = "Chứng thư số VNPT-CA của đơn vị 0101243150 còn hiệu lực đến 01/01/2028.",
                    NnEffDateStart = today,
                    NnEffDateEnd = DateTime.Today.AddMonths(1).ToString("yyyy-MM-dd"),
                    LogLUDTimeUTC = nowStr,
                    LogLUBy = "seed"
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.UserNotificationSettings.AnyAsync())
        {
            var setting = new UserNotificationSetting
            {
                UserCode = "admin@dongdo.vn",
                UserId = 1001,
                NetworkId = "NET01",
                Sound = true,
                Popup = true,
                LogLUDTimeUTC = nowStr,
                LogLUBy = "seed",
                Items = new List<UserNotificationSettingItem>
                {
                    new() { SolutionCode = "HDDT", SolutionName = "Hóa đơn điện tử T-VAN", TypeCode = "INVOICE_SIGN", Description = "Thông báo khi phát hành / ký số hóa đơn", Enable = true },
                    new() { SolutionCode = "TVAN_TCT", SolutionName = "Truyền nhận Tổng cục Thuế", TypeCode = "TCT_CALLBACK", Description = "Thông báo kết quả tiếp nhận từ TCT", Enable = true },
                    new() { SolutionCode = "LICENSE", SolutionName = "Gói cước & Gia hạn", TypeCode = "LIC_EXPIRE", Description = "Cảnh báo sắp hết số lượng hóa đơn", Enable = true },
                    new() { SolutionCode = "System", SolutionName = "Bảo trì & Nâng cấp hệ thống", TypeCode = "SYS_MAINT", Description = "Thông báo bảo trì định kỳ", Enable = true },
                    new() { SolutionCode = "System", SolutionName = "Cảnh báo đăng nhập", TypeCode = "SYS_SECURITY", Description = "Cảnh báo đổi mật khẩu / đăng nhập mới", Enable = false }
                }
            };
            db.UserNotificationSettings.Add(setting);
            await db.SaveChangesAsync();
        }

        if (!await db.NntServiceStopRequests.AnyAsync())
        {
            db.NntServiceStopRequests.Add(new NntServiceStopRequest
            {
                MST = "0312345678",
                NNTFullName = "Công ty TNHH Miền Nam",
                GovTaxName = "Cục Thuế TP. Hồ Chí Minh",
                ServiceStopReason = "4",
                ServiceStopDetails = "Chuyển đổi chi nhánh sang hạch toán phụ thuộc",
                ReqStopDate = today,
                Status = "DRAFT",
                LogLUDTimeUTC = nowStr,
                LogLUBy = "seed"
            });
            await db.SaveChangesAsync();
        }

        if (!await db.RptInvoiceForDashboards.AnyAsync())
        {
            db.RptInvoiceForDashboards.AddRange(
                new RptInvoiceForDashboard { MST = "0101243150", ReportType = "InvoiceInvoiceDate", TotalQtyInvoice = 3, TotalAmontAfterVAT = 125_000_000m, TotalQty = 1000, TotalQtyIssued = 1000, TotalQtyUsed = 250, TotalQtyCancel = 5, QtyRemain = 745 },
                new RptInvoiceForDashboard { MST = "0101243150", ReportType = "InvoiceInvoiceMonth", TotalQtyInvoice = 28, TotalAmontAfterVAT = 980_000_000m, TotalQty = 1000, TotalQtyIssued = 1000, TotalQtyUsed = 250, TotalQtyCancel = 5, QtyRemain = 745 },
                new RptInvoiceForDashboard { MST = "0101243150", ReportType = "InvoiceInvoiceQuarter", TotalQtyInvoice = 84, TotalAmontAfterVAT = 2_750_000_000m, TotalQty = 1000, TotalQtyIssued = 1000, TotalQtyUsed = 250, TotalQtyCancel = 5, QtyRemain = 745 },
                new RptInvoiceForDashboard { MST = "0101243150", ReportType = "InvoiceInvoiceYear", TotalQtyInvoice = 245, TotalAmontAfterVAT = 8_420_000_000m, TotalQty = 1000, TotalQtyIssued = 1000, TotalQtyUsed = 250, TotalQtyCancel = 5, QtyRemain = 745 },
                new RptInvoiceForDashboard { MST = "0101243150", ReportType = "InvoiceCreateDate", TotalQtyInvoice = 4, TotalAmontAfterVAT = 0m },
                new RptInvoiceForDashboard { MST = "0101243150", ReportType = "InvoicePending", TotalQtyInvoice = 2, TotalAmontAfterVAT = 0m }
            );
            await db.SaveChangesAsync();
        }
    }

    private static async Task MigrateSqliteTurboBWave2Async(AppDbContext db)
    {
        if (!db.Database.IsSqlite()) return;

        var ddl = new[]
        {
            @"CREATE TABLE IF NOT EXISTS ""MstDealers"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""DLCode"" TEXT NOT NULL DEFAULT '',
                ""DLCodeParent"" TEXT NULL,
                ""NetworkID"" TEXT NULL,
                ""DLBUCode"" TEXT NULL,
                ""DLBUPattern"" TEXT NULL,
                ""DLLevel"" TEXT NULL,
                ""ProvinceCode"" TEXT NULL,
                ""DLName"" TEXT NOT NULL DEFAULT '',
                ""DLType"" TEXT NULL,
                ""DLAddress"" TEXT NULL,
                ""DLPresentBy"" TEXT NULL,
                ""DLGovIDNumber"" TEXT NULL,
                ""DLEmail"" TEXT NULL,
                ""DLPhoneNo"" TEXT NULL,
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstDealers_OrgId_DLCode"" ON ""MstDealers"" (""OrgId"", ""DLCode"")",
            @"CREATE TABLE IF NOT EXISTS ""NntServiceStopRequests"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""MST"" TEXT NOT NULL DEFAULT '',
                ""NNTFullName"" TEXT NULL,
                ""GovTaxName"" TEXT NULL,
                ""ServiceStopReason"" TEXT NOT NULL DEFAULT '1',
                ""ServiceStopDetails"" TEXT NOT NULL DEFAULT '',
                ""ReqStopDate"" TEXT NOT NULL DEFAULT '',
                ""XmlContent"" TEXT NULL,
                ""ContentSigned"" TEXT NULL,
                ""SignatureSerial"" TEXT NULL,
                ""Status"" TEXT NOT NULL DEFAULT 'DRAFT',
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE INDEX IF NOT EXISTS ""IX_NntServiceStopRequests_OrgId_MST_ReqStopDate"" ON ""NntServiceStopRequests"" (""OrgId"", ""MST"", ""ReqStopDate"")",
            @"CREATE TABLE IF NOT EXISTS ""MstGuiTongHopInfos"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""LKDLieu"" TEXT NOT NULL DEFAULT 'N',
                ""KDLieu"" TEXT NOT NULL DEFAULT '',
                ""BSLThu"" TEXT NOT NULL DEFAULT '0',
                ""NntOrgID"" TEXT NULL,
                ""MessageSentCode"" TEXT NOT NULL DEFAULT '',
                ""XMLFilePath"" TEXT NULL,
                ""MessageTCTNCode"" TEXT NULL,
                ""XMLTCTNPath"" TEXT NULL,
                ""MessageStatus"" TEXT NOT NULL DEFAULT 'SENT',
                ""MessageTCTCode"" TEXT NULL,
                ""MessageReplyCode"" TEXT NULL,
                ""ReplyXMLPath"" TEXT NULL,
                ""Remark"" TEXT NULL,
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstGuiTongHopInfos_OrgId_MessageSentCode"" ON ""MstGuiTongHopInfos"" (""OrgId"", ""MessageSentCode"")",
            @"CREATE INDEX IF NOT EXISTS ""IX_MstGuiTongHopInfos_OrgId_LKDLieu_KDLieu_BSLThu"" ON ""MstGuiTongHopInfos"" (""OrgId"", ""LKDLieu"", ""KDLieu"", ""BSLThu"")",
            @"CREATE TABLE IF NOT EXISTS ""MstNotifyTypes"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""NotifyType"" TEXT NOT NULL DEFAULT '',
                ""NotifyDesc"" TEXT NOT NULL DEFAULT '',
                ""DefaultActive"" TEXT NOT NULL DEFAULT '1',
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstNotifyTypes_OrgId_NotifyType"" ON ""MstNotifyTypes"" (""OrgId"", ""NotifyType"")",
            @"CREATE TABLE IF NOT EXISTS ""MstManageNotifies"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""UserCode"" TEXT NOT NULL DEFAULT '',
                ""UserName"" TEXT NOT NULL DEFAULT '',
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstManageNotifies_OrgId_UserCode"" ON ""MstManageNotifies"" (""OrgId"", ""UserCode"")",
            @"CREATE TABLE IF NOT EXISTS ""MapUserInNotifyTypes"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""UserCode"" TEXT NOT NULL DEFAULT '',
                ""NotifyType"" TEXT NOT NULL DEFAULT '',
                ""FlagNotify"" TEXT NOT NULL DEFAULT '0',
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MapUserInNotifyTypes_OrgId_UserCode_NotifyType"" ON ""MapUserInNotifyTypes"" (""OrgId"", ""UserCode"", ""NotifyType"")",
            @"CREATE TABLE IF NOT EXISTS ""NotifyNotifyDtls"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""NotifyNo"" TEXT NOT NULL DEFAULT '',
                ""UserCode"" TEXT NOT NULL DEFAULT '',
                ""CreateDTimeUTC"" TEXT NOT NULL DEFAULT '',
                ""CreateBy"" TEXT NULL,
                ""FlagRead"" TEXT NOT NULL DEFAULT '0',
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL,
                ""NnNotifyDesc"" TEXT NOT NULL DEFAULT '',
                ""NnEffDateStart"" TEXT NULL,
                ""NnEffDateEnd"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_NotifyNotifyDtls_OrgId_NotifyNo_UserCode"" ON ""NotifyNotifyDtls"" (""OrgId"", ""NotifyNo"", ""UserCode"")",
            @"CREATE INDEX IF NOT EXISTS ""IX_NotifyNotifyDtls_OrgId_UserCode_FlagRead"" ON ""NotifyNotifyDtls"" (""OrgId"", ""UserCode"", ""FlagRead"")",
            @"CREATE TABLE IF NOT EXISTS ""UserNotificationSettings"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""UserCode"" TEXT NOT NULL DEFAULT '',
                ""UserId"" INTEGER NOT NULL DEFAULT 0,
                ""NetworkId"" TEXT NULL,
                ""Sound"" INTEGER NOT NULL DEFAULT 1,
                ""Popup"" INTEGER NOT NULL DEFAULT 1,
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_UserNotificationSettings_OrgId_UserCode"" ON ""UserNotificationSettings"" (""OrgId"", ""UserCode"")",
            @"CREATE TABLE IF NOT EXISTS ""UserNotificationSettingItems"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""SettingId"" INTEGER NOT NULL,
                ""SolutionCode"" TEXT NOT NULL DEFAULT '',
                ""SolutionName"" TEXT NOT NULL DEFAULT '',
                ""TypeCode"" TEXT NOT NULL DEFAULT '',
                ""Description"" TEXT NULL,
                ""Enable"" INTEGER NOT NULL DEFAULT 1,
                CONSTRAINT ""FK_UserNotificationSettingItems_UserNotificationSettings_SettingId"" FOREIGN KEY (""SettingId"") REFERENCES ""UserNotificationSettings"" (""Id"") ON DELETE CASCADE
            )",
            @"CREATE INDEX IF NOT EXISTS ""IX_UserNotificationSettingItems_OrgId_SettingId_SolutionCode_TypeCode"" ON ""UserNotificationSettingItems"" (""OrgId"", ""SettingId"", ""SolutionCode"", ""TypeCode"")",
            @"CREATE TABLE IF NOT EXISTS ""RptInvoiceForDashboards"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""MST"" TEXT NOT NULL DEFAULT '',
                ""ReportType"" TEXT NOT NULL DEFAULT '',
                ""TotalAmontAfterVAT"" TEXT NOT NULL DEFAULT '0',
                ""TotalQtyInvoice"" INTEGER NOT NULL DEFAULT 0,
                ""TotalQty"" INTEGER NOT NULL DEFAULT 0,
                ""TotalQtyIssued"" INTEGER NOT NULL DEFAULT 0,
                ""TotalQtyUsed"" INTEGER NOT NULL DEFAULT 0,
                ""TotalQtyCancel"" INTEGER NOT NULL DEFAULT 0,
                ""QtyRemain"" INTEGER NOT NULL DEFAULT 0
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_RptInvoiceForDashboards_OrgId_MST_ReportType"" ON ""RptInvoiceForDashboards"" (""OrgId"", ""MST"", ""ReportType"")"
        };

        foreach (var s in ddl)
        {
            await db.Database.ExecuteSqlRawAsync(s);
        }
    }

    private static async Task MigratePostgresTurboBWave2Async(AppDbContext db)
    {
        if (!db.Database.IsNpgsql()) return;

        var sql = new[]
        {
            "CREATE TABLE IF NOT EXISTS minitvan.\"MstDealers\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"DLCode\" text NOT NULL DEFAULT '', \"DLCodeParent\" text NULL, \"NetworkID\" text NULL, \"DLBUCode\" text NULL, \"DLBUPattern\" text NULL, \"DLLevel\" text NULL, \"ProvinceCode\" text NULL, \"DLName\" text NOT NULL DEFAULT '', \"DLType\" text NULL, \"DLAddress\" text NULL, \"DLPresentBy\" text NULL, \"DLGovIDNumber\" text NULL, \"DLEmail\" text NULL, \"DLPhoneNo\" text NULL, \"FlagActive\" text NOT NULL DEFAULT '1', \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstDealers_OrgId_DLCode\" ON minitvan.\"MstDealers\" (\"OrgId\", \"DLCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"NntServiceStopRequests\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"MST\" text NOT NULL DEFAULT '', \"NNTFullName\" text NULL, \"GovTaxName\" text NULL, \"ServiceStopReason\" text NOT NULL DEFAULT '1', \"ServiceStopDetails\" text NOT NULL DEFAULT '', \"ReqStopDate\" text NOT NULL DEFAULT '', \"XmlContent\" text NULL, \"ContentSigned\" text NULL, \"SignatureSerial\" text NULL, \"Status\" text NOT NULL DEFAULT 'DRAFT', \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL)",
            "CREATE INDEX IF NOT EXISTS \"IX_NntServiceStopRequests_OrgId_MST_ReqStopDate\" ON minitvan.\"NntServiceStopRequests\" (\"OrgId\", \"MST\", \"ReqStopDate\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"MstGuiTongHopInfos\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"LKDLieu\" text NOT NULL DEFAULT 'N', \"KDLieu\" text NOT NULL DEFAULT '', \"BSLThu\" text NOT NULL DEFAULT '0', \"NntOrgID\" text NULL, \"MessageSentCode\" text NOT NULL DEFAULT '', \"XMLFilePath\" text NULL, \"MessageTCTNCode\" text NULL, \"XMLTCTNPath\" text NULL, \"MessageStatus\" text NOT NULL DEFAULT 'SENT', \"MessageTCTCode\" text NULL, \"MessageReplyCode\" text NULL, \"ReplyXMLPath\" text NULL, \"Remark\" text NULL, \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstGuiTongHopInfos_OrgId_MessageSentCode\" ON minitvan.\"MstGuiTongHopInfos\" (\"OrgId\", \"MessageSentCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"MstNotifyTypes\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"NotifyType\" text NOT NULL DEFAULT '', \"NotifyDesc\" text NOT NULL DEFAULT '', \"DefaultActive\" text NOT NULL DEFAULT '1', \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstNotifyTypes_OrgId_NotifyType\" ON minitvan.\"MstNotifyTypes\" (\"OrgId\", \"NotifyType\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"MstManageNotifies\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"UserCode\" text NOT NULL DEFAULT '', \"UserName\" text NOT NULL DEFAULT '', \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstManageNotifies_OrgId_UserCode\" ON minitvan.\"MstManageNotifies\" (\"OrgId\", \"UserCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"MapUserInNotifyTypes\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"UserCode\" text NOT NULL DEFAULT '', \"NotifyType\" text NOT NULL DEFAULT '', \"FlagNotify\" text NOT NULL DEFAULT '0', \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MapUserInNotifyTypes_OrgId_UserCode_NotifyType\" ON minitvan.\"MapUserInNotifyTypes\" (\"OrgId\", \"UserCode\", \"NotifyType\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"NotifyNotifyDtls\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"NotifyNo\" text NOT NULL DEFAULT '', \"UserCode\" text NOT NULL DEFAULT '', \"CreateDTimeUTC\" text NOT NULL DEFAULT '', \"CreateBy\" text NULL, \"FlagRead\" text NOT NULL DEFAULT '0', \"FlagActive\" text NOT NULL DEFAULT '1', \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL, \"NnNotifyDesc\" text NOT NULL DEFAULT '', \"NnEffDateStart\" text NULL, \"NnEffDateEnd\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_NotifyNotifyDtls_OrgId_NotifyNo_UserCode\" ON minitvan.\"NotifyNotifyDtls\" (\"OrgId\", \"NotifyNo\", \"UserCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"UserNotificationSettings\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"UserCode\" text NOT NULL DEFAULT '', \"UserId\" bigint NOT NULL DEFAULT 0, \"NetworkId\" text NULL, \"Sound\" boolean NOT NULL DEFAULT true, \"Popup\" boolean NOT NULL DEFAULT true, \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_UserNotificationSettings_OrgId_UserCode\" ON minitvan.\"UserNotificationSettings\" (\"OrgId\", \"UserCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"UserNotificationSettingItems\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"SettingId\" int NOT NULL, \"SolutionCode\" text NOT NULL DEFAULT '', \"SolutionName\" text NOT NULL DEFAULT '', \"TypeCode\" text NOT NULL DEFAULT '', \"Description\" text NULL, \"Enable\" boolean NOT NULL DEFAULT true)",
            "CREATE TABLE IF NOT EXISTS minitvan.\"RptInvoiceForDashboards\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"MST\" text NOT NULL DEFAULT '', \"ReportType\" text NOT NULL DEFAULT '', \"TotalAmontAfterVAT\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalQtyInvoice\" int NOT NULL DEFAULT 0, \"TotalQty\" int NOT NULL DEFAULT 0, \"TotalQtyIssued\" int NOT NULL DEFAULT 0, \"TotalQtyUsed\" int NOT NULL DEFAULT 0, \"TotalQtyCancel\" int NOT NULL DEFAULT 0, \"QtyRemain\" int NOT NULL DEFAULT 0)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_RptInvoiceForDashboards_OrgId_MST_ReportType\" ON minitvan.\"RptInvoiceForDashboards\" (\"OrgId\", \"MST\", \"ReportType\")",
            "ALTER TABLE minitvan.\"NntServiceStopRequests\" ADD COLUMN IF NOT EXISTS \"SignatureSerial\" text NULL",
            "ALTER TABLE minitvan.\"MstGuiTongHopInfos\" ADD COLUMN IF NOT EXISTS \"ReplyXMLPath\" text NULL"
        };

        foreach (var s in sql)
        {
            try { await db.Database.ExecuteSqlRawAsync(s); } catch (Exception ex) { Console.Error.WriteLine($"[MiniTVAN] Seeder.TurboBWave2 DDL skipped ({ex.GetType().Name})"); }
        }
    }
}
