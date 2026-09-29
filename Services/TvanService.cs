using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Models;

namespace MiniTVAN.Services;

public record TvanDash(int Nnts, int Registered, int Invoices, int Sent, int Accepted, int Rejected, decimal AcceptedValue, List<Invoice> Recent);

public interface ITvanService
{
    Task<List<Nnt>> NntsAsync();
    Task<Nnt?> GetNntAsync(int id);
    Task<(bool ok, string msg, int id)> CreateNntAsync(Nnt n);
    Task<(bool ok, string msg)> RegisterNntAsync(int id);
    Task<List<Invoice>> InvoicesAsync(InvoiceStatus? status, int? nntId);
    Task<Invoice?> GetInvoiceAsync(int id);
    Task<(bool ok, string msg, int id)> CreateInvoiceAsync(Invoice inv);
    Task<(bool ok, string msg, string? tctCode, string status, int id)> ExternalIssueAsync(string sellerMst, string? sellerName, string buyerName, string? buyerMst, string? buyerAddress, decimal amount, decimal vatRate, string? docRef);
    Task<(bool ok, string msg)> TransmitAsync(int invoiceId);
    Task<(bool ok, string msg)> CancelAsync(int invoiceId);
    Task<List<TranMessage>> MessagesAsync(int invoiceId);
    Task<Invoice?> LookupByCodeAsync(string tctCode);
    Task<TvanDash> DashboardAsync();

    // --- port 1:1 MauDong_NVAT_Tbody.cshtml — Invoice_InvoiceDtl ---
    Task<List<InvoiceDtl>> InvoiceDtlsAsync(int invoiceId);
    Task<(bool ok, string msg, int id)> CreateInvoiceDtlAsync(InvoiceDtl d);
    Task<(bool ok, string msg)> DeleteInvoiceDtlAsync(int id);

    // --- port 1:1 AddCustomerNNT.cshtml — Mst_CustomerNNT ---
    Task<List<CustomerNnt>> CustomerNntsAsync(string? mst, string? code, string? name, string? phone, string? email, string? flagActive);
    Task<(bool ok, string msg, int id)> CreateCustomerNntAsync(CustomerNnt c);

    // --- port 1:1 BindData_InvoiceGTH.cshtml — InvoiceGTH ---
    Task<List<InvoiceGth>> InvoiceGthAsync(DateTime? fromDate, DateTime? toDate, int? nntId);

    // --- port 1:1 InvoiceInvoiceController.cs — Invoice_TempInvoice (CẤP SỐ hoá đơn) ---
    Task<List<InvoiceTempInvoice>> TempInvoicesAsync(string? mst, string? tInvoiceStatus, string? tenMau);
    Task<(bool ok, string msg, string? invoiceNo, string? formNo)> AllocatedInvAsync(int invoiceId, DateTime? invoiceDate, string? userCode);

    // --- port 1:1 Invoice_InvoiceController.cs — Invoice_Invoice (KÝ SỐ + PHÁT HÀNH) ---
    Task<(bool ok, string msg)> ApprovedAsync(int invoiceId, DateTime? signedDate, string? mccqt, string? userMst, bool flagBg, string? userCode);
    Task<(bool ok, string msg)> IssuedAsync(int invoiceId, string? emailSend, string? userMst, bool flagBg, string? userCode);

    // --- port 1:1 ShowModalLogTruyenNhan.cshtml — Mst_GuiTongHopInfo (GỬI / log truyền nhận) ---
    Task<List<GuiTongHopInfo>> GthInfosAsync(string? lkDLieu, string? kDLieu, string? messageStatus, string? ghiChu);
    Task<(bool ok, string msg, int id)> GthInfoSaveAsync(GuiTongHopInfo g);
}

public class TvanService(AppDbContext db) : ITvanService
{
    private static readonly Random _rng = new();

    public Task<List<Nnt>> NntsAsync() => db.Nnts.OrderBy(n => n.Name).ToListAsync();
    public Task<Nnt?> GetNntAsync(int id) => db.Nnts.FirstOrDefaultAsync(n => n.Id == id);

