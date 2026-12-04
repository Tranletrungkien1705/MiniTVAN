using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Models;
using MiniTVAN.Services;
using Xunit;

namespace MiniTVAN.Tests;

/// <summary>Test T-VAN: đăng ký NNT, truyền HĐ (NNT chưa ĐK bị chặn), TCT chấp nhận cấp mã / từ chối, hủy, tra cứu.</summary>
public class TvanServiceTests
{
    private static (AppDbContext db, ITvanService svc, SqliteConnection conn) NewSvc()
    {
        var conn = new SqliteConnection("DataSource=:memory:"); conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        db.Database.EnsureCreated();
        return (db, new TvanService(db), conn);
    }

    private static async Task<(int nntId, int invId)> Setup(ITvanService svc, bool register = true, string buyer = "Cty Mua", decimal amount = 10_000_000)
    {
        var (_, _, nntId) = await svc.CreateNntAsync(new Nnt { Mst = "0101243150", Name = "Cty Bán" });
        if (register) await svc.RegisterNntAsync(nntId);
        var (_, _, invId) = await svc.CreateInvoiceAsync(new Invoice { NntId = nntId, Symbol = "1C26TAA", BuyerName = buyer, Amount = amount });
        return (nntId, invId);
    }

    [Fact]
    public async Task Register_SetsRegistered()
    {
        var (db, svc, conn) = NewSvc(); using (conn)
        {
            var (_, _, nntId) = await svc.CreateNntAsync(new Nnt { Mst = "0101243150", Name = "X" });
            await svc.RegisterNntAsync(nntId);
            Assert.Equal(RegStatus.Registered, (await svc.GetNntAsync(nntId))!.RegStatus);
        }
    }

    [Fact]
    public async Task Transmit_UnregisteredNnt_Blocked()
    {
        var (db, svc, conn) = NewSvc(); using (conn)
        {
            var (_, invId) = await Setup(svc, register: false);
            var (ok, msg) = await svc.TransmitAsync(invId);
            Assert.False(ok);
            Assert.Contains("chưa đăng ký", msg);
        }
    }

    [Fact]
    public async Task Transmit_Valid_Accepted_WithTctCode()
    {
        var (db, svc, conn) = NewSvc(); using (conn)
        {
            var (_, invId) = await Setup(svc);
            var (ok, _) = await svc.TransmitAsync(invId);
            Assert.True(ok);
            var inv = await svc.GetInvoiceAsync(invId);
            Assert.Equal(InvoiceStatus.Accepted, inv!.Status);
            Assert.False(string.IsNullOrEmpty(inv.TctCode));
        }
    }

    [Fact]
    public async Task Transmit_MissingBuyer_Rejected()
    {
        var (db, svc, conn) = NewSvc(); using (conn)
        {
            var (_, invId) = await Setup(svc, buyer: "");
            var (ok, _) = await svc.TransmitAsync(invId);
            Assert.False(ok);
            Assert.Equal(InvoiceStatus.Rejected, (await svc.GetInvoiceAsync(invId))!.Status);
        }
    }

    [Fact]
    public async Task Lookup_ByTctCode_AfterAccepted()
    {
        var (db, svc, conn) = NewSvc(); using (conn)
        {
            var (_, invId) = await Setup(svc);
            await svc.TransmitAsync(invId);
            var inv = await svc.GetInvoiceAsync(invId);
            var found = await svc.LookupByCodeAsync(inv!.TctCode!);
            Assert.NotNull(found);
            Assert.Equal(invId, found!.Id);
        }
    }

    [Fact]
    public async Task Cancel_OnlyAccepted()
    {
        var (db, svc, conn) = NewSvc(); using (conn)
        {
            var (_, invId) = await Setup(svc);
            var (bad, _) = await svc.CancelAsync(invId);   // chưa Accepted
            Assert.False(bad);
            await svc.TransmitAsync(invId);
            var (ok, _) = await svc.CancelAsync(invId);
            Assert.True(ok);
            Assert.Equal(InvoiceStatus.Cancelled, (await svc.GetInvoiceAsync(invId))!.Status);
        }
    }

    [Fact]
    public async Task Invoice_VatAndTotal_Computed()
    {
        var (db, svc, conn) = NewSvc(); using (conn)
        {
            var (_, invId) = await Setup(svc, amount: 10_000_000);
            var inv = await svc.GetInvoiceAsync(invId);
            Assert.Equal(1_000_000, inv!.VatAmount);   // 10%
            Assert.Equal(11_000_000, inv.Total);
        }
    }

