using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Models;
using MiniTVAN.Services;

namespace MiniTVAN.Controllers;

/// <summary>
/// API danh mục Master TVAN hợp nhất (23 bảng Master tương ứng 1:1 với 2018.5.TVAN),
/// hỗ trợ tìm kiếm, phân trang, CRUD đầy đủ và xuất Excel/PDF.
/// </summary>
[ApiController]
[Microsoft.AspNetCore.Authorization.Authorize]
[Route("api/v1/master-catalog")]
[Produces("application/json")]
public class MasterCatalogController(AppDbContext db) : ControllerBase
{
    public sealed record MasterFieldDef(string Name, string Label, string Type = "text", bool Required = false, string? DefaultVal = null);
    public sealed record MasterColDef(string Key, string Label);
    public sealed record MasterCatalogMeta(
        string Key,
        string Title,
        string LegacyFolder,
        string SourceFile,
        List<MasterColDef> Columns,
        List<MasterFieldDef> Fields
    );

    private static readonly IReadOnlyList<MasterCatalogMeta> Catalogs =
    [
        new("nnt-list", "Danh sách NNT & Khách hàng TVAN", "Mst_NNT / LoadData", "Mst_NNT/ListNNT.cshtml; LoadData/LoadMst_NNT.cshtml",
            [new("mst", "MST"), new("name", "Tên đơn vị"), new("shortName", "Tên viết tắt"), new("provinceCode", "Mã tỉnh"), new("govTaxId", "Mã CQT"), new("dlCode", "Đại lý"), new("flagActive", "Trạng thái")],
            [new("mst", "Mã số thuế", Required: true), new("name", "Tên doanh nghiệp", Required: true), new("shortName", "Tên viết tắt"), new("address", "Địa chỉ"), new("email", "Email"), new("provinceCode", "Mã tỉnh", DefaultVal: "01"), new("govTaxId", "Mã CQT", DefaultVal: "10100"), new("dlCode", "Đại lý", DefaultVal: "VINATVAN"), new("flagActive", "Trạng thái", DefaultVal: "1")]),
        new("nnt-cks", "Chữ ký số doanh nghiệp (CKS)", "Mst_NNT", "Mst_NNT/CKS.cshtml",
            [new("mst", "MST"), new("caNumber", "Số serial CKS"), new("caOrg", "Tổ chức cấp"), new("subject", "Chủ thể"), new("caEffDTimeUtcStart", "Hiệu lực từ"), new("caEffDTimeUtcEnd", "Hiệu lực đến"), new("flagActive", "Trạng thái")],
            [new("mst", "MST đơn vị", Required: true, DefaultVal: "0101243150"), new("caNumber", "Số serial CKS", Required: true), new("caOrg", "Tổ chức cấp CA", DefaultVal: "VNPT-CA"), new("subject", "Chủ thể CTS"), new("caEffDTimeUtcStart", "Hiệu lực từ", DefaultVal: "2025-01-01 00:00:00"), new("caEffDTimeUtcEnd", "Hiệu lực đến", DefaultVal: "2028-01-01 00:00:00"), new("ctsPath", "Đường dẫn PFX"), new("flagActive", "Trạng thái", DefaultVal: "1")]),
        new("nnt-stop-service", "Hồ sơ ngừng dịch vụ NNT", "Mst_NNT", "Mst_NNT/StopService.cshtml",
            [new("mst", "MST"), new("nntFullName", "Tên đơn vị"), new("govTaxName", "CQT quản lý"), new("serviceStopReason", "Mã lý do"), new("reqStopDate", "Ngày đề nghị ngừng"), new("signatureSerial", "Serial CKS"), new("status", "Trạng thái")],
            [new("mst", "MST đơn vị", Required: true, DefaultVal: "0101243150"), new("nntFullName", "Tên đơn vị"), new("govTaxName", "CQT quản lý", DefaultVal: "Cục Thuế TP. Hà Nội"), new("serviceStopReason", "Lý do ngừng (1-4)", DefaultVal: "1"), new("serviceStopDetails", "Chi tiết lý do", Required: true), new("reqStopDate", "Ngày đề nghị ngừng", Type: "date"), new("signatureSerial", "Serial CKS"), new("status", "Trạng thái", DefaultVal: "DRAFT")]),
        new("nnt-admin", "Quản trị NNT & Bản quyền (Admin)", "Mst_NNT", "Mst_NNT/UpdateidnAdmin.cshtml",
            [new("mst", "MST"), new("name", "Tên đơn vị"), new("dlCode", "Đại lý"), new("packageCode", "Gói DV"), new("qtyLicense", "SL License"), new("tctStatus", "TCT Status"), new("registerStatus", "Trạng thái ĐK"), new("flagActive", "Trạng thái")],
            [new("mst", "Mã số thuế", Required: true), new("name", "Tên doanh nghiệp", Required: true), new("dlCode", "Mã đại lý", DefaultVal: "VINATVAN"), new("packageCode", "Mã gói DV", DefaultVal: "TVAN_PRO_1000"), new("qtyLicense", "SL License", Type: "number", DefaultVal: "1"), new("tctStatus", "Trạng thái TCT", DefaultVal: "1"), new("registerStatus", "Trạng thái ĐK", DefaultVal: "APPROVE"), new("flagActive", "Trạng thái", DefaultVal: "1")]),
        new("td400-esign", "Bảng tổng hợp TD400 & Ký số", "Mst_GuiTongHop", "Mst_GuiTongHop/Scripts_TD400_ESign.cshtml",
            [new("sbthDLieu", "Số BTH"), new("mst", "MST"), new("tnnt", "Tên NNT"), new("lkdLieu", "Loại kỳ"), new("kdLieu", "Kỳ DL"), new("signMode", "Chế độ ký"), new("messageStatus", "Trạng thái"), new("messageSentCode", "Mã thông điệp")],
            [new("sbthDLieu", "Số bảng tổng hợp", Required: true), new("mst", "MST đơn vị", Required: true, DefaultVal: "0101243150"), new("tnnt", "Tên NNT"), new("lkdLieu", "Loại kỳ (N/T/Q)", DefaultVal: "N"), new("kdLieu", "Kỳ dữ liệu", Required: true), new("bslThu", "Lần bổ sung", DefaultVal: "0"), new("signMode", "Chế độ ký", DefaultVal: "CLIENT_TOKEN"), new("serialNumberCA", "Serial CKS"), new("messageStatus", "Trạng thái", DefaultVal: "SENT")]),
        new("gth-items", "Chi tiết Hóa đơn Gửi tổng hợp", "Mst_GuiTongHop", "Mst_GuiTongHop/BindData_InvoiceGTH.cshtml",
            [new("invoiceCode", "Mã HĐ"), new("mst", "MST"), new("lkdLieu", "Loại kỳ"), new("kdLieu", "Kỳ DL"), new("sign", "Ký hiệu"), new("invoiceNo", "Số HĐ"), new("customerNNTBuyerName", "Người mua"), new("totalValPmt", "Tổng tiền"), new("tThai", "Trạng thái")],
            [new("invoiceCode", "Mã hóa đơn", Required: true), new("mst", "MST đơn vị", Required: true, DefaultVal: "0101243150"), new("lkdLieu", "Loại kỳ (N/T/Q)", DefaultVal: "N"), new("kdLieu", "Kỳ dữ liệu", Required: true), new("formNo", "Mẫu số", DefaultVal: "1"), new("sign", "Ký hiệu", DefaultVal: "1C26TAA"), new("invoiceNo", "Số HĐ", Required: true), new("customerNNTBuyerName", "Tên người mua"), new("totalValInvoice", "Tiền hàng", Type: "number", DefaultVal: "1000000"), new("totalValVAT", "Tiền thuế", Type: "number", DefaultVal: "100000"), new("totalValPmt", "Tổng thanh toán", Type: "number", DefaultVal: "1100000"), new("tThai", "Trạng thái", DefaultVal: "0")]),
        new("gth-logs", "Nhật ký truyền nhận BTH CQT", "Mst_GuiTongHop", "Mst_GuiTongHop/ShowModalLogTruyenNhan.cshtml",
            [new("messageSentCode", "Mã TĐ gửi"), new("nntOrgID", "MST/OrgID"), new("lkdLieu", "Loại kỳ"), new("kdLieu", "Kỳ DL"), new("messageTCTNCode", "Mã TCNT"), new("messageTCTCode", "Mã TCT"), new("messageStatus", "Trạng thái"), new("remark", "Ghi chú")],
            [new("messageSentCode", "Mã thông điệp gửi", Required: true), new("nntOrgID", "MST / OrgID", DefaultVal: "0101243150"), new("lkdLieu", "Loại kỳ (N/T/Q)", DefaultVal: "N"), new("kdLieu", "Kỳ dữ liệu", Required: true), new("bslThu", "Lần bổ sung", DefaultVal: "0"), new("messageTCTNCode", "Mã TCNT"), new("messageTCTCode", "Mã TCT"), new("messageStatus", "Trạng thái", DefaultVal: "SENT"), new("remark", "Ghi chú")]),
        new("mst-district", "Danh mục Quận / Huyện", "LoadData / AdminBase", "LoadData/LoadMst_District.cshtml; AdminBase/LoadMst_DistrictInSolution.cshtml",
            [new("districtCode", "Mã quận/huyện"), new("provinceCode", "Mã tỉnh"), new("districtName", "Tên quận/huyện"), new("scope", "Phạm vi"), new("flagActive", "Trạng thái")],
            [new("districtCode", "Mã quận/huyện", Required: true), new("provinceCode", "Mã tỉnh", Required: true, DefaultVal: "01"), new("districtName", "Tên quận/huyện", Required: true), new("scope", "Phạm vi (BOTH/INSOLUTION)", DefaultVal: "BOTH"), new("flagActive", "Trạng thái", DefaultVal: "1")]),
        new("mst-govtaxid", "Danh mục Cơ quan thuế (CQT)", "LoadData / AdminBase", "LoadData/LoadMst_GovTaxID.cshtml; AdminBase/LoadMst_GovTaxIDInSolution.cshtml",
            [new("govTaxID", "Mã CQT"), new("govTaxName", "Tên cơ quan thuế"), new("provinceCode", "Mã tỉnh"), new("districtCode", "Mã huyện"), new("contactPhone", "Điện thoại"), new("scope", "Phạm vi"), new("flagActive", "Trạng thái")],
            [new("govTaxID", "Mã CQT", Required: true), new("govTaxName", "Tên cơ quan thuế", Required: true), new("provinceCode", "Mã tỉnh", Required: true, DefaultVal: "01"), new("districtCode", "Mã huyện"), new("address", "Địa chỉ"), new("contactPhone", "Điện thoại"), new("scope", "Phạm vi (BOTH/INSOLUTION)", DefaultVal: "BOTH"), new("flagActive", "Trạng thái", DefaultVal: "1")]),
        new("mst-province", "Danh mục Tỉnh / Thành phố", "Mst_Province", "Mst_Province/Index.cshtml",
            [new("provinceCode", "Mã tỉnh"), new("provinceName", "Tên tỉnh / thành phố"), new("flagActive", "Trạng thái")],
            [new("provinceCode", "Mã tỉnh", Required: true), new("provinceName", "Tên tỉnh / thành phố", Required: true), new("flagActive", "Trạng thái", DefaultVal: "1")]),
        new("mst-dealer", "Danh mục Đại lý / Đối tác T-VAN", "Mst_Dealer", "Mst_Dealer/Index.cshtml",
            [new("dlCode", "Mã đại lý"), new("dlName", "Tên đại lý"), new("provinceCode", "Mã tỉnh"), new("dlPresentBy", "Người đại diện"), new("dlPhoneNo", "Điện thoại"), new("dlEmail", "Email"), new("flagActive", "Trạng thái")],
            [new("dlCode", "Mã đại lý", Required: true), new("dlName", "Tên đại lý", Required: true), new("provinceCode", "Mã tỉnh", DefaultVal: "01"), new("dlAddress", "Địa chỉ"), new("dlPresentBy", "Người đại diện"), new("dlPhoneNo", "Điện thoại"), new("dlEmail", "Email"), new("flagActive", "Trạng thái", DefaultVal: "1")]),
        new("mst-department", "Danh mục Phòng ban / Bộ phận", "Mst_Department", "Mst_Department/Index.cshtml",
            [new("departmentCode", "Mã phòng ban"), new("departmentName", "Tên phòng ban"), new("mst", "MST"), new("flagActive", "Trạng thái")],
            [new("departmentCode", "Mã phòng ban", Required: true), new("departmentName", "Tên phòng ban", Required: true), new("mst", "MST", DefaultVal: "0101243150"), new("flagActive", "Trạng thái", DefaultVal: "1")]),
        new("mst-country", "Danh mục Quốc gia", "Mst_Country", "Mst_Country/Index.cshtml",
            [new("countryCode", "Mã quốc gia"), new("countryName", "Tên quốc gia"), new("flagActive", "Trạng thái")],
            [new("countryCode", "Mã quốc gia", Required: true), new("countryName", "Tên quốc gia", Required: true), new("flagActive", "Trạng thái", DefaultVal: "1")]),
        new("mst-nnttype", "Danh mục Phân loại NNT", "Mst_NNTType", "Mst_NNTType/Index.cshtml",
            [new("nntType", "Mã loại NNT"), new("nntTypeName", "Tên loại NNT"), new("flagActive", "Trạng thái")],
            [new("nntType", "Mã loại NNT", Required: true), new("nntTypeName", "Tên loại NNT", Required: true), new("flagActive", "Trạng thái", DefaultVal: "1")]),
        new("mst-customer-nnttype", "Danh mục Phân loại Khách hàng", "Mst_CustomerNNTType", "Mst_CustomerNNTType/Index.cshtml",
            [new("customerNNTType", "Mã loại KH"), new("customerNNTTypeName", "Tên loại khách hàng"), new("remark", "Ghi chú"), new("flagActive", "Trạng thái")],
            [new("customerNNTType", "Mã loại KH", Required: true), new("customerNNTTypeName", "Tên loại khách hàng", Required: true), new("remark", "Ghi chú"), new("flagActive", "Trạng thái", DefaultVal: "1")]),
        new("invoice-temp-group", "Nhóm mẫu Hóa đơn (TempGroup)", "InvoiceTempGroup", "InvoiceTempGroup/ShowAllInvoiceTempGroup.cshtml; Import.cshtml; ViewCreate.cshtml; Update.cshtml; ViewUpdate.cshtml",
            [new("invoiceTGroupCode", "Mã nhóm mẫu"), new("invoiceTGroupName", "Tên nhóm mẫu"), new("mst", "MST"), new("vatType", "Loại VAT"), new("ttType", "Thông tư"), new("specPrdType", "Kiểu HH"), new("flagActive", "Trạng thái")],
            [new("invoiceTGroupCode", "Mã nhóm mẫu", Required: true), new("invoiceTGroupName", "Tên nhóm mẫu", Required: true), new("mst", "MST", DefaultVal: "0101243150"), new("vatType", "Loại VAT (1VAT/nVAT)", DefaultVal: "1VAT"), new("ttType", "Thông tư (TT78/C/K)", DefaultVal: "TT78"), new("specPrdType", "Kiểu HH (SPEC/PRODUCT_ID)", DefaultVal: "SPEC"), new("flagActive", "Trạng thái", DefaultVal: "1")]),
        new("temp-invoice", "Mẫu hóa đơn & Dải số phát hành", "Invoice_TempInvoice", "Invoice_TempInvoice/CreateReportbro.cshtml; LoadInvoice.cshtml; Scripts_TemInvoice_ESign.cshtml",
            [new("tInvoiceCode", "Mã mẫu"), new("tInvoiceName", "Tên mẫu hóa đơn"), new("mst", "MST"), new("invoiceType", "Loại HĐ"), new("formNo", "Mẫu số"), new("symbol", "Ký hiệu"), new("startInvoiceNo", "Từ số"), new("endInvoiceNo", "Đến số"), new("qtyRemain", "Còn lại"), new("status", "Trạng thái")],
            [new("tInvoiceCode", "Mã mẫu", Required: true), new("tInvoiceName", "Tên mẫu hóa đơn", Required: true), new("mst", "MST", DefaultVal: "0101243150"), new("invoiceType", "Loại HĐ", DefaultVal: "01GTKT"), new("formNo", "Mẫu số", DefaultVal: "1"), new("symbol", "Ký hiệu", DefaultVal: "1C26TAA"), new("invoiceTGroupCode", "Nhóm mẫu", DefaultVal: "INVOICETEMGROUP_1VAT_STD"), new("startInvoiceNo", "Từ số", Type: "number", DefaultVal: "1"), new("endInvoiceNo", "Đến số", Type: "number", DefaultVal: "1000"), new("status", "Trạng thái", DefaultVal: "DRAFT"), new("flagActive", "Hoạt động", DefaultVal: "1")]),
        new("invoice-type", "Danh mục Loại hóa đơn điện tử", "Invoice_TempInvoice", "Invoice_TempInvoice/LoadInvoiceType.cshtml; LoadInvoiceTypeByTTType.cshtml",
            [new("invoiceType", "Mã loại HĐ"), new("invoiceTypeName", "Tên loại hóa đơn"), new("ttType", "Thông tư"), new("remark", "Ghi chú"), new("flagActive", "Trạng thái")],
            [new("invoiceType", "Mã loại HĐ", Required: true), new("invoiceTypeName", "Tên loại hóa đơn", Required: true), new("ttType", "Thông tư (TT78/TT32)", DefaultVal: "TT78"), new("remark", "Ghi chú"), new("flagActive", "Trạng thái", DefaultVal: "1")]),
        new("sys-group", "Nhóm quyền người dùng (Sys_Group)", "Sys_Group", "Sys_Group/GetSysObject.cshtml; GetSysUser.cshtml",
            [new("groupCode", "Mã nhóm"), new("groupName", "Tên nhóm quyền"), new("mst", "MST"), new("flagActive", "Trạng thái")],
            [new("groupCode", "Mã nhóm", Required: true), new("groupName", "Tên nhóm quyền", Required: true), new("mst", "MST", DefaultVal: "0101243150"), new("flagActive", "Trạng thái", DefaultVal: "1")]),
        new("sys-user", "Tài khoản người dùng (Sys_User)", "Sys_User", "Sys_User/ChangePassword.cshtml; ShowPopupChangePassword.cshtml; ShowPopupChangePasswordCheckOld.cshtml",
            [new("userCode", "Tài khoản"), new("userName", "Họ và tên"), new("eMail", "Email"), new("phoneNo", "Điện thoại"), new("mst", "MST"), new("departmentCode", "Phòng ban"), new("flagSysAdmin", "Admin"), new("flagActive", "Trạng thái")],
            [new("userCode", "Tài khoản (UserCode)", Required: true), new("userName", "Họ và tên", Required: true), new("password", "Mật khẩu (≥ 8 ký tự)", Required: true), new("eMail", "Email"), new("phoneNo", "Điện thoại"), new("mst", "MST", Required: true), new("departmentCode", "Phòng ban", DefaultVal: "IT"), new("position", "Chức vụ"), new("flagSysAdmin", "Admin (1/0)", DefaultVal: "0"), new("flagActive", "Trạng thái", DefaultVal: "1")]),
        new("sys-access", "Phân quyền chức năng (Sys_Access)", "Sys_Access", "Sys_Access/GetFunction.cshtml; ShowDetailData.cshtml",
            [new("groupCode", "Mã nhóm"), new("objectCode", "Mã chức năng / Menu"), new("logLUDTimeUTC", "Cập nhật lúc"), new("logLUBy", "Người cập nhật")],
            [new("groupCode", "Mã nhóm", Required: true, DefaultVal: "GRP_ADMIN"), new("objectCode", "Mã chức năng / Menu", Required: true)]),
        new("sys-module", "Phân hệ & Gói giải pháp (Sys_Modules)", "Sys_Modules", "Sys_Modules/Index.cshtml; GetSysObject.cshtml",
            [new("moduleCode", "Mã phân hệ"), new("moduleName", "Tên phân hệ"), new("solutionCode", "Giải pháp"), new("qtyInvoice", "SL hóa đơn"), new("flagActive", "Trạng thái")],
            [new("moduleCode", "Mã phân hệ", Required: true), new("moduleName", "Tên phân hệ", Required: true), new("solutionCode", "Mã giải pháp", DefaultVal: "VinaTVAN.HDDT"), new("qtyInvoice", "SL hóa đơn", Type: "number", DefaultVal: "1000"), new("flagActive", "Trạng thái", DefaultVal: "1")]),
        new("map-user-notify", "Phân quyền nhận thông báo (Map_UserInNotifyType)", "Map_UserInNotifyType", "Map_UserInNotifyType/BindDataMap_UserInNotifyType.cshtml",
            [new("userCode", "Tài khoản"), new("notifyType", "Loại thông báo"), new("flagNotify", "Nhận TB"), new("logLUDTimeUTC", "Cập nhật lúc"), new("logLUBy", "Người cập nhật")],
            [new("userCode", "Tài khoản", Required: true, DefaultVal: "admin@dongdo.vn"), new("notifyType", "Loại thông báo", Required: true, DefaultVal: "INVOICE_ISSUE"), new("flagNotify", "Cờ nhận thông báo (1/0)", DefaultVal: "1")])
    ];

