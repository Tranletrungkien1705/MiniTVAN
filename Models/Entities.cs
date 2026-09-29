namespace MiniTVAN.Models;

public interface IOrgOwned { Guid OrgId { get; set; } }

public enum RegStatus { None = 0, Pending = 1, Registered = 2, Rejected = 3 }
// Vòng đời hóa đơn khi truyền tới cơ quan thuế
public enum InvoiceStatus { Draft = 0, Sent = 1, Accepted = 2, Rejected = 3, Cancelled = 4 }
public enum MsgType { RegisterNnt = 0, SendInvoice = 1, CancelInvoice = 2 }
public enum MsgDir { Out = 0, In = 1 }   // Out = gửi tới TCT, In = TCT phản hồi

public class Org
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string ApiKey { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// Người nộp thuế (bên bán) — phải đăng ký với TCT trước khi phát hành HĐ
public class Nnt : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string Mst { get; set; } = "";            // Mã số thuế
    public string Name { get; set; } = "";
    public string? Address { get; set; }
    public string? Email { get; set; }
    public RegStatus RegStatus { get; set; } = RegStatus.None;
    public DateTime? RegisteredAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Invoice : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int NntId { get; set; }
    public Nnt? Nnt { get; set; }
    public string Symbol { get; set; } = "";         // Ký hiệu (VD 1C26TAA)
    public string No { get; set; } = "";             // Số hóa đơn
    public string BuyerName { get; set; } = "";
    public string? BuyerMst { get; set; }
    public string? BuyerAddress { get; set; }
    public decimal Amount { get; set; }              // Tiền hàng
    public decimal VatRate { get; set; } = 10;       // %
    public DateTime IssuedDate { get; set; } = DateTime.Today;
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;
    public string? TctCode { get; set; }             // Mã CQT cấp (mã tra cứu) — GLOBAL unique khi Accepted
    public string? RejectReason { get; set; }
    public DateTime? SentAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public decimal VatAmount => Math.Round(Amount * VatRate / 100m, 0);
    public decimal Total => Amount + VatAmount;

    // ---- Cột thêm cho bảng tổng hợp dữ liệu hoá đơn (TD400) ----
    // Nguồn: Mst_GuiTongHop/BindData_InvoiceGTH.cshtml qua SQL idN.TVAN.Biz/Invoice.cs:20271-20316.
    // Đích trước đó chỉ có Symbol (= Sign) + No (= InvoiceNo); thiếu 5 cột dưới nên không dựng được TD400.
    public string? FormNo { get; set; }                 // Invoice.cs:20274 — mẫu số hoá đơn (VD "1")
    public string? SourceInvoiceCode { get; set; } = SourceInvoiceCodes.Root; // Invoice.cs:20288 — gốc/thay thế/điều chỉnh
    public string? RefNo { get; set; }                  // Invoice.cs:20313 — trỏ tới hoá đơn gốc (mã tra cứu)
    public string? CustomerNntCode { get; set; }        // Invoice.cs:20278 — mã khách hàng trên hoá đơn
    public string? CustomerNntBuyerName { get; set; }   // Invoice.cs:20277 — tên người mua, ưu tiên trước BuyerName

    // ---- Cột thêm cho vòng đời CẤP SỐ → KÝ SỐ → PHÁT HÀNH ----
    // Nguồn: Invoice_Invoice_AllocatedInvX_New20191206 (Invoice.cs:16276),
    //        Invoice_Invoice_ApprovedX (zTemp.cs:2306 — worker của Approved_New20191227),
    //        Invoice_Invoice_IssuedX_New20200321 (zTemp.cs:3245).
    // Vì sao có cột SrcStatus RIÊNG bên cạnh enum Status: nguồn lưu InvoiceStatus là CHUỖI 6 giá trị
    // (Const.Main.BE.cs:904-914 — PENDING/APPROVED/ISSUED/CANCELED/DELETED/SENTTCT) còn enum Status của
    // đích chỉ có 5 giá trị và đã bị 3 màn port trước dùng. Đổi enum sẽ làm lệch các màn đó, nên đích
    // giữ CẢ HAI: SrcStatus = trạng thái nguyên văn nguồn (vòng đời port lượt này chạy trên cột này),
    // Status = enum cũ, chỉ đồng bộ tại bước phát hành. Đã khai ở báo cáo §5.
    public string SrcStatus { get; set; } = SrcInvoiceStatuses.Pending;

    public string? TInvoiceCode { get; set; }           // Invoice.cs:16371 — mã mẫu hoá đơn cấp số từ đó
    public DateTime? SignedDate { get; set; }           // zTemp.cs:2478 (cột SignedDate)
    public string? MccqtMtt { get; set; }               // zTemp.cs:2479 (cột MCCQTMTT) — lấy từ TDiep.DLieu.HDon.MCCQT (zTemp.cs:2386)
    public DateTime? ApprDTimeUtc { get; set; }         // zTemp.cs:2480 (cột ApprDTimeUTC)
    public string? ApprBy { get; set; }                 // zTemp.cs:2481 (cột ApprBy)
    public DateTime? IssuedDTimeUtc { get; set; }       // zTemp.cs:3414 (cột IssuedDTimeUTC)
    public string? IssuedBy { get; set; }               // zTemp.cs:3415 (cột IssuedBy)
    public string? InvoiceFilePath { get; set; }        // zTemp.cs:2476 — đường dẫn XML đã ký
    public string? InvoicePdfFilePath { get; set; }     // zTemp.cs:2477 (cột InvoicePDFFilePath)
    public string? Remark { get; set; }                 // zTemp.cs:2474
    public string? EmailSend { get; set; }              // zTemp.cs:3292 — email thực gửi khi phát hành
    public string FlagReplaced { get; set; } = "0";     // zTemp.cs:3571-3600 — HĐ gốc bị thay thế thì bật "1"
    public string FlagAdjusted { get; set; } = "0";     // zTemp.cs:3603-3632 — HĐ gốc bị điều chỉnh thì bật "1"

    // Nguồn dùng `InvoiceNo is null` làm dấu "chưa cấp số" (Invoice.cs:16343). Cột No của đích
    // KHÔNG nullable (đã có 3 màn port trước dùng) nên đích coi chuỗi rỗng là tương đương NULL.
    public bool DaCapSo => !string.IsNullOrWhiteSpace(No);
}

