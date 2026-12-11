using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Models;
using MiniTVAN.Services;
using Xunit;

namespace MiniTVAN.Tests;

/// <summary>Unit Tests cho 10 màn Turbo-B Wave 1 (MiniTVAN-mod-b).</summary>
public class TurboBWave1Tests
{
    private static async Task<(AppDbContext db, ITurboBService tb, SqliteConnection conn)> NewSvcAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        await Seeder.SeedAsync(db);
        return (db, new TurboBService(db), conn);
    }

    [Fact]
    public async Task Screen01_InvoiceGth_CreateFilterPartialUpdate()
    {
        var (_, tb, conn) = await NewSvcAsync();
        using (conn)
        {
            var (badLkd, errLkd, _, _) = await tb.GetInvoiceGthAsync(lkdlieu: "INVALID");
            Assert.False(badLkd);
            Assert.Contains(TurboBErrors.InvalidLKDLieu, errLkd);

            var (okCreate, _, created) = await tb.CreateInvoiceGthAsync(new InvoiceGthItem
            {
                Mst = "0101243150",
                LKDLieu = "N",
                KDLieu = "2026-12-04",
                BSLThu = "0",
                InvoiceCode = "GTH-TEST-01",
                Sign = "1C26TAA",
                FormNo = "1",
                InvoiceNo = "00000123",
                InvoiceDateUTC = "2026-12-04",
                CustomerNNTBuyerName = "Cty Test GTH",
                CustomerMST = "0312345678",
                IidtlSpecCode = "SP99",
                IidtlSpecName = "Thép cuộn",
                IidtlUnitName = "Tấn",
                IidtlQty = 5m,
                TotalValInvoice = 10_000_000m,
                VATDesc = "10%",
                TotalValVAT = 1_000_000m,
                TThai = InvoiceGthStatuses.Moi,
                SoThongBao = "TB-01",
                Remark = "Ghi chú ban đầu"
            });
            Assert.True(okCreate);
            Assert.Equal(11_000_000m, created!.TotalValPmt);

            // Partial PUT chỉ sửa Remark, không wipe CustomerNNTBuyerName hay SoThongBao
            var (okUpd, _, updated) = await tb.UpdateInvoiceGthAsync(created.Id, new InvoiceGthPatch { Remark = "Đã kiểm tra" });
            Assert.True(okUpd);
            Assert.Equal("Đã kiểm tra", updated!.Remark);
            Assert.Equal("Cty Test GTH", updated.CustomerNNTBuyerName);
            Assert.Equal("TB-01", updated.SoThongBao);

            var (okList, _, items, _) = await tb.GetInvoiceGthAsync(lkdlieu: "N", kdlieu: "2026-12-04", tThai: "0");
            Assert.True(okList);
            Assert.Contains(items, x => x.InvoiceCode == "GTH-TEST-01");
        }
    }

    [Fact]
    public async Task Screen02_SysUser_ChangePassword_GuardsAndRoundTrip()
    {
        var (db, tb, conn) = await NewSvcAsync();
        using (conn)
        {
            // Seeded accounts use random passwords by default (P0 SSO hardening); assign a known test-only password in this isolated in-memory DB.
            var adminUser = await db.SysUserAccounts.FirstAsync(u => u.UserCode == "admin@dongdo.vn");
            adminUser.UserPasswordHash = TurboBService.HashPassword("123456");
            await db.SaveChangesAsync();

            var (b1, e1) = await tb.ChangePasswordAsync("admin@dongdo.vn", "123", "abcdef", "abcdef");
            Assert.False(b1); Assert.Contains("6 ký tự", e1);

            var (b2, e2) = await tb.ChangePasswordAsync("admin@dongdo.vn", "123456", "Abc@123", "abc@123");
            Assert.False(b2); Assert.Contains("không đúng", e2);

            var (b3, e3) = await tb.ChangePasswordAsync("admin@dongdo.vn", "wrongpass", "Abc@123", "Abc@123");
            Assert.False(b3); Assert.Contains("Mật khẩu cũ không đúng", e3);

            var (ok, _) = await tb.ChangePasswordAsync("admin@dongdo.vn", "123456", "NewPass@99", "NewPass@99", "admin");
            Assert.True(ok);

            // Mật khẩu cũ không dùng được nữa, mật khẩu mới hợp lệ
            var (badReuse, _) = await tb.ChangePasswordAsync("admin@dongdo.vn", "123456", "Other@99", "Other@99");
            Assert.False(badReuse);

            var (okAgain, _) = await tb.ChangePasswordAsync("admin@dongdo.vn", "NewPass@99", "Final@123", "Final@123");
            Assert.True(okAgain);

            // Partial PUT không wipe UserName
            var (okPatch, _, patched) = await tb.UpdateSysUserAsync("admin@dongdo.vn", new SysUserPatch { Position = "CTO" });
            Assert.True(okPatch);
            Assert.Equal("Quản trị Đông Đô", patched!.UserName);
            Assert.Equal("CTO", patched.Position);
        }
    }

    [Fact]
    public async Task Screen03_04_05_SysAccess_And_SysGroup_RbacSync()
    {
        var (db, tb, conn) = await NewSvcAsync();
        using (conn)
        {
            // Screen 3: Gán FUNC_BC_SUMMARY vào MENU_GUI_TONG_HOP -> tự sync sang GRP_ADMIN (đang có MENU_GUI_TONG_HOP)
            var (okFunc, _) = await tb.SaveFuncObjectInMenuAsync("MENU_GUI_TONG_HOP", new() { "FUNC_GTH_SEARCH", "FUNC_BC_SUMMARY" }, "admin");
            Assert.True(okFunc);
            var (_, selFuncs) = await tb.GetFunctionsForMenuAsync("MENU_GUI_TONG_HOP");
            Assert.Contains("FUNC_BC_SUMMARY", selFuncs);
            Assert.DoesNotContain("FUNC_GTH_EXPORT", selFuncs);

            Assert.True(await db.SysAccesses.AnyAsync(a => a.GroupCode == "GRP_ADMIN" && a.ObjectCode == "FUNC_BC_SUMMARY"));

            // Screen 4: Gán MENU_HOA_DON vào GRP_KETOAN -> tự resolve FUNC_HD_SIGN, FUNC_HD_CANCEL
            var (okObj, _) = await tb.SaveObjectInGroupAsync("GRP_KETOAN", new() { "MENU_HOA_DON" }, "admin");
            Assert.True(okObj);
            var (_, selObjs) = await tb.GetSysObjectsForGroupAsync("GRP_KETOAN");
            Assert.Contains("MENU_HOA_DON", selObjs);
            Assert.Contains("FUNC_HD_SIGN", selObjs);
            Assert.Contains("FUNC_HD_CANCEL", selObjs);

            // Screen 5: Gán người dùng vào GRP_KETOAN (exact == trên GroupCode)
            var (okUsr, _) = await tb.SaveUserInGroupAsync("GRP_KETOAN", new() { "ketoan@dongdo.vn", "sales@dongdo.vn" }, "admin");
            Assert.True(okUsr);
            var (_, selUsers) = await tb.GetSysUsersForGroupAsync("GRP_KETOAN");
            Assert.Equal(2, selUsers.Count);
            Assert.Contains("sales@dongdo.vn", selUsers);
        }
    }

    [Fact]
    public async Task Screen06_07_08_09_District_And_GovTaxId_ReportServerAndInSolution()
    {
        var (_, tb, conn) = await NewSvcAsync();
        using (conn)
        {
            // Province rỗng -> danh sách rỗng
            Assert.Empty(await tb.LoadMstDistrictAsync("", inSolution: false));
            Assert.Empty(await tb.LoadMstDistrictAsync("", inSolution: true));

            var d01 = await tb.LoadMstDistrictAsync("01", inSolution: false);
            Assert.True(d01.Count >= 3);
            Assert.All(d01, x => Assert.Equal("01", x.ProvinceCode));

            var d01Sol = await tb.LoadMstDistrictAsync("01", inSolution: true);
            Assert.True(d01Sol.Count >= 3);

            // District rỗng -> danh sách CQT rỗng
            Assert.Empty(await tb.LoadMstGovTaxIdAsync("01", "", inSolution: false));
            Assert.Empty(await tb.LoadMstGovTaxIdAsync("01", "", inSolution: true));

            var tax01 = await tb.LoadMstGovTaxIdAsync("01", "0101", inSolution: false);
            Assert.Contains(tax01, t => t.GovTaxID == "10100");

            var tax01Sol = await tb.LoadMstGovTaxIdAsync("01", "0101", inSolution: true);
            Assert.Equal(tax01Sol.Select(t => t.GovTaxID).Distinct().Count(), tax01Sol.Count);
        }
    }

    [Fact]
    public async Task Screen10_RptSvInvoiceSummary01_RangeGuardAndCrud()
    {
        var (_, tb, conn) = await NewSvcAsync();
        using (conn)
        {
            var (badRange, errRange, _) = await tb.GetRptInvoiceSummary01Async("2026-12-31", "2026-01-01");
            Assert.False(badRange);
            Assert.Contains("lớn hơn hoặc trùng", errRange);

            var (okCreate, _, created) = await tb.CreateRptInvoiceSummary01Async(new RptSvInvoiceSummary01
            {
                Month = "2026-12-04",
                MST = "0312345678",
                FormNo = "1",
                Sign = "1C26TNM",
                InvoiceType = "01GTKT",
                NNTFullName = "Cty Miền Nam",
                StartInvoiceNo = 1,
                EndInvoiceNo = 1000,
                InvoiceNoFrom = "00000001",
                InvoiceNoTo = "00000050",
                InvoiceTotal = 50,
                TotalUsed = 49,
                TotalDel = 1,
                ListInvoiceNoDel = "00000010"
            });
            Assert.True(okCreate);
            Assert.Equal(1000, created!.TotalIssued);

            // Partial PUT không wipe NNTFullName / ListInvoiceNoDel
            var (okPatch, _, patched) = await tb.UpdateRptInvoiceSummary01Async(created.Id, new RptSummary01Patch { TotalUsed = 48, TotalDel = 2 });
            Assert.True(okPatch);
            Assert.Equal(48, patched!.TotalUsed);
            Assert.Equal("Cty Miền Nam", patched.NNTFullName);
            Assert.Equal("00000010", patched.ListInvoiceNoDel);

            var (okGet, _, rows) = await tb.GetRptInvoiceSummary01Async("2026-12-01", "2026-12-31", "0312345678");
            Assert.True(okGet);
            Assert.Single(rows);
        }
    }
}
