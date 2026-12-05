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
/// Unit Tests cho 11 màn Turbo-B Wave 5 + 4 mục vá Audit Wave 4 (MiniTVAN-mod-b).
/// </summary>
public class TurboBWave5Tests
{
    private static async Task<(AppDbContext db, ITurboBWave4Service w4, ITurboBWave5Service w5, SqliteConnection conn)> NewSvcsAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        await Seeder.SeedAsync(db);
        return (db, new TurboBWave4Service(db), new TurboBWave5Service(db), conn);
    }

    // ===== 1-4. Register/SendMail* =====
    [Fact]
    public async Task W5_Screens01_04_SendMailTemplates_Guards_Crud_And_PartialPut()
    {
        var (_, _, w5, conn) = await NewSvcsAsync();
        using (conn)
        {
            // Negative: empty recipient -> EmailToNotFound
            var (badEmpty, msgEmpty, _) = await w5.SaveAndSendMailAsync(new SendMailReq { TemplateType = "INVOICE_GUIDE", RecipientEmail = "" });
            Assert.False(badEmpty);
            Assert.Contains(TurboBWave5Errors.EmailToNotFound, msgEmpty);

            // Negative: invalid email -> EmailToInvalid
            var (badFmt, msgFmt, _) = await w5.SaveAndSendMailAsync(new SendMailReq { TemplateType = "ACCOUNT_ACTIVE", RecipientEmail = "not-an-email" });
            Assert.False(badFmt);
            Assert.Contains(TurboBWave5Errors.EmailToInvalid, msgFmt);

            // Negative: invalid template type -> EmailInvalidValue
            var (badTpl, msgTpl, _) = await w5.SaveAndSendMailAsync(new SendMailReq { TemplateType = "BAD_TPL", RecipientEmail = "a@b.vn" });
            Assert.False(badTpl);
            Assert.Contains(TurboBWave5Errors.EmailInvalidValue, msgTpl);

            // Positive: all 4 template types + XSS HTML encoding check
            var types = new[] { "INVOICE_GUIDE", "ACCOUNT_ACTIVE", "INVOICE_DELETED", "REGISTER_ORDER" };
            foreach (var tt in types)
            {
                var (ok, _, log) = await w5.SaveAndSendMailAsync(new SendMailReq
                {
                    MailLogCode = $"MAIL-W5-{tt}",
                    TemplateType = tt,
                    MST = "0101243150",
                    CompanyName = "<script>alert(1)</script>Đông Đô",
                    RecipientEmail = "test@dongdo.vn",
                    InvoiceNo = "0000123",
                    OrderCode = "ORD-999",
                    OrderTotal = 2500000m
                });
                Assert.True(ok);
                Assert.NotNull(log);
                Assert.DoesNotContain("<script>", log!.BodyHtml);
                Assert.Contains("&lt;script&gt;", log.BodyHtml);
            }

            // Partial PUT anti-wipe
            var (okPut, _, patched) = await w5.UpdateSendMailLogAsync("MAIL-W5-INVOICE_GUIDE", new SendMailPatch { Status = "QUEUED" });
            Assert.True(okPut);
            Assert.Equal("QUEUED", patched!.Status);
            Assert.Equal("0000123", patched.InvoiceNo); // preserved

            // Exact == delete + 404 check
            var (delOk, _) = await w5.DeleteSendMailLogAsync("MAIL-W5-ACCOUNT_ACTIVE");
            Assert.True(delOk);
            var (delMiss, msgMiss) = await w5.DeleteSendMailLogAsync("MAIL-W5-ACCOUNT_ACTIVE");
            Assert.False(delMiss);
            Assert.Contains(TurboBWave5Errors.EmailBatchNotFound, msgMiss);
        }
    }

    // ===== 5. InvoiceTempGroup/ShowAllInvoiceTempGroup =====
    [Fact]
    public async Task W5_Screen05_ShowAllInvoiceTempGroup_Crud_And_Toggle()
    {
        var (_, w4, w5, conn) = await NewSvcsAsync();
        using (conn)
        {
            var (badCode, msgCode, _) = await w5.SaveShowAllTempGroupAsync(new InvoiceTempGroupReq { InvoiceTGroupCode = "", InvoiceTGroupName = "X" });
            Assert.False(badCode);
            Assert.Contains(TurboBWave5Errors.TempGroupInvalidCode, msgCode);

            var (okSave, _, created) = await w5.SaveShowAllTempGroupAsync(new InvoiceTempGroupReq
            {
                InvoiceTGroupCode = "GRP_W5_SHOW",
                InvoiceTGroupName = "Mẫu ShowAll W5",
                MST = "0101243150",
                VATType = "1vat", // case-insensitive check
                SpecPrdType = "PRODUCT_ID"
            });
            Assert.True(okSave);
            Assert.Equal("1VAT", created!.VATType);
            Assert.Equal("NET01", created.NetworkID);

            var (okTog, _, toggled) = await w5.ToggleTempGroupActiveAsync("GRP_W5_SHOW");
            Assert.True(okTog);
            Assert.Equal("0", toggled!.FlagActive);

            var (list, total) = await w5.ShowAllInvoiceTempGroupAsync(flagActive: "0", q: "GRP_W5_SHOW");
            Assert.Equal(1, total);
            Assert.Single(list);

            var (okDel, _) = await w4.DeleteTempGroupAsync("GRP_W5_SHOW");
            Assert.True(okDel);
        }
    }

    // ===== 6. Hist_RegisterServices/Template =====
    [Fact]
    public async Task W5_Screen06_HistRegisterServices_Template_Crud_And_PartialPut()
    {
        var (_, _, w5, conn) = await NewSvcsAsync();
        using (conn)
        {
            var (badId, msgId, _) = await w5.SaveHistTemplateAsync(new HistRegisterTemplateReq { TemplateCode = "" });
            Assert.False(badId);
            Assert.Contains(TurboBWave5Errors.HistRegisterInvalidHistId, msgId);

            var (badHtdk, msgHtdk, _) = await w5.SaveHistTemplateAsync(new HistRegisterTemplateReq { TemplateCode = "TPL-BAD", DefaultHTDK = "9" });
            Assert.False(badHtdk);
            Assert.Contains(TurboBWave5Errors.HistRegisterInvalidHtdk, msgHtdk);

            var (okSave, _, tpl) = await w5.SaveHistTemplateAsync(new HistRegisterTemplateReq
            {
                TemplateCode = "TPL-W5-01",
                TemplateName = "Mẫu 01/ĐKTĐ W5",
                MST = "0101243150",
                AddressAPIs = "http://127.0.0.1:8173/api/v1",
                CTSPath = @"C:\Certs\w5.pfx",
                ViewType = "create",
                DefaultHTDK = "1",
                DefaultLHDon = "01GTKT",
                DefaultHThuc = "1",
                DefaultPTGHDon = "2"
            });
            Assert.True(okSave);
            Assert.Equal("create", tpl!.ViewType);

            var (okPatch, _, patched) = await w5.UpdateHistTemplateAsync("TPL-W5-01", new HistRegisterTemplatePatch { ViewType = "detail" });
            Assert.True(okPatch);
            Assert.Equal("detail", patched!.ViewType);
            Assert.Equal(@"C:\Certs\w5.pfx", patched.CTSPath); // anti-wipe

            var (okDel, _) = await w5.DeleteHistTemplateAsync("TPL-W5-01");
            Assert.True(okDel);
        }
    }

    // ===== 7-11. Invoice_Invoice/NVAT & MauDong_* =====
    [Fact]
    public async Task W5_Screens07_11_NVAT_MultiRateTaxMath_And_MauDong_SortColumns()
    {
        var (db, _, w5, conn) = await NewSvcsAsync();
        using (conn)
        {
            var rates = await w5.GetVatRatesAsync();
            Assert.Equal(6, rates.Count);

            // Negative: empty lines
            var (badEmpty, msgEmpty, _) = w5.CalculateNvatInvoice(new NvatInvoiceCalcReq { Lines = new() });
            Assert.False(badEmpty);
            Assert.Contains(TurboBWave5Errors.InvoiceDtlInvalidType, msgEmpty);

            // Negative: invalid VAT rate code
            var (badVat, msgVat, _) = w5.CalculateNvatInvoice(new NvatInvoiceCalcReq
            {
                Lines = new() { new NvatInvoiceLineReq { SpecName = "SP", Qty = 1, UnitPrice = 1000, VATRateCode = "VAT99" } }
            });
            Assert.False(badVat);
            Assert.Contains(TurboBWave5Errors.InvoiceDtlInvalidVatRate, msgVat);

            // Negative: mismatched ValGoodsNotDeclareTaxOverride
            var (badKkk, msgKkk, _) = w5.CalculateNvatInvoice(new NvatInvoiceCalcReq
            {
                ValGoodsNotDeclareTaxOverride = 999m,
                Lines = new() { new NvatInvoiceLineReq { SpecName = "Thu ho", Qty = 1, UnitPrice = 300000m, VATRateCode = "KKKNT" } }
            });
            Assert.False(badKkk);
            Assert.Contains(TurboBWave5Errors.InvoiceDtlInvalidValKkknt, msgKkk);

            // Positive: full 6 VAT rates (10%, 8%, 5%, 0%, KCT/VATNULL, KKKNT) + DISCOUNT + PHI + NOTES
            var req = new NvatInvoiceCalcReq
            {
                SellerMst = "0101243150",
                InvoiceCode = "INV-NVAT-W5-001",
                VATMode = "NVAT",
                BuyerName = "Công ty Test NVAT",
                EmailSend = "ketoan@nvat.vn",
                FlagCKTM = "0",
                Lines = new()
                {
                    new() { InvoiceDtlType = "GOODS", SpecName = "HH 10%", Qty = 2, UnitPrice = 1000000m, VATRateCode = "VAT10" },   // 2,000,000 + 200,000
                    new() { InvoiceDtlType = "GOODS", SpecName = "DV 8%", Qty = 1, UnitPrice = 1000000m, VATRateCode = "VAT8" },     // 1,000,000 + 80,000
                    new() { InvoiceDtlType = "GOODS", SpecName = "HH 5%", Qty = 1, UnitPrice = 1000000m, VATRateCode = "VAT5" },     // 1,000,000 + 50,000
                    new() { InvoiceDtlType = "GOODS", SpecName = "XK 0%", Qty = 1, UnitPrice = 500000m, VATRateCode = "VAT0" },       // 500,000 + 0
                    new() { InvoiceDtlType = "GOODS", SpecName = "PM KCT", Qty = 1, UnitPrice = 400000m, VATRateCode = "VATNULL" },   // 400,000 + 0
                    new() { InvoiceDtlType = "GOODS", SpecName = "Thu ho KKKNT", Qty = 1, UnitPrice = 300000m, VATRateCode = "KKKNT" }, // 300,000 + 0
                    new() { InvoiceDtlType = "DISCOUNT", SpecName = "CK 10%", Qty = 1, UnitPrice = 200000m, VATRateCode = "VAT10" },  // -200,000 - 20,000
                    new() { InvoiceDtlType = "PHI", SpecName = "Phi van chuyen", Qty = 1, UnitPrice = 50000m, VATRateCode = "VATNULL" }, // +50,000 fees (not in TotalValInvoice)
                    new() { InvoiceDtlType = "NOTES", SpecName = "Ghi chu", Qty = 0, UnitPrice = 0m, VATRateCode = "VATNULL" }
                }
            };
            var (okSave, _, inv, calc) = await w5.SaveNvatInvoiceAsync(req);
            Assert.True(okSave);
            Assert.NotNull(inv);
            Assert.NotNull(calc);

            // Expected:
            // TotalValInvoice = 2,000,000 + 1,000,000 + 1,000,000 + 500,000 + 400,000 + 300,000 - 200,000 = 5,000,000
            // TotalValVAT = 200,000 - 20,000 + 80,000 + 50,000 = 310,000
            // TotalValFees = 50,000
            // TotalValPmt = 5,000,000 + 310,000 + 50,000 = 5,360,000
            Assert.Equal(5000000m, calc!.TotalValInvoice);
            Assert.Equal(310000m, calc.TotalValVAT);
            Assert.Equal(50000m, calc.TotalValFees);
            Assert.Equal(5360000m, calc.TotalValPmt);
            Assert.Equal(1800000m, calc.ValGoodsVat10);
            Assert.Equal(180000m, calc.ValVat10);
            Assert.Equal(1000000m, calc.ValGoodsVat8);
            Assert.Equal(80000m, calc.ValVat8);
            Assert.Equal(1000000m, calc.ValGoodsVat5);
            Assert.Equal(50000m, calc.ValVat5);
            Assert.Equal(500000m, calc.ValGoodsNotChargeTax);
            Assert.Equal(400000m, calc.ValGoodsNotTaxable);
            Assert.Equal(300000m, calc.ValGoodsNotDeclareTax);

            // Reload from DB and verify persisted buckets
            var saved = await w5.GetNvatInvoiceAsync("INV-NVAT-W5-001");
            Assert.NotNull(saved);
            Assert.Equal(9, saved!.Details.Count);
            Assert.Equal(5360000m, saved.TotalValPmt);
            Assert.Equal(310000m, saved.VatAmount);

            // SortColumn CRUD + partial PUT anti-wipe
            var (badIdx, msgIdx, _) = await w5.UpsertSortColumnAsync(new TempInvoiceSortColumnReq { ColumnCode = "InvoiceDCF2", Idx = 0 });
            Assert.False(badIdx);
            Assert.Contains(TurboBWave5Errors.SortColumnInvalidIdx, msgIdx);

            var (okCol, _, col) = await w5.UpsertSortColumnAsync(new TempInvoiceSortColumnReq
            {
                VATMode = "NVAT", ColumnCode = "InvoiceDCF2", ColumnName = "Số máy|(12)", Idx = 13, ColumnType = "DYNAMIC"
            });
            Assert.True(okCol);

            var (okColPatch, _, patchedCol) = await w5.UpdateSortColumnAsync(col!.Id, new TempInvoiceSortColumnPatch { Idx = 14 });
            Assert.True(okColPatch);
            Assert.Equal(14, patchedCol!.Idx);
            Assert.Equal("Số máy|(12)", patchedCol.ColumnName); // anti-wipe

            var cols1Vat = await w5.GetSortColumnsAsync("1VAT");
            Assert.DoesNotContain(cols1Vat, c => c.ColumnCode == "VATRateCode");
            var colsNvat = await w5.GetSortColumnsAsync("NVAT");
            Assert.Contains(colsNvat, c => c.ColumnCode == "VATRateCode");
        }
    }

    // ===== AUDIT_FIX_QUEUE_MiniTVAN_TurboB_W4 (4/4 fixes) =====
    [Fact]
    public async Task W4AuditFix_All4Items_Verified()
    {
        var (db, w4, _, conn) = await NewSvcsAsync();
        using (conn)
        {
            // 1. Account/Reset P0: empty ResetCode MUST fail!
            var (badReset, msgReset, _) = await w4.ResetPasswordAsync(new AccountResetReq
            {
                Email = "admin@dongdo.vn",
                ResetCode = "",
                PasswordNew = "NewPass@123",
                PasswordConfirm = "NewPass@123"
            });
            Assert.False(badReset);
            Assert.Contains(TurboBWave4Errors.SysUserInvalidPasswordNew, msgReset);

            // 2. Home/License: StartDate & EndDate populated on BuyLicenseAsync
            var (okBuy, _, _, hist) = await w4.BuyLicenseAsync(new BuyLicenseReq { MST = "0101243150", Q200Qty = 1 });
            Assert.True(okBuy);
            Assert.False(string.IsNullOrWhiteSpace(hist!.StartDate));
            Assert.False(string.IsNullOrWhiteSpace(hist.EndDate));

            // 3. InvoiceTempGroup/Import: "1vat" case-insensitive -> "1VAT" + NetworkID populated
            var (ok1Vat, _, grp) = await w4.CreateTempGroupImportAsync(new InvoiceTempGroupReq
            {
                InvoiceTGroupCode = "GRP_CASE_1VAT",
                InvoiceTGroupName = "Test Case 1vat",
                VATType = "1vat",
                SpecPrdType = "SPEC"
            });
            Assert.True(ok1Vat);
            Assert.Equal("1VAT", grp!.VATType);
            Assert.Equal("NET01", grp.NetworkID);

            // 4. Mst_GuiTongHop/Scripts_TD400_ESign: NormFlag LDau & expired CTS blocked in serverMode
            var (okTd, _, td) = await w4.SaveMstGuiTongHopESignAsync(new Td400ESignReq
            {
                SBTHDLieu = "BTH-LD-01",
                LKDLieu = "N",
                MST = "0101243150",
                LDau = "true",
                SerialNumberCA = "SER-1"
            }, serverMode: false);
            Assert.True(okTd);
            Assert.Equal("1", td!.LDau);

            // Expired CTS in serverMode must reject
            var nnt = await db.Nnts.FirstAsync(x => x.Mst == "0101243150");
            var cks = await db.NntCks.FirstAsync(x => x.NntId == nnt.Id && x.FlagActive == "1");
            cks.CaEffDTimeUtcEnd = "2020-01-01 00:00:00";
            await db.SaveChangesAsync();

            var (badExp, msgExp, _) = await w4.SaveMstGuiTongHopESignAsync(new Td400ESignReq
            {
                SBTHDLieu = "BTH-EXP-01",
                LKDLieu = "N",
                MST = "0101243150"
            }, serverMode: true);
            Assert.False(badExp);
            Assert.Contains("hết hạn", msgExp);
        }
    }
}
