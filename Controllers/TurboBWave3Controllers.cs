using Microsoft.AspNetCore.Mvc;
using MiniTVAN.Models;
using MiniTVAN.Services;

namespace MiniTVAN.Controllers;

// 1. Port 1:1 Dashboard/DashboardLicense.cshtml — Invoice_license
public class DashboardLicenseController(ITurboBWave3Service w3, ITvanService tvan) : Controller
{
    [HttpGet("/Dashboard/DashboardLicense")]
    public async Task<IActionResult> DashboardLicense(string? mst = null)
    {
        var vm = await w3.GetDashboardLicenseAsync(mst);
        ViewBag.Nnts = await tvan.NntsAsync();
        ViewBag.AllLicenses = await w3.GetInvoiceLicensesAsync();
        return View("~/Views/Dashboard/DashboardLicense.cshtml", vm);
    }

    [HttpPost("/Dashboard/DashboardLicense")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveLicense(string mst, string? networkId, int totalQty, int totalQtyIssued, int totalQtyUsed, int totalQtyCancel, string? flagActive)
    {
        var (ok, msg, _) = await w3.UpsertInvoiceLicenseAsync(new InvoiceLicenseReq
        {
            MST = mst,
            NetworkID = networkId,
            TotalQty = totalQty,
            TotalQtyIssued = totalQtyIssued,
            TotalQtyUsed = totalQtyUsed,
            TotalQtyCancel = totalQtyCancel,
            FlagActive = flagActive
        }, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(DashboardLicense), new { mst });
    }
}

// 2. Port 1:1 Mst_Province/Index.cshtml — Mst_Province
public class MstProvinceController(ITurboBWave3Service w3) : Controller
{
    [HttpGet("/Mst_Province")]
    [HttpGet("/Mst_Province/Index")]
    public async Task<IActionResult> Index(string? provinceCode = null, string? provinceName = null, string? flagActive = null, int page = 1, int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 5, 100);
        var (items, total) = await w3.SearchProvincesAsync(provinceCode, provinceName, flagActive, page, pageSize);
        ViewBag.ProvinceCode = provinceCode;
        ViewBag.ProvinceName = provinceName;
        ViewBag.FlagActive = flagActive;
        ViewBag.Page = page;
        ViewBag.PageSize = pageSize;
        ViewBag.Total = total;
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        return View("~/Views/Mst_Province/Index.cshtml", items);
    }

