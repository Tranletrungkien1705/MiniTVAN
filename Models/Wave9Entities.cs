using System.ComponentModel.DataAnnotations;

namespace MiniTVAN.Models;

/// <summary>
/// Hằng số mã lỗi chuẩn cho nhóm nghiệp vụ Tệp đính kèm, Email Template, Cột mẫu HĐ &amp; Khuyến mãi License.
/// </summary>
public static class Wave9Errors
{
    public const string MediaNotFound = "ERR_MEDIA_NOT_FOUND";
    public const string MediaInvalidName = "ERR_MEDIA_INVALID_NAME";
    public const string MediaDuplicateCode = "ERR_MEDIA_DUPLICATE";
    public const string EmailTemplateNotFound = "ERR_EMAIL_TPL_NOT_FOUND";
    public const string EmailTemplateDuplicate = "ERR_EMAIL_TPL_DUPLICATE";
    public const string CellTemplateNotFound = "ERR_CELL_TPL_NOT_FOUND";
    public const string CellTemplateDuplicate = "ERR_CELL_TPL_DUPLICATE";
}

/// <summary>
/// Thực thể Tệp tin &amp; Hình ảnh thương hiệu doanh nghiệp trên hệ thống TVAN
/// (port 1:1 CKFinder connector.aspx, popup.aspx, popups.aspx, standalone.aspx).
/// </summary>
public class MediaAsset : IOrgOwned
{
    /// <summary>Khóa chính tự tăng.</summary>
    public int Id { get; set; }
    /// <summary>Mã đơn vị quản lý (Multi-tenant OrgId).</summary>
    public Guid OrgId { get; set; }
    /// <summary>Mã tệp tin duy nhất trong hệ thống.</summary>
    [Required]
    public string FileCode { get; set; } = "";
    /// <summary>Tên tệp tin hiển thị (VD: logo-dongdo.png).</summary>
    [Required]
    public string FileName { get; set; } = "";
    /// <summary>Thư mục phân loại: Logos | Templates | Certificates | Attachments.</summary>
    public string Folder { get; set; } = "Logos";
    /// <summary>Loại MIME (image/png, image/jpeg, application/pdf, text/xml...).</summary>
    public string ContentType { get; set; } = "image/png";
    /// <summary>Dung lượng tệp tính theo byte.</summary>
    public long SizeBytes { get; set; }
    /// <summary>Đường dẫn URL công khai để nhúng vào mẫu hóa đơn.</summary>
    [Required]
    public string PublicUrl { get; set; } = "";
    /// <summary>Mô tả công dụng tệp tin.</summary>
    public string? Description { get; set; }
    /// <summary>Người tải lên.</summary>
    public string? UploadedBy { get; set; }
    /// <summary>Trạng thái hoạt động ("1"/"0").</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời điểm tạo UTC.</summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Thực thể Thiết kế mẫu Email giao dịch song ngữ Việt - Anh
/// (port 1:1 Email-INVOICE.DELETE.cshtml, Email-INVOICE.DELETE(2).cshtml, Email-INVOICE.ISSUE..cshtml).
/// </summary>
public class EmailTemplateDesign : IOrgOwned
{
    /// <summary>Khóa chính tự tăng.</summary>
    public int Id { get; set; }
    /// <summary>Mã đơn vị quản lý (Multi-tenant OrgId).</summary>
    public Guid OrgId { get; set; }
    /// <summary>Mã mẫu thiết kế email: EMAIL_INVOICE_ISSUE | EMAIL_INVOICE_DELETE | EMAIL_INVOICE_DELETE_2.</summary>
    [Required]
    public string TemplateCode { get; set; } = "";
    /// <summary>Tên hiển thị của mẫu email.</summary>
    [Required]
    public string TemplateName { get; set; } = "";
    /// <summary>Nhóm nghiệp vụ email: ISSUE | DELETE | REVOKE | REGISTER.</summary>
    public string Category { get; set; } = "ISSUE";
    /// <summary>Tên tệp nguồn gốc từ thiết kế 2018.5.TVAN.</summary>
    public string? SourceFile { get; set; }
    /// <summary>Tiêu đề email mặc định.</summary>
    [Required]
    public string Subject { get; set; } = "";
    /// <summary>Nội dung HTML phần tiếng Việt (hỗ trợ biến {{CompanyName}}, {{FormNo}}, {{Symbol}}, {{InvoiceNo}}, {{LookupCode}}...).</summary>
    public string HtmlBodyVi { get; set; } = "";
    /// <summary>Nội dung HTML phần tiếng Anh song ngữ.</summary>
    public string HtmlBodyEn { get; set; } = "";
    /// <summary>Trạng thái sử dụng ("1"/"0").</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Người cập nhật cuối.</summary>
    public string? UpdatedBy { get; set; }
    /// <summary>Thời điểm cập nhật cuối UTC.</summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Thực thể Cấu hình mẫu ô lưới chi tiết hàng hóa hóa đơn (11 TD_*.cshtml &amp; MauDong_*_Tbody_Template).
/// </summary>
public class InvoiceCellTemplate : IOrgOwned
{
    /// <summary>Khóa chính tự tăng.</summary>
    public int Id { get; set; }
    /// <summary>Mã đơn vị quản lý (Multi-tenant OrgId).</summary>
    public Guid OrgId { get; set; }
    /// <summary>Mã mẫu ô lưới (VD: TD_STT, TD_ProductID, TD_VATRateCode...).</summary>
    [Required]
    public string TemplateKey { get; set; } = "";
    /// <summary>Tên hiển thị nghiệp vụ của cột.</summary>
    [Required]
    public string DisplayName { get; set; } = "";
    /// <summary>Trường dữ liệu liên kết trên Invoice_InvoiceDtl.</summary>
    [Required]
    public string FieldBinding { get; set; } = "";
    /// <summary>Loại điều khiển giao diện: TEXT | NUMBER | REALNUMBER | SELECT | BUTTON | READONLY.</summary>
    public string ControlType { get; set; } = "TEXT";
    /// <summary>Lớp CSS độ rộng / căn lề chuẩn TVAN (VD: cell-50, cell-200, cell-300).</summary>
    public string CssClass { get; set; } = "cell-150";
    /// <summary>Số chữ số thập phân đối với trường số thực.</summary>
    public int DecimalScale { get; set; }
    /// <summary>Hỗ trợ chế độ 1 thuế suất (1VAT).</summary>
    public bool Support1Vat { get; set; } = true;
    /// <summary>Hỗ trợ chế độ nhiều thuế suất (NVAT).</summary>
    public bool SupportNvat { get; set; } = true;
    /// <summary>Thứ tự hiển thị mặc định.</summary>
    public int DisplayOrder { get; set; }
    /// <summary>Đoạn HTML mẫu render cho ô.</summary>
    public string? SampleHtml { get; set; }
    /// <summary>Ghi chú chuẩn nghiệp vụ.</summary>
    public string? Description { get; set; }
    /// <summary>Trạng thái kích hoạt ("1"/"0").</summary>
    public string FlagActive { get; set; } = "1";
    /// <summary>Thời điểm cập nhật UTC.</summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

// ============================================================================
// DTOs Yêu cầu & Phản hồi (SOLID — tách biệt rõ ràng với Domain Entity)
// ============================================================================

/// <summary>DTO tạo mới tệp tin / tài nguyên MediaAsset.</summary>
public class MediaAssetReq
{
    public string? FileCode { get; set; }
    public string? FileName { get; set; }
    public string? Folder { get; set; }
    public string? ContentType { get; set; }
    public long SizeBytes { get; set; }
    public string? PublicUrl { get; set; }
    public string? Description { get; set; }
}

/// <summary>DTO cập nhật từng phần tệp tin MediaAsset (chống ghi đè null).</summary>
public class MediaAssetPatch
{
    public string? FileName { get; set; }
    public string? Folder { get; set; }
    public string? PublicUrl { get; set; }
    public string? Description { get; set; }
    public string? FlagActive { get; set; }
}

/// <summary>DTO tạo mới mẫu thiết kế Email.</summary>
public class EmailTemplateDesignReq
{
    public string? TemplateCode { get; set; }
    public string? TemplateName { get; set; }
    public string? Category { get; set; }
    public string? SourceFile { get; set; }
    public string? Subject { get; set; }
    public string? HtmlBodyVi { get; set; }
    public string? HtmlBodyEn { get; set; }
    public string? FlagActive { get; set; }
}

/// <summary>DTO cập nhật từng phần mẫu thiết kế Email.</summary>
public class EmailTemplateDesignPatch
{
    public string? TemplateName { get; set; }
    public string? Category { get; set; }
    public string? Subject { get; set; }
    public string? HtmlBodyVi { get; set; }
    public string? HtmlBodyEn { get; set; }
    public string? FlagActive { get; set; }
}

/// <summary>DTO yêu cầu kết xuất (render) xem trước và/hoặc gửi thử Email Template.</summary>
public class EmailTemplateRenderReq
{
    public string? TemplateCode { get; set; }
    public string? RecipientEmail { get; set; }
    public string? CompanyName { get; set; }
    public string? MST { get; set; }
    public string? FormNo { get; set; }
    public string? Symbol { get; set; }
    public string? InvoiceNo { get; set; }
    public string? InvoiceDate { get; set; }
    public string? LookupCode { get; set; }
    public string? DeletedDate { get; set; }
    public string? PortalUrl { get; set; }
    public string? ContactName { get; set; }
    public string? ContactPhone { get; set; }
    public string? ContactEmail { get; set; }
    public bool DispatchLog { get; set; }
}

/// <summary>DTO cập nhật cấu hình ô lưới chi tiết hóa đơn.</summary>
public class InvoiceCellTemplatePatch
{
    public string? DisplayName { get; set; }
    public string? CssClass { get; set; }
    public int? DecimalScale { get; set; }
    public bool? Support1Vat { get; set; }
    public bool? SupportNvat { get; set; }
    public int? DisplayOrder { get; set; }
    public string? SampleHtml { get; set; }
    public string? FlagActive { get; set; }
}

/// <summary>DTO yêu cầu tải danh sách khuyến mãi áp dụng cho đơn hàng gói bản quyền.</summary>
public class LoadPromotionReq
{
    public string? Mst { get; set; }
    public string? PackageCode { get; set; }
    public int Qty { get; set; } = 1;
    public decimal OrderAmount { get; set; }
    public string? VoucherCode { get; set; }
}

/// <summary>DTO thông tin một chương trình khuyến mãi tương thích với đơn hàng gói bản quyền.</summary>
public class EligiblePromotionDto
{
    public string PrmCodeSys { get; set; } = "";
    public string PrmCode { get; set; } = "";
    public string PrmName { get; set; } = "";
    public string PrmMainType { get; set; } = "";
    public string PrmPrdType { get; set; } = "";
    public string? Description { get; set; }
    public decimal EstimatedDiscount { get; set; }
    public decimal FinalAmount { get; set; }
    public List<PromotionProductItemDto> Products { get; set; } = new();
}

/// <summary>DTO sản phẩm thuộc chương trình khuyến mãi (ShowPopupSelectPromotionProduct).</summary>
public class PromotionProductItemDto
{
    public string PrmCodeSys { get; set; } = "";
    public string PrmCode { get; set; } = "";
    public string RefCode { get; set; } = "";
    public string RefType { get; set; } = "PRODUCT";
    public string ProductName { get; set; } = "";
    public string UnitCode { get; set; } = "GOI";
    public string VatRateCode { get; set; } = "VAT10";
    public decimal VatRate { get; set; } = 10m;
    public decimal ValPrice { get; set; }
    public decimal DiscountValue { get; set; }
    public decimal DiscountRate { get; set; }
    public string? ImageUrl { get; set; }
}

/// <summary>DTO metadata phục vụ màn thiết kế Nhóm mẫu hóa đơn (ViewCreate / ViewUpdate).</summary>
public class TempGroupBuilderMetadataDto
{
    public Dictionary<string, string> SellerFields { get; set; } = new();
    public Dictionary<string, string> BuyerFields { get; set; } = new();
    public List<InvoiceCustomField> InvoiceCustomFields { get; set; } = new();
    public List<InvoiceDtlCustomField> InvoiceDtlCustomFields { get; set; } = new();
    public List<string> SelectedFieldNames { get; set; } = new();
}