// Trạng thái hoá đơn — NGUYÊN VĂN nguồn: idN.TVAN.Constants/Const.Main.BE.cs:904-914.
public static class SrcInvoiceStatuses
{
    public const string Pending = "PENDING";     // chờ ký / nháp
    public const string Approved = "APPROVED";   // đã ký số
    public const string Issued = "ISSUED";       // đã phát hành
    public const string Canceled = "CANCELED";   // đã huỷ (MỘT chữ L — không phải "CANCELLED")
    public const string Deleted = "DELETED";     // đã xoá bỏ (kèm biên bản)
    public const string SentTct = "SENTTCT";     // đã gửi TCT
}

// Trạng thái MẪU hoá đơn — Const.Main.BE.cs:426-432. Tập giá trị KHÁC InvoiceStatus: mẫu dùng
// "CANCEL" (không "CANCELED") và KHÔNG có APPROVED/DELETED. Lẫn hai tập là sai nghiệp vụ.
public static class TInvoiceStatuses
{
    public const string Pending = "PENDING";
    public const string Issued = "ISSUED";
    public const string SentTct = "SENTTCT";
    public const string Cancel = "CANCEL";
}

// Chuẩn thông tư quyết định CÁCH SINH số hoá đơn (Invoice.cs:16579-16645). Lấy từ Invoice_TempGroup.TTType.
public static class TtTypes
{
    public const string Tt68 = "TT68";   // số = StartInvoiceNo + QtyUsed, định dạng 8 chữ số
    public const string Tt78 = "TT78";   // số = LastInvoiceNo + 1, định dạng 7 chữ số, RESET mỗi năm
}

// Loại giấy tờ — Const.Main.BE.cs:963-968. SaveX_New20250521 CHỈ nhận đúng 3 mã này (zTemp.cs:30330-30340).
public static class GovIdTypes
{
    public const string Cccd = "CCCD";        // tối đa 12 ký tự (zTemp.cs:30288)
    public const string Hochieu = "HOCHIEU";  // tối đa 20 ký tự (zTemp.cs:30304)
    public const string Madonvi = "MADONVI";  // tối đa 7  ký tự (zTemp.cs:30320)
}

