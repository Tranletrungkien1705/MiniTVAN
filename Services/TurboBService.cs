using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Models;

namespace MiniTVAN.Services;

public class InvoiceGthPatch
{
    public string? Mst { get; set; }
    public string? LKDLieu { get; set; }
    public string? KDLieu { get; set; }
    public string? BSLThu { get; set; }
    public string? Sign { get; set; }
    public string? FormNo { get; set; }
    public string? InvoiceNo { get; set; }
    public string? InvoiceDateUTC { get; set; }
    public string? CustomerNNTBuyerName { get; set; }
    public string? CustomerNNTCode { get; set; }
    public string? CustomerMST { get; set; }
    public string? IidtlSpecCode { get; set; }
    public string? IidtlSpecName { get; set; }
    public string? IidtlUnitName { get; set; }
    public decimal? IidtlQty { get; set; }
    public decimal? TotalValInvoice { get; set; }
    public string? VATDesc { get; set; }
    public decimal? TotalValVAT { get; set; }
    public decimal? TotalValPmt { get; set; }
    public string? TThai { get; set; }
    public string? LHDCLQuan { get; set; }
    public string? IiRefSign { get; set; }
    public string? IiRefFormNo { get; set; }
    public string? IiRefInvoiceNo { get; set; }
    public string? LKDLieuDC { get; set; }
    public string? KDLieuDC { get; set; }
    public string? SoThongBao { get; set; }
    public string? NgayThongBao { get; set; }
    public string? Remark { get; set; }
}

public class SysUserPatch
{
    public string? NetworkID { get; set; }
    public string? UserName { get; set; }
    public string? PhoneNo { get; set; }
    public string? EMail { get; set; }
    public string? MST { get; set; }
    public string? OrganCode { get; set; }
    public string? DepartmentCode { get; set; }
    public string? Position { get; set; }
    public string? UUID { get; set; }
    public string? FlagDLAdmin { get; set; }
    public string? FlagSysAdmin { get; set; }
    public string? FlagNNTAdmin { get; set; }
    public string? FlagActive { get; set; }
    public string? FlagBG { get; set; }
    public string? ACId { get; set; }
    public string? ACAvatar { get; set; }
    public string? ACEmail { get; set; }
    public string? ACLanguage { get; set; }
    public string? ACName { get; set; }
    public string? ACPhone { get; set; }
    public string? ACTimeZone { get; set; }
    public string? MoOrganCode { get; set; }
    public string? MoOrganName { get; set; }
    public string? MdeptDepartmentCode { get; set; }
    public string? MdeptDepartmentName { get; set; }
    public string? MnntOrgID { get; set; }
    public string? CustomerCodeSys { get; set; }
}

public class SysGroupPatch
{
    public string? GroupName { get; set; }
    public string? FlagActive { get; set; }
    public string? MST { get; set; }
}

public class MstDistrictPatch
{
    public string? ProvinceCode { get; set; }
    public string? DistrictName { get; set; }
    public string? FlagActive { get; set; }
    public string? Scope { get; set; }
}

public class MstGovTaxIdPatch
{
    public string? NetworkID { get; set; }
    public string? GovTaxIDParent { get; set; }
    public string? GovTaxIDBUCode { get; set; }
    public string? GovTaxIDBUPattern { get; set; }
    public string? ProvinceCode { get; set; }
    public string? DistrictCode { get; set; }
    public string? GovTaxIDLevel { get; set; }
    public string? GovTaxName { get; set; }
    public string? Level { get; set; }
    public string? Address { get; set; }
    public string? ContactEmail { get; set; }
    public string? ContactPhone { get; set; }
    public string? FlagActive { get; set; }
    public string? Scope { get; set; }
}

public class RptSummary01Patch
{
    public string? Month { get; set; }
    public string? MST { get; set; }
    public string? FormNo { get; set; }
    public string? Sign { get; set; }
    public string? InvoiceType { get; set; }
    public string? NNTFullName { get; set; }
    public string? NNTAddress { get; set; }
    public int? StartInvoiceNo { get; set; }
    public int? EndInvoiceNo { get; set; }
    public int? TotalIssued { get; set; }
    public string? InvoiceNoFrom { get; set; }
    public string? InvoiceNoTo { get; set; }
    public int? InvoiceTotal { get; set; }
    public int? TotalUsed { get; set; }
    public int? TotalDel { get; set; }
    public string? ListInvoiceNoDel { get; set; }
}

public interface ITurboBService
{
    // 1. Mst_GuiTongHop / BindData_InvoiceGTH
    Task<(bool ok, string msg, List<InvoiceGthItem> items, string bslThu)> GetInvoiceGthAsync(string? lkdlieu = null, string? kdlieu = null, string? tThai = null, string? mst = null, string? q = null);
    Task<InvoiceGthItem?> GetInvoiceGthByIdAsync(int id);
    Task<(bool ok, string msg, InvoiceGthItem? item)> CreateInvoiceGthAsync(InvoiceGthItem item);
    Task<(bool ok, string msg, InvoiceGthItem? item)> UpdateInvoiceGthAsync(int id, InvoiceGthPatch patch);

    // 2. Sys_User / ChangePassword
    Task<List<SysUserAccount>> GetSysUsersAsync(string? flagActive = null, string? q = null);
    Task<SysUserAccount?> GetSysUserByCodeAsync(string userCode);
    Task<(bool ok, string msg, SysUserAccount? user)> CreateSysUserAsync(SysUserAccount user, string rawPassword, string actor = "admin");
    Task<(bool ok, string msg, SysUserAccount? user)> UpdateSysUserAsync(string userCode, SysUserPatch patch, string actor = "admin");
    Task<(bool ok, string msg)> ChangePasswordAsync(string userCode, string oldPassword, string newPassword, string confirmPassword, string actor = "admin");

    // 3. Sys_Access / GetFunction
    Task<List<SysObject>> GetSysObjectsAsync(string? objectType = null, string? flagActive = "1");
    Task<(bool ok, string msg, SysObject? obj)> CreateSysObjectAsync(SysObject obj, string actor = "admin");
    Task<(List<SysObject> funcs, List<string> selectedFuncCodes)> GetFunctionsForMenuAsync(string? menuCode);
    Task<(bool ok, string msg)> SaveFuncObjectInMenuAsync(string menuCode, List<string> lstFuncCode, string actor = "admin");

