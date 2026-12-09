using Microsoft.AspNetCore.Mvc;
using MiniTVAN.Models;
using MiniTVAN.Services;

namespace MiniTVAN.Controllers;

/// <summary>
/// API v1 cho 12 màn port 1:1 Turbo-B Wave 3 (đủ cột GET/POST/PUT/DELETE, partial PUT anti-wipe, 400/404 chuẩn).
/// </summary>
[ApiController]
[Microsoft.AspNetCore.Authorization.Authorize]
[Route("api/v1")]
[Produces("application/json")]
public class ApiV1TurboBWave3Controller(ITurboBWave3Service w3) : ControllerBase
{
    private string Actor() => User?.Identity?.Name ?? "api";

    // ===== 1. Dashboard/DashboardLicense (by-mst để tránh trùng GET /api/v1/dashboard/license của ApiV1Controller) =====
    [HttpGet("dashboard/license/by-mst")]
    public async Task<IActionResult> GetDashboardLicense([FromQuery] string? mst = null)
    {
        var vm = await w3.GetDashboardLicenseAsync(mst);
        return Ok(new
        {
            mst = vm.MST,
            license = ToLicDto(vm.License),
            totalQtyNotIssued = vm.TotalQtyNotIssued,
            totalQtyRemain = vm.TotalQtyRemain,
            dashboardReports = vm.DashboardReports
        });
    }

