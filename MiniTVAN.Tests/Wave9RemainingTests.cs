using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Models;
using MiniTVAN.Services;
using Xunit;

namespace MiniTVAN.Tests;

/// <summary>
/// Unit Tests cho 28 màn hình bổ sung (CKFinder, EmailTemplateDesigns, License Promotion &amp; VNPay Return,
/// InvoiceCellTemplates TD_*, InvoiceTempGroup Builder) và dữ liệu Seeder doanh nghiệp Việt Nam.
/// </summary>
public class Wave9RemainingTests
{
    private static async Task<(AppDbContext db, ITvanService tvan, ITurboBWave4Service w4, SqliteConnection conn)> NewCtxAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        await Seeder.SeedAsync(db);
        return (db, new TvanService(db), new TurboBWave4Service(db), conn);
    }

    [Fact]
    public async Task Seeder_RichVietnameseEnterpriseData_IdempotentCounts()
    {
        var (db, _, _, conn) = await NewCtxAsync();
        using (conn)
        {
            // Gọi SeedAsync lần 2 để kiểm tra idempotent
            await Seeder.SeedAsync(db);

            Assert.True(await db.Nnts.CountAsync() >= 8);
            Assert.True(await db.CustomerNnts.CountAsync() >= 12);
            Assert.True(await db.PrdProductIds.CountAsync() >= 15);
            Assert.True(await db.Invoices.CountAsync() >= 12);
            Assert.True(await db.NntCks.CountAsync() >= 6);
            Assert.True(await db.TempInvoices.CountAsync() >= 6);
            Assert.True(await db.MediaAssets.CountAsync() >= 6);
            Assert.Equal(3, await db.EmailTemplateDesigns.CountAsync());
            Assert.Equal(11, await db.InvoiceCellTemplates.CountAsync());
        }
    }

    [Fact]
    public async Task MediaAssets_CkFinder_Crud_And_Folders()
    {
        var (db, _, _, conn) = await NewCtxAsync();
        using (conn)
        {
            var svc = new MediaAssetService(db);
            var (badOk, badMsg, _) = await svc.CreateAsync(new MediaAssetReq { FileName = "" });
            Assert.False(badOk);
            Assert.Contains(Wave9Errors.MediaInvalidName, badMsg);

            var (ok, _, created) = await svc.CreateAsync(new MediaAssetReq
            {
                FileCode = "LOGO_TEST_99",
                FileName = "logo-test.png",
                Folder = "Logos",
                Description = "Logo test"
            });
            Assert.True(ok);
            Assert.Equal("/uploads/logos/logo-test.png", created!.PublicUrl);

            var (items, total) = await svc.SearchAsync("Logos", "logo-test");
            Assert.Equal(1, total);
            Assert.Single(items);

            var (updOk, _, updated) = await svc.UpdateAsync("LOGO_TEST_99", new MediaAssetPatch { Description = "Updated desc" });
            Assert.True(updOk);
            Assert.Equal("Updated desc", updated!.Description);
            Assert.Equal("logo-test.png", updated.FileName);

            var folders = await svc.GetFoldersSummaryAsync();
            Assert.True(folders["Logos"] >= 3);

            var (delOk, _) = await svc.DeleteAsync("LOGO_TEST_99");
            Assert.True(delOk);
        }
    }

    [Fact]
    public async Task EmailTemplates_Render_XssSafe_And_DispatchLog()
    {
        var (db, _, _, conn) = await NewCtxAsync();
        using (conn)
        {
            var svc = new EmailTemplateDesignService(db);
            var list = await svc.ListAsync();
            Assert.Equal(3, list.Count);

            var (ok, _, subject, html, log) = await svc.RenderAndDispatchAsync(new EmailTemplateRenderReq
            {
                TemplateCode = "EMAIL_INVOICE_ISSUE",
                RecipientEmail = "khachhang@saoviet.vn",
                CompanyName = "<script>xss()</script>Công ty Sao Việt",
                InvoiceNo = "00000999",
                LookupCode = "CQT999888",
                DispatchLog = true
            });
            Assert.True(ok);
            Assert.Contains("00000999", html);
            Assert.DoesNotContain("<script>", html);
            Assert.Contains("&lt;script&gt;", html);
            Assert.NotNull(log);
            Assert.Equal("khachhang@saoviet.vn", log!.RecipientEmail);
        }
    }

    [Fact]
    public async Task LicensePromotion_Load_PopupProducts_And_VnPayReturnLicenseAdd()
    {
        var (db, tvan, _, conn) = await NewCtxAsync();
        using (conn)
        {
            var svc = new LicensePromotionService(db, tvan);
            var promos = await svc.LoadPromotionsForOrderAsync(new LoadPromotionReq { OrderAmount = 1_500_000m, Qty = 1 });
            Assert.NotEmpty(promos);
            Assert.Contains(promos, p => p.EstimatedDiscount > 0);

            var products = await svc.SearchPromotionProductsAsync("Q-Invoice");
            Assert.NotEmpty(products);

            var nnt = await db.Nnts.FirstAsync(n => n.Mst == "0101243150");
            var pkg = await db.ServicePackages.FirstAsync(p => p.PackageCode == "TVAN_300");
            var (ordOk, _, order) = await tvan.CreatePackageOrderAsync(new PackageOrderCreateInput
            {
                TaxCode = nnt.Mst,
                PackageId = pkg.Id,
                Quantity = 1,
                PaymentMethod = "VNPAY",
                PayImmediately = false
            });
            Assert.True(ordOk);

            var licBefore = (await db.InvoiceLicenses.FirstAsync(l => l.Mst == "0101243150")).TotalQty;
            var vnpInput = new VnPayReturnInput
            {
                VnpTxnRef = order!.OrderCode,
                VnpResponseCode = "00",
                VnpAmount = "75900000",
                VnpBankCode = "NCB",
                VnpTransactionNo = "VNP9990001"
            };
            vnpInput.VnpSecureHash = tvan.ComputeVnPaySignature(vnpInput);

            var (vnpOk, _, tx, licAfter) = await svc.ProcessVnPayReturnLicenseAddAsync(vnpInput, "vnpay_test");
            Assert.True(vnpOk);
            Assert.NotNull(tx);
            Assert.True(tx!.IsSignatureValid);
            Assert.Equal(licBefore + 300, licAfter!.TotalQty);
        }
    }

    [Fact]
    public async Task InvoiceCellTemplates_And_TempGroupBuilder_RoundTrip()
    {
        var (db, _, w4, conn) = await NewCtxAsync();
        using (conn)
        {
            var cellSvc = new InvoiceCellTemplateService(db);
            var nvatCells = await cellSvc.ListAsync("NVAT");
            Assert.Equal(11, nvatCells.Count);

            var oneVatCells = await cellSvc.ListAsync("1VAT");
            Assert.Equal(9, oneVatCells.Count); // excludes TD_ProductID & TD_VATRateCode

            var (updOk, _, updCell) = await cellSvc.UpdateAsync("TD_Qty", new InvoiceCellTemplatePatch { DecimalScale = 3 });
            Assert.True(updOk);
            Assert.Equal(3, updCell!.DecimalScale);

            var builder = new InvoiceTempGroupBuilderService(db, w4);
            var meta = await builder.GetMetadataAsync();
            Assert.NotEmpty(meta.SellerFields);
            Assert.NotEmpty(meta.BuyerFields);

            var (createOk, _, grp, fields) = await builder.SaveGroupWithFieldsAsync(new InvoiceTempGroupReq
            {
                InvoiceTGroupCode = "GRP_W9_BUILDER",
                InvoiceTGroupName = "Nhóm mẫu Builder W9",
                MST = "0101243150",
                VATType = "1VAT",
                SpecPrdType = "SPEC",
                Fields = new()
                {
                    new InvoiceTempGroupFieldItem { DBFieldName = "MST", TCFType = "Master" },
                    new InvoiceTempGroupFieldItem { DBFieldName = "CustomerNNTName", TCFType = "Master" }
                }
            }, isUpdate: false, "test");
            Assert.True(createOk);
            Assert.Equal("GRP_W9_BUILDER", grp!.InvoiceTGroupCode);
            Assert.Equal(2, fields.Count);

            var (editOk, _, _, updFields) = await builder.SaveGroupWithFieldsAsync(new InvoiceTempGroupReq
            {
                InvoiceTGroupCode = "GRP_W9_BUILDER",
                InvoiceTGroupName = "Nhóm mẫu Builder W9 Updated",
                MST = "0101243150",
                VATType = "nVAT",
                SpecPrdType = "PRODUCT_ID",
                Fields = new()
                {
                    new InvoiceTempGroupFieldItem { DBFieldName = "MST", TCFType = "Master" }
                }
            }, isUpdate: true, "test");
            Assert.True(editOk);
            Assert.Single(updFields);
        }
    }
}
