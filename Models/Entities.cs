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
    public string Mst { get; set; } = "";            // MST đơn vị đăng ký
    public string OrgName { get; set; } = "";        // OS_Inos_Org.Name (NNTFullName)
    public string? ShortName { get; set; }           // OS_Inos_Org.ShortName
    public string? DlCode { get; set; }              // Mã đại lý (mặc định "idocNet")
    public string SolutionCode { get; set; } = "HDDT"; // Solution đăng ký (chỉ HDDT)
    public string RegistrationType { get; set; } = "NETWORK"; // NETWORK (CreateNetwork) / CREATE (Register/Create)
    public string? PackageIds { get; set; }          // Danh sách mã gói đã chọn (ngăn cách ';')
    public int QtyLicense { get; set; } = 1;         // Số lượng license
    public string? DiscountCode { get; set; }        // Mã giảm giá (Inos_LicOrder.DiscountCode)
    public decimal DiscountAmount { get; set; }      // Giá trị giảm giá (TotalGiamGia)
    public decimal TotalAmount { get; set; }         // Tổng tiền trước giảm (TotalAmount)
    public decimal TotalAmountActual { get; set; }   // Tổng tiền thanh toán thực tế (TotalCost / TotalAmountActual)
    public string PaymentCode { get; set; } = "";    // Mã thanh toán đơn hàng (Inos_LicOrder.PaymentCode)
    public string OrderStatus { get; set; } = "PENDING"; // Trạng thái đơn hàng (PENDING/PAID/CANCELLED)
    public string? UserCode { get; set; }            // Tên đăng nhập khởi tạo (OS_Inos_User.Email)
    public string? UserFullName { get; set; }        // Họ tên người dùng khởi tạo
    public bool IsUseCode { get; set; } = true;      // Có mã cơ quan thuế / Không có mã
    public string? PaymentMethod { get; set; }       // Hình thức thanh toán (VNPAY/BANK/LATER)
    public DateTime? ContractStartDate { get; set; } // Ngày bắt đầu gói dịch vụ
    public DateTime? ContractEndDate { get; set; }   // Ngày kết thúc gói dịch vụ
    public string? AgencyTaxCode { get; set; }       // MST đại lý / Nhà phân phối
    public string? PartnerCode { get; set; }         // Mã đối tác
    public string? Remark { get; set; }              // Ghi chú đơn hàng
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// Hồ sơ đăng ký gói Master / Khách hàng lớn (port 1:1 Register/CreateMaster.cshtml)
public class MasterRegistration : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string MasterCode { get; set; } = "";     // Mã hồ sơ Master nội bộ
    public string MasterName { get; set; } = "";     // Tên đơn vị Master / Tập đoàn
    public string MasterTaxCode { get; set; } = "";  // MST Master (chuẩn checksum Mod 11)
    public string ContractNo { get; set; } = "";     // Số hợp đồng Master
    public DateTime ContractDate { get; set; } = DateTime.Today; // Ngày ký hợp đồng
    public DateTime ExpiryDate { get; set; } = DateTime.Today.AddYears(1); // Ngày hết hạn hợp đồng
    public int TotalAllocatedInvoices { get; set; }  // Tổng số hóa đơn phân bổ
    public decimal PricePerInvoice { get; set; }     // Đơn giá / hóa đơn
    public decimal TotalAmount { get; set; }         // Tổng giá trị hợp đồng (TotalAllocatedInvoices * PricePerInvoice)
    public string? DlCode { get; set; }              // Mã đại lý
    public string? Address { get; set; }             // Địa chỉ trụ sở Master
    public string? ContactName { get; set; }         // Người liên hệ
    public string? ContactPhone { get; set; }        // Điện thoại liên hệ
    public string? ContactEmail { get; set; }        // Email liên hệ
    public string? PackageIds { get; set; }          // Danh sách mã gói Master
    public string? PaymentMethod { get; set; }       // Hình thức thanh toán (VNPAY/BANK/LATER)
    public string Status { get; set; } = "PENDING";  // PENDING / ACTIVE / EXPIRED
    public string? Remark { get; set; }              // Ghi chú
    public string? CreateBy { get; set; }            // Người tạo
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public List<MasterSubAccount> SubAccounts { get; set; } = new();
}

