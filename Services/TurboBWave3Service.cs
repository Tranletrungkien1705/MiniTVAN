using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Models;

namespace MiniTVAN.Services;

public interface ITurboBWave3Service
{
    // 1. Dashboard/DashboardLicense
    Task<DashboardLicenseViewModel> GetDashboardLicenseAsync(string? mst = null);
    Task<List<InvoiceLicense>> GetInvoiceLicensesAsync(string? mst = null);
    Task<(bool ok, string msg, InvoiceLicense? item)> UpsertInvoiceLicenseAsync(InvoiceLicenseReq req, string actor = "admin");
    Task<(bool ok, string msg, InvoiceLicense? item)> UpdateInvoiceLicenseAsync(string mst, InvoiceLicensePatch patch, string actor = "admin");

    // 2. Mst_Province
    Task<(List<MstProvince> items, int total)> SearchProvincesAsync(string? provinceCode = null, string? provinceName = null, string? flagActive = null, int page = 1, int pageSize = 20);
    Task<MstProvince?> GetProvinceAsync(string provinceCode);
    Task<(bool ok, string msg, MstProvince? item)> CreateProvinceAsync(MstProvince item, string actor = "admin");
    Task<(bool ok, string msg, MstProvince? item)> UpdateProvinceAsync(string provinceCode, MstProvincePatch patch, string actor = "admin");
    Task<(bool ok, string msg)> DeleteProvinceAsync(string provinceCode);

    // 3. Mst_District (Management Index)
    Task<(List<MstDistrict> items, int total)> SearchDistrictsAsync(string? provinceCode = null, string? districtCode = null, string? districtName = null, string? flagActive = null, int page = 1, int pageSize = 20);
    Task<MstDistrict?> GetDistrictAsync(string districtCode);
    Task<(bool ok, string msg)> DeleteDistrictAsync(string districtCode);

    // 4. Mst_GovTaxID (Management Index)
    Task<(List<MstGovTaxId> items, int total)> SearchGovTaxIdsAsync(string? provinceCode = null, string? districtCode = null, string? govTaxId = null, string? govTaxName = null, string? flagActive = null, int page = 1, int pageSize = 20);
    Task<MstGovTaxId?> GetGovTaxIdAsync(string govTaxId);
    Task<(bool ok, string msg)> DeleteGovTaxIdAsync(string govTaxId);

    // 5. Mst_Dealer
    Task<(List<MstDealerListRow> items, int total)> SearchDealersAsync(string? dlcode = null, string? dlname = null, string? dlphoneno = null, string? dlemail = null, string? flagactive = null, int page = 1, int pageSize = 20);
    Task<MstDealer?> GetDealerAsync(string dlcode);
    Task<(bool ok, string msg, MstDealer? item)> CreateDealerAsync(MstDealer item, string actor = "admin");
    Task<(bool ok, string msg, MstDealer? item)> UpdateDealerAsync(string dlcode, MstDealerPatch patch, string actor = "admin");
    Task<(bool ok, string msg)> DeleteDealerAsync(string dlcode);

    // 6. Mst_Department
    Task<(List<MstDepartment> items, int total)> SearchDepartmentsAsync(string? mst = null, string? departmentCode = null, string? departmentName = null, string? flagActive = null, int page = 1, int pageSize = 20);
    Task<MstDepartment?> GetDepartmentAsync(string departmentCode);
    Task<(bool ok, string msg, MstDepartment? item)> CreateDepartmentAsync(MstDepartment item, string actor = "admin");
    Task<(bool ok, string msg, MstDepartment? item)> UpdateDepartmentAsync(string departmentCode, MstDepartmentPatch patch, string actor = "admin");
    Task<(bool ok, string msg)> DeleteDepartmentAsync(string departmentCode);

    // 7. Mst_Country
    Task<(List<MstCountry> items, int total)> SearchCountriesAsync(string? countryCode = null, string? countryName = null, string? flagActive = null, int page = 1, int pageSize = 20);
    Task<MstCountry?> GetCountryAsync(string countryCode);
    Task<(bool ok, string msg, MstCountry? item)> CreateCountryAsync(MstCountry item, string actor = "admin");
    Task<(bool ok, string msg, MstCountry? item)> UpdateCountryAsync(string countryCode, MstCountryPatch patch, string actor = "admin");
    Task<(bool ok, string msg)> DeleteCountryAsync(string countryCode);

    // 8. Mst_NNTType
    Task<(List<MstNntType> items, int total)> SearchNntTypesAsync(string? nntType = null, string? nntTypeName = null, string? flagActive = null, int page = 1, int pageSize = 20);
    Task<MstNntType?> GetNntTypeAsync(string nntType);
    Task<(bool ok, string msg, MstNntType? item)> CreateNntTypeAsync(MstNntType item, string actor = "admin");
    Task<(bool ok, string msg, MstNntType? item)> UpdateNntTypeAsync(string nntType, MstNntTypePatch patch, string actor = "admin");
    Task<(bool ok, string msg)> DeleteNntTypeAsync(string nntType);

    // 9. Mst_CustomerNNTType
    Task<(List<MstCustomerNntType> items, int total)> SearchCustomerNntTypesAsync(string? cusNntType = null, string? cusNntTypeName = null, string? flagActive = null, int page = 1, int pageSize = 20);
    Task<MstCustomerNntType?> GetCustomerNntTypeAsync(string cusNntType);
    Task<(bool ok, string msg, MstCustomerNntType? item)> CreateCustomerNntTypeAsync(MstCustomerNntType item, string actor = "admin");
    Task<(bool ok, string msg, MstCustomerNntType? item)> UpdateCustomerNntTypeAsync(string cusNntType, MstCustomerNntTypePatch patch, string actor = "admin");
    Task<(bool ok, string msg)> DeleteCustomerNntTypeAsync(string cusNntType);

    // 10. Sys_User/Index
    Task<(List<SysUserAccount> items, int total)> SearchSysUsersPagedAsync(string? userName = null, string? flagActive = null, int page = 1, int pageSize = 15);
    Task<(bool ok, string msg)> DeleteSysUserAsync(string userCode);

    // 11. Sys_Group/Index
    Task<(List<SysGroup> items, int total)> SearchSysGroupsPagedAsync(string? groupName = null, string? flagActive = null, int page = 1, int pageSize = 15);
    Task<SysGroup?> GetSysGroupAsync(string groupCode);
    Task<(bool ok, string msg)> DeleteSysGroupAsync(string groupCode);

    // 12. Sys_Modules
    Task<(List<SysModule> items, int total)> SearchSysModulesAsync(string? solutionCode = null, string? q = null, string? flagActive = null, int page = 1, int pageSize = 20);
    Task<SysModule?> GetSysModuleAsync(string moduleCode);
    Task<(bool ok, string msg, SysModule? item)> CreateSysModuleAsync(SysModule item, string actor = "admin");
    Task<(bool ok, string msg, SysModule? item)> UpdateSysModuleAsync(string moduleCode, SysModulePatch patch, string actor = "admin");
    Task<(bool ok, string msg, SysModule? item)> SetSysModuleActiveAsync(string moduleCode, string flagActive, string actor = "admin");
    Task<(bool ok, string msg)> DeleteSysModuleAsync(string moduleCode);
    Task<(List<SysObject> objects, List<string> selected)> GetObjectsForModuleAsync(string moduleCode);
    Task<(bool ok, string msg)> SaveObjectsInModuleAsync(string moduleCode, List<string> objectCodes, string actor = "admin");
}

