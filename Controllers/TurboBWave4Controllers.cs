using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using MiniTVAN.Models;
using MiniTVAN.Services;

namespace MiniTVAN.Controllers;

// 1-3. Port 1:1 Account/Login.cshtml, Account/Forget.cshtml, Account/Reset.cshtml — Sys_User
public class AccountWave4Controller(ITurboBWave4Service w4, ITvanService tvan) : Controller
{
    [HttpGet("/Account/Login")]
    public async Task<IActionResult> Login(string? redirectUrl = null)
    {
        ViewBag.RedirectUrl = string.IsNullOrWhiteSpace(redirectUrl) ? "/Home/About" : redirectUrl;
        ViewBag.UserCode = Request.Cookies["w4_usercode"] ?? "";
        ViewBag.RecentLogs = await w4.GetLoginLogsAsync();
        return View("~/Views/Account/Login.cshtml");
    }

    [HttpPost("/Account/Login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LoginPost(string? userCodeLogin, string? passwordLogin, bool rememberMe = false, string? redirectUrl = null)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var ua = Request.Headers["User-Agent"].FirstOrDefault();
        var (ok, msg, user, _) = await w4.LoginAsync(new AccountLoginReq
        {
            UserCodeLogin = userCodeLogin,
            PasswordLogin = passwordLogin,
            RememberMe = rememberMe,
            RedirectUrl = redirectUrl
        }, ip, ua);

        if (ok && user != null)
        {
            if (rememberMe)
                Response.Cookies.Append("w4_usercode", user.UserCode, new CookieOptions { Expires = DateTimeOffset.UtcNow.AddDays(7), HttpOnly = true });
            else
                Response.Cookies.Delete("w4_usercode");

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return Json(new { Success = true, Messages = new[] { msg }, RedirectUrl = string.IsNullOrWhiteSpace(redirectUrl) ? "/Home/About" : redirectUrl });

            TempData["Success"] = msg;
            return RedirectToAction(nameof(Login), new { redirectUrl });
        }

        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            return BadRequest(new { Success = false, Detail = msg });

        TempData["Error"] = msg;
        return RedirectToAction(nameof(Login), new { redirectUrl });
    }

    [HttpGet("/Account/Forget")]
    public async Task<IActionResult> Forget(string? email = null)
    {
        ViewBag.Email = email ?? "";
        ViewBag.Resets = await w4.GetPasswordResetsAsync();
        return View("~/Views/Account/Forget.cshtml");
    }

    [HttpPost("/Account/Forget")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgetPost(string? email, string? mst, string? redirectUrl = null)
    {
        var (ok, msg, reset) = await w4.RequestForgetPasswordAsync(new AccountForgetReq
        {
            Email = email,
            MST = mst,
            RedirectUrl = redirectUrl,
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            MyHost = Request.Host.Value
        });

        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            return ok
                ? Json(new { Success = true, Messages = new[] { msg }, ResetCode = reset?.ResetCode, RedirectUrl = $"/Account/Reset?email={Uri.EscapeDataString(reset?.Email ?? "")}&code={Uri.EscapeDataString(reset?.ResetCode ?? "")}" })
                : BadRequest(new { Success = false, Detail = msg });

        TempData[ok ? "Success" : "Error"] = msg;
        if (ok && reset != null)
            return RedirectToAction(nameof(Reset), new { email = reset.Email, code = reset.ResetCode });
        return RedirectToAction(nameof(Forget), new { email });
    }

    [HttpGet("/Account/Reset")]
    public async Task<IActionResult> Reset(string? email = null, string? code = null, string? redirectUrl = null)
    {
        ViewBag.Email = email ?? "";
        ViewBag.ResetCode = code ?? "";
        ViewBag.RedirectUrl = redirectUrl ?? "/Account/Login";
        ViewBag.IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
        ViewBag.MyHost = Request.Host.Value;
        ViewBag.Resets = await w4.GetPasswordResetsAsync(email);
        ViewBag.Nnts = await tvan.NntsAsync();
        return View("~/Views/Account/Reset.cshtml");
    }

    [HttpPost("/Account/Reset")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPost(string? email, string? resetCode, string? passwordNew, string? passwordConfirm, string? redirectUrl = null)
    {
        var (ok, msg, _) = await w4.ResetPasswordAsync(new AccountResetReq
        {
            Email = email,
            ResetCode = resetCode,
            PasswordNew = passwordNew,
            PasswordConfirm = passwordConfirm,
            RedirectUrl = redirectUrl,
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            MyHost = Request.Host.Value
        }, User?.Identity?.Name ?? "reset");

        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            return ok
                ? Json(new { Success = true, Messages = new[] { msg }, RedirectUrl = "/Account/Login" })
                : BadRequest(new { Success = false, Detail = msg });

        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Reset), new { email, code = resetCode });
    }
}

// 4-6. Port 1:1 Home/About.cshtml, Home/Contact.cshtml, Home/License.cshtml
public class HomeWave4Controller(ITurboBWave4Service w4, ITvanService tvan) : Controller
{
    [HttpGet("/Home/About")]
    public async Task<IActionResult> About(string? mst = null)
    {
        var vm = await w4.GetHomeAboutAsync(mst);
        ViewBag.Nnts = await tvan.NntsAsync();
        return View("~/Views/Home/About.cshtml", vm);
    }

