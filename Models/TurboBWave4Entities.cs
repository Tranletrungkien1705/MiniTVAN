using System.ComponentModel.DataAnnotations;

namespace MiniTVAN.Models;

/// <summary>
/// Hằng số lỗi chuẩn trích xuất trực tiếp từ Error.idN.TVAN.cs &amp; Error.DMS.Chain.cs (không bịa mã).
/// </summary>
public static class TurboBWave4Errors
{
    // Account / Sys_User
    public const string SysUserNotFound = "ErridNTVAN.Sys_User_CheckDB_UserCodeNotFound";
    public const string SysUserInvalidPassword = "ErridNTVAN.Sys_User_Login_InvalidPassword";
    public const string SysUserInvalidPasswordOld = "ErridNTVAN.Sys_User_ChangePassword_InvalidPasswordOld";
    public const string SysUserInvalidPasswordNew = "ErridNTVAN.Sys_User_ChangePassword_InvalidPasswordNew";
    public const string SysUserInvalidFlagBG = "ErridNTVAN.Sys_User_Login_InvalidFlagBG";

    // Invoice_license
    public const string InvoiceLicenseNotFound = "ErridNTVAN.Invoice_license_CheckDB_licenseNotFound";
    public const string InvoiceLicenseInvalidQty = "ErridNTVAN.Invoice_license_IncreaseQtyX_InvalidQty";

    // Invoice_TempGroup
    public const string InvoiceTempGroupNotFound = "ErridNTVAN.Invoice_TempGroup_CheckDB_InvoiceTGroupCodeNotFound";
    public const string InvoiceTempGroupExist = "ErridNTVAN.Invoice_TempGroup_CheckDB_InvoiceTGroupCodeExist";
    public const string InvoiceTempGroupInvalidCode = "ErridNTVAN.Invoice_TempGroup_Create_InvalidInvoiceTGroupCode";
    public const string InvoiceTempGroupInvalidName = "ErridNTVAN.Invoice_TempGroup_Create_InvalidInvoiceTGroupName";
    public const string InvoiceTempGroupInvalidVatType = "ErridNTVAN.Invoice_TempGroup_Create_InvalidVATType";
    public const string InvoiceTempGroupInvalidSpecPrdType = "ErridNTVAN.Invoice_TempGroup_Create_InvalidSpec_Prd_Type";

    // Hist_RegisterServices
    public const string HistRegisterNotFound = "ErridNTVAN.Hist_RegisterServices_CheckDB_HistIdNotFound";
    public const string HistRegisterExist = "ErridNTVAN.Hist_RegisterServices_CheckDB_OrganExist";
    public const string HistRegisterInvalidHtdk = "ErridNTVAN.Hist_RegisterServices_Invalid_HTDK";
    public const string HistRegisterInvalidLhdon = "ErridNTVAN.Hist_RegisterServices_Invalid_LHDon";
    public const string HistRegisterInvalidHthuc = "ErridNTVAN.Hist_RegisterServices_Invalid_HThuc";
    public const string HistRegisterInvalidPtghdon = "ErridNTVAN.Hist_RegisterServices_Invalid_PTGHDon";

    // Invoice_Invoice (ESign)
    public const string InvoiceNotFound = "ErridNTVAN.Invoice_Invoice_CheckDB_InvoiceNotFound";
    public const string InvoiceStatusNotMatched = "ErridNTVAN.Invoice_Invoice_CheckDB_CheckDB_InvoiceStatusNotMatched";
    public const string InvoiceSign60Day = "ErridNTVAN.Invoice_Invoice_Support_Sign60Day";

    // Mst_GuiTongHop (TD400 ESign)
    public const string MstGuiTongHopNotFound = "ErridNTVAN.Mst_GuiTongHop_CheckDB_GTHNotFound";
    public const string MstGuiTongHopExist = "ErridNTVAN.Mst_GuiTongHop_CheckDB_GTHExist";
    public const string MstGuiTongHopInvalidLkdLieu = "ErridNTVAN.Mst_GuiTongHop_Create_InvalidLKDLieu";

