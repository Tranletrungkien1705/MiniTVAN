using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Models;
using MiniTVAN.Services;
using Xunit;

namespace MiniTVAN.Tests;

/// <summary>Unit tests Wave 6 (12 màn Invoice_* / Register / DMS_Invoice).</summary>
public class Wave6Tests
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
    public async Task Wave6_SearchCustomer_AssignsBuyerToDraftInvoice()
    {
        var (db, svc, conn) = NewSvc();
        using (conn)
        {
            var (_, _, nntId) = await svc.CreateNntAsync(new Nnt { Mst = "0101243150", Name = "Cty Bán W6" });
            var (_, _, cus) = await svc.CreateCustomerNntAsync(new CustomerNnt
            {
                Mst = "0101243150", CustomerNntCode = "KH601", CustomerMst = "0312345673",
                CustomerNntName = "Cty Khách Hàng W6", CustomerNntAddress = "Hà Nội",
                ContactName = "Anh Minh", ContactEmail = "minh@w6.vn", AccNo = "99887766", BankName = "VCB"
            });
            var (_, _, invId) = await svc.CreateInvoiceAsync(new Invoice
            {
                NntId = nntId, Symbol = "1C26TAA", No = "00000101", BuyerName = "Tạm", Amount = 1_000_000m, VatRate = 10m
            });

            var (ok, _, assigned) = await svc.AssignCustomerToInvoiceAsync(invId, cus!.Id, "kien");
            Assert.True(ok);
            Assert.Equal("KH601", assigned!.CustomerNntCode);
            Assert.Equal("Cty Khách Hàng W6", assigned.BuyerName);
            Assert.Equal("99887766", assigned.CustomerNntAccNo);
            Assert.Equal("0312345673", assigned.BuyerMst);
        }
    }

    [Fact]
    public async Task Wave6_LoadTableHangHoa_And_CKTM_SavesTotalsAndPartialPatch()
    {
        var (db, svc, conn) = NewSvc();
        using (conn)
        {
            var (_, _, nntId) = await svc.CreateNntAsync(new Nnt { Mst = "0101243150", Name = "Cty HH" });
            var (_, _, invId) = await svc.CreateInvoiceAsync(new Invoice
            {
                NntId = nntId, Symbol = "1C26TAA", No = "00000102", BuyerName = "Khách A", Amount = 1_000_000m, VatRate = 10m
            });

            var (okSave, _, inv) = await svc.SaveInvoiceDetailsTableAsync(invId, new SaveHangHoaInput
            {
                FlagCktm = false,
                Details = new List<InvoiceDtl>
                {
                    new() { SpecCode = "SP1", SpecName = "Máy chủ W6", UnitName = "Bộ", Qty = 2, UnitPrice = 5_000_000m, VatRateCode = "VAT10" },
                    new() { InvoiceDtlType = InvoiceDtlTypes.Fees, SpecName = "Phí vận chuyển", Qty = 1, UnitPrice = 200_000m, VatRateCode = "KCT" }
                }
            });
            Assert.True(okSave);
            Assert.Equal(10_000_000m, inv!.Amount);
            Assert.Equal(1_000_000m, inv.ValVat10);
            Assert.Equal(200_000m, inv.TotalValFees);
            Assert.Equal(11_200_000m, inv.TotalValPmt);

            // Partial patch trên dòng 1 chỉ đổi UnitName -> giữ nguyên SpecCode & UnitPrice
            var firstDtl = inv.Details.First();
            var (okPatch, _, patched) = await svc.UpdateInvoiceDetailPartialAsync(firstDtl.Id, new InvoiceDtlPatchInput { UnitName = "Chiếc" });
            Assert.True(okPatch);
            Assert.Equal("SP1", patched!.SpecCode);
            Assert.Equal(5_000_000m, patched.UnitPrice);
            Assert.Equal("Chiếc", patched.UnitName);

            // CKTM guard thiếu DeclareNo -> lỗi
            var (badCktm, errCktm, _) = await svc.SaveInvoiceDetailsTableAsync(invId, new SaveHangHoaInput
            {
                FlagCktm = true,
                Details = new List<InvoiceDtl> { new() { InvoiceDtlType = InvoiceDtlTypes.Discount, SpecName = "CK Q4", Qty = 1, UnitPrice = 1_000_000m, VatRateCode = "VAT10" } }
            });
            Assert.False(badCktm);
            Assert.Contains(ErridNTVAN.Invoice_Invoice_SaveX_InvalidFlagCKTM, errCktm);
        }
    }

    [Fact]
    public async Task Wave6_LoadTableImportExcel_ImportsAndAllocatesInvoices()
    {
        var (db, svc, conn) = NewSvc();
        using (conn)
        {
            await svc.CreateNntAsync(new Nnt { Mst = "0101243150", Name = "Cty Excel", RegStatus = RegStatus.Registered });
            var (okImp, _, rows) = await svc.ImportExcelRowsAsync(new List<InvoiceImportRow>
            {
                new() { InvoiceCode = "IMPW6_01", CustomerNntName = "Cty Mua Excel", SpecName = "Gói TVAN", Qty = 2, UnitPrice = 1_000_000m, VatRateCode = "VAT10" },
                new() { InvoiceCode = "IMPW6_ERR", CustomerNntName = "", SpecName = "Thiếu KH" }
            }, "BATCH-W6");
            Assert.True(okImp);
            Assert.Equal(2, rows.Count);
            Assert.Equal("ERROR", rows[1].InvoiceStatus);

            var (okCount, failCount, _, processed) = await svc.SaveImportedInvoicesAsync(rows.Select(r => r.Id).ToList(), allocateNoAndIssue: true);
            Assert.Equal(1, okCount);
            Assert.Equal(1, failCount);
            var issuedRow = processed.First(r => r.InvoiceCode == "IMPW6_01");
            Assert.Equal("ISSUED", issuedRow.InvoiceStatus);
            Assert.NotNull(issuedRow.CreatedInvoiceId);
            Assert.False(string.IsNullOrWhiteSpace(issuedRow.InvoiceNo));
        }
    }

    [Fact]
    public async Task Wave6_TempGroup_And_LoadInvoiceTypeByTTType_CreatesTempInvoice()
    {
        var (db, svc, conn) = NewSvc();
        using (conn)
        {
            await svc.CreateNntAsync(new Nnt { Mst = "0101243150", Name = "Cty Mẫu W6" });
            db.MstInvoiceNntTypes.Add(new MstInvoiceNntType { InvoiceNntTypeCode = "T", Desc = "HĐĐT DN", TtType = "TT78", FlagActive = "1" });
            await db.SaveChangesAsync();

            var (okGrp, _, grp) = await svc.CreateInvoiceTempGroupAsync(new InvoiceTempGroup
            {
                InvoiceTGroupCode = "GRP_W6_1VAT", InvoiceTGroupName = "Nhóm 1VAT W6", VatType = "1VAT", TtType = "TT78"
            });
            Assert.True(okGrp);

            // Partial PUT chỉ đổi FlagActive -> giữ nguyên InvoiceTGroupName & VatType
            var (okUpd, _, upd) = await svc.UpdateInvoiceTempGroupAsync(grp!.Id, new InvoiceTempGroupUpdateInput { FlagActive = "0" });
            Assert.True(okUpd);
            Assert.Equal("Nhóm 1VAT W6", upd!.InvoiceTGroupName);
            Assert.Equal("1VAT", upd.VatType);
            Assert.Equal("0", upd.FlagActive);

            // TT78 KTTC phải đúng 2 ký tự
            var (badKttc, errKttc, _) = await svc.CreateTempInvoiceFromTtTypeAsync(new TempInvoiceFromTtTypeInput
            {
                TtType = "TT78", InvoiceNntTypeCode = "T", Kttc = "A", TInvoiceName = "Mẫu lỗi"
            });
            Assert.False(badKttc);
            Assert.Contains(ErridNTVAN.Invoice_TempInvoice_CheckFormatSign, errKttc);

            var (okTemp, _, temp) = await svc.CreateTempInvoiceFromTtTypeAsync(new TempInvoiceFromTtTypeInput
            {
                Mst = "0101243150", TtType = "TT78", InvoiceNntTypeCode = "T", Kttc = "wa", TInvoiceName = "Mẫu TT78 W6"
            });
            Assert.True(okTemp);
            Assert.EndsWith("TWA", temp!.Symbol);

            var byType = await svc.TempInvoicesByTypeAsync("01GTKT", "DRAFT", "0101243150");
            Assert.Single(byType);
        }
    }

    [Fact]
    public async Task Wave6_FormInfoFull_And_RenderMultiPage_WorkEndToEnd()
    {
        var (db, svc, conn) = NewSvc();
        using (conn)
        {
            var (_, _, nntId) = await svc.CreateNntAsync(new Nnt { Mst = "0101243150", Name = "Cty Cũ", CaNumber = "CA-KEEP-123" });

            var (okForm, _, nnt) = await svc.SaveFormInfoFullAsync(nntId, new FormInfoFullInput
            {
                Mst = "0101243150", NntFullName = "Cty Đầy Đủ W6", ShortName = "W6CO",
                PresentBy = "Nguyễn Văn An", NntPosition = "Giám đốc",
                NntAddress = "Số 1 Đại Cồ Việt", ProvinceCode = "01", DistrictCode = "0101", GovTaxId = "10100",
                ContactName = "Chị Bình", ContactPhone = "0909123456", ContactEmail = "binh@w6.vn"
            });
            Assert.True(okForm);
            Assert.Equal("CA-KEEP-123", nnt!.CaNumber); // Không wipe cột ngoài FormInfoFull
            Assert.Equal("W6CO", nnt.ShortName);

            // MultiPage render 15 dòng với pageSize = 10 -> 2 trang
            var details = Enumerable.Range(1, 15).Select(i => new InvoiceDtl
            {
                SpecName = $"Hàng hóa #{i}", UnitName = "Cái", Qty = 1, UnitPrice = 100_000m, VatRateCode = "VAT10"
            }).ToList();
            var (_, _, invId) = await svc.CreateInvoiceAsync(new Invoice
            {
                NntId = nntId, Symbol = "1C26TAA", No = "00000105", BuyerName = "Khách MultiPage", FormNo = "1", Amount = 1_500_000m
            });
            var (okDtl, dtlMsg, inv) = await svc.SaveInvoiceDetailsTableAsync(invId, new SaveHangHoaInput { Details = details });
            Assert.True(okDtl, dtlMsg);

            var p1 = await svc.GetInvoiceRenderAsync(inv!.Id, null, pageSize: 10, page: 1);
            var p2 = await svc.GetInvoiceRenderAsync(inv.Id, null, pageSize: 10, page: 2);
            Assert.Equal(2, p1!.TotalPages);
            Assert.Equal(10, p1.PageDetails.Count);
            Assert.Equal(5, p2!.PageDetails.Count);
            Assert.False(string.IsNullOrWhiteSpace(p2.AmountInWords));
        }
    }

    [Fact]
    public async Task Wave6_DmsScripts_FullSignWorkflow()
    {
        var (db, svc, conn) = NewSvc();
        using (conn)
        {
            await svc.CreateNntAsync(new Nnt
            {
                Mst = "0101243150", Name = "Cty DMS W6", RegStatus = RegStatus.Registered, CaNumber = "SERIAL-W6-999"
            });
            var (_, _, dms) = await svc.CreateDmsInvoiceAsync(new DmsInvoice
            {
                RefId = "DMS-W6-001", TransactionId = "TXW6001", TaxCode = "0101243150",
                BuyerName = "Khách DMS", TotalAmountWithoutVat = 2_000_000m, VatRate = 10m
            });

            var (okCert, _, cert) = await svc.DmsCheckCertificateInfoAsync("0101243150");
            Assert.True(okCert);
            Assert.Equal("SERIAL-W6-999", cert!.SerialNumber);

            var (okCr, _, signData) = await svc.DmsCreateInvoiceForSignAsync(dms!.Id, cert.SerialNumber);
            Assert.True(okCr);
            Assert.StartsWith("TD200_", signData!.MaTDiep);
            Assert.False(string.IsNullOrWhiteSpace(signData.FileBase64));

            var (okSave, _, log) = await svc.DmsSaveSignedDocumentAndSendMailAsync(new DmsSaveSignedDocInput
            {
                DmsInvoiceId = dms.Id, SerialNumberCa = cert.SerialNumber, EmailSend = "khach@dms.vn", SendTct = true
            });
            Assert.True(okSave);
            Assert.Equal("FINISH", log!.SignStatus);

            var (okMulti, _, multiLogs) = await svc.DmsUpdateMultiSignStatusAsync(new List<DmsMultiSignItemInput>
            {
                new() { DmsInvoiceId = dms.Id, SignStatus = "FINISH" }
            }, "1");
            Assert.True(okMulti);
            Assert.Single(multiLogs);

            // Exact lookup log
            Assert.Empty(await svc.DmsSignLogsAsync(osDmsRefNo: "DMS-W6-"));
            Assert.NotEmpty(await svc.DmsSignLogsAsync(osDmsRefNo: "DMS-W6-001"));
        }
    }

    [Fact]
    public async Task Wave6_AuditFixes_DeleteRecalc_VatRateCode_ImportGroup_FormInfoFull_And_DmsGuards()
    {
        var (db, svc, conn) = NewSvc();
        using (conn)
        {
            var (_, _, nntId) = await svc.CreateNntAsync(new Nnt
            {
                Mst = "0101243150", Name = "Cty Audit Fix W6", RegStatus = RegStatus.Registered, CaNumber = "SERIAL-AF6"
            });

            // Fix 2+3: DeleteInvoiceDetailAsync recalcs parent invoice totals & UpdateInvoiceDetailPartialAsync maps VatRateCode -> VatRate
            var (_, _, invId) = await svc.CreateInvoiceAsync(new Invoice
            {
                NntId = nntId, Symbol = "1C26TAA", No = "00000888", BuyerName = "Khách Fix", FormNo = "1", Amount = 1_500_000m
            });
            var (okSave, _, savedInv) = await svc.SaveInvoiceDetailsTableAsync(invId, new SaveHangHoaInput
            {
                Details = new List<InvoiceDtl>
                {
                    new() { SpecName = "SP A", Qty = 1, UnitPrice = 1_000_000m, VatRateCode = "VAT10" },
                    new() { SpecName = "SP B", Qty = 1, UnitPrice = 500_000m, VatRateCode = "VAT10" }
                }
            });
            Assert.True(okSave);
            Assert.Equal(2, savedInv!.Details.Count);
            Assert.Equal(1_650_000m, savedInv.Total);

            var secondDetailId = savedInv.Details.OrderBy(d => d.Idx).Last().Id;
            var (okUpd, _, updDtl) = await svc.UpdateInvoiceDetailPartialAsync(secondDetailId, new InvoiceDtlPatchInput
            {
                VatRateCode = "VAT8"
            });
            Assert.True(okUpd);
            Assert.Equal(8m, updDtl!.VatRate);

            var (okDel, _) = await svc.DeleteInvoiceDetailAsync(secondDetailId);
            Assert.True(okDel);
            var afterDel = await svc.GetInvoiceAsync(invId);
            Assert.Equal(1_100_000m, afterDel!.Total);
            Assert.Equal(1_000_000m, afterDel.ValGoodsVat10);

            // Fix 4: ImportExcel 13 new columns + grouping multiple rows sharing InvoiceCode into 1 multi-detail invoice
            var (okImp, _, impRows) = await svc.ImportExcelRowsAsync(new List<InvoiceImportRow>
            {
                new()
                {
                    InvoiceCode = "GRP_MULTI_01", CustomerNntName = "Cty Mua Gom", SpecName = "Dòng 1", Qty = 1, UnitPrice = 200_000m,
                    VatRateCode = "VAT10", InvoiceCf6 = "CF6-A", InventoryCode = "INV-01", InvoiceDcf1 = "DCF1-A", RemarkDtl = "Note1"
                },
                new()
                {
                    InvoiceCode = "GRP_MULTI_01", CustomerNntName = "Cty Mua Gom", SpecName = "Dòng 2", Qty = 2, UnitPrice = 100_000m,
                    VatRateCode = "VAT8", InvoiceCf10 = "CF10-B", InvoiceDcf5 = "DCF5-B"
                }
            }, "BATCH-AF6");
            Assert.True(okImp);
            Assert.Equal("CF6-A", impRows[0].InvoiceCf6);
            Assert.Equal("CF10-B", impRows[1].InvoiceCf10);

            var (okGroupCount, failGroupCount, _, _) = await svc.SaveImportedInvoicesAsync(impRows.Select(r => r.Id).ToList(), allocateNoAndIssue: false);
            Assert.Equal(2, okGroupCount);
            Assert.Equal(0, failGroupCount);
            var groupedInvoices = await db.Invoices.AsNoTracking().Include(i => i.Details).Where(i => i.BuyerName == "Cty Mua Gom").ToListAsync();
            Assert.Single(groupedInvoices);
            Assert.Equal(2, groupedInvoices[0].Details.Count);

            // Fix 5: KTTC must match [A-Z]{2} & InvoiceNntTypeCode must exist in MstInvoiceNntTypes
            db.MstInvoiceNntTypes.Add(new MstInvoiceNntType { InvoiceNntTypeCode = "T", Desc = "DN", TtType = "TT78", FlagActive = "1" });
            await db.SaveChangesAsync();
            var (badKttcRegex, errRegex, _) = await svc.CreateTempInvoiceFromTtTypeAsync(new TempInvoiceFromTtTypeInput
            {
                TtType = "TT78", InvoiceNntTypeCode = "T", Kttc = "12", TInvoiceName = "Lỗi KTTC số"
            });
            Assert.False(badKttcRegex);
            Assert.Contains(ErridNTVAN.Invoice_TempInvoice_CheckFormatSign, errRegex);

            // Fix 6: FormInfoFull mandatory ProvinceCode / DistrictCode / GovTaxId
            var (badForm, errForm, _) = await svc.SaveFormInfoFullAsync(nntId, new FormInfoFullInput
            {
                Mst = "0101243150", NntFullName = "Cty Thiếu Địa Bàn", ShortName = "SHORT", PresentBy = "A", NntPosition = "GĐ", NntAddress = "HN",
                ProvinceCode = "", DistrictCode = "", GovTaxId = ""
            });
            Assert.False(badForm);
            Assert.Contains(ErridNTVAN.Mst_Province_CheckDB_ProvinceNotFound, errForm);

            // Fix 7 & 8: DMS 60-day signing guard & MultiSignCode=="2" draft invoice rollback
            var (_, _, dms) = await svc.CreateDmsInvoiceAsync(new DmsInvoice
            {
                RefId = "DMS-AF-60D", TransactionId = "TXAF60", TaxCode = "0101243150",
                BuyerName = "Khách DMS Rollback", TotalAmountWithoutVat = 500_000m, VatRate = 10m
            });
            var (okCr, _, signData) = await svc.DmsCreateInvoiceForSignAsync(dms!.Id, "SERIAL-AF6");
            Assert.True(okCr);

            var (badDate, errDate, _) = await svc.DmsSaveSignedDocumentAndSendMailAsync(new DmsSaveSignedDocInput
            {
                DmsInvoiceId = dms.Id, SerialNumberCa = "SERIAL-AF6", SignedDate = DateTime.UtcNow.AddDays(-75)
            });
            Assert.False(badDate);
            Assert.Contains(ErridNTVAN.Invoice_Invoice_Approved_InvalidSignedDate, errDate);

            var linkedId = signData!.InvoiceId;
            Assert.True(linkedId > 0);
            var (okCancelMulti, _, _) = await svc.DmsUpdateMultiSignStatusAsync(new List<DmsMultiSignItemInput>
            {
                new() { DmsInvoiceId = dms.Id, SignStatus = "FAILED", DetailErr = "User cancelled" }
            }, "2");
            Assert.True(okCancelMulti);
            var rolledBackInv = await db.Invoices.IgnoreQueryFilters().FirstOrDefaultAsync(i => i.Id == linkedId);
            Assert.Null(rolledBackInv);
        }
    }
}
