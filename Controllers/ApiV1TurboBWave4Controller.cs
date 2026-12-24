using Microsoft.AspNetCore.Mvc;
using MiniTVAN.Data;
using MiniTVAN.Models;
using MiniTVAN.Services;

namespace MiniTVAN.Controllers;

/// <summary>
/// API v1 cho 12 màn port 1:1 Turbo-B Wave 4 (đủ cột GET/POST/PUT/DELETE, partial PUT anti-wipe, 400/404 chuẩn).
/// </summary>
[ApiController]
[Microsoft.AspNetCore.Authorization.Authorize]
[Route("api/v1")]
[Produces("application/json")]
public class ApiV1TurboBWave4Controller(ITurboBWave4Service w4) : ControllerBase
{
    private string Actor() => User?.Identity?.Name ?? "api";

    // ===== 1. Account/Login =====
    [Microsoft.AspNetCore.Authorization.AllowAnonymous]
    [HttpPost("account/login")]
    public async Task<IActionResult> AccountLogin([FromBody] AccountLoginReq req)
    {
        var ip = HttpContext?.Connection?.RemoteIpAddress?.ToString();
        var ua = Request?.Headers["User-Agent"].FirstOrDefault();
        var (ok, msg, user, log) = await w4.LoginAsync(req, ip, ua);
        if (!ok || user is null)
        {
            return BadRequest(new { ok = false, error = msg });
        }

        var db = HttpContext?.RequestServices?.GetService<AppDbContext>();
        var roles = await TvanActorAuth.ResolveRolesForUserAsync(db, user);
        if (Response is not null && !TvanActorAuth.IssueCookie(Response, user.UserCode, user.EMail, user.UserName, roles, req.RememberMe))
        {
            HttpContext!.RequestServices.GetRequiredService<ILogger<ApiV1TurboBWave4Controller>>()
                .LogError("Không cấp được phiên đăng nhập: máy chủ thiếu biến môi trường {Variable}.", TvanActorAuth.SecretVariable);
            return StatusCode(401, new { ok = false, error = "Máy chủ chưa cấu hình khóa phiên đăng nhập. Vui lòng báo quản trị viên hoặc đăng nhập bằng SSO." });
        }

        return Ok(new { ok = true, msg, userCode = user.UserCode, userName = user.UserName, email = user.EMail, mst = user.MST, roles, redirectUrl = log?.RedirectUrl });
    }

    [HttpGet("account/login-logs")]
    public async Task<IActionResult> GetLoginLogs([FromQuery] string? userCode = null)
    {
        var items = await w4.GetLoginLogsAsync(userCode);
        return Ok(new { ok = true, total = items.Count, items });
    }

