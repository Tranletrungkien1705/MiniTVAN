using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace MiniTVAN.Models;

public interface IOrgOwned { Guid OrgId { get; set; } }

public enum RegStatus { None = 0, Pending = 1, Registered = 2, Rejected = 3 }
// Vòng đời hóa đơn khi truyền tới cơ quan thuế
public enum InvoiceStatus { Draft = 0, Sent = 1, Accepted = 2, Rejected = 3, Cancelled = 4 }
public enum MsgType { RegisterNnt = 0, SendInvoice = 1, CancelInvoice = 2 }
public enum MsgDir { Out = 0, In = 1 }   // Out = gửi tới TCT, In = TCT phản hồi

public static class SourceInvoiceCodes
{
    public const string Root = "INVOICEROOT";
    public const string Adjust = "INVOICEADJ";
    public const string Replace = "INVOICEREPLACE";
    public static readonly HashSet<string> All = new(StringComparer.OrdinalIgnoreCase) { Root, Adjust, Replace };
}

public static class InvoiceAdjTypes
{
    public const string Normal = "NORMAL";
    public const string Increase = "ADJ_INCREASE";
    public const string Decrease = "ADJ_DECREASE";
    public const string AdjIncrease = "ADJINCREASE";
    public const string AdjDecrease = "ADJDESCREASE";
    public const string Info = "ADJ_INFO";

    public static bool IsIncreaseOrDecrease(string? t)
    {
        if (string.IsNullOrWhiteSpace(t)) return false;
        var u = t.Trim().ToUpperInvariant();
        return u is Increase or Decrease or AdjIncrease or AdjDecrease;
    }
}

public static class InvoiceDtlTypes
{
    public const string Goods = "GOODS";
    public const string Fees = "FEES";
    public const string Phi = "PHI";
    public const string Discount = "DISCOUNT";
    public const string Notes = "NOTES";
    public const string Promotion = "PROMOTION";
    public const string Vehicle = "VEHICLE";
    public const string Transport = "TRANSPORT";
    public const string DigitalTransport = "DIGITALTRANSPORT";
    public static readonly HashSet<string> All = new(StringComparer.OrdinalIgnoreCase)
    {
        Goods, Fees, Phi, Discount, Notes, Promotion, Vehicle, Transport, DigitalTransport
    };
}

public static class NntRegisterStatuses
{
    public const string Pending = "PENDING";
    public const string Approve = "APPROVE";
    public const string Cancel = "CANCEL";
    public static readonly HashSet<string> All = new(StringComparer.OrdinalIgnoreCase) { Pending, Approve, Cancel };
}

public class Org
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string? ShortName { get; set; }           // Tên viết tắt (OS_Inos_Org.ShortName — CreateNetwork.cshtml)
    public string ApiKey { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// Người nộp thuế (bên bán / đơn vị thành viên — bảng nguồn Mst_NNT, Const.Main.cs:781-831)
// Port 1:1 UpdateidnAdmin.cshtml & CreateNetwork.cshtml
public class Nnt : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string Mst { get; set; } = "";            // MST — Mã số thuế
    public string Name { get; set; } = "";           // NNTFullName — Tên doanh nghiệp
    public string? ShortName { get; set; }           // ShortName — Tên viết tắt đơn vị (CreateNetwork.cshtml)
    public string? Address { get; set; }             // NNTAddress — Địa chỉ người nộp thuế
    public string? Email { get; set; }               // ContactEmail — Email liên hệ
    public RegStatus RegStatus { get; set; } = RegStatus.None;
    public DateTime? RegisteredAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow; // CreatedDate / CreateDTimeUTC

    // Các cột nghiệp vụ Mst_NNT (UpdateidnAdmin.cshtml + CreateNetwork.cshtml + Const.Main.cs:781-831)
    public string? MstParent { get; set; }           // MSTParent — Trực thuộc đơn vị
    public string? BusinessRegNo { get; set; }       // BusinessRegNo — Giấy phép KD
    public string? PresentBy { get; set; }           // PresentBy — Người đại diện pháp luật
    public string? NntPosition { get; set; }         // NNTPosition — Chức vụ
    public string? PresentIdNo { get; set; }         // PresentIDNo — Số giấy tờ
    public string? PresentIdType { get; set; }       // PresentIDType — Loại giấy tờ (CCCD/CMND/HOCHIEU)
    public DateTime? DateOfBirth { get; set; }       // DateOfBirth — Ngày sinh người đại diện (WAS_Mst_NNT_Update_New20250527, Master.cs:26100)
    public string? Gender { get; set; }              // Gender — Giới tính ("1" = Nam, "0" = Nữ, Master.cs:26113-26135)
    public string? ProvinceCode { get; set; }        // ProvinceCode — Mã tỉnh/thành phố
    public string? DistrictCode { get; set; }        // DistrictCode — Mã xã/phường/quận/huyện
    public string? GovTaxId { get; set; }            // GovTaxID — Cơ quan thuế quản lý
    public string? NntMobile { get; set; }           // NNTMobile — ĐT Di động
    public string? NntPhone { get; set; }            // NNTPhone — ĐT Cố định
    public string? NntFax { get; set; }              // NNTFax — Fax
    public string? RegisterStatus { get; set; }      // RegisterStatus — Trạng thái ĐK (PENDING/APPROVE/CANCEL)
    public string? TctStatus { get; set; }           // TCTStatus — Trạng thái TCT
    public string? Remark { get; set; }              // Remark — Ghi chú
    public string? AccNo { get; set; }               // AccNo — Số tài khoản ngân hàng
    public string? AccHolder { get; set; }           // AccHolder — Chủ tài khoản
    public string? BankName { get; set; }            // BankName — Tại ngân hàng
    public string? CaNumber { get; set; }            // CANumber — Chứng thư số
    public string? CaOrg { get; set; }               // CAOrg — Tổ chức cấp CTS
    public string? CaEffDTimeUtcStart { get; set; }  // CAEffDTimeUTCStart — Thời hạn bắt đầu hiệu lực CTS
    public string? CaEffDTimeUtcEnd { get; set; }    // CAEffDTimeUTCEnd — Thời gian hết hiệu lực CTS
    public string? ContactName { get; set; }         // ContactName — Người liên hệ
    public string? ContactPhone { get; set; }        // ContactPhone — Điện thoại người liên hệ
    public string? Website { get; set; }             // Website — Website
    public string? BizType { get; set; }             // BizType — Loại hình tổ chức
    public string? BizFieldCode { get; set; }        // BizFieldCode — Lĩnh vực hoạt động
    public string? BizSizeCode { get; set; }         // BizSizeCode — Quy mô tổ chức
    public string? DlCode { get; set; }              // DLCode — Mã đại lý
    public string? PackageCode { get; set; }         // PackageCode — Mã gói dịch vụ
    public string? NntType { get; set; }             // NNTType — Loại NNT
    public int QtyLicense { get; set; } = 1;         // QtyLicense — Số lượng license (CreateNetwork.cshtml)
    public string FlagActive { get; set; } = "1";    // FlagActive — Cờ hoạt động ("1"/"0")
    public DateTime? LogLuDTimeUtc { get; set; }     // LogLUDTimeUTC — Thời điểm cập nhật cuối
    public string? LogLuBy { get; set; }             // LogLUBy — Người cập nhật cuối

    // Bổ sung cho Mst_NNT/Update.cshtml (Wave 3)
    public string? TradeName { get; set; }           // TradeName — Tên giao dịch
    public string? WardCode { get; set; }            // WardCode — Mã phường/xã
    public string? ChiefAccountant { get; set; }     // ChiefAccountant — Kế toán trưởng
    public string? CertificateNo { get; set; }       // CertificateNo — Số giấy chứng nhận ĐKKD
    public DateTime? IssueDate { get; set; }         // IssueDate — Ngày cấp giấy chứng nhận ĐKKD
    public string? IssueBy { get; set; }             // IssueBy — Nơi cấp giấy chứng nhận ĐKKD
    public string? MstTctnOut { get; set; }          // MSTTCTN_Out — MST tổ chức truyền nhận HĐ đầu ra
    public string? MstTctnIn { get; set; }           // MSTTCTN_In — MST tổ chức truyền nhận HĐ đầu vào
}

// Chữ ký số tổ chức — bảng nguồn Mst_OrgCKS (Mst_NNT/Update.cshtml:621-702)
public class NntCks : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int NntId { get; set; }
    public Nnt? Nnt { get; set; }
    public string CaNumber { get; set; } = "";        // CANumber — Số seri chứng thư số
    public string? CaOrg { get; set; }               // CAOrg — Tổ chức cấp CTS
    public string? Subject { get; set; }             // Subject — Chủ thể chứng thư số
    public string? CaEffDTimeUtcStart { get; set; }  // CAEffDTimeUTCStart — Thời gian bắt đầu
    public string? CaEffDTimeUtcEnd { get; set; }    // CAEffDTimeUTCEnd — Thời gian kết thúc
    public string? CtsPath { get; set; }             // CTSPath — Đường dẫn file chứng thư số (.pfx)
    public string? CtsPwd { get; set; }              // CTSPwd — Mật khẩu file CTS
    public string FlagActive { get; set; } = "1";    // FlagActive — Trạng thái ("1" = Active, "0" = Inactive)
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