    [Fact]
    public async Task UpdateNntAdmin_GuardsAndFullColumns()
    {
        var (db, svc, conn) = NewSvc(); using (conn)
        {
            var (_, _, nntId) = await svc.CreateNntAsync(new Nnt { Mst = "0101243150", Name = "Cty A" });
            // Case âm: thiếu PresentBy
            var (bad, err, _) = await svc.UpdateNntAdminAsync(nntId, new Nnt { Name = "Cty A" });
            Assert.False(bad);
            Assert.Contains("Người đại diện", err);

            // Case dương: đủ cột Mst_NNT
            var (ok, _, updated) = await svc.UpdateNntAdminAsync(nntId, new Nnt
            {
                Name = "Cty CP Đông Đô Mới",
                ShortName = "DONGDO_NEW",
                MstParent = "0100000001",
                BusinessRegNo = "GPKD-999",
                PresentBy = "Nguyễn Văn Giám Đốc",
                NntPosition = "Tổng Giám đốc",
                PresentIdType = "CCCD",
                PresentIdNo = "001082001234",
                Address = "Hà Nội",
                ProvinceCode = "01",
                DistrictCode = "0101",
                GovTaxId = "10100",
                NntMobile = "0912345678",
                NntPhone = "02437654321",
                NntFax = "02437654322",
                RegisterStatus = "APPROVE",
                TctStatus = "1",
                Remark = "Ghi chú admin",
                AccNo = "001100999",
                AccHolder = "Cty CP Đông Đô Mới",
                BankName = "Vietcombank",
                CaNumber = "CA-SERIAL-01",
                CaOrg = "VNPT-CA",
                CaEffDTimeUtcStart = "2026-01-01 00:00:00",
                CaEffDTimeUtcEnd = "2029-01-01 00:00:00",
                ContactName = "Chị Hằng",
                ContactPhone = "0988111222",
                Email = "admin@dongdo.vn",
                Website = "https://dongdo.vn",
                BizType = "CP",
                BizFieldCode = "AUTO",
                BizSizeCode = "LARGE",
                DlCode = "idocNet",
                PackageCode = "TVAN_PRO",
                QtyLicense = 3,
                FlagActive = "1"
            }, "kien");
            Assert.True(ok);
            Assert.NotNull(updated);
            var reloaded = await svc.GetNntAsync(nntId);
            Assert.Equal("CA-SERIAL-01", reloaded!.CaNumber);
            Assert.Equal("APPROVE", reloaded.RegisterStatus);
            Assert.Equal("kien", reloaded.LogLuBy);
            Assert.Equal(3, reloaded.QtyLicense);
        }
    }

    [Fact]
    public async Task CreateNetwork_MstChecksumGuard_AndOrderCreation()
    {
        var (db, svc, conn) = NewSvc(); using (conn)
        {
            // Case âm: MST sai checksum (0101243159 không khớp mod 11)
            var (bad, err, _) = await svc.CreateNetworkAsync(
                new Nnt { Mst = "0101243159", Name = "Sai Checksum", Address = "HN", PresentBy = "A", Email = "a@b.vn" },
                new NetworkRegistration { PackageIds = "TVAN_STD", TotalAmount = 1_200_000 });
            Assert.False(bad);
            Assert.Contains("không hợp lệ", err);

            // Case dương: MST đúng checksum 0101243150
            var (ok, _, reg) = await svc.CreateNetworkAsync(
                new Nnt { Mst = "0101243150", Name = "Công ty Chuẩn", ShortName = "CHUAN", Address = "HN", PresentBy = "Ông A", Email = "a@chuan.vn", ProvinceCode = "01", BizType = "CP" },
                new NetworkRegistration { PackageIds = "TVAN_STD_500", QtyLicense = 2, TotalAmount = 2_400_000, DiscountCode = "KM10", DiscountAmount = 240_000 },
                "kien");
            Assert.True(ok);
            Assert.NotNull(reg);
            Assert.Equal("HDDT", reg!.SolutionCode);
            Assert.Equal(2_160_000m, reg.TotalAmountActual);
            Assert.NotNull(reg.CreatedOrgId);
            Assert.Equal("1", reg.Nnt!.TctStatus);
        }
    }

