using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using MiniTVAN.Models;
using MiniTVAN.Services;

namespace MiniTVAN.Controllers;

// 1. Port 1:1 idN.TVAN.Web/Views/Mst_GuiTongHop/BindData_InvoiceGTH.cshtml — InvoiceGTH
public class Mst_GuiTongHopController(ITurboBService tb) : Controller
{
    [HttpGet("/Mst_GuiTongHop/BindData_InvoiceGTH")]
    public async Task<IActionResult> BindData_InvoiceGTH(
        string? lkdlieu = null, string? kdlieu = null, string? tThai = null, string? mst = null, string? q = null,
        int page = 1, int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 5, 100);
        var (ok, msg, allItems, bslThu) = await tb.GetInvoiceGthAsync(lkdlieu, kdlieu, tThai, mst, q);
        if (!ok) TempData["Error"] = msg;

        var total = allItems.Count;
        var paged = allItems.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        ViewBag.LKDLieu = lkdlieu;
        ViewBag.KDLieu = kdlieu;
        ViewBag.TThai = tThai;
        ViewBag.Mst = mst;
        ViewBag.Q = q;
        ViewBag.BSLThu = bslThu;
        ViewBag.ItemsCount = total;
        ViewBag.Page = page;
        ViewBag.PageSize = pageSize;
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        return View("~/Views/Mst_GuiTongHop/BindData_InvoiceGTH.cshtml", paged);
    }

    [HttpPost("/Mst_GuiTongHop/Invoice_Invoice_BTH")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Invoice_Invoice_BTH(string? lkdlieu, string? kdlieu)
    {
        var (ok, msg, items, bslThu) = await tb.GetInvoiceGthAsync(lkdlieu, kdlieu);
        if (!ok) return BadRequest(new { Success = false, Detail = msg });
        return Json(new { Success = true, ItemsCount = items.Count, BSLThu = bslThu, Items = items });
    }

    [HttpPost("/Mst_GuiTongHop/CreateInvoiceGTH")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateInvoiceGTH(InvoiceGthItem form)
    {
        var (ok, msg, _) = await tb.CreateInvoiceGthAsync(form);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(BindData_InvoiceGTH), new { lkdlieu = form.LKDLieu, kdlieu = form.KDLieu });
    }
}

// 2. Port 1:1 idN.TVAN.Web/Views/Sys_User/ChangePassword.cshtml — Sys_User
public class Sys_UserController(ITurboBService tb) : Controller
{
    [HttpGet("/Sys_User/ChangePassword")]
    public async Task<IActionResult> ChangePassword(string? usercode = null)
    {
        var users = await tb.GetSysUsersAsync("1");
        ViewBag.Users = users;
        ViewBag.SelectedUserCode = string.IsNullOrWhiteSpace(usercode) ? users.FirstOrDefault()?.UserCode ?? "" : usercode.Trim();
        return View("~/Views/Sys_User/ChangePassword.cshtml");
    }

    [HttpPost("/Sys_User/ChangePassword")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(
        string? usercode, string? userPasswordPU, string? userPasswordNewPU, string? confirmUserPasswordNewPU)
    {
        var actor = User?.Identity?.Name ?? "admin";
        var uc = string.IsNullOrWhiteSpace(usercode) ? "admin@dongdo.vn" : usercode.Trim();
        var (ok, msg) = await tb.ChangePasswordAsync(uc, userPasswordPU ?? "", userPasswordNewPU ?? "", confirmUserPasswordNewPU ?? "", actor);

        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
        {
            return Json(new { Success = ok, Messages = new[] { msg }, Detail = ok ? null : msg, RedirectUrl = "/Sys_User/ChangePassword" });
        }
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(ChangePassword), new { usercode = uc });
    }
}

