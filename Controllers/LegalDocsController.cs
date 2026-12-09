using Microsoft.AspNetCore.Mvc;
using MiniTVAN.Services;

namespace MiniTVAN.Controllers;

/// <summary>
/// API kết xuất 4 mẫu Biên bản &amp; Quyết định Pháp lý TT78/NĐ123/NĐ70 (PDF PdfSharpCore &amp; Word .docx OOXML).
/// </summary>
[ApiController]
[Microsoft.AspNetCore.Authorization.Authorize]
[Route("api/v1/legal-docs")]
public class LegalDocsController(ILegalDocsService legalSvc) : ControllerBase
{
    private const string PdfContentType = "application/pdf";
    private const string DocxContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

    [HttpGet("preview")]
    public async Task<IActionResult> Preview(
        [FromQuery] string type = "dieu-chinh",
        [FromQuery] int? invoiceId = null,
        [FromQuery] string? mst = null,
        [FromQuery] int? nntId = null,
        [FromQuery] string? reason = null,
        [FromQuery] string? beforeContent = null,
        [FromQuery] string? afterContent = null,
        [FromQuery] string? regNo = null,
        [FromQuery] string? applyDate = null,
        [FromQuery] string? formNo = null,
        [FromQuery] string? symbol = null,
        CancellationToken ct = default)
    {
        var input = new LegalDocInput(
            Reason: reason,
            BeforeContent: beforeContent,
            AfterContent: afterContent,
            Mst: mst,
            NntId: nntId,
            RegNo: regNo,
            ApplyDate: applyDate,
            FormNo: formNo,
            Symbol: symbol);

        LegalDocModel? model = type.Trim().ToLowerInvariant() switch
        {
            "dieu-chinh" or "bien-ban-dieu-chinh" when invoiceId.HasValue => await legalSvc.BuildAdjustMinutesAsync(invoiceId.Value, input, ct),
            "huy" or "bien-ban-huy" when invoiceId.HasValue => await legalSvc.BuildCancelMinutesAsync(invoiceId.Value, input, ct),
            "thay-the" or "bien-ban-thay-the" when invoiceId.HasValue => await legalSvc.BuildReplaceMinutesAsync(invoiceId.Value, input, ct),
            "quyet-dinh" or "quyet-dinh-su-dung-hddt" => await legalSvc.BuildUsageDecisionAsync(input, ct),
            _ => null
        };

        if (model == null)
            return NotFound(new { ok = false, error = "Không tìm thấy hóa đơn hoặc người nộp thuế để tạo văn bản pháp lý." });

        return Ok(new { ok = true, model });
    }

    [HttpGet("bien-ban-dieu-chinh/{invoiceId:int}.{format}")]
    public async Task<IActionResult> GetAdjustMinutes(
        int invoiceId,
        string format,
        [FromQuery] string? reason = null,
        [FromQuery] string? beforeContent = null,
        [FromQuery] string? afterContent = null,
        [FromQuery] string? repA = null,
        [FromQuery] string? repB = null,
        [FromQuery] bool inline = false,
        CancellationToken ct = default)
    {
        var model = await legalSvc.BuildAdjustMinutesAsync(
            invoiceId,
            new LegalDocInput(Reason: reason, BeforeContent: beforeContent, AfterContent: afterContent, RepA: repA, RepB: repB),
            ct);
        return EmitDocument(model, format, inline);
    }

    [HttpGet("bien-ban-huy/{invoiceId:int}.{format}")]
    public async Task<IActionResult> GetCancelMinutes(
        int invoiceId,
        string format,
        [FromQuery] string? reason = null,
        [FromQuery] string? repA = null,
        [FromQuery] string? repB = null,
        [FromQuery] bool inline = false,
        CancellationToken ct = default)
    {
        var model = await legalSvc.BuildCancelMinutesAsync(
            invoiceId,
            new LegalDocInput(Reason: reason, RepA: repA, RepB: repB),
            ct);
        return EmitDocument(model, format, inline);
    }

    [HttpGet("bien-ban-thay-the/{invoiceId:int}.{format}")]
    public async Task<IActionResult> GetReplaceMinutes(
        int invoiceId,
        string format,
        [FromQuery] string? reason = null,
        [FromQuery] string? beforeContent = null,
        [FromQuery] string? afterContent = null,
        [FromQuery] string? repA = null,
        [FromQuery] string? repB = null,
        [FromQuery] bool inline = false,
        CancellationToken ct = default)
    {
        var model = await legalSvc.BuildReplaceMinutesAsync(
            invoiceId,
            new LegalDocInput(Reason: reason, BeforeContent: beforeContent, AfterContent: afterContent, RepA: repA, RepB: repB),
            ct);
        return EmitDocument(model, format, inline);
    }

    [HttpGet("quyet-dinh-su-dung-hddt.{format}")]
    public async Task<IActionResult> GetUsageDecision(
        string format,
        [FromQuery] string? mst = null,
        [FromQuery] int? nntId = null,
        [FromQuery] string? regNo = null,
        [FromQuery] string? applyDate = null,
        [FromQuery] string? formNo = null,
        [FromQuery] string? symbol = null,
        [FromQuery] string? repA = null,
        [FromQuery] bool inline = false,
        CancellationToken ct = default)
    {
        var model = await legalSvc.BuildUsageDecisionAsync(
            new LegalDocInput(Mst: mst, NntId: nntId, RegNo: regNo, ApplyDate: applyDate, FormNo: formNo, Symbol: symbol, RepA: repA),
            ct);
        return EmitDocument(model, format, inline);
    }

    private IActionResult EmitDocument(LegalDocModel? model, string format, bool inline)
    {
        if (model == null)
            return NotFound(new { ok = false, error = "Không tìm thấy dữ liệu hóa đơn hoặc NNT để xuất văn bản." });

        var ext = format.Trim().ToLowerInvariant();
        if (ext == "pdf")
        {
            var bytes = legalSvc.RenderPdf(model);
            if (inline)
            {
                Response.Headers["Content-Disposition"] = $"inline; filename=\"{model.FileSlug}.pdf\"";
                return File(bytes, PdfContentType);
            }
            return File(bytes, PdfContentType, $"{model.FileSlug}.pdf");
        }
        if (ext == "docx")
        {
            var bytes = legalSvc.RenderDocx(model);
            return File(bytes, DocxContentType, $"{model.FileSlug}.docx");
        }
        return BadRequest(new { ok = false, error = "Định dạng không hỗ trợ (chỉ chấp nhận .pdf hoặc .docx)." });
    }
}
