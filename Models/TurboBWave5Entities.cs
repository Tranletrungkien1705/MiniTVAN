using System.ComponentModel.DataAnnotations;

namespace MiniTVAN.Models;

/// <summary>
/// Hằng số lỗi chuẩn cho Turbo-B Wave 5 trích xuất trực tiếp từ Error.idN.TVAN.cs (không bịa mã).
/// </summary>
public static class TurboBWave5Errors
{
    // Email_BatchSendEmail / Register SendMail*
    public const string EmailBatchNotFound = "ErridNTVAN.Email_BatchSendEmail_CheckDB_BatchSendEmailNotFound";
    public const string EmailBatchExist = "ErridNTVAN.Email_BatchSendEmail_CheckDB_BatchSendEmailExist";
    public const string EmailToNotFound = "ErridNTVAN.Email_BatchSendEmail_SaveX_Input_Email_BatchSendEmailToTblNotFound";
    public const string EmailToInvalid = "ErridNTVAN.Email_BatchSendEmail_SaveX_Input_Email_BatchSendEmailToTblInvalid";
    public const string EmailInvalidValue = "ErridNTVAN.Email_BatchSendEmail_SaveX_InvalidValue";
    public const string InvoiceInvalidEmailSend = "ErridNTVAN.Invoice_Invoice_SaveX_InvalidEmailSend";

    // Invoice_TempGroup (ShowAllInvoiceTempGroup)
    public const string TempGroupNotFound = "ErridNTVAN.Invoice_TempGroup_CheckDB_InvoiceTGroupCodeNotFound";
    public const string TempGroupExist = "ErridNTVAN.Invoice_TempGroup_CheckDB_InvoiceTGroupCodeExist";
    public const string TempGroupInvalidCode = "ErridNTVAN.Invoice_TempGroup_Create_InvalidInvoiceTGroupCode";
    public const string TempGroupInvalidName = "ErridNTVAN.Invoice_TempGroup_Create_InvalidInvoiceTGroupName";
    public const string TempGroupInvalidVatType = "ErridNTVAN.Invoice_TempGroup_Create_InvalidVATType";
    public const string TempGroupInvalidSpecPrdType = "ErridNTVAN.Invoice_TempGroup_Create_InvalidSpec_Prd_Type";

    // Hist_RegisterServices (Template)
    public const string HistRegisterNotFound = "ErridNTVAN.Hist_RegisterServices_CheckDB_HistIdNotFound";
    public const string HistRegisterInvalidHistId = "ErridNTVAN.Hist_RegisterServices_Create_InvalidHistID";
    public const string HistRegisterInvalidHtdk = "ErridNTVAN.Hist_RegisterServices_Invalid_HTDK";
    public const string HistRegisterInvalidLhdon = "ErridNTVAN.Hist_RegisterServices_Invalid_LHDon";
    public const string HistRegisterInvalidHthuc = "ErridNTVAN.Hist_RegisterServices_Invalid_HThuc";
    public const string HistRegisterInvalidPtghdon = "ErridNTVAN.Hist_RegisterServices_Invalid_PTGHDon";

    // Mst_VATRate / TempInvoice_SortColumnInvoice / Mst_ColumnConfig / Invoice_InvoiceDtl (NVAT & MauDong_*)
    public const string VatRateNotFound = "ErridNTVAN.Mst_VATRate_CheckDB_VATRateNotFound";
    public const string InvoiceDtlInvalidVatRate = "ErridNTVAN.Invoice_InvoiceDtl_SaveX_Input_VATRateInvalid";
    public const string InvoiceDtlInvalidType = "ErridNTVAN.Invoice_InvoiceDtl_SaveX_Input_InvoiceDtlType";
    public const string InvoiceDtlInvalidValKkknt = "ErridNTVAN.Invoice_InvoiceDtl_SaveX_Invalid_ValGoodsNotDeclareTax";
    public const string SortColumnInvalidIdx = "ErridNTVAN.TempInvoice_SortColumnInvoice_Create_InvalidIdx";
    public const string ColumnConfigNotFound = "ErridNTVAN.Mst_ColumnConfig_CheckDB_ColumnConfigNotFound";
    public const string ColumnConfigInvalidTable = "ErridNTVAN.Mst_ColumnConfig_Create_InvalidTableName";
    public const string ColumnConfigInvalidColumn = "ErridNTVAN.Mst_ColumnConfig_Create_InvalidColumnName";
}