    public async Task<(bool ok, string msg, int id)> CreateNntAsync(Nnt n)
    {
        if (string.IsNullOrWhiteSpace(n.Name)) return (false, "Cần tên NNT.", 0);
        if (string.IsNullOrWhiteSpace(n.Mst)) return (false, "Cần mã số thuế.", 0);
        n.Mst = n.Mst.Trim();
        if (await db.Nnts.AnyAsync(x => x.Mst == n.Mst)) return (false, "MST đã tồn tại.", 0);
        db.Nnts.Add(n); await db.SaveChangesAsync();
        return (true, "Đã thêm NNT.", n.Id);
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
            n.RegStatus = RegStatus.Registered; n.RegisteredAt = DateTime.UtcNow;
            db.Messages.Add(new TranMessage { NntId = n.Id, Type = MsgType.RegisterNnt, Dir = MsgDir.In, Code = "202", Text = "TCT chấp nhận đăng ký" });
            await db.SaveChangesAsync();
            return (true, "Đăng ký thành công — NNT đã được cơ quan thuế chấp nhận.");
        }
        n.RegStatus = RegStatus.Rejected;
        db.Messages.Add(new TranMessage { NntId = n.Id, Type = MsgType.RegisterNnt, Dir = MsgDir.In, Code = "204", Text = "TCT từ chối — MST không hợp lệ (cần 10/13 số)" });
        await db.SaveChangesAsync();
        return (false, "TCT từ chối đăng ký: MST không hợp lệ.");
    }

    public Task<List<Invoice>> InvoicesAsync(InvoiceStatus? status, int? nntId)
    {
        var q = db.Invoices.Include(i => i.Nnt).AsQueryable();
        if (status.HasValue) q = q.Where(i => i.Status == status.Value);
        if (nntId.HasValue) q = q.Where(i => i.NntId == nntId.Value);
        return q.OrderByDescending(i => i.Id).ToListAsync();
    }

    public Task<Invoice?> GetInvoiceAsync(int id) => db.Invoices.Include(i => i.Nnt).FirstOrDefaultAsync(i => i.Id == id);

    public async Task<(bool ok, string msg, int id)> CreateInvoiceAsync(Invoice inv)
    {
        var nnt = await db.Nnts.FirstOrDefaultAsync(n => n.Id == inv.NntId);
        if (nnt == null) return (false, "Chọn người bán (NNT).", 0);
        if (inv.Amount <= 0) return (false, "Tiền hàng phải > 0.", 0);
        if (inv.VatRate < 0) return (false, "Thuế suất VAT không được âm.", 0);
        if (string.IsNullOrWhiteSpace(inv.No)) inv.No = (await db.Invoices.CountAsync(i => i.NntId == inv.NntId) + 1).ToString("D8");
        if (string.IsNullOrWhiteSpace(inv.Symbol)) inv.Symbol = "1C" + DateTime.Today.ToString("yy") + "TAA";
        inv.Status = InvoiceStatus.Draft;
        db.Invoices.Add(inv); await db.SaveChangesAsync();
        return (true, "Đã tạo hóa đơn nháp.", inv.Id);
    }

    // API cho hệ ngoài (MiniService, DMS...) đẩy hóa đơn: tự tạo/đăng ký NNT bên bán → tạo HĐ → truyền TCT.
    public async Task<(bool ok, string msg, string? tctCode, string status, int id)> ExternalIssueAsync(
        string sellerMst, string? sellerName, string buyerName, string? buyerMst, string? buyerAddress, decimal amount, decimal vatRate, string? docRef)
    {
        sellerMst = (sellerMst ?? "").Trim();
        if (sellerMst.Length == 0) return (false, "Thiếu MST người bán.", null, "", 0);
        if (amount <= 0) return (false, "Tiền hàng phải > 0.", null, "", 0);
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
        var no = (await db.Invoices.CountAsync(i => i.NntId == nnt.Id) + 1).ToString("D8");
        var inv = new Invoice
        {
            NntId = nnt.Id, Symbol = "1C" + DateTime.Today.ToString("yy") + "TAA", No = no,
            BuyerName = buyerName ?? "", BuyerMst = buyerMst, BuyerAddress = buyerAddress,
            Amount = amount, VatRate = vatRate <= 0 ? 10 : vatRate, IssuedDate = DateTime.Today, Status = InvoiceStatus.Draft
        };
        db.Invoices.Add(inv); await db.SaveChangesAsync();
        var (tok, tmsg) = await TransmitAsync(inv.Id);
        var fresh = await db.Invoices.FirstOrDefaultAsync(i => i.Id == inv.Id);
        return (tok, tmsg, fresh?.TctCode, (fresh?.Status ?? InvoiceStatus.Draft).ToString(), inv.Id);
    }

    // Truyền hóa đơn tới TCT — mô phỏng round-trip: gửi (Out) → TCT kiểm tra → phản hồi (In 202/204).
    public async Task<(bool ok, string msg)> TransmitAsync(int invoiceId)
    {
        var inv = await db.Invoices.Include(i => i.Nnt).FirstOrDefaultAsync(i => i.Id == invoiceId);
        if (inv == null) return (false, "Không tìm thấy hóa đơn.");
        if (inv.Status is InvoiceStatus.Accepted or InvoiceStatus.Cancelled) return (false, "Hóa đơn đã ở trạng thái cuối, không truyền lại.");
        if (inv.Nnt == null || inv.Nnt.RegStatus != RegStatus.Registered)
            return (false, "Người bán chưa đăng ký với cơ quan thuế — không thể truyền.");

        inv.Status = InvoiceStatus.Sent; inv.SentAt = DateTime.UtcNow; inv.RejectReason = null;
        db.Messages.Add(new TranMessage { InvoiceId = inv.Id, NntId = inv.NntId, Type = MsgType.SendInvoice, Dir = MsgDir.Out, Code = "300", Text = $"Gửi HĐ {inv.Symbol}-{inv.No}, tổng {inv.Total:N0}đ" });

        // TCT giả lập kiểm tra hợp lệ
        string? reject = null;
        if (string.IsNullOrWhiteSpace(inv.BuyerName)) reject = "Thiếu tên người mua";
        else if (inv.Total <= 0) reject = "Tổng tiền không hợp lệ";
        else if (!string.IsNullOrWhiteSpace(inv.BuyerMst) && new string(inv.BuyerMst.Where(char.IsDigit).ToArray()).Length is not (10 or 13 or 14))
            reject = "MST người mua sai định dạng";

        if (reject == null)
        {
            inv.Status = InvoiceStatus.Accepted;
            inv.TctCode = await GenCodeAsync();
            db.Messages.Add(new TranMessage { InvoiceId = inv.Id, NntId = inv.NntId, Type = MsgType.SendInvoice, Dir = MsgDir.In, Code = "202", Text = $"TCT cấp mã: {inv.TctCode}" });
            await db.SaveChangesAsync();
            return (true, $"Cơ quan thuế đã tiếp nhận. Mã tra cứu: {inv.TctCode}");
        }
        inv.Status = InvoiceStatus.Rejected; inv.RejectReason = reject;
        db.Messages.Add(new TranMessage { InvoiceId = inv.Id, NntId = inv.NntId, Type = MsgType.SendInvoice, Dir = MsgDir.In, Code = "204", Text = $"TCT từ chối: {reject}" });
        await db.SaveChangesAsync();
        return (false, $"TCT từ chối: {reject}");
    }

    public async Task<(bool ok, string msg)> CancelAsync(int invoiceId)
    {
        var inv = await db.Invoices.FirstOrDefaultAsync(i => i.Id == invoiceId);
        if (inv == null) return (false, "Không tìm thấy.");
        if (inv.Status != InvoiceStatus.Accepted) return (false, "Chỉ hủy được hóa đơn đã được chấp nhận.");
        inv.Status = InvoiceStatus.Cancelled;
        db.Messages.Add(new TranMessage { InvoiceId = inv.Id, NntId = inv.NntId, Type = MsgType.CancelInvoice, Dir = MsgDir.Out, Code = "300", Text = "Gửi thông điệp hủy HĐ" });
        db.Messages.Add(new TranMessage { InvoiceId = inv.Id, NntId = inv.NntId, Type = MsgType.CancelInvoice, Dir = MsgDir.In, Code = "202", Text = "TCT xác nhận hủy" });
        await db.SaveChangesAsync();
        return (true, "Đã hủy hóa đơn (thông báo tới cơ quan thuế).");
    }

    public Task<List<TranMessage>> MessagesAsync(int invoiceId) =>
        db.Messages.Where(m => m.InvoiceId == invoiceId).OrderBy(m => m.Id).ToListAsync();

    public Task<Invoice?> LookupByCodeAsync(string tctCode) =>
        db.Invoices.IgnoreQueryFilters().Include(i => i.Nnt)
          .FirstOrDefaultAsync(i => i.TctCode == tctCode && i.Status == InvoiceStatus.Accepted);

    private async Task<string> GenCodeAsync()
    {
        for (int i = 0; i < 12; i++)
        {
            var code = "00" + DateTime.Now.ToString("yyMMdd") + _rng.Next(100000000, 999999999).ToString();
            if (!await db.Invoices.IgnoreQueryFilters().AnyAsync(x => x.TctCode == code)) return code;
        }
        return "00" + Guid.NewGuid().ToString("N")[..16];
    }

    public async Task<TvanDash> DashboardAsync()
    {
        var invs = await db.Invoices.ToListAsync();
        return new TvanDash(
            await db.Nnts.CountAsync(),
            await db.Nnts.CountAsync(n => n.RegStatus == RegStatus.Registered),
            invs.Count,
            invs.Count(i => i.Status == InvoiceStatus.Sent),
            invs.Count(i => i.Status == InvoiceStatus.Accepted),
            invs.Count(i => i.Status == InvoiceStatus.Rejected),
            invs.Where(i => i.Status == InvoiceStatus.Accepted).Sum(i => i.Total),
            await db.Invoices.Include(i => i.Nnt).OrderByDescending(i => i.Id).Take(8).ToListAsync());
    }

    // ================================================================================
    // PORT 1:1 — Invoice_Invoice/MauDong_NVAT_Tbody.cshtml (bảng Invoice_InvoiceDtl)
    // ================================================================================

    // Nguồn sắp theo Idx (Invoice.cs:50793 đánh lại Idx bằng Row_Number theo InvoiceCode).
    public Task<List<InvoiceDtl>> InvoiceDtlsAsync(int invoiceId) =>
        db.InvoiceDtls.Where(d => d.InvoiceId == invoiceId).OrderBy(d => d.Idx).ToListAsync();

    public async Task<(bool ok, string msg, int id)> CreateInvoiceDtlAsync(InvoiceDtl d)
    {
        var inv = await db.Invoices.FirstOrDefaultAsync(i => i.Id == d.InvoiceId);
        if (inv == null) return (false, "Không tìm thấy hóa đơn.", 0);
        // Nguồn xoá sạch rồi ghi lại toàn bộ chi tiết khi lưu HĐ (Invoice.cs:50843-50870) ⇒ chỉ cho
        // thêm dòng khi HĐ còn sửa được; đã gửi/đã cấp mã thì không được chèn dòng mới.
        if (inv.Status is InvoiceStatus.Accepted or InvoiceStatus.Cancelled)
            return (false, "Hóa đơn đã ở trạng thái cuối, không thêm được dòng hàng hóa.", 0);

        var loai = (d.InvoiceDtlType ?? "").Trim().ToUpperInvariant();
        // Guard nguồn: InvoiceDtlType phải có trong Mst_InvoiceDtlType (Invoice.cs:50749-50779).
        // Đích không có bảng master đó nên kiểm theo danh mục hằng đã trích từ nguồn.
        var hopLe = InvoiceDtlTypes.CoTinhThanhTien.Concat(new[] { InvoiceDtlTypes.Notes }).ToArray();
        if (!hopLe.Contains(loai)) return (false, $"Loại dòng chi tiết không hợp lệ: {d.InvoiceDtlType}", 0);
        d.InvoiceDtlType = loai;

        if (d.Qty < 0) return (false, "Số lượng không được âm.", 0);
        if (d.UnitPrice < 0) return (false, "Đơn giá không được âm.", 0);
        if (d.VatRate < 0) return (false, "Thuế suất không được âm.", 0);

        // ValInvoice = Qty × UnitPrice — chỉ cho các loại trong nhánh của nguồn (invoice.js:2798-2802).
        // Loại ngoài nhánh (NOTES) giữ nguyên ValInvoice người dùng nhập (nguồn cũng lấy input, invoice.js:2804-2809).
        if (InvoiceDtlTypes.CoTinhThanhTien.Contains(loai) && d.UnitPrice > 0)
            d.ValInvoice = Math.Round(d.Qty * d.UnitPrice, 2);

        // ValTax = ValInvoice × VatRate / 100 — nhánh này KHÔNG có FEES (invoice.js:2820-2825).
        d.ValTax = InvoiceDtlTypes.CoTinhThue.Contains(loai)
            ? Math.Round(d.ValInvoice * d.VatRate / 100m, 2)
            : 0m;

        // Idx: nguồn đánh lại bằng Row_Number() theo InvoiceCode (Invoice.cs:50793) ⇒ đích lấy max+1.
        var maxIdx = await db.InvoiceDtls.Where(x => x.InvoiceId == d.InvoiceId).Select(x => (int?)x.Idx).MaxAsync() ?? 0;
        d.Idx = maxIdx + 1;

        // Stt: NOTES/PHI không tăng số thứ tự (MauDong_NVAT_Tbody.cshtml:96-101).
        var maxStt = await db.InvoiceDtls.Where(x => x.InvoiceId == d.InvoiceId).Select(x => (int?)x.Stt).MaxAsync() ?? 0;
        d.Stt = InvoiceDtlTypes.KhongLenSoThuTu(loai) ? 0 : maxStt + 1;

        d.InvoiceDtlStatus = "PENDING";                  // nguồn ÉP trạng thái này khi ghi (Invoice.cs:50813)
        d.LogLuDTimeUtc = DateTime.UtcNow;               // Invoice.cs:50820
        db.InvoiceDtls.Add(d);
        await db.SaveChangesAsync();
        await CapNhatTongHoaDonAsync(d.InvoiceId);
        return (true, "Đã thêm dòng hàng hóa.", d.Id);
    }

    public async Task<(bool ok, string msg)> DeleteInvoiceDtlAsync(int id)
    {
        var d = await db.InvoiceDtls.FirstOrDefaultAsync(x => x.Id == id);
        if (d == null) return (false, "Không tìm thấy dòng chi tiết.");
        var inv = await db.Invoices.FirstOrDefaultAsync(i => i.Id == d.InvoiceId);
        if (inv != null && inv.Status is InvoiceStatus.Accepted or InvoiceStatus.Cancelled)
            return (false, "Hóa đơn đã ở trạng thái cuối, không xóa được dòng hàng hóa.");
        var invoiceId = d.InvoiceId;
        db.InvoiceDtls.Remove(d);
        await db.SaveChangesAsync();
        await DanhLaiSoDongAsync(invoiceId);
        await CapNhatTongHoaDonAsync(invoiceId);
        return (true, "Đã xóa dòng hàng hóa.");
    }

    // Đánh lại Idx/Stt liên tục sau khi xoá — đúng cách nguồn làm mỗi lần lưu (Invoice.cs:50793).
    private async Task DanhLaiSoDongAsync(int invoiceId)
    {
        var rows = await db.InvoiceDtls.Where(x => x.InvoiceId == invoiceId).OrderBy(x => x.Idx).ToListAsync();
        int idx = 0, stt = 0;
        foreach (var r in rows)
        {
            r.Idx = ++idx;
            r.Stt = InvoiceDtlTypes.KhongLenSoThuTu(r.InvoiceDtlType) ? 0 : ++stt;
        }
        await db.SaveChangesAsync();
    }

    // Tổng tiền hoá đơn = tổng các dòng chi tiết. Nguồn cộng ở ValCalValInvoice (invoice.js:3044-3060);
    // đích giữ nguyên Amount/VatRate của entity Invoice nên quy về Amount = ΣValInvoice và
    // VatRate = ΣValTax/ΣValInvoice×100 để VatAmount/Total (Entities.cs) ra đúng con số nguồn.
    private async Task CapNhatTongHoaDonAsync(int invoiceId)
    {
        var inv = await db.Invoices.FirstOrDefaultAsync(i => i.Id == invoiceId);
        if (inv == null) return;
        var rows = await db.InvoiceDtls.Where(x => x.InvoiceId == invoiceId).ToListAsync();
        if (rows.Count == 0) return;
        var tienHang = rows.Sum(r => r.ValInvoice);
        var tienThue = rows.Sum(r => r.ValTax);
        inv.Amount = tienHang;
        inv.VatRate = tienHang > 0 ? Math.Round(tienThue / tienHang * 100m, 2) : 0m;
        await db.SaveChangesAsync();
    }

    // ================================================================================
    // PORT 1:1 — Invoice_Invoice/AddCustomerNNT.cshtml (bảng Mst_CustomerNNT)
    // ================================================================================

    // Bộ lọc lấy đúng các tham số của màn danh sách nguồn
    // (Mst_CustomerNNTController.cs:21 — mst, customerMST, cusnntnamecontactname, cusnntphone, cusnntemail, flagactive).
    public Task<List<CustomerNnt>> CustomerNntsAsync(string? mst, string? code, string? name, string? phone, string? email, string? flagActive)
    {
        // CẤM dùng string.Contains ở đây: trên SQLite EF dịch Contains thành instr() — PHÂN BIỆT hoa/thường,
        // trong khi nguồn dùng `like '%…%'` của SQL Server với collation KHÔNG phân biệt
        // (Mst_CustomerNNTController.cs qua sbSql.AddWhereClause(..., "like")). Dùng Contains thì build vẫn
        // 0 Errors mà tìm "kh001" ra 0 dòng. EF.Functions.Like dịch sang LIKE ở cả SQLite và Postgres.
        var q = db.CustomerNnts.AsQueryable();
        if (!string.IsNullOrWhiteSpace(mst)) q = q.Where(c => c.Mst == mst.Trim());
        if (!string.IsNullOrWhiteSpace(code))
        { var p = "%" + code.Trim() + "%"; q = q.Where(c => EF.Functions.Like(c.CustomerNntCode, p)); }
        if (!string.IsNullOrWhiteSpace(name))
        { var p = "%" + name.Trim() + "%"; q = q.Where(c => EF.Functions.Like(c.CustomerNntName ?? "", p) || EF.Functions.Like(c.ContactName ?? "", p)); }
        if (!string.IsNullOrWhiteSpace(phone))
        { var p = "%" + phone.Trim() + "%"; q = q.Where(c => EF.Functions.Like(c.CustomerNntPhone ?? "", p) || EF.Functions.Like(c.ContactPhone ?? "", p)); }
        if (!string.IsNullOrWhiteSpace(email))
        { var p = "%" + email.Trim() + "%"; q = q.Where(c => EF.Functions.Like(c.CustomerNntEmail ?? "", p) || EF.Functions.Like(c.ContactEmail, p)); }
        if (!string.IsNullOrWhiteSpace(flagActive)) q = q.Where(c => c.FlagActive == flagActive.Trim());
        return q.OrderBy(c => c.CustomerNntCode).ToListAsync();
    }

    public async Task<(bool ok, string msg, int id)> CreateCustomerNntAsync(CustomerNnt c)
    {
        c.CustomerNntCode = (c.CustomerNntCode ?? "").Trim();
        c.Mst = (c.Mst ?? "").Trim();
        c.CustomerNntType = (c.CustomerNntType ?? "").Trim();
        c.ContactEmail = (c.ContactEmail ?? "").Trim();
        c.CustomerMst = c.CustomerMst?.Trim();

        // Guard 1 — mã khách hàng bắt buộc (Master.cs:35950-35960).
        if (c.CustomerNntCode.Length < 1) return (false, "Thiếu mã khách hàng.", 0);

        // Guard 2 — MST bên bán phải là NNT có thật và đang hoạt động (Master.cs:36010-36020, Mst_NNT_CheckDB Flag.Yes/Active).
        if (c.Mst.Length < 1) return (false, "Thiếu mã số thuế người bán.", 0);
        var nnt = await db.Nnts.FirstOrDefaultAsync(n => n.Mst == c.Mst);
        if (nnt == null) return (false, $"MST người bán không tồn tại: {c.Mst}", 0);

        // Guard 3 — trùng (CustomerNNTCode, MST) là lỗi. Nguồn truyền Flag.No = "0" = Inactive vào
        // strFlagExistToCheck (Master.cs:35962-35971 + Const.Main.BE.cs:60-65) nên nhánh "đã tồn tại"
        // ở Master.cs:34437-34447 nổ. Đây là lý do đích đặt UNIQUE (OrgId, Mst, CustomerNntCode).
        if (await db.CustomerNnts.AnyAsync(x => x.Mst == c.Mst && x.CustomerNntCode == c.CustomerNntCode))
            return (false, $"Mã khách hàng đã tồn tại cho MST này: {c.CustomerNntCode}", 0);

        // Guard 4 — nếu có MST khách hàng thì cũng không được trùng (Master.cs:35972-35983, Mst_CustomerNNT_CheckMST).
        if (!string.IsNullOrWhiteSpace(c.CustomerMst)
            && await db.CustomerNnts.AnyAsync(x => x.Mst == c.Mst && x.CustomerMst == c.CustomerMst))
            return (false, $"MST khách hàng đã tồn tại: {c.CustomerMst}", 0);

        // Guard 5 — loại khách hàng bắt buộc (Master.cs:36065-36075).
        if (c.CustomerNntType.Length < 1) return (false, "Thiếu loại khách hàng.", 0);

        // Guard 6 — email liên hệ bắt buộc (Master.cs:36077-36088).
        if (c.ContactEmail.Length < 1) return (false, "Thiếu email liên hệ.", 0);

        // CHÚ Ý parity: guard "tên khách hàng bắt buộc" ở nguồn BỊ COMMENT (Master.cs:36054-36063)
        // nên đích CŨNG KHÔNG chặn tên rỗng. Bật lên sẽ lệch nguồn.

        c.FlagActive = "1";                              // nguồn ÉP Flag.Active (Master.cs:36120)
        c.LogLuDTimeUtc = DateTime.UtcNow;               // Master.cs:36121
        db.CustomerNnts.Add(c);
        await db.SaveChangesAsync();
        return (true, "Tạo mới khách hàng thành công!", c.Id);   // nguyên văn nguồn Mst_CustomerNNTController.cs:229
    }

    // ================================================================================
    // PORT 1:1 — Mst_GuiTongHop/BindData_InvoiceGTH.cshtml (view InvoiceGTH)
    // Công thức 26 cột: idN.TVAN.Biz/Invoice.cs:20271-20316.
    // ================================================================================
    public async Task<List<InvoiceGth>> InvoiceGthAsync(DateTime? fromDate, DateTime? toDate, int? nntId)
    {
        var q = db.Invoices.Include(i => i.Nnt).AsQueryable();
        if (fromDate.HasValue) q = q.Where(i => i.IssuedDate >= fromDate.Value.Date);
        if (toDate.HasValue) q = q.Where(i => i.IssuedDate <= toDate.Value.Date);
        if (nntId.HasValue) q = q.Where(i => i.NntId == nntId.Value);
        var invs = await q.OrderBy(i => i.IssuedDate).ThenBy(i => i.Id).ToListAsync();

        // iidtl_*: nguồn join Invoice_InvoiceDtl với điều kiện iidtl.Idx = '1' ⇒ CHỈ dòng hàng hoá
        // ĐẦU TIÊN lên bảng tổng hợp, không phải toàn bộ dòng (Invoice.cs:20311-20313).
        var ids = invs.Select(i => i.Id).ToList();
        var dtl1 = await db.InvoiceDtls.Where(d => ids.Contains(d.InvoiceId) && d.Idx == 1)
                                       .ToDictionaryAsync(d => d.InvoiceId);

        // ii_ref: nguồn tra hoá đơn gốc theo RefNo. BẢN NGUỒN VIẾT SAI điều kiện join
        // (`on ii.RefNo = ii.InvoiceCode` — so ii với chính nó, Invoice.cs:20314-20315);
        // đích port theo Ý ĐỊNH đúng: nối RefNo của HĐ hiện tại sang TctCode của HĐ gốc.
        var refCodes = invs.Where(i => !string.IsNullOrWhiteSpace(i.RefNo)).Select(i => i.RefNo!).Distinct().ToList();
        var refs = refCodes.Count == 0
            ? new Dictionary<string, Invoice>()
            : await db.Invoices.Where(i => i.TctCode != null && refCodes.Contains(i.TctCode))
                               .ToDictionaryAsync(i => i.TctCode!);

        var ket = new List<InvoiceGth>();
        foreach (var i in invs)
        {
            dtl1.TryGetValue(i.Id, out var d);
            Invoice? r = null;
            if (!string.IsNullOrWhiteSpace(i.RefNo)) refs.TryGetValue(i.RefNo!, out r);
            var tthai = TinhTThai(i.SourceInvoiceCode, i.Status);
            ket.Add(new InvoiceGth
            {
                InvoiceCode = i.TctCode,                                    // Invoice.cs:20272
                Sign = i.Symbol,                                            // Invoice.cs:20273 — đích gọi Sign là Symbol
                FormNo = i.FormNo,                                          // Invoice.cs:20274
                InvoiceNo = i.No,                                           // Invoice.cs:20275
                InvoiceDateUtc = i.IssuedDate,                              // Invoice.cs:20276
                // isnull(ii.CustomerNNTBuyerName, ii.CustomerNNTName) — Invoice.cs:20277
                CustomerNntBuyerName = string.IsNullOrWhiteSpace(i.CustomerNntBuyerName) ? i.BuyerName : i.CustomerNntBuyerName,
                CustomerNntCode = i.CustomerNntCode,                        // Invoice.cs:20278
                CustomerMst = i.BuyerMst,                                   // GAP nguồn: SQL không select cột này (xem báo cáo §5)
                IidtlSpecCode = d?.SpecCode,                                // Invoice.cs:20279
                IidtlSpecName = d?.SpecName,                                // Invoice.cs:20280
                IidtlUnitName = d?.UnitName,                                // Invoice.cs:20281
                IidtlQty = d?.Qty,                                          // Invoice.cs:20282
                TotalValInvoice = i.Amount,                                 // Invoice.cs:20283
                VatDesc = d?.VatDesc,                                       // Invoice.cs:20284
                TotalValVat = i.VatAmount,                                  // Invoice.cs:20285
                TotalValPmt = i.Total,                                      // Invoice.cs:20286
                TThai = tthai,                                              // Invoice.cs:20287-20297
                TThaiText = GthTThai.Nhan(tthai),                           // BindData_InvoiceGTH.cshtml:18-41
                LhdcLQuan = "1",                                            // Invoice.cs:20298 — HẰNG '1'
                IiRefSign = r?.Symbol,                                      // Invoice.cs:20299
                IiRefFormNo = r?.FormNo,                                    // Invoice.cs:20300
                IiRefInvoiceNo = r?.No,                                     // Invoice.cs:20301
                LkDLieuDc = null,                                           // Invoice.cs:20302 — HẰNG null
                KDLieuDc = null,                                            // Invoice.cs:20303 — HẰNG null
                SoThongBao = null,                                          // Invoice.cs:20304 — HẰNG null
                NgayThongBao = null,                                        // Invoice.cs:20305 — HẰNG null
                Remark = null                                               // Invoice.cs:20306 — HẰNG null
            });
        }
        return ket;
    }

    // CASE 6 nhánh của nguồn (Invoice.cs:20287-20297). Nguồn xét (SourceInvoiceCode, InvoiceStatus)
    // với InvoiceStatus ∈ {ISSUED, DELETED}; đích map ISSUED ← Accepted, DELETED ← Cancelled.
    // Không khớp nhánh nào thì nguồn trả NULL (CASE không có ELSE) ⇒ đích trả null.
    private static string? TinhTThai(string? sourceInvoiceCode, InvoiceStatus status)
    {
        var src = (sourceInvoiceCode ?? SourceInvoiceCodes.Root).Trim().ToUpperInvariant();
        if (status == InvoiceStatus.Cancelled
            && (src == SourceInvoiceCodes.Root || src == SourceInvoiceCodes.Replace || src == SourceInvoiceCodes.Adj))
            return GthTThai.Huy;                                            // cả 3 nguồn + DELETED → '1'
        if (status != InvoiceStatus.Accepted) return null;                  // chưa phát hành → ngoài CASE
        return src switch
        {
            SourceInvoiceCodes.Root => GthTThai.Moi,                        // '0'
            SourceInvoiceCodes.Adj => GthTThai.DieuChinh,                   // '2'
            SourceInvoiceCodes.Replace => GthTThai.ThayThe,                 // '3'
            _ => null
        };
    }

    // ================================================================================================
    // PORT 1:1 — InvoiceInvoiceController.cs (WA_Invoice_Invoice_AllocatedInv) → Invoice_TempInvoice
    // CẤP SỐ HOÁ ĐƠN. Chuỗi LIVE: InvoiceInvoiceController.cs:867 → Invoice.cs:15272 → :15347
    //   → :15464 gọi Invoice_Invoice_AllocatedInvX_New20191206 (định nghĩa Invoice.cs:16276).
    // ================================================================================================

    // Bộ lọc mẫu hoá đơn — nguồn tìm theo TInvoiceStatus + TInvoiceCode
    // (Invoice_InvoiceController.cs:4253-4260 strWhereClause_Invoice_TempInvoice).
    public Task<List<InvoiceTempInvoice>> TempInvoicesAsync(string? mst, string? tInvoiceStatus, string? tenMau)
    {
        var q = db.TempInvoices.AsQueryable();
        if (!string.IsNullOrWhiteSpace(mst)) q = q.Where(t => t.Mst == mst.Trim());
        if (!string.IsNullOrWhiteSpace(tInvoiceStatus)) q = q.Where(t => t.TInvoiceStatus == tInvoiceStatus.Trim().ToUpperInvariant());
        // CẤM string.Contains: trên SQLite EF dịch thành instr() ⇒ PHÂN BIỆT hoa/thường, còn nguồn dùng
        // `like '%…%'` của SQL Server (collation không phân biệt). EF.Functions.Like dịch ra LIKE thật.
        if (!string.IsNullOrWhiteSpace(tenMau))
        { var p = "%" + tenMau.Trim() + "%"; q = q.Where(t => EF.Functions.Like(t.TInvoiceName ?? "", p) || EF.Functions.Like(t.TInvoiceCode, p)); }
        return q.OrderBy(t => t.TInvoiceCode).ToListAsync();
    }

    public async Task<(bool ok, string msg, string? invoiceNo, string? formNo)> AllocatedInvAsync(int invoiceId, DateTime? invoiceDate, string? userCode)
    {
        // Guard 1 — HĐ phải tồn tại VÀ đang PENDING.
        // Nguồn: Invoice_Invoice_CheckDB(..., Flag.Yes, InvoiceStatus.Pending) — Invoice.cs:16326-16333.
        var inv = await db.Invoices.FirstOrDefaultAsync(i => i.Id == invoiceId);
        if (inv == null) return (false, "Không tìm thấy hoá đơn.", null, null);
        if (!string.Equals(inv.SrcStatus, SrcInvoiceStatuses.Pending, StringComparison.OrdinalIgnoreCase))
            return (false, $"Hoá đơn không ở trạng thái {SrcInvoiceStatuses.Pending} (hiện: {inv.SrcStatus}) — không cấp số được.", null, null);

        // Guard 2 — đã có số hoá đơn thì KHÔNG cấp lại.
        // Nguồn: Invoice_Invoice_AllocatedInv_NotAllowAllocatedInv — Invoice.cs:16343-16356.
        if (inv.DaCapSo)
            return (false, $"Hoá đơn đã được cấp số ({inv.No}) — không cấp lại.", null, null);

        // Guard 3 — ngày hoá đơn bắt buộc.
        // Nguồn: Invoice_Invoice_AllocatedInv_InvoiceDateUTCIsNotNull — Invoice.cs:16358-16369.
        var ngayHd = invoiceDate?.Date;
        if (ngayHd == null) return (false, "Thiếu ngày hoá đơn.", null, null);

        // Guard 4 — mẫu hoá đơn phải tồn tại và đang hoạt động (FlagActive = '1').
        // Nguồn: Invoice_TempInvoice_CheckDB(..., Flag.Yes, "", Flag.Active) — Invoice.cs:16373-16381.
        if (string.IsNullOrWhiteSpace(inv.TInvoiceCode))
            return (false, "Hoá đơn chưa gắn mẫu hoá đơn (TInvoiceCode).", null, null);
        var ti = await db.TempInvoices.FirstOrDefaultAsync(t => t.TInvoiceCode == inv.TInvoiceCode);
        if (ti == null) return (false, $"Không tìm thấy mẫu hoá đơn: {inv.TInvoiceCode}", null, null);
        if (ti.FlagActive != "1") return (false, $"Mẫu hoá đơn {ti.TInvoiceCode} đang ngừng hoạt động (FlagActive={ti.FlagActive}).", null, null);

        // Guard 5 — ngày HĐ không được TRƯỚC ngày của hoá đơn cấp số gần nhất.
        // Nguồn: InvalidInvoiceDateUTCBeforeLastInvoiceDateUTC — Invoice.cs:16398-16415.
        if (ti.LastInvoiceDateUtc.HasValue && ngayHd.Value < ti.LastInvoiceDateUtc.Value.Date)
            return (false, $"Ngày hoá đơn {ngayHd:dd/MM/yyyy} trước ngày cấp số gần nhất của mẫu ({ti.LastInvoiceDateUtc:dd/MM/yyyy}).", null, null);

        // Guard 6 — ngày HĐ không được TRƯỚC ngày phát hành mẫu.
        // Nguồn: InvalidInvoiceDateUTCBeforeEffDateStart — Invoice.cs:16417-16433 (ThomPTT 20190606).
        if (ngayHd.Value < ti.EffDateStart.Date)
            return (false, $"Ngày hoá đơn {ngayHd:dd/MM/yyyy} trước ngày phát hành mẫu ({ti.EffDateStart:dd/MM/yyyy}).", null, null);

        // Guard 7 — ngày HĐ không được là ngày TƯƠNG LAI. Nguồn so với dtimeSys.AddHours(7) — tức
        // giờ Việt Nam từ mốc UTC (Invoice.cs:16435-16450).
        var homNayVn = DateTime.UtcNow.AddHours(7).Date;
        if (ngayHd.Value > homNayVn)
            return (false, $"Ngày hoá đơn {ngayHd:dd/MM/yyyy} là ngày tương lai (hôm nay giờ VN: {homNayVn:dd/MM/yyyy}).", null, null);

        // ---- Sinh số hoá đơn theo CHUẨN THÔNG TƯ (Invoice.cs:16563-16653) ----
        var formNo = ti.FormNo;
        long soHd;
        string soHdText;
        if (string.Equals(ti.TtType, TtTypes.Tt68, StringComparison.OrdinalIgnoreCase))
        {
            // TT68: số = StartInvoiceNo + QtyUsed, định dạng 8 chữ số (Invoice.cs:16582).
            soHd = ti.StartInvoiceNo + ti.QtyUsed;
            soHdText = soHd.ToString("00000000");
        }
        else if (string.Equals(ti.TtType, TtTypes.Tt78, StringComparison.OrdinalIgnoreCase))
        {
            // TT78: nếu 2 ký tự năm trong FormNo (vị trí 1-2, VD "C26TAA" → "26") lệch năm hiện tại thì
            // ĐỔI FormNo sang năm mới VÀ XOÁ LastInvoiceNo ⇒ số hoá đơn reset về 1 mỗi năm
            // (Invoice.cs:16586-16622). Sau đó số = LastInvoiceNo + 1, định dạng 7 chữ số (Invoice.cs:16640).
            // LỆCH CÓ Ý: nguồn gọi strFormNo.Substring(1, 2) (Invoice.cs:16577) không kiểm độ dài ⇒ FormNo < 3 ký tự làm
            // nguồn NỔ ArgumentOutOfRangeException. Đích kiểm độ dài trước rồi bỏ qua bước reset.
            var yyTrongForm = formNo.Length >= 3 ? formNo.Substring(1, 2) : "";
            var yyHienTai = DateTime.Now.ToString("yy");
            if (yyTrongForm.Length == 2 && yyTrongForm != yyHienTai)
            {
                formNo = formNo.Replace(yyTrongForm, yyHienTai);
                ti.FormNo = formNo;
                ti.LastInvoiceNo = null;                     // Invoice.cs:16596 `t.LastInvoiceNo = null`
                inv.FormNo = formNo;                         // Invoice.cs:16600-16609 cập nhật cả HĐ hiện tại
            }
            var last = string.IsNullOrWhiteSpace(ti.LastInvoiceNo) ? "0" : ti.LastInvoiceNo!;  // Invoice.cs:16633-16638
            soHd = (long.TryParse(last, out var l) ? l : 0) + 1;
            soHdText = soHd.ToString("0000000");
        }
        else
        {
            // Nhánh else của nguồn: số = StartInvoiceNo + QtyUsed, 7 chữ số (Invoice.cs:16645).
            soHd = ti.StartInvoiceNo + ti.QtyUsed;
            soHdText = soHd.ToString("0000000");
        }

        // ---- Port Check 1 (Invoice.cs:16782-16791 → myCheck_Invoice_TempInvoice_InvoiceNo, Invoice.cs:178-231)
        // StartInvoiceNo <= (StartInvoiceNo + QtyUsed - 1) <= EndInvoiceNo, đo SAU khi QtyUsed đã tăng.
        var qtyUsedSau = ti.QtyUsed + 1;
        var currentSau = ti.StartInvoiceNo + qtyUsedSau - 1;
        if (currentSau < ti.StartInvoiceNo || currentSau > ti.EndInvoiceNo)
            return (false, $"Dãy số của mẫu {ti.TInvoiceCode} đã hết: số hiện tại {currentSau} ngoài khoảng [{ti.StartInvoiceNo}..{ti.EndInvoiceNo}].", null, null);

        // ---- Port Check 2 (Invoice.cs:16793-16801 → myCheck_Invoice_Invoice_InvoiceNo, Invoice.cs:7073-7150)
        // Số HĐ phải DUY NHẤT theo (MST + FormNo + Sign). Nguồn đếm sau khi ghi rồi nổ nếu Count > 1;
        // đích kiểm TRƯỚC khi ghi — cùng điều kiện, khác thời điểm (an toàn hơn, không lệch nghiệp vụ).
        var mstBan = (await db.Nnts.FirstOrDefaultAsync(n => n.Id == inv.NntId))?.Mst ?? "";
        var trung = await db.Invoices
            .Where(x => x.Id != inv.Id && x.No == soHdText && x.FormNo == formNo && x.Symbol == ti.Sign)
            .Join(db.Nnts.Where(n => n.Mst == mstBan), x => x.NntId, n => n.Id, (x, n) => x.Id)
            .AnyAsync();
        if (trung)
            return (false, $"Số hoá đơn {soHdText} đã tồn tại với (MST {mstBan} + mẫu số {formNo} + ký hiệu {ti.Sign}).", null, null);

        // ---- Ghi Invoice_Invoice (Invoice.cs:16745 `t.InvoiceNo = f.InvoiceNo`) ----
        inv.No = soHdText;
        inv.Symbol = ti.Sign;
        inv.FormNo = formNo;
        inv.IssuedDate = ngayHd.Value;
        // Nguồn cấp mã tra cứu InvoiceCode ở bước tạo, KHÔNG ở bước cấp số; đích giữ TctCode nguyên trạng.

        // ---- Ghi Invoice_TempInvoice (Invoice.cs:16648-16652) ----
        ti.LastInvoiceNo = soHdText;
        ti.LastInvoiceDateUtc = ngayHd.Value;
        ti.QtyUsed = qtyUsedSau;
        ti.QtyRemain = ti.EndInvoiceNo - ti.StartInvoiceNo + 1 - qtyUsedSau;   // QtyRemain: nguồn tính ở màn mẫu
        ti.LogLuDTimeUtc = DateTime.UtcNow;
        ti.LogLuBy = userCode;

        // Nguồn gửi thông báo iNOS "cấp số" (Invoice.cs:16856-16876, InosNotifyType.InvoiceAllocated).
        // Đích ghi vào nhật ký thông điệp sẵn có thay vì gọi iNOS (không có hệ đó ở đích).
        db.Messages.Add(new TranMessage
        {
            InvoiceId = inv.Id, NntId = inv.NntId, Type = MsgType.SendInvoice, Dir = MsgDir.Out, Code = "ALLOCATED",
            Text = $"Hoá đơn số {soHdText}, mẫu số {formNo}, ký hiệu {ti.Sign} vừa được cấp số vào lúc {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}"
        });
        await db.SaveChangesAsync();
        return (true, $"Cấp số hoá đơn thành công: {soHdText}", soHdText, formNo);
    }

    // ================================================================================================
    // PORT 1:1 — Invoice_InvoiceController.cs → Invoice_Invoice (KÝ SỐ + PHÁT HÀNH)
    // KÝ SỐ, chuỗi LIVE: Invoice_InvoiceController.cs:3655 WA_Invoice_Invoice_Approved
    //   → idN.TVAN.Biz.WebDev/Controllers/InvoiceInvoiceController.cs:127 WAS_Invoice_Invoice_Approved_New20191227
    //   → idN.TVAN.Biz/Invoice.cs:10622 → :10664 Invoice_Invoice_Approved_New20191227 (zTemp.cs:2128)
    //   → zTemp.cs:2233 gọi Invoice_Invoice_ApprovedX_New20191227 (định nghĩa zTemp.cs:2311, guard zTemp.cs:2354-2459)
    // ⚠ Bản CHẾT ngay cạnh: WAS_Invoice_Invoice_Approved (Invoice.cs:10530) và Invoice_Invoice_Approved
    //   (Invoice.cs:10714) — controller KHÔNG gọi. Ở đây bản LIVE là bản CÓ HẬU TỐ ngày, ngược với
    //   AllocatedInv (bản LIVE là bản KHÔNG hậu tố). Vì vậy không thể suy theo tên, phải trace.
    // ================================================================================================
    public async Task<(bool ok, string msg)> ApprovedAsync(int invoiceId, DateTime? signedDate, string? mccqt, string? userMst, bool flagBg, string? userCode)
    {
        // Guard 1 — HĐ tồn tại VÀ đang PENDING (zTemp.cs:2391-2397).
        var inv = await db.Invoices.Include(i => i.Nnt).FirstOrDefaultAsync(i => i.Id == invoiceId);
        if (inv == null) return (false, "Không tìm thấy hoá đơn.");
        if (!string.Equals(inv.SrcStatus, SrcInvoiceStatuses.Pending, StringComparison.OrdinalIgnoreCase))
            return (false, $"Hoá đơn không ở trạng thái {SrcInvoiceStatuses.Pending} (hiện: {inv.SrcStatus}) — không ký được.");

        // Guard 2 — phải CẤP SỐ trước khi ký.
        // Nguồn: Invoice_Invoice_Approved_InvoiceNoIsNotNull — zTemp.cs:2402-2414.
        if (!inv.DaCapSo) return (false, "Hoá đơn chưa được cấp số — không ký được.");

        // Guard 3 — MST của hoá đơn phải khớp MST trong quyền của người dùng, TRỪ khi cờ FlagBG = '1'.
        // Nguồn: Invoice_Invoice_Approved_InvalidMST — zTemp.cs:2416-2430 (drAbilityOfUser từ
        // Sys_User_GetAbilityViewOfUser, zTemp.cs:2347). Đích không có bảng quyền đó nên nhận
        // userMst/flagBg từ request — đã khai là GAP ở báo cáo §5.
        var mstHd = inv.Nnt?.Mst ?? "";
        if (!flagBg && !string.Equals(userMst ?? "", mstHd, StringComparison.OrdinalIgnoreCase))
            return (false, $"Người dùng không có quyền trên MST {mstHd} (MST quyền: '{userMst}', FlagBG=0).");

        // Guard 4 — ngày ký bắt buộc.
        // Nguồn: Invoice_Invoice_Approved_InvalidSignedDateNotNull — zTemp.cs:2432-2443.
        if (signedDate == null) return (false, "Thiếu ngày ký (SignedDate).");

        // Guard 5 — ngày ký không được cách hiện tại quá 60 ngày, chỉ khi cờ bIsCheck60day bật.
        // Nguồn: Invoice_Invoice_Approved_InvalidSignedDate — zTemp.cs:2446-2458;
        //        cờ bIsCheck60day = true (idN.TVAN.Biz/Common.cs:93).
        const bool bIsCheck60day = true;
        var soNgay = (int)(DateTime.UtcNow - signedDate.Value).TotalDays;
        if (soNgay > 60 && bIsCheck60day)
            return (false, $"Ngày ký {signedDate:dd/MM/yyyy} cách hiện tại {soNgay} ngày (> 60) — không ký được.");

        // ---- Ghi Invoice_Invoice (zTemp.cs:2551-2559) ----
        inv.SrcStatus = SrcInvoiceStatuses.Approved;          // zTemp.cs:2491 TConst.InvoiceStatus.Approved
        inv.SignedDate = signedDate.Value;
        inv.MccqtMtt = mccqt;                                 // zTemp.cs:2386 — lấy từ TDiep.DLieu.HDon.MCCQT
        inv.ApprDTimeUtc = DateTime.UtcNow;
        inv.ApprBy = userCode;
        inv.InvoiceFilePath = $"upload/{DateTime.UtcNow:yyyy-MM-dd}/{DateTime.UtcNow:yyyyMMdd.HHmmss}.{inv.Id}.KyHoaDon.xml"; // zTemp.cs:2381

        // Ký số CÒN LAN trạng thái xuống dòng chi tiết: `t.InvoiceDtlStatus = f.InvoiceStatus`
        // (zTemp.cs:2564-2568). Bỏ bước này thì lưới chi tiết vẫn "PENDING" trong khi HĐ đã "APPROVED".
        foreach (var d in await db.InvoiceDtls.Where(d => d.InvoiceId == inv.Id).ToListAsync())
        {
            d.InvoiceDtlStatus = SrcInvoiceStatuses.Approved;
            d.LogLuDTimeUtc = DateTime.UtcNow;
            d.LogLuBy = userCode;
        }

        db.Messages.Add(new TranMessage
        {
            InvoiceId = inv.Id, NntId = inv.NntId, Type = MsgType.SendInvoice, Dir = MsgDir.Out, Code = "APPROVED",
            Text = $"Ký số HĐ {inv.FormNo}-{inv.Symbol}-{inv.No}, ngày ký {signedDate:yyyy-MM-dd}, MCCQT {mccqt}"
        });
        await db.SaveChangesAsync();
        return (true, "Duyệt hóa đơn thành công!");            // nguyên văn nguồn Invoice_InvoiceController.cs:3657
    }

    // PHÁT HÀNH, chuỗi LIVE: Invoice_InvoiceController.cs:4008/4013 WA_Invoice_Invoice_Issued
    //   → InvoiceInvoiceController.cs:275 WAS_Invoice_Invoice_Issued_New20200323 (Invoice.cs:11509)
    //   → Invoice.cs:11637 Invoice_Invoice_Issued_New20200323 → :11734 Invoice_Invoice_IssuedX_New20200321
    //   → định nghĩa zTemp.cs:3245 (guard ở zTemp.cs:3285-3394).
    // ⚠ Bản CHẾT: WAS_Invoice_Invoice_Issued (Invoice.cs:11114), _New20191225 (Invoice.cs:11386),
    //   Invoice_Invoice_Issued (Invoice.cs:11237), Invoice_Invoice_Issued_New20191225 (Invoice.cs:14027).
    public async Task<(bool ok, string msg)> IssuedAsync(int invoiceId, string? emailSend, string? userMst, bool flagBg, string? userCode)
    {
        // Guard 1 — HĐ phải TỒN TẠI. Nguồn: Invoice_Invoice_CheckDB(..., Flag.Yes, "") — zTemp.cs:3301-3307.
        // 🔴 LỆCH TÀI LIỆU, CÓ BẰNG CHỨNG: _docs/02_LUONG_HOA_DON_DIEN_TU.md §6 ghi "Điều kiện tiên
        // quyết: InvoiceStatus == APPROVED", nhưng DÒNG ĐANG CHẠY truyền danh sách trạng thái là ""
        // (rỗng = không kiểm), còn `"{0}, {1}" APPROVED, SENTTCT` thì NẰM TRONG COMMENT (zTemp.cs:3305).
        // Port theo DÒNG ĐANG CHẠY ⇒ đích CŨNG KHÔNG chặn theo trạng thái. Đã khai ở báo cáo §4/§5.
        var inv = await db.Invoices.Include(i => i.Nnt).FirstOrDefaultAsync(i => i.Id == invoiceId);
        if (inv == null) return (false, "Không tìm thấy hoá đơn.");

        // Guard 2 — MST khớp quyền, trừ FlagBG = '1'.
        // Nguồn: Invoice_Invoice_Issued_InvalidMST — zTemp.cs:3316-3329.
        var mstHd = inv.Nnt?.Mst ?? "";
        if (!flagBg && !string.Equals(userMst ?? "", mstHd, StringComparison.OrdinalIgnoreCase))
            return (false, $"Người dùng không có quyền trên MST {mstHd} (MST quyền: '{userMst}', FlagBG=0).");

        // Guard "phải có ít nhất 1 dòng chi tiết" (Invoice_Invoice_Issued_InvoiceDtlNotFound) BỊ COMMENT
        // ở nguồn (zTemp.cs:3372-3393) ⇒ đích CŨNG KHÔNG chặn. Bật lên sẽ lệch nguồn.

        // ---- Ghi Invoice_Invoice (zTemp.cs:3482-3487) ----
        inv.SrcStatus = SrcInvoiceStatuses.Issued;            // zTemp.cs:3423 TConst.InvoiceStatus.Issued
        inv.IssuedDTimeUtc = DateTime.UtcNow;
        inv.IssuedBy = userCode;
        if (!string.IsNullOrWhiteSpace(emailSend)) inv.EmailSend = emailSend.Trim();
        // Bắc cầu sang enum Status cũ để 3 màn port trước (bảng tổng hợp, chi tiết) hiểu HĐ đã phát hành.
        inv.Status = InvoiceStatus.Accepted;
        inv.SentAt ??= DateTime.UtcNow;
        if (string.IsNullOrWhiteSpace(inv.TctCode)) inv.TctCode = await GenCodeAsync();

        foreach (var d in await db.InvoiceDtls.Where(d => d.InvoiceId == inv.Id).ToListAsync())
        {
            d.InvoiceDtlStatus = SrcInvoiceStatuses.Issued;   // zTemp.cs:3495-3499
            d.LogLuDTimeUtc = DateTime.UtcNow;
            d.LogLuBy = userCode;
        }

        // Bật cờ trên HOÁ ĐƠN GỐC khi HĐ hiện tại là thay thế / điều chỉnh.
        // Nguồn: zTemp.cs:3571-3600 (FlagReplaced) và zTemp.cs:3603-3632 (FlagAdjusted) — CHỈ chạy khi
        // SourceInvoiceCode khớp VÀ RefNo không rỗng; RefNo của nguồn là InvoiceCode (mã tra cứu).
        if (!string.IsNullOrWhiteSpace(inv.RefNo))
        {
            var goc = await db.Invoices.FirstOrDefaultAsync(x => x.TctCode == inv.RefNo);
            if (goc != null)
            {
                if (string.Equals(inv.SourceInvoiceCode, SourceInvoiceCodes.Replace, StringComparison.OrdinalIgnoreCase))
                    goc.FlagReplaced = "1";
                else if (string.Equals(inv.SourceInvoiceCode, SourceInvoiceCodes.Adj, StringComparison.OrdinalIgnoreCase))
                    goc.FlagAdjusted = "1";
            }
        }

        db.Messages.Add(new TranMessage
        {
            InvoiceId = inv.Id, NntId = inv.NntId, Type = MsgType.SendInvoice, Dir = MsgDir.Out, Code = "ISSUED",
            Text = $"Phát hành HĐ {inv.FormNo}-{inv.Symbol}-{inv.No}, mã tra cứu {inv.TctCode}, email {inv.EmailSend}"
        });
        await db.SaveChangesAsync();
        return (true, $"Phát hành hoá đơn thành công. Mã tra cứu: {inv.TctCode}");
    }

    // ================================================================================================
    // PORT 1:1 — Mst_GuiTongHop/ShowModalLogTruyenNhan.cshtml → bảng Mst_GuiTongHopInfo
    // Màn nguồn là modal CHỈ ĐỌC (mọi input đều class "disabled-fix", border:none —
    // ShowModalLogTruyenNhan.cshtml:63, :72, :81...). Đích giữ đúng tính chất đó: có GET để xem,
    // còn ghi chỉ dùng cho bước "gửi bảng tổng hợp" tạo/cập nhật bản ghi log.
    // ================================================================================================
    public Task<List<GuiTongHopInfo>> GthInfosAsync(string? lkDLieu, string? kDLieu, string? messageStatus, string? ghiChu)
    {
        var q = db.GthInfos.AsQueryable();
        if (!string.IsNullOrWhiteSpace(lkDLieu)) q = q.Where(g => g.LkDLieu == lkDLieu.Trim());
        if (!string.IsNullOrWhiteSpace(kDLieu)) q = q.Where(g => g.KDLieu == kDLieu.Trim());
        if (!string.IsNullOrWhiteSpace(messageStatus)) q = q.Where(g => g.MessageStatus == messageStatus.Trim().ToUpperInvariant());
        // EF.Functions.Like (KHÔNG dùng .Contains — xem chú thích ở CustomerNntsAsync).
        if (!string.IsNullOrWhiteSpace(ghiChu))
        { var p = "%" + ghiChu.Trim() + "%"; q = q.Where(g => EF.Functions.Like(g.Remark ?? "", p)); }
        return q.OrderByDescending(g => g.Id).ToListAsync();
    }

    public async Task<(bool ok, string msg, int id)> GthInfoSaveAsync(GuiTongHopInfo g)
    {
        g.LkDLieu = (g.LkDLieu ?? "").Trim();
        g.KDLieu = (g.KDLieu ?? "").Trim();
        g.BsLThu = string.IsNullOrWhiteSpace(g.BsLThu) ? "0" : g.BsLThu.Trim();

        // Guard 1 — kiểu kỳ + kỳ dữ liệu bắt buộc: đó là 2/4 thành phần khoá nghiệp vụ của bảng tổng hợp
        // (Const.Main.cs:655-657 LKDLieu/KDLieu/BSLThu + OrgID).
        if (g.LkDLieu.Length == 0) return (false, "Thiếu kiểu kỳ dữ liệu (LKDLieu).", 0);
        if (g.KDLieu.Length == 0) return (false, "Thiếu kỳ dữ liệu (KDLieu).", 0);

        // Guard 2 — trùng khoá (LKDLieu, KDLieu, BSLThu) trong cùng tenant thì CẬP NHẬT, không tạo thêm:
        // nguồn khoá bảng theo 4 cột này nên một kỳ chỉ có MỘT bản ghi cho mỗi lần bổ sung.
        var cu = await db.GthInfos.FirstOrDefaultAsync(x => x.LkDLieu == g.LkDLieu && x.KDLieu == g.KDLieu && x.BsLThu == g.BsLThu);
        if (cu != null)
        {
            cu.MessageSentCode = g.MessageSentCode ?? cu.MessageSentCode;
            cu.XmlFilePath = g.XmlFilePath ?? cu.XmlFilePath;
            cu.MessageTctnCode = g.MessageTctnCode ?? cu.MessageTctnCode;
            cu.XmlTctnPath = g.XmlTctnPath ?? cu.XmlTctnPath;
            cu.MessageStatus = g.MessageStatus ?? cu.MessageStatus;
            cu.MessageTctCode = g.MessageTctCode ?? cu.MessageTctCode;
            cu.MessageReplyCode = g.MessageReplyCode ?? cu.MessageReplyCode;
            cu.ReplyXmlPath = g.ReplyXmlPath ?? cu.ReplyXmlPath;
            cu.Remark = g.Remark ?? cu.Remark;
            cu.OrgIdSrc = g.OrgIdSrc ?? cu.OrgIdSrc;
            cu.LogLuDTimeUtc = DateTime.UtcNow;
            cu.LogLuBy = g.LogLuBy;
            await db.SaveChangesAsync();
            return (true, $"Đã cập nhật log truyền nhận kỳ {cu.KDLieu} (bổ sung lần {cu.BsLThu}).", cu.Id);
        }

        g.LogLuDTimeUtc = DateTime.UtcNow;
        db.GthInfos.Add(g);
        await db.SaveChangesAsync();
        return (true, $"Đã tạo log truyền nhận kỳ {g.KDLieu} (bổ sung lần {g.BsLThu}).", g.Id);
    }
}
