using System.ComponentModel.DataAnnotations;

namespace MiniTVAN.Models;

/// <summary>
/// Hằng số lỗi chuẩn trích xuất trực tiếp từ Error.DMS.Chain.cs &amp; Error.idN.TVAN.cs (không bịa mã).
/// </summary>
public static class TurboBWave3Errors
{
    public const string MstProvinceExist = "ErridNTVAN.Mst_Province_CheckDB_ProvinceExist";
    public const string MstProvinceNotFound = "ErridNTVAN.Mst_Province_CheckDB_ProvinceNotFound";
    public const string MstProvinceInvalidCode = "ErridNTVAN.Mst_Province_Create_InvalidProvinceCode";
    public const string MstProvinceInvalidName = "ErridNTVAN.Mst_Province_Create_InvalidProvinceName";
    public const string MstProvinceUpdateInvalidName = "ErridNTVAN.Mst_Province_Update_InvalidProvinceName";

    public const string MstDistrictExist = "ErridNTVAN.Mst_District_CheckDB_DistrictExist";
    public const string MstDistrictNotFound = "ErridNTVAN.Mst_District_CheckDB_DistrictNotFound";
    public const string MstDistrictInvalidCode = "ErridNTVAN.Mst_District_Create_InvalidDistrictCode";
    public const string MstDistrictInvalidName = "ErridNTVAN.Mst_District_Create_InvalidDistrictName";
    public const string MstDistrictUpdateInvalidName = "ErridNTVAN.Mst_District_Update_InvalidDistrictName";

    public const string MstGovTaxIdExist = "ErridNTVAN.Mst_GovTaxID_CheckDB_GovTaxIDExist";
    public const string MstGovTaxIdNotFound = "ErridNTVAN.Mst_GovTaxID_CheckDB_GovTaxIDNotFound";
    public const string MstGovTaxIdInvalidCode = "ErridNTVAN.Mst_GovTaxID_Create_InvalidGovTaxID";
    public const string MstGovTaxIdInvalidName = "ErridNTVAN.Mst_GovTaxID_Create_InvalidGovTaxName";
    public const string MstGovTaxIdUpdateInvalidName = "ErridNTVAN.Mst_GovTaxID_Update_InvalidGovTaxName";

    public const string MstDealerExist = "ErridNTVAN.Mst_Dealer_CheckDB_DLCodeExist";
    public const string MstDealerNotFound = "ErridNTVAN.Mst_Dealer_CheckDB_DLCodeNotFound";
    public const string MstDealerInvalidCode = "ErridNTVAN.Mst_Dealer_Create_InvalidDLCode";
    public const string MstDealerInvalidName = "ErridNTVAN.Mst_Dealer_Create_InvalidDLName";
    public const string MstDealerUpdateInvalidName = "ErridNTVAN.Mst_Dealer_Update_InvalidDLName";

    public const string MstDepartmentExist = "ErridNTVAN.Mst_Department_CheckDB_DepartmentExist";
    public const string MstDepartmentNotFound = "ErridNTVAN.Mst_Department_CheckDB_DepartmentNotFound";
    public const string MstDepartmentInvalidCode = "ErridNTVAN.Mst_Department_Create_InvalidDepartmentCode";
    public const string MstDepartmentInvalidName = "ErridNTVAN.Mst_Department_Create_InvalidDepartmentName";

    public const string MstCountryExist = "ErridNTVAN.Mst_Country_CheckDB_CountryExist";
    public const string MstCountryNotFound = "ErridNTVAN.Mst_Country_CheckDB_CountryNotFound";
    public const string MstCountryInvalidCode = "ErridNTVAN.Mst_Country_Create_InvalidCountryCode";
    public const string MstCountryInvalidName = "ErridNTVAN.Mst_Country_Create_InvalidCountryName";
    public const string MstCountryUpdateInvalidName = "ErridNTVAN.Mst_Country_Update_InvalidCountryName";

