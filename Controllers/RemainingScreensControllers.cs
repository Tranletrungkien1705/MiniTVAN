using Microsoft.AspNetCore.Mvc;
using MiniTVAN.Models;
using MiniTVAN.Services;

namespace MiniTVAN.Controllers;

/// <summary>
/// Controller MVC cung cấp các đường dẫn Razor tương ứng với 28 màn hình bổ sung của 2018.5.TVAN
/// (CKFinder, EmailTemplate, License Promotion/VNPayReturn, Invoice Templates TD_*, InvoiceTempGroup ViewCreate/ViewUpdate).
/// </summary>
public class RemainingScreensController(
    IMediaAssetService mediaSvc,
    IEmailTemplateDesignService emailTplSvc,
    ILicensePromotionService licPrmSvc,
    IInvoiceCellTemplateService cellSvc,
    IInvoiceTempGroupBuilderService groupBuilderSvc,
    ITurboBWave4Service w4,
    ITvanService tvan) : Controller
{
    // ===== 1-4. CKFinder (connector.aspx, popup.aspx, popups.aspx, standalone.aspx) =====

    /// <summary>Màn CKFinder Connector (port 1:1 connector.aspx).</summary>
    [HttpGet("/CKFinder/Connector")]
    public async Task<IActionResult> CkFinderConnector(string? folder = null, string? q = null)
    {
        var (items, total) = await mediaSvc.SearchAsync(folder, q, 1, 50);
        ViewBag.Folders = await mediaSvc.GetFoldersSummaryAsync();
        ViewBag.Total = total;
        return View("~/Views/CKFinder/Connector.cshtml", items);
    }

    /// <summary>Màn CKFinder Popup (port 1:1 popup.aspx).</summary>
    [HttpGet("/CKFinder/Popup")]
    public async Task<IActionResult> CkFinderPopup(string? folder = null)
    {
        var (items, _) = await mediaSvc.SearchAsync(folder, null, 1, 50);
        return View("~/Views/CKFinder/Popup.cshtml", items);
    }

    /// <summary>Màn CKFinder Popups đa cửa sổ (port 1:1 popups.aspx).</summary>
    [HttpGet("/CKFinder/Popups")]
    public async Task<IActionResult> CkFinderPopups()
    {
        var (items, _) = await mediaSvc.SearchAsync(null, null, 1, 50);
        return View("~/Views/CKFinder/Popups.cshtml", items);
    }

    /// <summary>Màn CKFinder Standalone (port 1:1 standalone.aspx).</summary>
    [HttpGet("/CKFinder/Standalone")]
    public async Task<IActionResult> CkFinderStandalone(string? folder = null, string? q = null)
    {
        var (items, _) = await mediaSvc.SearchAsync(folder, q, 1, 50);
        return View("~/Views/CKFinder/Standalone.cshtml", items);
    }

    // ===== 5-7. Email Templates (Email-INVOICE.DELETE, DELETE(2), ISSUE) =====

    /// <summary>Mẫu Email Xóa hóa đơn điện tử (port 1:1 Email-INVOICE.DELETE.cshtml).</summary>
    [HttpGet("/EmailTemplate/Delete")]
    public async Task<IActionResult> EmailInvoiceDelete()
    {
        var tpl = await emailTplSvc.GetByCodeAsync("EMAIL_INVOICE_DELETE");
        return View("~/Views/EmailTemplate/EmailInvoiceDelete.cshtml", tpl ?? new EmailTemplateDesign());
    }

    /// <summary>Mẫu Email Thu hồi/Xóa hóa đơn điện tử (port 1:1 Email-INVOICE.DELETE(2).cshtml).</summary>
    [HttpGet("/EmailTemplate/Delete2")]
    public async Task<IActionResult> EmailInvoiceDelete2()
    {
        var tpl = await emailTplSvc.GetByCodeAsync("EMAIL_INVOICE_DELETE_2");
        return View("~/Views/EmailTemplate/EmailInvoiceDelete2.cshtml", tpl ?? new EmailTemplateDesign());
    }

    /// <summary>Mẫu Email Hướng dẫn nhận hóa đơn điện tử (port 1:1 Email-INVOICE.ISSUE..cshtml).</summary>
    [HttpGet("/EmailTemplate/Issue")]
    public async Task<IActionResult> EmailInvoiceIssue()
    {
        var tpl = await emailTplSvc.GetByCodeAsync("EMAIL_INVOICE_ISSUE");
        return View("~/Views/EmailTemplate/EmailInvoiceIssue.cshtml", tpl ?? new EmailTemplateDesign());
    }

    // ===== 8-10. License Promotion & VnPayReturnLiceseAdd =====

    /// <summary>Màn tải khuyến mãi cho đơn hàng License (port 1:1 License/LoadPromotion.cshtml).</summary>
    [HttpGet("/License/LoadPromotion")]
    public async Task<IActionResult> LoadPromotion(decimal orderAmount = 1_500_000m, int qty = 1)
    {
        var items = await licPrmSvc.LoadPromotionsForOrderAsync(new LoadPromotionReq { OrderAmount = orderAmount, Qty = qty });
        return View("~/Views/License/LoadPromotion.cshtml", items);
    }

    /// <summary>Popup chọn sản phẩm khuyến mãi (port 1:1 License/ShowPopupSelectPromotionProduct.cshtml).</summary>
    [HttpGet("/License/ShowPopupSelectPromotionProduct")]
    public async Task<IActionResult> ShowPopupSelectPromotionProduct(string? q = null)
    {
        var items = await licPrmSvc.SearchPromotionProductsAsync(q);
        return View("~/Views/License/ShowPopupSelectPromotionProduct.cshtml", items);
    }

    /// <summary>Trang kết quả trả về VNPay bổ sung License (port 1:1 License/VnPayReturnLiceseAdd.cshtml).</summary>
    [HttpGet("/License/VnPayReturnLiceseAdd")]
    public async Task<IActionResult> VnPayReturnLiceseAdd(string? vnp_TxnRef = null, string? vnp_ResponseCode = null)
    {
        ViewBag.TxnRef = vnp_TxnRef ?? "";
        ViewBag.ResponseCode = vnp_ResponseCode ?? "00";
        ViewBag.Transactions = await tvan.PaymentOrderVnpsAsync(vnp_TxnRef);
        return View("~/Views/License/VnPayReturnLiceseAdd.cshtml");
    }

    // ===== 11-25. Invoice_Invoice Table & Cell Templates (TD_* & MauDong_*_Tbody_Template) =====

    /// <summary>Mẫu bảng hàng hóa bản sao lưu (port 1:1 LoadTableHangHoa_Backup20210408.cshtml).</summary>
    [HttpGet("/Invoice_Invoice/LoadTableHangHoa_Backup20210408")]
    public async Task<IActionResult> LoadTableHangHoaBackup()
    {
        var cells = await cellSvc.ListAsync();
        return View("~/Views/Invoice_Invoice/LoadTableHangHoa_Backup20210408.cshtml", cells);
    }

    /// <summary>Mẫu bảng hàng hóa phiên bản cũ (port 1:1 LoadTableHangHoaOLD.cshtml).</summary>
    [HttpGet("/Invoice_Invoice/LoadTableHangHoaOLD")]
    public async Task<IActionResult> LoadTableHangHoaOld()
    {
        var cells = await cellSvc.ListAsync();
        return View("~/Views/Invoice_Invoice/LoadTableHangHoaOLD.cshtml", cells);
    }

    /// <summary>Template Tbody dòng hàng hóa 1VAT (port 1:1 MauDong_1VAT_Tbody_Template.cshtml).</summary>
    [HttpGet("/Invoice_Invoice/MauDong_1VAT_Tbody_Template")]
    public async Task<IActionResult> MauDong1VatTbodyTemplate()
    {
        var cells = await cellSvc.ListAsync("1VAT");
        return View("~/Views/Invoice_Invoice/MauDong_1VAT_Tbody_Template.cshtml", cells);
    }

    /// <summary>Template Tbody dòng hàng hóa NVAT (port 1:1 MauDong_NVAT_Tbody_Template.cshtml).</summary>
    [HttpGet("/Invoice_Invoice/MauDong_NVAT_Tbody_Template")]
    public async Task<IActionResult> MauDongNvatTbodyTemplate()
    {
        var cells = await cellSvc.ListAsync("NVAT");
        return View("~/Views/Invoice_Invoice/MauDong_NVAT_Tbody_Template.cshtml", cells);
    }

    /// <summary>Mẫu ô lưới chi tiết hóa đơn TD_* (port 1:1 Templates/TD_*.cshtml).</summary>
    [HttpGet("/Invoice_Invoice/Templates/{templateKey}")]
    public async Task<IActionResult> CellTemplateView(string templateKey)
    {
        var cell = await cellSvc.GetByKeyAsync(templateKey);
        if (cell == null) return NotFound();
        return View($"~/Views/Invoice_Invoice/Templates/{cell.TemplateKey}.cshtml", cell);
    }

    // ===== 26-27. InvoiceTempGroup/ViewCreate & ViewUpdate =====

    /// <summary>Tạo mới loại mẫu hóa đơn (port 1:1 InvoiceTempGroup/ViewCreate.cshtml).</summary>
    [HttpGet("/InvoiceTempGroup/ViewCreate")]
    public async Task<IActionResult> TempGroupViewCreate()
    {
        ViewBag.Nnts = await tvan.NntsAsync();
        ViewBag.Metadata = await groupBuilderSvc.GetMetadataAsync();
        return View("~/Views/InvoiceTempGroup/ViewCreate.cshtml");
    }

    /// <summary>Cập nhật loại mẫu hóa đơn (port 1:1 InvoiceTempGroup/ViewUpdate.cshtml).</summary>
    [HttpGet("/InvoiceTempGroup/ViewUpdate")]
    public async Task<IActionResult> TempGroupViewUpdate(string? code = null)
    {
        var targetCode = string.IsNullOrWhiteSpace(code) ? "MAU1VAT" : code.Trim();
        var item = await w4.GetTempGroupAsync(targetCode) ?? new InvoiceTempGroup { InvoiceTGroupCode = targetCode };
        ViewBag.Nnts = await tvan.NntsAsync();
        ViewBag.Metadata = await groupBuilderSvc.GetMetadataAsync(targetCode);
        return View("~/Views/InvoiceTempGroup/ViewUpdate.cshtml", item);
    }
}
