using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Models;
using MiniTVAN.Services;

namespace MiniTVAN.Controllers;

/// <summary>
/// API Cấp phát Network &amp; Định danh Hạ tầng (chuyển đổi đủ 14 controller của ToolGenNetWork:
/// MasterServer, MstSv_Mst_Network, MstSv_OrgInNetwork, Seq, Invoice_License, Sys_UserLicense,
/// Sys_Solution, Sys_Object, Sys_ObjectInModules, Sys_UserInGroup, ReportServer, OSInos/iNOSMstBiz*, Mst_PaymentMethods, Mst_GovIDType).
/// </summary>
[ApiController]
[Microsoft.AspNetCore.Authorization.Authorize]
[Route("api/v1/network-provisioning")]
[Produces("application/json")]
public class NetworkProvisioningController(AppDbContext db, INetworkProvisioningService netSvc) : ControllerBase
{
    private string Actor() => Request.Headers["X-User"].FirstOrDefault() ?? "admin";
    private static string UtcNowStr() => DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    public sealed record OrgInNetworkReq(string NetworkID, string MST, string? OrgCode = null, string? OrgIDSln = null, string? OrgParent = "0", string? FlagActive = "1");
    public sealed record MstActivateReq(string Mst);
    public sealed record NextSeqReq(string SeqKey = "COMMON");
    public sealed record ReportServerSyncReq(string? NetworkId = null, string? MST = null);
    public sealed record SysObjectInModuleReq(string ModuleCode, string ObjectCode);
    public sealed record SysUserInGroupReq(string GroupCode, string UserCode, string? MST = null);

    [HttpGet("overview")]
    public async Task<IActionResult> Overview(CancellationToken ct = default)
    {
        var data = await netSvc.GetOverviewAsync(ct);
        return Ok(new { ok = true, data });
    }