    private static readonly Dictionary<string, MasterCatalogMeta> CatalogMap =
        Catalogs.ToDictionary(c => c.Key, StringComparer.OrdinalIgnoreCase);

    [HttpGet("summary")]
    public async Task<IActionResult> Summary()
    {
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            ["nnt-list"] = await db.Nnts.CountAsync(),
            ["nnt-cks"] = await db.NntCks.CountAsync(),
            ["nnt-stop-service"] = await db.NntServiceStopRequests.CountAsync(),
            ["nnt-admin"] = await db.Nnts.CountAsync(),
            ["td400-esign"] = await db.MstGuiTongHops.CountAsync(),
            ["gth-items"] = await db.InvoiceGthItems.CountAsync(),
            ["gth-logs"] = await db.MstGuiTongHopInfos.CountAsync(),
            ["mst-district"] = await db.MstDistricts.CountAsync(),
            ["mst-govtaxid"] = await db.MstGovTaxIds.CountAsync(),
            ["mst-province"] = await db.MstProvinces.CountAsync(),
            ["mst-dealer"] = await db.MstDealers.CountAsync(),
            ["mst-department"] = await db.MstDepartments.CountAsync(),
            ["mst-country"] = await db.MstCountries.CountAsync(),
            ["mst-nnttype"] = await db.MstNntTypes.CountAsync(),
            ["mst-customer-nnttype"] = await db.MstCustomerNntTypes.CountAsync(),
            ["invoice-temp-group"] = await db.InvoiceTempGroups.CountAsync(),
            ["temp-invoice"] = await db.TempInvoices.CountAsync(),
            ["invoice-type"] = await db.MstInvoiceTypes.CountAsync(),
            ["sys-group"] = await db.SysGroups.CountAsync(),
            ["sys-user"] = await db.SysUserAccounts.CountAsync(),
            ["sys-access"] = await db.SysAccesses.CountAsync(),
            ["sys-module"] = await db.SysModules.CountAsync(),
            ["map-user-notify"] = await db.MapUserInNotifyTypes.CountAsync()
        };