    public const string MstNntTypeExist = "ErridNTVAN.Mst_NNTType_CheckDB_NNTTypeExist";
    public const string MstNntTypeNotFound = "ErridNTVAN.Mst_NNTType_CheckDB_NNTTypeNotFound";
    public const string MstNntTypeInvalidCode = "ErridNTVAN.Mst_NNTType_Create_InvalidNNTType";
    public const string MstNntTypeInvalidName = "ErridNTVAN.Mst_NNTType_Create_InvalidNNTTypeName";
    public const string MstNntTypeUpdateInvalidName = "ErridNTVAN.Mst_NNTType_Update_InvalidNNTTypeName";

    public const string MstCustomerNntTypeExist = "ErridNTVAN.Mst_CustomerNNTType_CheckDB_CustomerNNTTypeExist";
    public const string MstCustomerNntTypeNotFound = "ErridNTVAN.Mst_CustomerNNTType_CheckDB_CustomerNNTTypeNotFound";
    public const string MstCustomerNntTypeInvalidCode = "ErridNTVAN.Mst_CustomerNNTType_Create_InvalidCustomerNNTType";
    public const string MstCustomerNntTypeInvalidName = "ErridNTVAN.Mst_CustomerNNTType_Create_InvalidCustomerNNTTypeName";
    public const string MstCustomerNntTypeUpdateInvalidName = "ErridNTVAN.Mst_CustomerNNTType_Update_InvalidCustomerNNTTypeName";

    public const string SysUserExist = "ErridNTVAN.Sys_User_CheckDB_UserCodeExist";
    public const string SysUserNotFound = "ErridNTVAN.Sys_User_CheckDB_UserCodeNotFound";
    public const string SysUserInvalidCode = "ErridNTVAN.Sys_User_Create_InvalidUserCode";
    public const string SysUserInvalidName = "ErridNTVAN.Sys_User_Create_InvalidUserName";

    public const string SysGroupExist = "ErridNTVAN.Sys_Group_CheckDB_GroupCodeExist";
    public const string SysGroupNotFound = "ErridNTVAN.Sys_Group_CheckDB_GroupCodeNotFound";
    public const string SysGroupInvalidCode = "ErridNTVAN.Sys_Group_Create_InvalidGroupCode";
    public const string SysGroupInvalidName = "ErridNTVAN.Sys_Group_Create_InvalidGroupName";
    public const string SysGroupUpdateInvalidName = "ErridNTVAN.Sys_Group_Update_InvalidGroupName";

    public const string SysModulesExist = "ErridNTVAN.Sys_Modules_CheckDB_ModulesExist";
    public const string SysModulesNotFound = "ErridNTVAN.Sys_Modules_CheckDB_ModulesNotFound";
    public const string SysModulesInvalidCode = "ErridNTVAN.Sys_Modules_Create_InvalidModuleCode";
    public const string SysModulesInvalidName = "ErridNTVAN.Sys_Modules_Create_InvalidModuleName";
    public const string SysModulesUpdateInvalidName = "ErridNTVAN.Sys_Modules_Update_InvalidModuleName";
}

/// <summary>
/// Port 1:1 idN.TVAN.Common/Models/Mst_Province.cs — Danh mục Tỉnh/Thành phố (5 cột).
/// </summary>
public class MstProvince : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string ProvinceCode { get; set; } = "";            // ProvinceCode — Mã tỉnh/thành phố
    public string ProvinceName { get; set; } = "";            // ProvinceName — Tên tỉnh/thành phố
    public string FlagActive { get; set; } = "1";             // FlagActive — Trạng thái ("1"/"0")
    public string? LogLUDTimeUTC { get; set; }                // LogLUDTimeUTC — Thời điểm cập nhật cuối
    public string? LogLUBy { get; set; }                      // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Port 1:1 idN.TVAN.Common/Models/Mst_Department.cs — Danh mục Bộ phận/Phòng ban (11 cột).