    // 4 & 5. Sys_Group / GetSysObject & GetSysUser
    Task<List<SysGroup>> GetSysGroupsAsync(string? flagActive = null);
    Task<(bool ok, string msg, SysGroup? grp)> CreateSysGroupAsync(SysGroup grp, string actor = "admin");
    Task<(bool ok, string msg, SysGroup? grp)> UpdateSysGroupAsync(string groupCode, SysGroupPatch patch, string actor = "admin");
    Task<(List<SysObject> objects, List<string> selectedObjectCodes)> GetSysObjectsForGroupAsync(string? groupCode);
    Task<(bool ok, string msg)> SaveObjectInGroupAsync(string groupCode, List<string> objectCodes, string actor = "admin");
    Task<(List<SysUserAccount> users, List<string> selectedUserCodes)> GetSysUsersForGroupAsync(string? groupCode);
    Task<(bool ok, string msg)> SaveUserInGroupAsync(string groupCode, List<string> userCodes, string actor = "admin");

    // 6 & 7. Mst_District (ReportServer & InSolution)
    Task<List<MstDistrict>> LoadMstDistrictAsync(string? provinceCode, bool inSolution = false, bool requireProvince = true);
    Task<(bool ok, string msg, MstDistrict? item)> CreateMstDistrictAsync(MstDistrict item, string actor = "admin");
    Task<(bool ok, string msg, MstDistrict? item)> UpdateMstDistrictAsync(string districtCode, MstDistrictPatch patch, string actor = "admin");

    // 8 & 9. Mst_GovTaxID (ReportServer & InSolution)
    Task<List<MstGovTaxId>> LoadMstGovTaxIdAsync(string? provinceCode, string? districtCode, bool inSolution = false, bool requireDistrict = true);
    Task<(bool ok, string msg, MstGovTaxId? item)> CreateMstGovTaxIdAsync(MstGovTaxId item, string actor = "admin");
    Task<(bool ok, string msg, MstGovTaxId? item)> UpdateMstGovTaxIdAsync(string govTaxId, MstGovTaxIdPatch patch, string actor = "admin");

    // 10. RptSv_Rpt_InvoiceSummary_01
    Task<(bool ok, string msg, List<RptSvInvoiceSummary01> rows)> GetRptInvoiceSummary01Async(string? fromdate, string? todate, string? mst = null);
    Task<(bool ok, string msg, RptSvInvoiceSummary01? row)> CreateRptInvoiceSummary01Async(RptSvInvoiceSummary01 row, string actor = "admin");
    Task<(bool ok, string msg, RptSvInvoiceSummary01? row)> UpdateRptInvoiceSummary01Async(int id, RptSummary01Patch patch, string actor = "admin");
}

public class TurboBService(AppDbContext db) : ITurboBService
{
    private static readonly HashSet<string> ValidLKDLieu = new(StringComparer.OrdinalIgnoreCase) { "N", "T", "Q" };