// Hồ sơ đăng ký mạng lưới & đăng ký sử dụng dịch vụ HĐĐT (port 1:1 CreateNetwork.cshtml & Create.cshtml — Mst_NNT + OS_Inos_Org + Inos_LicOrder)
public class NetworkRegistration : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int NntId { get; set; }                   // Liên kết tới Mst_NNT đã tạo
    public Nnt? Nnt { get; set; }
    public Guid? CreatedOrgId { get; set; }          // OS_Inos_Org.Id đã tạo (nếu tạo Org mới)
    public Guid? ParentOrgId { get; set; }           // ID tổ chức cha khi đăng ký không tạo Org mới (CreateNetworkNoCreateOrg.cshtml)
    public string? InosNetworkCode { get; set; }     // Mã mạng lưới InosNetwork (CreateNetworkNoCreateOrg.cshtml)
    public string? PackageType { get; set; }         // Loại gói dịch vụ (HDDT/CA/MASTER)
    public bool IsAgreedTerms { get; set; } = true;  // Cờ đồng ý điều khoản sử dụng dịch vụ
    public string Mst { get; set; } = "";            // MST đơn vị đăng ký
    public string OrgName { get; set; } = "";        // OS_Inos_Org.Name (NNTFullName)
    public string? ShortName { get; set; }           // OS_Inos_Org.ShortName
    public string? DlCode { get; set; }              // Mã đại lý (mặc định "VINATVAN")
    public string SolutionCode { get; set; } = "HDDT"; // Solution đăng ký (chỉ HDDT)
    public string RegistrationType { get; set; } = "NETWORK"; // NETWORK / CREATE / CREATE_MASTER / NETWORK_NO_ORG
    public string? PackageIds { get; set; }          // Danh sách mã gói đã chọn (ngăn cách ';')
    public int QtyLicense { get; set; } = 1;         // Số lượng license
    public string? DiscountCode { get; set; }        // Mã giảm giá (Inos_LicOrder.DiscountCode)
    public decimal DiscountAmount { get; set; }      // Giá trị giảm giá (TotalGiamGia)
    public decimal TotalAmount { get; set; }         // Tổng tiền trước giảm (TotalAmount)
    public decimal TotalAmountActual { get; set; }   // Tổng tiền thanh toán thực tế (TotalCost / TotalAmountActual)
    public string PaymentCode { get; set; } = "";    // Mã thanh toán đơn hàng (Inos_LicOrder.PaymentCode)
    public string OrderStatus { get; set; } = "PENDING"; // Trạng thái đơn hàng (PENDING/PAID/LATER/CANCELLED)
    public string? UserCode { get; set; }            // Tên đăng nhập khởi tạo (OS_Inos_User.Email)
    public string? UserFullName { get; set; }        // Họ tên người dùng khởi tạo
    public string? VerCode { get; set; }             // Mã xác thực email đăng ký (VerCode)
    public bool IsUseCode { get; set; } = true;      // Có mã cơ quan thuế / Không có mã
    public string? PaymentMethod { get; set; }       // Hình thức thanh toán (VNPAY/BANK/LATER)
    public DateTime? ContractStartDate { get; set; } // Ngày bắt đầu gói dịch vụ
    public DateTime? ContractEndDate { get; set; }   // Ngày kết thúc gói dịch vụ
    public string? AgencyTaxCode { get; set; }       // MST đại lý / Nhà phân phối
    public string? PartnerCode { get; set; }         // Mã đối tác
    public string? Remark { get; set; }              // Ghi chú đơn hàng
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// Hóa đơn điện tử — bảng nguồn Invoice_Invoice (Const.Main.cs:507-582)
// Mở rộng port 1:1 Create_HD_SS.cshtml & CreateCKTM_HD_SS.cshtml
public class Invoice : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int NntId { get; set; }
    public Nnt? Nnt { get; set; }
    public string Symbol { get; set; } = "";         // Sign — Ký hiệu (VD 1C26TAA)
    public string No { get; set; } = "";             // InvoiceNo — Số hóa đơn
    public string BuyerName { get; set; } = "";      // CustomerNNTName — Tên khách hàng / đơn vị mua
    public string? BuyerMst { get; set; }            // CustomerMST — Mã số thuế người mua
    public string? BuyerAddress { get; set; }        // CustomerNNTAddress — Địa chỉ người mua
    public decimal Amount { get; set; }              // TotalValInvoice — Tổng tiền hàng
    public decimal VatRate { get; set; } = 10;       // Thuế suất mặc định (%)
    public DateTime IssuedDate { get; set; } = DateTime.Today; // InvoiceDateUTC — Ngày hóa đơn
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;
    public string? TctCode { get; set; }             // Mã CQT cấp (mã tra cứu) — GLOBAL unique khi Accepted
    public string? RejectReason { get; set; }
    public DateTime? SentAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow; // CreateDTimeUTC

    // Các cột nghiệp vụ Invoice_Invoice (Create_HD_SS, CreateCKTM_HD_SS, CreateCKTM, UpdateCKTM, CopyAndCreateCKTM, CopyAndCreate)
    public string? InvoiceCode { get; set; }         // InvoiceCode — Số tra cứu HĐ nội bộ
    public string? InvoiceType { get; set; }         // iti_InvoiceType — Loại hóa đơn (01GTKT, 02GTTT...)
    public string? InvoiceType2 { get; set; }        // InvoiceType2 — Phân loại hóa đơn 2 (Const.Main.cs:554)
    public string? TInvoiceCode { get; set; }        // TInvoiceCode — Mẫu hiển thị hóa đơn
    public string? InvoiceTGroupCode { get; set; }   // iti_InvoiceTGroupCode / tgroup — Mã nhóm mẫu HĐ (MAU1VAT/MAUNVAT)
    public string? FormNo { get; set; }              // FormNo — Ký hiệu mẫu số (VD 1, 01GTKT0/001)
    public string SourceInvoiceCode { get; set; } = SourceInvoiceCodes.Root; // INVOICEROOT / INVOICEADJ / INVOICEREPLACE
    public string InvoiceAdjType { get; set; } = InvoiceAdjTypes.Normal;     // Loại điều chỉnh (NORMAL/ADJINCREASE/ADJDESCREASE/ADJ_INCREASE/ADJ_DECREASE/ADJ_INFO)
    public string? ExternalRef { get; set; }         // Số chứng từ của hệ ngoài (docRef): mỗi người bán chỉ một hóa đơn cho một số
    public string? RefNo { get; set; }               // RefNo — Số tra cứu HĐ gốc
    public string? InvoiceNoRoot { get; set; }       // InvoiceNoRoot — Số hóa đơn gốc
    public string? DeleteReason { get; set; }        // DeleteReason — Diễn giải / Lý do điều chỉnh, thay thế
    public string FlagReplaced { get; set; } = "0";  // FlagReplaced — Cờ HĐ gốc đã bị thay thế ("1"/"0")
    public string FlagAdjusted { get; set; } = "0";  // FlagAdjusted — Cờ HĐ gốc đã bị điều chỉnh ("1"/"0")
    public string FlagCktm { get; set; } = "0";      // FlagCKTM — Cờ HĐ chiết khấu thương mại ("1" = CKTM, "0" = thường)
    public string FlagConfirm { get; set; } = "0";   // FlagConfirm — Cờ validate thông tin hàng hóa
    public bool FlagGiamTru20 { get; set; }          // Cờ giảm trừ 20% thuế GTGT (chk-giamtru)
    public decimal TotalGiamTru20 { get; set; }      // TotalGiamTru20 — Tiền giảm trừ 20% (HDBH_TotalGiamTru)
    public string? DeclareNo { get; set; }           // DeclareNo — Số bảng kê (bắt buộc khi FlagCKTM = "1")
    public string? DeclareDate { get; set; }         // DeclareDate — Ngày bảng kê (bắt buộc khi FlagCKTM = "1")
    public string? CustomerNntCode { get; set; }     // CustomerNNTCode — Mã khách hàng
    public string? CustomerNntBuyerName { get; set; } // CustomerNNTBuyerName — Họ và tên người mua hàng (ContactName)
    public string? CustomerNntPhone { get; set; }    // CustomerNNTPhone — Số điện thoại khách hàng
    public string? CustomerNntEmail { get; set; }    // CustomerNNTEmail — Email khách hàng
    public string? EmailSend { get; set; }           // EmailSend — Danh sách email gửi hóa đơn
    public string? CustomerNntAccNo { get; set; }    // CustomerNNTAccNo — Số tài khoản khách hàng
    public string? CustomerNntBankName { get; set; } // CustomerNNTBankName — Tên ngân hàng khách hàng
    public string? GovIdType { get; set; }           // GovIDType — Loại giấy tờ người mua
    public string? GovId { get; set; }               // GovID — Số giấy tờ người mua
    public string PaymentMethodCode { get; set; } = "TMCK"; // PaymentMethodCode — Hình thức TT (TM/CK/TMCK)
    public string CurrencyCode { get; set; } = "VND"; // CurrencyCode — Loại tiền
    public decimal CurrencyRate { get; set; } = 1m;  // CurrencyRate — Tỷ giá (ép 1 khi VND)
    public decimal TotalValFees { get; set; }        // TotalValFees — Tổng tiền phí
    public decimal TotalValDiscount { get; set; }    // TotalValDiscount — Tổng tiền chiết khấu
    public decimal? TotalValVatOverride { get; set; } // TotalValVAT — Tổng thuế tính từ chi tiết (nullable: giữ đúng 0m cho VAT0/KCT/KKKNT)
    public decimal TotalValPmt { get; set; }         // TotalValPmt — Tổng tiền thanh toán
    public decimal ValGoodsNotDeclareTax { get; set; } // ValGoodsNotDeclareTax — Tiền hàng KKKNT
    public decimal ValGoodsNotTaxable { get; set; }  // ValGoodsNotTaxable — Tiền hàng không chịu thuế
    public decimal ValGoodsNotChargeTax { get; set; } // ValGoodsNotChargeTax — Tiền hàng thuế 0%
    public decimal ValGoodsVat5 { get; set; }        // ValGoodsVAT5 — Tiền hàng thuế 5%
    public decimal ValVat5 { get; set; }             // ValVAT5 — Tiền thuế 5%
    public decimal ValGoodsVat8 { get; set; }        // ValGoodsVAT8 — Tiền hàng thuế 8%
    public decimal ValVat8 { get; set; }             // ValVAT8 — Tiền thuế 8%
    public decimal ValGoodsVat10 { get; set; }       // ValGoodsVAT10 — Tiền hàng thuế 10%
    public decimal ValVat10 { get; set; }            // ValVAT10 — Tiền thuế 10%
    public string? AmountInWords { get; set; }       // AmountInWords — Số tiền viết bằng chữ
    public string? InvoiceCf1 { get; set; }          // InvoiceCF1..10 — Trường tùy chỉnh hóa đơn
    public string? InvoiceCf2 { get; set; }
    public string? InvoiceCf3 { get; set; }
    public string? InvoiceCf4 { get; set; }
    public string? InvoiceCf5 { get; set; }
    public string? InvoiceCf6 { get; set; }
    public string? InvoiceCf7 { get; set; }
    public string? InvoiceCf8 { get; set; }
    public string? InvoiceCf9 { get; set; }          // InvoiceCF9 — Loại HĐ (1: Hàng hóa vật tư, 2: Hàng hóa dịch vụ)
    public string? InvoiceCf10 { get; set; }
    public string? AttachedFileName { get; set; }    // AttachedDelFileName — Tên file đính kèm biên bản sai sót
    public string? AttachedFilePath { get; set; }    // AttachedDelFilePath — Đường dẫn file đính kèm
    public string? Remark { get; set; }              // Remark — Ghi chú
    public DateTime? SignedDate { get; set; }        // SignedDate — Ngày ký điện tử (UpdateCKTM: không lùi quá 60 ngày)
    public string? SerialNumberCa { get; set; }      // SerialNumberCA — Số serial chứng thư số khi ký
    public string? CreateBy { get; set; }            // CreateBy — Người tạo hóa đơn
    public DateTime? LogLuDTimeUtc { get; set; }     // LogLUDTimeUTC — Thời gian cập nhật cuối
    public string? LogLuBy { get; set; }             // LogLUBy — Người cập nhật cuối
    public DateTime? SendEmailDTimeUtc { get; set; } // SendEmailDTimeUTC — Thời gian gửi email cho khách hàng (Invoice_Invoice/Index.cshtml)
    public string FlagChange { get; set; } = "1";    // FlagChange — Trạng thái in chuyển đổi ("1"=Chưa in, "0"=Đã in)
    public bool IsLocked { get; set; }               // IsLocked — Khóa kỳ kê khai / khóa hóa đơn
    public string? TctRefNo { get; set; }            // TCTRefNo — Mã tham chiếu thông điệp gửi/nhận CQT
    public string? TctChapNhan { get; set; }         // TCTChapNhan — Kết quả CQT chấp nhận ("1"/"0")
    public string? TctMaLoi { get; set; }            // TCTMaLoi — Mã lỗi CQT trả về
    public string? TctLyDo { get; set; }             // TCTLyDo — Lý do CQT chấp nhận / từ chối
    public string? TctCachXuLy { get; set; }         // TCTCachXuLy — Hướng dẫn xử lý lỗi từ CQT

    public List<InvoiceDtl> Details { get; set; } = new();

    public decimal VatAmount =>
        (InvoiceType == "02GTTT" || InvoiceType == "2") ? 0m
        : (TotalValVatOverride.HasValue ? TotalValVatOverride.Value : Math.Round(Amount * VatRate / 100m, 0));
    public decimal Total =>
        TotalValPmt != 0 ? TotalValPmt : Amount + VatAmount + TotalValFees - (FlagCktm == "1" ? 0m : TotalValDiscount) - TotalGiamTru20;
}

