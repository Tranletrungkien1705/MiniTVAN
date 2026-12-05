using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Controllers;
using MiniTVAN.Data;
using MiniTVAN.Models;
using MiniTVAN.Services;
using Xunit;

namespace MiniTVAN.Tests;

/// <summary>
/// Unit Tests phủ 6/6 điểm vá Audit Wave 2 + 12 màn Turbo-B Wave 3 (MiniTVAN-mod-b).
/// </summary>
public class TurboBWave3Tests
{
    private static async Task<(AppDbContext db, ITurboBService tb, ITurboBWave2Service w2, ITurboBWave3Service w3, SqliteConnection conn)> NewSvcsAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        await Seeder.SeedAsync(db);
        return (db, new TurboBService(db), new TurboBWave2Service(db), new TurboBWave3Service(db), conn);
    }

    // ===== 6/6 W2 AUDIT FIXES =====
    [Fact]
    public async Task W2AuditFix1_StopService_Reason4RequiresDetails_And_UpdateGuardsReason()
    {
        var (_, _, w2, _, conn) = await NewSvcsAsync();
        using (conn)
        {
            var (badEmpty, msgEmpty, _) = await w2.CreateStopRequestAsync("0101243150", "4", "   ");
            Assert.False(badEmpty);
            Assert.Contains("Lý do khác", msgEmpty);

            var (okCreate, _, created) = await w2.CreateStopRequestAsync("0101243150", "4", "Chuyển sang nhà cung cấp nội bộ");
            Assert.True(okCreate);

            var (badReasonPatch, _, _) = await w2.UpdateStopRequestAsync(created!.Id, new NntServiceStopPatch { ServiceStopReason = "9" });
            Assert.False(badReasonPatch);

            var (badDetailPatch, _, _) = await w2.UpdateStopRequestAsync(created.Id, new NntServiceStopPatch { ServiceStopReason = "4", ServiceStopDetails = "" });
            Assert.False(badDetailPatch);
        }
    }

    [Fact]
    public async Task W2AuditFix2_Cks_ExistingDraftStillValidatesReasonAndReason4Details()
    {
        var (_, _, w2, _, conn) = await NewSvcsAsync();
        using (conn)
        {
            var (okDraft, _, _) = await w2.CreateStopRequestAsync("0101243150", "1", "Dịch vụ quá đắt");
            Assert.True(okDraft);

            var (badReason, _, _) = await w2.SignAndSubmitStopServiceAsync("0101243150", "9", "Bypass test", null);
            Assert.False(badReason);

            var (badOther, _, _) = await w2.SignAndSubmitStopServiceAsync("0101243150", "4", "   ", null);
            Assert.False(badOther);

            var (okSign, _, signed) = await w2.SignAndSubmitStopServiceAsync("0101243150", "4", "Ngừng theo kế hoạch hợp nhất", null, "SER-W3");
            Assert.True(okSign);
            Assert.Equal("SUBMITTED", signed!.Status);
            Assert.Equal("4", signed.ServiceStopReason);
        }
    }

    [Fact]
    public async Task W2AuditFix3_GuiTongHop_CanonicalErrorCodes()
    {
        var (_, _, w2, _, conn) = await NewSvcsAsync();
        using (conn)
        {
            var (ok1, _, _) = await w2.CreateGuiTongHopInfoAsync(new MstGuiTongHopInfo
            {
                LKDLieu = "N", KDLieu = "2026-12-05", MessageSentCode = "TD-W3-AUDIT"
            });
            Assert.True(ok1);

            var (dup, msgDup, _) = await w2.CreateGuiTongHopInfoAsync(new MstGuiTongHopInfo
            {
                LKDLieu = "N", KDLieu = "2026-12-05", MessageSentCode = "TD-W3-AUDIT"
            });
            Assert.False(dup);
            Assert.Contains(TurboBWave2Errors.MstGuiTongHopInfoExist, msgDup);

            var (notFound, msgNf, _) = await w2.UpdateGuiTongHopInfoAsync(999999, new MstGuiTongHopInfoPatch { MessageStatus = "SENT" });
            Assert.False(notFound);
            Assert.Contains(TurboBWave2Errors.MstGuiTongHopInfoNotFound, msgNf);
        }
    }

    [Fact]
    public async Task W2AuditFix4_MapUserInNotifyType_FilteredUncheckAll_DoesNotWipeHiddenUsers()
    {
        var (_, _, w2, _, conn) = await NewSvcsAsync();
        using (conn)
        {
            // Seed trạng thái ban đầu: admin@dongdo.vn=1, operator@dongdo.vn=1 cho INVOICE_ISSUE
            await w2.SaveMapUserInNotifyTypeAsync(new()
            {
                new MapUserNotifyInput("admin@dongdo.vn", "INVOICE_ISSUE", "1"),
                new MapUserNotifyInput("operator@dongdo.vn", "INVOICE_ISSUE", "1")
            });

            var (badEmpty, msgEmpty, _) = await w2.SaveMapUserInNotifyTypeAsync(new());
            Assert.False(badEmpty);
            Assert.Contains(TurboBWave2Errors.MapUserInNotifyTypeInvalid, msgEmpty);

            // Giả lập form HTML đang lọc q=operator, bỏ check toàn bộ (pairs = null)
            var ctrl = new MapUserInNotifyTypeController(w2)
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
                TempData = new TempDataDictionary(new DefaultHttpContext(), new DummyTempDataProvider())
            };
            var res = await ctrl.Save(
                model: null,
                pairs: null,
                visiblePairs: new List<string> { "operator@dongdo.vn|INVOICE_ISSUE", "operator@dongdo.vn|SYSTEM_ALERT" },
                q: "operator",
                notifyType: null);
            Assert.IsType<RedirectToActionResult>(res);

            var (_, _, maps) = await w2.GetMapUserInNotifyTypeAsync();
            var opCell = maps.First(m => m.UserCode == "operator@dongdo.vn" && m.NotifyType == "INVOICE_ISSUE");
            var adminCell = maps.First(m => m.UserCode == "admin@dongdo.vn" && m.NotifyType == "INVOICE_ISSUE");
            Assert.Equal("0", opCell.FlagNotify);
            Assert.Equal("1", adminCell.FlagNotify); // KHÔNG bị wipe!
        }
    }

    [Fact]
    public async Task W2AuditFix5_NotifyDtl_CanonicalErrorCodes()
    {
        var (_, _, w2, _, conn) = await NewSvcsAsync();
        using (conn)
        {
            var (ok1, _, _) = await w2.CreateNotifyDtlAsync(new NotifyNotifyDtl
            {
                NotifyNo = "NT-W3-AUDIT", UserCode = "admin@dongdo.vn", NnNotifyDesc = "Test W3"
            });
            Assert.True(ok1);

            var (dup, msgDup, _) = await w2.CreateNotifyDtlAsync(new NotifyNotifyDtl
            {
                NotifyNo = "NT-W3-AUDIT", UserCode = "admin@dongdo.vn", NnNotifyDesc = "Dup"
            });
            Assert.False(dup);
            Assert.Contains(TurboBWave2Errors.NotifyDtlExist, msgDup);

            var (nfUpd, msgNfUpd, _) = await w2.UpdateNotifyDtlAsync(999999, new NotifyNotifyDtlPatch { FlagRead = "1" });
            Assert.False(nfUpd);
            Assert.Contains(TurboBWave2Errors.NotifyDtlNotFound, msgNfUpd);

            var (nfRead, msgNfRead, _) = await w2.MarkNotifyReadAsync(new() { ("NO_SUCH_NOTIFY", "1") }, "admin@dongdo.vn");
            Assert.False(nfRead);
            Assert.Contains(TurboBWave2Errors.NotifyDtlNotFound, msgNfRead);
        }
    }

    [Fact]
    public async Task W2AuditFix6_DashboardSummary_FallbackQtyRemainExcludesDraft()
    {
        var (db, _, w2, _, conn) = await NewSvcsAsync();
        using (conn)
        {
            // Xóa rows RptInvoiceForDashboards của MST 0101243150 để kích hoạt nhánh fallback
            var existing = await db.RptInvoiceForDashboards.Where(x => x.MST == "0101243150").ToListAsync();
            db.RptInvoiceForDashboards.RemoveRange(existing);
            await db.SaveChangesAsync();

            // Trong Seeder cho 0101243150: có 1 Accepted (inv1) và 2 Draft (inv2, inv3) -> TotalQtyIssued=1000, TotalQtyUsed=1, TotalQtyCancel=0
            var (rows, _, _) = await w2.GetDashboardSummaryAsync("0101243150");
            var day = rows.First(r => r.ReportType == "InvoiceInvoiceDate");
            Assert.Equal(1000, day.TotalQtyIssued);
            Assert.Equal(1, day.TotalQtyUsed);
            Assert.Equal(0, day.TotalQtyCancel);
            Assert.Equal(999, day.QtyRemain); // 1000 - 1 - 0 = 999 (không trừ 2 HĐ Draft!)
        }
    }

    // ===== 12 MÀN TURBO-B WAVE 3 =====
    [Fact]
    public async Task W3_Screen01_DashboardLicense_CrudAndFormula()
    {
        var (_, _, _, w3, conn) = await NewSvcsAsync();
        using (conn)
        {
            var vm = await w3.GetDashboardLicenseAsync("0101243150");
            Assert.Equal(2000, vm.TotalQtyNotIssued); // 5000 - 3000
            Assert.Equal(1700, vm.TotalQtyRemain);    // 3000 - 1280 - 20

            var (okPatch, _, updated) = await w3.UpdateInvoiceLicenseAsync("0101243150", new InvoiceLicensePatch { TotalQtyUsed = 1300 });
            Assert.True(okPatch);
            Assert.Equal(1300, updated!.TotalQtyUsed);
            Assert.Equal(5000, updated.TotalQty); // không bị wipe

            var (neg, _, _) = await w3.UpsertInvoiceLicenseAsync(new InvoiceLicenseReq { MST = "0101243150", TotalQty = -1 });
            Assert.False(neg);
        }
    }

    [Fact]
    public async Task W3_Screen02_03_04_Province_District_GovTaxId()
    {
        var (_, tb, _, w3, conn) = await NewSvcsAsync();
        using (conn)
        {
            var (okP, _, prov) = await w3.CreateProvinceAsync(new MstProvince { ProvinceCode = "89", ProvinceName = "An Giang" });
            Assert.True(okP);
            Assert.Equal("1", prov!.FlagActive);

            var (dupP, msgDupP, _) = await w3.CreateProvinceAsync(new MstProvince { ProvinceCode = "89", ProvinceName = "Dup" });
            Assert.False(dupP);
            Assert.Contains(TurboBWave3Errors.MstProvinceExist, msgDupP);

            var (okUpdP, _, updP) = await w3.UpdateProvinceAsync("89", new MstProvincePatch { ProvinceName = "Tỉnh An Giang" });
            Assert.True(okUpdP);
            Assert.Equal("Tỉnh An Giang", updP!.ProvinceName);

            var (listP, totalP) = await w3.SearchProvincesAsync(provinceName: "An Giang");
            Assert.Equal(1, totalP);
            Assert.Single(listP);

            var (okDist, _, _) = await tb.CreateMstDistrictAsync(new MstDistrict { DistrictCode = "8901", ProvinceCode = "89", DistrictName = "TP. Long Xuyên" });
            Assert.True(okDist);
            var (dists, _) = await w3.SearchDistrictsAsync(provinceCode: "89");
            Assert.Single(dists);
            var (delDist, _) = await w3.DeleteDistrictAsync("8901");
            Assert.True(delDist);

            var (okGov, _, _) = await tb.CreateMstGovTaxIdAsync(new MstGovTaxId { GovTaxID = "89001", ProvinceCode = "89", GovTaxName = "Chi cục Thuế Long Xuyên" });
            Assert.True(okGov);
            var (govs, _) = await w3.SearchGovTaxIdsAsync(provinceCode: "89");
            Assert.Single(govs);
            var (delGov, _) = await w3.DeleteGovTaxIdAsync("89001");
            Assert.True(delGov);

            var (delP, _) = await w3.DeleteProvinceAsync("89");
            Assert.True(delP);
            var (nfP, msgNfP) = await w3.DeleteProvinceAsync("89");
            Assert.False(nfP);
            Assert.Contains(TurboBWave3Errors.MstProvinceNotFound, msgNfP);
        }
    }

    [Fact]
    public async Task W3_Screen05_06_07_08_09_MasterCatalogs_CrudAndAntiWipe()
    {
        var (_, _, _, w3, conn) = await NewSvcsAsync();
        using (conn)
        {
            // Mst_Dealer
            var (okDl, _, _) = await w3.CreateDealerAsync(new MstDealer { DLCode = "DL_TEST", DLName = "Đại lý Test", ProvinceCode = "01", DLEmail = "dl@test.vn" });
            Assert.True(okDl);
            var (dupDl, msgDupDl, _) = await w3.CreateDealerAsync(new MstDealer { DLCode = "DL_TEST", DLName = "Dup" });
            Assert.False(dupDl);
            Assert.Contains(TurboBWave3Errors.MstDealerExist, msgDupDl);
            var (okDlPatch, _, dlPatched) = await w3.UpdateDealerAsync("DL_TEST", new MstDealerPatch { DLPhoneNo = "0901234567" });
            Assert.True(okDlPatch);
            Assert.Equal("Đại lý Test", dlPatched!.DLName); // anti-wipe
            Assert.True((await w3.DeleteDealerAsync("DL_TEST")).ok);

            // Mst_Department
            var (okDp, _, _) = await w3.CreateDepartmentAsync(new MstDepartment { DepartmentCode = "PB_TEST", DepartmentName = "Phòng Kiểm thử", MST = "0101243150" });
            Assert.True(okDp);
            var (okDpPatch, _, dpPatched) = await w3.UpdateDepartmentAsync("PB_TEST", new MstDepartmentPatch { DepartmentLevel = "3" });
            Assert.True(okDpPatch);
            Assert.Equal("Phòng Kiểm thử", dpPatched!.DepartmentName);
            Assert.True((await w3.DeleteDepartmentAsync("PB_TEST")).ok);

            // Mst_Country
            var (okC, _, _) = await w3.CreateCountryAsync(new MstCountry { CountryCode = "SG", CountryName = "Singapore" });
            Assert.True(okC);
            Assert.True((await w3.UpdateCountryAsync("SG", new MstCountryPatch { FlagActive = "0" })).ok);
            Assert.True((await w3.DeleteCountryAsync("SG")).ok);

            // Mst_NNTType
            var (okNt, _, _) = await w3.CreateNntTypeAsync(new MstNntType { NNTType = "HTX", NNTTypeName = "Hợp tác xã" });
            Assert.True(okNt);
            Assert.True((await w3.UpdateNntTypeAsync("HTX", new MstNntTypePatch { NNTTypeName = "Hợp tác xã TM" })).ok);
            Assert.True((await w3.DeleteNntTypeAsync("HTX")).ok);

            // Mst_CustomerNNTType
            var (okCn, _, _) = await w3.CreateCustomerNntTypeAsync(new MstCustomerNntType { CustomerNNTType = "KH_TEST", CustomerNNTTypeName = "Khách hàng Test", Remark = "Ghi chú gốc" });
            Assert.True(okCn);
            var (okCnPatch, _, cnPatched) = await w3.UpdateCustomerNntTypeAsync("KH_TEST", new MstCustomerNntTypePatch { CustomerNNTTypeName = "Khách hàng Mới" });
            Assert.True(okCnPatch);
            Assert.Equal("Ghi chú gốc", cnPatched!.Remark); // anti-wipe
            Assert.True((await w3.DeleteCustomerNntTypeAsync("KH_TEST")).ok);
        }
    }

    [Fact]
    public async Task W3_Screen10_11_12_SysUser_SysGroup_And_SysModules()
    {
        var (_, tb, _, w3, conn) = await NewSvcsAsync();
        using (conn)
        {
            // Sys_User/Index
            var (users, totalU) = await w3.SearchSysUsersPagedAsync("admin");
            Assert.True(totalU >= 1);
            Assert.Contains(users, u => u.UserCode == "admin@dongdo.vn");
            var (nfU, msgNfU) = await w3.DeleteSysUserAsync("NO_SUCH_USER");
            Assert.False(nfU);
            Assert.Contains(TurboBWave3Errors.SysUserNotFound, msgNfU);

            // Sys_Group/Index
            var (okGrp, _, _) = await tb.CreateSysGroupAsync(new SysGroup { GroupCode = "GRP_W3", GroupName = "Nhóm W3", MST = "0101243150" });
            Assert.True(okGrp);
            var (groups, totalG) = await w3.SearchSysGroupsPagedAsync("GRP_W3");
            Assert.Equal(1, totalG);
            Assert.True((await w3.DeleteSysGroupAsync("GRP_W3")).ok);

            // Sys_Modules
            var (okMod, _, _) = await w3.CreateSysModuleAsync(new SysModule { ModuleCode = "MOD_W3", ModuleName = "Gói W3", QtyInvoice = 500, ValCapacity = 2048 });
            Assert.True(okMod);
            var (dupMod, msgDupMod, _) = await w3.CreateSysModuleAsync(new SysModule { ModuleCode = "MOD_W3", ModuleName = "Dup" });
            Assert.False(dupMod);
            Assert.Contains(TurboBWave3Errors.SysModulesExist, msgDupMod);

            var (okInact, _, inactMod) = await w3.SetSysModuleActiveAsync("MOD_W3", "0");
            Assert.True(okInact);
            Assert.Equal("0", inactMod!.FlagActive);
            Assert.Equal("Gói W3", inactMod.ModuleName);

            var (objs, _) = await w3.GetObjectsForModuleAsync("MOD_W3");
            Assert.NotEmpty(objs);
            Assert.DoesNotContain(objs, o => string.Equals(o.ObjectType, "FUNC", StringComparison.OrdinalIgnoreCase));

            var (okAssign, _) = await w3.SaveObjectsInModuleAsync("MOD_W3", new() { "MENU_HOA_DON" });
            Assert.True(okAssign);
            var (_, sel) = await w3.GetObjectsForModuleAsync("MOD_W3");
            Assert.Contains("MENU_HOA_DON", sel);

            Assert.True((await w3.DeleteSysModuleAsync("MOD_W3")).ok);
            var (nfMod, msgNfMod) = await w3.DeleteSysModuleAsync("MOD_W3");
            Assert.False(nfMod);
            Assert.Contains(TurboBWave3Errors.SysModulesNotFound, msgNfMod);
        }
    }

    private sealed class DummyTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }
}
