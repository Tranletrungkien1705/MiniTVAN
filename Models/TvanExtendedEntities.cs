using System.ComponentModel.DataAnnotations;

namespace MiniTVAN.Models;

/// <summary>
/// Thực thể Mạng lưới Tenant TVAN trên MasterServer (ToolGenNetWork — MstSv_Mst_Network).
/// </summary>
public class MstSvMstNetwork : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string NetworkID { get; set; } = "";
    [Required]
    public string NetworkName { get; set; } = "";
    public string GroupNetworkID { get; set; } = "VINATVAN";
    public string MST { get; set; } = "";
    public string? OrgIDSln { get; set; }
    public string? CoreAddr { get; set; }
    public string? PingAddr { get; set; }
    public string? XSysAddr { get; set; }
    public string? WSUrlAddr { get; set; }
    public string? DBUrlAddr { get; set; }
    public string ProvisionStep { get; set; } = "11/11 FINISH";
    public bool SchemaInitialized { get; set; } = true;
    public string FlagActive { get; set; } = "1";
    public string? LogLUDTimeUTC { get; set; }
    public string? LogLUBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Ánh xạ Tổ chức thuộc Mạng lưới (ToolGenNetWork — MstSv_OrgInNetwork).
/// </summary>
public class MstSvOrgInNetwork : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string NetworkID { get; set; } = "";
    [Required]
    public string OrgCode { get; set; } = "";
    [Required]
    public string MST { get; set; } = "";
    public string? OrgIDSln { get; set; }
    public string? OrgParent { get; set; } = "0";
    public string FlagActive { get; set; } = "1";
    public string? LogLUDTimeUTC { get; set; }
    public string? LogLUBy { get; set; }
}

/// <summary>
/// Nhật ký thực thi pipeline 11 bước ToolGenNetWork (khởi tạo tenant, schema, license, kích hoạt MST).
/// </summary>
public class NetworkProvisionJob : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string JobCode { get; set; } = "";
    [Required]
    public string NetworkID { get; set; } = "";
    [Required]
    public string MST { get; set; } = "";
    public string OrgName { get; set; } = "";
    public string SolutionCode { get; set; } = "HDDT";
    public string PackageCode { get; set; } = "TVAN_PRO_1000";
    public int LicenseQty { get; set; } = 1000;
    public int CurrentStep { get; set; } = 11;
    public string Status { get; set; } = "FINISHED";
    public string StepLogJson { get; set; } = "[]";
    public DateTime? ActivatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Danh mục Giải pháp phần mềm (ToolGenNetWork — Sys_Solution).
/// </summary>
public class SysSolution : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string SolutionCode { get; set; } = "";
    [Required]
    public string SolutionName { get; set; } = "";
    public string Version { get; set; } = "V22.TT78";
    public string SchemaTemplate { get; set; } = "minitvan_tt78_std";
    public string? DefaultWsUrl { get; set; }
    public string FlagActive { get; set; } = "1";
}

/// <summary>Ảnh, video, PDF người dùng gắn vào một bản ghi (scope), cả tổ chức cùng thấy.</summary>
public class TvanMediaBundle : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string Scope { get; set; } = "";
    public string Images { get; set; } = "";
    public string Videos { get; set; } = "";
    public string Pdfs { get; set; } = "";
}

/// <summary>
/// Bộ đếm dãy số tuần tự cấp phát tự động (ToolGenNetWork — SeqController).
/// </summary>
public class SeqCounter : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string SeqKey { get; set; } = "";
    public string Prefix { get; set; } = "";
    public long CurrentValue { get; set; } = 1;
    public int PaddingLength { get; set; } = 6;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Phân bổ hạn mức hóa đơn theo từng người dùng (Sys_UserLicense).
/// </summary>
public class SysUserLicense : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string UserCode { get; set; } = "";
    [Required]
    public string MST { get; set; } = "";
    public string NetworkID { get; set; } = "NET01";
    public int LicenseQty { get; set; }
    public int UsedQty { get; set; }
    public string FlagActive { get; set; } = "1";
    public string? AssignedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Danh mục Loại giấy tờ định danh (Mst_GovIDType).