// Chi tiết hàng hóa hóa đơn — bảng nguồn Invoice_InvoiceDtl (Const.Main.cs:584-621)
public class InvoiceDtl : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int InvoiceId { get; set; }
    public Invoice? Invoice { get; set; }
    public int Idx { get; set; }                     // Thứ tự dòng
    public int Stt { get; set; }                     // STT hiển thị (0 với NOTES)
    public string InvoiceDtlType { get; set; } = InvoiceDtlTypes.Goods; // GOODS / FEES / PHI / DISCOUNT / NOTES / PROMOTION
    public string? ProductId { get; set; }           // ProductID — Mã sản phẩm / số khung (Const.Main.cs:592)
    public string? ProductName { get; set; }         // ProductName — Tên sản phẩm (Const.Main.cs:593)
    public string? InventoryCode { get; set; }       // InventoryCode — Mã kho hàng (Const.Main.cs:603)
    public string? SpecCode { get; set; }            // Mã hàng hóa
    public string SpecName { get; set; } = "";       // Tên hàng hóa, dịch vụ
    public string? UnitCode { get; set; }            // Mã đơn vị tính
    public string? UnitName { get; set; }            // Tên đơn vị tính
    public decimal Qty { get; set; }                 // Số lượng
    public decimal UnitPrice { get; set; }           // Đơn giá
    public decimal DiscountRate { get; set; }        // Tỷ lệ chiết khấu (%)
    public decimal ValDiscount { get; set; }         // Tiền chiết khấu
    public decimal ValInvoice { get; set; }          // Thành tiền chưa thuế
    public string VatRateCode { get; set; } = "VAT10"; // Mã thuế suất (VAT10/VAT8/VAT5/VAT0/VATNULL/KKKNT)
    public decimal VatRate { get; set; } = 10m;      // Thuế suất (%)
    public string? VatDesc { get; set; }             // Mô tả thuế suất ("10%", "8%", "KCT"...)
    public decimal ValTax { get; set; }              // Tiền thuế GTGT
    public decimal ValAfterTax { get; set; }         // ValAfterTax — Thành tiền sau thuế (Const.Main.cs:596)
    public string? InvoiceDcf1 { get; set; }         // INVDCF1..5 — Trường tùy chỉnh dòng chi tiết (Const.Main.cs:608-612)
    public string? InvoiceDcf2 { get; set; }
    public string? InvoiceDcf3 { get; set; }
    public string? InvoiceDcf4 { get; set; }
    public string? InvoiceDcf5 { get; set; }
    public string? Remark { get; set; }              // Ghi chú dòng
}

