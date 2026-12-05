using Microsoft.EntityFrameworkCore;
using MiniTVAN.Models;

namespace MiniTVAN.Data;

public static partial class Seeder
{
    private static async Task SeedTurboBWave3Async(AppDbContext db)
    {
        await MigrateSqliteTurboBWave3Async(db);
        await MigratePostgresTurboBWave3Async(db);

        var nowStr = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");

        if (!await db.MstProvinces.AnyAsync())
        {
            db.MstProvinces.AddRange(
                new MstProvince { ProvinceCode = "01", ProvinceName = "Thành phố Hà Nội", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstProvince { ProvinceCode = "79", ProvinceName = "Thành phố Hồ Chí Minh", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstProvince { ProvinceCode = "48", ProvinceName = "Thành phố Đà Nẵng", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstProvince { ProvinceCode = "31", ProvinceName = "Thành phố Hải Phòng", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstDepartments.AnyAsync())
        {
            db.MstDepartments.AddRange(
                new MstDepartment { DepartmentCode = "BGD", NetworkID = "NET01", DepartmentBUCode = "BGD", DepartmentBUPattern = "BGD", DepartmentLevel = "1", MST = "0101243150", DepartmentName = "Ban Giám Đốc", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstDepartment { DepartmentCode = "PKT", NetworkID = "NET01", DepartmentCodeParent = "BGD", DepartmentBUCode = "PKT", DepartmentBUPattern = "BGD.PKT", DepartmentLevel = "2", MST = "0101243150", DepartmentName = "Phòng Kế Toán", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstDepartment { DepartmentCode = "PKD", NetworkID = "NET01", DepartmentCodeParent = "BGD", DepartmentBUCode = "PKD", DepartmentBUPattern = "BGD.PKD", DepartmentLevel = "2", MST = "0101243150", DepartmentName = "Phòng Kinh Doanh", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstDepartment { DepartmentCode = "PIT", NetworkID = "NET01", DepartmentCodeParent = "BGD", DepartmentBUCode = "PIT", DepartmentBUPattern = "BGD.PIT", DepartmentLevel = "2", MST = "0312345678", DepartmentName = "Phòng Công Nghệ Thông Tin", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstCountries.AnyAsync())
        {
            db.MstCountries.AddRange(
                new MstCountry { CountryCode = "VN", CountryName = "Việt Nam", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstCountry { CountryCode = "US", CountryName = "Hoa Kỳ", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstCountry { CountryCode = "JP", CountryName = "Nhật Bản", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstCountry { CountryCode = "KR", CountryName = "Hàn Quốc", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstNntTypes.AnyAsync())
        {
            db.MstNntTypes.AddRange(
                new MstNntType { NNTType = "DN", NNTTypeName = "Doanh nghiệp", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstNntType { NNTType = "HKD", NNTTypeName = "Hộ kinh doanh", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstNntType { NNTType = "CN", NNTTypeName = "Cá nhân", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstNntType { NNTType = "CQ", NNTTypeName = "Cơ quan hành chính sự nghiệp", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstCustomerNntTypes.AnyAsync())
        {
            db.MstCustomerNntTypes.AddRange(
                new MstCustomerNntType { CustomerNNTType = "KH_DN", NetworkID = "NET01", CustomerNNTTypeName = "Khách hàng doanh nghiệp", Remark = "Xuất hóa đơn GTGT B2B", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstCustomerNntType { CustomerNNTType = "KH_LE", NetworkID = "NET01", CustomerNNTTypeName = "Khách hàng bán lẻ", Remark = "Khách lẻ không lấy MST", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstCustomerNntType { CustomerNNTType = "KH_VIP", NetworkID = "NET01", CustomerNNTTypeName = "Khách hàng chiến lược", Remark = "Ưu tiên xử lý truyền nhận TCT", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.SysModules.AnyAsync())
        {
            db.SysModules.AddRange(
                new SysModule { ModuleCode = "TVAN_CORE", NetworkID = "NET01", SolutionCode = "idocNet.TVAN.HDDT", SolutionName = "Giải pháp Hóa đơn điện tử", ModuleName = "Gói T-VAN Cơ bản", Description = "Truyền nhận hóa đơn điện tử với TCT", QtyInvoice = 1000, ValCapacity = 1024, FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new SysModule { ModuleCode = "HDDT_PRO", NetworkID = "NET01", SolutionCode = "idocNet.TVAN.HDDT", SolutionName = "Giải pháp Hóa đơn điện tử", ModuleName = "Gói Hóa đơn Chuyên nghiệp", Description = "Hóa đơn GTGT, CKTM, Thay thế/Điều chỉnh & API", QtyInvoice = 10000, ValCapacity = 10240, FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new SysModule { ModuleCode = "HDDT_ENT", NetworkID = "NET01", SolutionCode = "idocNet.TVAN.HDDT", SolutionName = "Giải pháp Hóa đơn điện tử", ModuleName = "Gói Doanh nghiệp lớn", Description = "Không giới hạn chi nhánh và chữ ký số HSM", QtyInvoice = 100000, ValCapacity = 51200, FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.InvoiceLicenses.AnyAsync())
        {
            db.InvoiceLicenses.AddRange(
                new InvoiceLicense
                {
                    MST = "0101243150",
                    NetworkID = "NET01",
                    TotalQty = 5000,
                    TotalQtyIssued = 3000,
                    TotalQtyUsed = 1280,
                    TotalQtyCancel = 20,
                    Qty = 5000,
                    FlagActive = "1",
                    LogLUDTimeUTC = nowStr,
                    LogLUBy = "seed"
                },
                new InvoiceLicense
                {
                    MST = "0312345678",
                    NetworkID = "NET01",
                    TotalQty = 2000,
                    TotalQtyIssued = 1000,
                    TotalQtyUsed = 450,
                    TotalQtyCancel = 10,
                    Qty = 2000,
                    FlagActive = "1",
                    LogLUDTimeUTC = nowStr,
                    LogLUBy = "seed"
                }
            );
            await db.SaveChangesAsync();
        }
    }

    private static async Task MigrateSqliteTurboBWave3Async(AppDbContext db)
    {
        if (!db.Database.IsSqlite()) return;

        var ddl = new[]
        {
            @"CREATE TABLE IF NOT EXISTS ""MstProvinces"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""ProvinceCode"" TEXT NOT NULL DEFAULT '',
                ""ProvinceName"" TEXT NOT NULL DEFAULT '',
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstProvinces_OrgId_ProvinceCode"" ON ""MstProvinces"" (""OrgId"", ""ProvinceCode"")",
            @"CREATE TABLE IF NOT EXISTS ""MstDepartments"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""DepartmentCode"" TEXT NOT NULL DEFAULT '',
                ""NetworkID"" TEXT NULL,
                ""DepartmentCodeParent"" TEXT NULL,
                ""DepartmentBUCode"" TEXT NULL,
                ""DepartmentBUPattern"" TEXT NULL,
                ""DepartmentLevel"" TEXT NULL,
                ""MST"" TEXT NULL,
                ""DepartmentName"" TEXT NOT NULL DEFAULT '',
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstDepartments_OrgId_DepartmentCode"" ON ""MstDepartments"" (""OrgId"", ""DepartmentCode"")",
            @"CREATE TABLE IF NOT EXISTS ""MstCountries"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""CountryCode"" TEXT NOT NULL DEFAULT '',
                ""CountryName"" TEXT NOT NULL DEFAULT '',
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstCountries_OrgId_CountryCode"" ON ""MstCountries"" (""OrgId"", ""CountryCode"")",
            @"CREATE TABLE IF NOT EXISTS ""MstNntTypes"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""NNTType"" TEXT NOT NULL DEFAULT '',
                ""NNTTypeName"" TEXT NOT NULL DEFAULT '',
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstNntTypes_OrgId_NNTType"" ON ""MstNntTypes"" (""OrgId"", ""NNTType"")",
            @"CREATE TABLE IF NOT EXISTS ""MstCustomerNntTypes"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""CustomerNNTType"" TEXT NOT NULL DEFAULT '',
                ""NetworkID"" TEXT NULL,
                ""CustomerNNTTypeName"" TEXT NOT NULL DEFAULT '',
                ""Remark"" TEXT NULL,
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstCustomerNntTypes_OrgId_CustomerNNTType"" ON ""MstCustomerNntTypes"" (""OrgId"", ""CustomerNNTType"")",
            @"CREATE TABLE IF NOT EXISTS ""SysModules"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""ModuleCode"" TEXT NOT NULL DEFAULT '',
                ""NetworkID"" TEXT NULL,
                ""SolutionCode"" TEXT NOT NULL DEFAULT 'idocNet.TVAN.HDDT',
                ""SolutionName"" TEXT NULL,
                ""ModuleName"" TEXT NOT NULL DEFAULT '',
                ""Description"" TEXT NULL,
                ""QtyInvoice"" INTEGER NOT NULL DEFAULT 0,
                ""ValCapacity"" INTEGER NOT NULL DEFAULT 0,
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SysModules_OrgId_ModuleCode"" ON ""SysModules"" (""OrgId"", ""ModuleCode"")",
            @"CREATE TABLE IF NOT EXISTS ""SysObjectInModules"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""ModuleCode"" TEXT NOT NULL DEFAULT '',
                ""ObjectCode"" TEXT NOT NULL DEFAULT '',
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SysObjectInModules_OrgId_ModuleCode_ObjectCode"" ON ""SysObjectInModules"" (""OrgId"", ""ModuleCode"", ""ObjectCode"")",
            @"CREATE TABLE IF NOT EXISTS ""InvoiceLicenses"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""MST"" TEXT NOT NULL DEFAULT '',
                ""NetworkID"" TEXT NULL,
                ""TotalQty"" INTEGER NOT NULL DEFAULT 0,
                ""TotalQtyIssued"" INTEGER NOT NULL DEFAULT 0,
                ""TotalQtyUsed"" INTEGER NOT NULL DEFAULT 0,
                ""TotalQtyCancel"" INTEGER NOT NULL DEFAULT 0,
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL,
                ""Qty"" INTEGER NOT NULL DEFAULT 0
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InvoiceLicenses_OrgId_MST"" ON ""InvoiceLicenses"" (""OrgId"", ""MST"")"
        };

        foreach (var s in ddl)
        {
            await db.Database.ExecuteSqlRawAsync(s);
        }
    }

    private static async Task MigratePostgresTurboBWave3Async(AppDbContext db)
    {
        if (!db.Database.IsNpgsql()) return;

        var sql = new[]
        {
            "CREATE TABLE IF NOT EXISTS minitvan.\"MstProvinces\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ProvinceCode\" text NOT NULL DEFAULT '', \"ProvinceName\" text NOT NULL DEFAULT '', \"FlagActive\" text NOT NULL DEFAULT '1', \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstProvinces_OrgId_ProvinceCode\" ON minitvan.\"MstProvinces\" (\"OrgId\", \"ProvinceCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"MstDepartments\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"DepartmentCode\" text NOT NULL DEFAULT '', \"NetworkID\" text NULL, \"DepartmentCodeParent\" text NULL, \"DepartmentBUCode\" text NULL, \"DepartmentBUPattern\" text NULL, \"DepartmentLevel\" text NULL, \"MST\" text NULL, \"DepartmentName\" text NOT NULL DEFAULT '', \"FlagActive\" text NOT NULL DEFAULT '1', \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstDepartments_OrgId_DepartmentCode\" ON minitvan.\"MstDepartments\" (\"OrgId\", \"DepartmentCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"MstCountries\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"CountryCode\" text NOT NULL DEFAULT '', \"CountryName\" text NOT NULL DEFAULT '', \"FlagActive\" text NOT NULL DEFAULT '1', \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstCountries_OrgId_CountryCode\" ON minitvan.\"MstCountries\" (\"OrgId\", \"CountryCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"MstNntTypes\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"NNTType\" text NOT NULL DEFAULT '', \"NNTTypeName\" text NOT NULL DEFAULT '', \"FlagActive\" text NOT NULL DEFAULT '1', \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstNntTypes_OrgId_NNTType\" ON minitvan.\"MstNntTypes\" (\"OrgId\", \"NNTType\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"MstCustomerNntTypes\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"CustomerNNTType\" text NOT NULL DEFAULT '', \"NetworkID\" text NULL, \"CustomerNNTTypeName\" text NOT NULL DEFAULT '', \"Remark\" text NULL, \"FlagActive\" text NOT NULL DEFAULT '1', \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstCustomerNntTypes_OrgId_CustomerNNTType\" ON minitvan.\"MstCustomerNntTypes\" (\"OrgId\", \"CustomerNNTType\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"SysModules\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ModuleCode\" text NOT NULL DEFAULT '', \"NetworkID\" text NULL, \"SolutionCode\" text NOT NULL DEFAULT 'idocNet.TVAN.HDDT', \"SolutionName\" text NULL, \"ModuleName\" text NOT NULL DEFAULT '', \"Description\" text NULL, \"QtyInvoice\" int NOT NULL DEFAULT 0, \"ValCapacity\" int NOT NULL DEFAULT 0, \"FlagActive\" text NOT NULL DEFAULT '1', \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SysModules_OrgId_ModuleCode\" ON minitvan.\"SysModules\" (\"OrgId\", \"ModuleCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"SysObjectInModules\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ModuleCode\" text NOT NULL DEFAULT '', \"ObjectCode\" text NOT NULL DEFAULT '', \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SysObjectInModules_OrgId_ModuleCode_ObjectCode\" ON minitvan.\"SysObjectInModules\" (\"OrgId\", \"ModuleCode\", \"ObjectCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"InvoiceLicenses\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"MST\" text NOT NULL DEFAULT '', \"NetworkID\" text NULL, \"TotalQty\" int NOT NULL DEFAULT 0, \"TotalQtyIssued\" int NOT NULL DEFAULT 0, \"TotalQtyUsed\" int NOT NULL DEFAULT 0, \"TotalQtyCancel\" int NOT NULL DEFAULT 0, \"FlagActive\" text NOT NULL DEFAULT '1', \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL, \"Qty\" int NOT NULL DEFAULT 0)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_InvoiceLicenses_OrgId_MST\" ON minitvan.\"InvoiceLicenses\" (\"OrgId\", \"MST\")"
        };

        foreach (var s in sql)
        {
            try { await db.Database.ExecuteSqlRawAsync(s); } catch { }
        }
    }
}
