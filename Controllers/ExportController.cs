using Microsoft.AspNetCore.Mvc;
using MiniTVAN.Services;

namespace MiniTVAN.Controllers;

/// <summary>
/// API xuất báo cáo Excel (.xlsx qua ClosedXML) và PDF (.pdf qua PdfSharpCore 1.3.65) cho MiniTVAN.
/// </summary>
[ApiController]
[Microsoft.AspNetCore.Authorization.Authorize]
[Route("api/v1/export")]
public class ExportController(IExportService exportSvc) : ControllerBase
{
    private const string XlsxContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private const string PdfContentType = "application/pdf";

    /// <summary>
    /// Xuất sổ làm việc Excel nhiều sheet: HĐĐT truyền nhận TCT 202, MST NNT, Nhật ký truyền nhận và Bảng tổng hợp.
    /// </summary>
    [HttpGet("tvan.xlsx")]
    public async Task<IActionResult> ExportTvanExcel([FromQuery] string? mst = null, CancellationToken ct = default)
    {
        var bytes = await exportSvc.ExportTvanWorkbookAsync(mst, ct);
        var suffix = string.IsNullOrWhiteSpace(mst) ? "toan-bo" : SanitizeFileSegment(mst);
        return File(bytes, XlsxContentType, $"minitvan-truyen-nhan-{suffix}.xlsx");
    }

    /// <summary>
    /// Xuất báo cáo PDF tổng hợp Truyền nhận Hóa đơn Điện tử TCT 202.
    /// </summary>
    [HttpGet("tvan.pdf")]
    public async Task<IActionResult> ExportTvanPdf([FromQuery] string? mst = null, [FromQuery] bool inline = false, CancellationToken ct = default)
    {
        var bytes = await exportSvc.ExportTvanPdfAsync(mst, ct);
        var suffix = string.IsNullOrWhiteSpace(mst) ? "toan-bo" : SanitizeFileSegment(mst);
        if (inline)
        {
            Response.Headers["Content-Disposition"] = $"inline; filename=\"minitvan-bao-cao-tct-{suffix}.pdf\"";
            return File(bytes, PdfContentType);
        }
        return File(bytes, PdfContentType, $"minitvan-bao-cao-tct-{suffix}.pdf");
    }

    /// <summary>
    /// Xuất bảng dữ liệu tổng quát sang Excel (.xlsx) từ JSON title/columns/rows.
    /// </summary>
    [HttpPost("table.xlsx")]
    public IActionResult ExportTableExcel([FromBody] TableExportRequest? request)
    {
        if (request == null)
            return BadRequest(new { ok = false, error = "Thiếu dữ liệu bảng cần xuất." });

        var bytes = exportSvc.ExportTableWorkbook(request);
        var name = SanitizeFileSegment(request.FileName ?? request.Title ?? "du-lieu-minitvan");
        return File(bytes, XlsxContentType, $"{name}.xlsx");
    }

    /// <summary>
    /// Xuất / in bảng dữ liệu tổng quát sang PDF (.pdf) từ JSON title/columns/rows.
    /// </summary>
    [HttpPost("table.pdf")]
    public IActionResult ExportTablePdf([FromBody] TableExportRequest? request, [FromQuery] bool inline = false)
    {
        if (request == null)
            return BadRequest(new { ok = false, error = "Thiếu dữ liệu bảng cần xuất." });

        var bytes = exportSvc.ExportTablePdf(request);
        var name = SanitizeFileSegment(request.FileName ?? request.Title ?? "du-lieu-minitvan");
        if (inline)
        {
            Response.Headers["Content-Disposition"] = $"inline; filename=\"{name}.pdf\"";
            return File(bytes, PdfContentType);
        }
        return File(bytes, PdfContentType, $"{name}.pdf");
    }

    /// <summary>
    /// Kiểm tra XML hóa đơn điện tử và đối chiếu bộ tiêu chí chuẩn Thông tư 78/2021/TT-BTC.
    /// </summary>
    [HttpGet("/api/v1/invoices/{id:int}/xml-inspect")]
    public async Task<IActionResult> InspectInvoiceXml(int id, CancellationToken ct = default)
    {
        var result = await exportSvc.InspectInvoiceXmlAsync(id, ct);
        if (result == null)
            return NotFound(new { ok = false, error = "Không tìm thấy hóa đơn." });
        return Ok(new
        {
            ok = true,
            result.InvoiceId,
            result.InvoiceCode,
            result.Symbol,
            result.No,
            result.FileName,
            result.XmlWellFormed,
            result.SignatureValid,
            result.PBanVersion,
            result.HiloUatEndpoint,
            result.Xml,
            result.PassedCount,
            result.TotalChecks,
            result.Checklist
        });
    }

    private static string SanitizeFileSegment(string input)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var clean = new string(input.Trim().Select(ch => invalid.Contains(ch) || char.IsWhiteSpace(ch) ? '-' : ch).ToArray());
        while (clean.Contains("--", StringComparison.Ordinal))
            clean = clean.Replace("--", "-", StringComparison.Ordinal);
        clean = clean.Trim('-');
        return string.IsNullOrWhiteSpace(clean) ? "minitvan-export" : clean.ToLowerInvariant();
    }
}
