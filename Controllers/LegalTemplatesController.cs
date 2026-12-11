using Microsoft.AspNetCore.Mvc;
using MiniTVAN.Services;

namespace MiniTVAN.Controllers;

/// <summary>
/// API 4 mẫu văn bản pháp lý chuẩn TT78/TT32/NĐ123/NĐ70 (PDF Unicode &amp; Word .docx OOXML):
/// MauBienBanDieuChinhHoaDon, MauBienBanHuyHoaDon, MauBienBanThayTheHoaDon, QDSuDungHDDT.
/// </summary>
[ApiController]
[Microsoft.AspNetCore.Authorization.Authorize]
[Route("api/v1/legal-templates")]
public class LegalTemplatesController(ILegalDocsService legalSvc) : ControllerBase
{
    private const string PdfContentType = "application/pdf";
    private const string DocxContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

    /// <summary>
    /// Liệt kê 4 mẫu văn bản pháp lý TT78/TT32 chính thức cùng metadata, URL kết xuất PDF/DOCX và danh sách trường tùy chỉnh.
    /// </summary>
    [HttpGet]
    public IActionResult ListTemplates()
    {
        var items = legalSvc.GetOfficialTemplates();
        return Ok(new { ok = true, total = items.Count, items });
    }

    /// <summary>
    /// Kết xuất mẫu văn bản pháp lý dạng PDF A4 Unicode (%PDF-).
    /// </summary>
    [HttpGet("{code}/pdf")]
    public async Task<IActionResult> GetTemplatePdf(
        string code,
        [FromQuery] string? sellerName = null,
        [FromQuery] string? sellerTaxCode = null,
        [FromQuery] string? sellerAddress = null,
        [FromQuery] string? buyerName = null,
        [FromQuery] string? buyerTaxCode = null,
        [FromQuery] string? buyerAddress = null,
        [FromQuery] string? invoiceNo = null,
        [FromQuery] string? invoiceSymbol = null,
        [FromQuery] string? invoiceDate = null,
        [FromQuery] string? formNo = null,
        [FromQuery] string? reason = null,
        [FromQuery] string? decisionNo = null,
        [FromQuery] string? beforeContent = null,
        [FromQuery] string? afterContent = null,
        [FromQuery] string? repA = null,
        [FromQuery] string? posA = null,
        [FromQuery] string? repB = null,
        [FromQuery] string? posB = null,
        [FromQuery] string? regNo = null,
        [FromQuery] string? applyDate = null,
        [FromQuery] int? invoiceId = null,
        [FromQuery] int? nntId = null,
        [FromQuery] bool inline = false,
        CancellationToken ct = default)
    {
        var input = new LegalTemplateRenderInput(
            SellerName: sellerName,
            SellerTaxCode: sellerTaxCode,
            SellerAddress: sellerAddress,
            BuyerName: buyerName,
            BuyerTaxCode: buyerTaxCode,
            BuyerAddress: buyerAddress,
            InvoiceNo: invoiceNo,
            InvoiceSymbol: invoiceSymbol,
            InvoiceDate: invoiceDate,
            FormNo: formNo,
            Reason: reason,
            DecisionNo: decisionNo,
            BeforeContent: beforeContent,
            AfterContent: afterContent,
            RepA: repA,
            PosA: posA,
            RepB: repB,
            PosB: posB,
            RegNo: regNo,
            ApplyDate: applyDate,
            InvoiceId: invoiceId,
            NntId: nntId);

        var model = await legalSvc.BuildOfficialTemplateAsync(code, input, ct);
        if (model == null)
            return NotFound(new { ok = false, error = $"Không tìm thấy mẫu văn bản pháp lý '{code}'." });

        var bytes = legalSvc.RenderPdf(model);
        if (inline)
        {
            Response.Headers["Content-Disposition"] = $"inline; filename=\"{model.FileSlug}.pdf\"";
            return File(bytes, PdfContentType);
        }
        return File(bytes, PdfContentType, $"{model.FileSlug}.pdf");
    }

    /// <summary>
    /// Kết xuất mẫu văn bản pháp lý dạng Word OpenXML (.docx).
    /// </summary>
    [HttpGet("{code}/docx")]
    public async Task<IActionResult> GetTemplateDocx(
        string code,
        [FromQuery] string? sellerName = null,
        [FromQuery] string? sellerTaxCode = null,
        [FromQuery] string? sellerAddress = null,
        [FromQuery] string? buyerName = null,
        [FromQuery] string? buyerTaxCode = null,
        [FromQuery] string? buyerAddress = null,
        [FromQuery] string? invoiceNo = null,
        [FromQuery] string? invoiceSymbol = null,
        [FromQuery] string? invoiceDate = null,
        [FromQuery] string? formNo = null,
        [FromQuery] string? reason = null,
        [FromQuery] string? decisionNo = null,
        [FromQuery] string? beforeContent = null,
        [FromQuery] string? afterContent = null,
        [FromQuery] string? repA = null,
        [FromQuery] string? posA = null,
        [FromQuery] string? repB = null,
        [FromQuery] string? posB = null,
        [FromQuery] string? regNo = null,
        [FromQuery] string? applyDate = null,
        [FromQuery] int? invoiceId = null,
        [FromQuery] int? nntId = null,
        CancellationToken ct = default)
    {
        var input = new LegalTemplateRenderInput(
            SellerName: sellerName,
            SellerTaxCode: sellerTaxCode,
            SellerAddress: sellerAddress,
            BuyerName: buyerName,
            BuyerTaxCode: buyerTaxCode,
            BuyerAddress: buyerAddress,
            InvoiceNo: invoiceNo,
            InvoiceSymbol: invoiceSymbol,
            InvoiceDate: invoiceDate,
            FormNo: formNo,
            Reason: reason,
            DecisionNo: decisionNo,
            BeforeContent: beforeContent,
            AfterContent: afterContent,
            RepA: repA,
            PosA: posA,
            RepB: repB,
            PosB: posB,
            RegNo: regNo,
            ApplyDate: applyDate,
            InvoiceId: invoiceId,
            NntId: nntId);

        var model = await legalSvc.BuildOfficialTemplateAsync(code, input, ct);
        if (model == null)
            return NotFound(new { ok = false, error = $"Không tìm thấy mẫu văn bản pháp lý '{code}'." });

        var bytes = legalSvc.RenderDocx(model);
        return File(bytes, DocxContentType, $"{model.FileSlug}.docx");
    }
}