    // ===== 2. Account/Forget =====
    [Microsoft.AspNetCore.Authorization.AllowAnonymous]
    [HttpPost("account/forget")]
    public async Task<IActionResult> AccountForget([FromBody] AccountForgetReq req)
    {
        var (ok, msg, reset) = await w4.RequestForgetPasswordAsync(req);
        return ok ? Ok(new { ok = true, msg, status = reset!.Status }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpGet("account/resets")]
    public async Task<IActionResult> GetAccountResets([FromQuery] string? email = null)
    {
        // Danh sách này chứa mã đặt lại mật khẩu: chỉ quản trị viên được xem để cấp cho đúng người.
        if (!TvanActorAuth.IsAdmin(User)) return StatusCode(403, new { ok = false, error = "Chỉ quản trị viên được xem yêu cầu đặt lại mật khẩu." });
        var items = await w4.GetPasswordResetsAsync(email);
        return Ok(new { ok = true, total = items.Count, items });
    }

    // ===== 3. Account/Reset =====
    [Microsoft.AspNetCore.Authorization.AllowAnonymous]
    [HttpPost("account/reset")]
    public async Task<IActionResult> AccountReset([FromBody] AccountResetReq req)
    {
        var (ok, msg, user) = await w4.ResetPasswordAsync(req, Actor());
        return ok ? Ok(new { ok = true, msg, userCode = user!.UserCode }) : BadRequest(new { ok = false, error = msg });
    }

    // ===== 4. Home/About =====
    [HttpGet("home/about")]
    public async Task<IActionResult> GetHomeAbout([FromQuery] string? mst = null)
    {
        var vm = await w4.GetHomeAboutAsync(mst);
        return Ok(new { ok = true, vm });
    }

    // ===== 5. Home/Contact =====
    [HttpGet("home/contacts")]
    public async Task<IActionResult> GetContacts([FromQuery] string? q = null, [FromQuery] string? status = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var (items, total) = await w4.SearchContactTicketsAsync(q, status, page, pageSize);
        return Ok(new { ok = true, total, items });
    }

    [HttpGet("home/contacts/{ticketCode}")]
    public async Task<IActionResult> GetContact(string ticketCode)
    {
        var item = await w4.GetContactTicketAsync(ticketCode);
        return item == null ? NotFound(new { ok = false, error = $"Không tìm thấy phiếu '{ticketCode}'." }) : Ok(item);
    }

    [HttpPost("home/contacts")]
    public async Task<IActionResult> CreateContact([FromBody] SupportContactReq req)
    {
        var (ok, msg, item) = await w4.CreateContactTicketAsync(req, Actor());
        return ok ? Ok(new { ok = true, msg, item }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPut("home/contacts/{ticketCode}")]
    public async Task<IActionResult> UpdateContact(string ticketCode, [FromBody] SupportContactPatch patch)
    {
        var (ok, msg, item) = await w4.UpdateContactTicketAsync(ticketCode, patch, Actor());
        if (!ok && msg.Contains("Không tìm thấy")) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok = true, msg, item }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpDelete("home/contacts/{ticketCode}")]
    public async Task<IActionResult> DeleteContact(string ticketCode)
    {
        var (ok, msg) = await w4.DeleteContactTicketAsync(ticketCode);
        return ok ? Ok(new { ok = true, msg }) : NotFound(new { ok = false, error = msg });
    }

    // ===== 6. Home/License =====
    [HttpGet("home/license")]
    public async Task<IActionResult> GetHomeLicense([FromQuery] string? mst = null, [FromQuery] string? fromdate = null, [FromQuery] string? todate = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        var vm = await w4.GetHomeLicenseAsync(mst, fromdate, todate, page, pageSize);
        return Ok(new { ok = true, vm });
    }

    [HttpPost("home/license/buy")]
    public async Task<IActionResult> BuyLicense([FromBody] BuyLicenseReq req)
    {
        var (ok, msg, license, hist) = await w4.BuyLicenseAsync(req, Actor());
        return ok ? Ok(new { ok = true, msg, license, hist }) : BadRequest(new { ok = false, error = msg });
    }

    // ===== 7. InvoiceTempGroup/Import (route phân tách tránh trùng ApiV1Controller /api/v1/invoice-temp-groups & {id:int}) =====
    [HttpGet("invoice-temp-groups/import")]
    public async Task<IActionResult> GetTempGroups([FromQuery] string? mst = null, [FromQuery] string? vatType = null, [FromQuery] string? q = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var (items, total) = await w4.SearchTempGroupsAsync(mst, vatType, q, page, pageSize);
        return Ok(new { ok = true, total, items });
    }

    [HttpGet("invoice-temp-groups/by-code/{code}")]
    public async Task<IActionResult> GetTempGroup(string code)
    {
        var item = await w4.GetTempGroupAsync(code);
        if (item == null) return NotFound(new { ok = false, error = $"{TurboBWave4Errors.InvoiceTempGroupNotFound}: Không tìm thấy '{code}'." });
        var fields = await w4.GetTempGroupFieldsAsync(code);
        return Ok(new { item, fields });
    }

    [HttpPost("invoice-temp-groups/import")]
    public async Task<IActionResult> CreateTempGroupImport([FromBody] InvoiceTempGroupReq req)
    {
        var (ok, msg, item) = await w4.CreateTempGroupImportAsync(req, Actor());
        return ok ? Ok(new { ok = true, msg, item }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPut("invoice-temp-groups/by-code/{code}")]
    public async Task<IActionResult> UpdateTempGroup(string code, [FromBody] InvoiceTempGroupPatch patch)
    {
        var (ok, msg, item) = await w4.UpdateTempGroupAsync(code, patch, Actor());
        if (!ok && msg.Contains(TurboBWave4Errors.InvoiceTempGroupNotFound)) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok = true, msg, item }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpDelete("invoice-temp-groups/{code}")]
    public async Task<IActionResult> DeleteTempGroup(string code)
    {
        var (ok, msg) = await w4.DeleteTempGroupAsync(code);
        return ok ? Ok(new { ok = true, msg }) : NotFound(new { ok = false, error = msg });
    }

    // ===== 8 & 9. Hist_RegisterServices (ESign & ESign Server) =====
    [HttpGet("hist-register-services")]
    public async Task<IActionResult> GetHistRegisters([FromQuery] string? mst = null, [FromQuery] string? tThai = null, [FromQuery] string? q = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var (items, total) = await w4.SearchHistRegisterServicesAsync(mst, tThai, q, page, pageSize);
        return Ok(new { ok = true, total, items });
    }

    [HttpGet("hist-register-services/{histId}")]
    public async Task<IActionResult> GetHistRegister(string histId)
    {
        var item = await w4.GetHistRegisterServiceAsync(histId);
        return item == null ? NotFound(new { ok = false, error = $"{TurboBWave4Errors.HistRegisterNotFound}: Không tìm thấy '{histId}'." }) : Ok(item);
    }

    [HttpPost("hist-register-services/esign")]
    public async Task<IActionResult> CreateHistRegisterESign([FromBody] HistRegisterServiceReq req)
    {
        var (ok, msg, item) = await w4.CreateHistRegisterServiceAsync(req, serverMode: false, Actor());
        return ok ? Ok(new { ok = true, msg, item }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPost("hist-register-services/esign-server")]
    public async Task<IActionResult> CreateHistRegisterESignServer([FromBody] HistRegisterServiceReq req)
    {
        var (ok, msg, item) = await w4.CreateHistRegisterServiceAsync(req, serverMode: true, Actor());
        return ok ? Ok(new { ok = true, msg, item }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPut("hist-register-services/{histId}")]
    public async Task<IActionResult> UpdateHistRegister(string histId, [FromBody] HistRegisterServicePatch patch)
    {
        var (ok, msg, item) = await w4.UpdateHistRegisterServiceAsync(histId, patch, Actor());
        if (!ok && msg.Contains(TurboBWave4Errors.HistRegisterNotFound)) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok = true, msg, item }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpDelete("hist-register-services/{histId}")]
    public async Task<IActionResult> DeleteHistRegister(string histId)
    {
        var (ok, msg) = await w4.DeleteHistRegisterServiceAsync(histId);
        return ok ? Ok(new { ok = true, msg }) : NotFound(new { ok = false, error = msg });
    }

    // ===== 10. Invoice_Invoice/Scripts_Invoice_ESign =====
    [HttpGet("invoices/esign/list")]
    public async Task<IActionResult> GetInvoicesESign([FromQuery] string? q = null, [FromQuery] int? status = null)
    {
        var items = await w4.GetInvoicesForESignAsync(q, status);
        return Ok(new { ok = true, total = items.Count, items = items.Select(i => new { i.Id, i.InvoiceCode, i.FormNo, i.Symbol, i.No, i.BuyerName, i.BuyerMst, i.Total, status = i.Status.ToString(), i.SignedDate, i.SerialNumberCa, i.TctCode }) });
    }

    [HttpPost("invoices/esign")]
    public async Task<IActionResult> SignInvoiceClient([FromBody] InvoiceESignReq req)
    {
        var (ok, msg, item) = await w4.SignInvoiceESignAsync(req, serverMode: false, Actor());
        if (!ok && msg.Contains(TurboBWave4Errors.InvoiceNotFound)) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok = true, msg, invoiceCode = item!.InvoiceCode, signedDate = item.SignedDate, serialNumberCa = item.SerialNumberCa, tctCode = item.TctCode, status = item.Status.ToString() }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPost("invoices/esign-server")]
    public async Task<IActionResult> SignInvoiceServer([FromBody] InvoiceESignReq req)
    {
        var (ok, msg, item) = await w4.SignInvoiceESignAsync(req, serverMode: true, Actor());
        if (!ok && msg.Contains(TurboBWave4Errors.InvoiceNotFound)) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok = true, msg, invoiceCode = item!.InvoiceCode, signedDate = item.SignedDate, serialNumberCa = item.SerialNumberCa, tctCode = item.TctCode, status = item.Status.ToString() }) : BadRequest(new { ok = false, error = msg });
    }

    // ===== 11. Mst_GuiTongHop/Scripts_TD400_ESign =====
    [HttpGet("mst-guitonghop/td400")]
    public async Task<IActionResult> GetTd400List([FromQuery] string? lkdLieu = null, [FromQuery] string? kdLieu = null, [FromQuery] string? mst = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var (items, total) = await w4.SearchMstGuiTongHopAsync(lkdLieu, kdLieu, mst, page, pageSize);
        return Ok(new { ok = true, total, items });
    }

    [HttpGet("mst-guitonghop/td400/{sbthdLieu}")]
    public async Task<IActionResult> GetTd400(string sbthdLieu)
    {
        var item = await w4.GetMstGuiTongHopAsync(sbthdLieu);
        return item == null ? NotFound(new { ok = false, error = $"{TurboBWave4Errors.MstGuiTongHopNotFound}: Không tìm thấy '{sbthdLieu}'." }) : Ok(item);
    }

    [HttpPost("mst-guitonghop/td400/esign")]
    public async Task<IActionResult> SaveTd400Client([FromBody] Td400ESignReq req)
    {
        var (ok, msg, item) = await w4.SaveMstGuiTongHopESignAsync(req, serverMode: false, Actor());
        return ok ? Ok(new { ok = true, msg, item }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPost("mst-guitonghop/td400/esign-server")]
    public async Task<IActionResult> SaveTd400Server([FromBody] Td400ESignReq req)
    {
        var (ok, msg, item) = await w4.SaveMstGuiTongHopESignAsync(req, serverMode: true, Actor());
        return ok ? Ok(new { ok = true, msg, item }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPut("mst-guitonghop/td400/{sbthdLieu}")]
    public async Task<IActionResult> UpdateTd400(string sbthdLieu, [FromBody] MstGuiTongHopPatch patch)
    {
        var (ok, msg, item) = await w4.UpdateMstGuiTongHopAsync(sbthdLieu, patch, Actor());
        if (!ok && msg.Contains(TurboBWave4Errors.MstGuiTongHopNotFound)) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok = true, msg, item }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpDelete("mst-guitonghop/td400/{sbthdLieu}")]
    public async Task<IActionResult> DeleteTd400(string sbthdLieu)
    {
        var (ok, msg) = await w4.DeleteMstGuiTongHopAsync(sbthdLieu);
        return ok ? Ok(new { ok = true, msg }) : NotFound(new { ok = false, error = msg });
    }

    // ===== 12. Invoice_TempInvoice/Scripts_TemInvoice_ESign =====
    [HttpGet("temp-invoices/esign/list")]
    public async Task<IActionResult> GetTempInvoicesESign([FromQuery] string? status = null, [FromQuery] string? q = null)
    {
        var items = await w4.GetTempInvoicesForESignAsync(status, q);
        return Ok(new { ok = true, total = items.Count, items });
    }

    [HttpPost("temp-invoices/esign/issued")]
    public async Task<IActionResult> IssuedTempInvoiceESign([FromBody] TempInvoiceIssuedESignReq req)
    {
        var (ok, msg, item) = await w4.IssuedTempInvoiceESignAsync(req, Actor());
        if (!ok && msg.Contains(TurboBWave4Errors.TempInvoiceNotFound)) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok = true, msg, item }) : BadRequest(new { ok = false, error = msg });
    }
}
