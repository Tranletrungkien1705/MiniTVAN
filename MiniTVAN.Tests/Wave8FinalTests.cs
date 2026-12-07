using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using MiniTVAN.Controllers;
using MiniTVAN.Data;
using MiniTVAN.Models;
using MiniTVAN.Services;
using Xunit;

namespace MiniTVAN.Tests;

/// <summary>Tests Wave 8 Final (3 màn UNG_VIEN cuối: Invoice_Invoice/Detail, Search, ViewInvoice).</summary>
public class Wave8FinalTests
{
    private static (AppDbContext db, ITvanService svc, SqliteConnection conn) NewSvc()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        db.Database.EnsureCreated();
        return (db, new TvanService(db), conn);
    }

    [Fact]
    public async Task Wave8_Detail_PartialPut_AntiWipe_Xml_Pdf_And_PrintConverted()
    {
        var (db, svc, conn) = NewSvc();
        using (conn)
        {
            // Negative: update & print-converted on missing invoice -> ErridNTVAN real constant
            var (badUpd, errUpd, _) = await svc.UpdateInvoicePartialAsync(9999, new InvoicePartialUpdateInput { Remark = "Test" });
            Assert.False(badUpd);
            Assert.Contains(ErridNTVAN.Invoice_Invoice_CheckDB_InvoiceNotFound, errUpd);

            var (badPrint, errPrint, _) = await svc.MarkPrintConvertedAsync(9999);
            Assert.False(badPrint);
            Assert.Contains(ErridNTVAN.Invoice_Invoice_CheckDB_InvoiceNotFound, errPrint);

            var (_, _, nntId) = await svc.CreateNntAsync(new Nnt
            {
                Mst = "0101243150", Name = "Công ty CP Wave 8", Address = "Hà Nội", CaNumber = "CA-W8-001", RegStatus = RegStatus.Registered
            });

            var (okCreate, msgCreate, created) = await svc.CreateInvoiceCktmAsync(new Invoice
            {
                NntId = nntId,
                InvoiceCode = "W8DET001",
                InvoiceType = "01GTKT",
                TInvoiceCode = "MAU_CKTM",
                FormNo = "1",
                Symbol = "1C26TAA",
                DeclareNo = "BK-W8-01",
                DeclareDate = "2026-12-01",
                BuyerName = "Công ty Mua Hàng W8",
                BuyerMst = "0312345678",
                BuyerAddress = "TP.HCM",
                CustomerNntBuyerName = "Nguyễn Văn Mua",
                CustomerNntEmail = "mua@w8.vn",
                PaymentMethodCode = "TMCK",
                CurrencyCode = "VND",
                CurrencyRate = 1m
            }, new List<InvoiceDtl>
            {
                new() { InvoiceDtlType = InvoiceDtlTypes.Discount, SpecCode = "CK01", SpecName = "Chiết khấu 10%", UnitName = "Lần", Qty = 1, UnitPrice = 1_000_000m, VatRateCode = "VAT10", VatRate = 10m }
            }, "tester");
            Assert.True(okCreate, msgCreate);

            // Partial PUT on Draft preserves BuyerMst & BuyerName when omitted
            var (okDraftPatch, _, patchedDraft) = await svc.UpdateInvoicePartialAsync(created!.Id, new InvoicePartialUpdateInput
            {
                Remark = "Ghi chú partial W8",
                InvoiceCf1 = "CF1-KEEP"
            }, "tester");
            Assert.True(okDraftPatch);
            Assert.Equal("Công ty Mua Hàng W8", patchedDraft!.BuyerName);
            Assert.Equal("0312345678", patchedDraft.BuyerMst);
            Assert.Equal("Ghi chú partial W8", patchedDraft.Remark);
            Assert.Equal("CF1-KEEP", patchedDraft.InvoiceCf1);

            // Sign & Transmit -> Accepted with TctCode & TctRefNo
            var (okSign, msgSign, signed) = await svc.SignInvoiceAsync(created.Id, DateTime.Today, "CA-W8-SERIAL", "signer");
            Assert.True(okSign, msgSign);
            Assert.Equal(InvoiceStatus.Accepted, signed!.Status);
            Assert.False(string.IsNullOrWhiteSpace(signed.TctCode));
            Assert.False(string.IsNullOrWhiteSpace(signed.TctRefNo));
            Assert.Equal("1", signed.TctChapNhan);

            // Negative: editing BuyerName on Accepted invoice -> ErridNTVAN.Invoice_Invoice_SaveX_StatusNotMatched
            var (badEditAccepted, errEditAccepted, _) = await svc.UpdateInvoicePartialAsync(created.Id, new InvoicePartialUpdateInput
            {
                BuyerName = "Sửa trái phép"
            });
            Assert.False(badEditAccepted);
            Assert.Contains(ErridNTVAN.Invoice_Invoice_SaveX_StatusNotMatched, errEditAccepted);

            // Mark print converted (FlagChange = 0)
            var (okConv, _, convInv) = await svc.MarkPrintConvertedAsync(created.Id, "printer");
            Assert.True(okConv);
            Assert.Equal("0", convInv!.FlagChange);

            // XML & PDF verification
            var xml = svc.BuildInvoiceXml(convInv);
            Assert.Contains("<TDiep>", xml);
            Assert.Contains($"<MCCQT>{convInv.TctCode}</MCCQT>", xml);
            Assert.Contains("<SerialNumber>CA-W8-SERIAL</SerialNumber>", xml);

            var render = await svc.GetInvoiceRenderAsync(convInv.Id);
            Assert.NotNull(render);
            var pdfBytes = svc.BuildInvoicePdfBytes(render!);
            var pdfHeader = Encoding.ASCII.GetString(pdfBytes, 0, Math.Min(8, pdfBytes.Length));
            var pdfTail = Encoding.ASCII.GetString(pdfBytes, Math.Max(0, pdfBytes.Length - 10), Math.Min(10, pdfBytes.Length));
            Assert.StartsWith("%PDF-1.4", pdfHeader);
            Assert.Contains("%%EOF", pdfTail);
        }
    }

    [Fact]
    public async Task Wave8_Search_ExactVsLike_Filters_And_Pagination()
    {
        var (db, svc, conn) = NewSvc();
        using (conn)
        {
            var (_, _, nnt1) = await svc.CreateNntAsync(new Nnt { Mst = "0101243150", Name = "Cty Bán Một", RegStatus = RegStatus.Registered });
            var (_, _, nnt2) = await svc.CreateNntAsync(new Nnt { Mst = "0312345678", Name = "Cty Bán Hai", RegStatus = RegStatus.Registered });

            for (int k = 1; k <= 12; k++)
            {
                var (_, _, invId) = await svc.CreateInvoiceAsync(new Invoice
                {
                    NntId = k <= 10 ? nnt1 : nnt2,
                    InvoiceCode = $"W8SRC{k:D3}",
                    FormNo = k % 2 == 0 ? "2" : "1",
                    Symbol = k <= 6 ? "1C26TAA" : "1C26TBB",
                    No = k.ToString("D8"),
                    BuyerName = k == 5 ? "Công ty Đặc Biệt Alpha" : $"Khách hàng số {k}",
                    CustomerNntBuyerName = k == 5 ? "Trần Minh Alpha" : $"Người mua {k}",
                    BuyerMst = k == 5 ? "0109998887" : "0101112223",
                    Amount = 1_000_000m * k,
                    VatRate = 10m,
                    IssuedDate = DateTime.Today.AddDays(-k)
                });
                if (k == 5) await svc.TransmitAsync(invId);
            }

            // Exact == : prefix of MST / Sign / InvoiceNo / InvoiceCode must return 0
            Assert.Empty(await svc.InvoicesFilteredAsync(new InvoiceFilter { Mst = "010124" }));
            Assert.Empty(await svc.InvoicesFilteredAsync(new InvoiceFilter { Sign = "1C26TA" }));
            Assert.Empty(await svc.InvoicesFilteredAsync(new InvoiceFilter { InvoiceNo = "0000000" }));
            Assert.Empty(await svc.InvoicesFilteredAsync(new InvoiceFilter { InvoiceCode = "W8SRC" }));
            Assert.Empty(await svc.InvoicesFilteredAsync(new InvoiceFilter { CustomerMst = "010999" }));

            // Exact == matches full values
            var inv5 = (await svc.InvoicesFilteredAsync(new InvoiceFilter { InvoiceCode = "W8SRC005" })).Single();
            Assert.Equal("00000005", inv5.No);
            Assert.Single(await svc.InvoicesFilteredAsync(new InvoiceFilter { TctCode = inv5.TctCode }));
            Assert.Equal(2, (await svc.InvoicesFilteredAsync(new InvoiceFilter { Mst = "0312345678" })).Count);

            // LIKE matches substrings for CustomerNntName, CustomerNntBuyerName, Q
            Assert.Single(await svc.InvoicesFilteredAsync(new InvoiceFilter { CustomerNntName = "Đặc Biệt" }));
            Assert.Single(await svc.InvoicesFilteredAsync(new InvoiceFilter { CustomerNntBuyerName = "Minh Alpha" }));
            Assert.Single(await svc.InvoicesFilteredAsync(new InvoiceFilter { Q = "Đặc Biệt" }));

            // Date range filter
            var recent3 = await svc.InvoicesFilteredAsync(new InvoiceFilter
            {
                NgayHdFrom = DateTime.Today.AddDays(-3),
                NgayHdTo = DateTime.Today
            });
            Assert.Equal(3, recent3.Count);

            // Pagination
            var p1 = await svc.SearchInvoicesPagedAsync(new InvoiceFilter { Mst = "0101243150", Page = 1, PageSize = 6 });
            var p2 = await svc.SearchInvoicesPagedAsync(new InvoiceFilter { Mst = "0101243150", Page = 2, PageSize = 6 });
            Assert.Equal(10, p1.TotalCount);
            Assert.Equal(2, p1.TotalPages);
            Assert.Equal(6, p1.Items.Count);
            Assert.Equal(4, p2.Items.Count);
            Assert.Empty(p1.Items.Select(x => x.Id).Intersect(p2.Items.Select(x => x.Id)));
        }
    }

    [Fact]
    public async Task Wave8_ViewInvoice_FourTaxGroups_Qr_AmountInWords_And_SeederMigration()
    {
        var (db, svc, conn) = NewSvc();
        using (conn)
        {
            var (_, _, nntId) = await svc.CreateNntAsync(new Nnt
            {
                Mst = "0101243150", Name = "Công ty Render TT78", Address = "Hà Nội", RegStatus = RegStatus.Registered
            });

            // Invoice with all 4 standard tax groups (KCT, 0%, 5%, 10%) + 8%
            var (_, _, invId) = await svc.CreateInvoiceAsync(new Invoice
            {
                NntId = nntId,
                Symbol = "1C26TAA",
                BuyerName = "Cty Đa Thuế Suất",
                Amount = 10_000_000m,
                VatRate = 10m
            });
            var (okDtl, msgDtl, _) = await svc.SaveInvoiceDetailsTableAsync(invId, new SaveHangHoaInput
            {
                Details = new List<InvoiceDtl>
                {
                    new() { InvoiceDtlType = InvoiceDtlTypes.Goods, SpecName = "DV Không chịu thuế", Qty = 1, UnitPrice = 1_000_000m, VatRateCode = "KCT", VatRate = 0m },
                    new() { InvoiceDtlType = InvoiceDtlTypes.Goods, SpecName = "Hàng xuất khẩu 0%", Qty = 1, UnitPrice = 2_000_000m, VatRateCode = "VAT0", VatRate = 0m },
                    new() { InvoiceDtlType = InvoiceDtlTypes.Goods, SpecName = "Sách giáo khoa 5%", Qty = 1, UnitPrice = 4_000_000m, VatRateCode = "VAT5", VatRate = 5m },
                    new() { InvoiceDtlType = InvoiceDtlTypes.Goods, SpecName = "Dịch vụ giảm VAT 8%", Qty = 1, UnitPrice = 5_000_000m, VatRateCode = "VAT8", VatRate = 8m },
                    new() { InvoiceDtlType = InvoiceDtlTypes.Goods, SpecName = "Thiết bị CNTT 10%", Qty = 1, UnitPrice = 10_000_000m, VatRateCode = "VAT10", VatRate = 10m }
                }
            });
            Assert.True(okDtl, msgDtl);
            await svc.SignInvoiceAsync(invId, DateTime.Today, "SERIAL-RENDER-01", "tester");

            var render = await svc.GetInvoiceRenderAsync(invId);
            Assert.NotNull(render);
            Assert.Equal(1_000_000m, render!.ValGoodsNotTaxable);
            Assert.Equal(2_000_000m, render.ValGoodsNotChargeTax);
            Assert.Equal(4_000_000m, render.ValGoodsVat5);
            Assert.Equal(200_000m, render.ValVat5);
            Assert.Equal(5_000_000m, render.ValGoodsVat8);
            Assert.Equal(400_000m, render.ValVat8);
            Assert.Equal(10_000_000m, render.ValGoodsVat10);
            Assert.Equal(1_000_000m, render.ValVat10);
            Assert.Equal(22_000_000m, render.TotalWithoutTax);
            Assert.Equal(1_600_000m, render.TotalTax);
            Assert.Equal(23_600_000m, render.TotalPayment);
            Assert.False(string.IsNullOrWhiteSpace(render.AmountInWords));
            Assert.StartsWith("data:image/svg+xml;base64,", render.QrDataUri);
            Assert.True(render.Messages.Count >= 2);
        }

        // Verify Seeder.SeedAsync & idempotent SQLite column migration
        var conn2 = new SqliteConnection("DataSource=:memory:");
        conn2.Open();
        using (conn2)
        {
            var opt2 = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn2).Options;
            using var db2 = new AppDbContext(opt2, new TenantContext { OrgId = TenantContext.DefaultOrgId });
            await Seeder.SeedAsync(db2);
            await Seeder.SeedAsync(db2); // second run must be idempotent
            Assert.True(await db2.Invoices.AnyAsync());
        }
    }

    [Fact]
    public async Task Wave8_AuditFixQueue_W7_And_W6_NegativeAndPositive()
    {
        var (db, svc, conn) = NewSvc();
        using (conn)
        {
            db.ServicePackages.Add(new ServicePackage
            {
                PackageCode = "PKG_W8", PackageName = "Gói 500 HĐ W8", InvoiceQuantity = 500, UnitPrice = 1_200_000m, IsActive = true
            });
            await db.SaveChangesAsync();

            var nntTemplate = new Nnt
            {
                Mst = "0101243150", Name = "Cty CreateOld W8", ShortName = "OLDW8", Address = "Hà Nội",
                PresentBy = "Nguyễn An", NntPosition = "GĐ", ProvinceCode = "01", DistrictCode = "0101",
                GovTaxId = "10100", DlCode = "VINATVAN", ContactName = "An", ContactPhone = "0901234567", Email = "an@w8.vn"
            };

            // 1a. Negative CreateOld: IsAgreedTerms == false -> ErridNTVAN.Inos_AccountService_Register
            var (badTerms, errTerms, _) = await svc.CreateOldRegistrationAsync(
                nntTemplate,
                new NetworkRegistration { PackageIds = "PKG_W8", QtyLicense = 1, IsAgreedTerms = false },
                "123456", "123456");
            Assert.False(badTerms);
            Assert.Contains(ErridNTVAN.Inos_AccountService_Register, errTerms);

            // 1b. Negative CreateOld: invalid PackageIds -> ErridNTVAN.OS_Inos_Package_Get
            var (badPkg, errPkg, _) = await svc.CreateOldRegistrationAsync(
                nntTemplate,
                new NetworkRegistration { PackageIds = "NO_SUCH_PKG", QtyLicense = 1, IsAgreedTerms = true, TotalAmount = 999_000m },
                "123456", "123456");
            Assert.False(badPkg);
            Assert.Contains(ErridNTVAN.OS_Inos_Package_Get, errPkg);

            // 1c. Positive CreateOld: persists all 6 fields
            var startDt = new DateTime(2026, 1, 1);
            var endDt = new DateTime(2027, 1, 1);
            var (okOld, msgOld, reg) = await svc.CreateOldRegistrationAsync(
                nntTemplate,
                new NetworkRegistration
                {
                    PackageIds = "PKG_W8", QtyLicense = 1, IsAgreedTerms = true,
                    UserFullName = "Nguyễn Văn An", IsUseCode = false,
                    ContractStartDate = startDt, ContractEndDate = endDt,
                    AgencyTaxCode = "0108889990", PartnerCode = "PARTNER_W8"
                },
                "123456", "123456", "w8tester");
            Assert.True(okOld, msgOld);
            Assert.Equal("Nguyễn Văn An", reg!.UserFullName);
            Assert.False(reg.IsUseCode);
            Assert.Equal(startDt, reg.ContractStartDate);
            Assert.Equal(endDt, reg.ContractEndDate);
            Assert.Equal("0108889990", reg.AgencyTaxCode);
            Assert.Equal("PARTNER_W8", reg.PartnerCode);

            // 3. LoadDistrict: ProvinceCode must exist & FlagActive == "1"
            await svc.CreateProvinceAsync(new MstProvince { ProvinceCode = "01", ProvinceName = "Hà Nội", FlagActive = "1" });
            await svc.CreateProvinceAsync(new MstProvince { ProvinceCode = "02", ProvinceName = "Tỉnh Ngưng", FlagActive = "0" });

            var (badDistMissing, errDistMissing, _) = await svc.CreateDistrictAsync(new MstDistrict
            {
                ProvinceCode = "999", DistrictCode = "99901", DistrictName = "Huyện Ảo"
            });
            Assert.False(badDistMissing);
            Assert.Contains(ErridNTVAN.Mst_Province_CheckDB_ProvinceNotFound, errDistMissing);

            var (badDistInactive, errDistInactive, _) = await svc.CreateDistrictAsync(new MstDistrict
            {
                ProvinceCode = "02", DistrictCode = "0201", DistrictName = "Huyện Ngưng"
            });
            Assert.False(badDistInactive);
            Assert.Contains(ErridNTVAN.Mst_Province_CheckDB_ProvinceNotFound, errDistInactive);

            var (okDist, _, dist) = await svc.CreateDistrictAsync(new MstDistrict
            {
                ProvinceCode = "01", DistrictCode = "0101", DistrictName = "Ba Đình"
            });
            Assert.True(okDist);

            var (badDistUpd, errDistUpd, _) = await svc.UpdateDistrictAsync(dist!.Id, new MstDistrictUpdateInput { ProvinceCode = "02" });
            Assert.False(badDistUpd);
            Assert.Contains(ErridNTVAN.Mst_Province_CheckDB_ProvinceNotFound, errDistUpd);

            // 5. W6 #1 Negative tests for AssignCustomerToInvoiceAsync
            var (badAssignMissingInv, errAssignMissingInv, _) = await svc.AssignCustomerToInvoiceAsync(99999, 1);
            Assert.False(badAssignMissingInv);
            Assert.Contains(ErridNTVAN.Invoice_Invoice_CheckDB_InvoiceNotFound, errAssignMissingInv);

            var nnt = await db.Nnts.FirstAsync(x => x.Mst == "0101243150");
            nnt.RegStatus = RegStatus.Registered;
            await db.SaveChangesAsync();

            var (_, _, draftId) = await svc.CreateInvoiceAsync(new Invoice { NntId = nnt.Id, BuyerName = "Khách ban đầu", Amount = 1_000_000m });
            var (badAssignMissingCus, errAssignMissingCus, _) = await svc.AssignCustomerToInvoiceAsync(draftId, 99999);
            Assert.False(badAssignMissingCus);
            Assert.Contains(ErridNTVAN.Mst_CustomerNNT_CheckDB_CustomerNNTNotFound, errAssignMissingCus);

            await svc.TransmitAsync(draftId);
            var (badAssignAccepted, errAssignAccepted, _) = await svc.AssignCustomerToInvoiceAsync(draftId, 1);
            Assert.False(badAssignAccepted);
            Assert.Contains(ErridNTVAN.Invoice_Invoice_CheckDB_CheckDB_InvoiceStatusNotMatched, errAssignAccepted);
        }
    }

    [Fact]
    public async Task Wave8_ApiV1_CreateOldRegistration_ControllerMapping_And_TxRollback()
    {
        var (db, svc, conn) = NewSvc();
        using (conn)
        {
            db.ServicePackages.Add(new ServicePackage
            {
                PackageCode = "PKG_OLD_CTRL",
                PackageName = "Gói CreateOld Controller",
                InvoiceQuantity = 500,
                UnitPrice = 1_500_000m,
                IsActive = true
            });
            await db.SaveChangesAsync();

            var cfg = new ConfigurationBuilder().Build();
            var ctrl = new ApiV1Controller(
                svc,
                new RedisCache(cfg, NullLogger<RedisCache>.Instance),
                new TenantContext { OrgId = TenantContext.DefaultOrgId });

            CreateStandardRegReq BuildReq(string mst, string paymentCode, bool? isAgreedTerms) => new()
            {
                Mst = mst,
                Name = $"Cty CreateOld {mst}",
                ShortName = $"CO{mst[^4..]}",
                Address = "Hà Nội",
                PresentBy = "Nguyễn Văn A",
                NntPosition = "Giám đốc",
                ProvinceCode = "01",
                DistrictCode = "0101",
                GovTaxId = "10100",
                DlCode = "VINATVAN",
                ContactName = "Nguyễn Văn A",
                ContactPhone = "0901234567",
                Email = $"co{mst}@w8.vn",
                PackageIds = "PKG_OLD_CTRL",
                QtyLicense = 1,
                PaymentCode = paymentCode,
                Password = "Password123!",
                ConfirmPassword = "Password123!",
                IsAgreedTerms = isAgreedTerms,
                UserFullName = "Trần Thị CreateOld",
                IsUseCode = false,
                ContractStartDate = new DateTime(2026, 2, 1),
                ContractEndDate = new DateTime(2027, 2, 1),
                AgencyTaxCode = "0109998887",
                PartnerCode = "PARTNER_CTRL_W8"
            };

            // 1. IsAgreedTerms = false -> 400 ErridNTVAN.Inos_AccountService_Register
            var resFalse = await ctrl.CreateOldRegistration(BuildReq("0101243150", "PAY_OLD_CTRL_0", false));
            var badFalse = Assert.IsType<BadRequestObjectResult>(resFalse);
            Assert.Contains(ErridNTVAN.Inos_AccountService_Register, JsonSerializer.Serialize(badFalse.Value));

            // 2. IsAgreedTerms = null -> must NOT default true -> 400 ErridNTVAN.Inos_AccountService_Register
            var resNull = await ctrl.CreateOldRegistration(BuildReq("0101243150", "PAY_OLD_CTRL_N", null));
            var badNull = Assert.IsType<BadRequestObjectResult>(resNull);
            Assert.Contains(ErridNTVAN.Inos_AccountService_Register, JsonSerializer.Serialize(badNull.Value));

            // 3. IsAgreedTerms = true + 6 columns -> 200 OK & read back all 6 columns in DTO
            var resOk = await ctrl.CreateOldRegistration(BuildReq("0101243150", "PAY_OLD_CTRL_1", true));
            var okObj = Assert.IsType<OkObjectResult>(resOk);
            using var okDoc = JsonDocument.Parse(JsonSerializer.Serialize(okObj.Value));
            var regDto = okDoc.RootElement.GetProperty("registration");
            Assert.True(regDto.GetProperty("IsAgreedTerms").GetBoolean());
            Assert.Equal("Trần Thị CreateOld", regDto.GetProperty("UserFullName").GetString());
            Assert.False(regDto.GetProperty("IsUseCode").GetBoolean());
            Assert.Equal(new DateTime(2026, 2, 1), regDto.GetProperty("ContractStartDate").GetDateTime());
            Assert.Equal(new DateTime(2027, 2, 1), regDto.GetProperty("ContractEndDate").GetDateTime());
            Assert.Equal("0109998887", regDto.GetProperty("AgencyTaxCode").GetString());
            Assert.Equal("PARTNER_CTRL_W8", regDto.GetProperty("PartnerCode").GetString());

            // Read back via ListCreateOld endpoint
            var listRes = Assert.IsType<OkObjectResult>(await ctrl.ListCreateOld("0101243150"));
            using var listDoc = JsonDocument.Parse(JsonSerializer.Serialize(listRes.Value));
            var listed = listDoc.RootElement.EnumerateArray().Single();
            Assert.Equal("Trần Thị CreateOld", listed.GetProperty("UserFullName").GetString());
            Assert.False(listed.GetProperty("IsUseCode").GetBoolean());
            Assert.Equal("0109998887", listed.GetProperty("AgencyTaxCode").GetString());
            Assert.Equal("PARTNER_CTRL_W8", listed.GetProperty("PartnerCode").GetString());

            // 4. Duplicate PaymentCode triggers tx rollback & ChangeTracker.Clear() -> no orphan Nnt or Org
            int nntBefore = await db.Nnts.CountAsync();
            int orgBefore = await db.Orgs.CountAsync();
            var resDupPay = await ctrl.CreateOldRegistration(BuildReq("0101243150-001", "PAY_OLD_CTRL_1", true));
            Assert.IsType<BadRequestObjectResult>(resDupPay);
            Assert.Equal(nntBefore, await db.Nnts.CountAsync());
            Assert.Equal(orgBefore, await db.Orgs.CountAsync());
            Assert.False(await db.Nnts.AnyAsync(n => n.Mst == "0101243150-001"));
            Assert.Empty(db.ChangeTracker.Entries());
        }
    }
}
