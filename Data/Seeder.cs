using Microsoft.EntityFrameworkCore;
using MiniTVAN.Models;
namespace MiniTVAN.Data;

public static class Seeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        await db.Database.EnsureCreatedAsync();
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
                DlCode = "idocNet",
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
                DlCode = "idocNet",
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
                    FlagActive = "1"
                });
                await db.SaveChangesAsync();
            }
        }

        if (!await db.MasterRegistrations.AnyAsync())
        {
            db.MasterRegistrations.Add(new MasterRegistration
            {
                MasterCode = "MST2026-001",
                MasterName = "Tập đoàn Ô tô Đông Đô Holdings",
                MasterTaxCode = "0101243150",
                ContractNo = "HD-MASTER-2026/01",
                ContractDate = DateTime.Today.AddDays(-15),
                ExpiryDate = DateTime.Today.AddYears(1),
                TotalAllocatedInvoices = 10000,
                PricePerInvoice = 350m,
                TotalAmount = 3_500_000m,
                DlCode = "idocNet",
                Address = "Số 18 Phạm Hùng, Nam Từ Liêm, Hà Nội",
                ContactName = "Nguyễn Minh Đức",
                ContactPhone = "0912345678",
                ContactEmail = "master@dongdo.vn",
                PackageIds = "TVAN_MASTER_10000",
                PaymentMethod = "BANK",
                Status = "ACTIVE",
                CreateBy = "seed",
                SubAccounts = new List<MasterSubAccount>
                {
                    new() { SubTaxCode = "0312345673", SubCompanyName = "Chi nhánh Miền Nam", AssignedQuota = 4000, UsedQuota = 120, IsActive = true },
                    new() { SubTaxCode = "0100100008", SubCompanyName = "Chi nhánh Hải Phòng", AssignedQuota = 3000, UsedQuota = 45, IsActive = true }
                }
            });
            await db.SaveChangesAsync();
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
                BatchNo = "BK-TAM-2026-001",
                StartInvoiceNo = 1,
                EndInvoiceNo = 5000,
                LastInvoiceNo = 3,
                QtyUsed = 3,
                QtyRemain = 4997,
                FlagCqtCode = "C",
                FlagActive = "1",
                Status = "ISSUED",
                ReportbroJson = "{\"version\":2,\"documentProperties\":{\"pageFormat\":\"A4\",\"unit\":\"mm\",\"orientation\":\"portrait\"},\"docElements\":[{\"elementType\":\"text\",\"id\":1,\"content\":\"HÓA ĐƠN GIÁ TRỊ GIA TĂNG (MẪU REPORTBRO)\"}],\"parameters\":[]}",
                TotalAmountWithoutVat = 25_000_000m,
                TotalVatAmount = 2_500_000m,
                TotalAmount = 27_500_000m,
                Note = "Bảng kê mẫu khởi tạo ReportBro",
                CreateBy = "seed",
                Items = new List<TempInvoiceItem>
                {
                    new() { Idx = 1, ItemCode = "DV001", ItemName = "Dịch vụ bảo dưỡng định kỳ", Unit = "Gói", Quantity = 2, UnitPrice = 10_000_000m, AmountWithoutVat = 20_000_000m, VatRate = 10m, VatAmount = 2_000_000m, TotalAmount = 22_000_000m },
                    new() { Idx = 2, ItemCode = "VT002", ItemName = "Phụ tùng chính hãng", Unit = "Bộ", Quantity = 1, UnitPrice = 5_000_000m, AmountWithoutVat = 5_000_000m, VatRate = 10m, VatAmount = 500_000m, TotalAmount = 5_500_000m }
                }
            });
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
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                ""UpdatedAt"" TEXT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ""IX_NntCks_OrgId_NntId_CaNumber"" ON ""NntCks"" (""OrgId"", ""NntId"", ""CaNumber"");
            CREATE TABLE IF NOT EXISTS ""MasterRegistrations"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""MasterCode"" TEXT NOT NULL DEFAULT '',
                ""MasterName"" TEXT NOT NULL DEFAULT '',
                ""MasterTaxCode"" TEXT NOT NULL DEFAULT '',
                ""ContractNo"" TEXT NOT NULL DEFAULT '',
                ""ContractDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                ""ExpiryDate"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                ""TotalAllocatedInvoices"" INTEGER NOT NULL DEFAULT 0,
                ""PricePerInvoice"" TEXT NOT NULL DEFAULT '0',
                ""TotalAmount"" TEXT NOT NULL DEFAULT '0',
                ""DlCode"" TEXT NULL,
                ""Address"" TEXT NULL,
                ""ContactName"" TEXT NULL,
                ""ContactPhone"" TEXT NULL,
                ""ContactEmail"" TEXT NULL,
                ""PackageIds"" TEXT NULL,
                ""PaymentMethod"" TEXT NULL,
                ""Status"" TEXT NOT NULL DEFAULT 'PENDING',
                ""Remark"" TEXT NULL,
                ""CreateBy"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                ""UpdatedAt"" TEXT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MasterRegistrations_OrgId_MasterCode"" ON ""MasterRegistrations"" (""OrgId"", ""MasterCode"");
            CREATE TABLE IF NOT EXISTS ""MasterSubAccounts"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""MasterRegistrationId"" INTEGER NOT NULL,
                ""SubTaxCode"" TEXT NOT NULL DEFAULT '',
                ""SubCompanyName"" TEXT NOT NULL DEFAULT '',
                ""AssignedQuota"" INTEGER NOT NULL DEFAULT 0,
                ""UsedQuota"" INTEGER NOT NULL DEFAULT 0,
                ""IsActive"" INTEGER NOT NULL DEFAULT 1,
                ""Remark"" TEXT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MasterSubAccounts_OrgId_MasterRegistrationId_SubTaxCode"" ON ""MasterSubAccounts"" (""OrgId"", ""MasterRegistrationId"", ""SubTaxCode"");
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
                ""ReportbroJson"" TEXT NULL,
                ""TotalAmountWithoutVat"" TEXT NOT NULL DEFAULT '0',
                ""TotalVatAmount"" TEXT NOT NULL DEFAULT '0',
                ""TotalAmount"" TEXT NOT NULL DEFAULT '0',
                ""Note"" TEXT NULL,
                ""CreateBy"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                ""UpdatedAt"" TEXT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ""IX_TempInvoices_OrgId_TInvoiceCode"" ON ""TempInvoices"" (""OrgId"", ""TInvoiceCode"");
            CREATE TABLE IF NOT EXISTS ""TempInvoiceItems"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""TempInvoiceId"" INTEGER NOT NULL,
                ""Idx"" INTEGER NOT NULL DEFAULT 1,
                ""ItemCode"" TEXT NULL,
                ""ItemName"" TEXT NOT NULL DEFAULT '',
                ""Unit"" TEXT NULL,
                ""Quantity"" TEXT NOT NULL DEFAULT '0',
                ""UnitPrice"" TEXT NOT NULL DEFAULT '0',
                ""AmountWithoutVat"" TEXT NOT NULL DEFAULT '0',
                ""VatRate"" TEXT NOT NULL DEFAULT '10',
                ""VatAmount"" TEXT NOT NULL DEFAULT '0',
                ""TotalAmount"" TEXT NOT NULL DEFAULT '0',
                ""Note"" TEXT NULL
            );
            CREATE INDEX IF NOT EXISTS ""IX_TempInvoiceItems_OrgId_TempInvoiceId_Idx"" ON ""TempInvoiceItems"" (""OrgId"", ""TempInvoiceId"", ""Idx"");
        ");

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
            ("PartnerCode", "TEXT NULL")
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
            ("IsLocked", "INTEGER NOT NULL DEFAULT 0")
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
    }

    private static async Task EnsureSqliteColumnsAsync(AppDbContext db, string table, (string col, string def)[] cols)
    {
        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var conn = db.Database.GetDbConnection();
        var wasOpen = conn.State == System.Data.ConnectionState.Open;
        if (!wasOpen) await conn.OpenAsync();
        try
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = $"PRAGMA table_info(\"{table}\");";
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
#pragma warning disable EF1002 // DDL cột cứng nội bộ, không nhận input người dùng
                await db.Database.ExecuteSqlRawAsync($"ALTER TABLE \"{table}\" ADD COLUMN \"{col}\" {def};");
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

        var invTextCols = new[] { "InvoiceCode", "InvoiceType", "InvoiceType2", "TInvoiceCode", "InvoiceTGroupCode", "FormNo", "RefNo", "InvoiceNoRoot", "DeleteReason", "DeclareNo", "DeclareDate", "CustomerNntCode", "CustomerNntBuyerName", "CustomerNntPhone", "CustomerNntEmail", "EmailSend", "CustomerNntAccNo", "CustomerNntBankName", "GovIdType", "GovId", "AmountInWords", "InvoiceCf1", "InvoiceCf2", "InvoiceCf3", "InvoiceCf4", "InvoiceCf5", "InvoiceCf6", "InvoiceCf7", "InvoiceCf8", "InvoiceCf9", "InvoiceCf10", "AttachedFileName", "AttachedFilePath", "Remark", "SerialNumberCa", "CreateBy", "LogLuBy" };
        foreach (var c in invTextCols) sql.Add($"ALTER TABLE minitvan.\"Invoices\" ADD COLUMN IF NOT EXISTS \"{c}\" text NULL");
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
        sql.Add("CREATE TABLE IF NOT EXISTS minitvan.\"NntCks\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"NntId\" int NOT NULL, \"CaNumber\" text NOT NULL DEFAULT '', \"CaOrg\" text NULL, \"Subject\" text NULL, \"CaEffDTimeUtcStart\" text NULL, \"CaEffDTimeUtcEnd\" text NULL, \"FlagActive\" text NOT NULL DEFAULT '1', \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"UpdatedAt\" timestamp NULL)");
        sql.Add("CREATE TABLE IF NOT EXISTS minitvan.\"MasterRegistrations\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"MasterCode\" text NOT NULL DEFAULT '', \"MasterName\" text NOT NULL DEFAULT '', \"MasterTaxCode\" text NOT NULL DEFAULT '', \"ContractNo\" text NOT NULL DEFAULT '', \"ContractDate\" timestamp NOT NULL DEFAULT now(), \"ExpiryDate\" timestamp NOT NULL DEFAULT now(), \"TotalAllocatedInvoices\" int NOT NULL DEFAULT 0, \"PricePerInvoice\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalAmount\" numeric(18,2) NOT NULL DEFAULT 0, \"DlCode\" text NULL, \"Address\" text NULL, \"ContactName\" text NULL, \"ContactPhone\" text NULL, \"ContactEmail\" text NULL, \"PackageIds\" text NULL, \"PaymentMethod\" text NULL, \"Status\" text NOT NULL DEFAULT 'PENDING', \"Remark\" text NULL, \"CreateBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"UpdatedAt\" timestamp NULL)");
        sql.Add("CREATE TABLE IF NOT EXISTS minitvan.\"MasterSubAccounts\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"MasterRegistrationId\" int NOT NULL, \"SubTaxCode\" text NOT NULL DEFAULT '', \"SubCompanyName\" text NOT NULL DEFAULT '', \"AssignedQuota\" int NOT NULL DEFAULT 0, \"UsedQuota\" int NOT NULL DEFAULT 0, \"IsActive\" boolean NOT NULL DEFAULT true, \"Remark\" text NULL)");
        sql.Add("CREATE TABLE IF NOT EXISTS minitvan.\"TempInvoices\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"NntId\" int NULL, \"TInvoiceCode\" text NOT NULL DEFAULT '', \"TInvoiceName\" text NOT NULL DEFAULT '', \"InvoiceType\" text NOT NULL DEFAULT '01GTKT', \"FormNo\" text NOT NULL DEFAULT '1', \"Symbol\" text NOT NULL DEFAULT '1C26TAA', \"InvoiceTGroupCode\" text NOT NULL DEFAULT 'INVOICETEMGROUP_CUSTOMIZE', \"BatchNo\" text NULL, \"StartInvoiceNo\" int NOT NULL DEFAULT 1, \"EndInvoiceNo\" int NOT NULL DEFAULT 1000, \"LastInvoiceNo\" int NOT NULL DEFAULT 0, \"QtyUsed\" int NOT NULL DEFAULT 0, \"QtyCancel\" int NOT NULL DEFAULT 0, \"QtyRemain\" int NOT NULL DEFAULT 1000, \"FlagCqtCode\" text NOT NULL DEFAULT 'C', \"FlagStyleComma\" text NOT NULL DEFAULT '0', \"FlagActive\" text NOT NULL DEFAULT '1', \"Status\" text NOT NULL DEFAULT 'DRAFT', \"ReportbroJson\" text NULL, \"TotalAmountWithoutVat\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalVatAmount\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalAmount\" numeric(18,2) NOT NULL DEFAULT 0, \"Note\" text NULL, \"CreateBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"UpdatedAt\" timestamp NULL)");
        sql.Add("CREATE TABLE IF NOT EXISTS minitvan.\"TempInvoiceItems\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"TempInvoiceId\" int NOT NULL, \"Idx\" int NOT NULL DEFAULT 1, \"ItemCode\" text NULL, \"ItemName\" text NOT NULL DEFAULT '', \"Unit\" text NULL, \"Quantity\" numeric(18,4) NOT NULL DEFAULT 0, \"UnitPrice\" numeric(18,2) NOT NULL DEFAULT 0, \"AmountWithoutVat\" numeric(18,2) NOT NULL DEFAULT 0, \"VatRate\" numeric(9,2) NOT NULL DEFAULT 10, \"VatAmount\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalAmount\" numeric(18,2) NOT NULL DEFAULT 0, \"Note\" text NULL)");

        foreach (var s in sql) try { await db.Database.ExecuteSqlRawAsync(s); } catch { }
    }
}