// Nhật ký thông điệp trao đổi với TCT
public class TranMessage : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int? InvoiceId { get; set; }
    public int? NntId { get; set; }
    public MsgType Type { get; set; }
    public MsgDir Dir { get; set; }
    public string? Code { get; set; }                // Mã kết quả TCT: 202/204/301...
    public string? Text { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// Mẫu hóa đơn ReportBro — bảng nguồn Invoice_TempInvoice (Const.Main.cs:474-505, port 1:1 CreateReportbro.cshtml)
public class TempInvoice : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int? NntId { get; set; }
    public Nnt? Nnt { get; set; }
    public string TInvoiceCode { get; set; } = "";   // TInvoiceCode — Mã mẫu hóa đơn
    public string TInvoiceName { get; set; } = "";   // TInvoiceName — Tên mẫu hóa đơn
    public string InvoiceType { get; set; } = "01GTKT"; // InvoiceType — Loại hóa đơn (01GTKT/02GTTT...)
    public string FormNo { get; set; } = "1";        // FormNo — Ký hiệu mẫu số
    public string Symbol { get; set; } = "1C26TAA";  // Sign — Ký hiệu hóa đơn
    public string InvoiceTGroupCode { get; set; } = "INVOICETEMGROUP_CUSTOMIZE"; // Nhóm mẫu ReportBro
    public string? BatchNo { get; set; }             // BatchNo — Số lô mẫu / Quyết định phát hành
    public int StartInvoiceNo { get; set; } = 1;     // StartInvoiceNo — Số bắt đầu dải
    public int EndInvoiceNo { get; set; } = 1000;    // EndInvoiceNo — Số kết thúc dải
    public int LastInvoiceNo { get; set; }           // LastInvoiceNo — Số hóa đơn cuối đã dùng
    public int QtyUsed { get; set; }                 // QtyUsed — Số lượng đã sử dụng
    public int QtyCancel { get; set; }               // QtyCancel — Số lượng hủy
    public int QtyRemain { get; set; } = 1000;       // QtyRemain — Số lượng còn lại
    public string FlagCqtCode { get; set; } = "C";   // FlagCQTCode — C (Có mã CQT) / K (Không mã)
    public string FlagStyleComma { get; set; } = "0";// FlagStyleComma — Định dạng dấu phẩy động
    public string FlagActive { get; set; } = "1";    // FlagActive — Trạng thái kích hoạt
    public string Status { get; set; } = "DRAFT";    // TInvoiceStatus — DRAFT / ISSUED / INACTIVE / CANCEL
    public DateTime? EffDateStart { get; set; }      // EffDateStart — Ngày bắt đầu hiệu lực phát hành (Issued)
    public string? ReportbroJson { get; set; }       // TInvoiceBody — JSON thiết kế mẫu ReportBro
    // 9 cột snapshot đơn vị bán TblInvoice_TempInvoice (Const.Main.cs:494-504)
    public string? Mst { get; set; }                 // MST — Mã số thuế đơn vị bán
    public string? NntName { get; set; }             // NNTName — Tên đơn vị bán
    public string? NntAddress { get; set; }          // NNTAddress — Địa chỉ đơn vị bán
    public string? NntPhone { get; set; }            // NNTPhone — Điện thoại đơn vị bán
    public string? NntFax { get; set; }              // NNTFax — Fax đơn vị bán
    public string? NntEmail { get; set; }            // NNTEmail — Email đơn vị bán
    public string? NntWebsite { get; set; }          // NNTWebsite — Website đơn vị bán
    public string? NntAccNo { get; set; }            // NNTAccNo — Số tài khoản đơn vị bán
    public string? NntBankName { get; set; }         // NNTBankName — Tên ngân hàng đơn vị bán
    public string? Note { get; set; }                // Remark / Note — Ghi chú / Lý do hủy
    public string? CreateBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

// Gói cước dịch vụ HĐĐT — bảng nguồn OS_Inos_Package (port 1:1 Register/BuyPackage.cshtml)
public class ServicePackage : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string PackageCode { get; set; } = "";    // Mã gói cước (VD: TVAN_300, TVAN_1000)
    public string PackageName { get; set; } = "";    // Tên gói cước dịch vụ
    public string? Description { get; set; }         // Mô tả chi tiết gói
    public int InvoiceQuantity { get; set; }         // Số lượng hóa đơn trong gói
    public int DurationMonths { get; set; } = 12;    // Thời hạn sử dụng (tháng)
    public decimal UnitPrice { get; set; }           // Đơn giá gói chưa VAT
    public decimal VatRate { get; set; } = 10m;      // Thuế suất VAT (%)
    public string SolutionCode { get; set; } = "HDDT"; // SolutionCode (HDDT)
    public string? LicenseType { get; set; }         // Loại license (INVOICE/HSM/BUNDLE)
    public bool IsDiscountable { get; set; } = true; // Cho phép áp dụng mã giảm giá
    public bool IsActive { get; set; } = true;       // Trạng thái kinh doanh
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// Đơn hàng mua / gia hạn gói cước — bảng nguồn Inos_LicOrder / Mst_Order (port 1:1 Register/BuyPackage.cshtml)
public class PackageOrder : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int NntId { get; set; }
    public Nnt? Nnt { get; set; }
    public string TaxCode { get; set; } = "";        // MST đơn vị mua gói
    public string OrderCode { get; set; } = "";      // Mã đơn hàng / PaymentCode
    public int PackageId { get; set; }
    public ServicePackage? Package { get; set; }
    public string PackageCode { get; set; } = "";    // Mã gói cước
    public string PackageName { get; set; } = "";    // Tên gói cước
    public int Quantity { get; set; } = 1;           // Số lượng gói đặt mua
    public int InvoiceQuantity { get; set; }         // Tổng số lượng hóa đơn được cộng
    public int DurationMonths { get; set; } = 12;    // Thời hạn sử dụng (tháng)
    public decimal UnitPrice { get; set; }           // Đơn giá gói
    public decimal SubTotal { get; set; }            // Tiền hàng trước giảm giá
    public string? DiscountCode { get; set; }        // Mã khuyến mại / giảm giá
    public decimal DiscountAmount { get; set; }      // Số tiền giảm giá
    public decimal VatRate { get; set; } = 10m;      // Thuế suất VAT (%)
    public decimal VatAmount { get; set; }           // Tiền thuế VAT
    public decimal TotalPrice { get; set; }          // Tổng tiền thanh toán
    public DateTime OrderDate { get; set; } = DateTime.UtcNow; // Ngày đặt hàng
    public string PaymentMethod { get; set; } = "VNPAY";       // VNPAY / BANK / GATEWAY
    public int PaymentStatus { get; set; } = 0;      // 0: Chưa thanh toán, 1: Đã thanh toán, 2: Đã hủy
    public DateTime? ActivationDate { get; set; }    // Ngày kích hoạt gói
    public DateTime? ExpiryDate { get; set; }        // Ngày hết hạn gói
    public string? InvoiceBuyerName { get; set; }    // Tên đơn vị nhận hóa đơn cước
    public string? InvoiceBuyerTaxCode { get; set; } // MST nhận hóa đơn cước
    public string? InvoiceBuyerAddress { get; set; } // Địa chỉ nhận hóa đơn cước
    public string? InvoiceBuyerEmail { get; set; }   // Email nhận hóa đơn cước
    public string? Remark { get; set; }              // Ghi chú đơn hàng
    public string? CreateBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

// Hóa đơn chờ xử lý từ DMS — bảng nguồn DMS_Invoice / OS_Invoice_InvoiceTemp (port 1:1 DMS_Invoice/HoaDonCho.cshtml)
public class DmsInvoice : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int? NntId { get; set; }
    public Nnt? Nnt { get; set; }
    public string RefId { get; set; } = "";          // OS_DMS_RefNo — Mã chứng từ gốc DMS
    public string TransactionId { get; set; } = "";  // InvoiceCode / TransactionID — Số tra cứu hóa đơn
    public string TaxCode { get; set; } = "";        // MST người bán
    public string InvoiceTemplate { get; set; } = "1"; // FormNo — Mẫu số hóa đơn
    public string InvoiceSeries { get; set; } = "1C26TAA"; // Sign — Ký hiệu hóa đơn
    public string? InvoiceNo { get; set; }           // Số hóa đơn dự kiến
    public DateTime InvoiceDate { get; set; } = DateTime.Today; // Ngày lập chứng từ
    public string? BuyerTaxCode { get; set; }        // MST người mua
    public string BuyerName { get; set; } = "";      // Tên người mua hàng
    public string? BuyerUnitName { get; set; }       // Tên đơn vị mua hàng
    public string? BuyerAddress { get; set; }        // Địa chỉ người mua
    public string? BuyerEmail { get; set; }          // Email nhận hóa đơn
    public decimal TotalAmountWithoutVat { get; set; } // Tổng tiền chưa thuế
    public decimal VatRate { get; set; } = 10m;      // Thuế suất (%)
    public decimal TotalVatAmount { get; set; }      // Tổng tiền thuế VAT
    public decimal TotalAmount { get; set; }         // Tổng thanh toán
    public int Status { get; set; } = 0;             // 0: Chờ duyệt, 1: Đã duyệt, 2: Từ chối/Lỗi, 3: Đã phát hành
    public int? IssuedInvoiceId { get; set; }        // ID hóa đơn chính thức trong Invoices sau khi phát hành
    public string SourceType { get; set; } = "DMS";  // Nguồn dữ liệu (DMS/ERP/POS)
    public string? DetailErr { get; set; }           // Chi tiết lỗi ký số / phát hành
    public string? SerialNumberCa { get; set; }      // Serial chứng thư số
    public DateTime? SignedDate { get; set; }        // Ngày ký số
    public string? CreateBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

// Cấu hình mẫu hóa đơn GTGT — bảng nguồn Mst_Template (port 1:1 Register/MauNVAT.cshtml, Mau1VAT.cshtml, MauBasic.cshtml, MauKHX20.cshtml)
public class InvoiceTemplateConfig : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int? NntId { get; set; }
    public Nnt? Nnt { get; set; }
    public string TaxCode { get; set; } = "";        // SellerTaxCode — MST đơn vị phát hành
    public string SellerName { get; set; } = "";     // Tên đơn vị bán hiển thị trên mẫu
    public string? SellerAddress { get; set; }       // Địa chỉ hiển thị trên mẫu
    public string? SellerPhone { get; set; }         // Điện thoại hiển thị trên mẫu
    public string? SellerBankAccount { get; set; }   // Số tài khoản hiển thị trên mẫu
    public string TemplateCode { get; set; } = "";   // Mã mẫu hóa đơn (VD: MAUNVAT_001)
    public string TemplateName { get; set; } = "";   // Tên mẫu hóa đơn GTGT
    public string InvoiceTemplate { get; set; } = "1"; // Mẫu số theo TT78 (1, 2, 1/001...)
    public string InvoiceSeries { get; set; } = "1C26TAA"; // Ký hiệu hóa đơn (6-8 ký tự TT78)
    public string TemplateType { get; set; } = "C";  // C: Có mã CQT, K: Không mã CQT
    public string GroupCode { get; set; } = "MAUNVAT"; // Nhóm mẫu hiển thị (MAUNVAT/MAU1VAT/MAUBASIC/MAUKHX20)
    public string? LogoPath { get; set; }            // Đường dẫn / tên file logo
    public string? BackgroundFile { get; set; }      // Đường dẫn / tên file nền hóa đơn
    public string? BannerColor { get; set; }         // Màu banner đầu trang mẫu (VD: #228B22 cho MauKHX20)
    public string? InvoiceTitleEn { get; set; }      // Tiêu đề tiếng Anh song ngữ (VD: V.A.T INVOICE)
    public string? XmlContent { get; set; }          // Nội dung XML TKDK mẫu (Mau1VAT.cshtml)
    public string? FooterNote { get; set; }          // Ghi chú chân trang mẫu
    public bool IsDefault { get; set; } = false;     // Mẫu mặc định của đơn vị
    public bool IsActive { get; set; } = true;       // Trạng thái kích hoạt
    public string? CreateBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

// Hóa đơn đầu vào — bảng nguồn Invoice_InvoiceInput (port 1:1 Invoice_Invoice/InvoiceOut.cshtml)
public class InvoiceInput : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int? NntId { get; set; }
    public Nnt? Nnt { get; set; }
    public string InvoiceCode { get; set; } = "";    // Số tra cứu hóa đơn đầu vào
    public string Mst { get; set; } = "";            // MST bên bán
    public string NntFullName { get; set; } = "";    // Tên bên bán
    public string? NntFullAddress { get; set; }      // Địa chỉ bên bán
    public string? NntPhone { get; set; }            // Điện thoại bên bán
    public string? NntEmail { get; set; }            // Email bên bán
    public string? NntAccNo { get; set; }            // Tài khoản ngân hàng bên bán
    public string? NntBankName { get; set; }         // Tên ngân hàng bên bán
    public string CustomerMst { get; set; } = "";    // MST bên mua (đơn vị nhận)
    public string? CustomerNntCode { get; set; }     // Mã khách hàng NNT
    public string CustomerNntName { get; set; } = ""; // Tên bên mua
    public string? CustomerNntAddress { get; set; }  // Địa chỉ bên mua
    public string? CustomerNntBuyerName { get; set; } // Người mua hàng
    public string FormNo { get; set; } = "1";        // Mẫu số hóa đơn
    public string Sign { get; set; } = "1C26TAA";    // Ký hiệu hóa đơn
    public string InvoiceNo { get; set; } = "";      // Số hóa đơn
    public DateTime InvoiceDateUtc { get; set; } = DateTime.Today; // Ngày lập hóa đơn
    public string? TInvoiceCode { get; set; }        // Mã mẫu hóa đơn
    public string PaymentMethodCode { get; set; } = "TMCK"; // Hình thức thanh toán (TM/CK/TMCK)
    public string CurrencyCode { get; set; } = "VND"; // Loại tiền
    public decimal CurrencyRate { get; set; } = 1m;  // Tỷ giá
    public decimal TotalValInvoice { get; set; }     // Tổng tiền hàng chưa thuế
    public decimal TotalValVat { get; set; }         // Tổng tiền thuế GTGT
    public decimal TotalValPmt { get; set; }         // Tổng tiền thanh toán
    public decimal ValGoodsNotTaxable { get; set; }  // Tiền hàng không chịu thuế
    public decimal ValGoodsNotChargeTax { get; set; } // Tiền hàng thuế 0%
    public decimal ValGoodsVat5 { get; set; }        // Tiền hàng thuế 5%
    public decimal ValVat5 { get; set; }             // Tiền thuế 5%
    public decimal ValGoodsVat8 { get; set; }        // Tiền hàng thuế 8%
    public decimal ValVat8 { get; set; }             // Tiền thuế 8%
    public decimal ValGoodsVat10 { get; set; }       // Tiền hàng thuế 10%
    public decimal ValVat10 { get; set; }            // Tiền thuế 10%
    public string? InvoiceVerifyCqtCode { get; set; } // Mã xác thực CQT
    public string InvoiceStatus { get; set; } = "PENDING"; // PENDING / APPROVED / REJECTED / CANCELLED
    public string FlagChange { get; set; } = "1";    // Trạng thái in chuyển đổi
    public string? EmailSend { get; set; }           // Email nhận chứng từ
    public string? Remark { get; set; }              // Ghi chú
    public string? CreateBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

// Dòng kết quả Báo cáo tình hình sử dụng hóa đơn — Rpt_InvoiceInvoice_ResultUsed (port 1:1 Report/Rpt_InvoiceInvoice_ResultUsed.cshtml)
public class RptInvoiceResultUsedRow
{
    public string TInvoiceCode { get; set; } = "";
    public string InvoiceType { get; set; } = "";
    public string InvoiceTypeName { get; set; } = "";
    public string FormNo { get; set; } = "";
    public string Sign { get; set; } = "";
    public int K1TongSo { get; set; }
    public string? K1BeginPeriodStart { get; set; }
    public string? K1BeginPeriodEnd { get; set; }
    public string? K1InPeriodStart { get; set; }
    public string? K1InPeriodEnd { get; set; }
    public string? K2TongSoStart { get; set; }
    public string? K2TongSoEnd { get; set; }
    public int K2Total { get; set; }
    public int K2TotalUsed { get; set; }
    public int K2TotalDel { get; set; }
    public string? K2ListInvoiceNoDel { get; set; }
    public int K2TotalLost { get; set; }
    public string? K2ListInvoiceNoLost { get; set; }
    public int K2TotalCancel { get; set; }
    public string? K2CancelFrom { get; set; }
    public string? K2CancelTo { get; set; }
    public string? K3EndPeriodStart { get; set; }
    public string? K3EndPeriodEnd { get; set; }
    public int K3EndPeriodRemain { get; set; }
}

// Yêu cầu đặt lại mật khẩu tài khoản TVAN (port 1:1 Register/ForgetPassword.cshtml & Register/ResetPassword.cshtml)
public class PasswordResetRequest : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string Email { get; set; } = "";          // Email tài khoản yêu cầu đặt lại mật khẩu
    public string ResetCode { get; set; } = "";      // Mã xác nhận đặt lại mật khẩu (UUID/OTP)
    public string TokenHash { get; set; } = "";      // Mã băm SHA256 của ResetCode
    public string? RequestedByIp { get; set; }     // Địa chỉ IP yêu cầu
    public string Status { get; set; } = "PENDING";  // PENDING / USED / EXPIRED
    public DateTime ExpiresAt { get; set; } = DateTime.UtcNow.AddHours(2); // Hạn hiệu lực mã
    public DateTime? UsedAt { get; set; }            // Thời điểm sử dụng mã đặt lại mật khẩu
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// Nhật ký kích hoạt doanh nghiệp & tài khoản người dùng (port 1:1 Register/Active.cshtml & Register/ActiveAccount.cshtml)
public class UserActivationLog : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int? NntId { get; set; }
    public Nnt? Nnt { get; set; }
    public int? NetworkRegistrationId { get; set; }
    public string? Mst { get; set; }                // MST doanh nghiệp được kích hoạt
    public string? Uuid { get; set; }               // UUID kích hoạt tài khoản người dùng
    public string? NetworkId { get; set; }          // NetworkID tổ chức kích hoạt
    public string? UserCode { get; set; }           // Tên đăng nhập tài khoản
    public string? Email { get; set; }              // Email gửi thông báo kích hoạt
    public string ActivationType { get; set; } = "ACTIVE_MST"; // ACTIVE_MST / ACTIVE_ACCOUNT
    public bool Success { get; set; }               // Kết quả kích hoạt thành công/thất bại
    public string? DetailErr { get; set; }          // Chi tiết lỗi kích hoạt (nếu thất bại)
    public DateTime? ActivatedAt { get; set; }      // Thời điểm kích hoạt thành công
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// Giao dịch cổng thanh toán VNPay — bảng nguồn PmtOrd_PaymentOrderVnp (port 1:1 Register/VnPayReturn.cshtml)
public class PaymentOrderVnp : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int? PackageOrderId { get; set; }
    public PackageOrder? PackageOrder { get; set; }
    public int? NetworkRegistrationId { get; set; }
    public string PmtOrdNo { get; set; } = "";       // PmtOrdNo — Mã đơn hàng thanh toán (Order.PaymentCode)
    public string? VnpAmount { get; set; }           // Vnp_Amount — Số tiền VNPay (nhân 100)
    public string? VnpBankCode { get; set; }         // Vnp_BankCode — Mã ngân hàng thanh toán
    public string? VnpBankTranNo { get; set; }       // Vnp_BankTranNo — Mã giao dịch ngân hàng
    public string? VnpCardType { get; set; }         // Vnp_CardType — Loại thẻ (ATM/QRCODE)
    public string? VnpOrderInfo { get; set; }        // Vnp_OrderInfo — Nội dung thanh toán
    public string? VnpPayDate { get; set; }          // Vnp_PayDate — Thời gian thanh toán (yyyyMMddHHmmss)
    public string VnpResponseCode { get; set; } = ""; // Vnp_ResponseCode — Mã phản hồi ("00" = thành công)
    public string? VnpTmnCode { get; set; }          // Vnp_TmnCode — Mã website TMN trên VNPay
    public string? VnpTransactionNo { get; set; }    // Vnp_TransactionNo — Mã giao dịch VNPay
    public string VnpTxnRef { get; set; } = "";      // Vnp_TxnRef — Mã tham chiếu giao dịch
    public string? VnpSecureHashType { get; set; }   // Vnp_SecureHashType — Loại chữ ký
    public string? VnpSecureHash { get; set; }       // Vnp_SecureHash — Chữ ký kiểm tra toàn vẹn
    public bool IsSignatureValid { get; set; }       // Kết quả kiểm tra chữ ký VNPay
    public string FlagShowPopup { get; set; } = "0"; // "1": Thành công mở popup GenNetwork, "2": Lỗi, "0": Sai chữ ký/không tìm thấy
    public string? ResultMessage { get; set; }       // Thông điệp kết quả giao dịch
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// Danh mục khách hàng người mua — bảng nguồn Mst_CustomerNNT (Const.Main.cs:1066-1097, port 1:1 Invoice_Invoice/AddCustomerNNT.cshtml)
public class CustomerNnt : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int? NntId { get; set; }
    public Nnt? Nnt { get; set; }
    public string CustomerNntCode { get; set; } = ""; // CustomerNNTCode — Mã khách hàng
    public string Mst { get; set; } = "";            // MST — Mã số thuế đơn vị bán sở hữu khách hàng
    public string? CustomerMst { get; set; }         // CustomerMST — Mã số thuế khách hàng
    public string? NetworkId { get; set; }           // NetworkID — Mã mạng lưới
    public string? AccCenterCode { get; set; }       // AccCenterCode — Mã trung tâm tài khoản
    public string CustomerNntName { get; set; } = ""; // CustomerNNTName — Tên tổ chức / khách hàng
    public string? CustomerNntType { get; set; }     // CustomerNNTType — Loại khách hàng (DN/CN...)
    public string CustomerNntAddress { get; set; } = ""; // CustomerNNTAddress — Địa chỉ khách hàng
    public string? CustomerNntEmail { get; set; }    // CustomerNNTEmail — Email khách hàng
    public string? CustomerNntPhone { get; set; }    // CustomerNNTPhone — Điện thoại cố định
    public string? CustomerNntFax { get; set; }      // CustomerNNTFax — Số Fax
    public string? ContactName { get; set; }         // ContactName — Người liên hệ / Người mua hàng
    public string? ContactPhone { get; set; }        // ContactPhone — Điện thoại liên hệ
    public string? ContactEmail { get; set; }        // ContactEmail — Email liên hệ
    public string? CustomerNntDob { get; set; }      // CustomerNNTDOB — Ngày sinh (yyyy-MM-dd)
    public string? ProvinceCode { get; set; }        // ProvinceCode — Mã tỉnh/thành phố
    public string? ProvinceName { get; set; }        // mp_ProvinceName — Tên tỉnh/thành phố
    public string? DistrictCode { get; set; }        // DistrictCode — Mã quận/huyện/xã/phường
    public string? DistrictName { get; set; }        // md_DistrictName — Tên quận/huyện
    public string? AccNo { get; set; }               // AccNo — Số tài khoản ngân hàng
    public string? BankName { get; set; }            // BankName — Tên ngân hàng
    public string? GovIdType { get; set; }           // GovIDType — Loại giấy tờ (CCCD/CMND/HOCHIEU)
    public string? GovId { get; set; }               // GovID — Số giấy tờ định danh
    public string? Remark { get; set; }              // Remark — Ghi chú
    public string FlagActive { get; set; } = "1";    // FlagActive — Trạng thái hoạt động ("1"/"0")
    public DateTime? LogLuDTimeUtc { get; set; }     // LogLUDTimeUTC — Thời điểm cập nhật cuối
    public string? LogLuBy { get; set; }             // LogLUBy — Người cập nhật cuối
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// Dòng hóa đơn import từ Excel — bảng nguồn Invoice_ImportExcel (Const.Main.cs:1756-1829, port 1:1 Invoice_ImportExcel/LoadTableInvoice_ImportExcel.cshtml)
public class InvoiceImportRow : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int? NntId { get; set; }
    public Nnt? Nnt { get; set; }
    public string BatchCode { get; set; } = "";        // BatchCode — Mã lô import Excel
    public string? FileName { get; set; }              // FileName — Tên file Excel nguồn
    public int Idx { get; set; }                       // Idx — Số thứ tự dòng
    public string InvoiceCode { get; set; } = "";      // InvoiceCode — Số tra cứu hóa đơn
    public string? InvoiceNo { get; set; }             // InvoiceNo — Số hóa đơn sau cấp số
    public string FormNo { get; set; } = "1";          // FormNo — Ký hiệu mẫu số hóa đơn
    public string Sign { get; set; } = "1C26TAA";      // Sign — Ký hiệu hóa đơn
    public string? InvoiceDateUtc { get; set; }        // InvoiceDateUTC — Ngày hóa đơn (yyyy-MM-dd)
    public string InvoiceStatus { get; set; } = "DRAFT"; // InvoiceStatus — DRAFT / ISSUED / APPROVED / ERROR
    public string? CustomerNntCode { get; set; }       // CustomerNNTCode — Mã khách hàng
    public string CustomerNntName { get; set; } = "";  // CustomerNNTName — Tên tổ chức mua hàng
    public string? CustomerNntAddress { get; set; }    // CustomerNNTAddress — Địa chỉ người mua
    public string? CustomerNntBuyerName { get; set; }  // CustomerNNTBuyerName — Họ tên người mua hàng
    public string? CustomerMst { get; set; }           // CustomerMST — Mã số thuế người mua
    public string? CustomerNntPhone { get; set; }      // CustomerNNTPhone — Điện thoại người mua
    public string? CustomerNntAccNo { get; set; }      // CustomerNNTAccNo — Số tài khoản người mua
    public string? CustomerNntBankName { get; set; }   // CustomerNNTBankName — Ngân hàng người mua
    public string? CustomerNntEmail { get; set; }      // CustomerNNTEmail — Email khách hàng
    public string? EmailSend { get; set; }             // EmailSend — Email gửi hóa đơn
    public DateTime? MailSentDateTime { get; set; }    // MailSentDateTime — Thời gian gửi email
    public string PaymentMethodCode { get; set; } = "TMCK"; // PaymentMethodCode — Hình thức thanh toán
    public string CurrencyCode { get; set; } = "VND";  // CurrencyCode — Loại tiền
    public decimal CurrencyRate { get; set; } = 1m;    // CurrencyRate — Tỷ giá
    public string? GovIdType { get; set; }             // GovIDType — Loại giấy tờ
    public string? GovId { get; set; }                 // GovID — Số giấy tờ
    public string? InvoiceCf1 { get; set; }            // InvoiceCF1..10 — Trường tùy chỉnh
    public string? InvoiceCf2 { get; set; }
    public string? InvoiceCf3 { get; set; }
    public string? InvoiceCf4 { get; set; }
    public string? InvoiceCf5 { get; set; }
    public string? InvoiceCf6 { get; set; }
    public string? InvoiceCf7 { get; set; }
    public string? InvoiceCf8 { get; set; }
    public string? InvoiceCf9 { get; set; }
    public string? InvoiceCf10 { get; set; }
    public string InvoiceDtlType { get; set; } = InvoiceDtlTypes.Goods; // InvoiceDtlType — Loại dòng hàng hóa (GOODS/FEES/DISCOUNT/NOTES...)
    public string? SpecCode { get; set; }              // SpecCode — Mã hàng hóa
    public string SpecName { get; set; } = "";         // SpecName — Tên hàng hóa dịch vụ
    public string VatRateCode { get; set; } = "VAT10"; // VATRateCode — Mã thuế suất
    public decimal VatRate { get; set; } = 10m;        // VATRate — Thuế suất (%)
    public string? UnitCode { get; set; }              // UnitCode — Mã đơn vị tính
    public string? UnitName { get; set; }              // UnitName — Tên đơn vị tính
    public decimal UnitPrice { get; set; }             // UnitPrice — Đơn giá
    public decimal Qty { get; set; } = 1m;             // Qty — Số lượng
    public decimal ValInvoice { get; set; }            // ValInvoice — Thành tiền hàng hóa
    public decimal ValTax { get; set; }                // ValTax — Tiền thuế GTGT
    public string? InventoryCode { get; set; }         // InventoryCode — Mã kho hàng hóa
    public decimal DiscountRate { get; set; }          // DiscountRate — Tỷ lệ chiết khấu
    public decimal ValDiscount { get; set; }           // ValDiscount — Tiền chiết khấu
    public string? RemarkDtl { get; set; }             // RemarkDtl — Ghi chú dòng chi tiết
    public string? InvoiceDcf1 { get; set; }           // InvoiceDCF1..5 — Trường tùy chỉnh dòng chi tiết
    public string? InvoiceDcf2 { get; set; }
    public string? InvoiceDcf3 { get; set; }
    public string? InvoiceDcf4 { get; set; }
    public string? InvoiceDcf5 { get; set; }
    public decimal ValGoodsNotDeclareTax { get; set; } // ValGoodsNotDeclareTax — Tiền hàng KKKNT
    public decimal ValGoodsNotTaxable { get; set; }    // ValGoodsNotTaxable — Tiền hàng KCT
    public decimal ValGoodsNotChargeTax { get; set; }  // ValGoodsNotChargeTax — Tiền hàng 0%
    public decimal ValGoodsVat5 { get; set; }          // ValGoodsVAT5 — Tiền hàng 5%
    public decimal ValVat5 { get; set; }               // ValVAT5 — Tiền thuế 5%
    public decimal ValGoodsVat8 { get; set; }          // ValGoodsVAT8 — Tiền hàng 8%
    public decimal ValVat8 { get; set; }               // ValVAT8 — Tiền thuế 8%
    public decimal ValGoodsVat10 { get; set; }         // ValGoodsVAT10 — Tiền hàng 10%
    public decimal ValVat10 { get; set; }              // ValVAT10 — Tiền thuế 10%
    public decimal TotalValInvoice { get; set; }       // TotalValInvoice — Tổng tiền hàng
    public decimal TotalValVat { get; set; }           // TotalValVAT — Tổng tiền thuế
    public decimal TotalValPmt { get; set; }           // TotalValPmt — Tổng tiền thanh toán
    public string? Remark { get; set; }                // Remark — Ghi chú
    public string? ImportResult { get; set; }          // ImportResult — Kết quả import (OK/ERR)
    public string? ErrorCode { get; set; }             // ErrorCode — Mã lỗi import
    public string? ErrorDetail { get; set; }           // ErrorDetail — Chi tiết lỗi import
    public int? CreatedInvoiceId { get; set; }         // ID hóa đơn chính thức sau khi cấp số
    public string? CreateBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// ===== Wave 7 Entities & Hằng mã lỗi thật ErridNTVAN từ V22.Dev/idN.TVAN.Constants =====
public static class ErridNTVAN
{
    // Invoice_Invoice
    public const string Invoice_Invoice_Get = "ErridNTVAN.Invoice_Invoice_Get";
    public const string Invoice_Invoice_CheckDB_InvoiceNotFound = "ErridNTVAN.Invoice_Invoice_CheckDB_InvoiceNotFound";
    public const string Invoice_Invoice_CheckDB_CheckDB_InvoiceStatusNotMatched = "ErridNTVAN.Invoice_Invoice_CheckDB_CheckDB_InvoiceStatusNotMatched";
    public const string Invoice_Invoice_SaveX_StatusNotMatched = "ErridNTVAN.Invoice_Invoice_SaveX_StatusNotMatched";
    public const string Invoice_Invoice_SaveX_Input_InvoiceTblNotFound = "ErridNTVAN.Invoice_Invoice_SaveX_Input_InvoiceTblNotFound";
    public const string Invoice_Invoice_SaveX_Input_InvoiceDtlTblNotFound = "ErridNTVAN.Invoice_Invoice_SaveX_Input_InvoiceDtlTblNotFound";
    public const string Invoice_Invoice_SaveX_Input_InvoiceDtlTblInvalid = "ErridNTVAN.Invoice_Invoice_SaveX_Input_InvoiceDtlTblInvalid";
    public const string Invoice_Invoice_SaveX_InvalidFlagCKTM = "ErridNTVAN.Invoice_Invoice_SaveX_InvalidFlagCKTM";
    public const string Invoice_Invoice_SaveX_Invalid_MstCustomerNNT_NotFound = "ErridNTVAN.Invoice_Invoice_SaveX_Invalid_MstCustomerNNT_NotFound";
    public const string Invoice_Invoice_SaveX_Invalid_MstNNT_NotFound = "ErridNTVAN.Invoice_Invoice_SaveX_Invalid_MstNNT_NotFound";
    public const string Invoice_Invoice_Calc = "ErridNTVAN.Invoice_Invoice_Calc";
    public const string Invoice_Invoice_Approved_InvalidSignedDate = "ErridNTVAN.Invoice_Invoice_Approved_InvalidSignedDate";

    // Mst_CustomerNNT
    public const string Mst_CustomerNNT_CheckDB_CustomerNNTNotFound = "ErridNTVAN.Mst_CustomerNNT_CheckDB_CustomerNNTNotFound";

    // Invoice_TempInvoice & Invoice_TempGroup & Mst_InvoiceType
    public const string Invoice_TempInvoice_CheckDB_TempInvoiceNotFound = "ErridNTVAN.Invoice_TempInvoice_CheckDB_TempInvoiceNotFound";
    public const string Invoice_TempInvoice_CheckFormatSign = "ErridNTVAN.Invoice_TempInvoice_CheckFormatSign";
    public const string Invoice_TempInvoice_SaveX = "ErridNTVAN.Invoice_TempInvoice_SaveX";
    public const string Invoice_TempInvoice_SaveX_InvalidTInvoiceCode = "ErridNTVAN.Invoice_TempInvoice_SaveX_InvalidTInvoiceCode";
    public const string Invoice_TempInvoice_SaveX_InvalidFormNo = "ErridNTVAN.Invoice_TempInvoice_SaveX_InvalidFormNo";
    public const string Invoice_TempInvoice_SaveX_InvalidSign = "ErridNTVAN.Invoice_TempInvoice_SaveX_InvalidSign";
    public const string Invoice_TempGroup_CheckDB_InvoiceTGroupCodeNotFound = "ErridNTVAN.Invoice_TempGroup_CheckDB_InvoiceTGroupCodeNotFound";
    public const string Invoice_TempGroup_CheckDB_InvoiceTGroupCodeExist = "ErridNTVAN.Invoice_TempGroup_CheckDB_InvoiceTGroupCodeExist";
    public const string Invoice_TempGroup_Create_InvalidInvoiceTGroupCode = "ErridNTVAN.Invoice_TempGroup_Create_InvalidInvoiceTGroupCode";
    public const string Invoice_TempGroup_Create_InvalidInvoiceTGroupName = "ErridNTVAN.Invoice_TempGroup_Create_InvalidInvoiceTGroupName";
    public const string Mst_InvoiceType_CheckDB_InvoiceTypeNotFound = "ErridNTVAN.Mst_InvoiceType_CheckDB_TempInvoiceNotFound";
    public const string Mst_InvoiceType_CheckDB_InvoiceTypeExist = "ErridNTVAN.Mst_InvoiceType_CheckDB_TempInvoiceExist";

    // Mst_NNT & Mst_OrgCKS & Mst_Province & Mst_District & Mst_GovTaxID
    public const string Mst_NNT_CheckDB_NNTNotFound = "ErridNTVAN.Mst_NNT_CheckDB_NNTNotFound";
    public const string Mst_NNT_CheckDB_NNTExist = "ErridNTVAN.Mst_NNT_CheckDB_NNTExist";
    public const string Mst_NNT_Create_InvalidMST = "ErridNTVAN.Mst_NNT_Create_InvalidNNTCode";
    public const string Mst_NNT_Create_InvalidNNTFullName = "ErridNTVAN.Mst_NNT_Create_InvalidNNTFullName";
    public const string Mst_NNT_Create_InvalidNNTAddress = "ErridNTVAN.Mst_NNT_Create_InvalidNNTAddress";
    public const string Mst_NNT_Create_InvalidPresentBy = "ErridNTVAN.Mst_NNT_Create_InvalidPresentBy";
    public const string Mst_NNT_Create_InvalidNNTPosition = "ErridNTVAN.Mst_NNT_Create_InvalidNNTPosition";
    public const string Mst_NNT_Create_InvalidContactName = "ErridNTVAN.Mst_NNT_Create_InvalidContactName";
    public const string Mst_NNT_Create_InvalidContactPhone = "ErridNTVAN.Mst_NNT_Create_InvalidContactPhone";
    public const string Mst_NNT_Create_InvalidContactEmail = "ErridNTVAN.Mst_NNT_CMst_NNT_Create_InvalidContactEmailreate_Invalid";
    public const string Mst_NNT_Update = "ErridNTVAN.Mst_NNT_Update";
    public const string Mst_NNT_Update_InvalidMST = "ErridNTVAN.Mst_NNT_Update_InvalidNNTCode";
    public const string Mst_OrgCKS_CheckDB_OrganNotFound = "ErridNTVAN.Mst_OrgCKS_CheckDB_OrganNotFound";
    public const string Mst_Province_CheckDB_ProvinceNotFound = "ErridNTVAN.Mst_Province_CheckDB_ProvinceNotFound";
    public const string Mst_Province_CheckDB_ProvinceExist = "ErridNTVAN.Mst_Province_CheckDB_ProvinceExist";
    public const string Mst_Province_Create_InvalidProvinceCode = "ErridNTVAN.Mst_Province_Create_InvalidProvinceCode";
    public const string Mst_Province_Create_InvalidProvinceName = "ErridNTVAN.Mst_Province_Create_InvalidProvinceName";
    public const string Mst_District_CheckDB_DistrictNotFound = "ErridNTVAN.Mst_District_CheckDB_DistrictNotFound";
    public const string Mst_District_CheckDB_DistrictExist = "ErridNTVAN.Mst_District_CheckDB_DistrictExist";
    public const string Mst_District_Create_InvalidDistrictCode = "ErridNTVAN.Mst_District_Create_InvalidDistrictCode";
    public const string Mst_District_Create_InvalidDistrictName = "ErridNTVAN.Mst_District_Create_InvalidDistrictName";
    public const string Mst_GovTaxID_CheckDB_GovTaxIDNotFound = "ErridNTVAN.Mst_GovTaxID_CheckDB_GovTaxIDNotFound";

    // OS_Invoice_InvoiceTemp (DMS) & Prd_ProductID & License & Register
    public const string OS_Invoice_InvoiceTemp_CheckDB_InvoiceNotFound = "ErridNTVAN.OS_Invoice_InvoiceTemp_CheckDB_InvoiceNotFound";
    public const string OS_Invoice_InvoiceTemp_UpdMultiSignStatus_Input_OS_Invoice_InvoiceTemptblNotFound = "ErridNTVAN.OS_Invoice_InvoiceTemp_UpdMultiSignStatus_Input_OS_Invoice_InvoiceTemptblNotFound";
    public const string Prd_ProductID_CheckDB_ProductIDNotFound = "ErridNTVAN.Prd_ProductID_CheckDB_ProductIDNotFound";
    public const string Prd_ProductID_CheckDB_ProductIDExist = "ErridNTVAN.Prd_ProductID_CheckDB_ProductIDExist";
    public const string Prd_ProductID_Create_InvalidProductID = "ErridNTVAN.Prd_ProductID_Create_InvalidProductID";
    public const string Rpt_InvoiceForDashboard = "ErridNTVAN.Rpt_InvoiceForDashboard";
    public const string Invoice_license_CheckDB_licenseNotFound = "ErridNTVAN.Invoice_license_CheckDB_licenseNotFound";
    public const string Invoice_license_IncreaseQtyX_InvalidQty = "ErridNTVAN.Invoice_license_IncreaseQtyX_InvalidQty";
    public const string Inos_AccountService_Register = "ErridNTVAN.Inos_AccountService_Register";
    public const string Mst_Org_Create_InvalidOrgID = "ErridNTVAN.Mst_Org_Create_InvalidOrgID";
    public const string OS_Inos_Package_Get = "ErridNTVAN.OS_Inos_Package_Get";
}

// Danh mục Tỉnh/Thành phố — bảng nguồn Mst_Province (Const.Main.cs:740-745, port 1:1 Invoice_Invoice/LoadProvince.cshtml & Mst_Province/Index.cshtml)
public class MstProvince : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ProvinceCode { get; set; } = "";   // ProvinceCode — Mã tỉnh/thành phố
    public string ProvinceName { get; set; } = "";   // ProvinceName — Tên tỉnh/thành phố
    public string FlagActive { get; set; } = "1";    // FlagActive — Cờ hoạt động ("1"/"0")
    public DateTime? LogLuDTimeUtc { get; set; }     // LogLUDTimeUTC — Thời điểm cập nhật cuối
    public string? LogLuBy { get; set; }             // LogLUBy — Người cập nhật cuối
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [NotMapped, JsonIgnore]
    public string? LogLUDTimeUTC
    {
        get => LogLuDTimeUtc?.ToString("yyyy-MM-dd HH:mm:ss");
        set => LogLuDTimeUtc = DateTime.TryParse(value, out var dt) ? dt : LogLuDTimeUtc;
    }

    [NotMapped, JsonIgnore]
    public string? LogLUBy
    {
        get => LogLuBy;
        set => LogLuBy = value;
    }
}