// Công ty con trực thuộc gói Master (Register/CreateMaster.cshtml)
public class MasterSubAccount : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int MasterRegistrationId { get; set; }
    public MasterRegistration? MasterRegistration { get; set; }
    public string SubTaxCode { get; set; } = "";     // MST công ty con
    public string SubCompanyName { get; set; } = ""; // Tên công ty con
    public int AssignedQuota { get; set; }           // Hạn mức hóa đơn phân bổ
    public int UsedQuota { get; set; }               // Số hóa đơn đã sử dụng
    public bool IsActive { get; set; } = true;       // Trạng thái kích hoạt
    public string? Remark { get; set; }              // Ghi chú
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

// Mẫu hóa đơn & bảng kê tạm ReportBro — bảng nguồn Invoice_TempInvoice (port 1:1 CreateReportbro.cshtml)
public class TempInvoice : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int? NntId { get; set; }
    public Nnt? Nnt { get; set; }
    public string TInvoiceCode { get; set; } = "";   // TInvoiceCode — Mã mẫu hóa đơn / bảng kê
    public string TInvoiceName { get; set; } = "";   // TInvoiceName — Tên mẫu hóa đơn / bảng kê
    public string InvoiceType { get; set; } = "01GTKT"; // InvoiceType — Loại hóa đơn (01GTKT/02GTTT...)
    public string FormNo { get; set; } = "1";        // FormNo — Ký hiệu mẫu số
    public string Symbol { get; set; } = "1C26TAA";  // Sign — Ký hiệu hóa đơn
    public string InvoiceTGroupCode { get; set; } = "INVOICETEMGROUP_CUSTOMIZE"; // Nhóm mẫu ReportBro
    public string? BatchNo { get; set; }             // BatchNo — Số bảng kê / Lô tạm
    public int StartInvoiceNo { get; set; } = 1;     // StartInvoiceNo — Số bắt đầu dải
    public int EndInvoiceNo { get; set; } = 1000;    // EndInvoiceNo — Số kết thúc dải
    public int LastInvoiceNo { get; set; }           // LastInvoiceNo — Số hóa đơn cuối đã dùng
    public int QtyUsed { get; set; }                 // QtyUsed — Số lượng đã sử dụng
    public int QtyCancel { get; set; }               // QtyCancel — Số lượng hủy
    public int QtyRemain { get; set; } = 1000;       // QtyRemain — Số lượng còn lại
    public string FlagCqtCode { get; set; } = "C";   // FlagCQTCode — C (Có mã CQT) / K (Không mã)
    public string FlagStyleComma { get; set; } = "0";// FlagStyleComma — Định dạng dấu phẩy động
    public string FlagActive { get; set; } = "1";    // FlagActive — Trạng thái kích hoạt
    public string Status { get; set; } = "DRAFT";    // TInvoiceStatus — DRAFT / ISSUED / INACTIVE
    public string? ReportbroJson { get; set; }       // TInvoiceBody — JSON thiết kế mẫu ReportBro
    public decimal TotalAmountWithoutVat { get; set; } // Tổng tiền hàng chưa thuế (bảng kê tạm)
    public decimal TotalVatAmount { get; set; }      // Tổng tiền thuế VAT (bảng kê tạm)
    public decimal TotalAmount { get; set; }         // Tổng tiền thanh toán (bảng kê tạm)
    public string? Note { get; set; }                // Remark / Note — Ghi chú
    public string? CreateBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public List<TempInvoiceItem> Items { get; set; } = new();
}

// Dòng chi tiết bảng kê hàng hóa/dịch vụ tạm (Invoice_TempInvoice/CreateReportbro.cshtml)
public class TempInvoiceItem : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int TempInvoiceId { get; set; }
    public TempInvoice? TempInvoice { get; set; }
    public int Idx { get; set; }                     // Thứ tự dòng
    public string? ItemCode { get; set; }            // Mã hàng hóa / dịch vụ
    public string ItemName { get; set; } = "";       // Tên hàng hóa / dịch vụ
    public string? Unit { get; set; }                // Đơn vị tính
    public decimal Quantity { get; set; }            // Số lượng (>= 0)
    public decimal UnitPrice { get; set; }           // Đơn giá (>= 0)
    public decimal AmountWithoutVat { get; set; }    // Thành tiền chưa thuế (Quantity * UnitPrice)
    public decimal VatRate { get; set; } = 10m;      // Thuế suất (%)
    public decimal VatAmount { get; set; }           // Tiền thuế VAT (AmountWithoutVat * VatRate / 100)
    public decimal TotalAmount { get; set; }         // Tổng tiền sau thuế (AmountWithoutVat + VatAmount)
    public string? Note { get; set; }                // Ghi chú dòng
}