/// </summary>
public class MstDepartment : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string DepartmentCode { get; set; } = "";          // DepartmentCode — Mã bộ phận/phòng ban
    public string? NetworkID { get; set; }                    // NetworkID — Mã mạng lưới
    public string? DepartmentCodeParent { get; set; }         // DepartmentCodeParent — Bộ phận/phòng ban quản lý
    public string? DepartmentBUCode { get; set; }             // DepartmentBUCode — Mã đơn vị nghiệp vụ
    public string? DepartmentBUPattern { get; set; }          // DepartmentBUPattern — Mẫu phân cấp
    public string? DepartmentLevel { get; set; }              // DepartmentLevel — Cấp phòng ban
    public string? MST { get; set; }                          // MST — Mã đơn vị / Mã số thuế
    public string DepartmentName { get; set; } = "";          // DepartmentName — Tên bộ phận/phòng ban
    public string FlagActive { get; set; } = "1";             // FlagActive — Trạng thái ("1"/"0")
    public string? LogLUDTimeUTC { get; set; }                // LogLUDTimeUTC — Thời điểm cập nhật cuối
    public string? LogLUBy { get; set; }                      // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Port 1:1 idN.TVAN.Common/Models/Mst_Country.cs — Danh mục Quốc gia (5 cột).
/// </summary>
public class MstCountry : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string CountryCode { get; set; } = "";             // CountryCode — Mã quốc gia
    public string CountryName { get; set; } = "";             // CountryName — Tên quốc gia
    public string FlagActive { get; set; } = "1";             // FlagActive — Trạng thái ("1"/"0")
    public string? LogLUDTimeUTC { get; set; }                // LogLUDTimeUTC — Thời điểm cập nhật cuối
    public string? LogLUBy { get; set; }                      // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Port 1:1 idN.TVAN.Common/Models/Mst_NNTType.cs — Danh mục Loại người nộp thuế (5 cột).
/// </summary>
public class MstNntType : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string NNTType { get; set; } = "";                 // NNTType — Mã loại NNT
    public string NNTTypeName { get; set; } = "";             // NNTTypeName — Tên loại NNT
    public string FlagActive { get; set; } = "1";             // FlagActive — Trạng thái ("1"/"0")
    public string? LogLUDTimeUTC { get; set; }                // LogLUDTimeUTC — Thời điểm cập nhật cuối
    public string? LogLUBy { get; set; }                      // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Port 1:1 idN.TVAN.Common/Models/Mst_CustomerNNTType.cs — Danh mục Loại khách hàng NNT (7 cột).
/// </summary>
public class MstCustomerNntType : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string CustomerNNTType { get; set; } = "";         // CustomerNNTType — Mã loại khách hàng
    public string? NetworkID { get; set; }                    // NetworkID — Mã mạng lưới
    public string CustomerNNTTypeName { get; set; } = "";     // CustomerNNTTypeName — Tên loại khách hàng
    public string? Remark { get; set; }                       // Remark — Ghi chú
    public string FlagActive { get; set; } = "1";             // FlagActive — Trạng thái ("1"/"0")
    public string? LogLUDTimeUTC { get; set; }                // LogLUDTimeUTC — Thời điểm cập nhật cuối
    public string? LogLUBy { get; set; }                      // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Port 1:1 idN.TVAN.Common/Models/Sys_Modules.cs — Quản lý gói Module hệ thống (12 cột).
/// </summary>
public class SysModule : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string ModuleCode { get; set; } = "";              // ModuleCode — Mã module
    public string? NetworkID { get; set; }                    // NetworkID — Mã mạng lưới
    public string SolutionCode { get; set; } = "idocNet.TVAN.HDDT"; // SolutionCode — Mã solution
    public string? SolutionName { get; set; } = "Giải pháp Hóa đơn điện tử"; // ss_SolutionName — Tên solution
    public string ModuleName { get; set; } = "";              // ModuleName — Tên module
    public string? Description { get; set; }                  // Description — Mô tả module
    public int QtyInvoice { get; set; }                       // QtyInvoice — Số lượng hóa đơn
    public int ValCapacity { get; set; }                      // ValCapacity — Dung lượng lưu trữ
    public string FlagActive { get; set; } = "1";             // FlagActive — Trạng thái ("1"/"0")
    public string? LogLUDTimeUTC { get; set; }                // LogLUDTimeUTC — Thời điểm cập nhật cuối
    public string? LogLUBy { get; set; }                      // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Port 1:1 idN.TVAN.Common/Models/Sys_ObjectInModules.cs — Gán Menu/Button vào gói Module.