// ====================================================================================
// PORT 1:1 — InvoiceInvoiceController.cs (action WA_Invoice_Invoice_AllocatedInv, dòng 834)
//            →  bảng Invoice_TempInvoice   [MẪU HOÁ ĐƠN — dãy số dùng để cấp số]
// Chuỗi LIVE đã trace (CẤM đoán theo tên mới nhất):
//   idN.TVAN.Biz.WebDev/Controllers/InvoiceInvoiceController.cs:867  _biz.WAS_Invoice_Invoice_AllocatedInv
//   → idN.TVAN.Biz/Invoice.cs:15272  WAS_Invoice_Invoice_AllocatedInv
//   → idN.TVAN.Biz/Invoice.cs:15347  Invoice_Invoice_AllocatedInv
//   → gọi ở Invoice.cs:15464 tới Invoice_Invoice_AllocatedInvX_New20191206 (định nghĩa Invoice.cs:16276) = LIVE
// Bản CHẾT ngay cạnh: Invoice_Invoice_AllocatedInvX (Invoice.cs:15530) và
//   Invoice_Invoice_AllocatedInvX_New20190917 (Invoice.cs:15463 — nằm trong comment).
// Cột + ý nghĩa: idN.TVAN.Common/Models/Invoice_TempInvoice.cs:11-127.
// TỪ ĐIỂN TÊN CỘT DB: idN.TVAN.Constants/Const.Main.cs:474-504 (class TblInvoice_TempInvoice) —
//   NHƯNG từ điển này THIẾU 8 cột (xem báo cáo §3): StartInvoiceNo/EndInvoiceNo/QtyUsed/QtyRemain/
//   LastInvoiceNo/LastInvoiceDateUTC/EffDateStart/InvoiceTGroupCode. Tên thật 8 cột đó lấy từ SQL
//   nguồn (Invoice.cs:185-190) + model. KHÔNG dùng DB_COT.tsv (file đó chỉ phủ 2010.HTC).
// ====================================================================================
public class InvoiceTempInvoice : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    public string TInvoiceCode { get; set; } = "";       // Invoice_TempInvoice.cs:11 — mã mẫu (khoá nghiệp vụ)
    public string Mst { get; set; } = "";                // Invoice_TempInvoice.cs:15 — MST chủ mẫu
    public string? InvoiceType { get; set; }             // Invoice_TempInvoice.cs:19 — 01GTKT / 02GTTT
    public string? TInvoiceName { get; set; }            // Invoice_TempInvoice.cs:21 — tên mẫu
    public string FormNo { get; set; } = "";             // Invoice_TempInvoice.cs:23 — mẫu số, VD "C26TAA"
    public string Sign { get; set; } = "";               // Invoice_TempInvoice.cs:25 — ký hiệu
    public DateTime EffDateStart { get; set; }           // Invoice_TempInvoice.cs:27 — ngày bắt đầu sử dụng (guard 6)
    public DateTime? EffDateEnd { get; set; }            // Invoice_TempInvoice.cs:29
    public string? InvoiceTGroupCode { get; set; }       // Invoice_TempInvoice.cs:61 — nhóm mẫu, quyết định TTType
    public string TtType { get; set; } = TtTypes.Tt78;   // Invoice_TempGroup.TTType (Invoice.cs:16398) — itg_TTType
    public long StartInvoiceNo { get; set; }             // Invoice_TempInvoice.cs:63 — đầu dãy số
    public long EndInvoiceNo { get; set; }               // Invoice_TempInvoice.cs:65 — cuối dãy số
    public string? LastInvoiceNo { get; set; }           // Invoice_TempInvoice.cs:67 — số HĐ cuối đã cấp
    public DateTime? LastInvoiceDateUtc { get; set; }    // Invoice.cs:16397 (cột LastInvoiceDateUTC) — guard 5
    public long QtyUsed { get; set; }                    // Invoice_TempInvoice.cs:69 — đã dùng
    public long QtyCancel { get; set; }                  // Invoice_TempInvoice.cs:71
    public long QtyRemain { get; set; }                  // Invoice_TempInvoice.cs:72
    public string TInvoiceStatus { get; set; } = TInvoiceStatuses.Pending; // Invoice_TempInvoice.cs:87
    public string? FlagCqtCode { get; set; }             // Const.Main.cs:495 (FlagCQTCode) — 'C' có mã CQT, 'K' không
    public string? FlagGuiDd { get; set; }               // _docs/02_LUONG_HOA_DON_DIEN_TU.md §14 — '1' = gửi theo bảng tổng hợp
    public string FlagActive { get; set; } = "1";        // Invoice_TempInvoice.cs:91 (Flag.Active = "1")
    public string? Remark { get; set; }                  // Invoice_TempInvoice.cs:85
    public DateTime LogLuDTimeUtc { get; set; } = DateTime.UtcNow; // Invoice.cs:16651
    public string? LogLuBy { get; set; }                 // Invoice.cs:16652

    // Số HĐ "hiện tại" của dãy, đúng công thức kiểm biên của nguồn: StartInvoiceNo + QtyUsed - 1
    // (Invoice.cs:190). CHÚ Ý lệch 1 so với công thức SINH số (Start + QtyUsed, Invoice.cs:16572).
    public long CurrentInvoiceNo => StartInvoiceNo + QtyUsed - 1;
}

