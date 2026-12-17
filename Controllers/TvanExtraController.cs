using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Models;
using MiniTVAN.Services;

namespace MiniTVAN.Controllers;

/// <summary>
/// API hợp nhất TVAN Core &amp; ToolGenNetWork dưới namespace <c>/api/v1/tvan-extra</c>:
/// - mst-org-cks (MstOrgCKS — Chứng thư số / CKS của tổ chức MST)
/// - log-nktn (LogNKTN — Nhật ký truyền nhận CQT)
/// - osefy-tvan (OSEFYTVAN — Cấu hình hệ thống trung gian TVAN)
/// - mst-tvan-integ (MstTVANInteg — Cấu hình tích hợp đối tác TVAN)
/// - gen-network (ToolGenNetWork — Tự động cấp phát tenant/network)
/// </summary>
[ApiController]
[Microsoft.AspNetCore.Authorization.Authorize]
[Route("api/v1/tvan-extra")]
[Produces("application/json")]
public class TvanExtraController(
    AppDbContext db,
    INetworkProvisioningService netSvc,
    ITvanExtendedService extSvc) : ControllerBase
{
    private string Actor() => Request.Headers["X-User"].FirstOrDefault() ?? "admin";
    private static string UtcNowStr() => DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    public sealed record ExtraOrgCksReq(
        int? NntId = null,
        string? Mst = null,
        string? CaNumber = null,
        string? CaOrg = null,
        string? Subject = null,
        string? CaEffDTimeUtcStart = null,
        string? CaEffDTimeUtcEnd = null,
        string? CtsPath = null,
        string? FlagActive = "1");

    public sealed record ExtraOsEfyReq(
        string? ConfigCode = null,
        string? SystemName = null,
        string? ProviderCode = "OSEFYTVAN",
        string? MstTvan = "0108999001",
        string? EndpointUrl = null,
        string? SoapAction = null,
        string? ProtocolVersion = "TT78-2.1.0",
        int? TimeoutSeconds = 30,
        int? RetryCount = 3,
        string? FlagActive = "1",
        string? Remark = null);

    // 1. MstOrgCKS — Chứng thư số / CKS của tổ chức MST
    [HttpGet("mst-org-cks")]
    public async Task<IActionResult> ListOrgCks(
        [FromQuery] string? q = null,
        [FromQuery] string? mst = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 15,
        CancellationToken ct = default)
    {
        var query = db.NntCks.AsNoTracking().Include(x => x.Nnt).AsQueryable();
        if (!string.IsNullOrWhiteSpace(mst))
        {
            var m = mst.Trim();
            query = query.Where(x => x.Nnt != null && x.Nnt.Mst == m);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim().ToLowerInvariant();
            query = query.Where(x =>
                x.CaNumber.ToLower().Contains(kw) ||
                (x.CaOrg ?? "").ToLower().Contains(kw) ||
                (x.Subject ?? "").ToLower().Contains(kw) ||
                (x.Nnt != null && (x.Nnt.Mst.ToLower().Contains(kw) || x.Nnt.Name.ToLower().Contains(kw))));
        }

        var ps = Math.Clamp(pageSize, 1, 200);
        var p = Math.Max(1, page);
        var total = await query.CountAsync(ct);
        var list = await query.OrderByDescending(x => x.Id).Skip((p - 1) * ps).Take(ps).AsNoTracking().ToListAsync(ct);
        var items = list.Select(c => new
        {
            c.Id,
            c.NntId,
            mst = c.Nnt?.Mst ?? "",
            nntName = c.Nnt?.Name ?? "",
            c.CaNumber,
            c.CaOrg,
            c.Subject,
            c.CaEffDTimeUtcStart,
            c.CaEffDTimeUtcEnd,
            c.CtsPath,
            c.FlagActive,
            c.CreatedAt
        });
        return Ok(new { ok = true, items, total, page = p, pageSize = ps });
    }

    [HttpPost("mst-org-cks")]
    public async Task<IActionResult> CreateOrgCks([FromBody] ExtraOrgCksReq req, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(req.CaNumber))
            return BadRequest(new { ok = false, error = "Cần nhập Số serial chứng thư số (CaNumber)." });

        Nnt? nnt = req.NntId is > 0
            ? await db.Nnts.FirstOrDefaultAsync(n => n.Id == req.NntId.Value, ct)
            : !string.IsNullOrWhiteSpace(req.Mst)
                ? await db.Nnts.FirstOrDefaultAsync(n => n.Mst == req.Mst.Trim(), ct)
                : await db.Nnts.OrderBy(n => n.Id).FirstOrDefaultAsync(ct);

        if (nnt == null)
            return BadRequest(new { ok = false, error = $"Không tìm thấy NNT với MST '{req.Mst}'." });

        var caNum = req.CaNumber.Trim();
        if (await db.NntCks.AnyAsync(c => c.NntId == nnt.Id && c.CaNumber == caNum, ct))
            return BadRequest(new { ok = false, error = $"Chứng thư số '{caNum}' đã tồn tại cho MST {nnt.Mst}." });

        var row = new NntCks
        {
            NntId = nnt.Id,
            CaNumber = caNum,
            CaOrg = string.IsNullOrWhiteSpace(req.CaOrg) ? "VNPT-CA" : req.CaOrg.Trim(),
            Subject = string.IsNullOrWhiteSpace(req.Subject) ? $"CN={nnt.Name}, MST={nnt.Mst}" : req.Subject.Trim(),
            CaEffDTimeUtcStart = string.IsNullOrWhiteSpace(req.CaEffDTimeUtcStart)
                ? DateTime.UtcNow.ToString("yyyy-MM-dd 00:00:00", CultureInfo.InvariantCulture)
                : req.CaEffDTimeUtcStart.Trim(),
            CaEffDTimeUtcEnd = string.IsNullOrWhiteSpace(req.CaEffDTimeUtcEnd)
                ? DateTime.UtcNow.AddYears(3).ToString("yyyy-MM-dd 23:59:59", CultureInfo.InvariantCulture)
                : req.CaEffDTimeUtcEnd.Trim(),
            CtsPath = req.CtsPath?.Trim(),
            FlagActive = string.IsNullOrWhiteSpace(req.FlagActive) ? "1" : req.FlagActive.Trim()
        };
        db.NntCks.Add(row);
        await db.SaveChangesAsync(ct);

        return Ok(new
        {
            ok = true,
            item = new
            {
                row.Id,
                row.NntId,
                mst = nnt.Mst,
                nntName = nnt.Name,
                row.CaNumber,
                row.CaOrg,
                row.Subject,
                row.CaEffDTimeUtcStart,
                row.CaEffDTimeUtcEnd,
                row.CtsPath,
                row.FlagActive
            },
            msg = $"Đã thêm CKS {caNum} cho MST {nnt.Mst}."
        });
    }

    [HttpPut("mst-org-cks/{id:int}")]
    public async Task<IActionResult> UpdateOrgCks(int id, [FromBody] ExtraOrgCksReq patch, CancellationToken ct = default)
    {
        var row = await db.NntCks.Include(x => x.Nnt).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row == null) return NotFound(new { ok = false, error = "Không tìm thấy chứng thư số (CKS)." });

        if (!string.IsNullOrWhiteSpace(patch.CaNumber)) row.CaNumber = patch.CaNumber.Trim();
        if (!string.IsNullOrWhiteSpace(patch.CaOrg)) row.CaOrg = patch.CaOrg.Trim();
        if (patch.Subject != null) row.Subject = patch.Subject.Trim();
        if (patch.CaEffDTimeUtcStart != null) row.CaEffDTimeUtcStart = patch.CaEffDTimeUtcStart.Trim();
        if (patch.CaEffDTimeUtcEnd != null) row.CaEffDTimeUtcEnd = patch.CaEffDTimeUtcEnd.Trim();
        if (patch.CtsPath != null) row.CtsPath = patch.CtsPath.Trim();
        if (!string.IsNullOrWhiteSpace(patch.FlagActive)) row.FlagActive = patch.FlagActive.Trim();
        row.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = new { row.Id, row.NntId, mst = row.Nnt?.Mst ?? "", row.CaNumber, row.CaOrg, row.Subject, row.FlagActive }, msg = $"Đã cập nhật CKS {row.CaNumber}." });
    }

    [HttpDelete("mst-org-cks/{id:int}")]
    public async Task<IActionResult> DeleteOrgCks(int id, CancellationToken ct = default)
    {
        var row = await db.NntCks.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row == null) return NotFound(new { ok = false, error = "Không tìm thấy chứng thư số (CKS)." });
        db.NntCks.Remove(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, msg = $"Đã xóa CKS {row.CaNumber}." });
    }

    // 2. LogNKTN — Nhật ký truyền nhận CQT
    [HttpGet("log-nktn")]
    public async Task<IActionResult> ListLogNktn(
        [FromQuery] string? q = null,
        [FromQuery] string? mstSeller = null,
        [FromQuery] string? mstBuyer = null,
        [FromQuery] string? messageStatus = null,
        [FromQuery] string? typeCode = null,
        [FromQuery] string? tag = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 15,
        CancellationToken ct = default)
    {
        var query = db.LogTctTransactions.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(mstSeller)) query = query.Where(x => x.MSTSeller.Contains(mstSeller.Trim()));
        if (!string.IsNullOrWhiteSpace(mstBuyer)) query = query.Where(x => (x.MSTBuyer ?? "").Contains(mstBuyer.Trim()));
        if (!string.IsNullOrWhiteSpace(messageStatus)) query = query.Where(x => x.MessageStatus == messageStatus.Trim());
        if (!string.IsNullOrWhiteSpace(typeCode)) query = query.Where(x => x.TypeCode == typeCode.Trim());
        if (!string.IsNullOrWhiteSpace(tag)) query = query.Where(x => (x.Tag ?? "").Contains(tag.Trim()));
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim().ToLowerInvariant();
            query = query.Where(x =>
                x.MessageRefCode.ToLower().Contains(kw) ||
                x.MessageAction.ToLower().Contains(kw) ||
                x.MSTSeller.ToLower().Contains(kw) ||
                (x.InvoiceCode ?? "").ToLower().Contains(kw) ||
                x.MessageResult.ToLower().Contains(kw));
        }

        var ps = Math.Clamp(pageSize, 1, 200);
        var p = Math.Max(1, page);
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.Id).Skip((p - 1) * ps).Take(ps).AsNoTracking().ToListAsync(ct);
        return Ok(new { ok = true, items, total, page = p, pageSize = ps });
    }

    [HttpPost("log-nktn")]
    public async Task<IActionResult> CreateLogNktn([FromBody] LogTctTransaction input, CancellationToken ct = default)
    {
        var refCode = string.IsNullOrWhiteSpace(input.MessageRefCode)
            ? $"NKTN-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}"
            : input.MessageRefCode.Trim();
        if (await db.LogTctTransactions.AnyAsync(x => x.MessageRefCode == refCode, ct))
            return BadRequest(new { ok = false, error = $"Mã thông điệp '{refCode}' đã tồn tại." });

        var row = new LogTctTransaction
        {
            MessageRefCode = refCode,
            MessageAction = string.IsNullOrWhiteSpace(input.MessageAction) ? "SEND_TCT" : input.MessageAction.Trim(),
            MSTSeller = string.IsNullOrWhiteSpace(input.MSTSeller) ? "0101243150" : input.MSTSeller.Trim(),
            MSTBuyer = input.MSTBuyer?.Trim(),
            InvoiceCode = input.InvoiceCode?.Trim(),
            TypeCode = string.IsNullOrWhiteSpace(input.TypeCode) ? "200" : input.TypeCode.Trim(),
            MessageStatus = string.IsNullOrWhiteSpace(input.MessageStatus) ? "SENT" : input.MessageStatus.Trim(),
            MessageResult = string.IsNullOrWhiteSpace(input.MessageResult) ? "202 - Đã tiếp nhận" : input.MessageResult.Trim(),
            Tag = string.IsNullOrWhiteSpace(input.Tag) ? "PBan2.1.0" : input.Tag.Trim(),
            XmlDigest = input.XmlDigest?.Trim(),
            DetailText = input.DetailText?.Trim()
        };
        db.LogTctTransactions.Add(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = row, msg = $"Đã ghi nhận nhật ký CQT {row.MessageRefCode}." });
    }

    [HttpPut("log-nktn/{id:int}")]
    public async Task<IActionResult> UpdateLogNktn(int id, [FromBody] LogTctTransaction patch, CancellationToken ct = default)
    {
        var row = await db.LogTctTransactions.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row == null) return NotFound(new { ok = false, error = "Không tìm thấy bản ghi Log_NKTN." });

        if (!string.IsNullOrWhiteSpace(patch.MessageStatus)) row.MessageStatus = patch.MessageStatus.Trim();
        if (!string.IsNullOrWhiteSpace(patch.MessageResult)) row.MessageResult = patch.MessageResult.Trim();
        if (patch.DetailText != null) row.DetailText = patch.DetailText.Trim();
        if (patch.Tag != null) row.Tag = patch.Tag.Trim();

        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = row, msg = $"Đã cập nhật nhật ký {row.MessageRefCode}." });
    }

    [HttpDelete("log-nktn/{id:int}")]
    public async Task<IActionResult> DeleteLogNktn(int id, CancellationToken ct = default)
    {
        var row = await db.LogTctTransactions.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row == null) return NotFound(new { ok = false, error = "Không tìm thấy bản ghi Log_NKTN." });
        db.LogTctTransactions.Remove(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, msg = $"Đã xóa nhật ký {row.MessageRefCode}." });
    }

    // 3. OSEFYTVAN — Cấu hình hệ thống trung gian TVAN
    [HttpGet("osefy-tvan")]
    public async Task<IActionResult> ListOsEfyTvan(
        [FromQuery] string? q = null,
        [FromQuery] string? providerCode = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 15,
        CancellationToken ct = default)
    {
        var query = db.OsEfyTvanConfigs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(providerCode))
        {
            var pc = providerCode.Trim().ToUpperInvariant();
            query = query.Where(x => x.ProviderCode == pc);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim().ToLowerInvariant();
            query = query.Where(x =>
                x.ConfigCode.ToLower().Contains(kw) ||
                x.SystemName.ToLower().Contains(kw) ||
                x.MstTvan.ToLower().Contains(kw) ||
                x.EndpointUrl.ToLower().Contains(kw));
        }

        var ps = Math.Clamp(pageSize, 1, 200);
        var p = Math.Max(1, page);
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.Id).Skip((p - 1) * ps).Take(ps).AsNoTracking().ToListAsync(ct);
        return Ok(new { ok = true, items, total, page = p, pageSize = ps });
    }

    [HttpPost("osefy-tvan")]
    public async Task<IActionResult> CreateOsEfyTvan([FromBody] ExtraOsEfyReq req, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(req.ConfigCode) || string.IsNullOrWhiteSpace(req.SystemName))
            return BadRequest(new { ok = false, error = "Cần nhập Mã cấu hình (ConfigCode) và Tên hệ thống (SystemName)." });

        var code = req.ConfigCode.Trim().ToUpperInvariant();
        if (await db.OsEfyTvanConfigs.AnyAsync(x => x.ConfigCode == code, ct))
            return BadRequest(new { ok = false, error = $"Cấu hình OSEFYTVAN '{code}' đã tồn tại." });

        var row = new OsEfyTvanConfig
        {
            ConfigCode = code,
            SystemName = req.SystemName.Trim(),
            ProviderCode = string.IsNullOrWhiteSpace(req.ProviderCode) ? "OSEFYTVAN" : req.ProviderCode.Trim().ToUpperInvariant(),
            MstTvan = string.IsNullOrWhiteSpace(req.MstTvan) ? "0108999001" : req.MstTvan.Trim(),
            EndpointUrl = string.IsNullOrWhiteSpace(req.EndpointUrl) ? "https://tvan-gw.vinatvan.vn/efy/v2/tt78" : req.EndpointUrl.Trim(),
            SoapAction = string.IsNullOrWhiteSpace(req.SoapAction) ? "TransmitInvoiceTT78" : req.SoapAction.Trim(),
            ProtocolVersion = string.IsNullOrWhiteSpace(req.ProtocolVersion) ? "TT78-2.1.0" : req.ProtocolVersion.Trim(),
            TimeoutSeconds = Math.Clamp(req.TimeoutSeconds ?? 30, 5, 300),
            RetryCount = Math.Clamp(req.RetryCount ?? 3, 0, 10),
            FlagActive = string.IsNullOrWhiteSpace(req.FlagActive) ? "1" : req.FlagActive.Trim(),
            Remark = req.Remark?.Trim(),
            LogLUDTimeUTC = UtcNowStr(),
            LogLUBy = Actor()
        };
        db.OsEfyTvanConfigs.Add(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = row, msg = $"Đã tạo cấu hình hệ thống trung gian {row.ConfigCode}." });
    }

    [HttpPut("osefy-tvan/{id:int}")]
    public async Task<IActionResult> UpdateOsEfyTvan(int id, [FromBody] ExtraOsEfyReq patch, CancellationToken ct = default)
    {
        var row = await db.OsEfyTvanConfigs.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row == null) return NotFound(new { ok = false, error = "Không tìm thấy cấu hình OSEFYTVAN." });

        if (!string.IsNullOrWhiteSpace(patch.SystemName)) row.SystemName = patch.SystemName.Trim();
        if (!string.IsNullOrWhiteSpace(patch.ProviderCode)) row.ProviderCode = patch.ProviderCode.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(patch.MstTvan)) row.MstTvan = patch.MstTvan.Trim();
        if (!string.IsNullOrWhiteSpace(patch.EndpointUrl)) row.EndpointUrl = patch.EndpointUrl.Trim();
        if (patch.SoapAction != null) row.SoapAction = patch.SoapAction.Trim();
        if (!string.IsNullOrWhiteSpace(patch.ProtocolVersion)) row.ProtocolVersion = patch.ProtocolVersion.Trim();
        if (patch.TimeoutSeconds.HasValue) row.TimeoutSeconds = Math.Clamp(patch.TimeoutSeconds.Value, 5, 300);
        if (patch.RetryCount.HasValue) row.RetryCount = Math.Clamp(patch.RetryCount.Value, 0, 10);
        if (!string.IsNullOrWhiteSpace(patch.FlagActive)) row.FlagActive = patch.FlagActive.Trim();
        if (patch.Remark != null) row.Remark = patch.Remark.Trim();
        row.LogLUDTimeUTC = UtcNowStr();
        row.LogLUBy = Actor();

        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = row, msg = $"Đã cập nhật cấu hình {row.ConfigCode}." });
    }

    [HttpDelete("osefy-tvan/{id:int}")]
    public async Task<IActionResult> DeleteOsEfyTvan(int id, CancellationToken ct = default)
    {
        var row = await db.OsEfyTvanConfigs.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row == null) return NotFound(new { ok = false, error = "Không tìm thấy cấu hình OSEFYTVAN." });
        db.OsEfyTvanConfigs.Remove(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, msg = $"Đã xóa cấu hình {row.ConfigCode}." });
    }

    [HttpPost("osefy-tvan/{id:int}/test-sync")]
    public async Task<IActionResult> TestSyncOsEfyTvan(int id, CancellationToken ct = default)
    {
        var cfg = await db.OsEfyTvanConfigs.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (cfg == null) return NotFound(new { ok = false, error = "Không tìm thấy cấu hình OSEFYTVAN." });

        var (ok, msg, log) = await extSvc.ExecuteEfyActionAsync("SEND", cfg.MstTvan, null, $"{cfg.ConfigCode}-{DateTime.UtcNow:HHmmss}", Actor(), ct);
        return Ok(new { ok, msg, config = cfg, log });
    }

    // 4. MstTVANInteg — Cấu hình tích hợp đối tác TVAN
    [HttpGet("mst-tvan-integ")]
    public async Task<IActionResult> ListTvanInteg(
        [FromQuery] string? q = null,
        [FromQuery] string? networkId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 15,
        CancellationToken ct = default)
    {
        var query = db.MstTvanIntegs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(networkId))
        {
            var net = networkId.Trim().ToUpperInvariant();
            query = query.Where(x => x.NetworkID == net);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim().ToLowerInvariant();
            query = query.Where(x =>
                x.OrgCode.ToLower().Contains(kw) ||
                x.NetworkID.ToLower().Contains(kw) ||
                x.IntegrationMode.ToLower().Contains(kw) ||
                (x.EndpointUrl ?? "").ToLower().Contains(kw));
        }

        var ps = Math.Clamp(pageSize, 1, 200);
        var p = Math.Max(1, page);
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.Id).Skip((p - 1) * ps).Take(ps).AsNoTracking().ToListAsync(ct);
        return Ok(new { ok = true, items, total, page = p, pageSize = ps });
    }

    [HttpPost("mst-tvan-integ")]
    public async Task<IActionResult> CreateTvanInteg([FromBody] MstTvanInteg input, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(input.OrgCode))
            return BadRequest(new { ok = false, error = "Cần OrgCode (MST đơn vị)." });

        var code = input.OrgCode.Trim();
        if (await db.MstTvanIntegs.AnyAsync(x => x.OrgCode == code, ct))
            return BadRequest(new { ok = false, error = $"Cấu hình tích hợp cho '{code}' đã tồn tại." });

        var row = new MstTvanInteg
        {
            OrgCode = code,
            NetworkID = string.IsNullOrWhiteSpace(input.NetworkID) ? "NET0001" : input.NetworkID.Trim().ToUpperInvariant(),
            MSTTCTN_In = string.IsNullOrWhiteSpace(input.MSTTCTN_In) ? "0108999001" : input.MSTTCTN_In.Trim(),
            MSTTCTN_Out = string.IsNullOrWhiteSpace(input.MSTTCTN_Out) ? "0106713804" : input.MSTTCTN_Out.Trim(),
            IntegrationMode = string.IsNullOrWhiteSpace(input.IntegrationMode) ? "TCT_HILO_2.1.0" : input.IntegrationMode.Trim(),
            EndpointUrl = string.IsNullOrWhiteSpace(input.EndpointUrl) ? "https://tvandemo.hilo.com.vn/api/v2/tt78/transmit" : input.EndpointUrl.Trim(),
            FlagActive = string.IsNullOrWhiteSpace(input.FlagActive) ? "1" : input.FlagActive.Trim(),
            LogLUDTimeUTC = UtcNowStr(),
            LogLUBy = Actor()
        };
        db.MstTvanIntegs.Add(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = row, msg = $"Đã tạo cấu hình tích hợp TVAN cho {row.OrgCode}." });
    }

    [HttpPut("mst-tvan-integ/{id:int}")]
    public async Task<IActionResult> UpdateTvanInteg(int id, [FromBody] MstTvanInteg patch, CancellationToken ct = default)
    {
        var row = await db.MstTvanIntegs.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row == null) return NotFound(new { ok = false, error = "Không tìm thấy cấu hình tích hợp TVAN." });

        if (!string.IsNullOrWhiteSpace(patch.NetworkID)) row.NetworkID = patch.NetworkID.Trim().ToUpperInvariant();
        if (patch.MSTTCTN_In != null) row.MSTTCTN_In = patch.MSTTCTN_In.Trim();
        if (patch.MSTTCTN_Out != null) row.MSTTCTN_Out = patch.MSTTCTN_Out.Trim();
        if (!string.IsNullOrWhiteSpace(patch.IntegrationMode)) row.IntegrationMode = patch.IntegrationMode.Trim();
        if (patch.EndpointUrl != null) row.EndpointUrl = patch.EndpointUrl.Trim();
        if (!string.IsNullOrWhiteSpace(patch.FlagActive)) row.FlagActive = patch.FlagActive.Trim();
        row.LogLUDTimeUTC = UtcNowStr();
        row.LogLUBy = Actor();

        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = row, msg = $"Đã cập nhật cấu hình tích hợp {row.OrgCode}." });
    }

    [HttpDelete("mst-tvan-integ/{id:int}")]
    public async Task<IActionResult> DeleteTvanInteg(int id, CancellationToken ct = default)
    {
        var row = await db.MstTvanIntegs.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row == null) return NotFound(new { ok = false, error = "Không tìm thấy cấu hình tích hợp TVAN." });
        db.MstTvanIntegs.Remove(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, msg = $"Đã xóa cấu hình tích hợp {row.OrgCode}." });
    }

    // 5. ToolGenNetWork — Auto-provision tenant/network (GET list + POST provision)
    [HttpGet("gen-network")]
    public async Task<IActionResult> ListProvisionedNetworks(
        [FromQuery] string? q = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 15,
        CancellationToken ct = default)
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
        var networks = await query.OrderByDescending(x => x.Id).Skip((p - 1) * ps).Take(ps).AsNoTracking().ToListAsync(ct);
        var jobs = await db.NetworkProvisionJobs.AsNoTracking().OrderByDescending(j => j.Id).Take(50).ToListAsync(ct);

        var items = networks.Select(n =>
        {
            var latestJob = jobs.FirstOrDefault(j => j.NetworkID == n.NetworkID || j.MST == n.MST);
            return new
            {
                n.Id,
                n.NetworkID,
                n.NetworkName,
                n.MST,
                orgId = n.OrgIDSln ?? $"SLN_HDDT_{n.MST}",
                dbConfig = new
                {
                    dbUrl = n.DBUrlAddr,
                    wsUrl = n.WSUrlAddr,
                    coreAddr = n.CoreAddr,
                    schemaInitialized = n.SchemaInitialized
                },
                n.ProvisionStep,
                n.FlagActive,
                latestJobCode = latestJob?.JobCode,
                licenseQty = latestJob?.LicenseQty ?? 0,
                n.CreatedAt
            };
        });

        return Ok(new { ok = true, items, jobs, total, page = p, pageSize = ps });
    }

    [HttpPost("gen-network")]
    public async Task<IActionResult> ProvisionNetwork([FromBody] GenNetworkReq req, CancellationToken ct = default)
    {
        var (ok, msg, job, network) = await netSvc.GenNetworkAsync(req, Actor(), ct);
        if (!ok || network == null || job == null)
            return BadRequest(new { ok = false, error = msg });

        var nnt = await db.Nnts.AsNoTracking().FirstOrDefaultAsync(n => n.Mst == network.MST, ct);
        var cks = nnt != null
            ? await db.NntCks.AsNoTracking().OrderByDescending(c => c.Id).FirstOrDefaultAsync(c => c.NntId == nnt.Id, ct)
            : null;
        var adminLic = await db.SysUserLicenses.AsNoTracking()
            .OrderByDescending(u => u.Id)
            .FirstOrDefaultAsync(u => u.MST == network.MST && u.NetworkID == network.NetworkID, ct);

        return Ok(new
        {
            ok = true,
            msg,
            networkId = network.NetworkID,
            orgId = network.OrgIDSln ?? $"SLN_HDDT_{network.MST}",
            dbConfig = new
            {
                dbUrl = network.DBUrlAddr,
                wsUrl = network.WSUrlAddr,
                coreAddr = network.CoreAddr,
                schemaInitialized = network.SchemaInitialized
            },
            cks = cks == null ? null : new { cks.Id, cks.CaNumber, cks.CaOrg, cks.Subject, cks.CtsPath, cks.FlagActive },
            adminUser = adminLic?.UserCode ?? req.UserCode ?? $"admin@{network.MST}.vn",
            job,
            network
        });
    }
}