/// </summary>
public class MstGovIdType : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string GovIDType { get; set; } = "";
    [Required]
    public string GovIDTypeName { get; set; } = "";
    public string FlagActive { get; set; } = "1";
}

/// <summary>
/// Danh mục Hình thức thanh toán (Mst_PaymentMethods).
/// </summary>
public class MstPaymentMethod : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string PaymentMethodCode { get; set; } = "";
    public string NetworkID { get; set; } = "NET01";
    [Required]
    public string PaymentMethodName { get; set; } = "";
    public string? Remark { get; set; }
    public string FlagActive { get; set; } = "1";
}

/// <summary>
/// Danh mục Phân loại Doanh nghiệp INOS (iNOS_Mst_BizField / Size / Type).
/// </summary>
public class InosBizMeta : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string Category { get; set; } = "BIZ_FIELD";
    [Required]
    public string Code { get; set; } = "";
    [Required]
    public string Name { get; set; } = "";
    public string FlagActive { get; set; } = "1";
}

/// <summary>
/// Cấu hình Tích hợp T-VAN Đầu vào / Đầu ra theo đơn vị (Mst_TVANInteg).
/// </summary>
public class MstTvanInteg : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string OrgCode { get; set; } = "";
    public string NetworkID { get; set; } = "NET01";
    public string? MSTTCTN_In { get; set; }
    public string? MSTTCTN_Out { get; set; }
    public string IntegrationMode { get; set; } = "TCT_DIRECT_HILO";
    public string? EndpointUrl { get; set; }
    public string FlagActive { get; set; } = "1";
    public string? LogLUDTimeUTC { get; set; }
    public string? LogLUBy { get; set; }
}

/// <summary>
/// Danh mục Tổ chức trong hệ sinh thái TVAN (Mst_Organization).
/// </summary>
public class MstOrganization : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string OrganizationCode { get; set; } = "";
    [Required]
    public string OrganizationName { get; set; } = "";
    public string OrganizationType { get; set; } = "TVAN";
    public string? MST { get; set; }
    public string? Remark { get; set; }
    public string? EffStartDTime { get; set; }
    public string? EffEndDTime { get; set; }
    public string FlagActive { get; set; } = "1";
}

/// <summary>
/// Tổ chức Cung cấp Giải pháp HĐĐT (Mst_OrganizationTCGP).
/// </summary>
public class MstOrganizationTcgp : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string MST { get; set; } = "";
    [Required]
    public string OrganizationName { get; set; } = "";
    public string? EffStartDTime { get; set; }
    public string? EffEndDTime { get; set; }
    public string FlagInit { get; set; } = "1";
    public string FlagActive { get; set; } = "1";
}

/// <summary>
/// Tổ chức Truyền nhận Dữ liệu HĐĐT (Mst_OrganizationTCTN).
/// </summary>
public class MstOrganizationTctn : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string MST { get; set; } = "";
    [Required]
    public string OrganizationName { get; set; } = "";
    public string? ReceiveNo { get; set; }
    public string? EffStartDTime { get; set; }
    public string? EffEndDTime { get; set; }
    public string FlagConnect { get; set; } = "1";
    public string FlagActive { get; set; } = "1";
}

/// <summary>
/// Danh mục Mã loại Thông điệp TCT (Mst_TypeCode).
/// </summary>
public class MstTypeCode : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string TypeCode { get; set; } = "";
    [Required]
    public string TypeDesc { get; set; } = "";
    public string TypeGroup { get; set; } = "TT78_MESSAGE";
    public string FlagActive { get; set; } = "1";
}

/// <summary>
/// Mẫu Thông điệp XML / Thông báo CQT (Mst_MessageTemplate).
/// </summary>
public class MstMessageTemplate : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string MessageTplCode { get; set; } = "";
    public string NetworkID { get; set; } = "NET01";
    [Required]
    public string MessageTplName { get; set; } = "";
    public string MessageTypeCode { get; set; } = "200";
    public string MessageTplContent { get; set; } = "";
    public string? MessageTplFileName { get; set; }
    public string FlagCreate { get; set; } = "1";
    public string FlagActive { get; set; } = "1";
    public string? LogLUDTimeUTC { get; set; }
    public string? LogLUBy { get; set; }
}