/// <summary>
/// Nhật ký & mẫu Email giao dịch TVAN (port 1:1 Register/SendMail*.cshtml — Email_BatchSendEmail).
/// </summary>
public class SendMailTemplateLog : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string MailLogCode { get; set; } = "";               // Mã bản ghi email (unique theo OrgId)
    [Required]
    public string TemplateType { get; set; } = "INVOICE_GUIDE"; // INVOICE_GUIDE | ACCOUNT_ACTIVE | INVOICE_DELETED | REGISTER_ORDER
    public string? MST { get; set; }                            // MST đơn vị phát hành / đăng ký
    public string? CompanyName { get; set; }                    // Tên doanh nghiệp nhận / phát hành
    [Required]
    public string RecipientEmail { get; set; } = "";            // Email người nhận (ToMail)
    public string? CcEmail { get; set; }                        // Email CC
    [Required]
    public string Subject { get; set; } = "";                   // Tiêu đề email
    public string? InvoiceFormNo { get; set; }                  // Mẫu số hóa đơn (VD 01GTKT0/001)
    public string? InvoiceSymbol { get; set; }                  // Ký hiệu hóa đơn (VD PA/18E)
    public string? InvoiceNo { get; set; }                      // Số hóa đơn (VD 0039361)
    public string? InvoiceDate { get; set; }                    // Ngày hóa đơn (dd/MM/yyyy)
    public string? LookupCode { get; set; }                     // Mã tra cứu hóa đơn
    public string? DeletedDate { get; set; }                    // Ngày xóa hóa đơn (SendMailIsDelete)
    public string? PortalUrl { get; set; }                      // Đường dẫn tra cứu / cổng đăng nhập
    public string? ActivationLink { get; set; }                 // Link kích hoạt tài khoản (SendMailActive)
    public string? UserCode { get; set; }                       // Tên đăng nhập (SendMailRegister)
    public string? OrderCode { get; set; }                      // Số đơn hàng (SendMailRegister)
    public decimal OrderTotal { get; set; }                     // Tổng tiền đơn hàng (VNĐ)
    public string? ContactName { get; set; }                    // Người liên hệ XHĐ
    public string? ContactPhone { get; set; }                   // Số điện thoại liên hệ
    public string? ContactEmail { get; set; }                   // Email liên hệ XHĐ
    public string? BodyHtml { get; set; }                       // Nội dung HTML đã render từ template
    public string Status { get; set; } = "SENT";                // DRAFT | QUEUED | SENT | FAILED
    public string FlagActive { get; set; } = "1";               // Cờ hoạt động ("1"/"0")
    public string? SentAt { get; set; }                         // Thời điểm gửi UTC
    public string? LogLUDTimeUTC { get; set; }                  // LogLUDTimeUTC
    public string? LogLUBy { get; set; }                        // LogLUBy
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Cấu hình Template tờ khai 01/ĐKTĐ-HĐĐT (port 1:1 Hist_RegisterServices/Template.cshtml — Hist_RegisterServices).
/// </summary>
public class HistRegisterTemplateConfig : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string TemplateCode { get; set; } = "";              // Mã template cấu hình tờ khai 01/ĐKTĐ
    [Required]
    public string TemplateName { get; set; } = "";              // Tên cấu hình mẫu tờ khai
    public string MST { get; set; } = "";                       // MST đơn vị
    public string? AddressAPIs { get; set; }                    // UserState.AddressAPIs
    public string? CTSPath { get; set; }                        // MstNNT.CTSPath — đường dẫn chứng thư số
    public string ViewType { get; set; } = "detail";            // create | update | detail
    public string DefaultHTDK { get; set; } = "1";              // Hình thức đăng ký mặc định ("1"/"2")
    public string DefaultLHDon { get; set; } = "01GTKT";        // Loại hóa đơn mặc định
    public string DefaultHThuc { get; set; } = "1";             // Hình thức hóa đơn mặc định ("1"/"2")
    public string DefaultPTGHDon { get; set; } = "1";           // Phương thức gửi hóa đơn ("1"/"2")
    public string FlagActive { get; set; } = "1";               // FlagActive ("1"/"0")
    public string? LogLUDTimeUTC { get; set; }                  // LogLUDTimeUTC
    public string? LogLUBy { get; set; }                        // LogLUBy
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Danh mục thuế suất GTGT chuẩn TT78 (port 1:1 idN.TVAN.Common/Models/Mst_VATRate.cs &amp; Const.Main.cs:1365).
/// </summary>
public class MstVatRate : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string VATRateCode { get; set; } = "";               // VATRateCode: VAT10 | VAT8 | VAT5 | VAT0 | VATNULL | KKKNT
    public string? NetworkID { get; set; } = "NET01";           // NetworkID
    public decimal VATRate { get; set; }                        // VATRate: 10, 8, 5, 0
    [Required]
    public string VATDesc { get; set; } = "";                   // VATDesc: 10%, 8%, 5%, 0%, KCT, KKKNT
    public string? Remark { get; set; }                         // Remark
    public string FlagActive { get; set; } = "1";               // FlagActive ("1"/"0")
    public string? LogLUDTimeUTC { get; set; }                  // LogLUDTimeUTC
    public string? LogLUBy { get; set; }                        // LogLUBy
}

