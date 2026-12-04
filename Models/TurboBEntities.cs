using System.ComponentModel.DataAnnotations;

namespace MiniTVAN.Models;

/// <summary>
/// Hằng số lỗi trích xuất trực tiếp từ Error.idN.TVAN.cs & Error.idN.TVANReportServer.cs (không bịa mã).
/// </summary>
public static class TurboBErrors
{
    public const string InvalidLKDLieu = "ErridNTVAN.Mst_GuiTongHop_Create_InvalidLKDLieu";
    public const string GthNotFound = "ErridNTVAN.Mst_GuiTongHop_CheckDB_GTHNotFound";
    public const string RptSummaryInvalidMonth = "ErridNTVAN.RptSv_Rpt_InvoiceSummary_01_Add_InvalidMonth";
    public const string RptSummaryInvalidMst = "ErridNTVAN.RptSv_Rpt_InvoiceSummary_01_Add_InvalidMST";
    public const string RptSummaryInvalidFormNo = "ErridNTVAN.RptSv_Rpt_InvoiceSummary_01_Add_InvalidFormNo";
    public const string RptSummaryInvalidSign = "ErridNTVAN.RptSv_Rpt_InvoiceSummary_01_Add_InvalidSign";
    public const string RptSummaryMonthExist = "ErridNTVAN.RptSv_Rpt_InvoiceSummary_01_CheckDB_MonthExist";
    public const string RptSummaryMonthNotFound = "ErridNTVAN.RptSv_Rpt_InvoiceSummary_01_CheckDB_MonthNotFound";
    public const string SysAccessInputNotFound = "ErridNTVAN.RptSv_Sys_Access_Save_InputTblDtlNotFound";
    public const string SysUserInvalidPasswordOld = "ErridNTVAN.Sys_User_ChangePassword_InvalidPasswordOld";
    public const string SysUserInvalidPasswordNew = "ErridNTVAN.Sys_User_ChangePassword_InvalidPasswordNew";
}

public static class InvoiceGthStatuses
{
    public const string Moi = "0";
    public const string Huy = "1";
    public const string DieuChinh = "2";
    public const string ThayThe = "3";
    public const string GiaiTrinh = "4";
    public const string SaiSotTongHop = "5";

    public static string Label(string? code) => code?.Trim() switch
    {
        Moi => "Mới",
        Huy => "Huỷ",
        DieuChinh => "Điều chỉnh",
        ThayThe => "Thay thế",
        GiaiTrinh => "Giải trình",
        SaiSotTongHop => "Sai sót do tổng hợp",
        _ => code ?? ""
    };
}

/// <summary>
/// Port 1:1 idN.TVAN.Common/Models/TDiepTCT/InvoiceGTH.cs — Bảng dữ liệu hóa đơn gửi tổng hợp (BindData_InvoiceGTH.cshtml).
/// </summary>
public class InvoiceGthItem : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string Mst { get; set; } = "";                     // MST đơn vị gửi bảng tổng hợp
    public string LKDLieu { get; set; } = "N";                // Loại kỳ dữ liệu: N (Ngày) / T (Tháng) / Q (Quý)
    public string KDLieu { get; set; } = "";                  // Kỳ dữ liệu (yyyy-MM-dd, MM/yyyy, 1/2026...)
    public string BSLThu { get; set; } = "0";                 // Bổ sung lần thứ

    // 26 cột canonical từ InvoiceGTH.cs
    public string InvoiceCode { get; set; } = "";             // Mã tra cứu
    public string? Sign { get; set; }                         // Ký hiệu
    public string? FormNo { get; set; }                       // Mẫu số
    public string? InvoiceNo { get; set; }                    // Số Hóa đơn
    public string? InvoiceDateUTC { get; set; }               // Ngày Hóa đơn
    public string? CustomerNNTBuyerName { get; set; }         // Tên Khách Hàng
    public string? CustomerNNTCode { get; set; }              // Mã Khách Hàng
    public string? CustomerMST { get; set; }                  // Mã số Thuế khách hàng
    public string? IidtlSpecCode { get; set; }                // iidtl_SpecCode — Mã hàng hóa
    public string? IidtlSpecName { get; set; }                // iidtl_SpecName — Tên Hàng Hóa
    public string? IidtlUnitName { get; set; }                // iidtl_UnitName — Đơn vị tính
    public decimal IidtlQty { get; set; }                     // iidtl_Qty — Số lượng
    public decimal TotalValInvoice { get; set; }              // TotalValInvoice — Tổng tiền hàng
    public string? VATDesc { get; set; }                      // VATDesc — Thuế suất
    public decimal TotalValVAT { get; set; }                  // TotalValVAT — Tổng tiền Thuế
    public decimal TotalValPmt { get; set; }                  // TotalValPmt — Tổng tiền thanh toán
    public string TThai { get; set; } = "0";                  // Trạng thái: 0..5
    public string? LHDCLQuan { get; set; }                    // Loại hóa đơn gốc
    public string? IiRefSign { get; set; }                    // iiRef_Sign — Ký hiệu hóa đơn gốc
    public string? IiRefFormNo { get; set; }                  // iiRef_FormNo — Mẫu số hóa đơn gốc
    public string? IiRefInvoiceNo { get; set; }               // iiRef_InvoiceNo — Số hóa đơn gốc
    public string? LKDLieuDC { get; set; }                    // LKDlieu Điều chỉnh
    public string? KDLieuDC { get; set; }                     // DLieu Điều chỉnh
    public string? SoThongBao { get; set; }                   // Số thông báo
    public string? NgayThongBao { get; set; }                 // Ngày thông báo
    public string? Remark { get; set; }                       // Ghi chú

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