// ====================================================================================
// PORT 1:1 — Mst_GuiTongHop/ShowModalLogTruyenNhan.cshtml  →  bảng Mst_GuiTongHopInfo
// Cột + ý nghĩa: idN.TVAN.Common/Models/TDiepTCT/Mst_GuiTongHopInfo.cs:11-40.
// Khoá nghiệp vụ bảng tổng hợp: (LKDLieu, KDLieu, BSLThu, OrgID) — Const.Main.cs:653-668.
// CẢNH BÁO TỪ ĐIỂN: class TblMst_GuiTongHopInfo (Const.Main.cs:691-694) CHỈ có 1 hằng "MessageStatus"
// trong khi màn bind 11 cột ⇒ Const.Main.cs là từ điển MỘT PHẦN (chỉ cột dùng làm tham số tìm kiếm),
// không phải từ điển đầy đủ. Xem báo cáo §3.
// ====================================================================================
public class GuiTongHopInfo : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    public string LkDLieu { get; set; } = "";            // Mst_GuiTongHopInfo.cs:12 — kiểu kỳ dữ liệu (nhãn "Kiểu kỳ")
    public string KDLieu { get; set; } = "";             // Mst_GuiTongHopInfo.cs:14 — kỳ dữ liệu (nhãn "Kỳ")
    public string BsLThu { get; set; } = "0";            // Mst_GuiTongHopInfo.cs:16 — bổ sung lần thứ
    public string? OrgIdSrc { get; set; }                // Mst_GuiTongHopInfo.cs:18 (cột OrgID của nguồn) — xem §3
    public string? MessageSentCode { get; set; }         // Mst_GuiTongHopInfo.cs:20 — mã TĐ gửi (nhãn "TĐ TGGP")
    public string? XmlFilePath { get; set; }             // Mst_GuiTongHopInfo.cs:22 — XML QInvoice → TCTN
    public string? MessageTctnCode { get; set; }         // Mst_GuiTongHopInfo.cs:24 — mã tổ chức truyền nhận trả về
    public string? XmlTctnPath { get; set; }             // Mst_GuiTongHopInfo.cs:26 — XML TCTN trả lời
    public string? MessageStatus { get; set; }           // Mst_GuiTongHopInfo.cs:28 — trạng thái truyền nhận
    public string? MessageTctCode { get; set; }          // Mst_GuiTongHopInfo.cs:30 — mã Tổng cục Thuế trả về
    public string? MessageReplyCode { get; set; }        // Mst_GuiTongHopInfo.cs:32 — mã TĐ TCT trả về
    public string? ReplyXmlPath { get; set; }            // Mst_GuiTongHopInfo.cs:34 — XML TCT trả lời
    public string? Remark { get; set; }                  // Mst_GuiTongHopInfo.cs:36
    public DateTime LogLuDTimeUtc { get; set; } = DateTime.UtcNow; // Mst_GuiTongHopInfo.cs:38
    public string? LogLuBy { get; set; }                 // Mst_GuiTongHopInfo.cs:40

    // 3 đường dẫn xem file được GHÉP Ở VIEW, không phải cột DB:
    //   rpst + "api/file/" + <path>  (ShowModalLogTruyenNhan.cshtml:41-43,
    //   rpst = ConfigurationManager.AppSettings["BaseReportServerAPIAddress"], dòng :6).
    public const string ReportServerApiFile = "api/file/";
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