/// </summary>
public class SysObjectInModule : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ModuleCode { get; set; } = "";              // ModuleCode
    public string ObjectCode { get; set; } = "";              // ObjectCode
    public string? LogLUDTimeUTC { get; set; }                // LogLUDTimeUTC
    public string? LogLUBy { get; set; }                      // LogLUBy
}

/// <summary>
/// Port 1:1 idN.TVAN.Common/Models/Invoice_license.cs — Thống kê số lượng bản quyền hóa đơn (DashboardLicense.cshtml, 10 cột).
/// </summary>
public class InvoiceLicense : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string MST { get; set; } = "";                     // MST — Mã số thuế đơn vị
    public string? NetworkID { get; set; }                    // NetworkID — Mã mạng lưới
    public int TotalQty { get; set; }                         // TotalQty — Tổng SL đã mua
    public int TotalQtyIssued { get; set; }                   // TotalQtyIssued — Đã phát hành
    public int TotalQtyUsed { get; set; }                     // TotalQtyUsed — SL đã sử dụng
    public int TotalQtyCancel { get; set; }                   // TotalQtyCancel — SL đã hủy
    public string FlagActive { get; set; } = "1";             // FlagActive — Trạng thái ("1"/"0")
    public string? LogLUDTimeUTC { get; set; }                // LogLUDTimeUTC — Thời điểm cập nhật cuối
    public string? LogLUBy { get; set; }                      // LogLUBy — Người cập nhật cuối
    public int Qty { get; set; }                              // Qty — Số lượng biến động/cấp thêm
}

// ===== DTOs & Partial Patch Models (anti-wipe) =====

public class MstProvinceReq
{
    public string? ProvinceCode { get; set; }
    public string? ProvinceName { get; set; }
    public string? FlagActive { get; set; }
}

public class MstProvincePatch
{
    public string? ProvinceName { get; set; }
    public string? FlagActive { get; set; }
}

public class MstDealerReq
{
    public string? DLCode { get; set; }
    public string? DLCodeParent { get; set; }
    public string? NetworkID { get; set; }
    public string? DLBUCode { get; set; }
    public string? DLBUPattern { get; set; }
    public string? DLLevel { get; set; }
    public string? ProvinceCode { get; set; }
    public string? DLName { get; set; }
    public string? DLType { get; set; }
    public string? DLAddress { get; set; }
    public string? DLPresentBy { get; set; }
    public string? DLGovIDNumber { get; set; }
    public string? DLEmail { get; set; }
    public string? DLPhoneNo { get; set; }
    public string? FlagActive { get; set; }
}

public class MstDealerPatch
{
    public string? DLCodeParent { get; set; }
    public string? NetworkID { get; set; }
    public string? DLBUCode { get; set; }
    public string? DLBUPattern { get; set; }
    public string? DLLevel { get; set; }
    public string? ProvinceCode { get; set; }
    public string? DLName { get; set; }
    public string? DLType { get; set; }
    public string? DLAddress { get; set; }
    public string? DLPresentBy { get; set; }
    public string? DLGovIDNumber { get; set; }
    public string? DLEmail { get; set; }
    public string? DLPhoneNo { get; set; }
    public string? FlagActive { get; set; }
}

public class MstDealerListRow
{
    public MstDealer Dealer { get; set; } = new();
    public string ProvinceName { get; set; } = "";
    public int CountMst { get; set; }
}

public class MstDepartmentReq
{
    public string? DepartmentCode { get; set; }
    public string? NetworkID { get; set; }
    public string? DepartmentCodeParent { get; set; }
    public string? DepartmentBUCode { get; set; }
    public string? DepartmentBUPattern { get; set; }
    public string? DepartmentLevel { get; set; }
    public string? MST { get; set; }
    public string? DepartmentName { get; set; }
    public string? FlagActive { get; set; }
}

public class MstDepartmentPatch
{
    public string? NetworkID { get; set; }
    public string? DepartmentCodeParent { get; set; }
    public string? DepartmentBUCode { get; set; }
    public string? DepartmentBUPattern { get; set; }
    public string? DepartmentLevel { get; set; }
    public string? MST { get; set; }
    public string? DepartmentName { get; set; }
    public string? FlagActive { get; set; }
}

