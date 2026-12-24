using Microsoft.EntityFrameworkCore;
using MiniTVAN.Models;
namespace MiniTVAN.Data;

public static partial class Seeder
{
    public static async Task SeedAsync(AppDbContext db, bool production = false)
    {
        await db.Database.EnsureCreatedAsync();
        await VinaCore.Data.VinaEfSchemaHealer.EnsureSchemaAsync(db);
        await MigrateSqliteAutoAsync(db);
        await MigratePostgresAsync(db);

        if (!await db.Orgs.AnyAsync(o => o.Id == TenantContext.DefaultOrgId))
        {
            db.Orgs.Add(new Org
            {
                Id = TenantContext.DefaultOrgId,
                Name = "Demo TVAN",
                ShortName = "DEMO_TVAN",
                ApiKey = TenantContext.DefaultApiKey
            });
            await db.SaveChangesAsync();
        }

        var aspEnv = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT");
        var isProd = !string.IsNullOrWhiteSpace(aspEnv) && aspEnv.Equals("Production", StringComparison.OrdinalIgnoreCase);
        if (isProd && Environment.GetEnvironmentVariable("ALLOW_DEMO_SEED") != "1")
            return; // Production: skip demo data (MST 0101243150) unless ALLOW_DEMO_SEED=1

        if (!await db.Nnts.AnyAsync())
        {
            var seller = new Nnt
            {
                Mst = "0101243150",
                Name = "Công ty CP Ô tô Đông Đô",
                ShortName = "DONGDO_AUTO",
                Address = "Số 18 Phạm Hùng, Nam Từ Liêm, Hà Nội",
                Email = "kt@dongdo.vn",
                RegStatus = RegStatus.Registered,
                RegisteredAt = DateTime.UtcNow.AddDays(-10),
                MstParent = "0100000001",
                BusinessRegNo = "0101243150-GPKD",
                PresentBy = "Nguyễn Minh Đức",
                NntPosition = "Tổng Giám đốc",
                PresentIdType = "CCCD",
                PresentIdNo = "001082001234",
                DateOfBirth = new DateTime(1982, 5, 15),
                Gender = "1",
                ProvinceCode = "01",
                DistrictCode = "0101",
                GovTaxId = "10100",
                NntMobile = "0912345678",
                NntPhone = "02437654321",
                RegisterStatus = NntRegisterStatuses.Approve,
                TctStatus = "1",
                AccNo = "0011001234567",
                AccHolder = "Công ty CP Ô tô Đông Đô",
                BankName = "Vietcombank — CN Sở Giao Dịch",
                CaNumber = "54010102030405060708090A0B0C",
                CaOrg = "VNPT-CA",
                CaEffDTimeUtcStart = "2025-01-01 00:00:00",
                CaEffDTimeUtcEnd = "2028-01-01 00:00:00",
                ContactName = "Phạm Thu Hằng",
                ContactPhone = "0988111222",
                Website = "https://dongdo.vn",
                BizType = "CP",
                BizFieldCode = "AUTO",
                BizSizeCode = "LARGE",
                DlCode = "VINATVAN",
                PackageCode = "TVAN_PRO_1000",
                NntType = "DN",
                QtyLicense = 5,
                FlagActive = "1"
            };
            var seller2 = new Nnt
            {
                Mst = "0312345678",
                Name = "Công ty TNHH Miền Nam",
                ShortName = "MIENNAM_CO",
                Address = "120 Nguyễn Thị Minh Khai, Q.3, TP.HCM",
                Email = "ketoan@miennam.vn",
                RegStatus = RegStatus.None,
                ProvinceCode = "79",
                DistrictCode = "7903",
                GovTaxId = "70100",
                PresentBy = "Lê Hoàng Nam",
                NntPosition = "Giám đốc",
                DateOfBirth = new DateTime(1985, 8, 20),
                Gender = "1",
                RegisterStatus = NntRegisterStatuses.Pending,
                DlCode = "VINATVAN",
                FlagActive = "1"
            };
            db.Nnts.AddRange(seller, seller2);
            await db.SaveChangesAsync();

            var inv1 = new Invoice
            {
                NntId = seller.Id,
                InvoiceCode = "INV202600001",
                InvoiceType = "01GTKT",
                TInvoiceCode = "MAU_01GTKT_001",
                FormNo = "1",
                Symbol = "1C26TAA",
                No = "00000001",
                SourceInvoiceCode = SourceInvoiceCodes.Root,
                InvoiceAdjType = InvoiceAdjTypes.Normal,
                FlagCktm = "0",
                CustomerNntCode = "KH001",
                BuyerName = "Nguyễn Văn A",
                CustomerNntBuyerName = "Nguyễn Văn A",
                BuyerMst = "8012345678",
                BuyerAddress = "Hà Nội",
                CustomerNntEmail = "nguyenvana@example.vn",
                CustomerNntPhone = "0904123456",
                PaymentMethodCode = "TMCK",
                CurrencyCode = "VND",
                CurrencyRate = 1m,
                Amount = 500_000_000,
                VatRate = 10,
                ValGoodsVat10 = 500_000_000,
                ValVat10 = 50_000_000,
                IssuedDate = DateTime.Today.AddDays(-5),
                Status = InvoiceStatus.Accepted,
                TctCode = "0026082512345678",
                SentAt = DateTime.UtcNow.AddDays(-5)
            };
            var inv2 = new Invoice
            {
                NntId = seller.Id,
                InvoiceCode = "INV202600002",
                InvoiceType = "01GTKT",
                TInvoiceCode = "MAU_01GTKT_001",
                FormNo = "1",
                Symbol = "1C26TAA",
                No = "00000002",
                SourceInvoiceCode = SourceInvoiceCodes.Root,
                InvoiceAdjType = InvoiceAdjTypes.Normal,
                FlagCktm = "0",
                CustomerNntCode = "KH002",
                BuyerName = "Trần Thị B",
                CustomerNntBuyerName = "Trần Thị B",
                BuyerAddress = "Hải Phòng",
                PaymentMethodCode = "TM",
                CurrencyCode = "VND",
                CurrencyRate = 1m,
                Amount = 30_000_000,
                VatRate = 10,
                ValGoodsVat10 = 30_000_000,
                ValVat10 = 3_000_000,
                TotalValPmt = 33_000_000,
                IssuedDate = DateTime.Today.AddDays(-1),
                Status = InvoiceStatus.Draft
            };
            var inv3 = new Invoice
            {
                NntId = seller.Id,
                InvoiceCode = "CKTM202600001",
                InvoiceType = "01GTKT",
                TInvoiceCode = "MAU_01GTKT_CKTM",
                InvoiceTGroupCode = "MAUNVAT",
                FormNo = "1",
                Symbol = "1C26TAA",
                No = "00000003",
                SourceInvoiceCode = SourceInvoiceCodes.Root,
                InvoiceAdjType = InvoiceAdjTypes.Normal,
                FlagCktm = "1",
                DeclareNo = "BK-CKTM-2026-001",
                DeclareDate = DateTime.Today.ToString("yyyy-MM-dd"),
                CustomerNntCode = "KH001",
                BuyerName = "Nguyễn Văn A",
                CustomerNntBuyerName = "Nguyễn Văn A",
                BuyerMst = "8012345678",
                BuyerAddress = "Hà Nội",
                CustomerNntEmail = "nguyenvana@example.vn",
                EmailSend = "nguyenvana@example.vn",
                CustomerNntPhone = "0904123456",
                PaymentMethodCode = "TMCK",
                CurrencyCode = "VND",
                CurrencyRate = 1m,
                Amount = 5_000_000,
                VatRate = 10,
                TotalValDiscount = 5_000_000,
                TotalValVatOverride = 500_000,
                TotalValPmt = 5_500_000,
                ValGoodsVat10 = 5_000_000,
                ValVat10 = 500_000,
                IssuedDate = DateTime.Today,
                Status = InvoiceStatus.Draft,
                CreateBy = "seed",
                Details = new List<InvoiceDtl>
                {
                    new()
                    {
                        Idx = 1, Stt = 1, InvoiceDtlType = InvoiceDtlTypes.Discount,
                        SpecCode = "CKTM01", SpecName = "Chiết khấu thương mại doanh số Q4/2026",
                        UnitName = "Lần", Qty = 1, UnitPrice = 5_000_000,
                        ValInvoice = 5_000_000, VatRateCode = "VAT10", VatRate = 10, VatDesc = "10%",
                        ValTax = 500_000, ValAfterTax = 5_500_000
                    }
                }
            };
            db.Invoices.AddRange(inv1, inv2, inv3);
            await db.SaveChangesAsync();

            db.Messages.AddRange(
                new TranMessage { InvoiceId = inv1.Id, NntId = seller.Id, Type = MsgType.SendInvoice, Dir = MsgDir.Out, Code = "300", Text = "Gửi HĐ 1C26TAA-00000001", CreatedAt = DateTime.UtcNow.AddDays(-5) },
                new TranMessage { InvoiceId = inv1.Id, NntId = seller.Id, Type = MsgType.SendInvoice, Dir = MsgDir.In, Code = "202", Text = "TCT cấp mã: 0026082512345678", CreatedAt = DateTime.UtcNow.AddDays(-5) });
            await db.SaveChangesAsync();
        }

        // Seed độc lập cho các bảng Wave 3 (idempotent với DB cũ đã có Nnts)
        if (!await db.NntCks.AnyAsync())
        {
            var primaryNnt = await db.Nnts.FirstOrDefaultAsync(n => n.Mst == "0101243150") ?? await db.Nnts.FirstOrDefaultAsync();
            if (primaryNnt != null)
            {
                db.NntCks.Add(new NntCks
                {
                    NntId = primaryNnt.Id,
                    CaNumber = primaryNnt.CaNumber ?? "54010102030405060708090A0B0C",
                    CaOrg = primaryNnt.CaOrg ?? "VNPT-CA",
                    Subject = $"CN={primaryNnt.Name}, MST={primaryNnt.Mst}",
                    CaEffDTimeUtcStart = primaryNnt.CaEffDTimeUtcStart ?? "2025-01-01 00:00:00",
                    CaEffDTimeUtcEnd = primaryNnt.CaEffDTimeUtcEnd ?? "2028-01-01 00:00:00",
                    CtsPath = "cert/0101243150.pfx",
                    CtsPwd = "",
                    FlagActive = "1"
                });
                await db.SaveChangesAsync();
            }
        }

        if (!await db.TempInvoices.AnyAsync())
        {
            var primaryNnt = await db.Nnts.FirstOrDefaultAsync(n => n.Mst == "0101243150") ?? await db.Nnts.FirstOrDefaultAsync();
            db.TempInvoices.Add(new TempInvoice
            {
                NntId = primaryNnt?.Id,
                TInvoiceCode = "MAU_01GTKT_RB01",
                TInvoiceName = "Mẫu hóa đơn GTGT ReportBro 01",
                InvoiceType = "01GTKT",
                FormNo = "1",
                Symbol = "1C26TAA",
                InvoiceTGroupCode = "INVOICETEMGROUP_CUSTOMIZE",
                BatchNo = "QDPH-2026-001",
                StartInvoiceNo = 1,
                EndInvoiceNo = 5000,
                LastInvoiceNo = 3,
                QtyUsed = 3,
                QtyRemain = 4997,
                FlagCqtCode = "C",
                FlagStyleComma = "0",
                FlagActive = "1",
                Status = "ISSUED",
                EffDateStart = DateTime.Today.AddDays(-10),
                ReportbroJson = "{\"version\":2,\"documentProperties\":{\"pageFormat\":\"A4\",\"unit\":\"mm\",\"orientation\":\"portrait\"},\"docElements\":[{\"elementType\":\"text\",\"id\":1,\"content\":\"HÓA ĐƠN GIÁ TRỊ GIA TĂNG (MẪU REPORTBRO)\"}],\"parameters\":[]}",
                Mst = primaryNnt?.Mst ?? "0101243150",
                NntName = primaryNnt?.Name ?? "Công ty CP Ô tô Đông Đô",
                NntAddress = primaryNnt?.Address,
                NntPhone = primaryNnt?.NntPhone,
                NntFax = primaryNnt?.NntFax,
                NntEmail = primaryNnt?.Email,
                NntWebsite = primaryNnt?.Website,
                NntAccNo = primaryNnt?.AccNo,
                NntBankName = primaryNnt?.BankName,
                Note = "Mẫu hóa đơn GTGT khởi tạo ReportBro",
                CreateBy = "seed"
            });
            await db.SaveChangesAsync();
        }

        // Seed độc lập cho các bảng Wave 4 (idempotent với DB cũ)
        if (!await db.ServicePackages.AnyAsync())
        {
            db.ServicePackages.AddRange(
                new ServicePackage { PackageCode = "TVAN_300", PackageName = "Gói Q-Invoice 300 HĐĐT", Description = "Phát hành 300 hóa đơn điện tử chuẩn TT78/2021, lưu trữ 10 năm", InvoiceQuantity = 300, DurationMonths = 12, UnitPrice = 690_000m, VatRate = 10m, LicenseType = "INVOICE", IsDiscountable = true, IsActive = true },
                new ServicePackage { PackageCode = "TVAN_1000", PackageName = "Gói Q-Invoice 1.000 HĐĐT", Description = "Phát hành 1.000 hóa đơn điện tử, hỗ trợ kết nối DMS & ERP", InvoiceQuantity = 1000, DurationMonths = 12, UnitPrice = 1_500_000m, VatRate = 10m, LicenseType = "INVOICE", IsDiscountable = true, IsActive = true },
                new ServicePackage { PackageCode = "TVAN_5000", PackageName = "Gói Q-Invoice 5.000 HĐĐT", Description = "Phát hành 5.000 hóa đơn điện tử đa chi nhánh", InvoiceQuantity = 5000, DurationMonths = 24, UnitPrice = 4_800_000m, VatRate = 10m, LicenseType = "INVOICE", IsDiscountable = true, IsActive = true },
                new ServicePackage { PackageCode = "TVAN_CA_HSM", PackageName = "Chứng thư số HSM ký tốc độ cao", Description = "Ký số tập trung qua API / DMS không cần USB Token", InvoiceQuantity = 0, DurationMonths = 12, UnitPrice = 1_800_000m, VatRate = 10m, LicenseType = "HSM", IsDiscountable = false, IsActive = true }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.PackageOrders.AnyAsync())
        {
            var primaryNnt = await db.Nnts.FirstOrDefaultAsync(n => n.Mst == "0101243150") ?? await db.Nnts.FirstOrDefaultAsync();
            var pkg = await db.ServicePackages.FirstOrDefaultAsync(p => p.PackageCode == "TVAN_1000") ?? await db.ServicePackages.FirstOrDefaultAsync();
            if (primaryNnt != null && pkg != null)
            {
                db.PackageOrders.Add(new PackageOrder
                {
                    NntId = primaryNnt.Id,
                    TaxCode = primaryNnt.Mst,
                    OrderCode = "ORD202600001",
                    PackageId = pkg.Id,
                    PackageCode = pkg.PackageCode,
                    PackageName = pkg.PackageName,
                    Quantity = 1,
                    InvoiceQuantity = pkg.InvoiceQuantity,
                    DurationMonths = pkg.DurationMonths,
                    UnitPrice = pkg.UnitPrice,
                    SubTotal = pkg.UnitPrice,
                    VatRate = pkg.VatRate,
                    VatAmount = Math.Round(pkg.UnitPrice * pkg.VatRate / 100m, 0),
                    TotalPrice = Math.Round(pkg.UnitPrice * (1 + pkg.VatRate / 100m), 0),
                    OrderDate = DateTime.UtcNow.AddDays(-10),
                    PaymentMethod = "BANK",
                    PaymentStatus = 1,
                    ActivationDate = DateTime.UtcNow.AddDays(-10),
                    ExpiryDate = DateTime.UtcNow.AddDays(-10).AddMonths(pkg.DurationMonths),
                    InvoiceBuyerName = primaryNnt.Name,
                    InvoiceBuyerTaxCode = primaryNnt.Mst,
                    InvoiceBuyerAddress = primaryNnt.Address,
                    InvoiceBuyerEmail = primaryNnt.Email,
                    Remark = "Đơn hàng khởi tạo gói cước mặc định",
                    CreateBy = "seed"
                });
                await db.SaveChangesAsync();
            }
        }

        if (!await db.DmsInvoices.AnyAsync())
        {
            var primaryNnt = await db.Nnts.FirstOrDefaultAsync(n => n.Mst == "0101243150") ?? await db.Nnts.FirstOrDefaultAsync();
            if (primaryNnt != null)
            {
                db.DmsInvoices.AddRange(
                    new DmsInvoice
                    {
                        NntId = primaryNnt.Id,
                        RefId = "DMS-2026-0001",
                        TransactionId = "TXN-DMS-20260001",
                        TaxCode = primaryNnt.Mst,
                        InvoiceTemplate = "1",
                        InvoiceSeries = "1C26TAA",
                        InvoiceNo = "00000101",
                        InvoiceDate = DateTime.Today,
                        BuyerTaxCode = "0312345678",
                        BuyerName = "Nguyễn Hoàng Minh",
                        BuyerUnitName = "Công ty TNHH Miền Nam",
                        BuyerAddress = "120 Nguyễn Thị Minh Khai, Q.3, TP.HCM",
                        BuyerEmail = "ketoan@miennam.vn",
                        TotalAmountWithoutVat = 45_000_000m,
                        VatRate = 10m,
                        TotalVatAmount = 4_500_000m,
                        TotalAmount = 49_500_000m,
                        Status = 0,
                        SourceType = "DMS",
                        CreateBy = "seed"
                    },
                    new DmsInvoice
                    {
                        NntId = primaryNnt.Id,
                        RefId = "DMS-2026-0002",
                        TransactionId = "TXN-DMS-20260002",
                        TaxCode = primaryNnt.Mst,
                        InvoiceTemplate = "1",
                        InvoiceSeries = "1C26TAA",
                        InvoiceNo = "00000102",
                        InvoiceDate = DateTime.Today.AddDays(-1),
                        BuyerTaxCode = "8012345678",
                        BuyerName = "Trần Minh Tuấn",
                        BuyerUnitName = "Công ty CP Thương mại Hà Thành",
                        BuyerAddress = "25 Lý Thường Kiệt, Hoàn Kiếm, Hà Nội",
                        BuyerEmail = "tuan.tm@hathanh.vn",
                        TotalAmountWithoutVat = 18_000_000m,
                        VatRate = 8m,
                        TotalVatAmount = 1_440_000m,
                        TotalAmount = 19_440_000m,
                        Status = 1,
                        SourceType = "DMS",
                        CreateBy = "seed"
                    }
                );
                await db.SaveChangesAsync();
            }
        }

        if (!await db.InvoiceTemplateConfigs.AnyAsync())
        {
            var primaryNnt = await db.Nnts.FirstOrDefaultAsync(n => n.Mst == "0101243150") ?? await db.Nnts.FirstOrDefaultAsync();
            if (primaryNnt != null)
            {
                db.InvoiceTemplateConfigs.AddRange(
                    new InvoiceTemplateConfig
                    {
                        NntId = primaryNnt.Id,
                        TaxCode = primaryNnt.Mst,
                        SellerName = primaryNnt.Name,
                        SellerAddress = primaryNnt.Address,
                        SellerPhone = primaryNnt.NntPhone,
                        SellerBankAccount = $"{primaryNnt.AccNo} - {primaryNnt.BankName}",
                        TemplateCode = "MAUNVAT_001",
                        TemplateName = "Mẫu hóa đơn GTGT nhiều thuế suất chuẩn TT78",
                        InvoiceTemplate = "1",
                        InvoiceSeries = "1C26TAA",
                        TemplateType = "C",
                        GroupCode = "MAUNVAT",
                        LogoPath = "/images/logo-dongdo.png",
                        BackgroundFile = "/images/bg-nvat-tt78.png",
                        FooterNote = "Đơn vị phát hành hóa đơn điện tử có mã CQT qua TVAN VinaTVAN",
                        IsDefault = true,
                        IsActive = true,
                        CreateBy = "seed"
                    },
                    new InvoiceTemplateConfig
                    {
                        NntId = primaryNnt.Id,
                        TaxCode = primaryNnt.Mst,
                        SellerName = primaryNnt.Name,
                        SellerAddress = primaryNnt.Address,
                        SellerPhone = primaryNnt.NntPhone,
                        SellerBankAccount = $"{primaryNnt.AccNo} - {primaryNnt.BankName}",
                        TemplateCode = "MAUNVAT_002",
                        TemplateName = "Mẫu hóa đơn GTGT không mã CQT (dự phòng)",
                        InvoiceTemplate = "1",
                        InvoiceSeries = "1K26TBB",
                        TemplateType = "K",
                        GroupCode = "MAUNVAT",
                        IsDefault = false,
                        IsActive = true,
                        CreateBy = "seed"
                    }
                );
                await db.SaveChangesAsync();
            }
        }

        if (!await db.InvoiceInputs.AnyAsync())
        {
            var primaryNnt = await db.Nnts.FirstOrDefaultAsync(n => n.Mst == "0101243150") ?? await db.Nnts.FirstOrDefaultAsync();
            db.InvoiceInputs.AddRange(
                new InvoiceInput
                {
                    NntId = primaryNnt?.Id,
                    InvoiceCode = "INP-2026-00001",
                    Mst = "0312345678",
                    NntFullName = "Công ty TNHH Miền Nam",
                    NntFullAddress = "120 Nguyễn Thị Minh Khai, Q.3, TP.HCM",
                    NntPhone = "02838221100",
                    NntEmail = "ketoan@miennam.vn",
                    CustomerMst = primaryNnt?.Mst ?? "0101243150",
                    CustomerNntCode = "CUST001",
                    CustomerNntName = primaryNnt?.Name ?? "Công ty CP Ô tô Đông Đô",
                    CustomerNntAddress = primaryNnt?.Address,
                    CustomerNntBuyerName = "Phạm Thu Hằng",
                    FormNo = "1",
                    Sign = "1C26TNM",
                    InvoiceNo = "00000456",
                    InvoiceDateUtc = DateTime.Today.AddDays(-3),
                    PaymentMethodCode = "CK",
                    CurrencyCode = "VND",
                    CurrencyRate = 1m,
                    TotalValInvoice = 20_000_000m,
                    TotalValVat = 2_000_000m,
                    TotalValPmt = 22_000_000m,
                    ValGoodsVat10 = 20_000_000m,
                    ValVat10 = 2_000_000m,
                    InvoiceVerifyCqtCode = "CQT-INP-88990011",
                    InvoiceStatus = "APPROVED",
                    Remark = "Hóa đơn đầu vào linh kiện tháng hiện tại",
                    CreateBy = "seed"
                },
                new InvoiceInput
                {
                    NntId = primaryNnt?.Id,
                    InvoiceCode = "INP-2026-00002",
                    Mst = "8012345678",
                    NntFullName = "Công ty CP Hạ tầng Số Việt",
                    NntFullAddress = "88 Láng Hạ, Đống Đa, Hà Nội",
                    CustomerMst = primaryNnt?.Mst ?? "0101243150",
                    CustomerNntCode = "CUST002",
                    CustomerNntName = primaryNnt?.Name ?? "Công ty CP Ô tô Đông Đô",
                    CustomerNntAddress = primaryNnt?.Address,
                    FormNo = "1",
                    Sign = "1C26THS",
                    InvoiceNo = "00000089",
                    InvoiceDateUtc = DateTime.Today.AddDays(-1),
                    PaymentMethodCode = "TMCK",
                    CurrencyCode = "VND",
                    CurrencyRate = 1m,
                    TotalValInvoice = 10_000_000m,
                    TotalValVat = 800_000m,
                    TotalValPmt = 10_800_000m,
                    ValGoodsVat8 = 10_000_000m,
                    ValVat8 = 800_000m,
                    InvoiceStatus = "PENDING",
                    Remark = "Hóa đơn dịch vụ hạ tầng chờ kiểm tra",
                    CreateBy = "seed"
                }
            );
            await db.SaveChangesAsync();
        }
        // Seed mẫu hóa đơn 1VAT / Basic / X20 nếu chưa có theo từng GroupCode
        var mainNnt = await db.Nnts.FirstOrDefaultAsync(n => n.Mst == "0101243150") ?? await db.Nnts.FirstOrDefaultAsync();
        if (mainNnt != null)
        {
            if (!await db.InvoiceTemplateConfigs.AnyAsync(t => t.GroupCode == "MAU1VAT"))
            {
                db.InvoiceTemplateConfigs.Add(new InvoiceTemplateConfig
                {
                    NntId = mainNnt.Id, TaxCode = mainNnt.Mst, SellerName = mainNnt.Name,
                    SellerAddress = mainNnt.Address, SellerPhone = mainNnt.NntPhone,
                    SellerBankAccount = $"{mainNnt.AccNo} - {mainNnt.BankName}",
                    TemplateCode = "MAU1VAT_001", TemplateName = "Mẫu hóa đơn GTGT 1 thuế suất (1VAT)",
                    InvoiceTemplate = "1", InvoiceSeries = "1C26T1V", TemplateType = "C", GroupCode = "MAU1VAT",
                    LogoPath = "/images/logo-1vat.png", FooterNote = "Mẫu hóa đơn 1VAT chuẩn TT78",
                    IsDefault = false, IsActive = true, CreateBy = "seed"
                });
                await db.SaveChangesAsync();
            }
            if (!await db.InvoiceTemplateConfigs.AnyAsync(t => t.GroupCode == "MAUBASIC"))
            {
                db.InvoiceTemplateConfigs.Add(new InvoiceTemplateConfig
                {
                    NntId = mainNnt.Id, TaxCode = mainNnt.Mst, SellerName = mainNnt.Name,
                    SellerAddress = mainNnt.Address, SellerPhone = mainNnt.NntPhone,
                    SellerBankAccount = $"{mainNnt.AccNo} - {mainNnt.BankName}",
                    TemplateCode = "MAUBASIC_001", TemplateName = "Mẫu hóa đơn cơ bản khổ A4 (MauBasic)",
                    InvoiceTemplate = "1", InvoiceSeries = "1C26TBS", TemplateType = "C", GroupCode = "MAUBASIC",
                    FooterNote = "Mẫu hóa đơn cơ bản A4", IsDefault = false, IsActive = true, CreateBy = "seed"
                });
                await db.SaveChangesAsync();
            }
            if (!await db.InvoiceTemplateConfigs.AnyAsync(t => t.GroupCode == "MAUKHX20"))
            {
                db.InvoiceTemplateConfigs.Add(new InvoiceTemplateConfig
                {
                    NntId = mainNnt.Id, TaxCode = mainNnt.Mst, SellerName = mainNnt.Name,
                    SellerAddress = mainNnt.Address, SellerPhone = mainNnt.NntPhone,
                    SellerBankAccount = $"{mainNnt.AccNo} - {mainNnt.BankName}",
                    TemplateCode = "MAUKHX20_001", TemplateName = "Mẫu hóa đơn song ngữ X20 (MauKHX20)",
                    InvoiceTemplate = "1", InvoiceSeries = "1C26TX2", TemplateType = "C", GroupCode = "MAUKHX20",
                    LogoPath = "/images/logoX20.png", BannerColor = "#228B22", InvoiceTitleEn = "V.A.T INVOICE",
                    FooterNote = "Song ngữ Việt - Anh chuẩn khách hàng X20", IsDefault = false, IsActive = true, CreateBy = "seed"
                });
                await db.SaveChangesAsync();
            }
        }

        if (!await db.CustomerNnts.AnyAsync())
        {
            var sellerNnt = mainNnt;
            db.CustomerNnts.AddRange(
                new CustomerNnt
                {
                    NntId = sellerNnt?.Id,
                    Mst = sellerNnt?.Mst ?? "0101243150",
                    CustomerNntCode = "KH001",
                    CustomerMst = "8012345678",
                    CustomerNntName = "Công ty TNHH Thương mại An Bình",
                    CustomerNntType = "DN",
                    CustomerNntAddress = "Số 45 Nguyễn Chí Thanh, Đống Đa, Hà Nội",
                    CustomerNntEmail = "ketoan@anbinh.vn",
                    CustomerNntPhone = "02437711223",
                    ContactName = "Nguyễn Văn A",
                    ContactPhone = "0904123456",
                    ContactEmail = "nguyenvana@anbinh.vn",
                    ProvinceCode = "01",
                    ProvinceName = "TP. Hà Nội",
                    DistrictCode = "0102",
                    DistrictName = "Quận Đống Đa",
                    AccNo = "190012345678",
                    BankName = "Techcombank CN Hà Nội",
                    FlagActive = "1",
                    LogLuBy = "seed",
                    LogLuDTimeUtc = DateTime.UtcNow
                },
                new CustomerNnt
                {
                    NntId = sellerNnt?.Id,
                    Mst = sellerNnt?.Mst ?? "0101243150",
                    CustomerNntCode = "KH002",
                    CustomerMst = "0312345678",
                    CustomerNntName = "Công ty TNHH Miền Nam",
                    CustomerNntType = "DN",
                    CustomerNntAddress = "120 Nguyễn Thị Minh Khai, Q.3, TP.HCM",
                    CustomerNntEmail = "ketoan@miennam.vn",
                    CustomerNntPhone = "02838221100",
                    ContactName = "Lê Hoàng Nam",
                    ContactPhone = "0909888777",
                    ContactEmail = "namlh@miennam.vn",
                    ProvinceCode = "79",
                    ProvinceName = "TP. Hồ Chí Minh",
                    DistrictCode = "7903",
                    DistrictName = "Quận 3",
                    FlagActive = "1",
                    LogLuBy = "seed",
                    LogLuDTimeUtc = DateTime.UtcNow
                }
            );
            await db.SaveChangesAsync();
        }

        // Seed Wave 6: InvoiceTempGroups, MstInvoiceNntTypes, InvoiceImportRows, DmsSignLogs + InvoiceDtls cho inv1
        if (!await db.InvoiceTempGroups.AnyAsync())
        {
            var sellerMst = mainNnt?.Mst ?? "0101243150";
            db.InvoiceTempGroups.AddRange(
                new InvoiceTempGroup
                {
                    InvoiceTGroupCode = "MAU1VAT", NetworkId = sellerMst, Mst = sellerMst,
                    VatType = "1VAT", TtType = "TT78",
                    InvoiceTGroupName = "Mẫu hóa đơn GTGT 1 thuế suất (TT78)",
                    InvoiceTGroupBody = "<Template type=\"1VAT\" standard=\"TT78\"/>",
                    FilePathThumbnail = "/images/thumb-1vat.png", SpecPrdType = "SPEC", FlagActive = "1"
                },
                new InvoiceTempGroup
                {
                    InvoiceTGroupCode = "MAUNVAT", NetworkId = sellerMst, Mst = sellerMst,
                    VatType = "NVAT", TtType = "TT78",
                    InvoiceTGroupName = "Mẫu hóa đơn GTGT nhiều thuế suất (NVAT)",
                    InvoiceTGroupBody = "<Template type=\"NVAT\" standard=\"TT78\"/>",
                    FilePathThumbnail = "/images/thumb-nvat.png", SpecPrdType = "SPEC", FlagActive = "1"
                },
                new InvoiceTempGroup
                {
                    InvoiceTGroupCode = "MAUKHX20", NetworkId = sellerMst, Mst = sellerMst,
                    VatType = "1VAT", TtType = "TT78",
                    InvoiceTGroupName = "Mẫu hóa đơn song ngữ Customer X20 (1VAT)",
                    InvoiceTGroupBody = "<Template type=\"1VAT\" bilingual=\"vi-en\"/>",
                    FilePathThumbnail = "/images/thumb-x20.png", SpecPrdType = "SPEC", FlagActive = "1"
                },
                new InvoiceTempGroup
                {
                    InvoiceTGroupCode = "INVOICETEMGROUP_CUSTOMIZE", NetworkId = sellerMst, Mst = sellerMst,
                    VatType = "1VAT", TtType = "TT78",
                    InvoiceTGroupName = "Mẫu hóa đơn tự thiết kế (ReportBro)",
                    InvoiceTGroupBody = "<Template type=\"CUSTOMIZE\" standard=\"TT78\"/>",
                    FilePathThumbnail = "/images/thumb-custom.png", SpecPrdType = "SPEC", FlagActive = "1"
                },
                new InvoiceTempGroup
                {
                    InvoiceTGroupCode = "MAU_TT32_01GTKT", NetworkId = sellerMst, Mst = sellerMst,
                    VatType = "1VAT", TtType = "TT32",
                    InvoiceTGroupName = "Mẫu hóa đơn GTGT truyền thống (TT32)",
                    InvoiceTGroupBody = "<Template type=\"1VAT\" standard=\"TT32\"/>",
                    FilePathThumbnail = "/images/thumb-tt32.png", SpecPrdType = "SPEC", FlagActive = "1"
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstInvoiceNntTypes.AnyAsync())
        {
            db.MstInvoiceNntTypes.AddRange(
                new MstInvoiceNntType { InvoiceNntTypeCode = "T", Desc = "Hóa đơn điện tử do doanh nghiệp đăng ký sử dụng (T)", TtType = "TT78", FlagActive = "1" },
                new MstInvoiceNntType { InvoiceNntTypeCode = "D", Desc = "Hóa đơn điện tử đặc thù không nhất thiết có đủ chỉ tiêu (D)", TtType = "TT78", FlagActive = "1" },
                new MstInvoiceNntType { InvoiceNntTypeCode = "L", Desc = "Hóa đơn điện tử cấp theo từng lần phát sinh của CQT (L)", TtType = "TT78", FlagActive = "1" },
                new MstInvoiceNntType { InvoiceNntTypeCode = "M", Desc = "Hóa đơn điện tử khởi tạo từ máy tính tiền (M)", TtType = "TT78", FlagActive = "1" },
                new MstInvoiceNntType { InvoiceNntTypeCode = "N", Desc = "Phiếu xuất kho kiêm vận chuyển nội bộ điện tử (N)", TtType = "TT78", FlagActive = "1" },
                new MstInvoiceNntType { InvoiceNntTypeCode = "B", Desc = "Phiếu xuất kho hàng gửi bán đại lý điện tử (B)", TtType = "TT78", FlagActive = "1" },
                new MstInvoiceNntType { InvoiceNntTypeCode = "G", Desc = "Tem, vé, thẻ điện tử là hóa đơn GTGT (G)", TtType = "TT78", FlagActive = "1" },
                new MstInvoiceNntType { InvoiceNntTypeCode = "H", Desc = "Tem, vé, thẻ điện tử là hóa đơn bán hàng (H)", TtType = "TT78", FlagActive = "1" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.InvoiceImportRows.AnyAsync())
        {
            db.InvoiceImportRows.AddRange(
                new InvoiceImportRow
                {
                    NntId = mainNnt?.Id,
                    BatchCode = "IMP-2026-001",
                    FileName = "bang_ke_hoa_don_thang10.xlsx",
                    Idx = 1,
                    InvoiceCode = "IMP20260001",
                    FormNo = "1",
                    Sign = "1C26TAA",
                    InvoiceDateUtc = DateTime.Today.ToString("yyyy-MM-dd"),
                    InvoiceStatus = "DRAFT",
                    CustomerNntCode = "KH001",
                    CustomerNntName = "Công ty TNHH Thương mại An Bình",
                    CustomerNntAddress = "Số 45 Nguyễn Chí Thanh, Đống Đa, Hà Nội",
                    CustomerNntBuyerName = "Nguyễn Văn A",
                    CustomerMst = "8012345678",
                    CustomerNntEmail = "nguyenvana@anbinh.vn",
                    EmailSend = "nguyenvana@anbinh.vn",
                    PaymentMethodCode = "TMCK",
                    CurrencyCode = "VND",
                    CurrencyRate = 1m,
                    SpecCode = "DV-TVAN",
                    SpecName = "Dịch vụ chữ ký số & hóa đơn điện tử năm 2026",
                    VatRateCode = "VAT10",
                    VatRate = 10m,
                    UnitCode = "GOI",
                    UnitName = "Gói",
                    UnitPrice = 2_000_000m,
                    Qty = 1m,
                    ValInvoice = 2_000_000m,
                    ValTax = 200_000m,
                    ValGoodsVat10 = 2_000_000m,
                    ValVat10 = 200_000m,
                    TotalValInvoice = 2_000_000m,
                    TotalValVat = 200_000m,
                    TotalValPmt = 2_200_000m,
                    ImportResult = "READY",
                    CreateBy = "seed"
                }
            );
            await db.SaveChangesAsync();
        }

        // Đảm bảo inv1 (INV202600001) có dòng chi tiết để render bản thể hiện 1VAT / X20 / MultiPage
        var seededInv1 = await db.Invoices.Include(i => i.Details).FirstOrDefaultAsync(i => i.InvoiceCode == "INV202600001");
        if (seededInv1 != null && seededInv1.Details.Count == 0)
        {
            db.InvoiceDtls.AddRange(
                new InvoiceDtl
                {
                    InvoiceId = seededInv1.Id, Idx = 1, Stt = 1, InvoiceDtlType = InvoiceDtlTypes.Goods,
                    ProductId = "OTO-SD-2026", ProductName = "Xe ô tô Sedan 1.5AT", SpecCode = "CAR01",
                    SpecName = "Xe ô tô con 5 chỗ ngồi Sedan 1.5AT màu trắng", UnitCode = "CHIEC", UnitName = "Chiếc",
                    Qty = 1m, UnitPrice = 480_000_000m, ValInvoice = 480_000_000m,
                    VatRateCode = "VAT10", VatRate = 10m, VatDesc = "10%", ValTax = 48_000_000m, ValAfterTax = 528_000_000m
                },
                new InvoiceDtl
                {
                    InvoiceId = seededInv1.Id, Idx = 2, Stt = 2, InvoiceDtlType = InvoiceDtlTypes.Fees,
                    SpecCode = "PK01", SpecName = "Phí đăng kiểm & gói phụ kiện chính hãng", UnitCode = "GOI", UnitName = "Gói",
                    Qty = 1m, UnitPrice = 20_000_000m, ValInvoice = 20_000_000m,
                    VatRateCode = "VAT10", VatRate = 10m, VatDesc = "10%", ValTax = 2_000_000m, ValAfterTax = 22_000_000m
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.DmsSignLogs.AnyAsync())
        {
            var firstDms = await db.DmsInvoices.FirstOrDefaultAsync();
            if (firstDms != null)
            {
                db.DmsSignLogs.Add(new DmsSignLog
                {
                    DmsInvoiceId = firstDms.Id,
                    OsDmsRefNo = firstDms.RefId,
                    InvoiceCode = firstDms.TransactionId,
                    Mst = firstDms.TaxCode,
                    SerialNumberCa = mainNnt?.CaNumber ?? "54010102030405060708090A0B0C",
                    CertSubject = $"CN={mainNnt?.Name ?? "Công ty CP Ô tô Đông Đô"}, MST={firstDms.TaxCode}",
                    SignStatus = "PENDING",
                    CreateBy = "seed"
                });
                await db.SaveChangesAsync();
            }
        }

        // Seed Wave 7: MstProvinces, MstDistricts, MstInvoiceTypes, PrdProductIds, InvoiceLicenses, PrmPromotions
        if (!await db.MstProvinces.AnyAsync())
        {
            db.MstProvinces.AddRange(
                new MstProvince { ProvinceCode = "01", ProvinceName = "Thành phố Hà Nội", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
                new MstProvince { ProvinceCode = "31", ProvinceName = "Thành phố Hải Phòng", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
                new MstProvince { ProvinceCode = "48", ProvinceName = "Thành phố Đà Nẵng", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
                new MstProvince { ProvinceCode = "79", ProvinceName = "Thành phố Hồ Chí Minh", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
                new MstProvince { ProvinceCode = "92", ProvinceName = "Thành phố Cần Thơ", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstDistricts.AnyAsync())
        {
            db.MstDistricts.AddRange(
                new MstDistrict { DistrictCode = "0101", ProvinceCode = "01", DistrictName = "Quận Ba Đình", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
                new MstDistrict { DistrictCode = "0102", ProvinceCode = "01", DistrictName = "Quận Hoàn Kiếm", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
                new MstDistrict { DistrictCode = "0119", ProvinceCode = "01", DistrictName = "Quận Nam Từ Liêm", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
                new MstDistrict { DistrictCode = "3101", ProvinceCode = "31", DistrictName = "Quận Hồng Bàng", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
                new MstDistrict { DistrictCode = "4801", ProvinceCode = "48", DistrictName = "Quận Hải Châu", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
                new MstDistrict { DistrictCode = "7901", ProvinceCode = "79", DistrictName = "Quận 1", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
                new MstDistrict { DistrictCode = "7903", ProvinceCode = "79", DistrictName = "Quận 3", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
                new MstDistrict { DistrictCode = "9201", ProvinceCode = "92", DistrictName = "Quận Ninh Kiều", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstInvoiceTypes.AnyAsync())
        {
            var sellerMst = mainNnt?.Mst ?? "0101243150";
            db.MstInvoiceTypes.AddRange(
                new MstInvoiceType { InvoiceType = "01GTKT", NetworkId = sellerMst, InvoiceTypeName = "Hóa đơn giá trị gia tăng", TtType = "TT78", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
                new MstInvoiceType { InvoiceType = "02GTTT", NetworkId = sellerMst, InvoiceTypeName = "Hóa đơn bán hàng", TtType = "TT78", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
                new MstInvoiceType { InvoiceType = "07KPTQ", NetworkId = sellerMst, InvoiceTypeName = "Hóa đơn bán hàng (khu phi thuế quan)", TtType = "TT78", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
                new MstInvoiceType { InvoiceType = "03XKNB", NetworkId = sellerMst, InvoiceTypeName = "Phiếu xuất kho kiêm vận chuyển nội bộ", TtType = "TT78", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
                new MstInvoiceType { InvoiceType = "01GTKT_TT32", NetworkId = sellerMst, InvoiceTypeName = "Hóa đơn GTGT mẫu TT32", TtType = "TT32", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.PrdProductIds.AnyAsync())
        {
            db.PrdProductIds.AddRange(
                new PrdProductId
                {
                    ProductId = "OTO-SD-2026-001", NetworkProductIdCode = "NET-OTO-001", SpecCode = "CAR01",
                    MsSpecName = "Xe ô tô Sedan 1.5AT màu trắng", PrdCustomFieldCode = "AUTO",
                    ProductionDate = new DateTime(2026, 2, 10), LotNo = "LOT-2026-01",
                    WarrantyDuration = 36, ProductIdStatus = "ACTIVE",
                    CustomField1 = "ENG-15AT-998811", CustomField2 = "480000000",
                    MspUnitCode = "CHIEC", MspUnitName = "Chiếc", MsCustomField1 = "Hyundai Thành Công",
                    FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow
                },
                new PrdProductId
                {
                    ProductId = "OTO-SD-2026-002", NetworkProductIdCode = "NET-OTO-002", SpecCode = "CAR01",
                    MsSpecName = "Xe ô tô Sedan 1.5AT màu đen", PrdCustomFieldCode = "AUTO",
                    ProductionDate = new DateTime(2026, 3, 5), LotNo = "LOT-2026-02",
                    WarrantyDuration = 36, ProductIdStatus = "ACTIVE",
                    CustomField1 = "ENG-15AT-998822", CustomField2 = "485000000",
                    MspUnitCode = "CHIEC", MspUnitName = "Chiếc", MsCustomField1 = "Hyundai Thành Công",
                    FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow
                },
                new PrdProductId
                {
                    ProductId = "TVAN-LIC-1000", NetworkProductIdCode = "NET-TVAN-1000", SpecCode = "DV-TVAN",
                    MsSpecName = "Gói dịch vụ hóa đơn điện tử 1.000 số", PrdCustomFieldCode = "SOFT",
                    ProductionDate = new DateTime(2026, 1, 1), LotNo = "LIC-2026",
                    WarrantyDuration = 12, ProductIdStatus = "ACTIVE",
                    CustomField1 = "SN-TVAN-1000", CustomField2 = "1500000",
                    MspUnitCode = "GOI", MspUnitName = "Gói", MsCustomField1 = "Q-Invoice",
                    FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.InvoiceLicenses.AnyAsync() && mainNnt != null)
        {
            db.InvoiceLicenses.Add(new InvoiceLicense
            {
                NntId = mainNnt.Id,
                Mst = mainNnt.Mst,
                NetworkId = mainNnt.Mst,
                ParentId = mainNnt.MstParent,
                TotalQty = 5000,
                TotalQtyIssued = 3000,
                TotalQtyUsed = 1280,
                TotalQtyCancel = 20,
                QtyRemain = 1700,
                Qty = 5000,
                FlagActive = "1",
                LogLuBy = "seed",
                LogLuDTimeUtc = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }

        if (!await db.PrmPromotions.AnyAsync())
        {
            var prm1 = new PrmPromotion
            {
                PrmCodeSys = "PRM_SYS_2026_01",
                NetworkId = mainNnt?.Mst ?? "0101243150",
                PrmCode = "KM_AUTO_2026",
                PrmMainType = "PRODUCT",
                PrmPrdType = "PRODUCTUPDCBYQTY",
                PrmName = "Ưu đãi giảm giá gói TVAN & phụ kiện theo số lượng",
                BudgetVal = 50_000_000m,
                EffDTimeStart = DateTime.Today.AddDays(-15),
                EffDTimeEnd = DateTime.Today.AddMonths(6),
                FlagParallel = "1",
                FlagMulti = "1",
                PrmStatus = "APPROVE",
                FlagShow = "1",
                MprmptPrmPrmTypeName = "Giảm giá hàng theo số lượng mua",
                Remark = "Áp dụng đơn hàng đăng ký gói HĐĐT & phụ kiện",
                FlagActive = "1",
                Items = new List<PrmPromotionPrm>
                {
                    new() { PrmCodeSys = "PRM_SYS_2026_01", Idx = 1, MapIdx = 1, Qty = 1m, UpDc = 200_000m, CurrencyCode = "VND", ExchangeRate = 1m, FlagOverwriteUpSell = "0", SetCountOrd = 1m, FlagActive = "1" }
                },
                Specs = new List<PrmPromotionPrmSpec>
                {
                    new() { PrmCodeSys = "PRM_SYS_2026_01", Idx = 1, MapIdx = 1, RefCode = "DV-TVAN", RefType = "PRODUCT", URefCode = "DV-TVAN", URefName = "Gói dịch vụ Q-Invoice 1000 HĐ", UUnitCode = "GOI", UVatRateCode = "VAT10", UVatRate = 10m, FlagActive = "1" }
                }
            };
            var prm2 = new PrmPromotion
            {
                PrmCodeSys = "PRM_SYS_2026_02",
                NetworkId = mainNnt?.Mst ?? "0101243150",
                PrmCode = "KM_VOUCHER_2026",
                PrmMainType = "PRODUCT",
                PrmPrdType = "VOUCHER",
                PrmName = "Tặng Voucher chữ ký số HSM khi mua gói TVAN",
                BudgetVal = 20_000_000m,
                EffDTimeStart = DateTime.Today.AddDays(-10),
                EffDTimeEnd = DateTime.Today.AddMonths(3),
                FlagParallel = "1",
                FlagMulti = "0",
                PrmStatus = "APPROVE",
                FlagShow = "1",
                MprmptPrmPrmTypeName = "Tặng Voucher ưu đãi",
                FlagActive = "1",
                Items = new List<PrmPromotionPrm>
                {
                    new() { PrmCodeSys = "PRM_SYS_2026_02", Idx = 1, MapIdx = 1, Qty = 1m, ValOrdDc = 300_000m, CurrencyCode = "VND", ExchangeRate = 1m, SetCountOrd = 1m, FlagActive = "1" }
                },
                Specs = new List<PrmPromotionPrmSpec>
                {
                    new() { PrmCodeSys = "PRM_SYS_2026_02", Idx = 1, MapIdx = 1, RefCode = "VC_HSM_300K", RefType = "VOUCHERISSUE", URefCode = "VC_HSM_300K", URefName = "Voucher HSM 300.000đ", FlagActive = "1" }
                }
            };
            db.PrmPromotions.AddRange(prm1, prm2);
            await db.SaveChangesAsync();
        }

        await SeedTurboBAsync(db, production);
        await SeedTurboBWave2Async(db);
        await SeedTurboBWave3Async(db);
        await SeedTurboBWave4Async(db);
        await SeedTurboBWave5Async(db);
        await SeedWave9Async(db);
        await SeedMasterCatalogAsync(db);
        await SeedExtendedAsync(db);
        await EnsureRecurringBillingSchemaAndSeedAsync(db);
        await EnsureWebhooksSchemaAndSeedAsync(db);

        if (!await db.TvanTransmissionQueue.AnyAsync())
        {
            var firstInv = await db.Invoices.OrderBy(i => i.Id).FirstOrDefaultAsync();
            var secondInv = await db.Invoices.OrderBy(i => i.Id).Skip(1).FirstOrDefaultAsync();
            db.TvanTransmissionQueue.AddRange(
                new TvanTransmissionQueueItem
                {
                    InvoiceId = firstInv?.Id, NntId = firstInv?.NntId, Mst = "0101243150",
                    InvoiceCode = firstInv?.InvoiceCode ?? "INV202600001", Symbol = firstInv?.Symbol ?? "1C26TAA", InvoiceNo = firstInv?.No ?? "00000001",
                    MessageType = "200", ResponseCode = "202", MTDiep = "TD200_20261208_0001",
                    Status = "ACCEPTED", AttemptCount = 1, LastHttpStatus = 200, SignatureValid = true,
                    DigestSha256 = "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855",
                    ResponseDetail = "202 — Hilo CQT UAT chấp nhận & cấp mã xác thực TT78 PBan 2.1.0",
                    LastAttemptAt = DateTime.UtcNow.AddHours(-3), CreatedAt = DateTime.UtcNow.AddHours(-3)
                },
                new TvanTransmissionQueueItem
                {
                    InvoiceId = secondInv?.Id ?? firstInv?.Id, NntId = secondInv?.NntId ?? firstInv?.NntId, Mst = "0101243150",
                    InvoiceCode = secondInv?.InvoiceCode ?? "INV202600002", Symbol = secondInv?.Symbol ?? "1K26TAA", InvoiceNo = secondInv?.No ?? "00000012",
                    MessageType = "203", ResponseCode = "203", MTDiep = "TD203_20261208_0002",
                    Status = "ACCEPTED", AttemptCount = 1, LastHttpStatus = 200, SignatureValid = true,
                    DigestSha256 = "8b7df143d91c716ecfa5fc1730022f6b421b05cedee8fd52b1fc65a96030ad52",
                    ResponseDetail = "203 — Hilo CQT tiếp nhận chuyển dữ liệu hóa đơn không mã",
                    LastAttemptAt = DateTime.UtcNow.AddHours(-2), CreatedAt = DateTime.UtcNow.AddHours(-2)
                },
                new TvanTransmissionQueueItem
                {
                    InvoiceId = firstInv?.Id, NntId = firstInv?.NntId, Mst = "0101243150",
                    InvoiceCode = "INV202600009", Symbol = "1C26TAA", InvoiceNo = "00000009",
                    MessageType = "200", ResponseCode = "204", MTDiep = "TD200_20261208_0009",
                    Status = "RETRY_SCHEDULED", AttemptCount = 1, LastHttpStatus = 422, SignatureValid = true,
                    DigestSha256 = "4b227777d4dd1fc61c6f884f48641d02b4d121d3fd328cb08b5531fcacdabf8a",
                    LastError = "204 — CQT UAT báo timeout kết nối hoặc cần rà soát MST người mua",
                    ResponseDetail = "204 — Chờ Retry tự động lần 2/3",
                    NextRetryAt = DateTime.UtcNow.AddMinutes(2), LastAttemptAt = DateTime.UtcNow.AddMinutes(-15), CreatedAt = DateTime.UtcNow.AddMinutes(-15)
                },
                new TvanTransmissionQueueItem
                {
                    InvoiceId = firstInv?.Id, NntId = firstInv?.NntId, Mst = "0101243150",
                    InvoiceCode = firstInv?.InvoiceCode ?? "INV202600001", Symbol = firstInv?.Symbol ?? "1C26TAA", InvoiceNo = firstInv?.No ?? "00000001",
                    MessageType = "300", ResponseCode = "301", MTDiep = "TD300_20261208_04SS",
                    Status = "ACCEPTED", AttemptCount = 1, LastHttpStatus = 200, SignatureValid = true,
                    DigestSha256 = "2c26b46b68ffc68ff99b453c1d30413413422d706483bfa0f98a5e886266e7ae",
                    ResponseDetail = "301 — CQT tiếp nhận Thông báo sai sót mẫu 04/SS-HĐĐT",
                    LastAttemptAt = DateTime.UtcNow.AddMinutes(-45), CreatedAt = DateTime.UtcNow.AddMinutes(-45)
                }
            );
            await db.SaveChangesAsync();
        }
    }

    // Bẫy #28: EnsureCreated() là NO-OP khi file SQLite cũ đã tồn tại → tự thêm bảng/cột idempotent
    private static async Task MigrateSqliteAutoAsync(AppDbContext db)
    {
        if (!db.Database.IsSqlite()) return;

        await db.Database.ExecuteSqlRawAsync(@"
            CREATE TABLE IF NOT EXISTS ""NetworkRegistrations"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""NntId"" INTEGER NOT NULL,
                ""CreatedOrgId"" TEXT NULL,
                ""Mst"" TEXT NOT NULL DEFAULT '',
                ""OrgName"" TEXT NOT NULL DEFAULT '',
                ""ShortName"" TEXT NULL,
                ""DlCode"" TEXT NULL,
                ""SolutionCode"" TEXT NOT NULL DEFAULT 'HDDT',
                ""PackageIds"" TEXT NULL,
                ""QtyLicense"" INTEGER NOT NULL DEFAULT 1,
                ""DiscountCode"" TEXT NULL,
                ""DiscountAmount"" TEXT NOT NULL DEFAULT '0',
                ""TotalAmount"" TEXT NOT NULL DEFAULT '0',
                ""TotalAmountActual"" TEXT NOT NULL DEFAULT '0',
                ""PaymentCode"" TEXT NOT NULL DEFAULT '',
                ""OrderStatus"" TEXT NOT NULL DEFAULT 'PENDING',
                ""Remark"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ""IX_NetworkRegistrations_OrgId_PaymentCode"" ON ""NetworkRegistrations"" (""OrgId"", ""PaymentCode"");
            CREATE TABLE IF NOT EXISTS ""InvoiceDtls"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""InvoiceId"" INTEGER NOT NULL,
                ""Idx"" INTEGER NOT NULL DEFAULT 1,
                ""Stt"" INTEGER NOT NULL DEFAULT 1,
                ""InvoiceDtlType"" TEXT NOT NULL DEFAULT 'GOODS',
                ""SpecCode"" TEXT NULL,
                ""SpecName"" TEXT NOT NULL DEFAULT '',
                ""UnitCode"" TEXT NULL,
                ""UnitName"" TEXT NULL,
                ""Qty"" TEXT NOT NULL DEFAULT '0',
                ""UnitPrice"" TEXT NOT NULL DEFAULT '0',
                ""DiscountRate"" TEXT NOT NULL DEFAULT '0',
                ""ValDiscount"" TEXT NOT NULL DEFAULT '0',
                ""ValInvoice"" TEXT NOT NULL DEFAULT '0',
                ""VatRateCode"" TEXT NOT NULL DEFAULT 'VAT10',
                ""VatRate"" TEXT NOT NULL DEFAULT '10',
                ""VatDesc"" TEXT NULL,
                ""ValTax"" TEXT NOT NULL DEFAULT '0',
                ""Remark"" TEXT NULL
            );
            CREATE INDEX IF NOT EXISTS ""IX_InvoiceDtls_OrgId_InvoiceId_Idx"" ON ""InvoiceDtls"" (""OrgId"", ""InvoiceId"", ""Idx"");
            CREATE TABLE IF NOT EXISTS ""NntCks"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""NntId"" INTEGER NOT NULL,
                ""CaNumber"" TEXT NOT NULL DEFAULT '',
                ""CaOrg"" TEXT NULL,
                ""Subject"" TEXT NULL,
                ""CaEffDTimeUtcStart"" TEXT NULL,
                ""CaEffDTimeUtcEnd"" TEXT NULL,
                ""CtsPath"" TEXT NULL,
                ""CtsPwd"" TEXT NULL,
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                ""UpdatedAt"" TEXT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ""IX_NntCks_OrgId_NntId_CaNumber"" ON ""NntCks"" (""OrgId"", ""NntId"", ""CaNumber"");
            CREATE TABLE IF NOT EXISTS ""TempInvoices"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""NntId"" INTEGER NULL,
                ""TInvoiceCode"" TEXT NOT NULL DEFAULT '',
                ""TInvoiceName"" TEXT NOT NULL DEFAULT '',
                ""InvoiceType"" TEXT NOT NULL DEFAULT '01GTKT',
                ""FormNo"" TEXT NOT NULL DEFAULT '1',
                ""Symbol"" TEXT NOT NULL DEFAULT '1C26TAA',
                ""InvoiceTGroupCode"" TEXT NOT NULL DEFAULT 'INVOICETEMGROUP_CUSTOMIZE',
                ""BatchNo"" TEXT NULL,
                ""StartInvoiceNo"" INTEGER NOT NULL DEFAULT 1,
                ""EndInvoiceNo"" INTEGER NOT NULL DEFAULT 1000,
                ""LastInvoiceNo"" INTEGER NOT NULL DEFAULT 0,
                ""QtyUsed"" INTEGER NOT NULL DEFAULT 0,
                ""QtyCancel"" INTEGER NOT NULL DEFAULT 0,
                ""QtyRemain"" INTEGER NOT NULL DEFAULT 1000,
                ""FlagCqtCode"" TEXT NOT NULL DEFAULT 'C',
                ""FlagStyleComma"" TEXT NOT NULL DEFAULT '0',
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""Status"" TEXT NOT NULL DEFAULT 'DRAFT',
                ""EffDateStart"" TEXT NULL,
                ""ReportbroJson"" TEXT NULL,
                ""Mst"" TEXT NULL,
                ""NntName"" TEXT NULL,
                ""NntAddress"" TEXT NULL,
                ""NntPhone"" TEXT NULL,
                ""NntFax"" TEXT NULL,
                ""NntEmail"" TEXT NULL,
                ""NntWebsite"" TEXT NULL,
                ""NntAccNo"" TEXT NULL,
                ""NntBankName"" TEXT NULL,
                ""Note"" TEXT NULL,
                ""CreateBy"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                ""UpdatedAt"" TEXT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ""IX_TempInvoices_OrgId_TInvoiceCode"" ON ""TempInvoices"" (""OrgId"", ""TInvoiceCode"");
            CREATE TABLE IF NOT EXISTS ""ServicePackages"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""PackageCode"" TEXT NOT NULL DEFAULT '',
                ""PackageName"" TEXT NOT NULL DEFAULT '',
                ""Description"" TEXT NULL,
                ""InvoiceQuantity"" INTEGER NOT NULL DEFAULT 0,
                ""DurationMonths"" INTEGER NOT NULL DEFAULT 12,
                ""UnitPrice"" TEXT NOT NULL DEFAULT '0',
                ""VatRate"" TEXT NOT NULL DEFAULT '10',
                ""SolutionCode"" TEXT NOT NULL DEFAULT 'HDDT',
                ""LicenseType"" TEXT NULL,
                ""IsDiscountable"" INTEGER NOT NULL DEFAULT 1,
                ""IsActive"" INTEGER NOT NULL DEFAULT 1,
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ""IX_ServicePackages_OrgId_PackageCode"" ON ""ServicePackages"" (""OrgId"", ""PackageCode"");
            CREATE TABLE IF NOT EXISTS ""PackageOrders"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""NntId"" INTEGER NOT NULL,
                ""TaxCode"" TEXT NOT NULL DEFAULT '',
                ""OrderCode"" TEXT NOT NULL DEFAULT '',
                ""PackageId"" INTEGER NOT NULL,
                ""PackageCode"" TEXT NOT NULL DEFAULT '',
                ""PackageName"" TEXT NOT NULL DEFAULT '',
                ""Quantity"" INTEGER NOT NULL DEFAULT 1,
                ""InvoiceQuantity"" INTEGER NOT NULL DEFAULT 0,
                ""DurationMonths"" INTEGER NOT NULL DEFAULT 12,
                ""UnitPrice"" TEXT NOT NULL DEFAULT '0',
                ""SubTotal"" TEXT NOT NULL DEFAULT '0',
                ""DiscountCode"" TEXT NULL,
                ""DiscountAmount"" TEXT NOT NULL DEFAULT '0',
                ""VatRate"" TEXT NOT NULL DEFAULT '10',
                ""VatAmount"" TEXT NOT NULL DEFAULT '0',
                ""TotalPrice"" TEXT NOT NULL DEFAULT '0',
                ""OrderDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                ""PaymentMethod"" TEXT NOT NULL DEFAULT 'VNPAY',
                ""PaymentStatus"" INTEGER NOT NULL DEFAULT 0,
                ""ActivationDate"" TEXT NULL,
                ""ExpiryDate"" TEXT NULL,
                ""InvoiceBuyerName"" TEXT NULL,
                ""InvoiceBuyerTaxCode"" TEXT NULL,
                ""InvoiceBuyerAddress"" TEXT NULL,
                ""InvoiceBuyerEmail"" TEXT NULL,
                ""Remark"" TEXT NULL,
                ""CreateBy"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                ""UpdatedAt"" TEXT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ""IX_PackageOrders_OrgId_OrderCode"" ON ""PackageOrders"" (""OrgId"", ""OrderCode"");
            CREATE TABLE IF NOT EXISTS ""DmsInvoices"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""NntId"" INTEGER NULL,
                ""RefId"" TEXT NOT NULL DEFAULT '',
                ""TransactionId"" TEXT NOT NULL DEFAULT '',
                ""TaxCode"" TEXT NOT NULL DEFAULT '',
                ""InvoiceTemplate"" TEXT NOT NULL DEFAULT '1',
                ""InvoiceSeries"" TEXT NOT NULL DEFAULT '1C26TAA',
                ""InvoiceNo"" TEXT NULL,
                ""InvoiceDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                ""BuyerTaxCode"" TEXT NULL,
                ""BuyerName"" TEXT NOT NULL DEFAULT '',
                ""BuyerUnitName"" TEXT NULL,
                ""BuyerAddress"" TEXT NULL,
                ""BuyerEmail"" TEXT NULL,
                ""TotalAmountWithoutVat"" TEXT NOT NULL DEFAULT '0',
                ""VatRate"" TEXT NOT NULL DEFAULT '10',
                ""TotalVatAmount"" TEXT NOT NULL DEFAULT '0',
                ""TotalAmount"" TEXT NOT NULL DEFAULT '0',
                ""Status"" INTEGER NOT NULL DEFAULT 0,
                ""IssuedInvoiceId"" INTEGER NULL,
                ""SourceType"" TEXT NOT NULL DEFAULT 'DMS',
                ""DetailErr"" TEXT NULL,
                ""SerialNumberCa"" TEXT NULL,
                ""SignedDate"" TEXT NULL,
                ""CreateBy"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                ""UpdatedAt"" TEXT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ""IX_DmsInvoices_OrgId_TransactionId"" ON ""DmsInvoices"" (""OrgId"", ""TransactionId"");
            CREATE TABLE IF NOT EXISTS ""InvoiceTemplateConfigs"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""NntId"" INTEGER NULL,
                ""TaxCode"" TEXT NOT NULL DEFAULT '',
                ""SellerName"" TEXT NOT NULL DEFAULT '',
                ""SellerAddress"" TEXT NULL,
                ""SellerPhone"" TEXT NULL,
                ""SellerBankAccount"" TEXT NULL,
                ""TemplateCode"" TEXT NOT NULL DEFAULT '',
                ""TemplateName"" TEXT NOT NULL DEFAULT '',
                ""InvoiceTemplate"" TEXT NOT NULL DEFAULT '1',
                ""InvoiceSeries"" TEXT NOT NULL DEFAULT '1C26TAA',
                ""TemplateType"" TEXT NOT NULL DEFAULT 'C',
                ""GroupCode"" TEXT NOT NULL DEFAULT 'MAUNVAT',
                ""LogoPath"" TEXT NULL,
                ""BackgroundFile"" TEXT NULL,
                ""FooterNote"" TEXT NULL,
                ""IsDefault"" INTEGER NOT NULL DEFAULT 0,
                ""IsActive"" INTEGER NOT NULL DEFAULT 1,
                ""CreateBy"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                ""UpdatedAt"" TEXT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InvoiceTemplateConfigs_OrgId_TemplateCode"" ON ""InvoiceTemplateConfigs"" (""OrgId"", ""TemplateCode"");
            CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InvoiceTemplateConfigs_OrgId_TaxCode_InvoiceTemplate_InvoiceSeries"" ON ""InvoiceTemplateConfigs"" (""OrgId"", ""TaxCode"", ""InvoiceTemplate"", ""InvoiceSeries"");
            CREATE TABLE IF NOT EXISTS ""InvoiceInputs"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""NntId"" INTEGER NULL,
                ""InvoiceCode"" TEXT NOT NULL DEFAULT '',
                ""Mst"" TEXT NOT NULL DEFAULT '',
                ""NntFullName"" TEXT NOT NULL DEFAULT '',
                ""NntFullAddress"" TEXT NULL,
                ""NntPhone"" TEXT NULL,
                ""NntEmail"" TEXT NULL,
                ""NntAccNo"" TEXT NULL,
                ""NntBankName"" TEXT NULL,
                ""CustomerMst"" TEXT NOT NULL DEFAULT '',
                ""CustomerNntCode"" TEXT NULL,
                ""CustomerNntName"" TEXT NOT NULL DEFAULT '',
                ""CustomerNntAddress"" TEXT NULL,
                ""CustomerNntBuyerName"" TEXT NULL,
                ""FormNo"" TEXT NOT NULL DEFAULT '1',
                ""Sign"" TEXT NOT NULL DEFAULT '1C26TAA',
                ""InvoiceNo"" TEXT NOT NULL DEFAULT '',
                ""InvoiceDateUtc"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                ""TInvoiceCode"" TEXT NULL,
                ""PaymentMethodCode"" TEXT NOT NULL DEFAULT 'TMCK',
                ""CurrencyCode"" TEXT NOT NULL DEFAULT 'VND',
                ""CurrencyRate"" TEXT NOT NULL DEFAULT '1',
                ""TotalValInvoice"" TEXT NOT NULL DEFAULT '0',
                ""TotalValVat"" TEXT NOT NULL DEFAULT '0',
                ""TotalValPmt"" TEXT NOT NULL DEFAULT '0',
                ""ValGoodsNotTaxable"" TEXT NOT NULL DEFAULT '0',
                ""ValGoodsNotChargeTax"" TEXT NOT NULL DEFAULT '0',
                ""ValGoodsVat5"" TEXT NOT NULL DEFAULT '0',
                ""ValVat5"" TEXT NOT NULL DEFAULT '0',
                ""ValGoodsVat8"" TEXT NOT NULL DEFAULT '0',
                ""ValVat8"" TEXT NOT NULL DEFAULT '0',
                ""ValGoodsVat10"" TEXT NOT NULL DEFAULT '0',
                ""ValVat10"" TEXT NOT NULL DEFAULT '0',
                ""InvoiceVerifyCqtCode"" TEXT NULL,
                ""InvoiceStatus"" TEXT NOT NULL DEFAULT 'PENDING',
                ""FlagChange"" TEXT NOT NULL DEFAULT '1',
                ""EmailSend"" TEXT NULL,
                ""Remark"" TEXT NULL,
                ""CreateBy"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                ""UpdatedAt"" TEXT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InvoiceInputs_OrgId_InvoiceCode"" ON ""InvoiceInputs"" (""OrgId"", ""InvoiceCode"");
            CREATE TABLE IF NOT EXISTS ""PasswordResetRequests"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""Email"" TEXT NOT NULL DEFAULT '',
                ""ResetCode"" TEXT NOT NULL DEFAULT '',
                ""TokenHash"" TEXT NOT NULL DEFAULT '',
                ""RequestedByIp"" TEXT NULL,
                ""Status"" TEXT NOT NULL DEFAULT 'PENDING',
                ""ExpiresAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                ""UsedAt"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );
            CREATE INDEX IF NOT EXISTS ""IX_PasswordResetRequests_OrgId_Email_ResetCode"" ON ""PasswordResetRequests"" (""OrgId"", ""Email"", ""ResetCode"");
            CREATE TABLE IF NOT EXISTS ""UserActivationLogs"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""NntId"" INTEGER NULL,
                ""NetworkRegistrationId"" INTEGER NULL,
                ""Mst"" TEXT NULL,
                ""Uuid"" TEXT NULL,
                ""NetworkId"" TEXT NULL,
                ""UserCode"" TEXT NULL,
                ""Email"" TEXT NULL,
                ""ActivationType"" TEXT NOT NULL DEFAULT 'ACTIVE_MST',
                ""Success"" INTEGER NOT NULL DEFAULT 0,
                ""DetailErr"" TEXT NULL,
                ""ActivatedAt"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );
            CREATE INDEX IF NOT EXISTS ""IX_UserActivationLogs_OrgId_Mst"" ON ""UserActivationLogs"" (""OrgId"", ""Mst"");
            CREATE INDEX IF NOT EXISTS ""IX_UserActivationLogs_OrgId_Uuid"" ON ""UserActivationLogs"" (""OrgId"", ""Uuid"");
            CREATE TABLE IF NOT EXISTS ""PaymentOrderVnps"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""PackageOrderId"" INTEGER NULL,
                ""NetworkRegistrationId"" INTEGER NULL,
                ""PmtOrdNo"" TEXT NOT NULL DEFAULT '',
                ""VnpAmount"" TEXT NULL,
                ""VnpBankCode"" TEXT NULL,
                ""VnpBankTranNo"" TEXT NULL,
                ""VnpCardType"" TEXT NULL,
                ""VnpOrderInfo"" TEXT NULL,
                ""VnpPayDate"" TEXT NULL,
                ""VnpResponseCode"" TEXT NOT NULL DEFAULT '',
                ""VnpTmnCode"" TEXT NULL,
                ""VnpTransactionNo"" TEXT NULL,
                ""VnpTxnRef"" TEXT NOT NULL DEFAULT '',
                ""VnpSecureHashType"" TEXT NULL,
                ""VnpSecureHash"" TEXT NULL,
                ""IsSignatureValid"" INTEGER NOT NULL DEFAULT 0,
                ""FlagShowPopup"" TEXT NOT NULL DEFAULT '0',
                ""ResultMessage"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );
            CREATE INDEX IF NOT EXISTS ""IX_PaymentOrderVnps_OrgId_VnpTxnRef"" ON ""PaymentOrderVnps"" (""OrgId"", ""VnpTxnRef"");
            CREATE TABLE IF NOT EXISTS ""CustomerNnts"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""NntId"" INTEGER NULL,
                ""CustomerNntCode"" TEXT NOT NULL DEFAULT '',
                ""Mst"" TEXT NOT NULL DEFAULT '',
                ""CustomerMst"" TEXT NULL,
                ""NetworkId"" TEXT NULL,
                ""AccCenterCode"" TEXT NULL,
                ""CustomerNntName"" TEXT NOT NULL DEFAULT '',
                ""CustomerNntType"" TEXT NULL,
                ""CustomerNntAddress"" TEXT NOT NULL DEFAULT '',
                ""CustomerNntEmail"" TEXT NULL,
                ""CustomerNntPhone"" TEXT NULL,
                ""CustomerNntFax"" TEXT NULL,
                ""ContactName"" TEXT NULL,
                ""ContactPhone"" TEXT NULL,
                ""ContactEmail"" TEXT NULL,
                ""CustomerNntDob"" TEXT NULL,
                ""ProvinceCode"" TEXT NULL,
                ""ProvinceName"" TEXT NULL,
                ""DistrictCode"" TEXT NULL,
                ""DistrictName"" TEXT NULL,
                ""AccNo"" TEXT NULL,
                ""BankName"" TEXT NULL,
                ""GovIdType"" TEXT NULL,
                ""GovId"" TEXT NULL,
                ""Remark"" TEXT NULL,
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""LogLuDTimeUtc"" TEXT NULL,
                ""LogLuBy"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ""IX_CustomerNnts_OrgId_Mst_CustomerNntCode"" ON ""CustomerNnts"" (""OrgId"", ""Mst"", ""CustomerNntCode"");
            CREATE TABLE IF NOT EXISTS ""InvoiceImportRows"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""NntId"" INTEGER NULL,
                ""BatchCode"" TEXT NOT NULL DEFAULT '',
                ""FileName"" TEXT NULL,
                ""Idx"" INTEGER NOT NULL DEFAULT 1,
                ""InvoiceCode"" TEXT NOT NULL DEFAULT '',
                ""InvoiceNo"" TEXT NULL,
                ""FormNo"" TEXT NOT NULL DEFAULT '1',
                ""Sign"" TEXT NOT NULL DEFAULT '1C26TAA',
                ""InvoiceDateUtc"" TEXT NULL,
                ""InvoiceStatus"" TEXT NOT NULL DEFAULT 'DRAFT',
                ""CustomerNntCode"" TEXT NULL,
                ""CustomerNntName"" TEXT NOT NULL DEFAULT '',
                ""CustomerNntAddress"" TEXT NULL,
                ""CustomerNntBuyerName"" TEXT NULL,
                ""CustomerMst"" TEXT NULL,
                ""CustomerNntPhone"" TEXT NULL,
                ""CustomerNntAccNo"" TEXT NULL,
                ""CustomerNntBankName"" TEXT NULL,
                ""CustomerNntEmail"" TEXT NULL,
                ""EmailSend"" TEXT NULL,
                ""MailSentDateTime"" TEXT NULL,
                ""PaymentMethodCode"" TEXT NOT NULL DEFAULT 'TMCK',
                ""CurrencyCode"" TEXT NOT NULL DEFAULT 'VND',
                ""CurrencyRate"" TEXT NOT NULL DEFAULT '1',
                ""GovIdType"" TEXT NULL,
                ""GovId"" TEXT NULL,
                ""InvoiceCf1"" TEXT NULL,
                ""InvoiceCf2"" TEXT NULL,
                ""InvoiceCf3"" TEXT NULL,
                ""InvoiceCf4"" TEXT NULL,
                ""InvoiceCf5"" TEXT NULL,
                ""InvoiceCf6"" TEXT NULL,
                ""InvoiceCf7"" TEXT NULL,
                ""InvoiceCf8"" TEXT NULL,
                ""InvoiceCf9"" TEXT NULL,
                ""InvoiceCf10"" TEXT NULL,
                ""InvoiceDtlType"" TEXT NOT NULL DEFAULT 'GOODS',
                ""SpecCode"" TEXT NULL,
                ""SpecName"" TEXT NOT NULL DEFAULT '',
                ""VatRateCode"" TEXT NOT NULL DEFAULT 'VAT10',
                ""VatRate"" TEXT NOT NULL DEFAULT '10',
                ""UnitCode"" TEXT NULL,
                ""UnitName"" TEXT NULL,
                ""UnitPrice"" TEXT NOT NULL DEFAULT '0',
                ""Qty"" TEXT NOT NULL DEFAULT '1',
                ""ValInvoice"" TEXT NOT NULL DEFAULT '0',
                ""ValTax"" TEXT NOT NULL DEFAULT '0',
                ""InventoryCode"" TEXT NULL,
                ""DiscountRate"" TEXT NOT NULL DEFAULT '0',
                ""ValDiscount"" TEXT NOT NULL DEFAULT '0',
                ""RemarkDtl"" TEXT NULL,
                ""InvoiceDcf1"" TEXT NULL,
                ""InvoiceDcf2"" TEXT NULL,
                ""InvoiceDcf3"" TEXT NULL,
                ""InvoiceDcf4"" TEXT NULL,
                ""InvoiceDcf5"" TEXT NULL,
                ""ValGoodsNotDeclareTax"" TEXT NOT NULL DEFAULT '0',
                ""ValGoodsNotTaxable"" TEXT NOT NULL DEFAULT '0',
                ""ValGoodsNotChargeTax"" TEXT NOT NULL DEFAULT '0',
                ""ValGoodsVat5"" TEXT NOT NULL DEFAULT '0',
                ""ValVat5"" TEXT NOT NULL DEFAULT '0',
                ""ValGoodsVat8"" TEXT NOT NULL DEFAULT '0',
                ""ValVat8"" TEXT NOT NULL DEFAULT '0',
                ""ValGoodsVat10"" TEXT NOT NULL DEFAULT '0',
                ""ValVat10"" TEXT NOT NULL DEFAULT '0',
                ""TotalValInvoice"" TEXT NOT NULL DEFAULT '0',
                ""TotalValVat"" TEXT NOT NULL DEFAULT '0',
                ""TotalValPmt"" TEXT NOT NULL DEFAULT '0',
                ""Remark"" TEXT NULL,
                ""ImportResult"" TEXT NULL,
                ""ErrorCode"" TEXT NULL,
                ""ErrorDetail"" TEXT NULL,
                ""CreatedInvoiceId"" INTEGER NULL,
                ""CreateBy"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );
            CREATE INDEX IF NOT EXISTS ""IX_InvoiceImportRows_OrgId_BatchCode_InvoiceCode"" ON ""InvoiceImportRows"" (""OrgId"", ""BatchCode"", ""InvoiceCode"");
            CREATE TABLE IF NOT EXISTS ""InvoiceTempGroups"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""InvoiceTGroupCode"" TEXT NOT NULL DEFAULT '',
                ""NetworkId"" TEXT NULL,
                ""Mst"" TEXT NULL,
                ""VatType"" TEXT NOT NULL DEFAULT '1VAT',
                ""TtType"" TEXT NOT NULL DEFAULT 'TT78',
                ""InvoiceTGroupName"" TEXT NOT NULL DEFAULT '',
                ""InvoiceTGroupBody"" TEXT NULL,
                ""FilePathThumbnail"" TEXT NULL,
                ""SpecPrdType"" TEXT NOT NULL DEFAULT 'SPEC',
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""LogLuDTimeUtc"" TEXT NULL,
                ""LogLuBy"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InvoiceTempGroups_OrgId_InvoiceTGroupCode"" ON ""InvoiceTempGroups"" (""OrgId"", ""InvoiceTGroupCode"");
            CREATE TABLE IF NOT EXISTS ""MstInvoiceNntTypes"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""InvoiceNntTypeCode"" TEXT NOT NULL DEFAULT 'T',
                ""Desc"" TEXT NOT NULL DEFAULT '',
                ""TtType"" TEXT NOT NULL DEFAULT 'TT78',
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstInvoiceNntTypes_OrgId_InvoiceNntTypeCode"" ON ""MstInvoiceNntTypes"" (""OrgId"", ""InvoiceNntTypeCode"");
            CREATE TABLE IF NOT EXISTS ""DmsSignLogs"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""DmsInvoiceId"" INTEGER NULL,
                ""OsDmsRefNo"" TEXT NOT NULL DEFAULT '',
                ""InvoiceCode"" TEXT NOT NULL DEFAULT '',
                ""Mst"" TEXT NULL,
                ""SerialNumberCa"" TEXT NULL,
                ""CertSubject"" TEXT NULL,
                ""MaTDiep"" TEXT NULL,
                ""FileBase64"" TEXT NULL,
                ""EmailSend"" TEXT NULL,
                ""SignStatus"" TEXT NOT NULL DEFAULT 'PENDING',
                ""MultiSignCode"" TEXT NULL,
                ""DetailErr"" TEXT NULL,
                ""SignedDate"" TEXT NULL,
                ""CreateBy"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );
            CREATE INDEX IF NOT EXISTS ""IX_DmsSignLogs_OrgId_OsDmsRefNo"" ON ""DmsSignLogs"" (""OrgId"", ""OsDmsRefNo"");
            CREATE INDEX IF NOT EXISTS ""IX_DmsSignLogs_OrgId_InvoiceCode"" ON ""DmsSignLogs"" (""OrgId"", ""InvoiceCode"");
            CREATE TABLE IF NOT EXISTS ""MstProvinces"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""ProvinceCode"" TEXT NOT NULL DEFAULT '',
                ""ProvinceName"" TEXT NOT NULL DEFAULT '',
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""LogLuDTimeUtc"" TEXT NULL,
                ""LogLuBy"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstProvinces_OrgId_ProvinceCode"" ON ""MstProvinces"" (""OrgId"", ""ProvinceCode"");
            CREATE TABLE IF NOT EXISTS ""MstDistricts"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""DistrictCode"" TEXT NOT NULL DEFAULT '',
                ""ProvinceCode"" TEXT NOT NULL DEFAULT '',
                ""DistrictName"" TEXT NOT NULL DEFAULT '',
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""Scope"" TEXT NOT NULL DEFAULT 'BOTH',
                ""LogLuDTimeUtc"" TEXT NULL,
                ""LogLuBy"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstDistricts_OrgId_DistrictCode"" ON ""MstDistricts"" (""OrgId"", ""DistrictCode"");
            CREATE INDEX IF NOT EXISTS ""IX_MstDistricts_OrgId_ProvinceCode"" ON ""MstDistricts"" (""OrgId"", ""ProvinceCode"");
            CREATE TABLE IF NOT EXISTS ""MstInvoiceTypes"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""InvoiceType"" TEXT NOT NULL DEFAULT '',
                ""NetworkId"" TEXT NULL,
                ""InvoiceTypeName"" TEXT NOT NULL DEFAULT '',
                ""Remark"" TEXT NULL,
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""TtType"" TEXT NOT NULL DEFAULT 'TT78',
                ""LogLuDTimeUtc"" TEXT NULL,
                ""LogLuBy"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstInvoiceTypes_OrgId_InvoiceType"" ON ""MstInvoiceTypes"" (""OrgId"", ""InvoiceType"");
            CREATE TABLE IF NOT EXISTS ""PrdProductIds"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""ProductId"" TEXT NOT NULL DEFAULT '',
                ""NetworkProductIdCode"" TEXT NULL,
                ""SpecCode"" TEXT NOT NULL DEFAULT '',
                ""MsSpecName"" TEXT NULL,
                ""PrdCustomFieldCode"" TEXT NULL,
                ""ProductionDate"" TEXT NULL,
                ""LotNo"" TEXT NULL,
                ""BuyDate"" TEXT NULL,
                ""SecretNo"" TEXT NULL,
                ""WarrantyStartDate"" TEXT NULL,
                ""WarrantyExpiredDate"" TEXT NULL,
                ""WarrantyDuration"" INTEGER NULL,
                ""RefNo1"" TEXT NULL,
                ""RefBiz1"" TEXT NULL,
                ""RefNo2"" TEXT NULL,
                ""RefBiz2"" TEXT NULL,
                ""RefNo3"" TEXT NULL,
                ""RefBiz3"" TEXT NULL,
                ""Buyer"" TEXT NULL,
                ""ProductIdStatus"" TEXT NOT NULL DEFAULT 'ACTIVE',
                ""CustomField1"" TEXT NULL,
                ""CustomField2"" TEXT NULL,
                ""CustomField3"" TEXT NULL,
                ""CustomField4"" TEXT NULL,
                ""CustomField5"" TEXT NULL,
                ""MspUnitCode"" TEXT NULL,
                ""MspUnitName"" TEXT NULL,
                ""MsCustomField1"" TEXT NULL,
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""LogLuDTimeUtc"" TEXT NULL,
                ""LogLuBy"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ""IX_PrdProductIds_OrgId_ProductId"" ON ""PrdProductIds"" (""OrgId"", ""ProductId"");
            CREATE INDEX IF NOT EXISTS ""IX_PrdProductIds_OrgId_SpecCode"" ON ""PrdProductIds"" (""OrgId"", ""SpecCode"");
            CREATE TABLE IF NOT EXISTS ""InvoiceLicenses"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""NntId"" INTEGER NULL,
                ""Mst"" TEXT NOT NULL DEFAULT '',
                ""NetworkId"" TEXT NULL,
                ""ParentId"" TEXT NULL,
                ""TotalQty"" INTEGER NOT NULL DEFAULT 0,
                ""TotalQtyIssued"" INTEGER NOT NULL DEFAULT 0,
                ""TotalQtyUsed"" INTEGER NOT NULL DEFAULT 0,
                ""TotalQtyCancel"" INTEGER NOT NULL DEFAULT 0,
                ""QtyRemain"" INTEGER NOT NULL DEFAULT 0,
                ""Qty"" INTEGER NOT NULL DEFAULT 0,
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""LogLuDTimeUtc"" TEXT NULL,
                ""LogLuBy"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );
            CREATE INDEX IF NOT EXISTS ""IX_InvoiceLicenses_OrgId_Mst"" ON ""InvoiceLicenses"" (""OrgId"", ""Mst"");
            CREATE TABLE IF NOT EXISTS ""PrmPromotions"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""PrmCodeSys"" TEXT NOT NULL DEFAULT '',
                ""NetworkId"" TEXT NULL,
                ""PrmCode"" TEXT NOT NULL DEFAULT '',
                ""PrmMainType"" TEXT NOT NULL DEFAULT 'PRODUCT',
                ""PrmPrdType"" TEXT NOT NULL DEFAULT 'PRODUCTUPDCBYQTY',
                ""PrmName"" TEXT NOT NULL DEFAULT '',
                ""BudgetVal"" TEXT NOT NULL DEFAULT '0',
                ""EffDTimeStart"" TEXT NULL,
                ""EffDTimeEnd"" TEXT NULL,
                ""FlagParallel"" TEXT NOT NULL DEFAULT '1',
                ""FlagMulti"" TEXT NOT NULL DEFAULT '0',
                ""FlagAllOrg"" TEXT NOT NULL DEFAULT '1',
                ""PrmStatus"" TEXT NOT NULL DEFAULT 'APPROVE',
                ""FlagShow"" TEXT NOT NULL DEFAULT '1',
                ""MprmptPrmPrmTypeName"" TEXT NULL,
                ""Remark"" TEXT NULL,
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""CreateBy"" TEXT NULL,
                ""LogLuDTimeUtc"" TEXT NULL,
                ""LogLuBy"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ""IX_PrmPromotions_OrgId_PrmCodeSys"" ON ""PrmPromotions"" (""OrgId"", ""PrmCodeSys"");
            CREATE TABLE IF NOT EXISTS ""PrmPromotionPrms"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""PrmPromotionId"" INTEGER NOT NULL,
                ""PrmCodeSys"" TEXT NOT NULL DEFAULT '',
                ""Idx"" INTEGER NOT NULL DEFAULT 1,
                ""MapIdx"" INTEGER NOT NULL DEFAULT 1,
                ""Qty"" TEXT NOT NULL DEFAULT '1',
                ""UpDc"" TEXT NULL,
                ""UpRateDc"" TEXT NULL,
                ""UpDcMax"" TEXT NULL,
                ""ValOrdDc"" TEXT NULL,
                ""ValOrdRateDc"" TEXT NULL,
                ""ValOrdDcMax"" TEXT NULL,
                ""CurrencyCode"" TEXT NOT NULL DEFAULT 'VND',
                ""ExchangeRate"" TEXT NOT NULL DEFAULT '1',
                ""FlagOverwriteUpSell"" TEXT NOT NULL DEFAULT '0',
                ""SetCountOrd"" TEXT NOT NULL DEFAULT '1',
                ""FlagActive"" TEXT NOT NULL DEFAULT '1'
            );
            CREATE INDEX IF NOT EXISTS ""IX_PrmPromotionPrms_OrgId_PrmCodeSys_Idx"" ON ""PrmPromotionPrms"" (""OrgId"", ""PrmCodeSys"", ""Idx"");
            CREATE TABLE IF NOT EXISTS ""PrmPromotionPrmSpecs"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""PrmPromotionId"" INTEGER NOT NULL,
                ""PrmCodeSys"" TEXT NOT NULL DEFAULT '',
                ""Idx"" INTEGER NOT NULL DEFAULT 1,
                ""MapIdx"" INTEGER NOT NULL DEFAULT 1,
                ""RefCode"" TEXT NOT NULL DEFAULT '',
                ""RefType"" TEXT NOT NULL DEFAULT 'PRODUCT',
                ""URefCode"" TEXT NULL,
                ""URefName"" TEXT NULL,
                ""UUnitCode"" TEXT NULL,
                ""UVatRateCode"" TEXT NULL,
                ""UVatRate"" TEXT NULL,
                ""ProductImagePath"" TEXT NULL,
                ""FlagActive"" TEXT NOT NULL DEFAULT '1'
            );
            CREATE INDEX IF NOT EXISTS ""IX_PrmPromotionPrmSpecs_OrgId_PrmCodeSys_Idx"" ON ""PrmPromotionPrmSpecs"" (""OrgId"", ""PrmCodeSys"", ""Idx"");
        ");

        await EnsureSqliteColumnsAsync(db, "InvoiceTemplateConfigs", new (string col, string def)[]
        {
            ("BannerColor", "TEXT NULL"),
            ("InvoiceTitleEn", "TEXT NULL"),
            ("XmlContent", "TEXT NULL")
        });

        await EnsureSqliteColumnsAsync(db, "Orgs", new (string col, string def)[]
        {
            ("ShortName", "TEXT NULL")
        });

        await EnsureSqliteColumnsAsync(db, "Nnts", new (string col, string def)[]
        {
            ("ShortName", "TEXT NULL"),
            ("MstParent", "TEXT NULL"),
            ("BusinessRegNo", "TEXT NULL"),
            ("PresentBy", "TEXT NULL"),
            ("NntPosition", "TEXT NULL"),
            ("PresentIdNo", "TEXT NULL"),
            ("PresentIdType", "TEXT NULL"),
            ("DateOfBirth", "TEXT NULL"),
            ("Gender", "TEXT NULL"),
            ("ProvinceCode", "TEXT NULL"),
            ("DistrictCode", "TEXT NULL"),
            ("GovTaxId", "TEXT NULL"),
            ("NntMobile", "TEXT NULL"),
            ("NntPhone", "TEXT NULL"),
            ("NntFax", "TEXT NULL"),
            ("RegisterStatus", "TEXT NULL"),
            ("TctStatus", "TEXT NULL"),
            ("Remark", "TEXT NULL"),
            ("AccNo", "TEXT NULL"),
            ("AccHolder", "TEXT NULL"),
            ("BankName", "TEXT NULL"),
            ("CaNumber", "TEXT NULL"),
            ("CaOrg", "TEXT NULL"),
            ("CaEffDTimeUtcStart", "TEXT NULL"),
            ("CaEffDTimeUtcEnd", "TEXT NULL"),
            ("ContactName", "TEXT NULL"),
            ("ContactPhone", "TEXT NULL"),
            ("Website", "TEXT NULL"),
            ("BizType", "TEXT NULL"),
            ("BizFieldCode", "TEXT NULL"),
            ("BizSizeCode", "TEXT NULL"),
            ("DlCode", "TEXT NULL"),
            ("PackageCode", "TEXT NULL"),
            ("NntType", "TEXT NULL"),
            ("QtyLicense", "INTEGER NOT NULL DEFAULT 1"),
            ("FlagActive", "TEXT NOT NULL DEFAULT '1'"),
            ("LogLuDTimeUtc", "TEXT NULL"),
            ("LogLuBy", "TEXT NULL"),
            ("TradeName", "TEXT NULL"),
            ("WardCode", "TEXT NULL"),
            ("ChiefAccountant", "TEXT NULL"),
            ("CertificateNo", "TEXT NULL"),
            ("IssueDate", "TEXT NULL"),
            ("IssueBy", "TEXT NULL"),
            ("MstTctnOut", "TEXT NULL"),
            ("MstTctnIn", "TEXT NULL")
        });

        await EnsureSqliteColumnsAsync(db, "NetworkRegistrations", new (string col, string def)[]
        {
            ("RegistrationType", "TEXT NOT NULL DEFAULT 'NETWORK'"),
            ("UserCode", "TEXT NULL"),
            ("UserFullName", "TEXT NULL"),
            ("IsUseCode", "INTEGER NOT NULL DEFAULT 1"),
            ("PaymentMethod", "TEXT NULL"),
            ("ContractStartDate", "TEXT NULL"),
            ("ContractEndDate", "TEXT NULL"),
            ("AgencyTaxCode", "TEXT NULL"),
            ("PartnerCode", "TEXT NULL"),
            ("ParentOrgId", "TEXT NULL"),
            ("InosNetworkCode", "TEXT NULL"),
            ("PackageType", "TEXT NULL"),
            ("IsAgreedTerms", "INTEGER NOT NULL DEFAULT 1"),
            ("VerCode", "TEXT NULL")
        });

        await EnsureSqliteColumnsAsync(db, "NntCks", new (string col, string def)[]
        {
            ("CtsPath", "TEXT NULL"),
            ("CtsPwd", "TEXT NULL")
        });

        await EnsureSqliteColumnsAsync(db, "TempInvoices", new (string col, string def)[]
        {
            ("EffDateStart", "TEXT NULL"),
            ("Mst", "TEXT NULL"),
            ("NntName", "TEXT NULL"),
            ("NntAddress", "TEXT NULL"),
            ("NntPhone", "TEXT NULL"),
            ("NntFax", "TEXT NULL"),
            ("NntEmail", "TEXT NULL"),
            ("NntWebsite", "TEXT NULL"),
            ("NntAccNo", "TEXT NULL"),
            ("NntBankName", "TEXT NULL")
        });

        await EnsureSqliteColumnsAsync(db, "Invoices", new (string col, string def)[]
        {
            ("InvoiceCode", "TEXT NULL"),
            ("InvoiceType", "TEXT NULL"),
            ("InvoiceType2", "TEXT NULL"),
            ("TInvoiceCode", "TEXT NULL"),
            ("InvoiceTGroupCode", "TEXT NULL"),
            ("FormNo", "TEXT NULL"),
            ("SourceInvoiceCode", "TEXT NOT NULL DEFAULT 'INVOICEROOT'"),
            ("InvoiceAdjType", "TEXT NOT NULL DEFAULT 'NORMAL'"),
            ("RefNo", "TEXT NULL"),
            ("ExternalRef", "TEXT NULL"),
            ("InvoiceNoRoot", "TEXT NULL"),
            ("DeleteReason", "TEXT NULL"),
            ("FlagReplaced", "TEXT NOT NULL DEFAULT '0'"),
            ("FlagAdjusted", "TEXT NOT NULL DEFAULT '0'"),
            ("FlagCktm", "TEXT NOT NULL DEFAULT '0'"),
            ("FlagConfirm", "TEXT NOT NULL DEFAULT '0'"),
            ("FlagGiamTru20", "INTEGER NOT NULL DEFAULT 0"),
            ("TotalGiamTru20", "TEXT NOT NULL DEFAULT '0'"),
            ("DeclareNo", "TEXT NULL"),
            ("DeclareDate", "TEXT NULL"),
            ("CustomerNntCode", "TEXT NULL"),
            ("CustomerNntBuyerName", "TEXT NULL"),
            ("CustomerNntPhone", "TEXT NULL"),
            ("CustomerNntEmail", "TEXT NULL"),
            ("EmailSend", "TEXT NULL"),
            ("CustomerNntAccNo", "TEXT NULL"),
            ("CustomerNntBankName", "TEXT NULL"),
            ("GovIdType", "TEXT NULL"),
            ("GovId", "TEXT NULL"),
            ("PaymentMethodCode", "TEXT NOT NULL DEFAULT 'TMCK'"),
            ("CurrencyCode", "TEXT NOT NULL DEFAULT 'VND'"),
            ("CurrencyRate", "TEXT NOT NULL DEFAULT '1'"),
            ("TotalValFees", "TEXT NOT NULL DEFAULT '0'"),
            ("TotalValDiscount", "TEXT NOT NULL DEFAULT '0'"),
            ("TotalValVatOverride", "TEXT NULL"),
            ("TotalValPmt", "TEXT NOT NULL DEFAULT '0'"),
            ("ValGoodsNotDeclareTax", "TEXT NOT NULL DEFAULT '0'"),
            ("ValGoodsNotTaxable", "TEXT NOT NULL DEFAULT '0'"),
            ("ValGoodsNotChargeTax", "TEXT NOT NULL DEFAULT '0'"),
            ("ValGoodsVat5", "TEXT NOT NULL DEFAULT '0'"),
            ("ValVat5", "TEXT NOT NULL DEFAULT '0'"),
            ("ValGoodsVat8", "TEXT NOT NULL DEFAULT '0'"),
            ("ValVat8", "TEXT NOT NULL DEFAULT '0'"),
            ("ValGoodsVat10", "TEXT NOT NULL DEFAULT '0'"),
            ("ValVat10", "TEXT NOT NULL DEFAULT '0'"),
            ("AmountInWords", "TEXT NULL"),
            ("InvoiceCf1", "TEXT NULL"),
            ("InvoiceCf2", "TEXT NULL"),
            ("InvoiceCf3", "TEXT NULL"),
            ("InvoiceCf4", "TEXT NULL"),
            ("InvoiceCf5", "TEXT NULL"),
            ("InvoiceCf6", "TEXT NULL"),
            ("InvoiceCf7", "TEXT NULL"),
            ("InvoiceCf8", "TEXT NULL"),
            ("InvoiceCf9", "TEXT NULL"),
            ("InvoiceCf10", "TEXT NULL"),
            ("AttachedFileName", "TEXT NULL"),
            ("AttachedFilePath", "TEXT NULL"),
            ("Remark", "TEXT NULL"),
            ("SignedDate", "TEXT NULL"),
            ("SerialNumberCa", "TEXT NULL"),
            ("CreateBy", "TEXT NULL"),
            ("LogLuDTimeUtc", "TEXT NULL"),
            ("LogLuBy", "TEXT NULL"),
            ("SendEmailDTimeUtc", "TEXT NULL"),
            ("FlagChange", "TEXT NOT NULL DEFAULT '1'"),
            ("IsLocked", "INTEGER NOT NULL DEFAULT 0"),
            ("TctRefNo", "TEXT NULL"),
            ("TctChapNhan", "TEXT NULL"),
            ("TctMaLoi", "TEXT NULL"),
            ("TctLyDo", "TEXT NULL"),
            ("TctCachXuLy", "TEXT NULL")
        });

        await EnsureSqliteColumnsAsync(db, "InvoiceDtls", new (string col, string def)[]
        {
            ("ProductId", "TEXT NULL"),
            ("ProductName", "TEXT NULL"),
            ("InventoryCode", "TEXT NULL"),
            ("ValAfterTax", "TEXT NOT NULL DEFAULT '0'"),
            ("InvoiceDcf1", "TEXT NULL"),
            ("InvoiceDcf2", "TEXT NULL"),
            ("InvoiceDcf3", "TEXT NULL"),
            ("InvoiceDcf4", "TEXT NULL"),
            ("InvoiceDcf5", "TEXT NULL")
        });

        await EnsureSqliteColumnsAsync(db, "InvoiceImportRows", new (string col, string def)[]
        {
            ("InvoiceCf6", "TEXT NULL"),
            ("InvoiceCf7", "TEXT NULL"),
            ("InvoiceCf8", "TEXT NULL"),
            ("InvoiceCf9", "TEXT NULL"),
            ("InvoiceCf10", "TEXT NULL"),
            ("InvoiceDtlType", "TEXT NOT NULL DEFAULT 'GOODS'"),
            ("InventoryCode", "TEXT NULL"),
            ("RemarkDtl", "TEXT NULL"),
            ("InvoiceDcf1", "TEXT NULL"),
            ("InvoiceDcf2", "TEXT NULL"),
            ("InvoiceDcf3", "TEXT NULL"),
            ("InvoiceDcf4", "TEXT NULL"),
            ("InvoiceDcf5", "TEXT NULL")
        });

        await EnsureSqliteColumnsAsync(db, "PrmPromotions", new (string col, string def)[]
        {
            ("CreateBy", "TEXT NULL"),
            ("LogLuDTimeUtc", "TEXT NULL"),
            ("LogLuBy", "TEXT NULL")
        });

        await EnsureSqliteColumnsAsync(db, "MstDistricts", new (string col, string def)[]
        {
            ("Scope", "TEXT NOT NULL DEFAULT 'BOTH'"),
            ("CreatedAt", "TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP")
        });

        await EnsureSqliteColumnsAsync(db, "MstProvinces", new (string col, string def)[]
        {
            ("CreatedAt", "TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP")
        });

        await EnsureSqliteColumnsAsync(db, "InvoiceLicenses", new (string col, string def)[]
        {
            ("NntId", "INTEGER NULL"),
            ("ParentId", "TEXT NULL"),
            ("QtyRemain", "INTEGER NOT NULL DEFAULT 0"),
            ("Qty", "INTEGER NOT NULL DEFAULT 0"),
            ("CreatedAt", "TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP")
        });

        await EnsureSqliteColumnsAsync(db, "InvoiceTempGroups", new (string col, string def)[]
        {
            ("LogLuDTimeUtc", "TEXT NULL"),
            ("LogLuBy", "TEXT NULL")
        });

#pragma warning disable EF1002
        await db.Database.ExecuteSqlRawAsync(@"
            CREATE TABLE IF NOT EXISTS ""TvanTransmissionQueue"" (
                ""Id"" INTEGER PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""InvoiceId"" INTEGER NULL,
                ""NntId"" INTEGER NULL,
                ""Mst"" TEXT NOT NULL DEFAULT '',
                ""InvoiceCode"" TEXT NOT NULL DEFAULT '',
                ""Symbol"" TEXT NOT NULL DEFAULT '',
                ""InvoiceNo"" TEXT NOT NULL DEFAULT '',
                ""MessageType"" TEXT NOT NULL DEFAULT '200',
                ""ResponseCode"" TEXT NOT NULL DEFAULT '202',
                ""MTDiep"" TEXT NOT NULL DEFAULT '',
                ""HiloEndpoint"" TEXT NOT NULL DEFAULT '',
                ""Status"" TEXT NOT NULL DEFAULT 'QUEUED',
                ""AttemptCount"" INTEGER NOT NULL DEFAULT 0,
                ""MaxAttempts"" INTEGER NOT NULL DEFAULT 3,
                ""LastHttpStatus"" INTEGER NOT NULL DEFAULT 200,
                ""DigestSha256"" TEXT NULL,
                ""SignatureValid"" INTEGER NOT NULL DEFAULT 1,
                ""LastError"" TEXT NULL,
                ""ResponseDetail"" TEXT NULL,
                ""NextRetryAt"" TEXT NULL,
                ""LastAttemptAt"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );");
#pragma warning restore EF1002
    }

    private static async Task EnsureSqliteColumnsAsync(AppDbContext db, string table, (string col, string def)[] cols)
    {
        if (string.IsNullOrWhiteSpace(table) || !System.Text.RegularExpressions.Regex.IsMatch(table, "^[A-Za-z0-9_]+$"))
            throw new ArgumentException("Invalid SQLite table identifier.", nameof(table));
        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var conn = db.Database.GetDbConnection();
        var wasOpen = conn.State == System.Data.ConnectionState.Open;
        if (!wasOpen) await conn.OpenAsync();
        try
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = string.Concat("PRAGMA table_info(\"", table, "\");");
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                if (!reader.IsDBNull(1)) existing.Add(reader.GetString(1));
            }
        }
        finally
        {
            if (!wasOpen) await conn.CloseAsync();
        }

        foreach (var (col, def) in cols)
        {
            if (!existing.Contains(col))
            {
                if (string.IsNullOrWhiteSpace(col) || !System.Text.RegularExpressions.Regex.IsMatch(col, "^[A-Za-z0-9_]+$"))
                    throw new ArgumentException("Invalid SQLite column identifier.", nameof(cols));
                if (string.IsNullOrWhiteSpace(def) || def.Contains(';') || def.Contains("--") || def.Contains("/*"))
                    throw new ArgumentException("Invalid SQLite column definition.", nameof(cols));
                var alterSql = string.Concat("ALTER TABLE \"", table, "\" ADD COLUMN \"", col, "\" ", def, ";");
#pragma warning disable EF1002 // DDL cột cứng nội bộ, không nhận input người dùng
                await db.Database.ExecuteSqlRawAsync(alterSql);
#pragma warning restore EF1002
            }
        }
    }

    private static async Task MigratePostgresAsync(AppDbContext db)
    {
        if (!db.Database.IsNpgsql()) return;
        var def = TenantContext.DefaultOrgId;
        var tables = new[] { "Nnts", "Invoices", "Messages" };
        var sql = new List<string> {
            "CREATE TABLE IF NOT EXISTS minitvan.\"Orgs\" (\"Id\" uuid PRIMARY KEY, \"Name\" text NOT NULL DEFAULT '', \"ShortName\" text NULL, \"ApiKey\" text NOT NULL DEFAULT '', \"CreatedAt\" timestamp NOT NULL DEFAULT now())",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_Orgs_ApiKey\" ON minitvan.\"Orgs\" (\"ApiKey\")",
            "ALTER TABLE minitvan.\"Orgs\" ADD COLUMN IF NOT EXISTS \"ShortName\" text NULL",
            "CREATE TABLE IF NOT EXISTS minitvan.\"NetworkRegistrations\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"NntId\" int NOT NULL, \"CreatedOrgId\" uuid NULL, \"Mst\" text NOT NULL DEFAULT '', \"OrgName\" text NOT NULL DEFAULT '', \"ShortName\" text NULL, \"DlCode\" text NULL, \"SolutionCode\" text NOT NULL DEFAULT 'HDDT', \"PackageIds\" text NULL, \"QtyLicense\" int NOT NULL DEFAULT 1, \"DiscountCode\" text NULL, \"DiscountAmount\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalAmount\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalAmountActual\" numeric(18,2) NOT NULL DEFAULT 0, \"PaymentCode\" text NOT NULL DEFAULT '', \"OrderStatus\" text NOT NULL DEFAULT 'PENDING', \"Remark\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now())",
            "CREATE TABLE IF NOT EXISTS minitvan.\"InvoiceDtls\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"InvoiceId\" int NOT NULL, \"Idx\" int NOT NULL DEFAULT 1, \"Stt\" int NOT NULL DEFAULT 1, \"InvoiceDtlType\" text NOT NULL DEFAULT 'GOODS', \"SpecCode\" text NULL, \"SpecName\" text NOT NULL DEFAULT '', \"UnitCode\" text NULL, \"UnitName\" text NULL, \"Qty\" numeric(18,4) NOT NULL DEFAULT 0, \"UnitPrice\" numeric(18,2) NOT NULL DEFAULT 0, \"DiscountRate\" numeric(9,2) NOT NULL DEFAULT 0, \"ValDiscount\" numeric(18,2) NOT NULL DEFAULT 0, \"ValInvoice\" numeric(18,2) NOT NULL DEFAULT 0, \"VatRateCode\" text NOT NULL DEFAULT 'VAT10', \"VatRate\" numeric(9,2) NOT NULL DEFAULT 10, \"VatDesc\" text NULL, \"ValTax\" numeric(18,2) NOT NULL DEFAULT 0, \"Remark\" text NULL)"
        };
        foreach (var t in tables) sql.Add($"ALTER TABLE minitvan.\"{t}\" ADD COLUMN IF NOT EXISTS \"OrgId\" uuid NOT NULL DEFAULT '{def}'");

        var nntTextCols = new[] { "ShortName", "MstParent", "BusinessRegNo", "PresentBy", "NntPosition", "PresentIdNo", "PresentIdType", "Gender", "ProvinceCode", "DistrictCode", "GovTaxId", "NntMobile", "NntPhone", "NntFax", "RegisterStatus", "TctStatus", "Remark", "AccNo", "AccHolder", "BankName", "CaNumber", "CaOrg", "CaEffDTimeUtcStart", "CaEffDTimeUtcEnd", "ContactName", "ContactPhone", "Website", "BizType", "BizFieldCode", "BizSizeCode", "DlCode", "PackageCode", "NntType", "LogLuBy" };
        foreach (var c in nntTextCols) sql.Add($"ALTER TABLE minitvan.\"Nnts\" ADD COLUMN IF NOT EXISTS \"{c}\" text NULL");
        sql.Add("ALTER TABLE minitvan.\"Nnts\" ADD COLUMN IF NOT EXISTS \"DateOfBirth\" timestamp NULL");
        sql.Add("ALTER TABLE minitvan.\"Nnts\" ADD COLUMN IF NOT EXISTS \"QtyLicense\" int NOT NULL DEFAULT 1");
        sql.Add("ALTER TABLE minitvan.\"Nnts\" ADD COLUMN IF NOT EXISTS \"FlagActive\" text NOT NULL DEFAULT '1'");
        sql.Add("ALTER TABLE minitvan.\"Nnts\" ADD COLUMN IF NOT EXISTS \"LogLuDTimeUtc\" timestamp NULL");

        var invTextCols = new[] { "InvoiceCode", "InvoiceType", "InvoiceType2", "TInvoiceCode", "InvoiceTGroupCode", "FormNo", "RefNo", "ExternalRef", "InvoiceNoRoot", "DeleteReason", "DeclareNo", "DeclareDate", "CustomerNntCode", "CustomerNntBuyerName", "CustomerNntPhone", "CustomerNntEmail", "EmailSend", "CustomerNntAccNo", "CustomerNntBankName", "GovIdType", "GovId", "AmountInWords", "InvoiceCf1", "InvoiceCf2", "InvoiceCf3", "InvoiceCf4", "InvoiceCf5", "InvoiceCf6", "InvoiceCf7", "InvoiceCf8", "InvoiceCf9", "InvoiceCf10", "AttachedFileName", "AttachedFilePath", "Remark", "SerialNumberCa", "CreateBy", "LogLuBy" };
        foreach (var c in invTextCols) sql.Add($"ALTER TABLE minitvan.\"Invoices\" ADD COLUMN IF NOT EXISTS \"{c}\" text NULL");
        sql.Add("CREATE UNIQUE INDEX IF NOT EXISTS \"IX_Invoices_NntId_ExternalRef\" ON minitvan.\"Invoices\" (\"NntId\", \"ExternalRef\")");
        sql.Add("ALTER TABLE minitvan.\"Invoices\" ADD COLUMN IF NOT EXISTS \"SourceInvoiceCode\" text NOT NULL DEFAULT 'INVOICEROOT'");
        sql.Add("ALTER TABLE minitvan.\"Invoices\" ADD COLUMN IF NOT EXISTS \"InvoiceAdjType\" text NOT NULL DEFAULT 'NORMAL'");
        sql.Add("ALTER TABLE minitvan.\"Invoices\" ADD COLUMN IF NOT EXISTS \"FlagReplaced\" text NOT NULL DEFAULT '0'");
        sql.Add("ALTER TABLE minitvan.\"Invoices\" ADD COLUMN IF NOT EXISTS \"FlagAdjusted\" text NOT NULL DEFAULT '0'");
        sql.Add("ALTER TABLE minitvan.\"Invoices\" ADD COLUMN IF NOT EXISTS \"FlagCktm\" text NOT NULL DEFAULT '0'");
        sql.Add("ALTER TABLE minitvan.\"Invoices\" ADD COLUMN IF NOT EXISTS \"FlagConfirm\" text NOT NULL DEFAULT '0'");
        sql.Add("ALTER TABLE minitvan.\"Invoices\" ADD COLUMN IF NOT EXISTS \"FlagGiamTru20\" boolean NOT NULL DEFAULT false");
        sql.Add("ALTER TABLE minitvan.\"Invoices\" ADD COLUMN IF NOT EXISTS \"PaymentMethodCode\" text NOT NULL DEFAULT 'TMCK'");
        sql.Add("ALTER TABLE minitvan.\"Invoices\" ADD COLUMN IF NOT EXISTS \"CurrencyCode\" text NOT NULL DEFAULT 'VND'");
        sql.Add("ALTER TABLE minitvan.\"Invoices\" ADD COLUMN IF NOT EXISTS \"CurrencyRate\" numeric(18,4) NOT NULL DEFAULT 1");
        sql.Add("ALTER TABLE minitvan.\"Invoices\" ADD COLUMN IF NOT EXISTS \"TotalValVatOverride\" numeric(18,2) NULL");
        sql.Add("ALTER TABLE minitvan.\"Invoices\" ALTER COLUMN \"TotalValVatOverride\" DROP NOT NULL");
        foreach (var nc in new[] { "TotalValFees", "TotalValDiscount", "TotalGiamTru20", "TotalValPmt", "ValGoodsNotDeclareTax", "ValGoodsNotTaxable", "ValGoodsNotChargeTax", "ValGoodsVat5", "ValVat5", "ValGoodsVat8", "ValVat8", "ValGoodsVat10", "ValVat10" })
            sql.Add($"ALTER TABLE minitvan.\"Invoices\" ADD COLUMN IF NOT EXISTS \"{nc}\" numeric(18,2) NOT NULL DEFAULT 0");
        sql.Add("ALTER TABLE minitvan.\"Invoices\" ADD COLUMN IF NOT EXISTS \"SignedDate\" timestamp NULL");
        sql.Add("ALTER TABLE minitvan.\"Invoices\" ADD COLUMN IF NOT EXISTS \"LogLuDTimeUtc\" timestamp NULL");
        foreach (var dc in new[] { "ProductId", "ProductName", "InventoryCode", "InvoiceDcf1", "InvoiceDcf2", "InvoiceDcf3", "InvoiceDcf4", "InvoiceDcf5" })
            sql.Add($"ALTER TABLE minitvan.\"InvoiceDtls\" ADD COLUMN IF NOT EXISTS \"{dc}\" text NULL");
        sql.Add("ALTER TABLE minitvan.\"InvoiceDtls\" ADD COLUMN IF NOT EXISTS \"ValAfterTax\" numeric(18,2) NOT NULL DEFAULT 0");
        foreach (var nc2 in new[] { "TradeName", "WardCode", "ChiefAccountant", "CertificateNo", "IssueBy", "MstTctnOut", "MstTctnIn" })
            sql.Add($"ALTER TABLE minitvan.\"Nnts\" ADD COLUMN IF NOT EXISTS \"{nc2}\" text NULL");
        sql.Add("ALTER TABLE minitvan.\"Nnts\" ADD COLUMN IF NOT EXISTS \"IssueDate\" timestamp NULL");
        sql.Add("ALTER TABLE minitvan.\"NetworkRegistrations\" ADD COLUMN IF NOT EXISTS \"RegistrationType\" text NOT NULL DEFAULT 'NETWORK'");
        foreach (var rc in new[] { "UserCode", "UserFullName", "PaymentMethod", "AgencyTaxCode", "PartnerCode" })
            sql.Add($"ALTER TABLE minitvan.\"NetworkRegistrations\" ADD COLUMN IF NOT EXISTS \"{rc}\" text NULL");
        sql.Add("ALTER TABLE minitvan.\"NetworkRegistrations\" ADD COLUMN IF NOT EXISTS \"IsUseCode\" boolean NOT NULL DEFAULT true");
        sql.Add("ALTER TABLE minitvan.\"NetworkRegistrations\" ADD COLUMN IF NOT EXISTS \"ContractStartDate\" timestamp NULL");
        sql.Add("ALTER TABLE minitvan.\"NetworkRegistrations\" ADD COLUMN IF NOT EXISTS \"ContractEndDate\" timestamp NULL");
        sql.Add("ALTER TABLE minitvan.\"Invoices\" ADD COLUMN IF NOT EXISTS \"SendEmailDTimeUtc\" timestamp NULL");
        sql.Add("ALTER TABLE minitvan.\"Invoices\" ADD COLUMN IF NOT EXISTS \"FlagChange\" text NOT NULL DEFAULT '1'");
        sql.Add("ALTER TABLE minitvan.\"Invoices\" ADD COLUMN IF NOT EXISTS \"IsLocked\" boolean NOT NULL DEFAULT false");
        foreach (var tctCol in new[] { "TctRefNo", "TctChapNhan", "TctMaLoi", "TctLyDo", "TctCachXuLy" })
            sql.Add($"ALTER TABLE minitvan.\"Invoices\" ADD COLUMN IF NOT EXISTS \"{tctCol}\" text NULL");
        sql.Add("CREATE TABLE IF NOT EXISTS minitvan.\"NntCks\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"NntId\" int NOT NULL, \"CaNumber\" text NOT NULL DEFAULT '', \"CaOrg\" text NULL, \"Subject\" text NULL, \"CaEffDTimeUtcStart\" text NULL, \"CaEffDTimeUtcEnd\" text NULL, \"CtsPath\" text NULL, \"CtsPwd\" text NULL, \"FlagActive\" text NOT NULL DEFAULT '1', \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"UpdatedAt\" timestamp NULL)");
        sql.Add("ALTER TABLE minitvan.\"NntCks\" ADD COLUMN IF NOT EXISTS \"CtsPath\" text NULL");
        sql.Add("ALTER TABLE minitvan.\"NntCks\" ADD COLUMN IF NOT EXISTS \"CtsPwd\" text NULL");
        sql.Add("CREATE TABLE IF NOT EXISTS minitvan.\"TempInvoices\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"NntId\" int NULL, \"TInvoiceCode\" text NOT NULL DEFAULT '', \"TInvoiceName\" text NOT NULL DEFAULT '', \"InvoiceType\" text NOT NULL DEFAULT '01GTKT', \"FormNo\" text NOT NULL DEFAULT '1', \"Symbol\" text NOT NULL DEFAULT '1C26TAA', \"InvoiceTGroupCode\" text NOT NULL DEFAULT 'INVOICETEMGROUP_CUSTOMIZE', \"BatchNo\" text NULL, \"StartInvoiceNo\" int NOT NULL DEFAULT 1, \"EndInvoiceNo\" int NOT NULL DEFAULT 1000, \"LastInvoiceNo\" int NOT NULL DEFAULT 0, \"QtyUsed\" int NOT NULL DEFAULT 0, \"QtyCancel\" int NOT NULL DEFAULT 0, \"QtyRemain\" int NOT NULL DEFAULT 1000, \"FlagCqtCode\" text NOT NULL DEFAULT 'C', \"FlagStyleComma\" text NOT NULL DEFAULT '0', \"FlagActive\" text NOT NULL DEFAULT '1', \"Status\" text NOT NULL DEFAULT 'DRAFT', \"EffDateStart\" timestamp NULL, \"ReportbroJson\" text NULL, \"Mst\" text NULL, \"NntName\" text NULL, \"NntAddress\" text NULL, \"NntPhone\" text NULL, \"NntFax\" text NULL, \"NntEmail\" text NULL, \"NntWebsite\" text NULL, \"NntAccNo\" text NULL, \"NntBankName\" text NULL, \"Note\" text NULL, \"CreateBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"UpdatedAt\" timestamp NULL)");
        sql.Add("ALTER TABLE minitvan.\"TempInvoices\" ADD COLUMN IF NOT EXISTS \"EffDateStart\" timestamp NULL");
        foreach (var tc in new[] { "Mst", "NntName", "NntAddress", "NntPhone", "NntFax", "NntEmail", "NntWebsite", "NntAccNo", "NntBankName" })
            sql.Add($"ALTER TABLE minitvan.\"TempInvoices\" ADD COLUMN IF NOT EXISTS \"{tc}\" text NULL");
        sql.Add("ALTER TABLE minitvan.\"NetworkRegistrations\" ADD COLUMN IF NOT EXISTS \"VerCode\" text NULL");
        sql.Add("ALTER TABLE minitvan.\"NetworkRegistrations\" ADD COLUMN IF NOT EXISTS \"ParentOrgId\" uuid NULL");
        sql.Add("ALTER TABLE minitvan.\"NetworkRegistrations\" ADD COLUMN IF NOT EXISTS \"InosNetworkCode\" text NULL");
        sql.Add("ALTER TABLE minitvan.\"NetworkRegistrations\" ADD COLUMN IF NOT EXISTS \"PackageType\" text NULL");
        sql.Add("ALTER TABLE minitvan.\"NetworkRegistrations\" ADD COLUMN IF NOT EXISTS \"IsAgreedTerms\" boolean NOT NULL DEFAULT true");
        sql.Add("CREATE TABLE IF NOT EXISTS minitvan.\"ServicePackages\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"PackageCode\" text NOT NULL DEFAULT '', \"PackageName\" text NOT NULL DEFAULT '', \"Description\" text NULL, \"InvoiceQuantity\" int NOT NULL DEFAULT 0, \"DurationMonths\" int NOT NULL DEFAULT 12, \"UnitPrice\" numeric(18,2) NOT NULL DEFAULT 0, \"VatRate\" numeric(9,2) NOT NULL DEFAULT 10, \"SolutionCode\" text NOT NULL DEFAULT 'HDDT', \"LicenseType\" text NULL, \"IsDiscountable\" boolean NOT NULL DEFAULT true, \"IsActive\" boolean NOT NULL DEFAULT true, \"CreatedAt\" timestamp NOT NULL DEFAULT now())");
        sql.Add("CREATE TABLE IF NOT EXISTS minitvan.\"PackageOrders\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"NntId\" int NOT NULL, \"TaxCode\" text NOT NULL DEFAULT '', \"OrderCode\" text NOT NULL DEFAULT '', \"PackageId\" int NOT NULL, \"PackageCode\" text NOT NULL DEFAULT '', \"PackageName\" text NOT NULL DEFAULT '', \"Quantity\" int NOT NULL DEFAULT 1, \"InvoiceQuantity\" int NOT NULL DEFAULT 0, \"DurationMonths\" int NOT NULL DEFAULT 12, \"UnitPrice\" numeric(18,2) NOT NULL DEFAULT 0, \"SubTotal\" numeric(18,2) NOT NULL DEFAULT 0, \"DiscountCode\" text NULL, \"DiscountAmount\" numeric(18,2) NOT NULL DEFAULT 0, \"VatRate\" numeric(9,2) NOT NULL DEFAULT 10, \"VatAmount\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalPrice\" numeric(18,2) NOT NULL DEFAULT 0, \"OrderDate\" timestamp NOT NULL DEFAULT now(), \"PaymentMethod\" text NOT NULL DEFAULT 'VNPAY', \"PaymentStatus\" int NOT NULL DEFAULT 0, \"ActivationDate\" timestamp NULL, \"ExpiryDate\" timestamp NULL, \"InvoiceBuyerName\" text NULL, \"InvoiceBuyerTaxCode\" text NULL, \"InvoiceBuyerAddress\" text NULL, \"InvoiceBuyerEmail\" text NULL, \"Remark\" text NULL, \"CreateBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"UpdatedAt\" timestamp NULL)");
        sql.Add("CREATE TABLE IF NOT EXISTS minitvan.\"DmsInvoices\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"NntId\" int NULL, \"RefId\" text NOT NULL DEFAULT '', \"TransactionId\" text NOT NULL DEFAULT '', \"TaxCode\" text NOT NULL DEFAULT '', \"InvoiceTemplate\" text NOT NULL DEFAULT '1', \"InvoiceSeries\" text NOT NULL DEFAULT '1C26TAA', \"InvoiceNo\" text NULL, \"InvoiceDate\" timestamp NOT NULL DEFAULT now(), \"BuyerTaxCode\" text NULL, \"BuyerName\" text NOT NULL DEFAULT '', \"BuyerUnitName\" text NULL, \"BuyerAddress\" text NULL, \"BuyerEmail\" text NULL, \"TotalAmountWithoutVat\" numeric(18,2) NOT NULL DEFAULT 0, \"VatRate\" numeric(9,2) NOT NULL DEFAULT 10, \"TotalVatAmount\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalAmount\" numeric(18,2) NOT NULL DEFAULT 0, \"Status\" int NOT NULL DEFAULT 0, \"IssuedInvoiceId\" int NULL, \"SourceType\" text NOT NULL DEFAULT 'DMS', \"DetailErr\" text NULL, \"SerialNumberCa\" text NULL, \"SignedDate\" timestamp NULL, \"CreateBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"UpdatedAt\" timestamp NULL)");
        sql.Add("CREATE TABLE IF NOT EXISTS minitvan.\"InvoiceTemplateConfigs\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"NntId\" int NULL, \"TaxCode\" text NOT NULL DEFAULT '', \"SellerName\" text NOT NULL DEFAULT '', \"SellerAddress\" text NULL, \"SellerPhone\" text NULL, \"SellerBankAccount\" text NULL, \"TemplateCode\" text NOT NULL DEFAULT '', \"TemplateName\" text NOT NULL DEFAULT '', \"InvoiceTemplate\" text NOT NULL DEFAULT '1', \"InvoiceSeries\" text NOT NULL DEFAULT '1C26TAA', \"TemplateType\" text NOT NULL DEFAULT 'C', \"GroupCode\" text NOT NULL DEFAULT 'MAUNVAT', \"LogoPath\" text NULL, \"BackgroundFile\" text NULL, \"FooterNote\" text NULL, \"IsDefault\" boolean NOT NULL DEFAULT false, \"IsActive\" boolean NOT NULL DEFAULT true, \"CreateBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"UpdatedAt\" timestamp NULL)");
        sql.Add("CREATE TABLE IF NOT EXISTS minitvan.\"InvoiceInputs\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"NntId\" int NULL, \"InvoiceCode\" text NOT NULL DEFAULT '', \"Mst\" text NOT NULL DEFAULT '', \"NntFullName\" text NOT NULL DEFAULT '', \"NntFullAddress\" text NULL, \"NntPhone\" text NULL, \"NntEmail\" text NULL, \"NntAccNo\" text NULL, \"NntBankName\" text NULL, \"CustomerMst\" text NOT NULL DEFAULT '', \"CustomerNntCode\" text NULL, \"CustomerNntName\" text NOT NULL DEFAULT '', \"CustomerNntAddress\" text NULL, \"CustomerNntBuyerName\" text NULL, \"FormNo\" text NOT NULL DEFAULT '1', \"Sign\" text NOT NULL DEFAULT '1C26TAA', \"InvoiceNo\" text NOT NULL DEFAULT '', \"InvoiceDateUtc\" timestamp NOT NULL DEFAULT now(), \"TInvoiceCode\" text NULL, \"PaymentMethodCode\" text NOT NULL DEFAULT 'TMCK', \"CurrencyCode\" text NOT NULL DEFAULT 'VND', \"CurrencyRate\" numeric(18,4) NOT NULL DEFAULT 1, \"TotalValInvoice\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalValVat\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalValPmt\" numeric(18,2) NOT NULL DEFAULT 0, \"ValGoodsNotTaxable\" numeric(18,2) NOT NULL DEFAULT 0, \"ValGoodsNotChargeTax\" numeric(18,2) NOT NULL DEFAULT 0, \"ValGoodsVat5\" numeric(18,2) NOT NULL DEFAULT 0, \"ValVat5\" numeric(18,2) NOT NULL DEFAULT 0, \"ValGoodsVat8\" numeric(18,2) NOT NULL DEFAULT 0, \"ValVat8\" numeric(18,2) NOT NULL DEFAULT 0, \"ValGoodsVat10\" numeric(18,2) NOT NULL DEFAULT 0, \"ValVat10\" numeric(18,2) NOT NULL DEFAULT 0, \"InvoiceVerifyCqtCode\" text NULL, \"InvoiceStatus\" text NOT NULL DEFAULT 'PENDING', \"FlagChange\" text NOT NULL DEFAULT '1', \"EmailSend\" text NULL, \"Remark\" text NULL, \"CreateBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"UpdatedAt\" timestamp NULL)");
        sql.Add("ALTER TABLE minitvan.\"InvoiceTemplateConfigs\" ADD COLUMN IF NOT EXISTS \"BannerColor\" text NULL");
        sql.Add("ALTER TABLE minitvan.\"InvoiceTemplateConfigs\" ADD COLUMN IF NOT EXISTS \"InvoiceTitleEn\" text NULL");
        sql.Add("ALTER TABLE minitvan.\"InvoiceTemplateConfigs\" ADD COLUMN IF NOT EXISTS \"XmlContent\" text NULL");
        sql.Add("CREATE TABLE IF NOT EXISTS minitvan.\"PasswordResetRequests\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"Email\" text NOT NULL DEFAULT '', \"ResetCode\" text NOT NULL DEFAULT '', \"TokenHash\" text NOT NULL DEFAULT '', \"RequestedByIp\" text NULL, \"Status\" text NOT NULL DEFAULT 'PENDING', \"ExpiresAt\" timestamp NOT NULL DEFAULT now(), \"UsedAt\" timestamp NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now())");
        sql.Add("CREATE TABLE IF NOT EXISTS minitvan.\"UserActivationLogs\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"NntId\" int NULL, \"NetworkRegistrationId\" int NULL, \"Mst\" text NULL, \"Uuid\" text NULL, \"NetworkId\" text NULL, \"UserCode\" text NULL, \"Email\" text NULL, \"ActivationType\" text NOT NULL DEFAULT 'ACTIVE_MST', \"Success\" boolean NOT NULL DEFAULT false, \"DetailErr\" text NULL, \"ActivatedAt\" timestamp NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now())");
        sql.Add("CREATE TABLE IF NOT EXISTS minitvan.\"PaymentOrderVnps\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"PackageOrderId\" int NULL, \"NetworkRegistrationId\" int NULL, \"PmtOrdNo\" text NOT NULL DEFAULT '', \"VnpAmount\" text NULL, \"VnpBankCode\" text NULL, \"VnpBankTranNo\" text NULL, \"VnpCardType\" text NULL, \"VnpOrderInfo\" text NULL, \"VnpPayDate\" text NULL, \"VnpResponseCode\" text NOT NULL DEFAULT '', \"VnpTmnCode\" text NULL, \"VnpTransactionNo\" text NULL, \"VnpTxnRef\" text NOT NULL DEFAULT '', \"VnpSecureHashType\" text NULL, \"VnpSecureHash\" text NULL, \"IsSignatureValid\" boolean NOT NULL DEFAULT false, \"FlagShowPopup\" text NOT NULL DEFAULT '0', \"ResultMessage\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now())");
        sql.Add("CREATE TABLE IF NOT EXISTS minitvan.\"CustomerNnts\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"NntId\" int NULL, \"CustomerNntCode\" text NOT NULL DEFAULT '', \"Mst\" text NOT NULL DEFAULT '', \"CustomerMst\" text NULL, \"NetworkId\" text NULL, \"AccCenterCode\" text NULL, \"CustomerNntName\" text NOT NULL DEFAULT '', \"CustomerNntType\" text NULL, \"CustomerNntAddress\" text NOT NULL DEFAULT '', \"CustomerNntEmail\" text NULL, \"CustomerNntPhone\" text NULL, \"CustomerNntFax\" text NULL, \"ContactName\" text NULL, \"ContactPhone\" text NULL, \"ContactEmail\" text NULL, \"CustomerNntDob\" text NULL, \"ProvinceCode\" text NULL, \"ProvinceName\" text NULL, \"DistrictCode\" text NULL, \"DistrictName\" text NULL, \"AccNo\" text NULL, \"BankName\" text NULL, \"GovIdType\" text NULL, \"GovId\" text NULL, \"Remark\" text NULL, \"FlagActive\" text NOT NULL DEFAULT '1', \"LogLuDTimeUtc\" timestamp NULL, \"LogLuBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now())");
        sql.Add("CREATE TABLE IF NOT EXISTS minitvan.\"InvoiceImportRows\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"NntId\" int NULL, \"BatchCode\" text NOT NULL DEFAULT '', \"FileName\" text NULL, \"Idx\" int NOT NULL DEFAULT 1, \"InvoiceCode\" text NOT NULL DEFAULT '', \"InvoiceNo\" text NULL, \"FormNo\" text NOT NULL DEFAULT '1', \"Sign\" text NOT NULL DEFAULT '1C26TAA', \"InvoiceDateUtc\" text NULL, \"InvoiceStatus\" text NOT NULL DEFAULT 'DRAFT', \"CustomerNntCode\" text NULL, \"CustomerNntName\" text NOT NULL DEFAULT '', \"CustomerNntAddress\" text NULL, \"CustomerNntBuyerName\" text NULL, \"CustomerMst\" text NULL, \"CustomerNntPhone\" text NULL, \"CustomerNntAccNo\" text NULL, \"CustomerNntBankName\" text NULL, \"CustomerNntEmail\" text NULL, \"EmailSend\" text NULL, \"MailSentDateTime\" timestamp NULL, \"PaymentMethodCode\" text NOT NULL DEFAULT 'TMCK', \"CurrencyCode\" text NOT NULL DEFAULT 'VND', \"CurrencyRate\" numeric(18,4) NOT NULL DEFAULT 1, \"GovIdType\" text NULL, \"GovId\" text NULL, \"InvoiceCf1\" text NULL, \"InvoiceCf2\" text NULL, \"InvoiceCf3\" text NULL, \"InvoiceCf4\" text NULL, \"InvoiceCf5\" text NULL, \"SpecCode\" text NULL, \"SpecName\" text NOT NULL DEFAULT '', \"VatRateCode\" text NOT NULL DEFAULT 'VAT10', \"VatRate\" numeric(9,2) NOT NULL DEFAULT 10, \"UnitCode\" text NULL, \"UnitName\" text NULL, \"UnitPrice\" numeric(18,2) NOT NULL DEFAULT 0, \"Qty\" numeric(18,4) NOT NULL DEFAULT 1, \"ValInvoice\" numeric(18,2) NOT NULL DEFAULT 0, \"ValTax\" numeric(18,2) NOT NULL DEFAULT 0, \"DiscountRate\" numeric(9,2) NOT NULL DEFAULT 0, \"ValDiscount\" numeric(18,2) NOT NULL DEFAULT 0, \"ValGoodsNotDeclareTax\" numeric(18,2) NOT NULL DEFAULT 0, \"ValGoodsNotTaxable\" numeric(18,2) NOT NULL DEFAULT 0, \"ValGoodsNotChargeTax\" numeric(18,2) NOT NULL DEFAULT 0, \"ValGoodsVat5\" numeric(18,2) NOT NULL DEFAULT 0, \"ValVat5\" numeric(18,2) NOT NULL DEFAULT 0, \"ValGoodsVat8\" numeric(18,2) NOT NULL DEFAULT 0, \"ValVat8\" numeric(18,2) NOT NULL DEFAULT 0, \"ValGoodsVat10\" numeric(18,2) NOT NULL DEFAULT 0, \"ValVat10\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalValInvoice\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalValVat\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalValPmt\" numeric(18,2) NOT NULL DEFAULT 0, \"Remark\" text NULL, \"ImportResult\" text NULL, \"ErrorCode\" text NULL, \"ErrorDetail\" text NULL, \"CreatedInvoiceId\" int NULL, \"CreateBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now())");
        sql.Add("CREATE TABLE IF NOT EXISTS minitvan.\"InvoiceTempGroups\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"InvoiceTGroupCode\" text NOT NULL DEFAULT '', \"NetworkId\" text NULL, \"Mst\" text NULL, \"VatType\" text NOT NULL DEFAULT '1VAT', \"TtType\" text NOT NULL DEFAULT 'TT78', \"InvoiceTGroupName\" text NOT NULL DEFAULT '', \"InvoiceTGroupBody\" text NULL, \"FilePathThumbnail\" text NULL, \"SpecPrdType\" text NOT NULL DEFAULT 'SPEC', \"FlagActive\" text NOT NULL DEFAULT '1', \"CreatedAt\" timestamp NOT NULL DEFAULT now())");
        sql.Add("CREATE TABLE IF NOT EXISTS minitvan.\"MstInvoiceNntTypes\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"InvoiceNntTypeCode\" text NOT NULL DEFAULT 'T', \"Desc\" text NOT NULL DEFAULT '', \"TtType\" text NOT NULL DEFAULT 'TT78', \"FlagActive\" text NOT NULL DEFAULT '1', \"CreatedAt\" timestamp NOT NULL DEFAULT now())");
        sql.Add("CREATE TABLE IF NOT EXISTS minitvan.\"DmsSignLogs\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"DmsInvoiceId\" int NULL, \"OsDmsRefNo\" text NOT NULL DEFAULT '', \"InvoiceCode\" text NOT NULL DEFAULT '', \"Mst\" text NULL, \"SerialNumberCa\" text NULL, \"CertSubject\" text NULL, \"MaTDiep\" text NULL, \"FileBase64\" text NULL, \"EmailSend\" text NULL, \"SignStatus\" text NOT NULL DEFAULT 'PENDING', \"MultiSignCode\" text NULL, \"DetailErr\" text NULL, \"SignedDate\" timestamp NULL, \"CreateBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now())");
        foreach (var impCol in new[] { "InvoiceCf6", "InvoiceCf7", "InvoiceCf8", "InvoiceCf9", "InvoiceCf10", "InventoryCode", "RemarkDtl", "InvoiceDcf1", "InvoiceDcf2", "InvoiceDcf3", "InvoiceDcf4", "InvoiceDcf5" })
            sql.Add($"ALTER TABLE minitvan.\"InvoiceImportRows\" ADD COLUMN IF NOT EXISTS \"{impCol}\" text NULL");
        sql.Add("ALTER TABLE minitvan.\"InvoiceImportRows\" ADD COLUMN IF NOT EXISTS \"InvoiceDtlType\" text NOT NULL DEFAULT 'GOODS'");
        sql.Add("CREATE TABLE IF NOT EXISTS minitvan.\"MstProvinces\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ProvinceCode\" text NOT NULL DEFAULT '', \"ProvinceName\" text NOT NULL DEFAULT '', \"FlagActive\" text NOT NULL DEFAULT '1', \"LogLuDTimeUtc\" timestamp NULL, \"LogLuBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now())");
        sql.Add("CREATE TABLE IF NOT EXISTS minitvan.\"MstDistricts\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"DistrictCode\" text NOT NULL DEFAULT '', \"ProvinceCode\" text NOT NULL DEFAULT '', \"DistrictName\" text NOT NULL DEFAULT '', \"FlagActive\" text NOT NULL DEFAULT '1', \"LogLuDTimeUtc\" timestamp NULL, \"LogLuBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now())");
        sql.Add("CREATE TABLE IF NOT EXISTS minitvan.\"MstInvoiceTypes\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"InvoiceType\" text NOT NULL DEFAULT '', \"NetworkId\" text NULL, \"InvoiceTypeName\" text NOT NULL DEFAULT '', \"Remark\" text NULL, \"FlagActive\" text NOT NULL DEFAULT '1', \"TtType\" text NOT NULL DEFAULT 'TT78', \"LogLuDTimeUtc\" timestamp NULL, \"LogLuBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now())");
        sql.Add("CREATE TABLE IF NOT EXISTS minitvan.\"PrdProductIds\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ProductId\" text NOT NULL DEFAULT '', \"NetworkProductIdCode\" text NULL, \"SpecCode\" text NOT NULL DEFAULT '', \"MsSpecName\" text NULL, \"PrdCustomFieldCode\" text NULL, \"ProductionDate\" timestamp NULL, \"LotNo\" text NULL, \"BuyDate\" timestamp NULL, \"SecretNo\" text NULL, \"WarrantyStartDate\" timestamp NULL, \"WarrantyExpiredDate\" timestamp NULL, \"WarrantyDuration\" int NULL, \"RefNo1\" text NULL, \"RefBiz1\" text NULL, \"RefNo2\" text NULL, \"RefBiz2\" text NULL, \"RefNo3\" text NULL, \"RefBiz3\" text NULL, \"Buyer\" text NULL, \"ProductIdStatus\" text NOT NULL DEFAULT 'ACTIVE', \"CustomField1\" text NULL, \"CustomField2\" text NULL, \"CustomField3\" text NULL, \"CustomField4\" text NULL, \"CustomField5\" text NULL, \"MspUnitCode\" text NULL, \"MspUnitName\" text NULL, \"MsCustomField1\" text NULL, \"FlagActive\" text NOT NULL DEFAULT '1', \"LogLuDTimeUtc\" timestamp NULL, \"LogLuBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now())");
        sql.Add("CREATE TABLE IF NOT EXISTS minitvan.\"InvoiceLicenses\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"NntId\" int NULL, \"Mst\" text NOT NULL DEFAULT '', \"NetworkId\" text NULL, \"ParentId\" text NULL, \"TotalQty\" int NOT NULL DEFAULT 0, \"TotalQtyIssued\" int NOT NULL DEFAULT 0, \"TotalQtyUsed\" int NOT NULL DEFAULT 0, \"TotalQtyCancel\" int NOT NULL DEFAULT 0, \"QtyRemain\" int NOT NULL DEFAULT 0, \"Qty\" int NOT NULL DEFAULT 0, \"FlagActive\" text NOT NULL DEFAULT '1', \"LogLuDTimeUtc\" timestamp NULL, \"LogLuBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now())");
        sql.Add("ALTER TABLE minitvan.\"InvoiceLicenses\" ADD COLUMN IF NOT EXISTS \"Qty\" int NOT NULL DEFAULT 0");
        sql.Add("ALTER TABLE minitvan.\"MstDistricts\" ADD COLUMN IF NOT EXISTS \"Scope\" text NOT NULL DEFAULT 'BOTH'");
        sql.Add("ALTER TABLE minitvan.\"InvoiceTempGroups\" ADD COLUMN IF NOT EXISTS \"LogLuDTimeUtc\" timestamp NULL");
        sql.Add("ALTER TABLE minitvan.\"InvoiceTempGroups\" ADD COLUMN IF NOT EXISTS \"LogLuBy\" text NULL");
        sql.Add("CREATE TABLE IF NOT EXISTS minitvan.\"PrmPromotions\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"PrmCodeSys\" text NOT NULL DEFAULT '', \"NetworkId\" text NULL, \"PrmCode\" text NOT NULL DEFAULT '', \"PrmMainType\" text NOT NULL DEFAULT 'PRODUCT', \"PrmPrdType\" text NOT NULL DEFAULT 'PRODUCTUPDCBYQTY', \"PrmName\" text NOT NULL DEFAULT '', \"BudgetVal\" numeric(18,2) NOT NULL DEFAULT 0, \"EffDTimeStart\" timestamp NULL, \"EffDTimeEnd\" timestamp NULL, \"FlagParallel\" text NOT NULL DEFAULT '1', \"FlagMulti\" text NOT NULL DEFAULT '0', \"FlagAllOrg\" text NOT NULL DEFAULT '1', \"PrmStatus\" text NOT NULL DEFAULT 'APPROVE', \"FlagShow\" text NOT NULL DEFAULT '1', \"MprmptPrmPrmTypeName\" text NULL, \"Remark\" text NULL, \"FlagActive\" text NOT NULL DEFAULT '1', \"CreateBy\" text NULL, \"LogLuDTimeUtc\" timestamp NULL, \"LogLuBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now())");
        sql.Add("ALTER TABLE minitvan.\"PrmPromotions\" ADD COLUMN IF NOT EXISTS \"CreateBy\" text NULL");
        sql.Add("ALTER TABLE minitvan.\"PrmPromotions\" ADD COLUMN IF NOT EXISTS \"LogLuDTimeUtc\" timestamp NULL");
        sql.Add("ALTER TABLE minitvan.\"PrmPromotions\" ADD COLUMN IF NOT EXISTS \"LogLuBy\" text NULL");
        sql.Add("CREATE TABLE IF NOT EXISTS minitvan.\"PrmPromotionPrms\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"PrmPromotionId\" int NOT NULL, \"PrmCodeSys\" text NOT NULL DEFAULT '', \"Idx\" int NOT NULL DEFAULT 1, \"MapIdx\" int NOT NULL DEFAULT 1, \"Qty\" numeric(18,4) NOT NULL DEFAULT 1, \"UpDc\" numeric(18,2) NULL, \"UpRateDc\" numeric(9,2) NULL, \"UpDcMax\" numeric(18,2) NULL, \"ValOrdDc\" numeric(18,2) NULL, \"ValOrdRateDc\" numeric(9,2) NULL, \"ValOrdDcMax\" numeric(18,2) NULL, \"CurrencyCode\" text NOT NULL DEFAULT 'VND', \"ExchangeRate\" numeric(18,4) NOT NULL DEFAULT 1, \"FlagOverwriteUpSell\" text NOT NULL DEFAULT '0', \"SetCountOrd\" numeric(18,2) NOT NULL DEFAULT 1, \"FlagActive\" text NOT NULL DEFAULT '1')");
        sql.Add("CREATE TABLE IF NOT EXISTS minitvan.\"PrmPromotionPrmSpecs\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"PrmPromotionId\" int NOT NULL, \"PrmCodeSys\" text NOT NULL DEFAULT '', \"Idx\" int NOT NULL DEFAULT 1, \"MapIdx\" int NOT NULL DEFAULT 1, \"RefCode\" text NOT NULL DEFAULT '', \"RefType\" text NOT NULL DEFAULT 'PRODUCT', \"URefCode\" text NULL, \"URefName\" text NULL, \"UUnitCode\" text NULL, \"UVatRateCode\" text NULL, \"UVatRate\" numeric(9,2) NULL, \"ProductImagePath\" text NULL, \"FlagActive\" text NOT NULL DEFAULT '1')");
        sql.Add("CREATE TABLE IF NOT EXISTS minitvan.\"TvanTransmissionQueue\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"InvoiceId\" int NULL, \"NntId\" int NULL, \"Mst\" text NOT NULL DEFAULT '', \"InvoiceCode\" text NOT NULL DEFAULT '', \"Symbol\" text NOT NULL DEFAULT '', \"InvoiceNo\" text NOT NULL DEFAULT '', \"MessageType\" text NOT NULL DEFAULT '200', \"ResponseCode\" text NOT NULL DEFAULT '202', \"MTDiep\" text NOT NULL DEFAULT '', \"HiloEndpoint\" text NOT NULL DEFAULT '', \"Status\" text NOT NULL DEFAULT 'QUEUED', \"AttemptCount\" int NOT NULL DEFAULT 0, \"MaxAttempts\" int NOT NULL DEFAULT 3, \"LastHttpStatus\" int NOT NULL DEFAULT 200, \"DigestSha256\" text NULL, \"SignatureValid\" boolean NOT NULL DEFAULT true, \"LastError\" text NULL, \"ResponseDetail\" text NULL, \"NextRetryAt\" timestamp NULL, \"LastAttemptAt\" timestamp NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now())");

        foreach (var s in sql) try { await db.Database.ExecuteSqlRawAsync(s); } catch (Exception ex) { Console.Error.WriteLine($"[MiniTVAN] Seeder DDL skipped ({ex.GetType().Name})"); }
    }
}