// ====================================================================================
// PORT 1:1 — Invoice_Invoice/MauDong_NVAT_Tbody.cshtml  →  bảng Invoice_InvoiceDtl
// Danh sách cột + ý nghĩa lấy nguyên từ model nguồn:
//   idN.TVAN.Common/Models/Invoice_InvoiceDtl.cs:11-81
// TÊN CỘT DB THẬT lấy từ từ điển RIÊNG của TVAN (KHÔNG dùng DB_COT.tsv — file đó chỉ phủ 2010.HTC):
//   idN.TVAN.Constants/Const.Main.cs:584-621 (class TblInvoice_InvoiceDtl)
//   tên bảng: idN.TVAN.Constants/Const.Main.cs:308 (TableName.Invoice_InvoiceDtl = "Invoice_InvoiceDtl")
// Ba chỗ từ điển DB LỆCH model, đã đối chiếu tay:
//   - DB có cột "RemarkDtl" (Const.Main.cs:607) còn model gọi là "Remark" ⇒ đích dùng tên model.
//   - DB có "ValAfterTax" (Const.Main.cs:596) mà model KHÔNG có; SQL build cũng không ghi (Invoice.cs:50799-50822)
//     ⇒ cố ý bỏ, không phải bỏ quên.
//   - DB KHÔNG có cột "STT"; STT chỉ là số thứ tự tính khi render ⇒ đích vẫn lưu để giữ đúng thứ tự hiển thị.
// Tập giá trị InvoiceDtlType đọc từ nhánh tính tiền của nguồn:
//   idN.TVAN.Web/Scripts/mine/invoice.js:2798-2802 (nhánh tính ValInvoice)
//   idN.TVAN.Web/Scripts/mine/invoice.js:2820-2825 (nhánh tính ValTax — KHÔNG có FEES)
// ====================================================================================
public static class InvoiceDtlTypes
{
    public const string Goods = "GOODS";                       // hàng hoá / dịch vụ
    public const string Discount = "DISCOUNT";                 // chiết khấu
    public const string Fees = "FEES";                         // phí — tính thành tiền nhưng KHÔNG tính thuế
    public const string Vehicle = "VEHICLE";                   // xe
    public const string Transport = "TRANSPORT";               // vận chuyển
    public const string DigitalTransport = "DIGITALTRANSPORT"; // vận chuyển số
    public const string Promotion = "PROMOTION";               // khuyến mại
    public const string Phi = "PHI";                           // phí (biến thể cũ, vẫn còn trong nguồn)
    public const string Notes = "NOTES";                       // dòng ghi chú — không lên số thứ tự

    // Nguồn: invoice.js:2798-2802 — chỉ các loại này mới lấy ValInvoice = Qty × UnitPrice.
    public static readonly string[] CoTinhThanhTien =
        { Goods, Discount, Fees, Vehicle, Transport, DigitalTransport, Promotion, Phi };

    // Nguồn: invoice.js:2820-2825 — FEES bị loại khỏi nhánh tính thuế (lệch nhánh trên đúng 1 phần tử).
    public static readonly string[] CoTinhThue =
        { Goods, Discount, Vehicle, Transport, DigitalTransport, Promotion, Phi };

    // Nguồn: MauDong_NVAT_Tbody.cshtml:97-101 — NOTES và PHI không được tăng số thứ tự.
    public static bool KhongLenSoThuTu(string? t) => t == Notes || t == Phi;
}