    [HttpGet("/Home/Contact")]
    public async Task<IActionResult> Contact(string? q = null, string? status = null, int page = 1, int pageSize = 20)
    {
        var (items, total) = await w4.SearchContactTicketsAsync(q, status, page, pageSize);
        ViewBag.Q = q ?? "";
        ViewBag.Status = status ?? "";
        ViewBag.Total = total;
        ViewBag.Nnts = await tvan.NntsAsync();
        return View("~/Views/Home/Contact.cshtml", items);
    }

    [HttpPost("/Home/Contact")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitContact(SupportContactReq req)
    {
        var (ok, msg, _) = await w4.CreateContactTicketAsync(req, User?.Identity?.Name ?? "web");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Contact));
    }

    [HttpGet("/Home/License")]
    public async Task<IActionResult> License(string? mst = null, string? fromdate = null, string? todate = null, int page = 1, int pageSize = 10)
    {
        var vm = await w4.GetHomeLicenseAsync(mst, fromdate, todate, page, pageSize);
        ViewBag.FromDate = fromdate ?? new DateTime(DateTime.Now.Year, 1, 1).ToString("yyyy-MM-dd");
        ViewBag.ToDate = todate ?? DateTime.Now.ToString("yyyy-MM-dd");
        ViewBag.Nnts = await tvan.NntsAsync();
        return View("~/Views/Home/License.cshtml", vm);
    }

    [HttpPost("/Home/License/Buy")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BuyLicense(BuyLicenseReq req)
    {
        var (ok, msg, _, _) = await w4.BuyLicenseAsync(req, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(License), new { mst = req.MST });
    }
}

// 7. Port 1:1 InvoiceTempGroup/Import.cshtml — Invoice_TempGroup
public class InvoiceTempGroupWave4Controller(ITurboBWave4Service w4, ITvanService tvan) : Controller
{
    [HttpGet("/InvoiceTempGroup")]
    [HttpGet("/InvoiceTempGroup/Import")]
    public async Task<IActionResult> Import(string? mst = null, string? vatType = null, string? q = null, int page = 1, int pageSize = 20)
    {
        var (items, total) = await w4.SearchTempGroupsAsync(mst, vatType, q, page, pageSize);
        ViewBag.Nnts = await tvan.NntsAsync();
        ViewBag.CustomFields = await w4.GetCustomFieldsAsync();
        ViewBag.DtlCustomFields = await w4.GetDtlCustomFieldsAsync();
        ViewBag.Mst = mst ?? "";
        ViewBag.VatType = vatType ?? "";
        ViewBag.Q = q ?? "";
        ViewBag.Total = total;
        return View("~/Views/InvoiceTempGroup/Import.cshtml", items);
    }

