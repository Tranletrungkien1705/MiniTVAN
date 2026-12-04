using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Models;
using MiniTVAN.Services;
using Xunit;

namespace MiniTVAN.Tests;

/// <summary>Test T-VAN (Core + Wave 1 Audit Fix + Wave 2): NNT, CreateNetwork, HĐ SS, CreateCKTM, UpdateCKTM, Sign 60d, CopyAndCreateCKTM, CopyAndCreate.</summary>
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
            var (bad, _) = await svc.CancelAsync(invId);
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
            Assert.Equal(1_000_000, inv!.VatAmount);
            Assert.Equal(11_000_000, inv.Total);
        }
    }

    [Fact]
    public async Task UpdateNntAdmin_LiveDateOfBirthGenderGuards_AndFullColumns()
    {
        var (db, svc, conn) = NewSvc(); using (conn)
        {
            var (_, _, nntId) = await svc.CreateNntAsync(new Nnt { Mst = "0101243150", Name = "Cty A" });

            // Case âm 1: thiếu PresentBy
            var (bad1, err1, _) = await svc.UpdateNntAdminAsync(nntId, new Nnt { Name = "Cty A", Address = "HN" });
            Assert.False(bad1);
            Assert.Contains("InvalidPresentBy", err1);

            // Case âm 2: DateOfBirth > Now (WAS_Mst_NNT_Update_New20250527)
            var (badDob, errDob, _) = await svc.UpdateNntAdminAsync(nntId, new Nnt
            {
                Name = "Cty A", Address = "HN", PresentBy = "Ông A", NntPosition = "GĐ",
                DateOfBirth = DateTime.Now.AddDays(5), Gender = "1",
                ProvinceCode = "01", DistrictCode = "0101", GovTaxId = "10100",
                ContactName = "A", ContactPhone = "0901", Email = "a@b.vn", DlCode = "idocNet"
            });
            Assert.False(badDob);
            Assert.Contains("Mst_NNT_Update_InvalidDateOfBirth", errDob);

            // Case âm 3: Gender rỗng
            var (badG1, errG1, _) = await svc.UpdateNntAdminAsync(nntId, new Nnt
            {
                Name = "Cty A", Address = "HN", PresentBy = "Ông A", NntPosition = "GĐ",
                Gender = "", ProvinceCode = "01", DistrictCode = "0101", GovTaxId = "10100",
                ContactName = "A", ContactPhone = "0901", Email = "a@b.vn", DlCode = "idocNet"
            });
            Assert.False(badG1);
            Assert.Contains("Mst_NNT_Update_GenderIsEmpty", errG1);

            // Case âm 4: Gender không thuộc {0,1}
            var (badG2, errG2, _) = await svc.UpdateNntAdminAsync(nntId, new Nnt
            {
                Name = "Cty A", Address = "HN", PresentBy = "Ông A", NntPosition = "GĐ",
                Gender = "2", ProvinceCode = "01", DistrictCode = "0101", GovTaxId = "10100",
                ContactName = "A", ContactPhone = "0901", Email = "a@b.vn", DlCode = "idocNet"
            });
            Assert.False(badG2);
            Assert.Contains("Mst_NNT_Update_InvalidGender", errG2);

            // Case dương: đủ cột Mst_NNT bao gồm DateOfBirth & Gender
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
                DateOfBirth = new DateTime(1982, 5, 15),
                Gender = "1",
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
            Assert.Equal("1", reloaded.Gender);
            Assert.Equal(new DateTime(1982, 5, 15), reloaded.DateOfBirth);
            Assert.Equal("APPROVE", reloaded.RegisterStatus);
            Assert.Equal("kien", reloaded.LogLuBy);
        }
    }

    [Fact]
    public async Task CreateNetwork_All12Step2Guards_PackageDlCode_AndServerTotal()
    {
        var (db, svc, conn) = NewSvc(); using (conn)
        {
            // Case âm 1: rỗng PackageIds
            var (b1, e1, _) = await svc.CreateNetworkAsync(
                new Nnt { Mst = "0101243150", DlCode = "idocNet" },
                new NetworkRegistration { PackageIds = "" });
            Assert.False(b1); Assert.Contains("PackageIds", e1);

            // Case âm 2: rỗng DLCode
            var (b2, e2, _) = await svc.CreateNetworkAsync(
                new Nnt { Mst = "0101243150", DlCode = "" },
                new NetworkRegistration { PackageIds = "TVAN_STD" });
            Assert.False(b2); Assert.Contains("DLCode", e2);

            // Case âm 3: MST sai checksum
            var (b3, e3, _) = await svc.CreateNetworkAsync(
                new Nnt { Mst = "0101243159", DlCode = "idocNet", Name = "X", ShortName = "X", Address = "HN", PresentBy = "A", NntPosition = "GĐ", ProvinceCode = "01", DistrictCode = "0101", GovTaxId = "10100", ContactName = "A", ContactPhone = "0901", Email = "a@b.vn" },
                new NetworkRegistration { PackageIds = "TVAN_STD", TotalAmount = 1_200_000 });
            Assert.False(b3); Assert.Contains("không hợp lệ", e3);

            // Case âm 4: thiếu trường Step 2 (ShortName / GovTaxId / Email sai regex)
            var (b4, e4, _) = await svc.CreateNetworkAsync(
                new Nnt { Mst = "0101243150", DlCode = "idocNet", Name = "Công ty A", ShortName = "CTYA", Address = "HN", PresentBy = "Ông A", NntPosition = "GĐ", ProvinceCode = "01", DistrictCode = "0101", GovTaxId = "10100", ContactName = "Chị B", ContactPhone = "0901", Email = "invalid-email" },
                new NetworkRegistration { PackageIds = "TVAN_STD", TotalAmount = 1_200_000 });
            Assert.False(b4); Assert.Contains("Email", e4);

            // Case dương: đủ 12 trường Step 2 + kiểm server luôn tính TotalAmountActual (bỏ qua giá trị client giả mạo = 1đ)
            var (ok, _, reg) = await svc.CreateNetworkAsync(
                new Nnt
                {
                    Mst = "0101243150", DlCode = "idocNet", Name = "Công ty Chuẩn", ShortName = "CHUAN",
                    Address = "HN", PresentBy = "Ông A", NntPosition = "Giám đốc",
                    ProvinceCode = "01", DistrictCode = "0101", GovTaxId = "10100",
                    ContactName = "Chị B", ContactPhone = "0912345678", Email = "a@chuan.vn",
                    BizType = "CP", NntFax = "0243111", NntType = "DN"
                },
                new NetworkRegistration { PackageIds = "TVAN_STD_500", QtyLicense = 2, TotalAmount = 2_400_000, DiscountCode = "KM10", DiscountAmount = 240_000, TotalAmountActual = 1 },
                "kien");
            Assert.True(ok);
            Assert.NotNull(reg);
            Assert.Equal("HDDT", reg!.SolutionCode);
            Assert.Equal(2_160_000m, reg.TotalAmountActual); // Tính trên server, không tin client = 1
            Assert.NotNull(reg.CreatedOrgId);
            Assert.Equal("1", reg.Nnt!.TctStatus);
        }
    }

    [Fact]
    public async Task CreateInvoiceSs_AdjAndReplace_RefNoGuards_SideEffects_AndGovId()
    {
        var (db, svc, conn) = NewSvc(); using (conn)
        {
            var (nntId, draftId) = await Setup(svc, register: true);
            var draftInv = await svc.GetInvoiceAsync(draftId);

            // Case âm 1: Thay thế mà RefNo rỗng -> chặn với InvalidRefNo
            var (badNoRef, errNoRef, _) = await svc.CreateInvoiceSsAsync(new Invoice
            {
                NntId = nntId, InvoiceType = "01GTKT", TInvoiceCode = "MAU1", SourceInvoiceCode = SourceInvoiceCodes.Replace,
                RefNo = "", BuyerName = "Cty Mua", PaymentMethodCode = "TMCK", CurrencyCode = "VND", Amount = 1_000_000
            }, null, isCktm: false);
            Assert.False(badNoRef);
            Assert.Contains("InvalidRefNo", errNoRef);

            // Case âm 2: Thay thế trên HĐ gốc Draft -> chặn với InvalidInvoiceStatusRefNo
            var (badRepDraft, errRepDraft, _) = await svc.CreateInvoiceSsAsync(new Invoice
            {
                NntId = nntId, InvoiceType = "01GTKT", TInvoiceCode = "MAU1", SourceInvoiceCode = SourceInvoiceCodes.Replace,
                RefNo = draftInv!.InvoiceCode, BuyerName = "Cty Mua", PaymentMethodCode = "TMCK", CurrencyCode = "VND", Amount = 1_000_000
            }, null, isCktm: false);
            Assert.False(badRepDraft);
            Assert.Contains("InvalidInvoiceStatusRefNo", errRepDraft);

            // Case âm 3: Điều chỉnh tăng mà RefNo rỗng -> chặn với InvoiceAdjTypeIsNotNull
            var (badAdjNoRef, errAdjNoRef, _) = await svc.CreateInvoiceSsAsync(new Invoice
            {
                NntId = nntId, InvoiceType = "01GTKT", TInvoiceCode = "MAU1", SourceInvoiceCode = SourceInvoiceCodes.Adjust,
                InvoiceAdjType = InvoiceAdjTypes.Increase, RefNo = "", BuyerName = "Cty Mua", PaymentMethodCode = "TMCK", CurrencyCode = "VND", Amount = 1_000_000
            }, null, isCktm: false);
            Assert.False(badAdjNoRef);
            Assert.Contains("InvoiceAdjTypeIsNotNull", errAdjNoRef);

            // Phát hành HĐ gốc -> Accepted
            await svc.TransmitAsync(draftId);
            var acceptedInv = await svc.GetInvoiceAsync(draftId);

            // Case âm 4: GovID sai định dạng (CCCD > 12 ký tự)
            var (badGov, errGov, _) = await svc.CreateInvoiceSsAsync(new Invoice
            {
                NntId = nntId, InvoiceType = "01GTKT", TInvoiceCode = "MAU1", SourceInvoiceCode = SourceInvoiceCodes.Adjust,
                InvoiceAdjType = InvoiceAdjTypes.Increase, RefNo = acceptedInv!.InvoiceCode, BuyerName = "Cty Mua",
                GovIdType = "CCCD", GovId = "1234567890123", PaymentMethodCode = "TMCK", CurrencyCode = "VND", Amount = 1_000_000
            }, null, isCktm: false);
            Assert.False(badGov);
            Assert.Contains("InvalidGovIDLength", errGov);

            // Case dương 1: Điều chỉnh trên HĐ Accepted -> bật FlagAdjusted = "1"
            var (okAdj, _, adjInv) = await svc.CreateInvoiceSsAsync(new Invoice
            {
                NntId = nntId, InvoiceType = "01GTKT", TInvoiceCode = "MAU1", SourceInvoiceCode = SourceInvoiceCodes.Adjust,
                InvoiceAdjType = InvoiceAdjTypes.Increase, RefNo = acceptedInv.InvoiceCode, BuyerName = "Cty Mua",
                PaymentMethodCode = "TMCK", CurrencyCode = "VND", Amount = 1_000_000, VatRate = 10
            }, null, isCktm: false);
            Assert.True(okAdj);
            Assert.Equal("1", (await svc.GetInvoiceAsync(draftId))!.FlagAdjusted);

            // Case dương 2: Thay thế -> hủy HĐ gốc + bật FlagReplaced = "1" + FEES không tính thuế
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
            Assert.Equal(1m, rep!.CurrencyRate);
            Assert.Equal(10_000_000m, rep.Amount);
            Assert.Equal(800_000m, rep.VatAmount);
            Assert.Equal(1_000_000m, rep.TotalValFees);
            Assert.Equal(11_800_000m, rep.Total);
            Assert.Equal(0, rep.Details.First(d => d.InvoiceDtlType == "NOTES").Stt);
            var rootReloaded = await svc.GetInvoiceAsync(draftId);
            Assert.Equal(InvoiceStatus.Cancelled, rootReloaded!.Status);
            Assert.Equal("1", rootReloaded.FlagReplaced);
        }
    }

    // Audit Fix #1 & #7(a): HĐ CKTM có dòng DISCOUNT phải ra Amount > 0, VatAmount > 0, Total == Amount + Vat + Fees và TransmitAsync THÀNH CÔNG!
    [Fact]
    public async Task Cktm_DiscountRows_PositiveVatAndTotal_AndTransmitSucceeds()
    {
        var (db, svc, conn) = NewSvc(); using (conn)
        {
            var (nntId, _) = await Setup(svc, register: true);

            // Case âm: thiếu DeclareNo hoặc DeclareDate sai định dạng
            var (badNo, errNo, _) = await svc.CreateInvoiceCktmAsync(new Invoice
            {
                NntId = nntId, InvoiceType = "01GTKT", TInvoiceCode = "MAU_CKTM",
                BuyerName = "Cty Mua CKTM", PaymentMethodCode = "TMCK", CurrencyCode = "VND",
                DeclareNo = "", DeclareDate = "2026-12-04"
            }, new List<InvoiceDtl>
            {
                new() { InvoiceDtlType = "DISCOUNT", SpecCode = "CK1", SpecName = "CKTM Q4", Qty = 1, UnitPrice = 4_000_000, VatRateCode = "VAT10", VatRate = 10 }
            });
            Assert.False(badNo); Assert.Contains("Số bảng kê", errNo);

            var (badDate, errDate, _) = await svc.CreateInvoiceCktmAsync(new Invoice
            {
                NntId = nntId, InvoiceType = "01GTKT", TInvoiceCode = "MAU_CKTM",
                BuyerName = "Cty Mua CKTM", PaymentMethodCode = "TMCK", CurrencyCode = "VND",
                DeclareNo = "BK-01", DeclareDate = "not-a-date"
            }, new List<InvoiceDtl>
            {
                new() { InvoiceDtlType = "DISCOUNT", SpecCode = "CK1", SpecName = "CKTM Q4", Qty = 1, UnitPrice = 4_000_000, VatRateCode = "VAT10", VatRate = 10 }
            });
            Assert.False(badDate); Assert.Contains("Ngày bảng kê", errDate);

            // Case dương: CKTM gồm 2 dòng DISCOUNT (10% & 8%) + 1 dòng FEES -> công thức CKTM cộng dương hoàn toàn!
            var (ok, _, inv) = await svc.CreateInvoiceCktmAsync(new Invoice
            {
                NntId = nntId, InvoiceType = "01GTKT", TInvoiceCode = "MAU_CKTM",
                BuyerName = "Cty Mua CKTM", BuyerMst = "0101243150",
                PaymentMethodCode = "TMCK", CurrencyCode = "VND",
                DeclareNo = "BK-CKTM-2026-Q4", DeclareDate = "2026-12-04"
            }, new List<InvoiceDtl>
            {
                new() { InvoiceDtlType = "DISCOUNT", SpecCode = "CK10", SpecName = "Chiết khấu nhóm 10%", Qty = 1, UnitPrice = 4_000_000, VatRateCode = "VAT10", VatRate = 10 },
                new() { InvoiceDtlType = "DISCOUNT", SpecCode = "CK08", SpecName = "Chiết khấu nhóm 8%", Qty = 1, UnitPrice = 1_000_000, VatRateCode = "VAT8", VatRate = 8 },
                new() { InvoiceDtlType = "FEES", SpecCode = "PHI", SpecName = "Phí xử lý", Qty = 1, UnitPrice = 500_000, VatRateCode = "VAT10", VatRate = 10 }
            }, "kien");

            Assert.True(ok);
            Assert.Equal("1", inv!.FlagCktm);
            Assert.Equal(5_000_000m, inv.Amount);
            Assert.Equal(5_000_000m, inv.TotalValDiscount);
            Assert.Equal(480_000m, inv.VatAmount);
            Assert.Equal(500_000m, inv.TotalValFees);
            Assert.Equal(5_980_000m, inv.Total);
            Assert.Equal(4_000_000m, inv.ValGoodsVat10);
            Assert.Equal(400_000m, inv.ValVat10);
            Assert.Equal(1_000_000m, inv.ValGoodsVat8);
            Assert.Equal(80_000m, inv.ValVat8);

            // Truyền TCT thành công (chứng minh Total > 0 không bị từ chối!)
            var (tok, tmsg) = await svc.TransmitAsync(inv.Id);
            Assert.True(tok, tmsg);
            var transmitted = await svc.GetInvoiceAsync(inv.Id);
            Assert.Equal(InvoiceStatus.Accepted, transmitted!.Status);
            Assert.False(string.IsNullOrEmpty(transmitted.TctCode));
        }
    }

    // Audit Fix #2 & #7(b): Hóa đơn toàn dòng 0% / KCT / KKKNT phải ra VatAmount == 0 (KHÔNG rơi ngược sang VAT 10%!)
    [Fact]
    public async Task ZeroVat_Kct_Kkknt_NeverFallsBackTo10Percent()
    {
        var (db, svc, conn) = NewSvc(); using (conn)
        {
            var (nntId, _) = await Setup(svc, register: true);

            var (ok, _, inv) = await svc.CreateInvoiceCktmAsync(new Invoice
            {
                NntId = nntId, InvoiceType = "01GTKT", TInvoiceCode = "MAU_CKTM",
                BuyerName = "Cty Xuất Khẩu", PaymentMethodCode = "CK", CurrencyCode = "VND",
                VatRate = 10, // Cố tình để mặc định 10% trên header — vẫn PHẢI ra VatAmount == 0 theo dòng chi tiết!
                DeclareNo = "BK-0VAT", DeclareDate = "2026-12-04"
            }, new List<InvoiceDtl>
            {
                new() { InvoiceDtlType = "DISCOUNT", SpecCode = "D0", SpecName = "CK hàng 0%", Qty = 1, UnitPrice = 2_000_000, VatRateCode = "VAT0", VatRate = 0 },
                new() { InvoiceDtlType = "DISCOUNT", SpecCode = "DKCT", SpecName = "CK hàng KCT", Qty = 1, UnitPrice = 1_500_000, VatRateCode = "VATNULL", VatRate = 0 },
                new() { InvoiceDtlType = "DISCOUNT", SpecCode = "DKKK", SpecName = "CK hàng KKKNT", Qty = 1, UnitPrice = 500_000, VatRateCode = "KKKNT", VatRate = 0 }
            });

            Assert.True(ok);
            Assert.Equal(4_000_000m, inv!.Amount);
            Assert.Equal(0m, inv.VatAmount);
            Assert.Equal(4_000_000m, inv.Total);
            Assert.Equal(2_000_000m, inv.ValGoodsNotChargeTax);
            Assert.Equal(1_500_000m, inv.ValGoodsNotTaxable);
            Assert.Equal(500_000m, inv.ValGoodsNotDeclareTax);
        }
    }

    // Audit Fix #3 & #6: HĐ thường trừ DISCOUNT vào đúng bucket thuế + guard ValGoodsNotDeclareTax + CheckInvoice78 + HDBH giảm trừ 20%
    [Fact]
    public async Task NormalInvoice_DiscountBucket_KkkntGuard_CheckInvoice78_AndHdbhGiamTru20()
    {
        var (db, svc, conn) = NewSvc(); using (conn)
        {
            var (nntId, srcId) = await Setup(svc, register: true);

            // Guard ValGoodsNotDeclareTax mismatch (zTemp.cs:34068-34127)
            var (badKkk, errKkk, _) = await svc.CopyAndCreateInvoiceAsync(srcId, new Invoice
            {
                InvoiceType = "01GTKT", TInvoiceCode = "MAU1", BuyerName = "Cty A",
                PaymentMethodCode = "TMCK", CurrencyCode = "VND", ValGoodsNotDeclareTax = 999_999
            }, new List<InvoiceDtl>
            {
                new() { InvoiceDtlType = "GOODS", SpecCode = "K1", SpecName = "Hàng KKKNT", Qty = 1, UnitPrice = 1_000_000, VatRateCode = "KKKNT", VatRate = 0 }
            }, isCktm: false);
            Assert.False(badKkk);
            Assert.Contains("Invalid_ValGoodsNotDeclareTax", errKkk);

            // Guard CheckInvoice78 (CustomerNNTEmail > 50 ký tự)
            var (bad78, err78, _) = await svc.CopyAndCreateInvoiceAsync(srcId, new Invoice
            {
                InvoiceType = "01GTKT", TInvoiceCode = "MAU1", BuyerName = "Cty A",
                CustomerNntEmail = new string('a', 45) + "@example.com",
                PaymentMethodCode = "TMCK", CurrencyCode = "VND"
            }, new List<InvoiceDtl>
            {
                new() { InvoiceDtlType = "GOODS", SpecCode = "S1", SpecName = "SP", Qty = 1, UnitPrice = 1_000_000, VatRateCode = "VAT10", VatRate = 10 }
            }, isCktm: false);
            Assert.False(bad78);
            Assert.Contains("CustomerNNTEmail_Length", err78);

            // HĐ thường (CopyAndCreate): GOODS 10M @10% + DISCOUNT 2M @10% -> Amount=8M, Vat=800k, Total=8.8M, ValGoodsVat10=8M
            var (okNorm, _, norm) = await svc.CopyAndCreateInvoiceAsync(srcId, new Invoice
            {
                InvoiceType = "01GTKT", TInvoiceCode = "MAU1", BuyerName = "Cty Thường",
                PaymentMethodCode = "TMCK", CurrencyCode = "VND"
            }, new List<InvoiceDtl>
            {
                new() { InvoiceDtlType = "GOODS", SpecCode = "SP1", SpecName = "Hàng hóa", Qty = 1, UnitPrice = 10_000_000, VatRateCode = "VAT10", VatRate = 10 },
                new() { InvoiceDtlType = "DISCOUNT", SpecCode = "CK1", SpecName = "Chiết khấu dòng", Qty = 1, UnitPrice = 2_000_000, VatRateCode = "VAT10", VatRate = 10 }
            }, isCktm: false);
            Assert.True(okNorm);
            Assert.Equal("0", norm!.FlagCktm);
            Assert.Equal(SourceInvoiceCodes.Root, norm.SourceInvoiceCode);
            Assert.Null(norm.RefNo);
            Assert.Equal(8_000_000m, norm.Amount);
            Assert.Equal(2_000_000m, norm.TotalValDiscount);
            Assert.Equal(800_000m, norm.VatAmount);
            Assert.Equal(8_800_000m, norm.Total);
            Assert.Equal(8_000_000m, norm.ValGoodsVat10);
            Assert.Equal(800_000m, norm.ValVat10);

            // HDBH (02GTTT) giảm trừ 20% (invoice_CKTM.js:7929-7963): Amount=10M, Fees=200k -> Vat=0, GiamTru20=20k, Total=10,180,000
            var (okGt, _, gt) = await svc.CreateInvoiceCktmAsync(new Invoice
            {
                NntId = nntId, InvoiceType = "02GTTT", TInvoiceCode = "MAU_BH",
                BuyerName = "Cty Bán Hàng", PaymentMethodCode = "TM", CurrencyCode = "VND",
                FlagGiamTru20 = true, DeclareNo = "BK-BH", DeclareDate = "2026-12-04"
            }, new List<InvoiceDtl>
            {
                new() { InvoiceDtlType = "DISCOUNT", SpecCode = "BH1", SpecName = "CK bán hàng", Qty = 1, UnitPrice = 10_000_000, VatRateCode = "VATNULL", VatRate = 0 },
                new() { InvoiceDtlType = "FEES", SpecCode = "PHI", SpecName = "Phí", Qty = 1, UnitPrice = 200_000, VatRateCode = "VATNULL", VatRate = 0 }
            });
            Assert.True(okGt);
            Assert.Equal(0m, gt!.VatAmount);
            Assert.Equal(20_000m, gt.TotalGiamTru20);
            Assert.Equal(10_180_000m, gt.Total);
        }
    }

    // Wave 2: UpdateCKTM (guard trạng thái Draft/PENDING + khóa trường định danh) + Ký điện tử guard 60 ngày + CopyAndCreateCKTM
    [Fact]
    public async Task Wave2_UpdateCktm_Sign60DaysGuard_AndCopyAndCreateCktm()
    {
        var (db, svc, conn) = NewSvc(); using (conn)
        {
            var (nntId, _) = await Setup(svc, register: true);

            // 1. Tạo HĐ CKTM gốc (CreateCKTM)
            var (okCreate, _, created) = await svc.CreateInvoiceCktmAsync(new Invoice
            {
                NntId = nntId, InvoiceType = "01GTKT", TInvoiceCode = "MAU_CKTM",
                BuyerName = "Khách Hàng Gốc", BuyerMst = "0101243150",
                PaymentMethodCode = "TMCK", CurrencyCode = "VND",
                DeclareNo = "BK-W2-01", DeclareDate = "2026-12-01",
                InvoiceCf1 = "CF1-ORIG"
            }, new List<InvoiceDtl>
            {
                new() { InvoiceDtlType = "DISCOUNT", SpecCode = "CK01", SpecName = "CK đợt 1", Qty = 1, UnitPrice = 3_000_000, VatRateCode = "VAT10", VatRate = 10 }
            }, "kien");
            Assert.True(okCreate);
            var origCode = created!.InvoiceCode;

            // 2. UpdateCKTM trên Draft -> thành công & giữ khóa InvoiceCode/TInvoiceCode
            var (okUpd, _, updated) = await svc.UpdateInvoiceCktmAsync(created.Id, new Invoice
            {
                InvoiceCode = "HACKED_CODE", TInvoiceCode = "HACKED_TEMP",
                IssuedDate = DateTime.Today, BuyerName = "Khách Hàng Đã Sửa", BuyerMst = "0101243150",
                PaymentMethodCode = "CK", CurrencyCode = "VND",
                DeclareNo = "BK-W2-01-UPD", DeclareDate = "2026-12-04", InvoiceCf1 = "CF1-UPD"
            }, new List<InvoiceDtl>
            {
                new() { InvoiceDtlType = "DISCOUNT", SpecCode = "CK01", SpecName = "CK đợt 1 sửa", Qty = 2, UnitPrice = 3_000_000, VatRateCode = "VAT8", VatRate = 8, ProductId = "PRD-01", InvoiceDcf1 = "DCF1-VAL" }
            }, "kien_upd");
            Assert.True(okUpd);
            Assert.Equal(origCode, updated!.InvoiceCode);       // Khóa trường định danh
            Assert.Equal("MAU_CKTM", updated.TInvoiceCode);     // Khóa trường định danh
            Assert.Equal("BK-W2-01-UPD", updated.DeclareNo);
            Assert.Equal(6_000_000m, updated.Amount);
            Assert.Equal(480_000m, updated.VatAmount);
            Assert.Equal(6_480_000m, updated.Total);
            Assert.Equal("PRD-01", updated.Details[0].ProductId);
            Assert.Equal("DCF1-VAL", updated.Details[0].InvoiceDcf1);

            // 3. Guard Ký điện tử lùi quá 60 ngày -> chặn
            var (badSign, errSign, _) = await svc.SignInvoiceAsync(created.Id, DateTime.Today.AddDays(-65), "CA-01", "kien");
            Assert.False(badSign);
            Assert.Contains("60 ngày", errSign);

            // 4. Ký điện tử hợp lệ (hôm nay) -> chuyển Accepted & cấp TctCode
            var (okSign, _, signed) = await svc.SignInvoiceAsync(created.Id, DateTime.Today, "CA-SERIAL-W2", "kien");
            Assert.True(okSign);
            Assert.Equal(InvoiceStatus.Accepted, signed!.Status);
            Assert.Equal("CA-SERIAL-W2", signed.SerialNumberCa);
            Assert.NotNull(signed.TctCode);

            // 5. UpdateCKTM sau khi đã phát hành (Accepted) -> bị chặn với StatusNotMatched!
            var (badUpd, errUpd, _) = await svc.UpdateInvoiceCktmAsync(created.Id, new Invoice
            {
                IssuedDate = DateTime.Today, BuyerName = "Sửa trái phép", PaymentMethodCode = "CK", CurrencyCode = "VND",
                DeclareNo = "BK-X", DeclareDate = "2026-12-04"
            }, null);
            Assert.False(badUpd);
            Assert.Contains("StatusNotMatched", errUpd);

            // 6. CopyAndCreateCKTM từ HĐ đã phát hành -> tạo HĐ CKTM Draft độc lập mới, SourceInvoiceCode=INVOICEROOT, RefNo=null, giữ nguyên HĐ nguồn!
            var (okCopy, _, copied) = await svc.CopyAndCreateInvoiceAsync(created.Id, new Invoice
            {
                DeclareNo = "BK-COPY-01", DeclareDate = "2026-12-04"
            }, null, isCktm: true, "kien_copy");
            Assert.True(okCopy);
            Assert.NotEqual(created.Id, copied!.Id);
            Assert.NotEqual(created.InvoiceCode, copied.InvoiceCode);
            Assert.Equal(InvoiceStatus.Draft, copied.Status);
            Assert.Null(copied.TctCode);
            Assert.Null(copied.RefNo);
            Assert.Equal(SourceInvoiceCodes.Root, copied.SourceInvoiceCode);
            Assert.Equal("1", copied.FlagCktm);
            Assert.Equal("BK-COPY-01", copied.DeclareNo);
            Assert.Equal(6_000_000m, copied.Amount);
            Assert.Equal(480_000m, copied.VatAmount);
            Assert.Equal(6_480_000m, copied.Total);
            Assert.Single(copied.Details);
            // HĐ nguồn không bị sửa đổi
            var srcReloaded = await svc.GetInvoiceAsync(created.Id);
            Assert.Equal("BK-W2-01-UPD", srcReloaded!.DeclareNo);
            Assert.Equal(InvoiceStatus.Accepted, srcReloaded.Status);
        }
    }

    [Fact]
    public async Task Wave3_InvoiceIndex_FiltersAndLockAndProvideNo_Guards()
    {
        var (db, svc, conn) = NewSvc(); using (conn)
        {
            var (_, _, nntId) = await svc.CreateNntAsync(new Nnt { Mst = "0101243150", Name = "Cty Đông Đô" });
            await svc.RegisterNntAsync(nntId);
            var (_, _, id1) = await svc.CreateInvoiceAsync(new Invoice
            {
                NntId = nntId, Symbol = "1C26TAA", No = "", FormNo = "1",
                BuyerName = "Công ty Alpha", BuyerMst = "0312345678",
                Amount = 2_000_000m, VatRate = 10m, IssuedDate = DateTime.Today.AddDays(-2)
            });

            // Cấp số HĐ nháp
            var (okNo, _, provided) = await svc.ProvideInvoiceNoAsync(id1, "kien");
            Assert.True(okNo);
            Assert.False(string.IsNullOrEmpty(provided!.No));

            // Lọc LIKE không phân biệt hoa thường trên SQLite
            var filtered = await svc.InvoicesFilteredAsync(new InvoiceFilter
            {
                Mst = "0101243150",
                CustomerNntName = "alpha",
                FormNo = "1",
                Sign = "1c26taa",
                NgayHdFrom = DateTime.Today.AddDays(-3),
                NgayHdTo = DateTime.Today,
                InvoiceStatusText = "PENDING"
            });
            Assert.Single(filtered);
            Assert.Equal(id1, filtered[0].Id);

            // Khóa kỳ kê khai -> chặn ký và chặn xóa
            var (okLock, _, locked) = await svc.SetInvoiceLockAsync(id1, true, "kien");
            Assert.True(okLock);
            Assert.True(locked!.IsLocked);

            var (badSign, errSign, _) = await svc.SignInvoiceAsync(id1, DateTime.Today, "CA-01", "kien");
            Assert.False(badSign);
            Assert.Contains("ERR_INVOICE_LOCKED", errSign);

            var (badDel, errDel) = await svc.DeleteDraftInvoiceAsync(id1, "kien");
            Assert.False(badDel);
            Assert.Contains("ERR_INVOICE_LOCKED", errDel);

            // Mở khóa -> ký phát hành thành công -> sau đó xóa phải bị chặn bởi ERR_INVOICE_SIGNED
            await svc.SetInvoiceLockAsync(id1, false, "kien");
            var (okSign, _, signed) = await svc.SignInvoiceAsync(id1, DateTime.Today, "CA-01", "kien");
            Assert.True(okSign);
            Assert.Equal(InvoiceStatus.Accepted, signed!.Status);

            var (badDelSigned, errDelSigned) = await svc.DeleteDraftInvoiceAsync(id1, "kien");
            Assert.False(badDelSigned);
            Assert.Contains("ERR_INVOICE_SIGNED", errDelSigned);
        }
    }

    [Fact]
    public async Task Wave3_RegisterCreate_ValidAndNegativeGuards()
    {
        var (db, svc, conn) = NewSvc(); using (conn)
        {
            var validNnt = () => new Nnt
            {
                Mst = "0101243150", Name = "Công ty Chuẩn", ShortName = "CHUAN_CO",
                PresentBy = "Nguyễn A", NntPosition = "GĐ", Address = "Hà Nội",
                ProvinceCode = "01", DistrictCode = "0101", GovTaxId = "10100",
                ContactName = "Lan", ContactPhone = "0901234567", Email = "lan@chuan.vn",
                DlCode = "idocNet"
            };

            // 1. Thiếu gói -> ERR_PACKAGE_REQUIRED
            var (badPkg, errPkg, _) = await svc.CreateStandardRegistrationAsync(validNnt(), new NetworkRegistration { PackageIds = "" }, "123456", "123456");
            Assert.False(badPkg);
            Assert.Contains("ERR_PACKAGE_REQUIRED", errPkg);

            // 2. Sai MST -> ERR_TAXCODE_INVALID
            var nBadMst = validNnt(); nBadMst.Mst = "0101243159";
            var (badMst, errMst, _) = await svc.CreateStandardRegistrationAsync(nBadMst, new NetworkRegistration { PackageIds = "TVAN_STD_500" }, "123456", "123456");
            Assert.False(badMst);
            Assert.Contains("ERR_TAXCODE_INVALID", errMst);

            // 3. Mật khẩu không khớp
            var (badPwd, _, _) = await svc.CreateStandardRegistrationAsync(validNnt(), new NetworkRegistration { PackageIds = "TVAN_STD_500" }, "123456", "654321");
            Assert.False(badPwd);

            // 4. Thành công -> tạo Nnt + NetworkRegistration (CREATE)
            var (ok, _, reg) = await svc.CreateStandardRegistrationAsync(
                validNnt(),
                new NetworkRegistration
                {
                    PackageIds = "TVAN_STD_500", TotalAmount = 1_200_000m, DiscountAmount = 200_000m,
                    IsUseCode = false, PaymentMethod = "BANK", AgencyTaxCode = "0100000001", PartnerCode = "PT01"
                },
                "secret123", "secret123", "kien");
            Assert.True(ok);
            Assert.Equal("CREATE", reg!.RegistrationType);
            Assert.False(reg.IsUseCode);
            Assert.Equal(1_000_000m, reg.TotalAmountActual);
            Assert.Equal("lan@chuan.vn", reg.UserCode);
            Assert.Equal("PT01", reg.PartnerCode);

            // 5. Trùng MST -> ERR_TAXCODE_EXISTS
            var (badDup, errDup, _) = await svc.CreateStandardRegistrationAsync(validNnt(), new NetworkRegistration { PackageIds = "TVAN_STD_500" }, "123456", "123456");
            Assert.False(badDup);
            Assert.Contains("ERR_TAXCODE_EXISTS", errDup);
        }
    }

    [Fact]
    public async Task Wave3_CreateMaster_QuotaAndExpiryGuards_AndPartialUpdate()
    {
        var (db, svc, conn) = NewSvc(); using (conn)
        {
            // 1. Vượt hạn mức công ty con -> ERR_QUOTA_EXCEEDED
            var (badQuota, errQuota, _) = await svc.CreateMasterAsync(new MasterRegistration
            {
                MasterName = "Tập đoàn X", MasterTaxCode = "0101243150", ContractNo = "HD-01",
                ContractDate = DateTime.Today, ExpiryDate = DateTime.Today.AddYears(1),
                TotalAllocatedInvoices = 1000, PricePerInvoice = 300m
            }, new List<MasterSubAccount>
            {
                new() { SubTaxCode = "0312345673", SubCompanyName = "Con 1", AssignedQuota = 700 },
                new() { SubTaxCode = "0100100008", SubCompanyName = "Con 2", AssignedQuota = 500 }
            });
            Assert.False(badQuota);
            Assert.Contains("ERR_QUOTA_EXCEEDED", errQuota);

            // 2. Hợp đồng hết hạn -> ERR_CONTRACT_EXPIRED
            var (badExp, errExp, _) = await svc.CreateMasterAsync(new MasterRegistration
            {
                MasterName = "Tập đoàn X", MasterTaxCode = "0101243150", ContractNo = "HD-01",
                ContractDate = DateTime.Today.AddYears(-2), ExpiryDate = DateTime.Today.AddDays(-1),
                TotalAllocatedInvoices = 1000, PricePerInvoice = 300m
            }, null);
            Assert.False(badExp);
            Assert.Contains("ERR_CONTRACT_EXPIRED", errExp);

            // 3. Tạo thành công + Partial PUT không wipe SubAccounts & trường không gửi
            var (ok, _, created) = await svc.CreateMasterAsync(new MasterRegistration
            {
                MasterCode = "MST-TEST-01", MasterName = "Tập đoàn X", MasterTaxCode = "0101243150", ContractNo = "HD-01",
                ContractDate = DateTime.Today, ExpiryDate = DateTime.Today.AddYears(1),
                TotalAllocatedInvoices = 1000, PricePerInvoice = 350m, ContactEmail = "m@x.vn"
            }, new List<MasterSubAccount>
            {
                new() { SubTaxCode = "0312345673", SubCompanyName = "Con 1", AssignedQuota = 400 }
            }, "kien");
            Assert.True(ok);
            Assert.Equal(350_000m, created!.TotalAmount);
            Assert.Single(created.SubAccounts);

            var (okUpd, _, upd) = await svc.UpdateMasterAsync(created.Id, new MasterUpdateInput { Status = "ACTIVE", Remark = "Đã kích hoạt" }, "kien");
            Assert.True(okUpd);
            Assert.Equal("ACTIVE", upd!.Status);
            Assert.Equal("Tập đoàn X", upd.MasterName);
            Assert.Equal("m@x.vn", upd.ContactEmail);
            Assert.Equal(1000, upd.TotalAllocatedInvoices);
            Assert.Single(upd.SubAccounts);
        }
    }

    [Fact]
    public async Task Wave3_MstNntUpdate_PartialNoWipe_MstImmutable_LiveGuards_AndCks()
    {
        var (db, svc, conn) = NewSvc(); using (conn)
        {
            var (_, _, nntId) = await svc.CreateNntAsync(new Nnt
            {
                Mst = "0101243150", Name = "Cty Gốc", Address = "Hà Nội", Email = "goc@cty.vn",
                PresentBy = "Ông A", Gender = "1", PackageCode = "PRO_1000", NntType = "DN", QtyLicense = 5, AccNo = "123456"
            });

            // 1. Đổi MST -> ERR_UNAUTHORIZED_UPDATE
            var (badMst, errMst, _) = await svc.UpdateNntProfileAsync(nntId, new NntProfileInput { Mst = "0312345678" });
            Assert.False(badMst);
            Assert.Contains("ERR_UNAUTHORIZED_UPDATE", errMst);

            // 2. DateOfBirth > Now -> Mst_NNT_Update_InvalidDateOfBirth
            var (badDob, errDob, _) = await svc.UpdateNntProfileAsync(nntId, new NntProfileInput { DateOfBirth = DateTime.Now.AddDays(3) });
            Assert.False(badDob);
            Assert.Contains("Mst_NNT_Update_InvalidDateOfBirth", errDob);

            // 3. Partial PUT chỉ cập nhật TradeName, ChiefAccountant, WardCode -> không wipe các cột khác!
            var (okUpd, _, upd) = await svc.UpdateNntProfileAsync(nntId, new NntProfileInput
            {
                TradeName = "GOC TRADING",
                ChiefAccountant = "Bà B",
                WardCode = "00001"
            }, requireFullFields: false, "kien");
            Assert.True(okUpd);
            Assert.Equal("GOC TRADING", upd!.TradeName);
            Assert.Equal("Bà B", upd.ChiefAccountant);
            Assert.Equal("00001", upd.WardCode);
            Assert.Equal("PRO_1000", upd.PackageCode);
            Assert.Equal("123456", upd.AccNo);
            Assert.Equal("Ông A", upd.PresentBy);
            Assert.Equal("goc@cty.vn", upd.Email);

            // 4. CKS CRUD + Lock tài khoản
            var (okCks, _, cks) = await svc.AddNntCksAsync(nntId, new NntCks { CaNumber = "SERI-999", CaOrg = "VNPT-CA" });
            Assert.True(okCks);
            Assert.Single(await svc.GetNntCksAsync(nntId));
            var (okLock, _, locked) = await svc.LockNntAsync(nntId, true, "kien");
            Assert.True(okLock);
            Assert.Equal("0", locked!.FlagActive);
        }
    }

    [Fact]
    public async Task Wave3_TempInvoiceCreateReportbro_GuardsAutoCalc_AndPartialUpdate()
    {
        var (db, svc, conn) = NewSvc(); using (conn)
        {
            // 1. Quantity âm -> ERR_INVALID_QUANTITY
            var (badQ, errQ, _) = await svc.CreateTempInvoiceAsync(
                new TempInvoice { TInvoiceCode = "RB-BAD-Q", TInvoiceName = "Mẫu lỗi" },
                new List<TempInvoiceItem> { new() { ItemName = "SP1", Quantity = -1, UnitPrice = 1000, VatRate = 10 } });
            Assert.False(badQ);
            Assert.Contains("ERR_INVALID_QUANTITY", errQ);

            // 2. UnitPrice âm -> ERR_INVALID_UNITPRICE
            var (badP, errP, _) = await svc.CreateTempInvoiceAsync(
                new TempInvoice { TInvoiceCode = "RB-BAD-P", TInvoiceName = "Mẫu lỗi" },
                new List<TempInvoiceItem> { new() { ItemName = "SP1", Quantity = 2, UnitPrice = -500, VatRate = 10 } });
            Assert.False(badP);
            Assert.Contains("ERR_INVALID_UNITPRICE", errP);

            // 3. Tạo hợp lệ -> tự tính AmountWithoutVat, VatAmount, TotalAmount
            var (ok, _, created) = await svc.CreateTempInvoiceAsync(
                new TempInvoice
                {
                    TInvoiceCode = "RB-W3-01", TInvoiceName = "Bảng kê mẫu W3", BatchNo = "BK-W3-01",
                    ReportbroJson = "{\"version\":2}"
                },
                new List<TempInvoiceItem>
                {
                    new() { ItemCode = "A1", ItemName = "Hàng A", Unit = "Cái", Quantity = 3, UnitPrice = 100_000m, VatRate = 10m },
                    new() { ItemCode = "B1", ItemName = "Hàng B", Unit = "Bộ", Quantity = 2, UnitPrice = 250_000m, VatRate = 8m }
                }, "kien");
            Assert.True(ok);
            Assert.Equal(800_000m, created!.TotalAmountWithoutVat);
            Assert.Equal(70_000m, created.TotalVatAmount);
            Assert.Equal(870_000m, created.TotalAmount);
            Assert.Equal(2, created.Items.Count);

            // 4. Partial PUT chỉ sửa Note -> không wipe ReportbroJson & Items
            var (okUpd, _, upd) = await svc.UpdateTempInvoiceAsync(created.Id, new TempInvoiceUpdateInput { Note = "Đã duyệt" }, "kien");
            Assert.True(okUpd);
            Assert.Equal("Đã duyệt", upd!.Note);
            Assert.Equal("{\"version\":2}", upd.ReportbroJson);
            Assert.Equal(2, upd.Items.Count);
            Assert.Equal(870_000m, upd.TotalAmount);
        }
    }
}