// Danh mục Quận/Huyện/Xã/Phường — bảng nguồn Mst_District (Const.Main.cs:727-733, port 1:1 Invoice_Invoice/LoadDistrict.cshtml & Mst_District/Index.cshtml)
public class MstDistrict : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string DistrictCode { get; set; } = "";   // DistrictCode — Mã quận/huyện/phường/xã
    public string ProvinceCode { get; set; } = "";   // ProvinceCode — Mã tỉnh/thành phố cha
    public string DistrictName { get; set; } = "";   // DistrictName — Tên quận/huyện/phường/xã
    public string FlagActive { get; set; } = "1";    // FlagActive — Cờ hoạt động ("1"/"0")
    public string Scope { get; set; } = "BOTH";      // Scope — BOTH / RPTSV / INSOLUTION (TurboB)
    public DateTime? LogLuDTimeUtc { get; set; }     // LogLUDTimeUTC — Thời điểm cập nhật cuối
    public string? LogLuBy { get; set; }             // LogLUBy — Người cập nhật cuối
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [NotMapped, JsonIgnore]
    public string? LogLUDTimeUTC
    {
        get => LogLuDTimeUtc?.ToString("yyyy-MM-dd HH:mm:ss");
        set => LogLuDTimeUtc = DateTime.TryParse(value, out var dt) ? dt : LogLuDTimeUtc;
    }

    [NotMapped, JsonIgnore]
    public string? LogLUBy
    {
        get => LogLuBy;
        set => LogLuBy = value;
    }
}