    // Invoice_TempInvoice (Issued ESign)
    public const string TempInvoiceNotFound = "ErridNTVAN.Invoice_TempInvoice_CheckDB_TempInvoiceNotFound";
    public const string TempInvoiceStatusNotMatched = "ErridNTVAN.Invoice_TempInvoice_CheckDB_StatusNotMatched";
    public const string TempInvoiceInvalidRange = "ErridNTVAN.Invoice_TempInvoice_IssuedX_InvalidEndInvoiceNoAndStatrInvoiceNo";
    public const string TempInvoiceInvalidEffDate = "ErridNTVAN.Invoice_TempInvoice_IssuedX_InvalidIEffDateStartAfterSysDate";
}

/// <summary>
/// Nhật ký đăng nhập hệ thống (port 1:1 Account/Login.cshtml — Sys_User).
/// </summary>
public class AccountSessionLog : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string UserCode { get; set; } = "";                // UserCodeLogin — Tên truy cập
    public string? MST { get; set; }                          // MST — Mã số thuế gắn với tài khoản
    public string? NetworkID { get; set; }                    // NetworkID — Mã mạng lưới
    public bool RememberMe { get; set; }                      // RememberMe — Nhớ mật khẩu
    public string? RedirectUrl { get; set; }                  // RedirectUrl — URL chuyển hướng sau đăng nhập
    public string? IpAddress { get; set; }                    // Địa chỉ IP đăng nhập
    public string? UserAgent { get; set; }                    // Trình duyệt
    public string Status { get; set; } = "SUCCESS";           // SUCCESS / FAILED
    public string? Message { get; set; }                      // Thông báo kết quả
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Yêu cầu quên / đặt lại mật khẩu (port 1:1 Account/Forget.cshtml &amp; Account/Reset.cshtml — Sys_User).
/// </summary>
public class AccountPasswordReset : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string ResetCode { get; set; } = "";               // Mã xác nhận đặt lại mật khẩu
    [Required]
    public string UserCode { get; set; } = "";                // UserCode — Mã người dùng
    [Required]
    public string Email { get; set; } = "";                   // Email — Email tài khoản
    public string? MST { get; set; }                          // MST — Mã số thuế xác nhận
    public string? RedirectUrl { get; set; }                  // RedirectUrl
    public string? IpAddress { get; set; }                    // IPAddress
    public string? MyHost { get; set; }                       // MyHost
    public string Status { get; set; } = "PENDING";           // PENDING / USED / EXPIRED
    public DateTime ExpiresAt { get; set; } = DateTime.UtcNow.AddHours(24);
    public DateTime? UsedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? StartDate { get; set; }                    // StartDate — Ngày bắt đầu hiệu lực
    public string? EndDate { get; set; }                      // EndDate — Ngày hết hạn hiệu lực
    public string? LogLUDTimeUTC { get; set; }                // LogLUDTimeUTC
    public string? LogLUBy { get; set; }                      // LogLUBy
}

