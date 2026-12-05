using System.ComponentModel.DataAnnotations;

namespace MiniTVAN.Models;

/// <summary>
/// Hằng số lỗi chuẩn từ Biz LIVE (idN.TVAN.Biz/InvoiceHub.cs, Master.cs, Notify.cs) cho Wave 2.
/// </summary>
public static class TurboBWave2Errors
{
    public const string MstGuiTongHopInfoNotFound = "ErridNTVAN.Mst_GuiTongHopInfo_CheckDB_GTHNotFound";
    public const string MstGuiTongHopInfoExist = "ErridNTVAN.Mst_GuiTongHopInfo_CheckDB_GTHExist";
    public const string MapUserInNotifyTypeInvalid = "ErridNTVAN.Map_UserInNotifyType_SaveX_Input_InvoiceTblInvalid";
    public const string NotifyDtlNotFound = "ErridNTVAN.Notify_NotifyDtl_CheckDB_NotifyNoNotFound";
    public const string NotifyDtlExist = "ErridNTVAN.Notify_NotifyDtl_CheckDB_NotifyNoExist";
}

/// <summary>
/// Port 1:1 idN.TVAN.Common/Models/Mst_Dealer.cs — Danh mục đại lý (dùng cho lọc ListNNT.cshtml).
/// </summary>
public class MstDealer : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string DLCode { get; set; } = "";                // DLCode — Mã đại lý
    public string? DLCodeParent { get; set; }               // DLCodeParent — Mã đại lý cha
    public string? NetworkID { get; set; }                  // NetworkID — Mã mạng lưới
    public string? DLBUCode { get; set; }                   // DLBUCode — Mã đơn vị đại lý
    public string? DLBUPattern { get; set; }                // DLBUPattern — Mẫu phân cấp
    public string? DLLevel { get; set; }                    // DLLevel — Cấp đại lý
    public string? ProvinceCode { get; set; }               // ProvinceCode — Mã tỉnh/thành phố
    public string DLName { get; set; } = "";                // DLName — Tên đại lý
    public string? DLType { get; set; }                     // DLType — Loại đại lý
    public string? DLAddress { get; set; }                  // DLAddress — Địa chỉ đại lý
    public string? DLPresentBy { get; set; }                // DLPresentBy — Người đại diện
    public string? DLGovIDNumber { get; set; }              // DLGovIDNumber — Số giấy tờ người đại diện
    public string? DLEmail { get; set; }                    // DLEmail — Email đại lý
    public string? DLPhoneNo { get; set; }                  // DLPhoneNo — Số điện thoại đại lý
    public string FlagActive { get; set; } = "1";           // FlagActive — Cờ hoạt động ("1"/"0")
    public string? LogLUDTimeUTC { get; set; }              // LogLUDTimeUTC — Thời điểm cập nhật cuối
    public string? LogLUBy { get; set; }                    // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Port 1:1 idN.TVAN.Web/Views/Mst_NNT/StopService.cshtml &amp; CKS.cshtml — Hồ sơ đăng ký ngừng sử dụng dịch vụ T-VAN (Mẫu 03-ĐK/T-VAN).
/// </summary>
public class NntServiceStopRequest : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string MST { get; set; } = "";                   // MST — Mã số thuế người nộp thuế
    public string? NNTFullName { get; set; }                // NNTFullName — Tên người nộp thuế
    public string? GovTaxName { get; set; }                 // mgt_GovTaxName — Cơ quan thuế quản lý
    public string ServiceStopReason { get; set; } = "1";    // ServiceStopReason — Mã lý do ngừng ("1".."4")
    public string ServiceStopDetails { get; set; } = "";    // ServiceStopDetails — Chi tiết lý do ngừng dịch vụ
    public string ReqStopDate { get; set; } = "";           // ReqStopDate — Ngày đề nghị ngừng (yyyy-MM-dd)
    public string? XmlContent { get; set; }                 // Nội dung XML tờ khai 03-ĐK/T-VAN trước ký
    public string? ContentSigned { get; set; }              // ContentSigned — Nội dung XML đã ký số
    public string? SignatureSerial { get; set; }            // Serial chứng thư số ký nộp
    public string Status { get; set; } = "DRAFT";           // Trạng thái: DRAFT / SIGNED / SUBMITTED
    public string? LogLUDTimeUTC { get; set; }              // LogLUDTimeUTC
    public string? LogLUBy { get; set; }                    // LogLUBy
}