// Danh mục Loại hóa đơn — bảng nguồn Mst_InvoiceType (Const.Main.cs:1392-1402, port 1:1 Invoice_TempInvoice/LoadInvoiceType.cshtml)
public class MstInvoiceType : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string InvoiceType { get; set; } = "";    // InvoiceType — Mã loại hóa đơn (01GTKT, 02GTTT, 07KPTQ...)
    public string? NetworkId { get; set; }           // NetworkID — Mã mạng lưới
    public string InvoiceTypeName { get; set; } = ""; // InvoiceTypeName — Tên loại hóa đơn
    public string? Remark { get; set; }              // Remark — Ghi chú
    public string FlagActive { get; set; } = "1";    // FlagActive — Cờ hoạt động ("1"/"0")
    public string TtType { get; set; } = "TT78";     // TTType — Thông tư áp dụng (TT78/TT32)
    public DateTime? LogLuDTimeUtc { get; set; }     // LogLUDTimeUTC — Thời điểm cập nhật cuối
    public string? LogLuBy { get; set; }             // LogLUBy — Người cập nhật cuối
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// Danh mục Sản phẩm định danh / Số khung số máy — bảng nguồn Prd_ProductID (Const.Main.cs:623-651, port 1:1 Invoice_Invoice/LoadProductID.cshtml)
public class PrdProductId : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ProductId { get; set; } = "";      // ProductID — Mã định danh sản phẩm / Số khung
    public string? NetworkProductIdCode { get; set; } // NetworkProductIDCode — Mã sản phẩm mạng lưới
    public string SpecCode { get; set; } = "";       // SpecCode — Mã quy cách / hàng hóa
    public string? MsSpecName { get; set; }          // ms_SpecName — Tên hàng hóa từ Mst_Spec
    public string? PrdCustomFieldCode { get; set; }  // PrdCustomFieldCode — Mã nhóm thuộc tính
    public DateTime? ProductionDate { get; set; }    // ProductionDate — Ngày sản xuất (namsx)
    public string? LotNo { get; set; }               // LOTNo — Số lô
    public DateTime? BuyDate { get; set; }           // BuyDate — Ngày mua
    public string? SecretNo { get; set; }            // SecretNo — Số bí mật / Tem
    public DateTime? WarrantyStartDate { get; set; } // WarrantyStartDate — Ngày bắt đầu bảo hành
    public DateTime? WarrantyExpiredDate { get; set; } // WarrantyExpiredDate — Ngày hết hạn bảo hành
    public int? WarrantyDuration { get; set; }       // WarrantyDuration — Thời hạn bảo hành (tháng)
    public string? RefNo1 { get; set; }              // RefNo1..3, RefBiz1..3 — Chứng từ tham chiếu
    public string? RefBiz1 { get; set; }
    public string? RefNo2 { get; set; }
    public string? RefBiz2 { get; set; }
    public string? RefNo3 { get; set; }
    public string? RefBiz3 { get; set; }
    public string? Buyer { get; set; }               // Buyer — Người mua
    public string ProductIdStatus { get; set; } = "ACTIVE"; // ProductIDStatus — Trạng thái sản phẩm
    public string? CustomField1 { get; set; }        // CustomField1 — Số máy (somay)
    public string? CustomField2 { get; set; }        // CustomField2 — Đơn giá HTC (dongiaHTC)
    public string? CustomField3 { get; set; }        // CustomField3..5 — Trường mở rộng
    public string? CustomField4 { get; set; }
    public string? CustomField5 { get; set; }
    public string? MspUnitCode { get; set; }         // msp_UnitCode — Mã đơn vị tính
    public string? MspUnitName { get; set; }         // msp_UnitName — Tên đơn vị tính
    public string? MsCustomField1 { get; set; }      // ms_CustomField1 — Nhãn hiệu (brandname)
    public string FlagActive { get; set; } = "1";    // FlagActive — Cờ hoạt động ("1"/"0")
    public DateTime? LogLuDTimeUtc { get; set; }     // LogLUDTimeUTC — Thời điểm cập nhật cuối
    public string? LogLuBy { get; set; }             // LogLUBy — Người cập nhật cuối
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// Hạn mức số lượng hóa đơn License — bảng nguồn Invoice_license (port 1:1 Dashboard/DashboardLicense.cshtml)
public class InvoiceLicense : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int? NntId { get; set; }
    public Nnt? Nnt { get; set; }
    public string Mst { get; set; } = "";            // MST — Mã số thuế đơn vị
    public string? NetworkId { get; set; }           // NetworkID — Mã mạng lưới
    public string? ParentId { get; set; }            // ParentID — Mã đơn vị cha
    public int TotalQty { get; set; }                // TotalQty — Tổng SL đã mua
    public int TotalQtyIssued { get; set; }          // TotalQtyIssued — SL đã phát hành dải số
    public int TotalQtyUsed { get; set; }            // TotalQtyUsed — SL hóa đơn đã sử dụng
    public int TotalQtyCancel { get; set; }          // TotalQtyCancel — SL hóa đơn đã hủy
    public int QtyRemain { get; set; }               // QtyRemain — SL còn lại khả dụng
    public int Qty { get; set; }                     // Qty — Số lượng biến động/cấp thêm (TurboB)
    public string FlagActive { get; set; } = "1";    // FlagActive — Trạng thái ("1"/"0")
    public DateTime? LogLuDTimeUtc { get; set; }     // LogLUDTimeUTC — Thời điểm cập nhật cuối
    public string? LogLuBy { get; set; }             // LogLUBy — Người cập nhật cuối
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [NotMapped, JsonIgnore]
    public string MST
    {
        get => Mst;
        set => Mst = value;
    }

    [NotMapped, JsonIgnore]
    public string? NetworkID
    {
        get => NetworkId;
        set => NetworkId = value;
    }

    [NotMapped, JsonIgnore]
    public string? LogLUDTimeUTC
    {
        get => LogLuDTimeUtc?.ToString("yyyy-MM-dd HH:mm:ss");
        set => LogLuDTimeUtc = DateTime.TryParse(value, out var dt) ? dt : LogLuDTimeUtc;
    }

    [NotMapped, JsonIgnore]
    public string? LogLUBy
    {
        get => LogLuBy;
        set => LogLuBy = value;
    }
}