/// <summary>
/// Yêu cầu hỗ trợ / liên hệ từ màn hình Home/Contact.cshtml.
/// </summary>
public class SupportContactTicket : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string TicketCode { get; set; } = "";              // Mã phiếu liên hệ
    [Required]
    public string FullName { get; set; } = "";                // Họ tên người liên hệ
    [Required]
    public string Email { get; set; } = "";                   // Email liên hệ
    public string? PhoneNo { get; set; }                      // Điện thoại
    public string? MST { get; set; }                          // MST đơn vị
    [Required]
    public string Subject { get; set; } = "";                 // Tiêu đề
    public string? Message { get; set; }                      // Nội dung yêu cầu
    public string Status { get; set; } = "OPEN";              // OPEN / IN_PROGRESS / RESOLVED
    public string? StartDate { get; set; }                    // StartDate — Ngày bắt đầu hiệu lực
    public string? EndDate { get; set; }                      // EndDate — Ngày hết hạn hiệu lực
    public string? LogLUDTimeUTC { get; set; }                // LogLUDTimeUTC
    public string? LogLUBy { get; set; }                      // LogLUBy
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Port 1:1 Invoice_licenseCreHist (Error.idN.TVAN.cs:732 &amp; Home/License.cshtml) — Lịch sử mua/cấp thêm License hóa đơn.
/// </summary>
public class InvoiceLicenseCreHist : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string MST { get; set; } = "";                     // MST — Mã số thuế đơn vị mua
    public string PackageCode { get; set; } = "";             // Mã gói (INIT / Q-200 / Q-500 / Q-1000)
    public string PackageName { get; set; } = "";             // Tên gói License
    public int Qty { get; set; }                              // Tổng số lượng hóa đơn cộng thêm
    public decimal UnitPrice { get; set; }                    // Đơn giá (VNĐ)
    public decimal TotalAmount { get; set; }                  // Tổng tiền chưa VAT (VNĐ)
    public string PaymentMethod { get; set; } = "CHUYEN_KHOAN"; // Kiểu thanh toán
    public string Status { get; set; } = "ACTIVE";            // ACTIVE / PENDING
    public string? StartDate { get; set; }                    // StartDate — Ngày bắt đầu hiệu lực
    public string? EndDate { get; set; }                      // EndDate — Ngày hết hạn hiệu lực
    public string? LogLUDTimeUTC { get; set; }                // LogLUDTimeUTC
    public string? LogLUBy { get; set; }                      // LogLUBy
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Port 1:1 idN.TVAN.Common/Models/Invoice_TempGroup.cs &amp; tblInvoice_TempGroup (Const.Main.cs:1464) — Nhóm loại mẫu hóa đơn.
/// </summary>
public class InvoiceTempGroup : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string InvoiceTGroupCode { get; set; } = "";       // InvoiceTGroupCode — Mã nhóm mẫu hóa đơn
    public string? MST { get; set; }                          // MST — Mã số thuế
    public string? NetworkID { get; set; }                    // NetworkID — Mã mạng lưới
    public string VATType { get; set; } = "1VAT";             // VATType — 1VAT / nVAT
    [Required]
    public string InvoiceTGroupName { get; set; } = "";       // InvoiceTGroupName — Tên loại mẫu
    public string? InvoiceTGroupBody { get; set; }            // InvoiceTGroupBody — HTML/JSON nội dung mẫu
    public string? FilePathThumbnail { get; set; }            // FilePathThumbnail — Ảnh logo/thumbnail
    public string SpecPrdType { get; set; } = "SPEC";         // Spec_Prd_Type — SPEC / PRODUCT_ID
    public string FlagActive { get; set; } = "1";             // FlagActive — Trạng thái ("1"/"0")
    public string TTType { get; set; } = "C";                 // TTType — Có mã ("C") / Không mã ("K")
    public string? StartDate { get; set; }                    // StartDate — Ngày bắt đầu hiệu lực
    public string? EndDate { get; set; }                      // EndDate — Ngày hết hạn hiệu lực
    public string? LogLUDTimeUTC { get; set; }                // LogLUDTimeUTC
    public string? LogLUBy { get; set; }                      // LogLUBy
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Port 1:1 idN.TVAN.Common/Models/Invoice_TempGroupField.cs — Trường tùy chỉnh gắn với nhóm mẫu hóa đơn.
/// </summary>
public class InvoiceTempGroupField : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string InvoiceTGroupCode { get; set; } = "";       // InvoiceTGroupCode
    [Required]
    public string DBFieldName { get; set; } = "";             // DBFieldName — Tên trường (InvoiceCF1 / InvoiceDCF1...)
    public string? NetworkID { get; set; }                    // NetworkID
    public string TCFType { get; set; } = "Master";           // TCFType — Master / Detail
    public string? DBPhysicalType { get; set; }               // DBPhysicalType — nvarchar / decimal...
    public string FlagActive { get; set; } = "1";             // FlagActive ("1"/"0")
    public string? StartDate { get; set; }                    // StartDate — Ngày bắt đầu hiệu lực
    public string? EndDate { get; set; }                      // EndDate — Ngày hết hạn hiệu lực
    public string? LogLUDTimeUTC { get; set; }                // LogLUDTimeUTC
    public string? LogLUBy { get; set; }                      // LogLUBy
}

