using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Models;
using MiniTVAN.Services;

namespace MiniTVAN.Controllers;

/// <summary>
/// API v1 cho toàn bộ 28 màn hình bổ sung từ nguồn 2018.5.TVAN &amp; Phân tích điều hành Dashboard:
/// CKFinder MediaAssets, EmailTemplateDesigns, License Promotion &amp; VNPay Return,
/// Invoice Cell Templates (TD_* &amp; Tbody Template), InvoiceTempGroup Builder, và Dashboard Analytics.
/// </summary>
[ApiController]
[Microsoft.AspNetCore.Authorization.Authorize]
[Route("api/v1")]
[Produces("application/json")]
public class ApiV1RemainingController(
    IMediaAssetService mediaSvc,
    IEmailTemplateDesignService emailTplSvc,
    ILicensePromotionService licPrmSvc,
    IInvoiceCellTemplateService cellSvc,
    IInvoiceTempGroupBuilderService groupBuilderSvc,
    AppDbContext db) : ControllerBase
{
    private string Actor() => User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "admin";

    // =========================================================================
    // 0. Dashboard Executive Analytics (Monthly BarChart, Status Donut, TCT Feed)
    // =========================================================================

    public record MediaBundleReq(string? Scope, string? Images, string? Videos, string? Pdfs);

    [HttpGet("media-bundles")]
    public async Task<IActionResult> MediaBundles()
        => Ok(await db.TvanMediaBundles.AsNoTracking().Select(x => new { x.Scope, x.Images, x.Videos, x.Pdfs }).ToListAsync());

    [HttpPut("media-bundles")]
    public async Task<IActionResult> SaveMediaBundle([FromBody] MediaBundleReq r)
    {
        if (string.IsNullOrWhiteSpace(r.Scope) || r.Scope.Length > 300) return BadRequest(new { error = "Thiếu mã bản ghi cần gắn tệp." });
        if ((r.Images + r.Videos + r.Pdfs).Contains("javascript:", StringComparison.OrdinalIgnoreCase)) return BadRequest(new { error = "Đường dẫn tệp không hợp lệ." });
        var row = await db.TvanMediaBundles.FirstOrDefaultAsync(x => x.Scope == r.Scope);
        if (row == null) db.TvanMediaBundles.Add(row = new TvanMediaBundle { Scope = r.Scope });
        (row.Images, row.Videos, row.Pdfs) = (r.Images ?? "", r.Videos ?? "", r.Pdfs ?? "");
        await db.SaveChangesAsync();
        return Ok(new { ok = true });
    }

    /// <summary>
    /// Lấy số liệu phân tích điều hành TVAN: biểu đồ phát hành theo tháng, phân bổ trạng thái CQT và nhật ký truyền nhận TCT mới nhất.
    /// </summary>
    [HttpGet("dashboard/analytics")]
    public async Task<IActionResult> GetDashboardAnalytics()
    {
        var invoices = await db.Invoices.AsNoTracking()
            .Include(i => i.Nnt)
            .ToListAsync();

        var now = DateTime.Today;
        var monthly = Enumerable.Range(0, 6)
            .Select(offset => now.AddMonths(-5 + offset))
            .Select(dt =>
            {
                var monthInvs = invoices.Where(i => i.IssuedDate.Year == dt.Year && i.IssuedDate.Month == dt.Month).ToList();
                return new
                {
                    key = $"{dt:yyyy-MM}",
                    label = $"T{dt.Month:00}/{dt.Year % 100:00}",
                    count = monthInvs.Count,
                    accepted = monthInvs.Count(i => i.Status == InvoiceStatus.Accepted),
                    value = monthInvs.Sum(i => i.Total)
                };
            })
            .ToList();

        var byNnt = invoices
            .GroupBy(i => i.Nnt?.ShortName ?? i.Nnt?.Mst ?? "NNT")
            .Select(g => new
            {
                label = g.Key,
                count = g.Count(),
                value = g.Sum(x => x.Total)
            })
            .OrderByDescending(x => x.count)
            .Take(6)
            .ToList();

        var statusCounts = new
        {
            accepted = invoices.Count(i => i.Status == InvoiceStatus.Accepted),
            sent = invoices.Count(i => i.Status == InvoiceStatus.Sent),
            draft = invoices.Count(i => i.Status == InvoiceStatus.Draft),
            rejected = invoices.Count(i => i.Status == InvoiceStatus.Rejected),
            cancelled = invoices.Count(i => i.Status == InvoiceStatus.Cancelled)
        };

        var recentMsgs = await db.Messages.AsNoTracking()
            .OrderByDescending(m => m.CreatedAt)
            .Take(8)
            .Select(m => new
            {
                m.Id,
                m.InvoiceId,
                type = m.Type.ToString(),
                dir = m.Dir == MsgDir.In ? "TCT phản hồi" : "Gửi đi TCT",
                m.Code,
                m.Text,
                m.CreatedAt
            })
            .AsNoTracking().ToListAsync();

        return Ok(new { ok = true, monthly, byNnt, statusCounts, recentMessages = recentMsgs });
    }

    // =========================================================================
    // 1. CKFinder Media Assets (connector.aspx, popup.aspx, popups.aspx, standalone.aspx)
    // =========================================================================

    /// <summary>
    /// Lấy danh sách tệp tin và thống kê thư mục từ kho tài nguyên CKFinder.
    /// </summary>
    [HttpGet("media-assets")]
    public async Task<IActionResult> ListMediaAssets([FromQuery] string? folder = null, [FromQuery] string? q = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 30)
    {
        var (items, total) = await mediaSvc.SearchAsync(folder, q, page, pageSize);
        var folders = await mediaSvc.GetFoldersSummaryAsync();
        return Ok(new { ok = true, total, folders, items });
    }

    /// <summary>
    /// Điểm kết nối tương thích CKFinder Connector (GetFolders / GetFiles).
    /// </summary>
    [HttpGet("ckfinder/connector")]
    public async Task<IActionResult> CkFinderConnector([FromQuery] string command = "GetFiles", [FromQuery] string? currentFolder = null, [FromQuery] string? q = null)
    {
        var folders = await mediaSvc.GetFoldersSummaryAsync();
        var (items, total) = await mediaSvc.SearchAsync(currentFolder, q, 1, 50);
        return Ok(new { ok = true, command, currentFolder = currentFolder ?? "ALL", folders, total, files = items });
    }

    /// <summary>
    /// Đăng ký / Tải lên tệp tin mới vào kho CKFinder.
    /// </summary>
    [HttpPost("media-assets")]
    public async Task<IActionResult> CreateMediaAsset([FromBody] MediaAssetReq req)
    {
        var (ok, msg, item) = await mediaSvc.CreateAsync(req, Actor());
        return ok ? Ok(new { ok = true, msg, item }) : BadRequest(new { ok = false, error = msg });
    }

    /// <summary>
    /// Cập nhật từng phần thông tin tệp tin CKFinder.
    /// </summary>
    [HttpPut("media-assets/{fileCode}")]
    public async Task<IActionResult> UpdateMediaAsset(string fileCode, [FromBody] MediaAssetPatch patch)
    {
        var (ok, msg, item) = await mediaSvc.UpdateAsync(fileCode, patch, Actor());
        if (!ok && msg.Contains(Wave9Errors.MediaNotFound)) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok = true, msg, item }) : BadRequest(new { ok = false, error = msg });
    }

    /// <summary>
    /// Xóa tệp tin khỏi kho CKFinder.
    /// </summary>
    [HttpDelete("media-assets/{fileCode}")]
    public async Task<IActionResult> DeleteMediaAsset(string fileCode)
    {
        var (ok, msg) = await mediaSvc.DeleteAsync(fileCode);
        return ok ? Ok(new { ok = true, msg }) : NotFound(new { ok = false, error = msg });
    }

    // =========================================================================
    // 2. Email Template Designs (Email-INVOICE.DELETE, DELETE(2), ISSUE)
    // =========================================================================

    /// <summary>
    /// Lấy danh sách các mẫu thiết kế Email giao dịch song ngữ.
    /// </summary>
    [HttpGet("email-templates")]
    public async Task<IActionResult> ListEmailTemplates([FromQuery] string? category = null, [FromQuery] string? q = null)
    {
        var items = await emailTplSvc.ListAsync(category, q);
        return Ok(new { ok = true, total = items.Count, items });
    }

    /// <summary>
    /// Lấy chi tiết một mẫu thiết kế Email theo mã.
    /// </summary>
    [HttpGet("email-templates/{templateCode}")]
    public async Task<IActionResult> GetEmailTemplate(string templateCode)
    {
        var item = await emailTplSvc.GetByCodeAsync(templateCode);
        return item == null ? NotFound(new { ok = false, error = $"{Wave9Errors.EmailTemplateNotFound}: Không tìm thấy '{templateCode}'." }) : Ok(item);
    }

    /// <summary>
    /// Tạo mới một mẫu thiết kế Email.
    /// </summary>
    [HttpPost("email-templates")]
    public async Task<IActionResult> CreateEmailTemplate([FromBody] EmailTemplateDesignReq req)
    {
        var (ok, msg, item) = await emailTplSvc.CreateAsync(req, Actor());
        return ok ? Ok(new { ok = true, msg, item }) : BadRequest(new { ok = false, error = msg });
    }

    /// <summary>
    /// Cập nhật từng phần nội dung mẫu thiết kế Email.
    /// </summary>
    [HttpPut("email-templates/{templateCode}")]
    public async Task<IActionResult> UpdateEmailTemplate(string templateCode, [FromBody] EmailTemplateDesignPatch patch)
    {
        var (ok, msg, item) = await emailTplSvc.UpdateAsync(templateCode, patch, Actor());
        if (!ok && msg.Contains(Wave9Errors.EmailTemplateNotFound)) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok = true, msg, item }) : BadRequest(new { ok = false, error = msg });
    }

    /// <summary>
    /// Kết xuất xem trước HTML song ngữ và tùy chọn gửi thử vào nhật ký Email.
    /// </summary>
    [HttpPost("email-templates/render")]
    public async Task<IActionResult> RenderEmailTemplate([FromBody] EmailTemplateRenderReq req)
    {
        var (ok, msg, subject, html, log) = await emailTplSvc.RenderAndDispatchAsync(req, Actor());
        return ok ? Ok(new { ok = true, msg, subject, html, log }) : BadRequest(new { ok = false, error = msg, subject, html });
    }

    // =========================================================================
    // 3. License Promotion & VNPay Return License Add
    // =========================================================================

    /// <summary>
    /// Tải và tính toán các chương trình khuyến mãi khả dụng cho đơn hàng gói bản quyền (LoadPromotion).
    /// </summary>
    [HttpPost("license/load-promotion")]
    public async Task<IActionResult> LoadPromotion([FromBody] LoadPromotionReq req)
    {
        var items = await licPrmSvc.LoadPromotionsForOrderAsync(req);
        return Ok(new { ok = true, total = items.Count, items });
    }

    /// <summary>
    /// Tìm kiếm sản phẩm / gói thuộc chương trình khuyến mãi (ShowPopupSelectPromotionProduct).
    /// </summary>
    [HttpGet("license/promotion-products")]
    public async Task<IActionResult> GetPromotionProducts([FromQuery] string? q = null, [FromQuery] string? prmCodeSys = null)
    {
        var items = await licPrmSvc.SearchPromotionProductsAsync(q, prmCodeSys);
        return Ok(new { ok = true, total = items.Count, items });
    }

    /// <summary>
    /// Xử lý kết quả thanh toán VNPay cho đơn hàng bổ sung License và cộng quỹ hóa đơn (VnPayReturnLiceseAdd).
    /// </summary>
    [HttpPost("license/vnpay-return")]
    public async Task<IActionResult> VnPayReturnLicenseAdd([FromBody] VnPayReturnInput req)
    {
        var (ok, msg, tx, lic) = await licPrmSvc.ProcessVnPayReturnLicenseAddAsync(req, Actor());
        if (!ok && msg.Contains("ERR_ORDER_NOT_FOUND")) return NotFound(new { ok = false, error = msg, transaction = tx });
        return ok ? Ok(new { ok = true, msg, transaction = tx, license = lic }) : BadRequest(new { ok = false, error = msg, transaction = tx });
    }

    // =========================================================================
    // 4. Invoice Cell Templates (11 TD_* + MauDong_*_Tbody_Template + LoadTableHangHoa*)
    // =========================================================================

    /// <summary>
    /// Lấy danh sách toàn bộ cấu hình ô lưới chi tiết hóa đơn (TD_STT, TD_ProductID, TD_VATRateCode...).
    /// </summary>
    [HttpGet("invoice-cell-templates")]
    public async Task<IActionResult> ListCellTemplates([FromQuery] string? vatMode = null, [FromQuery] string? q = null)
    {
        var items = await cellSvc.ListAsync(vatMode, q);
        return Ok(new { ok = true, total = items.Count, items });
    }

    /// <summary>
    /// Cập nhật cấu hình một ô lưới chi tiết hóa đơn.
    /// </summary>
    [HttpPut("invoice-cell-templates/{templateKey}")]
    public async Task<IActionResult> UpdateCellTemplate(string templateKey, [FromBody] InvoiceCellTemplatePatch patch)
    {
        var (ok, msg, item) = await cellSvc.UpdateAsync(templateKey, patch);
        if (!ok && msg.Contains(Wave9Errors.CellTemplateNotFound)) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok = true, msg, item }) : BadRequest(new { ok = false, error = msg });
    }

    /// <summary>
    /// Lấy bản thiết kế cấu trúc dòng bảng hàng hóa Tbody Template theo chế độ 1VAT hoặc NVAT.
    /// </summary>
    [HttpGet("invoices/tbody-template/{vatMode}")]
    public async Task<IActionResult> GetTbodyTemplateBlueprint(string vatMode)
    {
        var blueprint = await cellSvc.GetTbodyTemplateBlueprintAsync(vatMode);
        return Ok(new { ok = true, blueprint });
    }

    // =========================================================================
    // 5. InvoiceTempGroup Builder (ViewCreate / ViewUpdate)
    // =========================================================================

    /// <summary>
    /// Lấy danh sách trường Bên bán, Bên mua và Trường tùy chỉnh để thiết kế Nhóm mẫu hóa đơn.
    /// </summary>
    [HttpGet("invoice-temp-groups/metadata")]
    public async Task<IActionResult> GetTempGroupMetadata([FromQuery] string? code = null)
    {
        var meta = await groupBuilderSvc.GetMetadataAsync(code);
        return Ok(new { ok = true, metadata = meta });
    }

    /// <summary>
    /// Tạo mới Nhóm mẫu hóa đơn kèm danh sách trường tùy chỉnh (ViewCreate).
    /// </summary>
    [HttpPost("invoice-temp-groups/builder")]
    public async Task<IActionResult> CreateTempGroupWithFields([FromBody] InvoiceTempGroupReq req)
    {
        var (ok, msg, item, fields) = await groupBuilderSvc.SaveGroupWithFieldsAsync(req, isUpdate: false, Actor());
        return ok ? Ok(new { ok = true, msg, item, fields }) : BadRequest(new { ok = false, error = msg });
    }

    /// <summary>
    /// Cập nhật Nhóm mẫu hóa đơn kèm danh sách trường tùy chỉnh (ViewUpdate).
    /// </summary>
    [HttpPut("invoice-temp-groups/builder/{code}")]
    public async Task<IActionResult> UpdateTempGroupWithFields(string code, [FromBody] InvoiceTempGroupReq req)
    {
        req.InvoiceTGroupCode = code;
        var (ok, msg, item, fields) = await groupBuilderSvc.SaveGroupWithFieldsAsync(req, isUpdate: true, Actor());
        if (!ok && msg.Contains(TurboBWave4Errors.InvoiceTempGroupNotFound)) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok = true, msg, item, fields }) : BadRequest(new { ok = false, error = msg });
    }
}