    // 1. MstSv_Mst_Network
    [HttpGet("networks")]
    public async Task<IActionResult> ListNetworks([FromQuery] string? q = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 15, CancellationToken ct = default)
    {
        var query = db.MstSvMstNetworks.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim().ToLowerInvariant();
            query = query.Where(x =>
                x.NetworkID.ToLower().Contains(kw) ||
                x.NetworkName.ToLower().Contains(kw) ||
                x.MST.ToLower().Contains(kw));
        }
        var ps = Math.Clamp(pageSize, 1, 200);
        var p = Math.Max(1, page);
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.Id).Skip((p - 1) * ps).Take(ps).AsNoTracking().ToListAsync(ct);
        return Ok(new { ok = true, items, total, page = p, pageSize = ps });
    }

    [HttpPost("networks")]
    public async Task<IActionResult> CreateNetwork([FromBody] MstSvMstNetwork input, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(input.NetworkID) || string.IsNullOrWhiteSpace(input.NetworkName))
            return BadRequest(new { ok = false, error = "Cần NetworkID và NetworkName." });

        var netId = input.NetworkID.Trim().ToUpperInvariant();
        if (await db.MstSvMstNetworks.AnyAsync(x => x.NetworkID == netId, ct))
            return BadRequest(new { ok = false, error = $"NetworkID '{netId}' đã tồn tại." });

        var row = new MstSvMstNetwork
        {
            NetworkID = netId,
            NetworkName = input.NetworkName.Trim(),
            GroupNetworkID = string.IsNullOrWhiteSpace(input.GroupNetworkID) ? "VINATVAN" : input.GroupNetworkID.Trim(),
            MST = input.MST?.Trim() ?? "",
            OrgIDSln = input.OrgIDSln?.Trim() ?? $"SLN_HDDT_{input.MST?.Trim()}",
            CoreAddr = input.CoreAddr?.Trim() ?? "https://core.vinatvan.vn",
            PingAddr = input.PingAddr?.Trim() ?? "https://core.vinatvan.vn/ping",
            XSysAddr = input.XSysAddr?.Trim() ?? "https://xsys.vinatvan.vn",
            WSUrlAddr = input.WSUrlAddr?.Trim() ?? $"https://services.vinatvan.vn/v22/{netId}/",
            DBUrlAddr = input.DBUrlAddr?.Trim() ?? $"postgres://minitvan_{netId.ToLowerInvariant()}",
            ProvisionStep = string.IsNullOrWhiteSpace(input.ProvisionStep) ? "11/11 FINISH" : input.ProvisionStep.Trim(),
            SchemaInitialized = input.SchemaInitialized,
            FlagActive = string.IsNullOrWhiteSpace(input.FlagActive) ? "1" : input.FlagActive.Trim(),
            LogLUDTimeUTC = UtcNowStr(),
            LogLUBy = Actor()
        };
        db.MstSvMstNetworks.Add(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = row, msg = $"Đã tạo Network {row.NetworkID}." });
    }

    [HttpPut("networks/{id:int}")]
    public async Task<IActionResult> UpdateNetwork(int id, [FromBody] MstSvMstNetwork patch, CancellationToken ct = default)
    {
        var row = await db.MstSvMstNetworks.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row == null) return NotFound(new { ok = false, error = "Không tìm thấy Network." });

        if (!string.IsNullOrWhiteSpace(patch.NetworkName)) row.NetworkName = patch.NetworkName.Trim();
        if (!string.IsNullOrWhiteSpace(patch.GroupNetworkID)) row.GroupNetworkID = patch.GroupNetworkID.Trim();
        if (!string.IsNullOrWhiteSpace(patch.MST)) row.MST = patch.MST.Trim();
        if (patch.CoreAddr != null) row.CoreAddr = patch.CoreAddr.Trim();
        if (patch.WSUrlAddr != null) row.WSUrlAddr = patch.WSUrlAddr.Trim();
        if (patch.DBUrlAddr != null) row.DBUrlAddr = patch.DBUrlAddr.Trim();
        if (!string.IsNullOrWhiteSpace(patch.FlagActive)) row.FlagActive = patch.FlagActive.Trim();
        row.LogLUDTimeUTC = UtcNowStr();
        row.LogLUBy = Actor();

        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = row, msg = $"Đã cập nhật Network {row.NetworkID}." });
    }

    [HttpDelete("networks/{id:int}")]
    public async Task<IActionResult> DeleteNetwork(int id, CancellationToken ct = default)
    {
        var row = await db.MstSvMstNetworks.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row == null) return NotFound(new { ok = false, error = "Không tìm thấy Network." });
        db.MstSvMstNetworks.Remove(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, msg = $"Đã xóa Network {row.NetworkID}." });
    }

    // 2. MstSv_OrgInNetwork
    [HttpGet("org-in-network")]
    public async Task<IActionResult> ListOrgInNetwork([FromQuery] string? q = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 15, CancellationToken ct = default)
    {
        var query = db.MstSvOrgInNetworks.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim().ToLowerInvariant();
            query = query.Where(x => x.NetworkID.ToLower().Contains(kw) || x.MST.ToLower().Contains(kw) || x.OrgCode.ToLower().Contains(kw));
        }
        var ps = Math.Clamp(pageSize, 1, 200);
        var p = Math.Max(1, page);
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.Id).Skip((p - 1) * ps).Take(ps).AsNoTracking().ToListAsync(ct);
        return Ok(new { ok = true, items, total, page = p, pageSize = ps });
    }

    [HttpPost("org-in-network")]
    public async Task<IActionResult> CreateOrgInNetwork([FromBody] OrgInNetworkReq req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.NetworkID) || string.IsNullOrWhiteSpace(req.MST))
            return BadRequest(new { ok = false, error = "Cần NetworkID và MST." });
        var row = new MstSvOrgInNetwork
        {
            NetworkID = req.NetworkID.Trim().ToUpperInvariant(),
            OrgCode = string.IsNullOrWhiteSpace(req.OrgCode) ? req.MST.Trim() : req.OrgCode.Trim(),
            MST = req.MST.Trim(),
            OrgIDSln = req.OrgIDSln?.Trim() ?? $"SLN_HDDT_{req.MST.Trim()}",
            OrgParent = req.OrgParent ?? "0",
            FlagActive = req.FlagActive ?? "1",
            LogLUDTimeUTC = UtcNowStr(),
            LogLUBy = Actor()
        };
        db.MstSvOrgInNetworks.Add(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = row, msg = $"Đã ánh xạ MST {row.MST} vào {row.NetworkID}." });
    }

    [HttpDelete("org-in-network/{id:int}")]
    public async Task<IActionResult> DeleteOrgInNetwork(int id, CancellationToken ct)
    {
        var row = await db.MstSvOrgInNetworks.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row == null) return NotFound(new { ok = false, error = "Không tìm thấy ánh xạ tổ chức." });
        db.MstSvOrgInNetworks.Remove(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, msg = "Đã xóa ánh xạ tổ chức." });
    }

    // 3. ToolGenNetWork Pipeline (11 bước) & Jobs
    [HttpPost("gen-network")]
    public async Task<IActionResult> GenNetwork([FromBody] GenNetworkReq req, CancellationToken ct = default)
    {
        var (ok, msg, job, network) = await netSvc.GenNetworkAsync(req, Actor(), ct);
        if (!ok) return BadRequest(new { ok = false, error = msg });
        return Ok(new { ok = true, msg, job, network });
    }

    [HttpGet("jobs")]
    public async Task<IActionResult> ListJobs([FromQuery] string? q = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 15, CancellationToken ct = default)
    {
        var query = db.NetworkProvisionJobs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim().ToLowerInvariant();
            query = query.Where(x => x.JobCode.ToLower().Contains(kw) || x.NetworkID.ToLower().Contains(kw) || x.MST.ToLower().Contains(kw) || x.OrgName.ToLower().Contains(kw));
        }
        var ps = Math.Clamp(pageSize, 1, 200);
        var p = Math.Max(1, page);
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.Id).Skip((p - 1) * ps).Take(ps).AsNoTracking().ToListAsync(ct);
        return Ok(new { ok = true, items, total, page = p, pageSize = ps });
    }

    // 4. Seq Controller (TRAN_NO, TCT_TRAN_NO, INVOICE_CODE, FORM_NO, COMMON)
    [HttpGet("sequences")]
    public async Task<IActionResult> ListSequences(CancellationToken ct = default)
    {
        var items = await db.SeqCounters.AsNoTracking().OrderBy(x => x.SeqKey).ToListAsync(ct);
        return Ok(new { ok = true, items, total = items.Count });
    }

    [HttpPost("sequences/next")]
    public async Task<IActionResult> NextSequence([FromBody] NextSeqReq req, CancellationToken ct = default)
    {
        var (ok, msg, value, counter) = await netSvc.NextSeqAsync(req.SeqKey, ct);
        if (!ok) return BadRequest(new { ok = false, error = msg });
        return Ok(new { ok = true, msg, value, counter });
    }

    // 5. Invoice_License & Sys_UserLicense & MstActivate
    [HttpGet("licenses")]
    public async Task<IActionResult> ListLicenses([FromQuery] string? q = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 15, CancellationToken ct = default)
    {
        var licQ = db.InvoiceLicenses.AsNoTracking();
        var usrQ = db.SysUserLicenses.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim().ToLowerInvariant();
            licQ = licQ.Where(x => x.Mst.ToLower().Contains(kw) || (x.NetworkId ?? "").ToLower().Contains(kw));
            usrQ = usrQ.Where(x => x.UserCode.ToLower().Contains(kw) || x.MST.ToLower().Contains(kw));
        }
        var ps = Math.Clamp(pageSize, 1, 200);
        var p = Math.Max(1, page);
        var total = await licQ.CountAsync(ct);
        var items = await licQ.OrderByDescending(x => x.Id).Skip((p - 1) * ps).Take(ps).AsNoTracking().ToListAsync(ct);
        var userLicenses = await usrQ.OrderByDescending(x => x.Id).Take(50).ToListAsync(ct);
        return Ok(new { ok = true, items, userLicenses, total, page = p, pageSize = ps });
    }

    [HttpPost("licenses/allocate")]
    public async Task<IActionResult> AllocateLicense([FromBody] AllocateLicenseReq req, CancellationToken ct = default)
    {
        var (ok, msg, license) = await netSvc.AllocateLicenseAsync(req, Actor(), ct);
        if (!ok) return BadRequest(new { ok = false, error = msg });
        return Ok(new { ok = true, msg, license });
    }

    [HttpPost("mst-activate")]
    public async Task<IActionResult> ActivateMst([FromBody] MstActivateReq req, CancellationToken ct = default)
    {
        var (ok, msg, nnt) = await netSvc.ActivateMstAsync(req.Mst, Actor(), ct);
        if (!ok) return BadRequest(new { ok = false, error = msg });
        return Ok(new { ok = true, msg, nnt });
    }

    // 6. Sys_Solution
    [HttpGet("solutions")]
    public async Task<IActionResult> ListSolutions([FromQuery] string? q = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 15, CancellationToken ct = default)
    {
        var query = db.SysSolutions.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim().ToLowerInvariant();
            query = query.Where(x => x.SolutionCode.ToLower().Contains(kw) || x.SolutionName.ToLower().Contains(kw));
        }
        var ps = Math.Clamp(pageSize, 1, 200);
        var p = Math.Max(1, page);
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(x => x.SolutionCode).Skip((p - 1) * ps).Take(ps).AsNoTracking().ToListAsync(ct);
        return Ok(new { ok = true, items, total, page = p, pageSize = ps });
    }

    [HttpPost("solutions")]
    public async Task<IActionResult> CreateSolution([FromBody] SysSolution input, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(input.SolutionCode) || string.IsNullOrWhiteSpace(input.SolutionName))
            return BadRequest(new { ok = false, error = "Cần SolutionCode và SolutionName." });
        var code = input.SolutionCode.Trim().ToUpperInvariant();
        if (await db.SysSolutions.AnyAsync(x => x.SolutionCode == code, ct))
            return BadRequest(new { ok = false, error = $"Giải pháp '{code}' đã tồn tại." });
        var row = new SysSolution
        {
            SolutionCode = code,
            SolutionName = input.SolutionName.Trim(),
            Version = string.IsNullOrWhiteSpace(input.Version) ? "V22.TT78" : input.Version.Trim(),
            SchemaTemplate = string.IsNullOrWhiteSpace(input.SchemaTemplate) ? $"minitvan_{code.ToLowerInvariant()}" : input.SchemaTemplate.Trim(),
            DefaultWsUrl = input.DefaultWsUrl?.Trim(),
            FlagActive = string.IsNullOrWhiteSpace(input.FlagActive) ? "1" : input.FlagActive.Trim()
        };
        db.SysSolutions.Add(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = row, msg = $"Đã thêm giải pháp {row.SolutionCode}." });
    }

    [HttpPut("solutions/{id:int}")]
    public async Task<IActionResult> UpdateSolution(int id, [FromBody] SysSolution patch, CancellationToken ct)
    {
        var row = await db.SysSolutions.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row == null) return NotFound(new { ok = false, error = "Không tìm thấy giải pháp." });
        if (!string.IsNullOrWhiteSpace(patch.SolutionName)) row.SolutionName = patch.SolutionName.Trim();
        if (!string.IsNullOrWhiteSpace(patch.Version)) row.Version = patch.Version.Trim();
        if (!string.IsNullOrWhiteSpace(patch.SchemaTemplate)) row.SchemaTemplate = patch.SchemaTemplate.Trim();
        if (patch.DefaultWsUrl != null) row.DefaultWsUrl = patch.DefaultWsUrl.Trim();
        if (!string.IsNullOrWhiteSpace(patch.FlagActive)) row.FlagActive = patch.FlagActive.Trim();
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = row, msg = $"Đã cập nhật giải pháp {row.SolutionCode}." });
    }

    [HttpDelete("solutions/{id:int}")]
    public async Task<IActionResult> DeleteSolution(int id, CancellationToken ct)
    {
        var row = await db.SysSolutions.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row == null) return NotFound(new { ok = false, error = "Không tìm thấy giải pháp." });
        db.SysSolutions.Remove(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, msg = $"Đã xóa giải pháp {row.SolutionCode}." });
    }

    // 7. Sys_Object, Sys_ObjectInModules, Sys_UserInGroup
    [HttpGet("sys-objects")]
    public async Task<IActionResult> ListSysObjects([FromQuery] string? q = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 15, CancellationToken ct = default)
    {
        var query = db.SysObjects.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim().ToLowerInvariant();
            query = query.Where(x => x.ObjectCode.ToLower().Contains(kw) || x.ObjectName.ToLower().Contains(kw));
        }
        var ps = Math.Clamp(pageSize, 1, 200);
        var p = Math.Max(1, page);
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(x => x.ObjectCode).Skip((p - 1) * ps).Take(ps).AsNoTracking().ToListAsync(ct);
        return Ok(new { ok = true, items, total, page = p, pageSize = ps });
    }

    [HttpPost("sys-objects")]
    public async Task<IActionResult> CreateSysObject([FromBody] SysObject input, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(input.ObjectCode) || string.IsNullOrWhiteSpace(input.ObjectName))
            return BadRequest(new { ok = false, error = "Cần ObjectCode và ObjectName." });
        var code = input.ObjectCode.Trim().ToUpperInvariant();
        if (await db.SysObjects.AnyAsync(x => x.ObjectCode == code, ct))
            return BadRequest(new { ok = false, error = $"ObjectCode '{code}' đã tồn tại." });
        var row = new SysObject
        {
            ObjectCode = code,
            ObjectName = input.ObjectName.Trim(),
            ServiceCode = input.ServiceCode ?? "VINATVAN",
            ObjectType = string.IsNullOrWhiteSpace(input.ObjectType) ? "FUNC" : input.ObjectType.Trim().ToUpperInvariant(),
            FlagExecModal = string.IsNullOrWhiteSpace(input.FlagExecModal) ? "0" : input.FlagExecModal.Trim(),
            FlagActive = string.IsNullOrWhiteSpace(input.FlagActive) ? "1" : input.FlagActive.Trim(),
            LogLUDTimeUTC = UtcNowStr(),
            LogLUBy = Actor()
        };
        db.SysObjects.Add(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = row, msg = $"Đã tạo đối tượng quyền {row.ObjectCode}." });
    }

    [HttpGet("sys-object-in-modules")]
    public async Task<IActionResult> ListObjectInModules([FromQuery] string? moduleCode = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 15, CancellationToken ct = default)
    {
        var query = db.SysObjectInModules.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(moduleCode))
            query = query.Where(x => x.ModuleCode == moduleCode.Trim());
        var ps = Math.Clamp(pageSize, 1, 200);
        var p = Math.Max(1, page);
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(x => x.ModuleCode).ThenBy(x => x.ObjectCode).Skip((p - 1) * ps).Take(ps).AsNoTracking().ToListAsync(ct);
        return Ok(new { ok = true, items, total, page = p, pageSize = ps });
    }

    [HttpPost("sys-object-in-modules")]
    public async Task<IActionResult> AddObjectInModule([FromBody] SysObjectInModuleReq req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.ModuleCode) || string.IsNullOrWhiteSpace(req.ObjectCode))
            return BadRequest(new { ok = false, error = "Cần ModuleCode và ObjectCode." });
        var exists = await db.SysObjectInModules.AnyAsync(x => x.ModuleCode == req.ModuleCode.Trim() && x.ObjectCode == req.ObjectCode.Trim(), ct);
        if (exists) return BadRequest(new { ok = false, error = "Ánh xạ Module-Object đã tồn tại." });
        var row = new SysObjectInModule
        {
            ModuleCode = req.ModuleCode.Trim(),
            ObjectCode = req.ObjectCode.Trim(),
            LogLUDTimeUTC = UtcNowStr(),
            LogLUBy = Actor()
        };
        db.SysObjectInModules.Add(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = row, msg = $"Đã gán {row.ObjectCode} vào module {row.ModuleCode}." });
    }

    [HttpDelete("sys-object-in-modules/{id:int}")]
    public async Task<IActionResult> DeleteObjectInModule(int id, CancellationToken ct)
    {
        var row = await db.SysObjectInModules.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row == null) return NotFound(new { ok = false, error = "Không tìm thấy bản ghi." });
        db.SysObjectInModules.Remove(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, msg = "Đã gỡ đối tượng khỏi module." });
    }

    [HttpGet("sys-user-in-groups")]
    public async Task<IActionResult> ListUserInGroups([FromQuery] string? groupCode = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 15, CancellationToken ct = default)
    {
        var query = db.SysUserInGroups.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(groupCode))
            query = query.Where(x => x.GroupCode == groupCode.Trim());
        var ps = Math.Clamp(pageSize, 1, 200);
        var p = Math.Max(1, page);
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(x => x.GroupCode).ThenBy(x => x.UserCode).Skip((p - 1) * ps).Take(ps).AsNoTracking().ToListAsync(ct);
        return Ok(new { ok = true, items, total, page = p, pageSize = ps });
    }

    [HttpPost("sys-user-in-groups")]
    public async Task<IActionResult> AddUserInGroup([FromBody] SysUserInGroupReq req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.GroupCode) || string.IsNullOrWhiteSpace(req.UserCode))
            return BadRequest(new { ok = false, error = "Cần GroupCode và UserCode." });
        var exists = await db.SysUserInGroups.AnyAsync(x => x.GroupCode == req.GroupCode.Trim() && x.UserCode == req.UserCode.Trim(), ct);
        if (exists) return BadRequest(new { ok = false, error = "Người dùng đã thuộc nhóm này." });
        var row = new SysUserInGroup
        {
            GroupCode = req.GroupCode.Trim(),
            UserCode = req.UserCode.Trim(),
            MST = req.MST?.Trim() ?? "0101243150",
            LogLUDTimeUTC = UtcNowStr(),
            LogLUBy = Actor()
        };
        db.SysUserInGroups.Add(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = row, msg = $"Đã gán {row.UserCode} vào nhóm {row.GroupCode}." });
    }

    [HttpDelete("sys-user-in-groups/{id:int}")]
    public async Task<IActionResult> DeleteUserInGroup(int id, CancellationToken ct)
    {
        var row = await db.SysUserInGroups.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row == null) return NotFound(new { ok = false, error = "Không tìm thấy phân quyền nhóm." });
        db.SysUserInGroups.Remove(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, msg = "Đã gỡ người dùng khỏi nhóm." });
    }

    // 8. ReportServer Sync, OSInos BizMeta, PaymentMethods, GovIDTypes
    [HttpPost("report-server/sync")]
    public async Task<IActionResult> SyncReportServer([FromBody] ReportServerSyncReq? req, CancellationToken ct = default)
    {
        var netId = string.IsNullOrWhiteSpace(req?.NetworkId) ? "NET0001" : req.NetworkId.Trim().ToUpperInvariant();
        var mst = string.IsNullOrWhiteSpace(req?.MST) ? "0101243150" : req.MST.Trim();
        var tempsCount = await db.TempInvoices.AsNoTracking().CountAsync(ct);
        var reportsCount = await db.RptSvInvoiceSummary01s.AsNoTracking().CountAsync(ct);
        var log = new ExternalTvanSyncLog
        {
            Provider = "REPORT_SERVER",
            Direction = "SYNC",
            RefCode = $"RPT-{netId}-{DateTime.UtcNow:yyyyMMddHHmmss}",
            MST = mst,
            Status = "SYNCED",
            ResponseCode = "200",
            Summary = $"Đồng bộ ReportServer cho Network {netId} ({tempsCount} mẫu HĐ, {reportsCount} dòng BC01)."
        };
        db.ExternalTvanSyncLogs.Add(log);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, msg = log.Summary, tempsCount, reportsCount, log });
    }

    [HttpGet("inos/biz-meta")]
    public async Task<IActionResult> ListInosBizMeta([FromQuery] string? category = null, CancellationToken ct = default)
    {
        var query = db.InosBizMetas.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(x => x.Category == category.Trim().ToUpperInvariant());
        var items = await query.OrderBy(x => x.Category).ThenBy(x => x.Code).ToListAsync(ct);
        return Ok(new { ok = true, items, total = items.Count });
    }

    [HttpPost("inos/biz-meta")]
    public async Task<IActionResult> CreateInosBizMeta([FromBody] InosBizMeta input, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(input.Code) || string.IsNullOrWhiteSpace(input.Name))
            return BadRequest(new { ok = false, error = "Cần Code và Name." });
        var cat = string.IsNullOrWhiteSpace(input.Category) ? "BIZ_FIELD" : input.Category.Trim().ToUpperInvariant();
        var code = input.Code.Trim().ToUpperInvariant();
        if (await db.InosBizMetas.AnyAsync(x => x.Category == cat && x.Code == code, ct))
            return BadRequest(new { ok = false, error = $"Mã '{cat}/{code}' đã tồn tại." });
        var row = new InosBizMeta { Category = cat, Code = code, Name = input.Name.Trim(), FlagActive = "1" };
        db.InosBizMetas.Add(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = row, msg = $"Đã thêm {cat}: {row.Name}." });
    }

    [HttpGet("payment-methods")]
    public async Task<IActionResult> ListPaymentMethods([FromQuery] string? q = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 15, CancellationToken ct = default)
    {
        var query = db.MstPaymentMethods.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim().ToLowerInvariant();
            query = query.Where(x => x.PaymentMethodCode.ToLower().Contains(kw) || x.PaymentMethodName.ToLower().Contains(kw));
        }
        var ps = Math.Clamp(pageSize, 1, 200);
        var p = Math.Max(1, page);
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(x => x.PaymentMethodCode).Skip((p - 1) * ps).Take(ps).AsNoTracking().ToListAsync(ct);
        return Ok(new { ok = true, items, total, page = p, pageSize = ps });
    }

    [HttpPost("payment-methods")]
    public async Task<IActionResult> CreatePaymentMethod([FromBody] MstPaymentMethod input, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(input.PaymentMethodCode) || string.IsNullOrWhiteSpace(input.PaymentMethodName))
            return BadRequest(new { ok = false, error = "Cần PaymentMethodCode và PaymentMethodName." });
        var code = input.PaymentMethodCode.Trim().ToUpperInvariant();
        if (await db.MstPaymentMethods.AnyAsync(x => x.PaymentMethodCode == code, ct))
            return BadRequest(new { ok = false, error = $"Hình thức TT '{code}' đã tồn tại." });
        var row = new MstPaymentMethod
        {
            PaymentMethodCode = code,
            NetworkID = string.IsNullOrWhiteSpace(input.NetworkID) ? "NET0001" : input.NetworkID.Trim(),
            PaymentMethodName = input.PaymentMethodName.Trim(),
            Remark = input.Remark?.Trim(),
            FlagActive = string.IsNullOrWhiteSpace(input.FlagActive) ? "1" : input.FlagActive.Trim()
        };
        db.MstPaymentMethods.Add(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = row, msg = $"Đã thêm hình thức thanh toán {row.PaymentMethodCode}." });
    }

    [HttpPut("payment-methods/{id:int}")]
    public async Task<IActionResult> UpdatePaymentMethod(int id, [FromBody] MstPaymentMethod patch, CancellationToken ct)
    {
        var row = await db.MstPaymentMethods.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row == null) return NotFound(new { ok = false, error = "Không tìm thấy hình thức thanh toán." });
        if (!string.IsNullOrWhiteSpace(patch.PaymentMethodName)) row.PaymentMethodName = patch.PaymentMethodName.Trim();
        if (patch.Remark != null) row.Remark = patch.Remark.Trim();
        if (!string.IsNullOrWhiteSpace(patch.FlagActive)) row.FlagActive = patch.FlagActive.Trim();
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = row, msg = $"Đã cập nhật {row.PaymentMethodCode}." });
    }

    [HttpDelete("payment-methods/{id:int}")]
    public async Task<IActionResult> DeletePaymentMethod(int id, CancellationToken ct)
    {
        var row = await db.MstPaymentMethods.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row == null) return NotFound(new { ok = false, error = "Không tìm thấy hình thức thanh toán." });
        db.MstPaymentMethods.Remove(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, msg = $"Đã xóa {row.PaymentMethodCode}." });
    }

    [HttpGet("gov-id-types")]
    public async Task<IActionResult> ListGovIdTypes(CancellationToken ct = default)
    {
        var items = await db.MstGovIdTypes.AsNoTracking().OrderBy(x => x.GovIDType).ToListAsync(ct);
        return Ok(new { ok = true, items, total = items.Count });
    }

    [HttpPost("gov-id-types")]
    public async Task<IActionResult> CreateGovIdType([FromBody] MstGovIdType input, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(input.GovIDType) || string.IsNullOrWhiteSpace(input.GovIDTypeName))
            return BadRequest(new { ok = false, error = "Cần GovIDType và GovIDTypeName." });
        var code = input.GovIDType.Trim().ToUpperInvariant();
        if (await db.MstGovIdTypes.AnyAsync(x => x.GovIDType == code, ct))
            return BadRequest(new { ok = false, error = $"Loại giấy tờ '{code}' đã tồn tại." });
        var row = new MstGovIdType { GovIDType = code, GovIDTypeName = input.GovIDTypeName.Trim(), FlagActive = "1" };
        db.MstGovIdTypes.Add(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = row, msg = $"Đã thêm loại giấy tờ {row.GovIDType}." });
    }
}
