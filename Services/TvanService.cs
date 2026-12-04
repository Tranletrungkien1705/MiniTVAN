using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Models;

namespace MiniTVAN.Services;

public record TvanDash(int Nnts, int Registered, int Invoices, int Sent, int Accepted, int Rejected, decimal AcceptedValue, List<Invoice> Recent);

public interface ITvanService
{
    Task<List<Nnt>> NntsAsync(string? q = null);
    Task<Nnt?> GetNntAsync(int id);
    Task<(bool ok, string msg, int id)> CreateNntAsync(Nnt n);
    Task<(bool ok, string msg, Nnt? nnt)> UpdateNntAdminAsync(int id, Nnt input, string? actor = null);
    Task<(bool ok, string msg)> RegisterNntAsync(int id);
    Task<List<NetworkRegistration>> NetworksAsync(string? q = null);
    Task<NetworkRegistration?> GetNetworkAsync(int id);
    Task<(bool ok, string msg, NetworkRegistration? reg)> CreateNetworkAsync(Nnt nntInput, NetworkRegistration regInput, string? actor = null);
    Task<List<Invoice>> InvoicesAsync(InvoiceStatus? status, int? nntId, string? sourceInvoiceCode = null, string? flagCktm = null, string? q = null);
    Task<Invoice?> GetInvoiceAsync(int id);
    Task<(bool ok, string msg, int id)> CreateInvoiceAsync(Invoice inv);
    Task<(bool ok, string msg, Invoice? inv)> CreateInvoiceSsAsync(Invoice inv, List<InvoiceDtl>? details, bool isCktm, string? actor = null);
    Task<(bool ok, string msg, string? tctCode, string status, int id)> ExternalIssueAsync(string sellerMst, string? sellerName, string buyerName, string? buyerMst, string? buyerAddress, decimal amount, decimal vatRate, string? docRef);
    Task<(bool ok, string msg)> TransmitAsync(int invoiceId);
    Task<(bool ok, string msg)> CancelAsync(int invoiceId);
    Task<List<TranMessage>> MessagesAsync(int invoiceId);
    Task<Invoice?> LookupByCodeAsync(string tctCode);
    Task<TvanDash> DashboardAsync();
}

public class TvanService(AppDbContext db) : ITvanService
{
    private static readonly Random _rng = new();

