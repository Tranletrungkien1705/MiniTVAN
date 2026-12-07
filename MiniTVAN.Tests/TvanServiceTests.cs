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
                ContactName = "A", ContactPhone = "0901", Email = "a@b.vn", DlCode = "VINATVAN"
            });
            Assert.False(badDob);
            Assert.Contains("Mst_NNT_Update_InvalidDateOfBirth", errDob);

            // Case âm 3: Gender rỗng
            var (badG1, errG1, _) = await svc.UpdateNntAdminAsync(nntId, new Nnt
            {
                Name = "Cty A", Address = "HN", PresentBy = "Ông A", NntPosition = "GĐ",
                Gender = "", ProvinceCode = "01", DistrictCode = "0101", GovTaxId = "10100",
                ContactName = "A", ContactPhone = "0901", Email = "a@b.vn", DlCode = "VINATVAN"
            });
            Assert.False(badG1);
            Assert.Contains("Mst_NNT_Update_GenderIsEmpty", errG1);

            // Case âm 4: Gender không thuộc {0,1}
            var (badG2, errG2, _) = await svc.UpdateNntAdminAsync(nntId, new Nnt
            {
                Name = "Cty A", Address = "HN", PresentBy = "Ông A", NntPosition = "GĐ",
                Gender = "2", ProvinceCode = "01", DistrictCode = "0101", GovTaxId = "10100",
                ContactName = "A", ContactPhone = "0901", Email = "a@b.vn", DlCode = "VINATVAN"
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
                DlCode = "VINATVAN",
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
                new Nnt { Mst = "0101243150", DlCode = "VINATVAN" },
                new NetworkRegistration { PackageIds = "" });
            Assert.False(b1); Assert.Contains("PackageIds", e1);

            // Case âm 2: rỗng DLCode
            var (b2, e2, _) = await svc.CreateNetworkAsync(
                new Nnt { Mst = "0101243150", DlCode = "" },
                new NetworkRegistration { PackageIds = "TVAN_STD" });
            Assert.False(b2); Assert.Contains("DLCode", e2);

            // Case âm 3: MST sai checksum
            var (b3, e3, _) = await svc.CreateNetworkAsync(
                new Nnt { Mst = "0101243159", DlCode = "VINATVAN", Name = "X", ShortName = "X", Address = "HN", PresentBy = "A", NntPosition = "GĐ", ProvinceCode = "01", DistrictCode = "0101", GovTaxId = "10100", ContactName = "A", ContactPhone = "0901", Email = "a@b.vn" },
                new NetworkRegistration { PackageIds = "TVAN_STD", TotalAmount = 1_200_000 });
            Assert.False(b3); Assert.Contains("không hợp lệ", e3);

            // Case âm 4: thiếu trường Step 2 (ShortName / GovTaxId / Email sai regex)
            var (b4, e4, _) = await svc.CreateNetworkAsync(
                new Nnt { Mst = "0101243150", DlCode = "VINATVAN", Name = "Công ty A", ShortName = "CTYA", Address = "HN", PresentBy = "Ông A", NntPosition = "GĐ", ProvinceCode = "01", DistrictCode = "0101", GovTaxId = "10100", ContactName = "Chị B", ContactPhone = "0901", Email = "invalid-email" },
                new NetworkRegistration { PackageIds = "TVAN_STD", TotalAmount = 1_200_000 });
            Assert.False(b4); Assert.Contains("Email", e4);

            // Case dương: đủ 12 trường Step 2 + kiểm server luôn tính TotalAmountActual (bỏ qua giá trị client giả mạo = 1đ)
            var (ok, _, reg) = await svc.CreateNetworkAsync(
                new Nnt
                {
                    Mst = "0101243150", DlCode = "VINATVAN", Name = "Công ty Chuẩn", ShortName = "CHUAN",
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

            // Lọc exact == cho Mst/FormNo/Sign/InvoiceNo & LIKE cho CustomerNntName + IsSign flag
            var filtered = await svc.InvoicesFilteredAsync(new InvoiceFilter
            {
                Mst = "0101243150",
                CustomerNntName = "alpha",
                FormNo = "1",
                Sign = "1C26TAA",
                InvoiceNo = provided.No,
                IsSign = true,
                NgayHdFrom = DateTime.Today.AddDays(-3),
                NgayHdTo = DateTime.Today,
                InvoiceStatusText = "PENDING"
            });
            Assert.Single(filtered);
            Assert.Equal(id1, filtered[0].Id);

            // Exact == không được khớp chuỗi con của Mst / InvoiceNo
            Assert.Empty(await svc.InvoicesFilteredAsync(new InvoiceFilter { Mst = "010124" }));
            Assert.Empty(await svc.InvoicesFilteredAsync(new InvoiceFilter { InvoiceNo = "000" }));

            // Draft đã cấp số -> không cho xóa trực tiếp (ERR_INVOICE_HAS_NO)
            var (badDelNo, errDelNo) = await svc.DeleteDraftInvoiceAsync(id1, "kien");
            Assert.False(badDelNo);
            Assert.Contains("ERR_INVOICE_HAS_NO", errDelNo);

            // Khóa kỳ kê khai -> chặn cả TransmitAsync lẫn SignInvoiceAsync
            var (okLock, _, locked) = await svc.SetInvoiceLockAsync(id1, true, "kien");
            Assert.True(okLock);
            Assert.True(locked!.IsLocked);

            var (badTxLock, errTxLock) = await svc.TransmitAsync(id1);
            Assert.False(badTxLock);
            Assert.Contains("ERR_INVOICE_LOCKED", errTxLock);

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
    public async Task Wave3_RegisterCreate_ValidAnd6Guards_AndAccCaColumns()
    {
        var (db, svc, conn) = NewSvc(); using (conn)
        {
            Nnt ValidNnt() => new()
            {
                Mst = "0101243150", Name = "Công ty Chuẩn", ShortName = "CHUAN_CO",
                PresentBy = "Nguyễn A", NntPosition = "GĐ", Address = "Hà Nội",
                ProvinceCode = "01", DistrictCode = "0101", GovTaxId = "10100",
                ContactName = "Lan", ContactPhone = "0901234567", Email = "lan@chuan.vn",
                DlCode = "VINATVAN", AccNo = "00112233", AccHolder = "Công ty Chuẩn", BankName = "VCB",
                CaNumber = "CA-999", CaOrg = "VNPT-CA", CaEffDTimeUtcStart = "2026-01-01", CaEffDTimeUtcEnd = "2029-01-01"
            };
            NetworkRegistration ValidReg() => new()
            {
                PackageIds = "TVAN_STD_500", UserCode = "lan@chuan.vn", VerCode = "998877",
                TotalAmount = 1_200_000m, DiscountAmount = 200_000m, IsUseCode = false, IsAgreedTerms = true,
                PaymentMethod = "BANK", AgencyTaxCode = "0100000001", PartnerCode = "PT01"
            };

            // 1. Thiếu gói -> ERR_PACKAGE_REQUIRED
            var rNoPkg = ValidReg(); rNoPkg.PackageIds = "";
            var (badPkg, errPkg, _) = await svc.CreateStandardRegistrationAsync(ValidNnt(), rNoPkg, "123456", "123456");
            Assert.False(badPkg);
            Assert.Contains("ERR_PACKAGE_REQUIRED", errPkg);

            // 2. Thiếu VerCode / Password trống -> chặn (không bypass!)
            var rNoVer = ValidReg(); rNoVer.VerCode = "";
            var (badVer, _, _) = await svc.CreateStandardRegistrationAsync(ValidNnt(), rNoVer, "123456", "123456");
            Assert.False(badVer);

            var (badEmptyPwd, _, _) = await svc.CreateStandardRegistrationAsync(ValidNnt(), ValidReg(), "", "");
            Assert.False(badEmptyPwd);

            // 3. Mật khẩu không khớp
            var (badPwd, _, _) = await svc.CreateStandardRegistrationAsync(ValidNnt(), ValidReg(), "123456", "654321");
            Assert.False(badPwd);

            // 4. Thành công -> gán đủ 7 cột Acc*/Ca* & VerCode
            var (ok, _, reg) = await svc.CreateStandardRegistrationAsync(ValidNnt(), ValidReg(), "secret123", "secret123", "kien");
            Assert.True(ok);
            Assert.Equal("CREATE", reg!.RegistrationType);
            Assert.Equal("998877", reg.VerCode);
            Assert.Equal("00112233", reg.Nnt!.AccNo);
            Assert.Equal("CA-999", reg.Nnt.CaNumber);
            Assert.Equal("VCB", reg.Nnt.BankName);

            // 5. Trùng MST -> ERR_TAXCODE_EXISTS
            var (badDup, errDup, _) = await svc.CreateStandardRegistrationAsync(ValidNnt(), ValidReg(), "123456", "123456");
            Assert.False(badDup);
            Assert.Contains("ERR_TAXCODE_EXISTS", errDup);
        }
    }

    [Fact]
    public async Task Wave3_CreateMaster_4StepWizard_PayAndLater()
    {
        var (db, svc, conn) = NewSvc(); using (conn)
        {
            var nnt = new Nnt
            {
                Mst = "0101243150", Name = "Cty Wizard Master", ShortName = "WIZARD_M",
                PresentBy = "Ông M", NntPosition = "Giám đốc", Address = "Hà Nội",
                ProvinceCode = "01", DistrictCode = "0101", GovTaxId = "10100",
                ContactName = "Minh", ContactPhone = "0909888777", Email = "minh@wizard.vn", DlCode = "VINATVAN"
            };
            var reg = new NetworkRegistration
            {
                PackageIds = "TVAN_1000", UserCode = "minh@wizard.vn", VerCode = "112233",
                IsAgreedTerms = true, TotalAmount = 1_500_000m, DiscountAmount = 150_000m, PaymentMethod = "VNPAY"
            };
            var (ok, _, created) = await svc.CreateMasterRegistrationAsync(nnt, reg, "pass123", "pass123", "kien");
            Assert.True(ok);
            Assert.Equal("CREATE_MASTER", created!.RegistrationType);
            Assert.Equal(1_350_000m, created.TotalAmountActual);

            // Thanh toán sau (Later) -> LATER
            var (okLater, _, laterReg) = await svc.DeferMasterOrderAsync(created.Id);
            Assert.True(okLater);
            Assert.Equal("LATER", laterReg!.OrderStatus);

            // Thanh toán (CreatePayment) -> PAID & kích hoạt NNT
            var (okPay, _, paidReg) = await svc.PayMasterOrderAsync(created.Id, "BANK");
            Assert.True(okPay);
            Assert.Equal("PAID", paidReg!.OrderStatus);
            Assert.Equal(RegStatus.Registered, paidReg.Nnt!.RegStatus);
        }
    }

    [Fact]
    public async Task Wave3_MstNntUpdate_PartialNoWipe_CheckForm8Guards_AndCksPath()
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

            // 2. CheckForm full guards khi thiếu NNTPosition/ProvinceCode/DateOfBirth
            var (badFull, errFull, _) = await svc.UpdateNntProfileAsync(nntId, new NntProfileInput { Name = "Cty Gốc", Address = "HN", PresentBy = "Ông A", Gender = "1" }, requireFullFields: true);
            Assert.False(badFull);
            Assert.Contains("NNTPosition", errFull);

            // 3. Partial PUT chỉ cập nhật TradeName, TctStatus, PackageCode, CaNumber -> không wipe cột cũ
            var (okUpd, _, upd) = await svc.UpdateNntProfileAsync(nntId, new NntProfileInput
            {
                TradeName = "GOC TRADING",
                TctStatus = "1",
                CaNumber = "CA-NEW-01"
            }, requireFullFields: false, "kien");
            Assert.True(okUpd);
            Assert.Equal("GOC TRADING", upd!.TradeName);
            Assert.Equal("CA-NEW-01", upd.CaNumber);
            Assert.Equal("PRO_1000", upd.PackageCode);
            Assert.Equal("123456", upd.AccNo);

            // 4. CKS có CTSPath + CTSPwd
            var (okCks, _, cks) = await svc.AddNntCksAsync(nntId, new NntCks { CaNumber = "SERI-999", CaOrg = "VNPT-CA", CtsPath = "cert/0101243150.pfx", CtsPwd = "1234" });
            Assert.True(okCks);
            Assert.Equal("cert/0101243150.pfx", cks!.CtsPath);
            var (okLock, _, locked) = await svc.LockNntAsync(nntId, true, "kien");
            Assert.True(okLock);
            Assert.Equal("0", locked!.FlagActive);
        }
    }

    [Fact]
    public async Task Wave3_TempInvoiceCreateReportbro_SellerSnapshot_TemplateAndLifecycle()
    {
        var (db, svc, conn) = NewSvc(); using (conn)
        {
            var (_, _, nntId) = await svc.CreateNntAsync(new Nnt
            {
                Mst = "0101243150", Name = "Cty Mẫu", Address = "Hà Nội", NntPhone = "0241234567",
                NntFax = "0241234568", Email = "mau@cty.vn", Website = "https://cty.vn", AccNo = "112233", BankName = "VCB"
            });

            // 1. BuildReportbroTemplateAsync nạp theo InvoiceTGroupCode & NntId
            var tplJson = await svc.BuildReportbroTemplateAsync("INVOICETEMGROUP_CUSTOMIZE_02GTTT", nntId);
            Assert.Contains("0101243150", tplJson);
            Assert.Contains("BÁN HÀNG", tplJson);

            // 2. Tạo mẫu tự snapshot 9 cột seller từ Nnt
            var (ok, _, created) = await svc.CreateTempInvoiceAsync(new TempInvoice
            {
                NntId = nntId, TInvoiceCode = "RB-W3-01", TInvoiceName = "Mẫu GTGT W3",
                InvoiceTGroupCode = "INVOICETEMGROUP_CUSTOMIZE", FlagStyleComma = "1", FlagActive = "1"
            }, "kien");
            Assert.True(ok);
            Assert.Equal("0101243150", created!.Mst);
            Assert.Equal("Cty Mẫu", created.NntName);
            Assert.Equal("VCB", created.NntBankName);

            // 3. Partial PUT chỉ sửa Note -> KHÔNG wipe InvoiceTGroupCode/FlagStyleComma/FlagActive
            var (okUpd, _, upd) = await svc.UpdateTempInvoiceAsync(created.Id, new TempInvoiceUpdateInput { Note = "Đã kiểm tra" }, "kien");
            Assert.True(okUpd);
            Assert.Equal("INVOICETEMGROUP_CUSTOMIZE", upd!.InvoiceTGroupCode);
            Assert.Equal("1", upd.FlagStyleComma);
            Assert.Equal("1", upd.FlagActive);

            // 4. Lifecycle: Issued -> InActive -> Cancel (chặn phát hành lại sau Cancel)
            var (okIss, _, iss) = await svc.IssuedTempInvoiceAsync(created.Id, DateTime.Today, "kien");
            Assert.True(okIss);
            Assert.Equal("ISSUED", iss!.Status);

            var (okInact, _, inact) = await svc.InActiveTempInvoiceAsync(created.Id, "0", "kien");
            Assert.True(okInact);
            Assert.Equal("INACTIVE", inact!.Status);
            Assert.Equal("0", inact.FlagActive);

            var (okCan, _, can) = await svc.CancelTempInvoiceAsync(created.Id, "Hết hiệu lực", "kien");
            Assert.True(okCan);
            Assert.Equal("CANCEL", can!.Status);

            var (badReIss, _, _) = await svc.IssuedTempInvoiceAsync(created.Id, DateTime.Today, "kien");
            Assert.False(badReIss);
        }
    }

    // ===== Wave 4 Unit Tests (6 screens) =====
    [Fact]
    public async Task Wave4_CreateNetworkNoCreateOrg_LinksExistingOrgWithoutCreatingNewOrg()
    {
        var (db, svc, conn) = NewSvc(); using (conn)
        {
            var parentOrg = new Org { Name = "Tập đoàn Cha", ShortName = "PARENT", ApiKey = "k_parent" };
            db.Orgs.Add(parentOrg);
            await db.SaveChangesAsync();
            int orgCountBefore = await db.Orgs.IgnoreQueryFilters().CountAsync();

            Nnt ValidNnt() => new()
            {
                Mst = "0101243150", Name = "Chi nhánh Mới", ShortName = "CN_MOI",
                PresentBy = "Ông B", NntPosition = "GĐ", Address = "Hà Nội",
                ProvinceCode = "01", DistrictCode = "0101", GovTaxId = "10100",
                ContactName = "Chị C", ContactPhone = "0901112223", Email = "c@cn.vn", DlCode = "VINATVAN"
            };

            // Case âm: thiếu ParentOrgId -> ERR_PARENTORG_REQUIRED
            var (badParent, errParent, _) = await svc.CreateNetworkNoCreateOrgAsync(ValidNnt(), new NetworkRegistration { PackageIds = "TVAN_1000", IsAgreedTerms = true });
            Assert.False(badParent);
            Assert.Contains("ERR_PARENTORG_REQUIRED", errParent);

            // Case dương: gắn kết ParentOrgId mà không tạo mới Org
            var (ok, _, reg) = await svc.CreateNetworkNoCreateOrgAsync(ValidNnt(), new NetworkRegistration
            {
                ParentOrgId = parentOrg.Id,
                InosNetworkCode = "NET_PARENT",
                PackageIds = "TVAN_1000",
                TotalAmount = 1_500_000m,
                IsAgreedTerms = true
            }, "kien");
            Assert.True(ok);
            Assert.Equal("NETWORK_NO_ORG", reg!.RegistrationType);
            Assert.Equal(parentOrg.Id, reg.ParentOrgId);
            Assert.Null(reg.CreatedOrgId);
            Assert.Equal(orgCountBefore, await db.Orgs.IgnoreQueryFilters().CountAsync());
        }
    }

    [Fact]
    public async Task Wave4_BuyPackage_CreatePayCancel_UpdatesNntQuota()
    {
        var (db, svc, conn) = NewSvc(); using (conn)
        {
            var (_, _, nntId) = await svc.CreateNntAsync(new Nnt { Mst = "0101243150", Name = "Cty Mua Gói", QtyLicense = 1 });
            var pkg = new ServicePackage { PackageCode = "TVAN_1000", PackageName = "Gói 1000 HĐ", InvoiceQuantity = 1000, DurationMonths = 12, UnitPrice = 1_500_000m, VatRate = 10m, IsDiscountable = true, IsActive = true };
            db.ServicePackages.Add(pkg);
            await db.SaveChangesAsync();

            var activePkgs = await svc.ServicePackagesAsync(activeOnly: true);
            Assert.Single(activePkgs);

            // Case âm: MST sai checksum -> ERR_TAXCODE_INVALID; MST hợp lệ nhưng chưa có trong NNT -> ERR_TAXCODE_NOT_EXISTS
            var (badChecksum, errChecksum, _) = await svc.CreatePackageOrderAsync(new PackageOrderCreateInput { TaxCode = "0312345678", PackageId = pkg.Id });
            Assert.False(badChecksum);
            Assert.Contains("ERR_TAXCODE_INVALID", errChecksum);

            var (badTax, errTax, _) = await svc.CreatePackageOrderAsync(new PackageOrderCreateInput { TaxCode = "0312345673", PackageId = pkg.Id });
            Assert.False(badTax);
            Assert.Contains("ERR_TAXCODE_NOT_EXISTS", errTax);

            // Tạo đơn với giảm giá tường minh -> TotalAmount - DiscountAmount = TotalPrice (canonical không tự cộng VAT 10%)
            var (ok, _, ord) = await svc.CreatePackageOrderAsync(new PackageOrderCreateInput
            {
                TaxCode = "0101243150", PackageId = pkg.Id, Quantity = 1, DiscountCode = "PROMO", DiscountAmount = 150_000m, PaymentMethod = "VNPAY"
            }, "kien");
            Assert.True(ok);
            Assert.Equal(150_000m, ord!.DiscountAmount);
            Assert.Equal(1_350_000m, ord.TotalPrice); // 1.5M - 150k = 1.35M

            // Thanh toán -> PAID + cộng 1000 HĐ vào NNT
            var (okPay, _, paid) = await svc.PayPackageOrderAsync(ord.Id, "BANK", "kien");
            Assert.True(okPay);
            Assert.Equal(1, paid!.PaymentStatus);
            Assert.Equal(1001, (await svc.GetNntAsync(nntId))!.QtyLicense);

            // Thanh toán lại -> ERR_ORDER_EXISTS
            var (badPayAgain, errAgain, _) = await svc.PayPackageOrderAsync(ord.Id);
            Assert.False(badPayAgain);
            Assert.Contains("ERR_ORDER_EXISTS", errAgain);
        }
    }

    [Fact]
    public async Task Wave4_DmsHoaDonCho_CreateApproveIssue_CreatesRealInvoice()
    {
        var (db, svc, conn) = NewSvc(); using (conn)
        {
            var (_, _, nntId) = await svc.CreateNntAsync(new Nnt { Mst = "0101243150", Name = "Cty DMS", QtyLicense = 5 });
            await svc.RegisterNntAsync(nntId);

            var (ok, _, dms) = await svc.CreateDmsInvoiceAsync(new DmsInvoice
            {
                RefId = "DMS-001", TaxCode = "0101243150", BuyerName = "Anh Dũng", BuyerUnitName = "Cty Mua DMS",
                TotalAmountWithoutVat = 20_000_000m, VatRate = 10m
            }, "dms");
            Assert.True(ok);
            Assert.Equal(22_000_000m, dms!.TotalAmount);

            var (okApp, _, app) = await svc.ApproveDmsInvoiceAsync(dms.Id, "kien");
            Assert.True(okApp);
            Assert.Equal(1, app!.Status);

            var (okIss, _, issuedDms, inv) = await svc.IssueDmsInvoiceAsync(dms.Id, "CA-DMS-01", "kien");
            Assert.True(okIss);
            Assert.Equal(3, issuedDms!.Status);
            Assert.NotNull(inv);
            Assert.Equal(InvoiceStatus.Accepted, inv!.Status);

            // Chặn xóa sau khi đã phát hành (ERR_STATUS_LOCKED)
            var (badDel, errDel) = await svc.DeleteDmsInvoiceAsync(dms.Id);
            Assert.False(badDel);
            Assert.Contains("ERR_STATUS_LOCKED", errDel);
        }
    }

    [Fact]
    public async Task Wave4_MauNVAT_Tt78Guards_DuplicateAndActivate()
    {
        var (db, svc, conn) = NewSvc(); using (conn)
        {
            await svc.CreateNntAsync(new Nnt { Mst = "0101243150", Name = "Cty Mẫu NVAT" });

            // Sai ký hiệu TT78
            var (badSer, errSer, _) = await svc.CreateInvoiceTemplateConfigAsync(new InvoiceTemplateConfig
            {
                TaxCode = "0101243150", TemplateName = "Mẫu sai", InvoiceTemplate = "1", InvoiceSeries = "AB"
            });
            Assert.False(badSer);
            Assert.Contains("ERR_TEMPLATE_CODE_INVALID", errSer);

            // Tạo hợp lệ
            var (ok1, _, t1) = await svc.CreateInvoiceTemplateConfigAsync(new InvoiceTemplateConfig
            {
                TaxCode = "0101243150", TemplateCode = "NVAT_1", TemplateName = "Mẫu 1", InvoiceTemplate = "1", InvoiceSeries = "1C26TAA", IsDefault = true
            }, "kien");
            Assert.True(ok1);

            // Trùng mẫu số + ký hiệu -> ERR_SERIES_DUPLICATE
            var (badDup, errDup, _) = await svc.CreateInvoiceTemplateConfigAsync(new InvoiceTemplateConfig
            {
                TaxCode = "0101243150", TemplateCode = "NVAT_2", TemplateName = "Mẫu trùng", InvoiceTemplate = "1", InvoiceSeries = "1C26TAA"
            });
            Assert.False(badDup);
            Assert.Contains("ERR_SERIES_DUPLICATE", errDup);

            // Tạo mẫu 2 và kích hoạt mặc định -> t1 tự động unset IsDefault
            var (ok2, _, t2) = await svc.CreateInvoiceTemplateConfigAsync(new InvoiceTemplateConfig
            {
                TaxCode = "0101243150", TemplateCode = "NVAT_2", TemplateName = "Mẫu 2", InvoiceTemplate = "1", InvoiceSeries = "1C26TAB", IsDefault = false
            }, "kien");
            Assert.True(ok2);
            await svc.ActivateInvoiceTemplateConfigAsync(t2!.Id, setDefault: true);
            Assert.False((await svc.GetInvoiceTemplateConfigAsync(t1!.Id))!.IsDefault);
            Assert.True((await svc.GetInvoiceTemplateConfigAsync(t2.Id))!.IsDefault);
        }
    }

    [Fact]
    public async Task Wave4_InvoiceOut_InputInvoiceFilterAndPartialUpdate()
    {
        var (db, svc, conn) = NewSvc(); using (conn)
        {
            await svc.CreateNntAsync(new Nnt { Mst = "0101243150", Name = "Cty Bên Mua" });

            var (ok, _, created) = await svc.CreateInvoiceInputAsync(new InvoiceInput
            {
                Mst = "0312345673", NntFullName = "Nhà cung cấp ABC", CustomerMst = "0101243150",
                FormNo = "1", Sign = "1C26TAB", InvoiceNo = "00000123",
                TotalValInvoice = 10_000_000m, TotalValVat = 1_000_000m
            }, "kien");
            Assert.True(ok);
            Assert.Equal(11_000_000m, created!.TotalValPmt);

            // Lọc exact CustomerMst & LIKE NntFullName
            var found = await svc.InvoiceInputsAsync(new InvoiceInputFilter { CustomerMst = "0101243150", NntFullName = "abc" });
            Assert.Single(found);

            // Partial update chỉ sửa Remark -> không wipe TotalValInvoice
            var (okUpd, _, upd) = await svc.UpdateInvoiceInputAsync(created.Id, new InvoiceInputUpdateInput { Remark = "Đã kiểm" }, "kien");
            Assert.True(okUpd);
            Assert.Equal(10_000_000m, upd!.TotalValInvoice);
            Assert.Equal("Đã kiểm", upd.Remark);
        }
    }

    [Fact]
    public async Task Wave4_RptInvoiceResultUsed_AggregatesAndBuildsXml()
    {
        var (db, svc, conn) = NewSvc(); using (conn)
        {
            var (_, _, nntId) = await svc.CreateNntAsync(new Nnt { Mst = "0101243150", Name = "Cty Báo Cáo" });
            await svc.RegisterNntAsync(nntId);
            await svc.CreateTempInvoiceAsync(new TempInvoice
            {
                NntId = nntId, TInvoiceCode = "RB-RPT", TInvoiceName = "Dải 1",
                InvoiceType = "01GTKT", FormNo = "1", Symbol = "1C26TAA", StartInvoiceNo = 1, EndInvoiceNo = 100
            });
            var (_, _, invId) = await svc.CreateInvoiceAsync(new Invoice
            {
                NntId = nntId, FormNo = "1", Symbol = "1C26TAA", No = "00000001", BuyerName = "Mua", Amount = 5_000_000m, IssuedDate = DateTime.Today
            });
            await svc.TransmitAsync(invId);

            var rows = await svc.GetInvoiceUsageReportAsync("0101243150", "01GTKT", "1", "1C26TAA", DateTime.Today.AddDays(-1), DateTime.Today);
            Assert.Single(rows);
            Assert.Equal(100, rows[0].K1TongSo);
            Assert.Equal(1, rows[0].K2TotalUsed);
            Assert.Equal(99, rows[0].K3EndPeriodRemain);

            var xml = svc.BuildInvoiceUsageReportXml(rows, "0101243150", "Cty Báo Cáo", DateTime.Today.AddDays(-1), DateTime.Today);
            Assert.Contains("<maTKhai>102</maTKhai>", xml);
            Assert.Contains("<ChiTiet id=\"ID_1\">", xml);
            Assert.Contains("<soDaSDung>1</soDaSDung>", xml);
            Assert.Contains("<tongCongSDung>1</tongCongSDung>", xml);
        }
    }
}