    [HttpPost("/Mst_Province/Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string provinceCode, string provinceName, string? flagActive = "true")
    {
        var (ok, msg, _) = await w3.CreateProvinceAsync(new MstProvince
        {
            ProvinceCode = provinceCode,
            ProvinceName = provinceName,
            FlagActive = flagActive ?? "true"
        }, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/Mst_Province/Edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string provinceCode, string provinceName, string? flagActive = null)
    {
        var (ok, msg, _) = await w3.UpdateProvinceAsync(provinceCode, new MstProvincePatch
        {
            ProvinceName = provinceName,
            FlagActive = flagActive
        }, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/Mst_Province/Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string provinceCode)
    {
        var (ok, msg) = await w3.DeleteProvinceAsync(provinceCode);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }
}

// 3. Port 1:1 Mst_District/Index.cshtml — Mst_District
public class MstDistrictController(ITurboBWave3Service w3, ITurboBService tb) : Controller
{
    [HttpGet("/Mst_District")]
    [HttpGet("/Mst_District/Index")]
    public async Task<IActionResult> Index(string? provinceCode = null, string? districtCode = null, string? districtName = null, string? flagActive = null, int page = 1, int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 5, 100);
        var (items, total) = await w3.SearchDistrictsAsync(provinceCode, districtCode, districtName, flagActive, page, pageSize);
        var (provinces, _) = await w3.SearchProvincesAsync(null, null, null, 1, 200);
        ViewBag.Provinces = provinces;
        ViewBag.ProvinceCode = provinceCode;
        ViewBag.DistrictCode = districtCode;
        ViewBag.DistrictName = districtName;
        ViewBag.FlagActive = flagActive;
        ViewBag.Page = page;
        ViewBag.PageSize = pageSize;
        ViewBag.Total = total;
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        return View("~/Views/Mst_District/Index.cshtml", items);
    }

    [HttpPost("/Mst_District/Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string districtCode, string provinceCode, string districtName, string? scope = "BOTH", string? flagActive = "true")
    {
        var flag = (flagActive is "true" or "1") ? "1" : "0";
        var (ok, msg, _) = await tb.CreateMstDistrictAsync(new MstDistrict
        {
            DistrictCode = districtCode,
            ProvinceCode = provinceCode,
            DistrictName = districtName,
            Scope = string.IsNullOrWhiteSpace(scope) ? "BOTH" : scope,
            FlagActive = flag
        }, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/Mst_District/Edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string districtCode, string? provinceCode, string? districtName, string? scope = null, string? flagActive = null)
    {
        var flag = flagActive == null ? null : ((flagActive is "true" or "1") ? "1" : "0");
        var (ok, msg, _) = await tb.UpdateMstDistrictAsync(districtCode, new MstDistrictPatch
        {
            ProvinceCode = provinceCode,
            DistrictName = districtName,
            Scope = scope,
            FlagActive = flag
        }, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/Mst_District/Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string districtCode)
    {
        var (ok, msg) = await w3.DeleteDistrictAsync(districtCode);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }
}

// 4. Port 1:1 Mst_GovTaxID/Index.cshtml — Mst_GovTaxID
public class MstGovTaxIdController(ITurboBWave3Service w3, ITurboBService tb) : Controller
{
    [HttpGet("/Mst_GovTaxID")]
    [HttpGet("/Mst_GovTaxID/Index")]
    public async Task<IActionResult> Index(string? provinceCode = null, string? districtCode = null, string? govTaxId = null, string? govTaxName = null, string? flagActive = null, int page = 1, int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 5, 100);
        var (items, total) = await w3.SearchGovTaxIdsAsync(provinceCode, districtCode, govTaxId, govTaxName, flagActive, page, pageSize);
        var (provinces, _) = await w3.SearchProvincesAsync(null, null, null, 1, 200);
        ViewBag.Provinces = provinces;
        ViewBag.ProvinceCode = provinceCode;
        ViewBag.DistrictCode = districtCode;
        ViewBag.GovTaxID = govTaxId;
        ViewBag.GovTaxName = govTaxName;
        ViewBag.FlagActive = flagActive;
        ViewBag.Page = page;
        ViewBag.PageSize = pageSize;
        ViewBag.Total = total;
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        return View("~/Views/Mst_GovTaxID/Index.cshtml", items);
    }

    [HttpPost("/Mst_GovTaxID/Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string govTaxId, string govTaxName, string provinceCode, string? districtCode, string? govTaxIdParent, string? level, string? address, string? contactEmail, string? contactPhone, string? networkId = null, string? govTaxIdBuCode = null, string? govTaxIdBuPattern = null, string? govTaxIdLevel = null, string? scope = "BOTH", string? flagActive = "true")
    {
        var flag = (flagActive is "true" or "1") ? "1" : "0";
        var (ok, msg, _) = await tb.CreateMstGovTaxIdAsync(new MstGovTaxId
        {
            GovTaxID = govTaxId,
            NetworkID = networkId,
            GovTaxName = govTaxName,
            ProvinceCode = provinceCode,
            DistrictCode = districtCode,
            GovTaxIDParent = govTaxIdParent,
            GovTaxIDBUCode = govTaxIdBuCode,
            GovTaxIDBUPattern = govTaxIdBuPattern,
            GovTaxIDLevel = govTaxIdLevel,
            Level = level,
            Address = address,
            ContactEmail = contactEmail,
            ContactPhone = contactPhone,
            Scope = string.IsNullOrWhiteSpace(scope) ? "BOTH" : scope,
            FlagActive = flag
        }, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/Mst_GovTaxID/Edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string govTaxId, string? govTaxName, string? provinceCode, string? districtCode, string? govTaxIdParent, string? level, string? address, string? contactEmail, string? contactPhone, string? networkId = null, string? govTaxIdBuCode = null, string? govTaxIdBuPattern = null, string? govTaxIdLevel = null, string? scope = null, string? flagActive = null)
    {
        var flag = flagActive == null ? null : ((flagActive is "true" or "1") ? "1" : "0");
        var (ok, msg, _) = await tb.UpdateMstGovTaxIdAsync(govTaxId, new MstGovTaxIdPatch
        {
            NetworkID = networkId,
            GovTaxName = govTaxName,
            ProvinceCode = provinceCode,
            DistrictCode = districtCode,
            GovTaxIDParent = govTaxIdParent,
            GovTaxIDBUCode = govTaxIdBuCode,
            GovTaxIDBUPattern = govTaxIdBuPattern,
            GovTaxIDLevel = govTaxIdLevel,
            Level = level,
            Address = address,
            ContactEmail = contactEmail,
            ContactPhone = contactPhone,
            Scope = scope,
            FlagActive = flag
        }, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/Mst_GovTaxID/Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string govTaxId)
    {
        var (ok, msg) = await w3.DeleteGovTaxIdAsync(govTaxId);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }
}

// 5. Port 1:1 Mst_Dealer/Index.cshtml — Mst_Dealer
public class MstDealerController(ITurboBWave3Service w3) : Controller
{
    [HttpGet("/Mst_Dealer")]
    [HttpGet("/Mst_Dealer/Index")]
    public async Task<IActionResult> Index(string? dlcode = null, string? dlname = null, string? dlphoneno = null, string? dlemail = null, string? flagactive = null, int page = 1, int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 5, 100);
        var (items, total) = await w3.SearchDealersAsync(dlcode, dlname, dlphoneno, dlemail, flagactive, page, pageSize);
        var (provinces, _) = await w3.SearchProvincesAsync(null, null, null, 1, 200);
        ViewBag.Provinces = provinces;
        ViewBag.DLCode = dlcode;
        ViewBag.DLName = dlname;
        ViewBag.DLPhoneNo = dlphoneno;
        ViewBag.DLEmail = dlemail;
        ViewBag.FlagActive = flagactive;
        ViewBag.Page = page;
        ViewBag.PageSize = pageSize;
        ViewBag.Total = total;
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        return View("~/Views/Mst_Dealer/Index.cshtml", items);
    }

    [HttpPost("/Mst_Dealer/Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MstDealerReq req)
    {
        var (ok, msg, _) = await w3.CreateDealerAsync(new MstDealer
        {
            DLCode = req.DLCode ?? "",
            DLCodeParent = req.DLCodeParent,
            NetworkID = req.NetworkID,
            DLBUCode = req.DLBUCode,
            DLBUPattern = req.DLBUPattern,
            DLLevel = req.DLLevel,
            ProvinceCode = req.ProvinceCode,
            DLName = req.DLName ?? "",
            DLType = req.DLType,
            DLAddress = req.DLAddress,
            DLPresentBy = req.DLPresentBy,
            DLGovIDNumber = req.DLGovIDNumber,
            DLEmail = req.DLEmail,
            DLPhoneNo = req.DLPhoneNo,
            FlagActive = req.FlagActive ?? "true"
        }, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/Mst_Dealer/Edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string dlcode, MstDealerPatch patch)
    {
        var (ok, msg, _) = await w3.UpdateDealerAsync(dlcode, patch, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/Mst_Dealer/Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string dlcode)
    {
        var (ok, msg) = await w3.DeleteDealerAsync(dlcode);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }
}

// 6. Port 1:1 Mst_Department/Index.cshtml — Mst_Department
public class MstDepartmentController(ITurboBWave3Service w3, ITvanService tvan) : Controller
{
    [HttpGet("/Mst_Department")]
    [HttpGet("/Mst_Department/Index")]
    public async Task<IActionResult> Index(string? mst = null, string? departmentCode = null, string? departmentName = null, string? flagActive = null, int page = 1, int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 5, 100);
        var (items, total) = await w3.SearchDepartmentsAsync(mst, departmentCode, departmentName, flagActive, page, pageSize);
        ViewBag.Nnts = await tvan.NntsAsync();
        ViewBag.MST = mst;
        ViewBag.DepartmentCode = departmentCode;
        ViewBag.DepartmentName = departmentName;
        ViewBag.FlagActive = flagActive;
        ViewBag.Page = page;
        ViewBag.PageSize = pageSize;
        ViewBag.Total = total;
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        return View("~/Views/Mst_Department/Index.cshtml", items);
    }

    [HttpPost("/Mst_Department/Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MstDepartmentReq req)
    {
        var (ok, msg, _) = await w3.CreateDepartmentAsync(new MstDepartment
        {
            DepartmentCode = req.DepartmentCode ?? "",
            NetworkID = req.NetworkID,
            DepartmentCodeParent = req.DepartmentCodeParent,
            DepartmentBUCode = req.DepartmentBUCode,
            DepartmentBUPattern = req.DepartmentBUPattern,
            DepartmentLevel = req.DepartmentLevel,
            MST = req.MST,
            DepartmentName = req.DepartmentName ?? "",
            FlagActive = req.FlagActive ?? "true"
        }, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/Mst_Department/Edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string departmentCode, MstDepartmentPatch patch)
    {
        var (ok, msg, _) = await w3.UpdateDepartmentAsync(departmentCode, patch, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/Mst_Department/Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string departmentCode)
    {
        var (ok, msg) = await w3.DeleteDepartmentAsync(departmentCode);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }
}

// 7. Port 1:1 Mst_Country/Index.cshtml — Mst_Country
public class MstCountryController(ITurboBWave3Service w3) : Controller
{
    [HttpGet("/Mst_Country")]
    [HttpGet("/Mst_Country/Index")]
    public async Task<IActionResult> Index(string? countryCode = null, string? countryName = null, string? flagActive = null, int page = 1, int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 5, 100);
        var (items, total) = await w3.SearchCountriesAsync(countryCode, countryName, flagActive, page, pageSize);
        ViewBag.CountryCode = countryCode;
        ViewBag.CountryName = countryName;
        ViewBag.FlagActive = flagActive;
        ViewBag.Page = page;
        ViewBag.PageSize = pageSize;
        ViewBag.Total = total;
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        return View("~/Views/Mst_Country/Index.cshtml", items);
    }

    [HttpPost("/Mst_Country/Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string countryCode, string countryName, string? flagActive = "true")
    {
        var (ok, msg, _) = await w3.CreateCountryAsync(new MstCountry
        {
            CountryCode = countryCode,
            CountryName = countryName,
            FlagActive = flagActive ?? "true"
        }, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/Mst_Country/Edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string countryCode, string countryName, string? flagActive = null)
    {
        var (ok, msg, _) = await w3.UpdateCountryAsync(countryCode, new MstCountryPatch
        {
            CountryName = countryName,
            FlagActive = flagActive
        }, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/Mst_Country/Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string countryCode)
    {
        var (ok, msg) = await w3.DeleteCountryAsync(countryCode);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }
}

// 8. Port 1:1 Mst_NNTType/Index.cshtml — Mst_NNTType
public class MstNntTypeController(ITurboBWave3Service w3) : Controller
{
    [HttpGet("/Mst_NNTType")]
    [HttpGet("/Mst_NNTType/Index")]
    public async Task<IActionResult> Index(string? nnttype = null, string? nnttypename = null, string? flagactive = null, int page = 1, int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 5, 100);
        var (items, total) = await w3.SearchNntTypesAsync(nnttype, nnttypename, flagactive, page, pageSize);
        ViewBag.NNTType = nnttype;
        ViewBag.NNTTypeName = nnttypename;
        ViewBag.FlagActive = flagactive;
        ViewBag.Page = page;
        ViewBag.PageSize = pageSize;
        ViewBag.Total = total;
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        return View("~/Views/Mst_NNTType/Index.cshtml", items);
    }

    [HttpPost("/Mst_NNTType/Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string nntType, string nntTypeName, string? flagActive = "true")
    {
        var (ok, msg, _) = await w3.CreateNntTypeAsync(new MstNntType
        {
            NNTType = nntType,
            NNTTypeName = nntTypeName,
            FlagActive = flagActive ?? "true"
        }, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/Mst_NNTType/Edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string nntType, string nntTypeName, string? flagActive = null)
    {
        var (ok, msg, _) = await w3.UpdateNntTypeAsync(nntType, new MstNntTypePatch
        {
            NNTTypeName = nntTypeName,
            FlagActive = flagActive
        }, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/Mst_NNTType/Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string nntType)
    {
        var (ok, msg) = await w3.DeleteNntTypeAsync(nntType);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }
}

// 9. Port 1:1 Mst_CustomerNNTType/Index.cshtml — Mst_CustomerNNTType
public class MstCustomerNntTypeController(ITurboBWave3Service w3) : Controller
{
    [HttpGet("/Mst_CustomerNNTType")]
    [HttpGet("/Mst_CustomerNNTType/Index")]
    public async Task<IActionResult> Index(string? cusnnttype = null, string? cusnnttypename = null, string? flagactive = null, int page = 1, int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 5, 100);
        var (items, total) = await w3.SearchCustomerNntTypesAsync(cusnnttype, cusnnttypename, flagactive, page, pageSize);
        ViewBag.CustomerNNTType = cusnnttype;
        ViewBag.CustomerNNTTypeName = cusnnttypename;
        ViewBag.FlagActive = flagactive;
        ViewBag.Page = page;
        ViewBag.PageSize = pageSize;
        ViewBag.Total = total;
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        return View("~/Views/Mst_CustomerNNTType/Index.cshtml", items);
    }

    [HttpPost("/Mst_CustomerNNTType/Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MstCustomerNntTypeReq req)
    {
        var (ok, msg, _) = await w3.CreateCustomerNntTypeAsync(new MstCustomerNntType
        {
            CustomerNNTType = req.CustomerNNTType ?? "",
            NetworkID = req.NetworkID,
            CustomerNNTTypeName = req.CustomerNNTTypeName ?? "",
            Remark = req.Remark,
            FlagActive = req.FlagActive ?? "true"
        }, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/Mst_CustomerNNTType/Edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string customerNntType, MstCustomerNntTypePatch patch)
    {
        var (ok, msg, _) = await w3.UpdateCustomerNntTypeAsync(customerNntType, patch, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/Mst_CustomerNNTType/Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string customerNntType)
    {
        var (ok, msg) = await w3.DeleteCustomerNntTypeAsync(customerNntType);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }
}

// 10. Port 1:1 Sys_User/Index.cshtml — Sys_User
public class SysUserIndexController(ITurboBWave3Service w3, ITurboBService tb, ITvanService tvan) : Controller
{
    private static string FlagStr(string? v) => (v is "true" or "1" or "on") ? "1" : "0";

    [HttpGet("/Sys_User")]
    [HttpGet("/Sys_User/Index")]
    public async Task<IActionResult> Index(string? username = null, string? flagactive = null, int page = 1, int RecordCount = 15)
    {
        page = Math.Max(1, page);
        var pageSize = Math.Clamp(RecordCount, 5, 100);
        var (items, total) = await w3.SearchSysUsersPagedAsync(username, flagactive, page, pageSize);
        var (depts, _) = await w3.SearchDepartmentsAsync(null, null, null, "1", 1, 200);
        ViewBag.Nnts = await tvan.NntsAsync();
        ViewBag.Departments = depts;
        ViewBag.UserName = username;
        ViewBag.FlagActive = flagactive;
        ViewBag.Page = page;
        ViewBag.PageSize = pageSize;
        ViewBag.Total = total;
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        return View("~/Views/Sys_User/Index.cshtml", items);
    }

    [HttpPost("/Sys_User/Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SysUserCreateFormReq req)
    {
        var (ok, msg, _) = await tb.CreateSysUserAsync(new SysUserAccount
        {
            UserCode = req.UserCode ?? "",
            NetworkID = req.NetworkID,
            UserName = req.UserName ?? "",
            PhoneNo = req.PhoneNo,
            EMail = string.IsNullOrWhiteSpace(req.EMail) ? req.UserCode : req.EMail,
            MST = req.MST,
            OrganCode = req.OrganCode,
            DepartmentCode = req.DepartmentCode,
            Position = req.Position,
            UUID = req.UUID,
            FlagDLAdmin = FlagStr(req.FlagDLAdmin),
            FlagSysAdmin = FlagStr(req.FlagSysAdmin),
            FlagNNTAdmin = FlagStr(req.FlagNNTAdmin),
            FlagActive = FlagStr(req.FlagActive ?? "true"),
            FlagBG = FlagStr(req.FlagBG),
            ACId = req.ACId,
            ACAvatar = req.ACAvatar,
            ACEmail = req.ACEmail,
            ACLanguage = req.ACLanguage,
            ACName = req.ACName,
            ACPhone = req.ACPhone,
            ACTimeZone = req.ACTimeZone,
            MoOrganCode = req.MoOrganCode,
            MoOrganName = req.MoOrganName,
            MdeptDepartmentCode = req.MdeptDepartmentCode,
            MdeptDepartmentName = req.MdeptDepartmentName,
            MnntOrgID = req.MnntOrgID,
            CustomerCodeSys = req.CustomerCodeSys
        }, req.Password ?? "123456", User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/Sys_User/Edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string userCode, SysUserPatch patch)
    {
        if (patch.FlagNNTAdmin != null) patch.FlagNNTAdmin = FlagStr(patch.FlagNNTAdmin);
        if (patch.FlagSysAdmin != null) patch.FlagSysAdmin = FlagStr(patch.FlagSysAdmin);
        if (patch.FlagDLAdmin != null) patch.FlagDLAdmin = FlagStr(patch.FlagDLAdmin);
        if (patch.FlagActive != null) patch.FlagActive = FlagStr(patch.FlagActive);
        var (ok, msg, _) = await tb.UpdateSysUserAsync(userCode, patch, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/Sys_User/Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string userCode)
    {
        var (ok, msg) = await w3.DeleteSysUserAsync(userCode);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }
}

// 11. Port 1:1 Sys_Group/Index.cshtml — Sys_Group
public class SysGroupIndexController(ITurboBWave3Service w3, ITurboBService tb, ITvanService tvan) : Controller
{
    [HttpGet("/Sys_Group")]
    [HttpGet("/Sys_Group/Index")]
    public async Task<IActionResult> Index(string? groupname = null, string? flagactive = null, int page = 1, int RecordCount = 15)
    {
        page = Math.Max(1, page);
        var pageSize = Math.Clamp(RecordCount, 5, 100);
        var (items, total) = await w3.SearchSysGroupsPagedAsync(groupname, flagactive, page, pageSize);
        ViewBag.Nnts = await tvan.NntsAsync();
        ViewBag.GroupName = groupname;
        ViewBag.FlagActive = flagactive;
        ViewBag.Page = page;
        ViewBag.PageSize = pageSize;
        ViewBag.Total = total;
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        return View("~/Views/Sys_Group/Index.cshtml", items);
    }

    [HttpPost("/Sys_Group/Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string groupCode, string groupName, string? mst = null, string? flagActive = "true")
    {
        var (ok, msg, _) = await tb.CreateSysGroupAsync(new SysGroup
        {
            GroupCode = groupCode,
            GroupName = groupName,
            MST = mst,
            FlagActive = (flagActive is "true" or "1") ? "1" : "0"
        }, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/Sys_Group/Edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string groupCode, string? groupName = null, string? mst = null, string? flagActive = null)
    {
        var flag = flagActive == null ? null : ((flagActive is "true" or "1") ? "1" : "0");
        var (ok, msg, _) = await tb.UpdateSysGroupAsync(groupCode, new SysGroupPatch
        {
            GroupName = groupName,
            MST = mst,
            FlagActive = flag
        }, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/Sys_Group/Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string groupCode)
    {
        var (ok, msg) = await w3.DeleteSysGroupAsync(groupCode);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }
}

// 12. Port 1:1 Sys_Modules/Index.cshtml — Sys_Modules
public class SysModulesController(ITurboBWave3Service w3) : Controller
{
    [HttpGet("/Sys_Modules")]
    [HttpGet("/Sys_Modules/Index")]
    public async Task<IActionResult> Index(string? solutionCode = "idocNet.TVAN.HDDT", string? q = null, string? flagActive = null, int page = 1, int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 5, 100);
        var (items, total) = await w3.SearchSysModulesAsync(solutionCode, q, flagActive, page, pageSize);
        ViewBag.SolutionCode = string.IsNullOrWhiteSpace(solutionCode) ? "idocNet.TVAN.HDDT" : solutionCode;
        ViewBag.SolutionName = "Giải pháp Hóa đơn điện tử";
        ViewBag.Q = q;
        ViewBag.FlagActive = flagActive;
        ViewBag.Page = page;
        ViewBag.PageSize = pageSize;
        ViewBag.Total = total;
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        return View("~/Views/Sys_Modules/Index.cshtml", items);
    }

    [HttpPost("/Sys_Modules/Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SysModuleReq req)
    {
        var (ok, msg, _) = await w3.CreateSysModuleAsync(new SysModule
        {
            ModuleCode = req.ModuleCode ?? "",
            NetworkID = req.NetworkID,
            SolutionCode = req.SolutionCode ?? "idocNet.TVAN.HDDT",
            SolutionName = req.SolutionName ?? "Giải pháp Hóa đơn điện tử",
            ModuleName = req.ModuleName ?? "",
            Description = req.Description,
            QtyInvoice = req.QtyInvoice ?? 0,
            ValCapacity = req.ValCapacity ?? 0,
            FlagActive = req.FlagActive ?? "true"
        }, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/Sys_Modules/Edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string moduleCode, SysModulePatch patch)
    {
        var (ok, msg, _) = await w3.UpdateSysModuleAsync(moduleCode, patch, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/Sys_Modules/ActiveModule")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ActiveModule(string moduleCode)
    {
        var (ok, msg, _) = await w3.SetSysModuleActiveAsync(moduleCode, "1", User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/Sys_Modules/InactiveModule")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> InactiveModule(string moduleCode)
    {
        var (ok, msg, _) = await w3.SetSysModuleActiveAsync(moduleCode, "0", User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/Sys_Modules/Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string moduleCode)
    {
        var (ok, msg) = await w3.DeleteSysModuleAsync(moduleCode);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("/Sys_Modules/GetSysObject")]
    public async Task<IActionResult> GetSysObject(string? moduleCode = null)
    {
        var (modules, _) = await w3.SearchSysModulesAsync(null, null, null, 1, 200);
        var code = string.IsNullOrWhiteSpace(moduleCode) ? (modules.FirstOrDefault()?.ModuleCode ?? "TVAN_CORE") : moduleCode.Trim();
        var (objs, selected) = await w3.GetObjectsForModuleAsync(code);
        ViewBag.Modules = modules;
        ViewBag.ModuleCode = code;
        ViewBag.SelectedObjectCodes = selected;
        return View("~/Views/Sys_Modules/GetSysObject.cshtml", objs);
    }

    [HttpPost("/Sys_Modules/SaveSysObject")]
    [HttpPost("/Sys_Modules/SaveObjectInModules")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSysObject(string moduleCode, List<string>? selectedObjectCodes = null)
    {
        var (ok, msg) = await w3.SaveObjectsInModuleAsync(moduleCode, selectedObjectCodes ?? new(), User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(GetSysObject), new { moduleCode });
    }
}