    [HttpPost("dashboard/license")]
    public async Task<IActionResult> UpsertDashboardLicense([FromBody] InvoiceLicenseReq r)
    {
        var (ok, msg, item) = await w3.UpsertInvoiceLicenseAsync(r, Actor());
        return ok ? Ok(new { ok = true, msg, item = ToLicDto(item!) }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPut("dashboard/license/{mst}")]
    public async Task<IActionResult> UpdateDashboardLicense(string mst, [FromBody] InvoiceLicensePatch patch)
    {
        var (ok, msg, item) = await w3.UpdateInvoiceLicenseAsync(mst, patch, Actor());
        if (!ok && msg.Contains("Không tìm thấy")) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok = true, msg, item = ToLicDto(item!) }) : BadRequest(new { ok = false, error = msg });
    }

    // ===== 2. Mst_Province =====
    [HttpGet("mst-provinces")]
    public async Task<IActionResult> GetProvinces([FromQuery] string? provinceCode = null, [FromQuery] string? provinceName = null, [FromQuery] string? flagActive = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
    {
        var (items, total) = await w3.SearchProvincesAsync(provinceCode, provinceName, flagActive, page, pageSize);
        return Ok(new { ok = true, total, items = items.Select(ToProvinceDto) });
    }

    [HttpGet("mst-provinces/{provinceCode}")]
    public async Task<IActionResult> GetProvince(string provinceCode)
    {
        var item = await w3.GetProvinceAsync(provinceCode);
        return item == null ? NotFound(new { ok = false, error = $"{TurboBWave3Errors.MstProvinceNotFound}: Không tìm thấy '{provinceCode}'." }) : Ok(ToProvinceDto(item));
    }

    [HttpPost("mst-provinces")]
    public async Task<IActionResult> CreateProvince([FromBody] MstProvinceReq r)
    {
        var (ok, msg, item) = await w3.CreateProvinceAsync(new MstProvince
        {
            ProvinceCode = r.ProvinceCode ?? "",
            ProvinceName = r.ProvinceName ?? "",
            FlagActive = r.FlagActive ?? "1"
        }, Actor());
        return ok ? Ok(new { ok = true, msg, item = ToProvinceDto(item!) }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPut("mst-provinces/{provinceCode}")]
    public async Task<IActionResult> UpdateProvince(string provinceCode, [FromBody] MstProvincePatch patch)
    {
        var (ok, msg, item) = await w3.UpdateProvinceAsync(provinceCode, patch, Actor());
        if (!ok && msg.Contains(TurboBWave3Errors.MstProvinceNotFound)) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok = true, msg, item = ToProvinceDto(item!) }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpDelete("mst-provinces/{provinceCode}")]
    public async Task<IActionResult> DeleteProvince(string provinceCode)
    {
        var (ok, msg) = await w3.DeleteProvinceAsync(provinceCode);
        return ok ? Ok(new { ok = true, msg }) : NotFound(new { ok = false, error = msg });
    }

    // ===== 3. Mst_District (Management) =====
    [HttpGet("mst-districts/list")]
    public async Task<IActionResult> ListDistricts([FromQuery] string? provinceCode = null, [FromQuery] string? districtCode = null, [FromQuery] string? districtName = null, [FromQuery] string? flagActive = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
    {
        var (items, total) = await w3.SearchDistrictsAsync(provinceCode, districtCode, districtName, flagActive, page, pageSize);
        return Ok(new { ok = true, total, items });
    }

    [HttpGet("mst-districts/{districtCode}")]
    public async Task<IActionResult> GetDistrict(string districtCode)
    {
        var item = await w3.GetDistrictAsync(districtCode);
        return item == null ? NotFound(new { ok = false, error = $"{TurboBWave3Errors.MstDistrictNotFound}: Không tìm thấy '{districtCode}'." }) : Ok(item);
    }

    [HttpDelete("mst-districts/{districtCode}")]
    public async Task<IActionResult> DeleteDistrict(string districtCode)
    {
        var (ok, msg) = await w3.DeleteDistrictAsync(districtCode);
        return ok ? Ok(new { ok = true, msg }) : NotFound(new { ok = false, error = msg });
    }

    // ===== 4. Mst_GovTaxID (Management) =====
    [HttpGet("mst-govtaxids/list")]
    public async Task<IActionResult> ListGovTaxIds([FromQuery] string? provinceCode = null, [FromQuery] string? districtCode = null, [FromQuery] string? govTaxId = null, [FromQuery] string? govTaxName = null, [FromQuery] string? flagActive = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
    {
        var (items, total) = await w3.SearchGovTaxIdsAsync(provinceCode, districtCode, govTaxId, govTaxName, flagActive, page, pageSize);
        return Ok(new { ok = true, total, items });
    }

    [HttpGet("mst-govtaxids/{govTaxId}")]
    public async Task<IActionResult> GetGovTaxId(string govTaxId)
    {
        var item = await w3.GetGovTaxIdAsync(govTaxId);
        return item == null ? NotFound(new { ok = false, error = $"{TurboBWave3Errors.MstGovTaxIdNotFound}: Không tìm thấy '{govTaxId}'." }) : Ok(item);
    }

    [HttpDelete("mst-govtaxids/{govTaxId}")]
    public async Task<IActionResult> DeleteGovTaxId(string govTaxId)
    {
        var (ok, msg) = await w3.DeleteGovTaxIdAsync(govTaxId);
        return ok ? Ok(new { ok = true, msg }) : NotFound(new { ok = false, error = msg });
    }

    // ===== 5. Mst_Dealer =====
    [HttpGet("mst-dealers")]
    public async Task<IActionResult> GetDealers([FromQuery] string? dlcode = null, [FromQuery] string? dlname = null, [FromQuery] string? dlphoneno = null, [FromQuery] string? dlemail = null, [FromQuery] string? flagactive = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
    {
        var (items, total) = await w3.SearchDealersAsync(dlcode, dlname, dlphoneno, dlemail, flagactive, page, pageSize);
        return Ok(new { ok = true, total, items = items.Select(r => ToDealerDto(r.Dealer, r.ProvinceName, r.CountMst)) });
    }

    [HttpGet("mst-dealers/{dlcode}")]
    public async Task<IActionResult> GetDealer(string dlcode)
    {
        var item = await w3.GetDealerAsync(dlcode);
        return item == null ? NotFound(new { ok = false, error = $"{TurboBWave3Errors.MstDealerNotFound}: Không tìm thấy '{dlcode}'." }) : Ok(ToDealerDto(item, "", 0));
    }

    [HttpPost("mst-dealers")]
    public async Task<IActionResult> CreateDealer([FromBody] MstDealerReq r)
    {
        var (ok, msg, item) = await w3.CreateDealerAsync(new MstDealer
        {
            DLCode = r.DLCode ?? "",
            DLCodeParent = r.DLCodeParent,
            NetworkID = r.NetworkID,
            DLBUCode = r.DLBUCode,
            DLBUPattern = r.DLBUPattern,
            DLLevel = r.DLLevel,
            ProvinceCode = r.ProvinceCode,
            DLName = r.DLName ?? "",
            DLType = r.DLType,
            DLAddress = r.DLAddress,
            DLPresentBy = r.DLPresentBy,
            DLGovIDNumber = r.DLGovIDNumber,
            DLEmail = r.DLEmail,
            DLPhoneNo = r.DLPhoneNo,
            FlagActive = r.FlagActive ?? "1"
        }, Actor());
        return ok ? Ok(new { ok = true, msg, item = ToDealerDto(item!, "", 0) }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPut("mst-dealers/{dlcode}")]
    public async Task<IActionResult> UpdateDealer(string dlcode, [FromBody] MstDealerPatch patch)
    {
        var (ok, msg, item) = await w3.UpdateDealerAsync(dlcode, patch, Actor());
        if (!ok && msg.Contains(TurboBWave3Errors.MstDealerNotFound)) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok = true, msg, item = ToDealerDto(item!, "", 0) }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpDelete("mst-dealers/{dlcode}")]
    public async Task<IActionResult> DeleteDealer(string dlcode)
    {
        var (ok, msg) = await w3.DeleteDealerAsync(dlcode);
        return ok ? Ok(new { ok = true, msg }) : NotFound(new { ok = false, error = msg });
    }

    // ===== 6. Mst_Department =====
    [HttpGet("mst-departments")]
    public async Task<IActionResult> GetDepartments([FromQuery] string? mst = null, [FromQuery] string? departmentCode = null, [FromQuery] string? departmentName = null, [FromQuery] string? flagActive = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
    {
        var (items, total) = await w3.SearchDepartmentsAsync(mst, departmentCode, departmentName, flagActive, page, pageSize);
        return Ok(new { ok = true, total, items = items.Select(ToDeptDto) });
    }

    [HttpGet("mst-departments/{departmentCode}")]
    public async Task<IActionResult> GetDepartment(string departmentCode)
    {
        var item = await w3.GetDepartmentAsync(departmentCode);
        return item == null ? NotFound(new { ok = false, error = $"{TurboBWave3Errors.MstDepartmentNotFound}: Không tìm thấy '{departmentCode}'." }) : Ok(ToDeptDto(item));
    }

    [HttpPost("mst-departments")]
    public async Task<IActionResult> CreateDepartment([FromBody] MstDepartmentReq r)
    {
        var (ok, msg, item) = await w3.CreateDepartmentAsync(new MstDepartment
        {
            DepartmentCode = r.DepartmentCode ?? "",
            NetworkID = r.NetworkID,
            DepartmentCodeParent = r.DepartmentCodeParent,
            DepartmentBUCode = r.DepartmentBUCode,
            DepartmentBUPattern = r.DepartmentBUPattern,
            DepartmentLevel = r.DepartmentLevel,
            MST = r.MST,
            DepartmentName = r.DepartmentName ?? "",
            FlagActive = r.FlagActive ?? "1"
        }, Actor());
        return ok ? Ok(new { ok = true, msg, item = ToDeptDto(item!) }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPut("mst-departments/{departmentCode}")]
    public async Task<IActionResult> UpdateDepartment(string departmentCode, [FromBody] MstDepartmentPatch patch)
    {
        var (ok, msg, item) = await w3.UpdateDepartmentAsync(departmentCode, patch, Actor());
        if (!ok && msg.Contains(TurboBWave3Errors.MstDepartmentNotFound)) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok = true, msg, item = ToDeptDto(item!) }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpDelete("mst-departments/{departmentCode}")]
    public async Task<IActionResult> DeleteDepartment(string departmentCode)
    {
        var (ok, msg) = await w3.DeleteDepartmentAsync(departmentCode);
        return ok ? Ok(new { ok = true, msg }) : NotFound(new { ok = false, error = msg });
    }

    // ===== 7. Mst_Country =====
    [HttpGet("mst-countries")]
    public async Task<IActionResult> GetCountries([FromQuery] string? countryCode = null, [FromQuery] string? countryName = null, [FromQuery] string? flagActive = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
    {
        var (items, total) = await w3.SearchCountriesAsync(countryCode, countryName, flagActive, page, pageSize);
        return Ok(new { ok = true, total, items = items.Select(ToCountryDto) });
    }

    [HttpGet("mst-countries/{countryCode}")]
    public async Task<IActionResult> GetCountry(string countryCode)
    {
        var item = await w3.GetCountryAsync(countryCode);
        return item == null ? NotFound(new { ok = false, error = $"{TurboBWave3Errors.MstCountryNotFound}: Không tìm thấy '{countryCode}'." }) : Ok(ToCountryDto(item));
    }

    [HttpPost("mst-countries")]
    public async Task<IActionResult> CreateCountry([FromBody] MstCountryReq r)
    {
        var (ok, msg, item) = await w3.CreateCountryAsync(new MstCountry
        {
            CountryCode = r.CountryCode ?? "",
            CountryName = r.CountryName ?? "",
            FlagActive = r.FlagActive ?? "1"
        }, Actor());
        return ok ? Ok(new { ok = true, msg, item = ToCountryDto(item!) }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPut("mst-countries/{countryCode}")]
    public async Task<IActionResult> UpdateCountry(string countryCode, [FromBody] MstCountryPatch patch)
    {
        var (ok, msg, item) = await w3.UpdateCountryAsync(countryCode, patch, Actor());
        if (!ok && msg.Contains(TurboBWave3Errors.MstCountryNotFound)) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok = true, msg, item = ToCountryDto(item!) }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpDelete("mst-countries/{countryCode}")]
    public async Task<IActionResult> DeleteCountry(string countryCode)
    {
        var (ok, msg) = await w3.DeleteCountryAsync(countryCode);
        return ok ? Ok(new { ok = true, msg }) : NotFound(new { ok = false, error = msg });
    }

    // ===== 8. Mst_NNTType =====
    [HttpGet("mst-nnttypes")]
    public async Task<IActionResult> GetNntTypes([FromQuery] string? nntType = null, [FromQuery] string? nntTypeName = null, [FromQuery] string? flagActive = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
    {
        var (items, total) = await w3.SearchNntTypesAsync(nntType, nntTypeName, flagActive, page, pageSize);
        return Ok(new { ok = true, total, items = items.Select(ToNntTypeDto) });
    }

    [HttpGet("mst-nnttypes/{nntType}")]
    public async Task<IActionResult> GetNntType(string nntType)
    {
        var item = await w3.GetNntTypeAsync(nntType);
        return item == null ? NotFound(new { ok = false, error = $"{TurboBWave3Errors.MstNntTypeNotFound}: Không tìm thấy '{nntType}'." }) : Ok(ToNntTypeDto(item));
    }

    [HttpPost("mst-nnttypes")]
    public async Task<IActionResult> CreateNntType([FromBody] MstNntTypeReq r)
    {
        var (ok, msg, item) = await w3.CreateNntTypeAsync(new MstNntType
        {
            NNTType = r.NNTType ?? "",
            NNTTypeName = r.NNTTypeName ?? "",
            FlagActive = r.FlagActive ?? "1"
        }, Actor());
        return ok ? Ok(new { ok = true, msg, item = ToNntTypeDto(item!) }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPut("mst-nnttypes/{nntType}")]
    public async Task<IActionResult> UpdateNntType(string nntType, [FromBody] MstNntTypePatch patch)
    {
        var (ok, msg, item) = await w3.UpdateNntTypeAsync(nntType, patch, Actor());
        if (!ok && msg.Contains(TurboBWave3Errors.MstNntTypeNotFound)) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok = true, msg, item = ToNntTypeDto(item!) }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpDelete("mst-nnttypes/{nntType}")]
    public async Task<IActionResult> DeleteNntType(string nntType)
    {
        var (ok, msg) = await w3.DeleteNntTypeAsync(nntType);
        return ok ? Ok(new { ok = true, msg }) : NotFound(new { ok = false, error = msg });
    }

    // ===== 9. Mst_CustomerNNTType =====
    [HttpGet("mst-customer-nnttypes")]
    public async Task<IActionResult> GetCustomerNntTypes([FromQuery] string? cusNntType = null, [FromQuery] string? cusNntTypeName = null, [FromQuery] string? flagActive = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
    {
        var (items, total) = await w3.SearchCustomerNntTypesAsync(cusNntType, cusNntTypeName, flagActive, page, pageSize);
        return Ok(new { ok = true, total, items = items.Select(ToCustomerNntTypeDto) });
    }

    [HttpGet("mst-customer-nnttypes/{cusNntType}")]
    public async Task<IActionResult> GetCustomerNntType(string cusNntType)
    {
        var item = await w3.GetCustomerNntTypeAsync(cusNntType);
        return item == null ? NotFound(new { ok = false, error = $"{TurboBWave3Errors.MstCustomerNntTypeNotFound}: Không tìm thấy '{cusNntType}'." }) : Ok(ToCustomerNntTypeDto(item));
    }

    [HttpPost("mst-customer-nnttypes")]
    public async Task<IActionResult> CreateCustomerNntType([FromBody] MstCustomerNntTypeReq r)
    {
        var (ok, msg, item) = await w3.CreateCustomerNntTypeAsync(new MstCustomerNntType
        {
            CustomerNNTType = r.CustomerNNTType ?? "",
            NetworkID = r.NetworkID,
            CustomerNNTTypeName = r.CustomerNNTTypeName ?? "",
            Remark = r.Remark,
            FlagActive = r.FlagActive ?? "1"
        }, Actor());
        return ok ? Ok(new { ok = true, msg, item = ToCustomerNntTypeDto(item!) }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPut("mst-customer-nnttypes/{cusNntType}")]
    public async Task<IActionResult> UpdateCustomerNntType(string cusNntType, [FromBody] MstCustomerNntTypePatch patch)
    {
        var (ok, msg, item) = await w3.UpdateCustomerNntTypeAsync(cusNntType, patch, Actor());
        if (!ok && msg.Contains(TurboBWave3Errors.MstCustomerNntTypeNotFound)) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok = true, msg, item = ToCustomerNntTypeDto(item!) }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpDelete("mst-customer-nnttypes/{cusNntType}")]
    public async Task<IActionResult> DeleteCustomerNntType(string cusNntType)
    {
        var (ok, msg) = await w3.DeleteCustomerNntTypeAsync(cusNntType);
        return ok ? Ok(new { ok = true, msg }) : NotFound(new { ok = false, error = msg });
    }

    // ===== 10. Sys_User/Index =====
    [HttpGet("sys-users/list")]
    public async Task<IActionResult> ListSysUsers([FromQuery] string? username = null, [FromQuery] string? flagActive = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 15)
    {
        var (items, total) = await w3.SearchSysUsersPagedAsync(username, flagActive, page, pageSize);
        return Ok(new
        {
            ok = true,
            total,
            page,
            pageSize,
            items = items.Select(u => new
            {
                u.Id, u.UserCode, u.NetworkID, u.UserName, u.PhoneNo, u.EMail, u.MST, u.OrganCode, u.DepartmentCode,
                u.Position, u.UUID, u.FlagDLAdmin, u.FlagSysAdmin, u.FlagNNTAdmin, u.FlagActive, u.FlagBG,
                u.ACId, u.ACAvatar, u.ACEmail, u.ACLanguage, u.ACName, u.ACPhone, u.ACTimeZone,
                u.MoOrganCode, u.MoOrganName, u.MdeptDepartmentCode, u.MdeptDepartmentName, u.MnntOrgID, u.CustomerCodeSys,
                u.LogLUDTimeUTC, u.LogLUBy
            })
        });
    }

    [HttpDelete("sys-users/{userCode}")]
    public async Task<IActionResult> DeleteSysUser(string userCode)
    {
        var (ok, msg) = await w3.DeleteSysUserAsync(userCode);
        return ok ? Ok(new { ok = true, msg }) : NotFound(new { ok = false, error = msg });
    }

    // ===== 11. Sys_Group/Index =====
    [HttpGet("sys-groups/list")]
    public async Task<IActionResult> ListSysGroups([FromQuery] string? groupName = null, [FromQuery] string? flagActive = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 15)
    {
        var (items, total) = await w3.SearchSysGroupsPagedAsync(groupName, flagActive, page, pageSize);
        return Ok(new { ok = true, total, page, pageSize, items });
    }

    [HttpGet("sys-groups/{groupCode}")]
    public async Task<IActionResult> GetSysGroup(string groupCode)
    {
        var item = await w3.GetSysGroupAsync(groupCode);
        return item == null ? NotFound(new { ok = false, error = $"{TurboBWave3Errors.SysGroupNotFound}: Không tìm thấy '{groupCode}'." }) : Ok(item);
    }

    [HttpDelete("sys-groups/{groupCode}")]
    public async Task<IActionResult> DeleteSysGroup(string groupCode)
    {
        var (ok, msg) = await w3.DeleteSysGroupAsync(groupCode);
        return ok ? Ok(new { ok = true, msg }) : NotFound(new { ok = false, error = msg });
    }

    // ===== 12. Sys_Modules =====
    [HttpGet("sys-modules")]
    public async Task<IActionResult> GetSysModules([FromQuery] string? solutionCode = null, [FromQuery] string? q = null, [FromQuery] string? flagActive = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
    {
        var (items, total) = await w3.SearchSysModulesAsync(solutionCode, q, flagActive, page, pageSize);
        return Ok(new { ok = true, total, items = items.Select(ToModuleDto) });
    }

    [HttpGet("sys-modules/{moduleCode}")]
    public async Task<IActionResult> GetSysModule(string moduleCode)
    {
        var item = await w3.GetSysModuleAsync(moduleCode);
        return item == null ? NotFound(new { ok = false, error = $"{TurboBWave3Errors.SysModulesNotFound}: Không tìm thấy '{moduleCode}'." }) : Ok(ToModuleDto(item));
    }

    [HttpPost("sys-modules")]
    public async Task<IActionResult> CreateSysModule([FromBody] SysModuleReq r)
    {
        var (ok, msg, item) = await w3.CreateSysModuleAsync(new SysModule
        {
            ModuleCode = r.ModuleCode ?? "",
            NetworkID = r.NetworkID,
            SolutionCode = r.SolutionCode ?? "VinaTVAN.HDDT",
            SolutionName = r.SolutionName ?? "Giải pháp Hóa đơn điện tử",
            ModuleName = r.ModuleName ?? "",
            Description = r.Description,
            QtyInvoice = r.QtyInvoice ?? 0,
            ValCapacity = r.ValCapacity ?? 0,
            FlagActive = r.FlagActive ?? "1"
        }, Actor());
        return ok ? Ok(new { ok = true, msg, item = ToModuleDto(item!) }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPut("sys-modules/{moduleCode}")]
    public async Task<IActionResult> UpdateSysModule(string moduleCode, [FromBody] SysModulePatch patch)
    {
        var (ok, msg, item) = await w3.UpdateSysModuleAsync(moduleCode, patch, Actor());
        if (!ok && msg.Contains(TurboBWave3Errors.SysModulesNotFound)) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok = true, msg, item = ToModuleDto(item!) }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpDelete("sys-modules/{moduleCode}")]
    public async Task<IActionResult> DeleteSysModule(string moduleCode)
    {
        var (ok, msg) = await w3.DeleteSysModuleAsync(moduleCode);
        return ok ? Ok(new { ok = true, msg }) : NotFound(new { ok = false, error = msg });
    }

    [HttpGet("sys-modules/{moduleCode}/objects")]
    public async Task<IActionResult> GetModuleObjects(string moduleCode)
    {
        var (objs, selected) = await w3.GetObjectsForModuleAsync(moduleCode);
        return Ok(new { moduleCode, selectedObjectCodes = selected, objects = objs });
    }

    [HttpPost("sys-modules/{moduleCode}/objects")]
    public async Task<IActionResult> SaveModuleObjects(string moduleCode, [FromBody] SaveModuleObjectsReq r)
    {
        var (ok, msg) = await w3.SaveObjectsInModuleAsync(moduleCode, r.ObjectCodes ?? new(), Actor());
        if (!ok && msg.Contains(TurboBWave3Errors.SysModulesNotFound)) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok = true, msg }) : BadRequest(new { ok = false, error = msg });
    }

    // ===== Projections =====
    private static object ToLicDto(InvoiceLicense x) => new
    {
        x.Id, x.MST, x.NetworkID, x.TotalQty, x.TotalQtyIssued, x.TotalQtyUsed, x.TotalQtyCancel, x.FlagActive, x.LogLUDTimeUTC, x.LogLUBy, x.Qty
    };

    private static object ToProvinceDto(MstProvince x) => new
    {
        x.Id, x.ProvinceCode, x.ProvinceName, x.FlagActive, x.LogLUDTimeUTC, x.LogLUBy
    };

    private static object ToDealerDto(MstDealer x, string provinceName, int countMst) => new
    {
        x.Id, x.DLCode, x.DLCodeParent, x.NetworkID, x.DLBUCode, x.DLBUPattern, x.DLLevel, x.ProvinceCode, provinceName, countMst,
        x.DLName, x.DLType, x.DLAddress, x.DLPresentBy, x.DLGovIDNumber, x.DLEmail, x.DLPhoneNo, x.FlagActive, x.LogLUDTimeUTC, x.LogLUBy
    };

    private static object ToDeptDto(MstDepartment x) => new
    {
        x.Id, x.DepartmentCode, x.NetworkID, x.DepartmentCodeParent, x.DepartmentBUCode, x.DepartmentBUPattern, x.DepartmentLevel,
        x.MST, x.DepartmentName, x.FlagActive, x.LogLUDTimeUTC, x.LogLUBy
    };

    private static object ToCountryDto(MstCountry x) => new
    {
        x.Id, x.CountryCode, x.CountryName, x.FlagActive, x.LogLUDTimeUTC, x.LogLUBy
    };

    private static object ToNntTypeDto(MstNntType x) => new
    {
        x.Id, x.NNTType, x.NNTTypeName, x.FlagActive, x.LogLUDTimeUTC, x.LogLUBy
    };

    private static object ToCustomerNntTypeDto(MstCustomerNntType x) => new
    {
        x.Id, x.CustomerNNTType, x.NetworkID, x.CustomerNNTTypeName, x.Remark, x.FlagActive, x.LogLUDTimeUTC, x.LogLUBy
    };

    private static object ToModuleDto(SysModule x) => new
    {
        x.Id, x.ModuleCode, x.NetworkID, x.SolutionCode, x.SolutionName, x.ModuleName, x.Description,
        x.QtyInvoice, x.ValCapacity, x.FlagActive, x.LogLUDTimeUTC, x.LogLUBy
    };
}