        var items = Catalogs.Select(c => new
        {
            c.Key,
            c.Title,
            c.LegacyFolder,
            c.SourceFile,
            Count = counts.GetValueOrDefault(c.Key, 0),
            c.Columns,
            c.Fields
        });

        return Ok(new { ok = true, totalCatalogs = Catalogs.Count, totalRecords = counts.Values.Sum(), items });
    }

    [HttpGet("{key}")]
    public async Task<IActionResult> List(string key, [FromQuery] string? q = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 15)
    {
        if (!CatalogMap.TryGetValue(key, out var meta))
            return NotFound(new { ok = false, error = $"Không tìm thấy danh mục '{key}'." });

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);
        var kw = (q ?? "").Trim().ToLowerInvariant();

        var all = await LoadProjectedRowsAsync(meta.Key);
        if (!string.IsNullOrEmpty(kw))
        {
            all = all.Where(row => row.Values.Any(v => v != null && v.ToString()!.ToLowerInvariant().Contains(kw))).ToList();
        }

        var total = all.Count;
        var items = all.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        return Ok(new
        {
            ok = true,
            meta.Key,
            meta.Title,
            meta.LegacyFolder,
            meta.SourceFile,
            meta.Columns,
            meta.Fields,
            total,
            page,
            pageSize,
            items
        });
    }

    [HttpPost("{key}")]
    public async Task<IActionResult> Create(string key, [FromBody] JsonElement body)
    {
        if (!CatalogMap.TryGetValue(key, out var meta))
            return NotFound(new { ok = false, error = $"Không tìm thấy danh mục '{key}'." });

        var (ok, msg, id) = await CreateItemAsync(meta.Key, body);
        return ok ? Ok(new { ok = true, msg, id }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPut("{key}/{id:int}")]
    public async Task<IActionResult> Update(string key, int id, [FromBody] JsonElement body)
    {
        if (!CatalogMap.TryGetValue(key, out var meta))
            return NotFound(new { ok = false, error = $"Không tìm thấy danh mục '{key}'." });

        var (ok, msg) = await UpdateItemAsync(meta.Key, id, body);
        if (!ok && msg.Contains("Không tìm thấy")) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok = true, msg, id }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpDelete("{key}/{id:int}")]
    public async Task<IActionResult> Delete(string key, int id)
    {
        if (!CatalogMap.TryGetValue(key, out var meta))
            return NotFound(new { ok = false, error = $"Không tìm thấy danh mục '{key}'." });

        var (ok, msg) = await DeleteItemAsync(meta.Key, id);
        if (!ok) return NotFound(new { ok = false, error = msg });
        return Ok(new { ok = true, msg, id });
    }

    private async Task<List<Dictionary<string, object?>>> LoadProjectedRowsAsync(string key)
    {
        return key switch
        {
            "nnt-list" => (await db.Nnts.AsNoTracking().OrderByDescending(x => x.Id).ToListAsync())
                .Select(x => Row(x.Id, ("mst", x.Mst), ("name", x.Name), ("shortName", x.ShortName), ("address", x.Address), ("email", x.Email), ("provinceCode", x.ProvinceCode), ("govTaxId", x.GovTaxId), ("dlCode", x.DlCode), ("flagActive", x.FlagActive))).ToList(),
            "nnt-cks" => (await db.NntCks.AsNoTracking().Include(x => x.Nnt).OrderByDescending(x => x.Id).ToListAsync())
                .Select(x => Row(x.Id, ("nntId", x.NntId), ("mst", x.Nnt?.Mst ?? ""), ("caNumber", x.CaNumber), ("caOrg", x.CaOrg), ("subject", x.Subject), ("caEffDTimeUtcStart", x.CaEffDTimeUtcStart), ("caEffDTimeUtcEnd", x.CaEffDTimeUtcEnd), ("ctsPath", x.CtsPath), ("flagActive", x.FlagActive))).ToList(),
            "nnt-stop-service" => (await db.NntServiceStopRequests.AsNoTracking().OrderByDescending(x => x.Id).ToListAsync())
                .Select(x => Row(x.Id, ("mst", x.MST), ("nntFullName", x.NNTFullName), ("govTaxName", x.GovTaxName), ("serviceStopReason", x.ServiceStopReason), ("serviceStopDetails", x.ServiceStopDetails), ("reqStopDate", x.ReqStopDate), ("signatureSerial", x.SignatureSerial), ("status", x.Status))).ToList(),
            "nnt-admin" => (await db.Nnts.AsNoTracking().OrderByDescending(x => x.Id).ToListAsync())
                .Select(x => Row(x.Id, ("mst", x.Mst), ("name", x.Name), ("dlCode", x.DlCode), ("packageCode", x.PackageCode), ("qtyLicense", x.QtyLicense), ("tctStatus", x.TctStatus), ("registerStatus", x.RegisterStatus), ("flagActive", x.FlagActive))).ToList(),
            "td400-esign" => (await db.MstGuiTongHops.AsNoTracking().OrderByDescending(x => x.Id).ToListAsync())
                .Select(x => Row(x.Id, ("sbthDLieu", x.SBTHDLieu), ("mst", x.MST), ("tnnt", x.TNNT), ("lkdLieu", x.LKDLieu), ("kdLieu", x.KDLieu), ("bslThu", x.BSLThu), ("signMode", x.SignMode), ("serialNumberCA", x.SerialNumberCA), ("messageStatus", x.MessageStatus), ("messageSentCode", x.MessageSentCode))).ToList(),
            "gth-items" => (await db.InvoiceGthItems.AsNoTracking().OrderByDescending(x => x.Id).ToListAsync())
                .Select(x => Row(x.Id, ("invoiceCode", x.InvoiceCode), ("mst", x.Mst), ("lkdLieu", x.LKDLieu), ("kdLieu", x.KDLieu), ("bslThu", x.BSLThu), ("formNo", x.FormNo), ("sign", x.Sign), ("invoiceNo", x.InvoiceNo), ("customerNNTBuyerName", x.CustomerNNTBuyerName), ("totalValInvoice", x.TotalValInvoice), ("totalValVAT", x.TotalValVAT), ("totalValPmt", x.TotalValPmt), ("tThai", x.TThai))).ToList(),
            "gth-logs" => (await db.MstGuiTongHopInfos.AsNoTracking().OrderByDescending(x => x.Id).ToListAsync())
                .Select(x => Row(x.Id, ("messageSentCode", x.MessageSentCode), ("nntOrgID", x.NntOrgID), ("lkdLieu", x.LKDLieu), ("kdLieu", x.KDLieu), ("bslThu", x.BSLThu), ("messageTCTNCode", x.MessageTCTNCode), ("messageTCTCode", x.MessageTCTCode), ("messageStatus", x.MessageStatus), ("remark", x.Remark))).ToList(),
            "mst-district" => (await db.MstDistricts.AsNoTracking().OrderBy(x => x.ProvinceCode).ThenBy(x => x.DistrictCode).ToListAsync())
                .Select(x => Row(x.Id, ("districtCode", x.DistrictCode), ("provinceCode", x.ProvinceCode), ("districtName", x.DistrictName), ("scope", x.Scope), ("flagActive", x.FlagActive))).ToList(),
            "mst-govtaxid" => (await db.MstGovTaxIds.AsNoTracking().OrderBy(x => x.ProvinceCode).ThenBy(x => x.GovTaxID).ToListAsync())
                .Select(x => Row(x.Id, ("govTaxID", x.GovTaxID), ("govTaxName", x.GovTaxName), ("provinceCode", x.ProvinceCode), ("districtCode", x.DistrictCode), ("address", x.Address), ("contactPhone", x.ContactPhone), ("scope", x.Scope), ("flagActive", x.FlagActive))).ToList(),
            "mst-province" => (await db.MstProvinces.AsNoTracking().OrderBy(x => x.ProvinceCode).ToListAsync())
                .Select(x => Row(x.Id, ("provinceCode", x.ProvinceCode), ("provinceName", x.ProvinceName), ("flagActive", x.FlagActive))).ToList(),
            "mst-dealer" => (await db.MstDealers.AsNoTracking().OrderBy(x => x.DLCode).ToListAsync())
                .Select(x => Row(x.Id, ("dlCode", x.DLCode), ("dlName", x.DLName), ("provinceCode", x.ProvinceCode), ("dlAddress", x.DLAddress), ("dlPresentBy", x.DLPresentBy), ("dlPhoneNo", x.DLPhoneNo), ("dlEmail", x.DLEmail), ("flagActive", x.FlagActive))).ToList(),
            "mst-department" => (await db.MstDepartments.AsNoTracking().OrderBy(x => x.DepartmentCode).ToListAsync())
                .Select(x => Row(x.Id, ("departmentCode", x.DepartmentCode), ("departmentName", x.DepartmentName), ("mst", x.MST), ("flagActive", x.FlagActive))).ToList(),
            "mst-country" => (await db.MstCountries.AsNoTracking().OrderBy(x => x.CountryCode).ToListAsync())
                .Select(x => Row(x.Id, ("countryCode", x.CountryCode), ("countryName", x.CountryName), ("flagActive", x.FlagActive))).ToList(),
            "mst-nnttype" => (await db.MstNntTypes.AsNoTracking().OrderBy(x => x.NNTType).ToListAsync())
                .Select(x => Row(x.Id, ("nntType", x.NNTType), ("nntTypeName", x.NNTTypeName), ("flagActive", x.FlagActive))).ToList(),
            "mst-customer-nnttype" => (await db.MstCustomerNntTypes.AsNoTracking().OrderBy(x => x.CustomerNNTType).ToListAsync())
                .Select(x => Row(x.Id, ("customerNNTType", x.CustomerNNTType), ("customerNNTTypeName", x.CustomerNNTTypeName), ("remark", x.Remark), ("flagActive", x.FlagActive))).ToList(),
            "invoice-temp-group" => (await db.InvoiceTempGroups.AsNoTracking().OrderByDescending(x => x.Id).ToListAsync())
                .Select(x => Row(x.Id, ("invoiceTGroupCode", x.InvoiceTGroupCode), ("invoiceTGroupName", x.InvoiceTGroupName), ("mst", x.Mst), ("vatType", x.VatType), ("ttType", x.TtType), ("specPrdType", x.SpecPrdType), ("flagActive", x.FlagActive))).ToList(),
            "temp-invoice" => (await db.TempInvoices.AsNoTracking().OrderByDescending(x => x.Id).ToListAsync())
                .Select(x => Row(x.Id, ("tInvoiceCode", x.TInvoiceCode), ("tInvoiceName", x.TInvoiceName), ("mst", x.Mst), ("invoiceType", x.InvoiceType), ("formNo", x.FormNo), ("symbol", x.Symbol), ("invoiceTGroupCode", x.InvoiceTGroupCode), ("startInvoiceNo", x.StartInvoiceNo), ("endInvoiceNo", x.EndInvoiceNo), ("qtyRemain", x.QtyRemain), ("status", x.Status), ("flagActive", x.FlagActive))).ToList(),
            "invoice-type" => (await db.MstInvoiceTypes.AsNoTracking().OrderBy(x => x.InvoiceType).ToListAsync())
                .Select(x => Row(x.Id, ("invoiceType", x.InvoiceType), ("invoiceTypeName", x.InvoiceTypeName), ("ttType", x.TtType), ("remark", x.Remark), ("flagActive", x.FlagActive))).ToList(),
            "sys-group" => (await db.SysGroups.AsNoTracking().OrderBy(x => x.GroupCode).ToListAsync())
                .Select(x => Row(x.Id, ("groupCode", x.GroupCode), ("groupName", x.GroupName), ("mst", x.MST), ("flagActive", x.FlagActive))).ToList(),
            "sys-user" => (await db.SysUserAccounts.AsNoTracking().OrderBy(x => x.UserCode).ToListAsync())
                .Select(x => Row(x.Id, ("userCode", x.UserCode), ("userName", x.UserName), ("eMail", x.EMail), ("phoneNo", x.PhoneNo), ("mst", x.MST), ("departmentCode", x.DepartmentCode), ("position", x.Position), ("flagSysAdmin", x.FlagSysAdmin), ("flagActive", x.FlagActive))).ToList(),
            "sys-access" => (await db.SysAccesses.AsNoTracking().OrderBy(x => x.GroupCode).ThenBy(x => x.ObjectCode).ToListAsync())
                .Select(x => Row(x.Id, ("groupCode", x.GroupCode), ("objectCode", x.ObjectCode), ("logLUDTimeUTC", x.LogLUDTimeUTC), ("logLUBy", x.LogLUBy))).ToList(),
            "sys-module" => (await db.SysModules.AsNoTracking().OrderBy(x => x.ModuleCode).ToListAsync())
                .Select(x => Row(x.Id, ("moduleCode", x.ModuleCode), ("moduleName", x.ModuleName), ("solutionCode", x.SolutionCode), ("qtyInvoice", x.QtyInvoice), ("flagActive", x.FlagActive))).ToList(),
            "map-user-notify" => (await db.MapUserInNotifyTypes.AsNoTracking().OrderBy(x => x.UserCode).ThenBy(x => x.NotifyType).ToListAsync())
                .Select(x => Row(x.Id, ("userCode", x.UserCode), ("notifyType", x.NotifyType), ("flagNotify", x.FlagNotify), ("logLUDTimeUTC", x.LogLUDTimeUTC), ("logLUBy", x.LogLUBy))).ToList(),
            _ => new()
        };
    }

    private async Task<(bool ok, string msg, int id)> CreateItemAsync(string key, JsonElement b)
    {
        var nowStr = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        var actor = HttpContext?.User?.Identity?.Name ?? "master-ui";

        switch (key)
        {
            case "nnt-list":
            case "nnt-admin":
            {
                var mst = S(b, "mst");
                var name = S(b, "name");
                if (string.IsNullOrWhiteSpace(mst) || string.IsNullOrWhiteSpace(name))
                    return (false, "Cần nhập MST và Tên doanh nghiệp.", 0);
                if (await db.Nnts.AnyAsync(x => x.Mst == mst))
                    return (false, $"MST '{mst}' đã tồn tại.", 0);
                var e = new Nnt
                {
                    Mst = mst,
                    Name = name,
                    ShortName = SNull(b, "shortName") ?? mst,
                    Address = SNull(b, "address") ?? "Hà Nội",
                    Email = SNull(b, "email"),
                    ProvinceCode = SNull(b, "provinceCode") ?? "01",
                    GovTaxId = SNull(b, "govTaxId") ?? "10100",
                    DlCode = SNull(b, "dlCode") ?? "VINATVAN",
                    PackageCode = SNull(b, "packageCode") ?? "TVAN_PRO_1000",
                    QtyLicense = IntVal(b, "qtyLicense", 1),
                    TctStatus = SNull(b, "tctStatus") ?? "1",
                    RegisterStatus = SNull(b, "registerStatus") ?? "APPROVE",
                    FlagActive = SNull(b, "flagActive") ?? "1",
                    LogLuDTimeUtc = DateTime.UtcNow,
                    LogLuBy = actor
                };
                db.Nnts.Add(e);
                await db.SaveChangesAsync();
                return (true, $"Đã tạo NNT '{e.Mst}'.", e.Id);
            }
            case "nnt-cks":
            {
                var mst = S(b, "mst");
                var caNumber = S(b, "caNumber");
                if (string.IsNullOrWhiteSpace(mst) || string.IsNullOrWhiteSpace(caNumber))
                    return (false, "Cần nhập MST và Số serial CKS.", 0);
                var nnt = await db.Nnts.FirstOrDefaultAsync(x => x.Mst == mst);
                if (nnt == null) return (false, $"Không tìm thấy NNT có MST '{mst}'.", 0);
                if (await db.NntCks.AnyAsync(x => x.NntId == nnt.Id && x.CaNumber == caNumber))
                    return (false, $"Serial CKS '{caNumber}' đã tồn tại cho MST '{mst}'.", 0);
                var e = new NntCks
                {
                    NntId = nnt.Id,
                    CaNumber = caNumber,
                    CaOrg = SNull(b, "caOrg") ?? "VNPT-CA",
                    Subject = SNull(b, "subject") ?? $"CN={nnt.Name}, MST={nnt.Mst}",
                    CaEffDTimeUtcStart = SNull(b, "caEffDTimeUtcStart") ?? "2025-01-01 00:00:00",
                    CaEffDTimeUtcEnd = SNull(b, "caEffDTimeUtcEnd") ?? "2028-01-01 00:00:00",
                    CtsPath = SNull(b, "ctsPath") ?? $"cert/{mst}.pfx",
                    FlagActive = SNull(b, "flagActive") ?? "1"
                };
                db.NntCks.Add(e);
                await db.SaveChangesAsync();
                return (true, $"Đã thêm CKS '{e.CaNumber}'.", e.Id);
            }
            case "nnt-stop-service":
            {
                var mst = S(b, "mst");
                var details = S(b, "serviceStopDetails");
                if (string.IsNullOrWhiteSpace(mst) || string.IsNullOrWhiteSpace(details))
                    return (false, "Cần nhập MST và Chi tiết lý do ngừng.", 0);
                var nnt = await db.Nnts.FirstOrDefaultAsync(x => x.Mst == mst);
                var e = new NntServiceStopRequest
                {
                    MST = mst,
                    NNTFullName = SNull(b, "nntFullName") ?? nnt?.Name ?? mst,
                    GovTaxName = SNull(b, "govTaxName") ?? "Cục Thuế TP. Hà Nội",
                    ServiceStopReason = SNull(b, "serviceStopReason") ?? "1",
                    ServiceStopDetails = details,
                    ReqStopDate = SNull(b, "reqStopDate") ?? DateTime.Today.ToString("yyyy-MM-dd"),
                    SignatureSerial = SNull(b, "signatureSerial"),
                    Status = SNull(b, "status") ?? "DRAFT",
                    LogLUDTimeUTC = nowStr,
                    LogLUBy = actor
                };
                db.NntServiceStopRequests.Add(e);
                await db.SaveChangesAsync();
                return (true, $"Đã tạo hồ sơ ngừng dịch vụ cho MST '{mst}'.", e.Id);
            }
            case "td400-esign":
            {
                var sbth = S(b, "sbthDLieu");
                var mst = S(b, "mst");
                var kd = S(b, "kdLieu");
                if (string.IsNullOrWhiteSpace(sbth) || string.IsNullOrWhiteSpace(mst) || string.IsNullOrWhiteSpace(kd))
                    return (false, "Cần nhập Số bảng tổng hợp, MST và Kỳ dữ liệu.", 0);
                if (await db.MstGuiTongHops.AnyAsync(x => x.SBTHDLieu == sbth))
                    return (false, $"Số BTH '{sbth}' đã tồn tại.", 0);
                var nnt = await db.Nnts.FirstOrDefaultAsync(x => x.Mst == mst);
                var e = new MstGuiTongHop
                {
                    SBTHDLieu = sbth,
                    MST = mst,
                    TNNT = SNull(b, "tnnt") ?? nnt?.Name ?? mst,
                    LKDLieu = SNull(b, "lkdLieu") ?? "N",
                    KDLieu = kd,
                    BSLThu = SNull(b, "bslThu") ?? "0",
                    NLap = DateTime.Today.ToString("yyyy-MM-dd"),
                    SignMode = SNull(b, "signMode") ?? "CLIENT_TOKEN",
                    SerialNumberCA = SNull(b, "serialNumberCA"),
                    MessageStatus = SNull(b, "messageStatus") ?? "SENT",
                    MessageSentCode = SNull(b, "messageSentCode") ?? $"TD400-{DateTime.UtcNow:yyyyMMddHHmmss}",
                    LogLUDTimeUTC = nowStr,
                    LogLUBy = actor
                };
                db.MstGuiTongHops.Add(e);
                await db.SaveChangesAsync();
                return (true, $"Đã tạo TD400 '{sbth}'.", e.Id);
            }
            case "gth-items":
            {
                var code = S(b, "invoiceCode");
                var mst = S(b, "mst");
                var kd = S(b, "kdLieu");
                if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(mst) || string.IsNullOrWhiteSpace(kd))
                    return (false, "Cần nhập Mã hóa đơn, MST và Kỳ dữ liệu.", 0);
                if (await db.InvoiceGthItems.AnyAsync(x => x.InvoiceCode == code))
                    return (false, $"Mã HĐ GTH '{code}' đã tồn tại.", 0);
                var e = new InvoiceGthItem
                {
                    InvoiceCode = code,
                    Mst = mst,
                    LKDLieu = SNull(b, "lkdLieu") ?? "N",
                    KDLieu = kd,
                    BSLThu = SNull(b, "bslThu") ?? "0",
                    FormNo = SNull(b, "formNo") ?? "1",
                    Sign = SNull(b, "sign") ?? "1C26TAA",
                    InvoiceNo = SNull(b, "invoiceNo") ?? "00000001",
                    CustomerNNTBuyerName = SNull(b, "customerNNTBuyerName"),
                    TotalValInvoice = DecVal(b, "totalValInvoice", 0m),
                    TotalValVAT = DecVal(b, "totalValVAT", 0m),
                    TotalValPmt = DecVal(b, "totalValPmt", 0m),
                    TThai = SNull(b, "tThai") ?? "0"
                };
                db.InvoiceGthItems.Add(e);
                await db.SaveChangesAsync();
                return (true, $"Đã tạo hóa đơn GTH '{code}'.", e.Id);
            }
            case "gth-logs":
            {
                var code = S(b, "messageSentCode");
                var kd = S(b, "kdLieu");
                if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(kd))
                    return (false, "Cần nhập Mã thông điệp gửi và Kỳ dữ liệu.", 0);
                if (await db.MstGuiTongHopInfos.AnyAsync(x => x.MessageSentCode == code))
                    return (false, $"Mã thông điệp '{code}' đã tồn tại.", 0);
                var e = new MstGuiTongHopInfo
                {
                    MessageSentCode = code,
                    NntOrgID = SNull(b, "nntOrgID") ?? "0101243150",
                    LKDLieu = SNull(b, "lkdLieu") ?? "N",
                    KDLieu = kd,
                    BSLThu = SNull(b, "bslThu") ?? "0",
                    MessageTCTNCode = SNull(b, "messageTCTNCode"),
                    MessageTCTCode = SNull(b, "messageTCTCode"),
                    MessageStatus = SNull(b, "messageStatus") ?? "SENT",
                    Remark = SNull(b, "remark"),
                    LogLUDTimeUTC = nowStr,
                    LogLUBy = actor
                };
                db.MstGuiTongHopInfos.Add(e);
                await db.SaveChangesAsync();
                return (true, $"Đã thêm log truyền nhận '{code}'.", e.Id);
            }
            case "mst-district":
            {
                var code = S(b, "districtCode");
                var pcode = S(b, "provinceCode");
                var name = S(b, "districtName");
                if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(pcode) || string.IsNullOrWhiteSpace(name))
                    return (false, "Cần nhập Mã quận/huyện, Mã tỉnh và Tên quận/huyện.", 0);
                if (await db.MstDistricts.AnyAsync(x => x.DistrictCode == code))
                    return (false, $"Mã quận/huyện '{code}' đã tồn tại.", 0);
                var e = new MstDistrict { DistrictCode = code, ProvinceCode = pcode, DistrictName = name, Scope = SNull(b, "scope") ?? "BOTH", FlagActive = SNull(b, "flagActive") ?? "1", LogLuDTimeUtc = DateTime.UtcNow, LogLuBy = actor };
                db.MstDistricts.Add(e);
                await db.SaveChangesAsync();
                return (true, $"Đã thêm quận/huyện '{code}'.", e.Id);
            }
            case "mst-govtaxid":
            {
                var code = S(b, "govTaxID");
                var pcode = S(b, "provinceCode");
                var name = S(b, "govTaxName");
                if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(pcode) || string.IsNullOrWhiteSpace(name))
                    return (false, "Cần nhập Mã CQT, Mã tỉnh và Tên CQT.", 0);
                if (await db.MstGovTaxIds.AnyAsync(x => x.GovTaxID == code))
                    return (false, $"Mã CQT '{code}' đã tồn tại.", 0);
                var e = new MstGovTaxId { GovTaxID = code, GovTaxName = name, ProvinceCode = pcode, DistrictCode = SNull(b, "districtCode"), Address = SNull(b, "address"), ContactPhone = SNull(b, "contactPhone"), Scope = SNull(b, "scope") ?? "BOTH", FlagActive = SNull(b, "flagActive") ?? "1", LogLUDTimeUTC = nowStr, LogLUBy = actor };
                db.MstGovTaxIds.Add(e);
                await db.SaveChangesAsync();
                return (true, $"Đã thêm CQT '{code}'.", e.Id);
            }
            case "mst-province":
            {
                var code = S(b, "provinceCode");
                var name = S(b, "provinceName");
                if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
                    return (false, "Cần nhập Mã tỉnh và Tên tỉnh/TP.", 0);
                if (await db.MstProvinces.AnyAsync(x => x.ProvinceCode == code))
                    return (false, $"Mã tỉnh '{code}' đã tồn tại.", 0);
                var e = new MstProvince { ProvinceCode = code, ProvinceName = name, FlagActive = SNull(b, "flagActive") ?? "1", LogLuDTimeUtc = DateTime.UtcNow, LogLuBy = actor };
                db.MstProvinces.Add(e);
                await db.SaveChangesAsync();
                return (true, $"Đã thêm tỉnh/TP '{code}'.", e.Id);
            }
            case "mst-dealer":
            {
                var code = S(b, "dlCode");
                var name = S(b, "dlName");
                if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
                    return (false, "Cần nhập Mã đại lý và Tên đại lý.", 0);
                if (await db.MstDealers.AnyAsync(x => x.DLCode == code))
                    return (false, $"Mã đại lý '{code}' đã tồn tại.", 0);
                var e = new MstDealer { DLCode = code, DLName = name, ProvinceCode = SNull(b, "provinceCode"), DLAddress = SNull(b, "dlAddress"), DLPresentBy = SNull(b, "dlPresentBy"), DLPhoneNo = SNull(b, "dlPhoneNo"), DLEmail = SNull(b, "dlEmail"), FlagActive = SNull(b, "flagActive") ?? "1", LogLUDTimeUTC = nowStr, LogLUBy = actor };
                db.MstDealers.Add(e);
                await db.SaveChangesAsync();
                return (true, $"Đã thêm đại lý '{code}'.", e.Id);
            }
            case "mst-department":
            {
                var code = S(b, "departmentCode");
                var name = S(b, "departmentName");
                if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
                    return (false, "Cần nhập Mã phòng ban và Tên phòng ban.", 0);
                if (await db.MstDepartments.AnyAsync(x => x.DepartmentCode == code))
                    return (false, $"Mã phòng ban '{code}' đã tồn tại.", 0);
                var e = new MstDepartment { DepartmentCode = code, DepartmentName = name, MST = SNull(b, "mst") ?? "0101243150", FlagActive = SNull(b, "flagActive") ?? "1", LogLUDTimeUTC = nowStr, LogLUBy = actor };
                db.MstDepartments.Add(e);
                await db.SaveChangesAsync();
                return (true, $"Đã thêm phòng ban '{code}'.", e.Id);
            }
            case "mst-country":
            {
                var code = S(b, "countryCode");
                var name = S(b, "countryName");
                if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
                    return (false, "Cần nhập Mã quốc gia và Tên quốc gia.", 0);
                if (await db.MstCountries.AnyAsync(x => x.CountryCode == code))
                    return (false, $"Mã quốc gia '{code}' đã tồn tại.", 0);
                var e = new MstCountry { CountryCode = code, CountryName = name, FlagActive = SNull(b, "flagActive") ?? "1", LogLUDTimeUTC = nowStr, LogLUBy = actor };
                db.MstCountries.Add(e);
                await db.SaveChangesAsync();
                return (true, $"Đã thêm quốc gia '{code}'.", e.Id);
            }
            case "mst-nnttype":
            {
                var code = S(b, "nntType");
                var name = S(b, "nntTypeName");
                if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
                    return (false, "Cần nhập Mã loại NNT và Tên loại NNT.", 0);
                if (await db.MstNntTypes.AnyAsync(x => x.NNTType == code))
                    return (false, $"Loại NNT '{code}' đã tồn tại.", 0);
                var e = new MstNntType { NNTType = code, NNTTypeName = name, FlagActive = SNull(b, "flagActive") ?? "1", LogLUDTimeUTC = nowStr, LogLUBy = actor };
                db.MstNntTypes.Add(e);
                await db.SaveChangesAsync();
                return (true, $"Đã thêm loại NNT '{code}'.", e.Id);
            }
            case "mst-customer-nnttype":
            {
                var code = S(b, "customerNNTType");
                var name = S(b, "customerNNTTypeName");
                if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
                    return (false, "Cần nhập Mã loại KH và Tên loại KH.", 0);
                if (await db.MstCustomerNntTypes.AnyAsync(x => x.CustomerNNTType == code))
                    return (false, $"Loại KH '{code}' đã tồn tại.", 0);
                var e = new MstCustomerNntType { CustomerNNTType = code, CustomerNNTTypeName = name, Remark = SNull(b, "remark"), FlagActive = SNull(b, "flagActive") ?? "1", LogLUDTimeUTC = nowStr, LogLUBy = actor };
                db.MstCustomerNntTypes.Add(e);
                await db.SaveChangesAsync();
                return (true, $"Đã thêm loại KH '{code}'.", e.Id);
            }
            case "invoice-temp-group":
            {
                var code = S(b, "invoiceTGroupCode");
                var name = S(b, "invoiceTGroupName");
                if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
                    return (false, "Cần nhập Mã nhóm mẫu và Tên nhóm mẫu.", 0);
                if (await db.InvoiceTempGroups.AnyAsync(x => x.InvoiceTGroupCode == code))
                    return (false, $"Nhóm mẫu '{code}' đã tồn tại.", 0);
                var e = new InvoiceTempGroup { InvoiceTGroupCode = code, InvoiceTGroupName = name, Mst = SNull(b, "mst") ?? "0101243150", VatType = SNull(b, "vatType") ?? "1VAT", TtType = SNull(b, "ttType") ?? "TT78", SpecPrdType = SNull(b, "specPrdType") ?? "SPEC", FlagActive = SNull(b, "flagActive") ?? "1", LogLuDTimeUtc = DateTime.UtcNow, LogLuBy = actor };
                db.InvoiceTempGroups.Add(e);
                await db.SaveChangesAsync();
                return (true, $"Đã thêm nhóm mẫu '{code}'.", e.Id);
            }
            case "temp-invoice":
            {
                var code = S(b, "tInvoiceCode");
                var name = S(b, "tInvoiceName");
                if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
                    return (false, "Cần nhập Mã mẫu và Tên mẫu hóa đơn.", 0);
                if (await db.TempInvoices.AnyAsync(x => x.TInvoiceCode == code))
                    return (false, $"Mã mẫu '{code}' đã tồn tại.", 0);
                var startNo = IntVal(b, "startInvoiceNo", 1);
                var endNo = IntVal(b, "endInvoiceNo", 1000);
                var mst = SNull(b, "mst") ?? "0101243150";
                var nnt = await db.Nnts.FirstOrDefaultAsync(x => x.Mst == mst);
                var e = new TempInvoice
                {
                    NntId = nnt?.Id,
                    TInvoiceCode = code,
                    TInvoiceName = name,
                    Mst = mst,
                    NntName = nnt?.Name,
                    InvoiceType = SNull(b, "invoiceType") ?? "01GTKT",
                    FormNo = SNull(b, "formNo") ?? "1",
                    Symbol = SNull(b, "symbol") ?? "1C26TAA",
                    InvoiceTGroupCode = SNull(b, "invoiceTGroupCode") ?? "INVOICETEMGROUP_1VAT_STD",
                    StartInvoiceNo = startNo,
                    EndInvoiceNo = endNo,
                    QtyRemain = Math.Max(0, endNo - startNo + 1),
                    Status = SNull(b, "status") ?? "DRAFT",
                    FlagActive = SNull(b, "flagActive") ?? "1",
                    CreateBy = actor
                };
                db.TempInvoices.Add(e);
                await db.SaveChangesAsync();
                return (true, $"Đã thêm mẫu hóa đơn '{code}'.", e.Id);
            }
            case "invoice-type":
            {
                var code = S(b, "invoiceType");
                var name = S(b, "invoiceTypeName");
                if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
                    return (false, "Cần nhập Mã loại HĐ và Tên loại HĐ.", 0);
                if (await db.MstInvoiceTypes.AnyAsync(x => x.InvoiceType == code))
                    return (false, $"Loại HĐ '{code}' đã tồn tại.", 0);
                var e = new MstInvoiceType { InvoiceType = code, InvoiceTypeName = name, TtType = SNull(b, "ttType") ?? "TT78", Remark = SNull(b, "remark"), FlagActive = SNull(b, "flagActive") ?? "1", LogLuDTimeUtc = DateTime.UtcNow, LogLuBy = actor };
                db.MstInvoiceTypes.Add(e);
                await db.SaveChangesAsync();
                return (true, $"Đã thêm loại HĐ '{code}'.", e.Id);
            }
            case "sys-group":
            {
                var code = S(b, "groupCode");
                var name = S(b, "groupName");
                if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
                    return (false, "Cần nhập Mã nhóm và Tên nhóm quyền.", 0);
                if (await db.SysGroups.AnyAsync(x => x.GroupCode == code))
                    return (false, $"Mã nhóm '{code}' đã tồn tại.", 0);
                var e = new SysGroup { GroupCode = code, GroupName = name, MST = SNull(b, "mst") ?? "0101243150", FlagActive = SNull(b, "flagActive") ?? "1", LogLUDTimeUTC = nowStr, LogLUBy = actor };
                db.SysGroups.Add(e);
                await db.SaveChangesAsync();
                return (true, $"Đã thêm nhóm quyền '{code}'.", e.Id);
            }
            case "sys-user":
            {
                var code = S(b, "userCode");
                var name = S(b, "userName");
                if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
                    return (false, "Cần nhập Tài khoản và Họ tên.", 0);
                if (await db.SysUserAccounts.AnyAsync(x => x.UserCode == code))
                    return (false, $"Tài khoản '{code}' đã tồn tại.", 0);
                var pwd = SNull(b, "password");
                if (string.IsNullOrWhiteSpace(pwd) || pwd.Length < 8)
                    return (false, "Cần nhập Mật khẩu (tối thiểu 8 ký tự).", 0);
                var userMst = SNull(b, "mst");
                if (string.IsNullOrWhiteSpace(userMst))
                    return (false, "Cần nhập MST đơn vị.", 0);
                var e = new SysUserAccount { UserCode = code, UserName = name, UserPasswordHash = TurboBService.HashPassword(pwd), EMail = SNull(b, "eMail") ?? code, PhoneNo = SNull(b, "phoneNo"), MST = userMst, DepartmentCode = SNull(b, "departmentCode"), Position = SNull(b, "position"), FlagSysAdmin = SNull(b, "flagSysAdmin") ?? "0", FlagActive = SNull(b, "flagActive") ?? "1", LogLUDTimeUTC = nowStr, LogLUBy = actor };
                db.SysUserAccounts.Add(e);
                await db.SaveChangesAsync();
                return (true, $"Đã thêm tài khoản '{code}'.", e.Id);
            }
            case "sys-access":
            {
                var grp = S(b, "groupCode");
                var obj = S(b, "objectCode");
                if (string.IsNullOrWhiteSpace(grp) || string.IsNullOrWhiteSpace(obj))
                    return (false, "Cần nhập Mã nhóm và Mã chức năng.", 0);
                if (await db.SysAccesses.AnyAsync(x => x.GroupCode == grp && x.ObjectCode == obj))
                    return (false, $"Quyền '{grp} -> {obj}' đã tồn tại.", 0);
                var e = new SysAccess { GroupCode = grp, ObjectCode = obj, LogLUDTimeUTC = nowStr, LogLUBy = actor };
                db.SysAccesses.Add(e);
                await db.SaveChangesAsync();
                return (true, $"Đã cấp quyền '{grp} -> {obj}'.", e.Id);
            }
            case "sys-module":
            {
                var code = S(b, "moduleCode");
                var name = S(b, "moduleName");
                if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
                    return (false, "Cần nhập Mã phân hệ và Tên phân hệ.", 0);
                if (await db.SysModules.AnyAsync(x => x.ModuleCode == code))
                    return (false, $"Phân hệ '{code}' đã tồn tại.", 0);
                var e = new SysModule { ModuleCode = code, ModuleName = name, SolutionCode = SNull(b, "solutionCode") ?? "VinaTVAN.HDDT", QtyInvoice = IntVal(b, "qtyInvoice", 1000), FlagActive = SNull(b, "flagActive") ?? "1", LogLUDTimeUTC = nowStr, LogLUBy = actor };
                db.SysModules.Add(e);
                await db.SaveChangesAsync();
                return (true, $"Đã thêm phân hệ '{code}'.", e.Id);
            }
            case "map-user-notify":
            {
                var userCode = S(b, "userCode");
                var notifyType = S(b, "notifyType");
                if (string.IsNullOrWhiteSpace(userCode) || string.IsNullOrWhiteSpace(notifyType))
                    return (false, "Cần nhập Tài khoản và Loại thông báo.", 0);
                if (await db.MapUserInNotifyTypes.AnyAsync(x => x.UserCode == userCode && x.NotifyType == notifyType))
                    return (false, $"Cấu hình '{userCode} / {notifyType}' đã tồn tại.", 0);
                var e = new MapUserInNotifyType { UserCode = userCode, NotifyType = notifyType, FlagNotify = SNull(b, "flagNotify") ?? "1", LogLUDTimeUTC = nowStr, LogLUBy = actor };
                db.MapUserInNotifyTypes.Add(e);
                await db.SaveChangesAsync();
                return (true, $"Đã thêm phân quyền thông báo '{userCode} / {notifyType}'.", e.Id);
            }
            default:
                return (false, $"Danh mục '{key}' không hỗ trợ tạo mới.", 0);
        }
    }

    private async Task<(bool ok, string msg)> UpdateItemAsync(string key, int id, JsonElement b)
    {
        var nowStr = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        var actor = HttpContext?.User?.Identity?.Name ?? "master-ui";

        switch (key)
        {
            case "nnt-list":
            case "nnt-admin":
            {
                var e = await db.Nnts.FirstOrDefaultAsync(x => x.Id == id);
                if (e == null) return (false, "Không tìm thấy bản ghi NNT.");
                if (Has(b, "name")) e.Name = S(b, "name");
                if (Has(b, "shortName")) e.ShortName = SNull(b, "shortName");
                if (Has(b, "address")) e.Address = SNull(b, "address");
                if (Has(b, "email")) e.Email = SNull(b, "email");
                if (Has(b, "provinceCode")) e.ProvinceCode = SNull(b, "provinceCode");
                if (Has(b, "govTaxId")) e.GovTaxId = SNull(b, "govTaxId");
                if (Has(b, "dlCode")) e.DlCode = SNull(b, "dlCode");
                if (Has(b, "packageCode")) e.PackageCode = SNull(b, "packageCode");
                if (Has(b, "qtyLicense")) e.QtyLicense = IntVal(b, "qtyLicense", e.QtyLicense);
                if (Has(b, "tctStatus")) e.TctStatus = SNull(b, "tctStatus");
                if (Has(b, "registerStatus")) e.RegisterStatus = SNull(b, "registerStatus");
                if (Has(b, "flagActive")) e.FlagActive = SNull(b, "flagActive") ?? e.FlagActive;
                e.LogLuDTimeUtc = DateTime.UtcNow;
                e.LogLuBy = actor;
                await db.SaveChangesAsync();
                return (true, $"Đã cập nhật NNT '{e.Mst}'.");
            }
            case "nnt-cks":
            {
                var e = await db.NntCks.FirstOrDefaultAsync(x => x.Id == id);
                if (e == null) return (false, "Không tìm thấy bản ghi CKS.");
                if (Has(b, "caNumber")) e.CaNumber = S(b, "caNumber");
                if (Has(b, "caOrg")) e.CaOrg = SNull(b, "caOrg");
                if (Has(b, "subject")) e.Subject = SNull(b, "subject");
                if (Has(b, "caEffDTimeUtcStart")) e.CaEffDTimeUtcStart = SNull(b, "caEffDTimeUtcStart");
                if (Has(b, "caEffDTimeUtcEnd")) e.CaEffDTimeUtcEnd = SNull(b, "caEffDTimeUtcEnd");
                if (Has(b, "ctsPath")) e.CtsPath = SNull(b, "ctsPath");
                if (Has(b, "flagActive")) e.FlagActive = SNull(b, "flagActive") ?? e.FlagActive;
                e.UpdatedAt = DateTime.UtcNow;
                await db.SaveChangesAsync();
                return (true, $"Đã cập nhật CKS '{e.CaNumber}'.");
            }
            case "nnt-stop-service":
            {
                var e = await db.NntServiceStopRequests.FirstOrDefaultAsync(x => x.Id == id);
                if (e == null) return (false, "Không tìm thấy hồ sơ ngừng dịch vụ.");
                if (Has(b, "nntFullName")) e.NNTFullName = SNull(b, "nntFullName");
                if (Has(b, "govTaxName")) e.GovTaxName = SNull(b, "govTaxName");
                if (Has(b, "serviceStopReason")) e.ServiceStopReason = S(b, "serviceStopReason");
                if (Has(b, "serviceStopDetails")) e.ServiceStopDetails = S(b, "serviceStopDetails");
                if (Has(b, "reqStopDate")) e.ReqStopDate = S(b, "reqStopDate");
                if (Has(b, "signatureSerial")) e.SignatureSerial = SNull(b, "signatureSerial");
                if (Has(b, "status")) e.Status = S(b, "status");
                e.LogLUDTimeUTC = nowStr;
                e.LogLUBy = actor;
                await db.SaveChangesAsync();
                return (true, $"Đã cập nhật hồ sơ ngừng dịch vụ #{e.Id}.");
            }
            case "td400-esign":
            {
                var e = await db.MstGuiTongHops.FirstOrDefaultAsync(x => x.Id == id);
                if (e == null) return (false, "Không tìm thấy bản ghi TD400.");
                if (Has(b, "tnnt")) e.TNNT = SNull(b, "tnnt");
                if (Has(b, "lkdLieu")) e.LKDLieu = S(b, "lkdLieu");
                if (Has(b, "kdLieu")) e.KDLieu = S(b, "kdLieu");
                if (Has(b, "bslThu")) e.BSLThu = S(b, "bslThu");
                if (Has(b, "signMode")) e.SignMode = S(b, "signMode");
                if (Has(b, "serialNumberCA")) e.SerialNumberCA = SNull(b, "serialNumberCA");
                if (Has(b, "messageStatus")) e.MessageStatus = S(b, "messageStatus");
                e.LogLUDTimeUTC = nowStr;
                e.LogLUBy = actor;
                await db.SaveChangesAsync();
                return (true, $"Đã cập nhật TD400 '{e.SBTHDLieu}'.");
            }
            case "gth-items":
            {
                var e = await db.InvoiceGthItems.FirstOrDefaultAsync(x => x.Id == id);
                if (e == null) return (false, "Không tìm thấy hóa đơn GTH.");
                if (Has(b, "customerNNTBuyerName")) e.CustomerNNTBuyerName = SNull(b, "customerNNTBuyerName");
                if (Has(b, "totalValInvoice")) e.TotalValInvoice = DecVal(b, "totalValInvoice", e.TotalValInvoice);
                if (Has(b, "totalValVAT")) e.TotalValVAT = DecVal(b, "totalValVAT", e.TotalValVAT);
                if (Has(b, "totalValPmt")) e.TotalValPmt = DecVal(b, "totalValPmt", e.TotalValPmt);
                if (Has(b, "tThai")) e.TThai = S(b, "tThai");
                e.UpdatedAt = DateTime.UtcNow;
                await db.SaveChangesAsync();
                return (true, $"Đã cập nhật hóa đơn GTH '{e.InvoiceCode}'.");
            }
            case "gth-logs":
            {
                var e = await db.MstGuiTongHopInfos.FirstOrDefaultAsync(x => x.Id == id);
                if (e == null) return (false, "Không tìm thấy log truyền nhận.");
                if (Has(b, "messageTCTNCode")) e.MessageTCTNCode = SNull(b, "messageTCTNCode");
                if (Has(b, "messageTCTCode")) e.MessageTCTCode = SNull(b, "messageTCTCode");
                if (Has(b, "messageStatus")) e.MessageStatus = S(b, "messageStatus");
                if (Has(b, "remark")) e.Remark = SNull(b, "remark");
                e.LogLUDTimeUTC = nowStr;
                e.LogLUBy = actor;
                await db.SaveChangesAsync();
                return (true, $"Đã cập nhật log '{e.MessageSentCode}'.");
            }
            case "mst-district":
            {
                var e = await db.MstDistricts.FirstOrDefaultAsync(x => x.Id == id);
                if (e == null) return (false, "Không tìm thấy quận/huyện.");
                if (Has(b, "provinceCode")) e.ProvinceCode = S(b, "provinceCode");
                if (Has(b, "districtName")) e.DistrictName = S(b, "districtName");
                if (Has(b, "scope")) e.Scope = S(b, "scope");
                if (Has(b, "flagActive")) e.FlagActive = S(b, "flagActive");
                e.LogLuDTimeUtc = DateTime.UtcNow;
                e.LogLuBy = actor;
                await db.SaveChangesAsync();
                return (true, $"Đã cập nhật quận/huyện '{e.DistrictCode}'.");
            }
            case "mst-govtaxid":
            {
                var e = await db.MstGovTaxIds.FirstOrDefaultAsync(x => x.Id == id);
                if (e == null) return (false, "Không tìm thấy cơ quan thuế.");
                if (Has(b, "govTaxName")) e.GovTaxName = S(b, "govTaxName");
                if (Has(b, "provinceCode")) e.ProvinceCode = S(b, "provinceCode");
                if (Has(b, "districtCode")) e.DistrictCode = SNull(b, "districtCode");
                if (Has(b, "address")) e.Address = SNull(b, "address");
                if (Has(b, "contactPhone")) e.ContactPhone = SNull(b, "contactPhone");
                if (Has(b, "scope")) e.Scope = S(b, "scope");
                if (Has(b, "flagActive")) e.FlagActive = S(b, "flagActive");
                e.LogLUDTimeUTC = nowStr;
                e.LogLUBy = actor;
                await db.SaveChangesAsync();
                return (true, $"Đã cập nhật CQT '{e.GovTaxID}'.");
            }
            case "mst-province":
            {
                var e = await db.MstProvinces.FirstOrDefaultAsync(x => x.Id == id);
                if (e == null) return (false, "Không tìm thấy tỉnh/thành phố.");
                if (Has(b, "provinceName")) e.ProvinceName = S(b, "provinceName");
                if (Has(b, "flagActive")) e.FlagActive = S(b, "flagActive");
                e.LogLuDTimeUtc = DateTime.UtcNow;
                e.LogLuBy = actor;
                await db.SaveChangesAsync();
                return (true, $"Đã cập nhật tỉnh/TP '{e.ProvinceCode}'.");
            }
            case "mst-dealer":
            {
                var e = await db.MstDealers.FirstOrDefaultAsync(x => x.Id == id);
                if (e == null) return (false, "Không tìm thấy đại lý.");
                if (Has(b, "dlName")) e.DLName = S(b, "dlName");
                if (Has(b, "provinceCode")) e.ProvinceCode = SNull(b, "provinceCode");
                if (Has(b, "dlAddress")) e.DLAddress = SNull(b, "dlAddress");
                if (Has(b, "dlPresentBy")) e.DLPresentBy = SNull(b, "dlPresentBy");
                if (Has(b, "dlPhoneNo")) e.DLPhoneNo = SNull(b, "dlPhoneNo");
                if (Has(b, "dlEmail")) e.DLEmail = SNull(b, "dlEmail");
                if (Has(b, "flagActive")) e.FlagActive = S(b, "flagActive");
                e.LogLUDTimeUTC = nowStr;
                e.LogLUBy = actor;
                await db.SaveChangesAsync();
                return (true, $"Đã cập nhật đại lý '{e.DLCode}'.");
            }
            case "mst-department":
            {
                var e = await db.MstDepartments.FirstOrDefaultAsync(x => x.Id == id);
                if (e == null) return (false, "Không tìm thấy phòng ban.");
                if (Has(b, "departmentName")) e.DepartmentName = S(b, "departmentName");
                if (Has(b, "mst")) e.MST = SNull(b, "mst");
                if (Has(b, "flagActive")) e.FlagActive = S(b, "flagActive");
                e.LogLUDTimeUTC = nowStr;
                e.LogLUBy = actor;
                await db.SaveChangesAsync();
                return (true, $"Đã cập nhật phòng ban '{e.DepartmentCode}'.");
            }
            case "mst-country":
            {
                var e = await db.MstCountries.FirstOrDefaultAsync(x => x.Id == id);
                if (e == null) return (false, "Không tìm thấy quốc gia.");
                if (Has(b, "countryName")) e.CountryName = S(b, "countryName");
                if (Has(b, "flagActive")) e.FlagActive = S(b, "flagActive");
                e.LogLUDTimeUTC = nowStr;
                e.LogLUBy = actor;
                await db.SaveChangesAsync();
                return (true, $"Đã cập nhật quốc gia '{e.CountryCode}'.");
            }
            case "mst-nnttype":
            {
                var e = await db.MstNntTypes.FirstOrDefaultAsync(x => x.Id == id);
                if (e == null) return (false, "Không tìm thấy loại NNT.");
                if (Has(b, "nntTypeName")) e.NNTTypeName = S(b, "nntTypeName");
                if (Has(b, "flagActive")) e.FlagActive = S(b, "flagActive");
                e.LogLUDTimeUTC = nowStr;
                e.LogLUBy = actor;
                await db.SaveChangesAsync();
                return (true, $"Đã cập nhật loại NNT '{e.NNTType}'.");
            }
            case "mst-customer-nnttype":
            {
                var e = await db.MstCustomerNntTypes.FirstOrDefaultAsync(x => x.Id == id);
                if (e == null) return (false, "Không tìm thấy loại khách hàng.");
                if (Has(b, "customerNNTTypeName")) e.CustomerNNTTypeName = S(b, "customerNNTTypeName");
                if (Has(b, "remark")) e.Remark = SNull(b, "remark");
                if (Has(b, "flagActive")) e.FlagActive = S(b, "flagActive");
                e.LogLUDTimeUTC = nowStr;
                e.LogLUBy = actor;
                await db.SaveChangesAsync();
                return (true, $"Đã cập nhật loại khách hàng '{e.CustomerNNTType}'.");
            }
            case "invoice-temp-group":
            {
                var e = await db.InvoiceTempGroups.FirstOrDefaultAsync(x => x.Id == id);
                if (e == null) return (false, "Không tìm thấy nhóm mẫu.");
                if (Has(b, "invoiceTGroupName")) e.InvoiceTGroupName = S(b, "invoiceTGroupName");
                if (Has(b, "mst")) e.Mst = SNull(b, "mst");
                if (Has(b, "vatType")) e.VatType = S(b, "vatType");
                if (Has(b, "ttType")) e.TtType = S(b, "ttType");
                if (Has(b, "specPrdType")) e.SpecPrdType = S(b, "specPrdType");
                if (Has(b, "flagActive")) e.FlagActive = S(b, "flagActive");
                e.LogLuDTimeUtc = DateTime.UtcNow;
                e.LogLuBy = actor;
                await db.SaveChangesAsync();
                return (true, $"Đã cập nhật nhóm mẫu '{e.InvoiceTGroupCode}'.");
            }
            case "temp-invoice":
            {
                var e = await db.TempInvoices.FirstOrDefaultAsync(x => x.Id == id);
                if (e == null) return (false, "Không tìm thấy mẫu hóa đơn.");
                if (Has(b, "tInvoiceName")) e.TInvoiceName = S(b, "tInvoiceName");
                if (Has(b, "invoiceType")) e.InvoiceType = S(b, "invoiceType");
                if (Has(b, "formNo")) e.FormNo = S(b, "formNo");
                if (Has(b, "symbol")) e.Symbol = S(b, "symbol");
                if (Has(b, "invoiceTGroupCode")) e.InvoiceTGroupCode = S(b, "invoiceTGroupCode");
                if (Has(b, "startInvoiceNo")) e.StartInvoiceNo = IntVal(b, "startInvoiceNo", e.StartInvoiceNo);
                if (Has(b, "endInvoiceNo")) e.EndInvoiceNo = IntVal(b, "endInvoiceNo", e.EndInvoiceNo);
                if (Has(b, "status")) e.Status = S(b, "status");
                if (Has(b, "flagActive")) e.FlagActive = S(b, "flagActive");
                e.QtyRemain = Math.Max(0, e.EndInvoiceNo - e.StartInvoiceNo + 1 - e.QtyUsed);
                e.UpdatedAt = DateTime.UtcNow;
                await db.SaveChangesAsync();
                return (true, $"Đã cập nhật mẫu hóa đơn '{e.TInvoiceCode}'.");
            }
            case "invoice-type":
            {
                var e = await db.MstInvoiceTypes.FirstOrDefaultAsync(x => x.Id == id);
                if (e == null) return (false, "Không tìm thấy loại hóa đơn.");
                if (Has(b, "invoiceTypeName")) e.InvoiceTypeName = S(b, "invoiceTypeName");
                if (Has(b, "ttType")) e.TtType = S(b, "ttType");
                if (Has(b, "remark")) e.Remark = SNull(b, "remark");
                if (Has(b, "flagActive")) e.FlagActive = S(b, "flagActive");
                e.LogLuDTimeUtc = DateTime.UtcNow;
                e.LogLuBy = actor;
                await db.SaveChangesAsync();
                return (true, $"Đã cập nhật loại hóa đơn '{e.InvoiceType}'.");
            }
            case "sys-group":
            {
                var e = await db.SysGroups.FirstOrDefaultAsync(x => x.Id == id);
                if (e == null) return (false, "Không tìm thấy nhóm quyền.");
                if (Has(b, "groupName")) e.GroupName = S(b, "groupName");
                if (Has(b, "mst")) e.MST = SNull(b, "mst");
                if (Has(b, "flagActive")) e.FlagActive = S(b, "flagActive");
                e.LogLUDTimeUTC = nowStr;
                e.LogLUBy = actor;
                await db.SaveChangesAsync();
                return (true, $"Đã cập nhật nhóm quyền '{e.GroupCode}'.");
            }
            case "sys-user":
            {
                var e = await db.SysUserAccounts.FirstOrDefaultAsync(x => x.Id == id);
                if (e == null) return (false, "Không tìm thấy tài khoản.");
                if (Has(b, "userName")) e.UserName = S(b, "userName");
                if (Has(b, "eMail")) e.EMail = SNull(b, "eMail");
                if (Has(b, "phoneNo")) e.PhoneNo = SNull(b, "phoneNo");
                if (Has(b, "mst")) e.MST = SNull(b, "mst");
                if (Has(b, "departmentCode")) e.DepartmentCode = SNull(b, "departmentCode");
                if (Has(b, "position")) e.Position = SNull(b, "position");
                if (Has(b, "flagSysAdmin")) e.FlagSysAdmin = S(b, "flagSysAdmin");
                if (Has(b, "flagActive")) e.FlagActive = S(b, "flagActive");
                if (Has(b, "password") && !string.IsNullOrWhiteSpace(S(b, "password")))
                    e.UserPasswordHash = TurboBService.HashPassword(S(b, "password"));
                e.LogLUDTimeUTC = nowStr;
                e.LogLUBy = actor;
                await db.SaveChangesAsync();
                return (true, $"Đã cập nhật tài khoản '{e.UserCode}'.");
            }
            case "sys-access":
            {
                var e = await db.SysAccesses.FirstOrDefaultAsync(x => x.Id == id);
                if (e == null) return (false, "Không tìm thấy phân quyền.");
                if (Has(b, "groupCode")) e.GroupCode = S(b, "groupCode");
                if (Has(b, "objectCode")) e.ObjectCode = S(b, "objectCode");
                e.LogLUDTimeUTC = nowStr;
                e.LogLUBy = actor;
                await db.SaveChangesAsync();
                return (true, $"Đã cập nhật phân quyền '{e.GroupCode} -> {e.ObjectCode}'.");
            }
            case "sys-module":
            {
                var e = await db.SysModules.FirstOrDefaultAsync(x => x.Id == id);
                if (e == null) return (false, "Không tìm thấy phân hệ.");
                if (Has(b, "moduleName")) e.ModuleName = S(b, "moduleName");
                if (Has(b, "solutionCode")) e.SolutionCode = S(b, "solutionCode");
                if (Has(b, "qtyInvoice")) e.QtyInvoice = IntVal(b, "qtyInvoice", e.QtyInvoice);
                if (Has(b, "flagActive")) e.FlagActive = S(b, "flagActive");
                e.LogLUDTimeUTC = nowStr;
                e.LogLUBy = actor;
                await db.SaveChangesAsync();
                return (true, $"Đã cập nhật phân hệ '{e.ModuleCode}'.");
            }
            case "map-user-notify":
            {
                var e = await db.MapUserInNotifyTypes.FirstOrDefaultAsync(x => x.Id == id);
                if (e == null) return (false, "Không tìm thấy cấu hình thông báo.");
                if (Has(b, "userCode")) e.UserCode = S(b, "userCode");
                if (Has(b, "notifyType")) e.NotifyType = S(b, "notifyType");
                if (Has(b, "flagNotify")) e.FlagNotify = S(b, "flagNotify");
                e.LogLUDTimeUTC = nowStr;
                e.LogLUBy = actor;
                await db.SaveChangesAsync();
                return (true, $"Đã cập nhật cấu hình '{e.UserCode} / {e.NotifyType}'.");
            }
            default:
                return (false, $"Danh mục '{key}' không hỗ trợ cập nhật.");
        }
    }

    private async Task<(bool ok, string msg)> DeleteItemAsync(string key, int id)
    {
        switch (key)
        {
            case "nnt-list":
            case "nnt-admin":
                return await DeleteEntityAsync(db.Nnts, id, "NNT");
            case "nnt-cks":
                return await DeleteEntityAsync(db.NntCks, id, "CKS");
            case "nnt-stop-service":
                return await DeleteEntityAsync(db.NntServiceStopRequests, id, "hồ sơ ngừng dịch vụ");
            case "td400-esign":
                return await DeleteEntityAsync(db.MstGuiTongHops, id, "TD400");
            case "gth-items":
                return await DeleteEntityAsync(db.InvoiceGthItems, id, "hóa đơn GTH");
            case "gth-logs":
                return await DeleteEntityAsync(db.MstGuiTongHopInfos, id, "log truyền nhận");
            case "mst-district":
                return await DeleteEntityAsync(db.MstDistricts, id, "quận/huyện");
            case "mst-govtaxid":
                return await DeleteEntityAsync(db.MstGovTaxIds, id, "cơ quan thuế");
            case "mst-province":
                return await DeleteEntityAsync(db.MstProvinces, id, "tỉnh/TP");
            case "mst-dealer":
                return await DeleteEntityAsync(db.MstDealers, id, "đại lý");
            case "mst-department":
                return await DeleteEntityAsync(db.MstDepartments, id, "phòng ban");
            case "mst-country":
                return await DeleteEntityAsync(db.MstCountries, id, "quốc gia");
            case "mst-nnttype":
                return await DeleteEntityAsync(db.MstNntTypes, id, "loại NNT");
            case "mst-customer-nnttype":
                return await DeleteEntityAsync(db.MstCustomerNntTypes, id, "loại KH");
            case "invoice-temp-group":
                return await DeleteEntityAsync(db.InvoiceTempGroups, id, "nhóm mẫu");
            case "temp-invoice":
                return await DeleteEntityAsync(db.TempInvoices, id, "mẫu hóa đơn");
            case "invoice-type":
                return await DeleteEntityAsync(db.MstInvoiceTypes, id, "loại hóa đơn");
            case "sys-group":
                return await DeleteEntityAsync(db.SysGroups, id, "nhóm quyền");
            case "sys-user":
                return await DeleteEntityAsync(db.SysUserAccounts, id, "tài khoản");
            case "sys-access":
                return await DeleteEntityAsync(db.SysAccesses, id, "phân quyền");
            case "sys-module":
                return await DeleteEntityAsync(db.SysModules, id, "phân hệ");
            case "map-user-notify":
                return await DeleteEntityAsync(db.MapUserInNotifyTypes, id, "cấu hình thông báo");
            default:
                return (false, "Không tìm thấy bản ghi.");
        }
    }

    private async Task<(bool ok, string msg)> DeleteEntityAsync<T>(DbSet<T> set, int id, string label) where T : class
    {
        var entity = await set.FindAsync(id);
        if (entity == null) return (false, $"Không tìm thấy {label} Id={id}.");
        set.Remove(entity);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa {label} Id={id}.");
    }

    private static Dictionary<string, object?> Row(int id, params (string Key, object? Val)[] pairs)
    {
        var d = new Dictionary<string, object?> { ["id"] = id };
        foreach (var (k, v) in pairs) d[k] = v;
        return d;
    }

    private static bool Has(JsonElement b, string prop)
        => b.ValueKind == JsonValueKind.Object && b.EnumerateObject().Any(p => string.Equals(p.Name, prop, StringComparison.OrdinalIgnoreCase));

    private static string S(JsonElement b, string prop)
    {
        if (b.ValueKind != JsonValueKind.Object) return "";
        foreach (var p in b.EnumerateObject())
        {
            if (string.Equals(p.Name, prop, StringComparison.OrdinalIgnoreCase))
                return p.Value.ValueKind == JsonValueKind.Null ? "" : p.Value.ToString().Trim();
        }
        return "";
    }

    private static string? SNull(JsonElement b, string prop)
    {
        var v = S(b, prop);
        return string.IsNullOrWhiteSpace(v) ? null : v;
    }

    private static int IntVal(JsonElement b, string prop, int fallback)
        => int.TryParse(S(b, prop), out var v) ? v : fallback;

    private static decimal DecVal(JsonElement b, string prop, decimal fallback)
        => decimal.TryParse(S(b, prop), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : fallback;
}