    [HttpPost("/InvoiceTempGroup/CreateImport")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateImport(
        string? invoiceTGroupCode, string? invoiceTGroupName, string? mst, string? vatType, string? specPrdType,
        string? invoiceTGroupBody, string? filePathThumbnail, string? flagActive, string? ttType,
        List<string>? selectedMasterFields, List<string>? selectedDetailFields)
    {
        var fields = new List<InvoiceTempGroupFieldItem>();
        if (selectedMasterFields != null)
            fields.AddRange(selectedMasterFields.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => new InvoiceTempGroupFieldItem { DBFieldName = s.Trim(), TCFType = "Master" }));
        if (selectedDetailFields != null)
            fields.AddRange(selectedDetailFields.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => new InvoiceTempGroupFieldItem { DBFieldName = s.Trim(), TCFType = "Detail" }));

        var (ok, msg, item) = await w4.CreateTempGroupImportAsync(new InvoiceTempGroupReq
        {
            InvoiceTGroupCode = invoiceTGroupCode,
            InvoiceTGroupName = invoiceTGroupName,
            MST = mst,
            VATType = vatType,
            SpecPrdType = specPrdType,
            InvoiceTGroupBody = invoiceTGroupBody,
            FilePathThumbnail = filePathThumbnail,
            FlagActive = flagActive ?? "true",
            TTType = ttType ?? "C",
            Fields = fields
        }, User?.Identity?.Name ?? "admin");

        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            return ok ? Json(new { Success = true, Messages = new[] { msg }, item }) : BadRequest(new { Success = false, Detail = msg });

        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Import));
    }

    [HttpPost("/InvoiceTempGroup/ImportInvoiceTemGroup")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ImportJsonFile(IFormFile? file, string? jsonContent, string? mst)
    {
        string text = jsonContent ?? "";
        if (file != null && file.Length > 0)
        {
            if (!string.Equals(Path.GetExtension(file.FileName), ".json", StringComparison.OrdinalIgnoreCase))
                return BadRequest(new { Success = false, Detail = "File import phải có định dạng .json." });
            using var sr = new StreamReader(file.OpenReadStream());
            text = await sr.ReadToEndAsync();
        }
        var (ok, msg, parsed) = w4.ParseTempGroupJson(text, string.IsNullOrWhiteSpace(mst) ? "0101243150" : mst);
        if (!ok) return BadRequest(new { Success = false, Detail = msg });
        return Json(new { Success = true, msg, parsed });
    }

    [HttpPost("/InvoiceTempGroup/Edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string invoiceTGroupCode, string? invoiceTGroupName, string? vatType, string? specPrdType, string? flagActive)
    {
        var (ok, msg, _) = await w4.UpdateTempGroupAsync(invoiceTGroupCode, new InvoiceTempGroupPatch
        {
            InvoiceTGroupName = invoiceTGroupName,
            VATType = vatType,
            SpecPrdType = specPrdType,
            FlagActive = flagActive
        }, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Import));
    }

    [HttpPost("/InvoiceTempGroup/Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string invoiceTGroupCode)
    {
        var (ok, msg) = await w4.DeleteTempGroupAsync(invoiceTGroupCode);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Import));
    }
}

// 8 & 9. Port 1:1 Hist_RegisterServices/Scripts_ESign.cshtml & Scripts_ESign_Server.cshtml — Hist_RegisterServices
public class HistRegisterServicesWave4Controller(ITurboBWave4Service w4, ITvanService tvan) : Controller
{
    [HttpGet("/Hist_RegisterServices/Scripts_ESign")]
    public async Task<IActionResult> ScriptsESign(string? mst = null, string? tThai = null, string? q = null)
    {
        var (items, total) = await w4.SearchHistRegisterServicesAsync(mst, tThai, q, 1, 30);
        ViewBag.Nnts = await tvan.NntsAsync();
        ViewBag.Total = total;
        return View("~/Views/Hist_RegisterServices/Scripts_ESign.cshtml", items);
    }

    [HttpGet("/Hist_RegisterServices/Scripts_ESign_Server")]
    public async Task<IActionResult> ScriptsESignServer(string? mst = null, string? tThai = null, string? q = null)
    {
        var (items, total) = await w4.SearchHistRegisterServicesAsync(mst, tThai, q, 1, 30);
        ViewBag.Nnts = await tvan.NntsAsync();
        ViewBag.Total = total;
        return View("~/Views/Hist_RegisterServices/Scripts_ESign_Server.cshtml", items);
    }

    [HttpPost("/Hist_RegisterServices/GetContentXMLBase64")]
    [ValidateAntiForgeryToken]
    public IActionResult GetContentXMLBase64([FromForm] HistRegisterServiceReq req)
    {
        var b64 = w4.BuildTd100XmlBase64(req);
        return Json(new { Success = true, FileBase64 = b64, FileType = "0" });
    }

    [HttpPost("/Hist_RegisterServices/Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(HistRegisterServiceReq req)
    {
        var (ok, msg, item) = await w4.CreateHistRegisterServiceAsync(req, serverMode: false, User?.Identity?.Name ?? "admin");
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            return ok ? Json(new { Success = true, Messages = new[] { msg }, item }) : BadRequest(new { Success = false, Detail = msg });
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(ScriptsESign));
    }

    [HttpPost("/Hist_RegisterServices/CreateServer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateServer(HistRegisterServiceReq req)
    {
        var (ok, msg, item) = await w4.CreateHistRegisterServiceAsync(req, serverMode: true, User?.Identity?.Name ?? "admin");
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            return ok ? Json(new { Success = true, Messages = new[] { msg }, item }) : BadRequest(new { Success = false, Detail = msg });
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(ScriptsESignServer));
    }

    [HttpPost("/Hist_RegisterServices/Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string histId, string? returnView = null)
    {
        var (ok, msg) = await w4.DeleteHistRegisterServiceAsync(histId);
        TempData[ok ? "Success" : "Error"] = msg;
        return returnView == "server" ? RedirectToAction(nameof(ScriptsESignServer)) : RedirectToAction(nameof(ScriptsESign));
    }
}

// 10. Port 1:1 Invoice_Invoice/Scripts_Invoice_ESign.cshtml — Invoice_Invoice
public class InvoiceInvoiceWave4Controller(ITurboBWave4Service w4) : Controller
{
    [HttpGet("/Invoice_Invoice/Scripts_Invoice_ESign")]
    public async Task<IActionResult> ScriptsInvoiceESign(string? q = null, int? status = null)
    {
        var items = await w4.GetInvoicesForESignAsync(q, status);
        ViewBag.Q = q ?? "";
        ViewBag.Status = status;
        return View("~/Views/Invoice_Invoice/Scripts_Invoice_ESign.cshtml", items);
    }

    [HttpPost("/Invoice_Invoice/KyDienTu")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> KyDienTu(InvoiceESignReq req)
    {
        var (ok, msg, item) = await w4.SignInvoiceESignAsync(req, serverMode: false, User?.Identity?.Name ?? "admin");
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            return ok ? Json(new { Success = true, Messages = new[] { msg }, InvoiceCode = item?.InvoiceCode }) : BadRequest(new { Success = false, Detail = msg });
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(ScriptsInvoiceESign));
    }

    [HttpPost("/Invoice_Invoice/KyDienTuServer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> KyDienTuServer(InvoiceESignReq req)
    {
        var (ok, msg, item) = await w4.SignInvoiceESignAsync(req, serverMode: true, User?.Identity?.Name ?? "admin");
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            return ok ? Json(new { Success = true, Messages = new[] { msg }, InvoiceCode = item?.InvoiceCode }) : BadRequest(new { Success = false, Detail = msg });
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(ScriptsInvoiceESign));
    }

    [HttpPost("/Invoice_Invoice/SaveDocument")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveDocument(InvoiceESignReq req)
    {
        var (ok, msg, item) = await w4.SignInvoiceESignAsync(req, serverMode: false, User?.Identity?.Name ?? "admin");
        return ok ? Json(new { Success = true, Messages = new[] { msg }, InvoiceCode = item?.InvoiceCode }) : BadRequest(new { Success = false, Detail = msg });
    }
}

// 11. Port 1:1 Mst_GuiTongHop/Scripts_TD400_ESign.cshtml — Mst_GuiTongHop
public class MstGuiTongHopWave4Controller(ITurboBWave4Service w4, ITurboBService tb, ITvanService tvan) : Controller
{
    [HttpGet("/Mst_GuiTongHop/Scripts_TD400_ESign")]
    public async Task<IActionResult> ScriptsTd400ESign(string? lkdLieu = null, string? kdLieu = null, string? mst = null)
    {
        var (items, total) = await w4.SearchMstGuiTongHopAsync(lkdLieu, kdLieu, mst, 1, 30);
        var (_, _, gthRows, _) = await tb.GetInvoiceGthAsync(lkdLieu, kdLieu, null, mst, null);
        ViewBag.GthRows = gthRows;
        ViewBag.Nnts = await tvan.NntsAsync();
        ViewBag.Total = total;
        return View("~/Views/Mst_GuiTongHop/Scripts_TD400_ESign.cshtml", items);
    }

    [HttpPost("/Mst_GuiTongHop/GetXMLBase64")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GetXMLBase64(Td400ESignReq req)
    {
        var (ok, msg, xml, maTDiep) = await w4.BuildTd400XmlBase64Async(req);
        return ok ? Json(new { Success = true, FileBase64 = xml, FileType = "0", MaTDiep = maTDiep }) : BadRequest(new { Success = false, Detail = msg });
    }

    [HttpPost("/Mst_GuiTongHop/SaveData")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveData(Td400ESignReq req)
    {
        var (ok, msg, item) = await w4.SaveMstGuiTongHopESignAsync(req, serverMode: false, User?.Identity?.Name ?? "admin");
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            return ok ? Json(new { Success = true, Messages = new[] { msg }, item }) : BadRequest(new { Success = false, Detail = msg });
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(ScriptsTd400ESign));
    }

    [HttpPost("/Mst_GuiTongHop/SaveDataServer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveDataServer(Td400ESignReq req)
    {
        var (ok, msg, item) = await w4.SaveMstGuiTongHopESignAsync(req, serverMode: true, User?.Identity?.Name ?? "admin");
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            return ok ? Json(new { Success = true, Messages = new[] { msg }, item }) : BadRequest(new { Success = false, Detail = msg });
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(ScriptsTd400ESign));
    }

    [HttpPost("/Mst_GuiTongHop/DeleteTD400")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteTD400(string sbthdLieu)
    {
        var (ok, msg) = await w4.DeleteMstGuiTongHopAsync(sbthdLieu);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(ScriptsTd400ESign));
    }
}

// 12. Port 1:1 Invoice_TempInvoice/Scripts_TemInvoice_ESign.cshtml — Invoice_TempInvoice
public class InvoiceTempInvoiceWave4Controller(ITurboBWave4Service w4) : Controller
{
    [HttpGet("/Invoice_TempInvoice/Scripts_TemInvoice_ESign")]
    public async Task<IActionResult> ScriptsTemInvoiceESign(string? status = null, string? q = null)
    {
        var items = await w4.GetTempInvoicesForESignAsync(status, q);
        ViewBag.Status = status ?? "";
        ViewBag.Q = q ?? "";
        return View("~/Views/Invoice_TempInvoice/Scripts_TemInvoice_ESign.cshtml", items);
    }

    [HttpPost("/Invoice_TempInvoice/Issued")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Issued(TempInvoiceIssuedESignReq req)
    {
        var (ok, msg, item) = await w4.IssuedTempInvoiceESignAsync(req, User?.Identity?.Name ?? "admin");
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            return ok ? Json(new { Success = true, Messages = new[] { msg }, item }) : BadRequest(new { Success = false, Detail = msg });
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(ScriptsTemInvoiceESign));
    }
}