/// <summary>
/// Port 1:1 idN.TVAN.Common/Models/Invoice_CustomField.cs — Trường tùy chỉnh hóa đơn (Master).
/// </summary>
public class InvoiceCustomField : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string InvoiceCustomFieldCode { get; set; } = "";  // InvoiceCustomFieldCode
    public string? NetworkID { get; set; }                    // NetworkID
    public string InvoiceCustomFieldName { get; set; } = "";  // InvoiceCustomFieldName
    public string? DBPhysicalType { get; set; } = "nvarchar"; // DBPhysicalType
    public string FlagActive { get; set; } = "1";             // FlagActive
    public string? StartDate { get; set; }                    // StartDate — Ngày bắt đầu hiệu lực
    public string? EndDate { get; set; }                      // EndDate — Ngày hết hạn hiệu lực
    public string? LogLUDTimeUTC { get; set; }                // LogLUDTimeUTC
    public string? LogLUBy { get; set; }                      // LogLUBy
}

/// <summary>
/// Port 1:1 idN.TVAN.Common/Models/Invoice_DtlCustomField.cs — Trường tùy chỉnh hàng hóa (Detail).
/// </summary>
public class InvoiceDtlCustomField : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string InvoiceDtlCustomFieldCode { get; set; } = ""; // InvoiceDtlCustomFieldCode
    public string? NetworkID { get; set; }                      // NetworkID
    public string InvoiceDtlCustomFieldName { get; set; } = ""; // InvoiceDtlCustomFieldName
    public string? DBPhysicalType { get; set; } = "nvarchar";   // DBPhysicalType
    public string FlagActive { get; set; } = "1";               // FlagActive
    public string? LogLUDTimeUTC { get; set; }                  // LogLUDTimeUTC
    public string? LogLUBy { get; set; }                        // LogLUBy
}