// Chương trình khuyến mại — bảng nguồn Prm_Promotion (port 1:1 License/LoadProductOfPromotion.cshtml)
public class PrmPromotion : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string PrmCodeSys { get; set; } = "";     // PRMCodeSys — Mã hệ thống chương trình KM
    public string? NetworkId { get; set; }           // NetworkID — Mã mạng lưới
    public string PrmCode { get; set; } = "";        // PRMCode — Mã chương trình khuyến mại
    public string PrmMainType { get; set; } = "PRODUCT"; // PRMMainType — Khuyến mại theo (PRODUCT/ORDER)
    public string PrmPrdType { get; set; } = "PRODUCTUPDCBYQTY"; // PRMPrdType — Hình thức KM (PRODUCT/PRODUCTUPDC/VOUCHER/PRODUCTUPDCBYQTY)
    public string PrmName { get; set; } = "";        // PRMName — Tên chương trình khuyến mại
    public decimal BudgetVal { get; set; }           // BudgetVal — Ngân sách KM
    public DateTime? EffDTimeStart { get; set; }     // EffDTimeStart — Thời gian bắt đầu
    public DateTime? EffDTimeEnd { get; set; }       // EffDTimeEnd — Thời gian kết thúc
    public string FlagParallel { get; set; } = "1";  // FlagParallel — Áp dụng đồng thời
    public string FlagMulti { get; set; } = "0";     // FlagMulti — Nhân KM theo số lượng
    public string FlagAllOrg { get; set; } = "1";    // FlagAllOrg — Tất cả chi nhánh
    public string PrmStatus { get; set; } = "APPROVE"; // PRMStatus — Trạng thái CTKM
    public string FlagShow { get; set; } = "1";      // FlagShow — Hiển thị chọn
    public string? MprmptPrmPrmTypeName { get; set; } // mprmpt_PRMPrmTypeName — Tên hình thức KM
    public string? Remark { get; set; }              // Remark — Mô tả
    public string FlagActive { get; set; } = "1";    // FlagActive — Cờ hoạt động
    public string? CreateBy { get; set; }            // CreateBy — Người tạo CTKM
    public DateTime? LogLuDTimeUtc { get; set; }     // LogLUDTimeUTC — Thời điểm cập nhật cuối
    public string? LogLuBy { get; set; }             // LogLUBy — Người cập nhật cuối
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<PrmPromotionPrm> Items { get; set; } = new();
    public List<PrmPromotionPrmSpec> Specs { get; set; } = new();
}

