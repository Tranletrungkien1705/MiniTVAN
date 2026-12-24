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
/// Unit Tests cho 12 màn Turbo-B Wave 4 + 6 mục vá Audit Wave 3 (MiniTVAN-mod-b).
/// </summary>
public class TurboBWave4Tests
{
    private sealed class DummyTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }

    private static async Task<(AppDbContext db, ITurboBService tb, ITurboBWave3Service w3, ITurboBWave4Service w4, SqliteConnection conn)> NewSvcsAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        await Seeder.SeedAsync(db);
        return (db, new TurboBService(db), new TurboBWave3Service(db), new TurboBWave4Service(db), conn);
    }

    // ===== 1-3. Account/Login, Forget, Reset =====
    [Fact]
    public async Task W4_Screen01_02_03_Account_Login_Forget_Reset_GuardsAndRoundTrip()
    {
        var (db, _, _, w4, conn) = await NewSvcsAsync();
        using (conn)
        {
            // Seeded accounts use random passwords by default (P0 SSO hardening); assign a known test-only password in this isolated in-memory DB.
            var adminUser = await db.SysUserAccounts.FirstAsync(u => u.UserCode == "admin@dongdo.vn");
            adminUser.UserPasswordHash = TurboBService.HashPassword("123456");
            await db.SaveChangesAsync();

            // Empty / short password blocked
            var (badEmpty, msgEmpty, _, _) = await w4.LoginAsync(new AccountLoginReq { UserCodeLogin = "admin@dongdo.vn", PasswordLogin = "" });
            Assert.False(badEmpty);
            Assert.Contains(TurboBWave4Errors.SysUserInvalidPassword, msgEmpty);

            var (badShort, msgShort, _, _) = await w4.LoginAsync(new AccountLoginReq { UserCodeLogin = "admin@dongdo.vn", PasswordLogin = "123" });
            Assert.False(badShort);
            Assert.Contains(TurboBWave4Errors.SysUserInvalidPassword, msgShort);

            // Wrong password
            var (badWrong, msgWrong, _, _) = await w4.LoginAsync(new AccountLoginReq { UserCodeLogin = "admin@dongdo.vn", PasswordLogin = "WrongPass9" });
            Assert.False(badWrong);
            Assert.Contains(TurboBWave4Errors.SysUserInvalidPassword, msgWrong);

            // Valid login (seeded 123456)
            var (okLogin, _, user, log) = await w4.LoginAsync(new AccountLoginReq { UserCodeLogin = "admin@dongdo.vn", PasswordLogin = "123456", RememberMe = true });
            Assert.True(okLogin);
            Assert.Equal("admin@dongdo.vn", user!.UserCode);
            Assert.True(log!.RememberMe);

            // Forget password with mismatched MST rejected
            var (badMst, msgMst, _) = await w4.RequestForgetPasswordAsync(new AccountForgetReq { Email = "admin@dongdo.vn", MST = "9999999999" });
            Assert.False(badMst);
            Assert.Contains(TurboBWave4Errors.SysUserNotFound, msgMst);

            // Forget password success
            var (okForget, _, reset) = await w4.RequestForgetPasswordAsync(new AccountForgetReq { Email = "admin@dongdo.vn", MST = "0101243150" });
            Assert.True(okForget);
            Assert.Equal("PENDING", reset!.Status);

            // Reset password guards (<6 chars & mismatch)
            var (badLen, msgLen, _) = await w4.ResetPasswordAsync(new AccountResetReq { Email = "admin@dongdo.vn", ResetCode = reset.ResetCode, PasswordNew = "123", PasswordConfirm = "123" });
            Assert.False(badLen);
            Assert.Contains(TurboBWave4Errors.SysUserInvalidPasswordNew, msgLen);

            // Reset password success & login with new password + replay blocked
            var (okReset, _, _) = await w4.ResetPasswordAsync(new AccountResetReq { Email = "admin@dongdo.vn", ResetCode = reset.ResetCode, PasswordNew = "NewPass@2026", PasswordConfirm = "NewPass@2026" });
            Assert.True(okReset);

            var (okLoginNew, _, _, _) = await w4.LoginAsync(new AccountLoginReq { UserCodeLogin = "admin@dongdo.vn", PasswordLogin = "NewPass@2026" });
            Assert.True(okLoginNew);

            var (replayBad, _, _) = await w4.ResetPasswordAsync(new AccountResetReq { Email = "admin@dongdo.vn", ResetCode = reset.ResetCode, PasswordNew = "Another@2026", PasswordConfirm = "Another@2026" });
            Assert.False(replayBad);
        }
    }

    // ===== 4-6. Home/About, Home/Contact, Home/License =====
    [Fact]
    public async Task W4_Screen04_05_06_Home_About_Contact_License()
    {
        var (_, _, _, w4, conn) = await NewSvcsAsync();
        using (conn)
        {
            var about = await w4.GetHomeAboutAsync("0101243150");
            Assert.Equal("0101243150", about.MST);
            Assert.True(about.TotalQty >= 5000);

            // Contact CRUD + partial PUT anti-wipe
            var (okC, _, ticket) = await w4.CreateContactTicketAsync(new SupportContactReq
            {
                FullName = "Nguyễn Test", Email = "test@dongdo.vn", PhoneNo = "0901234567", MST = "0101243150", Subject = "Cần hỗ trợ", Message = "Chi tiết"
            });
            Assert.True(okC);
            var (okPatch, _, patched) = await w4.UpdateContactTicketAsync(ticket!.TicketCode, new SupportContactPatch { Status = "RESOLVED" });
            Assert.True(okPatch);
            Assert.Equal("RESOLVED", patched!.Status);
            Assert.Equal("Nguyễn Test", patched.FullName); // anti-wipe

            // License buy guard & increment
            var (badQty, msgQty, _, _) = await w4.BuyLicenseAsync(new BuyLicenseReq { MST = "0101243150", Q200Qty = 0, Q500Qty = 0, Q1000Qty = 0 });
            Assert.False(badQty);
            Assert.Contains(TurboBWave4Errors.InvoiceLicenseInvalidQty, msgQty);

            var beforeLic = (await w4.GetHomeLicenseAsync("0101243150")).License!.TotalQty;
            var (okBuy, _, licAfter, hist) = await w4.BuyLicenseAsync(new BuyLicenseReq { MST = "0101243150", Q200Qty = 1, Q500Qty = 1 });
            Assert.True(okBuy);
            Assert.Equal(beforeLic + 700, licAfter!.TotalQty);
            Assert.Equal(700, hist!.Qty);
        }
    }

    // ===== 7. InvoiceTempGroup/Import =====
    [Fact]
    public async Task W4_Screen07_InvoiceTempGroup_Import_And_PartialPut()
    {
        var (_, _, _, w4, conn) = await NewSvcsAsync();
        using (conn)
        {
            var (badVat, msgVat, _) = await w4.CreateTempGroupImportAsync(new InvoiceTempGroupReq
            {
                InvoiceTGroupCode = "GRP_BAD", InvoiceTGroupName = "Bad VAT", VATType = "INVALID"
            });
            Assert.False(badVat);
            Assert.Contains(TurboBWave4Errors.InvoiceTempGroupInvalidVatType, msgVat);

            var (okCreate, _, created) = await w4.CreateTempGroupImportAsync(new InvoiceTempGroupReq
            {
                InvoiceTGroupCode = "GRP_W4_01",
                InvoiceTGroupName = "Nhóm mẫu Wave 4",
                MST = "0101243150",
                VATType = "nVAT",
                SpecPrdType = "PRODUCT_ID",
                InvoiceTGroupBody = "<div>Template W4</div>",
                Fields = new()
                {
                    new InvoiceTempGroupFieldItem { DBFieldName = "InvoiceCF1", TCFType = "Master" },
                    new InvoiceTempGroupFieldItem { DBFieldName = "InvoiceDCF1", TCFType = "Detail" }
                }
            });
            Assert.True(okCreate);
            Assert.Equal("NVAT", created!.VATType.ToUpperInvariant());
            Assert.Equal(2, (await w4.GetTempGroupFieldsAsync("GRP_W4_01")).Count);

            var (dup, msgDup, _) = await w4.CreateTempGroupImportAsync(new InvoiceTempGroupReq
            {
                InvoiceTGroupCode = "GRP_W4_01", InvoiceTGroupName = "Dup", VATType = "1VAT"
            });
            Assert.False(dup);
            Assert.Contains(TurboBWave4Errors.InvoiceTempGroupExist, msgDup);

            var (okPatch, _, patched) = await w4.UpdateTempGroupAsync("GRP_W4_01", new InvoiceTempGroupPatch { InvoiceTGroupName = "Nhóm mẫu W4 Updated" });
            Assert.True(okPatch);
            Assert.Equal("Nhóm mẫu W4 Updated", patched!.InvoiceTGroupName);
            Assert.Equal("PRODUCT_ID", patched.SpecPrdType); // anti-wipe
        }
    }

    // ===== 8 & 9. Hist_RegisterServices (ESign & ESign_Server) =====
    [Fact]
    public async Task W4_Screen08_09_HistRegisterServices_ESign_ClientAndServer()
    {
        var (_, _, _, w4, conn) = await NewSvcsAsync();
        using (conn)
        {
            var (badHtdk, msgHtdk, _) = await w4.CreateHistRegisterServiceAsync(new HistRegisterServiceReq
            {
                MST = "0101243150", HTDK = "9", SerialNumberCA = "SER-1"
            }, serverMode: false);
            Assert.False(badHtdk);
            Assert.Contains(TurboBWave4Errors.HistRegisterInvalidHtdk, msgHtdk);

            var (okClient, _, clientItem) = await w4.CreateHistRegisterServiceAsync(new HistRegisterServiceReq
            {
                HistID = "HRS-W4-CLI", MST = "0101243150", HTDK = "1", LHDon = "01GTKT", HThuc = "1", PTGHDon = "1", SerialNumberCA = "TOKEN-01"
            }, serverMode: false);
            Assert.True(okClient);
            Assert.Equal("CLIENT_TOKEN", clientItem!.SignMode);
            Assert.False(string.IsNullOrWhiteSpace(clientItem.XmlBase64));

            var (okServer, _, srvItem) = await w4.CreateHistRegisterServiceAsync(new HistRegisterServiceReq
            {
                HistID = "HRS-W4-SRV", MST = "0101243150", HTDK = "2", LHDon = "01GTKT", HThuc = "1", PTGHDon = "2", CtsPath = "Certificate/VinaTVAN_CA.pfx"
            }, serverMode: true);
            Assert.True(okServer);
            Assert.Equal("SERVER_HSM", srvItem!.SignMode);

            var (okPatch, _, patched) = await w4.UpdateHistRegisterServiceAsync("HRS-W4-SRV", new HistRegisterServicePatch { TThai = "ACCEPTED" });
            Assert.True(okPatch);
            Assert.Equal("ACCEPTED", patched!.TThai);
            Assert.Equal("2", patched.PTGHDon); // anti-wipe
        }
    }

    // ===== 10. Invoice_Invoice/Scripts_Invoice_ESign (60-day guard) =====
    [Fact]
    public async Task W4_Screen10_InvoiceESign_Enforces60DayGuard_And_Signs()
    {
        var (_, _, _, w4, conn) = await NewSvcsAsync();
        using (conn)
        {
            var (notFound, msgNf, _) = await w4.SignInvoiceESignAsync(new InvoiceESignReq { InvoiceCode = "NO_SUCH_INV", SerialNumberCA = "SER" }, false);
            Assert.False(notFound);
            Assert.Contains(TurboBWave4Errors.InvoiceNotFound, msgNf);

            // 61 days ago -> rejected with Invoice_Invoice_Support_Sign60Day
            var (bad60, msg60, _) = await w4.SignInvoiceESignAsync(new InvoiceESignReq
            {
                InvoiceCode = "INV2026DRAFT1", SignedDate = DateTime.Today.AddDays(-61), SerialNumberCA = "SER-1"
            }, serverMode: false);
            Assert.False(bad60);
            Assert.Contains(TurboBWave4Errors.InvoiceSign60Day, msg60);

            // Valid sign today
            var (okSign, _, signed) = await w4.SignInvoiceESignAsync(new InvoiceESignReq
            {
                InvoiceCode = "INV2026DRAFT1", SignedDate = DateTime.Today, SerialNumberCA = "SER-W4-OK"
            }, serverMode: false);
            Assert.True(okSign);
            Assert.Equal(InvoiceStatus.Accepted, signed!.Status);
            Assert.Equal("SER-W4-OK", signed.SerialNumberCa);
        }
    }

    // ===== 11. Mst_GuiTongHop/Scripts_TD400_ESign =====
    [Fact]
    public async Task W4_Screen11_MstGuiTongHop_TD400_ESign_ClientAndServer()
    {
        var (_, _, _, w4, conn) = await NewSvcsAsync();
        using (conn)
        {
            var (badLkd, msgLkd, _) = await w4.SaveMstGuiTongHopESignAsync(new Td400ESignReq { LKDLieu = "X", SerialNumberCA = "SER" }, false);
            Assert.False(badLkd);
            Assert.Contains(TurboBWave4Errors.MstGuiTongHopInvalidLkdLieu, msgLkd);

            var (okTd, _, td) = await w4.SaveMstGuiTongHopESignAsync(new Td400ESignReq
            {
                SBTHDLieu = "BTH-W4-01", LKDLieu = "N", KDLieu = "2026-12-05", MST = "0101243150", SerialNumberCA = "SER-TD400"
            }, serverMode: false);
            Assert.True(okTd);
            Assert.Equal("400", td!.MaTDiep);
            Assert.False(string.IsNullOrWhiteSpace(td.XMLFileSpec));

            var (okPatch, _, patched) = await w4.UpdateMstGuiTongHopAsync("BTH-W4-01", new MstGuiTongHopPatch { MessageStatus = "ACCEPTED" });
            Assert.True(okPatch);
            Assert.Equal("ACCEPTED", patched!.MessageStatus);
            Assert.Equal("N", patched.LKDLieu); // anti-wipe
        }
    }

    // ===== 12. Invoice_TempInvoice/Scripts_TemInvoice_ESign =====
    [Fact]
    public async Task W4_Screen12_TempInvoice_IssuedESign()
    {
        var (_, _, _, w4, conn) = await NewSvcsAsync();
        using (conn)
        {
            var (badPast, msgPast, _) = await w4.IssuedTempInvoiceESignAsync(new TempInvoiceIssuedESignReq
            {
                TInvoiceCode = "MAU_01GTKT_DRAFT", EffDateStart = DateTime.Today.AddDays(-1)
            });
            Assert.False(badPast);
            Assert.Contains(TurboBWave4Errors.TempInvoiceInvalidEffDate, msgPast);

            var (okIssued, _, issued) = await w4.IssuedTempInvoiceESignAsync(new TempInvoiceIssuedESignReq
            {
                TInvoiceCode = "MAU_01GTKT_DRAFT", EffDateStart = DateTime.Today
            });
            Assert.True(okIssued);
            Assert.Equal("ISSUED", issued!.Status);
        }
    }

    // ===== AUDIT_FIX_QUEUE_MiniTVAN_TurboB_W3 (6/6 fixes) =====
    [Fact]
    public async Task W3AuditFix1_2_DistrictAndGovTaxId_CanonicalErrorCodes_And_404Vs400()
    {
        var (_, tb, _, _, conn) = await NewSvcsAsync();
        using (conn)
        {
            // Mst_District negative checks (no fallback empty name)
            var (badDistCode, msgDistCode, _) = await tb.CreateMstDistrictAsync(new MstDistrict { DistrictCode = "", ProvinceCode = "01", DistrictName = "Test" });
            Assert.False(badDistCode);
            Assert.Contains(TurboBWave3Errors.MstDistrictInvalidCode, msgDistCode);

            var (badDistName, msgDistName, _) = await tb.CreateMstDistrictAsync(new MstDistrict { DistrictCode = "0199", ProvinceCode = "01", DistrictName = "" });
            Assert.False(badDistName);
            Assert.Contains(TurboBWave3Errors.MstDistrictInvalidName, msgDistName);

            var (dupDist, msgDupDist, _) = await tb.CreateMstDistrictAsync(new MstDistrict { DistrictCode = "0101", ProvinceCode = "01", DistrictName = "Dup" });
            Assert.False(dupDist);
            Assert.Contains(TurboBWave3Errors.MstDistrictExist, msgDupDist);

            var (badUpdDist, msgUpdDist, _) = await tb.UpdateMstDistrictAsync("0101", new MstDistrictPatch { DistrictName = "" });
            Assert.False(badUpdDist);
            Assert.Contains(TurboBWave3Errors.MstDistrictUpdateInvalidName, msgUpdDist);

            // Mst_GovTaxID negative checks
            var (badGovName, msgGovName, _) = await tb.CreateMstGovTaxIdAsync(new MstGovTaxId { GovTaxID = "99901", ProvinceCode = "01", GovTaxName = "" });
            Assert.False(badGovName);
            Assert.Contains(TurboBWave3Errors.MstGovTaxIdInvalidName, msgGovName);

            // ApiV1TurboBController 400 vs 404
            var api = new ApiV1TurboBController(tb)
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
            };
            var bad400 = await api.UpdateMstDistrict("0101", new MstDistrictPatch { DistrictName = "" });
            Assert.IsType<BadRequestObjectResult>(bad400);
            var nf404 = await api.UpdateMstDistrict("NO_SUCH_DIST", new MstDistrictPatch { DistrictName = "X" });
            Assert.IsType<NotFoundObjectResult>(nf404);
        }
    }

    [Fact]
    public async Task W3AuditFix3_4_SysUserAndSysGroup_CanonicalErrors_And_CascadeDelete()
    {
        var (db, tb, w3, _, conn) = await NewSvcsAsync();
        using (conn)
        {
            // SysUser negative checks
            var (badUName, msgUName, _) = await tb.CreateSysUserAsync(new SysUserAccount { UserCode = "u_noname", UserName = "" }, "Pass@123");
            Assert.False(badUName);
            Assert.Contains(TurboBWave3Errors.SysUserInvalidName, msgUName);

            // SysGroup negative checks
            var (badGName, msgGName, _) = await tb.CreateSysGroupAsync(new SysGroup { GroupCode = "G_NONAME", GroupName = "" });
            Assert.False(badGName);
            Assert.Contains(TurboBWave3Errors.SysGroupInvalidName, msgGName);

            // Cascade delete SysUser removes SysUserInGroups
            await tb.CreateSysUserAsync(new SysUserAccount { UserCode = "cascade_u@dongdo.vn", UserName = "Cascade User" }, "Pass@123");
            await tb.CreateSysGroupAsync(new SysGroup { GroupCode = "GRP_CASCADE", GroupName = "Group Cascade" });
            await tb.SaveUserInGroupAsync("GRP_CASCADE", new() { "cascade_u@dongdo.vn" });
            await tb.SaveObjectInGroupAsync("GRP_CASCADE", new() { "MENU_HOA_DON" });
            Assert.True(await db.SysUserInGroups.AnyAsync(x => x.UserCode == "cascade_u@dongdo.vn"));

            var (okDelU, _) = await w3.DeleteSysUserAsync("cascade_u@dongdo.vn");
            Assert.True(okDelU);
            Assert.False(await db.SysUserInGroups.AnyAsync(x => x.UserCode == "cascade_u@dongdo.vn"));

            // Cascade delete SysGroup removes SysUserInGroups + SysAccesses
            await tb.SaveUserInGroupAsync("GRP_CASCADE", new() { "admin@dongdo.vn" });
            Assert.True(await db.SysAccesses.AnyAsync(x => x.GroupCode == "GRP_CASCADE"));
            var (okDelG, _) = await w3.DeleteSysGroupAsync("GRP_CASCADE");
            Assert.True(okDelG);
            Assert.False(await db.SysUserInGroups.AnyAsync(x => x.GroupCode == "GRP_CASCADE"));
            Assert.False(await db.SysAccesses.AnyAsync(x => x.GroupCode == "GRP_CASCADE"));
        }
    }

    [Fact]
    public async Task W3AuditFix5_6_SysModules_MenuToFuncResolve_And_Mvc29Fields()
    {
        var (db, tb, w3, _, conn) = await NewSvcsAsync();
        using (conn)
        {
            // Seed a MENU -> FUNC link if not present
            if (!await db.SysMenuFunctions.AnyAsync(x => x.MenuCode == "MENU_HOA_DON" && x.FunctionCode == "FUNC_W4_RESOLVE"))
            {
                db.SysMenuFunctions.Add(new SysMenuFunction { MenuCode = "MENU_HOA_DON", FunctionCode = "FUNC_W4_RESOLVE" });
                await db.SaveChangesAsync();
            }

            await w3.CreateSysModuleAsync(new SysModule { ModuleCode = "MOD_W4_TEST", ModuleName = "Module W4" });
            var (okSave, msgSave) = await w3.SaveObjectsInModuleAsync("MOD_W4_TEST", new() { "MENU_HOA_DON" });
            Assert.True(okSave);
            Assert.Contains("FUNC", msgSave);
            Assert.True(await db.SysObjectInModules.AnyAsync(x => x.ModuleCode == "MOD_W4_TEST" && x.ObjectCode == "FUNC_W4_RESOLVE"));

            // Pure React SPA API 29-field mapping on ApiV1TurboBController
            var userCtrl = new ApiV1TurboBController(tb)
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
            };
            var createRes = await userCtrl.CreateSysUser(new ApiV1TurboBController.SysUserCreateReq(
                UserCode: "mvc29@dongdo.vn",
                Password: "Pass@123",
                NetworkID: "NET01",
                UserName: "MVC 29 Fields",
                PhoneNo: null,
                EMail: null,
                MST: null,
                OrganCode: "ORG29",
                DepartmentCode: null,
                Position: "Dev",
                UUID: "uuid-29",
                FlagDLAdmin: "0",
                FlagSysAdmin: "0",
                FlagNNTAdmin: "0",
                FlagActive: "1",
                FlagBG: "0",
                ACId: null,
                ACAvatar: "avatar.png",
                ACEmail: "ac29@dongdo.vn",
                ACLanguage: null,
                ACName: "AC 29",
                ACPhone: "0900000029",
                ACTimeZone: null,
                MoOrganCode: "MO29",
                MoOrganName: "MO Name 29",
                MdeptDepartmentCode: "DEP29",
                MdeptDepartmentName: "Dep Name 29",
                MnntOrgID: "0101243150",
                CustomerCodeSys: "CUST29"));
            Assert.IsType<OkObjectResult>(createRes);
            var savedUser = await tb.GetSysUserByCodeAsync("mvc29@dongdo.vn");
            Assert.NotNull(savedUser);
            Assert.Equal("ORG29", savedUser!.OrganCode);
            Assert.Equal("CUST29", savedUser.CustomerCodeSys);
            Assert.Equal("MO29", savedUser.MoOrganCode);
        }
    }

    [Fact]
    public async Task GlobalAdminAccounts_SeededIdempotently_WithSysAdminAndSaltKeyHash()
    {
        var (db, _, _, _, conn) = await NewSvcsAsync();
        using (conn)
        {
            var expectedAdmins = new[] { "kientlt59@mmail.com", "kientlt59@gmail.com", "tltkien1705@gmail.com", "vun75584@gmail.com" };
            foreach (var email in expectedAdmins)
            {
                var u = await db.SysUserAccounts.FirstOrDefaultAsync(x => x.UserCode == email);
                Assert.NotNull(u);
                Assert.Equal("1", u!.FlagSysAdmin);
                Assert.Equal("1", u.FlagActive);

                var parts = u.UserPasswordHash.Split(':', 2);
                Assert.Equal(2, parts.Length);
                Assert.Equal(16, Convert.FromBase64String(parts[0]).Length);
                Assert.Equal(32, Convert.FromBase64String(parts[1]).Length);

                var roles = await TvanActorAuth.ResolveRolesForUserAsync(db, u);
                Assert.Contains("Admin", roles);
                Assert.True(await db.SysUserInGroups.AnyAsync(g => g.GroupCode == "GRP_ADMIN" && g.UserCode == email));
            }

            // Tài khoản đã bị khóa, hạ quyền: khởi động lại không được mở lại
            var target = await db.SysUserAccounts.FirstAsync(x => x.UserCode == expectedAdmins[0]);
            target.FlagSysAdmin = "0";
            target.FlagActive = "0";
            target.UserPasswordHash = "da-doi";
            await db.SysUserInGroups.Where(g => g.UserCode == target.UserCode).ExecuteDeleteAsync();
            await db.SaveChangesAsync();

            await Seeder.SeedAsync(db);

            var kept = await db.SysUserAccounts.AsNoTracking().FirstAsync(x => x.UserCode == target.UserCode);
            Assert.Equal(("0", "0", "da-doi"), (kept.FlagSysAdmin, kept.FlagActive, kept.UserPasswordHash));
            Assert.False(await db.SysUserInGroups.AnyAsync(g => g.UserCode == target.UserCode));
            Assert.Equal(1, await db.SysUserAccounts.CountAsync(x => x.UserCode == "kientlt59@mmail.com"));
        }
    }
}
