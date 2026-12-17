using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Models;
using MiniTVAN.Services;

namespace MiniTVAN.Controllers;

/// <summary>
/// API đóng gói 17 controller TVAN + WebAdmin bổ sung:
/// Mst_OrgCKS, LogNKTN, Mst_TVANInteg, Mst_Organization, Mst_OrganizationTCGP, Mst_OrganizationTCTN,
/// Mst_TypeCode, Mst_MessageTemplate, Mst_DynamicComma, Mst_SortColumnInvoice, TempInvoice_SortColumnInvoice,
/// Mst_ColumnConfig, Mst_Order, OSEFYTVAN, OSHiloTVAN, OSAccounting_TVAN_InvoiceInvoice, ELTSSyncManual, invoiceHub.
/// </summary>
[ApiController]
[Microsoft.AspNetCore.Authorization.Authorize]
[Route("api/v1/tvan-extended")]
[Produces("application/json")]
public class TvanExtendedController(AppDbContext db, ITvanExtendedService extSvc) : ControllerBase
{
    private string Actor() => Request.Headers["X-User"].FirstOrDefault() ?? "admin";
    private static string UtcNowStr() => DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    public sealed record OrgCksReq(int? NntId, string? Mst, string CaNumber, string? CaOrg = null, string? Subject = null, string? CaEffDTimeUtcStart = null, string? CaEffDTimeUtcEnd = null, string? CtsPath = null, string? FlagActive = "1");
    public sealed record TempSortColumnSaveItem(string ColumnCode, int Idx, string ColumnName, string? ColumnType = "STATIC", string? DBPhysicalType = "TEXT", string? FlagActive = "1");
    public sealed record TempSortColumnSaveReq(string TInvoiceCode, string VATMode, string? MST, List<TempSortColumnSaveItem> Items);
    public sealed record EfyActionReq(string? Mst = null, string? InvoiceNo = null, string? RefCode = null);
    public sealed record HiloSendReq(int? InvoiceId = null, string? Mst = null, string? MessageType = "200");
    public sealed record AccountingSyncReq(string? Mst = null, string? InvoiceNo = null, bool PushFlag = true);
    public sealed record EltsSyncReq(string? NetworkId = null, string? Mst = null);
    public sealed record HubBroadcastReq(string? MstSeller = null, string? InvoiceCode = null, string? MessageStatus = "ACCEPTED", string? MessageResult = null);