// Dòng chi tiết hàng hoá của hoá đơn (bảng nguồn Invoice_InvoiceDtl).
public class InvoiceDtl : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    // Nguồn khoá bằng (InvoiceCode, Idx); đích dùng khoá số InvoiceId cho khớp mẫu nhà.
    public int InvoiceId { get; set; }                          // ← Invoice_InvoiceDtl.InvoiceCode (Invoice_InvoiceDtl.cs:11)
    public Invoice? Invoice { get; set; }
    public int Idx { get; set; }                                // Invoice_InvoiceDtl.cs:13 — nguồn ĐÁNH LẠI khi lưu (Invoice.cs:50793)
    public int Stt { get; set; }                                // Invoice_InvoiceDtl.cs:15 — số thứ tự in ra, bỏ qua NOTES/PHI
    public string InvoiceDtlType { get; set; } = InvoiceDtlTypes.Goods; // Invoice_InvoiceDtl.cs:14
    public string? SpecCode { get; set; }                       // Invoice_InvoiceDtl.cs:19 — mã hàng hoá
    public string? SpecName { get; set; }                       // Invoice_InvoiceDtl.cs:21 — tên hàng hoá
    public string? ProductId { get; set; }                      // Invoice_InvoiceDtl.cs:23 — mã Prd
    public string? ProductName { get; set; }                    // Invoice_InvoiceDtl.cs:25 — tên Prd
    public string? VatRateCode { get; set; }                    // Invoice_InvoiceDtl.cs:27 — mã thuế suất
    public decimal VatRate { get; set; }                        // Invoice_InvoiceDtl.cs:29 — % thuế suất
    public string? VatDesc { get; set; }                        // Invoice_InvoiceDtl.cs:31 — diễn giải thuế suất (KCT/KKKNT…)
    public string? UnitCode { get; set; }                       // Invoice_InvoiceDtl.cs:33 — mã đơn vị tính
    public string? UnitName { get; set; }                       // Invoice_InvoiceDtl.cs:35 — tên đơn vị tính
    public decimal UnitPrice { get; set; }                      // Invoice_InvoiceDtl.cs:37 — đơn giá
    public decimal Qty { get; set; }                            // Invoice_InvoiceDtl.cs:39 — số lượng
    public decimal ValInvoice { get; set; }                     // Invoice_InvoiceDtl.cs:41 — thành tiền
    public decimal ValTax { get; set; }                         // Invoice_InvoiceDtl.cs:43 — tiền thuế
    public string? InventoryCode { get; set; }                  // Invoice_InvoiceDtl.cs:45
    public decimal DiscountRate { get; set; }                   // Invoice_InvoiceDtl.cs:47 — tỉ lệ chiết khấu
    public decimal ValDiscount { get; set; }                    // Invoice_InvoiceDtl.cs:49 — tiền chiết khấu
    public string? InvoiceDtlStatus { get; set; }               // Invoice_InvoiceDtl.cs:51 — nguồn ÉP = "PENDING" (Invoice.cs:50813)
    public string? Remark { get; set; }                         // Invoice_InvoiceDtl.cs:53
    public string? InvoiceDcf1 { get; set; }                    // Invoice_InvoiceDtl.cs:55 — 5 trường động do mẫu HĐ khai thêm
    public string? InvoiceDcf2 { get; set; }                    // Invoice_InvoiceDtl.cs:57
    public string? InvoiceDcf3 { get; set; }                    // Invoice_InvoiceDtl.cs:59
    public string? InvoiceDcf4 { get; set; }                    // Invoice_InvoiceDtl.cs:61
    public string? InvoiceDcf5 { get; set; }                    // Invoice_InvoiceDtl.cs:63
    public DateTime LogLuDTimeUtc { get; set; } = DateTime.UtcNow; // Invoice_InvoiceDtl.cs:65
    public string? LogLuBy { get; set; }                        // Invoice_InvoiceDtl.cs:67
}