/// <summary>
/// Cấu hình Dấu phân cách thập phân &amp; hàng nghìn theo đơn vị (Mst_DynamicComma).
/// </summary>
public class MstDynamicComma : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    public string NetworkID { get; set; } = "NET01";
    [Required]
    public string OrgCode { get; set; } = "0101243150";
    public string FlagStyle { get; set; } = "0"; // "0": dấu phẩy ',', "1": dấu chấm '.'
    public int DecimalPrecision { get; set; } = 2;
    public string? LogLUDTimeUTC { get; set; }
    public string? LogLUBy { get; set; }
}

/// <summary>
/// Cấu hình Cột Hóa đơn chuẩn hệ thống (Mst_SortColumnInvoice).
/// </summary>
public class MstSortColumnInvoice : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    public string NetworkID { get; set; } = "NET01";
    [Required]
    public string ColumnCode { get; set; } = "";
    public int Idx { get; set; }
    [Required]
    public string ColumnName { get; set; } = "";
    public string ColumnType { get; set; } = "STATIC";
    public string DBPhysicalType { get; set; } = "TEXT";
    public string FlagActive { get; set; } = "1";
    public string? LogLUDTimeUTC { get; set; }
    public string? LogLUBy { get; set; }
}

/// <summary>
/// Nhật ký Truyền nhận Thông điệp Thuế chi tiết (Log_NKTN / Log_TCTTransaction).
/// </summary>
public class LogTctTransaction : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string MessageRefCode { get; set; } = "";
    public string MessageAction { get; set; } = "SEND_TCT";
    public string MSTSeller { get; set; } = "";
    public string? MSTBuyer { get; set; }
    public string? InvoiceCode { get; set; }
    public string TypeCode { get; set; } = "200";
    public string MessageStatus { get; set; } = "SENT";
    public string MessageResult { get; set; } = "202";
    public string? Tag { get; set; }
    public string? XmlDigest { get; set; }
    public string? DetailText { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Nhật ký Đồng bộ Cổng đối tác TVAN &amp; ERP (OSEFYTVAN, OSHiloTVAN, OSAccounting, ELTSSyncManual, invoiceHub).
/// </summary>
public class ExternalTvanSyncLog : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string Provider { get; set; } = "OSEFYTVAN";
    public string Direction { get; set; } = "SEND";
    [Required]
    public string RefCode { get; set; } = "";
    public string? MST { get; set; }
    public string? InvoiceNo { get; set; }
    public string Status { get; set; } = "SUCCESS";
    public string ResponseCode { get; set; } = "200";
    public string? Summary { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Đơn hàng dịch vụ quản trị (Mst_OrderController).
/// </summary>
public class MstOrderRecord : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string OrderNo { get; set; } = "";
    public string MST { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public string ProductName { get; set; } = "";
    public int Qty { get; set; } = 1;
    public decimal Amount { get; set; }
    public string PaymentMethodCode { get; set; } = "VNPAY";
    public string Status { get; set; } = "PAID";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Cấu hình Hệ thống trung gian TVAN (OSEFYTVAN — kết nối cổng trung gian, truyền nhận &amp; ký số).
/// </summary>
public class OsEfyTvanConfig : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string ConfigCode { get; set; } = "";
    [Required]
    public string SystemName { get; set; } = "";
    public string ProviderCode { get; set; } = "OSEFYTVAN";
    public string MstTvan { get; set; } = "0108999001";
    public string EndpointUrl { get; set; } = "";
    public string? SoapAction { get; set; }
    public string ProtocolVersion { get; set; } = "TT78-2.1.0";
    public int TimeoutSeconds { get; set; } = 30;
    public int RetryCount { get; set; } = 3;
    public string FlagActive { get; set; } = "1";
    public string? Remark { get; set; }
    public string? LogLUDTimeUTC { get; set; }
    public string? LogLUBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