    [Fact]
    public async Task CreateInvoiceSs_AdjAndReplace_LifecycleAndGovIdGuards()
    {
        var (db, svc, conn) = NewSvc(); using (conn)
        {
            var (nntId, draftId) = await Setup(svc, register: true);
            var draftInv = await svc.GetInvoiceAsync(draftId);

            // Case âm 1: Điều chỉnh HĐ gốc chưa phát hành (Draft) -> bị chặn
            var (badDraft, errDraft, _) = await svc.CreateInvoiceSsAsync(new Invoice
            {
                NntId = nntId, InvoiceType = "01GTKT", TInvoiceCode = "MAU1", SourceInvoiceCode = SourceInvoiceCodes.Adjust,
                InvoiceAdjType = InvoiceAdjTypes.Increase, RefNo = draftInv!.InvoiceCode, BuyerName = "Cty Mua",
                PaymentMethodCode = "TMCK", CurrencyCode = "VND", Amount = 1_000_000
            }, null, isCktm: false);
            Assert.False(badDraft);
            Assert.Contains("Accepted", errDraft);

            // Phát hành HĐ gốc -> Accepted
            await svc.TransmitAsync(draftId);
            var acceptedInv = await svc.GetInvoiceAsync(draftId);

            // Case âm 2: GovID sai định dạng (CCCD > 12 ký tự)
            var (badGov, errGov, _) = await svc.CreateInvoiceSsAsync(new Invoice
            {
                NntId = nntId, InvoiceType = "01GTKT", TInvoiceCode = "MAU1", SourceInvoiceCode = SourceInvoiceCodes.Adjust,
                InvoiceAdjType = InvoiceAdjTypes.Increase, RefNo = acceptedInv!.InvoiceCode, BuyerName = "Cty Mua",
                GovIdType = "CCCD", GovId = "1234567890123", PaymentMethodCode = "TMCK", CurrencyCode = "VND", Amount = 1_000_000
            }, null, isCktm: false);
            Assert.False(badGov);
            Assert.Contains("InvalidGovIDLength", errGov);

            // Case dương: Thay thế (INVOICEREPLACE) -> tự động hủy HĐ gốc + tính đúng VAT loại FEES
            var (okRep, _, rep) = await svc.CreateInvoiceSsAsync(new Invoice
            {
                NntId = nntId, InvoiceType = "01GTKT", TInvoiceCode = "MAU1", SourceInvoiceCode = SourceInvoiceCodes.Replace,
                RefNo = acceptedInv.InvoiceCode, BuyerName = "Cty Mua", BuyerMst = "0101243150",
                GovIdType = "CCCD", GovId = "001082001234", PaymentMethodCode = "CK", CurrencyCode = "VND", CurrencyRate = 25000,
                DeleteReason = "Sai tên hàng hóa"
            }, new List<InvoiceDtl>
            {
                new() { InvoiceDtlType = "GOODS", SpecCode = "SP1", SpecName = "Hàng A", Qty = 2, UnitPrice = 5_000_000, VatRateCode = "VAT8", VatRate = 8 },
                new() { InvoiceDtlType = "FEES", SpecCode = "PHI1", SpecName = "Phí vận chuyển", Qty = 1, UnitPrice = 1_000_000, VatRateCode = "VAT10", VatRate = 10 },
                new() { InvoiceDtlType = "NOTES", SpecName = "Ghi chú không STT" }
            }, isCktm: false, "kien");

            Assert.True(okRep);
            Assert.Equal(1m, rep!.CurrencyRate); // VND ép = 1
            Assert.Equal(10_000_000m, rep.Amount);
            Assert.Equal(800_000m, rep.VatAmount); // FEES không tính thuế
            Assert.Equal(1_000_000m, rep.TotalValFees);
            Assert.Equal(0, rep.Details.First(d => d.InvoiceDtlType == "NOTES").Stt);
            Assert.Equal(InvoiceStatus.Cancelled, (await svc.GetInvoiceAsync(draftId))!.Status);
        }
    }

    [Fact]
    public async Task CreateInvoiceCktmSs_RequiresDeclareNoAndDate()
    {
        var (db, svc, conn) = NewSvc(); using (conn)
        {
            var (nntId, _) = await Setup(svc, register: true);

            // Case âm: thiếu DeclareNo khi FlagCKTM = 1
            var (bad, err, _) = await svc.CreateInvoiceSsAsync(new Invoice
            {
                NntId = nntId, InvoiceType = "01GTKT", TInvoiceCode = "MAU_CKTM", SourceInvoiceCode = SourceInvoiceCodes.Adjust,
                InvoiceAdjType = InvoiceAdjTypes.Decrease, BuyerName = "Cty Mua", PaymentMethodCode = "TMCK", CurrencyCode = "VND",
                Amount = 2_000_000, DeclareNo = "", DeclareDate = "2026-12-04"
            }, null, isCktm: true);
            Assert.False(bad);
            Assert.Contains("Số bảng kê", err);

            // Case dương: đủ DeclareNo & DeclareDate
            var (ok, _, inv) = await svc.CreateInvoiceSsAsync(new Invoice
            {
                NntId = nntId, InvoiceType = "01GTKT", TInvoiceCode = "MAU_CKTM", SourceInvoiceCode = SourceInvoiceCodes.Adjust,
                InvoiceAdjType = InvoiceAdjTypes.Decrease, BuyerName = "Cty Mua", PaymentMethodCode = "TMCK", CurrencyCode = "VND",
                Amount = 2_000_000, VatRate = 10, DeclareNo = "BK-CKTM-001", DeclareDate = "2026-12-04"
            }, null, isCktm: true, "kien");
            Assert.True(ok);
            Assert.Equal("1", inv!.FlagCktm);
            Assert.Equal("BK-CKTM-001", inv.DeclareNo);
            Assert.Equal("2026-12-04", inv.DeclareDate);
        }
    }
}