public class TurboBWave3Service(AppDbContext db) : ITurboBWave3Service
{
    private static string NowStr() => DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
    private static string NormFlag(string? v, string fallback = "1")
    {
        if (string.IsNullOrWhiteSpace(v)) return fallback;
        var s = v.Trim().ToLowerInvariant();
        if (s is "1" or "true" or "on" or "yes") return "1";
        if (s is "0" or "false" or "off" or "no") return "0";
        return fallback;
    }

    // ===== 1. Dashboard/DashboardLicense =====
    public async Task<DashboardLicenseViewModel> GetDashboardLicenseAsync(string? mst = null)
    {
        var targetMst = string.IsNullOrWhiteSpace(mst)
            ? (await db.InvoiceLicenses.AsNoTracking().OrderBy(x => x.Id).Select(x => x.Mst).FirstOrDefaultAsync() ?? "0101243150")
            : mst.Trim();

        var lic = await db.InvoiceLicenses.AsNoTracking().FirstOrDefaultAsync(x => x.Mst == targetMst)
                  ?? new InvoiceLicense { Mst = targetMst, NetworkId = "NET01", FlagActive = "1" };

        var reports = await db.RptInvoiceForDashboards.AsNoTracking()
            .Where(x => x.MST == targetMst)
            .OrderBy(x => x.Id)
            .ToListAsync();

        var notIssued = Math.Max(0, lic.TotalQty - lic.TotalQtyIssued);
        var remain = Math.Max(0, lic.TotalQtyIssued - lic.TotalQtyUsed - lic.TotalQtyCancel);
        return new DashboardLicenseViewModel
        {
            MST = targetMst,
            License = lic,
            TotalQtyNotIssued = notIssued,
            TotalQtyRemain = remain,
            DashboardReports = reports
        };
    }