// ====================================================================================
// PORT 1:1 — Invoice_Invoice/AddCustomerNNT.cshtml  →  bảng Mst_CustomerNNT
// Cột + ý nghĩa: idN.TVAN.Common/Models/Mst_CustomerNNT.cs:11-69
// Cột được ghi khi tạo mới: idN.TVAN.Biz/Master.cs:36098-36123
// TÊN CỘT DB THẬT: idN.TVAN.Constants/Const.Main.cs:1066-1097 (class TblMst_CustomerNNT);
//   tên bảng ở Const.Main.cs:300. (DB_COT.tsv KHÔNG có bảng này — nó chỉ phủ 2010.HTC.)
// Từ điển DB có "mp_ProvinceName" (Const.Main.cs:1094) nhưng KHÔNG có "md_DistrictName";
//   md_DistrictName chỉ xuất hiện ở model (Mst_CustomerNNT.cs:67) ⇒ là cột join lúc đọc, không phải cột lưu.
// ====================================================================================
public class CustomerNnt : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    public string CustomerNntCode { get; set; } = "";           // Mst_CustomerNNT.cs:11 — mã KH (bắt buộc, Master.cs:35950)
    public string Mst { get; set; } = "";                       // Mst_CustomerNNT.cs:13 — MST của NNT bên bán sở hữu KH này
    public string? AccCenterCode { get; set; }                   // Mst_CustomerNNT.cs:17 — mã tài khoản trung tâm
    public string? CustomerNntName { get; set; }                 // Mst_CustomerNNT.cs:19 — tên tổ chức khách hàng
    public string CustomerNntType { get; set; } = "";            // Mst_CustomerNNT.cs:21 — loại KH (bắt buộc, Master.cs:36065)
    public string? CustomerNntAddress { get; set; }              // Mst_CustomerNNT.cs:23 — địa chỉ
    public string? CustomerNntEmail { get; set; }                // Mst_CustomerNNT.cs:25 — email khách hàng
    public string? CustomerNntPhone { get; set; }                // Mst_CustomerNNT.cs:27 — điện thoại
    public string? CustomerNntFax { get; set; }                  // Mst_CustomerNNT.cs:29 — fax
    public string? ContactName { get; set; }                     // Mst_CustomerNNT.cs:31 — người liên hệ
    public string? ContactPhone { get; set; }                    // Mst_CustomerNNT.cs:33 — điện thoại liên hệ
    public string ContactEmail { get; set; } = "";               // Mst_CustomerNNT.cs:35 — email liên hệ (bắt buộc, Master.cs:36077)
    public DateTime? CustomerNntDob { get; set; }                // Mst_CustomerNNT.cs:37 — ngày sinh (khách cá nhân)
    public string? CustomerMst { get; set; }                     // Mst_CustomerNNT.cs:39 — MST của khách hàng
    public string? ProvinceCode { get; set; }                    // Mst_CustomerNNT.cs:41 — mã tỉnh/thành
    public string? DistrictCode { get; set; }                    // Mst_CustomerNNT.cs:43 — mã xã/phường
    public string? AccNo { get; set; }                           // Mst_CustomerNNT.cs:45 — số tài khoản
    public string? BankName { get; set; }                        // Mst_CustomerNNT.cs:47 — tên ngân hàng
    public string? GovIdType { get; set; }                       // Mst_CustomerNNT.cs:49 — loại giấy tờ
    public string? GovId { get; set; }                           // Mst_CustomerNNT.cs:51 — số giấy tờ
    public string? Remark { get; set; }                          // Mst_CustomerNNT.cs:53 — ghi chú
    public string FlagActive { get; set; } = "1";                // Mst_CustomerNNT.cs:55 — nguồn ÉP "1" (Master.cs:36120 + Const.Main.BE.cs:60)
    public DateTime LogLuDTimeUtc { get; set; } = DateTime.UtcNow; // Mst_CustomerNNT.cs:57 (Master.cs:36121)
    public string? LogLuBy { get; set; }                          // Mst_CustomerNNT.cs:59 (Master.cs:36122)

    public string? ProvinceName { get; set; }                     // Mst_CustomerNNT.cs:64 — mp_ProvinceName (cột join)
    public string? DistrictName { get; set; }                     // Mst_CustomerNNT.cs:67 — md_DistrictName (cột join)

    // Mst_CustomerNNT.cs:69 — địa chỉ ghép thêm xã/phường + tỉnh/thành.
    public string CustomerNntAddressFull =>
        string.Join(", ", new[] { CustomerNntAddress, DistrictName, ProvinceName }
            .Where(s => !string.IsNullOrWhiteSpace(s)));
}

