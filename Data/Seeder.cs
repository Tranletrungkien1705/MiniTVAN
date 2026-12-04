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
            ("LogLuBy", "TEXT NULL")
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
            ("LogLuBy", "TEXT NULL")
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
        foreach (var nc in new[] { "TotalValFees", "TotalValDiscount", "TotalGiamTru20", "TotalValPmt", "ValGoodsNotDeclareTax", "ValGoodsNotTaxable", "ValGoodsNotChargeTax", "ValGoodsVat5", "ValVat5", "ValGoodsVat8", "ValVat8", "ValGoodsVat10", "ValVat10" })
            sql.Add($"ALTER TABLE minitvan.\"Invoices\" ADD COLUMN IF NOT EXISTS \"{nc}\" numeric(18,2) NOT NULL DEFAULT 0");
        sql.Add("ALTER TABLE minitvan.\"Invoices\" ADD COLUMN IF NOT EXISTS \"SignedDate\" timestamp NULL");
        sql.Add("ALTER TABLE minitvan.\"Invoices\" ADD COLUMN IF NOT EXISTS \"LogLuDTimeUtc\" timestamp NULL");
        foreach (var dc in new[] { "ProductId", "ProductName", "InventoryCode", "InvoiceDcf1", "InvoiceDcf2", "InvoiceDcf3", "InvoiceDcf4", "InvoiceDcf5" })
            sql.Add($"ALTER TABLE minitvan.\"InvoiceDtls\" ADD COLUMN IF NOT EXISTS \"{dc}\" text NULL");
        sql.Add("ALTER TABLE minitvan.\"InvoiceDtls\" ADD COLUMN IF NOT EXISTS \"ValAfterTax\" numeric(18,2) NOT NULL DEFAULT 0");

        foreach (var s in sql) try { await db.Database.ExecuteSqlRawAsync(s); } catch { }
    }
}