/// <summary>
/// Port 1:1 idN.TVAN.Common/Models/Sys_User.cs & TblSys_User (Const.Main.cs:381-403) — Người dùng hệ thống.
/// </summary>
public class SysUserAccount : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string UserCode { get; set; } = "";                // UserCode — Mã người dùng / email đăng nhập
    public string? NetworkID { get; set; }                    // NetworkID
    public string UserName { get; set; } = "";                // UserName — Tên người dùng
    public string UserPasswordHash { get; set; } = "";        // UserPassword — Mật khẩu đã băm
    public string? PhoneNo { get; set; }                      // PhoneNo
    public string? EMail { get; set; }                        // EMail
    public string? MST { get; set; }                          // MST
    public string? OrganCode { get; set; }                    // OrganCode
    public string? DepartmentCode { get; set; }               // DepartmentCode
    public string? Position { get; set; }                     // Position
    public string? UUID { get; set; }                         // UUID
    public string FlagDLAdmin { get; set; } = "0";            // FlagDLAdmin
    public string FlagSysAdmin { get; set; } = "0";           // FlagSysAdmin
    public string FlagNNTAdmin { get; set; } = "0";           // FlagNNTAdmin
    public string FlagActive { get; set; } = "1";             // FlagActive
    public string FlagBG { get; set; } = "0";                 // FlagBG
    public string? ACId { get; set; }                         // ACId
    public string? ACAvatar { get; set; }                     // ACAvatar
    public string? ACEmail { get; set; }                      // ACEmail
    public string? ACLanguage { get; set; }                   // ACLanguage
    public string? ACName { get; set; }                       // ACName
    public string? ACPhone { get; set; }                      // ACPhone
    public string? ACTimeZone { get; set; }                   // ACTimeZone
    public string? MoOrganCode { get; set; }                  // mo_OrganCode
    public string? MoOrganName { get; set; }                  // mo_OrganName
    public string? MdeptDepartmentCode { get; set; }          // mdept_DepartmentCode
    public string? MdeptDepartmentName { get; set; }          // mdept_DepartmentName
    public string? MnntOrgID { get; set; }                    // mnnt_OrgID
    public string? CustomerCodeSys { get; set; }              // CustomerCodeSys
    public string? LogLUDTimeUTC { get; set; }                // LogLUDTimeUTC
    public string? LogLUBy { get; set; }                      // LogLUBy
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Port 1:1 idN.TVAN.Common/Models/Sys_Group.cs — Nhóm người dùng.
/// </summary>
public class SysGroup : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string GroupCode { get; set; } = "";               // GroupCode — Mã nhóm
    public string GroupName { get; set; } = "";               // GroupName — Tên nhóm
    public string FlagActive { get; set; } = "1";             // FlagActive
    public string? MST { get; set; }                          // MST
    public string? LogLUDTimeUTC { get; set; }                // LogLUDTimeUTC
    public string? LogLUBy { get; set; }                      // LogLUBy
}

/// <summary>
/// Port 1:1 idN.TVAN.Common/Models/Sys_Object.cs — Đối tượng phân quyền (MENU / BUTTON / FUNC).
/// </summary>
public class SysObject : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ObjectCode { get; set; } = "";              // ObjectCode
    public string ObjectName { get; set; } = "";              // ObjectName
    public string? ServiceCode { get; set; }                  // ServiceCode
    public string ObjectType { get; set; } = "FUNC";          // ObjectType: MENU / BUTTON / FUNC
    public string FlagExecModal { get; set; } = "0";          // FlagExecModal
    public string FlagActive { get; set; } = "1";             // FlagActive
    public string? LogLUDTimeUTC { get; set; }                // LogLUDTimeUTC
    public string? LogLUBy { get; set; }                      // LogLUBy
}

/// <summary>
/// Port 1:1 idN.TVAN.Common/Models/Sys_Access.cs — Phân quyền nhóm -> đối tượng.
/// </summary>
public class SysAccess : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string GroupCode { get; set; } = "";               // GroupCode
    public string ObjectCode { get; set; } = "";              // ObjectCode
    public string? LogLUDTimeUTC { get; set; }                // LogLUDTimeUTC
    public string? LogLUBy { get; set; }                      // LogLUBy
}