/// <summary>
/// Port 1:1 idN.TVAN.Common/Models/TDiepTCT/Mst_GuiTongHopInfo.cs — Log truyền nhận dữ liệu bảng tổng hợp với TCT (ShowModalLogTruyenNhan.cshtml).
/// </summary>
public class MstGuiTongHopInfo : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string LKDLieu { get; set; } = "N";              // LKDLieu — Loại kỳ dữ liệu (N/T/Q)
    [Required]
    public string KDLieu { get; set; } = "";                // KDLieu — Kỳ dữ liệu
    public string BSLThu { get; set; } = "0";               // BSLThu — Bổ sung lần thứ
    public string? NntOrgID { get; set; }                   // OrgID — Mã đơn vị NNT (tránh trùng cột OrgId tenant)
    [Required]
    public string MessageSentCode { get; set; } = "";       // MessageSentCode — Mã thông điệp TGGP gửi đi
    public string? XMLFilePath { get; set; }                // XMLFilePath — Đường dẫn file XML gửi
    public string? MessageTCTNCode { get; set; }            // MessageTCTNCode — Mã thông điệp tổ chức truyền nhận (TCNT)
    public string? XMLTCTNPath { get; set; }                // XMLTCTNPath — Đường dẫn XML phản hồi TCNT
    public string MessageStatus { get; set; } = "SENT";     // MessageStatus — Trạng thái truyền nhận
    public string? MessageTCTCode { get; set; }             // MessageTCTCode — Mã Tổng cục Thuế trả về
    public string? MessageReplyCode { get; set; }           // MessageReplyCode — Mã thông điệp TCT phản hồi
    public string? ReplyXMLPath { get; set; }               // ReplyXMLPath — Đường dẫn file XML TCT trả lời
    public string? Remark { get; set; }                     // Remark — Ghi chú
    public string? LogLUDTimeUTC { get; set; }              // LogLUDTimeUTC
    public string? LogLUBy { get; set; }                    // LogLUBy
}

/// <summary>
/// Port 1:1 idN.TVAN.Common/Models/Notify/Mst_NotifyType.cs — Danh mục loại thông báo (BindDataMap_UserInNotifyType.cshtml).
/// </summary>
public class MstNotifyType : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string NotifyType { get; set; } = "";            // NotifyType — Mã loại thông báo
    public string NotifyDesc { get; set; } = "";            // NotifyDesc — Mô tả loại thông báo
    public string DefaultActive { get; set; } = "1";        // DefaultActive — Mặc định kích hoạt ("1"/"0")
    public string? LogLUDTimeUTC { get; set; }              // LogLUDTimeUTC
    public string? LogLUBy { get; set; }                    // LogLUBy
}

/// <summary>
/// Port 1:1 idN.TVAN.Common/Models/Notify/Mst_ManageNotify.cs — Người dùng quản lý nhận thông báo.
/// </summary>
public class MstManageNotify : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string UserCode { get; set; } = "";              // UserCode — Mã người dùng
    public string UserName { get; set; } = "";              // UserName — Tên người dùng
    public string? LogLUDTimeUTC { get; set; }              // LogLUDTimeUTC
    public string? LogLUBy { get; set; }                    // LogLUBy
}

/// <summary>
/// Port 1:1 idN.TVAN.Common/Models/Notify/Map_UserInNotifyType.cs — Phân quyền người dùng nhận loại thông báo.
/// </summary>
public class MapUserInNotifyType : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string UserCode { get; set; } = "";              // UserCode — Mã người dùng
    [Required]
    public string NotifyType { get; set; } = "";            // NotifyType — Mã loại thông báo
    public string FlagNotify { get; set; } = "0";           // FlagNotify — Cờ nhận thông báo ("1"/"0")
    public string? LogLUDTimeUTC { get; set; }              // LogLUDTimeUTC
    public string? LogLUBy { get; set; }                    // LogLUBy
}