    public Task<List<Nnt>> NntsAsync(string? q = null)
    {
        var query = db.Nnts.AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{q.Trim()}%";
            query = query.Where(n =>
                EF.Functions.Like(n.Mst, pat) ||
                EF.Functions.Like(n.Name, pat) ||
                (n.ShortName != null && EF.Functions.Like(n.ShortName, pat)) ||
                (n.DlCode != null && EF.Functions.Like(n.DlCode, pat)) ||
                (n.ContactName != null && EF.Functions.Like(n.ContactName, pat)));
        }
        return query.OrderBy(n => n.Name).ToListAsync();
    }

    public Task<Nnt?> GetNntAsync(int id) => db.Nnts.FirstOrDefaultAsync(n => n.Id == id);

    public async Task<(bool ok, string msg, int id)> CreateNntAsync(Nnt n)
    {
        if (string.IsNullOrWhiteSpace(n.Name)) return (false, "Cần tên NNT.", 0);
        if (string.IsNullOrWhiteSpace(n.Mst)) return (false, "Cần mã số thuế.", 0);
        n.Mst = n.Mst.Trim();
        n.Name = n.Name.Trim();
        if (string.IsNullOrWhiteSpace(n.FlagActive)) n.FlagActive = "1";
        if (n.QtyLicense <= 0) n.QtyLicense = 1;
        if (await db.Nnts.AnyAsync(x => x.Mst == n.Mst)) return (false, "MST đã tồn tại.", 0);
        db.Nnts.Add(n); await db.SaveChangesAsync();
        return (true, "Đã thêm NNT.", n.Id);
    }

    // Port 1:1 UpdateidnAdmin.cshtml — Mst_NNT (CheckForm + SaveData)
    public async Task<(bool ok, string msg, Nnt? nnt)> UpdateNntAdminAsync(int id, Nnt input, string? actor = null)
    {
        var n = await db.Nnts.FirstOrDefaultAsync(x => x.Id == id);
        if (n == null) return (false, "Không tìm thấy đơn vị thành viên (NNT).", null);

        if (string.IsNullOrWhiteSpace(input.Name)) return (false, "Tên doanh nghiệp không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.PresentBy)) return (false, "Người đại diện không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.NntPosition)) return (false, "Chức vụ không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.Address)) return (false, "Địa chỉ không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.ProvinceCode)) return (false, "Tỉnh/Thành phố không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.DistrictCode)) return (false, "Xã/Phường không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.GovTaxId)) return (false, "Cơ quan thuế quản lý không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.ContactName)) return (false, "Người liên hệ không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.ContactPhone)) return (false, "Điện thoại liên hệ không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.Email)) return (false, "Email liên hệ không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.DlCode)) return (false, "Mã đại lý không được trống!", null);

        if (!string.IsNullOrWhiteSpace(input.RegisterStatus) && !NntRegisterStatuses.All.Contains(input.RegisterStatus.Trim()))
            return (false, "Trạng thái đăng ký không hợp lệ (PENDING/APPROVE/CANCEL).", null);

        n.Name = input.Name.Trim();
        n.ShortName = NullIfBlank(input.ShortName) ?? n.ShortName;
        n.MstParent = NullIfBlank(input.MstParent);
        n.BusinessRegNo = NullIfBlank(input.BusinessRegNo);
        n.PresentBy = input.PresentBy.Trim();
        n.NntPosition = input.NntPosition.Trim();
        n.PresentIdNo = NullIfBlank(input.PresentIdNo);
        n.PresentIdType = NullIfBlank(input.PresentIdType);
        n.Address = input.Address.Trim();
        n.ProvinceCode = input.ProvinceCode.Trim();
        n.DistrictCode = input.DistrictCode.Trim();
        n.GovTaxId = input.GovTaxId.Trim();
        n.NntMobile = NullIfBlank(input.NntMobile);
        n.NntPhone = NullIfBlank(input.NntPhone);
        n.NntFax = NullIfBlank(input.NntFax);
        n.RegisterStatus = NullIfBlank(input.RegisterStatus)?.ToUpperInvariant() ?? n.RegisterStatus;
        n.TctStatus = NullIfBlank(input.TctStatus) ?? n.TctStatus;
        n.Remark = NullIfBlank(input.Remark);
        n.AccNo = NullIfBlank(input.AccNo);
        n.AccHolder = NullIfBlank(input.AccHolder);
        n.BankName = NullIfBlank(input.BankName);
        n.CaNumber = NullIfBlank(input.CaNumber);
        n.CaOrg = NullIfBlank(input.CaOrg);
        n.CaEffDTimeUtcStart = NullIfBlank(input.CaEffDTimeUtcStart);
        n.CaEffDTimeUtcEnd = NullIfBlank(input.CaEffDTimeUtcEnd);
        n.ContactName = input.ContactName.Trim();
        n.ContactPhone = input.ContactPhone.Trim();
        n.Email = input.Email.Trim();
        n.Website = NullIfBlank(input.Website);
        n.BizType = NullIfBlank(input.BizType);
        n.BizFieldCode = NullIfBlank(input.BizFieldCode);
        n.BizSizeCode = NullIfBlank(input.BizSizeCode);
        n.DlCode = input.DlCode.Trim();
        n.PackageCode = NullIfBlank(input.PackageCode) ?? n.PackageCode;
        n.NntType = NullIfBlank(input.NntType) ?? n.NntType;
        if (input.QtyLicense > 0) n.QtyLicense = input.QtyLicense;
        if (!string.IsNullOrWhiteSpace(input.FlagActive)) n.FlagActive = input.FlagActive == "0" ? "0" : "1";
        n.LogLuDTimeUtc = DateTime.UtcNow;
        n.LogLuBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim();

        await db.SaveChangesAsync();
        return (true, "Đã cập nhật đơn vị thành viên (Mst_NNT).", n);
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
            n.RegStatus = RegStatus.Registered;
            n.RegisteredAt = DateTime.UtcNow;
            n.RegisterStatus = NntRegisterStatuses.Approve;
            n.TctStatus = "1";
            db.Messages.Add(new TranMessage { NntId = n.Id, Type = MsgType.RegisterNnt, Dir = MsgDir.In, Code = "202", Text = "TCT chấp nhận đăng ký" });
            await db.SaveChangesAsync();
            return (true, "Đăng ký thành công — NNT đã được cơ quan thuế chấp nhận.");
        }
        n.RegStatus = RegStatus.Rejected;
        n.RegisterStatus = NntRegisterStatuses.Cancel;
        db.Messages.Add(new TranMessage { NntId = n.Id, Type = MsgType.RegisterNnt, Dir = MsgDir.In, Code = "204", Text = "TCT từ chối — MST không hợp lệ (cần 10/13 số)" });
        await db.SaveChangesAsync();
        return (false, "TCT từ chối đăng ký: MST không hợp lệ.");
    }

    // Port 1:1 CreateNetwork.cshtml — RegisterController.CreateNetwork
    public Task<List<NetworkRegistration>> NetworksAsync(string? q = null)
    {
        var query = db.NetworkRegistrations.Include(r => r.Nnt).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{q.Trim()}%";
            query = query.Where(r =>
                EF.Functions.Like(r.Mst, pat) ||
                EF.Functions.Like(r.OrgName, pat) ||
                EF.Functions.Like(r.PaymentCode, pat) ||
                (r.ShortName != null && EF.Functions.Like(r.ShortName, pat)) ||
                (r.DlCode != null && EF.Functions.Like(r.DlCode, pat)));
        }
        return query.OrderByDescending(r => r.Id).ToListAsync();
    }

    public Task<NetworkRegistration?> GetNetworkAsync(int id)
        => db.NetworkRegistrations.Include(r => r.Nnt).FirstOrDefaultAsync(r => r.Id == id);

    public async Task<(bool ok, string msg, NetworkRegistration? reg)> CreateNetworkAsync(Nnt nntInput, NetworkRegistration regInput, string? actor = null)
    {
        // Guard LIVE: RegisterController.cs:1273 -> BaseController.Validate_MST_Client (BaseController.cs:741-796)
        var (mstOk, mstErr) = ValidateMstChecksum(nntInput.Mst);
        if (!mstOk) return (false, mstErr, null);
        var mst = nntInput.Mst!.Trim();
        if (string.IsNullOrWhiteSpace(nntInput.Name)) return (false, "Tên doanh nghiệp không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.Address)) return (false, "Địa chỉ không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.PresentBy)) return (false, "Người đại diện pháp luật không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.Email)) return (false, "Email liên hệ không được trống!", null);
        if (await db.Nnts.AnyAsync(x => x.Mst == mst)) return (false, $"MST {mst} đã tồn tại trên hệ thống.", null);

        var shortName = NullIfBlank(nntInput.ShortName) ?? NullIfBlank(regInput.ShortName) ?? mst;
        var dlCode = NullIfBlank(nntInput.DlCode) ?? NullIfBlank(regInput.DlCode) ?? "idocNet";
        var qtyLic = regInput.QtyLicense > 0 ? regInput.QtyLicense : (nntInput.QtyLicense > 0 ? nntInput.QtyLicense : 1);

        // Tạo OS_Inos_Org (Org trong MiniTVAN)
        var newOrg = new Org
        {
            Name = nntInput.Name.Trim(),
            ShortName = shortName,
            ApiKey = "tvan_" + Guid.NewGuid().ToString("N")
        };
        db.Orgs.Add(newOrg);

        // Tạo Mst_NNT với đủ cột từ CreateNetwork.cshtml (RegisterController.cs:1309-1315)
        var nnt = new Nnt
        {
            Mst = mst,
            Name = nntInput.Name.Trim(),
            ShortName = shortName,
            MstParent = NullIfBlank(nntInput.MstParent) ?? "0100000001",
            BusinessRegNo = NullIfBlank(nntInput.BusinessRegNo),
            PresentBy = nntInput.PresentBy.Trim(),
            NntPosition = NullIfBlank(nntInput.NntPosition),
            PresentIdNo = NullIfBlank(nntInput.PresentIdNo),
            PresentIdType = NullIfBlank(nntInput.PresentIdType),
            Address = nntInput.Address.Trim(),
            ProvinceCode = NullIfBlank(nntInput.ProvinceCode),
            DistrictCode = NullIfBlank(nntInput.DistrictCode),
            GovTaxId = NullIfBlank(nntInput.GovTaxId),
            NntMobile = NullIfBlank(nntInput.NntMobile),
            NntPhone = NullIfBlank(nntInput.NntPhone),
            NntFax = NullIfBlank(nntInput.NntFax),
            BizType = NullIfBlank(nntInput.BizType),
            BizFieldCode = NullIfBlank(nntInput.BizFieldCode),
            BizSizeCode = NullIfBlank(nntInput.BizSizeCode),
            DlCode = dlCode,
            QtyLicense = qtyLic,
            ContactName = NullIfBlank(nntInput.ContactName),
            ContactPhone = NullIfBlank(nntInput.ContactPhone),
            Email = nntInput.Email.Trim(),
            Website = NullIfBlank(nntInput.Website),
            AccNo = NullIfBlank(nntInput.AccNo),
            AccHolder = NullIfBlank(nntInput.AccHolder),
            BankName = NullIfBlank(nntInput.BankName),
            CaNumber = NullIfBlank(nntInput.CaNumber),
            CaOrg = NullIfBlank(nntInput.CaOrg),
            CaEffDTimeUtcStart = NullIfBlank(nntInput.CaEffDTimeUtcStart),
            CaEffDTimeUtcEnd = NullIfBlank(nntInput.CaEffDTimeUtcEnd),
            NntType = NullIfBlank(nntInput.NntType) ?? "DN",
            PackageCode = NullIfBlank(regInput.PackageIds) ?? NullIfBlank(nntInput.PackageCode),
            TctStatus = "1",
            RegisterStatus = NntRegisterStatuses.Pending,
            FlagActive = "1",
            RegStatus = RegStatus.Pending,
            LogLuDTimeUtc = DateTime.UtcNow,
            LogLuBy = string.IsNullOrWhiteSpace(actor) ? "register" : actor.Trim()
        };
        db.Nnts.Add(nnt);
        await db.SaveChangesAsync();

        var totalAmt = regInput.TotalAmount < 0 ? 0m : regInput.TotalAmount;
        var discountAmt = regInput.DiscountAmount < 0 ? 0m : regInput.DiscountAmount;
        var actualAmt = regInput.TotalAmountActual > 0 ? regInput.TotalAmountActual : Math.Max(0m, totalAmt - discountAmt);
        var payCode = string.IsNullOrWhiteSpace(regInput.PaymentCode)
            ? $"ORD{DateTime.UtcNow:yyyyMMddHHmmss}{_rng.Next(100, 999)}"
            : regInput.PaymentCode.Trim();

        var reg = new NetworkRegistration
        {
            NntId = nnt.Id,
            CreatedOrgId = newOrg.Id,
            Mst = nnt.Mst,
            OrgName = nnt.Name,
            ShortName = shortName,
            DlCode = dlCode,
            SolutionCode = "HDDT",
            PackageIds = NullIfBlank(regInput.PackageIds) ?? "TVAN_STD",
            QtyLicense = qtyLic,
            DiscountCode = NullIfBlank(regInput.DiscountCode),
            DiscountAmount = discountAmt,
            TotalAmount = totalAmt,
            TotalAmountActual = actualAmt,
            PaymentCode = payCode,
            OrderStatus = string.IsNullOrWhiteSpace(regInput.OrderStatus) ? "PENDING" : regInput.OrderStatus.Trim().ToUpperInvariant(),
            Remark = NullIfBlank(regInput.Remark) ?? $"Đăng ký mạng lưới HĐĐT — MST {nnt.Mst}"
        };
        db.NetworkRegistrations.Add(reg);
        db.Messages.Add(new TranMessage
        {
            NntId = nnt.Id,
            Type = MsgType.RegisterNnt,
            Dir = MsgDir.Out,
            Code = "100",
            Text = $"CreateNetwork MST {nnt.Mst} — Mã đơn hàng {payCode}, Solution HDDT"
        });
        await db.SaveChangesAsync();
        reg.Nnt = nnt;
        return (true, $"Đã đăng ký mạng lưới thành công. Mã thanh toán: {payCode}", reg);
    }

    public Task<List<Invoice>> InvoicesAsync(InvoiceStatus? status, int? nntId, string? sourceInvoiceCode = null, string? flagCktm = null, string? q = null)
    {
        var query = db.Invoices.Include(i => i.Nnt).Include(i => i.Details).AsQueryable();
        if (status.HasValue) query = query.Where(i => i.Status == status.Value);
        if (nntId.HasValue) query = query.Where(i => i.NntId == nntId.Value);
        if (!string.IsNullOrWhiteSpace(sourceInvoiceCode))
        {
            var src = sourceInvoiceCode.Trim().ToUpperInvariant();
            query = query.Where(i => i.SourceInvoiceCode == src);
        }
        if (!string.IsNullOrWhiteSpace(flagCktm))
        {
            var fc = flagCktm.Trim();
            query = query.Where(i => i.FlagCktm == fc);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{q.Trim()}%";
            query = query.Where(i =>
                EF.Functions.Like(i.No, pat) ||
                EF.Functions.Like(i.Symbol, pat) ||
                EF.Functions.Like(i.BuyerName, pat) ||
                (i.InvoiceCode != null && EF.Functions.Like(i.InvoiceCode, pat)) ||
                (i.RefNo != null && EF.Functions.Like(i.RefNo, pat)) ||
                (i.DeclareNo != null && EF.Functions.Like(i.DeclareNo, pat)));
        }
        return query.OrderByDescending(i => i.Id).ToListAsync();
    }

    public Task<Invoice?> GetInvoiceAsync(int id)
        => db.Invoices.Include(i => i.Nnt).Include(i => i.Details.OrderBy(d => d.Idx)).FirstOrDefaultAsync(i => i.Id == id);

    public async Task<(bool ok, string msg, int id)> CreateInvoiceAsync(Invoice inv)
    {
        var nnt = await db.Nnts.FirstOrDefaultAsync(n => n.Id == inv.NntId);
        if (nnt == null) return (false, "Chọn người bán (NNT).", 0);
        if (inv.Amount <= 0) return (false, "Tiền hàng phải > 0.", 0);
        if (inv.VatRate < 0) return (false, "Thuế suất VAT không được âm.", 0);
        if (string.IsNullOrWhiteSpace(inv.No)) inv.No = (await db.Invoices.CountAsync(i => i.NntId == inv.NntId) + 1).ToString("D8");
        if (string.IsNullOrWhiteSpace(inv.Symbol)) inv.Symbol = "1C" + DateTime.Today.ToString("yy") + "TAA";
        if (string.IsNullOrWhiteSpace(inv.InvoiceCode)) inv.InvoiceCode = $"INV{DateTime.UtcNow:yyyyMMddHHmmss}{_rng.Next(100, 999)}";
        if (string.IsNullOrWhiteSpace(inv.SourceInvoiceCode)) inv.SourceInvoiceCode = SourceInvoiceCodes.Root;
        if (string.IsNullOrWhiteSpace(inv.InvoiceAdjType)) inv.InvoiceAdjType = InvoiceAdjTypes.Normal;
        if (string.IsNullOrWhiteSpace(inv.FlagCktm)) inv.FlagCktm = "0";
        if (string.IsNullOrWhiteSpace(inv.PaymentMethodCode)) inv.PaymentMethodCode = "TMCK";
        if (string.IsNullOrWhiteSpace(inv.CurrencyCode)) inv.CurrencyCode = "VND";
        if (inv.CurrencyCode.Equals("VND", StringComparison.OrdinalIgnoreCase)) inv.CurrencyRate = 1m;
        inv.Status = InvoiceStatus.Draft;
        db.Invoices.Add(inv); await db.SaveChangesAsync();
        return (true, "Đã tạo hóa đơn nháp.", inv.Id);
    }

    // Port 1:1 Create_HD_SS.cshtml (FlagCKTM="0") & CreateCKTM_HD_SS.cshtml (FlagCKTM="1")
    public async Task<(bool ok, string msg, Invoice? inv)> CreateInvoiceSsAsync(Invoice inv, List<InvoiceDtl>? details, bool isCktm, string? actor = null)
    {
        var nnt = await db.Nnts.FirstOrDefaultAsync(n => n.Id == inv.NntId);
        if (nnt == null) return (false, "Chọn người bán (NNT).", null);

        if (string.IsNullOrWhiteSpace(inv.InvoiceType)) return (false, "Loại hóa đơn chưa được chọn.", null);
        if (string.IsNullOrWhiteSpace(inv.TInvoiceCode)) return (false, "Mẫu hóa đơn không được trống.", null);
        if (inv.IssuedDate == default) return (false, "Ngày hóa đơn không được trống.", null);

        inv.FlagCktm = isCktm ? "1" : "0";
        if (isCktm)
        {
            // Guard từ invoice_CKTM.js:411-427
            if (string.IsNullOrWhiteSpace(inv.DeclareNo)) return (false, "Số bảng kê không được trống.", null);
            if (string.IsNullOrWhiteSpace(inv.DeclareDate)) return (false, "Ngày bảng kê không được trống.", null);
        }

        // Guard từ invoice.js:395-402 & invoice_CKTM.js:432-439
        if (!string.IsNullOrWhiteSpace(inv.BuyerMst) && string.IsNullOrWhiteSpace(inv.BuyerName))
            return (false, "Tên người mua không được bỏ trống khi có MST người mua.", null);

        if (string.IsNullOrWhiteSpace(inv.PaymentMethodCode)) return (false, "Hình thức thanh toán không được trống.", null);
        if (string.IsNullOrWhiteSpace(inv.CurrencyCode)) return (false, "Loại tiền chưa được chọn.", null);
        inv.CurrencyCode = inv.CurrencyCode.Trim().ToUpperInvariant();
        if (inv.CurrencyCode == "VND") inv.CurrencyRate = 1m;
        else if (inv.CurrencyRate <= 0) return (false, "Tỷ giá phải > 0.", null);

        var src = string.IsNullOrWhiteSpace(inv.SourceInvoiceCode) ? SourceInvoiceCodes.Adjust : inv.SourceInvoiceCode.Trim().ToUpperInvariant();
        if (src != SourceInvoiceCodes.Adjust && src != SourceInvoiceCodes.Replace)
            return (false, "Loại hóa đơn sai sót phải là INVOICEADJ (Điều chỉnh) hoặc INVOICEREPLACE (Thay thế).", null);
        inv.SourceInvoiceCode = src;

        if (src == SourceInvoiceCodes.Adjust)
        {
            if (string.IsNullOrWhiteSpace(inv.InvoiceAdjType))
                return (false, "Loại điều chỉnh chưa được chọn.", null);
            inv.InvoiceAdjType = inv.InvoiceAdjType.Trim().ToUpperInvariant();
        }
        else
        {
            inv.InvoiceAdjType = InvoiceAdjTypes.Normal;
        }

        // Guard LIVE từ zTemp.cs:35088-35178 (WAS_Invoice_Invoice_Save_Adj_New20250528): kiểm GovID & GovIDType
        if (!string.IsNullOrWhiteSpace(inv.GovId))
        {
            var govId = inv.GovId.Trim();
            var govIdType = (inv.GovIdType ?? "").Trim().ToUpperInvariant();
            if (!Regex.IsMatch(govId, @"^[a-zA-Z0-9]+$"))
                return (false, "Invoice_Invoice_SaveX_Input_InvalidGovIDCharacter: Số giấy tờ chỉ được chứa chữ và số.", null);
            if (govIdType == "CCCD")
            {
                if (govId.Length > 12) return (false, "Invoice_Invoice_SaveX_Input_InvalidGovIDLength: CCCD tối đa 12 ký tự.", null);
            }
            else if (govIdType == "HOCHIEU")
            {
                if (govId.Length > 20) return (false, "Invoice_Invoice_SaveX_Input_InvalidGovIDLength: Hộ chiếu tối đa 20 ký tự.", null);
            }
            else if (govIdType == "MADONVI")
            {
                if (govId.Length > 7) return (false, "Invoice_Invoice_SaveX_Input_InvalidGovIDLength: Mã đơn vị tối đa 7 ký tự.", null);
            }
            else
            {
                return (false, "Invoice_Invoice_SaveX_Input_InvalidGovIDType: Loại giấy tờ phải là CCCD, HOCHIEU hoặc MADONVI.", null);
            }
            inv.GovId = govId;
            inv.GovIdType = govIdType;
        }

        // Guard & side-effect LIVE trên hóa đơn gốc (RefNo): zTemp.cs:34635-34641 (Adj) & zTemp.cs:39181-39251 (Replace)
        Invoice? rootInv = null;
        if (!string.IsNullOrWhiteSpace(inv.RefNo))
        {
            var refNo = inv.RefNo.Trim();
            rootInv = await db.Invoices.FirstOrDefaultAsync(x => x.InvoiceCode == refNo || x.TctCode == refNo);
            if (rootInv == null)
                return (false, $"Không tìm thấy hóa đơn gốc có mã tra cứu (RefNo): {refNo}.", null);
            if (src == SourceInvoiceCodes.Adjust && rootInv.Status != InvoiceStatus.Accepted)
                return (false, "Chỉ được lập hóa đơn điều chỉnh cho hóa đơn gốc đã phát hành (Accepted/ISSUED).", null);
            if (string.IsNullOrWhiteSpace(inv.InvoiceNoRoot))
                inv.InvoiceNoRoot = rootInv.No;
        }

        if (inv.VatRate < 0) return (false, "Thuế suất VAT không được âm.", null);

        // Xử lý danh sách dòng chi tiết (Invoice_InvoiceDtl) nếu có
        var cleanDetails = new List<InvoiceDtl>();
        if (details != null && details.Count > 0)
        {
            int idx = 0, stt = 0;
            decimal sumGoods = 0, sumDiscount = 0, sumFees = 0, sumTax = 0;
            decimal vKkknt = 0, vKct = 0, v0 = 0, v5 = 0, t5 = 0, v8 = 0, t8 = 0, v10 = 0, t10 = 0;

            foreach (var d in details)
            {
                var dtlType = string.IsNullOrWhiteSpace(d.InvoiceDtlType)
                    ? (isCktm ? InvoiceDtlTypes.Discount : InvoiceDtlTypes.Goods)
                    : d.InvoiceDtlType.Trim().ToUpperInvariant();
                if (!InvoiceDtlTypes.All.Contains(dtlType))
                    return (false, $"Loại dòng chi tiết không hợp lệ: {dtlType}.", null);

                if (src != SourceInvoiceCodes.Adjust && dtlType == InvoiceDtlTypes.Goods && string.IsNullOrWhiteSpace(d.VatRateCode))
                    return (false, "Thuế suất chưa được chọn cho dòng hàng hóa.", null);

                idx++;
                int lineStt = dtlType == InvoiceDtlTypes.Notes ? 0 : ++stt;
                var valInv = d.ValInvoice != 0 ? d.ValInvoice : Math.Round(d.Qty * d.UnitPrice - d.ValDiscount, 2);
                var vatCode = string.IsNullOrWhiteSpace(d.VatRateCode) ? "VAT10" : d.VatRateCode.Trim().ToUpperInvariant();
                var vatRate = d.VatRate >= 0 ? d.VatRate : 0m;
                // FEES không tính thuế GTGT (invoice.js:2820-2825)
                var valTax = dtlType == InvoiceDtlTypes.Fees || dtlType == InvoiceDtlTypes.Notes
                    ? 0m
                    : (d.ValTax != 0 ? d.ValTax : Math.Round(valInv * vatRate / 100m, 2));

                if (dtlType == InvoiceDtlTypes.Fees) sumFees += valInv;
                else if (dtlType == InvoiceDtlTypes.Discount) { sumDiscount += Math.Abs(valInv); sumTax -= Math.Abs(valTax); }
                else if (dtlType != InvoiceDtlTypes.Notes)
                {
                    sumGoods += valInv;
                    sumTax += valTax;
                    switch (vatCode)
                    {
                        case "KKKNT": vKkknt += valInv; break;
                        case "VATNULL": vKct += valInv; break;
                        case "VAT0": v0 += valInv; break;
                        case "VAT5": v5 += valInv; t5 += valTax; break;
                        case "VAT8": v8 += valInv; t8 += valTax; break;
                        case "VAT10": v10 += valInv; t10 += valTax; break;
                    }
                }

                cleanDetails.Add(new InvoiceDtl
                {
                    Idx = idx,
                    Stt = lineStt,
                    InvoiceDtlType = dtlType,
                    SpecCode = NullIfBlank(d.SpecCode),
                    SpecName = (d.SpecName ?? "").Trim(),
                    UnitCode = NullIfBlank(d.UnitCode),
                    UnitName = NullIfBlank(d.UnitName),
                    Qty = d.Qty,
                    UnitPrice = d.UnitPrice,
                    DiscountRate = d.DiscountRate,
                    ValDiscount = d.ValDiscount,
                    ValInvoice = valInv,
                    VatRateCode = vatCode,
                    VatRate = vatRate,
                    VatDesc = NullIfBlank(d.VatDesc) ?? $"{vatRate:0.##}%",
                    ValTax = valTax,
                    Remark = NullIfBlank(d.Remark)
                });
            }

            if (inv.Amount == 0) inv.Amount = sumGoods > 0 ? sumGoods : sumDiscount;
            if (inv.TotalValFees == 0) inv.TotalValFees = sumFees;
            if (inv.TotalValDiscount == 0) inv.TotalValDiscount = sumDiscount;
            inv.TotalValVatOverride = Math.Max(0m, sumTax);
            inv.ValGoodsNotDeclareTax = vKkknt;
            inv.ValGoodsNotTaxable = vKct;
            inv.ValGoodsNotChargeTax = v0;
            inv.ValGoodsVat5 = v5; inv.ValVat5 = t5;
            inv.ValGoodsVat8 = v8; inv.ValVat8 = t8;
            inv.ValGoodsVat10 = v10; inv.ValVat10 = t10;
        }
        else
        {
            if (inv.Amount <= 0 && inv.InvoiceAdjType != InvoiceAdjTypes.Info)
                return (false, "Tiền hàng phải > 0 (hoặc chọn loại điều chỉnh thông tin ADJ_INFO).", null);
        }

        if (string.IsNullOrWhiteSpace(inv.No))
            inv.No = (await db.Invoices.CountAsync(i => i.NntId == inv.NntId) + 1).ToString("D8");
        if (string.IsNullOrWhiteSpace(inv.Symbol))
            inv.Symbol = "1C" + DateTime.Today.ToString("yy") + "TAA";
        if (string.IsNullOrWhiteSpace(inv.FormNo))
            inv.FormNo = "1";
        if (string.IsNullOrWhiteSpace(inv.InvoiceCode))
            inv.InvoiceCode = $"SS{DateTime.UtcNow:yyyyMMddHHmmss}{_rng.Next(100, 999)}";

        inv.Status = InvoiceStatus.Draft;
        inv.LogLuDTimeUtc = DateTime.UtcNow;
        inv.LogLuBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim();
        inv.Details = cleanDetails;

        db.Invoices.Add(inv);
        await db.SaveChangesAsync();

        // Side-effect LIVE (zTemp.cs:39190-39251): hóa đơn Thay thế (INVOICEREPLACE) hủy trạng thái hóa đơn gốc + ghi nhật ký
        if (rootInv != null && src == SourceInvoiceCodes.Replace && rootInv.Status != InvoiceStatus.Cancelled)
        {
            rootInv.Status = InvoiceStatus.Cancelled;
            rootInv.DeleteReason = string.IsNullOrWhiteSpace(inv.DeleteReason)
                ? $"Bị thay thế bởi HĐ {inv.Symbol}-{inv.No} ({inv.InvoiceCode})"
                : inv.DeleteReason;
            db.Messages.Add(new TranMessage
            {
                InvoiceId = rootInv.Id,
                NntId = rootInv.NntId,
                Type = MsgType.CancelInvoice,
                Dir = MsgDir.Out,
                Code = "300",
                Text = $"Hóa đơn số {rootInv.No}, mẫu số {rootInv.FormNo ?? "1"}, ký hiệu {rootInv.Symbol} vừa được Thay thế bởi hóa đơn số {inv.No}, mẫu số {inv.FormNo}, ký hiệu {inv.Symbol}"
            });
            await db.SaveChangesAsync();
        }
        else if (rootInv != null && src == SourceInvoiceCodes.Adjust)
        {
            db.Messages.Add(new TranMessage
            {
                InvoiceId = rootInv.Id,
                NntId = rootInv.NntId,
                Type = MsgType.SendInvoice,
                Dir = MsgDir.Out,
                Code = "300",
                Text = $"Hóa đơn số {rootInv.No}, ký hiệu {rootInv.Symbol} được Điều chỉnh ({inv.InvoiceAdjType}) bởi hóa đơn {inv.Symbol}-{inv.No}"
            });
            await db.SaveChangesAsync();
        }

        inv.Nnt = nnt;
        return (true, isCktm ? "Đã tạo hóa đơn chiết khấu thương mại (sai sót)." : "Đã tạo hóa đơn điều chỉnh / thay thế.", inv);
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

    // Port 1:1 BaseController.Validate_MST_Client (BaseController.cs:741-796) + Utils.MathMod (Utils.cs:1580-1583)
    public static (bool ok, string msg) ValidateMstChecksum(string? mst)
    {
        if (string.IsNullOrWhiteSpace(mst)) return (false, "Mã số thuế trống!");
        var s = mst.Trim();
        if (s.Length < 10) return (false, "Mã số thuế không hợp lệ!");
        var sub = s[..10];
        if (!sub.All(char.IsDigit)) return (false, "Mã số thuế không hợp lệ!");
        int[] w = { 31, 29, 23, 19, 17, 13, 7, 5, 3 };
        int sum = 0;
        for (int i = 0; i < 9; i++) sum += (sub[i] - '0') * w[i];
        int a = 10 - sum;
        int mod = (Math.Abs(a * 11) + a) % 11;
        if (mod != (sub[9] - '0')) return (false, "Mã số thuế không hợp lệ!");
        return (true, "");
    }

    private static string? NullIfBlank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