    public async Task<List<InvoiceLicense>> GetInvoiceLicensesAsync(string? mst = null)
    {
        var q = db.InvoiceLicenses.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(mst)) q = q.Where(x => x.Mst == mst.Trim());
        return await q.OrderBy(x => x.Id).ToListAsync();
    }

    public async Task<(bool ok, string msg, InvoiceLicense? item)> UpsertInvoiceLicenseAsync(InvoiceLicenseReq req, string actor = "admin")
    {
        var mst = (req.MST ?? "").Trim();
        if (string.IsNullOrWhiteSpace(mst))
            return (false, "MST không được để trống.", null);
        if ((req.TotalQty ?? 0) < 0 || (req.TotalQtyIssued ?? 0) < 0 || (req.TotalQtyUsed ?? 0) < 0 || (req.TotalQtyCancel ?? 0) < 0)
            return (false, "Số lượng hóa đơn không được âm.", null);

        var existing = await db.InvoiceLicenses.FirstOrDefaultAsync(x => x.Mst == mst);
        if (existing != null)
        {
            return await UpdateInvoiceLicenseAsync(mst, new InvoiceLicensePatch
            {
                NetworkID = req.NetworkID,
                TotalQty = req.TotalQty,
                TotalQtyIssued = req.TotalQtyIssued,
                TotalQtyUsed = req.TotalQtyUsed,
                TotalQtyCancel = req.TotalQtyCancel,
                FlagActive = req.FlagActive,
                Qty = req.Qty
            }, actor);
        }

        var entity = new InvoiceLicense
        {
            MST = mst,
            NetworkID = string.IsNullOrWhiteSpace(req.NetworkID) ? "NET01" : req.NetworkID.Trim(),
            TotalQty = req.TotalQty ?? 0,
            TotalQtyIssued = req.TotalQtyIssued ?? 0,
            TotalQtyUsed = req.TotalQtyUsed ?? 0,
            TotalQtyCancel = req.TotalQtyCancel ?? 0,
            QtyRemain = Math.Max(0, (req.TotalQtyIssued ?? 0) - (req.TotalQtyUsed ?? 0) - (req.TotalQtyCancel ?? 0)),
            FlagActive = NormFlag(req.FlagActive, "1"),
            Qty = req.Qty ?? req.TotalQty ?? 0,
            LogLUDTimeUTC = NowStr(),
            LogLUBy = actor
        };
        db.InvoiceLicenses.Add(entity);
        await db.SaveChangesAsync();
        return (true, "Lưu thống kê bản quyền hóa đơn thành công.", entity);
    }

    public async Task<(bool ok, string msg, InvoiceLicense? item)> UpdateInvoiceLicenseAsync(string mst, InvoiceLicensePatch patch, string actor = "admin")
    {
        var key = (mst ?? "").Trim();
        var entity = await db.InvoiceLicenses.FirstOrDefaultAsync(x => x.Mst == key);
        if (entity == null) return (false, $"Không tìm thấy bản quyền hóa đơn cho MST '{key}'.", null);

        if (patch.TotalQty < 0 || patch.TotalQtyIssued < 0 || patch.TotalQtyUsed < 0 || patch.TotalQtyCancel < 0)
            return (false, "Số lượng hóa đơn không được âm.", null);

        if (patch.NetworkID != null) entity.NetworkID = patch.NetworkID.Trim();
        if (patch.TotalQty.HasValue) entity.TotalQty = patch.TotalQty.Value;
        if (patch.TotalQtyIssued.HasValue) entity.TotalQtyIssued = patch.TotalQtyIssued.Value;
        if (patch.TotalQtyUsed.HasValue) entity.TotalQtyUsed = patch.TotalQtyUsed.Value;
        if (patch.TotalQtyCancel.HasValue) entity.TotalQtyCancel = patch.TotalQtyCancel.Value;
        if (patch.FlagActive != null) entity.FlagActive = NormFlag(patch.FlagActive, entity.FlagActive);
        if (patch.Qty.HasValue) entity.Qty = patch.Qty.Value;
        entity.QtyRemain = Math.Max(0, entity.TotalQtyIssued - entity.TotalQtyUsed - entity.TotalQtyCancel);
        entity.LogLUDTimeUTC = NowStr();
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, "Cập nhật bản quyền hóa đơn thành công.", entity);
    }

    // ===== 2. Mst_Province =====
    public async Task<(List<MstProvince> items, int total)> SearchProvincesAsync(
        string? provinceCode = null, string? provinceName = null, string? flagActive = null, int page = 1, int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);
        var q = db.MstProvinces.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(provinceCode)) q = q.Where(x => x.ProvinceCode == provinceCode.Trim());
        if (!string.IsNullOrWhiteSpace(provinceName)) q = q.Where(x => EF.Functions.Like(x.ProvinceName, $"%{provinceName.Trim()}%"));
        if (!string.IsNullOrWhiteSpace(flagActive)) q = q.Where(x => x.FlagActive == flagActive.Trim());
        var total = await q.CountAsync();
        var items = await q.OrderBy(x => x.ProvinceCode).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return (items, total);
    }

    public Task<MstProvince?> GetProvinceAsync(string provinceCode)
        => db.MstProvinces.AsNoTracking().FirstOrDefaultAsync(x => x.ProvinceCode == provinceCode.Trim());

    public async Task<(bool ok, string msg, MstProvince? item)> CreateProvinceAsync(MstProvince item, string actor = "admin")
    {
        var code = (item.ProvinceCode ?? "").Trim();
        var name = (item.ProvinceName ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code)) return (false, $"{TurboBWave3Errors.MstProvinceInvalidCode}: Mã tỉnh/thành phố không được trống.", null);
        if (string.IsNullOrWhiteSpace(name)) return (false, $"{TurboBWave3Errors.MstProvinceInvalidName}: Tên tỉnh/thành phố không được trống.", null);
        if (await db.MstProvinces.AnyAsync(x => x.ProvinceCode == code))
            return (false, $"{TurboBWave3Errors.MstProvinceExist}: Mã tỉnh/thành phố '{code}' đã tồn tại.", null);

        var entity = new MstProvince
        {
            ProvinceCode = code,
            ProvinceName = name,
            FlagActive = NormFlag(item.FlagActive, "1"),
            LogLUDTimeUTC = NowStr(),
            LogLUBy = actor
        };
        db.MstProvinces.Add(entity);
        await db.SaveChangesAsync();
        return (true, "Tạo mới tỉnh/thành phố thành công.", entity);
    }

    public async Task<(bool ok, string msg, MstProvince? item)> UpdateProvinceAsync(string provinceCode, MstProvincePatch patch, string actor = "admin")
    {
        var code = (provinceCode ?? "").Trim();
        var entity = await db.MstProvinces.FirstOrDefaultAsync(x => x.ProvinceCode == code);
        if (entity == null) return (false, $"{TurboBWave3Errors.MstProvinceNotFound}: Không tìm thấy tỉnh/thành phố '{code}'.", null);

        if (patch.ProvinceName != null)
        {
            var name = patch.ProvinceName.Trim();
            if (string.IsNullOrWhiteSpace(name))
                return (false, $"{TurboBWave3Errors.MstProvinceUpdateInvalidName}: Tên tỉnh/thành phố không được trống.", null);
            entity.ProvinceName = name;
        }
        if (patch.FlagActive != null) entity.FlagActive = NormFlag(patch.FlagActive, entity.FlagActive);
        entity.LogLUDTimeUTC = NowStr();
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, "Cập nhật tỉnh/thành phố thành công.", entity);
    }

    public async Task<(bool ok, string msg)> DeleteProvinceAsync(string provinceCode)
    {
        var code = (provinceCode ?? "").Trim();
        var entity = await db.MstProvinces.FirstOrDefaultAsync(x => x.ProvinceCode == code);
        if (entity == null) return (false, $"{TurboBWave3Errors.MstProvinceNotFound}: Không tìm thấy tỉnh/thành phố '{code}'.");
        db.MstProvinces.Remove(entity);
        await db.SaveChangesAsync();
        return (true, "Xóa tỉnh/thành phố thành công.");
    }

    // ===== 3. Mst_District (Management Index) =====
    public async Task<(List<MstDistrict> items, int total)> SearchDistrictsAsync(
        string? provinceCode = null, string? districtCode = null, string? districtName = null, string? flagActive = null, int page = 1, int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);
        var q = db.MstDistricts.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(provinceCode)) q = q.Where(x => x.ProvinceCode == provinceCode.Trim());
        if (!string.IsNullOrWhiteSpace(districtCode)) q = q.Where(x => x.DistrictCode == districtCode.Trim());
        if (!string.IsNullOrWhiteSpace(districtName)) q = q.Where(x => EF.Functions.Like(x.DistrictName, $"%{districtName.Trim()}%"));
        if (!string.IsNullOrWhiteSpace(flagActive)) q = q.Where(x => x.FlagActive == flagActive.Trim());
        var total = await q.CountAsync();
        var items = await q.OrderBy(x => x.ProvinceCode).ThenBy(x => x.DistrictCode).Skip((page - 1) * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        return (items, total);
    }

    public Task<MstDistrict?> GetDistrictAsync(string districtCode)
        => db.MstDistricts.AsNoTracking().FirstOrDefaultAsync(x => x.DistrictCode == districtCode.Trim());

    public async Task<(bool ok, string msg)> DeleteDistrictAsync(string districtCode)
    {
        var code = (districtCode ?? "").Trim();
        var entity = await db.MstDistricts.FirstOrDefaultAsync(x => x.DistrictCode == code);
        if (entity == null) return (false, $"{TurboBWave3Errors.MstDistrictNotFound}: Không tìm thấy quận/huyện '{code}'.");
        db.MstDistricts.Remove(entity);
        await db.SaveChangesAsync();
        return (true, "Xóa quận/huyện thành công.");
    }

    // ===== 4. Mst_GovTaxID (Management Index) =====
    public async Task<(List<MstGovTaxId> items, int total)> SearchGovTaxIdsAsync(
        string? provinceCode = null, string? districtCode = null, string? govTaxId = null, string? govTaxName = null, string? flagActive = null, int page = 1, int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);
        var q = db.MstGovTaxIds.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(provinceCode)) q = q.Where(x => x.ProvinceCode == provinceCode.Trim());
        if (!string.IsNullOrWhiteSpace(districtCode)) q = q.Where(x => x.DistrictCode == districtCode.Trim());
        if (!string.IsNullOrWhiteSpace(govTaxId)) q = q.Where(x => x.GovTaxID == govTaxId.Trim());
        if (!string.IsNullOrWhiteSpace(govTaxName)) q = q.Where(x => EF.Functions.Like(x.GovTaxName, $"%{govTaxName.Trim()}%"));
        if (!string.IsNullOrWhiteSpace(flagActive)) q = q.Where(x => x.FlagActive == flagActive.Trim());
        var total = await q.CountAsync();
        var items = await q.OrderBy(x => x.GovTaxID).Skip((page - 1) * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        return (items, total);
    }

    public Task<MstGovTaxId?> GetGovTaxIdAsync(string govTaxId)
        => db.MstGovTaxIds.AsNoTracking().FirstOrDefaultAsync(x => x.GovTaxID == govTaxId.Trim());

    public async Task<(bool ok, string msg)> DeleteGovTaxIdAsync(string govTaxId)
    {
        var code = (govTaxId ?? "").Trim();
        var entity = await db.MstGovTaxIds.FirstOrDefaultAsync(x => x.GovTaxID == code);
        if (entity == null) return (false, $"{TurboBWave3Errors.MstGovTaxIdNotFound}: Không tìm thấy cơ quan thuế '{code}'.");
        db.MstGovTaxIds.Remove(entity);
        await db.SaveChangesAsync();
        return (true, "Xóa cơ quan thuế thành công.");
    }

    // ===== 5. Mst_Dealer =====
    public async Task<(List<MstDealerListRow> items, int total)> SearchDealersAsync(
        string? dlcode = null, string? dlname = null, string? dlphoneno = null, string? dlemail = null, string? flagactive = null, int page = 1, int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);
        var q = db.MstDealers.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(dlcode)) q = q.Where(x => x.DLCode == dlcode.Trim());
        if (!string.IsNullOrWhiteSpace(dlname)) q = q.Where(x => EF.Functions.Like(x.DLName, $"%{dlname.Trim()}%"));
        if (!string.IsNullOrWhiteSpace(dlphoneno)) q = q.Where(x => x.DLPhoneNo != null && EF.Functions.Like(x.DLPhoneNo, $"%{dlphoneno.Trim()}%"));
        if (!string.IsNullOrWhiteSpace(dlemail)) q = q.Where(x => x.DLEmail != null && EF.Functions.Like(x.DLEmail, $"%{dlemail.Trim()}%"));
        if (!string.IsNullOrWhiteSpace(flagactive)) q = q.Where(x => x.FlagActive == flagactive.Trim());

        var total = await q.CountAsync();
        var list = await q.OrderBy(x => x.DLCode).Skip((page - 1) * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var provinces = await db.MstProvinces.AsNoTracking().ToDictionaryAsync(p => p.ProvinceCode, p => p.ProvinceName);
        var nntCounts = await db.Nnts.AsNoTracking()
            .Where(n => n.DlCode != null)
            .GroupBy(n => n.DlCode!)
            .Select(g => new { Code = g.Key, Cnt = g.Count() })
            .ToDictionaryAsync(x => x.Code, x => x.Cnt);

        var rows = list.Select(d => new MstDealerListRow
        {
            Dealer = d,
            ProvinceName = !string.IsNullOrWhiteSpace(d.ProvinceCode) && provinces.TryGetValue(d.ProvinceCode, out var pn) ? pn : d.ProvinceCode ?? "",
            CountMst = nntCounts.TryGetValue(d.DLCode, out var c) ? c : 0
        }).ToList();
        return (rows, total);
    }

    public Task<MstDealer?> GetDealerAsync(string dlcode)
        => db.MstDealers.AsNoTracking().FirstOrDefaultAsync(x => x.DLCode == dlcode.Trim());

    public async Task<(bool ok, string msg, MstDealer? item)> CreateDealerAsync(MstDealer item, string actor = "admin")
    {
        var code = (item.DLCode ?? "").Trim();
        var name = (item.DLName ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code)) return (false, $"{TurboBWave3Errors.MstDealerInvalidCode}: Mã đại lý không được trống.", null);
        if (string.IsNullOrWhiteSpace(name)) return (false, $"{TurboBWave3Errors.MstDealerInvalidName}: Tên đại lý không được trống.", null);
        if (await db.MstDealers.AnyAsync(x => x.DLCode == code))
            return (false, $"{TurboBWave3Errors.MstDealerExist}: Mã đại lý '{code}' đã tồn tại.", null);

        var entity = new MstDealer
        {
            DLCode = code,
            DLCodeParent = item.DLCodeParent?.Trim(),
            NetworkID = string.IsNullOrWhiteSpace(item.NetworkID) ? "NET01" : item.NetworkID.Trim(),
            DLBUCode = item.DLBUCode?.Trim(),
            DLBUPattern = item.DLBUPattern?.Trim(),
            DLLevel = item.DLLevel?.Trim(),
            ProvinceCode = item.ProvinceCode?.Trim(),
            DLName = name,
            DLType = item.DLType?.Trim(),
            DLAddress = item.DLAddress?.Trim(),
            DLPresentBy = item.DLPresentBy?.Trim(),
            DLGovIDNumber = item.DLGovIDNumber?.Trim(),
            DLEmail = item.DLEmail?.Trim(),
            DLPhoneNo = item.DLPhoneNo?.Trim(),
            FlagActive = NormFlag(item.FlagActive, "1"),
            LogLUDTimeUTC = NowStr(),
            LogLUBy = actor
        };
        db.MstDealers.Add(entity);
        await db.SaveChangesAsync();
        return (true, "Tạo mới đại lý thành công.", entity);
    }

    public async Task<(bool ok, string msg, MstDealer? item)> UpdateDealerAsync(string dlcode, MstDealerPatch patch, string actor = "admin")
    {
        var code = (dlcode ?? "").Trim();
        var entity = await db.MstDealers.FirstOrDefaultAsync(x => x.DLCode == code);
        if (entity == null) return (false, $"{TurboBWave3Errors.MstDealerNotFound}: Không tìm thấy đại lý '{code}'.", null);

        if (patch.DLName != null)
        {
            var name = patch.DLName.Trim();
            if (string.IsNullOrWhiteSpace(name))
                return (false, $"{TurboBWave3Errors.MstDealerUpdateInvalidName}: Tên đại lý không được trống.", null);
            entity.DLName = name;
        }
        if (patch.DLCodeParent != null) entity.DLCodeParent = patch.DLCodeParent.Trim();
        if (patch.NetworkID != null) entity.NetworkID = patch.NetworkID.Trim();
        if (patch.DLBUCode != null) entity.DLBUCode = patch.DLBUCode.Trim();
        if (patch.DLBUPattern != null) entity.DLBUPattern = patch.DLBUPattern.Trim();
        if (patch.DLLevel != null) entity.DLLevel = patch.DLLevel.Trim();
        if (patch.ProvinceCode != null) entity.ProvinceCode = patch.ProvinceCode.Trim();
        if (patch.DLType != null) entity.DLType = patch.DLType.Trim();
        if (patch.DLAddress != null) entity.DLAddress = patch.DLAddress.Trim();
        if (patch.DLPresentBy != null) entity.DLPresentBy = patch.DLPresentBy.Trim();
        if (patch.DLGovIDNumber != null) entity.DLGovIDNumber = patch.DLGovIDNumber.Trim();
        if (patch.DLEmail != null) entity.DLEmail = patch.DLEmail.Trim();
        if (patch.DLPhoneNo != null) entity.DLPhoneNo = patch.DLPhoneNo.Trim();
        if (patch.FlagActive != null) entity.FlagActive = NormFlag(patch.FlagActive, entity.FlagActive);
        entity.LogLUDTimeUTC = NowStr();
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, "Cập nhật đại lý thành công.", entity);
    }

    public async Task<(bool ok, string msg)> DeleteDealerAsync(string dlcode)
    {
        var code = (dlcode ?? "").Trim();
        var entity = await db.MstDealers.FirstOrDefaultAsync(x => x.DLCode == code);
        if (entity == null) return (false, $"{TurboBWave3Errors.MstDealerNotFound}: Không tìm thấy đại lý '{code}'.");
        db.MstDealers.Remove(entity);
        await db.SaveChangesAsync();
        return (true, "Xóa đại lý thành công.");
    }

    // ===== 6. Mst_Department =====
    public async Task<(List<MstDepartment> items, int total)> SearchDepartmentsAsync(
        string? mst = null, string? departmentCode = null, string? departmentName = null, string? flagActive = null, int page = 1, int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);
        var q = db.MstDepartments.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(mst)) q = q.Where(x => x.MST == mst.Trim());
        if (!string.IsNullOrWhiteSpace(departmentCode)) q = q.Where(x => x.DepartmentCode == departmentCode.Trim());
        if (!string.IsNullOrWhiteSpace(departmentName)) q = q.Where(x => EF.Functions.Like(x.DepartmentName, $"%{departmentName.Trim()}%"));
        if (!string.IsNullOrWhiteSpace(flagActive)) q = q.Where(x => x.FlagActive == flagActive.Trim());
        var total = await q.CountAsync();
        var items = await q.OrderBy(x => x.DepartmentCode).Skip((page - 1) * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        return (items, total);
    }

    public Task<MstDepartment?> GetDepartmentAsync(string departmentCode)
        => db.MstDepartments.AsNoTracking().FirstOrDefaultAsync(x => x.DepartmentCode == departmentCode.Trim());

    public async Task<(bool ok, string msg, MstDepartment? item)> CreateDepartmentAsync(MstDepartment item, string actor = "admin")
    {
        var code = (item.DepartmentCode ?? "").Trim();
        var name = (item.DepartmentName ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code)) return (false, $"{TurboBWave3Errors.MstDepartmentInvalidCode}: Mã bộ phận/phòng ban không được trống.", null);
        if (string.IsNullOrWhiteSpace(name)) return (false, $"{TurboBWave3Errors.MstDepartmentInvalidName}: Tên bộ phận/phòng ban không được trống.", null);
        if (await db.MstDepartments.AnyAsync(x => x.DepartmentCode == code))
            return (false, $"{TurboBWave3Errors.MstDepartmentExist}: Mã bộ phận/phòng ban '{code}' đã tồn tại.", null);

        var parent = string.IsNullOrWhiteSpace(item.DepartmentCodeParent) ? null : item.DepartmentCodeParent.Trim();
        var entity = new MstDepartment
        {
            DepartmentCode = code,
            NetworkID = string.IsNullOrWhiteSpace(item.NetworkID) ? "NET01" : item.NetworkID.Trim(),
            DepartmentCodeParent = parent,
            DepartmentBUCode = string.IsNullOrWhiteSpace(item.DepartmentBUCode) ? code : item.DepartmentBUCode.Trim(),
            DepartmentBUPattern = string.IsNullOrWhiteSpace(item.DepartmentBUPattern) ? (parent != null ? $"{parent}.{code}" : code) : item.DepartmentBUPattern.Trim(),
            DepartmentLevel = string.IsNullOrWhiteSpace(item.DepartmentLevel) ? (parent != null ? "2" : "1") : item.DepartmentLevel.Trim(),
            MST = item.MST?.Trim(),
            DepartmentName = name,
            FlagActive = NormFlag(item.FlagActive, "1"),
            LogLUDTimeUTC = NowStr(),
            LogLUBy = actor
        };
        db.MstDepartments.Add(entity);
        await db.SaveChangesAsync();
        return (true, "Tạo mới bộ phận/phòng ban thành công.", entity);
    }

    public async Task<(bool ok, string msg, MstDepartment? item)> UpdateDepartmentAsync(string departmentCode, MstDepartmentPatch patch, string actor = "admin")
    {
        var code = (departmentCode ?? "").Trim();
        var entity = await db.MstDepartments.FirstOrDefaultAsync(x => x.DepartmentCode == code);
        if (entity == null) return (false, $"{TurboBWave3Errors.MstDepartmentNotFound}: Không tìm thấy bộ phận/phòng ban '{code}'.", null);

        if (patch.DepartmentName != null)
        {
            var name = patch.DepartmentName.Trim();
            if (string.IsNullOrWhiteSpace(name))
                return (false, $"{TurboBWave3Errors.MstDepartmentInvalidName}: Tên bộ phận/phòng ban không được trống.", null);
            entity.DepartmentName = name;
        }
        if (patch.NetworkID != null) entity.NetworkID = patch.NetworkID.Trim();
        if (patch.DepartmentCodeParent != null) entity.DepartmentCodeParent = string.IsNullOrWhiteSpace(patch.DepartmentCodeParent) ? null : patch.DepartmentCodeParent.Trim();
        if (patch.DepartmentBUCode != null) entity.DepartmentBUCode = patch.DepartmentBUCode.Trim();
        if (patch.DepartmentBUPattern != null) entity.DepartmentBUPattern = patch.DepartmentBUPattern.Trim();
        if (patch.DepartmentLevel != null) entity.DepartmentLevel = patch.DepartmentLevel.Trim();
        if (patch.MST != null) entity.MST = patch.MST.Trim();
        if (patch.FlagActive != null) entity.FlagActive = NormFlag(patch.FlagActive, entity.FlagActive);
        entity.LogLUDTimeUTC = NowStr();
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, "Cập nhật bộ phận/phòng ban thành công.", entity);
    }

    public async Task<(bool ok, string msg)> DeleteDepartmentAsync(string departmentCode)
    {
        var code = (departmentCode ?? "").Trim();
        var entity = await db.MstDepartments.FirstOrDefaultAsync(x => x.DepartmentCode == code);
        if (entity == null) return (false, $"{TurboBWave3Errors.MstDepartmentNotFound}: Không tìm thấy bộ phận/phòng ban '{code}'.");
        db.MstDepartments.Remove(entity);
        await db.SaveChangesAsync();
        return (true, "Xóa bộ phận/phòng ban thành công.");
    }

    // ===== 7. Mst_Country =====
    public async Task<(List<MstCountry> items, int total)> SearchCountriesAsync(
        string? countryCode = null, string? countryName = null, string? flagActive = null, int page = 1, int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);
        var q = db.MstCountries.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(countryCode)) q = q.Where(x => x.CountryCode == countryCode.Trim());
        if (!string.IsNullOrWhiteSpace(countryName)) q = q.Where(x => EF.Functions.Like(x.CountryName, $"%{countryName.Trim()}%"));
        if (!string.IsNullOrWhiteSpace(flagActive)) q = q.Where(x => x.FlagActive == flagActive.Trim());
        var total = await q.CountAsync();
        var items = await q.OrderBy(x => x.CountryCode).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return (items, total);
    }

    public Task<MstCountry?> GetCountryAsync(string countryCode)
        => db.MstCountries.AsNoTracking().FirstOrDefaultAsync(x => x.CountryCode == countryCode.Trim());

    public async Task<(bool ok, string msg, MstCountry? item)> CreateCountryAsync(MstCountry item, string actor = "admin")
    {
        var code = (item.CountryCode ?? "").Trim();
        var name = (item.CountryName ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code)) return (false, $"{TurboBWave3Errors.MstCountryInvalidCode}: Mã quốc gia không được trống.", null);
        if (string.IsNullOrWhiteSpace(name)) return (false, $"{TurboBWave3Errors.MstCountryInvalidName}: Tên quốc gia không được trống.", null);
        if (await db.MstCountries.AnyAsync(x => x.CountryCode == code))
            return (false, $"{TurboBWave3Errors.MstCountryExist}: Mã quốc gia '{code}' đã tồn tại.", null);

        var entity = new MstCountry
        {
            CountryCode = code,
            CountryName = name,
            FlagActive = NormFlag(item.FlagActive, "1"),
            LogLUDTimeUTC = NowStr(),
            LogLUBy = actor
        };
        db.MstCountries.Add(entity);
        await db.SaveChangesAsync();
        return (true, "Tạo mới quốc gia thành công.", entity);
    }

    public async Task<(bool ok, string msg, MstCountry? item)> UpdateCountryAsync(string countryCode, MstCountryPatch patch, string actor = "admin")
    {
        var code = (countryCode ?? "").Trim();
        var entity = await db.MstCountries.FirstOrDefaultAsync(x => x.CountryCode == code);
        if (entity == null) return (false, $"{TurboBWave3Errors.MstCountryNotFound}: Không tìm thấy quốc gia '{code}'.", null);

        if (patch.CountryName != null)
        {
            var name = patch.CountryName.Trim();
            if (string.IsNullOrWhiteSpace(name))
                return (false, $"{TurboBWave3Errors.MstCountryUpdateInvalidName}: Tên quốc gia không được trống.", null);
            entity.CountryName = name;
        }
        if (patch.FlagActive != null) entity.FlagActive = NormFlag(patch.FlagActive, entity.FlagActive);
        entity.LogLUDTimeUTC = NowStr();
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, "Cập nhật quốc gia thành công.", entity);
    }

    public async Task<(bool ok, string msg)> DeleteCountryAsync(string countryCode)
    {
        var code = (countryCode ?? "").Trim();
        var entity = await db.MstCountries.FirstOrDefaultAsync(x => x.CountryCode == code);
        if (entity == null) return (false, $"{TurboBWave3Errors.MstCountryNotFound}: Không tìm thấy quốc gia '{code}'.");
        db.MstCountries.Remove(entity);
        await db.SaveChangesAsync();
        return (true, "Xóa quốc gia thành công.");
    }

    // ===== 8. Mst_NNTType =====
    public async Task<(List<MstNntType> items, int total)> SearchNntTypesAsync(
        string? nntType = null, string? nntTypeName = null, string? flagActive = null, int page = 1, int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);
        var q = db.MstNntTypes.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(nntType)) q = q.Where(x => x.NNTType == nntType.Trim());
        if (!string.IsNullOrWhiteSpace(nntTypeName)) q = q.Where(x => EF.Functions.Like(x.NNTTypeName, $"%{nntTypeName.Trim()}%"));
        if (!string.IsNullOrWhiteSpace(flagActive)) q = q.Where(x => x.FlagActive == flagActive.Trim());
        var total = await q.CountAsync();
        var items = await q.OrderBy(x => x.NNTType).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return (items, total);
    }

    public Task<MstNntType?> GetNntTypeAsync(string nntType)
        => db.MstNntTypes.AsNoTracking().FirstOrDefaultAsync(x => x.NNTType == nntType.Trim());

    public async Task<(bool ok, string msg, MstNntType? item)> CreateNntTypeAsync(MstNntType item, string actor = "admin")
    {
        var code = (item.NNTType ?? "").Trim();
        var name = (item.NNTTypeName ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code)) return (false, $"{TurboBWave3Errors.MstNntTypeInvalidCode}: Mã loại NNT không được trống.", null);
        if (string.IsNullOrWhiteSpace(name)) return (false, $"{TurboBWave3Errors.MstNntTypeInvalidName}: Tên loại NNT không được trống.", null);
        if (await db.MstNntTypes.AnyAsync(x => x.NNTType == code))
            return (false, $"{TurboBWave3Errors.MstNntTypeExist}: Loại NNT '{code}' đã tồn tại.", null);

        var entity = new MstNntType
        {
            NNTType = code,
            NNTTypeName = name,
            FlagActive = NormFlag(item.FlagActive, "1"),
            LogLUDTimeUTC = NowStr(),
            LogLUBy = actor
        };
        db.MstNntTypes.Add(entity);
        await db.SaveChangesAsync();
        return (true, "Tạo mới loại người nộp thuế thành công.", entity);
    }

    public async Task<(bool ok, string msg, MstNntType? item)> UpdateNntTypeAsync(string nntType, MstNntTypePatch patch, string actor = "admin")
    {
        var code = (nntType ?? "").Trim();
        var entity = await db.MstNntTypes.FirstOrDefaultAsync(x => x.NNTType == code);
        if (entity == null) return (false, $"{TurboBWave3Errors.MstNntTypeNotFound}: Không tìm thấy loại NNT '{code}'.", null);

        if (patch.NNTTypeName != null)
        {
            var name = patch.NNTTypeName.Trim();
            if (string.IsNullOrWhiteSpace(name))
                return (false, $"{TurboBWave3Errors.MstNntTypeUpdateInvalidName}: Tên loại NNT không được trống.", null);
            entity.NNTTypeName = name;
        }
        if (patch.FlagActive != null) entity.FlagActive = NormFlag(patch.FlagActive, entity.FlagActive);
        entity.LogLUDTimeUTC = NowStr();
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, "Cập nhật loại người nộp thuế thành công.", entity);
    }

    public async Task<(bool ok, string msg)> DeleteNntTypeAsync(string nntType)
    {
        var code = (nntType ?? "").Trim();
        var entity = await db.MstNntTypes.FirstOrDefaultAsync(x => x.NNTType == code);
        if (entity == null) return (false, $"{TurboBWave3Errors.MstNntTypeNotFound}: Không tìm thấy loại NNT '{code}'.");
        db.MstNntTypes.Remove(entity);
        await db.SaveChangesAsync();
        return (true, "Xóa loại người nộp thuế thành công.");
    }

    // ===== 9. Mst_CustomerNNTType =====
    public async Task<(List<MstCustomerNntType> items, int total)> SearchCustomerNntTypesAsync(
        string? cusNntType = null, string? cusNntTypeName = null, string? flagActive = null, int page = 1, int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);
        var q = db.MstCustomerNntTypes.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(cusNntType)) q = q.Where(x => x.CustomerNNTType == cusNntType.Trim());
        if (!string.IsNullOrWhiteSpace(cusNntTypeName)) q = q.Where(x => EF.Functions.Like(x.CustomerNNTTypeName, $"%{cusNntTypeName.Trim()}%"));
        if (!string.IsNullOrWhiteSpace(flagActive)) q = q.Where(x => x.FlagActive == flagActive.Trim());
        var total = await q.CountAsync();
        var items = await q.OrderBy(x => x.CustomerNNTType).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return (items, total);
    }

    public Task<MstCustomerNntType?> GetCustomerNntTypeAsync(string cusNntType)
        => db.MstCustomerNntTypes.AsNoTracking().FirstOrDefaultAsync(x => x.CustomerNNTType == cusNntType.Trim());

    public async Task<(bool ok, string msg, MstCustomerNntType? item)> CreateCustomerNntTypeAsync(MstCustomerNntType item, string actor = "admin")
    {
        var code = (item.CustomerNNTType ?? "").Trim();
        var name = (item.CustomerNNTTypeName ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code)) return (false, $"{TurboBWave3Errors.MstCustomerNntTypeInvalidCode}: Mã loại khách hàng không được trống.", null);
        if (string.IsNullOrWhiteSpace(name)) return (false, $"{TurboBWave3Errors.MstCustomerNntTypeInvalidName}: Tên loại khách hàng không được trống.", null);
        if (await db.MstCustomerNntTypes.AnyAsync(x => x.CustomerNNTType == code))
            return (false, $"{TurboBWave3Errors.MstCustomerNntTypeExist}: Loại khách hàng '{code}' đã tồn tại.", null);

        var entity = new MstCustomerNntType
        {
            CustomerNNTType = code,
            NetworkID = string.IsNullOrWhiteSpace(item.NetworkID) ? "NET01" : item.NetworkID.Trim(),
            CustomerNNTTypeName = name,
            Remark = item.Remark?.Trim(),
            FlagActive = NormFlag(item.FlagActive, "1"),
            LogLUDTimeUTC = NowStr(),
            LogLUBy = actor
        };
        db.MstCustomerNntTypes.Add(entity);
        await db.SaveChangesAsync();
        return (true, "Tạo mới loại khách hàng thành công.", entity);
    }

    public async Task<(bool ok, string msg, MstCustomerNntType? item)> UpdateCustomerNntTypeAsync(string cusNntType, MstCustomerNntTypePatch patch, string actor = "admin")
    {
        var code = (cusNntType ?? "").Trim();
        var entity = await db.MstCustomerNntTypes.FirstOrDefaultAsync(x => x.CustomerNNTType == code);
        if (entity == null) return (false, $"{TurboBWave3Errors.MstCustomerNntTypeNotFound}: Không tìm thấy loại khách hàng '{code}'.", null);

        if (patch.CustomerNNTTypeName != null)
        {
            var name = patch.CustomerNNTTypeName.Trim();
            if (string.IsNullOrWhiteSpace(name))
                return (false, $"{TurboBWave3Errors.MstCustomerNntTypeUpdateInvalidName}: Tên loại khách hàng không được trống.", null);
            entity.CustomerNNTTypeName = name;
        }
        if (patch.NetworkID != null) entity.NetworkID = patch.NetworkID.Trim();
        if (patch.Remark != null) entity.Remark = patch.Remark.Trim();
        if (patch.FlagActive != null) entity.FlagActive = NormFlag(patch.FlagActive, entity.FlagActive);
        entity.LogLUDTimeUTC = NowStr();
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, "Cập nhật loại khách hàng thành công.", entity);
    }

    public async Task<(bool ok, string msg)> DeleteCustomerNntTypeAsync(string cusNntType)
    {
        var code = (cusNntType ?? "").Trim();
        var entity = await db.MstCustomerNntTypes.FirstOrDefaultAsync(x => x.CustomerNNTType == code);
        if (entity == null) return (false, $"{TurboBWave3Errors.MstCustomerNntTypeNotFound}: Không tìm thấy loại khách hàng '{code}'.");
        db.MstCustomerNntTypes.Remove(entity);
        await db.SaveChangesAsync();
        return (true, "Xóa loại khách hàng thành công.");
    }

    // ===== 10. Sys_User/Index =====
    public async Task<(List<SysUserAccount> items, int total)> SearchSysUsersPagedAsync(
        string? userName = null, string? flagActive = null, int page = 1, int pageSize = 15)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);
        var q = db.SysUserAccounts.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(userName))
        {
            var s = userName.Trim();
            q = q.Where(x => EF.Functions.Like(x.UserName, $"%{s}%") || EF.Functions.Like(x.UserCode, $"%{s}%"));
        }
        if (!string.IsNullOrWhiteSpace(flagActive)) q = q.Where(x => x.FlagActive == flagActive.Trim());
        var total = await q.CountAsync();
        var items = await q.OrderBy(x => x.UserCode).Skip((page - 1) * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        return (items, total);
    }

    public async Task<(bool ok, string msg)> DeleteSysUserAsync(string userCode)
    {
        var code = (userCode ?? "").Trim();
        var entity = await db.SysUserAccounts.FirstOrDefaultAsync(x => x.UserCode == code);
        if (entity == null) return (false, $"{TurboBWave3Errors.SysUserNotFound}: Không tìm thấy người dùng '{code}'.");
        var memberships = await db.SysUserInGroups.Where(x => x.UserCode == code).ToListAsync();
        if (memberships.Count > 0) db.SysUserInGroups.RemoveRange(memberships);
        db.SysUserAccounts.Remove(entity);
        await db.SaveChangesAsync();
        return (true, "Xóa người dùng thành công.");
    }

    // ===== 11. Sys_Group/Index =====
    public async Task<(List<SysGroup> items, int total)> SearchSysGroupsPagedAsync(
        string? groupName = null, string? flagActive = null, int page = 1, int pageSize = 15)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);
        var q = db.SysGroups.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(groupName))
        {
            var s = groupName.Trim();
            q = q.Where(x => EF.Functions.Like(x.GroupName, $"%{s}%") || EF.Functions.Like(x.GroupCode, $"%{s}%"));
        }
        if (!string.IsNullOrWhiteSpace(flagActive)) q = q.Where(x => x.FlagActive == flagActive.Trim());
        var total = await q.CountAsync();
        var items = await q.OrderBy(x => x.GroupCode).Skip((page - 1) * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        return (items, total);
    }

    public Task<SysGroup?> GetSysGroupAsync(string groupCode)
        => db.SysGroups.AsNoTracking().FirstOrDefaultAsync(x => x.GroupCode == groupCode.Trim());

    public async Task<(bool ok, string msg)> DeleteSysGroupAsync(string groupCode)
    {
        var code = (groupCode ?? "").Trim();
        var entity = await db.SysGroups.FirstOrDefaultAsync(x => x.GroupCode == code);
        if (entity == null) return (false, $"{TurboBWave3Errors.SysGroupNotFound}: Không tìm thấy nhóm '{code}'.");
        var usersInGroup = await db.SysUserInGroups.Where(x => x.GroupCode == code).ToListAsync();
        if (usersInGroup.Count > 0) db.SysUserInGroups.RemoveRange(usersInGroup);
        var accesses = await db.SysAccesses.Where(x => x.GroupCode == code).ToListAsync();
        if (accesses.Count > 0) db.SysAccesses.RemoveRange(accesses);
        db.SysGroups.Remove(entity);
        await db.SaveChangesAsync();
        return (true, "Xóa nhóm người dùng thành công.");
    }

    // ===== 12. Sys_Modules =====
    public async Task<(List<SysModule> items, int total)> SearchSysModulesAsync(
        string? solutionCode = null, string? q = null, string? flagActive = null, int page = 1, int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);
        var query = db.SysModules.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(solutionCode)) query = query.Where(x => x.SolutionCode == solutionCode.Trim());
        if (!string.IsNullOrWhiteSpace(q))
        {
            var s = q.Trim();
            query = query.Where(x => EF.Functions.Like(x.ModuleName, $"%{s}%") || x.ModuleCode == s);
        }
        if (!string.IsNullOrWhiteSpace(flagActive)) query = query.Where(x => x.FlagActive == flagActive.Trim());
        var total = await query.CountAsync();
        var items = await query.OrderBy(x => x.ModuleCode).Skip((page - 1) * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        return (items, total);
    }

    public Task<SysModule?> GetSysModuleAsync(string moduleCode)
        => db.SysModules.AsNoTracking().FirstOrDefaultAsync(x => x.ModuleCode == moduleCode.Trim());

    public async Task<(bool ok, string msg, SysModule? item)> CreateSysModuleAsync(SysModule item, string actor = "admin")
    {
        var code = (item.ModuleCode ?? "").Trim();
        var name = (item.ModuleName ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code)) return (false, $"{TurboBWave3Errors.SysModulesInvalidCode}: Mã module không được trống.", null);
        if (string.IsNullOrWhiteSpace(name)) return (false, $"{TurboBWave3Errors.SysModulesInvalidName}: Tên module không được trống.", null);
        if (item.QtyInvoice < 0 || item.ValCapacity < 0) return (false, "Số lượng hóa đơn và dung lượng không được âm.", null);
        if (await db.SysModules.AnyAsync(x => x.ModuleCode == code))
            return (false, $"{TurboBWave3Errors.SysModulesExist}: Mã module '{code}' đã tồn tại.", null);

        var entity = new SysModule
        {
            ModuleCode = code,
            NetworkID = string.IsNullOrWhiteSpace(item.NetworkID) ? "NET01" : item.NetworkID.Trim(),
            SolutionCode = string.IsNullOrWhiteSpace(item.SolutionCode) ? "VinaTVAN.HDDT" : item.SolutionCode.Trim(),
            SolutionName = string.IsNullOrWhiteSpace(item.SolutionName) ? "Giải pháp Hóa đơn điện tử" : item.SolutionName.Trim(),
            ModuleName = name,
            Description = item.Description?.Trim(),
            QtyInvoice = item.QtyInvoice,
            ValCapacity = item.ValCapacity,
            FlagActive = NormFlag(item.FlagActive, "1"),
            LogLUDTimeUTC = NowStr(),
            LogLUBy = actor
        };
        db.SysModules.Add(entity);
        await db.SaveChangesAsync();
        return (true, "Tạo mới gói Module thành công.", entity);
    }

    public async Task<(bool ok, string msg, SysModule? item)> UpdateSysModuleAsync(string moduleCode, SysModulePatch patch, string actor = "admin")
    {
        var code = (moduleCode ?? "").Trim();
        var entity = await db.SysModules.FirstOrDefaultAsync(x => x.ModuleCode == code);
        if (entity == null) return (false, $"{TurboBWave3Errors.SysModulesNotFound}: Không tìm thấy gói Module '{code}'.", null);

        if (patch.QtyInvoice < 0 || patch.ValCapacity < 0)
            return (false, "Số lượng hóa đơn và dung lượng không được âm.", null);

        if (patch.ModuleName != null)
        {
            var name = patch.ModuleName.Trim();
            if (string.IsNullOrWhiteSpace(name))
                return (false, $"{TurboBWave3Errors.SysModulesUpdateInvalidName}: Tên module không được trống.", null);
            entity.ModuleName = name;
        }
        if (patch.NetworkID != null) entity.NetworkID = patch.NetworkID.Trim();
        if (patch.SolutionCode != null) entity.SolutionCode = patch.SolutionCode.Trim();
        if (patch.SolutionName != null) entity.SolutionName = patch.SolutionName.Trim();
        if (patch.Description != null) entity.Description = patch.Description.Trim();
        if (patch.QtyInvoice.HasValue) entity.QtyInvoice = patch.QtyInvoice.Value;
        if (patch.ValCapacity.HasValue) entity.ValCapacity = patch.ValCapacity.Value;
        if (patch.FlagActive != null) entity.FlagActive = NormFlag(patch.FlagActive, entity.FlagActive);
        entity.LogLUDTimeUTC = NowStr();
        entity.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, "Cập nhật gói Module thành công.", entity);
    }

    public Task<(bool ok, string msg, SysModule? item)> SetSysModuleActiveAsync(string moduleCode, string flagActive, string actor = "admin")
        => UpdateSysModuleAsync(moduleCode, new SysModulePatch { FlagActive = NormFlag(flagActive, "1") }, actor);

    public async Task<(bool ok, string msg)> DeleteSysModuleAsync(string moduleCode)
    {
        var code = (moduleCode ?? "").Trim();
        var entity = await db.SysModules.FirstOrDefaultAsync(x => x.ModuleCode == code);
        if (entity == null) return (false, $"{TurboBWave3Errors.SysModulesNotFound}: Không tìm thấy gói Module '{code}'.");
        var links = await db.SysObjectInModules.Where(x => x.ModuleCode == code).ToListAsync();
        if (links.Count > 0) db.SysObjectInModules.RemoveRange(links);
        db.SysModules.Remove(entity);
        await db.SaveChangesAsync();
        return (true, "Xóa gói Module thành công.");
    }

    public async Task<(List<SysObject> objects, List<string> selected)> GetObjectsForModuleAsync(string moduleCode)
    {
        var code = (moduleCode ?? "").Trim();
        var objs = await db.SysObjects.AsNoTracking()
            .Where(o => o.FlagActive == "1" && o.ObjectType != "FUNC")
            .OrderBy(o => o.ObjectType).ThenBy(o => o.ObjectCode)
            .ToListAsync();
        var selected = await db.SysObjectInModules.AsNoTracking()
            .Where(x => x.ModuleCode == code)
            .Select(x => x.ObjectCode)
            .ToListAsync();
        return (objs, selected);
    }

    public async Task<(bool ok, string msg)> SaveObjectsInModuleAsync(string moduleCode, List<string> objectCodes, string actor = "admin")
    {
        var code = (moduleCode ?? "").Trim();
        if (!await db.SysModules.AnyAsync(x => x.ModuleCode == code))
            return (false, $"{TurboBWave3Errors.SysModulesNotFound}: Không tìm thấy gói Module '{code}'.");

        var old = await db.SysObjectInModules.Where(x => x.ModuleCode == code).ToListAsync();
        db.SysObjectInModules.RemoveRange(old);
        var distinctInput = objectCodes
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        // Resolve MENU -> FUNC tự động qua SysMenuFunctions (khớp Sys_ModulesController.cs:748-782)
        var linkedFuncs = distinctInput.Count == 0
            ? new List<string>()
            : await db.SysMenuFunctions.AsNoTracking()
                .Where(m => distinctInput.Contains(m.MenuCode))
                .Select(m => m.FunctionCode)
                .ToListAsync();

        var resolved = distinctInput
            .Concat(linkedFuncs.Where(f => !string.IsNullOrWhiteSpace(f)).Select(f => f.Trim()))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var nowStr = NowStr();
        foreach (var oc in resolved)
        {
            db.SysObjectInModules.Add(new SysObjectInModule
            {
                ModuleCode = code,
                ObjectCode = oc,
                LogLUDTimeUTC = nowStr,
                LogLUBy = actor
            });
        }
        await db.SaveChangesAsync();
        return (true, $"Đã gán {resolved.Count} đối tượng (gồm {linkedFuncs.Distinct(StringComparer.OrdinalIgnoreCase).Count()} FUNC) vào gói Module '{code}'.");
    }
}