/// <summary>
/// Port 1:1 idN.TVAN.Common/Models/TDiepTCT/Hist_RegisterServices.cs &amp; TblHist_RegisterServices (Const.Main.cs:672) — Lịch sử tờ khai 01/ĐKTĐ-HĐĐT (TD100).
/// </summary>
public class HistRegisterService : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string HistID { get; set; } = "";                  // HistID — Mã hồ sơ đăng ký dịch vụ
    [Required]
    public string MST { get; set; } = "";                     // MST — Mã số thuế NNT
    public string NGui { get; set; } = "";                    // NGui — Ngày gửi (yyyy-MM-dd)
    public string HTDK { get; set; } = "1";                   // HTDK — Hình thức đăng ký ("1": Thêm mới, "2": Thay đổi thông tin)
    public string LHDon { get; set; } = "01GTKT";             // LHDon — Loại hóa đơn đăng ký
    public string HThuc { get; set; } = "1";                  // HThuc — Hình thức hóa đơn ("1": Có mã, "2": Không mã)
    public string CMa { get; set; } = "1";                    // CMa — Có mã của CQT ("1"/"0")
    public string CMTMTTien { get; set; } = "0";              // CMTMTTien — Có mã khởi tạo từ máy tính tiền ("1"/"0")
    public string KCMa { get; set; } = "0";                   // KCMa — Không có mã ("1"/"0")
    public string PTGHDon { get; set; } = "1";                // PTGHDon — Phương thức gửi hóa đơn ("1": Đầy đủ, "2": Tổng hợp)
    public string? MTDiep { get; set; }                       // MTDiep — Mã thông điệp
    public string MLTDiep { get; set; } = "100";              // MLTDiep — Mã loại thông điệp (100/102/103)
    public string? MCCQT { get; set; }                        // MCCQT — Mã của CQT
    public string? KQua { get; set; }                         // KQua — Kết quả CQT
    public string? MLoi { get; set; }                         // MLoi — Mã lỗi CQT
    public string? HDXLy { get; set; }                        // HDXLy — Hướng dẫn xử lý
    public string? GChu { get; set; }                         // GChu — Ghi chú
    public string? MTa { get; set; }                          // MTa — Mô tả
    public string TThai { get; set; } = "SENT";               // TThai — Trạng thái (DRAFT/SENT/ACCEPTED/REJECTED)
    public string? TCTRefNo { get; set; }                     // TCTRefNo — Mã tham chiếu TCT
    public string? XmlBase64 { get; set; }                    // XmlBase64 — XML TD100 đã ký (Base64)
    public string? SerialNumberCA { get; set; }               // Serial chứng thư số ký
    public string SignMode { get; set; } = "CLIENT_TOKEN";    // CLIENT_TOKEN / SERVER_HSM
    public string? TCTTiepNhan { get; set; }                  // TCTTiepNhan
    public string? TCTChapNhan { get; set; }                  // TCTChapNhan
    public string? TCTMessage { get; set; }                   // TCTMessage
    public string? UpdDTime { get; set; }                     // UpdDTime
    public string? UpdBy { get; set; }                        // UpdBy
    public string? StartDate { get; set; }                    // StartDate — Ngày bắt đầu hiệu lực
    public string? EndDate { get; set; }                      // EndDate — Ngày hết hạn hiệu lực
    public string? LogLUDTimeUTC { get; set; }                // LogLUDTimeUTC
    public string? LogLUBy { get; set; }                      // LogLUBy
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Port 1:1 idN.TVAN.Common/Models/TDiepTCT/Mst_GuiTongHop.cs &amp; TblMst_GuiTongHop (Const.Main.cs:653) — Tờ khai Bảng tổng hợp dữ liệu HĐĐT (TD400).
/// </summary>
public class MstGuiTongHop : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string SBTHDLieu { get; set; } = "";               // SBTHDLieu — Số bảng tổng hợp dữ liệu (unique)
    [Required]
    public string LKDLieu { get; set; } = "N";                // LKDLieu — Loại kỳ dữ liệu (N/T/Q)
    [Required]
    public string KDLieu { get; set; } = "";                  // KDLieu — Kỳ dữ liệu
    public string BSLThu { get; set; } = "0";                 // BSLThu — Bổ sung lần thứ
    public string? NntOrgID { get; set; }                     // OrgID — Mã đơn vị NNT
    public string PBan { get; set; } = "2.0.0";               // PBan — Phiên bản XML
    public string MSo { get; set; } = "01/TH-HĐĐT";           // MSo — Mẫu số bảng tổng hợp
    public string Ten { get; set; } = "Bảng tổng hợp dữ liệu hóa đơn điện tử"; // Ten — Tên bảng tổng hợp
    public string LDau { get; set; } = "1";                   // LDau — Lần đầu ("1"/"0")
    public string? TNNT { get; set; }                         // TNNT — Tên NNT
    public string MST { get; set; } = "";                     // MST — Mã số thuế NNT
    public string NLap { get; set; } = "";                    // NLap — Ngày lập (yyyy-MM-dd)
    public string HDDIn { get; set; } = "0";                  // HDDIn — 0: HĐĐT, 1: Đặt in
    public string LHHoa { get; set; } = "9";                  // LHHoa — 1: Xăng dầu, 2: Vận tải HK, 9: Khác
    public string? XMLFileSpec { get; set; }                  // XMLFileSpec — Base64 XML TD400 đã ký
    public string? SerialNumberCA { get; set; }               // Serial chứng thư số ký
    public string SignMode { get; set; } = "CLIENT_TOKEN";    // CLIENT_TOKEN / SERVER_HSM
    public string MessageStatus { get; set; } = "SENT";       // MessageStatus — SENT / ACCEPTED / REJECTED
    public string? MessageSentCode { get; set; }              // MessageSentCode — Mã thông điệp gửi đi
    public string MaTDiep { get; set; } = "400";              // MaTDiep — 400
    public string? StartDate { get; set; }                    // StartDate — Ngày bắt đầu hiệu lực
    public string? EndDate { get; set; }                      // EndDate — Ngày hết hạn hiệu lực
    public string? LogLUDTimeUTC { get; set; }                // LogLUDTimeUTC
    public string? LogLUBy { get; set; }                      // LogLUBy
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// ===== DTOs & Partial Patch Models (anti-wipe) =====