/// <summary>
/// Port 1:1 idN.TVAN.Common/Models/Sys_UserInGroup.cs — Gán người dùng vào nhóm.
/// </summary>
public class SysUserInGroup : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string GroupCode { get; set; } = "";               // GroupCode
    public string UserCode { get; set; } = "";                // UserCode
    public string? MST { get; set; }                          // MST
    public string? LogLUDTimeUTC { get; set; }                // LogLUDTimeUTC
    public string? LogLUBy { get; set; }                      // LogLUBy
}

/// <summary>
/// Ánh xạ MenuCode -> FunctionCode (SysObjectSetting trong Sys_AccessController.cs / BaseController.cs).
/// </summary>
public class SysMenuFunction : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string MenuCode { get; set; } = "";                // Menu ObjectCode
    public string FunctionCode { get; set; } = "";            // FUNC ObjectCode
    public string? LogLUDTimeUTC { get; set; }
    public string? LogLUBy { get; set; }
}

/// <summary>
/// Port 1:1 idN.TVAN.Common/Models/Mst_District.cs & TblMst_District — Danh mục Quận/Huyện/Xã/Phường.
/// </summary>
public class MstDistrict : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string DistrictCode { get; set; } = "";            // DistrictCode
    public string ProvinceCode { get; set; } = "";            // ProvinceCode
    public string DistrictName { get; set; } = "";            // DistrictName
    public string FlagActive { get; set; } = "1";             // FlagActive
    public string Scope { get; set; } = "BOTH";               // BOTH / RPTSV / INSOLUTION
    public string? LogLUDTimeUTC { get; set; }                // LogLUDTimeUTC
    public string? LogLUBy { get; set; }                      // LogLUBy
}

/// <summary>
/// Port 1:1 idN.TVAN.Common/Models/Mst_GovTaxID.cs & TblMst_GovTaxID — Danh mục Cơ quan thuế quản lý.
/// </summary>
public class MstGovTaxId : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string GovTaxID { get; set; } = "";                // GovTaxID — Mã cơ quan thuế
    public string? NetworkID { get; set; }                    // NetworkID
    public string? GovTaxIDParent { get; set; }               // GovTaxIDParent
    public string? GovTaxIDBUCode { get; set; }               // GovTaxIDBUCode
    public string? GovTaxIDBUPattern { get; set; }            // GovTaxIDBUPattern
    public string ProvinceCode { get; set; } = "";            // ProvinceCode
    public string? DistrictCode { get; set; }                 // DistrictCode
    public string? GovTaxIDLevel { get; set; }                // GovTaxIDLevel
    public string GovTaxName { get; set; } = "";              // GovTaxName — Tên cơ quan thuế
    public string? Level { get; set; }                        // Level
    public string? Address { get; set; }                      // Address
    public string? ContactEmail { get; set; }                 // ContactEmail
    public string? ContactPhone { get; set; }                 // ContactPhone
    public string FlagActive { get; set; } = "1";             // FlagActive
    public string Scope { get; set; } = "BOTH";               // BOTH / RPTSV / INSOLUTION
    public string? LogLUDTimeUTC { get; set; }                // LogLUDTimeUTC
    public string? LogLUBy { get; set; }                      // LogLUBy
}

/// <summary>
/// Port 1:1 idN.TVAN.Common/Models/RptSv_Rpt_InvoiceSummary_01.cs — Báo cáo tình hình sử dụng hóa đơn (WebAdmin).
/// </summary>
public class RptSvInvoiceSummary01 : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string Month { get; set; } = "";                   // Month (yyyy-MM-dd hoặc yyyy-MM)
    public string MST { get; set; } = "";                     // MST — Mã số thuế
    public string FormNo { get; set; } = "";                  // FormNo — Mẫu số
    public string Sign { get; set; } = "";                    // Sign — Ký hiệu
    public string InvoiceType { get; set; } = "";             // InvoiceType — Loại hóa đơn
    public string? NNTFullName { get; set; }                  // NNTFullName — Tên NNT
    public string? NNTAddress { get; set; }                   // NNTAddress — Địa chỉ
    public int StartInvoiceNo { get; set; }                   // StartInvoiceNo — Số bắt đầu
    public int EndInvoiceNo { get; set; }                     // EndInvoiceNo — Số kết thúc
    public int TotalIssued { get; set; }                      // TotalIssued = EndInvoiceNo - StartInvoiceNo + 1
    public string? InvoiceNoFrom { get; set; }                // InvoiceNoFrom — Từ số
    public string? InvoiceNoTo { get; set; }                  // InvoiceNoTo — Đến số
    public int InvoiceTotal { get; set; }                     // InvoiceTotal — Tổng số
    public int TotalUsed { get; set; }                        // TotalUsed — Đã sử dụng
    public int TotalDel { get; set; }                         // TotalDel — Tổng số lượng đã xóa
    public string? ListInvoiceNoDel { get; set; }             // ListInvoiceNoDel — Danh sách hóa đơn đã xóa
    public string? LogLUDTimeUTC { get; set; }                // LogLUDTimeUTC
    public string? LogLUBy { get; set; }                      // LogLUBy
}