    // 1. Mst_OrgCKS (Chữ ký số tập trung trên toàn NNT)
    [HttpGet("mst-org-cks")]
    public async Task<IActionResult> ListOrgCks([FromQuery] string? q = null, [FromQuery] string? mst = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 15, CancellationToken ct = default)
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
    public async Task<IActionResult> CreateOrgCks([FromBody] OrgCksReq req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.CaNumber))
            return BadRequest(new { ok = false, error = "Cần nhập Số serial chứng thư số (CaNumber)." });

        Nnt? nnt = req.NntId is > 0
            ? await db.Nnts.FirstOrDefaultAsync(n => n.Id == req.NntId.Value, ct)
            : await db.Nnts.FirstOrDefaultAsync(n => n.Mst == (req.Mst ?? "").Trim(), ct);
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
            CaEffDTimeUtcStart = string.IsNullOrWhiteSpace(req.CaEffDTimeUtcStart) ? DateTime.UtcNow.ToString("yyyy-MM-dd 00:00:00") : req.CaEffDTimeUtcStart.Trim(),
            CaEffDTimeUtcEnd = string.IsNullOrWhiteSpace(req.CaEffDTimeUtcEnd) ? DateTime.UtcNow.AddYears(3).ToString("yyyy-MM-dd 23:59:59") : req.CaEffDTimeUtcEnd.Trim(),
            CtsPath = req.CtsPath?.Trim(),
            FlagActive = string.IsNullOrWhiteSpace(req.FlagActive) ? "1" : req.FlagActive.Trim()
        };
        db.NntCks.Add(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = new { row.Id, row.NntId, mst = nnt.Mst, nntName = nnt.Name, row.CaNumber, row.CaOrg, row.Subject, row.CaEffDTimeUtcStart, row.CaEffDTimeUtcEnd, row.FlagActive }, msg = $"Đã thêm CKS {caNum} cho MST {nnt.Mst}." });
    }

    [HttpPut("mst-org-cks/{id:int}")]
    public async Task<IActionResult> UpdateOrgCks(int id, [FromBody] OrgCksReq patch, CancellationToken ct)
    {
        var row = await db.NntCks.Include(x => x.Nnt).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row == null) return NotFound(new { ok = false, error = "Không tìm thấy CKS." });
        if (!string.IsNullOrWhiteSpace(patch.CaOrg)) row.CaOrg = patch.CaOrg.Trim();
        if (patch.Subject != null) row.Subject = patch.Subject.Trim();
        if (patch.CaEffDTimeUtcStart != null) row.CaEffDTimeUtcStart = patch.CaEffDTimeUtcStart.Trim();
        if (patch.CaEffDTimeUtcEnd != null) row.CaEffDTimeUtcEnd = patch.CaEffDTimeUtcEnd.Trim();
        if (!string.IsNullOrWhiteSpace(patch.FlagActive)) row.FlagActive = patch.FlagActive.Trim();
        row.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, msg = $"Đã cập nhật CKS {row.CaNumber}." });
    }

    [HttpDelete("mst-org-cks/{id:int}")]
    public async Task<IActionResult> DeleteOrgCks(int id, CancellationToken ct)
    {
        var row = await db.NntCks.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row == null) return NotFound(new { ok = false, error = "Không tìm thấy CKS." });
        db.NntCks.Remove(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, msg = $"Đã xóa CKS {row.CaNumber}." });
    }

    // 2. LogNKTN (Nhật ký truyền nhận thông điệp Thuế chi tiết)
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

    [HttpGet("log-nktn/tbss/{invoiceCode}")]
    public async Task<IActionResult> GetLogNktnTbss(string invoiceCode, CancellationToken ct)
    {
        var items = await db.LogTctTransactions.AsNoTracking()
            .Where(x => x.InvoiceCode == invoiceCode && (x.TypeCode == "300" || x.TypeCode == "301" || x.Tag == "04/SS-HĐĐT"))
            .OrderByDescending(x => x.Id)
            .ToListAsync(ct);
        return Ok(new { ok = true, items, total = items.Count });
    }

    [HttpPost("log-nktn")]
    public async Task<IActionResult> CreateLogNktn([FromBody] LogTctTransaction input, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(input.MessageRefCode))
            input.MessageRefCode = $"VTV-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..4]}";
        var row = new LogTctTransaction
        {
            MessageRefCode = input.MessageRefCode.Trim(),
            MessageAction = string.IsNullOrWhiteSpace(input.MessageAction) ? "SEND_TCT" : input.MessageAction.Trim(),
            MSTSeller = string.IsNullOrWhiteSpace(input.MSTSeller) ? "0101243150" : input.MSTSeller.Trim(),
            MSTBuyer = input.MSTBuyer?.Trim(),
            InvoiceCode = input.InvoiceCode?.Trim(),
            TypeCode = string.IsNullOrWhiteSpace(input.TypeCode) ? "200" : input.TypeCode.Trim(),
            MessageStatus = string.IsNullOrWhiteSpace(input.MessageStatus) ? "SENT" : input.MessageStatus.Trim(),
            MessageResult = string.IsNullOrWhiteSpace(input.MessageResult) ? "202" : input.MessageResult.Trim(),
            Tag = input.Tag?.Trim() ?? "PBan2.1.0",
            DetailText = input.DetailText?.Trim()
        };
        db.LogTctTransactions.Add(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = row, msg = $"Đã ghi nhận nhật ký {row.MessageRefCode}." });
    }

    // 3. Mst_TVANInteg
    [HttpGet("mst-tvan-integ")]
    public async Task<IActionResult> ListTvanInteg([FromQuery] string? q = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 15, CancellationToken ct = default)
    {
        var query = db.MstTvanIntegs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim().ToLowerInvariant();
            query = query.Where(x => x.OrgCode.ToLower().Contains(kw) || x.NetworkID.ToLower().Contains(kw) || x.IntegrationMode.ToLower().Contains(kw));
        }
        var ps = Math.Clamp(pageSize, 1, 200);
        var p = Math.Max(1, page);
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.Id).Skip((p - 1) * ps).Take(ps).AsNoTracking().ToListAsync(ct);
        return Ok(new { ok = true, items, total, page = p, pageSize = ps });
    }

    [HttpPost("mst-tvan-integ")]
    public async Task<IActionResult> CreateTvanInteg([FromBody] MstTvanInteg input, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(input.OrgCode))
            return BadRequest(new { ok = false, error = "Cần OrgCode (MST đơn vị)." });
        var code = input.OrgCode.Trim();
        if (await db.MstTvanIntegs.AnyAsync(x => x.OrgCode == code, ct))
            return BadRequest(new { ok = false, error = $"Cấu hình tích hợp cho '{code}' đã tồn tại." });
        var row = new MstTvanInteg
        {
            OrgCode = code,
            NetworkID = string.IsNullOrWhiteSpace(input.NetworkID) ? "NET0001" : input.NetworkID.Trim(),
            MSTTCTN_In = input.MSTTCTN_In?.Trim() ?? "0108999001",
            MSTTCTN_Out = input.MSTTCTN_Out?.Trim() ?? "0106713804",
            IntegrationMode = string.IsNullOrWhiteSpace(input.IntegrationMode) ? "TCT_HILO_2.1.0" : input.IntegrationMode.Trim(),
            EndpointUrl = input.EndpointUrl?.Trim(),
            FlagActive = string.IsNullOrWhiteSpace(input.FlagActive) ? "1" : input.FlagActive.Trim(),
            LogLUDTimeUTC = UtcNowStr(),
            LogLUBy = Actor()
        };
        db.MstTvanIntegs.Add(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = row, msg = $"Đã tạo cấu hình tích hợp TVAN cho {row.OrgCode}." });
    }

    [HttpPut("mst-tvan-integ/{id:int}")]
    public async Task<IActionResult> UpdateTvanInteg(int id, [FromBody] MstTvanInteg patch, CancellationToken ct)
    {
        var row = await db.MstTvanIntegs.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row == null) return NotFound(new { ok = false, error = "Không tìm thấy cấu hình tích hợp." });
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
    public async Task<IActionResult> DeleteTvanInteg(int id, CancellationToken ct)
    {
        var row = await db.MstTvanIntegs.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row == null) return NotFound(new { ok = false, error = "Không tìm thấy cấu hình tích hợp." });
        db.MstTvanIntegs.Remove(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, msg = $"Đã xóa cấu hình tích hợp {row.OrgCode}." });
    }

    // 4. Mst_Organization, TCGP, TCTN
    [HttpGet("mst-organizations")]
    public async Task<IActionResult> ListOrganizations([FromQuery] string? q = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 15, CancellationToken ct = default)
    {
        var query = db.MstOrganizations.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim().ToLowerInvariant();
            query = query.Where(x => x.OrganizationCode.ToLower().Contains(kw) || x.OrganizationName.ToLower().Contains(kw) || (x.MST ?? "").ToLower().Contains(kw));
        }
        var ps = Math.Clamp(pageSize, 1, 200);
        var p = Math.Max(1, page);
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(x => x.OrganizationCode).Skip((p - 1) * ps).Take(ps).AsNoTracking().ToListAsync(ct);
        return Ok(new { ok = true, items, total, page = p, pageSize = ps });
    }

    [HttpPost("mst-organizations")]
    public async Task<IActionResult> CreateOrganization([FromBody] MstOrganization input, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(input.OrganizationCode) || string.IsNullOrWhiteSpace(input.OrganizationName))
            return BadRequest(new { ok = false, error = "Cần OrganizationCode và OrganizationName." });
        var code = input.OrganizationCode.Trim().ToUpperInvariant();
        if (await db.MstOrganizations.AnyAsync(x => x.OrganizationCode == code, ct))
            return BadRequest(new { ok = false, error = $"Tổ chức '{code}' đã tồn tại." });
        var row = new MstOrganization
        {
            OrganizationCode = code,
            OrganizationName = input.OrganizationName.Trim(),
            OrganizationType = string.IsNullOrWhiteSpace(input.OrganizationType) ? "TCTN" : input.OrganizationType.Trim(),
            MST = input.MST?.Trim(),
            Remark = input.Remark?.Trim(),
            EffStartDTime = input.EffStartDTime ?? "2024-01-01",
            EffEndDTime = input.EffEndDTime ?? "2030-12-31",
            FlagActive = string.IsNullOrWhiteSpace(input.FlagActive) ? "1" : input.FlagActive.Trim()
        };
        db.MstOrganizations.Add(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = row, msg = $"Đã thêm tổ chức {row.OrganizationName}." });
    }

    [HttpPut("mst-organizations/{id:int}")]
    public async Task<IActionResult> UpdateOrganization(int id, [FromBody] MstOrganization patch, CancellationToken ct)
    {
        var row = await db.MstOrganizations.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row == null) return NotFound(new { ok = false, error = "Không tìm thấy tổ chức." });
        if (!string.IsNullOrWhiteSpace(patch.OrganizationName)) row.OrganizationName = patch.OrganizationName.Trim();
        if (!string.IsNullOrWhiteSpace(patch.OrganizationType)) row.OrganizationType = patch.OrganizationType.Trim();
        if (patch.MST != null) row.MST = patch.MST.Trim();
        if (patch.Remark != null) row.Remark = patch.Remark.Trim();
        if (!string.IsNullOrWhiteSpace(patch.FlagActive)) row.FlagActive = patch.FlagActive.Trim();
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = row, msg = $"Đã cập nhật {row.OrganizationCode}." });
    }

    [HttpDelete("mst-organizations/{id:int}")]
    public async Task<IActionResult> DeleteOrganization(int id, CancellationToken ct)
    {
        var row = await db.MstOrganizations.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row == null) return NotFound(new { ok = false, error = "Không tìm thấy tổ chức." });
        db.MstOrganizations.Remove(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, msg = $"Đã xóa tổ chức {row.OrganizationCode}." });
    }

    [HttpGet("mst-organization-tcgp")]
    public async Task<IActionResult> ListTcgp([FromQuery] string? q = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 15, CancellationToken ct = default)
    {
        var query = db.MstOrganizationTcgps.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim().ToLowerInvariant();
            query = query.Where(x => x.MST.ToLower().Contains(kw) || x.OrganizationName.ToLower().Contains(kw));
        }
        var ps = Math.Clamp(pageSize, 1, 200);
        var p = Math.Max(1, page);
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(x => x.MST).Skip((p - 1) * ps).Take(ps).AsNoTracking().ToListAsync(ct);
        return Ok(new { ok = true, items, total, page = p, pageSize = ps });
    }

    [HttpPost("mst-organization-tcgp")]
    public async Task<IActionResult> CreateTcgp([FromBody] MstOrganizationTcgp input, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(input.MST) || string.IsNullOrWhiteSpace(input.OrganizationName))
            return BadRequest(new { ok = false, error = "Cần MST và OrganizationName." });
        var mst = input.MST.Trim();
        if (await db.MstOrganizationTcgps.AnyAsync(x => x.MST == mst, ct))
            return BadRequest(new { ok = false, error = $"TCGP MST '{mst}' đã tồn tại." });
        var row = new MstOrganizationTcgp { MST = mst, OrganizationName = input.OrganizationName.Trim(), EffStartDTime = input.EffStartDTime ?? "2024-01-01", EffEndDTime = input.EffEndDTime ?? "2030-12-31", FlagInit = "1", FlagActive = "1" };
        db.MstOrganizationTcgps.Add(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = row, msg = $"Đã thêm TCGP {row.OrganizationName}." });
    }

    [HttpDelete("mst-organization-tcgp/{id:int}")]
    public async Task<IActionResult> DeleteTcgp(int id, CancellationToken ct)
    {
        var row = await db.MstOrganizationTcgps.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row == null) return NotFound(new { ok = false, error = "Không tìm thấy TCGP." });
        db.MstOrganizationTcgps.Remove(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, msg = $"Đã xóa TCGP {row.MST}." });
    }

    [HttpGet("mst-organization-tctn")]
    public async Task<IActionResult> ListTctn([FromQuery] string? q = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 15, CancellationToken ct = default)
    {
        var query = db.MstOrganizationTctns.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim().ToLowerInvariant();
            query = query.Where(x => x.MST.ToLower().Contains(kw) || x.OrganizationName.ToLower().Contains(kw));
        }
        var ps = Math.Clamp(pageSize, 1, 200);
        var p = Math.Max(1, page);
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(x => x.MST).Skip((p - 1) * ps).Take(ps).AsNoTracking().ToListAsync(ct);
        return Ok(new { ok = true, items, total, page = p, pageSize = ps });
    }

    [HttpPost("mst-organization-tctn")]
    public async Task<IActionResult> CreateTctn([FromBody] MstOrganizationTctn input, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(input.MST) || string.IsNullOrWhiteSpace(input.OrganizationName))
            return BadRequest(new { ok = false, error = "Cần MST và OrganizationName." });
        var mst = input.MST.Trim();
        if (await db.MstOrganizationTctns.AnyAsync(x => x.MST == mst, ct))
            return BadRequest(new { ok = false, error = $"TCTN MST '{mst}' đã tồn tại." });
        var row = new MstOrganizationTctn { MST = mst, OrganizationName = input.OrganizationName.Trim(), ReceiveNo = input.ReceiveNo ?? "VTV00099", EffStartDTime = input.EffStartDTime ?? "2024-01-01", EffEndDTime = input.EffEndDTime ?? "2030-12-31", FlagConnect = "1", FlagActive = "1" };
        db.MstOrganizationTctns.Add(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = row, msg = $"Đã thêm TCTN {row.OrganizationName}." });
    }

    [HttpDelete("mst-organization-tctn/{id:int}")]
    public async Task<IActionResult> DeleteTctn(int id, CancellationToken ct)
    {
        var row = await db.MstOrganizationTctns.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row == null) return NotFound(new { ok = false, error = "Không tìm thấy TCTN." });
        db.MstOrganizationTctns.Remove(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, msg = $"Đã xóa TCTN {row.MST}." });
    }

    // 5. Mst_TypeCode & Mst_MessageTemplate
    [HttpGet("mst-type-codes")]
    public async Task<IActionResult> ListTypeCodes([FromQuery] string? q = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 15, CancellationToken ct = default)
    {
        var query = db.MstTypeCodes.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim().ToLowerInvariant();
            query = query.Where(x => x.TypeCode.ToLower().Contains(kw) || x.TypeDesc.ToLower().Contains(kw));
        }
        var ps = Math.Clamp(pageSize, 1, 200);
        var p = Math.Max(1, page);
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(x => x.TypeCode).Skip((p - 1) * ps).Take(ps).AsNoTracking().ToListAsync(ct);
        return Ok(new { ok = true, items, total, page = p, pageSize = ps });
    }

    [HttpPost("mst-type-codes")]
    public async Task<IActionResult> CreateTypeCode([FromBody] MstTypeCode input, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(input.TypeCode) || string.IsNullOrWhiteSpace(input.TypeDesc))
            return BadRequest(new { ok = false, error = "Cần TypeCode và TypeDesc." });
        var code = input.TypeCode.Trim();
        if (await db.MstTypeCodes.AnyAsync(x => x.TypeCode == code, ct))
            return BadRequest(new { ok = false, error = $"Mã loại thông điệp '{code}' đã tồn tại." });
        var row = new MstTypeCode { TypeCode = code, TypeDesc = input.TypeDesc.Trim(), TypeGroup = string.IsNullOrWhiteSpace(input.TypeGroup) ? "TT78_MESSAGE" : input.TypeGroup.Trim(), FlagActive = "1" };
        db.MstTypeCodes.Add(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = row, msg = $"Đã thêm mã thông điệp {row.TypeCode}." });
    }

    [HttpDelete("mst-type-codes/{id:int}")]
    public async Task<IActionResult> DeleteTypeCode(int id, CancellationToken ct)
    {
        var row = await db.MstTypeCodes.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row == null) return NotFound(new { ok = false, error = "Không tìm thấy mã loại thông điệp." });
        db.MstTypeCodes.Remove(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, msg = $"Đã xóa mã {row.TypeCode}." });
    }

    [HttpGet("mst-message-templates")]
    public async Task<IActionResult> ListMessageTemplates([FromQuery] string? q = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 15, CancellationToken ct = default)
    {
        var query = db.MstMessageTemplates.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim().ToLowerInvariant();
            query = query.Where(x => x.MessageTplCode.ToLower().Contains(kw) || x.MessageTplName.ToLower().Contains(kw) || x.MessageTypeCode.ToLower().Contains(kw));
        }
        var ps = Math.Clamp(pageSize, 1, 200);
        var p = Math.Max(1, page);
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(x => x.MessageTypeCode).ThenBy(x => x.MessageTplCode).Skip((p - 1) * ps).Take(ps).AsNoTracking().ToListAsync(ct);
        return Ok(new { ok = true, items, total, page = p, pageSize = ps });
    }

    [HttpPost("mst-message-templates")]
    public async Task<IActionResult> CreateMessageTemplate([FromBody] MstMessageTemplate input, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(input.MessageTplCode) || string.IsNullOrWhiteSpace(input.MessageTplName))
            return BadRequest(new { ok = false, error = "Cần MessageTplCode và MessageTplName." });
        var code = input.MessageTplCode.Trim().ToUpperInvariant();
        if (await db.MstMessageTemplates.AnyAsync(x => x.MessageTplCode == code, ct))
            return BadRequest(new { ok = false, error = $"Mẫu thông điệp '{code}' đã tồn tại." });
        var row = new MstMessageTemplate
        {
            MessageTplCode = code,
            NetworkID = string.IsNullOrWhiteSpace(input.NetworkID) ? "NET0001" : input.NetworkID.Trim(),
            MessageTplName = input.MessageTplName.Trim(),
            MessageTypeCode = string.IsNullOrWhiteSpace(input.MessageTypeCode) ? "200" : input.MessageTypeCode.Trim(),
            MessageTplContent = input.MessageTplContent ?? "",
            MessageTplFileName = input.MessageTplFileName?.Trim(),
            FlagCreate = "1",
            FlagActive = string.IsNullOrWhiteSpace(input.FlagActive) ? "1" : input.FlagActive.Trim(),
            LogLUDTimeUTC = UtcNowStr(),
            LogLUBy = Actor()
        };
        db.MstMessageTemplates.Add(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = row, msg = $"Đã tạo mẫu thông điệp {row.MessageTplCode}." });
    }

    [HttpPut("mst-message-templates/{id:int}")]
    public async Task<IActionResult> UpdateMessageTemplate(int id, [FromBody] MstMessageTemplate patch, CancellationToken ct)
    {
        var row = await db.MstMessageTemplates.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row == null) return NotFound(new { ok = false, error = "Không tìm thấy mẫu thông điệp." });
        if (!string.IsNullOrWhiteSpace(patch.MessageTplName)) row.MessageTplName = patch.MessageTplName.Trim();
        if (!string.IsNullOrWhiteSpace(patch.MessageTypeCode)) row.MessageTypeCode = patch.MessageTypeCode.Trim();
        if (!string.IsNullOrWhiteSpace(patch.MessageTplContent)) row.MessageTplContent = patch.MessageTplContent;
        if (!string.IsNullOrWhiteSpace(patch.FlagActive)) row.FlagActive = patch.FlagActive.Trim();
        row.LogLUDTimeUTC = UtcNowStr();
        row.LogLUBy = Actor();
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = row, msg = $"Đã cập nhật mẫu {row.MessageTplCode}." });
    }

    [HttpDelete("mst-message-templates/{id:int}")]
    public async Task<IActionResult> DeleteMessageTemplate(int id, CancellationToken ct)
    {
        var row = await db.MstMessageTemplates.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row == null) return NotFound(new { ok = false, error = "Không tìm thấy mẫu thông điệp." });
        db.MstMessageTemplates.Remove(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, msg = $"Đã xóa mẫu {row.MessageTplCode}." });
    }

    // 6. Mst_DynamicComma, Mst_SortColumnInvoice, TempInvoice_SortColumnInvoice, Mst_ColumnConfig, Mst_Order
    [HttpGet("mst-dynamic-comma")]
    public async Task<IActionResult> ListDynamicComma(CancellationToken ct)
    {
        var items = await db.MstDynamicCommas.AsNoTracking().OrderBy(x => x.OrgCode).ToListAsync(ct);
        return Ok(new { ok = true, items, total = items.Count });
    }

    [HttpPost("mst-dynamic-comma")]
    public async Task<IActionResult> UpsertDynamicComma([FromBody] MstDynamicComma input, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(input.OrgCode))
            return BadRequest(new { ok = false, error = "Cần OrgCode (MST)." });
        var code = input.OrgCode.Trim();
        var existing = await db.MstDynamicCommas.FirstOrDefaultAsync(x => x.OrgCode == code, ct);
        if (existing == null)
        {
            existing = new MstDynamicComma
            {
                NetworkID = string.IsNullOrWhiteSpace(input.NetworkID) ? "NET0001" : input.NetworkID.Trim(),
                OrgCode = code,
                FlagStyle = input.FlagStyle == "1" ? "1" : "0",
                DecimalPrecision = Math.Clamp(input.DecimalPrecision, 0, 6),
                LogLUDTimeUTC = UtcNowStr(),
                LogLUBy = Actor()
            };
            db.MstDynamicCommas.Add(existing);
        }
        else
        {
            existing.FlagStyle = input.FlagStyle == "1" ? "1" : "0";
            existing.DecimalPrecision = Math.Clamp(input.DecimalPrecision, 0, 6);
            existing.LogLUDTimeUTC = UtcNowStr();
            existing.LogLUBy = Actor();
        }
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = existing, msg = $"Đã lưu cấu hình dấu thập phân cho MST {code}." });
    }

    [HttpPut("mst-dynamic-comma/{id:int}")]
    public async Task<IActionResult> UpdateDynamicComma(int id, [FromBody] MstDynamicComma patch, CancellationToken ct)
    {
        var row = await db.MstDynamicCommas.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row == null) return NotFound(new { ok = false, error = "Không tìm thấy cấu hình DynamicComma." });
        row.FlagStyle = patch.FlagStyle == "1" ? "1" : "0";
        row.DecimalPrecision = Math.Clamp(patch.DecimalPrecision, 0, 6);
        row.LogLUDTimeUTC = UtcNowStr();
        row.LogLUBy = Actor();
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = row, msg = $"Đã cập nhật DynamicComma cho {row.OrgCode}." });
    }

    [HttpGet("mst-sort-columns")]
    public async Task<IActionResult> ListSortColumns([FromQuery] string? q = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 15, CancellationToken ct = default)
    {
        var query = db.MstSortColumnInvoices.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim().ToLowerInvariant();
            query = query.Where(x => x.ColumnCode.ToLower().Contains(kw) || x.ColumnName.ToLower().Contains(kw));
        }
        var ps = Math.Clamp(pageSize, 1, 200);
        var p = Math.Max(1, page);
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(x => x.Idx).Skip((p - 1) * ps).Take(ps).AsNoTracking().ToListAsync(ct);
        return Ok(new { ok = true, items, total, page = p, pageSize = ps });
    }

    [HttpPost("mst-sort-columns")]
    public async Task<IActionResult> CreateSortColumn([FromBody] MstSortColumnInvoice input, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(input.ColumnCode) || string.IsNullOrWhiteSpace(input.ColumnName))
            return BadRequest(new { ok = false, error = "Cần ColumnCode và ColumnName." });
        var netId = string.IsNullOrWhiteSpace(input.NetworkID) ? "NET0001" : input.NetworkID.Trim();
        var colCode = input.ColumnCode.Trim();
        if (await db.MstSortColumnInvoices.AnyAsync(x => x.NetworkID == netId && x.ColumnCode == colCode, ct))
            return BadRequest(new { ok = false, error = $"Cột '{colCode}' đã tồn tại trên {netId}." });
        var row = new MstSortColumnInvoice
        {
            NetworkID = netId,
            ColumnCode = colCode,
            Idx = input.Idx > 0 ? input.Idx : 1,
            ColumnName = input.ColumnName.Trim(),
            ColumnType = string.IsNullOrWhiteSpace(input.ColumnType) ? "STATIC" : input.ColumnType.Trim(),
            DBPhysicalType = string.IsNullOrWhiteSpace(input.DBPhysicalType) ? "TEXT" : input.DBPhysicalType.Trim(),
            FlagActive = string.IsNullOrWhiteSpace(input.FlagActive) ? "1" : input.FlagActive.Trim(),
            LogLUDTimeUTC = UtcNowStr(),
            LogLUBy = Actor()
        };
        db.MstSortColumnInvoices.Add(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = row, msg = $"Đã thêm cột chuẩn {row.ColumnCode}." });
    }

    [HttpPut("mst-sort-columns/{id:int}")]
    public async Task<IActionResult> UpdateSortColumn(int id, [FromBody] MstSortColumnInvoice patch, CancellationToken ct)
    {
        var row = await db.MstSortColumnInvoices.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row == null) return NotFound(new { ok = false, error = "Không tìm thấy cột." });
        if (patch.Idx > 0) row.Idx = patch.Idx;
        if (!string.IsNullOrWhiteSpace(patch.ColumnName)) row.ColumnName = patch.ColumnName.Trim();
        if (!string.IsNullOrWhiteSpace(patch.ColumnType)) row.ColumnType = patch.ColumnType.Trim();
        if (!string.IsNullOrWhiteSpace(patch.DBPhysicalType)) row.DBPhysicalType = patch.DBPhysicalType.Trim();
        if (!string.IsNullOrWhiteSpace(patch.FlagActive)) row.FlagActive = patch.FlagActive.Trim();
        row.LogLUDTimeUTC = UtcNowStr();
        row.LogLUBy = Actor();
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = row, msg = $"Đã cập nhật cột {row.ColumnCode}." });
    }

    [HttpDelete("mst-sort-columns/{id:int}")]
    public async Task<IActionResult> DeleteSortColumn(int id, CancellationToken ct)
    {
        var row = await db.MstSortColumnInvoices.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row == null) return NotFound(new { ok = false, error = "Không tìm thấy cột." });
        db.MstSortColumnInvoices.Remove(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, msg = $"Đã xóa cột {row.ColumnCode}." });
    }

    [HttpGet("temp-invoice-sort-columns")]
    public async Task<IActionResult> ListTempSortColumns([FromQuery] string? tInvoiceCode = null, [FromQuery] string? vatMode = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 25, CancellationToken ct = default)
    {
        var query = db.TempInvoiceSortColumns.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(tInvoiceCode)) query = query.Where(x => x.TInvoiceCode == tInvoiceCode.Trim());
        if (!string.IsNullOrWhiteSpace(vatMode)) query = query.Where(x => x.VATMode == vatMode.Trim());
        var ps = Math.Clamp(pageSize, 1, 200);
        var p = Math.Max(1, page);
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(x => x.TInvoiceCode).ThenBy(x => x.Idx).Skip((p - 1) * ps).Take(ps).AsNoTracking().ToListAsync(ct);
        return Ok(new { ok = true, items, total, page = p, pageSize = ps });
    }

    [HttpPost("temp-invoice-sort-columns/save")]
    public async Task<IActionResult> SaveTempSortColumns([FromBody] TempSortColumnSaveReq req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.TInvoiceCode) || req.Items == null || req.Items.Count == 0)
            return BadRequest(new { ok = false, error = "Cần TInvoiceCode và danh sách cột." });
        var code = req.TInvoiceCode.Trim();
        var mode = string.IsNullOrWhiteSpace(req.VATMode) ? "NVAT" : req.VATMode.Trim().ToUpperInvariant();
        var existing = await db.TempInvoiceSortColumns.Where(x => x.TInvoiceCode == code && x.VATMode == mode).ToListAsync(ct);
        db.TempInvoiceSortColumns.RemoveRange(existing);
        foreach (var it in req.Items)
        {
            db.TempInvoiceSortColumns.Add(new TempInvoiceSortColumn
            {
                NetworkID = "NET0001",
                TInvoiceCode = code,
                VATMode = mode,
                MST = req.MST ?? "0101243150",
                ColumnCode = it.ColumnCode.Trim(),
                Idx = it.Idx,
                ColumnName = it.ColumnName.Trim(),
                ColumnType = it.ColumnType ?? "STATIC",
                DBPhysicalType = it.DBPhysicalType ?? "TEXT",
                FlagActive = it.FlagActive ?? "1",
                LogLUDTimeUTC = UtcNowStr(),
                LogLUBy = Actor()
            });
        }
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, count = req.Items.Count, msg = $"Đã lưu {req.Items.Count} cột cho mẫu {code} ({mode})." });
    }

    [HttpDelete("temp-invoice-sort-columns/{id:int}")]
    public async Task<IActionResult> DeleteTempSortColumn(int id, CancellationToken ct)
    {
        var row = await db.TempInvoiceSortColumns.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row == null) return NotFound(new { ok = false, error = "Không tìm thấy cột mẫu hóa đơn." });
        db.TempInvoiceSortColumns.Remove(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, msg = $"Đã xóa cột {row.ColumnCode}." });
    }

    [HttpGet("mst-column-configs")]
    public async Task<IActionResult> ListColumnConfigs([FromQuery] string? q = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 15, CancellationToken ct = default)
    {
        var query = db.MstColumnConfigs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim().ToLowerInvariant();
            query = query.Where(x => x.TableName.ToLower().Contains(kw) || x.ColumnName.ToLower().Contains(kw));
        }
        var ps = Math.Clamp(pageSize, 1, 200);
        var p = Math.Max(1, page);
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(x => x.TableName).ThenBy(x => x.ColumnName).Skip((p - 1) * ps).Take(ps).AsNoTracking().ToListAsync(ct);
        return Ok(new { ok = true, items, total, page = p, pageSize = ps });
    }

    [HttpPost("mst-column-configs")]
    public async Task<IActionResult> CreateColumnConfig([FromBody] MstColumnConfig input, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(input.TableName) || string.IsNullOrWhiteSpace(input.ColumnName))
            return BadRequest(new { ok = false, error = "Cần TableName và ColumnName." });
        var row = new MstColumnConfig
        {
            NetworkID = string.IsNullOrWhiteSpace(input.NetworkID) ? "NET0001" : input.NetworkID.Trim(),
            TableName = input.TableName.Trim(),
            ColumnName = input.ColumnName.Trim(),
            ColumnFormat = string.IsNullOrWhiteSpace(input.ColumnFormat) ? "2" : input.ColumnFormat.Trim(),
            ColumnDesc = input.ColumnDesc?.Trim(),
            FlagActive = string.IsNullOrWhiteSpace(input.FlagActive) ? "1" : input.FlagActive.Trim(),
            LogLUDTimeUTC = UtcNowStr(),
            LogLUBy = Actor()
        };
        db.MstColumnConfigs.Add(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = row, msg = $"Đã thêm cấu hình cột {row.TableName}.{row.ColumnName}." });
    }

    [HttpDelete("mst-column-configs/{id:int}")]
    public async Task<IActionResult> DeleteColumnConfig(int id, CancellationToken ct)
    {
        var row = await db.MstColumnConfigs.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row == null) return NotFound(new { ok = false, error = "Không tìm thấy cấu hình cột." });
        db.MstColumnConfigs.Remove(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, msg = $"Đã xóa cấu hình {row.ColumnName}." });
    }

    [HttpGet("mst-orders")]
    public async Task<IActionResult> ListOrders([FromQuery] string? q = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 15, CancellationToken ct = default)
    {
        var query = db.MstOrderRecords.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim().ToLowerInvariant();
            query = query.Where(x => x.OrderNo.ToLower().Contains(kw) || x.MST.ToLower().Contains(kw) || x.CustomerName.ToLower().Contains(kw));
        }
        var ps = Math.Clamp(pageSize, 1, 200);
        var p = Math.Max(1, page);
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.Id).Skip((p - 1) * ps).Take(ps).AsNoTracking().ToListAsync(ct);
        return Ok(new { ok = true, items, total, page = p, pageSize = ps });
    }

    [HttpPost("mst-orders")]
    public async Task<IActionResult> CreateOrder([FromBody] MstOrderRecord input, CancellationToken ct)
    {
        var orderNo = string.IsNullOrWhiteSpace(input.OrderNo) ? $"ORD-TVAN-{DateTime.UtcNow:yyyyMMddHHmmss}" : input.OrderNo.Trim().ToUpperInvariant();
        if (await db.MstOrderRecords.AnyAsync(x => x.OrderNo == orderNo, ct))
            return BadRequest(new { ok = false, error = $"Đơn hàng '{orderNo}' đã tồn tại." });
        var row = new MstOrderRecord
        {
            OrderNo = orderNo,
            MST = input.MST?.Trim() ?? "0101243150",
            CustomerName = string.IsNullOrWhiteSpace(input.CustomerName) ? "Khách hàng doanh nghiệp" : input.CustomerName.Trim(),
            ProductName = string.IsNullOrWhiteSpace(input.ProductName) ? "Gói dịch vụ TVAN" : input.ProductName.Trim(),
            Qty = Math.Max(1, input.Qty),
            Amount = input.Amount,
            PaymentMethodCode = string.IsNullOrWhiteSpace(input.PaymentMethodCode) ? "VNPAY" : input.PaymentMethodCode.Trim(),
            Status = string.IsNullOrWhiteSpace(input.Status) ? "PAID" : input.Status.Trim()
        };
        db.MstOrderRecords.Add(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = row, msg = $"Đã tạo đơn hàng {row.OrderNo}." });
    }

    [HttpDelete("mst-orders/{id:int}")]
    public async Task<IActionResult> DeleteOrder(int id, CancellationToken ct)
    {
        var row = await db.MstOrderRecords.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (row == null) return NotFound(new { ok = false, error = "Không tìm thấy đơn hàng." });
        db.MstOrderRecords.Remove(row);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, msg = $"Đã xóa đơn {row.OrderNo}." });
    }

    // 7. Gateways: OSEFYTVAN, OSHiloTVAN, OSAccounting_TVAN_InvoiceInvoice, ELTSSyncManual, invoiceHub
    [HttpPost("os-efy/send")]
    public async Task<IActionResult> EfySend([FromBody] EfyActionReq? req, CancellationToken ct)
    {
        var (ok, msg, log) = await extSvc.ExecuteEfyActionAsync("SEND", req?.Mst, req?.InvoiceNo, req?.RefCode, Actor(), ct);
        return Ok(new { ok, msg, log });
    }

    [HttpPost("os-efy/receive")]
    public async Task<IActionResult> EfyReceive([FromBody] EfyActionReq? req, CancellationToken ct)
    {
        var (ok, msg, log) = await extSvc.ExecuteEfyActionAsync("RECEIVE", req?.Mst, req?.InvoiceNo, req?.RefCode, Actor(), ct);
        return Ok(new { ok, msg, log });
    }

    [HttpPost("os-efy/lookup")]
    public async Task<IActionResult> EfyLookup([FromBody] EfyActionReq? req, CancellationToken ct)
    {
        var (ok, msg, log) = await extSvc.ExecuteEfyActionAsync("LOOKUP", req?.Mst, req?.InvoiceNo, req?.RefCode, Actor(), ct);
        return Ok(new { ok, msg, log });
    }

    [HttpPost("os-hilo/send")]
    public async Task<IActionResult> HiloSend([FromBody] HiloSendReq? req, CancellationToken ct)
    {
        var (ok, msg, log, queueItem) = await extSvc.ExecuteHiloSendAsync(req?.InvoiceId, req?.Mst, req?.MessageType, Actor(), ct);
        return Ok(new { ok, msg, log, queueItem });
    }

    [HttpPost("os-accounting/sync")]
    public async Task<IActionResult> AccountingSync([FromBody] AccountingSyncReq? req, CancellationToken ct)
    {
        var (ok, msg, log) = await extSvc.ExecuteAccountingSyncAsync(req?.Mst, req?.InvoiceNo, req?.PushFlag ?? true, Actor(), ct);
        return Ok(new { ok, msg, log });
    }

    [HttpPost("elts/sync-manual")]
    public async Task<IActionResult> EltsSyncManual([FromBody] EltsSyncReq? req, CancellationToken ct)
    {
        var (ok, msg, log) = await extSvc.ExecuteEltsManualSyncAsync(req?.NetworkId, req?.Mst, Actor(), ct);
        return Ok(new { ok, msg, log });
    }

    [HttpGet("external-logs")]
    public async Task<IActionResult> ListExternalLogs([FromQuery] string? provider = null, [FromQuery] string? q = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 15, CancellationToken ct = default)
    {
        var query = db.ExternalTvanSyncLogs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(provider)) query = query.Where(x => x.Provider == provider.Trim().ToUpperInvariant());
        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim().ToLowerInvariant();
            query = query.Where(x => x.RefCode.ToLower().Contains(kw) || (x.MST ?? "").ToLower().Contains(kw) || (x.Summary ?? "").ToLower().Contains(kw));
        }
        var ps = Math.Clamp(pageSize, 1, 200);
        var p = Math.Max(1, page);
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.Id).Skip((p - 1) * ps).Take(ps).AsNoTracking().ToListAsync(ct);
        return Ok(new { ok = true, items, total, page = p, pageSize = ps });
    }

    [HttpGet("invoice-hub/events")]
    public async Task<IActionResult> InvoiceHubEvents(CancellationToken ct)
    {
        var recent = await db.LogTctTransactions.AsNoTracking()
            .OrderByDescending(x => x.Id)
            .Take(20)
            .ToListAsync(ct);
        return Ok(new { ok = true, items = recent, serverUtc = DateTime.UtcNow });
    }

    [HttpPost("invoice-hub/broadcast")]
    public async Task<IActionResult> InvoiceHubBroadcast([FromBody] HubBroadcastReq req, CancellationToken ct)
    {
        var log = new LogTctTransaction
        {
            MessageRefCode = $"HUB-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..4]}",
            MessageAction = "INVOICE_HUB_EVENT",
            MSTSeller = string.IsNullOrWhiteSpace(req.MstSeller) ? "0101243150" : req.MstSeller.Trim(),
            InvoiceCode = req.InvoiceCode?.Trim(),
            TypeCode = "202",
            MessageStatus = string.IsNullOrWhiteSpace(req.MessageStatus) ? "ACCEPTED" : req.MessageStatus.Trim(),
            MessageResult = string.IsNullOrWhiteSpace(req.MessageResult) ? "Cập nhật trạng thái hóa đơn thời gian thực qua invoiceHub" : req.MessageResult.Trim(),
            Tag = "invoiceHub"
        };
        db.LogTctTransactions.Add(log);
        await db.SaveChangesAsync(ct);
        return Ok(new { ok = true, item = log, msg = $"Đã phát sự kiện realtime {log.MessageRefCode}." });
    }

    [HttpGet("invoice-hub/stream")]
    public async Task InvoiceHubStream(CancellationToken ct)
    {
        Response.Headers["Content-Type"] = "text/event-stream; charset=utf-8";
        Response.Headers["Cache-Control"] = "no-cache";
        var events = await db.LogTctTransactions.AsNoTracking().OrderByDescending(x => x.Id).Take(5).ToListAsync(ct);
        var payload = JsonSerializer.Serialize(new { ok = true, connectedAt = DateTime.UtcNow, events });
        var bytes = Encoding.UTF8.GetBytes($"event: invoiceHub\ndata: {payload}\n\n");
        await Response.Body.WriteAsync(bytes, ct);
        await Response.Body.FlushAsync(ct);
    }
}
