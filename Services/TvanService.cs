using System.Collections.Concurrent;
using System.Globalization;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Models;

namespace MiniTVAN.Services;

public record TvanDash(int Nnts, int Registered, int Invoices, int Sent, int Accepted, int Rejected, decimal AcceptedValue, List<Invoice> Recent);

public class InvoiceFilter
{
    public InvoiceStatus? Status { get; set; }
    public int? NntId { get; set; }
    public string? Mst { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public DateTime? NgayHdFrom { get; set; }
    public DateTime? NgayHdTo { get; set; }
    public string? FormNo { get; set; }
    public string? Sign { get; set; }
    public string? InvoiceNo { get; set; }
    public string? CustomerNntName { get; set; }
    public string? CustomerMst { get; set; }
    public string? CustomerNntBuyerName { get; set; }
    public string? GovId { get; set; }
    public string? SourceInvoiceCode { get; set; }
    public string? InvoiceAdjType { get; set; }
    public string? InvoiceStatusText { get; set; }
    public string? InvoiceCode { get; set; }
    public string? TctCode { get; set; }
    public string? TInvoiceCode { get; set; }
    public string? FlagCktm { get; set; }
    public bool? IsProvide { get; set; }           // PENDING && InvoiceNo == null (Chờ cấp số)
    public bool? IsSign { get; set; }              // PENDING && InvoiceNo != null (Đã cấp số, chờ ký)
    public string? Q { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 0;
}

public class NntProfileInput
{
    public string? Mst { get; set; }
    public string? Name { get; set; }
    public string? ShortName { get; set; }
    public string? TradeName { get; set; }
    public string? Address { get; set; }
    public string? ProvinceCode { get; set; }
    public string? DistrictCode { get; set; }
    public string? WardCode { get; set; }
    public string? GovTaxId { get; set; }
    public string? PresentBy { get; set; }
    public string? DirectorName { get; set; }
    public string? NntPosition { get; set; }
    public string? ChiefAccountant { get; set; }
    public string? PresentIdNo { get; set; }
    public string? PresentIdType { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? BusinessRegNo { get; set; }
    public string? CertificateNo { get; set; }
    public DateTime? IssueDate { get; set; }
    public string? IssueBy { get; set; }
    public string? NntMobile { get; set; }
    public string? NntPhone { get; set; }
    public string? NntFax { get; set; }
    public string? ContactName { get; set; }
    public string? ContactPhone { get; set; }
    public string? Email { get; set; }
    public string? Website { get; set; }
    public string? AccNo { get; set; }
    public string? AccHolder { get; set; }
    public string? BankName { get; set; }
    public string? BizType { get; set; }
    public string? BizFieldCode { get; set; }
    public string? BizSizeCode { get; set; }
    public string? DlCode { get; set; }
    public string? MstTctnOut { get; set; }
    public string? MstTctnIn { get; set; }
    public string? TctStatus { get; set; }
    public string? PackageCode { get; set; }
    public string? CaNumber { get; set; }
    public string? CaOrg { get; set; }
    public string? CaEffDTimeUtcStart { get; set; }
    public string? CaEffDTimeUtcEnd { get; set; }
    public string? Remark { get; set; }
    public string? FlagActive { get; set; }
}

public class TempInvoiceUpdateInput
{
    public int? NntId { get; set; }
    public string? TInvoiceName { get; set; }
    public string? InvoiceType { get; set; }
    public string? FormNo { get; set; }
    public string? Symbol { get; set; }
    public string? InvoiceTGroupCode { get; set; }
    public string? BatchNo { get; set; }
    public int? StartInvoiceNo { get; set; }
    public int? EndInvoiceNo { get; set; }
    public string? FlagCqtCode { get; set; }
    public string? FlagStyleComma { get; set; }
    public string? FlagActive { get; set; }
    public string? Status { get; set; }
    public DateTime? EffDateStart { get; set; }
    public string? ReportbroJson { get; set; }
    public string? Mst { get; set; }
    public string? NntName { get; set; }
    public string? NntAddress { get; set; }
    public string? NntPhone { get; set; }
    public string? NntFax { get; set; }
    public string? NntEmail { get; set; }
    public string? NntWebsite { get; set; }
    public string? NntAccNo { get; set; }
    public string? NntBankName { get; set; }
    public string? Note { get; set; }
}

// ===== Wave 4 Input DTOs (Partial-safe với nullable decimal?/int?/bool?) =====
public class PackageOrderCreateInput
{
    public string? TaxCode { get; set; }
    public int? PackageId { get; set; }
    public string? PackageCode { get; set; }
    public string? PackageIds { get; set; }         // Chọn nhiều gói (ngăn cách ';') — Inos_LicOrderDetail
    public int Quantity { get; set; } = 1;
    public string? DiscountCode { get; set; }
    public decimal? DiscountAmount { get; set; }
    public decimal? VatRate { get; set; }           // Mặc định 0 theo canonical TotalAmount - TotalGiamGia = TotalAmountActual
    public string? PaymentMethod { get; set; }
    public bool PayImmediately { get; set; } = false;
    public string? InvoiceBuyerName { get; set; }
    public string? InvoiceBuyerTaxCode { get; set; }
    public string? InvoiceBuyerAddress { get; set; }
    public string? InvoiceBuyerEmail { get; set; }
    public string? Remark { get; set; }
}

public class DmsInvoiceFilter
{
    public string? TaxCode { get; set; }
    public string? InvoiceNo { get; set; }
    public string? BuyerName { get; set; }
    public int? Status { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
}

public class InvoiceTemplateConfigUpdateInput
{
    public string? SellerName { get; set; }
    public string? SellerAddress { get; set; }
    public string? SellerPhone { get; set; }
    public string? SellerBankAccount { get; set; }
    public string? TemplateName { get; set; }
    public string? InvoiceTemplate { get; set; }
    public string? InvoiceSeries { get; set; }
    public string? TemplateType { get; set; }
    public string? GroupCode { get; set; }
    public string? LogoPath { get; set; }
    public string? BackgroundFile { get; set; }
    public string? BannerColor { get; set; }
    public string? InvoiceTitleEn { get; set; }
    public string? XmlContent { get; set; }
    public string? FooterNote { get; set; }
    public bool? IsDefault { get; set; }
    public bool? IsActive { get; set; }
}

// ===== Wave 5 DTOs =====
public class VnPayReturnInput
{
    public string? VnpTxnRef { get; set; }
    public string? VnpResponseCode { get; set; }
    public string? VnpAmount { get; set; }
    public string? VnpBankCode { get; set; }
    public string? VnpBankTranNo { get; set; }
    public string? VnpCardType { get; set; }
    public string? VnpOrderInfo { get; set; }
    public string? VnpPayDate { get; set; }
    public string? VnpTmnCode { get; set; }
    public string? VnpTransactionNo { get; set; }
    public string? VnpSecureHashType { get; set; }
    public string? VnpSecureHash { get; set; }
}

public class GenNetworkStatusResult
{
    public string Status { get; set; } = "PENDING"; // PENDING / APPROVED
    public string? PaymentCode { get; set; }
    public int? NetworkRegistrationId { get; set; }
    public int? PackageOrderId { get; set; }
    public Guid? GeneratedOrgId { get; set; }
    public string? Mst { get; set; }
    public string? RedirectUrl { get; set; }
    public string? Detail { get; set; }
}

public class CustomerNntFilter
{
    public string? Mst { get; set; }
    public string? CustomerNntCode { get; set; }
    public string? CustomerMst { get; set; }
    public string? CustomerNntName { get; set; }
    public string? ContactName { get; set; }
    public string? CustomerNntPhone { get; set; }
    public string? GovId { get; set; }
    public string? FlagActive { get; set; }
    public int Page { get; set; } = 0;
    public int PageSize { get; set; } = 20;
}

public class CustomerNntUpdateInput
{
    public string? CustomerMst { get; set; }
    public string? NetworkId { get; set; }
    public string? AccCenterCode { get; set; }
    public string? CustomerNntName { get; set; }
    public string? CustomerNntType { get; set; }
    public string? CustomerNntAddress { get; set; }
    public string? CustomerNntEmail { get; set; }
    public string? CustomerNntPhone { get; set; }
    public string? CustomerNntFax { get; set; }
    public string? ContactName { get; set; }
    public string? ContactPhone { get; set; }
    public string? ContactEmail { get; set; }
    public string? CustomerNntDob { get; set; }
    public string? ProvinceCode { get; set; }
    public string? ProvinceName { get; set; }
    public string? DistrictCode { get; set; }
    public string? DistrictName { get; set; }
    public string? AccNo { get; set; }
    public string? BankName { get; set; }
    public string? GovIdType { get; set; }
    public string? GovId { get; set; }
    public string? Remark { get; set; }
    public string? FlagActive { get; set; }
}

public class InvoiceInputFilter
{
    public string? CustomerMst { get; set; }
    public string? Mst { get; set; }
    public string? NntFullName { get; set; }
    public string? FormNo { get; set; }
    public string? Sign { get; set; }
    public string? InvoiceNo { get; set; }
    public string? InvoiceCode { get; set; }
    public string? InvoiceStatus { get; set; }
    public DateTime? NgayHdFrom { get; set; }
    public DateTime? NgayHdTo { get; set; }
}

public class InvoiceInputUpdateInput
{
    public string? NntFullName { get; set; }
    public string? NntFullAddress { get; set; }
    public string? NntPhone { get; set; }
    public string? NntEmail { get; set; }
    public string? CustomerNntName { get; set; }
    public string? CustomerNntAddress { get; set; }
    public string? CustomerNntBuyerName { get; set; }
    public string? PaymentMethodCode { get; set; }
    public string? CurrencyCode { get; set; }
    public decimal? CurrencyRate { get; set; }
    public decimal? TotalValInvoice { get; set; }
    public decimal? TotalValVat { get; set; }
    public decimal? TotalValPmt { get; set; }
    public decimal? ValGoodsNotTaxable { get; set; }
    public decimal? ValGoodsNotChargeTax { get; set; }
    public decimal? ValGoodsVat5 { get; set; }
    public decimal? ValVat5 { get; set; }
    public decimal? ValGoodsVat8 { get; set; }
    public decimal? ValVat8 { get; set; }
    public decimal? ValGoodsVat10 { get; set; }
    public decimal? ValVat10 { get; set; }
    public string? InvoiceVerifyCqtCode { get; set; }
    public string? InvoiceStatus { get; set; }
    public string? EmailSend { get; set; }
    public string? Remark { get; set; }
}

// ===== Wave 6 DTOs =====
public class SaveHangHoaInput
{
    public bool FlagCktm { get; set; }
    public bool? FlagGiamTru20 { get; set; }
    public string? DeclareNo { get; set; }
    public string? DeclareDate { get; set; }
    public List<InvoiceDtl> Details { get; set; } = new();
}

public class InvoiceDtlPatchInput
{
    public string? InvoiceDtlType { get; set; }
    public string? ProductId { get; set; }
    public string? ProductName { get; set; }
    public string? InventoryCode { get; set; }
    public string? SpecCode { get; set; }
    public string? SpecName { get; set; }
    public string? UnitCode { get; set; }
    public string? UnitName { get; set; }
    public decimal? Qty { get; set; }
    public decimal? UnitPrice { get; set; }
    public decimal? DiscountRate { get; set; }
    public decimal? ValDiscount { get; set; }
    public decimal? ValInvoice { get; set; }
    public string? VatRateCode { get; set; }
    public decimal? VatRate { get; set; }
    public string? VatDesc { get; set; }
    public decimal? ValTax { get; set; }
    public string? InvoiceDcf1 { get; set; }
    public string? InvoiceDcf2 { get; set; }
    public string? InvoiceDcf3 { get; set; }
    public string? InvoiceDcf4 { get; set; }
    public string? InvoiceDcf5 { get; set; }
    public string? Remark { get; set; }
}

public class InvoiceTempGroupUpdateInput
{
    public string? NetworkId { get; set; }
    public string? Mst { get; set; }
    public string? VatType { get; set; }
    public string? TtType { get; set; }
    public string? InvoiceTGroupName { get; set; }
    public string? InvoiceTGroupBody { get; set; }
    public string? FilePathThumbnail { get; set; }
    public string? SpecPrdType { get; set; }
    public string? FlagActive { get; set; }
}

public class TempInvoiceFromTtTypeInput
{
    public int? NntId { get; set; }
    public string? Mst { get; set; }
    public string TtType { get; set; } = "TT78";
    public string? InvoiceNntTypeCode { get; set; }
    public string? Kttc { get; set; }
    public string? FormNo { get; set; }
    public string? Sign { get; set; }
    public string? InvoiceTGroupCode { get; set; }
    public string? TInvoiceCode { get; set; }
    public string? TInvoiceName { get; set; }
    public string? InvoiceType { get; set; }
    public string? FlagCqtCode { get; set; }
    public string? FlagStyleComma { get; set; }
    public int? StartInvoiceNo { get; set; }
    public int? EndInvoiceNo { get; set; }
}

public class FormInfoFullInput
{
    public string? Mst { get; set; }
    public string? NntFullName { get; set; }
    public string? ShortName { get; set; }
    public string? BusinessRegNo { get; set; }
    public string? PresentBy { get; set; }
    public string? NntPosition { get; set; }
    public string? PresentIdNo { get; set; }
    public string? PresentIdType { get; set; }
    public string? NntFax { get; set; }
    public string? NntAddress { get; set; }
    public string? ProvinceCode { get; set; }
    public string? DistrictCode { get; set; }
    public string? GovTaxId { get; set; }
    public string? NntMobile { get; set; }
    public string? NntPhone { get; set; }
    public string? BizType { get; set; }
    public string? BizFieldCode { get; set; }
    public string? BizSizeCode { get; set; }
    public string? ContactName { get; set; }
    public string? ContactPhone { get; set; }
    public string? ContactEmail { get; set; }
    public string? Website { get; set; }
}

public class DmsCheckCertResult
{
    public string Mst { get; set; } = "";
    public string? OrgId { get; set; }
    public string SerialNumber { get; set; } = "";
    public string Subject { get; set; } = "";
    public string? CaOrg { get; set; }
    public string? ValidFrom { get; set; }
    public string? ValidTo { get; set; }
}

public class DmsCreateInvoiceSignResult
{
    public int DmsInvoiceId { get; set; }
    public int InvoiceId { get; set; }
    public string InvoiceCode { get; set; } = "";
    public string OsDmsRefNo { get; set; } = "";
    public string InvoiceNo { get; set; } = "";
    public string MaTDiep { get; set; } = "";
    public string FileBase64 { get; set; } = "";
    public string FileType { get; set; } = "0";
    public string FlagInvoice { get; set; } = "1";
}

public class DmsSaveSignedDocInput
{
    public int? DmsInvoiceId { get; set; }
    public string? InvoiceCode { get; set; }
    public string? OsDmsRefNo { get; set; }
    public string? SerialNumberCa { get; set; }
    public string? FileBase64 { get; set; }
    public string? EmailSend { get; set; }
    public DateTime? SignedDate { get; set; }
    public bool SendTct { get; set; } = true;
}

public class DmsMultiSignItemInput
{
    public int? DmsInvoiceId { get; set; }
    public string? OsDmsRefNo { get; set; }
    public string? InvoiceCode { get; set; }
    public string? SignStatus { get; set; }
    public string? DetailErr { get; set; }
}

public class InvoiceRenderModel
{
    public Invoice Invoice { get; set; } = new();
    public Nnt? Seller { get; set; }
    public List<InvoiceDtl> PageDetails { get; set; } = new();
    public List<TranMessage> Messages { get; set; } = new();
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public int TotalPages { get; set; } = 1;
    public string AmountInWords { get; set; } = "";
    public string QrPayload { get; set; } = "";
    public string QrDataUri { get; set; } = "";

    // Tổng hợp 4 nhóm thuế suất chuẩn TT78/TT32 + 8% + KKKNT
    public decimal ValGoodsNotDeclareTax { get; set; }
    public decimal ValGoodsNotTaxable { get; set; }
    public decimal ValGoodsNotChargeTax { get; set; }
    public decimal ValGoodsVat5 { get; set; }
    public decimal ValVat5 { get; set; }
    public decimal ValGoodsVat8 { get; set; }
    public decimal ValVat8 { get; set; }
    public decimal ValGoodsVat10 { get; set; }
    public decimal ValVat10 { get; set; }
    public decimal TotalWithoutTax { get; set; }
    public decimal TotalTax { get; set; }
    public decimal TotalPayment { get; set; }
}

public class InvoiceSearchPagedResult
{
    public List<Invoice> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public int TotalPages { get; set; } = 1;
}

public class InvoicePartialUpdateInput
{
    public string? BuyerName { get; set; }
    public string? CustomerNntBuyerName { get; set; }
    public string? BuyerMst { get; set; }
    public string? BuyerAddress { get; set; }
    public string? CustomerNntPhone { get; set; }
    public string? CustomerNntEmail { get; set; }
    public string? EmailSend { get; set; }
    public string? CustomerNntAccNo { get; set; }
    public string? CustomerNntBankName { get; set; }
    public string? PaymentMethodCode { get; set; }
    public string? Remark { get; set; }
    public string? DeleteReason { get; set; }
    public string? FlagChange { get; set; }
    public string? InvoiceCf1 { get; set; }
    public string? InvoiceCf2 { get; set; }
    public string? InvoiceCf3 { get; set; }
    public string? InvoiceCf4 { get; set; }
    public string? InvoiceCf5 { get; set; }
    public string? InvoiceCf6 { get; set; }
    public string? InvoiceCf7 { get; set; }
    public string? InvoiceCf8 { get; set; }
    public string? InvoiceCf9 { get; set; }
    public string? InvoiceCf10 { get; set; }
    public string? TctRefNo { get; set; }
    public string? TctChapNhan { get; set; }
    public string? TctMaLoi { get; set; }
    public string? TctLyDo { get; set; }
    public string? TctCachXuLy { get; set; }
}

// ===== Wave 7 DTOs =====
public class MstProvinceUpdateInput
{
    public string? ProvinceName { get; set; }
    public string? FlagActive { get; set; }
}

public class MstDistrictUpdateInput
{
    public string? ProvinceCode { get; set; }
    public string? DistrictName { get; set; }
    public string? FlagActive { get; set; }
}

public class MstInvoiceTypeUpdateInput
{
    public string? NetworkId { get; set; }
    public string? InvoiceTypeName { get; set; }
    public string? Remark { get; set; }
    public string? FlagActive { get; set; }
    public string? TtType { get; set; }
}

public class PrdProductIdUpdateInput
{
    public string? NetworkProductIdCode { get; set; }
    public string? SpecCode { get; set; }
    public string? MsSpecName { get; set; }
    public string? PrdCustomFieldCode { get; set; }
    public DateTime? ProductionDate { get; set; }
    public string? LotNo { get; set; }
    public DateTime? BuyDate { get; set; }
    public string? SecretNo { get; set; }
    public DateTime? WarrantyStartDate { get; set; }
    public DateTime? WarrantyExpiredDate { get; set; }
    public int? WarrantyDuration { get; set; }
    public string? RefNo1 { get; set; }
    public string? RefBiz1 { get; set; }
    public string? RefNo2 { get; set; }
    public string? RefBiz2 { get; set; }
    public string? RefNo3 { get; set; }
    public string? RefBiz3 { get; set; }
    public string? Buyer { get; set; }
    public string? ProductIdStatus { get; set; }
    public string? CustomField1 { get; set; }
    public string? CustomField2 { get; set; }
    public string? CustomField3 { get; set; }
    public string? CustomField4 { get; set; }
    public string? CustomField5 { get; set; }
    public string? MspUnitCode { get; set; }
    public string? MspUnitName { get; set; }
    public string? MsCustomField1 { get; set; }
    public string? FlagActive { get; set; }
}

public class TempInvoiceMauHdDto
{
    public int Id { get; set; }
    public string TInvoiceCode { get; set; } = "";
    public string TInvoiceName { get; set; } = "";
    public string InvoiceType { get; set; } = "";
    public string FormNo { get; set; } = "";
    public string Symbol { get; set; } = "";
    public string InvoiceTGroupCode { get; set; } = "";
    public DateTime? EffDateStart { get; set; }
    public string VatType { get; set; } = "1VAT";
    public string SpecPrdType { get; set; } = "SPEC";
    public string Status { get; set; } = "ISSUED";
    public int QtyRemain { get; set; }
}

public class FormInfoSimpleInput
{
    public string? Mst { get; set; }
    public string? NntFullName { get; set; }
    public string? ShortName { get; set; }
    public string? NntAddress { get; set; }
    public string? ProvinceCode { get; set; }
    public string? DistrictCode { get; set; }
    public string? GovTaxId { get; set; }
    public string? ContactName { get; set; }
    public string? ContactPhone { get; set; }
    public string? ContactEmail { get; set; }
    public string? DlCode { get; set; }
}

public class Create1VatInvoiceInput
{
    public int? NntId { get; set; }
    public string? Mst { get; set; }
    public string? TInvoiceCode { get; set; }
    public string? FormNo { get; set; }
    public string? Symbol { get; set; }
    public string? BuyerName { get; set; }
    public string? BuyerMst { get; set; }
    public string? BuyerAddress { get; set; }
    public string? CustomerNntCode { get; set; }
    public string? CustomerNntBuyerName { get; set; }
    public string? CustomerNntEmail { get; set; }
    public string? CustomerNntPhone { get; set; }
    public string? CustomerNntAccNo { get; set; }
    public string? CustomerNntBankName { get; set; }
    public string? PaymentMethodCode { get; set; }
    public string? CurrencyCode { get; set; }
    public decimal CurrencyRate { get; set; } = 1m;
    public string VatRateCode { get; set; } = "VAT10";
    public bool FlagGiamTru20 { get; set; }
    public bool FlagCktm { get; set; }
    public string? DeclareNo { get; set; }
    public string? DeclareDate { get; set; }
    public string? Remark { get; set; }
    public bool IssueImmediately { get; set; }
    public List<InvoiceDtl> Details { get; set; } = new();
}

public class DashboardLicenseReport
{
    public List<InvoiceLicense> Licenses { get; set; } = new();
    public int TotalPurchased { get; set; }
    public int TotalIssued { get; set; }
    public int TotalUnissued { get; set; }
    public int TotalUsed { get; set; }
    public int TotalCancel { get; set; }
    public int TotalRemain { get; set; }
    public decimal DayRevenue { get; set; }
    public int DayCount { get; set; }
    public decimal MonthRevenue { get; set; }
    public int MonthCount { get; set; }
    public decimal QuarterRevenue { get; set; }
    public int QuarterCount { get; set; }
    public decimal YearRevenue { get; set; }
    public int YearCount { get; set; }
    public int TodayCreatedCount { get; set; }
    public int PendingSignCount { get; set; }
}

public class PrmPromotionUpdateInput
{
    public string? PrmCode { get; set; }
    public string? PrmMainType { get; set; }
    public string? PrmPrdType { get; set; }
    public string? PrmName { get; set; }
    public decimal? BudgetVal { get; set; }
    public string? FlagParallel { get; set; }
    public string? FlagMulti { get; set; }
    public string? PrmStatus { get; set; }
    public string? FlagShow { get; set; }
    public string? MprmptPrmPrmTypeName { get; set; }
    public string? Remark { get; set; }
    public string? FlagActive { get; set; }
}

public class PromotionApplyInput
{
    public string? PrmCodeSys { get; set; }
    public decimal OrderAmount { get; set; }
    public decimal Qty { get; set; } = 1m;
    public string? VoucherCode { get; set; }
}

public class PromotionApplyResult
{
    public string PrmCodeSys { get; set; } = "";
    public string PrmName { get; set; } = "";
    public string PrmPrdType { get; set; } = "";
    public decimal OrderAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal FinalAmount { get; set; }
    public decimal BonusQty { get; set; }
    public string? VoucherApplied { get; set; }
}

public record ExtInvoiceLine(string? Name, decimal? Quantity, decimal? UnitPrice, decimal? VatRate, decimal? Amount = null, decimal? VatAmount = null, decimal? Factor = null, string? UnitName = null);

public interface ITvanService
{
    Task<List<Nnt>> NntsAsync(string? q = null);
    Task<Nnt?> GetNntAsync(int id);
    Task<(bool ok, string msg, int id)> CreateNntAsync(Nnt n);
    Task<(bool ok, string msg, Nnt? nnt)> UpdateNntAdminAsync(int id, Nnt input, string? actor = null);
    Task<(bool ok, string msg, Nnt? nnt)> UpdateNntProfileAsync(int id, NntProfileInput input, bool requireFullFields = false, string? actor = null);
    Task<(bool ok, string msg, Nnt? nnt)> LockNntAsync(int id, bool locked, string? actor = null);
    Task<List<NntCks>> GetNntCksAsync(int nntId);
    Task<(bool ok, string msg, NntCks? cks)> AddNntCksAsync(int nntId, NntCks input);
    Task<(bool ok, string msg, NntCks? cks)> UpdateNntCksAsync(int nntId, int cksId, NntCks input);
    Task<(bool ok, string msg)> DeleteNntCksAsync(int nntId, int cksId);
    Task<(bool ok, string msg)> RegisterNntAsync(int id);
    Task<List<NetworkRegistration>> NetworksAsync(string? q = null);
    Task<NetworkRegistration?> GetNetworkAsync(int id);
    Task<(bool ok, string msg, NetworkRegistration? reg)> CreateNetworkAsync(Nnt nntInput, NetworkRegistration regInput, string? actor = null);
    Task<(bool ok, string msg, NetworkRegistration? reg)> CreateStandardRegistrationAsync(Nnt nntInput, NetworkRegistration regInput, string? password, string? confirmPassword, string? actor = null);
    Task<(bool ok, string msg, NetworkRegistration? reg)> CreateMasterRegistrationAsync(Nnt nntInput, NetworkRegistration regInput, string? password, string? confirmPassword, string? actor = null);
    Task<(bool ok, string msg, NetworkRegistration? reg)> UpdateMasterRegistrationAsync(int id, string? paymentMethod, string? orderStatus, string? contactName, string? contactPhone, string? remark);
    Task<(bool ok, string msg, NetworkRegistration? reg)> PayMasterOrderAsync(int id, string? paymentMethod = null);
    Task<(bool ok, string msg, NetworkRegistration? reg)> DeferMasterOrderAsync(int id);
    Task<List<Invoice>> InvoicesAsync(InvoiceStatus? status, int? nntId, string? sourceInvoiceCode = null, string? flagCktm = null, string? q = null);
    Task<List<Invoice>> InvoicesFilteredAsync(InvoiceFilter filter);
    Task<InvoiceSearchPagedResult> SearchInvoicesPagedAsync(InvoiceFilter filter);
    Task<Invoice?> GetInvoiceAsync(int id);
    Task<Invoice?> GetInvoiceByCodeAsync(string invoiceCode);
    Task<(bool ok, string msg, Invoice? inv)> UpdateInvoicePartialAsync(int id, InvoicePartialUpdateInput input, string? actor = null);
    Task<(bool ok, string msg, Invoice? inv)> MarkPrintConvertedAsync(int id, string? actor = null);
    string BuildInvoiceXml(Invoice inv);
    byte[] BuildInvoicePdfBytes(InvoiceRenderModel model, IReadOnlyDictionary<string, string>? labels = null);
    Task<(bool ok, string msg, int id)> CreateInvoiceAsync(Invoice inv);
    Task<(bool ok, string msg, Invoice? inv)> CreateInvoiceSsAsync(Invoice inv, List<InvoiceDtl>? details, bool isCktm, string? actor = null);
    Task<(bool ok, string msg, Invoice? inv)> CreateInvoiceCktmAsync(Invoice inv, List<InvoiceDtl>? details, string? actor = null);
    Task<(bool ok, string msg, Invoice? inv)> UpdateInvoiceCktmAsync(int id, Invoice input, List<InvoiceDtl>? details, string? actor = null);
    Task<(bool ok, string msg, Invoice? inv)> SignInvoiceAsync(int id, DateTime? signedDate, string? serialNumberCa, string? actor = null);
    Task<(bool ok, string msg, Invoice? inv)> ProvideInvoiceNoAsync(int id, string? actor = null);
    Task<(bool ok, string msg)> DeleteDraftInvoiceAsync(int id, string? actor = null);
    Task<(bool ok, string msg, Invoice? inv)> SetInvoiceLockAsync(int id, bool isLocked, string? actor = null);
    Task<(bool ok, string msg, Invoice? inv)> CopyAndCreateInvoiceAsync(int sourceId, Invoice? overrides, List<InvoiceDtl>? overrideDetails, bool isCktm, string? actor = null);
    Task<(bool ok, string msg, string? tctCode, string status, int id)> ExternalIssueAsync(string sellerMst, string? sellerName, string buyerName, string? buyerMst, string? buyerAddress, decimal amount, decimal? vatRate, string? docRef, List<ExtInvoiceLine>? lines = null);
    Task<(bool ok, string msg)> TransmitAsync(int invoiceId);
    Task<(bool ok, string msg)> CancelAsync(int invoiceId);
    Task<List<TranMessage>> MessagesAsync(int invoiceId);
    Task<Invoice?> LookupByCodeAsync(string tctCode);
    Task<List<TempInvoice>> TempInvoicesAsync(string? q = null);
    Task<TempInvoice?> GetTempInvoiceAsync(int id);
    Task<(bool ok, string msg, TempInvoice? temp)> CreateTempInvoiceAsync(TempInvoice input, string? actor = null);
    Task<(bool ok, string msg, TempInvoice? temp)> UpdateTempInvoiceAsync(int id, TempInvoiceUpdateInput input, string? actor = null);
    Task<(bool ok, string msg, TempInvoice? temp)> IssuedTempInvoiceAsync(int id, DateTime? effDateStart = null, string? actor = null);
    Task<(bool ok, string msg, TempInvoice? temp)> InActiveTempInvoiceAsync(int id, string flagActive = "0", string? actor = null);
    Task<(bool ok, string msg, TempInvoice? temp)> CancelTempInvoiceAsync(int id, string? cancelReason = null, string? actor = null);
    Task<string> BuildReportbroTemplateAsync(string? invoiceTGroupCode, int? nntId);
    // Wave 4
    Task<List<Org>> GetOrgsAsync();
    Task<(bool ok, string msg, NetworkRegistration? reg)> CreateNetworkNoCreateOrgAsync(Nnt nntInput, NetworkRegistration regInput, string? actor = null);
    Task<List<ServicePackage>> ServicePackagesAsync(bool activeOnly = false);
    Task<List<PackageOrder>> PackageOrdersAsync(string? taxCode = null, int? paymentStatus = null);
    Task<PackageOrder?> GetPackageOrderAsync(int id);
    Task<(bool ok, string msg, PackageOrder? order)> CreatePackageOrderAsync(PackageOrderCreateInput input, string? actor = null);
    Task<(bool ok, string msg, PackageOrder? order)> PayPackageOrderAsync(int orderId, string? paymentMethod = null, string? actor = null);
    Task<(bool ok, string msg, PackageOrder? order)> CancelPackageOrderAsync(int orderId, string? actor = null);
    Task<List<DmsInvoice>> DmsInvoicesAsync(DmsInvoiceFilter? filter = null);
    Task<DmsInvoice?> GetDmsInvoiceAsync(int id);
    Task<(bool ok, string msg, DmsInvoice? dms)> CreateDmsInvoiceAsync(DmsInvoice input, string? actor = null);
    Task<(bool ok, string msg, DmsInvoice? dms)> ApproveDmsInvoiceAsync(int id, string? actor = null);
    Task<(bool ok, string msg, DmsInvoice? dms)> RejectDmsInvoiceAsync(int id, string? reason, string? actor = null);
    Task<(bool ok, string msg, DmsInvoice? dms, Invoice? issued)> IssueDmsInvoiceAsync(int id, string? serialNumberCa = null, string? actor = null);
    Task<(int okCount, int failCount, List<string> messages)> BatchIssueDmsInvoicesAsync(List<int> ids, string? serialNumberCa = null, string? actor = null);
    Task<(bool ok, string msg)> DeleteDmsInvoiceAsync(int id, string? actor = null);
    Task<List<InvoiceTemplateConfig>> InvoiceTemplateConfigsAsync(string? invoiceTemplate = null, string? invoiceSeries = null, string? templateName = null, string? taxCode = null, string? groupCode = null);
    Task<InvoiceTemplateConfig?> GetInvoiceTemplateConfigAsync(int id);
    Task<(bool ok, string msg, InvoiceTemplateConfig? tpl)> CreateInvoiceTemplateConfigAsync(InvoiceTemplateConfig input, string? actor = null);
    Task<(bool ok, string msg, InvoiceTemplateConfig? tpl)> UpdateInvoiceTemplateConfigAsync(int id, InvoiceTemplateConfigUpdateInput input, string? actor = null);
    Task<(bool ok, string msg, InvoiceTemplateConfig? tpl)> ActivateInvoiceTemplateConfigAsync(int id, bool setDefault = true, string? actor = null);
    Task<(bool ok, string msg)> DeleteInvoiceTemplateConfigAsync(int id);
    Task<List<InvoiceInput>> InvoiceInputsAsync(InvoiceInputFilter? filter = null);
    Task<InvoiceInput?> GetInvoiceInputAsync(int id);
    Task<(bool ok, string msg, InvoiceInput? inv)> CreateInvoiceInputAsync(InvoiceInput input, string? actor = null);
    Task<(bool ok, string msg, InvoiceInput? inv)> UpdateInvoiceInputAsync(int id, InvoiceInputUpdateInput input, string? actor = null);
    Task<(bool ok, string msg, InvoiceInput? inv)> VerifyInvoiceInputAsync(int id, string status, string? verifyCode = null, string? actor = null);
    Task<(bool ok, string msg)> DeleteInvoiceInputAsync(int id);
    Task<List<RptInvoiceResultUsedRow>> GetInvoiceUsageReportAsync(string? mst = null, string? invoiceType = null, string? formNo = null, string? sign = null, DateTime? fromDate = null, DateTime? toDate = null);
    string BuildInvoiceUsageReportXml(List<RptInvoiceResultUsedRow> rows, string mst, string? sellerName, DateTime fromDate, DateTime toDate, string kieuKy = "Q", string kyKk = "1/2026");
    // Wave 5
    Task<(bool ok, string msg, PasswordResetRequest? req)> CreatePasswordResetAsync(string email, string? ipAddress = null);
    Task<List<PasswordResetRequest>> PasswordResetRequestsAsync(string? email = null);
    Task<(bool ok, string msg, PasswordResetRequest? req)> ResetPasswordAsync(string email, string code, string newPassword, string confirmPassword);
    Task<(bool ok, string msg, UserActivationLog? log)> ActivateNntByMstAsync(string mst, string? actor = null);
    Task<(bool ok, string msg, UserActivationLog? log)> ActivateAccountAsync(string uuid, string networkId, string? actor = null);
    Task<List<UserActivationLog>> UserActivationLogsAsync(string? mst = null);
    string ComputeVnPaySignature(VnPayReturnInput input);
    Task<(bool ok, string msg, PaymentOrderVnp? tx)> ProcessVnPayReturnAsync(VnPayReturnInput input, string? actor = null);
    Task<List<PaymentOrderVnp>> PaymentOrderVnpsAsync(string? txnRef = null);
    Task<(bool ok, string msg, GenNetworkStatusResult? result)> CheckOrderStatusAndGenNetworkAsync(string? paymentCode = null, int? orderId = null, string? mst = null, string? actor = null);
    string BuildMau1VatXmlPreview(string mst, string? sellerName);
    Task<List<CustomerNnt>> CustomerNntsAsync(CustomerNntFilter? filter = null);
    Task<CustomerNnt?> GetCustomerNntAsync(int id);
    Task<(bool ok, string msg, CustomerNnt? cus)> CreateCustomerNntAsync(CustomerNnt input, string? actor = null);
    Task<(bool ok, string msg, CustomerNnt? cus)> UpdateCustomerNntAsync(int id, CustomerNntUpdateInput input, string? actor = null);
    Task<(bool ok, string msg)> DeleteCustomerNntAsync(int id);
    // Wave 6 (12 màn)
    Task<(bool ok, string msg, Invoice? inv)> AssignCustomerToInvoiceAsync(int invoiceId, int customerId, string? actor = null);
    Task<(bool ok, string msg, Invoice? inv)> SaveInvoiceDetailsTableAsync(int invoiceId, SaveHangHoaInput input, string? actor = null);
    Task<(bool ok, string msg, InvoiceDtl? dtl)> UpdateInvoiceDetailPartialAsync(int dtlId, InvoiceDtlPatchInput patch, string? actor = null);
    Task<(bool ok, string msg)> DeleteInvoiceDetailAsync(int dtlId);
    Task<List<TempInvoice>> TempInvoicesByTypeAsync(string? invoiceType = null, string? status = null, string? mst = null);
    Task<List<InvoiceImportRow>> InvoiceImportRowsAsync(string? batchCode = null, string? invoiceStatus = null, string? invoiceCode = null);
    Task<(bool ok, string msg, List<InvoiceImportRow> rows)> ImportExcelRowsAsync(List<InvoiceImportRow> rows, string? batchCode = null, string? fileName = null, string? actor = null);
    Task<(int okCount, int failCount, List<string> messages, List<InvoiceImportRow> rows)> SaveImportedInvoicesAsync(List<int>? rowIds, bool allocateNoAndIssue, string? actor = null);
    Task<List<InvoiceTempGroup>> InvoiceTempGroupsAsync(string? vatType = null, string? ttType = null, string? flagActive = null, string? q = null);
    Task<InvoiceTempGroup?> GetInvoiceTempGroupAsync(int id);
    Task<(bool ok, string msg, InvoiceTempGroup? grp)> CreateInvoiceTempGroupAsync(InvoiceTempGroup input);
    Task<(bool ok, string msg, InvoiceTempGroup? grp)> UpdateInvoiceTempGroupAsync(int id, InvoiceTempGroupUpdateInput input);
    Task<List<MstInvoiceNntType>> MstInvoiceNntTypesAsync(string? ttType = null);
    Task<(bool ok, string msg, TempInvoice? temp)> CreateTempInvoiceFromTtTypeAsync(TempInvoiceFromTtTypeInput input, string? actor = null);
    Task<(bool ok, string msg, Nnt? nnt)> SaveFormInfoFullAsync(int? nntId, FormInfoFullInput input, string? actor = null);
    Task<InvoiceRenderModel?> GetInvoiceRenderAsync(int? id = null, string? invoiceCode = null, int pageSize = 10, int page = 1);
    Task<(bool ok, string msg, DmsCheckCertResult? cert)> DmsCheckCertificateInfoAsync(string mst, string? orgId = null);
    Task<(bool ok, string msg, DmsCreateInvoiceSignResult? res)> DmsCreateInvoiceForSignAsync(int dmsInvoiceId, string? serialNumberCa = null, string? actor = null);
    Task<(bool ok, string msg, DmsSignLog? log)> DmsSaveSignedDocumentAndSendMailAsync(DmsSaveSignedDocInput input, string? actor = null);
    Task<(bool ok, string msg, List<DmsSignLog> logs)> DmsUpdateMultiSignStatusAsync(List<DmsMultiSignItemInput> items, string? multiSignCode = null, string? actor = null);
    Task<List<DmsSignLog>> DmsSignLogsAsync(string? osDmsRefNo = null, string? invoiceCode = null);
    // Wave 7 (12 màn)
    Task<List<MstProvince>> ProvincesAsync(string? q = null, bool activeOnly = true);
    Task<MstProvince?> GetProvinceAsync(int id);
    Task<(bool ok, string msg, MstProvince? item)> CreateProvinceAsync(MstProvince input, string? actor = null);
    Task<(bool ok, string msg, MstProvince? item)> UpdateProvinceAsync(int id, MstProvinceUpdateInput input, string? actor = null);
    Task<List<MstDistrict>> DistrictsAsync(string? provinceCode, string? q = null, bool activeOnly = true);
    Task<MstDistrict?> GetDistrictAsync(int id);
    Task<(bool ok, string msg, MstDistrict? item)> CreateDistrictAsync(MstDistrict input, string? actor = null);
    Task<(bool ok, string msg, MstDistrict? item)> UpdateDistrictAsync(int id, MstDistrictUpdateInput input, string? actor = null);
    Task<List<MstInvoiceType>> InvoiceTypesAsync(string? ttType, bool activeOnly = true);
    Task<List<MstInvoiceType>> AllInvoiceTypesAsync(string? ttType = null, string? q = null);
    Task<MstInvoiceType?> GetInvoiceTypeAsync(int id);
    Task<(bool ok, string msg, MstInvoiceType? item)> CreateInvoiceTypeAsync(MstInvoiceType input, string? actor = null);
    Task<(bool ok, string msg, MstInvoiceType? item)> UpdateInvoiceTypeAsync(int id, MstInvoiceTypeUpdateInput input, string? actor = null);
    Task<List<TempInvoiceMauHdDto>> LoadMauHdAsync(string? invoiceType, string? tInvoiceCode = null, string? mst = null);
    Task<List<Invoice>> LoadInvoicesByTempCodeAsync(string? tInvoiceCode, string? networkId = null);
    Task<List<PrdProductId>> ProductIdsAsync(string? specCode = null, string? q = null, bool activeOnly = true);
    Task<PrdProductId?> GetProductIdAsync(int id);
    Task<(bool ok, string msg, PrdProductId? item)> CreateProductIdAsync(PrdProductId input, string? actor = null);
    Task<(bool ok, string msg, PrdProductId? item)> UpdateProductIdAsync(int id, PrdProductIdUpdateInput input, string? actor = null);
    Task<(bool ok, string msg, Invoice? inv)> Create1VatInvoiceAsync(Create1VatInvoiceInput input, string? actor = null);
    Task<(bool ok, string msg, NetworkRegistration? reg)> CreateOldRegistrationAsync(Nnt nntInput, NetworkRegistration regInput, string? password, string? confirmPassword, string? actor = null);
    Task<(bool ok, string msg, Nnt? nnt)> SaveFormInfoSimpleAsync(int? nntId, FormInfoSimpleInput input, string? actor = null);
    string GenerateQrSvgDataUri(string payload);
    bool VerifyXmlXAdesSignature(string signedXml);
    Task<List<TvanTransmissionQueueItem>> GetHiloQueueAsync(string? status = null, string? responseCode = null);
    Task<(bool ok, string msg, TvanTransmissionQueueItem? item)> PushToHiloQueueAsync(int invoiceId, string messageType = "200", string? hiloEndpoint = null, string? simulateCode = null, string? actor = null);
    Task<(bool ok, string msg, TvanTransmissionQueueItem? item)> RetryHiloQueueItemAsync(int queueId, string? actor = null);
    Task<(int retried, int accepted, int failed, List<TvanTransmissionQueueItem> items)> RetryAllHiloQueueAsync(string? actor = null);
    Task<DashboardLicenseReport> GetDashboardLicenseAsync(string? mst = null, string? networkId = null, string? parentId = null);
    Task<(bool ok, string msg, InvoiceLicense? lic)> IncreaseLicenseQtyAsync(string mst, int addQty, string? actor = null);
    Task<List<PrmPromotion>> PromotionsAsync(string? prmCode = null, string? prmMainType = null, string? prmPrdType = null, bool activeOnly = true);
    Task<PrmPromotion?> GetPromotionAsync(int id);
    Task<(bool ok, string msg, PrmPromotion? prm)> CreatePromotionAsync(PrmPromotion input);
    Task<(bool ok, string msg, PrmPromotion? prm)> UpdatePromotionAsync(int id, PrmPromotionUpdateInput input);
    Task<(bool ok, string msg, PromotionApplyResult? res)> ApplyPromotionAsync(PromotionApplyInput input);
    Task<TvanDash> DashboardAsync();
}

public class TvanService(AppDbContext db) : ITvanService
{
    private static readonly Random _rng = new();
    private static readonly Regex _emailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    public Task<List<Nnt>> NntsAsync(string? q = null)
    {
        var query = db.Nnts.AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{q.Trim()}%";
            query = query.Where(n =>
                EF.Functions.Like(n.Mst, pat) ||
                EF.Functions.Like(n.Name, pat) ||
                (n.ShortName != null && EF.Functions.Like(n.ShortName, pat)) ||
                (n.DlCode != null && EF.Functions.Like(n.DlCode, pat)) ||
                (n.ContactName != null && EF.Functions.Like(n.ContactName, pat)));
        }
        return query.OrderBy(n => n.Name).AsNoTracking().ToListAsync();
    }

    public Task<Nnt?> GetNntAsync(int id) => db.Nnts.FirstOrDefaultAsync(n => n.Id == id);

    public async Task<(bool ok, string msg, int id)> CreateNntAsync(Nnt n)
    {
        if (string.IsNullOrWhiteSpace(n.Name)) return (false, "Cần tên NNT.", 0);
        if (string.IsNullOrWhiteSpace(n.Mst)) return (false, "Cần mã số thuế.", 0);
        n.Mst = n.Mst.Trim();
        n.Name = n.Name.Trim();
        if (string.IsNullOrWhiteSpace(n.FlagActive)) n.FlagActive = "1";
        if (n.QtyLicense <= 0) n.QtyLicense = 1;
        if (await db.Nnts.AnyAsync(x => x.Mst == n.Mst)) return (false, "MST đã tồn tại.", 0);
        db.Nnts.Add(n); await db.SaveChangesAsync();
        return (true, "Đã thêm NNT.", n.Id);
    }

    // Port 1:1 UpdateidnAdmin.cshtml — Mst_NNT + Biz LIVE WAS_Mst_NNT_Update_New20250527 (Master.cs:26055-26135)
    public async Task<(bool ok, string msg, Nnt? nnt)> UpdateNntAdminAsync(int id, Nnt input, string? actor = null)
    {
        var n = await db.Nnts.FirstOrDefaultAsync(x => x.Id == id);
        if (n == null) return (false, "Không tìm thấy đơn vị thành viên (NNT).", null);

        if (string.IsNullOrWhiteSpace(input.Name)) return (false, "Mst_NNT_Update_InvalidNNTFullName: Tên doanh nghiệp không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.Address)) return (false, "Mst_NNT_Update_InvalidNNTAddress: Địa chỉ không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.PresentBy)) return (false, "Mst_NNT_Update_InvalidPresentBy: Người đại diện không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.NntPosition)) return (false, "Mst_NNT_Update_InvalidNNTPosition: Chức vụ không được trống!", null);

        // 3 guard LIVE từ WAS_Mst_NNT_Update_New20250527 (Master.cs:26100-26135)
        if (input.DateOfBirth.HasValue && input.DateOfBirth.Value > DateTime.Now)
            return (false, "Mst_NNT_Update_InvalidDateOfBirth: Ngày sinh không được lớn hơn ngày hiện tại!", null);
        var gender = (input.Gender ?? "").Trim();
        if (string.IsNullOrEmpty(gender))
            return (false, "Mst_NNT_Update_GenderIsEmpty: Giới tính không được trống!", null);
        if (gender != "0" && gender != "1")
            return (false, "Mst_NNT_Update_InvalidGender: Giới tính phải là 0 (Nữ) hoặc 1 (Nam)!", null);

        if (string.IsNullOrWhiteSpace(input.ProvinceCode)) return (false, "Tỉnh/Thành phố không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.DistrictCode)) return (false, "Xã/Phường không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.GovTaxId)) return (false, "Cơ quan thuế quản lý không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.ContactName)) return (false, "Người liên hệ không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.ContactPhone)) return (false, "Điện thoại liên hệ không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.Email)) return (false, "Email liên hệ không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.DlCode)) return (false, "Mã đại lý không được trống!", null);

        if (!string.IsNullOrWhiteSpace(input.RegisterStatus) && !NntRegisterStatuses.All.Contains(input.RegisterStatus.Trim()))
            return (false, "Trạng thái đăng ký không hợp lệ (PENDING/APPROVE/CANCEL).", null);

        n.Name = input.Name.Trim();
        n.ShortName = NullIfBlank(input.ShortName) ?? n.ShortName;
        n.MstParent = NullIfBlank(input.MstParent);
        n.BusinessRegNo = NullIfBlank(input.BusinessRegNo);
        n.PresentBy = input.PresentBy.Trim();
        n.NntPosition = input.NntPosition.Trim();
        n.PresentIdNo = NullIfBlank(input.PresentIdNo);
        n.PresentIdType = NullIfBlank(input.PresentIdType);
        n.DateOfBirth = input.DateOfBirth;
        n.Gender = gender;
        n.Address = input.Address.Trim();
        n.ProvinceCode = input.ProvinceCode.Trim();
        n.DistrictCode = input.DistrictCode.Trim();
        n.GovTaxId = input.GovTaxId.Trim();
        n.NntMobile = NullIfBlank(input.NntMobile);
        n.NntPhone = NullIfBlank(input.NntPhone);
        n.NntFax = NullIfBlank(input.NntFax);
        n.RegisterStatus = NullIfBlank(input.RegisterStatus)?.ToUpperInvariant() ?? n.RegisterStatus;
        n.TctStatus = NullIfBlank(input.TctStatus) ?? n.TctStatus;
        n.Remark = NullIfBlank(input.Remark);
        n.AccNo = NullIfBlank(input.AccNo);
        n.AccHolder = NullIfBlank(input.AccHolder);
        n.BankName = NullIfBlank(input.BankName);
        n.CaNumber = NullIfBlank(input.CaNumber);
        n.CaOrg = NullIfBlank(input.CaOrg);
        n.CaEffDTimeUtcStart = NullIfBlank(input.CaEffDTimeUtcStart);
        n.CaEffDTimeUtcEnd = NullIfBlank(input.CaEffDTimeUtcEnd);
        n.ContactName = input.ContactName.Trim();
        n.ContactPhone = input.ContactPhone.Trim();
        n.Email = input.Email.Trim();
        n.Website = NullIfBlank(input.Website);
        n.BizType = NullIfBlank(input.BizType);
        n.BizFieldCode = NullIfBlank(input.BizFieldCode);
        n.BizSizeCode = NullIfBlank(input.BizSizeCode);
        n.DlCode = input.DlCode.Trim();
        n.PackageCode = NullIfBlank(input.PackageCode) ?? n.PackageCode;
        n.NntType = NullIfBlank(input.NntType) ?? n.NntType;
        if (input.QtyLicense > 0) n.QtyLicense = input.QtyLicense;
        if (!string.IsNullOrWhiteSpace(input.FlagActive)) n.FlagActive = input.FlagActive == "0" ? "0" : "1";
        n.LogLuDTimeUtc = DateTime.UtcNow;
        n.LogLuBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim();

        await db.SaveChangesAsync();
        return (true, "Đã cập nhật đơn vị thành viên (Mst_NNT).", n);
    }

    // Đăng ký NNT với cơ quan thuế (thông điệp 100/102). TCT giả lập: MST 10 hoặc 13 số → duyệt.
    public async Task<(bool ok, string msg)> RegisterNntAsync(int id)
    {
        var n = await db.Nnts.FirstOrDefaultAsync(x => x.Id == id);
        if (n == null) return (false, "Không tìm thấy NNT.");
        if (n.RegStatus == RegStatus.Registered) return (false, "NNT đã đăng ký.");
        n.RegStatus = RegStatus.Pending;
        db.Messages.Add(new TranMessage { NntId = n.Id, Type = MsgType.RegisterNnt, Dir = MsgDir.Out, Code = "102", Text = $"Đăng ký sử dụng HĐĐT — MST {n.Mst}" });

        var digits = new string(n.Mst.Where(char.IsDigit).ToArray());
        if (digits.Length is 10 or 13 or 14)
        {
            n.RegStatus = RegStatus.Registered;
            n.RegisteredAt = DateTime.UtcNow;
            n.RegisterStatus = NntRegisterStatuses.Approve;
            n.TctStatus = "1";
            db.Messages.Add(new TranMessage { NntId = n.Id, Type = MsgType.RegisterNnt, Dir = MsgDir.In, Code = "202", Text = "TCT chấp nhận đăng ký" });
            await db.SaveChangesAsync();
            return (true, "Đăng ký thành công — NNT đã được cơ quan thuế chấp nhận.");
        }
        n.RegStatus = RegStatus.Rejected;
        n.RegisterStatus = NntRegisterStatuses.Cancel;
        db.Messages.Add(new TranMessage { NntId = n.Id, Type = MsgType.RegisterNnt, Dir = MsgDir.In, Code = "204", Text = "TCT từ chối — MST không hợp lệ (cần 10/13 số)" });
        await db.SaveChangesAsync();
        return (false, "TCT từ chối đăng ký: MST không hợp lệ.");
    }

    // Port 1:1 CreateNetwork.cshtml — RegisterController.CreateNetwork (đủ 12 guard Step 2 + PackageIds + DLCode)
    public Task<List<NetworkRegistration>> NetworksAsync(string? q = null)
    {
        var query = db.NetworkRegistrations.Include(r => r.Nnt).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{q.Trim()}%";
            query = query.Where(r =>
                EF.Functions.Like(r.Mst, pat) ||
                EF.Functions.Like(r.OrgName, pat) ||
                EF.Functions.Like(r.PaymentCode, pat) ||
                (r.ShortName != null && EF.Functions.Like(r.ShortName, pat)) ||
                (r.DlCode != null && EF.Functions.Like(r.DlCode, pat)));
        }
        return query.OrderByDescending(r => r.Id).AsNoTracking().ToListAsync();
    }

    public Task<NetworkRegistration?> GetNetworkAsync(int id)
        => db.NetworkRegistrations.Include(r => r.Nnt).FirstOrDefaultAsync(r => r.Id == id);

    public async Task<(bool ok, string msg, NetworkRegistration? reg)> CreateNetworkAsync(Nnt nntInput, NetworkRegistration regInput, string? actor = null)
    {
        // Guard Step 1 (CreateNetwork.cshtml:1374-1390): bắt buộc PackageIds & DLCode (không tự default khi client truyền rỗng)
        var packageIds = NullIfBlank(regInput.PackageIds);
        if (string.IsNullOrWhiteSpace(packageIds))
            return (false, "Vui lòng chọn ít nhất 1 gói dịch vụ (PackageIds không được trống)!", null);
        var dlCode = NullIfBlank(nntInput.DlCode) ?? NullIfBlank(regInput.DlCode);
        if (string.IsNullOrWhiteSpace(dlCode))
            return (false, "Mã đại lý (DLCode) không được trống!", null);

        // Guard Step 2 (CreateNetwork.cshtml:1395-1447): đủ 12 trường bắt buộc + checksum MST + regex email
        var (mstOk, mstErr) = ValidateMstChecksum(nntInput.Mst);
        if (!mstOk) return (false, mstErr, null);
        var mst = nntInput.Mst!.Trim();
        if (string.IsNullOrWhiteSpace(nntInput.Name)) return (false, "Tên doanh nghiệp (NNTFullName) không được trống!", null);
        var shortName = NullIfBlank(nntInput.ShortName) ?? NullIfBlank(regInput.ShortName);
        if (string.IsNullOrWhiteSpace(shortName)) return (false, "Tên viết tắt (ShortName) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.PresentBy)) return (false, "Người đại diện pháp luật (PresentBy) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.NntPosition)) return (false, "Chức vụ (NNTPosition) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.Address)) return (false, "Địa chỉ (NNTAddress) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.ProvinceCode)) return (false, "Tỉnh/Thành phố (ProvinceCode) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.DistrictCode)) return (false, "Xã/Phường/Quận (DistrictCode) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.GovTaxId)) return (false, "Cơ quan thuế quản lý (GovTaxID) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.ContactName)) return (false, "Người liên hệ (ContactName) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.ContactPhone)) return (false, "Điện thoại liên hệ (ContactPhone) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.Email)) return (false, "Email liên hệ (ContactEmail) không được trống!", null);
        if (!_emailRegex.IsMatch(nntInput.Email.Trim())) return (false, "Email liên hệ không đúng định dạng!", null);

        if (await db.Nnts.AnyAsync(x => x.Mst == mst)) return (false, $"MST {mst} đã tồn tại trên hệ thống.", null);

        var qtyLic = regInput.QtyLicense > 0 ? regInput.QtyLicense : (nntInput.QtyLicense > 0 ? nntInput.QtyLicense : 1);

        var newOrg = new Org
        {
            Name = nntInput.Name.Trim(),
            ShortName = shortName,
            ApiKey = "tvan_" + Guid.NewGuid().ToString("N")
        };
        db.Orgs.Add(newOrg);

        var nnt = new Nnt
        {
            Mst = mst,
            Name = nntInput.Name.Trim(),
            ShortName = shortName,
            MstParent = NullIfBlank(nntInput.MstParent) ?? "0100000001",
            BusinessRegNo = NullIfBlank(nntInput.BusinessRegNo),
            PresentBy = nntInput.PresentBy.Trim(),
            NntPosition = nntInput.NntPosition.Trim(),
            PresentIdNo = NullIfBlank(nntInput.PresentIdNo),
            PresentIdType = NullIfBlank(nntInput.PresentIdType),
            DateOfBirth = nntInput.DateOfBirth,
            Gender = NullIfBlank(nntInput.Gender),
            Address = nntInput.Address.Trim(),
            ProvinceCode = nntInput.ProvinceCode.Trim(),
            DistrictCode = nntInput.DistrictCode.Trim(),
            GovTaxId = nntInput.GovTaxId.Trim(),
            NntMobile = NullIfBlank(nntInput.NntMobile),
            NntPhone = NullIfBlank(nntInput.NntPhone),
            NntFax = NullIfBlank(nntInput.NntFax),
            BizType = NullIfBlank(nntInput.BizType),
            BizFieldCode = NullIfBlank(nntInput.BizFieldCode),
            BizSizeCode = NullIfBlank(nntInput.BizSizeCode),
            DlCode = dlCode,
            QtyLicense = qtyLic,
            ContactName = nntInput.ContactName.Trim(),
            ContactPhone = nntInput.ContactPhone.Trim(),
            Email = nntInput.Email.Trim(),
            Website = NullIfBlank(nntInput.Website),
            AccNo = NullIfBlank(nntInput.AccNo),
            AccHolder = NullIfBlank(nntInput.AccHolder),
            BankName = NullIfBlank(nntInput.BankName),
            CaNumber = NullIfBlank(nntInput.CaNumber),
            CaOrg = NullIfBlank(nntInput.CaOrg),
            CaEffDTimeUtcStart = NullIfBlank(nntInput.CaEffDTimeUtcStart),
            CaEffDTimeUtcEnd = NullIfBlank(nntInput.CaEffDTimeUtcEnd),
            NntType = NullIfBlank(nntInput.NntType) ?? "DN",
            PackageCode = packageIds,
            TctStatus = "1",
            RegisterStatus = NntRegisterStatuses.Pending,
            FlagActive = "1",
            RegStatus = RegStatus.Pending,
            LogLuDTimeUtc = DateTime.UtcNow,
            LogLuBy = string.IsNullOrWhiteSpace(actor) ? "register" : actor.Trim()
        };
        db.Nnts.Add(nnt);
        await db.SaveChangesAsync();

        // Luôn tính TotalAmountActual trên server (không tin client TotalAmountActual)
        var totalAmt = regInput.TotalAmount < 0 ? 0m : regInput.TotalAmount;
        var discountAmt = regInput.DiscountAmount < 0 ? 0m : regInput.DiscountAmount;
        var actualAmt = Math.Max(0m, totalAmt - discountAmt);
        var payCode = string.IsNullOrWhiteSpace(regInput.PaymentCode)
            ? $"ORD{DateTime.UtcNow:yyyyMMddHHmmss}{_rng.Next(100, 999)}"
            : regInput.PaymentCode.Trim();

        var reg = new NetworkRegistration
        {
            NntId = nnt.Id,
            CreatedOrgId = newOrg.Id,
            Mst = nnt.Mst,
            OrgName = nnt.Name,
            ShortName = shortName,
            DlCode = dlCode,
            SolutionCode = "HDDT",
            PackageIds = packageIds,
            QtyLicense = qtyLic,
            DiscountCode = NullIfBlank(regInput.DiscountCode),
            DiscountAmount = discountAmt,
            TotalAmount = totalAmt,
            TotalAmountActual = actualAmt,
            PaymentCode = payCode,
            OrderStatus = string.IsNullOrWhiteSpace(regInput.OrderStatus) ? "PENDING" : regInput.OrderStatus.Trim().ToUpperInvariant(),
            Remark = NullIfBlank(regInput.Remark) ?? $"Đăng ký mạng lưới HĐĐT — MST {nnt.Mst}"
        };
        db.NetworkRegistrations.Add(reg);
        db.Messages.Add(new TranMessage
        {
            NntId = nnt.Id,
            Type = MsgType.RegisterNnt,
            Dir = MsgDir.Out,
            Code = "100",
            Text = $"CreateNetwork MST {nnt.Mst} — Mã đơn hàng {payCode}, Solution HDDT"
        });
        await db.SaveChangesAsync();
        reg.Nnt = nnt;
        return (true, $"Đã đăng ký mạng lưới thành công. Mã thanh toán: {payCode}", reg);
    }

    public Task<List<Invoice>> InvoicesAsync(InvoiceStatus? status, int? nntId, string? sourceInvoiceCode = null, string? flagCktm = null, string? q = null)
        => InvoicesFilteredAsync(new InvoiceFilter
        {
            Status = status,
            NntId = nntId,
            SourceInvoiceCode = sourceInvoiceCode,
            FlagCktm = flagCktm,
            Q = q
        });

    // Port 1:1 Invoice_Invoice/Index.cshtml + Invoice_InvoiceController.strWhereClause_Invoice_Invoice_Mng
    public Task<List<Invoice>> InvoicesFilteredAsync(InvoiceFilter f)
    {
        var query = db.Invoices.Include(i => i.Nnt).Include(i => i.Details).AsQueryable();

        var resolvedStatus = f.Status;
        if (!resolvedStatus.HasValue && !string.IsNullOrWhiteSpace(f.InvoiceStatusText))
        {
            resolvedStatus = f.InvoiceStatusText.Trim().ToUpperInvariant() switch
            {
                "PENDING" or "DRAFT" => InvoiceStatus.Draft,
                "APPROVED" or "SENT" => InvoiceStatus.Sent,
                "ISSUED" or "ACCEPTED" => InvoiceStatus.Accepted,
                "REJECTED" => InvoiceStatus.Rejected,
                "CANCELED" or "CANCELLED" or "DELETED" => InvoiceStatus.Cancelled,
                _ => null
            };
        }

        if (resolvedStatus.HasValue) query = query.Where(i => i.Status == resolvedStatus.Value);
        if (f.IsProvide == true) query = query.Where(i => i.Status == InvoiceStatus.Draft && (i.No == null || i.No == ""));
        if (f.IsSign == true) query = query.Where(i => i.Status == InvoiceStatus.Draft && i.No != null && i.No != "");
        if (f.NntId.HasValue) query = query.Where(i => i.NntId == f.NntId.Value);
        if (!string.IsNullOrWhiteSpace(f.Mst))
        {
            var mstExact = f.Mst.Trim();
            query = query.Where(i => i.Nnt != null && i.Nnt.Mst == mstExact);
        }
        if (f.FromDate.HasValue)
        {
            var dt = f.FromDate.Value.Date;
            query = query.Where(i => i.CreatedAt >= dt);
        }
        if (f.ToDate.HasValue)
        {
            var dt = f.ToDate.Value.Date.AddDays(1);
            query = query.Where(i => i.CreatedAt < dt);
        }
        if (f.NgayHdFrom.HasValue)
        {
            var dt = f.NgayHdFrom.Value.Date;
            query = query.Where(i => i.IssuedDate >= dt);
        }
        if (f.NgayHdTo.HasValue)
        {
            var dt = f.NgayHdTo.Value.Date.AddDays(1);
            query = query.Where(i => i.IssuedDate < dt);
        }
        if (!string.IsNullOrWhiteSpace(f.FormNo))
        {
            var formExact = f.FormNo.Trim();
            query = query.Where(i => i.FormNo == formExact);
        }
        if (!string.IsNullOrWhiteSpace(f.Sign))
        {
            var signExact = f.Sign.Trim();
            query = query.Where(i => i.Symbol == signExact);
        }
        if (!string.IsNullOrWhiteSpace(f.InvoiceNo))
        {
            var noExact = f.InvoiceNo.Trim();
            query = query.Where(i => i.No == noExact);
        }
        if (!string.IsNullOrWhiteSpace(f.CustomerNntName))
        {
            var pat = $"%{f.CustomerNntName.Trim()}%";
            query = query.Where(i => EF.Functions.Like(i.BuyerName, pat));
        }
        if (!string.IsNullOrWhiteSpace(f.CustomerMst))
        {
            var cmstExact = f.CustomerMst.Trim();
            query = query.Where(i => i.BuyerMst == cmstExact);
        }
        if (!string.IsNullOrWhiteSpace(f.CustomerNntBuyerName))
        {
            var pat = $"%{f.CustomerNntBuyerName.Trim()}%";
            query = query.Where(i => i.CustomerNntBuyerName != null && EF.Functions.Like(i.CustomerNntBuyerName, pat));
        }
        if (!string.IsNullOrWhiteSpace(f.GovId))
        {
            var govExact = f.GovId.Trim();
            query = query.Where(i => i.GovId == govExact);
        }
        if (!string.IsNullOrWhiteSpace(f.SourceInvoiceCode))
        {
            var src = f.SourceInvoiceCode.Trim().ToUpperInvariant();
            query = query.Where(i => i.SourceInvoiceCode == src);
        }
        if (!string.IsNullOrWhiteSpace(f.InvoiceAdjType))
        {
            var adj = f.InvoiceAdjType.Trim().ToUpperInvariant();
            query = query.Where(i => i.InvoiceAdjType == adj);
        }
        if (!string.IsNullOrWhiteSpace(f.InvoiceCode))
        {
            var codeExact = f.InvoiceCode.Trim();
            query = query.Where(i => i.InvoiceCode == codeExact);
        }
        if (!string.IsNullOrWhiteSpace(f.TctCode))
        {
            var tctExact = f.TctCode.Trim();
            query = query.Where(i => i.TctCode == tctExact);
        }
        if (!string.IsNullOrWhiteSpace(f.TInvoiceCode))
        {
            var tCodeExact = f.TInvoiceCode.Trim();
            query = query.Where(i => i.TInvoiceCode == tCodeExact);
        }
        if (!string.IsNullOrWhiteSpace(f.FlagCktm))
        {
            var fc = f.FlagCktm.Trim();
            query = query.Where(i => i.FlagCktm == fc);
        }
        if (!string.IsNullOrWhiteSpace(f.Q))
        {
            var pat = $"%{f.Q.Trim()}%";
            query = query.Where(i =>
                EF.Functions.Like(i.No, pat) ||
                EF.Functions.Like(i.Symbol, pat) ||
                EF.Functions.Like(i.BuyerName, pat) ||
                (i.BuyerMst != null && EF.Functions.Like(i.BuyerMst, pat)) ||
                (i.InvoiceCode != null && EF.Functions.Like(i.InvoiceCode, pat)) ||
                (i.TctCode != null && EF.Functions.Like(i.TctCode, pat)) ||
                (i.RefNo != null && EF.Functions.Like(i.RefNo, pat)) ||
                (i.DeclareNo != null && EF.Functions.Like(i.DeclareNo, pat)) ||
                (i.Nnt != null && (EF.Functions.Like(i.Nnt.Mst, pat) || EF.Functions.Like(i.Nnt.Name, pat))));
        }
        return query.OrderByDescending(i => i.Id).AsNoTracking().ToListAsync();
    }

    // Port 1:1 Invoice_Invoice/Search.cshtml — Phân trang giữ nguyên bộ lọc exact == vs LIKE
    public async Task<InvoiceSearchPagedResult> SearchInvoicesPagedAsync(InvoiceFilter filter)
    {
        var all = await InvoicesFilteredAsync(filter);
        int ps = filter.PageSize > 0 ? Math.Clamp(filter.PageSize, 5, 100) : 10;
        int totalCount = all.Count;
        int totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)ps));
        int page = Math.Clamp(filter.Page < 1 ? 1 : filter.Page, 1, totalPages);
        var items = all.Skip((page - 1) * ps).Take(ps).ToList();
        return new InvoiceSearchPagedResult
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = ps,
            TotalPages = totalPages
        };
    }

    public Task<Invoice?> GetInvoiceAsync(int id)
        => db.Invoices.Include(i => i.Nnt).Include(i => i.Details.OrderBy(d => d.Idx)).FirstOrDefaultAsync(i => i.Id == id);

    public Task<Invoice?> GetInvoiceByCodeAsync(string invoiceCode)
    {
        var code = (invoiceCode ?? "").Trim();
        return db.Invoices.Include(i => i.Nnt).Include(i => i.Details.OrderBy(d => d.Idx))
            .FirstOrDefaultAsync(i => i.InvoiceCode == code);
    }

    // Partial PUT anti-wipe cho Invoice_Invoice/Detail (chỉ cập nhật trường khác null)
    public async Task<(bool ok, string msg, Invoice? inv)> UpdateInvoicePartialAsync(int id, InvoicePartialUpdateInput input, string? actor = null)
    {
        var inv = await db.Invoices.Include(i => i.Nnt).Include(i => i.Details).FirstOrDefaultAsync(i => i.Id == id);
        if (inv == null)
            return (false, $"{ErridNTVAN.Invoice_Invoice_CheckDB_InvoiceNotFound}: Không tìm thấy hóa đơn #{id}.", null);

        bool hasNonCqtEdit = input.BuyerName != null || input.CustomerNntBuyerName != null || input.BuyerMst != null ||
            input.BuyerAddress != null || input.CustomerNntPhone != null || input.CustomerNntEmail != null ||
            input.EmailSend != null || input.CustomerNntAccNo != null || input.CustomerNntBankName != null ||
            input.PaymentMethodCode != null;

        if (hasNonCqtEdit && (inv.IsLocked || inv.Status != InvoiceStatus.Draft))
            return (false, $"{ErridNTVAN.Invoice_Invoice_SaveX_StatusNotMatched}: Chỉ được sửa thông tin người mua khi hóa đơn ở trạng thái Nháp và chưa khóa kỳ.", null);

        if (input.BuyerName != null) inv.BuyerName = input.BuyerName.Trim();
        if (input.CustomerNntBuyerName != null) inv.CustomerNntBuyerName = NullIfBlank(input.CustomerNntBuyerName);
        if (input.BuyerMst != null) inv.BuyerMst = NullIfBlank(input.BuyerMst);
        if (input.BuyerAddress != null) inv.BuyerAddress = NullIfBlank(input.BuyerAddress);
        if (input.CustomerNntPhone != null) inv.CustomerNntPhone = NullIfBlank(input.CustomerNntPhone);
        if (input.CustomerNntEmail != null) inv.CustomerNntEmail = NullIfBlank(input.CustomerNntEmail);
        if (input.EmailSend != null) inv.EmailSend = NullIfBlank(input.EmailSend);
        if (input.CustomerNntAccNo != null) inv.CustomerNntAccNo = NullIfBlank(input.CustomerNntAccNo);
        if (input.CustomerNntBankName != null) inv.CustomerNntBankName = NullIfBlank(input.CustomerNntBankName);
        if (input.PaymentMethodCode != null && !string.IsNullOrWhiteSpace(input.PaymentMethodCode))
            inv.PaymentMethodCode = input.PaymentMethodCode.Trim();
        if (input.Remark != null) inv.Remark = NullIfBlank(input.Remark);
        if (input.DeleteReason != null) inv.DeleteReason = NullIfBlank(input.DeleteReason);
        if (input.FlagChange != null && (input.FlagChange == "0" || input.FlagChange == "1"))
            inv.FlagChange = input.FlagChange;
        if (input.InvoiceCf1 != null) inv.InvoiceCf1 = NullIfBlank(input.InvoiceCf1);
        if (input.InvoiceCf2 != null) inv.InvoiceCf2 = NullIfBlank(input.InvoiceCf2);
        if (input.InvoiceCf3 != null) inv.InvoiceCf3 = NullIfBlank(input.InvoiceCf3);
        if (input.InvoiceCf4 != null) inv.InvoiceCf4 = NullIfBlank(input.InvoiceCf4);
        if (input.InvoiceCf5 != null) inv.InvoiceCf5 = NullIfBlank(input.InvoiceCf5);
        if (input.InvoiceCf6 != null) inv.InvoiceCf6 = NullIfBlank(input.InvoiceCf6);
        if (input.InvoiceCf7 != null) inv.InvoiceCf7 = NullIfBlank(input.InvoiceCf7);
        if (input.InvoiceCf8 != null) inv.InvoiceCf8 = NullIfBlank(input.InvoiceCf8);
        if (input.InvoiceCf9 != null) inv.InvoiceCf9 = NullIfBlank(input.InvoiceCf9);
        if (input.InvoiceCf10 != null) inv.InvoiceCf10 = NullIfBlank(input.InvoiceCf10);
        if (input.TctRefNo != null) inv.TctRefNo = NullIfBlank(input.TctRefNo);
        if (input.TctChapNhan != null) inv.TctChapNhan = NullIfBlank(input.TctChapNhan);
        if (input.TctMaLoi != null) inv.TctMaLoi = NullIfBlank(input.TctMaLoi);
        if (input.TctLyDo != null) inv.TctLyDo = NullIfBlank(input.TctLyDo);
        if (input.TctCachXuLy != null) inv.TctCachXuLy = NullIfBlank(input.TctCachXuLy);

        inv.LogLuDTimeUtc = DateTime.UtcNow;
        inv.LogLuBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim();
        await db.SaveChangesAsync();
        return (true, "Đã cập nhật thông tin hóa đơn (partial-safe).", inv);
    }

    public async Task<(bool ok, string msg, Invoice? inv)> MarkPrintConvertedAsync(int id, string? actor = null)
    {
        var inv = await db.Invoices.Include(i => i.Nnt).Include(i => i.Details).FirstOrDefaultAsync(i => i.Id == id);
        if (inv == null)
            return (false, $"{ErridNTVAN.Invoice_Invoice_CheckDB_InvoiceNotFound}: Không tìm thấy hóa đơn #{id}.", null);
        inv.FlagChange = "0";
        inv.LogLuDTimeUtc = DateTime.UtcNow;
        inv.LogLuBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim();
        await db.SaveChangesAsync();
        return (true, "Đã ghi nhận in chuyển đổi hóa đơn (FlagChange = 0).", inv);
    }

    public async Task<(bool ok, string msg, int id)> CreateInvoiceAsync(Invoice inv)
    {
        var nnt = await db.Nnts.FirstOrDefaultAsync(n => n.Id == inv.NntId);
        if (nnt == null) return (false, "Chọn người bán (NNT).", 0);
        if (inv.Amount <= 0) return (false, "Tiền hàng phải > 0.", 0);
        if (inv.VatRate < 0) return (false, "Thuế suất VAT không được âm.", 0);
        if (string.IsNullOrWhiteSpace(inv.No)) inv.No = (await db.Invoices.CountAsync(i => i.NntId == inv.NntId) + 1).ToString("D8");
        if (string.IsNullOrWhiteSpace(inv.Symbol)) inv.Symbol = "1C" + DateTime.Today.ToString("yy") + "TAA";
        if (string.IsNullOrWhiteSpace(inv.InvoiceCode)) inv.InvoiceCode = $"INV{DateTime.UtcNow:yyyyMMddHHmmss}{_rng.Next(100, 999)}";
        if (string.IsNullOrWhiteSpace(inv.InvoiceType)) inv.InvoiceType = "01GTKT";
        if (string.IsNullOrWhiteSpace(inv.SourceInvoiceCode)) inv.SourceInvoiceCode = SourceInvoiceCodes.Root;
        if (string.IsNullOrWhiteSpace(inv.InvoiceAdjType)) inv.InvoiceAdjType = InvoiceAdjTypes.Normal;
        if (string.IsNullOrWhiteSpace(inv.FlagCktm)) inv.FlagCktm = "0";
        if (string.IsNullOrWhiteSpace(inv.PaymentMethodCode)) inv.PaymentMethodCode = "TMCK";
        if (string.IsNullOrWhiteSpace(inv.CurrencyCode)) inv.CurrencyCode = "VND";
        if (inv.CurrencyCode.Equals("VND", StringComparison.OrdinalIgnoreCase)) inv.CurrencyRate = 1m;
        inv.Status = InvoiceStatus.Draft;
        db.Invoices.Add(inv); await db.SaveChangesAsync();
        return (true, "Đã tạo hóa đơn nháp.", inv.Id);
    }

    // Port 1:1 Create_HD_SS.cshtml (FlagCKTM="0") & CreateCKTM_HD_SS.cshtml (FlagCKTM="1")
    public async Task<(bool ok, string msg, Invoice? inv)> CreateInvoiceSsAsync(Invoice inv, List<InvoiceDtl>? details, bool isCktm, string? actor = null)
    {
        var src = string.IsNullOrWhiteSpace(inv.SourceInvoiceCode) ? SourceInvoiceCodes.Adjust : inv.SourceInvoiceCode.Trim().ToUpperInvariant();
        if (src != SourceInvoiceCodes.Adjust && src != SourceInvoiceCodes.Replace)
            return (false, "Loại hóa đơn sai sót phải là INVOICEADJ (Điều chỉnh) hoặc INVOICEREPLACE (Thay thế).", null);
        inv.SourceInvoiceCode = src;
        return await CreateFullInvoicVinaTVANAsync(inv, details, isCktm, prefix: isCktm ? "SSCKTM" : "SS", actor);
    }

    // Port 1:1 CreateCKTM.cshtml — Invoice_Invoice (FlagCKTM="1", hỗ trợ INVOICEROOT / INVOICEADJ / INVOICEREPLACE)
    public async Task<(bool ok, string msg, Invoice? inv)> CreateInvoiceCktmAsync(Invoice inv, List<InvoiceDtl>? details, string? actor = null)
    {
        var src = string.IsNullOrWhiteSpace(inv.SourceInvoiceCode) ? SourceInvoiceCodes.Root : inv.SourceInvoiceCode.Trim().ToUpperInvariant();
        if (!SourceInvoiceCodes.All.Contains(src))
            return (false, "SourceInvoiceCode phải là INVOICEROOT, INVOICEADJ hoặc INVOICEREPLACE.", null);
        inv.SourceInvoiceCode = src;
        return await CreateFullInvoicVinaTVANAsync(inv, details, isCktm: true, prefix: "CKTM", actor);
    }

    // Port 1:1 UpdateCKTM.cshtml — Invoice_Invoice (chỉ cho cập nhật khi Status == Draft/PENDING, khóa trường định danh)
    public async Task<(bool ok, string msg, Invoice? inv)> UpdateInvoiceCktmAsync(int id, Invoice input, List<InvoiceDtl>? details, string? actor = null)
    {
        var existing = await db.Invoices.Include(i => i.Nnt).Include(i => i.Details).FirstOrDefaultAsync(i => i.Id == id);
        if (existing == null) return (false, "Không tìm thấy hóa đơn cần cập nhật.", null);
        if (existing.IsLocked)
            return (false, "ERR_INVOICE_LOCKED: Kỳ kê khai hóa đơn đã khóa, không thể chỉnh sửa.", null);
        if (existing.FlagCktm != "1")
            return (false, "Hóa đơn không phải hóa đơn chiết khấu thương mại (FlagCKTM != 1).", null);

        // Guard LIVE zTemp.cs:30741-30796: chỉ cho phép sửa hóa đơn ở trạng thái PENDING (Draft)
        if (existing.Status != InvoiceStatus.Draft)
            return (false, "Invoice_Invoice_SaveX_StatusNotMatched: Chỉ được cập nhật hóa đơn ở trạng thái Nháp (PENDING/Draft).", null);

        // Giữ nguyên các trường định danh bị khóa (disabled-fix trên UpdateCKTM.cshtml)
        input.NntId = existing.NntId;
        input.InvoiceCode = existing.InvoiceCode;
        input.InvoiceType = string.IsNullOrWhiteSpace(existing.InvoiceType) ? input.InvoiceType : existing.InvoiceType;
        input.TInvoiceCode = string.IsNullOrWhiteSpace(existing.TInvoiceCode) ? input.TInvoiceCode : existing.TInvoiceCode;
        input.FormNo = string.IsNullOrWhiteSpace(existing.FormNo) ? input.FormNo : existing.FormNo;
        input.Symbol = string.IsNullOrWhiteSpace(existing.Symbol) ? input.Symbol : existing.Symbol;
        input.SourceInvoiceCode = existing.SourceInvoiceCode;
        input.FlagCktm = "1";
        if (existing.SourceInvoiceCode == SourceInvoiceCodes.Adjust && string.IsNullOrWhiteSpace(input.InvoiceAdjType))
            input.InvoiceAdjType = existing.InvoiceAdjType;
        if (string.IsNullOrWhiteSpace(input.RefNo))
            input.RefNo = existing.RefNo;

        var (valid, err) = ValidateHeaderCommon(input, isCktm: true);
        if (!valid) return (false, err, null);

        var (tt78Ok, tt78Err) = CheckInvoice78(input, existing.Nnt);
        if (!tt78Ok) return (false, tt78Err, null);

        var (dtlOk, dtlErr, cleanDetails) = ApplyDetailsAndTotals(input, details, isCktm: true);
        if (!dtlOk) return (false, dtlErr, null);

        // Cập nhật toàn bộ cột nghiệp vụ được phép sửa trên UpdateCKTM.cshtml
        existing.IssuedDate = input.IssuedDate;
        existing.InvoiceTGroupCode = NullIfBlank(input.InvoiceTGroupCode) ?? existing.InvoiceTGroupCode;
        existing.InvoiceType2 = NullIfBlank(input.InvoiceType2) ?? existing.InvoiceType2;
        existing.FlagGiamTru20 = input.FlagGiamTru20;
        existing.TotalGiamTru20 = input.TotalGiamTru20;
        existing.FlagConfirm = string.IsNullOrWhiteSpace(input.FlagConfirm) ? existing.FlagConfirm : input.FlagConfirm.Trim();
        existing.DeclareNo = input.DeclareNo!.Trim();
        existing.DeclareDate = input.DeclareDate!.Trim();
        existing.DeleteReason = NullIfBlank(input.DeleteReason);
        existing.CustomerNntCode = NullIfBlank(input.CustomerNntCode);
        existing.BuyerName = (input.BuyerName ?? "").Trim();
        existing.CustomerNntBuyerName = NullIfBlank(input.CustomerNntBuyerName);
        existing.BuyerMst = NullIfBlank(input.BuyerMst);
        existing.BuyerAddress = NullIfBlank(input.BuyerAddress);
        existing.GovIdType = NullIfBlank(input.GovIdType);
        existing.GovId = NullIfBlank(input.GovId);
        existing.CustomerNntEmail = NullIfBlank(input.CustomerNntEmail);
        existing.EmailSend = NullIfBlank(input.EmailSend) ?? NullIfBlank(input.CustomerNntEmail);
        existing.CustomerNntPhone = NullIfBlank(input.CustomerNntPhone);
        existing.CustomerNntAccNo = NullIfBlank(input.CustomerNntAccNo);
        existing.CustomerNntBankName = NullIfBlank(input.CustomerNntBankName);
        existing.PaymentMethodCode = input.PaymentMethodCode.Trim();
        existing.CurrencyCode = input.CurrencyCode;
        existing.CurrencyRate = input.CurrencyRate;
        existing.Amount = input.Amount;
        existing.VatRate = input.VatRate;
        existing.TotalValFees = input.TotalValFees;
        existing.TotalValDiscount = input.TotalValDiscount;
        existing.TotalValVatOverride = input.TotalValVatOverride;
        existing.TotalValPmt = input.TotalValPmt;
        existing.ValGoodsNotDeclareTax = input.ValGoodsNotDeclareTax;
        existing.ValGoodsNotTaxable = input.ValGoodsNotTaxable;
        existing.ValGoodsNotChargeTax = input.ValGoodsNotChargeTax;
        existing.ValGoodsVat5 = input.ValGoodsVat5;
        existing.ValVat5 = input.ValVat5;
        existing.ValGoodsVat8 = input.ValGoodsVat8;
        existing.ValVat8 = input.ValVat8;
        existing.ValGoodsVat10 = input.ValGoodsVat10;
        existing.ValVat10 = input.ValVat10;
        existing.AmountInWords = NullIfBlank(input.AmountInWords);
        existing.InvoiceCf1 = NullIfBlank(input.InvoiceCf1);
        existing.InvoiceCf2 = NullIfBlank(input.InvoiceCf2);
        existing.InvoiceCf3 = NullIfBlank(input.InvoiceCf3);
        existing.InvoiceCf4 = NullIfBlank(input.InvoiceCf4);
        existing.InvoiceCf5 = NullIfBlank(input.InvoiceCf5);
        existing.InvoiceCf6 = NullIfBlank(input.InvoiceCf6);
        existing.InvoiceCf7 = NullIfBlank(input.InvoiceCf7);
        existing.InvoiceCf8 = NullIfBlank(input.InvoiceCf8);
        existing.InvoiceCf9 = NullIfBlank(input.InvoiceCf9);
        existing.InvoiceCf10 = NullIfBlank(input.InvoiceCf10);
        existing.AttachedFileName = NullIfBlank(input.AttachedFileName);
        existing.AttachedFilePath = NullIfBlank(input.AttachedFilePath);
        existing.Remark = NullIfBlank(input.Remark);
        existing.LogLuDTimeUtc = DateTime.UtcNow;
        existing.LogLuBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim();

        if (details != null)
        {
            if (existing.Details.Count > 0) db.InvoiceDtls.RemoveRange(existing.Details);
            existing.Details = cleanDetails;
        }

        await db.SaveChangesAsync();
        return (true, "Cập nhật hóa đơn CKTM thành công!", existing);
    }

    // Port 1:1 UpdateCKTM.cshtml:729-867, 1095-1143 (KyDienTu / ESign — guard trạng thái PENDING & ngày ký không lùi quá 60 ngày)
    public async Task<(bool ok, string msg, Invoice? inv)> SignInvoiceAsync(int id, DateTime? signedDate, string? serialNumberCa, string? actor = null)
    {
        var inv = await db.Invoices.Include(i => i.Nnt).Include(i => i.Details).FirstOrDefaultAsync(i => i.Id == id);
        if (inv == null) return (false, "Không tìm thấy hóa đơn.", null);
        if (inv.IsLocked)
            return (false, "ERR_INVOICE_LOCKED: Hóa đơn thuộc kỳ kê khai đã khóa, không thể ký số.", null);
        if (inv.Status != InvoiceStatus.Draft)
            return (false, "ERR_INVOICE_SIGNED: Trạng thái hóa đơn không hợp lệ! Chỉ ký điện tử hóa đơn Nháp (PENDING/Draft).", null);

        var today = DateTime.Today;
        var sDate = (signedDate ?? today).Date;
        var oldest = today.AddDays(-60);
        if (sDate < oldest || sDate > today)
            return (false, "Ngày kí không được thay đổi quá 60 ngày", null);

        if (inv.Nnt == null || inv.Nnt.RegStatus != RegStatus.Registered)
            return (false, "Người bán chưa đăng ký với cơ quan thuế — không thể ký và phát hành.", null);

        inv.SignedDate = sDate;
        inv.SerialNumberCa = NullIfBlank(serialNumberCa) ?? inv.Nnt.CaNumber ?? $"CA-{DateTime.UtcNow:yyyyMMddHHmmss}";
        inv.LogLuDTimeUtc = DateTime.UtcNow;
        inv.LogLuBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim();
        await db.SaveChangesAsync();

        var (tok, tmsg) = await TransmitAsync(inv.Id);
        var fresh = await GetInvoiceAsync(inv.Id);
        return (tok, tok ? $"Ký điện tử thành công ({sDate:yyyy-MM-dd}). {tmsg}" : tmsg, fresh);
    }

    // Port 1:1 CopyAndCreateCKTM.cshtml (isCktm=true) & CopyAndCreate.cshtml (isCktm=false)
    // Luôn ép SourceInvoiceCode = INVOICEROOT, reset RefNo/InvoiceCode/InvoiceNo/TctCode/Status (Invoice_InvoiceController.cs:577, 763)
    public async Task<(bool ok, string msg, Invoice? inv)> CopyAndCreateInvoiceAsync(int sourceId, Invoice? overrides, List<InvoiceDtl>? overrideDetails, bool isCktm, string? actor = null)
    {
        var srcInv = await GetInvoiceAsync(sourceId);
        if (srcInv == null) return (false, "Không tìm thấy hóa đơn nguồn để nhân bản.", null);

        var clone = new Invoice
        {
            NntId = overrides != null && overrides.NntId > 0 ? overrides.NntId : srcInv.NntId,
            InvoiceType = NullIfBlank(overrides?.InvoiceType) ?? srcInv.InvoiceType ?? "01GTKT",
            InvoiceType2 = NullIfBlank(overrides?.InvoiceType2) ?? srcInv.InvoiceType2,
            TInvoiceCode = NullIfBlank(overrides?.TInvoiceCode) ?? srcInv.TInvoiceCode ?? (isCktm ? "MAU_01GTKT_CKTM" : "MAU_01GTKT_001"),
            InvoiceTGroupCode = NullIfBlank(overrides?.InvoiceTGroupCode) ?? srcInv.InvoiceTGroupCode,
            FormNo = NullIfBlank(overrides?.FormNo) ?? srcInv.FormNo ?? "1",
            Symbol = NullIfBlank(overrides?.Symbol) ?? srcInv.Symbol,
            No = NullIfBlank(overrides?.No) ?? "",
            InvoiceCode = NullIfBlank(overrides?.InvoiceCode),
            SourceInvoiceCode = SourceInvoiceCodes.Root, // Ép cứng INVOICEROOT theo Invoice_InvoiceController.cs:577, 763
            InvoiceAdjType = InvoiceAdjTypes.Normal,
            RefNo = null,
            InvoiceNoRoot = null,
            DeleteReason = null,
            FlagReplaced = "0",
            FlagAdjusted = "0",
            FlagCktm = isCktm ? "1" : "0",
            FlagConfirm = NullIfBlank(overrides?.FlagConfirm) ?? srcInv.FlagConfirm ?? "0",
            FlagGiamTru20 = overrides != null ? overrides.FlagGiamTru20 : srcInv.FlagGiamTru20,
            DeclareNo = isCktm ? (overrides != null && overrides.DeclareNo != null ? overrides.DeclareNo : srcInv.DeclareNo) : null,
            DeclareDate = isCktm ? (overrides != null && overrides.DeclareDate != null ? overrides.DeclareDate : srcInv.DeclareDate) : null,
            IssuedDate = overrides != null && overrides.IssuedDate != default ? overrides.IssuedDate : DateTime.Today,
            CustomerNntCode = overrides != null && overrides.CustomerNntCode != null ? overrides.CustomerNntCode : srcInv.CustomerNntCode,
            BuyerName = overrides != null && overrides.BuyerName != null && !string.IsNullOrWhiteSpace(overrides.BuyerName) ? overrides.BuyerName : srcInv.BuyerName,
            CustomerNntBuyerName = overrides != null && overrides.CustomerNntBuyerName != null ? overrides.CustomerNntBuyerName : srcInv.CustomerNntBuyerName,
            BuyerMst = overrides != null && overrides.BuyerMst != null ? overrides.BuyerMst : srcInv.BuyerMst,
            BuyerAddress = overrides != null && overrides.BuyerAddress != null ? overrides.BuyerAddress : srcInv.BuyerAddress,
            GovIdType = overrides != null && overrides.GovIdType != null ? overrides.GovIdType : srcInv.GovIdType,
            GovId = overrides != null && overrides.GovId != null ? overrides.GovId : srcInv.GovId,
            CustomerNntEmail = overrides != null && overrides.CustomerNntEmail != null ? overrides.CustomerNntEmail : srcInv.CustomerNntEmail,
            EmailSend = overrides != null && overrides.EmailSend != null ? overrides.EmailSend : (srcInv.EmailSend ?? srcInv.CustomerNntEmail),
            CustomerNntPhone = overrides != null && overrides.CustomerNntPhone != null ? overrides.CustomerNntPhone : srcInv.CustomerNntPhone,
            CustomerNntAccNo = overrides != null && overrides.CustomerNntAccNo != null ? overrides.CustomerNntAccNo : srcInv.CustomerNntAccNo,
            CustomerNntBankName = overrides != null && overrides.CustomerNntBankName != null ? overrides.CustomerNntBankName : srcInv.CustomerNntBankName,
            PaymentMethodCode = NullIfBlank(overrides?.PaymentMethodCode) ?? srcInv.PaymentMethodCode,
            CurrencyCode = NullIfBlank(overrides?.CurrencyCode) ?? srcInv.CurrencyCode,
            CurrencyRate = overrides != null && overrides.CurrencyRate > 0 ? overrides.CurrencyRate : srcInv.CurrencyRate,
            Amount = overrides != null && overrides.Amount != 0 ? overrides.Amount : srcInv.Amount,
            VatRate = overrides != null && overrides.VatRate >= 0 && (overrides.VatRate > 0 || overrideDetails != null) ? overrides.VatRate : srcInv.VatRate,
            TotalValFees = overrides != null && overrides.TotalValFees != 0 ? overrides.TotalValFees : 0m,
            TotalValDiscount = overrides != null && overrides.TotalValDiscount != 0 ? overrides.TotalValDiscount : 0m,
            ValGoodsNotDeclareTax = overrides?.ValGoodsNotDeclareTax ?? 0m,
            AmountInWords = NullIfBlank(overrides?.AmountInWords) ?? srcInv.AmountInWords,
            InvoiceCf1 = overrides?.InvoiceCf1 ?? srcInv.InvoiceCf1,
            InvoiceCf2 = overrides?.InvoiceCf2 ?? srcInv.InvoiceCf2,
            InvoiceCf3 = overrides?.InvoiceCf3 ?? srcInv.InvoiceCf3,
            InvoiceCf4 = overrides?.InvoiceCf4 ?? srcInv.InvoiceCf4,
            InvoiceCf5 = overrides?.InvoiceCf5 ?? srcInv.InvoiceCf5,
            InvoiceCf6 = overrides?.InvoiceCf6 ?? srcInv.InvoiceCf6,
            InvoiceCf7 = overrides?.InvoiceCf7 ?? srcInv.InvoiceCf7,
            InvoiceCf8 = overrides?.InvoiceCf8 ?? srcInv.InvoiceCf8,
            InvoiceCf9 = overrides?.InvoiceCf9 ?? srcInv.InvoiceCf9,
            InvoiceCf10 = overrides?.InvoiceCf10 ?? srcInv.InvoiceCf10,
            Remark = overrides?.Remark ?? srcInv.Remark
        };

        // Nếu overrideDetails != null dùng danh sách mới; ngược lại clone sâu toàn bộ Details từ HĐ nguồn
        List<InvoiceDtl>? dtlSource = overrideDetails;
        if (dtlSource == null && srcInv.Details.Count > 0)
        {
            dtlSource = srcInv.Details.OrderBy(d => d.Idx).Select(d => new InvoiceDtl
            {
                InvoiceDtlType = d.InvoiceDtlType,
                ProductId = d.ProductId,
                ProductName = d.ProductName,
                InventoryCode = d.InventoryCode,
                SpecCode = d.SpecCode,
                SpecName = d.SpecName,
                UnitCode = d.UnitCode,
                UnitName = d.UnitName,
                Qty = d.Qty,
                UnitPrice = d.UnitPrice,
                DiscountRate = d.DiscountRate,
                ValDiscount = d.ValDiscount,
                ValInvoice = d.ValInvoice,
                VatRateCode = d.VatRateCode,
                VatRate = d.VatRate,
                VatDesc = d.VatDesc,
                ValTax = d.ValTax,
                ValAfterTax = d.ValAfterTax,
                InvoiceDcf1 = d.InvoiceDcf1,
                InvoiceDcf2 = d.InvoiceDcf2,
                InvoiceDcf3 = d.InvoiceDcf3,
                InvoiceDcf4 = d.InvoiceDcf4,
                InvoiceDcf5 = d.InvoiceDcf5,
                Remark = d.Remark
            }).ToList();
        }
        // Khi có details thì luôn tính lại Amount từ dòng chi tiết
        if (dtlSource != null && dtlSource.Count > 0) clone.Amount = 0m;

        return await CreateFullInvoicVinaTVANAsync(clone, dtlSource, isCktm, prefix: isCktm ? "CPCKTM" : "CPINV", actor);
    }

    private async Task<(bool ok, string msg, Invoice? inv)> CreateFullInvoicVinaTVANAsync(Invoice inv, List<InvoiceDtl>? details, bool isCktm, string prefix, string? actor)
    {
        var nnt = await db.Nnts.FirstOrDefaultAsync(n => n.Id == inv.NntId);
        if (nnt == null) return (false, "Chọn người bán (NNT).", null);

        inv.FlagCktm = isCktm ? "1" : "0";
        var (hdrOk, hdrErr) = ValidateHeaderCommon(inv, isCktm);
        if (!hdrOk) return (false, hdrErr, null);

        var src = inv.SourceInvoiceCode.Trim().ToUpperInvariant();
        if (src == SourceInvoiceCodes.Adjust)
        {
            if (string.IsNullOrWhiteSpace(inv.InvoiceAdjType))
                return (false, "Loại điều chỉnh chưa được chọn.", null);
            inv.InvoiceAdjType = inv.InvoiceAdjType.Trim().ToUpperInvariant();
            // Guard LIVE zTemp.cs:30863-30916: điều chỉnh tăng/giảm bắt buộc RefNo
            if (InvoiceAdjTypes.IsIncreaseOrDecrease(inv.InvoiceAdjType) && string.IsNullOrWhiteSpace(inv.RefNo))
                return (false, "Invoice_Invoice_SaveX_InvoiceAdjTypeIsNotNull: Hóa đơn điều chỉnh tăng/giảm bắt buộc có Số tra cứu HĐ gốc (RefNo).", null);
        }
        else if (src == SourceInvoiceCodes.Replace)
        {
            inv.InvoiceAdjType = InvoiceAdjTypes.Normal;
            // Guard LIVE zTemp.cs:30924-30975: hóa đơn thay thế bắt buộc RefNo
            if (string.IsNullOrWhiteSpace(inv.RefNo))
                return (false, "Invoice_Invoice_SaveX_Input_Invoice_InvalidRefNo: Hóa đơn thay thế bắt buộc có Số tra cứu HĐ gốc (RefNo).", null);
        }
        else
        {
            inv.InvoiceAdjType = InvoiceAdjTypes.Normal;
        }

        // Guard & kiểm tra trạng thái HĐ gốc (RefNo): zTemp.cs:30982-31036, 34635-34641, 39181-39251
        Invoice? rootInv = null;
        if (!string.IsNullOrWhiteSpace(inv.RefNo))
        {
            var refNo = inv.RefNo.Trim();
            rootInv = await db.Invoices.FirstOrDefaultAsync(x => x.InvoiceCode == refNo || x.TctCode == refNo);
            if (rootInv == null)
                return (false, $"Không tìm thấy hóa đơn gốc có mã tra cứu (RefNo): {refNo}.", null);
            if (src == SourceInvoiceCodes.Adjust && rootInv.Status != InvoiceStatus.Accepted)
                return (false, "Chỉ được lập hóa đơn điều chỉnh cho hóa đơn gốc đã phát hành (Accepted/ISSUED).", null);
            if (src == SourceInvoiceCodes.Replace && rootInv.Status != InvoiceStatus.Accepted && rootInv.Status != InvoiceStatus.Cancelled)
                return (false, "Invoice_Invoice_SaveX_Input_Invoice_InvalidInvoiceStatusRefNo: Chỉ được lập hóa đơn thay thế cho hóa đơn gốc đã phát hành (Accepted/ISSUED) hoặc đã hủy (Cancelled/DELETED).", null);
            inv.RefNo = refNo;
            if (string.IsNullOrWhiteSpace(inv.InvoiceNoRoot))
                inv.InvoiceNoRoot = rootInv.No;
        }

        var (tt78Ok, tt78Err) = CheckInvoice78(inv, nnt);
        if (!tt78Ok) return (false, tt78Err, null);

        var (dtlOk, dtlErr, cleanDetails) = ApplyDetailsAndTotals(inv, details, isCktm);
        if (!dtlOk) return (false, dtlErr, null);

        if (string.IsNullOrWhiteSpace(inv.No))
            inv.No = (await db.Invoices.CountAsync(i => i.NntId == inv.NntId) + 1).ToString("D8");
        if (string.IsNullOrWhiteSpace(inv.Symbol))
            inv.Symbol = "1C" + DateTime.Today.ToString("yy") + "TAA";
        if (string.IsNullOrWhiteSpace(inv.FormNo))
            inv.FormNo = "1";
        if (string.IsNullOrWhiteSpace(inv.InvoiceCode))
            inv.InvoiceCode = $"{prefix}{DateTime.UtcNow:yyyyMMddHHmmss}{_rng.Next(100, 999)}";
        if (string.IsNullOrWhiteSpace(inv.EmailSend))
            inv.EmailSend = NullIfBlank(inv.CustomerNntEmail);

        inv.Status = InvoiceStatus.Draft;
        inv.FlagReplaced = "0";
        inv.FlagAdjusted = "0";
        var actorClean = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim();
        inv.CreateBy = actorClean;
        inv.LogLuDTimeUtc = DateTime.UtcNow;
        inv.LogLuBy = actorClean;
        inv.Details = cleanDetails;

        db.Invoices.Add(inv);
        await db.SaveChangesAsync();

        // Side-effect LIVE (zTemp.cs:39190-39251): INVOICEREPLACE hủy HĐ gốc + bật FlagReplaced="1"; INVOICEADJ bật FlagAdjusted="1"
        if (rootInv != null && src == SourceInvoiceCodes.Replace)
        {
            rootInv.FlagReplaced = "1";
            if (rootInv.Status != InvoiceStatus.Cancelled)
            {
                rootInv.Status = InvoiceStatus.Cancelled;
                rootInv.DeleteReason = string.IsNullOrWhiteSpace(inv.DeleteReason)
                    ? $"Bị thay thế bởi HĐ {inv.Symbol}-{inv.No} ({inv.InvoiceCode})"
                    : inv.DeleteReason;
            }
            db.Messages.Add(new TranMessage
            {
                InvoiceId = rootInv.Id,
                NntId = rootInv.NntId,
                Type = MsgType.CancelInvoice,
                Dir = MsgDir.Out,
                Code = "300",
                Text = $"Hóa đơn số {rootInv.No}, mẫu số {rootInv.FormNo ?? "1"}, ký hiệu {rootInv.Symbol} vừa được Thay thế bởi hóa đơn số {inv.No}, mẫu số {inv.FormNo}, ký hiệu {inv.Symbol}"
            });
            await db.SaveChangesAsync();
        }
        else if (rootInv != null && src == SourceInvoiceCodes.Adjust)
        {
            rootInv.FlagAdjusted = "1";
            db.Messages.Add(new TranMessage
            {
                InvoiceId = rootInv.Id,
                NntId = rootInv.NntId,
                Type = MsgType.SendInvoice,
                Dir = MsgDir.Out,
                Code = "300",
                Text = $"Hóa đơn số {rootInv.No}, ký hiệu {rootInv.Symbol} được Điều chỉnh ({inv.InvoiceAdjType}) bởi hóa đơn {inv.Symbol}-{inv.No}"
            });
            await db.SaveChangesAsync();
        }

        inv.Nnt = nnt;
        var okMsg = prefix switch
        {
            "CKTM" => "Tạo mới hóa đơn chiết khấu thương mại thành công!",
            "CPCKTM" => "Nhân bản & tạo mới hóa đơn chiết khấu thương mại thành công!",
            "CPINV" => "Nhân bản & tạo mới hóa đơn thành công!",
            _ => isCktm ? "Đã tạo hóa đơn chiết khấu thương mại (sai sót)." : "Đã tạo hóa đơn điều chỉnh / thay thế."
        };
        return (true, okMsg, inv);
    }

    private static (bool ok, string err) ValidateHeaderCommon(Invoice inv, bool isCktm)
    {
        if (string.IsNullOrWhiteSpace(inv.InvoiceType)) return (false, "Loại hóa đơn chưa được chọn.");
        if (string.IsNullOrWhiteSpace(inv.TInvoiceCode)) return (false, "Mẫu hóa đơn không được trống.");
        if (inv.IssuedDate == default) return (false, "Ngày hóa đơn không được trống.");

        if (isCktm)
        {
            // Guard từ invoice_CKTM.js:127-143, 411-427 + kiểm định dạng ngày DeclareDate
            if (string.IsNullOrWhiteSpace(inv.DeclareNo)) return (false, "Số bảng kê không được trống.");
            if (string.IsNullOrWhiteSpace(inv.DeclareDate)) return (false, "Ngày bảng kê không được trống.");
            if (!DateTime.TryParseExact(inv.DeclareDate.Trim(), new[] { "yyyy-MM-dd", "dd/MM/yyyy", "yyyy/MM/dd" },
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                return (false, "Ngày bảng kê (DeclareDate) không hợp lệ (định dạng yyyy-MM-dd).");
            inv.DeclareNo = inv.DeclareNo.Trim();
            inv.DeclareDate = inv.DeclareDate.Trim();
        }

        // Guard từ invoice.js:395-402 & invoice_CKTM.js:116-123
        if (!string.IsNullOrWhiteSpace(inv.BuyerMst) && string.IsNullOrWhiteSpace(inv.BuyerName))
            return (false, "Tên người mua không được bỏ trống khi có MST người mua.");

        if (string.IsNullOrWhiteSpace(inv.PaymentMethodCode)) return (false, "Hình thức thanh toán không được trống.");
        if (string.IsNullOrWhiteSpace(inv.CurrencyCode)) return (false, "Loại tiền chưa được chọn.");
        inv.CurrencyCode = inv.CurrencyCode.Trim().ToUpperInvariant();
        if (inv.CurrencyCode == "VND") inv.CurrencyRate = 1m;
        else if (inv.CurrencyRate <= 0) return (false, "Tỷ giá phải > 0.");

        // Guard LIVE zTemp.cs:30249-30334, 35088-35178: kiểm GovID & GovIDType
        if (!string.IsNullOrWhiteSpace(inv.GovId))
        {
            var govId = inv.GovId.Trim();
            var govIdType = (inv.GovIdType ?? "").Trim().ToUpperInvariant();
            if (!Regex.IsMatch(govId, @"^[a-zA-Z0-9]+$"))
                return (false, "Invoice_Invoice_SaveX_Input_InvalidGovIDCharacter: Số giấy tờ chỉ được chứa chữ và số.");
            if (govIdType == "CCCD")
            {
                if (govId.Length > 12) return (false, "Invoice_Invoice_SaveX_Input_InvalidGovIDLength: CCCD tối đa 12 ký tự.");
            }
            else if (govIdType == "HOCHIEU")
            {
                if (govId.Length > 20) return (false, "Invoice_Invoice_SaveX_Input_InvalidGovIDLength: Hộ chiếu tối đa 20 ký tự.");
            }
            else if (govIdType == "MADONVI")
            {
                if (govId.Length > 7) return (false, "Invoice_Invoice_SaveX_Input_InvalidGovIDLength: Mã đơn vị tối đa 7 ký tự.");
            }
            else
            {
                return (false, "Invoice_Invoice_SaveX_Input_InvalidGovIDType: Loại giấy tờ phải là CCCD, HOCHIEU hoặc MADONVI.");
            }
            inv.GovId = govId;
            inv.GovIdType = govIdType;
        }

        if (inv.VatRate < 0) return (false, "Thuế suất VAT không được âm.");
        return (true, "");
    }

    // Port 1:1 InvoiceHub.cs:4875-4972 (CheckInvoice78 — giới hạn độ dài trường theo Thông tư 78)
    public static (bool ok, string err) CheckInvoice78(Invoice inv, Nnt? seller)
    {
        static (bool, string) MaxLen(string col, string? val, int max)
        {
            if (string.IsNullOrEmpty(val)) return (true, "");
            var s = val.Trim();
            if (s.Length > max)
                return (false, $"Invoice_Invoice_CheckInvalid_{col}_Length_In_Range_(0_{max}): {col} vượt quá {max} ký tự.");
            return (true, "");
        }

        var checks = new[]
        {
            MaxLen("FormNo", inv.FormNo, 6),
            MaxLen("CustomerNNTName", inv.BuyerName, 400),
            MaxLen("CustomerNNTAddress", inv.BuyerAddress, 400),
            MaxLen("CustomerNNTPhone", inv.CustomerNntPhone, 20),
            MaxLen("CustomerNNTBankName", inv.CustomerNntBankName, 400),
            MaxLen("CustomerNNTEmail", inv.CustomerNntEmail, 50),
            MaxLen("CustomerNNTAccNo", inv.CustomerNntAccNo, 30),
            MaxLen("CustomerNNTBuyerName", inv.CustomerNntBuyerName, 400),
            MaxLen("CustomerMST", inv.BuyerMst, 14),
            MaxLen("InvoiceNo", inv.No, 8),
            MaxLen("EmailSend", inv.EmailSend, 50),
            MaxLen("CurrencyCode", inv.CurrencyCode, 3),
            MaxLen("MST", seller?.Mst, 14),
            MaxLen("NNTFullName", seller?.Name, 400),
            MaxLen("NNTFullAdress", seller?.Address, 400),
            MaxLen("NNTPhone", seller?.NntPhone, 20),
            MaxLen("NNTFax", seller?.NntFax, 20),
            MaxLen("NNTEmail", seller?.Email, 50),
            MaxLen("NNTWebsite", seller?.Website, 100),
            MaxLen("NNTAccNo", seller?.AccNo, 30),
            MaxLen("NNTBankName", seller?.BankName, 400)
        };
        foreach (var (ok, err) in checks)
            if (!ok) return (false, err);
        return (true, "");
    }

    // Công thức tính tiền/thuế 1:1:
    // - CKTM (FlagCKTM="1", invoice_CKTM.js:3408-3580, 4503-4558): DISCOUNT cộng DƯƠNG vào TotalValInvoice, TotalValDiscount, TotalValVAT và các bucket thuế suất!
    // - HĐ thường (FlagCKTM="0", invoice.js:3376-3460, 4477-4519): DISCOUNT TRỪ khỏi TotalValInvoice, TotalValVAT và các bucket thuế suất!
    // - HDBH (InvoiceType=="02GTTT" || "2", invoice_CKTM.js:7929-7963): TotalValVAT=0; nếu FlagGiamTru20 -> TotalGiamTru20 = TotalValInvoice * 0.01 * 0.20, TotalValPmt = TotalValInvoice - TotalGiamTru20 + TotalValFees.
    // - Guard LIVE zTemp.cs:34068-34127: kiểm khớp ValGoodsNotDeclareTax nếu client truyền khác tổng dòng KKKNT.
    private static (bool ok, string err, List<InvoiceDtl> cleanDetails) ApplyDetailsAndTotals(Invoice inv, List<InvoiceDtl>? details, bool isCktm)
    {
        var cleanDetails = new List<InvoiceDtl>();
        var isHdbh = inv.InvoiceType is "02GTTT" or "2";

        if (details != null && details.Count > 0)
        {
            int idx = 0, stt = 0;
            decimal totalValInvoice = 0m, sumDiscount = 0m, sumFees = 0m, sumTax = 0m;
            decimal vKkknt = 0m, vKct = 0m, v0 = 0m, v5 = 0m, t5 = 0m, v8 = 0m, t8 = 0m, v10 = 0m, t10 = 0m;
            decimal sumRawKkknt = 0m;

            foreach (var d in details)
            {
                var dtlType = string.IsNullOrWhiteSpace(d.InvoiceDtlType)
                    ? (isCktm ? InvoiceDtlTypes.Discount : InvoiceDtlTypes.Goods)
                    : d.InvoiceDtlType.Trim().ToUpperInvariant();
                if (!InvoiceDtlTypes.All.Contains(dtlType))
                    return (false, $"Loại dòng chi tiết không hợp lệ: {dtlType}.", cleanDetails);

                if (inv.SourceInvoiceCode != SourceInvoiceCodes.Adjust && dtlType == InvoiceDtlTypes.Goods && string.IsNullOrWhiteSpace(d.VatRateCode))
                    return (false, "Thuế suất chưa được chọn cho dòng hàng hóa.", cleanDetails);

                idx++;
                int lineStt = dtlType == InvoiceDtlTypes.Notes ? 0 : ++stt;
                var valInv = d.ValInvoice != 0
                    ? d.ValInvoice
                    : Math.Round(d.Qty * d.UnitPrice - d.ValDiscount, 2);
                var vatCode = string.IsNullOrWhiteSpace(d.VatRateCode)
                    ? (isHdbh ? "VATNULL" : "VAT10")
                    : d.VatRateCode.Trim().ToUpperInvariant();
                var vatRate = vatCode switch
                {
                    "KKKNT" or "VATNULL" or "KCT" or "VAT0" => 0m,
                    "VAT5" => 5m,
                    "VAT8" => 8m,
                    "VAT10" => 10m,
                    _ => d.VatRate >= 0 ? d.VatRate : 0m
                };
                if (isHdbh) vatRate = 0m;

                // FEES/PHI/NOTES không tính thuế GTGT (invoice.js:2820-2825, invoice_CKTM.js:2855-2859)
                var valTax = (dtlType is InvoiceDtlTypes.Fees or InvoiceDtlTypes.Phi or InvoiceDtlTypes.Notes || isHdbh)
                    ? 0m
                    : (d.ValTax != 0 ? d.ValTax : Math.Round(valInv * vatRate / 100m, 2));

                if (vatCode == "KKKNT" && dtlType != InvoiceDtlTypes.Notes && dtlType != InvoiceDtlTypes.Phi)
                    sumRawKkknt += valInv;

                if (dtlType == InvoiceDtlTypes.Notes)
                {
                    valTax = 0m;
                }
                else if (dtlType == InvoiceDtlTypes.Fees || dtlType == InvoiceDtlTypes.Phi)
                {
                    sumFees += valInv;
                    // Theo invoice_CKTM.js:3415-3420: FEES cộng vào TotalValFees (và không tính thuế), PHI không cộng vào TotalValInvoice
                }
                else if (dtlType == InvoiceDtlTypes.Discount)
                {
                    if (isCktm)
                    {
                        // CKTM (invoice_CKTM.js:3408-3412, 4503-4508): DISCOUNT cộng DƯƠNG!
                        totalValInvoice += valInv;
                        sumDiscount += Math.Abs(valInv);
                        sumTax += valTax;
                        AccumulateBucket(vatCode, valInv, valTax, ref vKkknt, ref vKct, ref v0, ref v5, ref t5, ref v8, ref t8, ref v10, ref t10);
                    }
                    else
                    {
                        // HĐ thường (invoice.js:3376-3460, 4477-4483): DISCOUNT TRỪ vào tiền hàng, tiền thuế và đúng bucket VAT!
                        var negVal = -Math.Abs(valInv);
                        var negTax = -Math.Abs(valTax);
                        totalValInvoice += negVal;
                        sumDiscount += Math.Abs(valInv);
                        sumTax += negTax;
                        AccumulateBucket(vatCode, negVal, negTax, ref vKkknt, ref vKct, ref v0, ref v5, ref t5, ref v8, ref t8, ref v10, ref t10);
                    }
                }
                else
                {
                    // GOODS / PROMOTION / VEHICLE / TRANSPORT / DIGITALTRANSPORT
                    totalValInvoice += valInv;
                    sumTax += valTax;
                    AccumulateBucket(vatCode, valInv, valTax, ref vKkknt, ref vKct, ref v0, ref v5, ref t5, ref v8, ref t8, ref v10, ref t10);
                }

                cleanDetails.Add(new InvoiceDtl
                {
                    Idx = idx,
                    Stt = lineStt,
                    InvoiceDtlType = dtlType,
                    ProductId = NullIfBlank(d.ProductId),
                    ProductName = NullIfBlank(d.ProductName),
                    InventoryCode = NullIfBlank(d.InventoryCode),
                    SpecCode = NullIfBlank(d.SpecCode),
                    SpecName = (d.SpecName ?? "").Trim(),
                    UnitCode = NullIfBlank(d.UnitCode),
                    UnitName = NullIfBlank(d.UnitName),
                    Qty = d.Qty,
                    UnitPrice = d.UnitPrice,
                    DiscountRate = d.DiscountRate,
                    ValDiscount = d.ValDiscount,
                    ValInvoice = valInv,
                    VatRateCode = vatCode,
                    VatRate = vatRate,
                    VatDesc = NullIfBlank(d.VatDesc) ?? vatCode switch { "VATNULL" or "KCT" => "KCT", "KKKNT" => "KKKNT", _ => $"{vatRate:0.##}%" },
                    ValTax = valTax,
                    ValAfterTax = Math.Round(valInv + valTax, 2),
                    InvoiceDcf1 = NullIfBlank(d.InvoiceDcf1),
                    InvoiceDcf2 = NullIfBlank(d.InvoiceDcf2),
                    InvoiceDcf3 = NullIfBlank(d.InvoiceDcf3),
                    InvoiceDcf4 = NullIfBlank(d.InvoiceDcf4),
                    InvoiceDcf5 = NullIfBlank(d.InvoiceDcf5),
                    Remark = NullIfBlank(d.Remark)
                });
            }

            // Guard LIVE zTemp.cs:34068-34127: nếu client gửi ValGoodsNotDeclareTax != 0 và không khớp tổng dòng KKKNT -> chặn
            if (inv.ValGoodsNotDeclareTax != 0m && inv.ValGoodsNotDeclareTax != sumRawKkknt && inv.ValGoodsNotDeclareTax != vKkknt)
                return (false, $"Invoice_InvoiceDtl_SaveX_Invalid_ValGoodsNotDeclareTax: ValGoodsNotDeclareTax ({inv.ValGoodsNotDeclareTax:0.##}) không khớp tổng dòng KKKNT ({sumRawKkknt:0.##}).", cleanDetails);

            inv.Amount = Math.Round(totalValInvoice, 2);
            inv.TotalValFees = Math.Round(sumFees, 2);
            inv.TotalValDiscount = Math.Round(sumDiscount, 2);
            var finalTax = isHdbh ? 0m : Math.Round(sumTax, 2);
            // Quan trọng: gán TotalValVatOverride = finalTax (kể cả 0m!) để KHÔNG bao giờ rơi ngược sang 10% với VAT0/KCT/KKKNT
            inv.TotalValVatOverride = finalTax;
            inv.ValGoodsNotDeclareTax = Math.Round(vKkknt, 2);
            inv.ValGoodsNotTaxable = Math.Round(vKct, 2);
            inv.ValGoodsNotChargeTax = Math.Round(v0, 2);
            inv.ValGoodsVat5 = Math.Round(v5, 2); inv.ValVat5 = Math.Round(t5, 2);
            inv.ValGoodsVat8 = Math.Round(v8, 2); inv.ValVat8 = Math.Round(t8, 2);
            inv.ValGoodsVat10 = Math.Round(v10, 2); inv.ValVat10 = Math.Round(t10, 2);

            if (isHdbh && inv.FlagGiamTru20)
            {
                inv.TotalGiamTru20 = Math.Round(inv.Amount * 0.01m * 0.20m, 2);
                inv.TotalValPmt = Math.Round(inv.Amount - inv.TotalGiamTru20 + inv.TotalValFees, 2);
            }
            else
            {
                inv.TotalGiamTru20 = 0m;
                inv.TotalValPmt = Math.Round(inv.Amount + finalTax + inv.TotalValFees, 2);
            }
        }
        else
        {
            if (inv.Amount <= 0 && inv.InvoiceAdjType != InvoiceAdjTypes.Info)
                return (false, "Tiền hàng phải > 0 (hoặc chọn loại điều chỉnh thông tin ADJ_INFO).", cleanDetails);
            var computedVat = isHdbh ? 0m : Math.Round(inv.Amount * inv.VatRate / 100m, 0);
            inv.TotalValVatOverride = computedVat;
            if (isHdbh && inv.FlagGiamTru20)
            {
                inv.TotalGiamTru20 = Math.Round(inv.Amount * 0.01m * 0.20m, 2);
                inv.TotalValPmt = Math.Round(inv.Amount - inv.TotalGiamTru20 + inv.TotalValFees, 2);
            }
            else
            {
                inv.TotalGiamTru20 = 0m;
                var discountSubtract = isCktm ? 0m : inv.TotalValDiscount;
                inv.TotalValPmt = Math.Round(inv.Amount + computedVat + inv.TotalValFees - discountSubtract, 2);
            }
        }

        return (true, "", cleanDetails);
    }

    private static void AccumulateBucket(
        string vatCode, decimal val, decimal tax,
        ref decimal vKkknt, ref decimal vKct, ref decimal v0,
        ref decimal v5, ref decimal t5, ref decimal v8, ref decimal t8, ref decimal v10, ref decimal t10)
    {
        switch (vatCode)
        {
            case "KKKNT": vKkknt += val; break;
            case "VATNULL":
            case "KCT": vKct += val; break;
            case "VAT0": v0 += val; break;
            case "VAT5": v5 += val; t5 += tax; break;
            case "VAT8": v8 += val; t8 += tax; break;
            case "VAT10": v10 += val; t10 += tax; break;
        }
    }

    // API cho hệ ngoài (MiniService, DMS...) đẩy hóa đơn: tự tạo/đăng ký NNT bên bán → tạo HĐ → truyền TCT.
    public async Task<(bool ok, string msg, string? tctCode, string status, int id)> ExternalIssueAsync(
        string sellerMst, string? sellerName, string buyerName, string? buyerMst, string? buyerAddress, decimal amount, decimal? vatRate, string? docRef, List<ExtInvoiceLine>? lines = null)
    {
        sellerMst = (sellerMst ?? "").Trim();
        if (sellerMst.Length == 0) return (false, "Thiếu MST người bán.", null, "", 0);
        if (amount <= 0) return (false, "Tiền hàng phải > 0.", null, "", 0);
        if (vatRate < 0) return (false, "Thuế suất VAT không được âm.", null, "", 0);
        var (lok, lerr, details) = ExternalLines(lines, amount);
        if (!lok) return (false, lerr, null, "", 0);
        docRef = NullIfBlank(docRef);
        var nnt = await db.Nnts.FirstOrDefaultAsync(n => n.Mst == sellerMst);
        if (nnt == null)
        {
            nnt = new Nnt { Mst = sellerMst, Name = sellerName ?? sellerMst };
            db.Nnts.Add(nnt); await db.SaveChangesAsync();
        }
        if (nnt.RegStatus != RegStatus.Registered)
        {
            var (rok, rmsg) = await RegisterNntAsync(nnt.Id);
            if (!rok) return (false, "Đăng ký NNT thất bại: " + rmsg, null, "", 0);
        }
        var draft = new Invoice { Amount = amount, VatRate = vatRate ?? 10 };
        var (dok, derr, clean) = ApplyDetailsAndTotals(draft, details, isCktm: false);
        if (!dok) return (false, derr, null, "", 0);

        var inv = docRef == null ? null : await db.Invoices.Include(i => i.Details).FirstOrDefaultAsync(i => i.NntId == nnt.Id && i.ExternalRef == docRef);
        if (inv is { Status: InvoiceStatus.Cancelled })
        {
            inv.ExternalRef = $"{docRef}#huy-{inv.Id}";   // hóa đơn cũ đã hủy thì được phát hành lại cho chứng từ này
            await db.SaveChangesAsync();
            inv = null;
        }
        if (inv is { Status: InvoiceStatus.Accepted or InvoiceStatus.Sent } && (inv.Amount != draft.Amount || inv.VatAmount != draft.VatAmount))
            return (false, $"Chứng từ {docRef} đã có hóa đơn {inv.Symbol}-{inv.No} với số tiền {inv.Total:N0}đ, khác lần gửi này ({draft.Total:N0}đ). Hãy điều chỉnh hoặc hủy hóa đơn cũ.", inv.TctCode, inv.Status.ToString(), inv.Id);
        if (inv is { Status: InvoiceStatus.Accepted }) return (true, "Chứng từ này đã có hóa đơn.", inv.TctCode, inv.Status.ToString(), inv.Id);
        if (inv == null)
        {
            inv = new Invoice
            {
                NntId = nnt.Id, Symbol = "1C" + DateTime.Today.ToString("yy") + "TAA", ExternalRef = docRef,
                No = (await db.Invoices.CountAsync(i => i.NntId == nnt.Id) + 1).ToString("D8"), IssuedDate = DateTime.Today, Status = InvoiceStatus.Draft
            };
            db.Invoices.Add(inv);
        }
        if (inv.Status != InvoiceStatus.Sent)   // nháp mới, hoặc bị từ chối rồi gửi lại với số liệu đã sửa
        {
            inv.BuyerName = buyerName ?? ""; inv.BuyerMst = buyerMst; inv.BuyerAddress = buyerAddress;
            inv.Amount = draft.Amount; inv.VatRate = draft.VatRate; inv.TotalValVatOverride = draft.TotalValVatOverride; inv.TotalValPmt = draft.TotalValPmt;
            inv.ValGoodsNotChargeTax = draft.ValGoodsNotChargeTax; inv.ValGoodsVat5 = draft.ValGoodsVat5; inv.ValVat5 = draft.ValVat5;
            inv.ValGoodsVat8 = draft.ValGoodsVat8; inv.ValVat8 = draft.ValVat8; inv.ValGoodsVat10 = draft.ValGoodsVat10; inv.ValVat10 = draft.ValVat10;
            db.InvoiceDtls.RemoveRange(inv.Details); inv.Details = clean;
        }
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException) when (docRef != null)
        {
            // Hai yêu cầu cùng docRef đến một lúc: chỉ mục duy nhất giữ lại một, bên thua trả hóa đơn của bên thắng.
            db.ChangeTracker.Clear();
            var won = await db.Invoices.FirstOrDefaultAsync(i => i.NntId == nnt.Id && i.ExternalRef == docRef);
            if (won == null) throw;
            return (won.Status == InvoiceStatus.Accepted, "Chứng từ này đang được phát hành ở yêu cầu khác.", won.TctCode, won.Status.ToString(), won.Id);
        }
        var (tok, tmsg) = await TransmitAsync(inv.Id);
        var fresh = await db.Invoices.FirstOrDefaultAsync(i => i.Id == inv.Id);
        return (tok, tmsg, fresh?.TctCode, (fresh?.Status ?? InvoiceStatus.Draft).ToString(), inv.Id);
    }

    /// <summary>Dòng hàng từ hệ ngoài. Nơi gọi cũ gửi dòng không có thành tiền và không cộng khớp hóa đơn: bỏ dòng, giữ cách tính theo tổng.</summary>
    private static (bool ok, string err, List<InvoiceDtl>? details) ExternalLines(List<ExtInvoiceLine>? lines, decimal amount)
    {
        if (lines is not { Count: > 0 }) return (true, "", null);
        var rows = lines.Select(l => (l, val: l.Amount ?? Math.Round((l.Quantity ?? 1) * (l.UnitPrice ?? 0) * (l.Factor ?? 1), 2))).ToList();
        if (Math.Abs(rows.Sum(r => r.val) - amount) > 1)
            return lines.Any(l => l.Amount == null) ? (true, "", null) : (false, $"Tổng các dòng ({rows.Sum(r => r.val):N0}đ) không khớp tiền hàng ({amount:N0}đ).", null);
        var bad = rows.FirstOrDefault(r => r.l.VatRate is not (0 or 5 or 8 or 10)).l;
        if (bad != null) return (false, $"Dòng \"{bad.Name}\": thuế suất phải là 0, 5, 8 hoặc 10%.", null);
        return (true, "", rows.Select(r => new InvoiceDtl
        {
            SpecName = r.l.Name ?? "", ProductName = r.l.Name, UnitName = r.l.UnitName, Qty = r.l.Quantity ?? 1, UnitPrice = r.l.UnitPrice ?? r.val,
            ValInvoice = r.val, VatRateCode = $"VAT{r.l.VatRate:0}", VatRate = r.l.VatRate!.Value, ValTax = r.l.VatRate == 0 ? 0 : r.l.VatAmount ?? 0
        }).ToList());
    }

    // Truyền hóa đơn tới TCT — mô phỏng round-trip: gửi (Out) → TCT kiểm tra → phản hồi (In 202/204).
    public async Task<(bool ok, string msg)> TransmitAsync(int invoiceId)
    {
        var inv = await db.Invoices.Include(i => i.Nnt).FirstOrDefaultAsync(i => i.Id == invoiceId);
        if (inv == null) return (false, "Không tìm thấy hóa đơn.");
        if (inv.IsLocked) return (false, "ERR_INVOICE_LOCKED: Hóa đơn thuộc kỳ kê khai đã khóa, không thể ký & gửi TCT.");
        if (inv.Status is InvoiceStatus.Accepted or InvoiceStatus.Cancelled) return (false, "Hóa đơn đã ở trạng thái cuối, không truyền lại.");
        if (inv.Nnt == null || inv.Nnt.RegStatus != RegStatus.Registered)
            return (false, "Người bán chưa đăng ký với cơ quan thuế — không thể truyền.");

        inv.Status = InvoiceStatus.Sent; inv.SentAt = DateTime.UtcNow; inv.RejectReason = null;

        // P0-5: cổng CQT thật (TVAN_GATEWAY_URL) → HTTP POST thật; chưa cấu hình → mô phỏng có kiểm soát / PENDING_GATEWAY.
        var gwUrl = GwEnv("TVAN_GATEWAY_URL");
        if (gwUrl != null)
        {
            var xml = BuildInvoiceXml(inv);
            var mtd = $"TD200_{inv.Id}_{inv.InvoiceCode ?? inv.No}";
            db.Messages.Add(new TranMessage { InvoiceId = inv.Id, NntId = inv.NntId, Type = MsgType.SendInvoice, Dir = MsgDir.Out, Code = "200", Text = $"[GATEWAY THẬT] POST {gwUrl} · HĐ {inv.Symbol}-{inv.No}, tổng {inv.Total:N0}đ" });
            var gw = await PostGatewayAsync(gwUrl, xml, mtd);
            inv.TctRefNo = mtd;
            if (!gw.Ok)
            {
                inv.TctMaLoi = gw.Status > 0 ? gw.Status.ToString() : "GW_ERR";
                inv.TctChapNhan = "0";
                inv.TctLyDo = $"Gateway CQT lỗi: {gw.Error}";
                db.Messages.Add(new TranMessage { InvoiceId = inv.Id, NntId = inv.NntId, Type = MsgType.SendInvoice, Dir = MsgDir.In, Code = inv.TctMaLoi, Text = $"[GATEWAY THẬT] HTTP {gw.Status}: {gw.Error}" });
                await db.SaveChangesAsync();
                return (false, $"Không truyền được tới cổng CQT (HTTP {gw.Status}): {gw.Error}. Hóa đơn giữ trạng thái 'Sent', có thể truyền lại.");
            }
            var respCode = ExtractXmlTag(gw.Body, "MLTDiep");
            var mcc = ExtractXmlTag(gw.Body, "MCCQT");
            if (respCode == "204")
            {
                var why = ExtractXmlTag(gw.Body, "MTa") ?? ExtractXmlTag(gw.Body, "LDo") ?? "CQT từ chối";
                inv.Status = InvoiceStatus.Rejected; inv.RejectReason = why;
                inv.TctChapNhan = "0"; inv.TctMaLoi = "204"; inv.TctLyDo = why;
                db.Messages.Add(new TranMessage { InvoiceId = inv.Id, NntId = inv.NntId, Type = MsgType.SendInvoice, Dir = MsgDir.In, Code = "204", Text = $"[GATEWAY THẬT] CQT từ chối: {why}" });
                await db.SaveChangesAsync();
                return (false, $"CQT từ chối: {why}");
            }
            if (respCode == "202" && !string.IsNullOrWhiteSpace(mcc))
            {
                inv.Status = InvoiceStatus.Accepted; inv.TctCode = mcc;
                inv.TctChapNhan = "1"; inv.TctMaLoi = null; inv.TctLyDo = "CQT cấp mã (gateway thật)"; inv.TctCachXuLy = null;
                db.Messages.Add(new TranMessage { InvoiceId = inv.Id, NntId = inv.NntId, Type = MsgType.SendInvoice, Dir = MsgDir.In, Code = "202", Text = $"[GATEWAY THẬT] CQT cấp mã: {mcc}" });
                await db.SaveChangesAsync();
                return (true, $"Cơ quan thuế đã tiếp nhận. Mã tra cứu: {mcc}");
            }
            inv.TctChapNhan = null; inv.TctLyDo = $"Đã gửi gateway (HTTP {gw.Status}), chờ phản hồi mã CQT";
            db.Messages.Add(new TranMessage { InvoiceId = inv.Id, NntId = inv.NntId, Type = MsgType.SendInvoice, Dir = MsgDir.In, Code = gw.Status.ToString(), Text = $"[GATEWAY THẬT] HTTP {gw.Status} — chưa có mã 202/204, chờ CQT phản hồi" });
            await db.SaveChangesAsync();
            return (true, $"Đã gửi tới cổng CQT (HTTP {gw.Status}); đang chờ CQT cấp mã (trạng thái Sent).");
        }

        if (!SimulationAllowed())
        {
            inv.TctLyDo = "PENDING_GATEWAY: chưa cấu hình TVAN_GATEWAY_URL và đã tắt mô phỏng (TVAN_ALLOW_SIMULATION=false)";
            db.Messages.Add(new TranMessage { InvoiceId = inv.Id, NntId = inv.NntId, Type = MsgType.SendInvoice, Dir = MsgDir.Out, Code = "200", Text = "PENDING_GATEWAY — chưa gửi tới CQT" });
            await db.SaveChangesAsync();
            return (false, "PENDING_GATEWAY: chưa cấu hình TVAN_GATEWAY_URL nên chưa truyền tới CQT.");
        }
        db.Messages.Add(new TranMessage { InvoiceId = inv.Id, NntId = inv.NntId, Type = MsgType.SendInvoice, Dir = MsgDir.Out, Code = "300", Text = $"[MÔ PHỎNG – PENDING_GATEWAY] Gửi HĐ {inv.Symbol}-{inv.No}, tổng {inv.Total:N0}đ" });

        // TCT giả lập kiểm tra hợp lệ (chế độ mô phỏng, KHÔNG phải mã CQT thật)
        string? reject = null;
        if (string.IsNullOrWhiteSpace(inv.BuyerName)) reject = "Thiếu tên người mua";
        else if (inv.Total <= 0) reject = "Tổng tiền không hợp lệ";
        else if (!string.IsNullOrWhiteSpace(inv.BuyerMst) && new string(inv.BuyerMst.Where(char.IsDigit).ToArray()).Length is not (10 or 13 or 14))
            reject = "MST người mua sai định dạng";

        if (reject == null)
        {
            inv.Status = InvoiceStatus.Accepted;
            inv.TctCode = await GenCodeAsync();
            inv.TctRefNo = $"TCT{DateTime.UtcNow:yyyyMMddHHmmss}{_rng.Next(100, 999)}";
            inv.TctChapNhan = "1";
            inv.TctMaLoi = null;
            inv.TctLyDo = "[MÔ PHỎNG – PENDING_GATEWAY] Hợp lệ, mã nội bộ mô phỏng (không phải mã CQT thật)";
            inv.TctCachXuLy = null;
            db.Messages.Add(new TranMessage { InvoiceId = inv.Id, NntId = inv.NntId, Type = MsgType.SendInvoice, Dir = MsgDir.In, Code = "202", Text = $"[MÔ PHỎNG] Mã nội bộ: {inv.TctCode}" });
            await db.SaveChangesAsync();
            return (true, $"Cơ quan thuế đã tiếp nhận. Mã tra cứu: {inv.TctCode} (chế độ mô phỏng, chưa cấu hình TVAN_GATEWAY_URL)");
        }
        inv.Status = InvoiceStatus.Rejected; inv.RejectReason = reject;
        inv.TctRefNo = $"TCT{DateTime.UtcNow:yyyyMMddHHmmss}{_rng.Next(100, 999)}";
        inv.TctChapNhan = "0";
        inv.TctMaLoi = "204";
        inv.TctLyDo = reject;
        inv.TctCachXuLy = "Kiểm tra lại thông tin hóa đơn và truyền lại.";
        db.Messages.Add(new TranMessage { InvoiceId = inv.Id, NntId = inv.NntId, Type = MsgType.SendInvoice, Dir = MsgDir.In, Code = "204", Text = $"TCT từ chối: {reject}" });
        await db.SaveChangesAsync();
        return (false, $"TCT từ chối: {reject}");
    }

    public async Task<(bool ok, string msg)> CancelAsync(int invoiceId)
    {
        var inv = await db.Invoices.FirstOrDefaultAsync(i => i.Id == invoiceId);
        if (inv == null) return (false, "Không tìm thấy.");
        if (inv.Status != InvoiceStatus.Accepted) return (false, "Chỉ hủy được hóa đơn đã được chấp nhận.");
        // QĐ 1450: hủy / thông báo sai sót dùng thông điệp mã 300 (04/SS-HDDT); KHÔNG ghi 202.
        var reason = string.IsNullOrWhiteSpace(inv.DeleteReason) ? "Hủy hóa đơn theo đề nghị của người bán" : inv.DeleteReason!;
        var nntForXml = await db.Nnts.FirstOrDefaultAsync(n => n.Id == inv.NntId);
        inv.Nnt ??= nntForXml;
        var ssXml = BuildErrorNoticeXml(inv, reason, "1");
        inv.Status = InvoiceStatus.Cancelled;
        var digest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(ssXml)))[..16].ToLowerInvariant();
        var gwUrl = GwEnv("TVAN_GATEWAY_URL");
        if (gwUrl == null)
        {
            db.Messages.Add(new TranMessage { InvoiceId = inv.Id, NntId = inv.NntId, Type = MsgType.CancelInvoice, Dir = MsgDir.Out, Code = "300", Text = $"PENDING_GATEWAY — 04/SS-HDDT (TDiep 300) đã sinh, chưa gửi CQT · sha256={digest}" });
            await db.SaveChangesAsync();
            return (true, "Đã hủy hóa đơn (thông báo tới cơ quan thuế). PENDING_GATEWAY: đã sinh 04/SS-HDDT mã 300 nhưng chưa cấu hình TVAN_GATEWAY_URL nên chưa gửi CQT.");
        }
        db.Messages.Add(new TranMessage { InvoiceId = inv.Id, NntId = inv.NntId, Type = MsgType.CancelInvoice, Dir = MsgDir.Out, Code = "300", Text = $"[GATEWAY THẬT] POST 04/SS-HDDT (TDiep 300) · sha256={digest}" });
        var gw = await PostGatewayAsync(gwUrl, ssXml, $"TD300_{inv.Id}_{DateTime.UtcNow:yyyyMMddHHmmss}");
        var rc = gw.Ok ? ExtractXmlTag(gw.Body, "MLTDiep") : null;
        db.Messages.Add(new TranMessage { InvoiceId = inv.Id, NntId = inv.NntId, Type = MsgType.CancelInvoice, Dir = MsgDir.In, Code = rc ?? (gw.Status > 0 ? gw.Status.ToString() : "GW_ERR"), Text = gw.Ok ? $"[GATEWAY THẬT] HTTP {gw.Status} phản hồi CQT" : $"[GATEWAY THẬT] Lỗi HTTP {gw.Status}: {gw.Error}" });
        await db.SaveChangesAsync();
        return (true, gw.Ok ? "Đã hủy hóa đơn và gửi 04/SS-HDDT (mã 300) tới cổng CQT." : $"Đã hủy hóa đơn nội bộ nhưng gửi cổng CQT lỗi: {gw.Error}");
    }

    public Task<List<TranMessage>> MessagesAsync(int invoiceId) =>
        db.Messages.AsNoTracking().Where(m => m.InvoiceId == invoiceId).OrderBy(m => m.Id).ToListAsync();

    public Task<Invoice?> LookupByCodeAsync(string tctCode)
    {
        var key = (tctCode ?? "").Trim();
        return db.Invoices.IgnoreQueryFilters()
          .Include(i => i.Nnt)
          .Include(i => i.Details)
          .FirstOrDefaultAsync(i => i.TctCode == key && i.Status == InvoiceStatus.Accepted);
    }

    private async Task<string> GenCodeAsync()
    {
        for (int i = 0; i < 12; i++)
        {
            var code = "00" + DateTime.Now.ToString("yyMMdd") + _rng.Next(100000000, 999999999).ToString();
            if (!await db.Invoices.IgnoreQueryFilters().AnyAsync(x => x.TctCode == code)) return code;
        }
        return "00" + Guid.NewGuid().ToString("N")[..16];
    }

    public async Task<List<TvanTransmissionQueueItem>> GetHiloQueueAsync(string? status = null, string? responseCode = null)
    {
        var query = db.TvanTransmissionQueue.AsQueryable();
        if (!string.IsNullOrWhiteSpace(status))
        {
            var st = status.Trim().ToUpperInvariant();
            query = query.Where(x => x.Status == st);
        }
        if (!string.IsNullOrWhiteSpace(responseCode))
        {
            var rc = responseCode.Trim();
            query = query.Where(x => x.ResponseCode == rc);
        }
        return await query.OrderByDescending(x => x.Id).Take(200).AsNoTracking().ToListAsync();
    }

    public async Task<(bool ok, string msg, TvanTransmissionQueueItem? item)> PushToHiloQueueAsync(
        int invoiceId, string messageType = "200", string? hiloEndpoint = null, string? simulateCode = null, string? actor = null)
    {
        var inv = await db.Invoices.Include(i => i.Nnt).Include(i => i.Details).FirstOrDefaultAsync(i => i.Id == invoiceId);
        if (inv == null) return (false, "Không tìm thấy hóa đơn để truyền Hilo CQT.", null);

        var msgType = string.IsNullOrWhiteSpace(messageType) ? "200" : messageType.Trim();
        var signedXml = BuildInvoiceXml(inv);
        var sigValid = VerifyXmlXAdesSignature(signedXml);
        var digestHex = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(signedXml))).ToLowerInvariant();
        var mtdiep = $"TD{msgType}_{DateTime.UtcNow:yyyyMMddHHmmss}_{inv.Id}";
        var endpoint = string.IsNullOrWhiteSpace(hiloEndpoint)
            ? (Environment.GetEnvironmentVariable("HILO_UAT_URL") ?? "https://tvandemo.hilo.com.vn/api/v2/tt78/transmit")
            : hiloEndpoint.Trim();

        var expectedCode = (simulateCode ?? "").Trim();
        if (expectedCode is not ("202" or "203" or "204" or "301"))
        {
            expectedCode = msgType switch
            {
                "203" => "203",
                "300" => "301",
                _ => string.IsNullOrWhiteSpace(inv.BuyerName) || inv.Total <= 0 ? "204" : "202"
            };
        }

        var item = new TvanTransmissionQueueItem
        {
            InvoiceId = inv.Id,
            NntId = inv.NntId,
            Mst = inv.Nnt?.Mst ?? "",
            InvoiceCode = inv.InvoiceCode ?? $"INV-{inv.Id}",
            Symbol = inv.Symbol,
            InvoiceNo = inv.No,
            MessageType = msgType,
            ResponseCode = expectedCode,
            MTDiep = mtdiep,
            HiloEndpoint = endpoint,
            AttemptCount = 1,
            MaxAttempts = 3,
            DigestSha256 = digestHex,
            SignatureValid = sigValid,
            LastAttemptAt = DateTime.UtcNow
        };

        var realGw = await ApplyHiloGatewayAsync(item, inv, signedXml, actor, hiloEndpoint);
        if (!realGw)
        {
            if (!SimulationAllowed())
            {
                item.Status = "PENDING_GATEWAY";
                item.ResponseCode = "";
                item.ResponseDetail = "PENDING_GATEWAY: chưa cấu hình HILO_API_URL, mô phỏng đã tắt — chưa gửi tới Hilo/CQT";
                item.NextRetryAt = null;
            }
            else
            {
                ApplyHiloResponseOutcome(item, inv, expectedCode, actor);
                item.ResponseDetail = "[MÔ PHỎNG – PENDING_GATEWAY] " + item.ResponseDetail;
            }
        }
        db.TvanTransmissionQueue.Add(item);
        await db.SaveChangesAsync();

        var tag = realGw ? "[GATEWAY THẬT] " : (item.Status == "PENDING_GATEWAY" ? "" : "[MÔ PHỎNG – PENDING_GATEWAY] ");
        var summaryMsg = item.Status == "PENDING_GATEWAY"
            ? "PENDING_GATEWAY: chưa cấu hình HILO_API_URL — chưa truyền Hilo/CQT."
            : item.ResponseCode == "204"
                ? $"{tag}Hilo CQT trả mã 204 — Đã đưa vào hàng đợi Retry ({item.NextRetryAt:HH:mm:ss} UTC)."
                : item.Status == "SENT"
                    ? $"{tag}Đã gửi Hilo/CQT, chờ mã phản hồi nghiệp vụ."
                    : $"{tag}Đã truyền Hilo CQT (Mã {item.ResponseCode} · XAdES-BES {(sigValid ? "Hợp lệ" : "Lỗi")}).";
        return (true, summaryMsg, item);
    }

    public async Task<(bool ok, string msg, TvanTransmissionQueueItem? item)> RetryHiloQueueItemAsync(int queueId, string? actor = null)
    {
        var item = await db.TvanTransmissionQueue.FirstOrDefaultAsync(x => x.Id == queueId);
        if (item == null) return (false, "Không tìm thấy thông điệp trong hàng đợi truyền nhận.", null);
        if (item.Status == "ACCEPTED")
            return (true, $"Thông điệp {item.MTDiep} đã được CQT chấp nhận ({item.ResponseCode}).", item);

        Invoice? inv = item.InvoiceId.HasValue
            ? await db.Invoices.Include(i => i.Nnt).Include(i => i.Details).FirstOrDefaultAsync(i => i.Id == item.InvoiceId.Value)
            : null;

        item.AttemptCount += 1;
        item.LastAttemptAt = DateTime.UtcNow;

        if (inv != null)
        {
            var signedXml = BuildInvoiceXml(inv);
            item.SignatureValid = VerifyXmlXAdesSignature(signedXml);
            item.DigestSha256 = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(signedXml))).ToLowerInvariant();
        }

        // On retry, resolve 204 transient issues to 202/203/301 if data is valid, else fail permanently after MaxAttempts
        var targetCode = item.MessageType switch
        {
            "203" => "203",
            "300" => "301",
            _ => (inv != null && string.IsNullOrWhiteSpace(inv.BuyerName)) ? "204" : "202"
        };

        var retryReal = inv != null && await ApplyHiloGatewayAsync(item, inv, BuildInvoiceXml(inv), actor, null);
        if (!retryReal)
        {
            ApplyHiloResponseOutcome(item, inv, targetCode, actor);
            item.ResponseDetail = "[MÔ PHỎNG – PENDING_GATEWAY] " + item.ResponseDetail;
        }
        await db.SaveChangesAsync();
        return (item.Status == "ACCEPTED", $"Retry lần {item.AttemptCount}: {item.ResponseDetail}", item);
    }

    public async Task<(int retried, int accepted, int failed, List<TvanTransmissionQueueItem> items)> RetryAllHiloQueueAsync(string? actor = null)
    {
        var pending = await db.TvanTransmissionQueue
            .Where(x => x.Status == "QUEUED" || x.Status == "RETRY_SCHEDULED")
            .OrderBy(x => x.Id)
            .AsNoTracking().ToListAsync();

        int accepted = 0, failed = 0;
        foreach (var q in pending)
        {
            var (ok, _, _) = await RetryHiloQueueItemAsync(q.Id, actor);
            if (ok) accepted++;
            else failed++;
        }
        return (pending.Count, accepted, failed, pending);
    }

    // ===== P0-5: truyền nhận thật tới cổng CQT / Hilo / EFY =====
    private static readonly HttpClient _gwHttp = new() { Timeout = TimeSpan.FromSeconds(30) };

    private sealed record GatewayResult(bool Ok, int Status, string Body, string? Error);

    private static string? GwEnv(string key)
    {
        var v = Environment.GetEnvironmentVariable(key);
        return string.IsNullOrWhiteSpace(v) ? null : v.Trim();
    }

    /// <summary>Mô phỏng chỉ được phép khi chưa cấu hình cổng; đặt TVAN_ALLOW_SIMULATION=false để tắt hẳn.</summary>
    private static bool SimulationAllowed()
    {
        var v = GwEnv("TVAN_ALLOW_SIMULATION");
        return !(string.Equals(v, "false", StringComparison.OrdinalIgnoreCase) || v == "0");
    }

    private static string? ExtractXmlTag(string? body, string tag)
    {
        if (string.IsNullOrWhiteSpace(body)) return null;
        var m = Regex.Match(body, $"<(?:[\\w-]+:)?{Regex.Escape(tag)}>\\s*([^<]*?)\\s*</", RegexOptions.CultureInvariant);
        return m.Success && m.Groups[1].Value.Length > 0 ? m.Groups[1].Value : null;
    }

    private static async Task<GatewayResult> PostGatewayAsync(string url, string xml, string mtdiep)
    {
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(xml, Encoding.UTF8, "application/xml")
            };
            req.Headers.TryAddWithoutValidation("X-MTDiep", mtdiep);
            var token = GwEnv("TVAN_GATEWAY_TOKEN");
            if (token != null) req.Headers.TryAddWithoutValidation("Authorization", "Bearer " + token);
            using var resp = await _gwHttp.SendAsync(req);
            var body = await resp.Content.ReadAsStringAsync();
            return new GatewayResult(resp.IsSuccessStatusCode, (int)resp.StatusCode, body,
                resp.IsSuccessStatusCode ? null : $"{resp.ReasonPhrase}: {(body.Length > 300 ? body[..300] : body)}");
        }
        catch (Exception ex)
        {
            return new GatewayResult(false, 0, "", ex.Message);
        }
    }

    /// <summary>Gửi thật tới Hilo/CQT khi HILO_API_URL được cấu hình. Trả false nếu chưa cấu hình (dùng mô phỏng / PENDING_GATEWAY).</summary>
    private async Task<bool> ApplyHiloGatewayAsync(TvanTransmissionQueueItem item, Invoice? inv, string signedXml, string? actor, string? endpointOverride)
    {
        var apiUrl = GwEnv("HILO_API_URL");
        if (apiUrl == null) return false;
        var url = string.IsNullOrWhiteSpace(endpointOverride) ? apiUrl : endpointOverride.Trim();
        item.HiloEndpoint = url;
        var gw = await PostGatewayAsync(url, signedXml, item.MTDiep);
        if (!gw.Ok)
        {
            ApplyHiloResponseOutcome(item, inv, "204", actor);
            item.LastHttpStatus = gw.Status;
            item.LastError = $"HTTP {gw.Status}: {gw.Error}";
            item.ResponseDetail = $"[GATEWAY THẬT] {item.LastError} — {item.Status} (lần {item.AttemptCount}/{item.MaxAttempts})";
            return true;
        }
        var code = ExtractXmlTag(gw.Body, "MLTDiep");
        var mcc = ExtractXmlTag(gw.Body, "MCCQT");
        var knownCode = code is "202" or "203" or "204" or "301";
        var awaitingMcc = code == "202" && inv != null && string.IsNullOrWhiteSpace(mcc) && string.IsNullOrWhiteSpace(inv.TctCode);
        if (!knownCode || awaitingMcc)
        {
            item.ResponseCode = "";
            item.Status = "SENT";
            item.NextRetryAt = null;
            item.LastError = null;
            item.LastHttpStatus = gw.Status;
            item.ResponseDetail = $"[GATEWAY THẬT] HTTP {gw.Status} — chưa có mã phản hồi nghiệp vụ hợp lệ, chờ CQT";
            return true;
        }
        if (code == "202" && inv != null && !string.IsNullOrWhiteSpace(mcc)) inv.TctCode = mcc;
        ApplyHiloResponseOutcome(item, inv, code!, actor);
        item.LastHttpStatus = gw.Status;
        item.ResponseDetail = "[GATEWAY THẬT] " + item.ResponseDetail;
        return true;
    }

    private void ApplyHiloResponseOutcome(TvanTransmissionQueueItem item, Invoice? inv, string code, string? actor)
    {
        item.ResponseCode = code;
        if (code == "204")
        {
            item.LastHttpStatus = 422;
            item.Status = item.AttemptCount >= item.MaxAttempts ? "FAILED" : "RETRY_SCHEDULED";
            var backoffSec = (int)Math.Pow(2, item.AttemptCount) * 30;
            item.NextRetryAt = item.Status == "RETRY_SCHEDULED" ? DateTime.UtcNow.AddSeconds(backoffSec) : null;
            item.LastError = "204 — CQT UAT chưa chấp nhận, cần kiểm tra hoặc thử lại";
            item.ResponseDetail = $"204 — {item.Status} (lần {item.AttemptCount}/{item.MaxAttempts})";
            if (inv != null)
            {
                inv.TctMaLoi = "204";
                inv.TctChapNhan = "0";
                inv.TctLyDo = item.LastError;
                db.Messages.Add(new TranMessage
                {
                    InvoiceId = inv.Id, NntId = inv.NntId, Type = MsgType.SendInvoice, Dir = MsgDir.In,
                    Code = "204", Text = $"[Hilo Retry #{item.AttemptCount}] {item.LastError}"
                });
            }
            return;
        }

        item.LastHttpStatus = 200;
        item.Status = "ACCEPTED";
        item.NextRetryAt = null;
        item.LastError = null;
        item.ResponseDetail = code switch
        {
            "203" => $"203 — CQT tiếp nhận chuyển dữ liệu hóa đơn không mã ({item.MTDiep})",
            "301" => $"301 — CQT tiếp nhận Thông báo sai sót mẫu 04/SS-HĐĐT ({item.MTDiep})",
            _ => $"202 — Hilo CQT cấp mã xác thực TT78 2.1.0 ({item.MTDiep})"
        };

        if (inv != null)
        {
            inv.Status = InvoiceStatus.Accepted;
            if (string.IsNullOrWhiteSpace(inv.TctCode) && code == "202")
                inv.TctCode = "00" + DateTime.UtcNow.ToString("yyMMdd") + _rng.Next(100000000, 999999999);
            inv.TctRefNo = item.MTDiep;
            inv.TctChapNhan = "1";
            inv.TctMaLoi = null;
            inv.TctLyDo = item.ResponseDetail;
            inv.LogLuBy = string.IsNullOrWhiteSpace(actor) ? "hilo-tvan" : actor.Trim();
            inv.LogLuDTimeUtc = DateTime.UtcNow;
            db.Messages.Add(new TranMessage
            {
                InvoiceId = inv.Id, NntId = inv.NntId,
                Type = code == "301" ? MsgType.CancelInvoice : MsgType.SendInvoice,
                Dir = MsgDir.In,
                Code = code,
                Text = item.ResponseDetail
            });
        }
    }

    public async Task<TvanDash> DashboardAsync()
    {
        var invs = await db.Invoices.AsNoTracking().ToListAsync();
        return new TvanDash(
            await db.Nnts.CountAsync(),
            await db.Nnts.CountAsync(n => n.RegStatus == RegStatus.Registered),
            invs.Count,
            invs.Count(i => i.Status == InvoiceStatus.Sent),
            invs.Count(i => i.Status == InvoiceStatus.Accepted),
            invs.Count(i => i.Status == InvoiceStatus.Rejected),
            invs.Where(i => i.Status == InvoiceStatus.Accepted).Sum(i => i.Total),
            await db.Invoices.AsNoTracking().Include(i => i.Nnt).OrderByDescending(i => i.Id).Take(8).ToListAsync());
    }

    // ===== Wave 3: Invoice_Invoice/Index.cshtml actions =====
    public async Task<(bool ok, string msg, Invoice? inv)> ProvideInvoiceNoAsync(int id, string? actor = null)
    {
        var inv = await db.Invoices.Include(i => i.Nnt).Include(i => i.Details).FirstOrDefaultAsync(i => i.Id == id);
        if (inv == null) return (false, "Không tìm thấy hóa đơn.", null);
        if (inv.IsLocked) return (false, "ERR_INVOICE_LOCKED: Kỳ kê khai đã khóa, không thể cấp số.", null);
        if (inv.Status != InvoiceStatus.Draft) return (false, "ERR_INVOICE_SIGNED: Chỉ cấp số cho hóa đơn Nháp (PENDING).", null);
        if (string.IsNullOrWhiteSpace(inv.No))
        {
            var count = await db.Invoices.CountAsync(i => i.NntId == inv.NntId && i.No != "");
            inv.No = (count + 1).ToString("D8");
        }
        inv.LogLuDTimeUtc = DateTime.UtcNow;
        inv.LogLuBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim();
        await db.SaveChangesAsync();
        return (true, $"Đã cấp số hóa đơn: {inv.No}", inv);
    }

    public async Task<(bool ok, string msg)> DeleteDraftInvoiceAsync(int id, string? actor = null)
    {
        var inv = await db.Invoices.Include(i => i.Details).FirstOrDefaultAsync(i => i.Id == id);
        if (inv == null) return (false, "Không tìm thấy hóa đơn.");
        if (inv.IsLocked) return (false, "ERR_INVOICE_LOCKED: Hóa đơn thuộc kỳ kê khai đã khóa, không thể xóa.");
        if (inv.Status != InvoiceStatus.Draft)
            return (false, "ERR_INVOICE_SIGNED: Hóa đơn đã ký/phát hành không thể xóa trực tiếp, hãy lập hóa đơn thay thế/điều chỉnh.");
        if (!string.IsNullOrWhiteSpace(inv.No))
            return (false, "ERR_INVOICE_HAS_NO: Hóa đơn nháp đã cấp số (InvoiceNo), không được phép xóa trực tiếp.");
        db.Invoices.Remove(inv);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa hóa đơn nháp {inv.Symbol}-{inv.No}.");
    }

    public async Task<(bool ok, string msg, Invoice? inv)> SetInvoiceLockAsync(int id, bool isLocked, string? actor = null)
    {
        var inv = await db.Invoices.Include(i => i.Nnt).Include(i => i.Details).FirstOrDefaultAsync(i => i.Id == id);
        if (inv == null) return (false, "Không tìm thấy hóa đơn.", null);
        inv.IsLocked = isLocked;
        inv.LogLuDTimeUtc = DateTime.UtcNow;
        inv.LogLuBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim();
        await db.SaveChangesAsync();
        return (true, isLocked ? "Đã khóa hóa đơn." : "Đã mở khóa hóa đơn.", inv);
    }

    // ===== Wave 3: Mst_NNT/Update.cshtml (partial-safe, không wipe cột khi partial PUT, + LIVE WAS_Mst_NNT_Update_New20250527) =====
    public async Task<(bool ok, string msg, Nnt? nnt)> UpdateNntProfileAsync(int id, NntProfileInput input, bool requireFullFields = false, string? actor = null)
    {
        var n = await db.Nnts.FirstOrDefaultAsync(x => x.Id == id);
        if (n == null) return (false, "ERR_NNT_NOT_FOUND: Không tìm thấy doanh nghiệp (Mst_NNT).", null);

        // Guard không cho phép sửa MST (Mst_NNT/Update.cshtml:107 disabled-fix)
        if (!string.IsNullOrWhiteSpace(input.Mst) && !string.Equals(input.Mst.Trim(), n.Mst, StringComparison.OrdinalIgnoreCase))
            return (false, "ERR_UNAUTHORIZED_UPDATE: Không được phép thay đổi Mã số thuế (MST).", null);

        // Guard LIVE WAS_Mst_NNT_Update_New20250527 (Master.cs:26100-26135)
        if (input.DateOfBirth.HasValue && input.DateOfBirth.Value > DateTime.Now)
            return (false, "Mst_NNT_Update_InvalidDateOfBirth: Ngày sinh không được lớn hơn ngày hiện tại!", null);

        if (input.Gender != null)
        {
            var g = input.Gender.Trim();
            if (string.IsNullOrEmpty(g))
                return (false, "Mst_NNT_Update_GenderIsEmpty: Giới tính không được trống!", null);
            if (g != "0" && g != "1")
                return (false, "Mst_NNT_Update_InvalidGender: Giới tính phải là 0 (Nữ) hoặc 1 (Nam)!", null);
            n.Gender = g;
        }
        else if (requireFullFields && string.IsNullOrWhiteSpace(n.Gender))
        {
            return (false, "Mst_NNT_Update_GenderIsEmpty: Giới tính không được trống!", null);
        }

        if (input.Email != null)
        {
            var em = input.Email.Trim();
            if (requireFullFields && string.IsNullOrWhiteSpace(em))
                return (false, "ERR_EMAIL_INVALID: Email liên hệ không được trống!", null);
            if (!string.IsNullOrEmpty(em) && !_emailRegex.IsMatch(em))
                return (false, "ERR_EMAIL_INVALID: Email liên hệ không đúng định dạng!", null);
            if (!string.IsNullOrEmpty(em)) n.Email = em;
        }

        if (requireFullFields)
        {
            var nameVal = input.Name ?? n.Name;
            var addrVal = input.Address ?? n.Address;
            var presVal = input.PresentBy ?? input.DirectorName ?? n.PresentBy;
            var posVal = input.NntPosition ?? n.NntPosition;
            var provVal = input.ProvinceCode ?? n.ProvinceCode;
            var distVal = input.DistrictCode ?? n.DistrictCode;
            var govVal = input.GovTaxId ?? n.GovTaxId;
            var cNameVal = input.ContactName ?? n.ContactName;
            var cPhoneVal = input.ContactPhone ?? n.ContactPhone;
            var dlVal = input.DlCode ?? n.DlCode;
            var dobVal = input.DateOfBirth ?? n.DateOfBirth;
            if (string.IsNullOrWhiteSpace(nameVal)) return (false, "Mst_NNT_Update_InvalidNNTFullName: Tên doanh nghiệp không được trống!", null);
            if (string.IsNullOrWhiteSpace(addrVal)) return (false, "Mst_NNT_Update_InvalidNNTAddress: Địa chỉ không được trống!", null);
            if (string.IsNullOrWhiteSpace(presVal)) return (false, "Mst_NNT_Update_InvalidPresentBy: Người đại diện (Giám đốc) không được trống!", null);
            if (string.IsNullOrWhiteSpace(posVal)) return (false, "Chức vụ (NNTPosition) không được trống!", null);
            if (string.IsNullOrWhiteSpace(provVal)) return (false, "Tỉnh/Thành phố (ProvinceCode) không được trống!", null);
            if (string.IsNullOrWhiteSpace(distVal)) return (false, "Xã/Phường (DistrictCode) không được trống!", null);
            if (string.IsNullOrWhiteSpace(govVal)) return (false, "Cơ quan thuế quản lý (GovTaxID) không được trống!", null);
            if (string.IsNullOrWhiteSpace(cNameVal)) return (false, "Người liên hệ (ContactName) không được trống!", null);
            if (string.IsNullOrWhiteSpace(cPhoneVal)) return (false, "Điện thoại liên hệ (ContactPhone) không được trống!", null);
            if (string.IsNullOrWhiteSpace(dlVal)) return (false, "Mã đại lý (DLCode) không được trống!", null);
            if (!dobVal.HasValue) return (false, "Ngày sinh (DateOfBirth) không được trống!", null);
        }
        else
        {
            if (input.Name != null && string.IsNullOrWhiteSpace(input.Name))
                return (false, "Mst_NNT_Update_InvalidNNTFullName: Tên doanh nghiệp không được trống!", null);
            if (input.Address != null && string.IsNullOrWhiteSpace(input.Address))
                return (false, "Mst_NNT_Update_InvalidNNTAddress: Địa chỉ không được trống!", null);
        }

        // Chỉ cập nhật các trường được gửi lên (non-null) → bảo toàn tuyệt đối cột cũ khi partial update
        if (input.Name != null) n.Name = input.Name.Trim();
        if (input.ShortName != null) n.ShortName = NullIfBlank(input.ShortName) ?? n.ShortName;
        if (input.TradeName != null) n.TradeName = NullIfBlank(input.TradeName);
        if (input.Address != null) n.Address = input.Address.Trim();
        if (input.ProvinceCode != null) n.ProvinceCode = NullIfBlank(input.ProvinceCode);
        if (input.DistrictCode != null) n.DistrictCode = NullIfBlank(input.DistrictCode);
        if (input.WardCode != null) n.WardCode = NullIfBlank(input.WardCode);
        if (input.GovTaxId != null) n.GovTaxId = NullIfBlank(input.GovTaxId);

        var director = input.PresentBy ?? input.DirectorName;
        if (director != null) n.PresentBy = NullIfBlank(director);
        if (input.NntPosition != null) n.NntPosition = NullIfBlank(input.NntPosition);
        if (input.ChiefAccountant != null) n.ChiefAccountant = NullIfBlank(input.ChiefAccountant);
        if (input.PresentIdNo != null) n.PresentIdNo = NullIfBlank(input.PresentIdNo);
        if (input.PresentIdType != null) n.PresentIdType = NullIfBlank(input.PresentIdType);
        if (input.DateOfBirth.HasValue) n.DateOfBirth = input.DateOfBirth;

        var certNo = input.CertificateNo ?? input.BusinessRegNo;
        if (input.BusinessRegNo != null) n.BusinessRegNo = NullIfBlank(input.BusinessRegNo);
        if (input.CertificateNo != null) n.CertificateNo = NullIfBlank(input.CertificateNo);
        else if (input.BusinessRegNo != null && string.IsNullOrWhiteSpace(n.CertificateNo)) n.CertificateNo = NullIfBlank(certNo);
        if (input.IssueDate.HasValue) n.IssueDate = input.IssueDate;
        if (input.IssueBy != null) n.IssueBy = NullIfBlank(input.IssueBy);

        if (input.NntMobile != null) n.NntMobile = NullIfBlank(input.NntMobile);
        if (input.NntPhone != null) n.NntPhone = NullIfBlank(input.NntPhone);
        if (input.NntFax != null) n.NntFax = NullIfBlank(input.NntFax);
        if (input.ContactName != null) n.ContactName = NullIfBlank(input.ContactName);
        if (input.ContactPhone != null) n.ContactPhone = NullIfBlank(input.ContactPhone);
        if (input.Website != null) n.Website = NullIfBlank(input.Website);
        if (input.AccNo != null) n.AccNo = NullIfBlank(input.AccNo);
        if (input.AccHolder != null) n.AccHolder = NullIfBlank(input.AccHolder);
        if (input.BankName != null) n.BankName = NullIfBlank(input.BankName);
        if (input.BizType != null) n.BizType = NullIfBlank(input.BizType);
        if (input.BizFieldCode != null) n.BizFieldCode = NullIfBlank(input.BizFieldCode);
        if (input.BizSizeCode != null) n.BizSizeCode = NullIfBlank(input.BizSizeCode);
        if (input.DlCode != null) n.DlCode = NullIfBlank(input.DlCode) ?? n.DlCode;
        if (input.MstTctnOut != null) n.MstTctnOut = NullIfBlank(input.MstTctnOut);
        if (input.MstTctnIn != null) n.MstTctnIn = NullIfBlank(input.MstTctnIn);
        if (input.TctStatus != null) n.TctStatus = NullIfBlank(input.TctStatus);
        if (input.PackageCode != null) n.PackageCode = NullIfBlank(input.PackageCode);
        if (input.CaNumber != null) n.CaNumber = NullIfBlank(input.CaNumber);
        if (input.CaOrg != null) n.CaOrg = NullIfBlank(input.CaOrg);
        if (input.CaEffDTimeUtcStart != null) n.CaEffDTimeUtcStart = NullIfBlank(input.CaEffDTimeUtcStart);
        if (input.CaEffDTimeUtcEnd != null) n.CaEffDTimeUtcEnd = NullIfBlank(input.CaEffDTimeUtcEnd);
        if (input.Remark != null) n.Remark = NullIfBlank(input.Remark);
        if (input.FlagActive != null) n.FlagActive = input.FlagActive.Trim() == "0" ? "0" : "1";

        n.LogLuDTimeUtc = DateTime.UtcNow;
        n.LogLuBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim();
        await db.SaveChangesAsync();
        return (true, "Đã cập nhật thông tin NNT (Mst_NNT/Update).", n);
    }

    public async Task<(bool ok, string msg, Nnt? nnt)> LockNntAsync(int id, bool locked, string? actor = null)
    {
        var n = await db.Nnts.FirstOrDefaultAsync(x => x.Id == id);
        if (n == null) return (false, "ERR_NNT_NOT_FOUND: Không tìm thấy doanh nghiệp.", null);
        n.FlagActive = locked ? "0" : "1";
        n.LogLuDTimeUtc = DateTime.UtcNow;
        n.LogLuBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim();
        await db.SaveChangesAsync();
        return (true, locked ? $"Đã khóa tài khoản NNT {n.Mst}." : $"Đã mở khóa tài khoản NNT {n.Mst}.", n);
    }

    public Task<List<NntCks>> GetNntCksAsync(int nntId)
        => db.NntCks.AsNoTracking().Where(c => c.NntId == nntId).OrderByDescending(c => c.Id).ToListAsync();

    public async Task<(bool ok, string msg, NntCks? cks)> AddNntCksAsync(int nntId, NntCks input)
    {
        var n = await db.Nnts.FirstOrDefaultAsync(x => x.Id == nntId);
        if (n == null) return (false, "ERR_NNT_NOT_FOUND: Không tìm thấy doanh nghiệp.", null);
        if (string.IsNullOrWhiteSpace(input.CaNumber)) return (false, "Số seri chứng thư số (CANumber) không được trống.", null);
        var ca = input.CaNumber.Trim();
        if (await db.NntCks.AnyAsync(c => c.NntId == nntId && c.CaNumber == ca))
            return (false, $"Chứng thư số {ca} đã tồn tại cho đơn vị này.", null);

        var entity = new NntCks
        {
            NntId = nntId,
            CaNumber = ca,
            CaOrg = NullIfBlank(input.CaOrg),
            Subject = NullIfBlank(input.Subject),
            CaEffDTimeUtcStart = NullIfBlank(input.CaEffDTimeUtcStart),
            CaEffDTimeUtcEnd = NullIfBlank(input.CaEffDTimeUtcEnd),
            CtsPath = NullIfBlank(input.CtsPath),
            CtsPwd = NullIfBlank(input.CtsPwd),
            FlagActive = input.FlagActive == "0" ? "0" : "1"
        };
        db.NntCks.Add(entity);
        n.CaNumber = ca;
        n.CaOrg = entity.CaOrg ?? n.CaOrg;
        n.CaEffDTimeUtcStart = entity.CaEffDTimeUtcStart ?? n.CaEffDTimeUtcStart;
        n.CaEffDTimeUtcEnd = entity.CaEffDTimeUtcEnd ?? n.CaEffDTimeUtcEnd;
        await db.SaveChangesAsync();
        return (true, "Đã thêm chứng thư số (Mst_OrgCKS).", entity);
    }

    public async Task<(bool ok, string msg, NntCks? cks)> UpdateNntCksAsync(int nntId, int cksId, NntCks input)
    {
        var cks = await db.NntCks.FirstOrDefaultAsync(c => c.Id == cksId && c.NntId == nntId);
        if (cks == null) return (false, "Không tìm thấy chứng thư số.", null);
        if (!string.IsNullOrWhiteSpace(input.CaOrg)) cks.CaOrg = input.CaOrg.Trim();
        if (input.Subject != null) cks.Subject = NullIfBlank(input.Subject);
        if (input.CaEffDTimeUtcStart != null) cks.CaEffDTimeUtcStart = NullIfBlank(input.CaEffDTimeUtcStart);
        if (input.CaEffDTimeUtcEnd != null) cks.CaEffDTimeUtcEnd = NullIfBlank(input.CaEffDTimeUtcEnd);
        if (input.CtsPath != null) cks.CtsPath = NullIfBlank(input.CtsPath);
        if (input.CtsPwd != null) cks.CtsPwd = NullIfBlank(input.CtsPwd);
        if (!string.IsNullOrWhiteSpace(input.FlagActive)) cks.FlagActive = input.FlagActive == "0" ? "0" : "1";
        cks.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return (true, "Đã cập nhật chứng thư số.", cks);
    }

    public async Task<(bool ok, string msg)> DeleteNntCksAsync(int nntId, int cksId)
    {
        var cks = await db.NntCks.FirstOrDefaultAsync(c => c.Id == cksId && c.NntId == nntId);
        if (cks == null) return (false, "Không tìm thấy chứng thư số.");
        db.NntCks.Remove(cks);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa chứng thư số {cks.CaNumber}.");
    }

    // ===== Wave 3: Register/Create.cshtml (Đăng ký chuẩn NNT + tài khoản + đơn hàng HDDT) =====
    public async Task<(bool ok, string msg, NetworkRegistration? reg)> CreateStandardRegistrationAsync(
        Nnt nntInput, NetworkRegistration regInput, string? password, string? confirmPassword, string? actor = null)
        => await CreateRegistrationCoreAsync("CREATE", nntInput, regInput, password, confirmPassword, actor);

    // ===== Wave 3: Register/CreateMaster.cshtml (Wizard 4 bước @model Mst_NNT + FormInfoFull + OS_Inos_Org + OS_Inos_User + Inos_LicOrder) =====
    public async Task<(bool ok, string msg, NetworkRegistration? reg)> CreateMasterRegistrationAsync(
        Nnt nntInput, NetworkRegistration regInput, string? password, string? confirmPassword, string? actor = null)
        => await CreateRegistrationCoreAsync("CREATE_MASTER", nntInput, regInput, password, confirmPassword, actor);

    public async Task<(bool ok, string msg, NetworkRegistration? reg)> UpdateMasterRegistrationAsync(
        int id, string? paymentMethod, string? orderStatus, string? contactName, string? contactPhone, string? remark)
    {
        var reg = await db.NetworkRegistrations.Include(r => r.Nnt).FirstOrDefaultAsync(r => r.Id == id);
        if (reg == null) return (false, "Không tìm thấy hồ sơ đăng ký Master.", null);
        if (!string.IsNullOrWhiteSpace(paymentMethod)) reg.PaymentMethod = paymentMethod.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(orderStatus)) reg.OrderStatus = orderStatus.Trim().ToUpperInvariant();
        if (contactName != null && reg.Nnt != null) reg.Nnt.ContactName = NullIfBlank(contactName);
        if (contactPhone != null && reg.Nnt != null) reg.Nnt.ContactPhone = NullIfBlank(contactPhone);
        if (remark != null) reg.Remark = NullIfBlank(remark);
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật hồ sơ đăng ký {reg.PaymentCode}.", reg);
    }

    public async Task<(bool ok, string msg, NetworkRegistration? reg)> PayMasterOrderAsync(int id, string? paymentMethod = null)
    {
        var reg = await db.NetworkRegistrations.Include(r => r.Nnt).FirstOrDefaultAsync(r => r.Id == id);
        if (reg == null) return (false, "Không tìm thấy đơn hàng đăng ký.", null);
        if (!string.IsNullOrWhiteSpace(paymentMethod)) reg.PaymentMethod = paymentMethod.Trim().ToUpperInvariant();
        reg.OrderStatus = "PAID";
        if (reg.Nnt != null)
        {
            reg.Nnt.RegStatus = RegStatus.Registered;
            reg.Nnt.RegisterStatus = NntRegisterStatuses.Approve;
            reg.Nnt.RegisteredAt ??= DateTime.UtcNow;
        }
        await db.SaveChangesAsync();
        return (true, $"Thanh toán đơn hàng {reg.PaymentCode} thành công.", reg);
    }

    public async Task<(bool ok, string msg, NetworkRegistration? reg)> DeferMasterOrderAsync(int id)
    {
        var reg = await db.NetworkRegistrations.Include(r => r.Nnt).FirstOrDefaultAsync(r => r.Id == id);
        if (reg == null) return (false, "Không tìm thấy đơn hàng đăng ký.", null);
        reg.PaymentMethod = "LATER";
        reg.OrderStatus = "LATER";
        await db.SaveChangesAsync();
        return (true, $"Đã lưu trạng thái thanh toán sau cho đơn hàng {reg.PaymentCode}.", reg);
    }

    private async Task<(bool ok, string msg, NetworkRegistration? reg)> CreateRegistrationCoreAsync(
        string registrationType, Nnt nntInput, NetworkRegistration regInput, string? password, string? confirmPassword, string? actor)
    {
        var packageIds = NullIfBlank(regInput.PackageIds);
        if (string.IsNullOrWhiteSpace(packageIds))
            return (false, "ERR_PACKAGE_REQUIRED: Vui lòng chọn ít nhất 1 gói dịch vụ (PackageIds)!", null);

        var dlCode = NullIfBlank(nntInput.DlCode) ?? NullIfBlank(regInput.DlCode);
        if (string.IsNullOrWhiteSpace(dlCode))
            return (false, "Mã đại lý (DLCode) không được trống!", null);

        var (mstOk, _) = ValidateMstChecksum(nntInput.Mst);
        if (!mstOk)
            return (false, "ERR_TAXCODE_INVALID: Mã số thuế không đúng định dạng hoặc sai checksum Mod 11!", null);

        var mst = nntInput.Mst!.Trim();
        if (await db.Nnts.AnyAsync(x => x.Mst == mst))
            return (false, $"ERR_TAXCODE_EXISTS: MST {mst} đã tồn tại trên hệ thống.", null);

        if (string.IsNullOrWhiteSpace(nntInput.Name)) return (false, "Tên doanh nghiệp (NNTFullName) không được trống!", null);
        var shortName = NullIfBlank(nntInput.ShortName) ?? NullIfBlank(regInput.ShortName);
        if (string.IsNullOrWhiteSpace(shortName)) return (false, "Tên viết tắt (ShortName) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.PresentBy)) return (false, "Người đại diện pháp luật (PresentBy) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.NntPosition)) return (false, "Chức vụ (NNTPosition) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.Address)) return (false, "Địa chỉ trụ sở (NNTAddress) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.ProvinceCode)) return (false, "Tỉnh/Thành phố (ProvinceCode) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.DistrictCode)) return (false, "Quận/Huyện/Phường (DistrictCode) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.GovTaxId)) return (false, "Cơ quan thuế quản lý (GovTaxID) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.ContactName)) return (false, "Người liên hệ (ContactName) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.ContactPhone)) return (false, "Điện thoại liên hệ (ContactPhone) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.Email) || !_emailRegex.IsMatch(nntInput.Email.Trim()))
            return (false, "ERR_EMAIL_INVALID: Email liên hệ không hợp lệ!", null);

        var userCode = NullIfBlank(regInput.UserCode);
        if (string.IsNullOrWhiteSpace(userCode))
            return (false, "Tên đăng nhập (Usercode) không được trống!", null);
        if (string.IsNullOrWhiteSpace(regInput.VerCode))
            return (false, "Mã xác thực (VerCode) không được trống!", null);
        if (string.IsNullOrWhiteSpace(password))
            return (false, "Mật khẩu đăng ký (Password) không được trống!", null);
        if (password.Trim().Length < 6)
            return (false, "Mật khẩu đăng ký phải có ít nhất 6 ký tự!", null);
        if (string.IsNullOrWhiteSpace(confirmPassword) || password != confirmPassword)
            return (false, "Nhập lại mật khẩu (Repassword) không khớp!", null);
        if (!regInput.IsAgreedTerms)
            return (false, "Vui lòng đồng ý điều khoản sử dụng dịch vụ!", null);

        var qtyLic = regInput.QtyLicense > 0 ? regInput.QtyLicense : (nntInput.QtyLicense > 0 ? nntInput.QtyLicense : 1);
        var newOrg = new Org
        {
            Name = nntInput.Name.Trim(),
            ShortName = shortName,
            ApiKey = "tvan_" + Guid.NewGuid().ToString("N")
        };
        db.Orgs.Add(newOrg);

        var nnt = new Nnt
        {
            Mst = mst,
            Name = nntInput.Name.Trim(),
            ShortName = shortName,
            MstParent = NullIfBlank(nntInput.MstParent) ?? "0100000001",
            BusinessRegNo = NullIfBlank(nntInput.BusinessRegNo),
            PresentBy = nntInput.PresentBy.Trim(),
            NntPosition = nntInput.NntPosition.Trim(),
            PresentIdNo = NullIfBlank(nntInput.PresentIdNo),
            PresentIdType = NullIfBlank(nntInput.PresentIdType) ?? "CCCD",
            DateOfBirth = nntInput.DateOfBirth,
            Gender = NullIfBlank(nntInput.Gender),
            Address = nntInput.Address.Trim(),
            ProvinceCode = nntInput.ProvinceCode.Trim(),
            DistrictCode = nntInput.DistrictCode.Trim(),
            GovTaxId = nntInput.GovTaxId.Trim(),
            NntMobile = NullIfBlank(nntInput.NntMobile) ?? nntInput.ContactPhone.Trim(),
            NntPhone = NullIfBlank(nntInput.NntPhone),
            NntFax = NullIfBlank(nntInput.NntFax),
            BizType = NullIfBlank(nntInput.BizType),
            BizFieldCode = NullIfBlank(nntInput.BizFieldCode),
            BizSizeCode = NullIfBlank(nntInput.BizSizeCode),
            DlCode = dlCode,
            QtyLicense = qtyLic,
            ContactName = nntInput.ContactName.Trim(),
            ContactPhone = nntInput.ContactPhone.Trim(),
            Email = nntInput.Email.Trim(),
            Website = NullIfBlank(nntInput.Website),
            AccNo = NullIfBlank(nntInput.AccNo),
            AccHolder = NullIfBlank(nntInput.AccHolder),
            BankName = NullIfBlank(nntInput.BankName),
            CaNumber = NullIfBlank(nntInput.CaNumber),
            CaOrg = NullIfBlank(nntInput.CaOrg),
            CaEffDTimeUtcStart = NullIfBlank(nntInput.CaEffDTimeUtcStart),
            CaEffDTimeUtcEnd = NullIfBlank(nntInput.CaEffDTimeUtcEnd),
            NntType = NullIfBlank(nntInput.NntType) ?? "DN",
            PackageCode = packageIds,
            TctStatus = "1",
            RegisterStatus = NntRegisterStatuses.Pending,
            FlagActive = "1",
            RegStatus = RegStatus.Pending,
            LogLuDTimeUtc = DateTime.UtcNow,
            LogLuBy = string.IsNullOrWhiteSpace(actor) ? "register" : actor.Trim()
        };
        db.Nnts.Add(nnt);
        await db.SaveChangesAsync();

        var totalAmt = regInput.TotalAmount < 0 ? 0m : regInput.TotalAmount;
        var discountAmt = regInput.DiscountAmount < 0 ? 0m : regInput.DiscountAmount;
        var actualAmt = Math.Max(0m, totalAmt - discountAmt);
        var payCode = string.IsNullOrWhiteSpace(regInput.PaymentCode)
            ? $"REG{DateTime.UtcNow:yyyyMMddHHmmss}{_rng.Next(100, 999)}"
            : regInput.PaymentCode.Trim();

        var reg = new NetworkRegistration
        {
            NntId = nnt.Id,
            CreatedOrgId = newOrg.Id,
            Mst = nnt.Mst,
            OrgName = nnt.Name,
            ShortName = shortName,
            DlCode = dlCode,
            SolutionCode = "HDDT",
            RegistrationType = registrationType,
            IsAgreedTerms = regInput.IsAgreedTerms,
            PackageIds = packageIds,
            QtyLicense = qtyLic,
            DiscountCode = NullIfBlank(regInput.DiscountCode),
            DiscountAmount = discountAmt,
            TotalAmount = totalAmt,
            TotalAmountActual = actualAmt,
            PaymentCode = payCode,
            OrderStatus = string.IsNullOrWhiteSpace(regInput.OrderStatus) ? "PENDING" : regInput.OrderStatus.Trim().ToUpperInvariant(),
            UserCode = userCode,
            UserFullName = NullIfBlank(regInput.UserFullName) ?? nnt.ContactName,
            VerCode = regInput.VerCode!.Trim(),
            IsUseCode = regInput.IsUseCode,
            PaymentMethod = NullIfBlank(regInput.PaymentMethod) ?? "VNPAY",
            ContractStartDate = regInput.ContractStartDate ?? DateTime.Today,
            ContractEndDate = regInput.ContractEndDate ?? DateTime.Today.AddYears(1),
            AgencyTaxCode = NullIfBlank(regInput.AgencyTaxCode),
            PartnerCode = NullIfBlank(regInput.PartnerCode),
            Remark = NullIfBlank(regInput.Remark) ?? $"{registrationType} — MST {nnt.Mst}"
        };
        db.NetworkRegistrations.Add(reg);
        db.Messages.Add(new TranMessage
        {
            NntId = nnt.Id,
            Type = MsgType.RegisterNnt,
            Dir = MsgDir.Out,
            Code = "100",
            Text = $"{registrationType} MST {nnt.Mst} — Mã đơn hàng {payCode}, User={userCode}"
        });
        await db.SaveChangesAsync();
        reg.Nnt = nnt;
        return (true, $"Đăng ký sử dụng dịch vụ HĐĐT thành công. Mã đơn hàng: {payCode}", reg);
    }

    // ===== Wave 3: Invoice_TempInvoice/CreateReportbro.cshtml (TblInvoice_TempInvoice + Lifecycle LIVE) =====
    public Task<List<TempInvoice>> TempInvoicesAsync(string? q = null)
    {
        var query = db.TempInvoices.Include(t => t.Nnt).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{q.Trim()}%";
            query = query.Where(t =>
                EF.Functions.Like(t.TInvoiceCode, pat) ||
                EF.Functions.Like(t.TInvoiceName, pat) ||
                EF.Functions.Like(t.Symbol, pat) ||
                (t.Mst != null && EF.Functions.Like(t.Mst, pat)) ||
                (t.BatchNo != null && EF.Functions.Like(t.BatchNo, pat)));
        }
        return query.OrderByDescending(t => t.Id).AsNoTracking().ToListAsync();
    }

    public Task<TempInvoice?> GetTempInvoiceAsync(int id)
        => db.TempInvoices.Include(t => t.Nnt).FirstOrDefaultAsync(t => t.Id == id);

    public async Task<(bool ok, string msg, TempInvoice? temp)> CreateTempInvoiceAsync(TempInvoice input, string? actor = null)
    {
        if (string.IsNullOrWhiteSpace(input.TInvoiceName))
            return (false, "Tên mẫu hóa đơn (TInvoiceName) không được trống!", null);

        var code = string.IsNullOrWhiteSpace(input.TInvoiceCode)
            ? $"RB_{DateTime.UtcNow:yyyyMMddHHmmss}_{_rng.Next(10, 99)}"
            : input.TInvoiceCode.Trim();
        if (await db.TempInvoices.AnyAsync(t => t.TInvoiceCode == code))
            return (false, $"Mã mẫu hóa đơn {code} đã tồn tại.", null);

        var startNo = input.StartInvoiceNo > 0 ? input.StartInvoiceNo : 1;
        var endNo = input.EndInvoiceNo > 0 ? input.EndInvoiceNo : 1000;
        if (startNo > endNo)
            return (false, "Số hóa đơn bắt đầu không được lớn hơn số kết thúc.", null);

        var nnt = input.NntId.HasValue ? await db.Nnts.FirstOrDefaultAsync(n => n.Id == input.NntId.Value) : null;
        if (nnt == null && !string.IsNullOrWhiteSpace(input.Mst))
            nnt = await db.Nnts.FirstOrDefaultAsync(n => n.Mst == input.Mst.Trim());

        var entity = new TempInvoice
        {
            NntId = nnt?.Id ?? input.NntId,
            TInvoiceCode = code,
            TInvoiceName = input.TInvoiceName.Trim(),
            InvoiceType = string.IsNullOrWhiteSpace(input.InvoiceType) ? "01GTKT" : input.InvoiceType.Trim(),
            FormNo = string.IsNullOrWhiteSpace(input.FormNo) ? "1" : input.FormNo.Trim(),
            Symbol = string.IsNullOrWhiteSpace(input.Symbol) ? "1C" + DateTime.Today.ToString("yy") + "TAA" : input.Symbol.Trim(),
            InvoiceTGroupCode = string.IsNullOrWhiteSpace(input.InvoiceTGroupCode) ? "INVOICETEMGROUP_CUSTOMIZE" : input.InvoiceTGroupCode.Trim(),
            BatchNo = NullIfBlank(input.BatchNo) ?? $"QDPH-{DateTime.UtcNow:yyyyMMdd}-{_rng.Next(100, 999)}",
            StartInvoiceNo = startNo,
            EndInvoiceNo = endNo,
            LastInvoiceNo = Math.Max(0, input.LastInvoiceNo),
            QtyUsed = Math.Max(0, input.QtyUsed),
            QtyCancel = Math.Max(0, input.QtyCancel),
            QtyRemain = Math.Max(0, endNo - startNo + 1 - input.QtyUsed - input.QtyCancel),
            FlagCqtCode = string.IsNullOrWhiteSpace(input.FlagCqtCode) ? "C" : input.FlagCqtCode.Trim().ToUpperInvariant(),
            FlagStyleComma = string.IsNullOrWhiteSpace(input.FlagStyleComma) ? "0" : input.FlagStyleComma.Trim(),
            FlagActive = input.FlagActive == "0" ? "0" : "1",
            Status = string.IsNullOrWhiteSpace(input.Status) ? "DRAFT" : input.Status.Trim().ToUpperInvariant(),
            EffDateStart = input.EffDateStart,
            ReportbroJson = NullIfBlank(input.ReportbroJson),
            Mst = NullIfBlank(input.Mst) ?? nnt?.Mst,
            NntName = NullIfBlank(input.NntName) ?? nnt?.Name,
            NntAddress = NullIfBlank(input.NntAddress) ?? nnt?.Address,
            NntPhone = NullIfBlank(input.NntPhone) ?? nnt?.NntPhone,
            NntFax = NullIfBlank(input.NntFax) ?? nnt?.NntFax,
            NntEmail = NullIfBlank(input.NntEmail) ?? nnt?.Email,
            NntWebsite = NullIfBlank(input.NntWebsite) ?? nnt?.Website,
            NntAccNo = NullIfBlank(input.NntAccNo) ?? nnt?.AccNo,
            NntBankName = NullIfBlank(input.NntBankName) ?? nnt?.BankName,
            Note = NullIfBlank(input.Note),
            CreateBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim()
        };
        db.TempInvoices.Add(entity);
        await db.SaveChangesAsync();
        return (true, $"Đã lưu mẫu ReportBro {entity.TInvoiceCode}.", entity);
    }

    public async Task<(bool ok, string msg, TempInvoice? temp)> UpdateTempInvoiceAsync(int id, TempInvoiceUpdateInput input, string? actor = null)
    {
        var existing = await db.TempInvoices.FirstOrDefaultAsync(t => t.Id == id);
        if (existing == null) return (false, "Không tìm thấy mẫu hóa đơn.", null);

        var startNo = input.StartInvoiceNo ?? existing.StartInvoiceNo;
        var endNo = input.EndInvoiceNo ?? existing.EndInvoiceNo;
        if (startNo > endNo) return (false, "Số bắt đầu không được lớn hơn số kết thúc.", null);

        if (input.NntId.HasValue) existing.NntId = input.NntId;
        if (input.TInvoiceName != null) existing.TInvoiceName = input.TInvoiceName.Trim();
        if (input.InvoiceType != null) existing.InvoiceType = input.InvoiceType.Trim();
        if (input.FormNo != null) existing.FormNo = input.FormNo.Trim();
        if (input.Symbol != null) existing.Symbol = input.Symbol.Trim();
        if (input.InvoiceTGroupCode != null) existing.InvoiceTGroupCode = input.InvoiceTGroupCode.Trim();
        if (input.BatchNo != null) existing.BatchNo = NullIfBlank(input.BatchNo);
        existing.StartInvoiceNo = startNo;
        existing.EndInvoiceNo = endNo;
        existing.QtyRemain = Math.Max(0, endNo - startNo + 1 - existing.QtyUsed - existing.QtyCancel);
        if (input.FlagCqtCode != null) existing.FlagCqtCode = input.FlagCqtCode.Trim().ToUpperInvariant();
        if (input.FlagStyleComma != null) existing.FlagStyleComma = input.FlagStyleComma.Trim();
        if (input.FlagActive != null) existing.FlagActive = input.FlagActive == "0" ? "0" : "1";
        if (input.Status != null) existing.Status = input.Status.Trim().ToUpperInvariant();
        if (input.EffDateStart.HasValue) existing.EffDateStart = input.EffDateStart;
        if (input.ReportbroJson != null) existing.ReportbroJson = NullIfBlank(input.ReportbroJson);
        if (input.Mst != null) existing.Mst = NullIfBlank(input.Mst);
        if (input.NntName != null) existing.NntName = NullIfBlank(input.NntName);
        if (input.NntAddress != null) existing.NntAddress = NullIfBlank(input.NntAddress);
        if (input.NntPhone != null) existing.NntPhone = NullIfBlank(input.NntPhone);
        if (input.NntFax != null) existing.NntFax = NullIfBlank(input.NntFax);
        if (input.NntEmail != null) existing.NntEmail = NullIfBlank(input.NntEmail);
        if (input.NntWebsite != null) existing.NntWebsite = NullIfBlank(input.NntWebsite);
        if (input.NntAccNo != null) existing.NntAccNo = NullIfBlank(input.NntAccNo);
        if (input.NntBankName != null) existing.NntBankName = NullIfBlank(input.NntBankName);
        if (input.Note != null) existing.Note = NullIfBlank(input.Note);
        existing.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật mẫu ReportBro {existing.TInvoiceCode}.", existing);
    }

    public async Task<(bool ok, string msg, TempInvoice? temp)> IssuedTempInvoiceAsync(int id, DateTime? effDateStart = null, string? actor = null)
    {
        var t = await db.TempInvoices.FirstOrDefaultAsync(x => x.Id == id);
        if (t == null) return (false, "Không tìm thấy mẫu hóa đơn.", null);
        if (t.Status == "CANCEL") return (false, "Mẫu hóa đơn đã hủy, không thể phát hành!", null);
        if (t.Status == "ISSUED") return (false, "Mẫu hóa đơn đã ở trạng thái ISSUED.", null);
        t.Status = "ISSUED";
        t.FlagActive = "1";
        t.EffDateStart = effDateStart ?? DateTime.Today;
        t.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return (true, $"Hóa đơn mẫu {t.TInvoiceCode} đã phát hành (ISSUED) thành công!", t);
    }

    public async Task<(bool ok, string msg, TempInvoice? temp)> InActiveTempInvoiceAsync(int id, string flagActive = "0", string? actor = null)
    {
        var t = await db.TempInvoices.FirstOrDefaultAsync(x => x.Id == id);
        if (t == null) return (false, "Không tìm thấy mẫu hóa đơn.", null);
        if (t.Status == "CANCEL") return (false, "Mẫu hóa đơn đã hủy, không thể đổi trạng thái hoạt động!", null);
        var fa = flagActive == "1" ? "1" : "0";
        t.FlagActive = fa;
        t.Status = fa == "1" ? "ISSUED" : "INACTIVE";
        t.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return (true, fa == "1" ? $"Đã kích hoạt lại mẫu {t.TInvoiceCode}." : $"Đã ngừng sử dụng mẫu {t.TInvoiceCode} (INACTIVE).", t);
    }

    public async Task<(bool ok, string msg, TempInvoice? temp)> CancelTempInvoiceAsync(int id, string? cancelReason = null, string? actor = null)
    {
        var t = await db.TempInvoices.FirstOrDefaultAsync(x => x.Id == id);
        if (t == null) return (false, "Không tìm thấy mẫu hóa đơn.", null);
        if (t.Status == "CANCEL") return (false, "Mẫu hóa đơn đã được hủy trước đó.", null);
        t.Status = "CANCEL";
        t.FlagActive = "0";
        if (!string.IsNullOrWhiteSpace(cancelReason)) t.Note = cancelReason.Trim();
        t.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return (true, $"Đã hủy mẫu hóa đơn {t.TInvoiceCode} (CANCEL).", t);
    }

    public async Task<string> BuildReportbroTemplateAsync(string? invoiceTGroupCode, int? nntId)
    {
        var grp = string.IsNullOrWhiteSpace(invoiceTGroupCode) ? "INVOICETEMGROUP_CUSTOMIZE" : invoiceTGroupCode.Trim();
        var nnt = nntId.HasValue
            ? await db.Nnts.FirstOrDefaultAsync(n => n.Id == nntId.Value)
            : await db.Nnts.FirstOrDefaultAsync();
        var title = grp.Contains("02GTTT", StringComparison.OrdinalIgnoreCase)
            ? "HÓA ĐƠN BÁN HÀNG (MẪU REPORTBRO)"
            : "HÓA ĐƠN GIÁ TRỊ GIA TĂNG (MẪU REPORTBRO)";
        var payload = new
        {
            version = 2,
            invoiceTGroupCode = grp,
            documentProperties = new { pageFormat = "A4", unit = "mm", orientation = "portrait" },
            docElements = new object[]
            {
                new { elementType = "text", id = 1, content = title },
                new { elementType = "text", id = 2, content = $"Đơn vị bán: {nnt?.Name ?? ""} | MST: {nnt?.Mst ?? ""}" },
                new { elementType = "text", id = 3, content = $"Địa chỉ: {nnt?.Address ?? ""} | ĐT: {nnt?.NntPhone ?? ""}" }
            },
            data = new
            {
                MST = nnt?.Mst ?? "",
                NNTFullName = nnt?.Name ?? "",
                NNTAddress = nnt?.Address ?? "",
                NNTPhone = nnt?.NntPhone ?? "",
                NNTFax = nnt?.NntFax ?? "",
                NNTEmail = nnt?.Email ?? "",
                NNTWebsite = nnt?.Website ?? "",
                NNTAccNo = nnt?.AccNo ?? "",
                NNTBankName = nnt?.BankName ?? ""
            }
        };
        return System.Text.Json.JsonSerializer.Serialize(payload, new System.Text.Json.JsonSerializerOptions
        {
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        });
    }

    // Port 1:1 BaseController.Validate_MST_Client (BaseController.cs:741-796) + Utils.MathMod (Utils.cs:1580-1583)
    public static (bool ok, string msg) ValidateMstChecksum(string? mst)
    {
        if (string.IsNullOrWhiteSpace(mst)) return (false, "Mã số thuế trống!");
        var s = mst.Trim();
        if (s.Length < 10) return (false, "Mã số thuế không hợp lệ!");
        var sub = s[..10];
        if (!sub.All(char.IsDigit)) return (false, "Mã số thuế không hợp lệ!");
        int[] w = { 31, 29, 23, 19, 17, 13, 7, 5, 3 };
        int sum = 0;
        for (int i = 0; i < 9; i++) sum += (sub[i] - '0') * w[i];
        int a = 10 - sum;
        int mod = (Math.Abs(a * 11) + a) % 11;
        if (mod != (sub[9] - '0')) return (false, "Mã số thuế không hợp lệ!");
        return (true, "");
    }

    // ===== Wave 4 Screen 1: Register/CreateNetworkNoCreateOrg.cshtml =====
    public Task<List<Org>> GetOrgsAsync()
        => db.Orgs.AsNoTracking().IgnoreQueryFilters().OrderBy(o => o.Name).ToListAsync();

    public async Task<(bool ok, string msg, NetworkRegistration? reg)> CreateNetworkNoCreateOrgAsync(
        Nnt nntInput, NetworkRegistration regInput, string? actor = null)
    {
        if (!regInput.ParentOrgId.HasValue || regInput.ParentOrgId.Value == Guid.Empty)
            return (false, "ERR_PARENTORG_REQUIRED: Bắt buộc chọn tổ chức Inos cha (ParentOrgID) hiện hữu!", null);

        var parentOrg = await db.Orgs.IgnoreQueryFilters().FirstOrDefaultAsync(o => o.Id == regInput.ParentOrgId.Value);
        if (parentOrg == null)
            return (false, "ERR_NETWORK_LOCKED: Không tìm thấy tổ chức mạng lưới cha hoặc mạng lưới đã bị khóa!", null);

        if (!regInput.IsAgreedTerms)
            return (false, "Vui lòng đồng ý điều khoản sử dụng dịch vụ trước khi lưu liên kết!", null);

        var packageIds = NullIfBlank(regInput.PackageIds);
        if (string.IsNullOrWhiteSpace(packageIds))
            return (false, "ERR_PACKAGE_REQUIRED: Vui lòng chọn ít nhất 1 gói dịch vụ!", null);

        var (mstOk, _) = ValidateMstChecksum(nntInput.Mst);
        if (!mstOk)
            return (false, "ERR_TAXCODE_INVALID: Mã số thuế không đúng định dạng hoặc sai checksum Mod 11!", null);

        var mst = nntInput.Mst!.Trim();
        if (await db.Nnts.AnyAsync(x => x.Mst == mst))
            return (false, $"ERR_TAXCODE_EXISTS: MST {mst} đã tồn tại trong mạng lưới!", null);

        if (string.IsNullOrWhiteSpace(nntInput.Name)) return (false, "Tên doanh nghiệp (NNTFullName) không được trống!", null);
        var shortName = NullIfBlank(nntInput.ShortName) ?? NullIfBlank(regInput.ShortName) ?? mst;
        if (string.IsNullOrWhiteSpace(nntInput.Address)) return (false, "Địa chỉ (NNTAddress) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.PresentBy)) return (false, "Người đại diện pháp luật (PresentBy) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.ProvinceCode)) return (false, "Mã tỉnh/thành phố (ProvinceCode) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.DistrictCode)) return (false, "Mã quận/huyện/phường (DistrictCode) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.GovTaxId)) return (false, "Cơ quan thuế quản lý (GovTaxID) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.ContactName)) return (false, "Người liên hệ (ContactName) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.ContactPhone)) return (false, "Điện thoại liên hệ (ContactPhone) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.Email) || !_emailRegex.IsMatch(nntInput.Email.Trim()))
            return (false, "ERR_EMAIL_INVALID: Email liên hệ không hợp lệ!", null);

        var dlCode = NullIfBlank(nntInput.DlCode) ?? NullIfBlank(regInput.DlCode) ?? "VINATVAN";
        var qtyLic = regInput.QtyLicense > 0 ? regInput.QtyLicense : (nntInput.QtyLicense > 0 ? nntInput.QtyLicense : 1);

        // Không tạo mới bảng ghi Org — gắn kết vào ParentOrgId hiện hữu
        var nnt = new Nnt
        {
            Mst = mst,
            Name = nntInput.Name.Trim(),
            ShortName = shortName,
            MstParent = NullIfBlank(nntInput.MstParent) ?? "0100000001",
            BusinessRegNo = NullIfBlank(nntInput.BusinessRegNo),
            PresentBy = nntInput.PresentBy.Trim(),
            NntPosition = NullIfBlank(nntInput.NntPosition) ?? "Giám đốc",
            PresentIdNo = NullIfBlank(nntInput.PresentIdNo),
            PresentIdType = NullIfBlank(nntInput.PresentIdType) ?? "CCCD",
            Address = nntInput.Address.Trim(),
            ProvinceCode = nntInput.ProvinceCode.Trim(),
            DistrictCode = nntInput.DistrictCode.Trim(),
            GovTaxId = nntInput.GovTaxId.Trim(),
            NntMobile = NullIfBlank(nntInput.NntMobile) ?? nntInput.ContactPhone.Trim(),
            NntPhone = NullIfBlank(nntInput.NntPhone),
            NntFax = NullIfBlank(nntInput.NntFax),
            BizType = NullIfBlank(nntInput.BizType),
            BizFieldCode = NullIfBlank(nntInput.BizFieldCode),
            BizSizeCode = NullIfBlank(nntInput.BizSizeCode),
            DlCode = dlCode,
            QtyLicense = qtyLic,
            ContactName = nntInput.ContactName.Trim(),
            ContactPhone = nntInput.ContactPhone.Trim(),
            Email = nntInput.Email.Trim(),
            Website = NullIfBlank(nntInput.Website),
            NntType = NullIfBlank(nntInput.NntType) ?? "DN",
            PackageCode = packageIds,
            TctStatus = "1",
            RegisterStatus = NntRegisterStatuses.Pending,
            FlagActive = "1",
            RegStatus = RegStatus.Pending,
            LogLuDTimeUtc = DateTime.UtcNow,
            LogLuBy = string.IsNullOrWhiteSpace(actor) ? "register" : actor.Trim()
        };
        db.Nnts.Add(nnt);
        await db.SaveChangesAsync();

        var totalAmt = regInput.TotalAmount < 0 ? 0m : regInput.TotalAmount;
        var discountAmt = regInput.DiscountAmount < 0 ? 0m : regInput.DiscountAmount;
        var actualAmt = Math.Max(0m, totalAmt - discountAmt);
        var payCode = string.IsNullOrWhiteSpace(regInput.PaymentCode)
            ? $"NNO{DateTime.UtcNow:yyyyMMddHHmmss}{_rng.Next(100, 999)}"
            : regInput.PaymentCode.Trim();

        var reg = new NetworkRegistration
        {
            NntId = nnt.Id,
            CreatedOrgId = null,
            ParentOrgId = parentOrg.Id,
            InosNetworkCode = NullIfBlank(regInput.InosNetworkCode) ?? parentOrg.ShortName ?? parentOrg.Name,
            PackageType = NullIfBlank(regInput.PackageType) ?? "HDDT",
            IsAgreedTerms = regInput.IsAgreedTerms,
            Mst = nnt.Mst,
            OrgName = nnt.Name,
            ShortName = shortName,
            DlCode = dlCode,
            SolutionCode = "HDDT",
            RegistrationType = "NETWORK_NO_ORG",
            PackageIds = packageIds,
            QtyLicense = qtyLic,
            DiscountCode = NullIfBlank(regInput.DiscountCode),
            DiscountAmount = discountAmt,
            TotalAmount = totalAmt,
            TotalAmountActual = actualAmt,
            PaymentCode = payCode,
            OrderStatus = string.IsNullOrWhiteSpace(regInput.OrderStatus) ? "PENDING" : regInput.OrderStatus.Trim().ToUpperInvariant(),
            PaymentMethod = NullIfBlank(regInput.PaymentMethod) ?? "VNPAY",
            Remark = NullIfBlank(regInput.Remark) ?? $"Liên kết mạng lưới {parentOrg.Name} (không tạo Org mới)"
        };
        db.NetworkRegistrations.Add(reg);
        db.Messages.Add(new TranMessage
        {
            NntId = nnt.Id,
            Type = MsgType.RegisterNnt,
            Dir = MsgDir.Out,
            Code = "100",
            Text = $"CreateNetworkNoCreateOrg MST {nnt.Mst} -> ParentOrg {parentOrg.Name} ({payCode})"
        });
        await db.SaveChangesAsync();
        reg.Nnt = nnt;
        return (true, $"Đăng ký mạng lưới không tạo mới tổ chức thành công. Mã đơn hàng: {payCode}", reg);
    }

    // ===== Wave 4 Screen 2: Register/BuyPackage.cshtml =====
    public async Task<List<ServicePackage>> ServicePackagesAsync(bool activeOnly = false)
    {
        var query = db.ServicePackages.AsQueryable();
        if (activeOnly) query = query.Where(p => p.IsActive);
        var list = await query.AsNoTracking().ToListAsync();
        return list.OrderBy(p => p.UnitPrice).ToList();
    }

    public Task<List<PackageOrder>> PackageOrdersAsync(string? taxCode = null, int? paymentStatus = null)
    {
        var query = db.PackageOrders.Include(o => o.Nnt).Include(o => o.Package).AsQueryable();
        if (!string.IsNullOrWhiteSpace(taxCode))
        {
            var tax = taxCode.Trim();
            query = query.Where(o => o.TaxCode == tax);
        }
        if (paymentStatus.HasValue)
            query = query.Where(o => o.PaymentStatus == paymentStatus.Value);
        return query.OrderByDescending(o => o.Id).AsNoTracking().ToListAsync();
    }

    public Task<PackageOrder?> GetPackageOrderAsync(int id)
        => db.PackageOrders.Include(o => o.Nnt).Include(o => o.Package).FirstOrDefaultAsync(o => o.Id == id);

    public async Task<(bool ok, string msg, PackageOrder? order)> CreatePackageOrderAsync(PackageOrderCreateInput input, string? actor = null)
    {
        var (mstOk, _) = ValidateMstChecksum(input.TaxCode);
        if (!mstOk)
            return (false, "ERR_TAXCODE_INVALID: Mã số thuế đơn vị mua gói không hợp lệ!", null);
        var tax = input.TaxCode!.Trim();
        var nnt = await db.Nnts.FirstOrDefaultAsync(n => n.Mst == tax);
        if (nnt == null)
            return (false, $"ERR_TAXCODE_NOT_EXISTS: Không tìm thấy NNT với MST {tax} trên hệ thống!", null);

        var selectedPkgs = new List<ServicePackage>();
        if (!string.IsNullOrWhiteSpace(input.PackageIds))
        {
            var tokens = input.PackageIds.Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var tk in tokens)
            {
                ServicePackage? found = int.TryParse(tk, out var pid)
                    ? await db.ServicePackages.FirstOrDefaultAsync(p => p.Id == pid)
                    : await db.ServicePackages.FirstOrDefaultAsync(p => p.PackageCode == tk);
                if (found != null && found.IsActive && selectedPkgs.All(x => x.Id != found.Id))
                    selectedPkgs.Add(found);
            }
        }
        if (selectedPkgs.Count == 0)
        {
            ServicePackage? single = null;
            if (input.PackageId.HasValue && input.PackageId.Value > 0)
                single = await db.ServicePackages.FirstOrDefaultAsync(p => p.Id == input.PackageId.Value);
            else if (!string.IsNullOrWhiteSpace(input.PackageCode))
            {
                var code = input.PackageCode.Trim();
                single = await db.ServicePackages.FirstOrDefaultAsync(p => p.PackageCode == code);
            }
            if (single != null && single.IsActive) selectedPkgs.Add(single);
        }
        if (selectedPkgs.Count == 0)
            return (false, "ERR_PACKAGE_NOT_FOUND: Không tìm thấy gói cước hợp lệ hoặc gói đã ngừng cung cấp!", null);

        var pkg = selectedPkgs[0];
        if (input.Quantity <= 0) return (false, "Số lượng gói phải từ 1 trở lên.", null);
        var qty = input.Quantity;
        var unitSum = selectedPkgs.Sum(p => p.UnitPrice);
        var invQtySum = selectedPkgs.Sum(p => p.InvoiceQuantity);
        var combinedCode = string.Join(";", selectedPkgs.Select(p => p.PackageCode));
        var combinedName = string.Join(" + ", selectedPkgs.Select(p => p.PackageName));
        var subTotal = Math.Round(unitSum * qty, 0);
        decimal discount = 0m;
        var discCode = NullIfBlank(input.DiscountCode)?.ToUpperInvariant();
        if (input.DiscountAmount.HasValue)
        {
            if (input.DiscountAmount.Value < 0 || input.DiscountAmount.Value > subTotal)
                return (false, "Số tiền giảm giá không hợp lệ!", null);
            discount = input.DiscountAmount.Value;
        }

        // Canonical BuyPackage / CreateOrderInos: TotalAmount - TotalGiamGia = TotalAmountActual (không tự cộng VAT 10%)
        var taxable = Math.Max(0m, subTotal - discount);
        var vatRate = input.VatRate.HasValue && input.VatRate.Value > 0 ? input.VatRate.Value : 0m;
        var vatAmt = vatRate > 0 ? Math.Round(taxable * vatRate / 100m, 0) : 0m;
        var total = taxable + vatAmt;
        var orderCode = $"ORD{DateTime.UtcNow:yyyyMMddHHmmss}{_rng.Next(100, 999)}";
        var payMethod = string.IsNullOrWhiteSpace(input.PaymentMethod) ? "VNPAY" : input.PaymentMethod.Trim().ToUpperInvariant();

        var order = new PackageOrder
        {
            NntId = nnt.Id,
            TaxCode = nnt.Mst,
            OrderCode = orderCode,
            PackageId = pkg.Id,
            PackageCode = combinedCode,
            PackageName = combinedName,
            Quantity = qty,
            InvoiceQuantity = invQtySum * qty,
            DurationMonths = pkg.DurationMonths,
            UnitPrice = unitSum,
            SubTotal = subTotal,
            DiscountCode = discCode,
            DiscountAmount = discount,
            VatRate = vatRate,
            VatAmount = vatAmt,
            TotalPrice = total,
            OrderDate = DateTime.UtcNow,
            PaymentMethod = payMethod,
            PaymentStatus = input.PayImmediately ? 1 : 0,
            ActivationDate = input.PayImmediately ? DateTime.UtcNow : null,
            ExpiryDate = input.PayImmediately ? DateTime.UtcNow.AddMonths(pkg.DurationMonths) : null,
            InvoiceBuyerName = NullIfBlank(input.InvoiceBuyerName) ?? nnt.Name,
            InvoiceBuyerTaxCode = NullIfBlank(input.InvoiceBuyerTaxCode) ?? nnt.Mst,
            InvoiceBuyerAddress = NullIfBlank(input.InvoiceBuyerAddress) ?? nnt.Address,
            InvoiceBuyerEmail = NullIfBlank(input.InvoiceBuyerEmail) ?? nnt.Email,
            Remark = NullIfBlank(input.Remark),
            CreateBy = string.IsNullOrWhiteSpace(actor) ? "register" : actor.Trim()
        };
        db.PackageOrders.Add(order);

        if (input.PayImmediately)
        {
            nnt.PackageCode = pkg.PackageCode;
            nnt.QtyLicense += order.InvoiceQuantity;
            nnt.LogLuDTimeUtc = DateTime.UtcNow;
            db.Messages.Add(new TranMessage
            {
                NntId = nnt.Id,
                Type = MsgType.RegisterNnt,
                Dir = MsgDir.Out,
                Code = "102",
                Text = $"Kích hoạt gói {pkg.PackageCode} (+{order.InvoiceQuantity} HĐ) cho MST {nnt.Mst} — {orderCode}"
            });
        }

        await db.SaveChangesAsync();
        order.Nnt = nnt;
        order.Package = pkg;
        return (true, $"Đã tạo đơn mua gói {pkg.PackageName} ({orderCode}).", order);
    }

    public async Task<(bool ok, string msg, PackageOrder? order)> PayPackageOrderAsync(int orderId, string? paymentMethod = null, string? actor = null)
    {
        var order = await db.PackageOrders.Include(o => o.Nnt).Include(o => o.Package).FirstOrDefaultAsync(o => o.Id == orderId);
        if (order == null) return (false, "ERR_ORDER_NOT_FOUND: Không tìm thấy đơn hàng gói cước.", null);
        if (order.PaymentStatus == 1) return (false, "ERR_ORDER_EXISTS: Đơn hàng này đã được thanh toán và kích hoạt trước đó.", null);
        if (order.PaymentStatus == 2) return (false, "ERR_PAYMENT_FAILED: Đơn hàng đã bị hủy, không thể thanh toán.", null);

        if (!string.IsNullOrWhiteSpace(paymentMethod)) order.PaymentMethod = paymentMethod.Trim().ToUpperInvariant();
        order.PaymentStatus = 1;
        order.ActivationDate = DateTime.UtcNow;
        order.ExpiryDate = DateTime.UtcNow.AddMonths(order.DurationMonths);
        order.UpdatedAt = DateTime.UtcNow;

        if (order.Nnt != null)
        {
            order.Nnt.PackageCode = order.PackageCode;
            order.Nnt.QtyLicense += order.InvoiceQuantity;
            order.Nnt.LogLuDTimeUtc = DateTime.UtcNow;
            order.Nnt.LogLuBy = string.IsNullOrWhiteSpace(actor) ? "payment" : actor.Trim();
            db.Messages.Add(new TranMessage
            {
                NntId = order.NntId,
                Type = MsgType.RegisterNnt,
                Dir = MsgDir.In,
                Code = "200",
                Text = $"Thanh toán thành công {order.OrderCode}: cộng {order.InvoiceQuantity} HĐ vào MST {order.TaxCode}"
            });
        }
        await db.SaveChangesAsync();
        return (true, $"Thanh toán & kích hoạt gói {order.PackageName} thành công!", order);
    }

    public async Task<(bool ok, string msg, PackageOrder? order)> CancelPackageOrderAsync(int orderId, string? actor = null)
    {
        var order = await db.PackageOrders.Include(o => o.Nnt).FirstOrDefaultAsync(o => o.Id == orderId);
        if (order == null) return (false, "ERR_ORDER_NOT_FOUND: Không tìm thấy đơn hàng.", null);
        if (order.PaymentStatus == 1) return (false, "ERR_PAYMENT_FAILED: Đơn hàng đã thanh toán, không thể hủy.", null);
        order.PaymentStatus = 2;
        order.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return (true, $"Đã hủy đơn hàng {order.OrderCode}.", order);
    }

    // ===== Wave 4 Screen 3: DMS_Invoice/HoaDonCho.cshtml =====
    public Task<List<DmsInvoice>> DmsInvoicesAsync(DmsInvoiceFilter? filter = null)
    {
        var query = db.DmsInvoices.Include(d => d.Nnt).AsQueryable();
        if (filter != null)
        {
            if (!string.IsNullOrWhiteSpace(filter.TaxCode))
            {
                var tax = filter.TaxCode.Trim();
                query = query.Where(d => d.TaxCode == tax);
            }
            if (!string.IsNullOrWhiteSpace(filter.InvoiceNo))
            {
                var invCode = filter.InvoiceNo.Trim();
                query = query.Where(d => d.InvoiceNo == invCode || d.TransactionId == invCode || d.RefId == invCode);
            }
            if (!string.IsNullOrWhiteSpace(filter.BuyerName))
            {
                var pat = $"%{filter.BuyerName.Trim()}%";
                query = query.Where(d => EF.Functions.Like(d.BuyerName, pat) || (d.BuyerUnitName != null && EF.Functions.Like(d.BuyerUnitName, pat)));
            }
            if (filter.Status.HasValue)
                query = query.Where(d => d.Status == filter.Status.Value);
            if (filter.FromDate.HasValue)
            {
                var f = filter.FromDate.Value.Date;
                query = query.Where(d => d.InvoiceDate >= f);
            }
            if (filter.ToDate.HasValue)
            {
                var t = filter.ToDate.Value.Date.AddDays(1);
                query = query.Where(d => d.InvoiceDate < t);
            }
        }
        return query.OrderByDescending(d => d.Id).AsNoTracking().ToListAsync();
    }

    public Task<DmsInvoice?> GetDmsInvoiceAsync(int id)
        => db.DmsInvoices.Include(d => d.Nnt).FirstOrDefaultAsync(d => d.Id == id);

    public async Task<(bool ok, string msg, DmsInvoice? dms)> CreateDmsInvoiceAsync(DmsInvoice input, string? actor = null)
    {
        var tax = (input.TaxCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(tax))
            return (false, "MST người bán (TaxCode) không được trống!", null);
        var nnt = await db.Nnts.FirstOrDefaultAsync(n => n.Mst == tax);
        if (nnt == null)
            return (false, $"ERR_TAXCODE_NOT_EXISTS: Không tìm thấy NNT với MST {tax}!", null);
        if (string.IsNullOrWhiteSpace(input.BuyerName))
            return (false, "Tên người mua (BuyerName) không được trống!", null);
        if (input.TotalAmountWithoutVat < 0 || input.VatRate < 0)
            return (false, "ERR_INVALID_DATA_FORMAT: Tiền hàng và thuế suất không được âm!", null);

        var txId = string.IsNullOrWhiteSpace(input.TransactionId)
            ? $"TXN-DMS-{DateTime.UtcNow:yyyyMMddHHmmss}{_rng.Next(10, 99)}"
            : input.TransactionId.Trim();
        if (await db.DmsInvoices.AnyAsync(d => d.TransactionId == txId))
            return (false, $"Mã tra cứu giao dịch {txId} đã tồn tại.", null);

        var vatAmt = input.TotalVatAmount > 0 ? input.TotalVatAmount : Math.Round(input.TotalAmountWithoutVat * input.VatRate / 100m, 0);
        var totalAmt = input.TotalAmount > 0 ? input.TotalAmount : input.TotalAmountWithoutVat + vatAmt;

        var entity = new DmsInvoice
        {
            NntId = nnt.Id,
            RefId = string.IsNullOrWhiteSpace(input.RefId) ? $"DMS-{DateTime.UtcNow:yyyyMMddHHmmss}" : input.RefId.Trim(),
            TransactionId = txId,
            TaxCode = tax,
            InvoiceTemplate = string.IsNullOrWhiteSpace(input.InvoiceTemplate) ? "1" : input.InvoiceTemplate.Trim(),
            InvoiceSeries = string.IsNullOrWhiteSpace(input.InvoiceSeries) ? "1C26TAA" : input.InvoiceSeries.Trim().ToUpperInvariant(),
            InvoiceNo = NullIfBlank(input.InvoiceNo),
            InvoiceDate = input.InvoiceDate == default ? DateTime.Today : input.InvoiceDate.Date,
            BuyerTaxCode = NullIfBlank(input.BuyerTaxCode),
            BuyerName = input.BuyerName.Trim(),
            BuyerUnitName = NullIfBlank(input.BuyerUnitName) ?? input.BuyerName.Trim(),
            BuyerAddress = NullIfBlank(input.BuyerAddress),
            BuyerEmail = NullIfBlank(input.BuyerEmail),
            TotalAmountWithoutVat = input.TotalAmountWithoutVat,
            VatRate = input.VatRate,
            TotalVatAmount = vatAmt,
            TotalAmount = totalAmt,
            Status = 0,
            SourceType = string.IsNullOrWhiteSpace(input.SourceType) ? "DMS" : input.SourceType.Trim().ToUpperInvariant(),
            CreateBy = string.IsNullOrWhiteSpace(actor) ? "dms" : actor.Trim()
        };
        db.DmsInvoices.Add(entity);
        await db.SaveChangesAsync();
        entity.Nnt = nnt;
        return (true, $"Đã tiếp nhận hóa đơn chờ DMS {entity.TransactionId}.", entity);
    }

    public async Task<(bool ok, string msg, DmsInvoice? dms)> ApproveDmsInvoiceAsync(int id, string? actor = null)
    {
        var dms = await db.DmsInvoices.Include(d => d.Nnt).FirstOrDefaultAsync(d => d.Id == id);
        if (dms == null) return (false, "ERR_DMS_INVOICE_NOT_FOUND: Không tìm thấy hóa đơn chờ DMS.", null);
        if (dms.Status == 3) return (false, "ERR_STATUS_LOCKED: Hóa đơn đã phát hành chính thức, không thể duyệt lại.", null);
        dms.Status = 1;
        dms.DetailErr = null;
        dms.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return (true, $"Đã duyệt hóa đơn chờ {dms.TransactionId}.", dms);
    }

    public async Task<(bool ok, string msg, DmsInvoice? dms)> RejectDmsInvoiceAsync(int id, string? reason, string? actor = null)
    {
        var dms = await db.DmsInvoices.Include(d => d.Nnt).FirstOrDefaultAsync(d => d.Id == id);
        if (dms == null) return (false, "ERR_DMS_INVOICE_NOT_FOUND: Không tìm thấy hóa đơn chờ DMS.", null);
        if (dms.Status == 3) return (false, "ERR_STATUS_LOCKED: Hóa đơn đã phát hành chính thức, không thể từ chối.", null);
        if (string.IsNullOrWhiteSpace(reason)) return (false, "Vui lòng nhập lý do từ chối.", null);
        dms.Status = 2;
        dms.DetailErr = reason.Trim();
        dms.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return (true, $"Đã từ chối hóa đơn chờ {dms.TransactionId}.", dms);
    }

    public async Task<(bool ok, string msg, DmsInvoice? dms, Invoice? issued)> IssueDmsInvoiceAsync(int id, string? serialNumberCa = null, string? actor = null)
    {
        var dms = await db.DmsInvoices.Include(d => d.Nnt).FirstOrDefaultAsync(d => d.Id == id);
        if (dms == null) return (false, "ERR_DMS_INVOICE_NOT_FOUND: Không tìm thấy hóa đơn chờ DMS.", null, null);
        if (dms.Status == 3) return (false, "ERR_STATUS_LOCKED: Hóa đơn DMS đã được phát hành chính thức.", null, null);
        if (dms.Status == 2) return (false, "ERR_STATUS_LOCKED: Hóa đơn đang ở trạng thái từ chối/lỗi.", null, null);

        var nnt = dms.Nnt ?? await db.Nnts.FirstOrDefaultAsync(n => n.Mst == dms.TaxCode);
        if (nnt == null) return (false, "ERR_TAXCODE_NOT_EXISTS: Không tìm thấy NNT người bán.", null, null);
        if (nnt.FlagActive == "0" || nnt.QtyLicense <= 0)
            return (false, "ERR_QUOTA_EXHAUSTED: Doanh nghiệp đã hết hạn mức phát hành hoặc đang bị khóa!", null, null);

        var invNo = dms.InvoiceNo;
        if (string.IsNullOrWhiteSpace(invNo))
        {
            var maxNo = await db.Invoices.Where(i => i.NntId == nnt.Id).CountAsync() + 1;
            invNo = maxNo.ToString("D8");
        }

        var serialCa = NullIfBlank(serialNumberCa) ?? nnt.CaNumber ?? "5401010203040506";
        var invCode = dms.TransactionId;
        if (await db.Invoices.AnyAsync(i => i.InvoiceCode == invCode))
            invCode = $"{dms.TransactionId}_{_rng.Next(10, 99)}";

        var inv = new Invoice
        {
            NntId = nnt.Id,
            InvoiceCode = invCode,
            InvoiceType = "01GTKT",
            InvoiceType2 = dms.SourceType,
            FormNo = dms.InvoiceTemplate,
            Symbol = dms.InvoiceSeries,
            No = invNo,
            SourceInvoiceCode = SourceInvoiceCodes.Root,
            InvoiceAdjType = InvoiceAdjTypes.Normal,
            BuyerName = string.IsNullOrWhiteSpace(dms.BuyerUnitName) ? dms.BuyerName : dms.BuyerUnitName,
            CustomerNntBuyerName = dms.BuyerName,
            BuyerMst = dms.BuyerTaxCode,
            BuyerAddress = dms.BuyerAddress,
            CustomerNntEmail = dms.BuyerEmail,
            EmailSend = dms.BuyerEmail,
            Amount = dms.TotalAmountWithoutVat,
            VatRate = dms.VatRate,
            TotalValVatOverride = dms.TotalVatAmount,
            TotalValPmt = dms.TotalAmount,
            IssuedDate = dms.InvoiceDate,
            SignedDate = DateTime.UtcNow,
            SerialNumberCa = serialCa,
            Status = InvoiceStatus.Draft,
            CreateBy = string.IsNullOrWhiteSpace(actor) ? "dms_issue" : actor.Trim(),
            Remark = $"Phát hành từ DMS RefId={dms.RefId}"
        };
        inv.Details.Add(new InvoiceDtl
        {
            Idx = 1,
            Stt = 1,
            InvoiceDtlType = InvoiceDtlTypes.Goods,
            SpecCode = dms.RefId,
            SpecName = $"Hàng hóa dịch vụ theo chứng từ DMS {dms.RefId}",
            UnitName = "Lô",
            Qty = 1,
            UnitPrice = dms.TotalAmountWithoutVat,
            ValInvoice = dms.TotalAmountWithoutVat,
            VatRateCode = $"VAT{(int)dms.VatRate}",
            VatRate = dms.VatRate,
            ValTax = dms.TotalVatAmount,
            ValAfterTax = dms.TotalAmount
        });
        db.Invoices.Add(inv);
        await db.SaveChangesAsync();

        if (nnt.RegStatus == RegStatus.Registered)
        {
            inv.Status = InvoiceStatus.Accepted;
            inv.SentAt = DateTime.UtcNow;
            inv.TctCode = $"00{DateTime.UtcNow:yyMMdd}{inv.Id:D8}";
        }

        dms.Status = 3;
        dms.IssuedInvoiceId = inv.Id;
        dms.InvoiceNo = inv.No;
        dms.SignedDate = inv.SignedDate;
        dms.SerialNumberCa = serialCa;
        dms.DetailErr = null;
        dms.UpdatedAt = DateTime.UtcNow;

        db.Messages.Add(new TranMessage
        {
            InvoiceId = inv.Id,
            NntId = nnt.Id,
            Type = MsgType.SendInvoice,
            Dir = MsgDir.Out,
            Code = inv.Status == InvoiceStatus.Accepted ? "202" : "300",
            Text = $"Phát hành hóa đơn DMS {dms.RefId} -> Invoice #{inv.Id} ({inv.Symbol}-{inv.No})"
        });
        await db.SaveChangesAsync();
        return (true, $"Đã phát hành chính thức hóa đơn {inv.Symbol}-{inv.No} từ DMS.", dms, inv);
    }

    public async Task<(int okCount, int failCount, List<string> messages)> BatchIssueDmsInvoicesAsync(List<int> ids, string? serialNumberCa = null, string? actor = null)
    {
        int okCount = 0, failCount = 0;
        var msgs = new List<string>();
        foreach (var id in ids.Distinct())
        {
            var (ok, msg, _, _) = await IssueDmsInvoiceAsync(id, serialNumberCa, actor);
            if (ok) okCount++; else failCount++;
            msgs.Add(msg);
        }
        return (okCount, failCount, msgs);
    }

    public async Task<(bool ok, string msg)> DeleteDmsInvoiceAsync(int id, string? actor = null)
    {
        var dms = await db.DmsInvoices.FirstOrDefaultAsync(d => d.Id == id);
        if (dms == null) return (false, "ERR_DMS_INVOICE_NOT_FOUND: Không tìm thấy hóa đơn chờ DMS.");
        if (dms.Status == 3) return (false, "ERR_STATUS_LOCKED: Hóa đơn đã phát hành chính thức không thể xóa.");
        db.DmsInvoices.Remove(dms);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa hóa đơn chờ DMS {dms.TransactionId}.");
    }

    // ===== Wave 4 Screen 4: Register/MauNVAT.cshtml =====
    private static readonly Regex _tt78TemplateRegex = new(@"^([1-6]|([1-6]/\d{3})|(0[1-6][A-Z0-9]+/\d{3}))$", RegexOptions.Compiled);
    private static readonly Regex _tt78SeriesRegex = new(@"^[0-9A-Z]{6,8}$", RegexOptions.Compiled);
    private static readonly HashSet<string> _allowedImgExt = new(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg", ".svg" };

    public Task<List<InvoiceTemplateConfig>> InvoiceTemplateConfigsAsync(
        string? invoiceTemplate = null, string? invoiceSeries = null, string? templateName = null, string? taxCode = null, string? groupCode = null)
    {
        var query = db.InvoiceTemplateConfigs.Include(t => t.Nnt).AsQueryable();
        if (!string.IsNullOrWhiteSpace(groupCode))
        {
            var grp = groupCode.Trim().ToUpperInvariant();
            query = query.Where(t => t.GroupCode == grp);
        }
        if (!string.IsNullOrWhiteSpace(taxCode))
        {
            var tax = taxCode.Trim();
            query = query.Where(t => t.TaxCode == tax);
        }
        if (!string.IsNullOrWhiteSpace(invoiceTemplate))
        {
            var formNo = invoiceTemplate.Trim();
            query = query.Where(t => t.InvoiceTemplate == formNo);
        }
        if (!string.IsNullOrWhiteSpace(invoiceSeries))
        {
            var ser = invoiceSeries.Trim().ToUpperInvariant();
            query = query.Where(t => t.InvoiceSeries == ser);
        }
        if (!string.IsNullOrWhiteSpace(templateName))
        {
            var code = templateName.Trim().ToUpperInvariant();
            var pat = $"%{templateName.Trim()}%";
            query = query.Where(t => EF.Functions.Like(t.TemplateName, pat) || t.TemplateCode == code);
        }
        return query.OrderByDescending(t => t.IsDefault).ThenByDescending(t => t.Id).AsNoTracking().ToListAsync();
    }

    public Task<InvoiceTemplateConfig?> GetInvoiceTemplateConfigAsync(int id)
        => db.InvoiceTemplateConfigs.Include(t => t.Nnt).FirstOrDefaultAsync(t => t.Id == id);

    public async Task<(bool ok, string msg, InvoiceTemplateConfig? tpl)> CreateInvoiceTemplateConfigAsync(InvoiceTemplateConfig input, string? actor = null)
    {
        var (mstOk, _) = ValidateMstChecksum(input.TaxCode);
        if (!mstOk)
            return (false, "ERR_TAXCODE_INVALID: MST đơn vị phát hành mẫu không hợp lệ!", null);
        var tax = input.TaxCode!.Trim();
        var nnt = await db.Nnts.FirstOrDefaultAsync(n => n.Mst == tax);

        var formNo = (input.InvoiceTemplate ?? "").Trim().ToUpperInvariant();
        if (!_tt78TemplateRegex.IsMatch(formNo))
            return (false, "ERR_TEMPLATE_CODE_INVALID: Mẫu số hóa đơn không đúng chuẩn TT78 (VD: 1, 2, 1/001)!", null);

        var series = (input.InvoiceSeries ?? "").Trim().ToUpperInvariant();
        if (!_tt78SeriesRegex.IsMatch(series))
            return (false, "ERR_TEMPLATE_CODE_INVALID: Ký hiệu hóa đơn phải gồm 6-8 ký tự chữ hoa và số (VD: 1C26TAA)!", null);

        if (string.IsNullOrWhiteSpace(input.TemplateName))
            return (false, "Tên mẫu hóa đơn (TemplateName) không được trống!", null);

        if (!IsValidImagePath(input.LogoPath) || !IsValidImagePath(input.BackgroundFile))
            return (false, "ERR_FILE_FORMAT_INVALID: File logo/nền chỉ chấp nhận định dạng .png, .jpg, .jpeg, .svg!", null);

        if (await db.InvoiceTemplateConfigs.AnyAsync(t => t.TaxCode == tax && t.InvoiceTemplate == formNo && t.InvoiceSeries == series))
            return (false, $"ERR_SERIES_DUPLICATE: Mẫu số {formNo} - Ký hiệu {series} đã tồn tại cho MST {tax}!", null);

        var grp = string.IsNullOrWhiteSpace(input.GroupCode) ? "MAUNVAT" : input.GroupCode.Trim().ToUpperInvariant();
        var code = string.IsNullOrWhiteSpace(input.TemplateCode)
            ? $"{grp}_{DateTime.UtcNow:yyyyMMddHHmmss}_{_rng.Next(10, 99)}"
            : input.TemplateCode.Trim().ToUpperInvariant();
        if (await db.InvoiceTemplateConfigs.AnyAsync(t => t.TemplateCode == code))
            return (false, $"ERR_TEMPLATE_CODE_INVALID: Mã mẫu {code} đã tồn tại!", null);

        if (input.IsDefault)
        {
            var others = await db.InvoiceTemplateConfigs.Where(t => t.TaxCode == tax && t.IsDefault).ToListAsync();
            foreach (var o in others) o.IsDefault = false;
        }

        var entity = new InvoiceTemplateConfig
        {
            NntId = nnt?.Id,
            TaxCode = tax,
            SellerName = string.IsNullOrWhiteSpace(input.SellerName) ? (nnt?.Name ?? tax) : input.SellerName.Trim(),
            SellerAddress = NullIfBlank(input.SellerAddress) ?? nnt?.Address,
            SellerPhone = NullIfBlank(input.SellerPhone) ?? nnt?.NntPhone,
            SellerBankAccount = NullIfBlank(input.SellerBankAccount),
            TemplateCode = code,
            TemplateName = input.TemplateName.Trim(),
            InvoiceTemplate = formNo,
            InvoiceSeries = series,
            TemplateType = string.IsNullOrWhiteSpace(input.TemplateType) ? "C" : input.TemplateType.Trim().ToUpperInvariant(),
            GroupCode = grp,
            LogoPath = NullIfBlank(input.LogoPath),
            BackgroundFile = NullIfBlank(input.BackgroundFile),
            BannerColor = NullIfBlank(input.BannerColor),
            InvoiceTitleEn = NullIfBlank(input.InvoiceTitleEn),
            XmlContent = NullIfBlank(input.XmlContent),
            FooterNote = NullIfBlank(input.FooterNote),
            IsDefault = input.IsDefault,
            IsActive = input.IsActive,
            CreateBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim()
        };
        db.InvoiceTemplateConfigs.Add(entity);
        await SyncTemplateToTempInvoiceAsync(entity, nnt, actor);
        await db.SaveChangesAsync();
        return (true, $"Đã tạo cấu hình mẫu hóa đơn {entity.TemplateCode} ({entity.InvoiceTemplate}-{entity.InvoiceSeries}).", entity);
    }

    public async Task<(bool ok, string msg, InvoiceTemplateConfig? tpl)> UpdateInvoiceTemplateConfigAsync(int id, InvoiceTemplateConfigUpdateInput input, string? actor = null)
    {
        var existing = await db.InvoiceTemplateConfigs.FirstOrDefaultAsync(t => t.Id == id);
        if (existing == null) return (false, "ERR_TEMPLATE_NOT_FOUND: Không tìm thấy mẫu hóa đơn.", null);

        var formNo = input.InvoiceTemplate != null ? input.InvoiceTemplate.Trim().ToUpperInvariant() : existing.InvoiceTemplate;
        var series = input.InvoiceSeries != null ? input.InvoiceSeries.Trim().ToUpperInvariant() : existing.InvoiceSeries;
        if (!_tt78TemplateRegex.IsMatch(formNo))
            return (false, "ERR_TEMPLATE_CODE_INVALID: Mẫu số hóa đơn không đúng chuẩn TT78!", null);
        if (!_tt78SeriesRegex.IsMatch(series))
            return (false, "ERR_TEMPLATE_CODE_INVALID: Ký hiệu hóa đơn không đúng chuẩn TT78!", null);

        if ((formNo != existing.InvoiceTemplate || series != existing.InvoiceSeries) &&
            await db.InvoiceTemplateConfigs.AnyAsync(t => t.Id != id && t.TaxCode == existing.TaxCode && t.InvoiceTemplate == formNo && t.InvoiceSeries == series))
            return (false, $"ERR_SERIES_DUPLICATE: Mẫu số {formNo} - Ký hiệu {series} đã tồn tại!", null);

        if (!IsValidImagePath(input.LogoPath) || !IsValidImagePath(input.BackgroundFile))
            return (false, "ERR_FILE_FORMAT_INVALID: File logo/nền chỉ chấp nhận .png, .jpg, .jpeg, .svg!", null);

        if (input.IsDefault == true)
        {
            var others = await db.InvoiceTemplateConfigs.Where(t => t.Id != id && t.TaxCode == existing.TaxCode && t.IsDefault).ToListAsync();
            foreach (var o in others) o.IsDefault = false;
        }

        if (input.SellerName != null) existing.SellerName = input.SellerName.Trim();
        if (input.SellerAddress != null) existing.SellerAddress = NullIfBlank(input.SellerAddress);
        if (input.SellerPhone != null) existing.SellerPhone = NullIfBlank(input.SellerPhone);
        if (input.SellerBankAccount != null) existing.SellerBankAccount = NullIfBlank(input.SellerBankAccount);
        if (input.TemplateName != null) existing.TemplateName = input.TemplateName.Trim();
        existing.InvoiceTemplate = formNo;
        existing.InvoiceSeries = series;
        if (input.TemplateType != null) existing.TemplateType = input.TemplateType.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(input.GroupCode)) existing.GroupCode = input.GroupCode.Trim().ToUpperInvariant();
        if (input.LogoPath != null) existing.LogoPath = NullIfBlank(input.LogoPath);
        if (input.BackgroundFile != null) existing.BackgroundFile = NullIfBlank(input.BackgroundFile);
        if (input.BannerColor != null) existing.BannerColor = NullIfBlank(input.BannerColor);
        if (input.InvoiceTitleEn != null) existing.InvoiceTitleEn = NullIfBlank(input.InvoiceTitleEn);
        if (input.XmlContent != null) existing.XmlContent = NullIfBlank(input.XmlContent);
        if (input.FooterNote != null) existing.FooterNote = NullIfBlank(input.FooterNote);
        if (input.IsDefault.HasValue) existing.IsDefault = input.IsDefault.Value;
        if (input.IsActive.HasValue) existing.IsActive = input.IsActive.Value;
        existing.UpdatedAt = DateTime.UtcNow;

        var nnt = await db.Nnts.FirstOrDefaultAsync(n => n.Mst == existing.TaxCode);
        await SyncTemplateToTempInvoiceAsync(existing, nnt, actor);
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật mẫu hóa đơn {existing.TemplateCode}.", existing);
    }

    private async Task SyncTemplateToTempInvoiceAsync(InvoiceTemplateConfig cfg, Nnt? nnt, string? actor)
    {
        var temp = await db.TempInvoices.FirstOrDefaultAsync(t => t.TInvoiceCode == cfg.TemplateCode);
        if (temp == null)
        {
            db.TempInvoices.Add(new TempInvoice
            {
                NntId = cfg.NntId ?? nnt?.Id,
                TInvoiceCode = cfg.TemplateCode,
                TInvoiceName = cfg.TemplateName,
                InvoiceType = cfg.InvoiceTemplate == "2" ? "02GTTT" : "01GTKT",
                FormNo = cfg.InvoiceTemplate,
                Symbol = cfg.InvoiceSeries,
                InvoiceTGroupCode = cfg.GroupCode,
                FlagCqtCode = cfg.TemplateType == "K" ? "K" : "C",
                FlagActive = cfg.IsActive ? "1" : "0",
                Status = cfg.IsActive ? "ISSUED" : "DRAFT",
                Mst = cfg.TaxCode,
                NntName = cfg.SellerName,
                NntAddress = cfg.SellerAddress,
                NntPhone = cfg.SellerPhone,
                NntAccNo = cfg.SellerBankAccount,
                Note = cfg.FooterNote,
                CreateBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim()
            });
        }
        else
        {
            temp.TInvoiceName = cfg.TemplateName;
            temp.FormNo = cfg.InvoiceTemplate;
            temp.Symbol = cfg.InvoiceSeries;
            temp.InvoiceTGroupCode = cfg.GroupCode;
            temp.FlagCqtCode = cfg.TemplateType == "K" ? "K" : "C";
            temp.FlagActive = cfg.IsActive ? "1" : "0";
            temp.Mst = cfg.TaxCode;
            temp.NntName = cfg.SellerName;
            temp.NntAddress = cfg.SellerAddress;
            temp.NntPhone = cfg.SellerPhone;
            temp.NntAccNo = cfg.SellerBankAccount;
            temp.Note = cfg.FooterNote;
            temp.UpdatedAt = DateTime.UtcNow;
        }
    }

    public async Task<(bool ok, string msg, InvoiceTemplateConfig? tpl)> ActivateInvoiceTemplateConfigAsync(int id, bool setDefault = true, string? actor = null)
    {
        var existing = await db.InvoiceTemplateConfigs.FirstOrDefaultAsync(t => t.Id == id);
        if (existing == null) return (false, "ERR_TEMPLATE_NOT_FOUND: Không tìm thấy mẫu hóa đơn.", null);

        existing.IsActive = true;
        if (setDefault)
        {
            var others = await db.InvoiceTemplateConfigs.Where(t => t.Id != id && t.TaxCode == existing.TaxCode && t.IsDefault).ToListAsync();
            foreach (var o in others) o.IsDefault = false;
            existing.IsDefault = true;
        }
        existing.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return (true, $"Đã kích hoạt mẫu hóa đơn {existing.TemplateCode}.", existing);
    }

    public async Task<(bool ok, string msg)> DeleteInvoiceTemplateConfigAsync(int id)
    {
        var existing = await db.InvoiceTemplateConfigs.FirstOrDefaultAsync(t => t.Id == id);
        if (existing == null) return (false, "ERR_TEMPLATE_NOT_FOUND: Không tìm thấy mẫu hóa đơn.");
        db.InvoiceTemplateConfigs.Remove(existing);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa mẫu hóa đơn {existing.TemplateCode}.");
    }

    private static bool IsValidImagePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return true;
        var ext = Path.GetExtension(path.Trim());
        return !string.IsNullOrEmpty(ext) && _allowedImgExt.Contains(ext);
    }

    // ===== Wave 4 Screen 5: Invoice_Invoice/InvoiceOut.cshtml (Quản lý Hóa đơn đầu vào) =====
    public Task<List<InvoiceInput>> InvoiceInputsAsync(InvoiceInputFilter? filter = null)
    {
        var query = db.InvoiceInputs.Include(i => i.Nnt).AsQueryable();
        if (filter != null)
        {
            if (!string.IsNullOrWhiteSpace(filter.CustomerMst))
            {
                var cmst = filter.CustomerMst.Trim();
                query = query.Where(i => i.CustomerMst == cmst);
            }
            if (!string.IsNullOrWhiteSpace(filter.Mst))
            {
                var mst = filter.Mst.Trim();
                query = query.Where(i => i.Mst == mst);
            }
            if (!string.IsNullOrWhiteSpace(filter.NntFullName))
            {
                var pat = $"%{filter.NntFullName.Trim()}%";
                query = query.Where(i => EF.Functions.Like(i.NntFullName, pat));
            }
            if (!string.IsNullOrWhiteSpace(filter.FormNo))
            {
                var formNo = filter.FormNo.Trim();
                query = query.Where(i => i.FormNo == formNo);
            }
            if (!string.IsNullOrWhiteSpace(filter.Sign))
            {
                var sign = filter.Sign.Trim();
                query = query.Where(i => i.Sign == sign);
            }
            if (!string.IsNullOrWhiteSpace(filter.InvoiceNo))
            {
                var invNo = filter.InvoiceNo.Trim();
                query = query.Where(i => i.InvoiceNo == invNo);
            }
            if (!string.IsNullOrWhiteSpace(filter.InvoiceCode))
            {
                var code = filter.InvoiceCode.Trim();
                query = query.Where(i => i.InvoiceCode == code);
            }
            if (!string.IsNullOrWhiteSpace(filter.InvoiceStatus))
            {
                var st = filter.InvoiceStatus.Trim().ToUpperInvariant();
                query = query.Where(i => i.InvoiceStatus == st);
            }
            if (filter.NgayHdFrom.HasValue)
            {
                var f = filter.NgayHdFrom.Value.Date;
                query = query.Where(i => i.InvoiceDateUtc >= f);
            }
            if (filter.NgayHdTo.HasValue)
            {
                var t = filter.NgayHdTo.Value.Date.AddDays(1);
                query = query.Where(i => i.InvoiceDateUtc < t);
            }
        }
        return query.OrderByDescending(i => i.InvoiceDateUtc).ThenByDescending(i => i.Id).AsNoTracking().ToListAsync();
    }

    public Task<InvoiceInput?> GetInvoiceInputAsync(int id)
        => db.InvoiceInputs.Include(i => i.Nnt).FirstOrDefaultAsync(i => i.Id == id);

    public async Task<(bool ok, string msg, InvoiceInput? inv)> CreateInvoiceInputAsync(InvoiceInput input, string? actor = null)
    {
        var (mstOk, _) = ValidateMstChecksum(input.Mst);
        if (!mstOk)
            return (false, "ERR_TAXCODE_INVALID: MST bên bán hóa đơn đầu vào không hợp lệ!", null);
        var (cmstOk, _) = ValidateMstChecksum(input.CustomerMst);
        if (!cmstOk)
            return (false, "ERR_TAXCODE_INVALID: MST bên mua hóa đơn đầu vào không hợp lệ!", null);
        if (string.IsNullOrWhiteSpace(input.NntFullName))
            return (false, "Tên bên bán (NNTFullName) không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.FormNo) || string.IsNullOrWhiteSpace(input.Sign) || string.IsNullOrWhiteSpace(input.InvoiceNo))
            return (false, "Mẫu số, Ký hiệu và Số hóa đơn đầu vào không được trống!", null);
        if (input.TotalValInvoice < 0 || input.TotalValVat < 0 || input.TotalValPmt < 0)
            return (false, "Giá trị hóa đơn đầu vào không được âm!", null);

        var mst = input.Mst!.Trim();
        var cmst = input.CustomerMst!.Trim();
        var formNo = input.FormNo.Trim();
        var sign = input.Sign.Trim().ToUpperInvariant();
        var invNo = input.InvoiceNo.Trim();

        if (await db.InvoiceInputs.AnyAsync(i => i.Mst == mst && i.FormNo == formNo && i.Sign == sign && i.InvoiceNo == invNo))
            return (false, $"ERR_INVOICE_INPUT_EXISTS: Hóa đơn đầu vào {mst} - {formNo}/{sign}/{invNo} đã tồn tại!", null);

        var code = string.IsNullOrWhiteSpace(input.InvoiceCode)
            ? $"INP-{DateTime.UtcNow:yyyyMMddHHmmss}-{_rng.Next(10, 99)}"
            : input.InvoiceCode.Trim();
        if (await db.InvoiceInputs.AnyAsync(i => i.InvoiceCode == code))
            return (false, $"Số tra cứu hóa đơn đầu vào {code} đã tồn tại!", null);

        var buyerNnt = await db.Nnts.FirstOrDefaultAsync(n => n.Mst == cmst);
        var totalPmt = input.TotalValPmt > 0 ? input.TotalValPmt : input.TotalValInvoice + input.TotalValVat;

        var entity = new InvoiceInput
        {
            NntId = buyerNnt?.Id,
            InvoiceCode = code,
            Mst = mst,
            NntFullName = input.NntFullName.Trim(),
            NntFullAddress = NullIfBlank(input.NntFullAddress),
            NntPhone = NullIfBlank(input.NntPhone),
            NntEmail = NullIfBlank(input.NntEmail),
            NntAccNo = NullIfBlank(input.NntAccNo),
            NntBankName = NullIfBlank(input.NntBankName),
            CustomerMst = cmst,
            CustomerNntCode = NullIfBlank(input.CustomerNntCode),
            CustomerNntName = string.IsNullOrWhiteSpace(input.CustomerNntName) ? (buyerNnt?.Name ?? cmst) : input.CustomerNntName.Trim(),
            CustomerNntAddress = NullIfBlank(input.CustomerNntAddress) ?? buyerNnt?.Address,
            CustomerNntBuyerName = NullIfBlank(input.CustomerNntBuyerName),
            FormNo = formNo,
            Sign = sign,
            InvoiceNo = invNo,
            InvoiceDateUtc = input.InvoiceDateUtc == default ? DateTime.Today : input.InvoiceDateUtc.Date,
            TInvoiceCode = NullIfBlank(input.TInvoiceCode),
            PaymentMethodCode = string.IsNullOrWhiteSpace(input.PaymentMethodCode) ? "TMCK" : input.PaymentMethodCode.Trim().ToUpperInvariant(),
            CurrencyCode = string.IsNullOrWhiteSpace(input.CurrencyCode) ? "VND" : input.CurrencyCode.Trim().ToUpperInvariant(),
            CurrencyRate = input.CurrencyRate > 0 ? input.CurrencyRate : 1m,
            TotalValInvoice = input.TotalValInvoice,
            TotalValVat = input.TotalValVat,
            TotalValPmt = totalPmt,
            ValGoodsNotTaxable = input.ValGoodsNotTaxable,
            ValGoodsNotChargeTax = input.ValGoodsNotChargeTax,
            ValGoodsVat5 = input.ValGoodsVat5,
            ValVat5 = input.ValVat5,
            ValGoodsVat8 = input.ValGoodsVat8,
            ValVat8 = input.ValVat8,
            ValGoodsVat10 = input.ValGoodsVat10,
            ValVat10 = input.ValVat10,
            InvoiceVerifyCqtCode = NullIfBlank(input.InvoiceVerifyCqtCode),
            InvoiceStatus = string.IsNullOrWhiteSpace(input.InvoiceStatus) ? "PENDING" : input.InvoiceStatus.Trim().ToUpperInvariant(),
            FlagChange = string.IsNullOrWhiteSpace(input.FlagChange) ? "1" : input.FlagChange.Trim(),
            EmailSend = NullIfBlank(input.EmailSend),
            Remark = NullIfBlank(input.Remark),
            CreateBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim()
        };
        db.InvoiceInputs.Add(entity);
        await db.SaveChangesAsync();
        return (true, $"Đã lưu hóa đơn đầu vào {entity.Sign}-{entity.InvoiceNo} ({entity.InvoiceCode}).", entity);
    }

    public async Task<(bool ok, string msg, InvoiceInput? inv)> UpdateInvoiceInputAsync(int id, InvoiceInputUpdateInput input, string? actor = null)
    {
        var existing = await db.InvoiceInputs.FirstOrDefaultAsync(i => i.Id == id);
        if (existing == null) return (false, "Không tìm thấy hóa đơn đầu vào.", null);

        if (input.TotalValInvoice.HasValue && input.TotalValInvoice.Value < 0) return (false, "Tiền hàng không được âm.", null);
        if (input.TotalValVat.HasValue && input.TotalValVat.Value < 0) return (false, "Tiền thuế không được âm.", null);
        if (input.TotalValPmt.HasValue && input.TotalValPmt.Value < 0) return (false, "Tổng thanh toán không được âm.", null);

        if (input.NntFullName != null) existing.NntFullName = input.NntFullName.Trim();
        if (input.NntFullAddress != null) existing.NntFullAddress = NullIfBlank(input.NntFullAddress);
        if (input.NntPhone != null) existing.NntPhone = NullIfBlank(input.NntPhone);
        if (input.NntEmail != null) existing.NntEmail = NullIfBlank(input.NntEmail);
        if (input.CustomerNntName != null) existing.CustomerNntName = input.CustomerNntName.Trim();
        if (input.CustomerNntAddress != null) existing.CustomerNntAddress = NullIfBlank(input.CustomerNntAddress);
        if (input.CustomerNntBuyerName != null) existing.CustomerNntBuyerName = NullIfBlank(input.CustomerNntBuyerName);
        if (input.PaymentMethodCode != null) existing.PaymentMethodCode = input.PaymentMethodCode.Trim().ToUpperInvariant();
        if (input.CurrencyCode != null) existing.CurrencyCode = input.CurrencyCode.Trim().ToUpperInvariant();
        if (input.CurrencyRate.HasValue) existing.CurrencyRate = input.CurrencyRate.Value;
        if (input.TotalValInvoice.HasValue) existing.TotalValInvoice = input.TotalValInvoice.Value;
        if (input.TotalValVat.HasValue) existing.TotalValVat = input.TotalValVat.Value;
        if (input.TotalValPmt.HasValue) existing.TotalValPmt = input.TotalValPmt.Value;
        if (input.ValGoodsNotTaxable.HasValue) existing.ValGoodsNotTaxable = input.ValGoodsNotTaxable.Value;
        if (input.ValGoodsNotChargeTax.HasValue) existing.ValGoodsNotChargeTax = input.ValGoodsNotChargeTax.Value;
        if (input.ValGoodsVat5.HasValue) existing.ValGoodsVat5 = input.ValGoodsVat5.Value;
        if (input.ValVat5.HasValue) existing.ValVat5 = input.ValVat5.Value;
        if (input.ValGoodsVat8.HasValue) existing.ValGoodsVat8 = input.ValGoodsVat8.Value;
        if (input.ValVat8.HasValue) existing.ValVat8 = input.ValVat8.Value;
        if (input.ValGoodsVat10.HasValue) existing.ValGoodsVat10 = input.ValGoodsVat10.Value;
        if (input.ValVat10.HasValue) existing.ValVat10 = input.ValVat10.Value;
        if (input.InvoiceVerifyCqtCode != null) existing.InvoiceVerifyCqtCode = NullIfBlank(input.InvoiceVerifyCqtCode);
        if (input.InvoiceStatus != null) existing.InvoiceStatus = input.InvoiceStatus.Trim().ToUpperInvariant();
        if (input.EmailSend != null) existing.EmailSend = NullIfBlank(input.EmailSend);
        if (input.Remark != null) existing.Remark = NullIfBlank(input.Remark);
        existing.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật hóa đơn đầu vào {existing.InvoiceCode}.", existing);
    }

    public async Task<(bool ok, string msg, InvoiceInput? inv)> VerifyInvoiceInputAsync(int id, string status, string? verifyCode = null, string? actor = null)
    {
        var existing = await db.InvoiceInputs.FirstOrDefaultAsync(i => i.Id == id);
        if (existing == null) return (false, "Không tìm thấy hóa đơn đầu vào.", null);
        var st = (status ?? "").Trim().ToUpperInvariant();
        if (st is not ("APPROVED" or "REJECTED" or "CANCELLED" or "PENDING"))
            return (false, "Trạng thái hóa đơn đầu vào phải là PENDING/APPROVED/REJECTED/CANCELLED.", null);
        existing.InvoiceStatus = st;
        if (!string.IsNullOrWhiteSpace(verifyCode)) existing.InvoiceVerifyCqtCode = verifyCode.Trim();
        existing.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật trạng thái hóa đơn đầu vào {existing.InvoiceCode} → {st}.", existing);
    }

    public async Task<(bool ok, string msg)> DeleteInvoiceInputAsync(int id)
    {
        var existing = await db.InvoiceInputs.FirstOrDefaultAsync(i => i.Id == id);
        if (existing == null) return (false, "Không tìm thấy hóa đơn đầu vào.");
        if (existing.InvoiceStatus == "APPROVED")
            return (false, "ERR_STATUS_LOCKED: Hóa đơn đầu vào đã duyệt hợp lệ không thể xóa.");
        db.InvoiceInputs.Remove(existing);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa hóa đơn đầu vào {existing.InvoiceCode}.");
    }

    // ===== Wave 4 Screen 6: Report/Rpt_InvoiceInvoice_ResultUsed.cshtml =====
    public async Task<List<RptInvoiceResultUsedRow>> GetInvoiceUsageReportAsync(
        string? mst = null, string? invoiceType = null, string? formNo = null, string? sign = null, DateTime? fromDate = null, DateTime? toDate = null)
    {
        var from = (fromDate ?? new DateTime(DateTime.Today.Year, 1, 1)).Date;
        var to = (toDate ?? DateTime.Today).Date.AddDays(1);

        var tempQuery = db.TempInvoices.Include(t => t.Nnt).AsQueryable();
        var invQuery = db.Invoices.Include(i => i.Nnt).AsQueryable();

        if (!string.IsNullOrWhiteSpace(mst))
        {
            var m = mst.Trim();
            tempQuery = tempQuery.Where(t => t.Nnt != null && t.Nnt.Mst == m);
            invQuery = invQuery.Where(i => i.Nnt != null && i.Nnt.Mst == m);
        }
        if (!string.IsNullOrWhiteSpace(invoiceType))
        {
            var it = invoiceType.Trim();
            tempQuery = it == "01GTKT"
                ? tempQuery.Where(t => t.InvoiceType == it || string.IsNullOrEmpty(t.InvoiceType))
                : tempQuery.Where(t => t.InvoiceType == it);
            invQuery = it == "01GTKT"
                ? invQuery.Where(i => i.InvoiceType == it || string.IsNullOrEmpty(i.InvoiceType))
                : invQuery.Where(i => i.InvoiceType == it);
        }
        if (!string.IsNullOrWhiteSpace(formNo))
        {
            var fn = formNo.Trim();
            tempQuery = tempQuery.Where(t => t.FormNo == fn);
            invQuery = invQuery.Where(i => i.FormNo == fn);
        }
        if (!string.IsNullOrWhiteSpace(sign))
        {
            var sg = sign.Trim();
            tempQuery = tempQuery.Where(t => t.Symbol == sg);
            invQuery = invQuery.Where(i => i.Symbol == sg);
        }

        var temps = await tempQuery.AsNoTracking().ToListAsync();
        var invs = await invQuery.AsNoTracking().ToListAsync();

        var groups = new Dictionary<string, (TempInvoice? tpl, List<Invoice> list)>(StringComparer.OrdinalIgnoreCase);
        foreach (var t in temps)
        {
            var key = $"{t.InvoiceType ?? "01GTKT"}|{t.FormNo ?? "1"}|{t.Symbol ?? ""}";
            if (!groups.ContainsKey(key)) groups[key] = (t, new List<Invoice>());
        }
        foreach (var i in invs)
        {
            var key = $"{i.InvoiceType ?? "01GTKT"}|{i.FormNo ?? "1"}|{i.Symbol ?? ""}";
            if (!groups.TryGetValue(key, out var g)) g = (null, new List<Invoice>());
            g.list.Add(i);
            groups[key] = g;
        }

        var rows = new List<RptInvoiceResultUsedRow>();
        foreach (var kv in groups)
        {
            var tpl = kv.Value.tpl;
            var allInvs = kv.Value.list;
            var parts = kv.Key.Split('|');
            var invType = parts[0];
            var fNo = parts[1];
            var sym = parts[2];

            var beforePeriodCount = allInvs.Count(i => i.IssuedDate < from && i.Status != InvoiceStatus.Draft);
            var inPeriod = allInvs.Where(i => i.IssuedDate >= from && i.IssuedDate < to && i.Status != InvoiceStatus.Draft).ToList();
            var usedList = inPeriod.Where(i => i.Status is InvoiceStatus.Accepted or InvoiceStatus.Sent).ToList();
            var cancelList = inPeriod.Where(i => i.Status == InvoiceStatus.Cancelled).ToList();
            var delList = inPeriod.Where(i => i.Status == InvoiceStatus.Rejected).ToList();

            int rangeStart = tpl?.StartInvoiceNo ?? 1;
            int rangeEnd = tpl?.EndInvoiceNo ?? Math.Max(1000, beforePeriodCount + inPeriod.Count);
            int totalCap = Math.Max(0, rangeEnd - rangeStart + 1);
            int k1Start = rangeStart + beforePeriodCount;
            int k1TongSo = Math.Max(0, rangeEnd - k1Start + 1);

            var orderedNos = inPeriod.Select(i => i.No).Where(n => !string.IsNullOrWhiteSpace(n)).OrderBy(n => n).ToList();
            int k2Total = usedList.Count + delList.Count + cancelList.Count;
            int k3Remain = Math.Max(0, k1TongSo - k2Total);
            int k3Start = k3Remain > 0 ? k1Start + k2Total : 0;

            bool isInPeriod = tpl != null && tpl.CreatedAt >= from && tpl.CreatedAt < to;
            rows.Add(new RptInvoiceResultUsedRow
            {
                TInvoiceCode = tpl?.TInvoiceCode ?? $"AUTO_{fNo}_{sym}",
                InvoiceType = invType,
                InvoiceTypeName = invType == "02GTTT" ? "Hóa đơn bán hàng" : "Hóa đơn GTGT",
                FormNo = fNo,
                Sign = sym,
                K1TongSo = k1TongSo,
                K1BeginPeriodStart = !isInPeriod && k1Start <= rangeEnd ? k1Start.ToString("D8") : "",
                K1BeginPeriodEnd = !isInPeriod && k1Start <= rangeEnd ? rangeEnd.ToString("D8") : "",
                K1InPeriodStart = isInPeriod ? rangeStart.ToString("D8") : "",
                K1InPeriodEnd = isInPeriod ? rangeEnd.ToString("D8") : "",
                K2TongSoStart = orderedNos.FirstOrDefault(),
                K2TongSoEnd = orderedNos.LastOrDefault(),
                K2Total = k2Total,
                K2TotalUsed = usedList.Count,
                K2TotalDel = delList.Count,
                K2ListInvoiceNoDel = string.Join(", ", delList.Select(d => d.No)),
                K2TotalLost = 0,
                K2ListInvoiceNoLost = "",
                K2TotalCancel = cancelList.Count,
                K2CancelFrom = cancelList.OrderBy(c => c.No).Select(c => c.No).FirstOrDefault(),
                K2CancelTo = cancelList.OrderBy(c => c.No).Select(c => c.No).LastOrDefault(),
                K3EndPeriodStart = k3Remain > 0 ? k3Start.ToString("D8") : "",
                K3EndPeriodEnd = k3Remain > 0 ? rangeEnd.ToString("D8") : "",
                K3EndPeriodRemain = k3Remain
            });
        }
        return rows.OrderBy(r => r.FormNo).ThenBy(r => r.Sign).ToList();
    }

    public string BuildInvoiceUsageReportXml(
        List<RptInvoiceResultUsedRow> rows, string mst, string? sellerName, DateTime fromDate, DateTime toDate, string kieuKy = "Q", string kyKk = "1/2026")
    {
        static string Esc(string? s) => System.Security.SecurityElement.Escape(s ?? "") ?? "";
        var today = DateTime.Now.ToString("yyyy-MM-dd");
        var sb = new System.Text.StringBuilder();
        sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
        sb.Append("<HSoThueDTu xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xmlns=\"http://kekhaithue.gdt.gov.vn/TKhaiThue\">");
        sb.Append("<HSoKhaiThue><TTinChung>");
        sb.Append("<TTinDVu><maDVu>VinaTVAN</maDVu><tenDVu>Dịch vụ Hóa đơn Điện tử VinaTVAN TT78</tenDVu><pbanDVu>2.1.0</pbanDVu><ttinNhaCCapDVu>VinaTVAN</ttinNhaCCapDVu></TTinDVu>");
        sb.Append("<TTinTKhaiThue><TKhaiThue>");
        sb.Append("<maTKhai>102</maTKhai>");
        sb.Append("<tenTKhai>Báo cáo tình hình sử dụng hóa đơn (BC26/AC)</tenTKhai>");
        sb.Append("<moTaBMau>(Ban hành kèm theo Thông tư số 39/2014/TT-BTC ngày 31/3/2014 của Bộ Tài chính)</moTaBMau>");
        sb.Append("<pbanTKhaiXML>2.0.8</pbanTKhaiXML><loaiTKhai>C</loaiTKhai><soLan>0</soLan>");
        sb.Append($"<KyKKhaiThue><kieuKy>{Esc(kieuKy)}</kieuKy><kyKKhai>{Esc(kyKk)}</kyKKhai><kyKKhaiTuNgay>{fromDate:dd/MM/yyyy}</kyKKhaiTuNgay><kyKKhaiDenNgay>{toDate:dd/MM/yyyy}</kyKKhaiDenNgay><kyKKhaiTuThang></kyKKhaiTuThang><kyKKhaiDenThang></kyKKhaiDenThang></KyKKhaiThue>");
        sb.Append($"<ngayLapTKhai>{today}</ngayLapTKhai><ngayKy>{today}</ngayKy>");
        sb.Append("</TKhaiThue>");
        sb.Append($"<NNT><mst>{Esc(mst)}</mst><tenNNT>{Esc(sellerName)}</tenNNT></NNT>");
        sb.Append("</TTinTKhaiThue></TTinChung>");
        sb.Append($"<CTieuTKhaiChinh><kyBCaoCuoi>0</kyBCaoCuoi><chuyenDiaDiem>0</chuyenDiaDiem><ngayDauKyBC>{fromDate:dd/MM/yyyy}</ngayDauKyBC><ngayCuoiKyBC>{toDate:dd/MM/yyyy}</ngayCuoiKyBC>");
        sb.Append("<HoaDon>");
        int st = 1;
        long tongTonDk = 0, tongSd = 0, tongTonCk = 0;
        foreach (var r in rows)
        {
            tongTonDk += r.K1TongSo;
            tongSd += r.K2Total;
            tongTonCk += r.K3EndPeriodRemain;
            sb.Append($"<ChiTiet id=\"ID_{st}\">");
            sb.Append($"<maHoaDon>{Esc(r.InvoiceType)}</maHoaDon>");
            sb.Append($"<tenHDon>{Esc(r.InvoiceTypeName)}</tenHDon>");
            sb.Append($"<kHieuMauHDon>{Esc(r.FormNo)}</kHieuMauHDon>");
            sb.Append($"<kHieuHDon>{Esc(r.Sign)}</kHieuHDon>");
            sb.Append($"<soTonMuaTrKy_tongSo>{r.K1TongSo}</soTonMuaTrKy_tongSo>");
            sb.Append($"<soTonDauKy_tuSo>{Esc(r.K1BeginPeriodStart)}</soTonDauKy_tuSo>");
            sb.Append($"<soTonDauKy_denSo>{Esc(r.K1BeginPeriodEnd)}</soTonDauKy_denSo>");
            sb.Append($"<muaTrongKy_tuSo>{Esc(r.K1InPeriodStart)}</muaTrongKy_tuSo>");
            sb.Append($"<muaTrongKy_denSo>{Esc(r.K1InPeriodEnd)}</muaTrongKy_denSo>");
            sb.Append($"<tongSoSuDung_tuSo>{Esc(r.K2TongSoStart)}</tongSoSuDung_tuSo>");
            sb.Append($"<tongSoSuDung_denSo>{Esc(r.K2TongSoEnd)}</tongSoSuDung_denSo>");
            sb.Append($"<tongSoSuDung_cong>{r.K2Total}</tongSoSuDung_cong>");
            sb.Append($"<soDaSDung>{r.K2TotalUsed}</soDaSDung>");
            sb.Append($"<xoaBo_soLuong>{r.K2TotalDel}</xoaBo_soLuong>");
            sb.Append($"<xoaBo_so>{Esc(r.K2ListInvoiceNoDel)}</xoaBo_so>");
            sb.Append($"<mat_soLuong>{r.K2TotalLost}</mat_soLuong>");
            sb.Append($"<mat_so>{Esc(r.K2ListInvoiceNoLost)}</mat_so>");
            sb.Append($"<huy_soLuong>{r.K2TotalCancel}</huy_soLuong>");
            sb.Append($"<huy_so>{Esc(r.K2CancelFrom)}{(string.IsNullOrEmpty(r.K2CancelTo) || r.K2CancelTo == r.K2CancelFrom ? "" : " - " + Esc(r.K2CancelTo))}</huy_so>");
            sb.Append($"<tonCuoiKy_tuSo>{Esc(r.K3EndPeriodStart)}</tonCuoiKy_tuSo>");
            sb.Append($"<tonCuoiKy_denSo>{Esc(r.K3EndPeriodEnd)}</tonCuoiKy_denSo>");
            sb.Append($"<tonCuoiKy_soLuong>{r.K3EndPeriodRemain}</tonCuoiKy_soLuong>");
            sb.Append("</ChiTiet>");
            st++;
        }
        sb.Append("</HoaDon>");
        sb.Append($"<tongCongSoTonDKy>{tongTonDk}</tongCongSoTonDKy>");
        sb.Append($"<tongCongSDung>{tongSd}</tongCongSDung>");
        sb.Append($"<tongCongSoTonCKy>{tongTonCk}</tongCongSoTonCKy>");
        sb.Append($"<ngayBCao>{today}</ngayBCao>");
        sb.Append("</CTieuTKhaiChinh></HSoKhaiThue></HSoThueDTu>");
        return sb.ToString();
    }

    // ===== Wave 5 Screen 1 & 2: Register/ForgetPassword.cshtml & Register/ResetPassword.cshtml =====
    private static string Sha256Hex(string raw)
    {
        var bytes = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    public async Task<(bool ok, string msg, PasswordResetRequest? req)> CreatePasswordResetAsync(string email, string? ipAddress = null)
    {
        if (string.IsNullOrWhiteSpace(email) || !_emailRegex.IsMatch(email.Trim()))
            return (false, "ERR_EMAIL_INVALID: Email đặt lại mật khẩu không hợp lệ!", null);
        var normalized = email.Trim().ToLowerInvariant();
        var code = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var req = new PasswordResetRequest
        {
            Email = normalized,
            ResetCode = code,
            TokenHash = Sha256Hex(code),
            RequestedByIp = NullIfBlank(ipAddress) ?? "127.0.0.1",
            Status = "PENDING",
            ExpiresAt = DateTime.UtcNow.AddHours(2),
            CreatedAt = DateTime.UtcNow
        };
        db.PasswordResetRequests.Add(req);
        await db.SaveChangesAsync();
        return (true, "Đã ghi nhận yêu cầu đặt lại mật khẩu. Vui lòng liên hệ quản trị viên để nhận mã xác nhận.", req);
    }

    public Task<List<PasswordResetRequest>> PasswordResetRequestsAsync(string? email = null)
    {
        var query = db.PasswordResetRequests.AsQueryable();
        if (!string.IsNullOrWhiteSpace(email))
        {
            var em = email.Trim().ToLowerInvariant();
            query = query.Where(r => r.Email == em);
        }
        return query.OrderByDescending(r => r.Id).AsNoTracking().ToListAsync();
    }

    public async Task<(bool ok, string msg, PasswordResetRequest? req)> ResetPasswordAsync(string email, string code, string newPassword, string confirmPassword)
    {
        if (string.IsNullOrWhiteSpace(email) || !_emailRegex.IsMatch(email.Trim()))
            return (false, "ERR_EMAIL_INVALID: Email không hợp lệ!", null);
        if (string.IsNullOrWhiteSpace(code))
            return (false, "ERR_RESET_CODE_INVALID: Mã xác nhận (UUIDCode) không được trống!", null);
        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Trim().Length < 6)
            return (false, "ERR_PASSWORD_TOO_SHORT: Mật khẩu mới phải từ 6 ký tự trở lên!", null);
        if (newPassword.Trim() != (confirmPassword ?? "").Trim())
            return (false, "ERR_PASSWORD_MISMATCH: Nhập lại mật khẩu mới không khớp!", null);

        var em = email.Trim().ToLowerInvariant();
        var cd = code.Trim().ToUpperInvariant();
        var req = await db.PasswordResetRequests
            .Where(r => r.Email == em && r.ResetCode == cd)
            .OrderByDescending(r => r.Id)
            .FirstOrDefaultAsync();
        if (req == null)
            return (false, "ERR_RESET_CODE_INVALID: Mã xác nhận hoặc email không đúng!", null);
        if (req.Status == "USED" || req.UsedAt.HasValue)
            return (false, "ERR_RESET_CODE_USED: Mã xác nhận này đã được sử dụng!", null);
        if (req.ExpiresAt < DateTime.UtcNow)
        {
            req.Status = "EXPIRED";
            await db.SaveChangesAsync();
            return (false, "ERR_RESET_CODE_EXPIRED: Mã xác nhận đã hết hạn!", null);
        }

        req.Status = "USED";
        req.UsedAt = DateTime.UtcNow;
        var nnt = await db.Nnts.FirstOrDefaultAsync(n => n.Email != null && n.Email.ToLower() == em);
        if (nnt != null)
        {
            db.Messages.Add(new TranMessage
            {
                NntId = nnt.Id,
                Type = MsgType.RegisterNnt,
                Dir = MsgDir.In,
                Code = "200",
                Text = $"Đặt lại mật khẩu thành công cho {em}"
            });
        }
        await db.SaveChangesAsync();
        return (true, "Bạn đã thay đổi mật khẩu thành công!", req);
    }

    // ===== Wave 5 Screen 3 & 4: Register/Active.cshtml & Register/ActiveAccount.cshtml =====
    public async Task<(bool ok, string msg, UserActivationLog? log)> ActivateNntByMstAsync(string mst, string? actor = null)
    {
        var tax = (mst ?? "").Trim();
        if (string.IsNullOrWhiteSpace(tax))
            return (false, "ERR_TAXCODE_INVALID: Cần nhập Mã số thuế để kích hoạt!", null);

        var nnt = await db.Nnts.FirstOrDefaultAsync(n => n.Mst == tax);
        if (nnt == null)
        {
            var errLog = new UserActivationLog
            {
                Mst = tax,
                ActivationType = "ACTIVE_MST",
                Success = false,
                DetailErr = $"ERR_NNT_NOT_FOUND: Không tìm thấy NNT với MST {tax}"
            };
            db.UserActivationLogs.Add(errLog);
            await db.SaveChangesAsync();
            return (false, errLog.DetailErr, errLog);
        }

        nnt.FlagActive = "1";
        nnt.RegStatus = RegStatus.Registered;
        nnt.RegisterStatus = NntRegisterStatuses.Approve;
        nnt.RegisteredAt ??= DateTime.UtcNow;
        nnt.LogLuDTimeUtc = DateTime.UtcNow;
        nnt.LogLuBy = string.IsNullOrWhiteSpace(actor) ? "active" : actor.Trim();

        var reg = await db.NetworkRegistrations.Where(r => r.NntId == nnt.Id).OrderByDescending(r => r.Id).FirstOrDefaultAsync();
        if (reg != null && reg.OrderStatus == "PENDING") reg.OrderStatus = "ACTIVE";

        var log = new UserActivationLog
        {
            NntId = nnt.Id,
            NetworkRegistrationId = reg?.Id,
            Mst = nnt.Mst,
            Email = nnt.Email,
            ActivationType = "ACTIVE_MST",
            Success = true,
            ActivatedAt = DateTime.UtcNow
        };
        db.UserActivationLogs.Add(log);
        db.Messages.Add(new TranMessage
        {
            NntId = nnt.Id,
            Type = MsgType.RegisterNnt,
            Dir = MsgDir.In,
            Code = "200",
            Text = $"Kích hoạt MST {nnt.Mst} & gửi email xác nhận tới {nnt.Email ?? "(không có email)"}"
        });
        await db.SaveChangesAsync();
        return (true, $"Bạn đã kích hoạt tài khoản doanh nghiệp {nnt.Mst} thành công.", log);
    }

    public async Task<(bool ok, string msg, UserActivationLog? log)> ActivateAccountAsync(string uuid, string networkId, string? actor = null)
    {
        var u = (uuid ?? "").Trim();
        var nid = (networkId ?? "").Trim();
        if (string.IsNullOrWhiteSpace(u) || string.IsNullOrWhiteSpace(nid))
        {
            var err = new UserActivationLog
            {
                Uuid = u,
                NetworkId = nid,
                ActivationType = "ACTIVE_ACCOUNT",
                Success = false,
                DetailErr = "ERR_ACTIVATION_PARAMS_INVALID: Cần đủ UUID và NetworkID để kích hoạt tài khoản."
            };
            db.UserActivationLogs.Add(err);
            await db.SaveChangesAsync();
            return (false, err.DetailErr, err);
        }

        var reg = await db.NetworkRegistrations.Include(r => r.Nnt)
            .Where(r => r.VerCode == u || r.PaymentCode == u)
            .OrderByDescending(r => r.Id)
            .FirstOrDefaultAsync();

        bool networkMatches = reg != null && (
            string.Equals(reg.OrgId.ToString(), nid, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(reg.CreatedOrgId?.ToString(), nid, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(reg.ParentOrgId?.ToString(), nid, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(reg.InosNetworkCode, nid, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(reg.Mst, nid, StringComparison.OrdinalIgnoreCase));

        if (reg == null || !networkMatches)
        {
            var err = new UserActivationLog
            {
                Uuid = u,
                NetworkId = nid,
                ActivationType = "ACTIVE_ACCOUNT",
                Success = false,
                DetailErr = "ERR_ACTIVATION_CODE_INVALID: UUID hoặc NetworkID kích hoạt không hợp lệ."
            };
            db.UserActivationLogs.Add(err);
            await db.SaveChangesAsync();
            return (false, err.DetailErr, err);
        }

        if (reg.Nnt != null)
        {
            reg.Nnt.FlagActive = "1";
            reg.Nnt.RegStatus = RegStatus.Registered;
            reg.Nnt.RegisterStatus = NntRegisterStatuses.Approve;
            reg.Nnt.RegisteredAt ??= DateTime.UtcNow;
            reg.Nnt.LogLuDTimeUtc = DateTime.UtcNow;
            reg.Nnt.LogLuBy = string.IsNullOrWhiteSpace(actor) ? "activate" : actor.Trim();
        }
        if (reg.OrderStatus == "PENDING") reg.OrderStatus = "ACTIVE";

        var okLog = new UserActivationLog
        {
            NntId = reg.NntId,
            NetworkRegistrationId = reg.Id,
            Mst = reg.Mst,
            Uuid = u,
            NetworkId = nid,
            UserCode = reg.UserCode,
            Email = reg.Nnt?.Email,
            ActivationType = "ACTIVE_ACCOUNT",
            Success = true,
            ActivatedAt = DateTime.UtcNow
        };
        db.UserActivationLogs.Add(okLog);
        await db.SaveChangesAsync();
        return (true, $"Bạn đã kích hoạt tài khoản {reg.UserCode ?? reg.Mst} thành công.", okLog);
    }

    public Task<List<UserActivationLog>> UserActivationLogsAsync(string? mst = null)
    {
        var query = db.UserActivationLogs.Include(x => x.Nnt).AsQueryable();
        if (!string.IsNullOrWhiteSpace(mst))
        {
            var m = mst.Trim();
            query = query.Where(x => x.Mst == m);
        }
        return query.OrderByDescending(x => x.Id).AsNoTracking().ToListAsync();
    }

    // ===== Wave 5 Screen 5: Register/VnPayReturn.cshtml =====
    public const string VnpSecretVariable = "VNP_HASHSECRET";
    private static readonly string DevelopmentVnpKey = Guid.NewGuid().ToString("N");
    public static bool IsDevelopment => string.Equals(Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"), "Development", StringComparison.OrdinalIgnoreCase);

    // Mã nguồn công khai nên không có khóa viết sẵn: thiếu biến ngoài Development thì không ký và không nhận kết quả nào.
    private static string? VnpKey() =>
        Environment.GetEnvironmentVariable(VnpSecretVariable) is { } v && !string.IsNullOrWhiteSpace(v) ? v.Trim() : IsDevelopment ? DevelopmentVnpKey : null;
    public static bool VnPayConfigured => VnpKey() is not null;

    public string ComputeVnPaySignature(VnPayReturnInput input)
    {
        var dict = new SortedDictionary<string, string>(StringComparer.Ordinal);
        void Add(string k, string? v) { if (!string.IsNullOrWhiteSpace(v)) dict[k] = v.Trim(); }
        Add("vnp_Amount", input.VnpAmount);
        Add("vnp_BankCode", input.VnpBankCode);
        Add("vnp_BankTranNo", input.VnpBankTranNo);
        Add("vnp_CardType", input.VnpCardType);
        Add("vnp_OrderInfo", input.VnpOrderInfo);
        Add("vnp_PayDate", input.VnpPayDate);
        Add("vnp_ResponseCode", input.VnpResponseCode);
        Add("vnp_TmnCode", input.VnpTmnCode);
        Add("vnp_TransactionNo", input.VnpTransactionNo);
        Add("vnp_TxnRef", input.VnpTxnRef);
        var signData = string.Join("&", dict.Select(kv => $"{kv.Key}={kv.Value}"));
        var raw = (VnpKey() ?? throw new InvalidOperationException($"Cổng VNPay chưa cấu hình: thiếu biến {VnpSecretVariable}.")) + signData;
        var hash = System.Security.Cryptography.MD5.HashData(System.Text.Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    public async Task<(bool ok, string msg, PaymentOrderVnp? tx)> ProcessVnPayReturnAsync(VnPayReturnInput input, string? actor = null)
    {
        var txnRef = (input.VnpTxnRef ?? "").Trim();
        if (string.IsNullOrWhiteSpace(txnRef))
            return (false, "ERR_VNPAY_TXNREF_REQUIRED: Thiếu mã tham chiếu giao dịch (vnp_TxnRef)!", null);
        if (!VnPayConfigured)
            return (false, $"ERR_VNPAY_NOT_CONFIGURED: Cổng VNPay chưa cấu hình (thiếu biến {VnpSecretVariable}), không nhận kết quả thanh toán.", null);

        var pkgOrder = await db.PackageOrders.Include(o => o.Nnt).FirstOrDefaultAsync(o => o.OrderCode == txnRef);
        var reg = await db.NetworkRegistrations.Include(r => r.Nnt).FirstOrDefaultAsync(r => r.PaymentCode == txnRef);
        if (pkgOrder == null && reg == null)
        {
            var notFoundTx = new PaymentOrderVnp
            {
                PmtOrdNo = txnRef,
                VnpTxnRef = txnRef,
                VnpResponseCode = (input.VnpResponseCode ?? "").Trim(),
                VnpAmount = NullIfBlank(input.VnpAmount),
                VnpBankCode = NullIfBlank(input.VnpBankCode),
                VnpTransactionNo = NullIfBlank(input.VnpTransactionNo),
                IsSignatureValid = false,
                FlagShowPopup = "0",
                ResultMessage = "Không tìm thấy giao dịch"
            };
            db.PaymentOrderVnps.Add(notFoundTx);
            await db.SaveChangesAsync();
            return (false, "ERR_ORDER_NOT_FOUND: Không tìm thấy giao dịch!", notFoundTx);
        }

        var expectedSig = ComputeVnPaySignature(input);
        var suppliedSig = (input.VnpSecureHash ?? "").Trim();
        bool sigValid = !string.IsNullOrEmpty(suppliedSig) && string.Equals(expectedSig, suppliedSig, StringComparison.OrdinalIgnoreCase);

        var rspCode = (input.VnpResponseCode ?? "").Trim();
        string flagPopup;
        string msg;
        bool ok;

        if (!sigValid)
        {
            flagPopup = "0";
            msg = "ERR_VNPAY_SIGNATURE_INVALID: Giao dịch không thành công do sai chữ ký";
            ok = false;
        }
        else if (rspCode == "00")
        {
            flagPopup = "1";
            msg = "Giao dịch được thực hiện thành công. Cảm ơn quý khách đã sử dụng dịch vụ";
            ok = true;
            if (pkgOrder != null && pkgOrder.PaymentStatus == 0)
            {
                pkgOrder.PaymentStatus = 1;
                pkgOrder.PaymentMethod = "VNPAY";
                pkgOrder.ActivationDate = DateTime.UtcNow;
                pkgOrder.ExpiryDate = DateTime.UtcNow.AddMonths(pkgOrder.DurationMonths);
                pkgOrder.UpdatedAt = DateTime.UtcNow;
                if (pkgOrder.Nnt != null)
                {
                    pkgOrder.Nnt.PackageCode = pkgOrder.PackageCode;
                    pkgOrder.Nnt.QtyLicense += pkgOrder.InvoiceQuantity;
                    pkgOrder.Nnt.LogLuDTimeUtc = DateTime.UtcNow;
                    pkgOrder.Nnt.LogLuBy = string.IsNullOrWhiteSpace(actor) ? "vnpay" : actor.Trim();
                }
            }
            if (reg != null && reg.OrderStatus is "PENDING" or "LATER")
            {
                reg.OrderStatus = "PAID";
                reg.PaymentMethod = "VNPAY";
            }
        }
        else
        {
            flagPopup = "2";
            msg = $"Giao dịch bị lỗi trong quá trình xử lý (ResponseCode={rspCode})";
            ok = false;
        }

        var tx = new PaymentOrderVnp
        {
            PackageOrderId = pkgOrder?.Id,
            NetworkRegistrationId = reg?.Id,
            PmtOrdNo = pkgOrder?.OrderCode ?? reg?.PaymentCode ?? txnRef,
            VnpAmount = NullIfBlank(input.VnpAmount),
            VnpBankCode = NullIfBlank(input.VnpBankCode),
            VnpBankTranNo = NullIfBlank(input.VnpBankTranNo),
            VnpCardType = NullIfBlank(input.VnpCardType),
            VnpOrderInfo = NullIfBlank(input.VnpOrderInfo),
            VnpPayDate = NullIfBlank(input.VnpPayDate),
            VnpResponseCode = rspCode,
            VnpTmnCode = NullIfBlank(input.VnpTmnCode),
            VnpTransactionNo = NullIfBlank(input.VnpTransactionNo),
            VnpTxnRef = txnRef,
            VnpSecureHashType = NullIfBlank(input.VnpSecureHashType) ?? "MD5",
            VnpSecureHash = suppliedSig,
            IsSignatureValid = sigValid,
            FlagShowPopup = flagPopup,
            ResultMessage = msg
        };
        db.PaymentOrderVnps.Add(tx);
        await db.SaveChangesAsync();
        return (ok, msg, tx);
    }

    public Task<List<PaymentOrderVnp>> PaymentOrderVnpsAsync(string? txnRef = null)
    {
        var query = db.PaymentOrderVnps.Include(p => p.PackageOrder).AsQueryable();
        if (!string.IsNullOrWhiteSpace(txnRef))
        {
            var r = txnRef.Trim();
            query = query.Where(p => p.VnpTxnRef == r || p.PmtOrdNo == r);
        }
        return query.OrderByDescending(p => p.Id).AsNoTracking().ToListAsync();
    }

    // ===== Wave 5 Screen 6: Register/ShowPopupGenNetwork.cshtml =====
    public async Task<(bool ok, string msg, GenNetworkStatusResult? result)> CheckOrderStatusAndGenNetworkAsync(
        string? paymentCode = null, int? orderId = null, string? mst = null, string? actor = null)
    {
        NetworkRegistration? reg = null;
        PackageOrder? pkgOrd = null;

        if (!string.IsNullOrWhiteSpace(paymentCode))
        {
            var pc = paymentCode.Trim();
            reg = await db.NetworkRegistrations.Include(r => r.Nnt).FirstOrDefaultAsync(r => r.PaymentCode == pc);
            if (reg == null) pkgOrd = await db.PackageOrders.Include(o => o.Nnt).FirstOrDefaultAsync(o => o.OrderCode == pc);
        }
        else if (orderId.HasValue && orderId.Value > 0)
        {
            reg = await db.NetworkRegistrations.Include(r => r.Nnt).FirstOrDefaultAsync(r => r.Id == orderId.Value);
            if (reg == null) pkgOrd = await db.PackageOrders.Include(o => o.Nnt).FirstOrDefaultAsync(o => o.Id == orderId.Value);
        }
        else if (!string.IsNullOrWhiteSpace(mst))
        {
            var m = mst.Trim();
            reg = await db.NetworkRegistrations.Include(r => r.Nnt).Where(r => r.Mst == m).OrderByDescending(r => r.Id).FirstOrDefaultAsync();
            if (reg == null) pkgOrd = await db.PackageOrders.Include(o => o.Nnt).Where(o => o.TaxCode == m).OrderByDescending(o => o.Id).FirstOrDefaultAsync();
        }

        if (reg == null && pkgOrd == null)
            return (false, "ERR_ORDER_NOT_FOUND: Không tìm thấy đơn hàng khởi tạo Network!", null);

        bool isPaid = (reg != null && (reg.OrderStatus is "PAID" or "APPROVED" or "GENERATED" or "ACTIVE"))
                   || (pkgOrd != null && pkgOrd.PaymentStatus == 1);

        if (!isPaid)
        {
            return (true, "Đơn hàng đang chờ xác nhận thanh toán.", new GenNetworkStatusResult
            {
                Status = "PENDING",
                PaymentCode = reg?.PaymentCode ?? pkgOrd?.OrderCode,
                NetworkRegistrationId = reg?.Id,
                PackageOrderId = pkgOrd?.Id,
                Mst = reg?.Mst ?? pkgOrd?.TaxCode,
                RedirectUrl = ""
            });
        }

        var nnt = reg?.Nnt ?? pkgOrd?.Nnt;
        Guid? generatedOrgId = reg?.CreatedOrgId ?? reg?.ParentOrgId;
        if (reg != null && reg.CreatedOrgId == null && reg.ParentOrgId == null)
        {
            var newOrg = new Org
            {
                Name = reg.OrgName,
                ShortName = reg.ShortName ?? reg.Mst,
                ApiKey = "tvan_" + Guid.NewGuid().ToString("N")[..16]
            };
            db.Orgs.Add(newOrg);
            await db.SaveChangesAsync();
            reg.CreatedOrgId = newOrg.Id;
            generatedOrgId = newOrg.Id;
        }
        if (reg != null)
        {
            reg.SolutionCode = "HDDT";
            reg.OrderStatus = "GENERATED";
        }
        if (nnt != null)
        {
            nnt.RegStatus = RegStatus.Registered;
            nnt.RegisterStatus = NntRegisterStatuses.Approve;
            nnt.FlagActive = "1";
            nnt.RegisteredAt ??= DateTime.UtcNow;
            nnt.LogLuDTimeUtc = DateTime.UtcNow;
            nnt.LogLuBy = string.IsNullOrWhiteSpace(actor) ? "gennetwork" : actor.Trim();
            db.Messages.Add(new TranMessage
            {
                NntId = nnt.Id,
                Type = MsgType.RegisterNnt,
                Dir = MsgDir.In,
                Code = "200",
                Text = $"Khởi tạo Network HDDT thành công cho MST {nnt.Mst}"
            });
        }
        await db.SaveChangesAsync();

        return (true, $"Khởi tạo hệ thống thành công cho MST {nnt?.Mst ?? reg?.Mst ?? pkgOrd?.TaxCode}!", new GenNetworkStatusResult
        {
            Status = "APPROVED",
            PaymentCode = reg?.PaymentCode ?? pkgOrd?.OrderCode,
            NetworkRegistrationId = reg?.Id,
            PackageOrderId = pkgOrd?.Id,
            GeneratedOrgId = generatedOrgId,
            Mst = nnt?.Mst ?? reg?.Mst ?? pkgOrd?.TaxCode,
            RedirectUrl = "/"
        });
    }

    // ===== Wave 5 Screens 7-9: Mau1VAT / MauBasic / MauKHX20 XML helper =====
    public string BuildMau1VatXmlPreview(string mst, string? sellerName)
    {
        static string Esc(string? s) => System.Security.SecurityElement.Escape(s ?? "") ?? "";
        return $"<?xml version=\"1.0\" encoding=\"UTF-8\"?><TDiep><TTChung><PBan>2.1.0</PBan><MNGui>TVAN</MNGui><MNNhan>TCT</MNNhan><MLTDiep>100</MLTDiep><MST>{Esc(mst)}</MST></TTChung><DLieu><TKhai><TTChung><PBan>2.1.0</PBan><MSo>01/ĐKTĐ-HĐĐT</MSo><Ten>Tờ khai đăng ký/thay đổi thông tin sử dụng hóa đơn điện tử</Ten><HThuc>1</HThuc><TNNT>{Esc(sellerName)}</TNNT><MST>{Esc(mst)}</MST></TTChung></TKhai></DLieu></TDiep>";
    }

    // ===== Wave 5 Screen 10: Invoice_Invoice/AddCustomerNNT.cshtml (Mst_CustomerNNT) =====
    public Task<List<CustomerNnt>> CustomerNntsAsync(CustomerNntFilter? filter = null)
    {
        var query = db.CustomerNnts.Include(c => c.Nnt).AsQueryable();
        if (filter != null)
        {
            if (!string.IsNullOrWhiteSpace(filter.Mst))
            {
                var m = filter.Mst.Trim();
                query = query.Where(c => c.Mst == m);
            }
            if (!string.IsNullOrWhiteSpace(filter.CustomerNntCode))
            {
                var code = filter.CustomerNntCode.Trim().ToUpperInvariant();
                query = query.Where(c => c.CustomerNntCode == code);
            }
            if (!string.IsNullOrWhiteSpace(filter.CustomerMst))
            {
                var cm = filter.CustomerMst.Trim();
                query = query.Where(c => c.CustomerMst == cm);
            }
            if (!string.IsNullOrWhiteSpace(filter.GovId))
            {
                var gid = filter.GovId.Trim();
                query = query.Where(c => c.GovId == gid);
            }
            if (!string.IsNullOrWhiteSpace(filter.CustomerNntPhone))
            {
                var ph = filter.CustomerNntPhone.Trim();
                query = query.Where(c => c.CustomerNntPhone == ph || c.ContactPhone == ph);
            }
            if (!string.IsNullOrWhiteSpace(filter.FlagActive))
            {
                var fa = filter.FlagActive.Trim();
                query = query.Where(c => c.FlagActive == fa);
            }
            if (!string.IsNullOrWhiteSpace(filter.CustomerNntName))
            {
                var pat = $"%{filter.CustomerNntName.Trim()}%";
                query = query.Where(c => EF.Functions.Like(c.CustomerNntName, pat));
            }
            if (!string.IsNullOrWhiteSpace(filter.ContactName))
            {
                var pat = $"%{filter.ContactName.Trim()}%";
                query = query.Where(c => c.ContactName != null && EF.Functions.Like(c.ContactName, pat));
            }
        }
        return query.OrderByDescending(c => c.Id).AsNoTracking().ToListAsync();
    }

    public Task<CustomerNnt?> GetCustomerNntAsync(int id)
        => db.CustomerNnts.Include(c => c.Nnt).FirstOrDefaultAsync(c => c.Id == id);

    public async Task<(bool ok, string msg, CustomerNnt? cus)> CreateCustomerNntAsync(CustomerNnt input, string? actor = null)
    {
        if (string.IsNullOrWhiteSpace(input.CustomerNntCode))
            return (false, "ERR_CUSTOMER_CODE_REQUIRED: Mã khách hàng (CustomerNNTCode) không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.CustomerNntAddress))
            return (false, "ERR_CUSTOMER_ADDRESS_REQUIRED: Địa chỉ khách hàng không được trống!", null);
        var emailToCheck = NullIfBlank(input.ContactEmail) ?? NullIfBlank(input.CustomerNntEmail);
        if (string.IsNullOrWhiteSpace(emailToCheck) || !_emailRegex.IsMatch(emailToCheck))
            return (false, "ERR_EMAIL_INVALID: Email liên hệ khách hàng không hợp lệ!", null);

        if (!string.IsNullOrWhiteSpace(input.CustomerMst))
        {
            var (mstOk, _) = ValidateMstChecksum(input.CustomerMst);
            if (!mstOk)
                return (false, "ERR_TAXCODE_INVALID: MST khách hàng (CustomerMST) không hợp lệ!", null);
        }

        var ownerMst = string.IsNullOrWhiteSpace(input.Mst) ? "0101243150" : input.Mst.Trim();
        var code = input.CustomerNntCode.Trim().ToUpperInvariant();
        if (await db.CustomerNnts.AnyAsync(c => c.Mst == ownerMst && c.CustomerNntCode == code))
            return (false, $"ERR_CUSTOMER_CODE_DUPLICATE: Mã khách hàng {code} đã tồn tại cho MST {ownerMst}!", null);

        var nnt = await db.Nnts.FirstOrDefaultAsync(n => n.Mst == ownerMst);
        var entity = new CustomerNnt
        {
            NntId = nnt?.Id,
            Mst = ownerMst,
            CustomerNntCode = code,
            CustomerMst = NullIfBlank(input.CustomerMst),
            NetworkId = NullIfBlank(input.NetworkId) ?? ownerMst,
            AccCenterCode = NullIfBlank(input.AccCenterCode),
            CustomerNntName = string.IsNullOrWhiteSpace(input.CustomerNntName) ? (input.ContactName?.Trim() ?? code) : input.CustomerNntName.Trim(),
            CustomerNntType = NullIfBlank(input.CustomerNntType) ?? "DN",
            CustomerNntAddress = input.CustomerNntAddress.Trim(),
            CustomerNntEmail = NullIfBlank(input.CustomerNntEmail) ?? emailToCheck,
            CustomerNntPhone = NullIfBlank(input.CustomerNntPhone),
            CustomerNntFax = NullIfBlank(input.CustomerNntFax),
            ContactName = NullIfBlank(input.ContactName),
            ContactPhone = NullIfBlank(input.ContactPhone),
            ContactEmail = emailToCheck,
            CustomerNntDob = NullIfBlank(input.CustomerNntDob),
            ProvinceCode = NullIfBlank(input.ProvinceCode),
            ProvinceName = NullIfBlank(input.ProvinceName),
            DistrictCode = NullIfBlank(input.DistrictCode),
            DistrictName = NullIfBlank(input.DistrictName),
            AccNo = NullIfBlank(input.AccNo),
            BankName = NullIfBlank(input.BankName),
            GovIdType = NullIfBlank(input.GovIdType),
            GovId = NullIfBlank(input.GovId),
            Remark = NullIfBlank(input.Remark),
            FlagActive = string.IsNullOrWhiteSpace(input.FlagActive) ? "1" : input.FlagActive.Trim(),
            LogLuDTimeUtc = DateTime.UtcNow,
            LogLuBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim()
        };
        db.CustomerNnts.Add(entity);
        await db.SaveChangesAsync();
        return (true, $"Đã tạo khách hàng {entity.CustomerNntCode} — {entity.CustomerNntName}.", entity);
    }

    public async Task<(bool ok, string msg, CustomerNnt? cus)> UpdateCustomerNntAsync(int id, CustomerNntUpdateInput input, string? actor = null)
    {
        var existing = await db.CustomerNnts.FirstOrDefaultAsync(c => c.Id == id);
        if (existing == null) return (false, "ERR_CUSTOMER_NOT_FOUND: Không tìm thấy khách hàng!", null);

        if (input.CustomerMst != null && !string.IsNullOrWhiteSpace(input.CustomerMst))
        {
            var (mstOk, _) = ValidateMstChecksum(input.CustomerMst);
            if (!mstOk)
                return (false, "ERR_TAXCODE_INVALID: MST khách hàng không hợp lệ!", null);
            existing.CustomerMst = input.CustomerMst.Trim();
        }
        else if (input.CustomerMst != null)
        {
            existing.CustomerMst = null;
        }

        if (input.ContactEmail != null)
        {
            if (!string.IsNullOrWhiteSpace(input.ContactEmail) && !_emailRegex.IsMatch(input.ContactEmail.Trim()))
                return (false, "ERR_EMAIL_INVALID: Email liên hệ không hợp lệ!", null);
            existing.ContactEmail = NullIfBlank(input.ContactEmail);
        }

        if (input.NetworkId != null) existing.NetworkId = NullIfBlank(input.NetworkId);
        if (input.AccCenterCode != null) existing.AccCenterCode = NullIfBlank(input.AccCenterCode);
        if (input.CustomerNntName != null) existing.CustomerNntName = input.CustomerNntName.Trim();
        if (input.CustomerNntType != null) existing.CustomerNntType = NullIfBlank(input.CustomerNntType);
        if (input.CustomerNntAddress != null) existing.CustomerNntAddress = input.CustomerNntAddress.Trim();
        if (input.CustomerNntEmail != null) existing.CustomerNntEmail = NullIfBlank(input.CustomerNntEmail);
        if (input.CustomerNntPhone != null) existing.CustomerNntPhone = NullIfBlank(input.CustomerNntPhone);
        if (input.CustomerNntFax != null) existing.CustomerNntFax = NullIfBlank(input.CustomerNntFax);
        if (input.ContactName != null) existing.ContactName = NullIfBlank(input.ContactName);
        if (input.ContactPhone != null) existing.ContactPhone = NullIfBlank(input.ContactPhone);
        if (input.CustomerNntDob != null) existing.CustomerNntDob = NullIfBlank(input.CustomerNntDob);
        if (input.ProvinceCode != null) existing.ProvinceCode = NullIfBlank(input.ProvinceCode);
        if (input.ProvinceName != null) existing.ProvinceName = NullIfBlank(input.ProvinceName);
        if (input.DistrictCode != null) existing.DistrictCode = NullIfBlank(input.DistrictCode);
        if (input.DistrictName != null) existing.DistrictName = NullIfBlank(input.DistrictName);
        if (input.AccNo != null) existing.AccNo = NullIfBlank(input.AccNo);
        if (input.BankName != null) existing.BankName = NullIfBlank(input.BankName);
        if (input.GovIdType != null) existing.GovIdType = NullIfBlank(input.GovIdType);
        if (input.GovId != null) existing.GovId = NullIfBlank(input.GovId);
        if (input.Remark != null) existing.Remark = NullIfBlank(input.Remark);
        if (input.FlagActive != null) existing.FlagActive = input.FlagActive.Trim();
        existing.LogLuDTimeUtc = DateTime.UtcNow;
        existing.LogLuBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim();

        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật khách hàng {existing.CustomerNntCode}.", existing);
    }

    public async Task<(bool ok, string msg)> DeleteCustomerNntAsync(int id)
    {
        var existing = await db.CustomerNnts.FirstOrDefaultAsync(c => c.Id == id);
        if (existing == null) return (false, "ERR_CUSTOMER_NOT_FOUND: Không tìm thấy khách hàng!");
        db.CustomerNnts.Remove(existing);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa khách hàng {existing.CustomerNntCode}.");
    }

    private static string? NullIfBlank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    public static string BuildAmountInWords(decimal amount)
    {
        var n = (long)Math.Round(Math.Abs(amount), 0, MidpointRounding.AwayFromZero);
        if (n == 0) return "Không đồng";
        string[] digits = { "không", "một", "hai", "ba", "bốn", "năm", "sáu", "bảy", "tám", "chín" };
        string[] scales = { "", " nghìn", " triệu", " tỷ", " nghìn tỷ" };
        static string ReadThree(int num, string[] d, bool full)
        {
            int tr = num / 100, ch = (num / 10) % 10, dv = num % 10;
            var parts = new List<string>();
            if (tr > 0 || full)
            {
                parts.Add($"{d[tr]} trăm");
                if (ch == 0 && dv > 0) parts.Add("lẻ");
            }
            if (ch > 1)
            {
                parts.Add($"{d[ch]} mươi");
                if (dv == 1) parts.Add("mốt");
                else if (dv == 5) parts.Add("lăm");
                else if (dv > 0) parts.Add(d[dv]);
            }
            else if (ch == 1)
            {
                parts.Add("mười");
                if (dv == 5) parts.Add("lăm");
                else if (dv > 0) parts.Add(d[dv]);
            }
            else if (dv > 0)
            {
                parts.Add(d[dv]);
            }
            return string.Join(" ", parts);
        }

        var groups = new List<int>();
        while (n > 0) { groups.Add((int)(n % 1000)); n /= 1000; }
        var segs = new List<string>();
        for (int i = groups.Count - 1; i >= 0; i--)
        {
            if (groups[i] == 0) continue;
            bool full = i < groups.Count - 1;
            segs.Add(ReadThree(groups[i], digits, full) + scales[Math.Min(i, scales.Length - 1)]);
        }
        var raw = string.Join(" ", segs).Trim();
        var prefix = amount < 0 ? "Âm " : "";
        return prefix + char.ToUpper(raw[0]) + raw[1..] + " đồng";
    }

    // ===== Wave 6 Implementations (Audit-fixed) =====
    public async Task<(bool ok, string msg, Invoice? inv)> AssignCustomerToInvoiceAsync(int invoiceId, int customerId, string? actor = null)
    {
        var inv = await db.Invoices.Include(i => i.Nnt).Include(i => i.Details).FirstOrDefaultAsync(i => i.Id == invoiceId);
        if (inv == null) return (false, $"{ErridNTVAN.Invoice_Invoice_CheckDB_InvoiceNotFound}: Không tìm thấy hóa đơn!", null);
        if (inv.Status != InvoiceStatus.Draft)
            return (false, $"{ErridNTVAN.Invoice_Invoice_CheckDB_CheckDB_InvoiceStatusNotMatched}: Chỉ có thể gán khách hàng vào hóa đơn ở trạng thái Nháp!", null);

        var cus = await db.CustomerNnts.FirstOrDefaultAsync(c => c.Id == customerId);
        if (cus == null) return (false, $"{ErridNTVAN.Mst_CustomerNNT_CheckDB_CustomerNNTNotFound}: Không tìm thấy khách hàng!", null);

        inv.CustomerNntCode = cus.CustomerNntCode;
        inv.BuyerName = cus.CustomerNntName;
        inv.CustomerNntBuyerName = cus.ContactName ?? cus.CustomerNntName;
        inv.BuyerMst = cus.CustomerMst;
        inv.BuyerAddress = cus.CustomerNntAddress;
        inv.CustomerNntPhone = cus.CustomerNntPhone ?? cus.ContactPhone;
        inv.CustomerNntEmail = cus.ContactEmail ?? cus.CustomerNntEmail;
        inv.EmailSend = cus.ContactEmail ?? cus.CustomerNntEmail;
        inv.CustomerNntAccNo = cus.AccNo;
        inv.CustomerNntBankName = cus.BankName;
        inv.GovIdType = cus.GovIdType;
        inv.GovId = cus.GovId;
        inv.LogLuDTimeUtc = DateTime.UtcNow;
        inv.LogLuBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim();
        await db.SaveChangesAsync();
        return (true, $"Đã chọn khách hàng {cus.CustomerNntCode} — {cus.CustomerNntName} cho hóa đơn #{inv.Id}.", inv);
    }

    public async Task<(bool ok, string msg, Invoice? inv)> SaveInvoiceDetailsTableAsync(int invoiceId, SaveHangHoaInput input, string? actor = null)
    {
        var inv = await db.Invoices.Include(i => i.Nnt).Include(i => i.Details).FirstOrDefaultAsync(i => i.Id == invoiceId);
        if (inv == null) return (false, $"{ErridNTVAN.Invoice_Invoice_CheckDB_InvoiceNotFound}: Không tìm thấy hóa đơn!", null);
        if (inv.Status != InvoiceStatus.Draft)
            return (false, $"{ErridNTVAN.Invoice_Invoice_SaveX_StatusNotMatched}: Hóa đơn đã phát hành, không thể sửa bảng hàng hóa!", null);
        if (input.Details == null || input.Details.Count == 0)
            return (false, $"{ErridNTVAN.Invoice_Invoice_SaveX_Input_InvoiceDtlTblNotFound}: Bảng hàng hóa phải có ít nhất 1 dòng chi tiết!", null);

        if (input.FlagCktm)
        {
            if (string.IsNullOrWhiteSpace(input.DeclareNo) && string.IsNullOrWhiteSpace(inv.DeclareNo))
                return (false, $"{ErridNTVAN.Invoice_Invoice_SaveX_InvalidFlagCKTM}: Hóa đơn CKTM bắt buộc nhập Số bảng kê (DeclareNo)!", null);
            if (string.IsNullOrWhiteSpace(input.DeclareDate) && string.IsNullOrWhiteSpace(inv.DeclareDate))
                return (false, $"{ErridNTVAN.Invoice_Invoice_SaveX_InvalidFlagCKTM}: Hóa đơn CKTM bắt buộc nhập Ngày bảng kê (DeclareDate)!", null);
            inv.FlagCktm = "1";
            if (!string.IsNullOrWhiteSpace(input.DeclareNo)) inv.DeclareNo = input.DeclareNo.Trim();
            if (!string.IsNullOrWhiteSpace(input.DeclareDate)) inv.DeclareDate = input.DeclareDate.Trim();
        }
        if (input.FlagGiamTru20.HasValue) inv.FlagGiamTru20 = input.FlagGiamTru20.Value;

        var (ok, err, cleanDetails) = ApplyDetailsAndTotals(inv, input.Details, inv.FlagCktm == "1");
        if (!ok) return (false, err, null);

        db.InvoiceDtls.RemoveRange(inv.Details);
        inv.Details.Clear();
        foreach (var d in cleanDetails)
        {
            d.InvoiceId = inv.Id;
            inv.Details.Add(d);
        }
        inv.AmountInWords = BuildAmountInWords(inv.TotalValPmt);
        inv.LogLuDTimeUtc = DateTime.UtcNow;
        inv.LogLuBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim();
        await db.SaveChangesAsync();
        return (true, $"Đã lưu {cleanDetails.Count} dòng hàng hóa cho hóa đơn {inv.InvoiceCode ?? inv.Id.ToString()}.", inv);
    }

    private static decimal DeriveVatRateFromCode(string vatCode, decimal fallback = 10m) => vatCode.Trim().ToUpperInvariant() switch
    {
        "KKKNT" or "VATNULL" or "KCT" or "VAT0" => 0m,
        "VAT5" => 5m,
        "VAT8" => 8m,
        "VAT10" => 10m,
        _ => fallback
    };

    public async Task<(bool ok, string msg, InvoiceDtl? dtl)> UpdateInvoiceDetailPartialAsync(int dtlId, InvoiceDtlPatchInput patch, string? actor = null)
    {
        var dtl = await db.InvoiceDtls.FirstOrDefaultAsync(d => d.Id == dtlId);
        if (dtl == null) return (false, $"{ErridNTVAN.Invoice_Invoice_SaveX_Input_InvoiceDtlTblNotFound}: Không tìm thấy dòng hàng hóa!", null);

        var inv = await db.Invoices.Include(i => i.Details).FirstOrDefaultAsync(i => i.Id == dtl.InvoiceId);
        if (inv == null) return (false, $"{ErridNTVAN.Invoice_Invoice_CheckDB_InvoiceNotFound}: Không tìm thấy hóa đơn!", null);
        if (inv.Status != InvoiceStatus.Draft)
            return (false, $"{ErridNTVAN.Invoice_Invoice_SaveX_StatusNotMatched}: Hóa đơn đã phát hành, không thể sửa dòng hàng hóa!", null);

        if (patch.InvoiceDtlType != null) dtl.InvoiceDtlType = patch.InvoiceDtlType.Trim().ToUpperInvariant();
        if (patch.ProductId != null) dtl.ProductId = NullIfBlank(patch.ProductId);
        if (patch.ProductName != null) dtl.ProductName = NullIfBlank(patch.ProductName);
        if (patch.InventoryCode != null) dtl.InventoryCode = NullIfBlank(patch.InventoryCode);
        if (patch.SpecCode != null) dtl.SpecCode = NullIfBlank(patch.SpecCode);
        if (patch.SpecName != null) dtl.SpecName = patch.SpecName.Trim();
        if (patch.UnitCode != null) dtl.UnitCode = NullIfBlank(patch.UnitCode);
        if (patch.UnitName != null) dtl.UnitName = NullIfBlank(patch.UnitName);
        if (patch.Qty.HasValue) dtl.Qty = patch.Qty.Value;
        if (patch.UnitPrice.HasValue) dtl.UnitPrice = patch.UnitPrice.Value;
        if (patch.DiscountRate.HasValue) dtl.DiscountRate = patch.DiscountRate.Value;
        if (patch.ValDiscount.HasValue) dtl.ValDiscount = patch.ValDiscount.Value;
        if (patch.VatRateCode != null)
        {
            dtl.VatRateCode = patch.VatRateCode.Trim().ToUpperInvariant();
            if (!patch.VatRate.HasValue)
            {
                dtl.VatRate = DeriveVatRateFromCode(dtl.VatRateCode, dtl.VatRate);
            }
            if (patch.VatDesc == null)
            {
                dtl.VatDesc = dtl.VatRateCode switch { "VATNULL" or "KCT" => "KCT", "KKKNT" => "KKKNT", _ => $"{dtl.VatRate:0.##}%" };
            }
        }
        if (patch.VatRate.HasValue) dtl.VatRate = patch.VatRate.Value;
        if (patch.VatDesc != null) dtl.VatDesc = NullIfBlank(patch.VatDesc);
        if (patch.InvoiceDcf1 != null) dtl.InvoiceDcf1 = NullIfBlank(patch.InvoiceDcf1);
        if (patch.InvoiceDcf2 != null) dtl.InvoiceDcf2 = NullIfBlank(patch.InvoiceDcf2);
        if (patch.InvoiceDcf3 != null) dtl.InvoiceDcf3 = NullIfBlank(patch.InvoiceDcf3);
        if (patch.InvoiceDcf4 != null) dtl.InvoiceDcf4 = NullIfBlank(patch.InvoiceDcf4);
        if (patch.InvoiceDcf5 != null) dtl.InvoiceDcf5 = NullIfBlank(patch.InvoiceDcf5);
        if (patch.Remark != null) dtl.Remark = NullIfBlank(patch.Remark);

        dtl.ValInvoice = patch.ValInvoice ?? Math.Round(dtl.Qty * dtl.UnitPrice - dtl.ValDiscount, 2);
        dtl.ValTax = patch.ValTax ?? Math.Round(dtl.ValInvoice * dtl.VatRate / 100m, 2);
        dtl.ValAfterTax = Math.Round(dtl.ValInvoice + dtl.ValTax, 2);

        // Tính lại tổng hóa đơn từ toàn bộ chi tiết hiện tại
        var cloneDetails = inv.Details.OrderBy(d => d.Idx).Select(d => new InvoiceDtl
        {
            InvoiceDtlType = d.InvoiceDtlType, ProductId = d.ProductId, ProductName = d.ProductName,
            InventoryCode = d.InventoryCode, SpecCode = d.SpecCode, SpecName = d.SpecName,
            UnitCode = d.UnitCode, UnitName = d.UnitName, Qty = d.Qty, UnitPrice = d.UnitPrice,
            DiscountRate = d.DiscountRate, ValDiscount = d.ValDiscount, ValInvoice = d.ValInvoice,
            VatRateCode = d.VatRateCode, VatRate = d.VatRate, VatDesc = d.VatDesc, ValTax = d.ValTax,
            InvoiceDcf1 = d.InvoiceDcf1, InvoiceDcf2 = d.InvoiceDcf2, InvoiceDcf3 = d.InvoiceDcf3,
            InvoiceDcf4 = d.InvoiceDcf4, InvoiceDcf5 = d.InvoiceDcf5, Remark = d.Remark
        }).ToList();
        var (ok, err, _) = ApplyDetailsAndTotals(inv, cloneDetails, inv.FlagCktm == "1");
        if (!ok) return (false, err, null);

        inv.AmountInWords = BuildAmountInWords(inv.TotalValPmt);
        inv.LogLuDTimeUtc = DateTime.UtcNow;
        inv.LogLuBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim();
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật dòng hàng hóa #{dtl.Id}.", dtl);
    }

    public async Task<(bool ok, string msg)> DeleteInvoiceDetailAsync(int dtlId)
    {
        var dtl = await db.InvoiceDtls.FirstOrDefaultAsync(d => d.Id == dtlId);
        if (dtl == null) return (false, $"{ErridNTVAN.Invoice_Invoice_SaveX_Input_InvoiceDtlTblNotFound}: Không tìm thấy dòng hàng hóa!");
        var inv = await db.Invoices.Include(i => i.Details).FirstOrDefaultAsync(i => i.Id == dtl.InvoiceId);
        if (inv != null && inv.Status != InvoiceStatus.Draft)
            return (false, $"{ErridNTVAN.Invoice_Invoice_SaveX_StatusNotMatched}: Không thể xóa dòng trên hóa đơn đã phát hành!");
        db.InvoiceDtls.Remove(dtl);
        if (inv != null)
        {
            inv.Details.Remove(dtl);
            var remaining = inv.Details.OrderBy(d => d.Idx).Select(d => new InvoiceDtl
            {
                InvoiceDtlType = d.InvoiceDtlType, ProductId = d.ProductId, ProductName = d.ProductName,
                InventoryCode = d.InventoryCode, SpecCode = d.SpecCode, SpecName = d.SpecName,
                UnitCode = d.UnitCode, UnitName = d.UnitName, Qty = d.Qty, UnitPrice = d.UnitPrice,
                DiscountRate = d.DiscountRate, ValDiscount = d.ValDiscount, ValInvoice = d.ValInvoice,
                VatRateCode = d.VatRateCode, VatRate = d.VatRate, VatDesc = d.VatDesc, ValTax = d.ValTax,
                InvoiceDcf1 = d.InvoiceDcf1, InvoiceDcf2 = d.InvoiceDcf2, InvoiceDcf3 = d.InvoiceDcf3,
                InvoiceDcf4 = d.InvoiceDcf4, InvoiceDcf5 = d.InvoiceDcf5, Remark = d.Remark
            }).ToList();

            if (remaining.Count > 0)
            {
                ApplyDetailsAndTotals(inv, remaining, inv.FlagCktm == "1");
            }
            else
            {
                inv.Amount = 0m;
                inv.TotalValFees = 0m;
                inv.TotalValDiscount = 0m;
                inv.TotalValVatOverride = 0m;
                inv.TotalGiamTru20 = 0m;
                inv.TotalValPmt = 0m;
                inv.ValGoodsNotDeclareTax = 0m;
                inv.ValGoodsNotTaxable = 0m;
                inv.ValGoodsNotChargeTax = 0m;
                inv.ValGoodsVat5 = 0m; inv.ValVat5 = 0m;
                inv.ValGoodsVat8 = 0m; inv.ValVat8 = 0m;
                inv.ValGoodsVat10 = 0m; inv.ValVat10 = 0m;
            }
            inv.AmountInWords = BuildAmountInWords(inv.TotalValPmt);
            inv.LogLuDTimeUtc = DateTime.UtcNow;
        }
        await db.SaveChangesAsync();
        return (true, $"Đã xóa dòng hàng hóa #{dtlId}.");
    }

    public Task<List<TempInvoice>> TempInvoicesByTypeAsync(string? invoiceType = null, string? status = null, string? mst = null)
    {
        var query = db.TempInvoices.Include(t => t.Nnt).AsQueryable();
        if (!string.IsNullOrWhiteSpace(invoiceType))
        {
            var it = invoiceType.Trim();
            query = query.Where(t => t.InvoiceType == it);
        }
        if (!string.IsNullOrWhiteSpace(status))
        {
            var st = status.Trim().ToUpperInvariant();
            query = query.Where(t => t.Status == st);
        }
        if (!string.IsNullOrWhiteSpace(mst))
        {
            var m = mst.Trim();
            query = query.Where(t => t.Mst == m || (t.Nnt != null && t.Nnt.Mst == m));
        }
        return query.OrderBy(t => t.TInvoiceCode).AsNoTracking().ToListAsync();
    }

    public Task<List<InvoiceImportRow>> InvoiceImportRowsAsync(string? batchCode = null, string? invoiceStatus = null, string? invoiceCode = null)
    {
        var query = db.InvoiceImportRows.Include(r => r.Nnt).AsQueryable();
        if (!string.IsNullOrWhiteSpace(batchCode))
        {
            var bc = batchCode.Trim();
            query = query.Where(r => r.BatchCode == bc);
        }
        if (!string.IsNullOrWhiteSpace(invoiceStatus))
        {
            var st = invoiceStatus.Trim().ToUpperInvariant();
            query = query.Where(r => r.InvoiceStatus == st);
        }
        if (!string.IsNullOrWhiteSpace(invoiceCode))
        {
            var ic = invoiceCode.Trim();
            query = query.Where(r => r.InvoiceCode == ic);
        }
        return query.OrderByDescending(r => r.Id).AsNoTracking().ToListAsync();
    }

    public async Task<(bool ok, string msg, List<InvoiceImportRow> rows)> ImportExcelRowsAsync(
        List<InvoiceImportRow> rows, string? batchCode = null, string? fileName = null, string? actor = null)
    {
        if (rows == null || rows.Count == 0)
            return (false, $"{ErridNTVAN.Invoice_Invoice_SaveX_Input_InvoiceTblNotFound}: Danh sách dòng Excel trống!", new List<InvoiceImportRow>());

        var batch = string.IsNullOrWhiteSpace(batchCode) ? $"IMP-{DateTime.UtcNow:yyyyMMddHHmmss}" : batchCode.Trim();
        var defaultNnt = await db.Nnts.FirstOrDefaultAsync(n => n.Mst == "0101243150") ?? await db.Nnts.FirstOrDefaultAsync();
        var saved = new List<InvoiceImportRow>();
        int idx = 0;

        foreach (var r in rows)
        {
            idx++;
            var code = string.IsNullOrWhiteSpace(r.InvoiceCode)
                ? $"IMP{DateTime.UtcNow:yyyyMMddHHmmss}{idx:D2}"
                : r.InvoiceCode.Trim();

            var vatCodeNorm = string.IsNullOrWhiteSpace(r.VatRateCode)
                ? (r.VatRate >= 0 ? $"VAT{(int)r.VatRate}" : "VAT10")
                : r.VatRateCode.Trim().ToUpperInvariant();
            var vatRate = vatCodeNorm switch
            {
                "KKKNT" or "VATNULL" or "KCT" or "VAT0" => 0m,
                "VAT5" => 5m,
                "VAT8" => 8m,
                "VAT10" => 10m,
                _ => r.VatRate >= 0 ? r.VatRate : 10m
            };

            var valInv = r.ValInvoice != 0 ? r.ValInvoice : Math.Round(r.Qty * r.UnitPrice - r.ValDiscount, 2);
            var valTax = r.ValTax != 0 ? r.ValTax : Math.Round(valInv * vatRate / 100m, 2);
            var totInv = r.TotalValInvoice != 0 ? r.TotalValInvoice : valInv;
            var totVat = r.TotalValVat != 0 ? r.TotalValVat : valTax;
            var totPmt = r.TotalValPmt != 0 ? r.TotalValPmt : Math.Round(totInv + totVat, 2);

            string? errCode = null;
            string? errDetail = null;
            if (string.IsNullOrWhiteSpace(r.CustomerNntName))
            {
                errCode = ErridNTVAN.Invoice_Invoice_SaveX_Invalid_MstCustomerNNT_NotFound;
                errDetail = "Thiếu tên khách hàng (CustomerNNTName).";
            }
            else if (string.IsNullOrWhiteSpace(r.SpecName))
            {
                errCode = ErridNTVAN.Invoice_Invoice_SaveX_Input_InvoiceDtlTblInvalid;
                errDetail = "Thiếu tên hàng hóa (SpecName).";
            }

            var entity = new InvoiceImportRow
            {
                NntId = r.NntId ?? defaultNnt?.Id,
                BatchCode = batch,
                FileName = NullIfBlank(r.FileName) ?? NullIfBlank(fileName) ?? "import_excel.xlsx",
                Idx = r.Idx > 0 ? r.Idx : idx,
                InvoiceCode = code,
                InvoiceNo = NullIfBlank(r.InvoiceNo),
                FormNo = string.IsNullOrWhiteSpace(r.FormNo) ? "1" : r.FormNo.Trim(),
                Sign = string.IsNullOrWhiteSpace(r.Sign) ? "1C26TAA" : r.Sign.Trim(),
                InvoiceDateUtc = string.IsNullOrWhiteSpace(r.InvoiceDateUtc) ? DateTime.Today.ToString("yyyy-MM-dd") : r.InvoiceDateUtc.Trim(),
                InvoiceStatus = errCode != null ? "ERROR" : "DRAFT",
                CustomerNntCode = NullIfBlank(r.CustomerNntCode),
                CustomerNntName = r.CustomerNntName?.Trim() ?? "",
                CustomerNntAddress = NullIfBlank(r.CustomerNntAddress),
                CustomerNntBuyerName = NullIfBlank(r.CustomerNntBuyerName),
                CustomerMst = NullIfBlank(r.CustomerMst),
                CustomerNntPhone = NullIfBlank(r.CustomerNntPhone),
                CustomerNntAccNo = NullIfBlank(r.CustomerNntAccNo),
                CustomerNntBankName = NullIfBlank(r.CustomerNntBankName),
                CustomerNntEmail = NullIfBlank(r.CustomerNntEmail),
                EmailSend = NullIfBlank(r.EmailSend) ?? NullIfBlank(r.CustomerNntEmail),
                PaymentMethodCode = string.IsNullOrWhiteSpace(r.PaymentMethodCode) ? "TMCK" : r.PaymentMethodCode.Trim(),
                CurrencyCode = string.IsNullOrWhiteSpace(r.CurrencyCode) ? "VND" : r.CurrencyCode.Trim().ToUpperInvariant(),
                CurrencyRate = r.CurrencyRate <= 0 ? 1m : r.CurrencyRate,
                GovIdType = NullIfBlank(r.GovIdType),
                GovId = NullIfBlank(r.GovId),
                InvoiceCf1 = NullIfBlank(r.InvoiceCf1),
                InvoiceCf2 = NullIfBlank(r.InvoiceCf2),
                InvoiceCf3 = NullIfBlank(r.InvoiceCf3),
                InvoiceCf4 = NullIfBlank(r.InvoiceCf4),
                InvoiceCf5 = NullIfBlank(r.InvoiceCf5),
                InvoiceCf6 = NullIfBlank(r.InvoiceCf6),
                InvoiceCf7 = NullIfBlank(r.InvoiceCf7),
                InvoiceCf8 = NullIfBlank(r.InvoiceCf8),
                InvoiceCf9 = NullIfBlank(r.InvoiceCf9),
                InvoiceCf10 = NullIfBlank(r.InvoiceCf10),
                InvoiceDtlType = string.IsNullOrWhiteSpace(r.InvoiceDtlType) ? InvoiceDtlTypes.Goods : r.InvoiceDtlType.Trim().ToUpperInvariant(),
                SpecCode = NullIfBlank(r.SpecCode),
                SpecName = r.SpecName?.Trim() ?? "",
                VatRateCode = vatCodeNorm,
                VatRate = vatRate,
                UnitCode = NullIfBlank(r.UnitCode),
                UnitName = NullIfBlank(r.UnitName),
                UnitPrice = r.UnitPrice,
                Qty = r.Qty > 0 ? r.Qty : 1m,
                ValInvoice = valInv,
                ValTax = valTax,
                InventoryCode = NullIfBlank(r.InventoryCode),
                DiscountRate = r.DiscountRate,
                ValDiscount = r.ValDiscount,
                RemarkDtl = NullIfBlank(r.RemarkDtl),
                InvoiceDcf1 = NullIfBlank(r.InvoiceDcf1),
                InvoiceDcf2 = NullIfBlank(r.InvoiceDcf2),
                InvoiceDcf3 = NullIfBlank(r.InvoiceDcf3),
                InvoiceDcf4 = NullIfBlank(r.InvoiceDcf4),
                InvoiceDcf5 = NullIfBlank(r.InvoiceDcf5),
                TotalValInvoice = totInv,
                TotalValVat = totVat,
                TotalValPmt = totPmt,
                ValGoodsVat10 = vatRate == 10m ? totInv : r.ValGoodsVat10,
                ValVat10 = vatRate == 10m ? totVat : r.ValVat10,
                ValGoodsVat8 = vatRate == 8m ? totInv : r.ValGoodsVat8,
                ValVat8 = vatRate == 8m ? totVat : r.ValVat8,
                ValGoodsVat5 = vatRate == 5m ? totInv : r.ValGoodsVat5,
                ValVat5 = vatRate == 5m ? totVat : r.ValVat5,
                ValGoodsNotChargeTax = vatRate == 0m && vatCodeNorm == "VAT0" ? totInv : r.ValGoodsNotChargeTax,
                ValGoodsNotTaxable = vatCodeNorm is "KCT" or "VATNULL" ? totInv : r.ValGoodsNotTaxable,
                ValGoodsNotDeclareTax = vatCodeNorm == "KKKNT" ? totInv : r.ValGoodsNotDeclareTax,
                Remark = NullIfBlank(r.Remark),
                ImportResult = errCode != null ? "ERR" : "READY",
                ErrorCode = errCode,
                ErrorDetail = errDetail,
                CreateBy = string.IsNullOrWhiteSpace(actor) ? "excel" : actor.Trim()
            };
            db.InvoiceImportRows.Add(entity);
            saved.Add(entity);
        }
        await db.SaveChangesAsync();
        return (true, $"Đã nạp {saved.Count} dòng vào lô {batch}.", saved);
    }

    public async Task<(int okCount, int failCount, List<string> messages, List<InvoiceImportRow> rows)> SaveImportedInvoicesAsync(
        List<int>? rowIds, bool allocateNoAndIssue, string? actor = null)
    {
        var query = db.InvoiceImportRows.AsQueryable();
        if (rowIds != null && rowIds.Count > 0)
            query = query.Where(r => rowIds.Contains(r.Id));
        else
            query = query.Where(r => r.InvoiceStatus == "DRAFT" && r.CreatedInvoiceId == null);

        var targets = await query.OrderBy(r => r.Id).ToListAsync();
        int okCount = 0, failCount = 0;
        var msgs = new List<string>();
        var defaultNnt = await db.Nnts.FirstOrDefaultAsync(n => n.Mst == "0101243150") ?? await db.Nnts.FirstOrDefaultAsync();

        var validRows = new List<InvoiceImportRow>();
        foreach (var row in targets)
        {
            if (row.InvoiceStatus == "ERROR" || string.IsNullOrWhiteSpace(row.CustomerNntName) || string.IsNullOrWhiteSpace(row.SpecName))
            {
                row.ImportResult = "ERR";
                row.ErrorCode ??= ErridNTVAN.Invoice_Invoice_SaveX_Input_InvoiceDtlTblInvalid;
                row.ErrorDetail ??= "Dòng import thiếu thông tin bắt buộc.";
                failCount++;
                msgs.Add($"{row.InvoiceCode}: {row.ErrorCode}");
                continue;
            }
            if (row.CreatedInvoiceId.HasValue)
            {
                okCount++;
                continue;
            }
            validRows.Add(row);
        }

        // Gom các dòng hợp lệ có cùng InvoiceCode thành 1 hóa đơn nhiều dòng chi tiết (khớp Invoice_ImportExcelController.cs)
        foreach (var grp in validRows.GroupBy(r => r.InvoiceCode))
        {
            var head = grp.First();
            var nnt = (head.NntId.HasValue ? await db.Nnts.FirstOrDefaultAsync(n => n.Id == head.NntId.Value) : null) ?? defaultNnt;
            if (nnt == null)
            {
                foreach (var r in grp)
                {
                    r.ImportResult = "ERR";
                    r.ErrorCode = ErridNTVAN.Invoice_Invoice_SaveX_Invalid_MstNNT_NotFound;
                    r.ErrorDetail = "Không tìm thấy đơn vị phát hành.";
                    failCount++;
                }
                continue;
            }

            var invCode = head.InvoiceCode;
            if (await db.Invoices.AnyAsync(i => i.InvoiceCode == invCode))
            {
                invCode = $"{invCode}_{head.Id}";
                foreach (var r in grp) r.InvoiceCode = invCode;
            }

            DateTime.TryParse(head.InvoiceDateUtc, out var invDate);
            if (invDate == default) invDate = DateTime.Today;

            var inv = new Invoice
            {
                NntId = nnt.Id,
                InvoiceCode = invCode,
                InvoiceType = "01GTKT",
                FormNo = head.FormNo,
                Symbol = head.Sign,
                No = allocateNoAndIssue ? (head.InvoiceNo ?? "") : "",
                IssuedDate = invDate,
                CustomerNntCode = head.CustomerNntCode,
                BuyerName = head.CustomerNntName,
                CustomerNntBuyerName = head.CustomerNntBuyerName ?? head.CustomerNntName,
                BuyerMst = head.CustomerMst,
                BuyerAddress = head.CustomerNntAddress,
                CustomerNntPhone = head.CustomerNntPhone,
                CustomerNntEmail = head.CustomerNntEmail,
                EmailSend = head.EmailSend,
                CustomerNntAccNo = head.CustomerNntAccNo,
                CustomerNntBankName = head.CustomerNntBankName,
                GovIdType = head.GovIdType,
                GovId = head.GovId,
                PaymentMethodCode = head.PaymentMethodCode,
                CurrencyCode = head.CurrencyCode,
                CurrencyRate = head.CurrencyRate,
                InvoiceCf1 = head.InvoiceCf1,
                InvoiceCf2 = head.InvoiceCf2,
                InvoiceCf3 = head.InvoiceCf3,
                InvoiceCf4 = head.InvoiceCf4,
                InvoiceCf5 = head.InvoiceCf5,
                InvoiceCf6 = head.InvoiceCf6,
                InvoiceCf7 = head.InvoiceCf7,
                InvoiceCf8 = head.InvoiceCf8,
                InvoiceCf9 = head.InvoiceCf9,
                InvoiceCf10 = head.InvoiceCf10,
                Remark = head.Remark,
                CreateBy = string.IsNullOrWhiteSpace(actor) ? "excel" : actor.Trim()
            };

            var dtl = grp.OrderBy(r => r.Idx).ThenBy(r => r.Id).Select(r => new InvoiceDtl
            {
                InvoiceDtlType = string.IsNullOrWhiteSpace(r.InvoiceDtlType) ? InvoiceDtlTypes.Goods : r.InvoiceDtlType,
                InventoryCode = r.InventoryCode,
                SpecCode = r.SpecCode,
                SpecName = r.SpecName,
                UnitCode = r.UnitCode,
                UnitName = r.UnitName,
                Qty = r.Qty,
                UnitPrice = r.UnitPrice,
                DiscountRate = r.DiscountRate,
                ValDiscount = r.ValDiscount,
                ValInvoice = r.ValInvoice,
                VatRateCode = r.VatRateCode,
                VatRate = r.VatRate,
                ValTax = r.ValTax,
                InvoiceDcf1 = r.InvoiceDcf1,
                InvoiceDcf2 = r.InvoiceDcf2,
                InvoiceDcf3 = r.InvoiceDcf3,
                InvoiceDcf4 = r.InvoiceDcf4,
                InvoiceDcf5 = r.InvoiceDcf5,
                Remark = r.RemarkDtl
            }).ToList();

            var (okCalc, errCalc, clean) = ApplyDetailsAndTotals(inv, dtl, false);
            if (!okCalc)
            {
                foreach (var r in grp)
                {
                    r.ImportResult = "ERR";
                    r.ErrorCode = ErridNTVAN.Invoice_Invoice_Calc;
                    r.ErrorDetail = errCalc;
                    failCount++;
                }
                msgs.Add($"{invCode}: {errCalc}");
                continue;
            }

            inv.Details = clean;
            inv.AmountInWords = BuildAmountInWords(inv.TotalValPmt);
            if (allocateNoAndIssue)
            {
                var nextNo = (await db.Invoices.Where(i => i.NntId == nnt.Id && i.Symbol == inv.Symbol).CountAsync()) + 1;
                inv.No = string.IsNullOrWhiteSpace(head.InvoiceNo) ? nextNo.ToString("D8") : head.InvoiceNo;
                inv.Status = nnt.RegStatus == RegStatus.Registered ? InvoiceStatus.Accepted : InvoiceStatus.Sent;
                inv.SentAt = DateTime.UtcNow;
                inv.SignedDate = DateTime.UtcNow;
                if (inv.Status == InvoiceStatus.Accepted)
                    inv.TctCode = $"00{DateTime.UtcNow:yyMMdd}{Random.Shared.Next(10000000, 99999999)}";
            }

            db.Invoices.Add(inv);
            await db.SaveChangesAsync();
            foreach (var r in grp)
            {
                if (allocateNoAndIssue)
                {
                    r.InvoiceNo = inv.No;
                    r.InvoiceStatus = "ISSUED";
                }
                else
                {
                    r.InvoiceStatus = "SAVED";
                }
                r.CreatedInvoiceId = inv.Id;
                r.ImportResult = "OK";
                r.ErrorCode = null;
                r.ErrorDetail = null;
                okCount++;
            }
            msgs.Add($"{invCode}: OK (#{inv.Id}, {clean.Count} dòng)");
        }

        await db.SaveChangesAsync();
        return (okCount, failCount, msgs, targets);
    }

    public Task<List<InvoiceTempGroup>> InvoiceTempGroupsAsync(string? vatType = null, string? ttType = null, string? flagActive = null, string? q = null)
    {
        var query = db.InvoiceTempGroups.AsQueryable();
        if (!string.IsNullOrWhiteSpace(vatType))
        {
            var vt = vatType.Trim().ToUpperInvariant();
            query = query.Where(g => g.VatType == vt);
        }
        if (!string.IsNullOrWhiteSpace(ttType))
        {
            var tt = ttType.Trim().ToUpperInvariant();
            query = query.Where(g => g.TtType == tt);
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
        {
            var fa = flagActive.Trim();
            query = query.Where(g => g.FlagActive == fa);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{q.Trim()}%";
            query = query.Where(g => EF.Functions.Like(g.InvoiceTGroupName, pat) || EF.Functions.Like(g.InvoiceTGroupCode, pat));
        }
        return query.OrderBy(g => g.InvoiceTGroupName).AsNoTracking().ToListAsync();
    }

    public Task<InvoiceTempGroup?> GetInvoiceTempGroupAsync(int id)
        => db.InvoiceTempGroups.FirstOrDefaultAsync(g => g.Id == id);

    public async Task<(bool ok, string msg, InvoiceTempGroup? grp)> CreateInvoiceTempGroupAsync(InvoiceTempGroup input)
    {
        if (string.IsNullOrWhiteSpace(input.InvoiceTGroupCode))
            return (false, $"{ErridNTVAN.Invoice_TempGroup_Create_InvalidInvoiceTGroupCode}: Mã nhóm mẫu hóa đơn không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.InvoiceTGroupName))
            return (false, $"{ErridNTVAN.Invoice_TempGroup_Create_InvalidInvoiceTGroupName}: Tên nhóm mẫu hóa đơn không được trống!", null);

        var code = input.InvoiceTGroupCode.Trim().ToUpperInvariant();
        if (await db.InvoiceTempGroups.AnyAsync(g => g.InvoiceTGroupCode == code))
            return (false, $"{ErridNTVAN.Invoice_TempGroup_CheckDB_InvoiceTGroupCodeExist}: Mã nhóm mẫu {code} đã tồn tại!", null);

        var entity = new InvoiceTempGroup
        {
            InvoiceTGroupCode = code,
            NetworkId = NullIfBlank(input.NetworkId) ?? NullIfBlank(input.Mst) ?? "0101243150",
            Mst = NullIfBlank(input.Mst) ?? "0101243150",
            VatType = string.IsNullOrWhiteSpace(input.VatType) ? "1VAT" : input.VatType.Trim().ToUpperInvariant(),
            TtType = string.IsNullOrWhiteSpace(input.TtType) ? "TT78" : input.TtType.Trim().ToUpperInvariant(),
            InvoiceTGroupName = input.InvoiceTGroupName.Trim(),
            InvoiceTGroupBody = NullIfBlank(input.InvoiceTGroupBody),
            FilePathThumbnail = NullIfBlank(input.FilePathThumbnail) ?? "/images/thumb-1vat.png",
            SpecPrdType = string.IsNullOrWhiteSpace(input.SpecPrdType) ? "SPEC" : input.SpecPrdType.Trim().ToUpperInvariant(),
            FlagActive = string.IsNullOrWhiteSpace(input.FlagActive) ? "1" : input.FlagActive.Trim()
        };
        db.InvoiceTempGroups.Add(entity);
        await db.SaveChangesAsync();
        return (true, $"Đã tạo nhóm mẫu {entity.InvoiceTGroupCode} — {entity.InvoiceTGroupName}.", entity);
    }

    public async Task<(bool ok, string msg, InvoiceTempGroup? grp)> UpdateInvoiceTempGroupAsync(int id, InvoiceTempGroupUpdateInput input)
    {
        var g = await db.InvoiceTempGroups.FirstOrDefaultAsync(x => x.Id == id);
        if (g == null) return (false, $"{ErridNTVAN.Invoice_TempGroup_CheckDB_InvoiceTGroupCodeNotFound}: Không tìm thấy nhóm mẫu hóa đơn!", null);

        if (input.NetworkId != null) g.NetworkId = NullIfBlank(input.NetworkId);
        if (input.Mst != null) g.Mst = NullIfBlank(input.Mst);
        if (input.VatType != null) g.VatType = input.VatType.Trim().ToUpperInvariant();
        if (input.TtType != null) g.TtType = input.TtType.Trim().ToUpperInvariant();
        if (input.InvoiceTGroupName != null) g.InvoiceTGroupName = input.InvoiceTGroupName.Trim();
        if (input.InvoiceTGroupBody != null) g.InvoiceTGroupBody = NullIfBlank(input.InvoiceTGroupBody);
        if (input.FilePathThumbnail != null) g.FilePathThumbnail = NullIfBlank(input.FilePathThumbnail);
        if (input.SpecPrdType != null) g.SpecPrdType = input.SpecPrdType.Trim().ToUpperInvariant();
        if (input.FlagActive != null) g.FlagActive = input.FlagActive.Trim();
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật nhóm mẫu {g.InvoiceTGroupCode}.", g);
    }

    public Task<List<MstInvoiceNntType>> MstInvoiceNntTypesAsync(string? ttType = null)
    {
        var query = db.MstInvoiceNntTypes.Where(t => t.FlagActive == "1");
        if (!string.IsNullOrWhiteSpace(ttType))
        {
            var tt = ttType.Trim().ToUpperInvariant();
            query = query.Where(t => t.TtType == tt);
        }
        return query.OrderBy(t => t.Id).AsNoTracking().ToListAsync();
    }

    public async Task<(bool ok, string msg, TempInvoice? temp)> CreateTempInvoiceFromTtTypeAsync(TempInvoiceFromTtTypeInput input, string? actor = null)
    {
        var tt = string.IsNullOrWhiteSpace(input.TtType) ? "TT78" : input.TtType.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(input.TInvoiceName))
            return (false, $"{ErridNTVAN.Invoice_TempInvoice_SaveX_InvalidTInvoiceCode}: Tên mẫu hóa đơn (TInvoiceName) không được trống!", null);

        string formNo = (input.FormNo ?? "").Trim();
        string symbol = (input.Sign ?? "").Trim().ToUpperInvariant();
        if (tt == "TT78")
        {
            var typeCode = string.IsNullOrWhiteSpace(input.InvoiceNntTypeCode) ? "T" : input.InvoiceNntTypeCode.Trim().ToUpperInvariant();
            if (!await db.MstInvoiceNntTypes.AnyAsync(t => t.TtType == "TT78" && t.FlagActive == "1" && t.InvoiceNntTypeCode == typeCode))
                return (false, $"{ErridNTVAN.Invoice_TempInvoice_SaveX_InvalidSign}: Loại ký hiệu NNT '{typeCode}' không tồn tại trong Mst_InvoiceNNTType!", null);
            var kttc = (input.Kttc ?? "AA").Trim().ToUpperInvariant();
            if (!Regex.IsMatch(kttc, "^[A-Z]{2}$"))
                return (false, $"{ErridNTVAN.Invoice_TempInvoice_CheckFormatSign}: Ký tự tùy chọn (KTTC) theo TT78 phải là đúng 2 chữ cái [A-Z]!", null);
            var year2 = DateTime.Today.ToString("yy");
            var prefix = string.IsNullOrWhiteSpace(input.FlagCqtCode) ? "C" : input.FlagCqtCode.Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(formNo)) formNo = "1";
            if (string.IsNullOrWhiteSpace(symbol)) symbol = $"1{prefix}{year2}{typeCode}{kttc}";
        }
        else
        {
            if (string.IsNullOrWhiteSpace(formNo))
                return (false, $"{ErridNTVAN.Invoice_TempInvoice_SaveX_InvalidFormNo}: Mẫu số hóa đơn TT32 (FormNo) không được trống!", null);
            if (string.IsNullOrWhiteSpace(symbol))
                return (false, $"{ErridNTVAN.Invoice_TempInvoice_SaveX_InvalidSign}: Ký hiệu hóa đơn TT32 (VD: AA/26E) không được trống!", null);
        }

        var nnt = (input.NntId.HasValue ? await db.Nnts.FirstOrDefaultAsync(n => n.Id == input.NntId.Value) : null)
               ?? (!string.IsNullOrWhiteSpace(input.Mst) ? await db.Nnts.FirstOrDefaultAsync(n => n.Mst == input.Mst.Trim()) : null)
               ?? await db.Nnts.FirstOrDefaultAsync();

        var tCode = string.IsNullOrWhiteSpace(input.TInvoiceCode)
            ? $"{tt}_{symbol}_{DateTime.UtcNow:HHmmss}"
            : input.TInvoiceCode.Trim().ToUpperInvariant();

        var startNo = input.StartInvoiceNo is > 0 ? input.StartInvoiceNo.Value : 1;
        var endNo = input.EndInvoiceNo is > 0 ? input.EndInvoiceNo.Value : 1000;
        var temp = new TempInvoice
        {
            NntId = nnt?.Id,
            TInvoiceCode = tCode,
            TInvoiceName = input.TInvoiceName.Trim(),
            InvoiceType = string.IsNullOrWhiteSpace(input.InvoiceType) ? "01GTKT" : input.InvoiceType.Trim(),
            FormNo = formNo,
            Symbol = symbol,
            InvoiceTGroupCode = string.IsNullOrWhiteSpace(input.InvoiceTGroupCode) ? "MAU1VAT" : input.InvoiceTGroupCode.Trim().ToUpperInvariant(),
            StartInvoiceNo = startNo,
            EndInvoiceNo = endNo,
            QtyRemain = Math.Max(0, endNo - startNo + 1),
            FlagCqtCode = string.IsNullOrWhiteSpace(input.FlagCqtCode) ? "C" : input.FlagCqtCode.Trim().ToUpperInvariant(),
            FlagStyleComma = string.IsNullOrWhiteSpace(input.FlagStyleComma) ? "0" : input.FlagStyleComma.Trim(),
            FlagActive = "1",
            Status = "DRAFT",
            Mst = nnt?.Mst ?? input.Mst,
            NntName = nnt?.Name,
            NntAddress = nnt?.Address,
            NntPhone = nnt?.NntPhone,
            NntEmail = nnt?.Email,
            NntWebsite = nnt?.Website,
            NntAccNo = nnt?.AccNo,
            NntBankName = nnt?.BankName
        };
        return await CreateTempInvoiceAsync(temp, actor);
    }

    public async Task<(bool ok, string msg, Nnt? nnt)> SaveFormInfoFullAsync(int? nntId, FormInfoFullInput input, string? actor = null)
    {
        if (string.IsNullOrWhiteSpace(input.Mst))
            return (false, $"{ErridNTVAN.Mst_NNT_Create_InvalidMST}: Mã số thuế (MST) không được trống!", null);
        var (mstOk, mstErr) = ValidateMstChecksum(input.Mst);
        if (!mstOk) return (false, $"{ErridNTVAN.Mst_NNT_Create_InvalidMST}: {mstErr}", null);

        if (string.IsNullOrWhiteSpace(input.NntFullName))
            return (false, $"{ErridNTVAN.Mst_NNT_Create_InvalidNNTFullName}: Tên doanh nghiệp không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.ShortName))
            return (false, $"{ErridNTVAN.Mst_NNT_Create_InvalidNNTFullName}: Tên viết tắt (ShortName) không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.PresentBy))
            return (false, $"{ErridNTVAN.Mst_NNT_Create_InvalidPresentBy}: Người đại diện pháp luật không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.NntPosition))
            return (false, $"{ErridNTVAN.Mst_NNT_Create_InvalidNNTPosition}: Chức vụ người đại diện không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.NntAddress))
            return (false, $"{ErridNTVAN.Mst_NNT_Create_InvalidNNTAddress}: Địa chỉ doanh nghiệp không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.ProvinceCode))
            return (false, $"{ErridNTVAN.Mst_Province_CheckDB_ProvinceNotFound}: Tỉnh/Thành phố (ProvinceCode) không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.DistrictCode))
            return (false, $"{ErridNTVAN.Mst_District_CheckDB_DistrictNotFound}: Quận/Huyện/Xã (DistrictCode) không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.GovTaxId))
            return (false, $"{ErridNTVAN.Mst_GovTaxID_CheckDB_GovTaxIDNotFound}: Cơ quan thuế quản lý (GovTaxID) không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.ContactName))
            return (false, $"{ErridNTVAN.Mst_NNT_Create_InvalidContactName}: Người liên hệ không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.ContactPhone))
            return (false, $"{ErridNTVAN.Mst_NNT_Create_InvalidContactPhone}: Điện thoại liên hệ không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.ContactEmail) || !_emailRegex.IsMatch(input.ContactEmail.Trim()))
            return (false, $"{ErridNTVAN.Mst_NNT_Create_InvalidContactEmail}: Email liên hệ không hợp lệ!", null);

        var mst = input.Mst.Trim();
        Nnt? nnt = nntId.HasValue && nntId.Value > 0
            ? await db.Nnts.FirstOrDefaultAsync(n => n.Id == nntId.Value)
            : await db.Nnts.FirstOrDefaultAsync(n => n.Mst == mst);

        if (nnt == null)
        {
            nnt = new Nnt
            {
                Mst = mst,
                Name = input.NntFullName.Trim(),
                ShortName = input.ShortName.Trim(),
                BusinessRegNo = NullIfBlank(input.BusinessRegNo),
                PresentBy = input.PresentBy.Trim(),
                NntPosition = input.NntPosition.Trim(),
                PresentIdNo = NullIfBlank(input.PresentIdNo),
                PresentIdType = NullIfBlank(input.PresentIdType),
                NntFax = NullIfBlank(input.NntFax),
                Address = input.NntAddress.Trim(),
                ProvinceCode = input.ProvinceCode.Trim(),
                DistrictCode = input.DistrictCode.Trim(),
                GovTaxId = input.GovTaxId.Trim(),
                NntMobile = NullIfBlank(input.NntMobile),
                NntPhone = NullIfBlank(input.NntPhone),
                BizType = NullIfBlank(input.BizType),
                BizFieldCode = NullIfBlank(input.BizFieldCode),
                BizSizeCode = NullIfBlank(input.BizSizeCode),
                ContactName = input.ContactName.Trim(),
                ContactPhone = input.ContactPhone.Trim(),
                Email = input.ContactEmail.Trim(),
                Website = NullIfBlank(input.Website),
                RegStatus = RegStatus.Pending,
                RegisterStatus = NntRegisterStatuses.Pending,
                FlagActive = "1",
                LogLuDTimeUtc = DateTime.UtcNow,
                LogLuBy = string.IsNullOrWhiteSpace(actor) ? "register" : actor.Trim()
            };
            db.Nnts.Add(nnt);
            await db.SaveChangesAsync();
            return (true, $"Đã tiếp nhận FormInfoFull cho MST {nnt.Mst} — {nnt.Name}.", nnt);
        }

        // Partial update chống wipe khi cập nhật
        nnt.Name = input.NntFullName.Trim();
        nnt.ShortName = input.ShortName.Trim();
        if (input.BusinessRegNo != null) nnt.BusinessRegNo = NullIfBlank(input.BusinessRegNo);
        nnt.PresentBy = input.PresentBy.Trim();
        nnt.NntPosition = input.NntPosition.Trim();
        if (input.PresentIdNo != null) nnt.PresentIdNo = NullIfBlank(input.PresentIdNo);
        if (input.PresentIdType != null) nnt.PresentIdType = NullIfBlank(input.PresentIdType);
        if (input.NntFax != null) nnt.NntFax = NullIfBlank(input.NntFax);
        nnt.Address = input.NntAddress.Trim();
        nnt.ProvinceCode = input.ProvinceCode.Trim();
        nnt.DistrictCode = input.DistrictCode.Trim();
        nnt.GovTaxId = input.GovTaxId.Trim();
        if (input.NntMobile != null) nnt.NntMobile = NullIfBlank(input.NntMobile);
        if (input.NntPhone != null) nnt.NntPhone = NullIfBlank(input.NntPhone);
        if (input.BizType != null) nnt.BizType = NullIfBlank(input.BizType);
        if (input.BizFieldCode != null) nnt.BizFieldCode = NullIfBlank(input.BizFieldCode);
        if (input.BizSizeCode != null) nnt.BizSizeCode = NullIfBlank(input.BizSizeCode);
        nnt.ContactName = input.ContactName.Trim();
        nnt.ContactPhone = input.ContactPhone.Trim();
        nnt.Email = input.ContactEmail.Trim();
        if (input.Website != null) nnt.Website = NullIfBlank(input.Website);
        nnt.LogLuDTimeUtc = DateTime.UtcNow;
        nnt.LogLuBy = string.IsNullOrWhiteSpace(actor) ? "register" : actor.Trim();
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật FormInfoFull cho MST {nnt.Mst}.", nnt);
    }

    public async Task<InvoiceRenderModel?> GetInvoiceRenderAsync(int? id = null, string? invoiceCode = null, int pageSize = 10, int page = 1)
    {
        Invoice? inv = null;
        if (id.HasValue && id.Value > 0)
            inv = await db.Invoices.Include(i => i.Nnt).Include(i => i.Details).FirstOrDefaultAsync(i => i.Id == id.Value);
        else if (!string.IsNullOrWhiteSpace(invoiceCode))
        {
            var ic = invoiceCode.Trim();
            inv = await db.Invoices.Include(i => i.Nnt).Include(i => i.Details).FirstOrDefaultAsync(i => i.InvoiceCode == ic || i.TctCode == ic);
        }
        else
            inv = await db.Invoices.Include(i => i.Nnt).Include(i => i.Details).OrderBy(i => i.Id).FirstOrDefaultAsync();

        if (inv == null) return null;

        var allDetails = inv.Details.OrderBy(d => d.Idx).ToList();
        int ps = pageSize > 0 ? pageSize : 10;
        int totalPages = Math.Max(1, (int)Math.Ceiling(allDetails.Count / (double)ps));
        int curPage = Math.Clamp(page, 1, totalPages);
        var pageDetails = allDetails.Skip((curPage - 1) * ps).Take(ps).ToList();
        var words = string.IsNullOrWhiteSpace(inv.AmountInWords) ? BuildAmountInWords(inv.Total) : inv.AmountInWords!;
        var qr = $"MST:{inv.Nnt?.Mst}|INV:{inv.Symbol}-{inv.No}|CODE:{inv.TctCode ?? inv.InvoiceCode}|AMT:{inv.Total:0}";
        var msgs = await db.Messages.AsNoTracking().Where(m => m.InvoiceId == inv.Id).OrderBy(m => m.Id).ToListAsync();

        // Tính đủ 4 nhóm thuế suất chuẩn TT78/TT32 + 8% + KKKNT (ưu tiên cột đã lưu, fallback từ chi tiết / Amount+VatRate)
        decimal vKkknt = inv.ValGoodsNotDeclareTax, vKct = inv.ValGoodsNotTaxable, v0 = inv.ValGoodsNotChargeTax;
        decimal v5 = inv.ValGoodsVat5, t5 = inv.ValVat5;
        decimal v8 = inv.ValGoodsVat8, t8 = inv.ValVat8;
        decimal v10 = inv.ValGoodsVat10, t10 = inv.ValVat10;
        bool hasAnyBucket = (vKkknt + vKct + v0 + v5 + v8 + v10) != 0m;
        if (!hasAnyBucket && allDetails.Count > 0)
        {
            foreach (var d in allDetails)
            {
                if (string.Equals(d.InvoiceDtlType, InvoiceDtlTypes.Notes, StringComparison.OrdinalIgnoreCase)) continue;
                var code = (d.VatRateCode ?? "").Trim().ToUpperInvariant();
                if (code == "KKKNT") vKkknt += d.ValInvoice;
                else if (code is "KCT" or "VATNULL" or "NOSUBJECTVAT") vKct += d.ValInvoice;
                else if (code == "VAT0" || d.VatRate == 0m) v0 += d.ValInvoice;
                else if (code == "VAT5" || d.VatRate == 5m) { v5 += d.ValInvoice; t5 += d.ValTax; }
                else if (code == "VAT8" || d.VatRate == 8m) { v8 += d.ValInvoice; t8 += d.ValTax; }
                else { v10 += d.ValInvoice; t10 += d.ValTax; }
            }
        }
        else if (!hasAnyBucket && inv.Amount != 0m)
        {
            if (inv.VatRate == 0m) v0 = inv.Amount;
            else if (inv.VatRate == 5m) { v5 = inv.Amount; t5 = inv.VatAmount; }
            else if (inv.VatRate == 8m) { v8 = inv.Amount; t8 = inv.VatAmount; }
            else { v10 = inv.Amount; t10 = inv.VatAmount; }
        }

        return new InvoiceRenderModel
        {
            Invoice = inv,
            Seller = inv.Nnt,
            PageDetails = pageDetails,
            Messages = msgs,
            Page = curPage,
            PageSize = ps,
            TotalPages = totalPages,
            AmountInWords = words,
            QrPayload = qr,
            QrDataUri = GenerateQrSvgDataUri(qr),
            ValGoodsNotDeclareTax = vKkknt,
            ValGoodsNotTaxable = vKct,
            ValGoodsNotChargeTax = v0,
            ValGoodsVat5 = v5,
            ValVat5 = t5,
            ValGoodsVat8 = v8,
            ValVat8 = t8,
            ValGoodsVat10 = v10,
            ValVat10 = t10,
            TotalWithoutTax = inv.Amount > 0 ? inv.Amount : (vKkknt + vKct + v0 + v5 + v8 + v10),
            TotalTax = inv.VatAmount > 0 ? inv.VatAmount : (t5 + t8 + t10),
            TotalPayment = inv.Total
        };
    }

    private static readonly ConcurrentDictionary<string, X509Certificate2> _xadesCertCache = new(StringComparer.OrdinalIgnoreCase);

    private static X509Certificate2 GetOrCreateSigningCert(string caSerial, string? caSubject)
    {
        var key = string.IsNullOrWhiteSpace(caSerial) ? "VINATVAN-DEFAULT-CA" : caSerial.Trim();
        return _xadesCertCache.GetOrAdd(key, k =>
        {
            using var rsa = RSA.Create(2048);
            var safeSub = string.IsNullOrWhiteSpace(caSubject) ? $"CN=VinaTVAN CA {k}, O=VinaTVAN Enterprise, C=VN" : (caSubject.Contains("CN=") ? caSubject : $"CN={caSubject}");
            var req = new CertificateRequest(safeSub, rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            var cert = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(3));
            var pfxBytes = cert.Export(X509ContentType.Pfx);
            return new X509Certificate2(pfxBytes, (string?)null, X509KeyStorageFlags.Exportable);
        });
    }

    /// <summary>SignedXml cho phép Reference "#xades-signed-props" trỏ vào SignedProperties nằm trong ds:Object (chưa gắn vào document khi ký).</summary>
    private sealed class XadesSignedXml(XmlDocument document) : SignedXml(document)
    {
        public XmlElement? SignedProps { get; set; }

        public override XmlElement? GetIdElement(XmlDocument? doc, string id) =>
            id == "xades-signed-props" && SignedProps != null ? SignedProps : base.GetIdElement(doc, id);
    }

    private static string SignXmlWithXAdesBes(string unsignedXml, string caSerial, string? caSubject, DateTime signTime)
    {
        var doc = new XmlDocument { PreserveWhitespace = true };
        doc.LoadXml(unsignedXml);

        var cert = GetOrCreateSigningCert(caSerial, caSubject);
        var rsaKey = cert.GetRSAPrivateKey() ?? throw new InvalidOperationException("Không thể khởi tạo khóa ký RSA.");

        var signedXml = new XadesSignedXml(doc) { SigningKey = rsaKey };
        if (signedXml.Signature != null) signedXml.Signature.Id = "sig-nban";
        if (signedXml.SignedInfo != null)
        {
            signedXml.SignedInfo.CanonicalizationMethod = SignedXml.XmlDsigExcC14NTransformUrl;
            signedXml.SignedInfo.SignatureMethod = SignedXml.XmlDsigRSASHA256Url;
        }

        var reference = new Reference { Uri = "", DigestMethod = SignedXml.XmlDsigSHA256Url };
        reference.AddTransform(new XmlDsigEnvelopedSignatureTransform());
        reference.AddTransform(new XmlDsigExcC14NTransform());
        signedXml.AddReference(reference);

        var keyInfo = new KeyInfo();
        keyInfo.AddClause(new KeyInfoX509Data(cert));
        signedXml.KeyInfo = keyInfo;

        var xadesDoc = new XmlDocument();
        var certDigest = Convert.ToBase64String(SHA256.HashData(cert.RawData));
        var signingTimeIso = signTime.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
        xadesDoc.LoadXml(
            $"<xades:QualifyingProperties xmlns:xades=\"http://uri.etsi.org/01903/v1.3.2#\" Target=\"#sig-nban\">" +
            $"<xades:SignedProperties Id=\"xades-signed-props\">" +
            $"<xades:SignedSignatureProperties>" +
            $"<xades:SigningTime>{signingTimeIso}</xades:SigningTime>" +
            $"<xades:SigningCertificate><xades:Cert><xades:CertDigest><ds:DigestMethod xmlns:ds=\"http://www.w3.org/2000/09/xmldsig#\" Algorithm=\"http://www.w3.org/2001/04/xmlenc#sha256\"/><ds:DigestValue xmlns:ds=\"http://www.w3.org/2000/09/xmldsig#\">{certDigest}</ds:DigestValue></xades:CertDigest><xades:IssuerSerial><ds:X509IssuerName xmlns:ds=\"http://www.w3.org/2000/09/xmldsig#\">{System.Security.SecurityElement.Escape(cert.Issuer)}</ds:X509IssuerName><ds:X509SerialNumber xmlns:ds=\"http://www.w3.org/2000/09/xmldsig#\">{System.Security.SecurityElement.Escape(cert.SerialNumber)}</ds:X509SerialNumber></xades:IssuerSerial></xades:Cert></xades:SigningCertificate>" +
            $"</xades:SignedSignatureProperties>" +
            $"</xades:SignedProperties>" +
            $"</xades:QualifyingProperties>");

        var dataObject = new DataObject { Data = xadesDoc.ChildNodes };
        signedXml.AddObject(dataObject);

        // XAdES-BES: Reference thứ 2 ký trực tiếp SignedProperties (#xades-signed-props), RSA-SHA256 + Exc-C14N.
        signedXml.SignedProps = (XmlElement)xadesDoc.DocumentElement!.FirstChild!;
        var propsRef = new Reference("#xades-signed-props")
        {
            DigestMethod = SignedXml.XmlDsigSHA256Url,
            Type = "http://uri.etsi.org/01903#SignedProperties"
        };
        propsRef.AddTransform(new XmlDsigExcC14NTransform());
        signedXml.AddReference(propsRef);

        signedXml.ComputeSignature();
        var sigElem = signedXml.GetXml();

        var nbanNode = doc.SelectSingleNode("/TDiep/DLieu/HDon/DSCKS/NBan")
            ?? doc.SelectSingleNode("/TDiep/DLieu/TBao/DSCKS/NNT")
            ?? doc.DocumentElement;
        nbanNode?.AppendChild(doc.ImportNode(sigElem, true));
        return doc.OuterXml;
    }

    public bool VerifyXmlXAdesSignature(string signedXml)
    {
        if (string.IsNullOrWhiteSpace(signedXml)) return false;
        try
        {
            var doc = new XmlDocument { PreserveWhitespace = true };
            doc.LoadXml(signedXml);
            var sigNodes = doc.GetElementsByTagName("Signature", SignedXml.XmlDsigNamespaceUrl);
            if (sigNodes.Count == 0 || sigNodes[0] is not XmlElement sigElem) return false;
            var sxml = new SignedXml(doc);
            sxml.LoadXml(sigElem);
            return sxml.CheckSignature();
        }
        catch
        {
            return false;
        }
    }

    // TT78 2.1.0: TChat 1=Hàng hóa/DV, 2=Khuyến mại, 3=Chiết khấu thương mại, 4=Ghi chú/diễn giải, 5=Hàng hóa đặc trưng
    private static string MapTChat(string? dtlType) => (dtlType ?? "").Trim().ToUpperInvariant() switch
    {
        "PROMOTION" => "2",
        "DISCOUNT" => "3",
        "NOTES" => "4",
        "VEHICLE" or "TRANSPORT" or "DIGITALTRANSPORT" => "5",
        _ => "1"
    };

    // TT78 2.1.0: TSuat dạng "10%", "8%", "5%", "0%", "KCT", "KKKNT", "KHAC:x%"
    private static string MapTSuat(string? vatCode)
    {
        var c = (vatCode ?? "").Trim().ToUpperInvariant();
        switch (c)
        {
            case "VAT10": return "10%";
            case "VAT8": return "8%";
            case "VAT5": return "5%";
            case "VAT0": return "0%";
            case "VATNULL": case "KCT": return "KCT";
            case "KKKNT": return "KKKNT";
        }
        var m = Regex.Match(c, @"^VAT(\d+(?:[.,]\d+)?)$");
        return m.Success ? $"KHAC:{m.Groups[1].Value.Replace(',', '.')}%" : "KCT";
    }

    // TTHDLQuan: thông tin hóa đơn liên quan — chỉ khi thay thế (TCHDon=1) hoặc điều chỉnh (TCHDon=2)
    private static string BuildTthdLquan(Invoice inv)
    {
        static string X(string? v) => System.Security.SecurityElement.Escape(v ?? "") ?? "";
        var tc = inv.SourceInvoiceCode switch
        {
            SourceInvoiceCodes.Replace => "1",
            SourceInvoiceCodes.Adjust => "2",
            _ => null
        };
        if (tc == null) return "";
        return $"<TTHDLQuan><TCHDon>{tc}</TCHDon><LHDCLQuan>1</LHDCLQuan><KHMSHDCLQuan>{X(inv.FormNo ?? "1")}</KHMSHDCLQuan><KHHDCLQuan>{X(inv.Symbol)}</KHHDCLQuan><SHDCLQuan>{X(inv.InvoiceNoRoot ?? inv.RefNo)}</SHDCLQuan><NLHDCLQuan>{inv.IssuedDate:yyyy-MM-dd}</NLHDCLQuan><GChu>{X(inv.DeleteReason)}</GChu></TTHDLQuan>";
    }

    /// <summary>
    /// Sinh XML thông báo 04/SS-HDDT (TDiep MLTDiep=300, có DSHDon/HDon/LDo), validate bằng XDocument.Parse rồi ký XAdES-BES.
    /// loaiTBao: "1" = hủy, "2" = điều chỉnh, "3" = thay thế, "4" = giải trình.
    /// </summary>
    public string BuildErrorNoticeXml(Invoice inv, string reason, string loaiTBao = "1")
    {
        static string X(string? v) => System.Security.SecurityElement.Escape(v ?? "") ?? "";
        var now = DateTime.UtcNow;
        var mst = inv.Nnt?.Mst ?? "";
        var mtd = $"TD300_{inv.Id}_{now:yyyyMMddHHmmss}";
        var caSerial = inv.SerialNumberCa ?? inv.Nnt?.CaNumber ?? "54010102030405060708090A0B0C";
        var sb = new StringBuilder();
        sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<TDiep>\n");
        sb.Append($"  <TTChung><PBan>2.1.0</PBan><MNGui>{X(mst)}</MNGui><MNNhan>TCT</MNNhan><MLTDiep>300</MLTDiep><MTDiep>{X(mtd)}</MTDiep><MTDTChieu></MTDTChieu><SLuong>1</SLuong></TTChung>\n");
        sb.Append("  <DLieu><TBao><DLTBao>");
        sb.Append($"<PBan>2.1.0</PBan><MSo>04/SS-HDDT</MSo><Ten>Thông báo về hóa đơn điện tử có sai sót</Ten><Loai>{X(loaiTBao)}</Loai><So>{X(mtd)}</So>");
        sb.Append($"<NTBCCQT>{inv.IssuedDate:yyyy-MM-dd}</NTBCCQT><MCQT>{X(inv.TctCode)}</MCQT><MST>{X(mst)}</MST><TNNT>{X(inv.Nnt?.Name)}</TNNT><DDanh>{X(inv.Nnt?.Address)}</DDanh><NTBao>{now:yyyy-MM-dd}</NTBao>");
        sb.Append("<DSHDon><HDon>");
        sb.Append($"<STT>1</STT><MCQHQT>{X(inv.TctCode)}</MCQHQT><KHMSHDon>{X(inv.FormNo ?? "1")}</KHMSHDon><KHHDon>{X(inv.Symbol)}</KHHDon><SHDon>{X(inv.No)}</SHDon><Ngay>{inv.IssuedDate:yyyy-MM-dd}</Ngay><LADHDDT>1</LADHDDT><TCTBao>{X(loaiTBao)}</TCTBao><LDo>{X(reason)}</LDo>");
        sb.Append("</HDon></DSHDon></DLTBao>");
        sb.Append($"<DSCKS><NNT><SerialNumber>{X(caSerial)}</SerialNumber></NNT></DSCKS></TBao></DLieu>\n</TDiep>");
        var raw = sb.ToString();
        System.Xml.Linq.XDocument.Parse(raw); // validate well-formed — ném XmlException nếu sai
        return SignXmlWithXAdesBes(raw, caSerial, inv.Nnt?.Name, now);
    }

    public string BuildInvoiceXml(Invoice inv)
    {
        static string X(string? v) => System.Security.SecurityElement.Escape(v ?? "") ?? "";
        var sb = new StringBuilder();
        var maTDiep = $"TD200_{inv.Id}_{inv.InvoiceCode ?? inv.No}";
        var mlTDiep = inv.Symbol?.Contains('K') == true && string.IsNullOrWhiteSpace(inv.TctCode) ? "203" : "200";
        var caSerial = inv.SerialNumberCa ?? inv.Nnt?.CaNumber ?? "54010102030405060708090A0B0C";
        var signDate = inv.SignedDate ?? (inv.SentAt ?? DateTime.UtcNow);
        var amountWords = string.IsNullOrWhiteSpace(inv.AmountInWords) ? BuildAmountInWords(inv.Total) : inv.AmountInWords;

        sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n");
        sb.Append("<TDiep>\n");
        sb.Append($"  <TTChung><PBan>2.1.0</PBan><MNGui>{X(inv.Nnt?.Mst)}</MNGui><MNNhan>TCT</MNNhan><MLTDiep>{mlTDiep}</MLTDiep><MTDiep>{X(maTDiep)}</MTDiep><MTDTChieu>{X(inv.TctRefNo)}</MTDTChieu><SLuong>1</SLuong></TTChung>\n");
        sb.Append("  <DLieu>\n    <HDon>\n      <DLHDon>\n");
        sb.Append($"        <TTChung><PBan>2.1.0</PBan><THDon>{X(inv.InvoiceType == "02GTTT" ? "HÓA ĐƠN BÁN HÀNG" : "HÓA ĐƠN GIÁ TRỊ GIA TĂNG")}</THDon><KHMSHDon>{X(inv.FormNo ?? "1")}</KHMSHDon><KHHDon>{X(inv.Symbol)}</KHHDon><SHDon>{X(inv.No)}</SHDon><NLap>{inv.IssuedDate:yyyy-MM-dd}</NLap><DVTTe>{X(inv.CurrencyCode)}</DVTTe><TGia>{inv.CurrencyRate:0.####}</TGia><HTTToan>{X(inv.PaymentMethodCode)}</HTTToan>{BuildTthdLquan(inv)}<MCCQT>{X(inv.TctCode)}</MCCQT><TTKhac><TTin><TTruong>InvoiceCode</TTruong><DLieu>{X(inv.InvoiceCode)}</DLieu></TTin><TTin><TTruong>SourceInvoiceCode</TTruong><DLieu>{X(inv.SourceInvoiceCode)}</DLieu></TTin><TTin><TTruong>HiloCqtReady</TTruong><DLieu>TT78-2.1.0-XADES-BES</DLieu></TTin></TTKhac></TTChung>\n");
        sb.Append("        <NDHDon>\n");
        sb.Append($"          <NBan><Ten>{X(inv.Nnt?.Name)}</Ten><MST>{X(inv.Nnt?.Mst)}</MST><DChi>{X(inv.Nnt?.Address)}</DChi><SDThoai>{X(inv.Nnt?.NntPhone ?? inv.Nnt?.ContactPhone)}</SDThoai><DCTDTu>{X(inv.Nnt?.Email)}</DCTDTu><STKNHang>{X(inv.Nnt?.AccNo)}</STKNHang><TNHang>{X(inv.Nnt?.BankName)}</TNHang></NBan>\n");
        sb.Append($"          <NMua><Ten>{X(inv.BuyerName)}</Ten><MST>{X(inv.BuyerMst)}</MST><DChi>{X(inv.BuyerAddress)}</DChi><HVTNMHang>{X(inv.CustomerNntBuyerName ?? inv.BuyerName)}</HVTNMHang><SDThoai>{X(inv.CustomerNntPhone)}</SDThoai><DCTDTu>{X(inv.EmailSend ?? inv.CustomerNntEmail)}</DCTDTu><STKNHang>{X(inv.CustomerNntAccNo)}</STKNHang><TNHang>{X(inv.CustomerNntBankName)}</TNHang>");
        if (string.Equals(inv.GovIdType, "CCCD", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(inv.GovId))
            sb.Append($"<CCCDan>{X(inv.GovId)}</CCCDan>");
        else if (string.Equals(inv.GovIdType, "MADONVI", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(inv.GovId))
            sb.Append($"<MDVQHNSach>{X(inv.GovId)}</MDVQHNSach>");
        sb.Append("</NMua>\n");
        sb.Append("          <DSHHDVu>\n");
        foreach (var d in inv.Details.OrderBy(x => x.Idx))
        {
            sb.Append($"            <HHDVu><TChat>{MapTChat(d.InvoiceDtlType)}</TChat><STT>{d.Stt}</STT><MHHDVu>{X(d.SpecCode)}</MHHDVu><THHDVu>{X(d.SpecName)}</THHDVu><DVTinh>{X(d.UnitName ?? d.UnitCode)}</DVTinh><SLuong>{d.Qty:0.####}</SLuong><DGia>{d.UnitPrice:0.##}</DGia><TLCKhau>{d.DiscountRate:0.##}</TLCKhau><STCKhau>{d.ValDiscount:0.##}</STCKhau><ThTien>{d.ValInvoice:0.##}</ThTien><TSuat>{MapTSuat(d.VatRateCode)}</TSuat><TThue>{d.ValTax:0.##}</TThue></HHDVu>\n");
        }
        sb.Append("          </DSHHDVu>\n");
        var rateGroups = inv.Details.GroupBy(x => MapTSuat(x.VatRateCode)).ToList();
        sb.Append("          <TToan><THTTLTSuat>");
        if (rateGroups.Count == 0)
            sb.Append($"<LTSuat><TSuat>{MapTSuat($"VAT{inv.VatRate:0}")}</TSuat><ThTien>{inv.Amount:0.##}</ThTien><TThue>{inv.VatAmount:0.##}</TThue></LTSuat>");
        foreach (var g in rateGroups)
            sb.Append($"<LTSuat><TSuat>{g.Key}</TSuat><ThTien>{g.Sum(x => x.ValInvoice):0.##}</ThTien><TThue>{g.Sum(x => x.ValTax):0.##}</TThue></LTSuat>");
        sb.Append("</THTTLTSuat>");
        sb.Append($"<TgTCThue>{inv.Amount:0.##}</TgTCThue><TgTThue>{inv.VatAmount:0.##}</TgTThue><TgTTTBSo>{inv.Total:0.##}</TgTTTBSo><TgTTTBChu>{X(amountWords)}</TgTTTBChu></TToan>\n");
        sb.Append("        </NDHDon>\n      </DLHDon>\n");
        sb.Append($"      <DSCKS><NBan><SerialNumber>{X(caSerial)}</SerialNumber><SigningTime>{signDate:yyyy-MM-ddTHH:mm:ssZ}</SigningTime><Issuer>{X(inv.Nnt?.CaOrg ?? "VinaTVAN CA")}</Issuer></NBan></DSCKS>\n");
        sb.Append("    </HDon>\n  </DLieu>\n</TDiep>");

        return SignXmlWithXAdesBes(sb.ToString(), caSerial, inv.Nnt?.Name, signDate);
    }

    public byte[] BuildInvoicePdfBytes(InvoiceRenderModel model, IReadOnlyDictionary<string, string>? labels = null)
    {
        var lbl = labels ?? InvoiceI18n.Defaults("vi");
        string L(string k) => lbl.TryGetValue(k, out var v) ? v : (InvoiceI18n.Defaults("vi").TryGetValue(k, out var d) ? d : k);
        var inv = model.Invoice;
        var seller = model.Seller;
        var noStr = string.IsNullOrWhiteSpace(inv.No) ? L("no_number") : inv.No;
        using var pdf = new PdfSharpWriter(
            L("title"),
            $"{L("form_no")}: {inv.FormNo ?? "1"} · {L("symbol")}: {inv.Symbol} · {L("inv_no")}: {noStr}",
            $"{L("lookup_code")}: {inv.InvoiceCode}\n{L("cqt_code")}: {inv.TctCode ?? L("not_issued")}",
            $"MiniTVAN · {L("footer")} {inv.Symbol}-{noStr} · {L("sign_serial")}: {inv.SerialNumberCa ?? "—"}",
            landscape: false);

        pdf.AddKpiRow(
        [
            (L("issue_date"), inv.IssuedDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture), $"{L("status")}: {inv.Status}"),
            (L("subtotal"), $"{model.TotalWithoutTax:N0} đ", $"{L("not_taxable")}: {model.ValGoodsNotTaxable:N0} | {L("zero_pct")}: {model.ValGoodsNotChargeTax:N0}"),
            (L("vat"), $"{model.TotalTax:N0} đ", $"5%: {model.ValVat5:N0} | 8%: {model.ValVat8:N0} | 10%: {model.ValVat10:N0}"),
            (L("total_payment"), $"{model.TotalPayment:N0} {inv.CurrencyCode}", L("standard"))
        ]);

        pdf.AddSectionHeading(L("sec_parties"));
        pdf.AddLabeledParagraph(L("seller"), $"{seller?.Name ?? "—"} ({L("tax_code")}: {seller?.Mst ?? "—"})");
        if (!string.IsNullOrWhiteSpace(seller?.Address))
            pdf.AddLabeledParagraph(L("seller_addr"), seller.Address);
        pdf.AddLabeledParagraph(L("buyer"), $"{inv.BuyerName} ({L("tax_code")}: {inv.BuyerMst ?? "—"})");
        if (!string.IsNullOrWhiteSpace(inv.BuyerAddress))
            pdf.AddLabeledParagraph(L("buyer_addr"), inv.BuyerAddress);
        pdf.AddLabeledParagraph(L("payment"), $"{inv.PaymentMethodCode} · {L("currency")}: {inv.CurrencyCode}");
        pdf.AddVerticalGap(4);

        pdf.AddSectionHeading(L("sec_items"));
        var detailRows = inv.Details.OrderBy(x => x.Idx).Select((d, i) => (IReadOnlyList<string>)new[]
        {
            (i + 1).ToString(CultureInfo.InvariantCulture),
            d.SpecName,
            d.UnitName ?? "—",
            d.Qty.ToString("0.##", CultureInfo.InvariantCulture),
            d.UnitPrice.ToString("N0", CultureInfo.InvariantCulture),
            d.ValInvoice.ToString("N0", CultureInfo.InvariantCulture),
            $"{d.VatRate:0}%",
            d.ValTax.ToString("N0", CultureInfo.InvariantCulture),
            d.ValAfterTax.ToString("N0", CultureInfo.InvariantCulture)
        }).ToList();

        pdf.AddTable(
            [L("col_no"), L("col_name"), L("col_unit"), L("col_qty"), L("col_price"), L("col_amount"), L("col_vat"), L("col_tax"), L("col_total")],
            [0.4, 2.5, 0.7, 0.6, 1.0, 1.1, 0.6, 1.0, 1.15],
            detailRows,
            rightAlign: [false, false, false, true, true, true, true, true, true],
            centerAlign: [true, false, true, false, false, false, false, false, false],
            emptyText: L("no_lines"));

        pdf.AddLabeledParagraph(L("in_words"), model.AmountInWords);
        pdf.AddLabeledParagraph(L("cert"), $"{inv.SerialNumberCa ?? "—"} · {L("signed_date")}: {(inv.SignedDate?.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture) ?? "—")}");
        pdf.AddVerticalGap(6);
        pdf.AddSignatureColumns(
            L("buyer_sig"), L("buyer_sig_hint"), inv.CustomerNntBuyerName ?? inv.BuyerName,
            L("seller_sig"), L("seller_sig_hint"), seller?.Name ?? L("issuer"));

        return pdf.Finish();
    }

    public async Task<(bool ok, string msg, DmsCheckCertResult? cert)> DmsCheckCertificateInfoAsync(string mst, string? orgId = null)
    {
        if (string.IsNullOrWhiteSpace(mst))
            return (false, $"{ErridNTVAN.Mst_NNT_CheckDB_NNTNotFound}: Cần MST để kiểm tra chứng thư số!", null);
        var m = mst.Trim();
        var nnt = await db.Nnts.FirstOrDefaultAsync(n => n.Mst == m);
        if (nnt == null)
            return (false, $"{ErridNTVAN.Mst_NNT_CheckDB_NNTNotFound}: Không tìm thấy MST {m}!", null);

        var cks = await db.NntCks.Where(c => c.NntId == nnt.Id && c.FlagActive == "1").OrderByDescending(c => c.Id).FirstOrDefaultAsync();
        var serial = cks?.CaNumber ?? nnt.CaNumber;
        if (string.IsNullOrWhiteSpace(serial))
            return (false, $"{ErridNTVAN.Mst_OrgCKS_CheckDB_OrganNotFound}: Không có thông tin chứng thư số (CANumber) cho MST này!", null);

        return (true, "Chứng thư số hợp lệ.", new DmsCheckCertResult
        {
            Mst = nnt.Mst,
            OrgId = orgId ?? nnt.OrgId.ToString(),
            SerialNumber = serial,
            Subject = cks?.Subject ?? $"CN={nnt.Name}, MST={nnt.Mst}",
            CaOrg = cks?.CaOrg ?? nnt.CaOrg ?? "VNPT-CA",
            ValidFrom = cks?.CaEffDTimeUtcStart ?? nnt.CaEffDTimeUtcStart,
            ValidTo = cks?.CaEffDTimeUtcEnd ?? nnt.CaEffDTimeUtcEnd
        });
    }

    public async Task<(bool ok, string msg, DmsCreateInvoiceSignResult? res)> DmsCreateInvoiceForSignAsync(
        int dmsInvoiceId, string? serialNumberCa = null, string? actor = null)
    {
        var dms = await db.DmsInvoices.Include(d => d.Nnt).FirstOrDefaultAsync(d => d.Id == dmsInvoiceId);
        if (dms == null) return (false, $"{ErridNTVAN.OS_Invoice_InvoiceTemp_CheckDB_InvoiceNotFound}: Không tìm thấy hóa đơn chờ DMS!", null);

        var nnt = dms.Nnt ?? await db.Nnts.FirstOrDefaultAsync(n => n.Mst == dms.TaxCode);
        if (nnt == null) return (false, $"{ErridNTVAN.Mst_NNT_CheckDB_NNTNotFound}: Không tìm thấy MST {dms.TaxCode}!", null);

        Invoice? inv = dms.IssuedInvoiceId.HasValue
            ? await db.Invoices.FirstOrDefaultAsync(i => i.Id == dms.IssuedInvoiceId.Value)
            : null;

        if (inv == null)
        {
            var nextNo = (await db.Invoices.Where(i => i.NntId == nnt.Id && i.Symbol == dms.InvoiceSeries).CountAsync()) + 1;
            inv = new Invoice
            {
                NntId = nnt.Id,
                InvoiceCode = dms.TransactionId,
                InvoiceType = "01GTKT",
                FormNo = dms.InvoiceTemplate,
                Symbol = dms.InvoiceSeries,
                No = string.IsNullOrWhiteSpace(dms.InvoiceNo) ? nextNo.ToString("D8") : dms.InvoiceNo,
                BuyerName = dms.BuyerUnitName ?? dms.BuyerName,
                CustomerNntBuyerName = dms.BuyerName,
                BuyerMst = dms.BuyerTaxCode,
                BuyerAddress = dms.BuyerAddress,
                CustomerNntEmail = dms.BuyerEmail,
                EmailSend = dms.BuyerEmail,
                Amount = dms.TotalAmountWithoutVat,
                VatRate = dms.VatRate,
                TotalValVatOverride = dms.TotalVatAmount,
                TotalValPmt = dms.TotalAmount > 0 ? dms.TotalAmount : dms.TotalAmountWithoutVat + dms.TotalVatAmount,
                IssuedDate = dms.InvoiceDate,
                Status = InvoiceStatus.Draft,
                SerialNumberCa = NullIfBlank(serialNumberCa) ?? nnt.CaNumber,
                CreateBy = string.IsNullOrWhiteSpace(actor) ? "dms-sign" : actor.Trim()
            };
            inv.Details.Add(new InvoiceDtl
            {
                Idx = 1, Stt = 1, InvoiceDtlType = InvoiceDtlTypes.Goods,
                SpecCode = dms.RefId, SpecName = $"Chứng từ DMS {dms.RefId}",
                UnitName = "Lô", Qty = 1, UnitPrice = dms.TotalAmountWithoutVat,
                ValInvoice = dms.TotalAmountWithoutVat, VatRateCode = $"VAT{(int)dms.VatRate}",
                VatRate = dms.VatRate, ValTax = dms.TotalVatAmount,
                ValAfterTax = inv.TotalValPmt
            });
            db.Invoices.Add(inv);
            await db.SaveChangesAsync();
            dms.IssuedInvoiceId = inv.Id;
            dms.InvoiceNo = inv.No;
            dms.Status = 1; // Đã duyệt/cấp số chờ ký
            dms.UpdatedAt = DateTime.UtcNow;
        }

        var maTDiep = $"TD200_{DateTime.UtcNow:yyyyMMddHHmmss}_{inv.Id}";
        var xml = $"<?xml version=\"1.0\" encoding=\"UTF-8\"?><TDiep><TTChung><PBan>2.1.0</PBan><MLTDiep>200</MLTDiep><MTDiep>{maTDiep}</MTDiep></TTChung><DLieu><HDon><DLHDon><TTChung><KHMSHDon>{inv.FormNo}</KHMSHDon><KHHDon>{inv.Symbol}</KHHDon><SHDon>{inv.No}</SHDon><TTKhac><TTin><TTruong>InvoiceCode</TTruong><DLieu>{inv.InvoiceCode}</DLieu></TTin></TTKhac></TTChung><NDHDon><NBan><MST>{nnt.Mst}</MST></NBan><NMua><DCTDTu>{inv.EmailSend}</DCTDTu></NMua></NDHDon></DLHDon></HDon></DLieu></TDiep>";
        var fileBase64 = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(xml));

        var log = new DmsSignLog
        {
            DmsInvoiceId = dms.Id,
            OsDmsRefNo = dms.RefId,
            InvoiceCode = dms.TransactionId,
            Mst = nnt.Mst,
            SerialNumberCa = NullIfBlank(serialNumberCa) ?? nnt.CaNumber,
            MaTDiep = maTDiep,
            FileBase64 = fileBase64,
            EmailSend = inv.EmailSend,
            SignStatus = "PROCESSING",
            CreateBy = string.IsNullOrWhiteSpace(actor) ? "dms-sign" : actor.Trim()
        };
        db.DmsSignLogs.Add(log);
        await db.SaveChangesAsync();

        return (true, $"Đã tạo hóa đơn {inv.Symbol}-{inv.No} và thông điệp {maTDiep} sẵn sàng ký số.", new DmsCreateInvoiceSignResult
        {
            DmsInvoiceId = dms.Id,
            InvoiceId = inv.Id,
            InvoiceCode = inv.InvoiceCode ?? dms.TransactionId,
            OsDmsRefNo = dms.RefId,
            InvoiceNo = inv.No,
            MaTDiep = maTDiep,
            FileBase64 = fileBase64,
            FileType = "0",
            FlagInvoice = "1"
        });
    }

    public async Task<(bool ok, string msg, DmsSignLog? log)> DmsSaveSignedDocumentAndSendMailAsync(DmsSaveSignedDocInput input, string? actor = null)
    {
        // Guard 60 ngày ký số (V22.Dev DMS_Invoice/Scripts.cshtml:428-436)
        if (input.SignedDate.HasValue)
        {
            var signDay = input.SignedDate.Value.Date;
            var today = DateTime.UtcNow.Date;
            if (signDay < today.AddDays(-60) || signDay > today.AddDays(1))
                return (false, $"{ErridNTVAN.Invoice_Invoice_Approved_InvalidSignedDate}: Ngày ký số không được lùi quá 60 ngày hoặc vượt quá ngày hiện tại!", null);
        }

        DmsInvoice? dms = null;
        if (input.DmsInvoiceId.HasValue && input.DmsInvoiceId.Value > 0)
            dms = await db.DmsInvoices.Include(d => d.Nnt).FirstOrDefaultAsync(d => d.Id == input.DmsInvoiceId.Value);
        else if (!string.IsNullOrWhiteSpace(input.InvoiceCode))
        {
            var ic = input.InvoiceCode.Trim();
            dms = await db.DmsInvoices.Include(d => d.Nnt).FirstOrDefaultAsync(d => d.TransactionId == ic);
        }
        else if (!string.IsNullOrWhiteSpace(input.OsDmsRefNo))
        {
            var rf = input.OsDmsRefNo.Trim();
            dms = await db.DmsInvoices.Include(d => d.Nnt).FirstOrDefaultAsync(d => d.RefId == rf);
        }

        if (dms == null) return (false, $"{ErridNTVAN.OS_Invoice_InvoiceTemp_CheckDB_InvoiceNotFound}: Không tìm thấy hóa đơn chờ DMS để hoàn tất ký!", null);

        if (!dms.IssuedInvoiceId.HasValue)
        {
            var (crOk, crMsg, _) = await DmsCreateInvoiceForSignAsync(dms.Id, input.SerialNumberCa, actor);
            if (!crOk) return (false, crMsg, null);
        }

        var inv = await db.Invoices.FirstOrDefaultAsync(i => i.Id == dms.IssuedInvoiceId);
        if (inv != null)
        {
            inv.SignedDate = input.SignedDate ?? DateTime.UtcNow;
            inv.SerialNumberCa = NullIfBlank(input.SerialNumberCa) ?? inv.SerialNumberCa ?? "54010102030405060708090A0B0C";
            if (!string.IsNullOrWhiteSpace(input.EmailSend))
            {
                inv.EmailSend = input.EmailSend.Trim();
                inv.SendEmailDTimeUtc = DateTime.UtcNow;
            }
            inv.Status = input.SendTct ? InvoiceStatus.Accepted : InvoiceStatus.Sent;
            inv.SentAt = DateTime.UtcNow;
            inv.TctCode ??= $"00{DateTime.UtcNow:yyMMdd}{inv.Id:D8}";
        }

        dms.Status = 3; // Đã phát hành
        dms.SignedDate = inv?.SignedDate ?? DateTime.UtcNow;
        dms.SerialNumberCa = inv?.SerialNumberCa;
        dms.DetailErr = null;
        dms.UpdatedAt = DateTime.UtcNow;

        var log = new DmsSignLog
        {
            DmsInvoiceId = dms.Id,
            OsDmsRefNo = dms.RefId,
            InvoiceCode = dms.TransactionId,
            Mst = dms.TaxCode,
            SerialNumberCa = dms.SerialNumberCa,
            FileBase64 = NullIfBlank(input.FileBase64),
            EmailSend = inv?.EmailSend ?? dms.BuyerEmail,
            SignStatus = "FINISH",
            MultiSignCode = "1",
            SignedDate = dms.SignedDate,
            CreateBy = string.IsNullOrWhiteSpace(actor) ? "dms-sign" : actor.Trim()
        };
        db.DmsSignLogs.Add(log);
        await db.SaveChangesAsync();
        return (true, $"Đã ký số và phát hành hóa đơn DMS {dms.RefId} (TctCode={inv?.TctCode}).", log);
    }

    public async Task<(bool ok, string msg, List<DmsSignLog> logs)> DmsUpdateMultiSignStatusAsync(
        List<DmsMultiSignItemInput> items, string? multiSignCode = null, string? actor = null)
    {
        if (items == null || items.Count == 0)
            return (false, $"{ErridNTVAN.OS_Invoice_InvoiceTemp_UpdMultiSignStatus_Input_OS_Invoice_InvoiceTemptblNotFound}: Danh sách cập nhật trạng thái ký trống!", new List<DmsSignLog>());

        var updatedLogs = new List<DmsSignLog>();
        foreach (var item in items)
        {
            DmsInvoice? dms = null;
            if (item.DmsInvoiceId.HasValue && item.DmsInvoiceId.Value > 0)
                dms = await db.DmsInvoices.FirstOrDefaultAsync(d => d.Id == item.DmsInvoiceId.Value);
            else if (!string.IsNullOrWhiteSpace(item.OsDmsRefNo))
                dms = await db.DmsInvoices.FirstOrDefaultAsync(d => d.RefId == item.OsDmsRefNo.Trim());
            else if (!string.IsNullOrWhiteSpace(item.InvoiceCode))
                dms = await db.DmsInvoices.FirstOrDefaultAsync(d => d.TransactionId == item.InvoiceCode.Trim());

            var st = string.IsNullOrWhiteSpace(item.SignStatus) ? "FINISH" : item.SignStatus.Trim().ToUpperInvariant();
            if (dms != null)
            {
                if (st == "FAILED" || multiSignCode == "0" || multiSignCode == "2")
                {
                    dms.Status = 2; // Lỗi
                    dms.DetailErr = NullIfBlank(item.DetailErr) ?? (multiSignCode == "2" ? "USB Token bị rút trong quá trình ký." : "Lỗi ký số DMS.");
                    // Rollback xóa hóa đơn nháp đã tạo khi MultiSignCode == "2" (V22.Dev DMS_Invoice/Scripts.cshtml:346-380)
                    if (multiSignCode == "2" && dms.IssuedInvoiceId.HasValue)
                    {
                        var draftInv = await db.Invoices.Include(i => i.Details).FirstOrDefaultAsync(i => i.Id == dms.IssuedInvoiceId.Value);
                        if (draftInv != null && draftInv.Status == InvoiceStatus.Draft)
                        {
                            db.InvoiceDtls.RemoveRange(draftInv.Details);
                            db.Invoices.Remove(draftInv);
                            dms.IssuedInvoiceId = null;
                            dms.InvoiceNo = null;
                        }
                    }
                }
                dms.UpdatedAt = DateTime.UtcNow;
            }

            var log = new DmsSignLog
            {
                DmsInvoiceId = dms?.Id,
                OsDmsRefNo = dms?.RefId ?? item.OsDmsRefNo ?? "",
                InvoiceCode = dms?.TransactionId ?? item.InvoiceCode ?? "",
                Mst = dms?.TaxCode,
                SignStatus = st,
                MultiSignCode = NullIfBlank(multiSignCode) ?? (st == "FINISH" ? "1" : "0"),
                DetailErr = NullIfBlank(item.DetailErr),
                CreateBy = string.IsNullOrWhiteSpace(actor) ? "dms-sign" : actor.Trim()
            };
            db.DmsSignLogs.Add(log);
            updatedLogs.Add(log);
        }
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật trạng thái ký hàng loạt cho {updatedLogs.Count} chứng từ DMS.", updatedLogs);
    }

    public Task<List<DmsSignLog>> DmsSignLogsAsync(string? osDmsRefNo = null, string? invoiceCode = null)
    {
        var query = db.DmsSignLogs.AsQueryable();
        if (!string.IsNullOrWhiteSpace(osDmsRefNo))
        {
            var r = osDmsRefNo.Trim();
            query = query.Where(l => l.OsDmsRefNo == r);
        }
        if (!string.IsNullOrWhiteSpace(invoiceCode))
        {
            var ic = invoiceCode.Trim();
            query = query.Where(l => l.InvoiceCode == ic);
        }
        return query.OrderByDescending(l => l.Id).AsNoTracking().ToListAsync();
    }

    // ===== Wave 7 Implementations (12 màn) =====

    // 12. LoadProvince (Mst_Province)
    public Task<List<MstProvince>> ProvincesAsync(string? q = null, bool activeOnly = true)
    {
        var query = db.MstProvinces.AsQueryable();
        if (activeOnly) query = query.Where(p => p.FlagActive == "1");
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{q.Trim()}%";
            query = query.Where(p => EF.Functions.Like(p.ProvinceCode, pat) || EF.Functions.Like(p.ProvinceName, pat));
        }
        return query.OrderBy(p => p.ProvinceCode).AsNoTracking().ToListAsync();
    }

    public Task<MstProvince?> GetProvinceAsync(int id)
        => db.MstProvinces.FirstOrDefaultAsync(p => p.Id == id);

    public async Task<(bool ok, string msg, MstProvince? item)> CreateProvinceAsync(MstProvince input, string? actor = null)
    {
        if (string.IsNullOrWhiteSpace(input.ProvinceCode))
            return (false, $"{ErridNTVAN.Mst_Province_Create_InvalidProvinceCode}: Mã tỉnh/thành phố không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.ProvinceName))
            return (false, $"{ErridNTVAN.Mst_Province_Create_InvalidProvinceName}: Tên tỉnh/thành phố không được trống!", null);
        var code = input.ProvinceCode.Trim();
        if (await db.MstProvinces.AnyAsync(p => p.ProvinceCode == code))
            return (false, $"{ErridNTVAN.Mst_Province_CheckDB_ProvinceExist}: Mã tỉnh {code} đã tồn tại!", null);

        var entity = new MstProvince
        {
            ProvinceCode = code,
            ProvinceName = input.ProvinceName.Trim(),
            FlagActive = string.IsNullOrWhiteSpace(input.FlagActive) ? "1" : input.FlagActive.Trim(),
            LogLuDTimeUtc = DateTime.UtcNow,
            LogLuBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim()
        };
        db.MstProvinces.Add(entity);
        await db.SaveChangesAsync();
        return (true, $"Đã tạo tỉnh/thành phố {entity.ProvinceCode} — {entity.ProvinceName}.", entity);
    }

    public async Task<(bool ok, string msg, MstProvince? item)> UpdateProvinceAsync(int id, MstProvinceUpdateInput input, string? actor = null)
    {
        var item = await db.MstProvinces.FirstOrDefaultAsync(p => p.Id == id);
        if (item == null)
            return (false, $"{ErridNTVAN.Mst_Province_CheckDB_ProvinceNotFound}: Không tìm thấy tỉnh/thành phố!", null);
        if (input.ProvinceName != null)
        {
            if (string.IsNullOrWhiteSpace(input.ProvinceName))
                return (false, $"{ErridNTVAN.Mst_Province_Create_InvalidProvinceName}: Tên tỉnh/thành phố không được trống!", null);
            item.ProvinceName = input.ProvinceName.Trim();
        }
        if (input.FlagActive != null) item.FlagActive = input.FlagActive.Trim();
        item.LogLuDTimeUtc = DateTime.UtcNow;
        item.LogLuBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim();
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật tỉnh/thành phố {item.ProvinceCode}.", item);
    }

    // 6. LoadDistrict (Mst_District) — Trả [] khi provinceCode rỗng
    public Task<List<MstDistrict>> DistrictsAsync(string? provinceCode, string? q = null, bool activeOnly = true)
    {
        if (string.IsNullOrWhiteSpace(provinceCode))
            return Task.FromResult(new List<MstDistrict>());

        var pc = provinceCode.Trim();
        var query = db.MstDistricts.Where(d => d.ProvinceCode == pc);
        if (activeOnly) query = query.Where(d => d.FlagActive == "1");
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{q.Trim()}%";
            query = query.Where(d => EF.Functions.Like(d.DistrictCode, pat) || EF.Functions.Like(d.DistrictName, pat));
        }
        return query.OrderBy(d => d.DistrictCode).AsNoTracking().ToListAsync();
    }

    public Task<MstDistrict?> GetDistrictAsync(int id)
        => db.MstDistricts.FirstOrDefaultAsync(d => d.Id == id);

    public async Task<(bool ok, string msg, MstDistrict? item)> CreateDistrictAsync(MstDistrict input, string? actor = null)
    {
        if (string.IsNullOrWhiteSpace(input.ProvinceCode))
            return (false, $"{ErridNTVAN.Mst_Province_CheckDB_ProvinceNotFound}: Mã tỉnh/thành phố cha không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.DistrictCode))
            return (false, $"{ErridNTVAN.Mst_District_Create_InvalidDistrictCode}: Mã quận/huyện không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.DistrictName))
            return (false, $"{ErridNTVAN.Mst_District_Create_InvalidDistrictName}: Tên quận/huyện không được trống!", null);

        var provinceCode = input.ProvinceCode.Trim();
        var provActive = await db.MstProvinces.AnyAsync(p => p.ProvinceCode == provinceCode && p.FlagActive == "1");
        if (!provActive)
            return (false, $"{ErridNTVAN.Mst_Province_CheckDB_ProvinceNotFound}: Tỉnh/thành phố {provinceCode} không tồn tại hoặc không hoạt động!", null);

        var code = input.DistrictCode.Trim();
        if (await db.MstDistricts.AnyAsync(d => d.DistrictCode == code))
            return (false, $"{ErridNTVAN.Mst_District_CheckDB_DistrictExist}: Mã quận/huyện {code} đã tồn tại!", null);

        var entity = new MstDistrict
        {
            DistrictCode = code,
            ProvinceCode = provinceCode,
            DistrictName = input.DistrictName.Trim(),
            FlagActive = string.IsNullOrWhiteSpace(input.FlagActive) ? "1" : input.FlagActive.Trim(),
            LogLuDTimeUtc = DateTime.UtcNow,
            LogLuBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim()
        };
        db.MstDistricts.Add(entity);
        await db.SaveChangesAsync();
        return (true, $"Đã tạo quận/huyện {entity.DistrictCode} — {entity.DistrictName}.", entity);
    }

    public async Task<(bool ok, string msg, MstDistrict? item)> UpdateDistrictAsync(int id, MstDistrictUpdateInput input, string? actor = null)
    {
        var item = await db.MstDistricts.FirstOrDefaultAsync(d => d.Id == id);
        if (item == null)
            return (false, $"{ErridNTVAN.Mst_District_CheckDB_DistrictNotFound}: Không tìm thấy quận/huyện!", null);
        if (input.ProvinceCode != null)
        {
            var pc = input.ProvinceCode.Trim();
            if (string.IsNullOrWhiteSpace(pc) || !await db.MstProvinces.AnyAsync(p => p.ProvinceCode == pc && p.FlagActive == "1"))
                return (false, $"{ErridNTVAN.Mst_Province_CheckDB_ProvinceNotFound}: Tỉnh/thành phố {pc} không tồn tại hoặc không hoạt động!", null);
            item.ProvinceCode = pc;
        }
        if (input.DistrictName != null)
        {
            if (string.IsNullOrWhiteSpace(input.DistrictName))
                return (false, $"{ErridNTVAN.Mst_District_Create_InvalidDistrictName}: Tên quận/huyện không được trống!", null);
            item.DistrictName = input.DistrictName.Trim();
        }
        if (input.FlagActive != null) item.FlagActive = input.FlagActive.Trim();
        item.LogLuDTimeUtc = DateTime.UtcNow;
        item.LogLuBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim();
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật quận/huyện {item.DistrictCode}.", item);
    }

    // 8. LoadInvoiceType (Mst_InvoiceType)
    public Task<List<MstInvoiceType>> InvoiceTypesAsync(string? ttType, bool activeOnly = true)
    {
        if (string.IsNullOrWhiteSpace(ttType))
            return Task.FromResult(new List<MstInvoiceType>());

        var tt = ttType.Trim().ToUpperInvariant();
        var query = db.MstInvoiceTypes.Where(t => t.TtType == tt);
        if (activeOnly) query = query.Where(t => t.FlagActive == "1");
        return query.OrderBy(t => t.InvoiceType).AsNoTracking().ToListAsync();
    }

    public Task<List<MstInvoiceType>> AllInvoiceTypesAsync(string? ttType = null, string? q = null)
    {
        var query = db.MstInvoiceTypes.AsQueryable();
        if (!string.IsNullOrWhiteSpace(ttType))
        {
            var tt = ttType.Trim().ToUpperInvariant();
            query = query.Where(t => t.TtType == tt);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{q.Trim()}%";
            query = query.Where(t => EF.Functions.Like(t.InvoiceType, pat) || EF.Functions.Like(t.InvoiceTypeName, pat));
        }
        return query.OrderBy(t => t.TtType).ThenBy(t => t.InvoiceType).AsNoTracking().ToListAsync();
    }

    public Task<MstInvoiceType?> GetInvoiceTypeAsync(int id)
        => db.MstInvoiceTypes.FirstOrDefaultAsync(t => t.Id == id);

    public async Task<(bool ok, string msg, MstInvoiceType? item)> CreateInvoiceTypeAsync(MstInvoiceType input, string? actor = null)
    {
        if (string.IsNullOrWhiteSpace(input.InvoiceType))
            return (false, $"{ErridNTVAN.Mst_InvoiceType_CheckDB_InvoiceTypeNotFound}: Mã loại hóa đơn (InvoiceType) không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.InvoiceTypeName))
            return (false, $"{ErridNTVAN.Mst_InvoiceType_CheckDB_InvoiceTypeNotFound}: Tên loại hóa đơn (InvoiceTypeName) không được trống!", null);

        var code = input.InvoiceType.Trim();
        if (await db.MstInvoiceTypes.AnyAsync(t => t.InvoiceType == code))
            return (false, $"{ErridNTVAN.Mst_InvoiceType_CheckDB_InvoiceTypeExist}: Loại hóa đơn {code} đã tồn tại!", null);

        var entity = new MstInvoiceType
        {
            InvoiceType = code,
            NetworkId = NullIfBlank(input.NetworkId) ?? "0101243150",
            InvoiceTypeName = input.InvoiceTypeName.Trim(),
            Remark = NullIfBlank(input.Remark),
            FlagActive = string.IsNullOrWhiteSpace(input.FlagActive) ? "1" : input.FlagActive.Trim(),
            TtType = string.IsNullOrWhiteSpace(input.TtType) ? "TT78" : input.TtType.Trim().ToUpperInvariant(),
            LogLuDTimeUtc = DateTime.UtcNow,
            LogLuBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim()
        };
        db.MstInvoiceTypes.Add(entity);
        await db.SaveChangesAsync();
        return (true, $"Đã tạo loại hóa đơn {entity.InvoiceType} — {entity.InvoiceTypeName}.", entity);
    }

    public async Task<(bool ok, string msg, MstInvoiceType? item)> UpdateInvoiceTypeAsync(int id, MstInvoiceTypeUpdateInput input, string? actor = null)
    {
        var item = await db.MstInvoiceTypes.FirstOrDefaultAsync(t => t.Id == id);
        if (item == null)
            return (false, $"{ErridNTVAN.Mst_InvoiceType_CheckDB_InvoiceTypeNotFound}: Không tìm thấy loại hóa đơn!", null);
        if (input.NetworkId != null) item.NetworkId = NullIfBlank(input.NetworkId);
        if (input.InvoiceTypeName != null) item.InvoiceTypeName = input.InvoiceTypeName.Trim();
        if (input.Remark != null) item.Remark = NullIfBlank(input.Remark);
        if (input.FlagActive != null) item.FlagActive = input.FlagActive.Trim();
        if (input.TtType != null) item.TtType = input.TtType.Trim().ToUpperInvariant();
        item.LogLuDTimeUtc = DateTime.UtcNow;
        item.LogLuBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim();
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật loại hóa đơn {item.InvoiceType}.", item);
    }

    // 9. LoadMauHD (Invoice_TempInvoice + Invoice_TempGroup)
    public async Task<List<TempInvoiceMauHdDto>> LoadMauHdAsync(string? invoiceType, string? tInvoiceCode = null, string? mst = null)
    {
        var query = db.TempInvoices.Where(t => t.FlagActive == "1");
        if (!string.IsNullOrWhiteSpace(invoiceType))
        {
            var it = invoiceType.Trim();
            query = query.Where(t => t.InvoiceType == it);
        }
        if (!string.IsNullOrWhiteSpace(tInvoiceCode))
        {
            var tc = tInvoiceCode.Trim();
            query = query.Where(t => t.TInvoiceCode == tc);
        }
        if (!string.IsNullOrWhiteSpace(mst))
        {
            var m = mst.Trim();
            query = query.Where(t => t.Mst == m || (t.Nnt != null && t.Nnt.Mst == m));
        }

        var list = await query.OrderBy(t => t.TInvoiceCode).AsNoTracking().ToListAsync();
        var groups = await db.InvoiceTempGroups.AsNoTracking().ToListAsync();
        var groupMap = groups.ToDictionary(g => g.InvoiceTGroupCode, StringComparer.OrdinalIgnoreCase);

        return list.Select(t =>
        {
            groupMap.TryGetValue(t.InvoiceTGroupCode, out var grp);
            return new TempInvoiceMauHdDto
            {
                Id = t.Id,
                TInvoiceCode = t.TInvoiceCode,
                TInvoiceName = t.TInvoiceName,
                InvoiceType = t.InvoiceType,
                FormNo = t.FormNo,
                Symbol = t.Symbol,
                InvoiceTGroupCode = t.InvoiceTGroupCode,
                EffDateStart = t.EffDateStart,
                VatType = grp?.VatType ?? "1VAT",
                SpecPrdType = grp?.SpecPrdType ?? "SPEC",
                Status = t.Status,
                QtyRemain = Math.Max(0, (t.EndInvoiceNo - t.StartInvoiceNo + 1) - t.QtyUsed)
            };
        }).ToList();
    }

    // 7. LoadInvoice (Invoice_TempInvoice/LoadInvoice.cshtml)
    public Task<List<Invoice>> LoadInvoicesByTempCodeAsync(string? tInvoiceCode, string? networkId = null)
    {
        var query = db.Invoices.Include(i => i.Nnt).AsQueryable();
        if (!string.IsNullOrWhiteSpace(tInvoiceCode))
        {
            var tc = tInvoiceCode.Trim();
            query = query.Where(i => i.TInvoiceCode == tc);
        }
        if (!string.IsNullOrWhiteSpace(networkId))
        {
            var nw = networkId.Trim();
            query = query.Where(i => i.Nnt != null && i.Nnt.Mst == nw);
        }
        return query.OrderByDescending(i => i.Id).Take(50).AsNoTracking().ToListAsync();
    }

    // 10. LoadProductID (Prd_ProductID)
    public Task<List<PrdProductId>> ProductIdsAsync(string? specCode = null, string? q = null, bool activeOnly = true)
    {
        var query = db.PrdProductIds.AsQueryable();
        if (activeOnly) query = query.Where(p => p.FlagActive == "1");
        if (!string.IsNullOrWhiteSpace(specCode))
        {
            var sc = specCode.Trim();
            query = query.Where(p => p.SpecCode == sc);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{q.Trim()}%";
            query = query.Where(p =>
                EF.Functions.Like(p.ProductId, pat) ||
                EF.Functions.Like(p.SpecCode, pat) ||
                (p.MsSpecName != null && EF.Functions.Like(p.MsSpecName, pat)) ||
                (p.CustomField1 != null && EF.Functions.Like(p.CustomField1, pat)));
        }
        return query.OrderBy(p => p.ProductId).AsNoTracking().ToListAsync();
    }

    public Task<PrdProductId?> GetProductIdAsync(int id)
        => db.PrdProductIds.FirstOrDefaultAsync(p => p.Id == id);

    public async Task<(bool ok, string msg, PrdProductId? item)> CreateProductIdAsync(PrdProductId input, string? actor = null)
    {
        if (string.IsNullOrWhiteSpace(input.ProductId))
            return (false, $"{ErridNTVAN.Prd_ProductID_Create_InvalidProductID}: Mã ProductID không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.SpecCode))
            return (false, $"{ErridNTVAN.Prd_ProductID_Create_InvalidProductID}: Mã SpecCode không được trống!", null);

        var pid = input.ProductId.Trim();
        if (await db.PrdProductIds.AnyAsync(p => p.ProductId == pid))
            return (false, $"{ErridNTVAN.Prd_ProductID_CheckDB_ProductIDExist}: Mã ProductID {pid} đã tồn tại!", null);

        var entity = new PrdProductId
        {
            ProductId = pid,
            NetworkProductIdCode = NullIfBlank(input.NetworkProductIdCode) ?? pid,
            SpecCode = input.SpecCode.Trim(),
            MsSpecName = NullIfBlank(input.MsSpecName),
            PrdCustomFieldCode = NullIfBlank(input.PrdCustomFieldCode),
            ProductionDate = input.ProductionDate,
            LotNo = NullIfBlank(input.LotNo),
            BuyDate = input.BuyDate,
            SecretNo = NullIfBlank(input.SecretNo),
            WarrantyStartDate = input.WarrantyStartDate,
            WarrantyExpiredDate = input.WarrantyExpiredDate,
            WarrantyDuration = input.WarrantyDuration,
            RefNo1 = NullIfBlank(input.RefNo1),
            RefBiz1 = NullIfBlank(input.RefBiz1),
            RefNo2 = NullIfBlank(input.RefNo2),
            RefBiz2 = NullIfBlank(input.RefBiz2),
            RefNo3 = NullIfBlank(input.RefNo3),
            RefBiz3 = NullIfBlank(input.RefBiz3),
            Buyer = NullIfBlank(input.Buyer),
            ProductIdStatus = string.IsNullOrWhiteSpace(input.ProductIdStatus) ? "ACTIVE" : input.ProductIdStatus.Trim(),
            CustomField1 = NullIfBlank(input.CustomField1),
            CustomField2 = NullIfBlank(input.CustomField2),
            CustomField3 = NullIfBlank(input.CustomField3),
            CustomField4 = NullIfBlank(input.CustomField4),
            CustomField5 = NullIfBlank(input.CustomField5),
            MspUnitCode = NullIfBlank(input.MspUnitCode),
            MspUnitName = NullIfBlank(input.MspUnitName),
            MsCustomField1 = NullIfBlank(input.MsCustomField1),
            FlagActive = string.IsNullOrWhiteSpace(input.FlagActive) ? "1" : input.FlagActive.Trim(),
            LogLuDTimeUtc = DateTime.UtcNow,
            LogLuBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim()
        };
        db.PrdProductIds.Add(entity);
        await db.SaveChangesAsync();
        return (true, $"Đã tạo ProductID {entity.ProductId}.", entity);
    }

    public async Task<(bool ok, string msg, PrdProductId? item)> UpdateProductIdAsync(int id, PrdProductIdUpdateInput input, string? actor = null)
    {
        var item = await db.PrdProductIds.FirstOrDefaultAsync(p => p.Id == id);
        if (item == null)
            return (false, $"{ErridNTVAN.Prd_ProductID_CheckDB_ProductIDNotFound}: Không tìm thấy ProductID!", null);

        if (input.NetworkProductIdCode != null) item.NetworkProductIdCode = NullIfBlank(input.NetworkProductIdCode);
        if (input.SpecCode != null) item.SpecCode = input.SpecCode.Trim();
        if (input.MsSpecName != null) item.MsSpecName = NullIfBlank(input.MsSpecName);
        if (input.PrdCustomFieldCode != null) item.PrdCustomFieldCode = NullIfBlank(input.PrdCustomFieldCode);
        if (input.ProductionDate.HasValue) item.ProductionDate = input.ProductionDate;
        if (input.LotNo != null) item.LotNo = NullIfBlank(input.LotNo);
        if (input.BuyDate.HasValue) item.BuyDate = input.BuyDate;
        if (input.SecretNo != null) item.SecretNo = NullIfBlank(input.SecretNo);
        if (input.WarrantyStartDate.HasValue) item.WarrantyStartDate = input.WarrantyStartDate;
        if (input.WarrantyExpiredDate.HasValue) item.WarrantyExpiredDate = input.WarrantyExpiredDate;
        if (input.WarrantyDuration.HasValue) item.WarrantyDuration = input.WarrantyDuration;
        if (input.RefNo1 != null) item.RefNo1 = NullIfBlank(input.RefNo1);
        if (input.RefBiz1 != null) item.RefBiz1 = NullIfBlank(input.RefBiz1);
        if (input.RefNo2 != null) item.RefNo2 = NullIfBlank(input.RefNo2);
        if (input.RefBiz2 != null) item.RefBiz2 = NullIfBlank(input.RefBiz2);
        if (input.RefNo3 != null) item.RefNo3 = NullIfBlank(input.RefNo3);
        if (input.RefBiz3 != null) item.RefBiz3 = NullIfBlank(input.RefBiz3);
        if (input.Buyer != null) item.Buyer = NullIfBlank(input.Buyer);
        if (input.ProductIdStatus != null) item.ProductIdStatus = input.ProductIdStatus.Trim();
        if (input.CustomField1 != null) item.CustomField1 = NullIfBlank(input.CustomField1);
        if (input.CustomField2 != null) item.CustomField2 = NullIfBlank(input.CustomField2);
        if (input.CustomField3 != null) item.CustomField3 = NullIfBlank(input.CustomField3);
        if (input.CustomField4 != null) item.CustomField4 = NullIfBlank(input.CustomField4);
        if (input.CustomField5 != null) item.CustomField5 = NullIfBlank(input.CustomField5);
        if (input.MspUnitCode != null) item.MspUnitCode = NullIfBlank(input.MspUnitCode);
        if (input.MspUnitName != null) item.MspUnitName = NullIfBlank(input.MspUnitName);
        if (input.MsCustomField1 != null) item.MsCustomField1 = NullIfBlank(input.MsCustomField1);
        if (input.FlagActive != null) item.FlagActive = input.FlagActive.Trim();
        item.LogLuDTimeUtc = DateTime.UtcNow;
        item.LogLuBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim();
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật ProductID {item.ProductId}.", item);
    }

    // 1. Invoice_Invoice/1VAT.cshtml
    public async Task<(bool ok, string msg, Invoice? inv)> Create1VatInvoiceAsync(Create1VatInvoiceInput input, string? actor = null)
    {
        Nnt? nnt = input.NntId.HasValue && input.NntId.Value > 0
            ? await db.Nnts.FirstOrDefaultAsync(n => n.Id == input.NntId.Value)
            : (!string.IsNullOrWhiteSpace(input.Mst) ? await db.Nnts.FirstOrDefaultAsync(n => n.Mst == input.Mst.Trim()) : null)
              ?? await db.Nnts.FirstOrDefaultAsync();
        if (nnt == null)
            return (false, $"{ErridNTVAN.Invoice_Invoice_SaveX_Invalid_MstNNT_NotFound}: Không tìm thấy đơn vị bán (Mst_NNT)!", null);
        if (string.IsNullOrWhiteSpace(input.BuyerName))
            return (false, $"{ErridNTVAN.Invoice_Invoice_SaveX_Invalid_MstCustomerNNT_NotFound}: Tên người mua không được trống!", null);
        if (input.Details == null || input.Details.Count == 0)
            return (false, $"{ErridNTVAN.Invoice_Invoice_SaveX_Input_InvoiceDtlTblNotFound}: Hóa đơn 1VAT phải có ít nhất 1 dòng hàng hóa!", null);

        if (input.FlagCktm && (string.IsNullOrWhiteSpace(input.DeclareNo) || string.IsNullOrWhiteSpace(input.DeclareDate)))
            return (false, $"{ErridNTVAN.Invoice_Invoice_SaveX_InvalidFlagCKTM}: Hóa đơn CKTM bắt buộc nhập DeclareNo & DeclareDate!", null);

        var vatCode = string.IsNullOrWhiteSpace(input.VatRateCode) ? "VAT10" : input.VatRateCode.Trim().ToUpperInvariant();
        var vatRate = DeriveVatRateFromCode(vatCode, 10m);

        // Ép đồng bộ 1 thuế suất duy nhất cho toàn bộ dòng hàng hóa (mẫu 1VAT)
        var unifiedDetails = input.Details.Select(d => new InvoiceDtl
        {
            InvoiceDtlType = string.IsNullOrWhiteSpace(d.InvoiceDtlType) ? InvoiceDtlTypes.Goods : d.InvoiceDtlType,
            ProductId = d.ProductId,
            ProductName = d.ProductName,
            InventoryCode = d.InventoryCode,
            SpecCode = d.SpecCode,
            SpecName = d.SpecName,
            UnitCode = d.UnitCode,
            UnitName = d.UnitName,
            Qty = d.Qty > 0 ? d.Qty : 1m,
            UnitPrice = d.UnitPrice,
            DiscountRate = d.DiscountRate,
            ValDiscount = d.ValDiscount,
            ValInvoice = d.ValInvoice,
            VatRateCode = vatCode,
            VatRate = vatRate,
            ValTax = d.ValTax,
            InvoiceDcf1 = d.InvoiceDcf1,
            InvoiceDcf2 = d.InvoiceDcf2,
            InvoiceDcf3 = d.InvoiceDcf3,
            InvoiceDcf4 = d.InvoiceDcf4,
            InvoiceDcf5 = d.InvoiceDcf5,
            Remark = d.Remark
        }).ToList();

        var tpl = !string.IsNullOrWhiteSpace(input.TInvoiceCode)
            ? await db.TempInvoices.FirstOrDefaultAsync(t => t.TInvoiceCode == input.TInvoiceCode.Trim())
            : null;

        var inv = new Invoice
        {
            NntId = nnt.Id,
            InvoiceCode = $"1VAT{DateTime.UtcNow:yyyyMMddHHmmss}{Random.Shared.Next(100, 999)}",
            InvoiceType = tpl?.InvoiceType ?? "01GTKT",
            TInvoiceCode = NullIfBlank(input.TInvoiceCode) ?? tpl?.TInvoiceCode,
            InvoiceTGroupCode = "MAU1VAT",
            FormNo = NullIfBlank(input.FormNo) ?? tpl?.FormNo ?? "1",
            Symbol = NullIfBlank(input.Symbol) ?? tpl?.Symbol ?? $"1C{DateTime.Today:yy}TAA",
            No = "",
            SourceInvoiceCode = SourceInvoiceCodes.Root,
            InvoiceAdjType = InvoiceAdjTypes.Normal,
            FlagCktm = input.FlagCktm ? "1" : "0",
            FlagGiamTru20 = input.FlagGiamTru20,
            DeclareNo = NullIfBlank(input.DeclareNo),
            DeclareDate = NullIfBlank(input.DeclareDate),
            CustomerNntCode = NullIfBlank(input.CustomerNntCode),
            BuyerName = input.BuyerName.Trim(),
            CustomerNntBuyerName = NullIfBlank(input.CustomerNntBuyerName) ?? input.BuyerName.Trim(),
            BuyerMst = NullIfBlank(input.BuyerMst),
            BuyerAddress = NullIfBlank(input.BuyerAddress),
            CustomerNntEmail = NullIfBlank(input.CustomerNntEmail),
            EmailSend = NullIfBlank(input.CustomerNntEmail),
            CustomerNntPhone = NullIfBlank(input.CustomerNntPhone),
            CustomerNntAccNo = NullIfBlank(input.CustomerNntAccNo),
            CustomerNntBankName = NullIfBlank(input.CustomerNntBankName),
            PaymentMethodCode = string.IsNullOrWhiteSpace(input.PaymentMethodCode) ? "TMCK" : input.PaymentMethodCode.Trim(),
            CurrencyCode = string.IsNullOrWhiteSpace(input.CurrencyCode) ? "VND" : input.CurrencyCode.Trim().ToUpperInvariant(),
            CurrencyRate = input.CurrencyRate <= 0 ? 1m : input.CurrencyRate,
            VatRate = vatRate,
            IssuedDate = DateTime.Today,
            Status = InvoiceStatus.Draft,
            Remark = NullIfBlank(input.Remark),
            CreateBy = string.IsNullOrWhiteSpace(actor) ? "1vat" : actor.Trim()
        };

        var (okCalc, errCalc, clean) = ApplyDetailsAndTotals(inv, unifiedDetails, input.FlagCktm);
        if (!okCalc) return (false, errCalc, null);

        inv.Details = clean;
        inv.AmountInWords = BuildAmountInWords(inv.TotalValPmt);

        if (input.IssueImmediately)
        {
            var nextNo = (await db.Invoices.Where(i => i.NntId == nnt.Id && i.Symbol == inv.Symbol).CountAsync()) + 1;
            inv.No = nextNo.ToString("D8");
            inv.SignedDate = DateTime.UtcNow;
            inv.SerialNumberCa = nnt.CaNumber ?? "54010102030405060708090A0B0C";
            inv.Status = nnt.RegStatus == RegStatus.Registered ? InvoiceStatus.Accepted : InvoiceStatus.Sent;
            inv.SentAt = DateTime.UtcNow;
            if (inv.Status == InvoiceStatus.Accepted)
                inv.TctCode = $"00{DateTime.UtcNow:yyMMdd}{Random.Shared.Next(10000000, 99999999)}";
        }

        db.Invoices.Add(inv);
        await db.SaveChangesAsync();
        return (true, $"Đã tạo hóa đơn 1VAT {inv.InvoiceCode} ({inv.Symbol}-{inv.No}, tổng {inv.TotalValPmt:N0} đ).", inv);
    }

    // 2. Register/CreateOld.cshtml
    public async Task<(bool ok, string msg, NetworkRegistration? reg)> CreateOldRegistrationAsync(
        Nnt nntInput, NetworkRegistration regInput, string? password, string? confirmPassword, string? actor = null)
    {
        if (string.IsNullOrWhiteSpace(regInput.PackageIds) && string.IsNullOrWhiteSpace(nntInput.PackageCode))
            return (false, $"{ErridNTVAN.OS_Inos_Package_Get}: Vui lòng chọn ít nhất 1 gói dịch vụ (PackageIds)!", null);
        if (string.IsNullOrWhiteSpace(nntInput.DlCode))
            return (false, $"{ErridNTVAN.Mst_NNT_Create_InvalidMST}: Mã đại lý (DLCode) không được trống!", null);

        var (mstOk, mstErr) = ValidateMstChecksum(nntInput.Mst);
        if (!mstOk)
            return (false, $"{ErridNTVAN.Mst_NNT_Create_InvalidMST}: {mstErr}", null);
        var mst = nntInput.Mst.Trim();
        if (await db.Nnts.AnyAsync(n => n.Mst == mst))
            return (false, $"{ErridNTVAN.Mst_NNT_CheckDB_NNTExist}: MST {mst} đã tồn tại trên hệ thống!", null);

        if (string.IsNullOrWhiteSpace(nntInput.Name))
            return (false, $"{ErridNTVAN.Mst_NNT_Create_InvalidNNTFullName}: Tên doanh nghiệp không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.ShortName))
            return (false, $"{ErridNTVAN.Mst_NNT_Create_InvalidNNTFullName}: Tên viết tắt không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.Address))
            return (false, $"{ErridNTVAN.Mst_NNT_Create_InvalidNNTAddress}: Địa chỉ doanh nghiệp không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.PresentBy))
            return (false, $"{ErridNTVAN.Mst_NNT_Create_InvalidPresentBy}: Người đại diện pháp luật không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.NntPosition))
            return (false, $"{ErridNTVAN.Mst_NNT_Create_InvalidNNTPosition}: Chức vụ không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.ProvinceCode))
            return (false, $"{ErridNTVAN.Mst_Province_CheckDB_ProvinceNotFound}: Tỉnh/Thành phố không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.DistrictCode))
            return (false, $"{ErridNTVAN.Mst_District_CheckDB_DistrictNotFound}: Quận/Huyện/Xã không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.GovTaxId))
            return (false, $"{ErridNTVAN.Mst_GovTaxID_CheckDB_GovTaxIDNotFound}: CQT quản lý không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.ContactName))
            return (false, $"{ErridNTVAN.Mst_NNT_Create_InvalidContactName}: Người liên hệ không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.ContactPhone))
            return (false, $"{ErridNTVAN.Mst_NNT_Create_InvalidContactPhone}: Điện thoại liên hệ không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.Email) || !_emailRegex.IsMatch(nntInput.Email.Trim()))
            return (false, $"{ErridNTVAN.Mst_NNT_Create_InvalidContactEmail}: Email liên hệ không hợp lệ!", null);

        if (!regInput.IsAgreedTerms)
            return (false, $"{ErridNTVAN.Inos_AccountService_Register}: Vui lòng đồng ý điều khoản sử dụng dịch vụ (IsAgreedTerms)!", null);

        if (!string.IsNullOrWhiteSpace(password))
        {
            if (password.Length < 6)
                return (false, $"{ErridNTVAN.Inos_AccountService_Register}: Mật khẩu tài khoản phải có ít nhất 6 ký tự!", null);
            if (!string.Equals(password, confirmPassword, StringComparison.Ordinal))
                return (false, $"{ErridNTVAN.Inos_AccountService_Register}: Mật khẩu nhập lại không khớp!", null);
        }

        // Tính tổng tiền server-side từ danh mục ServicePackages (anti-tamper)
        var pkgCodes = (regInput.PackageIds ?? nntInput.PackageCode ?? "").Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var pkgs = await db.ServicePackages.AsNoTracking().Where(p => pkgCodes.Contains(p.PackageCode) && p.IsActive).ToListAsync();
        if (pkgs.Count == 0)
            return (false, $"{ErridNTVAN.OS_Inos_Package_Get}: Mã gói dịch vụ không tồn tại hoặc đã ngưng hoạt động!", null);
        int qty = regInput.QtyLicense > 0 ? regInput.QtyLicense : (nntInput.QtyLicense > 0 ? nntInput.QtyLicense : 1);
        decimal unitTotal = pkgs.Sum(p => p.UnitPrice);
        decimal serverTotal = unitTotal * qty;
        decimal discount = Math.Clamp(regInput.DiscountAmount, 0m, serverTotal);
        decimal actualTotal = Math.Max(0m, serverTotal - discount);

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var nnt = new Nnt
            {
                Mst = mst,
                Name = nntInput.Name.Trim(),
                ShortName = nntInput.ShortName.Trim(),
                Address = nntInput.Address.Trim(),
                Email = nntInput.Email.Trim(),
                PresentBy = nntInput.PresentBy.Trim(),
                NntPosition = nntInput.NntPosition.Trim(),
                BusinessRegNo = NullIfBlank(nntInput.BusinessRegNo),
                PresentIdNo = NullIfBlank(nntInput.PresentIdNo),
                PresentIdType = NullIfBlank(nntInput.PresentIdType),
                ProvinceCode = nntInput.ProvinceCode.Trim(),
                DistrictCode = nntInput.DistrictCode.Trim(),
                GovTaxId = nntInput.GovTaxId.Trim(),
                NntMobile = NullIfBlank(nntInput.NntMobile),
                NntPhone = NullIfBlank(nntInput.NntPhone),
                NntFax = NullIfBlank(nntInput.NntFax),
                Website = NullIfBlank(nntInput.Website),
                BizType = NullIfBlank(nntInput.BizType),
                BizFieldCode = NullIfBlank(nntInput.BizFieldCode),
                BizSizeCode = NullIfBlank(nntInput.BizSizeCode),
                ContactName = nntInput.ContactName.Trim(),
                ContactPhone = nntInput.ContactPhone.Trim(),
                DlCode = nntInput.DlCode.Trim(),
                PackageCode = pkgCodes.FirstOrDefault(),
                NntType = NullIfBlank(nntInput.NntType) ?? "DN",
                QtyLicense = qty,
                RegStatus = RegStatus.Pending,
                RegisterStatus = NntRegisterStatuses.Pending,
                FlagActive = "1",
                LogLuDTimeUtc = DateTime.UtcNow,
                LogLuBy = string.IsNullOrWhiteSpace(actor) ? "register" : actor.Trim()
            };
            db.Nnts.Add(nnt);
            await db.SaveChangesAsync();

            var org = new Org
            {
                Name = nnt.Name,
                ShortName = nnt.ShortName,
                ApiKey = "tvan_" + Guid.NewGuid().ToString("N")[..16]
            };
            db.Orgs.Add(org);
            await db.SaveChangesAsync();

            var reg = new NetworkRegistration
            {
                NntId = nnt.Id,
                CreatedOrgId = org.Id,
                Mst = mst,
                OrgName = nnt.Name,
                ShortName = nnt.ShortName,
                DlCode = nnt.DlCode,
                SolutionCode = "HDDT",
                RegistrationType = "CREATE_OLD",
                PackageIds = string.Join(";", pkgCodes),
                QtyLicense = qty,
                DiscountCode = NullIfBlank(regInput.DiscountCode),
                DiscountAmount = discount,
                TotalAmount = serverTotal,
                TotalAmountActual = actualTotal,
                PaymentCode = string.IsNullOrWhiteSpace(regInput.PaymentCode) ? $"OLD{DateTime.UtcNow:yyyyMMddHHmmss}{Random.Shared.Next(10, 99)}" : regInput.PaymentCode.Trim(),
                OrderStatus = string.IsNullOrWhiteSpace(regInput.OrderStatus) ? "PENDING" : regInput.OrderStatus.Trim().ToUpperInvariant(),
                UserCode = NullIfBlank(regInput.UserCode) ?? nnt.Email,
                UserFullName = NullIfBlank(regInput.UserFullName) ?? nnt.ContactName,
                VerCode = NullIfBlank(regInput.VerCode),
                IsUseCode = regInput.IsUseCode,
                PaymentMethod = string.IsNullOrWhiteSpace(regInput.PaymentMethod) ? "VNPAY" : regInput.PaymentMethod.Trim().ToUpperInvariant(),
                ContractStartDate = regInput.ContractStartDate,
                ContractEndDate = regInput.ContractEndDate,
                AgencyTaxCode = NullIfBlank(regInput.AgencyTaxCode),
                PartnerCode = NullIfBlank(regInput.PartnerCode),
                IsAgreedTerms = regInput.IsAgreedTerms,
                Remark = NullIfBlank(regInput.Remark)
            };
            db.NetworkRegistrations.Add(reg);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            reg.Nnt = nnt;
            return (true, $"Đã tạo hồ sơ đăng ký (CreateOld) cho MST {mst} — Mã thanh toán {reg.PaymentCode}.", reg);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            return (false, $"{ErridNTVAN.Inos_AccountService_Register}: Không thể lưu hồ sơ đăng ký ({ex.GetBaseException().Message}).", null);
        }
    }

    // 4. Register/FormInfoSimple.cshtml
    public async Task<(bool ok, string msg, Nnt? nnt)> SaveFormInfoSimpleAsync(int? nntId, FormInfoSimpleInput input, string? actor = null)
    {
        if (string.IsNullOrWhiteSpace(input.Mst))
            return (false, $"{ErridNTVAN.Mst_NNT_Create_InvalidMST}: Mã số thuế (MST) không được trống!", null);
        var (mstOk, mstErr) = ValidateMstChecksum(input.Mst);
        if (!mstOk)
            return (false, $"{ErridNTVAN.Mst_NNT_Create_InvalidMST}: {mstErr}", null);
        if (string.IsNullOrWhiteSpace(input.NntFullName))
            return (false, $"{ErridNTVAN.Mst_NNT_Create_InvalidNNTFullName}: Tên doanh nghiệp không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.NntAddress))
            return (false, $"{ErridNTVAN.Mst_NNT_Create_InvalidNNTAddress}: Địa chỉ doanh nghiệp không được trống!", null);
        if (!string.IsNullOrWhiteSpace(input.ContactEmail) && !_emailRegex.IsMatch(input.ContactEmail.Trim()))
            return (false, $"{ErridNTVAN.Mst_NNT_Create_InvalidContactEmail}: Email liên hệ không hợp lệ!", null);

        var mst = input.Mst.Trim();
        Nnt? nnt = nntId.HasValue && nntId.Value > 0
            ? await db.Nnts.FirstOrDefaultAsync(n => n.Id == nntId.Value)
            : await db.Nnts.FirstOrDefaultAsync(n => n.Mst == mst);

        if (nnt == null)
        {
            nnt = new Nnt
            {
                Mst = mst,
                Name = input.NntFullName.Trim(),
                ShortName = NullIfBlank(input.ShortName),
                Address = input.NntAddress.Trim(),
                ProvinceCode = NullIfBlank(input.ProvinceCode),
                DistrictCode = NullIfBlank(input.DistrictCode),
                GovTaxId = NullIfBlank(input.GovTaxId),
                ContactName = NullIfBlank(input.ContactName),
                ContactPhone = NullIfBlank(input.ContactPhone),
                Email = NullIfBlank(input.ContactEmail),
                DlCode = NullIfBlank(input.DlCode) ?? "VINATVAN",
                RegStatus = RegStatus.Pending,
                RegisterStatus = NntRegisterStatuses.Pending,
                FlagActive = "1",
                LogLuDTimeUtc = DateTime.UtcNow,
                LogLuBy = string.IsNullOrWhiteSpace(actor) ? "register" : actor.Trim()
            };
            db.Nnts.Add(nnt);
            await db.SaveChangesAsync();
            return (true, $"Đã tạo thông tin rút gọn FormInfoSimple cho MST {nnt.Mst}.", nnt);
        }

        // Partial update chống wipe cột ngoài FormInfoSimple (giữ nguyên PresentBy, CaNumber, AccNo...)
        nnt.Name = input.NntFullName.Trim();
        if (input.ShortName != null) nnt.ShortName = NullIfBlank(input.ShortName);
        nnt.Address = input.NntAddress.Trim();
        if (input.ProvinceCode != null) nnt.ProvinceCode = NullIfBlank(input.ProvinceCode);
        if (input.DistrictCode != null) nnt.DistrictCode = NullIfBlank(input.DistrictCode);
        if (input.GovTaxId != null) nnt.GovTaxId = NullIfBlank(input.GovTaxId);
        if (input.ContactName != null) nnt.ContactName = NullIfBlank(input.ContactName);
        if (input.ContactPhone != null) nnt.ContactPhone = NullIfBlank(input.ContactPhone);
        if (input.ContactEmail != null) nnt.Email = NullIfBlank(input.ContactEmail);
        if (input.DlCode != null) nnt.DlCode = NullIfBlank(input.DlCode);
        nnt.LogLuDTimeUtc = DateTime.UtcNow;
        nnt.LogLuBy = string.IsNullOrWhiteSpace(actor) ? "register" : actor.Trim();
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật FormInfoSimple cho MST {nnt.Mst}.", nnt);
    }

    // 5. Register/GenerateQRCode.cshtml — Sinh ảnh QR SVG base64 chuẩn 2D matrix (không phụ thuộc System.Drawing)
    public string GenerateQrSvgDataUri(string payload)
    {
        if (string.IsNullOrWhiteSpace(payload)) return "";
        var text = payload.Trim();
        var bytes = System.Text.Encoding.UTF8.GetBytes(text);
        int size = 25;
        var grid = new bool[size, size];
        var reserved = new bool[size, size];

        void PlaceFinder(int r0, int c0)
        {
            for (int r = -1; r <= 7; r++)
            {
                for (int c = -1; c <= 7; c++)
                {
                    int rr = r0 + r, cc = c0 + c;
                    if (rr < 0 || rr >= size || cc < 0 || cc >= size) continue;
                    reserved[rr, cc] = true;
                    bool on = r >= 0 && r <= 6 && c >= 0 && c <= 6 &&
                              (r == 0 || r == 6 || c == 0 || c == 6 || (r >= 2 && r <= 4 && c >= 2 && c <= 4));
                    grid[rr, cc] = on;
                }
            }
        }
        PlaceFinder(0, 0);
        PlaceFinder(0, size - 7);
        PlaceFinder(size - 7, 0);

        for (int i = 8; i < size - 8; i++)
        {
            reserved[6, i] = true; grid[6, i] = i % 2 == 0;
            reserved[i, 6] = true; grid[i, 6] = i % 2 == 0;
        }
        // Alignment pattern tại (16,16)
        for (int r = -2; r <= 2; r++)
            for (int c = -2; c <= 2; c++)
            {
                reserved[16 + r, 16 + c] = true;
                grid[16 + r, 16 + c] = Math.Max(Math.Abs(r), Math.Abs(c)) != 1;
            }

        var hash = System.Security.Cryptography.SHA256.HashData(bytes);
        var stream = new List<bool>();
        foreach (var b in bytes)
            for (int bit = 7; bit >= 0; bit--) stream.Add(((b >> bit) & 1) == 1);
        foreach (var b in hash)
            for (int bit = 7; bit >= 0; bit--) stream.Add(((b >> bit) & 1) == 1);

        int idx = 0;
        for (int r = 0; r < size; r++)
        {
            for (int c = 0; c < size; c++)
            {
                if (reserved[r, c]) continue;
                bool bit = stream[idx % stream.Count];
                bool mask = ((r + c) % 2) == 0;
                grid[r, c] = bit ^ mask;
                idx++;
            }
        }

        int quiet = 2;
        int dim = size + quiet * 2;
        var sb = new System.Text.StringBuilder();
        sb.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {dim} {dim}\" shape-rendering=\"crispEdges\">");
        sb.Append($"<rect width=\"{dim}\" height=\"{dim}\" fill=\"#ffffff\"/>");
        for (int r = 0; r < size; r++)
            for (int c = 0; c < size; c++)
                if (grid[r, c])
                    sb.Append($"<rect x=\"{c + quiet}\" y=\"{r + quiet}\" width=\"1\" height=\"1\" fill=\"#000000\"/>");
        sb.Append("</svg>");
        return "data:image/svg+xml;base64," + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(sb.ToString()));
    }

    // 3. Dashboard/DashboardLicense.cshtml
    public async Task<DashboardLicenseReport> GetDashboardLicenseAsync(string? mst = null, string? networkId = null, string? parentId = null)
    {
        var licQuery = db.InvoiceLicenses.Include(l => l.Nnt).Where(l => l.FlagActive == "1");
        if (!string.IsNullOrWhiteSpace(mst))
        {
            var m = mst.Trim();
            licQuery = licQuery.Where(l => l.Mst == m);
        }
        if (!string.IsNullOrWhiteSpace(networkId))
        {
            var nw = networkId.Trim();
            licQuery = licQuery.Where(l => l.NetworkId == nw);
        }
        if (!string.IsNullOrWhiteSpace(parentId))
        {
            var pid = parentId.Trim();
            licQuery = licQuery.Where(l => l.ParentId == pid);
        }

        var licenses = await licQuery.OrderBy(l => l.Id).AsNoTracking().ToListAsync();
        var invQuery = db.Invoices.Include(i => i.Nnt).AsQueryable();
        if (!string.IsNullOrWhiteSpace(mst))
        {
            var m = mst.Trim();
            invQuery = invQuery.Where(i => i.Nnt != null && i.Nnt.Mst == m);
        }
        var invs = await invQuery.AsNoTracking().ToListAsync();
        var today = DateTime.Today;
        int qStartMonth = ((today.Month - 1) / 3) * 3 + 1;
        var quarterStart = new DateTime(today.Year, qStartMonth, 1);
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var yearStart = new DateTime(today.Year, 1, 1);

        var issuedInvs = invs.Where(i => i.Status == InvoiceStatus.Accepted || i.Status == InvoiceStatus.Sent).ToList();
        var dayInvs = issuedInvs.Where(i => i.IssuedDate.Date == today).ToList();
        var monthInvs = issuedInvs.Where(i => i.IssuedDate.Date >= monthStart && i.IssuedDate.Date <= today).ToList();
        var quarterInvs = issuedInvs.Where(i => i.IssuedDate.Date >= quarterStart && i.IssuedDate.Date <= today).ToList();
        var yearInvs = issuedInvs.Where(i => i.IssuedDate.Date >= yearStart && i.IssuedDate.Date <= today).ToList();

        int purchased = licenses.Sum(l => l.TotalQty);
        int issued = licenses.Sum(l => l.TotalQtyIssued);
        int used = licenses.Sum(l => l.TotalQtyUsed);
        int cancel = licenses.Sum(l => l.TotalQtyCancel);

        return new DashboardLicenseReport
        {
            Licenses = licenses,
            TotalPurchased = purchased,
            TotalIssued = issued,
            TotalUnissued = Math.Max(0, purchased - issued),
            TotalUsed = used,
            TotalCancel = cancel,
            TotalRemain = Math.Max(0, issued - used - cancel),
            DayRevenue = dayInvs.Sum(i => i.Total),
            DayCount = dayInvs.Count,
            MonthRevenue = monthInvs.Sum(i => i.Total),
            MonthCount = monthInvs.Count,
            QuarterRevenue = quarterInvs.Sum(i => i.Total),
            QuarterCount = quarterInvs.Count,
            YearRevenue = yearInvs.Sum(i => i.Total),
            YearCount = yearInvs.Count,
            TodayCreatedCount = invs.Count(i => i.CreatedAt.Date == DateTime.UtcNow.Date),
            PendingSignCount = invs.Count(i => i.Status == InvoiceStatus.Draft)
        };
    }

    public async Task<(bool ok, string msg, InvoiceLicense? lic)> IncreaseLicenseQtyAsync(string mst, int addQty, string? actor = null)
    {
        if (string.IsNullOrWhiteSpace(mst))
            return (false, $"{ErridNTVAN.Invoice_license_CheckDB_licenseNotFound}: Cần MST để tăng hạn mức hóa đơn!", null);
        if (addQty <= 0)
            return (false, $"{ErridNTVAN.Invoice_license_IncreaseQtyX_InvalidQty}: Số lượng bổ sung phải > 0!", null);

        var m = mst.Trim();
        var lic = await db.InvoiceLicenses.FirstOrDefaultAsync(l => l.Mst == m);
        if (lic == null)
        {
            var nnt = await db.Nnts.FirstOrDefaultAsync(n => n.Mst == m);
            if (nnt == null)
                return (false, $"{ErridNTVAN.Mst_NNT_CheckDB_NNTNotFound}: Không tìm thấy MST {m}!", null);
            lic = new InvoiceLicense
            {
                NntId = nnt.Id,
                Mst = m,
                NetworkId = m,
                ParentId = nnt.MstParent,
                TotalQty = addQty,
                TotalQtyIssued = 0,
                QtyRemain = 0,
                FlagActive = "1",
                LogLuDTimeUtc = DateTime.UtcNow,
                LogLuBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim()
            };
            db.InvoiceLicenses.Add(lic);
        }
        else
        {
            lic.TotalQty += addQty;
            lic.QtyRemain = Math.Max(0, lic.TotalQtyIssued - lic.TotalQtyUsed - lic.TotalQtyCancel);
            lic.LogLuDTimeUtc = DateTime.UtcNow;
            lic.LogLuBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim();
        }
        await db.SaveChangesAsync();
        return (true, $"Đã bổ sung {addQty} hóa đơn cho MST {m} (còn lại {lic.QtyRemain}).", lic);
    }

    // 11. License/LoadProductOfPromotion.cshtml
    public Task<List<PrmPromotion>> PromotionsAsync(string? prmCode = null, string? prmMainType = null, string? prmPrdType = null, bool activeOnly = true)
    {
        var query = db.PrmPromotions.Include(p => p.Items).Include(p => p.Specs).AsQueryable();
        if (activeOnly) query = query.Where(p => p.FlagActive == "1");
        if (!string.IsNullOrWhiteSpace(prmCode))
        {
            var pc = prmCode.Trim();
            query = query.Where(p => p.PrmCode == pc || p.PrmCodeSys == pc);
        }
        if (!string.IsNullOrWhiteSpace(prmMainType))
        {
            var mt = prmMainType.Trim().ToUpperInvariant();
            query = query.Where(p => p.PrmMainType == mt);
        }
        if (!string.IsNullOrWhiteSpace(prmPrdType))
        {
            var pt = prmPrdType.Trim().ToUpperInvariant();
            query = query.Where(p => p.PrmPrdType == pt);
        }
        return query.OrderBy(p => p.PrmCodeSys).AsNoTracking().ToListAsync();
    }

    public Task<PrmPromotion?> GetPromotionAsync(int id)
        => db.PrmPromotions.Include(p => p.Items).Include(p => p.Specs).FirstOrDefaultAsync(p => p.Id == id);

    public async Task<(bool ok, string msg, PrmPromotion? prm)> CreatePromotionAsync(PrmPromotion input)
    {
        if (string.IsNullOrWhiteSpace(input.PrmName))
            return (false, $"{ErridNTVAN.OS_Inos_Package_Get}: Tên chương trình khuyến mại không được trống!", null);

        var codeSys = string.IsNullOrWhiteSpace(input.PrmCodeSys)
            ? $"PRM_{DateTime.UtcNow:yyyyMMddHHmmss}"
            : input.PrmCodeSys.Trim().ToUpperInvariant();
        if (await db.PrmPromotions.AnyAsync(p => p.PrmCodeSys == codeSys))
            return (false, $"{ErridNTVAN.OS_Inos_Package_Get}: Mã hệ thống CTKM {codeSys} đã tồn tại!", null);

        var entity = new PrmPromotion
        {
            PrmCodeSys = codeSys,
            NetworkId = NullIfBlank(input.NetworkId) ?? "0101243150",
            PrmCode = string.IsNullOrWhiteSpace(input.PrmCode) ? codeSys : input.PrmCode.Trim().ToUpperInvariant(),
            PrmMainType = string.IsNullOrWhiteSpace(input.PrmMainType) ? "PRODUCT" : input.PrmMainType.Trim().ToUpperInvariant(),
            PrmPrdType = string.IsNullOrWhiteSpace(input.PrmPrdType) ? "PRODUCTUPDCBYQTY" : input.PrmPrdType.Trim().ToUpperInvariant(),
            PrmName = input.PrmName.Trim(),
            BudgetVal = input.BudgetVal,
            EffDTimeStart = input.EffDTimeStart,
            EffDTimeEnd = input.EffDTimeEnd,
            FlagParallel = string.IsNullOrWhiteSpace(input.FlagParallel) ? "1" : input.FlagParallel.Trim(),
            FlagMulti = string.IsNullOrWhiteSpace(input.FlagMulti) ? "0" : input.FlagMulti.Trim(),
            FlagAllOrg = string.IsNullOrWhiteSpace(input.FlagAllOrg) ? "1" : input.FlagAllOrg.Trim(),
            PrmStatus = string.IsNullOrWhiteSpace(input.PrmStatus) ? "APPROVE" : input.PrmStatus.Trim().ToUpperInvariant(),
            FlagShow = string.IsNullOrWhiteSpace(input.FlagShow) ? "1" : input.FlagShow.Trim(),
            MprmptPrmPrmTypeName = NullIfBlank(input.MprmptPrmPrmTypeName),
            Remark = NullIfBlank(input.Remark),
            FlagActive = string.IsNullOrWhiteSpace(input.FlagActive) ? "1" : input.FlagActive.Trim(),
            CreateBy = NullIfBlank(input.CreateBy) ?? "admin",
            LogLuDTimeUtc = input.LogLuDTimeUtc ?? DateTime.UtcNow,
            LogLuBy = NullIfBlank(input.LogLuBy) ?? NullIfBlank(input.CreateBy) ?? "admin"
        };
        foreach (var it in input.Items)
        {
            if (it.UpDc == null && it.UpRateDc == null && it.ValOrdDc == null && it.ValOrdRateDc == null && it.Qty <= 0)
                continue;
            it.PrmCodeSys = codeSys;
            entity.Items.Add(it);
        }
        foreach (var sp in input.Specs)
        {
            if (string.IsNullOrWhiteSpace(sp.RefCode)) continue;
            sp.PrmCodeSys = codeSys;
            entity.Specs.Add(sp);
        }
        db.PrmPromotions.Add(entity);
        await db.SaveChangesAsync();
        return (true, $"Đã tạo chương trình khuyến mại {entity.PrmCode} — {entity.PrmName}.", entity);
    }

    public async Task<(bool ok, string msg, PrmPromotion? prm)> UpdatePromotionAsync(int id, PrmPromotionUpdateInput input)
    {
        var p = await db.PrmPromotions.Include(x => x.Items).Include(x => x.Specs).FirstOrDefaultAsync(x => x.Id == id);
        if (p == null)
            return (false, $"{ErridNTVAN.OS_Inos_Package_Get}: Không tìm thấy chương trình khuyến mại!", null);
        if (input.PrmCode != null) p.PrmCode = input.PrmCode.Trim().ToUpperInvariant();
        if (input.PrmMainType != null) p.PrmMainType = input.PrmMainType.Trim().ToUpperInvariant();
        if (input.PrmPrdType != null) p.PrmPrdType = input.PrmPrdType.Trim().ToUpperInvariant();
        if (input.PrmName != null) p.PrmName = input.PrmName.Trim();
        if (input.BudgetVal.HasValue) p.BudgetVal = input.BudgetVal.Value;
        if (input.FlagParallel != null) p.FlagParallel = input.FlagParallel.Trim();
        if (input.FlagMulti != null) p.FlagMulti = input.FlagMulti.Trim();
        if (input.PrmStatus != null) p.PrmStatus = input.PrmStatus.Trim().ToUpperInvariant();
        if (input.FlagShow != null) p.FlagShow = input.FlagShow.Trim();
        if (input.MprmptPrmPrmTypeName != null) p.MprmptPrmPrmTypeName = NullIfBlank(input.MprmptPrmPrmTypeName);
        if (input.Remark != null) p.Remark = NullIfBlank(input.Remark);
        if (input.FlagActive != null) p.FlagActive = input.FlagActive.Trim();
        p.LogLuDTimeUtc = DateTime.UtcNow;
        p.LogLuBy = "admin";
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật CTKM {p.PrmCode}.", p);
    }

    public async Task<(bool ok, string msg, PromotionApplyResult? res)> ApplyPromotionAsync(PromotionApplyInput input)
    {
        if (string.IsNullOrWhiteSpace(input.PrmCodeSys))
            return (false, $"{ErridNTVAN.OS_Inos_Package_Get}: Cần mã chương trình khuyến mại (PRMCodeSys)!", null);
        var code = input.PrmCodeSys.Trim();
        var prm = await db.PrmPromotions.Include(p => p.Items).Include(p => p.Specs)
            .FirstOrDefaultAsync(p => p.PrmCodeSys == code && p.FlagActive == "1");
        if (prm == null)
            return (false, $"{ErridNTVAN.OS_Inos_Package_Get}: Không tìm thấy CTKM {code} đang hoạt động!", null);

        decimal qty = input.Qty > 0 ? input.Qty : 1m;
        decimal mult = prm.FlagMulti == "1" ? qty : 1m;
        decimal discount = 0m;
        decimal bonusQty = 0m;
        var item = prm.Items.OrderBy(i => i.Idx).FirstOrDefault();

        if (item != null)
        {
            if (prm.PrmPrdType == "VOUCHER")
            {
                if (!string.IsNullOrWhiteSpace(input.VoucherCode))
                {
                    var match = prm.Specs.FirstOrDefault(s => s.RefCode == input.VoucherCode.Trim() || s.URefCode == input.VoucherCode.Trim());
                    if (match == null)
                        return (false, $"{ErridNTVAN.OS_Inos_Package_Get}: Mã voucher '{input.VoucherCode}' không thuộc CTKM {prm.PrmCode}!", null);
                }
                discount = (item.ValOrdDc ?? 0m) * mult;
            }
            else if (prm.PrmPrdType == "PRODUCT")
            {
                bonusQty = item.Qty * mult;
            }
            else
            {
                if (item.UpDc.HasValue && item.UpDc.Value > 0)
                    discount = item.UpDc.Value * mult;
                else if (item.UpRateDc.HasValue && item.UpRateDc.Value > 0)
                {
                    var pctDc = Math.Round(input.OrderAmount * item.UpRateDc.Value / 100m, 2);
                    discount = item.UpDcMax.HasValue && item.UpDcMax.Value > 0 ? Math.Min(pctDc, item.UpDcMax.Value) : pctDc;
                }
                else if (item.ValOrdDc.HasValue && item.ValOrdDc.Value > 0)
                    discount = item.ValOrdDc.Value;
            }
        }

        discount = Math.Min(discount, Math.Max(0m, input.OrderAmount));
        var finalAmt = Math.Max(0m, input.OrderAmount - discount);
        return (true, $"Đã áp dụng CTKM {prm.PrmCode} (giảm {discount:N0} đ).", new PromotionApplyResult
        {
            PrmCodeSys = prm.PrmCodeSys,
            PrmName = prm.PrmName,
            PrmPrdType = prm.PrmPrdType,
            OrderAmount = input.OrderAmount,
            DiscountAmount = discount,
            FinalAmount = finalAmt,
            BonusQty = bonusQty,
            VoucherApplied = NullIfBlank(input.VoucherCode)
        });
    }
}
