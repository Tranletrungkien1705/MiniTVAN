using Microsoft.EntityFrameworkCore;
using MiniTVAN.Models;
using MiniTVAN.Services;

namespace MiniTVAN.Data;

public static partial class Seeder
{
    private static async Task SeedTurboBAsync(AppDbContext db)
    {
        await MigrateSqliteTurboBAsync(db);
        await MigratePostgresTurboBAsync(db);

        if (!await db.InvoiceGthItems.AnyAsync())
        {
            var today = DateTime.Today.ToString("yyyy-MM-dd");
            db.InvoiceGthItems.AddRange(
                new InvoiceGthItem
                {
                    Mst = "0101243150",
                    LKDLieu = "N",
                    KDLieu = today,
                    BSLThu = "0",
                    InvoiceCode = "GTH-2026-0001",
                    Sign = "1C26TAA",
                    FormNo = "1",
                    InvoiceNo = "00000001",
                    InvoiceDateUTC = today,
                    CustomerNNTBuyerName = "Nguyễn Văn A",
                    CustomerNNTCode = "KH001",
                    CustomerMST = "8012345678",
                    IidtlSpecCode = "XE01",
                    IidtlSpecName = "Ô tô tải nhẹ 1.5T",
                    IidtlUnitName = "Chiếc",
                    IidtlQty = 1m,
                    TotalValInvoice = 500_000_000m,
                    VATDesc = "10%",
                    TotalValVAT = 50_000_000m,
                    TotalValPmt = 550_000_000m,
                    TThai = InvoiceGthStatuses.Moi,
                    Remark = "Hóa đơn xăng dầu / bán lẻ tổng hợp ngày"
                },
                new InvoiceGthItem
                {
                    Mst = "0101243150",
                    LKDLieu = "T",
                    KDLieu = DateTime.Today.ToString("yyyy-MM"),
                    BSLThu = "1",
                    InvoiceCode = "GTH-2026-0002",
                    Sign = "1C26TAA",
                    FormNo = "1",
                    InvoiceNo = "00000002",
                    InvoiceDateUTC = DateTime.Today.AddDays(-1).ToString("yyyy-MM-dd"),
                    CustomerNNTBuyerName = "Trần Thị B",
                    CustomerNNTCode = "KH002",
                    CustomerMST = "0312345678",
                    IidtlSpecCode = "DV02",
                    IidtlSpecName = "Bảo dưỡng định kỳ",
                    IidtlUnitName = "Lần",
                    IidtlQty = 2m,
                    TotalValInvoice = 30_000_000m,
                    VATDesc = "8%",
                    TotalValVAT = 2_400_000m,
                    TotalValPmt = 32_400_000m,
                    TThai = InvoiceGthStatuses.DieuChinh,
                    LHDCLQuan = "1",
                    IiRefSign = "1C26TAA",
                    IiRefFormNo = "1",
                    IiRefInvoiceNo = "00000001",
                    LKDLieuDC = "T",
                    KDLieuDC = DateTime.Today.ToString("MM/yyyy"),
                    SoThongBao = "TB-04SS-001",
                    NgayThongBao = today,
                    Remark = "Điều chỉnh đơn giá dịch vụ"
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.SysUserAccounts.AnyAsync())
        {
            // P0: không hard-code mật khẩu seed. Lấy từ biến môi trường TVAN_SEED_PASSWORD;
            // nếu thiếu thì sinh ngẫu nhiên (không ai biết) -> tài khoản chỉ đăng nhập qua SSO.
            var seedPassword = Environment.GetEnvironmentVariable("TVAN_SEED_PASSWORD");
            if (string.IsNullOrWhiteSpace(seedPassword))
                seedPassword = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(24));
            var defaultHash = TurboBService.HashPassword(seedPassword);
            db.SysUserAccounts.AddRange(
                new SysUserAccount
                {
                    UserCode = "admin@dongdo.vn",
                    NetworkID = "NET01",
                    UserName = "Quản trị Đông Đô",
                    UserPasswordHash = defaultHash,
                    PhoneNo = "0912345678",
                    EMail = "admin@dongdo.vn",
                    MST = "0101243150",
                    OrganCode = "ORG01",
                    DepartmentCode = "IT",
                    Position = "Quản trị hệ thống",
                    FlagSysAdmin = "1",
                    FlagNNTAdmin = "1",
                    FlagActive = "1",
                    LogLUDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"),
                    LogLUBy = "seed"
                },
                new SysUserAccount
                {
                    UserCode = "ketoan@dongdo.vn",
                    NetworkID = "NET01",
                    UserName = "Kế toán trưởng",
                    UserPasswordHash = defaultHash,
                    PhoneNo = "0988111222",
                    EMail = "ketoan@dongdo.vn",
                    MST = "0101243150",
                    OrganCode = "ORG01",
                    DepartmentCode = "KT",
                    Position = "Kế toán",
                    FlagNNTAdmin = "0",
                    FlagActive = "1",
                    LogLUDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"),
                    LogLUBy = "seed"
                },
                new SysUserAccount
                {
                    UserCode = "sales@dongdo.vn",
                    NetworkID = "NET01",
                    UserName = "Nhân viên xuất hóa đơn",
                    UserPasswordHash = defaultHash,
                    PhoneNo = "0904123456",
                    EMail = "sales@dongdo.vn",
                    MST = "0101243150",
                    OrganCode = "ORG01",
                    DepartmentCode = "KD",
                    Position = "Chuyên viên",
                    FlagActive = "1",
                    LogLUDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"),
                    LogLUBy = "seed"
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.SysGroups.AnyAsync())
        {
            db.SysGroups.AddRange(
                new SysGroup { GroupCode = "GRP_ADMIN", GroupName = "Nhóm Quản trị hệ thống", FlagActive = "1", MST = "0101243150", LogLUBy = "seed" },
                new SysGroup { GroupCode = "GRP_KETOAN", GroupName = "Nhóm Kế toán hóa đơn", FlagActive = "1", MST = "0101243150", LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.SysObjects.AnyAsync())
        {
            db.SysObjects.AddRange(
                new SysObject { ObjectCode = "MENU_GUI_TONG_HOP", ObjectName = "Menu Gửi bảng tổng hợp", ServiceCode = "TVAN", ObjectType = "MENU", FlagExecModal = "0", FlagActive = "1" },
                new SysObject { ObjectCode = "MENU_HOA_DON", ObjectName = "Menu Quản lý hóa đơn", ServiceCode = "TVAN", ObjectType = "MENU", FlagExecModal = "0", FlagActive = "1" },
                new SysObject { ObjectCode = "BTN_NHOM_ND_CAP_NHAT", ObjectName = "Button Cập nhật phân quyền", ServiceCode = "TVAN", ObjectType = "BUTTON", FlagExecModal = "1", FlagActive = "1" },
                new SysObject { ObjectCode = "FUNC_GTH_SEARCH", ObjectName = "Tra cứu bảng tổng hợp", ServiceCode = "TVAN", ObjectType = "FUNC", FlagExecModal = "0", FlagActive = "1" },
                new SysObject { ObjectCode = "FUNC_GTH_EXPORT", ObjectName = "Kết xuất bảng tổng hợp XML", ServiceCode = "TVAN", ObjectType = "FUNC", FlagExecModal = "0", FlagActive = "1" },
                new SysObject { ObjectCode = "FUNC_HD_SIGN", ObjectName = "Ký số phát hành hóa đơn", ServiceCode = "TVAN", ObjectType = "FUNC", FlagExecModal = "0", FlagActive = "1" },
                new SysObject { ObjectCode = "FUNC_HD_CANCEL", ObjectName = "Hủy / Thay thế hóa đơn", ServiceCode = "TVAN", ObjectType = "FUNC", FlagExecModal = "0", FlagActive = "1" },
                new SysObject { ObjectCode = "FUNC_BC_SUMMARY", ObjectName = "Xem báo cáo sử dụng hóa đơn", ServiceCode = "TVAN", ObjectType = "FUNC", FlagExecModal = "0", FlagActive = "1" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.SysMenuFunctions.AnyAsync())
        {
            db.SysMenuFunctions.AddRange(
                new SysMenuFunction { MenuCode = "MENU_GUI_TONG_HOP", FunctionCode = "FUNC_GTH_SEARCH", LogLUBy = "seed" },
                new SysMenuFunction { MenuCode = "MENU_GUI_TONG_HOP", FunctionCode = "FUNC_GTH_EXPORT", LogLUBy = "seed" },
                new SysMenuFunction { MenuCode = "MENU_HOA_DON", FunctionCode = "FUNC_HD_SIGN", LogLUBy = "seed" },
                new SysMenuFunction { MenuCode = "MENU_HOA_DON", FunctionCode = "FUNC_HD_CANCEL", LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.SysAccesses.AnyAsync())
        {
            db.SysAccesses.AddRange(
                new SysAccess { GroupCode = "GRP_ADMIN", ObjectCode = "MENU_GUI_TONG_HOP", LogLUBy = "seed" },
                new SysAccess { GroupCode = "GRP_ADMIN", ObjectCode = "FUNC_GTH_SEARCH", LogLUBy = "seed" },
                new SysAccess { GroupCode = "GRP_ADMIN", ObjectCode = "FUNC_GTH_EXPORT", LogLUBy = "seed" },
                new SysAccess { GroupCode = "GRP_KETOAN", ObjectCode = "FUNC_HD_SIGN", LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.SysUserInGroups.AnyAsync())
        {
            db.SysUserInGroups.AddRange(
                new SysUserInGroup { GroupCode = "GRP_ADMIN", UserCode = "admin@dongdo.vn", MST = "0101243150", LogLUBy = "seed" },
                new SysUserInGroup { GroupCode = "GRP_KETOAN", UserCode = "ketoan@dongdo.vn", MST = "0101243150", LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        await UpsertGlobalAdminsAsync(db);

        var tbDistricts = new[]
        {
            new MstDistrict { DistrictCode = "0101", ProvinceCode = "01", DistrictName = "Quận Nam Từ Liêm", FlagActive = "1", Scope = "BOTH", LogLUBy = "seed" },
            new MstDistrict { DistrictCode = "0102", ProvinceCode = "01", DistrictName = "Quận Cầu Giấy", FlagActive = "1", Scope = "BOTH", LogLUBy = "seed" },
            new MstDistrict { DistrictCode = "0103", ProvinceCode = "01", DistrictName = "Quận Hoàn Kiếm", FlagActive = "1", Scope = "BOTH", LogLUBy = "seed" },
            new MstDistrict { DistrictCode = "7901", ProvinceCode = "79", DistrictName = "Quận 1", FlagActive = "1", Scope = "BOTH", LogLUBy = "seed" },
            new MstDistrict { DistrictCode = "7903", ProvinceCode = "79", DistrictName = "Quận 3", FlagActive = "1", Scope = "BOTH", LogLUBy = "seed" },
            new MstDistrict { DistrictCode = "3101", ProvinceCode = "31", DistrictName = "Quận Hồng Bàng", FlagActive = "1", Scope = "BOTH", LogLUBy = "seed" }
        };
        var existingDistrictCodes = (await db.MstDistricts.Select(d => d.DistrictCode).ToListAsync()).ToHashSet();
        var missingDistricts = tbDistricts.Where(d => !existingDistrictCodes.Contains(d.DistrictCode)).ToList();
        if (missingDistricts.Count > 0)
        {
            db.MstDistricts.AddRange(missingDistricts);
            await db.SaveChangesAsync();
        }

        if (!await db.MstGovTaxIds.AnyAsync())
        {
            db.MstGovTaxIds.AddRange(
                new MstGovTaxId { GovTaxID = "10100", GovTaxIDParent = "101", ProvinceCode = "01", DistrictCode = "0101", GovTaxIDLevel = "2", Level = "2", GovTaxName = "Chi cục Thuế Quận Nam Từ Liêm", Address = "Số 16 Nguyễn Cơ Thạch, Hà Nội", FlagActive = "1", Scope = "BOTH", LogLUBy = "seed" },
                new MstGovTaxId { GovTaxID = "10101", GovTaxIDParent = "00000", ProvinceCode = "01", DistrictCode = "0102", GovTaxIDLevel = "2", Level = "2", GovTaxName = "Chi cục Thuế Quận Cầu Giấy", Address = "Số 68 Nguyễn Phong Sắc, Hà Nội", FlagActive = "1", Scope = "BOTH", LogLUBy = "seed" },
                new MstGovTaxId { GovTaxID = "70100", GovTaxIDParent = "701", ProvinceCode = "79", DistrictCode = "7903", GovTaxIDLevel = "2", Level = "2", GovTaxName = "Chi cục Thuế Quận 3", Address = "152 Võ Văn Tần, Q.3, TP.HCM", FlagActive = "1", Scope = "BOTH", LogLUBy = "seed" },
                new MstGovTaxId { GovTaxID = "30100", GovTaxIDParent = "301", ProvinceCode = "31", DistrictCode = "3101", GovTaxIDLevel = "2", Level = "2", GovTaxName = "Chi cục Thuế Khu vực Hồng Bàng - An Dương", Address = "Hải Phòng", FlagActive = "1", Scope = "BOTH", LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.RptSvInvoiceSummary01s.AnyAsync())
        {
            db.RptSvInvoiceSummary01s.AddRange(
                new RptSvInvoiceSummary01
                {
                    Month = DateTime.Today.AddMonths(-1).ToString("yyyy-MM-01"),
                    MST = "0101243150",
                    FormNo = "1",
                    Sign = "1C26TAA",
                    InvoiceType = "01GTKT",
                    NNTFullName = "Công ty CP Ô tô Đông Đô",
                    NNTAddress = "Số 18 Phạm Hùng, Nam Từ Liêm, Hà Nội",
                    StartInvoiceNo = 1,
                    EndInvoiceNo = 5000,
                    TotalIssued = 5000,
                    InvoiceNoFrom = "00000001",
                    InvoiceNoTo = "00000120",
                    InvoiceTotal = 120,
                    TotalUsed = 118,
                    TotalDel = 2,
                    ListInvoiceNoDel = "00000015, 00000088",
                    LogLUDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"),
                    LogLUBy = "seed"
                },
                new RptSvInvoiceSummary01
                {
                    Month = DateTime.Today.ToString("yyyy-MM-dd"),
                    MST = "0101243150",
                    FormNo = "1",
                    Sign = "1C26TAA",
                    InvoiceType = "01GTKT",
                    NNTFullName = "Công ty CP Ô tô Đông Đô",
                    NNTAddress = "Số 18 Phạm Hùng, Nam Từ Liêm, Hà Nội",
                    StartInvoiceNo = 1,
                    EndInvoiceNo = 5000,
                    TotalIssued = 5000,
                    InvoiceNoFrom = "00000121",
                    InvoiceNoTo = "00000155",
                    InvoiceTotal = 35,
                    TotalUsed = 34,
                    TotalDel = 1,
                    ListInvoiceNoDel = "00000140",
                    LogLUDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"),
                    LogLUBy = "seed"
                }
            );
            await db.SaveChangesAsync();
        }
    }

    private static async Task MigrateSqliteTurboBAsync(AppDbContext db)
    {
        if (!db.Database.IsSqlite()) return;

        await db.Database.ExecuteSqlRawAsync(@"
            CREATE TABLE IF NOT EXISTS ""InvoiceGthItems"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""Mst"" TEXT NOT NULL DEFAULT '',
                ""LKDLieu"" TEXT NOT NULL DEFAULT 'N',
                ""KDLieu"" TEXT NOT NULL DEFAULT '',
                ""BSLThu"" TEXT NOT NULL DEFAULT '0',
                ""InvoiceCode"" TEXT NOT NULL DEFAULT '',
                ""Sign"" TEXT NULL,
                ""FormNo"" TEXT NULL,
                ""InvoiceNo"" TEXT NULL,
                ""InvoiceDateUTC"" TEXT NULL,
                ""CustomerNNTBuyerName"" TEXT NULL,
                ""CustomerNNTCode"" TEXT NULL,
                ""CustomerMST"" TEXT NULL,
                ""IidtlSpecCode"" TEXT NULL,
                ""IidtlSpecName"" TEXT NULL,
                ""IidtlUnitName"" TEXT NULL,
                ""IidtlQty"" TEXT NOT NULL DEFAULT '0',
                ""TotalValInvoice"" TEXT NOT NULL DEFAULT '0',
                ""VATDesc"" TEXT NULL,
                ""TotalValVAT"" TEXT NOT NULL DEFAULT '0',
                ""TotalValPmt"" TEXT NOT NULL DEFAULT '0',
                ""TThai"" TEXT NOT NULL DEFAULT '0',
                ""LHDCLQuan"" TEXT NULL,
                ""IiRefSign"" TEXT NULL,
                ""IiRefFormNo"" TEXT NULL,
                ""IiRefInvoiceNo"" TEXT NULL,
                ""LKDLieuDC"" TEXT NULL,
                ""KDLieuDC"" TEXT NULL,
                ""SoThongBao"" TEXT NULL,
                ""NgayThongBao"" TEXT NULL,
                ""Remark"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                ""UpdatedAt"" TEXT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InvoiceGthItems_OrgId_InvoiceCode"" ON ""InvoiceGthItems"" (""OrgId"", ""InvoiceCode"");
            CREATE INDEX IF NOT EXISTS ""IX_InvoiceGthItems_OrgId_LKDLieu_KDLieu"" ON ""InvoiceGthItems"" (""OrgId"", ""LKDLieu"", ""KDLieu"");

            CREATE TABLE IF NOT EXISTS ""SysUserAccounts"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""UserCode"" TEXT NOT NULL DEFAULT '',
                ""NetworkID"" TEXT NULL,
                ""UserName"" TEXT NOT NULL DEFAULT '',
                ""UserPasswordHash"" TEXT NOT NULL DEFAULT '',
                ""PhoneNo"" TEXT NULL,
                ""EMail"" TEXT NULL,
                ""MST"" TEXT NULL,
                ""OrganCode"" TEXT NULL,
                ""DepartmentCode"" TEXT NULL,
                ""Position"" TEXT NULL,
                ""UUID"" TEXT NULL,
                ""FlagDLAdmin"" TEXT NOT NULL DEFAULT '0',
                ""FlagSysAdmin"" TEXT NOT NULL DEFAULT '0',
                ""FlagNNTAdmin"" TEXT NOT NULL DEFAULT '0',
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""FlagBG"" TEXT NOT NULL DEFAULT '0',
                ""ACId"" TEXT NULL,
                ""ACAvatar"" TEXT NULL,
                ""ACEmail"" TEXT NULL,
                ""ACLanguage"" TEXT NULL,
                ""ACName"" TEXT NULL,
                ""ACPhone"" TEXT NULL,
                ""ACTimeZone"" TEXT NULL,
                ""MoOrganCode"" TEXT NULL,
                ""MoOrganName"" TEXT NULL,
                ""MdeptDepartmentCode"" TEXT NULL,
                ""MdeptDepartmentName"" TEXT NULL,
                ""MnntOrgID"" TEXT NULL,
                ""CustomerCodeSys"" TEXT NULL,
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SysUserAccounts_OrgId_UserCode"" ON ""SysUserAccounts"" (""OrgId"", ""UserCode"");

            CREATE TABLE IF NOT EXISTS ""SysGroups"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""GroupCode"" TEXT NOT NULL DEFAULT '',
                ""GroupName"" TEXT NOT NULL DEFAULT '',
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""MST"" TEXT NULL,
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SysGroups_OrgId_GroupCode"" ON ""SysGroups"" (""OrgId"", ""GroupCode"");

            CREATE TABLE IF NOT EXISTS ""SysObjects"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""ObjectCode"" TEXT NOT NULL DEFAULT '',
                ""ObjectName"" TEXT NOT NULL DEFAULT '',
                ""ServiceCode"" TEXT NULL,
                ""ObjectType"" TEXT NOT NULL DEFAULT 'FUNC',
                ""FlagExecModal"" TEXT NOT NULL DEFAULT '0',
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SysObjects_OrgId_ObjectCode"" ON ""SysObjects"" (""OrgId"", ""ObjectCode"");

            CREATE TABLE IF NOT EXISTS ""SysAccesses"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""GroupCode"" TEXT NOT NULL DEFAULT '',
                ""ObjectCode"" TEXT NOT NULL DEFAULT '',
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SysAccesses_OrgId_GroupCode_ObjectCode"" ON ""SysAccesses"" (""OrgId"", ""GroupCode"", ""ObjectCode"");

            CREATE TABLE IF NOT EXISTS ""SysUserInGroups"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""GroupCode"" TEXT NOT NULL DEFAULT '',
                ""UserCode"" TEXT NOT NULL DEFAULT '',
                ""MST"" TEXT NULL,
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SysUserInGroups_OrgId_GroupCode_UserCode"" ON ""SysUserInGroups"" (""OrgId"", ""GroupCode"", ""UserCode"");

            CREATE TABLE IF NOT EXISTS ""SysMenuFunctions"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""MenuCode"" TEXT NOT NULL DEFAULT '',
                ""FunctionCode"" TEXT NOT NULL DEFAULT '',
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SysMenuFunctions_OrgId_MenuCode_FunctionCode"" ON ""SysMenuFunctions"" (""OrgId"", ""MenuCode"", ""FunctionCode"");

            CREATE TABLE IF NOT EXISTS ""MstGovTaxIds"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""GovTaxID"" TEXT NOT NULL DEFAULT '',
                ""NetworkID"" TEXT NULL,
                ""GovTaxIDParent"" TEXT NULL,
                ""GovTaxIDBUCode"" TEXT NULL,
                ""GovTaxIDBUPattern"" TEXT NULL,
                ""ProvinceCode"" TEXT NOT NULL DEFAULT '',
                ""DistrictCode"" TEXT NULL,
                ""GovTaxIDLevel"" TEXT NULL,
                ""GovTaxName"" TEXT NOT NULL DEFAULT '',
                ""Level"" TEXT NULL,
                ""Address"" TEXT NULL,
                ""ContactEmail"" TEXT NULL,
                ""ContactPhone"" TEXT NULL,
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""Scope"" TEXT NOT NULL DEFAULT 'BOTH',
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstGovTaxIds_OrgId_GovTaxID"" ON ""MstGovTaxIds"" (""OrgId"", ""GovTaxID"");
            CREATE INDEX IF NOT EXISTS ""IX_MstGovTaxIds_OrgId_ProvinceCode_DistrictCode"" ON ""MstGovTaxIds"" (""OrgId"", ""ProvinceCode"", ""DistrictCode"");

            CREATE TABLE IF NOT EXISTS ""RptSvInvoiceSummary01s"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""Month"" TEXT NOT NULL DEFAULT '',
                ""MST"" TEXT NOT NULL DEFAULT '',
                ""FormNo"" TEXT NOT NULL DEFAULT '',
                ""Sign"" TEXT NOT NULL DEFAULT '',
                ""InvoiceType"" TEXT NOT NULL DEFAULT '',
                ""NNTFullName"" TEXT NULL,
                ""NNTAddress"" TEXT NULL,
                ""StartInvoiceNo"" INTEGER NOT NULL DEFAULT 0,
                ""EndInvoiceNo"" INTEGER NOT NULL DEFAULT 0,
                ""TotalIssued"" INTEGER NOT NULL DEFAULT 0,
                ""InvoiceNoFrom"" TEXT NULL,
                ""InvoiceNoTo"" TEXT NULL,
                ""InvoiceTotal"" INTEGER NOT NULL DEFAULT 0,
                ""TotalUsed"" INTEGER NOT NULL DEFAULT 0,
                ""TotalDel"" INTEGER NOT NULL DEFAULT 0,
                ""ListInvoiceNoDel"" TEXT NULL,
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ""IX_RptSvInvoiceSummary01s_OrgId_Month_MST_FormNo_Sign"" ON ""RptSvInvoiceSummary01s"" (""OrgId"", ""Month"", ""MST"", ""FormNo"", ""Sign"");
        ");
    }

    private static async Task MigratePostgresTurboBAsync(AppDbContext db)
    {
        if (!db.Database.IsNpgsql()) return;

        var sql = new[]
        {
            "CREATE TABLE IF NOT EXISTS minitvan.\"InvoiceGthItems\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"Mst\" text NOT NULL DEFAULT '', \"LKDLieu\" text NOT NULL DEFAULT 'N', \"KDLieu\" text NOT NULL DEFAULT '', \"BSLThu\" text NOT NULL DEFAULT '0', \"InvoiceCode\" text NOT NULL DEFAULT '', \"Sign\" text NULL, \"FormNo\" text NULL, \"InvoiceNo\" text NULL, \"InvoiceDateUTC\" text NULL, \"CustomerNNTBuyerName\" text NULL, \"CustomerNNTCode\" text NULL, \"CustomerMST\" text NULL, \"IidtlSpecCode\" text NULL, \"IidtlSpecName\" text NULL, \"IidtlUnitName\" text NULL, \"IidtlQty\" numeric(18,4) NOT NULL DEFAULT 0, \"TotalValInvoice\" numeric(18,2) NOT NULL DEFAULT 0, \"VATDesc\" text NULL, \"TotalValVAT\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalValPmt\" numeric(18,2) NOT NULL DEFAULT 0, \"TThai\" text NOT NULL DEFAULT '0', \"LHDCLQuan\" text NULL, \"IiRefSign\" text NULL, \"IiRefFormNo\" text NULL, \"IiRefInvoiceNo\" text NULL, \"LKDLieuDC\" text NULL, \"KDLieuDC\" text NULL, \"SoThongBao\" text NULL, \"NgayThongBao\" text NULL, \"Remark\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"UpdatedAt\" timestamp NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_InvoiceGthItems_OrgId_InvoiceCode\" ON minitvan.\"InvoiceGthItems\" (\"OrgId\", \"InvoiceCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"SysUserAccounts\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"UserCode\" text NOT NULL DEFAULT '', \"NetworkID\" text NULL, \"UserName\" text NOT NULL DEFAULT '', \"UserPasswordHash\" text NOT NULL DEFAULT '', \"PhoneNo\" text NULL, \"EMail\" text NULL, \"MST\" text NULL, \"OrganCode\" text NULL, \"DepartmentCode\" text NULL, \"Position\" text NULL, \"UUID\" text NULL, \"FlagDLAdmin\" text NOT NULL DEFAULT '0', \"FlagSysAdmin\" text NOT NULL DEFAULT '0', \"FlagNNTAdmin\" text NOT NULL DEFAULT '0', \"FlagActive\" text NOT NULL DEFAULT '1', \"FlagBG\" text NOT NULL DEFAULT '0', \"ACId\" text NULL, \"ACAvatar\" text NULL, \"ACEmail\" text NULL, \"ACLanguage\" text NULL, \"ACName\" text NULL, \"ACPhone\" text NULL, \"ACTimeZone\" text NULL, \"MoOrganCode\" text NULL, \"MoOrganName\" text NULL, \"MdeptDepartmentCode\" text NULL, \"MdeptDepartmentName\" text NULL, \"MnntOrgID\" text NULL, \"CustomerCodeSys\" text NULL, \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now())",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SysUserAccounts_OrgId_UserCode\" ON minitvan.\"SysUserAccounts\" (\"OrgId\", \"UserCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"SysGroups\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"GroupCode\" text NOT NULL DEFAULT '', \"GroupName\" text NOT NULL DEFAULT '', \"FlagActive\" text NOT NULL DEFAULT '1', \"MST\" text NULL, \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SysGroups_OrgId_GroupCode\" ON minitvan.\"SysGroups\" (\"OrgId\", \"GroupCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"SysObjects\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ObjectCode\" text NOT NULL DEFAULT '', \"ObjectName\" text NOT NULL DEFAULT '', \"ServiceCode\" text NULL, \"ObjectType\" text NOT NULL DEFAULT 'FUNC', \"FlagExecModal\" text NOT NULL DEFAULT '0', \"FlagActive\" text NOT NULL DEFAULT '1', \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SysObjects_OrgId_ObjectCode\" ON minitvan.\"SysObjects\" (\"OrgId\", \"ObjectCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"SysAccesses\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"GroupCode\" text NOT NULL DEFAULT '', \"ObjectCode\" text NOT NULL DEFAULT '', \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SysAccesses_OrgId_GroupCode_ObjectCode\" ON minitvan.\"SysAccesses\" (\"OrgId\", \"GroupCode\", \"ObjectCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"SysUserInGroups\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"GroupCode\" text NOT NULL DEFAULT '', \"UserCode\" text NOT NULL DEFAULT '', \"MST\" text NULL, \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SysUserInGroups_OrgId_GroupCode_UserCode\" ON minitvan.\"SysUserInGroups\" (\"OrgId\", \"GroupCode\", \"UserCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"SysMenuFunctions\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"MenuCode\" text NOT NULL DEFAULT '', \"FunctionCode\" text NOT NULL DEFAULT '', \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SysMenuFunctions_OrgId_MenuCode_FunctionCode\" ON minitvan.\"SysMenuFunctions\" (\"OrgId\", \"MenuCode\", \"FunctionCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"MstDistricts\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"DistrictCode\" text NOT NULL DEFAULT '', \"ProvinceCode\" text NOT NULL DEFAULT '', \"DistrictName\" text NOT NULL DEFAULT '', \"FlagActive\" text NOT NULL DEFAULT '1', \"Scope\" text NOT NULL DEFAULT 'BOTH', \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstDistricts_OrgId_DistrictCode\" ON minitvan.\"MstDistricts\" (\"OrgId\", \"DistrictCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"MstGovTaxIds\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"GovTaxID\" text NOT NULL DEFAULT '', \"NetworkID\" text NULL, \"GovTaxIDParent\" text NULL, \"GovTaxIDBUCode\" text NULL, \"GovTaxIDBUPattern\" text NULL, \"ProvinceCode\" text NOT NULL DEFAULT '', \"DistrictCode\" text NULL, \"GovTaxIDLevel\" text NULL, \"GovTaxName\" text NOT NULL DEFAULT '', \"Level\" text NULL, \"Address\" text NULL, \"ContactEmail\" text NULL, \"ContactPhone\" text NULL, \"FlagActive\" text NOT NULL DEFAULT '1', \"Scope\" text NOT NULL DEFAULT 'BOTH', \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstGovTaxIds_OrgId_GovTaxID\" ON minitvan.\"MstGovTaxIds\" (\"OrgId\", \"GovTaxID\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"RptSvInvoiceSummary01s\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"Month\" text NOT NULL DEFAULT '', \"MST\" text NOT NULL DEFAULT '', \"FormNo\" text NOT NULL DEFAULT '', \"Sign\" text NOT NULL DEFAULT '', \"InvoiceType\" text NOT NULL DEFAULT '', \"NNTFullName\" text NULL, \"NNTAddress\" text NULL, \"StartInvoiceNo\" int NOT NULL DEFAULT 0, \"EndInvoiceNo\" int NOT NULL DEFAULT 0, \"TotalIssued\" int NOT NULL DEFAULT 0, \"InvoiceNoFrom\" text NULL, \"InvoiceNoTo\" text NULL, \"InvoiceTotal\" int NOT NULL DEFAULT 0, \"TotalUsed\" int NOT NULL DEFAULT 0, \"TotalDel\" int NOT NULL DEFAULT 0, \"ListInvoiceNoDel\" text NULL, \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_RptSvInvoiceSummary01s_OrgId_Month_MST_FormNo_Sign\" ON minitvan.\"RptSvInvoiceSummary01s\" (\"OrgId\", \"Month\", \"MST\", \"FormNo\", \"Sign\")",
            "ALTER TABLE minitvan.\"InvoiceGthItems\" ADD COLUMN IF NOT EXISTS \"Remark\" text NULL",
            "ALTER TABLE minitvan.\"SysUserAccounts\" ADD COLUMN IF NOT EXISTS \"CustomerCodeSys\" text NULL",
            "ALTER TABLE minitvan.\"MstDistricts\" ADD COLUMN IF NOT EXISTS \"Scope\" text NOT NULL DEFAULT 'BOTH'",
            "ALTER TABLE minitvan.\"MstGovTaxIds\" ADD COLUMN IF NOT EXISTS \"Scope\" text NOT NULL DEFAULT 'BOTH'"
        };

        foreach (var s in sql)
        {
            try { await db.Database.ExecuteSqlRawAsync(s); } catch (Exception ex) { Console.Error.WriteLine($"[MiniTVAN] Seeder.TurboB DDL skipped ({ex.GetType().Name})"); }
        }
    }

    private static async Task UpsertGlobalAdminsAsync(AppDbContext db)
    {
        var orgId = TenantContext.DefaultOrgId;
        var nowUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        const string kienAdminHash = "2r3bxcnYqeRhdLJ+yyJLZA==:Wlvbyu962DDKyyWjkPq4HfF/kmjYyYDndlL97sKsYcw=";
        var admins = new (string Email, string FullName, string PasswordHash)[]
        {
            ("kientlt59@mmail.com", "Kien Admin", kienAdminHash),
            ("kientlt59@gmail.com", "Kien Admin (Gmail)", kienAdminHash),
            ("tltkien1705@gmail.com", "Kien TLT Admin", "hQCO3Il0bGtkQ5eVu7j4kQ==:75QmNKM+kZci5+8zjQY8UDqPrwXkmUuG7YDgaxlpcQk="),
            ("vun75584@gmail.com", "Vu Admin", "rIcGPj+Lh1juNIDisOOXOQ==:8abqZB1fWMRFSKJ9/TaWCF7zL7RxP2IYNetaDd1Sp2U=")
        };

        if (!await db.SysGroups.IgnoreQueryFilters().AnyAsync(g => g.OrgId == orgId && g.GroupCode == "GRP_ADMIN"))
        {
            db.SysGroups.Add(new SysGroup
            {
                OrgId = orgId,
                GroupCode = "GRP_ADMIN",
                GroupName = "Nhóm Quản trị hệ thống",
                FlagActive = "1",
                MST = "0101243150",
                LogLUDTimeUTC = nowUtc,
                LogLUBy = "seed"
            });
            await db.SaveChangesAsync();
        }

        foreach (var (email, fullName, passwordHash) in admins)
        {
            var emailLow = email.ToLowerInvariant();
            var account = await db.SysUserAccounts.IgnoreQueryFilters()
                .FirstOrDefaultAsync(u => u.OrgId == orgId &&
                    (u.UserCode.ToLower() == emailLow || (u.EMail != null && u.EMail.ToLower() == emailLow)));
            if (account is null)
            {
                account = new SysUserAccount
                {
                    OrgId = orgId,
                    UserCode = email,
                    NetworkID = "NET01",
                    UserName = fullName,
                    UserPasswordHash = passwordHash,
                    EMail = email,
                    MST = "0101243150",
                    OrganCode = "ORG01",
                    DepartmentCode = "IT",
                    Position = "Quản trị hệ thống",
                    FlagSysAdmin = "1",
                    FlagNNTAdmin = "1",
                    FlagActive = "1",
                    FlagBG = "0",
                    LogLUDTimeUTC = nowUtc,
                    LogLUBy = "seed"
                };
                db.SysUserAccounts.Add(account);
            }
            else
            {
                account.FlagSysAdmin = "1";
                account.FlagNNTAdmin = "1";
                account.FlagActive = "1";
                account.FlagBG = "0";
                if (string.IsNullOrWhiteSpace(account.UserPasswordHash))
                    account.UserPasswordHash = passwordHash;
                if (string.IsNullOrWhiteSpace(account.UserName))
                    account.UserName = fullName;
                if (string.IsNullOrWhiteSpace(account.EMail))
                    account.EMail = email;
            }

            var userCodeLow = account.UserCode.ToLowerInvariant();
            if (!await db.SysUserInGroups.IgnoreQueryFilters()
                .AnyAsync(ug => ug.OrgId == orgId && ug.GroupCode == "GRP_ADMIN" && ug.UserCode.ToLower() == userCodeLow))
            {
                db.SysUserInGroups.Add(new SysUserInGroup
                {
                    OrgId = orgId,
                    GroupCode = "GRP_ADMIN",
                    UserCode = account.UserCode,
                    MST = account.MST ?? "0101243150",
                    LogLUDTimeUTC = nowUtc,
                    LogLUBy = "seed"
                });
            }
        }

        await db.SaveChangesAsync();
    }
}