// 3. Port 1:1 idN.TVAN.Web/Views/Sys_Access/GetFunction.cshtml — Sys_Access
public class Sys_AccessController(ITurboBService tb) : Controller
{
    [HttpGet("/Sys_Access/GetFunction")]
    [HttpPost("/Sys_Access/GetFunction")]
    public async Task<IActionResult> GetFunction(string? objectcode = null, string? q = null)
    {
        var allObjs = await tb.GetSysObjectsAsync(null, "1");
        var menus = allObjs.Where(o => string.Equals(o.ObjectType, "MENU", StringComparison.OrdinalIgnoreCase)).ToList();
        var menuCode = string.IsNullOrWhiteSpace(objectcode) ? menus.FirstOrDefault()?.ObjectCode ?? "MENU_GUI_TONG_HOP" : objectcode.Trim();
        var (funcs, selected) = await tb.GetFunctionsForMenuAsync(menuCode);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            funcs = funcs.Where(f =>
                f.ObjectCode.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                f.ObjectName.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        ViewBag.Menus = menus;
        ViewBag.ObjectCode = menuCode;
        ViewBag.SelectedList = selected;
        ViewBag.Q = q;
        return View("~/Views/Sys_Access/GetFunction.cshtml", funcs);
    }

    [HttpPost("/Sys_Access/SaveFuncObjectInMenu")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveFuncObjectInMenu(string? menuCode, List<string>? selectedFuncCodes, string? model = null)
    {
        var mc = menuCode;
        var funcs = selectedFuncCodes ?? new List<string>();
        if (!string.IsNullOrWhiteSpace(model))
        {
            using var doc = JsonDocument.Parse(model);
            if (doc.RootElement.TryGetProperty("MenuCode", out var mProp)) mc = mProp.GetString();
            if (doc.RootElement.TryGetProperty("Lst_FuncCode", out var fProp) && fProp.ValueKind == JsonValueKind.Array)
                funcs = fProp.EnumerateArray().Select(e => e.GetString() ?? "").Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
        }

        var (ok, msg) = await tb.SaveFuncObjectInMenuAsync(mc ?? "", funcs, User?.Identity?.Name ?? "admin");
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest" || !string.IsNullOrWhiteSpace(model))
            return Json(new { Success = ok, Title = msg, Detail = ok ? null : msg });

        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(GetFunction), new { objectcode = mc });
    }
}

// 4 & 5. Port 1:1 idN.TVAN.Web/Views/Sys_Group/GetSysObject.cshtml & GetSysUser.cshtml
public class Sys_GroupController(ITurboBService tb) : Controller
{
    [HttpGet("/Sys_Group/GetSysObject")]
    [HttpPost("/Sys_Group/GetSysObject")]
    public async Task<IActionResult> GetSysObject(string? groupcode = null, string? q = null)
    {
        var groups = await tb.GetSysGroupsAsync("1");
        var gc = string.IsNullOrWhiteSpace(groupcode) ? groups.FirstOrDefault()?.GroupCode ?? "GRP_ADMIN" : groupcode.Trim();
        var (objs, selected) = await tb.GetSysObjectsForGroupAsync(gc);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            objs = objs.Where(o =>
                o.ObjectCode.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                o.ObjectName.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        ViewBag.Groups = groups;
        ViewBag.GroupCode = gc;
        ViewBag.SelectedObjectCodes = selected;
        ViewBag.Q = q;
        return View("~/Views/Sys_Group/GetSysObject.cshtml", objs);
    }

    [HttpPost("/Sys_Group/SaveObjectInGroup")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveObjectInGroup(string? groupCode, List<string>? selectedObjectCodes, string? model = null)
    {
        var gc = groupCode;
        var codes = selectedObjectCodes ?? new List<string>();
        if (!string.IsNullOrWhiteSpace(model))
        {
            using var doc = JsonDocument.Parse(model);
            if (doc.RootElement.TryGetProperty("Sys_Group", out var gProp) && gProp.TryGetProperty("GroupCode", out var gcProp))
                gc = gcProp.GetString();
            if (doc.RootElement.TryGetProperty("Lst_Sys_Access", out var aProp) && aProp.ValueKind == JsonValueKind.Array)
                codes = aProp.EnumerateArray()
                    .Select(e => e.TryGetProperty("ObjectCode", out var oc) ? oc.GetString() ?? "" : "")
                    .Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
        }

        var (ok, msg) = await tb.SaveObjectInGroupAsync(gc ?? "", codes, User?.Identity?.Name ?? "admin");
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest" || !string.IsNullOrWhiteSpace(model))
            return Json(new { Success = ok, Title = msg, Detail = ok ? null : msg });

        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(GetSysObject), new { groupcode = gc });
    }

    [HttpGet("/Sys_Group/GetSysUser")]
    [HttpPost("/Sys_Group/GetSysUser")]
    public async Task<IActionResult> GetSysUser(string? groupcode = null, string? q = null)
    {
        var groups = await tb.GetSysGroupsAsync("1");
        var gc = string.IsNullOrWhiteSpace(groupcode) ? groups.FirstOrDefault()?.GroupCode ?? "GRP_ADMIN" : groupcode.Trim();
        var (users, selected) = await tb.GetSysUsersForGroupAsync(gc);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            users = users.Where(u =>
                u.UserCode.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                u.UserName.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        ViewBag.Groups = groups;
        ViewBag.GroupCode = gc;
        ViewBag.SelectedUserCodes = selected;
        ViewBag.Q = q;
        return View("~/Views/Sys_Group/GetSysUser.cshtml", users);
    }

    [HttpPost("/Sys_Group/SaveUserInGroup")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveUserInGroup(string? groupCode, List<string>? selectedUserCodes, string? model = null)
    {
        var gc = groupCode;
        var users = selectedUserCodes ?? new List<string>();
        if (!string.IsNullOrWhiteSpace(model))
        {
            using var doc = JsonDocument.Parse(model);
            if (doc.RootElement.TryGetProperty("Sys_Group", out var gProp) && gProp.TryGetProperty("GroupCode", out var gcProp))
                gc = gcProp.GetString();
            if (doc.RootElement.TryGetProperty("Lst_Sys_UserInGroup", out var uProp) && uProp.ValueKind == JsonValueKind.Array)
                users = uProp.EnumerateArray()
                    .Select(e => e.TryGetProperty("UserCode", out var uc) ? uc.GetString() ?? "" : "")
                    .Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
        }

        var (ok, msg) = await tb.SaveUserInGroupAsync(gc ?? "", users, User?.Identity?.Name ?? "admin");
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest" || !string.IsNullOrWhiteSpace(model))
            return Json(new { Success = ok, Title = msg, Detail = ok ? null : msg });

        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(GetSysUser), new { groupcode = gc });
    }
}

// 6 & 8. Port 1:1 idN.TVAN.Web/Views/LoadData/LoadMst_District.cshtml & LoadMst_GovTaxID.cshtml
public class LoadDataController(ITurboBService tb) : Controller
{
    [HttpGet("/LoadData/LoadMst_District")]
    [HttpPost("/LoadData/LoadMst_District")]
    public async Task<IActionResult> LoadMst_District(string? provincecode = "01", string? format = null)
    {
        var items = await tb.LoadMstDistrictAsync(provincecode, inSolution: false, requireProvince: !string.IsNullOrEmpty(provincecode));
        if (string.Equals(format, "fragment", StringComparison.OrdinalIgnoreCase))
        {
            ViewBag.FragmentOnly = true;
            return PartialView("~/Views/LoadData/LoadMst_District.cshtml", items);
        }
        ViewBag.ProvinceCode = provincecode;
        return View("~/Views/LoadData/LoadMst_District.cshtml", items);
    }

    [HttpPost("/LoadData/CreateMst_District")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateMst_District(MstDistrict form)
    {
        var (ok, msg, _) = await tb.CreateMstDistrictAsync(form, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadMst_District), new { provincecode = form.ProvinceCode });
    }

    [HttpGet("/LoadData/LoadMst_GovTaxID")]
    [HttpPost("/LoadData/LoadMst_GovTaxID")]
    public async Task<IActionResult> LoadMst_GovTaxID(string? provincecode = "01", string? districtcode = "0101", string? format = null)
    {
        var items = await tb.LoadMstGovTaxIdAsync(provincecode, districtcode, inSolution: false, requireDistrict: true);
        if (string.Equals(format, "fragment", StringComparison.OrdinalIgnoreCase))
        {
            ViewBag.FragmentOnly = true;
            return PartialView("~/Views/LoadData/LoadMst_GovTaxID.cshtml", items);
        }
        ViewBag.ProvinceCode = provincecode;
        ViewBag.DistrictCode = districtcode;
        return View("~/Views/LoadData/LoadMst_GovTaxID.cshtml", items);
    }

    [HttpPost("/LoadData/CreateMst_GovTaxID")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateMst_GovTaxID(MstGovTaxId form)
    {
        var (ok, msg, _) = await tb.CreateMstGovTaxIdAsync(form, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadMst_GovTaxID), new { provincecode = form.ProvinceCode, districtcode = form.DistrictCode });
    }
}

// 7 & 9. Port 1:1 idN.TVAN.Web/Views/AdminBase/LoadMst_DistrictInSolution.cshtml & LoadMst_GovTaxIDInSolution.cshtml
public class AdminBaseController(ITurboBService tb) : Controller
{
    [HttpGet("/AdminBase/LoadMst_DistrictInSolution")]
    [HttpPost("/AdminBase/LoadMst_DistrictInSolution")]
    public async Task<IActionResult> LoadMst_DistrictInSolution(string? provincecode = "01", string? format = null)
    {
        var items = await tb.LoadMstDistrictAsync(provincecode, inSolution: true, requireProvince: !string.IsNullOrEmpty(provincecode));
        if (string.Equals(format, "fragment", StringComparison.OrdinalIgnoreCase))
        {
            ViewBag.FragmentOnly = true;
            return PartialView("~/Views/AdminBase/LoadMst_DistrictInSolution.cshtml", items);
        }
        ViewBag.ProvinceCode = provincecode;
        return View("~/Views/AdminBase/LoadMst_DistrictInSolution.cshtml", items);
    }

    [HttpGet("/AdminBase/LoadMst_GovTaxIDInSolution")]
    [HttpPost("/AdminBase/LoadMst_GovTaxIDInSolution")]
    public async Task<IActionResult> LoadMst_GovTaxIDInSolution(string? provincecode = "01", string? districtcode = "0101", string? format = null)
    {
        var items = await tb.LoadMstGovTaxIdAsync(provincecode, districtcode, inSolution: true, requireDistrict: true);
        if (string.Equals(format, "fragment", StringComparison.OrdinalIgnoreCase))
        {
            ViewBag.FragmentOnly = true;
            return PartialView("~/Views/AdminBase/LoadMst_GovTaxIDInSolution.cshtml", items);
        }
        ViewBag.ProvinceCode = provincecode;
        ViewBag.DistrictCode = districtcode;
        return View("~/Views/AdminBase/LoadMst_GovTaxIDInSolution.cshtml", items);
    }
}

// 10. Port 1:1 idN.TVAN.WebAdmin/Views/Report/RptSv_Rpt_InvoiceSummary_01.cshtml — RptSv_Rpt_InvoiceSummary_01
public class WebAdminReportController(ITurboBService tb) : Controller
{
    [HttpGet("/Report/RptSv_Rpt_InvoiceSummary_01")]
    [HttpGet("/WebAdmin/Report/RptSv_Rpt_InvoiceSummary_01")]
    public async Task<IActionResult> RptSv_Rpt_InvoiceSummary_01(
        string? fromdate = null, string? todate = null, string? mst = null, string init = "search",
        int page = 1, int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 5, 100);
        var (ok, msg, allRows) = await tb.GetRptInvoiceSummary01Async(fromdate, todate, mst);
        if (!ok) TempData["Error"] = msg;

        var total = allRows.Count;
        var paged = allRows.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        ViewBag.FromDate = fromdate;
        ViewBag.ToDate = todate;
        ViewBag.Mst = mst;
        ViewBag.Init = init;
        ViewBag.Page = page;
        ViewBag.PageSize = pageSize;
        ViewBag.TotalCount = total;
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        return View("~/Views/Report/RptSv_Rpt_InvoiceSummary_01.cshtml", paged);
    }

    [HttpPost("/Report/CreateRptSv_InvoiceSummary_01")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateRptSv_InvoiceSummary_01(RptSvInvoiceSummary01 form)
    {
        var (ok, msg, _) = await tb.CreateRptInvoiceSummary01Async(form, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(RptSv_Rpt_InvoiceSummary_01), new { fromdate = form.Month, todate = form.Month, mst = form.MST, init = "search" });
    }
}