public class AccountLoginReq
{
    public string? UserCodeLogin { get; set; }
    public string? PasswordLogin { get; set; }
    public bool RememberMe { get; set; }
    public string? RedirectUrl { get; set; }
}

public class AccountForgetReq
{
    public string? Email { get; set; }
    public string? MST { get; set; }
    public string? RedirectUrl { get; set; }
    public string? IpAddress { get; set; }
    public string? MyHost { get; set; }
}

public class AccountResetReq
{
    public string? Email { get; set; }
    public string? ResetCode { get; set; }
    public string? PasswordNew { get; set; }
    public string? PasswordConfirm { get; set; }
    public string? RedirectUrl { get; set; }
    public string? IpAddress { get; set; }
    public string? MyHost { get; set; }
}

public class SupportContactReq
{
    public string? FullName { get; set; }
    public string? Email { get; set; }
    public string? PhoneNo { get; set; }
    public string? MST { get; set; }
    public string? Subject { get; set; }
    public string? Message { get; set; }
}

public class SupportContactPatch
{
    public string? FullName { get; set; }
    public string? PhoneNo { get; set; }
    public string? Subject { get; set; }
    public string? Message { get; set; }
    public string? Status { get; set; }
}

public class BuyLicenseReq
{
    public string? MST { get; set; }
    public int InitQty { get; set; }
    public int Q200Qty { get; set; }
    public int Q500Qty { get; set; }
    public int Q1000Qty { get; set; }
    public int? DirectQty { get; set; }
    public string? PaymentMethod { get; set; }
}

public class InvoiceTempGroupReq
{
    public string? InvoiceTGroupCode { get; set; }
    public string? MST { get; set; }
    public string? VATType { get; set; }
    public string? InvoiceTGroupName { get; set; }
    public string? InvoiceTGroupBody { get; set; }
    public string? FilePathThumbnail { get; set; }
    public string? SpecPrdType { get; set; }
    public string? FlagActive { get; set; }
    public string? TTType { get; set; }
    public List<InvoiceTempGroupFieldItem>? Fields { get; set; }
}

public class InvoiceTempGroupFieldItem
{
    public string DBFieldName { get; set; } = "";
    public string TCFType { get; set; } = "Master";
    public string? DBPhysicalType { get; set; }
}

public class InvoiceTempGroupPatch
{
    public string? MST { get; set; }
    public string? VATType { get; set; }
    public string? InvoiceTGroupName { get; set; }
    public string? InvoiceTGroupBody { get; set; }
    public string? FilePathThumbnail { get; set; }
    public string? SpecPrdType { get; set; }
    public string? FlagActive { get; set; }
    public string? TTType { get; set; }
}

