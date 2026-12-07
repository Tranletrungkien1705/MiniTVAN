using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Models;
using MiniTVAN.Services;
using Xunit;

namespace MiniTVAN.Tests;

/// <summary>Unit tests Wave 7 (12 màn Invoice_Invoice, Invoice_TempInvoice, Register, Dashboard, License).</summary>
public class Wave7Tests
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
    public async Task Wave7_LoadProvince_And_LoadDistrict_Behavior()
    {
        var (_, svc, conn) = NewSvc();
        using (conn)
        {
            // Negative: create province without code -> ErridNTVAN
            var (badProv, errProv, _) = await svc.CreateProvinceAsync(new MstProvince { ProvinceCode = "", ProvinceName = "Thiếu mã" });
            Assert.False(badProv);
            Assert.Contains(ErridNTVAN.Mst_Province_Create_InvalidProvinceCode, errProv);

            var (okP, _, prov) = await svc.CreateProvinceAsync(new MstProvince { ProvinceCode = "99", ProvinceName = "Tỉnh Bắc Ninh" });
            Assert.True(okP);

            // Partial PUT updates only ProvinceName without wiping FlagActive
            var (okUpdP, _, updP) = await svc.UpdateProvinceAsync(prov!.Id, new MstProvinceUpdateInput { ProvinceName = "Bắc Ninh Mới" });
            Assert.True(okUpdP);
            Assert.Equal("Bắc Ninh Mới", updP!.ProvinceName);
            Assert.Equal("1", updP.FlagActive);

            // LoadDistrict rule 1:1 -> returns [] when provinceCode empty
            var (okD, _, dist) = await svc.CreateDistrictAsync(new MstDistrict { ProvinceCode = "99", DistrictCode = "9901", DistrictName = "TP Bắc Ninh" });
            Assert.True(okD);
            Assert.Empty(await svc.DistrictsAsync(null));
            Assert.Empty(await svc.DistrictsAsync("   "));

            var list = await svc.DistrictsAsync("99");
            Assert.Single(list);
            Assert.Equal("TP Bắc Ninh", list[0].DistrictName);

            // Partial PUT on district preserves ProvinceCode & DistrictCode
            var (okUpdD, _, updD) = await svc.UpdateDistrictAsync(dist!.Id, new MstDistrictUpdateInput { DistrictName = "TP Bắc Ninh (Mới)" });
            Assert.True(okUpdD);
            Assert.Equal("99", updD!.ProvinceCode);
            Assert.Equal("TP Bắc Ninh (Mới)", updD.DistrictName);
        }
    }

    [Fact]
    public async Task Wave7_LoadInvoiceType_LoadMauHD_And_LoadInvoice()
    {
        var (db, svc, conn) = NewSvc();
        using (conn)
        {
            var (_, _, nntId) = await svc.CreateNntAsync(new Nnt { Mst = "0101243150", Name = "Cty Wave 7", RegStatus = RegStatus.Registered });
            var (okT, _, _) = await svc.CreateInvoiceTypeAsync(new MstInvoiceType
            {
                InvoiceType = "01GTKT", InvoiceTypeName = "Hóa đơn GTGT", TtType = "TT78", FlagActive = "1"
            });
            Assert.True(okT);

            // Empty ttType returns [] in InvoiceTypesAsync
            Assert.Empty(await svc.InvoiceTypesAsync(""));
            var byTt = await svc.InvoiceTypesAsync("TT78");
            Assert.Single(byTt);

            // TempInvoiceGroup + TempInvoice for LoadMauHD
            db.InvoiceTempGroups.Add(new InvoiceTempGroup
            {
                InvoiceTGroupCode = "GRP_1VAT_W7", InvoiceTGroupName = "Nhóm 1VAT W7", VatType = "1VAT", SpecPrdType = "SPEC", TtType = "TT78", FlagActive = "1"
            });
            db.TempInvoices.Add(new TempInvoice
            {
                TInvoiceCode = "TEMP_W7_01", TInvoiceName = "Mẫu W7 1VAT", InvoiceType = "01GTKT",
                FormNo = "1", Symbol = "1C26TAA", InvoiceTGroupCode = "GRP_1VAT_W7", NntId = nntId, Mst = "0101243150",
                Status = "ISSUED", StartInvoiceNo = 1, EndInvoiceNo = 100, QtyRemain = 100
            });
            await db.SaveChangesAsync();

            var mauList = await svc.LoadMauHdAsync("01GTKT", null, "0101243150");
            Assert.Single(mauList);
            Assert.Equal("1VAT", mauList[0].VatType);
            Assert.Equal("SPEC", mauList[0].SpecPrdType);
            Assert.Equal(100, mauList[0].QtyRemain);

            // Create invoice tied to TEMP_W7_01 and query via LoadInvoice
            var (okInv, _, inv) = await svc.Create1VatInvoiceAsync(new Create1VatInvoiceInput
            {
                Mst = "0101243150", TInvoiceCode = "TEMP_W7_01", BuyerName = "Khách 1VAT", VatRateCode = "VAT8",
                Details = new List<InvoiceDtl>
                {
                    new() { SpecName = "Phần mềm Q-Invoice", Qty = 2, UnitPrice = 1_000_000m }
                }
            });
            Assert.True(okInv);
            Assert.Equal(2_000_000m, inv!.ValGoodsVat8);
            Assert.Equal(160_000m, inv.ValVat8);
            Assert.Equal(2_160_000m, inv.Total);

            var byTemp = await svc.LoadInvoicesByTempCodeAsync("TEMP_W7_01");
            Assert.Single(byTemp);
            Assert.Equal(inv.InvoiceCode, byTemp[0].InvoiceCode);
        }
    }

    [Fact]
    public async Task Wave7_LoadProductID_ExactFilter_And_PartialUpdate()
    {
        var (_, svc, conn) = NewSvc();
        using (conn)
        {
            var (bad, err, _) = await svc.CreateProductIdAsync(new PrdProductId { ProductId = "" });
            Assert.False(bad);
            Assert.Contains(ErridNTVAN.Prd_ProductID_Create_InvalidProductID, err);

            var (ok, _, prd) = await svc.CreateProductIdAsync(new PrdProductId
            {
                ProductId = "SN-9001", SpecCode = "SP-TOKEN", MsSpecName = "USB Token CA", LotNo = "LOT26", WarrantyDuration = 24
            });
            Assert.True(ok);

            // Exact SpecCode filter: prefix must return empty
            Assert.Empty(await svc.ProductIdsAsync(specCode: "SP-TOK"));
            Assert.Single(await svc.ProductIdsAsync(specCode: "SP-TOKEN"));

            // Partial PUT updates Buyer without clearing LotNo or MsSpecName
            var (okUpd, _, upd) = await svc.UpdateProductIdAsync(prd!.Id, new PrdProductIdUpdateInput
            {
                Buyer = "Cty Khách Mua", ProductIdStatus = "SOLD"
            });
            Assert.True(okUpd);
            Assert.Equal("LOT26", upd!.LotNo);
            Assert.Equal("USB Token CA", upd.MsSpecName);
            Assert.Equal("SOLD", upd.ProductIdStatus);
        }
    }

    [Fact]
    public async Task Wave7_CreateOld_FormInfoSimple_And_GenerateQRCode()
    {
        var (db, svc, conn) = NewSvc();
        using (conn)
        {
            // Seed package
            db.ServicePackages.Add(new ServicePackage
            {
                PackageCode = "PKG_W7", PackageName = "Gói 500 HĐ", InvoiceQuantity = 500, UnitPrice = 1_500_000m, IsActive = true
            });
            await db.SaveChangesAsync();

            // Negative: password mismatch in CreateOld
            var (badOld, errOld, _) = await svc.CreateOldRegistrationAsync(
                new Nnt { Mst = "0101243150", Name = "Cty Old", ShortName = "OLDCO", Address = "Số 1 Hà Nội", PresentBy = "Nguyễn Văn An", NntPosition = "Giám đốc", ProvinceCode = "01", DistrictCode = "0101", GovTaxId = "10100", DlCode = "VINATVAN", ContactName = "A", ContactPhone = "0901234567", Email = "a@b.vn" },
                new NetworkRegistration { PackageIds = "PKG_W7", QtyLicense = 1, IsAgreedTerms = true },
                "123456", "654321");
            Assert.False(badOld);
            Assert.NotEmpty(errOld);

            // Positive CreateOld
            var (okOld, msgOld, reg) = await svc.CreateOldRegistrationAsync(
                new Nnt { Mst = "0101243150", Name = "Cty Old", ShortName = "OLDCO", Address = "Số 1 Hà Nội", PresentBy = "Nguyễn Văn An", NntPosition = "Giám đốc", ProvinceCode = "01", DistrictCode = "0101", GovTaxId = "10100", DlCode = "VINATVAN", ContactName = "A", ContactPhone = "0901234567", Email = "a@b.vn" },
                new NetworkRegistration { PackageIds = "PKG_W7", QtyLicense = 2, IsAgreedTerms = true, DiscountAmount = 100_000m },
                "123456", "123456", "tester");
            Assert.True(okOld, msgOld);
            Assert.Equal(3_000_000m, reg!.TotalAmount);
            Assert.Equal(2_900_000m, reg.TotalAmountActual);

            // FormInfoSimple preserves CaNumber & PresentBy
            var nnt = await db.Nnts.FirstAsync(x => x.Mst == "0101243150");
            nnt.CaNumber = "CA-KEEP-W7";
            await db.SaveChangesAsync();

            var (okSimple, _, updatedNnt) = await svc.SaveFormInfoSimpleAsync(nnt.Id, new FormInfoSimpleInput
            {
                Mst = "0101243150", NntFullName = "Cty Old Updated", ShortName = "OLDUP",
                NntAddress = "Số 10 Cầu Giấy", ProvinceCode = "01", DistrictCode = "0101", GovTaxId = "10100"
            });
            Assert.True(okSimple);
            Assert.Equal("CA-KEEP-W7", updatedNnt!.CaNumber);
            Assert.Equal("0101", updatedNnt.DistrictCode);

            // GenerateQRCode pure C# SVG data URI
            var qr = svc.GenerateQrSvgDataUri("https://tracuuhoadon.qinvoice.vn/?code=W7TEST");
            Assert.StartsWith("data:image/svg+xml;base64,", qr);
        }
    }

    [Fact]
    public async Task Wave7_DashboardLicense_And_LoadProductOfPromotion()
    {
        var (db, svc, conn) = NewSvc();
        using (conn)
        {
            await svc.CreateNntAsync(new Nnt { Mst = "0101243150", Name = "Cty Dashboard W7", RegStatus = RegStatus.Registered });
            db.InvoiceLicenses.Add(new InvoiceLicense
            {
                Mst = "0101243150", NetworkId = "NET-W7", TotalQty = 500, TotalQtyIssued = 500, TotalQtyUsed = 120, QtyRemain = 380, FlagActive = "1"
            });
            await db.SaveChangesAsync();

            var dash = await svc.GetDashboardLicenseAsync("0101243150");
            Assert.Equal(500, dash.TotalPurchased);
            Assert.Equal(120, dash.TotalUsed);
            Assert.Equal(380, dash.TotalRemain);

            var (badInc, errInc, _) = await svc.IncreaseLicenseQtyAsync("0101243150", 0);
            Assert.False(badInc);
            Assert.Contains(ErridNTVAN.Invoice_license_IncreaseQtyX_InvalidQty, errInc);

            var (okInc, _, lic) = await svc.IncreaseLicenseQtyAsync("0101243150", 200);
            Assert.True(okInc);
            Assert.Equal(700, lic!.TotalQty);
            Assert.Equal(500, lic.TotalQtyIssued);
            Assert.Equal(380, lic.QtyRemain);
            var dashAfter = await svc.GetDashboardLicenseAsync("0101243150");
            Assert.Equal(200, dashAfter.TotalUnissued);

            // Promotion create & apply (including voucher negative test)
            var (okPrm, _, prm) = await svc.CreatePromotionAsync(new PrmPromotion
            {
                PrmCode = "KM_W7", PrmMainType = "ORDER", PrmPrdType = "VOUCHER", PrmName = "Voucher Giảm 100k",
                BudgetVal = 500_000m,
                Items = new List<PrmPromotionPrm> { new() { ValOrdDc = 100_000m } },
                Specs = new List<PrmPromotionPrmSpec> { new() { RefCode = "VOUCHER-W7", RefType = "VOUCHERISSUE", URefName = "Voucher W7" } }
            });
            Assert.True(okPrm);

            var (badVoucher, _, _) = await svc.ApplyPromotionAsync(new PromotionApplyInput
            {
                PrmCodeSys = prm!.PrmCodeSys, OrderAmount = 1_000_000m, VoucherCode = "WRONG-CODE"
            });
            Assert.False(badVoucher);

            var (okApply, _, applyRes) = await svc.ApplyPromotionAsync(new PromotionApplyInput
            {
                PrmCodeSys = prm.PrmCodeSys, OrderAmount = 1_000_000m, VoucherCode = "VOUCHER-W7"
            });
            Assert.True(okApply);
            Assert.Equal(100_000m, applyRes!.DiscountAmount);
            Assert.Equal(900_000m, applyRes.FinalAmount);
        }
    }
}