// Chi tiết mức ưu đãi khuyến mại — bảng nguồn Prm_PromotionPrm
public class PrmPromotionPrm : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int PrmPromotionId { get; set; }
    public PrmPromotion? Promotion { get; set; }
    public string PrmCodeSys { get; set; } = "";     // PRMCodeSys — Mã hệ thống CTKM
    public int Idx { get; set; } = 1;                // Idx — Thứ tự cấu hình
    public int MapIdx { get; set; } = 1;             // MapIdx — Nhóm dòng áp dụng
    public decimal Qty { get; set; } = 1m;           // Qty — Số lượng tặng / điều kiện
    public decimal? UpDc { get; set; }               // UPDc — Giảm giá sản phẩm theo tiền
    public decimal? UpRateDc { get; set; }           // UPRateDc — Giảm giá sản phẩm theo %
    public decimal? UpDcMax { get; set; }            // UPDcMax — Giảm giá tối đa ứng với %
    public decimal? ValOrdDc { get; set; }           // ValOrdDc — Giảm giá đơn hàng theo tiền
    public decimal? ValOrdRateDc { get; set; }       // ValOrdRateDc — Giảm giá đơn hàng theo %
    public decimal? ValOrdDcMax { get; set; }        // ValOrdDcMax — Giảm giá đơn hàng tối đa
    public string CurrencyCode { get; set; } = "VND"; // CurrencyCode — Loại tiền
    public decimal ExchangeRate { get; set; } = 1m;  // ExchangeRate — Tỷ giá
    public string FlagOverwriteUpSell { get; set; } = "0"; // FlagOverwriteUPSell — 1=Ghi đè giá bán, 0=Giảm giá
    public decimal SetCountOrd { get; set; } = 1m;   // SetCountOrd — Hệ số nhân đơn hàng
    public string FlagActive { get; set; } = "1";    // FlagActive — Cờ hoạt động
}

// Sản phẩm / Nhóm sản phẩm / Voucher thuộc CTKM — bảng nguồn Prm_PromotionPrmSpec
public class PrmPromotionPrmSpec : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int PrmPromotionId { get; set; }
    public PrmPromotion? Promotion { get; set; }
    public string PrmCodeSys { get; set; } = "";     // PRMCodeSys — Mã hệ thống CTKM
    public int Idx { get; set; } = 1;                // Idx — Thứ tự cấu hình
    public int MapIdx { get; set; } = 1;             // MapIdx — Nhóm dòng áp dụng
    public string RefCode { get; set; } = "";        // RefCode — Mã sản phẩm / nhóm / voucher
    public string RefType { get; set; } = "PRODUCT"; // RefType — PRODUCT / PRODUCTGROUP / VOUCHERISSUE
    public string? URefCode { get; set; }            // U_RefCode — Mã người dùng nhập
    public string? URefName { get; set; }            // U_RefName — Tên sản phẩm / nhóm / voucher
    public string? UUnitCode { get; set; }           // U_UnitCode — Đơn vị tính
    public string? UVatRateCode { get; set; }        // U_VATRateCode — Mã thuế suất
    public decimal? UVatRate { get; set; }           // U_VATRate — Thuế suất (%)
    public string? ProductImagePath { get; set; }    // ProductImagePath — Ảnh sản phẩm
    public string FlagActive { get; set; } = "1";    // FlagActive — Cờ hoạt động
}

// Nhóm mẫu hóa đơn — bảng nguồn Invoice_TempGroup (Const.Main.cs:1288-1300, port 1:1 Invoice_TempInvoice/InvoiceTemGroup_Selected.cshtml & InvoiceTempGroup/Import.cshtml)
public class InvoiceTempGroup : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string InvoiceTGroupCode { get; set; } = ""; // InvoiceTGroupCode — Mã nhóm mẫu hóa đơn
    public string? NetworkId { get; set; }             // NetworkID — Mã mạng lưới
    public string? Mst { get; set; }                   // MST — Mã số thuế áp dụng
    public string VatType { get; set; } = "1VAT";      // VATType — Loại mẫu thuế (1VAT / NVAT)
    public string TtType { get; set; } = "TT78";       // TTType — Thông tư / loại có mã (TT78 / TT32 / C / K)
    public string InvoiceTGroupName { get; set; } = ""; // InvoiceTGroupName — Tên nhóm mẫu hóa đơn
    public string? InvoiceTGroupBody { get; set; }     // InvoiceTGroupBody — Nội dung template HTML/XML
    public string? FilePathThumbnail { get; set; }     // FilePathThumbnail — Ảnh thu nhỏ mẫu hóa đơn
    public string SpecPrdType { get; set; } = "SPEC";  // Spec_Prd_Type — Kiểu hàng hóa (SPEC / PRODUCT_ID)
    public string FlagActive { get; set; } = "1";      // FlagActive — Trạng thái ("1"/"0")
    public DateTime? LogLuDTimeUtc { get; set; }       // LogLUDTimeUTC — Thời điểm cập nhật cuối
    public string? LogLuBy { get; set; }               // LogLUBy — Người cập nhật cuối
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [NotMapped, JsonIgnore]
    public string? MST
    {
        get => Mst;
        set => Mst = value;
    }

    [NotMapped, JsonIgnore]
    public string? NetworkID
    {
        get => NetworkId;
        set => NetworkId = value;
    }

    [NotMapped, JsonIgnore]
    public string VATType
    {
        get => VatType;
        set => VatType = value;
    }

    [NotMapped, JsonIgnore]
    public string TTType
    {
        get => TtType;
        set => TtType = value;
    }

    [NotMapped, JsonIgnore]
    public string? LogLUDTimeUTC
    {
        get => LogLuDTimeUtc?.ToString("yyyy-MM-dd HH:mm:ss");
        set => LogLuDTimeUtc = DateTime.TryParse(value, out var dt) ? dt : LogLuDTimeUtc;
    }

    [NotMapped, JsonIgnore]
    public string? LogLUBy
    {
        get => LogLuBy;
        set => LogLuBy = value;
    }
}

// Danh mục loại ký hiệu hóa đơn NNT — bảng nguồn Mst_InvoiceNNTType (Const.Main.cs:1476-1481, port 1:1 Invoice_TempInvoice/LoadInvoiceTypeByTTType.cshtml)
public class MstInvoiceNntType : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string InvoiceNntTypeCode { get; set; } = "T"; // InvoiceNNTTypeCode — Mã ký hiệu (T/D/L/M/N/B/G/H)
    public string Desc { get; set; } = "";             // Desc — Mô tả loại hóa đơn theo TT78
    public string TtType { get; set; } = "TT78";       // TTType — Thông tư áp dụng (TT78/TT32)
    public string FlagActive { get; set; } = "1";      // FlagActive — Trạng thái kích hoạt
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// Nhật ký ký số & phát hành hàng loạt hóa đơn DMS — bảng nguồn OS_Invoice_InvoiceTemp / DemoESign (port 1:1 DMS_Invoice/Scripts.cshtml)
public class DmsSignLog : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int? DmsInvoiceId { get; set; }             // Liên kết DmsInvoices.Id
    public string OsDmsRefNo { get; set; } = "";       // OS_DMS_RefNo — Mã chứng từ gốc DMS
    public string InvoiceCode { get; set; } = "";      // InvoiceCode — Số tra cứu hóa đơn
    public string? Mst { get; set; }                   // MST — Mã số thuế đơn vị ký
    public string? SerialNumberCa { get; set; }        // SerialNumberCA — Số serial chứng thư số
    public string? CertSubject { get; set; }           // Subject — Chủ thể chứng thư số
    public string? MaTDiep { get; set; }               // MaTDiep — Mã thông điệp 200 sinh khi ký
    public string? FileBase64 { get; set; }            // FileBase64 — Dữ liệu XML hóa đơn đã ký
    public string? EmailSend { get; set; }             // EmailSend — Email người mua nhận hóa đơn
    public string SignStatus { get; set; } = "PENDING"; // SignStatus — PENDING / PROCESSING / FINISH / FAILED / NOTFOUND
    public string? MultiSignCode { get; set; }         // Trạng thái ký hàng loạt ("0"=Lỗi token, "1"=Thành công, "2"=Rút USB token)
    public string? DetailErr { get; set; }             // DetailErr — Thông báo chi tiết lỗi ký số
    public DateTime? SignedDate { get; set; }          // SignedDate — Thời điểm ký số
    public string? CreateBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Hàng đợi truyền nhận & thử lại thông điệp CQT / Hilo UAT (202/203/204/301) chuẩn TT78 2.1.0.
/// </summary>
public class TvanTransmissionQueueItem : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int? InvoiceId { get; set; }
    public int? NntId { get; set; }
    public string Mst { get; set; } = "";
    public string InvoiceCode { get; set; } = "";
    public string Symbol { get; set; } = "";
    public string InvoiceNo { get; set; } = "";
    /// <summary>Loại thông điệp gửi: 200 (Có mã), 203 (Không mã chuyển dữ liệu), 300 (TB 04/SS-HĐĐT).</summary>
    public string MessageType { get; set; } = "200";
    /// <summary>Mã kết quả phản hồi CQT/Hilo: 202, 203, 204, 301.</summary>
    public string ResponseCode { get; set; } = "202";
    public string MTDiep { get; set; } = "";
    public string HiloEndpoint { get; set; } = "https://tvandemo.hilo.com.vn/api/v2/tt78/transmit";
    public string Status { get; set; } = "QUEUED"; // QUEUED | RETRY_SCHEDULED | ACCEPTED | FAILED
    public int AttemptCount { get; set; }
    public int MaxAttempts { get; set; } = 3;
    public int LastHttpStatus { get; set; } = 200;
    public string? DigestSha256 { get; set; }
    public bool SignatureValid { get; set; } = true;
    public string? LastError { get; set; }
    public string? ResponseDetail { get; set; }
    public DateTime? NextRetryAt { get; set; }
    public DateTime? LastAttemptAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
