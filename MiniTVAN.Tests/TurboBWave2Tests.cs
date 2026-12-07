using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Models;
using MiniTVAN.Services;
using Xunit;

namespace MiniTVAN.Tests;

/// <summary>
/// Unit Tests cho 5 điểm vá Audit Wave 1 + 12 màn Turbo-B Wave 2 (MiniTVAN-mod-b).
/// </summary>
public class TurboBWave2Tests
{
    private static async Task<(AppDbContext db, ITurboBService tb, ITurboBWave2Service w2, SqliteConnection conn)> NewSvcsAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        await Seeder.SeedAsync(db);
        return (db, new TurboBService(db), new TurboBWave2Service(db), conn);
    }

    // ===== WAVE 1 AUDIT FIX VERIFICATION (POSITIVE + NEGATIVE) =====
    [Fact]
    public async Task AuditFix1_SysUser_10ColumnsAndCanonicalErrors()
    {
        var (_, tb, _, conn) = await NewSvcsAsync();
        using (conn)
        {
            var (okCreate, _, u) = await tb.CreateSysUserAsync(new SysUserAccount
            {
                UserCode = "audit10@dongdo.vn",
                UserName = "Audit 10 Cols",
                UUID = "uuid-001",
                ACId = "ac-001",
                ACAvatar = "https://cdn.example/a.png",
                ACEmail = "ac@dongdo.vn",
                ACName = "AC Name",
                ACPhone = "0909123456",
                MoOrganCode = "MO01",
                MoOrganName = "Cơ quan chủ quản",
                MdeptDepartmentCode = "DEPT01",
                MnntOrgID = "0101243150"
            }, "Pass@123", "test");
            Assert.True(okCreate);
            Assert.Equal("uuid-001", u!.UUID);
            Assert.Equal("ac-001", u.ACId);
            Assert.Equal("MO01", u.MoOrganCode);
            Assert.Equal("0101243150", u.MnntOrgID);

            var (okPatch, _, patched) = await tb.UpdateSysUserAsync("audit10@dongdo.vn", new SysUserPatch
            {
                ACName = "AC Updated",
                MdeptDepartmentCode = "DEPT02"
            });
            Assert.True(okPatch);
            Assert.Equal("AC Updated", patched!.ACName);
            Assert.Equal("DEPT02", patched.MdeptDepartmentCode);
            Assert.Equal("uuid-001", patched.UUID); // không bị wipe

            var (badOld, msgOld) = await tb.ChangePasswordAsync("audit10@dongdo.vn", "WrongOld1", "NewPass@1", "NewPass@1");
            Assert.False(badOld);
            Assert.Contains(TurboBErrors.SysUserInvalidPasswordOld, msgOld);

            var (badNew, msgNew) = await tb.ChangePasswordAsync("audit10@dongdo.vn", "Pass@123", "123", "123");
            Assert.False(badNew);
            Assert.Contains(TurboBErrors.SysUserInvalidPasswordNew, msgNew);
        }
    }

    [Fact]
    public async Task AuditFix2_SysGroup_ExcludesFuncAndValidatesGroupCode()
    {
        var (_, tb, _, conn) = await NewSvcsAsync();
        using (conn)
        {
            var (objs, _) = await tb.GetSysObjectsForGroupAsync("GRP_ADMIN");
            Assert.NotEmpty(objs);
            Assert.DoesNotContain(objs, o => string.Equals(o.ObjectType, "FUNC", StringComparison.OrdinalIgnoreCase));

            var (badGrp, msgGrp) = await tb.SaveObjectInGroupAsync("GRP_KHONG_TON_TAI", new() { "MENU_HOA_DON" });
            Assert.False(badGrp);
            Assert.Contains("không tồn tại", msgGrp);
        }
    }

    [Fact]
    public async Task AuditFix3_LoadMstDistrict_RequireProvinceRejectsEmpty()
    {
        var (_, tb, _, conn) = await NewSvcsAsync();
        using (conn)
        {
            Assert.Empty(await tb.LoadMstDistrictAsync(null, inSolution: false, requireProvince: true));
            Assert.Empty(await tb.LoadMstDistrictAsync("", inSolution: true, requireProvince: true));
            Assert.NotEmpty(await tb.LoadMstDistrictAsync("01", inSolution: false, requireProvince: true));
        }
    }

    [Fact]
    public async Task AuditFix4_RptSummary01_FormNoSignAndDuplicateGuards()
    {
        var (_, tb, _, conn) = await NewSvcsAsync();
        using (conn)
        {
            var (badForm, msgForm, _) = await tb.CreateRptInvoiceSummary01Async(new RptSvInvoiceSummary01
            {
                Month = "2026-12-04", MST = "0312345678", FormNo = "", Sign = "1C26TNM"
            });
            Assert.False(badForm);
            Assert.Contains(TurboBErrors.RptSummaryInvalidFormNo, msgForm);

            var (badSign, msgSign, _) = await tb.CreateRptInvoiceSummary01Async(new RptSvInvoiceSummary01
            {
                Month = "2026-12-04", MST = "0312345678", FormNo = "1", Sign = ""
            });
            Assert.False(badSign);
            Assert.Contains(TurboBErrors.RptSummaryInvalidSign, msgSign);

            var (ok1, _, _) = await tb.CreateRptInvoiceSummary01Async(new RptSvInvoiceSummary01
            {
                Month = "2026-12-04", MST = "0312345678", FormNo = "1", Sign = "1C26TNM"
            });
            Assert.True(ok1);

            var (dup, msgDup, _) = await tb.CreateRptInvoiceSummary01Async(new RptSvInvoiceSummary01
            {
                Month = "2026-12-04", MST = "0312345678", FormNo = "1", Sign = "1C26TNM"
            });
            Assert.False(dup);
            Assert.Contains(TurboBErrors.RptSummaryMonthExist, msgDup);

            var (notFound, msgNotFound, _) = await tb.UpdateRptInvoiceSummary01Async(999999, new RptSummary01Patch { TotalUsed = 1 });
            Assert.False(notFound);
            Assert.Contains(TurboBErrors.RptSummaryMonthNotFound, msgNotFound);
        }
    }

    // ===== WAVE 2: 12 MÀN MỚI =====
    [Fact]
    public async Task W2_Screen01_05_ListNnt_LoadMstNnt_And_SoftDelete()
    {
        var (_, _, w2, conn) = await NewSvcsAsync();
        using (conn)
        {
            var (items, dealers) = await w2.SearchNntListAsync(dlcode: "VINATVAN", flagactive: "1");
            Assert.NotEmpty(dealers);
            Assert.Contains(items, x => x.MST == "0101243150");

            // Exact == trên MST: MST prefix không khớp
            var (exactEmpty, _) = await w2.SearchNntListAsync(mst: "010124");
            Assert.Empty(exactEmpty);

            var loaded = await w2.LoadMstNntAsync(mst: "0101243150", flagactive: "1");
            Assert.Single(loaded);

            var (okDel, _) = await w2.SoftDeleteNntByMstAsync("0312345678", "test");
            Assert.True(okDel);
            var activeOnly = await w2.LoadMstNntAsync(mst: "0312345678", flagactive: "1");
            Assert.Empty(activeOnly);
        }
    }

    [Fact]
    public async Task W2_Screen02_03_StopService_And_CKS_XmlSignPartialUpdate()
    {
        var (_, _, w2, conn) = await NewSvcsAsync();
        using (conn)
        {
            var (badReason, _, _) = await w2.CreateStopRequestAsync("0101243150", "9", "Invalid");
            Assert.False(badReason);

            var (okXml, _, xml, created) = await w2.GenerateStopServiceXmlAsync("0101243150", "2", "Thời gian giao dịch quá lâu");
            Assert.True(okXml);
            Assert.Contains("03-ĐK/T-VAN", xml);
            Assert.Contains("0101243150", xml);

            var (okSign, _, signed) = await w2.SignAndSubmitStopServiceAsync("0101243150", "2", "Thời gian giao dịch quá lâu", "BASE64_SIG", "SERIAL_999");
            Assert.True(okSign);
            Assert.Equal("SUBMITTED", signed!.Status);
            Assert.Equal("SERIAL_999", signed.SignatureSerial);

            // Partial PUT chỉ sửa SignatureSerial không wipe ServiceStopDetails
            var (okPatch, _, patched) = await w2.UpdateStopRequestAsync(created!.Id, new NntServiceStopPatch { SignatureSerial = "SERIAL_NEW" });
            Assert.True(okPatch);
            Assert.Equal("SERIAL_NEW", patched!.SignatureSerial);
            Assert.Equal("Thời gian giao dịch quá lâu", patched.ServiceStopDetails);
        }
    }

    [Fact]
    public async Task W2_Screen04_ShowModalLogTruyenNhan_CreateAndPartialUpdate()
    {
        var (_, _, w2, conn) = await NewSvcsAsync();
        using (conn)
        {
            var (okCreate, _, item) = await w2.CreateGuiTongHopInfoAsync(new MstGuiTongHopInfo
            {
                LKDLieu = "N",
                KDLieu = "2026-12-04",
                BSLThu = "0",
                NntOrgID = "0101243150",
                MessageSentCode = "TD400-W2-001",
                XMLFilePath = "bth/w2_001.xml",
                MessageStatus = "SENT_TCT",
                Remark = "Gửi lần 1"
            });
            Assert.True(okCreate);

            var (dup, _, _) = await w2.CreateGuiTongHopInfoAsync(new MstGuiTongHopInfo
            {
                LKDLieu = "N", KDLieu = "2026-12-04", MessageSentCode = "TD400-W2-001"
            });
            Assert.False(dup);

            var (okPatch, _, patched) = await w2.UpdateGuiTongHopInfoAsync(item!.Id, new MstGuiTongHopInfoPatch
            {
                MessageStatus = "ACCEPTED",
                MessageTCTCode = "TCT-W2-999"
            });
            Assert.True(okPatch);
            Assert.Equal("ACCEPTED", patched!.MessageStatus);
            Assert.Equal("Gửi lần 1", patched.Remark); // không bị wipe
        }
    }

    [Fact]
    public async Task W2_Screen06_07_08_SysAccessDetail_And_PopupChangePasswords()
    {
        var (_, _, w2, conn) = await NewSvcsAsync();
        using (conn)
        {
            var (menus, selected, accesses) = await w2.GetSysAccessDetailAsync("MENU_GUI_TONG_HOP");
            Assert.NotEmpty(menus);
            Assert.Equal("MENU_GUI_TONG_HOP", selected);
            Assert.NotEmpty(accesses);

            var (okAdmin, _) = await w2.AdminChangePasswordAsync("ketoan@dongdo.vn", "AdminSet@1", "AdminSet@1");
            Assert.True(okAdmin);

            var (badOld, msgBadOld) = await w2.ChangePasswordCheckOldAsync("ketoan@dongdo.vn", "WrongPass1", "NextPass@1", "NextPass@1");
            Assert.False(badOld);
            Assert.Contains(TurboBErrors.SysUserInvalidPasswordOld, msgBadOld);

            var (okOld, _) = await w2.ChangePasswordCheckOldAsync("ketoan@dongdo.vn", "AdminSet@1", "NextPass@1", "NextPass@1");
            Assert.True(okOld);
        }
    }

    [Fact]
    public async Task W2_Screen09_10_11_12_NotifyMatrix_Dtl_Setting_And_DashboardSummary()
    {
        var (_, _, w2, conn) = await NewSvcsAsync();
        using (conn)
        {
            // Screen 9: Map_UserInNotifyType
            var (okMap, _, savedCount) = await w2.SaveMapUserInNotifyTypeAsync(new()
            {
                new MapUserNotifyInput("operator@dongdo.vn", "INVOICE_ISSUE", "1"),
                new MapUserNotifyInput("operator@dongdo.vn", "SYSTEM_ALERT", "0")
            });
            Assert.True(okMap);
            Assert.Equal(2, savedCount);

            // Screen 10: Notify_NotifyDtl
            var (okNt, _, nt) = await w2.CreateNotifyDtlAsync(new NotifyNotifyDtl
            {
                NotifyNo = "NT-W2-900",
                UserCode = "admin@dongdo.vn",
                NnNotifyDesc = "Test thông báo W2"
            });
            Assert.True(okNt);
            var (okRead, _, updCount) = await w2.MarkNotifyReadAsync(new() { ("NT-W2-900", "1") }, "admin@dongdo.vn");
            Assert.True(okRead);
            Assert.Equal(1, updCount);

            // Screen 11: Notification/Setting
            var (okSet, _, setting) = await w2.SaveNotificationSettingAsync("admin@dongdo.vn", new NotificationSettingSaveInput
            {
                Sound = false,
                Popup = true,
                Items = new() { new NotificationSettingItemInput("HDDT", "Hóa đơn điện tử T-VAN", "INVOICE_SIGN", null, false) }
            });
            Assert.True(okSet);
            Assert.False(setting.Sound);
            Assert.True(setting.Popup);
            Assert.Contains(setting.Items, i => i.SolutionCode == "HDDT" && !i.Enable);

            // Screen 12: DashboardSummary
            var (okDash, _, metric) = await w2.UpsertDashboardMetricAsync(new RptInvoiceForDashboard
            {
                MST = "0312345678",
                ReportType = "InvoiceInvoiceDate",
                TotalQtyInvoice = 9,
                TotalAmontAfterVAT = 99_000_000m,
                TotalQty = 500,
                TotalQtyIssued = 500,
                TotalQtyUsed = 9,
                TotalQtyCancel = 0,
                QtyRemain = 491
            });
            Assert.True(okDash);
            var (okDashPatch, _, dashPatched) = await w2.UpdateDashboardMetricAsync(metric!.Id, new RptDashboardPatch { TotalQtyInvoice = 12 });
            Assert.True(okDashPatch);
            Assert.Equal(12, dashPatched!.TotalQtyInvoice);
            Assert.Equal(99_000_000m, dashPatched.TotalAmontAfterVAT);
        }
    }
}