public class MstCountryReq
{
    public string? CountryCode { get; set; }
    public string? CountryName { get; set; }
    public string? FlagActive { get; set; }
}

public class MstCountryPatch
{
    public string? CountryName { get; set; }
    public string? FlagActive { get; set; }
}

public class MstNntTypeReq
{
    public string? NNTType { get; set; }
    public string? NNTTypeName { get; set; }
    public string? FlagActive { get; set; }
}

public class MstNntTypePatch
{
    public string? NNTTypeName { get; set; }
    public string? FlagActive { get; set; }
}

public class MstCustomerNntTypeReq
{
    public string? CustomerNNTType { get; set; }
    public string? NetworkID { get; set; }
    public string? CustomerNNTTypeName { get; set; }
    public string? Remark { get; set; }
    public string? FlagActive { get; set; }
}

public class MstCustomerNntTypePatch
{
    public string? NetworkID { get; set; }
    public string? CustomerNNTTypeName { get; set; }
    public string? Remark { get; set; }
    public string? FlagActive { get; set; }
}

public class SysModuleReq
{
    public string? ModuleCode { get; set; }
    public string? NetworkID { get; set; }
    public string? SolutionCode { get; set; }
    public string? SolutionName { get; set; }
    public string? ModuleName { get; set; }
    public string? Description { get; set; }
    public int? QtyInvoice { get; set; }
    public int? ValCapacity { get; set; }
    public string? FlagActive { get; set; }
}

public class SysModulePatch
{
    public string? NetworkID { get; set; }
    public string? SolutionCode { get; set; }
    public string? SolutionName { get; set; }
    public string? ModuleName { get; set; }
    public string? Description { get; set; }
    public int? QtyInvoice { get; set; }
    public int? ValCapacity { get; set; }
    public string? FlagActive { get; set; }
}

public class InvoiceLicenseReq
{
    public string? MST { get; set; }
    public string? NetworkID { get; set; }
    public int? TotalQty { get; set; }
    public int? TotalQtyIssued { get; set; }
    public int? TotalQtyUsed { get; set; }
    public int? TotalQtyCancel { get; set; }
    public string? FlagActive { get; set; }
    public int? Qty { get; set; }
}

public class InvoiceLicensePatch
{
    public string? NetworkID { get; set; }
    public int? TotalQty { get; set; }
    public int? TotalQtyIssued { get; set; }
    public int? TotalQtyUsed { get; set; }
    public int? TotalQtyCancel { get; set; }
    public string? FlagActive { get; set; }
    public int? Qty { get; set; }
}

public class DashboardLicenseViewModel
{
    public string MST { get; set; } = "";
    public InvoiceLicense License { get; set; } = new();
    public int TotalQtyNotIssued { get; set; }
    public int TotalQtyRemain { get; set; }
    public List<RptInvoiceForDashboard> DashboardReports { get; set; } = new();
}

public class SysUserCreateFormReq
{
    public string? UserCode { get; set; }
    public string? Password { get; set; }
    public string? NetworkID { get; set; }
    public string? UserName { get; set; }
    public string? PhoneNo { get; set; }
    public string? EMail { get; set; }
    public string? MST { get; set; }
    public string? OrganCode { get; set; }
    public string? DepartmentCode { get; set; }
    public string? Position { get; set; }
    public string? UUID { get; set; }
    public string? FlagDLAdmin { get; set; }
    public string? FlagSysAdmin { get; set; }
    public string? FlagNNTAdmin { get; set; }
    public string? FlagActive { get; set; }
    public string? FlagBG { get; set; }
    public string? ACId { get; set; }
    public string? ACAvatar { get; set; }
    public string? ACEmail { get; set; }
    public string? ACLanguage { get; set; }
    public string? ACName { get; set; }
    public string? ACPhone { get; set; }
    public string? ACTimeZone { get; set; }
    public string? MoOrganCode { get; set; }
    public string? MoOrganName { get; set; }
    public string? MdeptDepartmentCode { get; set; }
    public string? MdeptDepartmentName { get; set; }
    public string? MnntOrgID { get; set; }
    public string? CustomerCodeSys { get; set; }
}

public class SaveModuleObjectsReq
{
    public List<string>? ObjectCodes { get; set; }
}