/// <summary>
/// Cấu hình cột động bảng hàng hóa 1VAT/NVAT (port 1:1 TempInvoice_SortColumnInvoice.cs &amp; MauDong_*_Thead/Tbody).
/// </summary>
public class TempInvoiceSortColumn : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    public string? NetworkID { get; set; } = "NET01";           // NetworkID
    public string TInvoiceCode { get; set; } = "MAU_NVAT_001";  // TInvoiceCode
    public string VATMode { get; set; } = "NVAT";               // NVAT | 1VAT
    [Required]
    public string ColumnCode { get; set; } = "";                // STT | ColumnDelete | InvoiceDtlType | SpecName | ProductID | UnitName | VATRateCode | Qty | UnitPrice | ValInvoice | ValTax | InvoiceDCF1..5
    public int Idx { get; set; }                                // Thứ tự cột
    public string? MST { get; set; }                            // MST
    public string ColumnName { get; set; } = "";                // Tên 2 dòng phân cách '|' (VD "Thành tiền|(7)")
    public string ColumnType { get; set; } = "STATIC";          // STATIC | DYNAMIC
    public string DBPhysicalType { get; set; } = "TEXT";        // TEXT | INTEGERNUMBER | REALNUMBER
    public string FlagActive { get; set; } = "1";               // FlagActive ("1"/"0")
    public string? LogLUDTimeUTC { get; set; }                  // LogLUDTimeUTC
    public string? LogLUBy { get; set; }                        // LogLUBy
}

/// <summary>
/// Cấu hình định dạng làm tròn số cột chi tiết/tổng hóa đơn (port 1:1 Mst_ColumnConfig.cs &amp; Const.Main.cs:771).
/// </summary>
public class MstColumnConfig : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    public string? NetworkID { get; set; } = "NET01";           // NetworkID
    [Required]
    public string TableName { get; set; } = "Invoice_InvoiceDtl"; // Invoice_InvoiceDtl | Invoice_Invoice
    [Required]
    public string ColumnName { get; set; } = "";                // Qty | UnitPrice | ValInvoice | ValTax | TotalValVAT | TotalValPmt
    public string ColumnFormat { get; set; } = "0";             // Số chữ số thập phân (scale)
    public string? ColumnDesc { get; set; }                     // Mô tả cột
    public string FlagActive { get; set; } = "1";               // FlagActive ("1"/"0")
    public string? LogLUDTimeUTC { get; set; }                  // LogLUDTimeUTC
    public string? LogLUBy { get; set; }                        // LogLUBy
}