public class HistRegisterServiceReq
{
    public string? HistID { get; set; }
    public string? MST { get; set; }
    public string? NGui { get; set; }
    public string? HTDK { get; set; }
    public string? LHDon { get; set; }
    public string? HThuc { get; set; }
    public string? CMa { get; set; }
    public string? CMTMTTien { get; set; }
    public string? KCMa { get; set; }
    public string? PTGHDon { get; set; }
    public string? GChu { get; set; }
    public string? MTa { get; set; }
    public string? XmlBase64 { get; set; }
    public string? SerialNumberCA { get; set; }
    public string? SignMode { get; set; }
    public string? CtsPath { get; set; }
    public string? CtsPwd { get; set; }
}

public class HistRegisterServicePatch
{
    public string? HTDK { get; set; }
    public string? LHDon { get; set; }
    public string? HThuc { get; set; }
    public string? CMa { get; set; }
    public string? CMTMTTien { get; set; }
    public string? KCMa { get; set; }
    public string? PTGHDon { get; set; }
    public string? KQua { get; set; }
    public string? TThai { get; set; }
    public string? GChu { get; set; }
    public string? MTa { get; set; }
    public string? XmlBase64 { get; set; }
}

public class InvoiceESignReq
{
    public string? InvoiceCode { get; set; }
    public DateTime? SignedDate { get; set; }
    public string? SerialNumberCA { get; set; }
    public string? SignMode { get; set; }
    public string? EmailSend { get; set; }
    public string? XmlSignedBase64 { get; set; }
    public string? CtsPath { get; set; }
    public string? CtsPwd { get; set; }
}

public class Td400ESignReq
{
    public string? SBTHDLieu { get; set; }
    public string? LKDLieu { get; set; }
    public string? KDLieu { get; set; }
    public string? BSLThu { get; set; }
    public string? MST { get; set; }
    public string? TNNT { get; set; }
    public string? NLap { get; set; }
    public string? HDDIn { get; set; }
    public string? LHHoa { get; set; }
    public string? LDau { get; set; }
    public string? XMLFileSpec { get; set; }
    public string? SerialNumberCA { get; set; }
    public string? SignMode { get; set; }
    public string? CtsPath { get; set; }
    public string? CtsPwd { get; set; }
}

public class MstGuiTongHopPatch
{
    public string? LKDLieu { get; set; }
    public string? KDLieu { get; set; }
    public string? BSLThu { get; set; }
    public string? NLap { get; set; }
    public string? HDDIn { get; set; }
    public string? LHHoa { get; set; }
    public string? MessageStatus { get; set; }
    public string? XMLFileSpec { get; set; }
}

public class TempInvoiceIssuedESignReq
{
    public string? TInvoiceCode { get; set; }
    public DateTime? EffDateStart { get; set; }
    public string? SerialNumberCA { get; set; }
}

public class HomeAboutViewModel
{
    public string MST { get; set; } = "";
    public string Datetime { get; set; } = "";
    public InvoiceLicense? License { get; set; }
    public List<RptInvoiceForDashboard> Reports { get; set; } = new();
    public string DoanhThuNgay { get; set; } = "0";
    public string DoanhThuThang { get; set; } = "0";
    public string DoanhThuQuy { get; set; } = "0";
    public string DoanhThuNam { get; set; } = "0";
    public string HoaDonTaoTrongNgay { get; set; } = "0";
    public string HoaDonChoKy { get; set; } = "0";
    public string HoaDonTrongNgay { get; set; } = "0";
    public string HoaDonTrongThang { get; set; } = "0";
    public string HoaDonTrongQuy { get; set; } = "0";
    public string HoaDonTrongNam { get; set; } = "0";
    public int TotalQty { get; set; }
    public int TotalQtyIssued { get; set; }
    public int TotalQtyUsed { get; set; }
    public int TotalQtyRemain { get; set; }
}

public class HomeLicenseViewModel
{
    public string MST { get; set; } = "";
    public InvoiceLicense? License { get; set; }
    public List<TempInvoice> TempInvoices { get; set; } = new();
    public List<InvoiceLicenseCreHist> History { get; set; } = new();
    public int Total { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public int TotalPages { get; set; } = 1;
}