/// <summary>
/// Port 1:1 idN.TVAN.Common/Models/Notify_NotifyDtl.cs — Chi tiết thông báo gửi tới người dùng (LoadData_NotifyDtl.cshtml).
/// </summary>
public class NotifyNotifyDtl : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string NotifyNo { get; set; } = "";              // NotifyNo — Mã thông báo
    [Required]
    public string UserCode { get; set; } = "";              // UserCode — Người nhận thông báo
    public string CreateDTimeUTC { get; set; } = "";        // CreateDTimeUTC — Thời điểm tạo UTC
    public string? CreateBy { get; set; }                   // CreateBy — Người tạo
    public string FlagRead { get; set; } = "0";             // FlagRead — Đã đọc ("1") / Chưa đọc ("0")
    public string FlagActive { get; set; } = "1";           // FlagActive — Cờ hiệu lực ("1"/"0")
    public string? LogLUDTimeUTC { get; set; }              // LogLUDTimeUTC
    public string? LogLUBy { get; set; }                    // LogLUBy
    public string NnNotifyDesc { get; set; } = "";          // nn_NotifyDesc — Nội dung thông báo
    public string? NnEffDateStart { get; set; }             // nn_EffDateStart — Ngày hiệu lực từ
    public string? NnEffDateEnd { get; set; }               // nn_EffDateEnd — Ngày hiệu lực đến
}

/// <summary>
/// Port 1:1 idN.TVAN.Web/Views/Notification/Setting.cshtml &amp; NotificationController.cs — Cấu hình thông báo người dùng.
/// </summary>
public class UserNotificationSetting : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    public string UserCode { get; set; } = "admin@dongdo.vn"; // Mã người dùng cấu hình
    public long UserId { get; set; }                        // UserId — ID người dùng Inos
    public string? NetworkId { get; set; }                  // NetworkId — Mã mạng lưới
    public bool Sound { get; set; } = true;                 // Sound — Âm thanh thông báo
    public bool Popup { get; set; } = true;                 // Popup — Hiển thị popup thông báo
    public string? LogLUDTimeUTC { get; set; }              // LogLUDTimeUTC
    public string? LogLUBy { get; set; }                    // LogLUBy

    public List<UserNotificationSettingItem> Items { get; set; } = new();
}

/// <summary>
/// Port 1:1 NotificationSettingItem — Cấu hình chi tiết từng loại / solution thông báo (Notification/Setting.cshtml).
/// </summary>
public class UserNotificationSettingItem : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int SettingId { get; set; }
    public UserNotificationSetting? Setting { get; set; }

    public string SolutionCode { get; set; } = "";          // SolutionCode — Mã phân hệ (HDDT / System...)
    public string SolutionName { get; set; } = "";          // SolutionName — Tên hiển thị
    public string TypeCode { get; set; } = "";              // TypeCode — Mã loại sự kiện thông báo
    public string? Description { get; set; }                // Description — Mô tả
    public bool Enable { get; set; } = true;                // Enable — Bật/tắt thông báo
}

/// <summary>
/// Port 1:1 idN.TVAN.Common/Models/Rpt_InvoiceForDashboard.cs — Dữ liệu tổng hợp Dashboard (DashboardSummary.cshtml).
/// </summary>
public class RptInvoiceForDashboard : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    public string MST { get; set; } = "";                   // MST — Mã số thuế
    public string ReportType { get; set; } = "";            // ReportType — InvoiceInvoiceDate / Month / Quarter / Year / InvoiceCreateDate / InvoicePending
    public decimal TotalAmontAfterVAT { get; set; }         // TotalAmontAfterVAT — Tổng tiền sau VAT
    public int TotalQtyInvoice { get; set; }                // TotalQtyInvoice — Tổng số hóa đơn
    public int TotalQty { get; set; }                       // TotalQty — Tổng SL đã mua
    public int TotalQtyIssued { get; set; }                 // TotalQtyIssued — SL đã phát hành
    public int TotalQtyUsed { get; set; }                   // TotalQtyUsed — SL đã sử dụng
    public int TotalQtyCancel { get; set; }                 // TotalQtyCancel — SL đã hủy
    public int QtyRemain { get; set; }                      // QtyRemain — SL còn lại
}