    public static string HashPassword(string rawPassword)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(rawPassword, salt, 10000, HashAlgorithmName.SHA256, 32);
        return $"{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
    }

    public static bool VerifyPassword(string rawPassword, string storedHash)
    {
        if (string.IsNullOrEmpty(rawPassword) || string.IsNullOrEmpty(storedHash)) return false;
        var parts = storedHash.Split(':', 2);
        if (parts.Length != 2) return false;
        try
        {
            var salt = Convert.FromBase64String(parts[0]);
            var expected = Convert.FromBase64String(parts[1]);
            var actual = Rfc2898DeriveBytes.Pbkdf2(rawPassword, salt, 10000, HashAlgorithmName.SHA256, 32);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch
        {
            return false;
        }
    }

    // ===== 1. Mst_GuiTongHop / BindData_InvoiceGTH =====
    public async Task<(bool ok, string msg, List<InvoiceGthItem> items, string bslThu)> GetInvoiceGthAsync(
        string? lkdlieu = null, string? kdlieu = null, string? tThai = null, string? mst = null, string? q = null)
    {
        if (!string.IsNullOrWhiteSpace(lkdlieu) && !ValidLKDLieu.Contains(lkdlieu.Trim()))
            return (false, $"{TurboBErrors.InvalidLKDLieu}: Loại kỳ dữ liệu phải là N (Ngày), T (Tháng) hoặc Q (Quý).", new(), "0");

        var query = db.InvoiceGthItems.AsQueryable();
        if (!string.IsNullOrWhiteSpace(lkdlieu))
        {
            var l = lkdlieu.Trim().ToUpperInvariant();
            query = query.Where(x => x.LKDLieu == l);
        }
        if (!string.IsNullOrWhiteSpace(kdlieu))
        {
            var k = kdlieu.Trim();
            query = query.Where(x => x.KDLieu == k);
        }
        if (!string.IsNullOrWhiteSpace(tThai))
        {
            var t = tThai.Trim();
            query = query.Where(x => x.TThai == t);
        }
        if (!string.IsNullOrWhiteSpace(mst))
        {
            var m = mst.Trim();
            query = query.Where(x => x.Mst == m);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pattern = $"%{q.Trim()}%";
            query = query.Where(x =>
                EF.Functions.Like(x.InvoiceCode, pattern) ||
                EF.Functions.Like(x.CustomerNNTBuyerName ?? "", pattern) ||
                EF.Functions.Like(x.IidtlSpecName ?? "", pattern) ||
                EF.Functions.Like(x.InvoiceNo ?? "", pattern));
        }

        var items = await query.OrderByDescending(x => x.Id).AsNoTracking().ToListAsync();
        var bslThu = items.Select(x => x.BSLThu).FirstOrDefault(x => !string.IsNullOrWhiteSpace(x)) ?? "0";
        return (true, "OK", items, bslThu);
    }

    public Task<InvoiceGthItem?> GetInvoiceGthByIdAsync(int id)
        => db.InvoiceGthItems.FirstOrDefaultAsync(x => x.Id == id);

    public async Task<(bool ok, string msg, InvoiceGthItem? item)> CreateInvoiceGthAsync(InvoiceGthItem item)
    {
        var lkd = string.IsNullOrWhiteSpace(item.LKDLieu) ? "N" : item.LKDLieu.Trim().ToUpperInvariant();
        if (!ValidLKDLieu.Contains(lkd))
            return (false, $"{TurboBErrors.InvalidLKDLieu}: LKDLieu không hợp lệ ({lkd}).", null);

        item.LKDLieu = lkd;
        item.KDLieu = string.IsNullOrWhiteSpace(item.KDLieu) ? DateTime.Today.ToString("yyyy-MM-dd") : item.KDLieu.Trim();
        item.BSLThu = string.IsNullOrWhiteSpace(item.BSLThu) ? "0" : item.BSLThu.Trim();
        item.Mst = item.Mst?.Trim() ?? "";
        item.InvoiceCode = string.IsNullOrWhiteSpace(item.InvoiceCode)
            ? $"GTH-{DateTime.UtcNow:yyyyMMddHHmmssfff}"
            : item.InvoiceCode.Trim();
        item.TThai = string.IsNullOrWhiteSpace(item.TThai) ? InvoiceGthStatuses.Moi : item.TThai.Trim();
        if (item.TotalValPmt == 0 && (item.TotalValInvoice != 0 || item.TotalValVAT != 0))
            item.TotalValPmt = item.TotalValInvoice + item.TotalValVAT;

        if (await db.InvoiceGthItems.AnyAsync(x => x.InvoiceCode == item.InvoiceCode))
            return (false, $"Mã tra cứu {item.InvoiceCode} đã tồn tại.", null);

        db.InvoiceGthItems.Add(item);
        await db.SaveChangesAsync();
        return (true, "Đã thêm dòng bảng tổng hợp InvoiceGTH.", item);
    }

    public async Task<(bool ok, string msg, InvoiceGthItem? item)> UpdateInvoiceGthAsync(int id, InvoiceGthPatch p)
    {
        var item = await db.InvoiceGthItems.FirstOrDefaultAsync(x => x.Id == id);
        if (item == null) return (false, $"{TurboBErrors.GthNotFound}: Không tìm thấy InvoiceGTH #{id}.", null);

        if (p.LKDLieu != null)
        {
            var lkd = p.LKDLieu.Trim().ToUpperInvariant();
            if (!ValidLKDLieu.Contains(lkd))
                return (false, $"{TurboBErrors.InvalidLKDLieu}: LKDLieu không hợp lệ ({lkd}).", null);
            item.LKDLieu = lkd;
        }
        if (p.Mst != null) item.Mst = p.Mst.Trim();
        if (p.KDLieu != null) item.KDLieu = p.KDLieu.Trim();
        if (p.BSLThu != null) item.BSLThu = p.BSLThu.Trim();
        if (p.Sign != null) item.Sign = p.Sign.Trim();
        if (p.FormNo != null) item.FormNo = p.FormNo.Trim();
        if (p.InvoiceNo != null) item.InvoiceNo = p.InvoiceNo.Trim();
        if (p.InvoiceDateUTC != null) item.InvoiceDateUTC = p.InvoiceDateUTC.Trim();
        if (p.CustomerNNTBuyerName != null) item.CustomerNNTBuyerName = p.CustomerNNTBuyerName.Trim();
        if (p.CustomerNNTCode != null) item.CustomerNNTCode = p.CustomerNNTCode.Trim();
        if (p.CustomerMST != null) item.CustomerMST = p.CustomerMST.Trim();
        if (p.IidtlSpecCode != null) item.IidtlSpecCode = p.IidtlSpecCode.Trim();
        if (p.IidtlSpecName != null) item.IidtlSpecName = p.IidtlSpecName.Trim();
        if (p.IidtlUnitName != null) item.IidtlUnitName = p.IidtlUnitName.Trim();
        if (p.IidtlQty.HasValue) item.IidtlQty = p.IidtlQty.Value;
        if (p.TotalValInvoice.HasValue) item.TotalValInvoice = p.TotalValInvoice.Value;
        if (p.VATDesc != null) item.VATDesc = p.VATDesc.Trim();
        if (p.TotalValVAT.HasValue) item.TotalValVAT = p.TotalValVAT.Value;
        if (p.TotalValPmt.HasValue) item.TotalValPmt = p.TotalValPmt.Value;
        if (p.TThai != null) item.TThai = p.TThai.Trim();
        if (p.LHDCLQuan != null) item.LHDCLQuan = p.LHDCLQuan.Trim();
        if (p.IiRefSign != null) item.IiRefSign = p.IiRefSign.Trim();
        if (p.IiRefFormNo != null) item.IiRefFormNo = p.IiRefFormNo.Trim();
        if (p.IiRefInvoiceNo != null) item.IiRefInvoiceNo = p.IiRefInvoiceNo.Trim();
        if (p.LKDLieuDC != null) item.LKDLieuDC = p.LKDLieuDC.Trim();
        if (p.KDLieuDC != null) item.KDLieuDC = p.KDLieuDC.Trim();
        if (p.SoThongBao != null) item.SoThongBao = p.SoThongBao.Trim();
        if (p.NgayThongBao != null) item.NgayThongBao = p.NgayThongBao.Trim();
        if (p.Remark != null) item.Remark = p.Remark.Trim();
        item.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        return (true, "Đã cập nhật InvoiceGTH.", item);
    }

    // ===== 2. Sys_User / ChangePassword =====
    public async Task<List<SysUserAccount>> GetSysUsersAsync(string? flagActive = null, string? q = null)
    {
        var query = db.SysUserAccounts.AsQueryable();
        if (!string.IsNullOrWhiteSpace(flagActive))
        {
            var f = flagActive.Trim();
            query = query.Where(u => u.FlagActive == f);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pattern = $"%{q.Trim()}%";
            query = query.Where(u =>
                EF.Functions.Like(u.UserCode, pattern) ||
                EF.Functions.Like(u.UserName, pattern) ||
                EF.Functions.Like(u.EMail ?? "", pattern));
        }
        return await query.OrderBy(u => u.UserCode).AsNoTracking().ToListAsync();
    }

    public Task<SysUserAccount?> GetSysUserByCodeAsync(string userCode)
    {
        var uc = (userCode ?? "").Trim();
        return db.SysUserAccounts.FirstOrDefaultAsync(u => u.UserCode == uc);
    }

    public async Task<(bool ok, string msg, SysUserAccount? user)> CreateSysUserAsync(SysUserAccount user, string rawPassword, string actor = "admin")
    {
        var uc = (user.UserCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(uc)) return (false, $"{TurboBWave3Errors.SysUserInvalidCode}: Mã người dùng trống!", null);
        if (string.IsNullOrWhiteSpace(user.UserName))
            return (false, $"{TurboBWave3Errors.SysUserInvalidName}: Tên người dùng không được trống!", null);
        if (string.IsNullOrWhiteSpace(rawPassword) || rawPassword.Trim().Length < 6)
            return (false, "Mật khẩu phải từ 6 ký tự trở lên!", null);
        if (await db.SysUserAccounts.AnyAsync(u => u.UserCode == uc))
            return (false, $"{TurboBWave3Errors.SysUserExist}: Mã người dùng '{uc}' đã tồn tại!", null);

        user.UserCode = uc;
        user.UserName = user.UserName.Trim();
        user.UserPasswordHash = HashPassword(rawPassword.Trim());
        user.FlagActive = string.IsNullOrWhiteSpace(user.FlagActive) ? "1" : user.FlagActive.Trim();
        user.LogLUDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        user.LogLUBy = actor;
        db.SysUserAccounts.Add(user);
        await db.SaveChangesAsync();
        return (true, "Đã tạo người dùng.", user);
    }

    public async Task<(bool ok, string msg, SysUserAccount? user)> UpdateSysUserAsync(string userCode, SysUserPatch p, string actor = "admin")
    {
        var uc = (userCode ?? "").Trim();
        var user = await db.SysUserAccounts.FirstOrDefaultAsync(u => u.UserCode == uc);
        if (user == null) return (false, $"{TurboBWave3Errors.SysUserNotFound}: Mã người dùng '{uc}' không có trong hệ thống!", null);

        if (p.UserName != null)
        {
            if (string.IsNullOrWhiteSpace(p.UserName))
                return (false, $"{TurboBWave3Errors.SysUserInvalidName}: Tên người dùng không được trống!", null);
            user.UserName = p.UserName.Trim();
        }
        if (p.NetworkID != null) user.NetworkID = p.NetworkID.Trim();
        if (p.PhoneNo != null) user.PhoneNo = p.PhoneNo.Trim();
        if (p.EMail != null) user.EMail = p.EMail.Trim();
        if (p.MST != null) user.MST = p.MST.Trim();
        if (p.OrganCode != null) user.OrganCode = p.OrganCode.Trim();
        if (p.DepartmentCode != null) user.DepartmentCode = p.DepartmentCode.Trim();
        if (p.Position != null) user.Position = p.Position.Trim();
        if (p.UUID != null) user.UUID = p.UUID.Trim();
        if (p.FlagDLAdmin != null) user.FlagDLAdmin = p.FlagDLAdmin.Trim();
        if (p.FlagSysAdmin != null) user.FlagSysAdmin = p.FlagSysAdmin.Trim();
        if (p.FlagNNTAdmin != null) user.FlagNNTAdmin = p.FlagNNTAdmin.Trim();
        if (p.FlagActive != null) user.FlagActive = p.FlagActive.Trim();
        if (p.FlagBG != null) user.FlagBG = p.FlagBG.Trim();
        if (p.ACId != null) user.ACId = p.ACId.Trim();
        if (p.ACAvatar != null) user.ACAvatar = p.ACAvatar.Trim();
        if (p.ACEmail != null) user.ACEmail = p.ACEmail.Trim();
        if (p.ACLanguage != null) user.ACLanguage = p.ACLanguage.Trim();
        if (p.ACName != null) user.ACName = p.ACName.Trim();
        if (p.ACPhone != null) user.ACPhone = p.ACPhone.Trim();
        if (p.ACTimeZone != null) user.ACTimeZone = p.ACTimeZone.Trim();
        if (p.MoOrganCode != null) user.MoOrganCode = p.MoOrganCode.Trim();
        if (p.MoOrganName != null) user.MoOrganName = p.MoOrganName.Trim();
        if (p.MdeptDepartmentCode != null) user.MdeptDepartmentCode = p.MdeptDepartmentCode.Trim();
        if (p.MdeptDepartmentName != null) user.MdeptDepartmentName = p.MdeptDepartmentName.Trim();
        if (p.MnntOrgID != null) user.MnntOrgID = p.MnntOrgID.Trim();
        if (p.CustomerCodeSys != null) user.CustomerCodeSys = p.CustomerCodeSys.Trim();
        user.LogLUDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        user.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, "Đã cập nhật người dùng.", user);
    }

    public async Task<(bool ok, string msg)> ChangePasswordAsync(
        string userCode, string oldPassword, string newPassword, string confirmPassword, string actor = "admin")
    {
        var uc = (userCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(uc))
            return (false, "Mã người dùng trống!");

        if (string.IsNullOrWhiteSpace(oldPassword))
            return (false, $"{TurboBErrors.SysUserInvalidPasswordOld}: Mật khẩu cũ không được trống!");
        oldPassword = oldPassword.Trim();
        if (oldPassword.Length < 6)
            return (false, $"{TurboBErrors.SysUserInvalidPasswordOld}: Mật khẩu cũ từ 6 ký tự trở lên!");

        if (string.IsNullOrWhiteSpace(newPassword))
            return (false, $"{TurboBErrors.SysUserInvalidPasswordNew}: Mật khẩu mới trống!");
        newPassword = newPassword.Trim();
        if (newPassword.Length < 6)
            return (false, $"{TurboBErrors.SysUserInvalidPasswordNew}: Mật khẩu mới từ 6 ký tự trở lên!");

        if (string.IsNullOrWhiteSpace(confirmPassword))
            return (false, $"{TurboBErrors.SysUserInvalidPasswordNew}: Nhập lại khẩu mới trống!");
        confirmPassword = confirmPassword.Trim();
        if (!string.Equals(newPassword, confirmPassword, StringComparison.Ordinal))
            return (false, $"{TurboBErrors.SysUserInvalidPasswordNew}: Nhập lại mật khẩu mới không đúng, vui lòng nhập lại!");

        var user = await db.SysUserAccounts.FirstOrDefaultAsync(u => u.UserCode == uc && u.FlagActive == "1");
        if (user == null)
            return (false, $"Mã người dùng '{uc}' không có trong hệ thống!");

        if (!VerifyPassword(oldPassword, user.UserPasswordHash))
            return (false, $"{TurboBErrors.SysUserInvalidPasswordOld}: Mật khẩu cũ không đúng!");

        user.UserPasswordHash = HashPassword(newPassword);
        user.LogLUDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        user.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, "Thay đổi mật khẩu thành công!");
    }

    // ===== 3. Sys_Access / GetFunction =====
    public async Task<List<SysObject>> GetSysObjectsAsync(string? objectType = null, string? flagActive = "1")
    {
        var query = db.SysObjects.AsQueryable();
        if (!string.IsNullOrWhiteSpace(objectType))
        {
            var t = objectType.Trim().ToUpperInvariant();
            query = query.Where(o => o.ObjectType == t);
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
        {
            var f = flagActive.Trim();
            query = query.Where(o => o.FlagActive == f);
        }
        return await query.OrderBy(o => o.ObjectType).ThenBy(o => o.ObjectCode).AsNoTracking().ToListAsync();
    }

    public async Task<(bool ok, string msg, SysObject? obj)> CreateSysObjectAsync(SysObject obj, string actor = "admin")
    {
        var code = (obj.ObjectCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code)) return (false, "ObjectCode không được trống.", null);
        if (await db.SysObjects.AnyAsync(o => o.ObjectCode == code))
            return (false, $"ObjectCode '{code}' đã tồn tại.", null);

        obj.ObjectCode = code;
        obj.ObjectName = string.IsNullOrWhiteSpace(obj.ObjectName) ? code : obj.ObjectName.Trim();
        obj.ObjectType = string.IsNullOrWhiteSpace(obj.ObjectType) ? "FUNC" : obj.ObjectType.Trim().ToUpperInvariant();
        obj.FlagActive = string.IsNullOrWhiteSpace(obj.FlagActive) ? "1" : obj.FlagActive.Trim();
        obj.FlagExecModal = string.IsNullOrWhiteSpace(obj.FlagExecModal) ? "0" : obj.FlagExecModal.Trim();
        obj.LogLUDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        obj.LogLUBy = actor;
        db.SysObjects.Add(obj);
        await db.SaveChangesAsync();
        return (true, "Đã thêm Sys_Object.", obj);
    }

    public async Task<(List<SysObject> funcs, List<string> selectedFuncCodes)> GetFunctionsForMenuAsync(string? menuCode)
    {
        var funcs = await GetSysObjectsAsync("FUNC", "1");
        if (string.IsNullOrWhiteSpace(menuCode))
            return (funcs, new List<string>());

        var mc = menuCode.Trim();
        var selected = await db.SysMenuFunctions
            .Where(x => x.MenuCode == mc)
            .Select(x => x.FunctionCode)
            .ToListAsync();
        return (funcs, selected);
    }

    public async Task<(bool ok, string msg)> SaveFuncObjectInMenuAsync(string menuCode, List<string> lstFuncCode, string actor = "admin")
    {
        var mc = (menuCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(mc))
            return (false, "Mã menu trống!");

        var cleanFuncs = (lstFuncCode ?? new List<string>())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var oldLinks = await db.SysMenuFunctions.Where(x => x.MenuCode == mc).ToListAsync();
        db.SysMenuFunctions.RemoveRange(oldLinks);

        var now = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        foreach (var fc in cleanFuncs)
        {
            db.SysMenuFunctions.Add(new SysMenuFunction
            {
                MenuCode = mc,
                FunctionCode = fc,
                LogLUDTimeUTC = now,
                LogLUBy = actor
            });
        }
        await db.SaveChangesAsync();

        // Đồng bộ Sys_Access cho các nhóm đang được gán MenuCode này (Sys_AccessController.cs:291-442)
        var groupsWithMenu = await db.SysAccesses
            .Where(a => a.ObjectCode == mc)
            .Select(a => a.GroupCode)
            .Distinct()
            .ToListAsync();

        foreach (var gc in groupsWithMenu)
        {
            var groupMenus = await (
                from a in db.SysAccesses.AsNoTracking()
                join o in db.SysObjects.AsNoTracking() on a.ObjectCode equals o.ObjectCode
                where a.GroupCode == gc && o.ObjectType == "MENU"
                select a.ObjectCode).ToListAsync();

            var resolvedFuncs = await db.SysMenuFunctions.AsNoTracking()
                .Where(m => groupMenus.Contains(m.MenuCode))
                .Select(m => m.FunctionCode)
                .ToListAsync();

            var existingNonFuncs = await (
                from a in db.SysAccesses.AsNoTracking()
                join o in db.SysObjects.AsNoTracking() on a.ObjectCode equals o.ObjectCode
                where a.GroupCode == gc && o.ObjectType != "FUNC"
                select a.ObjectCode).ToListAsync();

            var merged = existingNonFuncs.Concat(resolvedFuncs).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var curAccess = await db.SysAccesses.Where(a => a.GroupCode == gc).ToListAsync();
            db.SysAccesses.RemoveRange(curAccess);
            foreach (var oc in merged)
            {
                db.SysAccesses.Add(new SysAccess { GroupCode = gc, ObjectCode = oc, LogLUDTimeUTC = now, LogLUBy = actor });
            }
        }
        await db.SaveChangesAsync();

        return (true, cleanFuncs.Count == 0 ? "Xóa FUNC khỏi Menu thành công!" : "Gán FUNC vào Menu thành công!");
    }

    // ===== 4 & 5. Sys_Group / GetSysObject & GetSysUser =====
    public async Task<List<SysGroup>> GetSysGroupsAsync(string? flagActive = null)
    {
        var query = db.SysGroups.AsQueryable();
        if (!string.IsNullOrWhiteSpace(flagActive))
        {
            var f = flagActive.Trim();
            query = query.Where(g => g.FlagActive == f);
        }
        return await query.OrderBy(g => g.GroupCode).AsNoTracking().ToListAsync();
    }

    public async Task<(bool ok, string msg, SysGroup? grp)> CreateSysGroupAsync(SysGroup grp, string actor = "admin")
    {
        var gc = (grp.GroupCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(gc))
            return (false, $"{TurboBWave3Errors.SysGroupInvalidCode}: Mã nhóm người dùng trống!", null);
        if (string.IsNullOrWhiteSpace(grp.GroupName))
            return (false, $"{TurboBWave3Errors.SysGroupInvalidName}: Tên nhóm người dùng không được trống!", null);
        if (await db.SysGroups.AnyAsync(g => g.GroupCode == gc))
            return (false, $"{TurboBWave3Errors.SysGroupExist}: GroupCode '{gc}' đã tồn tại.", null);

        grp.GroupCode = gc;
        grp.GroupName = grp.GroupName.Trim();
        grp.FlagActive = string.IsNullOrWhiteSpace(grp.FlagActive) ? "1" : grp.FlagActive.Trim();
        grp.LogLUDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        grp.LogLUBy = actor;
        db.SysGroups.Add(grp);
        await db.SaveChangesAsync();
        return (true, "Đã tạo nhóm người dùng.", grp);
    }

    public async Task<(bool ok, string msg, SysGroup? grp)> UpdateSysGroupAsync(string groupCode, SysGroupPatch p, string actor = "admin")
    {
        var gc = (groupCode ?? "").Trim();
        var grp = await db.SysGroups.FirstOrDefaultAsync(g => g.GroupCode == gc);
        if (grp == null) return (false, $"{TurboBWave3Errors.SysGroupNotFound}: Không tìm thấy nhóm '{gc}'.", null);

        if (p.GroupName != null)
        {
            if (string.IsNullOrWhiteSpace(p.GroupName))
                return (false, $"{TurboBWave3Errors.SysGroupUpdateInvalidName}: Tên nhóm người dùng không được trống!", null);
            grp.GroupName = p.GroupName.Trim();
        }
        if (p.FlagActive != null) grp.FlagActive = p.FlagActive.Trim();
        if (p.MST != null) grp.MST = p.MST.Trim();
        grp.LogLUDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        grp.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, "Đã cập nhật nhóm người dùng.", grp);
    }

    public async Task<(List<SysObject> objects, List<string> selectedObjectCodes)> GetSysObjectsForGroupAsync(string? groupCode)
    {
        var objs = (await GetSysObjectsAsync(null, "1"))
            .Where(o => !string.Equals(o.ObjectType, "FUNC", StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (string.IsNullOrWhiteSpace(groupCode))
            return (objs, new List<string>());

        var gc = groupCode.Trim();
        var selected = await db.SysAccesses
            .Where(a => a.GroupCode == gc)
            .Select(a => a.ObjectCode)
            .ToListAsync();
        return (objs, selected);
    }

    public async Task<(bool ok, string msg)> SaveObjectInGroupAsync(string groupCode, List<string> objectCodes, string actor = "admin")
    {
        var gc = (groupCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(gc))
            return (false, "Mã nhóm người dùng trống!");

        if (!await db.SysGroups.AnyAsync(g => g.GroupCode == gc))
            return (false, $"Nhóm người dùng '{gc}' không tồn tại trong hệ thống!");

        var cleanCodes = (objectCodes ?? new List<string>())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        // Nếu có MENU được chọn, tự resolve các FUNC gắn với MENU đó (Sys_GroupController.cs:811-845)
        var selectedObjs = await db.SysObjects.AsNoTracking()
            .Where(o => cleanCodes.Contains(o.ObjectCode))
            .ToListAsync();
        var menuCodes = selectedObjs
            .Where(o => string.Equals(o.ObjectType, "MENU", StringComparison.OrdinalIgnoreCase))
            .Select(o => o.ObjectCode)
            .ToList();

        var resolvedFromMenus = menuCodes.Count == 0
            ? new List<string>()
            : await db.SysMenuFunctions.AsNoTracking()
                .Where(m => menuCodes.Contains(m.MenuCode))
                .Select(m => m.FunctionCode)
                .ToListAsync();

        var finalCodes = cleanCodes
            .Concat(resolvedFromMenus)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var oldAccess = await db.SysAccesses.Where(a => a.GroupCode == gc).ToListAsync();
        db.SysAccesses.RemoveRange(oldAccess);

        var now = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        foreach (var oc in finalCodes)
        {
            db.SysAccesses.Add(new SysAccess
            {
                GroupCode = gc,
                ObjectCode = oc,
                LogLUDTimeUTC = now,
                LogLUBy = actor
            });
        }
        await db.SaveChangesAsync();

        return (true, finalCodes.Count == 0 ? "Xóa module khỏi nhóm thành công!" : "Gán module vào nhóm người dùng thành công!");
    }

    public async Task<(List<SysUserAccount> users, List<string> selectedUserCodes)> GetSysUsersForGroupAsync(string? groupCode)
    {
        var users = await GetSysUsersAsync("1");
        if (string.IsNullOrWhiteSpace(groupCode))
            return (users, new List<string>());

        var gc = groupCode.Trim();
        var selected = await db.SysUserInGroups
            .Where(x => x.GroupCode == gc)
            .Select(x => x.UserCode)
            .ToListAsync();
        return (users, selected);
    }

    public async Task<(bool ok, string msg)> SaveUserInGroupAsync(string groupCode, List<string> userCodes, string actor = "admin")
    {
        var gc = (groupCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(gc))
            return (false, "Mã nhóm người dùng trống!");

        if (!await db.SysGroups.AnyAsync(g => g.GroupCode == gc))
            return (false, $"Nhóm người dùng '{gc}' không tồn tại trong hệ thống!");

        var cleanUsers = (userCodes ?? new List<string>())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var oldRows = await db.SysUserInGroups.Where(x => x.GroupCode == gc).ToListAsync();
        db.SysUserInGroups.RemoveRange(oldRows);

        var now = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        foreach (var uc in cleanUsers)
        {
            db.SysUserInGroups.Add(new SysUserInGroup
            {
                GroupCode = gc,
                UserCode = uc,
                LogLUDTimeUTC = now,
                LogLUBy = actor
            });
        }
        await db.SaveChangesAsync();

        return (true, cleanUsers.Count == 0 ? "Xóa người dùng khỏi nhóm thành công!" : "Gán người dùng vào nhóm thành công!");
    }

    // ===== 6 & 7. Mst_District (ReportServer & InSolution) =====
    public async Task<List<MstDistrict>> LoadMstDistrictAsync(string? provinceCode, bool inSolution = false, bool requireProvince = true)
    {
        if (requireProvince && string.IsNullOrWhiteSpace(provinceCode))
            return new List<MstDistrict>();

        var scopeTarget = inSolution ? "INSOLUTION" : "RPTSV";
        var query = db.MstDistricts.Where(d => d.FlagActive == "1" && (d.Scope == "BOTH" || d.Scope == scopeTarget));
        if (!string.IsNullOrWhiteSpace(provinceCode))
        {
            var pc = provinceCode.Trim();
            query = query.Where(d => d.ProvinceCode == pc);
        }
        return await query.OrderBy(d => d.DistrictCode).AsNoTracking().ToListAsync();
    }

    public async Task<(bool ok, string msg, MstDistrict? item)> CreateMstDistrictAsync(MstDistrict item, string actor = "admin")
    {
        var dc = (item.DistrictCode ?? "").Trim();
        var pc = (item.ProvinceCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(dc) || string.IsNullOrWhiteSpace(pc))
            return (false, $"{TurboBWave3Errors.MstDistrictInvalidCode}: ProvinceCode và DistrictCode không được trống.", null);
        if (string.IsNullOrWhiteSpace(item.DistrictName))
            return (false, $"{TurboBWave3Errors.MstDistrictInvalidName}: DistrictName không được trống.", null);
        if (await db.MstDistricts.AnyAsync(d => d.DistrictCode == dc))
            return (false, $"{TurboBWave3Errors.MstDistrictExist}: DistrictCode '{dc}' đã tồn tại.", null);

        item.DistrictCode = dc;
        item.ProvinceCode = pc;
        item.DistrictName = item.DistrictName.Trim();
        item.FlagActive = string.IsNullOrWhiteSpace(item.FlagActive) ? "1" : item.FlagActive.Trim();
        item.Scope = string.IsNullOrWhiteSpace(item.Scope) ? "BOTH" : item.Scope.Trim().ToUpperInvariant();
        item.LogLUDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        item.LogLUBy = actor;
        db.MstDistricts.Add(item);
        await db.SaveChangesAsync();
        return (true, "Đã thêm danh mục quận/huyện/xã.", item);
    }

    public async Task<(bool ok, string msg, MstDistrict? item)> UpdateMstDistrictAsync(string districtCode, MstDistrictPatch p, string actor = "admin")
    {
        var dc = (districtCode ?? "").Trim();
        var item = await db.MstDistricts.FirstOrDefaultAsync(d => d.DistrictCode == dc);
        if (item == null) return (false, $"{TurboBWave3Errors.MstDistrictNotFound}: Không tìm thấy DistrictCode '{dc}'.", null);

        if (p.ProvinceCode != null) item.ProvinceCode = p.ProvinceCode.Trim();
        if (p.DistrictName != null)
        {
            if (string.IsNullOrWhiteSpace(p.DistrictName))
                return (false, $"{TurboBWave3Errors.MstDistrictUpdateInvalidName}: DistrictName không được trống.", null);
            item.DistrictName = p.DistrictName.Trim();
        }
        if (p.FlagActive != null) item.FlagActive = p.FlagActive.Trim();
        if (p.Scope != null) item.Scope = p.Scope.Trim().ToUpperInvariant();
        item.LogLUDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        item.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, "Đã cập nhật danh mục quận/huyện.", item);
    }

    // ===== 8 & 9. Mst_GovTaxID (ReportServer & InSolution) =====
    public async Task<List<MstGovTaxId>> LoadMstGovTaxIdAsync(string? provinceCode, string? districtCode, bool inSolution = false, bool requireDistrict = true)
    {
        // LoadDataController.cs:97 & BaseController.cs:5530: nếu districtcode rỗng trả danh sách rỗng
        if (requireDistrict && string.IsNullOrWhiteSpace(districtCode))
            return new List<MstGovTaxId>();

        var scopeTarget = inSolution ? "INSOLUTION" : "RPTSV";
        var query = db.MstGovTaxIds.Where(g => g.FlagActive == "1" && (g.Scope == "BOTH" || g.Scope == scopeTarget));
        if (!string.IsNullOrWhiteSpace(provinceCode))
        {
            var pc = provinceCode.Trim();
            query = query.Where(g => g.ProvinceCode == pc);
        }

        var list = await query.OrderBy(g => g.GovTaxID).AsNoTracking().ToListAsync();
        if (!inSolution) return list;

        // BaseController.cs:5600-5616: Distinct theo GovTaxID
        var distinct = new List<MstGovTaxId>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in list)
        {
            if (seen.Add(item.GovTaxID))
                distinct.Add(item);
        }
        return distinct;
    }

    public async Task<(bool ok, string msg, MstGovTaxId? item)> CreateMstGovTaxIdAsync(MstGovTaxId item, string actor = "admin")
    {
        var id = (item.GovTaxID ?? "").Trim();
        var pc = (item.ProvinceCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(pc))
            return (false, $"{TurboBWave3Errors.MstGovTaxIdInvalidCode}: GovTaxID và ProvinceCode không được trống.", null);
        if (string.IsNullOrWhiteSpace(item.GovTaxName))
            return (false, $"{TurboBWave3Errors.MstGovTaxIdInvalidName}: GovTaxName không được trống.", null);
        if (await db.MstGovTaxIds.AnyAsync(g => g.GovTaxID == id))
            return (false, $"{TurboBWave3Errors.MstGovTaxIdExist}: GovTaxID '{id}' đã tồn tại.", null);

        item.GovTaxID = id;
        item.ProvinceCode = pc;
        item.DistrictCode = item.DistrictCode?.Trim();
        item.GovTaxName = item.GovTaxName.Trim();
        item.FlagActive = string.IsNullOrWhiteSpace(item.FlagActive) ? "1" : item.FlagActive.Trim();
        item.Scope = string.IsNullOrWhiteSpace(item.Scope) ? "BOTH" : item.Scope.Trim().ToUpperInvariant();
        item.LogLUDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        item.LogLUBy = actor;
        db.MstGovTaxIds.Add(item);
        await db.SaveChangesAsync();
        return (true, "Đã thêm Cơ quan thuế (Mst_GovTaxID).", item);
    }

    public async Task<(bool ok, string msg, MstGovTaxId? item)> UpdateMstGovTaxIdAsync(string govTaxId, MstGovTaxIdPatch p, string actor = "admin")
    {
        var id = (govTaxId ?? "").Trim();
        var item = await db.MstGovTaxIds.FirstOrDefaultAsync(g => g.GovTaxID == id);
        if (item == null) return (false, $"{TurboBWave3Errors.MstGovTaxIdNotFound}: Không tìm thấy GovTaxID '{id}'.", null);

        if (p.GovTaxName != null)
        {
            if (string.IsNullOrWhiteSpace(p.GovTaxName))
                return (false, $"{TurboBWave3Errors.MstGovTaxIdUpdateInvalidName}: GovTaxName không được trống.", null);
            item.GovTaxName = p.GovTaxName.Trim();
        }
        if (p.NetworkID != null) item.NetworkID = p.NetworkID.Trim();
        if (p.GovTaxIDParent != null) item.GovTaxIDParent = p.GovTaxIDParent.Trim();
        if (p.GovTaxIDBUCode != null) item.GovTaxIDBUCode = p.GovTaxIDBUCode.Trim();
        if (p.GovTaxIDBUPattern != null) item.GovTaxIDBUPattern = p.GovTaxIDBUPattern.Trim();
        if (p.ProvinceCode != null) item.ProvinceCode = p.ProvinceCode.Trim();
        if (p.DistrictCode != null) item.DistrictCode = p.DistrictCode.Trim();
        if (p.GovTaxIDLevel != null) item.GovTaxIDLevel = p.GovTaxIDLevel.Trim();
        if (p.Level != null) item.Level = p.Level.Trim();
        if (p.Address != null) item.Address = p.Address.Trim();
        if (p.ContactEmail != null) item.ContactEmail = p.ContactEmail.Trim();
        if (p.ContactPhone != null) item.ContactPhone = p.ContactPhone.Trim();
        if (p.FlagActive != null) item.FlagActive = p.FlagActive.Trim();
        if (p.Scope != null) item.Scope = p.Scope.Trim().ToUpperInvariant();
        item.LogLUDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        item.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, "Đã cập nhật Cơ quan thuế.", item);
    }

    // ===== 10. RptSv_Rpt_InvoiceSummary_01 =====
    public async Task<(bool ok, string msg, List<RptSvInvoiceSummary01> rows)> GetRptInvoiceSummary01Async(string? fromdate, string? todate, string? mst = null)
    {
        var f = fromdate?.Trim();
        var t = todate?.Trim();
        if (!string.IsNullOrWhiteSpace(f) && !string.IsNullOrWhiteSpace(t) && string.CompareOrdinal(f, t) > 0)
            return (false, "Ngày đến phải lớn hơn hoặc trùng với ngày từ!", new());

        var query = db.RptSvInvoiceSummary01s.AsQueryable();
        if (!string.IsNullOrWhiteSpace(f))
            query = query.Where(x => string.Compare(x.Month, f) >= 0);
        if (!string.IsNullOrWhiteSpace(t))
            query = query.Where(x => string.Compare(x.Month, t) <= 0);
        if (!string.IsNullOrWhiteSpace(mst))
        {
            var m = mst.Trim();
            query = query.Where(x => x.MST == m);
        }
        var rows = await query.OrderBy(x => x.Month).ThenBy(x => x.FormNo).ThenBy(x => x.Sign).AsNoTracking().ToListAsync();
        return (true, "OK", rows);
    }

    public async Task<(bool ok, string msg, RptSvInvoiceSummary01? row)> CreateRptInvoiceSummary01Async(RptSvInvoiceSummary01 row, string actor = "admin")
    {
        if (string.IsNullOrWhiteSpace(row.Month))
            return (false, $"{TurboBErrors.RptSummaryInvalidMonth}: Tháng/Ngày báo cáo không được trống.", null);
        if (string.IsNullOrWhiteSpace(row.MST))
            return (false, $"{TurboBErrors.RptSummaryInvalidMst}: Mã số thuế không được trống.", null);
        if (string.IsNullOrWhiteSpace(row.FormNo))
            return (false, $"{TurboBErrors.RptSummaryInvalidFormNo}: Mẫu số hóa đơn không được trống.", null);
        if (string.IsNullOrWhiteSpace(row.Sign))
            return (false, $"{TurboBErrors.RptSummaryInvalidSign}: Ký hiệu hóa đơn không được trống.", null);

        row.Month = row.Month.Trim();
        row.MST = row.MST.Trim();
        row.FormNo = row.FormNo.Trim();
        row.Sign = row.Sign.Trim();
        row.InvoiceType = string.IsNullOrWhiteSpace(row.InvoiceType) ? "01GTKT" : row.InvoiceType.Trim();
        if (await db.RptSvInvoiceSummary01s.AnyAsync(x => x.Month == row.Month && x.MST == row.MST && x.FormNo == row.FormNo && x.Sign == row.Sign))
            return (false, $"{TurboBErrors.RptSummaryMonthExist}: Đã tồn tại báo cáo kỳ '{row.Month}' cho MST '{row.MST}' ({row.FormNo}/{row.Sign}).", null);

        if (row.TotalIssued <= 0 && row.EndInvoiceNo >= row.StartInvoiceNo && row.EndInvoiceNo > 0)
            row.TotalIssued = row.EndInvoiceNo - row.StartInvoiceNo + 1;
        row.LogLUDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        row.LogLUBy = actor;
        db.RptSvInvoiceSummary01s.Add(row);
        await db.SaveChangesAsync();
        return (true, "Đã thêm dòng báo cáo sử dụng hóa đơn.", row);
    }

    public async Task<(bool ok, string msg, RptSvInvoiceSummary01? row)> UpdateRptInvoiceSummary01Async(int id, RptSummary01Patch p, string actor = "admin")
    {
        var row = await db.RptSvInvoiceSummary01s.FirstOrDefaultAsync(x => x.Id == id);
        if (row == null) return (false, $"{TurboBErrors.RptSummaryMonthNotFound}: Không tìm thấy bản ghi báo cáo #{id}.", null);

        if (p.Month != null) row.Month = p.Month.Trim();
        if (p.MST != null) row.MST = p.MST.Trim();
        if (p.FormNo != null) row.FormNo = p.FormNo.Trim();
        if (p.Sign != null) row.Sign = p.Sign.Trim();
        if (p.InvoiceType != null) row.InvoiceType = p.InvoiceType.Trim();
        if (p.NNTFullName != null) row.NNTFullName = p.NNTFullName.Trim();
        if (p.NNTAddress != null) row.NNTAddress = p.NNTAddress.Trim();
        if (p.StartInvoiceNo.HasValue) row.StartInvoiceNo = p.StartInvoiceNo.Value;
        if (p.EndInvoiceNo.HasValue) row.EndInvoiceNo = p.EndInvoiceNo.Value;
        if (p.TotalIssued.HasValue) row.TotalIssued = p.TotalIssued.Value;
        if (p.InvoiceNoFrom != null) row.InvoiceNoFrom = p.InvoiceNoFrom.Trim();
        if (p.InvoiceNoTo != null) row.InvoiceNoTo = p.InvoiceNoTo.Trim();
        if (p.InvoiceTotal.HasValue) row.InvoiceTotal = p.InvoiceTotal.Value;
        if (p.TotalUsed.HasValue) row.TotalUsed = p.TotalUsed.Value;
        if (p.TotalDel.HasValue) row.TotalDel = p.TotalDel.Value;
        if (p.ListInvoiceNoDel != null) row.ListInvoiceNoDel = p.ListInvoiceNoDel.Trim();
        row.LogLUDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        row.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, "Đã cập nhật báo cáo sử dụng hóa đơn.", row);
    }
}
