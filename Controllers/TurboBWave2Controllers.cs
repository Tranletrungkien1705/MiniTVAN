using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using MiniTVAN.Models;
using MiniTVAN.Services;

namespace MiniTVAN.Controllers;

// 1, 2, 3. Port 1:1 Mst_NNT/ListNNT.cshtml, StopService.cshtml, CKS.cshtml — Mst_NNT
public class MstNntWave2Controller(ITurboBWave2Service w2, ITvanService tvan) : Controller
{
    [HttpGet("/Mst_NNT/ListNNT")]
    public async Task<IActionResult> ListNNT(
        string? dlcode = null, string? mst = null, string? nntfullname = null,
        string? contactemail = null, string? contactphone = null, string? flagactive = null,
        int page = 1, int pageSize = 15)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 5, 100);
        var (allItems, dealers) = await w2.SearchNntListAsync(dlcode, mst, nntfullname, contactemail, contactphone, flagactive);
        var total = allItems.Count;
        var paged = allItems.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        ViewBag.Dealers = dealers;
        ViewBag.DLCode = dlcode;
        ViewBag.MST = mst;
        ViewBag.NNTFullName = nntfullname;
        ViewBag.ContactEmail = contactemail;
        ViewBag.ContactPhone = contactphone;
        ViewBag.FlagActive = flagactive;
        ViewBag.ItemsCount = total;
        ViewBag.Page = page;
        ViewBag.PageSize = pageSize;
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        return View("~/Views/Mst_NNT/ListNNT.cshtml", paged);
    }

    [HttpPost("/Mst_NNT/DeleteNNT")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteNNT(string mst)
    {
        var (ok, msg) = await w2.SoftDeleteNntByMstAsync(mst, User?.Identity?.Name ?? "admin");
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            return Json(new { Success = ok, Messages = new[] { msg }, Detail = ok ? null : msg });
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(ListNNT));
    }

    [HttpGet("/Mst_NNT/ExportidnAdmin")]
    [HttpPost("/Mst_NNT/ExportidnAdmin")]
    public async Task<IActionResult> ExportidnAdmin(
        string? dlcode = null, string? mst = null, string? nntfullname = null,
        string? contactemail = null, string? contactphone = null, string? flagactive = null)
    {
        var (items, _) = await w2.SearchNntListAsync(dlcode, mst, nntfullname, contactemail, contactphone, flagactive);
        var sb = new StringBuilder();
        sb.AppendLine("MST,NNTFullName,NNTAddress,DistrictName,ProvinceName,ContactName,ContactEmail,ContactPhone,DLCode,FlagActive");
        foreach (var it in items)
        {
            static string Csv(string? v) => $"\"{(v ?? "").Replace("\"", "\"\"")}\"";
            sb.AppendLine(string.Join(",", Csv(it.MST), Csv(it.NNTFullName), Csv(it.NNTAddress), Csv(it.DistrictName), Csv(it.ProvinceName), Csv(it.ContactName), Csv(it.ContactEmail), Csv(it.ContactPhone), Csv(it.DLCode), Csv(it.FlagActive)));
        }
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray(), "text/csv; charset=utf-8", "Mst_NNT_List.csv");
    }

    [HttpGet("/Mst_NNT/StopService")]
    public async Task<IActionResult> StopService(string? mst = null)
    {
        var nnts = await tvan.NntsAsync();
        var selectedMst = string.IsNullOrWhiteSpace(mst) ? nnts.FirstOrDefault()?.Mst ?? "0101243150" : mst.Trim();
        ViewBag.Nnts = nnts;
        ViewBag.SelectedMst = selectedMst;
        ViewBag.StopRequests = await w2.GetStopRequestsAsync(selectedMst);
        return View("~/Views/Mst_NNT/StopService.cshtml");
    }

    [HttpPost("/Mst_NNT/StopService")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StopService(string mst, string serviceStopReason, string? serviceStopDetails, string? reqStopDate = null)
    {
        var (ok, msg, item) = await w2.CreateStopRequestAsync(mst, serviceStopReason, serviceStopDetails ?? "", reqStopDate, User?.Identity?.Name ?? "admin");
        if (!ok)
        {
            TempData["Error"] = msg;
            return RedirectToAction(nameof(StopService), new { mst });
        }
        TempData["Success"] = msg;
        return RedirectToAction(nameof(CKS), new { mst = item!.MST, reason = item.ServiceStopReason, details = item.ServiceStopDetails });
    }

    [HttpGet("/Mst_NNT/CKS")]
    [HttpPost("/Mst_NNT/CKS")]
    public async Task<IActionResult> CKS(string? mst = null, string? reason = null, string? details = null, string? format = null)
    {
        var nnts = await tvan.NntsAsync();
        var selectedMst = string.IsNullOrWhiteSpace(mst) ? nnts.FirstOrDefault()?.Mst ?? "0101243150" : mst.Trim();
        var nnt = nnts.FirstOrDefault(n => n.Mst == selectedMst) ?? nnts.FirstOrDefault() ?? new Nnt { Mst = selectedMst, Name = selectedMst };
        var latestReq = (await w2.GetStopRequestsAsync(selectedMst)).FirstOrDefault();

        ViewBag.Nnts = nnts;
        ViewBag.SelectedNnt = nnt;
        ViewBag.ServiceStopReason = string.IsNullOrWhiteSpace(reason) ? latestReq?.ServiceStopReason ?? "1" : reason.Trim();
        ViewBag.ServiceStopDetails = string.IsNullOrWhiteSpace(details) ? latestReq?.ServiceStopDetails ?? "Đường truyền mạng không đảm bảo" : details.Trim();
        ViewBag.GovTaxName = latestReq?.GovTaxName ?? "Cục Thuế TP. Hà Nội";
        ViewBag.StopRequests = await w2.GetStopRequestsAsync(selectedMst);

        if (string.Equals(format, "fragment", StringComparison.OrdinalIgnoreCase))
            return PartialView("~/Views/Mst_NNT/CKS.cshtml");
        return View("~/Views/Mst_NNT/CKS.cshtml");
    }

    [HttpPost("/Mst_NNT/GetContent_XMLStopService")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GetContent_XMLStopService(string? mst, string? serviceStopReason, string? serviceStopDetails, string? model = null)
    {
        if (!string.IsNullOrWhiteSpace(model))
        {
            using var doc = JsonDocument.Parse(model);
            if (doc.RootElement.TryGetProperty("MST", out var m)) mst = m.GetString();
            if (doc.RootElement.TryGetProperty("ServiceStopReason", out var r)) serviceStopReason = r.GetString();
            if (doc.RootElement.TryGetProperty("ServiceStopDetails", out var d)) serviceStopDetails = d.GetString();
        }
        var (ok, msg, xml, _) = await w2.GenerateStopServiceXmlAsync(mst ?? "", serviceStopReason ?? "1", serviceStopDetails ?? "", User?.Identity?.Name ?? "admin");
        return Json(new { Success = ok, Detail = ok ? null : msg, data = xml });
    }

    [HttpPost("/Mst_NNT/SubmitCKS")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitCKS(string mst, string serviceStopReason, string serviceStopDetails, string? contentSigned = null, string? signatureSerial = null)
    {
        var (ok, msg, _) = await w2.SignAndSubmitStopServiceAsync(mst, serviceStopReason, serviceStopDetails, contentSigned, signatureSerial, User?.Identity?.Name ?? "admin");
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            return Json(new { Success = ok, Messages = new[] { msg }, Detail = ok ? null : msg, RedirectUrl = $"/Mst_NNT/CKS?mst={Uri.EscapeDataString(mst ?? "")}" });
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(CKS), new { mst });
    }
}

// 4. Port 1:1 Mst_GuiTongHop/ShowModalLogTruyenNhan.cshtml — Mst_GuiTongHopInfo
public class MstGuiTongHopWave2Controller(ITurboBWave2Service w2) : Controller
{
    [HttpGet("/Mst_GuiTongHop/ShowModalLogTruyenNhan")]
    [HttpPost("/Mst_GuiTongHop/ShowModalLogTruyenNhan")]
    public async Task<IActionResult> ShowModalLogTruyenNhan(
        string? lkdLieu = null, string? kdLieu = null, string? bslThu = null, string? orgID = null, string? format = null)
    {
        var items = await w2.GetGuiTongHopInfosAsync(lkdLieu, kdLieu, bslThu, orgID);
        ViewBag.LKDLieu = lkdLieu;
        ViewBag.KDLieu = kdLieu;
        ViewBag.BSLThu = bslThu;
        ViewBag.OrgID = orgID;
        ViewBag.FragmentOnly = string.Equals(format, "fragment", StringComparison.OrdinalIgnoreCase);
        if (ViewBag.FragmentOnly == true)
            return PartialView("~/Views/Mst_GuiTongHop/ShowModalLogTruyenNhan.cshtml", items);
        return View("~/Views/Mst_GuiTongHop/ShowModalLogTruyenNhan.cshtml", items);
    }

    [HttpPost("/Mst_GuiTongHop/CreateLogTruyenNhan")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateLogTruyenNhan(MstGuiTongHopInfo form)
    {
        var (ok, msg, _) = await w2.CreateGuiTongHopInfoAsync(form, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(ShowModalLogTruyenNhan), new { lkdLieu = form.LKDLieu, kdLieu = form.KDLieu });
    }
}

// 5. Port 1:1 WebAdmin/Views/LoadData/LoadMst_NNT.cshtml — Mst_NNT
public class LoadDataWave2Controller(ITurboBWave2Service w2) : Controller
{
    [HttpGet("/LoadData/LoadMst_NNT")]
    [HttpPost("/LoadData/LoadMst_NNT")]
    [HttpGet("/WebAdmin/LoadData/LoadMst_NNT")]
    public async Task<IActionResult> LoadMst_NNT(string? dlcode = null, string? mst = null, string? flagactive = "1", string? format = null)
    {
        var items = await w2.LoadMstNntAsync(dlcode, mst, flagactive);
        ViewBag.DLCode = dlcode;
        ViewBag.MST = mst;
        ViewBag.FlagActive = flagactive;
        if (string.Equals(format, "fragment", StringComparison.OrdinalIgnoreCase))
        {
            ViewBag.FragmentOnly = true;
            return PartialView("~/Views/LoadData/LoadMst_NNT.cshtml", items);
        }
        return View("~/Views/LoadData/LoadMst_NNT.cshtml", items);
    }
}

// 6. Port 1:1 Sys_Access/ShowDetailData.cshtml — Sys_Access
public class SysAccessWave2Controller(ITurboBWave2Service w2) : Controller
{
    [HttpGet("/Sys_Access/ShowDetailData")]
    [HttpPost("/Sys_Access/GetDetailData")]
    public async Task<IActionResult> ShowDetailData(string? objectcode = null, string? format = null)
    {
        var (menus, selectedCode, accesses) = await w2.GetSysAccessDetailAsync(objectcode);
        ViewBag.Menus = menus;
        ViewBag.ObjectCode = selectedCode;
        if (string.Equals(format, "fragment", StringComparison.OrdinalIgnoreCase))
        {
            ViewBag.FragmentOnly = true;
            return PartialView("~/Views/Sys_Access/ShowDetailData.cshtml", accesses);
        }
        return View("~/Views/Sys_Access/ShowDetailData.cshtml", accesses);
    }
}

// 7 & 8. Port 1:1 Sys_User/ShowPopupChangePassword.cshtml & ShowPopupChangePasswordCheckOld.cshtml — Sys_User
public class SysUserWave2Controller(ITurboBWave2Service w2, ITurboBService tb) : Controller
{
    [HttpGet("/Sys_User/ShowPopupChangePassword")]
    public async Task<IActionResult> ShowPopupChangePassword(string? usercode = null, string? format = null)
    {
        var users = await tb.GetSysUsersAsync("1");
        ViewBag.Users = users;
        ViewBag.UserCode = string.IsNullOrWhiteSpace(usercode) ? (users.FirstOrDefault()?.UserCode ?? "admin@dongdo.vn") : usercode.Trim();
        if (string.Equals(format, "fragment", StringComparison.OrdinalIgnoreCase))
        {
            ViewBag.FragmentOnly = true;
            return PartialView("~/Views/Sys_User/ShowPopupChangePassword.cshtml");
        }
        return View("~/Views/Sys_User/ShowPopupChangePassword.cshtml");
    }

    [HttpPost("/Sys_User/AdminChangePassword")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AdminChangePassword(string? usercode, string? passnew, string? confpass)
    {
        var uc = string.IsNullOrWhiteSpace(usercode) ? "admin@dongdo.vn" : usercode.Trim();
        var (ok, msg) = await w2.AdminChangePasswordAsync(uc, passnew ?? "", confpass ?? "", User?.Identity?.Name ?? "admin");
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            return Json(new { Success = ok, Messages = new[] { msg }, Detail = ok ? null : msg, RedirectUrl = "/Sys_User/ShowPopupChangePassword" });
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(ShowPopupChangePassword), new { usercode = uc });
    }

    [HttpGet("/Sys_User/ShowPopupChangePasswordCheckOld")]
    public async Task<IActionResult> ShowPopupChangePasswordCheckOld(string? usercode = null, string? format = null)
    {
        var users = await tb.GetSysUsersAsync("1");
        ViewBag.Users = users;
        ViewBag.UserCode = string.IsNullOrWhiteSpace(usercode) ? (users.FirstOrDefault()?.UserCode ?? "admin@dongdo.vn") : usercode.Trim();
        if (string.Equals(format, "fragment", StringComparison.OrdinalIgnoreCase))
        {
            ViewBag.FragmentOnly = true;
            return PartialView("~/Views/Sys_User/ShowPopupChangePasswordCheckOld.cshtml");
        }
        return View("~/Views/Sys_User/ShowPopupChangePasswordCheckOld.cshtml");
    }

    [HttpPost("/Sys_User/ChangePasswordCheckOld")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePasswordCheckOld(string? usercode, string? passold, string? passnew, string? confpass)
    {
        var uc = string.IsNullOrWhiteSpace(usercode) ? "admin@dongdo.vn" : usercode.Trim();
        var (ok, msg) = await w2.ChangePasswordCheckOldAsync(uc, passold ?? "", passnew ?? "", confpass ?? "", User?.Identity?.Name ?? "admin");
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            return Json(new { Success = ok, Messages = new[] { msg }, Detail = ok ? null : msg, RedirectUrl = "/Sys_User/ShowPopupChangePasswordCheckOld" });
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(ShowPopupChangePasswordCheckOld), new { usercode = uc });
    }
}

// 9. Port 1:1 Map_UserInNotifyType/BindDataMap_UserInNotifyType.cshtml — Map_UserInNotifyType
public class MapUserInNotifyTypeController(ITurboBWave2Service w2) : Controller
{
    [HttpGet("/Map_UserInNotifyType/BindDataMap_UserInNotifyType")]
    [HttpPost("/Map_UserInNotifyType/DoSearch")]
    public async Task<IActionResult> BindDataMap_UserInNotifyType(string? q = null, string? notifyType = null)
    {
        var (notifyTypes, users, mappings) = await w2.GetMapUserInNotifyTypeAsync(q, notifyType);
        ViewBag.NotifyTypes = notifyTypes;
        ViewBag.Users = users;
        ViewBag.Q = q;
        ViewBag.NotifyType = notifyType;
        return View("~/Views/Map_UserInNotifyType/BindDataMap_UserInNotifyType.cshtml", mappings);
    }

    [HttpPost("/Map_UserInNotifyType/Save")]
    [HttpPost("/Map_UserInNotifyType/SaveData")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(string? model = null, List<string>? pairs = null, List<string>? visiblePairs = null, string? q = null, string? notifyType = null)
    {
        var inputs = new List<MapUserNotifyInput>();
        if (!string.IsNullOrWhiteSpace(model))
        {
            using var doc = JsonDocument.Parse(model);
            if (doc.RootElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var el in doc.RootElement.EnumerateArray())
                {
                    var uc = el.TryGetProperty("UserCode", out var u) ? u.GetString() ?? "" : "";
                    var nt = el.TryGetProperty("NotifyType", out var n) ? n.GetString() ?? "" : "";
                    var fn = el.TryGetProperty("FlagNotify", out var f) ? f.GetString() ?? "0" : "0";
                    if (!string.IsNullOrWhiteSpace(uc) && !string.IsNullOrWhiteSpace(nt))
                        inputs.Add(new MapUserNotifyInput(uc, nt, fn));
                }
            }
        }
        else
        {
            // Hỗ trợ submit form HTML: chỉ cập nhật đúng phạm vi đang lọc/hiển thị, kể cả khi uncheck toàn bộ (pairs == null)
            var checkedSet = new HashSet<string>(pairs ?? new List<string>(), StringComparer.Ordinal);
            if (visiblePairs != null && visiblePairs.Count > 0)
            {
                foreach (var vp in visiblePairs.Distinct(StringComparer.Ordinal))
                {
                    var parts = vp.Split('|', 2);
                    if (parts.Length == 2 && !string.IsNullOrWhiteSpace(parts[0]) && !string.IsNullOrWhiteSpace(parts[1]))
                        inputs.Add(new MapUserNotifyInput(parts[0], parts[1], checkedSet.Contains(vp) ? "1" : "0"));
                }
            }
            else
            {
                var (notifyTypes, users, _) = await w2.GetMapUserInNotifyTypeAsync(q, notifyType);
                foreach (var u in users)
                    foreach (var nt in notifyTypes)
                        inputs.Add(new MapUserNotifyInput(u.UserCode, nt.NotifyType, checkedSet.Contains($"{u.UserCode}|{nt.NotifyType}") ? "1" : "0"));
            }
        }

        var (ok, msg, count) = await w2.SaveMapUserInNotifyTypeAsync(inputs, User?.Identity?.Name ?? "admin");
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest" || !string.IsNullOrWhiteSpace(model))
            return Json(new { Success = ok, Title = msg, SavedCount = count, Detail = ok ? null : msg });

        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(BindDataMap_UserInNotifyType), new { q, notifyType });
    }
}

// 10. Port 1:1 Notify_Notify/LoadData_NotifyDtl.cshtml — Notify_NotifyDtl
public class NotifyNotifyWave2Controller(ITurboBWave2Service w2) : Controller
{
    [HttpGet("/Notify_Notify/LoadData_NotifyDtl")]
    public async Task<IActionResult> LoadData_NotifyDtl(
        string? userCode = null, string? flagRead = null, string? q = null, int page = 1, int pageSize = 15)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 5, 100);
        var all = await w2.GetNotifyDtlsAsync(userCode, flagRead, q);
        var total = all.Count;
        var paged = all.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        ViewBag.UserCode = userCode;
        ViewBag.FlagRead = flagRead;
        ViewBag.Q = q;
        ViewBag.ItemsCount = total;
        ViewBag.Page = page;
        ViewBag.PageSize = pageSize;
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        return View("~/Views/Notify_Notify/LoadData_NotifyDtl.cshtml", paged);
    }

    [HttpPost("/Notify_Notify/Notification_Read")]
    [HttpPost("/Notify_Notify/Notification_Change")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Notification_Read(string? notifyNo = null, string? flagRead = "1", string? userCode = null, string? model = null)
    {
        var items = new List<(string notifyNo, string flagRead)>();
        if (!string.IsNullOrWhiteSpace(model))
        {
            using var doc = JsonDocument.Parse(model);
            if (doc.RootElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var el in doc.RootElement.EnumerateArray())
                {
                    var nn = el.TryGetProperty("NotifyNo", out var n) ? n.GetString() ?? "" : "";
                    var fr = el.TryGetProperty("FlagRead", out var f) ? f.GetString() ?? "1" : "1";
                    if (!string.IsNullOrWhiteSpace(nn)) items.Add((nn, fr));
                }
            }
        }
        else if (!string.IsNullOrWhiteSpace(notifyNo))
        {
            items.Add((notifyNo, flagRead == "0" ? "0" : "1"));
        }

        var (ok, msg, count) = await w2.MarkNotifyReadAsync(items, userCode, User?.Identity?.Name ?? "admin");
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest" || !string.IsNullOrWhiteSpace(model))
            return Json(new { Success = ok, Messages = new[] { msg }, UpdatedCount = count, Detail = ok ? null : msg });

        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadData_NotifyDtl), new { userCode });
    }

    [HttpPost("/Notify_Notify/CreateNotifyDtl")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateNotifyDtl(NotifyNotifyDtl form)
    {
        var (ok, msg, _) = await w2.CreateNotifyDtlAsync(form, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadData_NotifyDtl));
    }
}

