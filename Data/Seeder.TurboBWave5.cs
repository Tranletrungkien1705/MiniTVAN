using Microsoft.EntityFrameworkCore;
using MiniTVAN.Models;

namespace MiniTVAN.Data;

public static partial class Seeder
{
    private static async Task SeedTurboBWave5Async(AppDbContext db)
    {
        await MigrateSqliteTurboBWave5Async(db);
        await MigratePostgresTurboBWave5Async(db);

        var nowStr = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");

        if (!await db.MstVatRates.AnyAsync())
        {
            db.MstVatRates.AddRange(
                new MstVatRate { VATRateCode = "VAT10", NetworkID = "NET01", VATRate = 10m, VATDesc = "10%", Remark = "Thuế suất GTGT 10%", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstVatRate { VATRateCode = "VAT8", NetworkID = "NET01", VATRate = 8m, VATDesc = "8%", Remark = "Thuế suất GTGT 8% (Nghị quyết giảm VAT)", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstVatRate { VATRateCode = "VAT5", NetworkID = "NET01", VATRate = 5m, VATDesc = "5%", Remark = "Thuế suất GTGT 5%", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstVatRate { VATRateCode = "VAT0", NetworkID = "NET01", VATRate = 0m, VATDesc = "0%", Remark = "Thuế suất GTGT 0%", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstVatRate { VATRateCode = "VATNULL", NetworkID = "NET01", VATRate = 0m, VATDesc = "KCT", Remark = "Không chịu thuế GTGT", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstVatRate { VATRateCode = "KKKNT", NetworkID = "NET01", VATRate = 0m, VATDesc = "KKKNT", Remark = "Không kê khai, tính nộp thuế GTGT", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstColumnConfigs.AnyAsync())
        {
            db.MstColumnConfigs.AddRange(
                new MstColumnConfig { NetworkID = "NET01", TableName = "Invoice_InvoiceDtl", ColumnName = "Qty", ColumnFormat = "2", ColumnDesc = "Số lượng hàng hóa", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstColumnConfig { NetworkID = "NET01", TableName = "Invoice_InvoiceDtl", ColumnName = "UnitPrice", ColumnFormat = "0", ColumnDesc = "Đơn giá chưa thuế", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstColumnConfig { NetworkID = "NET01", TableName = "Invoice_InvoiceDtl", ColumnName = "ValInvoice", ColumnFormat = "0", ColumnDesc = "Thành tiền chưa thuế", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstColumnConfig { NetworkID = "NET01", TableName = "Invoice_InvoiceDtl", ColumnName = "ValTax", ColumnFormat = "0", ColumnDesc = "Tiền thuế GTGT dòng", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstColumnConfig { NetworkID = "NET01", TableName = "Invoice_Invoice", ColumnName = "TotalValVAT", ColumnFormat = "0", ColumnDesc = "Tổng tiền thuế GTGT", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstColumnConfig { NetworkID = "NET01", TableName = "Invoice_Invoice", ColumnName = "TotalValPmt", ColumnFormat = "0", ColumnDesc = "Tổng tiền thanh toán", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.TempInvoiceSortColumns.AnyAsync())
        {
            var nvatCols = new[]
            {
                new TempInvoiceSortColumn { TInvoiceCode = "MAU_NVAT_001", VATMode = "NVAT", ColumnCode = "STT", Idx = 1, MST = "0101243150", ColumnName = "STT|(1)", ColumnType = "STATIC", DBPhysicalType = "TEXT", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new TempInvoiceSortColumn { TInvoiceCode = "MAU_NVAT_001", VATMode = "NVAT", ColumnCode = "ColumnDelete", Idx = 2, MST = "0101243150", ColumnName = "Xóa|", ColumnType = "STATIC", DBPhysicalType = "TEXT", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new TempInvoiceSortColumn { TInvoiceCode = "MAU_NVAT_001", VATMode = "NVAT", ColumnCode = "InvoiceDtlType", Idx = 3, MST = "0101243150", ColumnName = "Loại dòng|(2)", ColumnType = "STATIC", DBPhysicalType = "TEXT", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new TempInvoiceSortColumn { TInvoiceCode = "MAU_NVAT_001", VATMode = "NVAT", ColumnCode = "SpecName", Idx = 4, MST = "0101243150", ColumnName = "Tên hàng hóa, dịch vụ|(3)", ColumnType = "STATIC", DBPhysicalType = "TEXT", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new TempInvoiceSortColumn { TInvoiceCode = "MAU_NVAT_001", VATMode = "NVAT", ColumnCode = "ProductID", Idx = 5, MST = "0101243150", ColumnName = "Mã HH/Số khung|(4)", ColumnType = "STATIC", DBPhysicalType = "TEXT", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new TempInvoiceSortColumn { TInvoiceCode = "MAU_NVAT_001", VATMode = "NVAT", ColumnCode = "UnitName", Idx = 6, MST = "0101243150", ColumnName = "ĐVT|(5)", ColumnType = "STATIC", DBPhysicalType = "TEXT", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new TempInvoiceSortColumn { TInvoiceCode = "MAU_NVAT_001", VATMode = "NVAT", ColumnCode = "VATRateCode", Idx = 7, MST = "0101243150", ColumnName = "Thuế suất|(6)", ColumnType = "STATIC", DBPhysicalType = "TEXT", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new TempInvoiceSortColumn { TInvoiceCode = "MAU_NVAT_001", VATMode = "NVAT", ColumnCode = "Qty", Idx = 8, MST = "0101243150", ColumnName = "Số lượng|(7)", ColumnType = "STATIC", DBPhysicalType = "REALNUMBER", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new TempInvoiceSortColumn { TInvoiceCode = "MAU_NVAT_001", VATMode = "NVAT", ColumnCode = "UnitPrice", Idx = 9, MST = "0101243150", ColumnName = "Đơn giá|(8)", ColumnType = "STATIC", DBPhysicalType = "REALNUMBER", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new TempInvoiceSortColumn { TInvoiceCode = "MAU_NVAT_001", VATMode = "NVAT", ColumnCode = "ValInvoice", Idx = 10, MST = "0101243150", ColumnName = "Thành tiền|(9)", ColumnType = "STATIC", DBPhysicalType = "REALNUMBER", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new TempInvoiceSortColumn { TInvoiceCode = "MAU_NVAT_001", VATMode = "NVAT", ColumnCode = "ValTax", Idx = 11, MST = "0101243150", ColumnName = "Tiền thuế|(10)", ColumnType = "STATIC", DBPhysicalType = "REALNUMBER", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new TempInvoiceSortColumn { TInvoiceCode = "MAU_NVAT_001", VATMode = "NVAT", ColumnCode = "InvoiceDCF1", Idx = 12, MST = "0101243150", ColumnName = "Số lô / Ghi chú|(11)", ColumnType = "DYNAMIC", DBPhysicalType = "TEXT", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" }
            };
            var oneVatCols = new[]
            {
                new TempInvoiceSortColumn { TInvoiceCode = "MAU_01GTKT_001", VATMode = "1VAT", ColumnCode = "STT", Idx = 1, MST = "0101243150", ColumnName = "STT|(1)", ColumnType = "STATIC", DBPhysicalType = "TEXT", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new TempInvoiceSortColumn { TInvoiceCode = "MAU_01GTKT_001", VATMode = "1VAT", ColumnCode = "ColumnDelete", Idx = 2, MST = "0101243150", ColumnName = "Xóa|", ColumnType = "STATIC", DBPhysicalType = "TEXT", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new TempInvoiceSortColumn { TInvoiceCode = "MAU_01GTKT_001", VATMode = "1VAT", ColumnCode = "InvoiceDtlType", Idx = 3, MST = "0101243150", ColumnName = "Loại dòng|(2)", ColumnType = "STATIC", DBPhysicalType = "TEXT", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new TempInvoiceSortColumn { TInvoiceCode = "MAU_01GTKT_001", VATMode = "1VAT", ColumnCode = "SpecName", Idx = 4, MST = "0101243150", ColumnName = "Tên hàng hóa, dịch vụ|(3)", ColumnType = "STATIC", DBPhysicalType = "TEXT", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new TempInvoiceSortColumn { TInvoiceCode = "MAU_01GTKT_001", VATMode = "1VAT", ColumnCode = "UnitName", Idx = 5, MST = "0101243150", ColumnName = "ĐVT|(4)", ColumnType = "STATIC", DBPhysicalType = "TEXT", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new TempInvoiceSortColumn { TInvoiceCode = "MAU_01GTKT_001", VATMode = "1VAT", ColumnCode = "Qty", Idx = 6, MST = "0101243150", ColumnName = "Số lượng|(5)", ColumnType = "STATIC", DBPhysicalType = "REALNUMBER", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new TempInvoiceSortColumn { TInvoiceCode = "MAU_01GTKT_001", VATMode = "1VAT", ColumnCode = "UnitPrice", Idx = 7, MST = "0101243150", ColumnName = "Đơn giá|(6)", ColumnType = "STATIC", DBPhysicalType = "REALNUMBER", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new TempInvoiceSortColumn { TInvoiceCode = "MAU_01GTKT_001", VATMode = "1VAT", ColumnCode = "ValInvoice", Idx = 8, MST = "0101243150", ColumnName = "Thành tiền|(7)", ColumnType = "STATIC", DBPhysicalType = "REALNUMBER", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" }
            };
            db.TempInvoiceSortColumns.AddRange(nvatCols);
            db.TempInvoiceSortColumns.AddRange(oneVatCols);
            await db.SaveChangesAsync();
        }

        if (!await db.SendMailTemplateLogs.AnyAsync())
        {
            db.SendMailTemplateLogs.AddRange(
                new SendMailTemplateLog
                {
                    MailLogCode = "MAIL-GUIDE-2026001",
                    TemplateType = "INVOICE_GUIDE",
                    MST = "0101243150",
                    CompanyName = "Công ty CP Ô tô Đông Đô",
                    RecipientEmail = "nguyenvana@example.vn",
                    Subject = "HƯỚNG DẪN NHẬN HÓA ĐƠN ĐIỆN TỬ/ HÓA ĐƠN XÁC THỰC",
                    InvoiceFormNo = "1",
                    InvoiceSymbol = "1C26TAA",
                    InvoiceNo = "00000001",
                    InvoiceDate = DateTime.Today.AddDays(-5).ToString("dd/MM/yyyy"),
                    LookupCode = "0026082512345678",
                    PortalUrl = "https://hoadontvan.com/tracuu/",
                    ContactName = "Phạm Thu Hằng",
                    ContactPhone = "0988111222",
                    ContactEmail = "kt@dongdo.vn",
                    BodyHtml = "<p>Hướng dẫn nhận hóa đơn điện tử 00000001 (Mã tra cứu: 0026082512345678)</p>",
                    Status = "SENT",
                    SentAt = nowStr,
                    LogLUDTimeUTC = nowStr,
                    LogLUBy = "seed"
                },
                new SendMailTemplateLog
                {
                    MailLogCode = "MAIL-ACTIVE-2026001",
                    TemplateType = "ACCOUNT_ACTIVE",
                    MST = "0101243150",
                    CompanyName = "Công ty CP Ô tô Đông Đô",
                    RecipientEmail = "kt@dongdo.vn",
                    Subject = "Kích hoạt tài khoản dịch vụ Hóa đơn điện tử Q-Invoice",
                    ActivationLink = "https://hoadontvan.com/register/active?mst=0101243150&code=ACT2026",
                    PortalUrl = "https://hoadontvan.com/register/active",
                    ContactName = "Q-Invoice Team",
                    ContactEmail = "support@vinatvan.vn",
                    BodyHtml = "<p>Chào mừng bạn đến với dịch vụ Hóa đơn điện tử Q-Invoice! Vui lòng kích hoạt tài khoản.</p>",
                    Status = "SENT",
                    SentAt = nowStr,
                    LogLUDTimeUTC = nowStr,
                    LogLUBy = "seed"
                },
                new SendMailTemplateLog
                {
                    MailLogCode = "MAIL-DELETE-2026001",
                    TemplateType = "INVOICE_DELETED",
                    MST = "0101243150",
                    CompanyName = "Công ty CP Ô tô Đông Đô",
                    RecipientEmail = "ketoan@khachhang.vn",
                    Subject = "THÔNG BÁO XÓA HÓA ĐƠN ĐIỆN TỬ",
                    InvoiceFormNo = "1",
                    InvoiceSymbol = "1C26TAA",
                    InvoiceNo = "00000002",
                    InvoiceDate = DateTime.Today.AddDays(-10).ToString("dd/MM/yyyy"),
                    LookupCode = "000IK37F0093TW",
                    DeletedDate = DateTime.Today.ToString("dd/MM/yyyy"),
                    PortalUrl = "https://hoadontvan.com/tracuu/",
                    ContactName = "Phạm Thu Hằng",
                    ContactPhone = "0988111222",
                    ContactEmail = "kt@dongdo.vn",
                    BodyHtml = "<p>Thông báo về việc xóa hóa đơn điện tử 00000002</p>",
                    Status = "SENT",
                    SentAt = nowStr,
                    LogLUDTimeUTC = nowStr,
                    LogLUBy = "seed"
                },
                new SendMailTemplateLog
                {
                    MailLogCode = "MAIL-REG-2026001",
                    TemplateType = "REGISTER_ORDER",
                    MST = "0312345678",
                    CompanyName = "Công ty TNHH Miền Nam",
                    RecipientEmail = "ketoan@miennam.vn",
                    Subject = "VinaTVAN thông báo tài khoản đăng nhập và xác nhận đơn đặt hàng phần mềm Q-invoice",
                    UserCode = "ketoan@miennam.vn",
                    OrderCode = "ORD-2026-0001",
                    OrderTotal = 1500000m,
                    PortalUrl = "http://demo.qinvoice.vn:12071",
                    ContactName = "Lê Hoàng Nam",
                    ContactPhone = "0909888777",
                    ContactEmail = "ketoan@miennam.vn",
                    BodyHtml = "<p>Xác nhận đơn hàng ORD-2026-0001 &amp; tài khoản đăng nhập Q-Invoice</p>",
                    Status = "SENT",
                    SentAt = nowStr,
                    LogLUDTimeUTC = nowStr,
                    LogLUBy = "seed"
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.HistRegisterTemplateConfigs.AnyAsync())
        {
            db.HistRegisterTemplateConfigs.AddRange(
                new HistRegisterTemplateConfig
                {
                    TemplateCode = "TPL-01DKTD-0101243150",
                    TemplateName = "Mẫu cấu hình tờ khai 01/ĐKTĐ-HĐĐT — Đông Đô Auto",
                    MST = "0101243150",
                    AddressAPIs = "http://127.0.0.1:8173/api/v1",
                    CTSPath = @"C:\Certs\0101243150_token.pfx",
                    ViewType = "detail",
                    DefaultHTDK = "1",
                    DefaultLHDon = "01GTKT",
                    DefaultHThuc = "1",
                    DefaultPTGHDon = "1",
                    FlagActive = "1",
                    LogLUDTimeUTC = nowStr,
                    LogLUBy = "seed"
                },
                new HistRegisterTemplateConfig
                {
                    TemplateCode = "TPL-01DKTD-0312345678",
                    TemplateName = "Mẫu cấu hình tờ khai 01/ĐKTĐ-HĐĐT — Miền Nam Co",
                    MST = "0312345678",
                    AddressAPIs = "http://127.0.0.1:8173/api/v1",
                    CTSPath = @"C:\Certs\0312345678_hsm.pfx",
                    ViewType = "create",
                    DefaultHTDK = "2",
                    DefaultLHDon = "01GTKT",
                    DefaultHThuc = "1",
                    DefaultPTGHDon = "2",
                    FlagActive = "1",
                    LogLUDTimeUTC = nowStr,
                    LogLUBy = "seed"
                }
            );
            await db.SaveChangesAsync();
        }
    }

    private static async Task MigrateSqliteTurboBWave5Async(AppDbContext db)
    {
        if (!db.Database.IsSqlite()) return;

        var ddl = new[]
        {
            @"CREATE TABLE IF NOT EXISTS ""SendMailTemplateLogs"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""MailLogCode"" TEXT NOT NULL DEFAULT '',
                ""TemplateType"" TEXT NOT NULL DEFAULT 'INVOICE_GUIDE',
                ""MST"" TEXT NULL,
                ""CompanyName"" TEXT NULL,
                ""RecipientEmail"" TEXT NOT NULL DEFAULT '',
                ""CcEmail"" TEXT NULL,
                ""Subject"" TEXT NOT NULL DEFAULT '',
                ""InvoiceFormNo"" TEXT NULL,
                ""InvoiceSymbol"" TEXT NULL,
                ""InvoiceNo"" TEXT NULL,
                ""InvoiceDate"" TEXT NULL,
                ""LookupCode"" TEXT NULL,
                ""DeletedDate"" TEXT NULL,
                ""PortalUrl"" TEXT NULL,
                ""ActivationLink"" TEXT NULL,
                ""UserCode"" TEXT NULL,
                ""OrderCode"" TEXT NULL,
                ""OrderTotal"" TEXT NOT NULL DEFAULT '0',
                ""ContactName"" TEXT NULL,
                ""ContactPhone"" TEXT NULL,
                ""ContactEmail"" TEXT NULL,
                ""BodyHtml"" TEXT NULL,
                ""Status"" TEXT NOT NULL DEFAULT 'SENT',
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""SentAt"" TEXT NULL,
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SendMailTemplateLogs_OrgId_MailLogCode"" ON ""SendMailTemplateLogs"" (""OrgId"", ""MailLogCode"")",
            @"CREATE INDEX IF NOT EXISTS ""IX_SendMailTemplateLogs_OrgId_TemplateType_CreatedAt"" ON ""SendMailTemplateLogs"" (""OrgId"", ""TemplateType"", ""CreatedAt"")",
            @"CREATE TABLE IF NOT EXISTS ""HistRegisterTemplateConfigs"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""TemplateCode"" TEXT NOT NULL DEFAULT '',
                ""TemplateName"" TEXT NOT NULL DEFAULT '',
                ""MST"" TEXT NOT NULL DEFAULT '',
                ""AddressAPIs"" TEXT NULL,
                ""CTSPath"" TEXT NULL,
                ""ViewType"" TEXT NOT NULL DEFAULT 'detail',
                ""DefaultHTDK"" TEXT NOT NULL DEFAULT '1',
                ""DefaultLHDon"" TEXT NOT NULL DEFAULT '01GTKT',
                ""DefaultHThuc"" TEXT NOT NULL DEFAULT '1',
                ""DefaultPTGHDon"" TEXT NOT NULL DEFAULT '1',
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_HistRegisterTemplateConfigs_OrgId_TemplateCode"" ON ""HistRegisterTemplateConfigs"" (""OrgId"", ""TemplateCode"")",
            @"CREATE TABLE IF NOT EXISTS ""MstVatRates"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""VATRateCode"" TEXT NOT NULL DEFAULT '',
                ""NetworkID"" TEXT NULL,
                ""VATRate"" TEXT NOT NULL DEFAULT '0',
                ""VATDesc"" TEXT NOT NULL DEFAULT '',
                ""Remark"" TEXT NULL,
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstVatRates_OrgId_VATRateCode"" ON ""MstVatRates"" (""OrgId"", ""VATRateCode"")",
            @"CREATE TABLE IF NOT EXISTS ""TempInvoiceSortColumns"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""NetworkID"" TEXT NULL,
                ""TInvoiceCode"" TEXT NOT NULL DEFAULT 'MAU_NVAT_001',
                ""VATMode"" TEXT NOT NULL DEFAULT 'NVAT',
                ""ColumnCode"" TEXT NOT NULL DEFAULT '',
                ""Idx"" INTEGER NOT NULL DEFAULT 0,
                ""MST"" TEXT NULL,
                ""ColumnName"" TEXT NOT NULL DEFAULT '',
                ""ColumnType"" TEXT NOT NULL DEFAULT 'STATIC',
                ""DBPhysicalType"" TEXT NOT NULL DEFAULT 'TEXT',
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_TempInvoiceSortColumns_OrgId_TInvoiceCode_VATMode_ColumnCode"" ON ""TempInvoiceSortColumns"" (""OrgId"", ""TInvoiceCode"", ""VATMode"", ""ColumnCode"")",
            @"CREATE TABLE IF NOT EXISTS ""MstColumnConfigs"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""NetworkID"" TEXT NULL,
                ""TableName"" TEXT NOT NULL DEFAULT 'Invoice_InvoiceDtl',
                ""ColumnName"" TEXT NOT NULL DEFAULT '',
                ""ColumnFormat"" TEXT NOT NULL DEFAULT '0',
                ""ColumnDesc"" TEXT NULL,
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstColumnConfigs_OrgId_TableName_ColumnName"" ON ""MstColumnConfigs"" (""OrgId"", ""TableName"", ""ColumnName"")"
        };

        foreach (var s in ddl)
            await db.Database.ExecuteSqlRawAsync(s);
    }

    private static async Task MigratePostgresTurboBWave5Async(AppDbContext db)
    {
        if (!db.Database.IsNpgsql()) return;

        var sql = new[]
        {
            "CREATE TABLE IF NOT EXISTS minitvan.\"SendMailTemplateLogs\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"MailLogCode\" text NOT NULL DEFAULT '', \"TemplateType\" text NOT NULL DEFAULT 'INVOICE_GUIDE', \"MST\" text NULL, \"CompanyName\" text NULL, \"RecipientEmail\" text NOT NULL DEFAULT '', \"CcEmail\" text NULL, \"Subject\" text NOT NULL DEFAULT '', \"InvoiceFormNo\" text NULL, \"InvoiceSymbol\" text NULL, \"InvoiceNo\" text NULL, \"InvoiceDate\" text NULL, \"LookupCode\" text NULL, \"DeletedDate\" text NULL, \"PortalUrl\" text NULL, \"ActivationLink\" text NULL, \"UserCode\" text NULL, \"OrderCode\" text NULL, \"OrderTotal\" numeric(18,2) NOT NULL DEFAULT 0, \"ContactName\" text NULL, \"ContactPhone\" text NULL, \"ContactEmail\" text NULL, \"BodyHtml\" text NULL, \"Status\" text NOT NULL DEFAULT 'SENT', \"FlagActive\" text NOT NULL DEFAULT '1', \"SentAt\" text NULL, \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now())",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SendMailTemplateLogs_OrgId_MailLogCode\" ON minitvan.\"SendMailTemplateLogs\" (\"OrgId\", \"MailLogCode\")",
            "CREATE INDEX IF NOT EXISTS \"IX_SendMailTemplateLogs_OrgId_TemplateType_CreatedAt\" ON minitvan.\"SendMailTemplateLogs\" (\"OrgId\", \"TemplateType\", \"CreatedAt\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"HistRegisterTemplateConfigs\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"TemplateCode\" text NOT NULL DEFAULT '', \"TemplateName\" text NOT NULL DEFAULT '', \"MST\" text NOT NULL DEFAULT '', \"AddressAPIs\" text NULL, \"CTSPath\" text NULL, \"ViewType\" text NOT NULL DEFAULT 'detail', \"DefaultHTDK\" text NOT NULL DEFAULT '1', \"DefaultLHDon\" text NOT NULL DEFAULT '01GTKT', \"DefaultHThuc\" text NOT NULL DEFAULT '1', \"DefaultPTGHDon\" text NOT NULL DEFAULT '1', \"FlagActive\" text NOT NULL DEFAULT '1', \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now())",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_HistRegisterTemplateConfigs_OrgId_TemplateCode\" ON minitvan.\"HistRegisterTemplateConfigs\" (\"OrgId\", \"TemplateCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"MstVatRates\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"VATRateCode\" text NOT NULL DEFAULT '', \"NetworkID\" text NULL, \"VATRate\" numeric(9,2) NOT NULL DEFAULT 0, \"VATDesc\" text NOT NULL DEFAULT '', \"Remark\" text NULL, \"FlagActive\" text NOT NULL DEFAULT '1', \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstVatRates_OrgId_VATRateCode\" ON minitvan.\"MstVatRates\" (\"OrgId\", \"VATRateCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"TempInvoiceSortColumns\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"NetworkID\" text NULL, \"TInvoiceCode\" text NOT NULL DEFAULT 'MAU_NVAT_001', \"VATMode\" text NOT NULL DEFAULT 'NVAT', \"ColumnCode\" text NOT NULL DEFAULT '', \"Idx\" int NOT NULL DEFAULT 0, \"MST\" text NULL, \"ColumnName\" text NOT NULL DEFAULT '', \"ColumnType\" text NOT NULL DEFAULT 'STATIC', \"DBPhysicalType\" text NOT NULL DEFAULT 'TEXT', \"FlagActive\" text NOT NULL DEFAULT '1', \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_TempInvoiceSortColumns_OrgId_TInvoiceCode_VATMode_ColumnCode\" ON minitvan.\"TempInvoiceSortColumns\" (\"OrgId\", \"TInvoiceCode\", \"VATMode\", \"ColumnCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"MstColumnConfigs\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"NetworkID\" text NULL, \"TableName\" text NOT NULL DEFAULT 'Invoice_InvoiceDtl', \"ColumnName\" text NOT NULL DEFAULT '', \"ColumnFormat\" text NOT NULL DEFAULT '0', \"ColumnDesc\" text NULL, \"FlagActive\" text NOT NULL DEFAULT '1', \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstColumnConfigs_OrgId_TableName_ColumnName\" ON minitvan.\"MstColumnConfigs\" (\"OrgId\", \"TableName\", \"ColumnName\")"
        };

        foreach (var s in sql)
            try { await db.Database.ExecuteSqlRawAsync(s); } catch (Exception ex) { Console.Error.WriteLine($"[MiniTVAN] Seeder.TurboBWave5 DDL skipped ({ex.GetType().Name})"); }
    }
}