// ===== DTOs & Partial Patch Models (Wave 5 — anti-wipe) =====

public class SendMailReq
{
    public string? MailLogCode { get; set; }
    public string? TemplateType { get; set; }
    public string? MST { get; set; }
    public string? CompanyName { get; set; }
    public string? RecipientEmail { get; set; }
    public string? CcEmail { get; set; }
    public string? Subject { get; set; }
    public string? InvoiceFormNo { get; set; }
    public string? InvoiceSymbol { get; set; }
    public string? InvoiceNo { get; set; }
    public string? InvoiceDate { get; set; }
    public string? LookupCode { get; set; }
    public string? DeletedDate { get; set; }
    public string? PortalUrl { get; set; }
    public string? ActivationLink { get; set; }
    public string? UserCode { get; set; }
    public string? OrderCode { get; set; }
    public decimal? OrderTotal { get; set; }
    public string? ContactName { get; set; }
    public string? ContactPhone { get; set; }
    public string? ContactEmail { get; set; }
    public string? Status { get; set; }
    public bool FlagActive { get; set; } = true;
}

public class SendMailPatch
{
    public string? TemplateType { get; set; }
    public string? MST { get; set; }
    public string? CompanyName { get; set; }
    public string? RecipientEmail { get; set; }
    public string? CcEmail { get; set; }
    public string? Subject { get; set; }
    public string? InvoiceFormNo { get; set; }
    public string? InvoiceSymbol { get; set; }
    public string? InvoiceNo { get; set; }
    public string? InvoiceDate { get; set; }
    public string? LookupCode { get; set; }
    public string? DeletedDate { get; set; }
    public string? PortalUrl { get; set; }
    public string? ActivationLink { get; set; }
    public string? UserCode { get; set; }
    public string? OrderCode { get; set; }
    public decimal? OrderTotal { get; set; }
    public string? ContactName { get; set; }
    public string? ContactPhone { get; set; }
    public string? ContactEmail { get; set; }
    public string? Status { get; set; }
    public string? FlagActive { get; set; }
}

public class HistRegisterTemplateReq
{
    public string? TemplateCode { get; set; }
    public string? TemplateName { get; set; }
    public string? MST { get; set; }
    public string? AddressAPIs { get; set; }
    public string? CTSPath { get; set; }
    public string? ViewType { get; set; }
    public string? DefaultHTDK { get; set; }
    public string? DefaultLHDon { get; set; }
    public string? DefaultHThuc { get; set; }
    public string? DefaultPTGHDon { get; set; }
    public bool FlagActive { get; set; } = true;
}

public class HistRegisterTemplatePatch
{
    public string? TemplateName { get; set; }
    public string? MST { get; set; }
    public string? AddressAPIs { get; set; }
    public string? CTSPath { get; set; }
    public string? ViewType { get; set; }
    public string? DefaultHTDK { get; set; }
    public string? DefaultLHDon { get; set; }
    public string? DefaultHThuc { get; set; }
    public string? DefaultPTGHDon { get; set; }
    public string? FlagActive { get; set; }
}

public class TempInvoiceSortColumnReq
{
    public string? TInvoiceCode { get; set; }
    public string? VATMode { get; set; }
    public string? ColumnCode { get; set; }
    public int Idx { get; set; }
    public string? MST { get; set; }
    public string? ColumnName { get; set; }
    public string? ColumnType { get; set; }
    public string? DBPhysicalType { get; set; }
    public bool FlagActive { get; set; } = true;
}