// ====================================================================================
// PORT 1:1 — Mst_GuiTongHop/BindData_InvoiceGTH.cshtml  →  bảng (view) InvoiceGTH
// InvoiceGTH KHÔNG phải bảng lưu: nó là phép chiếu Invoice_Invoice ⋈ Invoice_InvoiceDtl,
// công thức từng cột lấy nguyên tại idN.TVAN.Biz/Invoice.cs:20271-20316.
// Ý nghĩa 26 cột: idN.TVAN.Common/Models/TDiepTCT/InvoiceGTH.cs:11-36.
// Vì vậy đích cũng để nó là DTO đọc-thôi, không tạo DbSet.
// ====================================================================================
public class InvoiceGth
{
    public string? InvoiceCode { get; set; }        // InvoiceGTH.cs:11 — mã tra cứu (Invoice.cs:20272)
    public string? Sign { get; set; }               // InvoiceGTH.cs:12 — ký hiệu (Invoice.cs:20273)
    public string? FormNo { get; set; }             // InvoiceGTH.cs:13 — mẫu số (Invoice.cs:20274)
    public string? InvoiceNo { get; set; }          // InvoiceGTH.cs:14 — số hoá đơn (Invoice.cs:20275)
    public DateTime? InvoiceDateUtc { get; set; }   // InvoiceGTH.cs:15 — ngày hoá đơn (Invoice.cs:20276)
    public string? CustomerNntBuyerName { get; set; } // InvoiceGTH.cs:16 — isnull(BuyerName, CustomerNNTName) (Invoice.cs:20277)
    public string? CustomerNntCode { get; set; }    // InvoiceGTH.cs:17 — mã khách hàng (Invoice.cs:20278)
    public string? CustomerMst { get; set; }        // InvoiceGTH.cs:18 — SQL nguồn KHÔNG select cột này (xem báo cáo §5)
    public string? IidtlSpecCode { get; set; }      // InvoiceGTH.cs:19 — iidtl.SpecCode, chỉ dòng Idx='1' (Invoice.cs:20279)
    public string? IidtlSpecName { get; set; }      // InvoiceGTH.cs:20 — iidtl.SpecName (Invoice.cs:20280)
    public string? IidtlUnitName { get; set; }      // InvoiceGTH.cs:21 — iidtl.UnitName (Invoice.cs:20281)
    public decimal? IidtlQty { get; set; }          // InvoiceGTH.cs:22 — iidtl.Qty (Invoice.cs:20282)
    public decimal TotalValInvoice { get; set; }    // InvoiceGTH.cs:23 — tổng tiền hàng (Invoice.cs:20283)
    public string? VatDesc { get; set; }            // InvoiceGTH.cs:24 — iidtl.VATDesc (Invoice.cs:20284)
    public decimal TotalValVat { get; set; }        // InvoiceGTH.cs:25 — tổng tiền thuế (Invoice.cs:20285)
    public decimal TotalValPmt { get; set; }        // InvoiceGTH.cs:26 — tổng tiền thanh toán (Invoice.cs:20286)
    public string? TThai { get; set; }              // InvoiceGTH.cs:27 — CASE 6 nhánh (Invoice.cs:20287-20297)
    public string? TThaiText { get; set; }           // nhãn tiếng Việt của TThai (BindData_InvoiceGTH.cshtml:18-41)
    public string? LhdcLQuan { get; set; }          // InvoiceGTH.cs:28 — nguồn HẰNG '1' (Invoice.cs:20298)
    public string? IiRefSign { get; set; }          // InvoiceGTH.cs:29 — ký hiệu HĐ gốc (Invoice.cs:20299)
    public string? IiRefFormNo { get; set; }        // InvoiceGTH.cs:30 — mẫu số HĐ gốc (Invoice.cs:20300)
    public string? IiRefInvoiceNo { get; set; }     // InvoiceGTH.cs:31 — số HĐ gốc (Invoice.cs:20301)
    public string? LkDLieuDc { get; set; }          // InvoiceGTH.cs:32 — nguồn HẰNG null (Invoice.cs:20302)
    public string? KDLieuDc { get; set; }           // InvoiceGTH.cs:33 — nguồn HẰNG null (Invoice.cs:20303)
    public string? SoThongBao { get; set; }         // InvoiceGTH.cs:34 — nguồn HẰNG null (Invoice.cs:20304)
    public DateTime? NgayThongBao { get; set; }     // InvoiceGTH.cs:35 — nguồn HẰNG null (Invoice.cs:20305)
    public string? Remark { get; set; }             // InvoiceGTH.cs:36 — nguồn HẰNG null (Invoice.cs:20306)
}

// Trạng thái bảng tổng hợp — mã số + nhãn, đọc từ BindData_InvoiceGTH.cshtml:18-41.
public static class GthTThai
{
    public const string Moi = "0";              // "Mới"
    public const string Huy = "1";              // "Huỷ"
    public const string DieuChinh = "2";        // "Điều chỉnh"
    public const string ThayThe = "3";          // "Thay thế"
    public const string GiaiTrinh = "4";        // "Giải trình" — SQL nguồn KHÔNG sinh ra mã này
    public const string SaiSotTongHop = "5";    // "Sai sót do tổng hợp" — SQL nguồn KHÔNG sinh ra mã này

    public static string Nhan(string? t) => t switch
    {
        Moi => "Mới",
        Huy => "Huỷ",
        DieuChinh => "Điều chỉnh",
        ThayThe => "Thay thế",
        GiaiTrinh => "Giải trình",
        SaiSotTongHop => "Sai sót do tổng hợp",
        _ => ""            // BindData_InvoiceGTH.cshtml: không khớp nhánh nào thì để rỗng
    };
}

// Nguồn hoá đơn — quyết định TThai cùng với InvoiceStatus (Invoice.cs:20288-20296).
public static class SourceInvoiceCodes
{
    public const string Root = "INVOICEROOT";        // hoá đơn gốc
    public const string Replace = "INVOICEREPLACE";  // hoá đơn thay thế
    public const string Adj = "INVOICEADJ";          // hoá đơn điều chỉnh
}