// 11. Port 1:1 Notification/Setting.cshtml — NotificationSetting
public class NotificationWave2Controller(ITurboBWave2Service w2) : Controller
{
    [HttpGet("/Notification/Setting")]
    public async Task<IActionResult> Setting(string? userCode = null)
    {
        var setting = await w2.GetNotificationSettingAsync(userCode);
        ViewBag.SystemItems = setting.Items.Where(i => string.Equals(i.SolutionCode, "System", StringComparison.OrdinalIgnoreCase)).ToList();
        ViewBag.SolutionItems = setting.Items.Where(i => !string.Equals(i.SolutionCode, "System", StringComparison.OrdinalIgnoreCase)).ToList();
        return View("~/Views/Notification/Setting.cshtml", setting);
    }

    [HttpPost("/Notification/Setting")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Setting(
        string? userCode, bool Sound = false, bool Popup = false, string? NetworkId = null,
        List<string>? enabledKeys = null, string? model = null)
    {
        NotificationSettingSaveInput input;
        if (!string.IsNullOrWhiteSpace(model))
        {
            var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            input = JsonSerializer.Deserialize<NotificationSettingSaveInput>(model, opts) ?? new NotificationSettingSaveInput();
        }
        else
        {
            var current = await w2.GetNotificationSettingAsync(userCode);
            var enabledSet = new HashSet<string>(enabledKeys ?? new List<string>(), StringComparer.Ordinal);
            input = new NotificationSettingSaveInput
            {
                Sound = Sound,
                Popup = Popup,
                NetworkId = NetworkId,
                Items = current.Items.Select(it => new NotificationSettingItemInput(
                    it.SolutionCode, it.SolutionName, it.TypeCode, it.Description,
                    enabledSet.Contains($"{it.SolutionCode}|{it.TypeCode}")
                )).ToList()
            };
        }

        var (ok, msg, _) = await w2.SaveNotificationSettingAsync(userCode, input, User?.Identity?.Name ?? "admin");
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest" || !string.IsNullOrWhiteSpace(model))
            return Json(new { Success = ok, Messages = new[] { msg }, Detail = ok ? null : msg });

        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Setting), new { userCode });
    }
}

// 12. Port 1:1 Dashboard/DashboardSummary.cshtml — Rpt_InvoiceForDashboard
public class DashboardWave2Controller(ITurboBWave2Service w2) : Controller
{
    [HttpGet("/Dashboard/DashboardSummary")]
    public async Task<IActionResult> DashboardSummary(string? mst = null)
    {
        var (rows, licenseRow, nnts) = await w2.GetDashboardSummaryAsync(mst);
        ViewBag.Nnts = nnts;
        ViewBag.SelectedMst = string.IsNullOrWhiteSpace(mst) ? (nnts.FirstOrDefault()?.Mst ?? "0101243150") : mst.Trim();
        ViewBag.LicenseRow = licenseRow;
        return View("~/Views/Dashboard/DashboardSummary.cshtml", rows);
    }
}