public class TempInvoiceSortColumnPatch
{
    public string? VATMode { get; set; }
    public int? Idx { get; set; }
    public string? ColumnName { get; set; }
    public string? ColumnType { get; set; }
    public string? DBPhysicalType { get; set; }
    public string? FlagActive { get; set; }
}

public class NvatInvoiceLineReq
{
    public string? InvoiceDtlType { get; set; } = "GOODS";
    public string? SpecCode { get; set; }
    public string? SpecName { get; set; }
    public string? ProductId { get; set; }
    public string? UnitCode { get; set; }
    public string? UnitName { get; set; }
    public decimal Qty { get; set; } = 1;
    public decimal UnitPrice { get; set; }
    public decimal DiscountRate { get; set; }
    public decimal ValDiscount { get; set; }
    public decimal? ValInvoice { get; set; }
    public string? VATRateCode { get; set; } = "VAT10";
    public decimal? ValTax { get; set; }
    public string? InvoiceDcf1 { get; set; }
    public string? InvoiceDcf2 { get; set; }
    public string? Remark { get; set; }
}

public class NvatInvoiceCalcReq
{
    public string? SellerMst { get; set; }
    public string? InvoiceCode { get; set; }
    public string? InvoiceType { get; set; } = "01GTKT";
    public string? TInvoiceCode { get; set; } = "MAU_NVAT_001";
    public string? VATMode { get; set; } = "NVAT";
    public string? FormNo { get; set; } = "1";
    public string? Symbol { get; set; } = "1C26TAA";
    public string? BuyerName { get; set; }
    public string? BuyerMst { get; set; }
    public string? BuyerAddress { get; set; }
    public string? EmailSend { get; set; }
    public string? PaymentMethodCode { get; set; } = "TMCK";
    public string? CurrencyCode { get; set; } = "VND";
    public decimal CurrencyRate { get; set; } = 1m;
    public string FlagCKTM { get; set; } = "0";
    public bool FlagGiamTru20 { get; set; }
    public string? DeclareNo { get; set; }
    public string? DeclareDate { get; set; }
    public decimal? ValGoodsNotDeclareTaxOverride { get; set; }
    public List<NvatInvoiceLineReq> Lines { get; set; } = new();
}

public class NvatInvoiceLineResult
{
    public int Idx { get; set; }
    public int Stt { get; set; }
    public string InvoiceDtlType { get; set; } = "GOODS";
    public string? SpecCode { get; set; }
    public string SpecName { get; set; } = "";
    public string? ProductId { get; set; }
    public string? UnitName { get; set; }
    public decimal Qty { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountRate { get; set; }
    public decimal ValDiscount { get; set; }
    public string VATRateCode { get; set; } = "VAT10";
    public decimal VATRate { get; set; }
    public string VATDesc { get; set; } = "10%";
    public decimal ValInvoice { get; set; }
    public decimal ValTax { get; set; }
    public decimal ValAfterTax { get; set; }
    public string? InvoiceDcf1 { get; set; }
    public string? InvoiceDcf2 { get; set; }
}

public class NvatInvoiceCalcResult
{
    public decimal TotalValInvoice { get; set; }
    public decimal TotalValVAT { get; set; }
    public decimal TotalValFees { get; set; }
    public decimal TotalValDiscount { get; set; }
    public decimal TotalGiamTru20 { get; set; }
    public decimal TotalValPmt { get; set; }
    public decimal ValGoodsNotDeclareTax { get; set; }
    public decimal ValGoodsNotTaxable { get; set; }
    public decimal ValGoodsNotChargeTax { get; set; }
    public decimal ValGoodsVat5 { get; set; }
    public decimal ValVat5 { get; set; }
    public decimal ValGoodsVat8 { get; set; }
    public decimal ValVat8 { get; set; }
    public decimal ValGoodsVat10 { get; set; }
    public decimal ValVat10 { get; set; }
    public string AmountInWords { get; set; } = "";
    public List<NvatInvoiceLineResult> Lines { get; set; } = new();
}
