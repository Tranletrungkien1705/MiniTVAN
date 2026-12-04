using System.Globalization;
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
    Task<Invoice?> GetInvoiceByCodeAsync(string invoiceCode);
    Task<(bool ok, string msg, int id)> CreateInvoiceAsync(Invoice inv);
    Task<(bool ok, string msg, Invoice? inv)> CreateInvoiceSsAsync(Invoice inv, List<InvoiceDtl>? details, bool isCktm, string? actor = null);
    Task<(bool ok, string msg, Invoice? inv)> CreateInvoiceCktmAsync(Invoice inv, List<InvoiceDtl>? details, string? actor = null);
    Task<(bool ok, string msg, Invoice? inv)> UpdateInvoiceCktmAsync(int id, Invoice input, List<InvoiceDtl>? details, string? actor = null);
    Task<(bool ok, string msg, Invoice? inv)> SignInvoiceAsync(int id, DateTime? signedDate, string? serialNumberCa, string? actor = null);
    Task<(bool ok, string msg, Invoice? inv)> CopyAndCreateInvoiceAsync(int sourceId, Invoice? overrides, List<InvoiceDtl>? overrideDetails, bool isCktm, string? actor = null);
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
    private static readonly Regex _emailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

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

    // Port 1:1 UpdateidnAdmin.cshtml — Mst_NNT + Biz LIVE WAS_Mst_NNT_Update_New20250527 (Master.cs:26055-26135)
    public async Task<(bool ok, string msg, Nnt? nnt)> UpdateNntAdminAsync(int id, Nnt input, string? actor = null)
    {
        var n = await db.Nnts.FirstOrDefaultAsync(x => x.Id == id);
        if (n == null) return (false, "Không tìm thấy đơn vị thành viên (NNT).", null);

        if (string.IsNullOrWhiteSpace(input.Name)) return (false, "Mst_NNT_Update_InvalidNNTFullName: Tên doanh nghiệp không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.Address)) return (false, "Mst_NNT_Update_InvalidNNTAddress: Địa chỉ không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.PresentBy)) return (false, "Mst_NNT_Update_InvalidPresentBy: Người đại diện không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.NntPosition)) return (false, "Mst_NNT_Update_InvalidNNTPosition: Chức vụ không được trống!", null);

        // 3 guard LIVE từ WAS_Mst_NNT_Update_New20250527 (Master.cs:26100-26135)
        if (input.DateOfBirth.HasValue && input.DateOfBirth.Value > DateTime.Now)
            return (false, "Mst_NNT_Update_InvalidDateOfBirth: Ngày sinh không được lớn hơn ngày hiện tại!", null);
        var gender = (input.Gender ?? "").Trim();
        if (string.IsNullOrEmpty(gender))
            return (false, "Mst_NNT_Update_GenderIsEmpty: Giới tính không được trống!", null);
        if (gender != "0" && gender != "1")
            return (false, "Mst_NNT_Update_InvalidGender: Giới tính phải là 0 (Nữ) hoặc 1 (Nam)!", null);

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
        n.DateOfBirth = input.DateOfBirth;
        n.Gender = gender;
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

    // Port 1:1 CreateNetwork.cshtml — RegisterController.CreateNetwork (đủ 12 guard Step 2 + PackageIds + DLCode)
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
        // Guard Step 1 (CreateNetwork.cshtml:1374-1390): bắt buộc PackageIds & DLCode (không tự default khi client truyền rỗng)
        var packageIds = NullIfBlank(regInput.PackageIds);
        if (string.IsNullOrWhiteSpace(packageIds))
            return (false, "Vui lòng chọn ít nhất 1 gói dịch vụ (PackageIds không được trống)!", null);
        var dlCode = NullIfBlank(nntInput.DlCode) ?? NullIfBlank(regInput.DlCode);
        if (string.IsNullOrWhiteSpace(dlCode))
            return (false, "Mã đại lý (DLCode) không được trống!", null);

        // Guard Step 2 (CreateNetwork.cshtml:1395-1447): đủ 12 trường bắt buộc + checksum MST + regex email
        var (mstOk, mstErr) = ValidateMstChecksum(nntInput.Mst);
        if (!mstOk) return (false, mstErr, null);
        var mst = nntInput.Mst!.Trim();
        if (string.IsNullOrWhiteSpace(nntInput.Name)) return (false, "Tên doanh nghiệp (NNTFullName) không được trống!", null);
        var shortName = NullIfBlank(nntInput.ShortName) ?? NullIfBlank(regInput.ShortName);
        if (string.IsNullOrWhiteSpace(shortName)) return (false, "Tên viết tắt (ShortName) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.PresentBy)) return (false, "Người đại diện pháp luật (PresentBy) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.NntPosition)) return (false, "Chức vụ (NNTPosition) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.Address)) return (false, "Địa chỉ (NNTAddress) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.ProvinceCode)) return (false, "Tỉnh/Thành phố (ProvinceCode) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.DistrictCode)) return (false, "Xã/Phường/Quận (DistrictCode) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.GovTaxId)) return (false, "Cơ quan thuế quản lý (GovTaxID) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.ContactName)) return (false, "Người liên hệ (ContactName) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.ContactPhone)) return (false, "Điện thoại liên hệ (ContactPhone) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.Email)) return (false, "Email liên hệ (ContactEmail) không được trống!", null);
        if (!_emailRegex.IsMatch(nntInput.Email.Trim())) return (false, "Email liên hệ không đúng định dạng!", null);

        if (await db.Nnts.AnyAsync(x => x.Mst == mst)) return (false, $"MST {mst} đã tồn tại trên hệ thống.", null);

        var qtyLic = regInput.QtyLicense > 0 ? regInput.QtyLicense : (nntInput.QtyLicense > 0 ? nntInput.QtyLicense : 1);

        var newOrg = new Org
        {
            Name = nntInput.Name.Trim(),
            ShortName = shortName,
            ApiKey = "tvan_" + Guid.NewGuid().ToString("N")
        };
        db.Orgs.Add(newOrg);

        var nnt = new Nnt
        {
            Mst = mst,
            Name = nntInput.Name.Trim(),
            ShortName = shortName,
            MstParent = NullIfBlank(nntInput.MstParent) ?? "0100000001",
            BusinessRegNo = NullIfBlank(nntInput.BusinessRegNo),
            PresentBy = nntInput.PresentBy.Trim(),
            NntPosition = nntInput.NntPosition.Trim(),
            PresentIdNo = NullIfBlank(nntInput.PresentIdNo),
            PresentIdType = NullIfBlank(nntInput.PresentIdType),
            DateOfBirth = nntInput.DateOfBirth,
            Gender = NullIfBlank(nntInput.Gender),
            Address = nntInput.Address.Trim(),
            ProvinceCode = nntInput.ProvinceCode.Trim(),
            DistrictCode = nntInput.DistrictCode.Trim(),
            GovTaxId = nntInput.GovTaxId.Trim(),
            NntMobile = NullIfBlank(nntInput.NntMobile),
            NntPhone = NullIfBlank(nntInput.NntPhone),
            NntFax = NullIfBlank(nntInput.NntFax),
            BizType = NullIfBlank(nntInput.BizType),
            BizFieldCode = NullIfBlank(nntInput.BizFieldCode),
            BizSizeCode = NullIfBlank(nntInput.BizSizeCode),
            DlCode = dlCode,
            QtyLicense = qtyLic,
            ContactName = nntInput.ContactName.Trim(),
            ContactPhone = nntInput.ContactPhone.Trim(),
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
            PackageCode = packageIds,
            TctStatus = "1",
            RegisterStatus = NntRegisterStatuses.Pending,
            FlagActive = "1",
            RegStatus = RegStatus.Pending,
            LogLuDTimeUtc = DateTime.UtcNow,
            LogLuBy = string.IsNullOrWhiteSpace(actor) ? "register" : actor.Trim()
        };
        db.Nnts.Add(nnt);
        await db.SaveChangesAsync();

        // Luôn tính TotalAmountActual trên server (không tin client TotalAmountActual)
        var totalAmt = regInput.TotalAmount < 0 ? 0m : regInput.TotalAmount;
        var discountAmt = regInput.DiscountAmount < 0 ? 0m : regInput.DiscountAmount;
        var actualAmt = Math.Max(0m, totalAmt - discountAmt);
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
            PackageIds = packageIds,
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

    public Task<Invoice?> GetInvoiceByCodeAsync(string invoiceCode)
    {
        var code = (invoiceCode ?? "").Trim();
        return db.Invoices.Include(i => i.Nnt).Include(i => i.Details.OrderBy(d => d.Idx))
            .FirstOrDefaultAsync(i => i.InvoiceCode == code);
    }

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
        var src = string.IsNullOrWhiteSpace(inv.SourceInvoiceCode) ? SourceInvoiceCodes.Adjust : inv.SourceInvoiceCode.Trim().ToUpperInvariant();
        if (src != SourceInvoiceCodes.Adjust && src != SourceInvoiceCodes.Replace)
            return (false, "Loại hóa đơn sai sót phải là INVOICEADJ (Điều chỉnh) hoặc INVOICEREPLACE (Thay thế).", null);
        inv.SourceInvoiceCode = src;
        return await CreateFullInvoiceCoreAsync(inv, details, isCktm, prefix: isCktm ? "SSCKTM" : "SS", actor);
    }

    // Port 1:1 CreateCKTM.cshtml — Invoice_Invoice (FlagCKTM="1", hỗ trợ INVOICEROOT / INVOICEADJ / INVOICEREPLACE)
    public async Task<(bool ok, string msg, Invoice? inv)> CreateInvoiceCktmAsync(Invoice inv, List<InvoiceDtl>? details, string? actor = null)
    {
        var src = string.IsNullOrWhiteSpace(inv.SourceInvoiceCode) ? SourceInvoiceCodes.Root : inv.SourceInvoiceCode.Trim().ToUpperInvariant();
        if (!SourceInvoiceCodes.All.Contains(src))
            return (false, "SourceInvoiceCode phải là INVOICEROOT, INVOICEADJ hoặc INVOICEREPLACE.", null);
        inv.SourceInvoiceCode = src;
        return await CreateFullInvoiceCoreAsync(inv, details, isCktm: true, prefix: "CKTM", actor);
    }

    // Port 1:1 UpdateCKTM.cshtml — Invoice_Invoice (chỉ cho cập nhật khi Status == Draft/PENDING, khóa trường định danh)
    public async Task<(bool ok, string msg, Invoice? inv)> UpdateInvoiceCktmAsync(int id, Invoice input, List<InvoiceDtl>? details, string? actor = null)
    {
        var existing = await db.Invoices.Include(i => i.Nnt).Include(i => i.Details).FirstOrDefaultAsync(i => i.Id == id);
        if (existing == null) return (false, "Không tìm thấy hóa đơn cần cập nhật.", null);
        if (existing.FlagCktm != "1")
            return (false, "Hóa đơn không phải hóa đơn chiết khấu thương mại (FlagCKTM != 1).", null);

        // Guard LIVE zTemp.cs:30741-30796: chỉ cho phép sửa hóa đơn ở trạng thái PENDING (Draft)
        if (existing.Status != InvoiceStatus.Draft)
            return (false, "Invoice_Invoice_SaveX_StatusNotMatched: Chỉ được cập nhật hóa đơn ở trạng thái Nháp (PENDING/Draft).", null);

        // Giữ nguyên các trường định danh bị khóa (disabled-fix trên UpdateCKTM.cshtml)
        input.NntId = existing.NntId;
        input.InvoiceCode = existing.InvoiceCode;
        input.InvoiceType = string.IsNullOrWhiteSpace(existing.InvoiceType) ? input.InvoiceType : existing.InvoiceType;
        input.TInvoiceCode = string.IsNullOrWhiteSpace(existing.TInvoiceCode) ? input.TInvoiceCode : existing.TInvoiceCode;
        input.FormNo = string.IsNullOrWhiteSpace(existing.FormNo) ? input.FormNo : existing.FormNo;
        input.Symbol = string.IsNullOrWhiteSpace(existing.Symbol) ? input.Symbol : existing.Symbol;
        input.SourceInvoiceCode = existing.SourceInvoiceCode;
        input.FlagCktm = "1";
        if (existing.SourceInvoiceCode == SourceInvoiceCodes.Adjust && string.IsNullOrWhiteSpace(input.InvoiceAdjType))
            input.InvoiceAdjType = existing.InvoiceAdjType;
        if (string.IsNullOrWhiteSpace(input.RefNo))
            input.RefNo = existing.RefNo;

        var (valid, err) = ValidateHeaderCommon(input, isCktm: true);
        if (!valid) return (false, err, null);

        var (tt78Ok, tt78Err) = CheckInvoice78(input, existing.Nnt);
        if (!tt78Ok) return (false, tt78Err, null);

        var (dtlOk, dtlErr, cleanDetails) = ApplyDetailsAndTotals(input, details, isCktm: true);
        if (!dtlOk) return (false, dtlErr, null);

        // Cập nhật toàn bộ cột nghiệp vụ được phép sửa trên UpdateCKTM.cshtml
        existing.IssuedDate = input.IssuedDate;
        existing.InvoiceTGroupCode = NullIfBlank(input.InvoiceTGroupCode) ?? existing.InvoiceTGroupCode;
        existing.InvoiceType2 = NullIfBlank(input.InvoiceType2) ?? existing.InvoiceType2;
        existing.FlagGiamTru20 = input.FlagGiamTru20;
        existing.TotalGiamTru20 = input.TotalGiamTru20;
        existing.FlagConfirm = string.IsNullOrWhiteSpace(input.FlagConfirm) ? existing.FlagConfirm : input.FlagConfirm.Trim();
        existing.DeclareNo = input.DeclareNo!.Trim();
        existing.DeclareDate = input.DeclareDate!.Trim();
        existing.DeleteReason = NullIfBlank(input.DeleteReason);
        existing.CustomerNntCode = NullIfBlank(input.CustomerNntCode);
        existing.BuyerName = (input.BuyerName ?? "").Trim();
        existing.CustomerNntBuyerName = NullIfBlank(input.CustomerNntBuyerName);
        existing.BuyerMst = NullIfBlank(input.BuyerMst);
        existing.BuyerAddress = NullIfBlank(input.BuyerAddress);
        existing.GovIdType = NullIfBlank(input.GovIdType);
        existing.GovId = NullIfBlank(input.GovId);
        existing.CustomerNntEmail = NullIfBlank(input.CustomerNntEmail);
        existing.EmailSend = NullIfBlank(input.EmailSend) ?? NullIfBlank(input.CustomerNntEmail);
        existing.CustomerNntPhone = NullIfBlank(input.CustomerNntPhone);
        existing.CustomerNntAccNo = NullIfBlank(input.CustomerNntAccNo);
        existing.CustomerNntBankName = NullIfBlank(input.CustomerNntBankName);
        existing.PaymentMethodCode = input.PaymentMethodCode.Trim();
        existing.CurrencyCode = input.CurrencyCode;
        existing.CurrencyRate = input.CurrencyRate;
        existing.Amount = input.Amount;
        existing.VatRate = input.VatRate;
        existing.TotalValFees = input.TotalValFees;
        existing.TotalValDiscount = input.TotalValDiscount;
        existing.TotalValVatOverride = input.TotalValVatOverride;
        existing.TotalValPmt = input.TotalValPmt;
        existing.ValGoodsNotDeclareTax = input.ValGoodsNotDeclareTax;
        existing.ValGoodsNotTaxable = input.ValGoodsNotTaxable;
        existing.ValGoodsNotChargeTax = input.ValGoodsNotChargeTax;
        existing.ValGoodsVat5 = input.ValGoodsVat5;
        existing.ValVat5 = input.ValVat5;
        existing.ValGoodsVat8 = input.ValGoodsVat8;
        existing.ValVat8 = input.ValVat8;
        existing.ValGoodsVat10 = input.ValGoodsVat10;
        existing.ValVat10 = input.ValVat10;
        existing.AmountInWords = NullIfBlank(input.AmountInWords);
        existing.InvoiceCf1 = NullIfBlank(input.InvoiceCf1);
        existing.InvoiceCf2 = NullIfBlank(input.InvoiceCf2);
        existing.InvoiceCf3 = NullIfBlank(input.InvoiceCf3);
        existing.InvoiceCf4 = NullIfBlank(input.InvoiceCf4);
        existing.InvoiceCf5 = NullIfBlank(input.InvoiceCf5);
        existing.InvoiceCf6 = NullIfBlank(input.InvoiceCf6);
        existing.InvoiceCf7 = NullIfBlank(input.InvoiceCf7);
        existing.InvoiceCf8 = NullIfBlank(input.InvoiceCf8);
        existing.InvoiceCf9 = NullIfBlank(input.InvoiceCf9);
        existing.InvoiceCf10 = NullIfBlank(input.InvoiceCf10);
        existing.AttachedFileName = NullIfBlank(input.AttachedFileName);
        existing.AttachedFilePath = NullIfBlank(input.AttachedFilePath);
        existing.Remark = NullIfBlank(input.Remark);
        existing.LogLuDTimeUtc = DateTime.UtcNow;
        existing.LogLuBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim();

        if (details != null)
        {
            if (existing.Details.Count > 0) db.InvoiceDtls.RemoveRange(existing.Details);
            existing.Details = cleanDetails;
        }

        await db.SaveChangesAsync();
        return (true, "Cập nhật hóa đơn CKTM thành công!", existing);
    }

    // Port 1:1 UpdateCKTM.cshtml:729-867, 1095-1143 (KyDienTu / ESign — guard trạng thái PENDING & ngày ký không lùi quá 60 ngày)
    public async Task<(bool ok, string msg, Invoice? inv)> SignInvoiceAsync(int id, DateTime? signedDate, string? serialNumberCa, string? actor = null)
    {
        var inv = await db.Invoices.Include(i => i.Nnt).Include(i => i.Details).FirstOrDefaultAsync(i => i.Id == id);
        if (inv == null) return (false, "Không tìm thấy hóa đơn.", null);
        if (inv.Status != InvoiceStatus.Draft)
            return (false, "Trạng thái hóa đơn không hợp lệ! Chỉ ký điện tử hóa đơn Nháp (PENDING/Draft).", null);

        var today = DateTime.Today;
        var sDate = (signedDate ?? today).Date;
        var oldest = today.AddDays(-60);
        if (sDate < oldest || sDate > today)
            return (false, "Ngày kí không được thay đổi quá 60 ngày", null);

        if (inv.Nnt == null || inv.Nnt.RegStatus != RegStatus.Registered)
            return (false, "Người bán chưa đăng ký với cơ quan thuế — không thể ký và phát hành.", null);

        inv.SignedDate = sDate;
        inv.SerialNumberCa = NullIfBlank(serialNumberCa) ?? inv.Nnt.CaNumber ?? $"CA-{DateTime.UtcNow:yyyyMMddHHmmss}";
        inv.LogLuDTimeUtc = DateTime.UtcNow;
        inv.LogLuBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim();
        await db.SaveChangesAsync();

        var (tok, tmsg) = await TransmitAsync(inv.Id);
        var fresh = await GetInvoiceAsync(inv.Id);
        return (tok, tok ? $"Ký điện tử thành công ({sDate:yyyy-MM-dd}). {tmsg}" : tmsg, fresh);
    }

    // Port 1:1 CopyAndCreateCKTM.cshtml (isCktm=true) & CopyAndCreate.cshtml (isCktm=false)
    // Luôn ép SourceInvoiceCode = INVOICEROOT, reset RefNo/InvoiceCode/InvoiceNo/TctCode/Status (Invoice_InvoiceController.cs:577, 763)
    public async Task<(bool ok, string msg, Invoice? inv)> CopyAndCreateInvoiceAsync(int sourceId, Invoice? overrides, List<InvoiceDtl>? overrideDetails, bool isCktm, string? actor = null)
    {
        var srcInv = await GetInvoiceAsync(sourceId);
        if (srcInv == null) return (false, "Không tìm thấy hóa đơn nguồn để nhân bản.", null);

        var clone = new Invoice
        {
            NntId = overrides != null && overrides.NntId > 0 ? overrides.NntId : srcInv.NntId,
            InvoiceType = NullIfBlank(overrides?.InvoiceType) ?? srcInv.InvoiceType ?? "01GTKT",
            InvoiceType2 = NullIfBlank(overrides?.InvoiceType2) ?? srcInv.InvoiceType2,
            TInvoiceCode = NullIfBlank(overrides?.TInvoiceCode) ?? srcInv.TInvoiceCode ?? (isCktm ? "MAU_01GTKT_CKTM" : "MAU_01GTKT_001"),
            InvoiceTGroupCode = NullIfBlank(overrides?.InvoiceTGroupCode) ?? srcInv.InvoiceTGroupCode,
            FormNo = NullIfBlank(overrides?.FormNo) ?? srcInv.FormNo ?? "1",
            Symbol = NullIfBlank(overrides?.Symbol) ?? srcInv.Symbol,
            No = NullIfBlank(overrides?.No) ?? "",
            InvoiceCode = NullIfBlank(overrides?.InvoiceCode),
            SourceInvoiceCode = SourceInvoiceCodes.Root, // Ép cứng INVOICEROOT theo Invoice_InvoiceController.cs:577, 763
            InvoiceAdjType = InvoiceAdjTypes.Normal,
            RefNo = null,
            InvoiceNoRoot = null,
            DeleteReason = null,
            FlagReplaced = "0",
            FlagAdjusted = "0",
            FlagCktm = isCktm ? "1" : "0",
            FlagConfirm = NullIfBlank(overrides?.FlagConfirm) ?? srcInv.FlagConfirm ?? "0",
            FlagGiamTru20 = overrides != null ? overrides.FlagGiamTru20 : srcInv.FlagGiamTru20,
            DeclareNo = isCktm ? (overrides != null && overrides.DeclareNo != null ? overrides.DeclareNo : srcInv.DeclareNo) : null,
            DeclareDate = isCktm ? (overrides != null && overrides.DeclareDate != null ? overrides.DeclareDate : srcInv.DeclareDate) : null,
            IssuedDate = overrides != null && overrides.IssuedDate != default ? overrides.IssuedDate : DateTime.Today,
            CustomerNntCode = overrides != null && overrides.CustomerNntCode != null ? overrides.CustomerNntCode : srcInv.CustomerNntCode,
            BuyerName = overrides != null && overrides.BuyerName != null && !string.IsNullOrWhiteSpace(overrides.BuyerName) ? overrides.BuyerName : srcInv.BuyerName,
            CustomerNntBuyerName = overrides != null && overrides.CustomerNntBuyerName != null ? overrides.CustomerNntBuyerName : srcInv.CustomerNntBuyerName,
            BuyerMst = overrides != null && overrides.BuyerMst != null ? overrides.BuyerMst : srcInv.BuyerMst,
            BuyerAddress = overrides != null && overrides.BuyerAddress != null ? overrides.BuyerAddress : srcInv.BuyerAddress,
            GovIdType = overrides != null && overrides.GovIdType != null ? overrides.GovIdType : srcInv.GovIdType,
            GovId = overrides != null && overrides.GovId != null ? overrides.GovId : srcInv.GovId,
            CustomerNntEmail = overrides != null && overrides.CustomerNntEmail != null ? overrides.CustomerNntEmail : srcInv.CustomerNntEmail,
            EmailSend = overrides != null && overrides.EmailSend != null ? overrides.EmailSend : (srcInv.EmailSend ?? srcInv.CustomerNntEmail),
            CustomerNntPhone = overrides != null && overrides.CustomerNntPhone != null ? overrides.CustomerNntPhone : srcInv.CustomerNntPhone,
            CustomerNntAccNo = overrides != null && overrides.CustomerNntAccNo != null ? overrides.CustomerNntAccNo : srcInv.CustomerNntAccNo,
            CustomerNntBankName = overrides != null && overrides.CustomerNntBankName != null ? overrides.CustomerNntBankName : srcInv.CustomerNntBankName,
            PaymentMethodCode = NullIfBlank(overrides?.PaymentMethodCode) ?? srcInv.PaymentMethodCode,
            CurrencyCode = NullIfBlank(overrides?.CurrencyCode) ?? srcInv.CurrencyCode,
            CurrencyRate = overrides != null && overrides.CurrencyRate > 0 ? overrides.CurrencyRate : srcInv.CurrencyRate,
            Amount = overrides != null && overrides.Amount != 0 ? overrides.Amount : srcInv.Amount,
            VatRate = overrides != null && overrides.VatRate >= 0 && (overrides.VatRate > 0 || overrideDetails != null) ? overrides.VatRate : srcInv.VatRate,
            TotalValFees = overrides != null && overrides.TotalValFees != 0 ? overrides.TotalValFees : 0m,
            TotalValDiscount = overrides != null && overrides.TotalValDiscount != 0 ? overrides.TotalValDiscount : 0m,
            ValGoodsNotDeclareTax = overrides?.ValGoodsNotDeclareTax ?? 0m,
            AmountInWords = NullIfBlank(overrides?.AmountInWords) ?? srcInv.AmountInWords,
            InvoiceCf1 = overrides?.InvoiceCf1 ?? srcInv.InvoiceCf1,
            InvoiceCf2 = overrides?.InvoiceCf2 ?? srcInv.InvoiceCf2,
            InvoiceCf3 = overrides?.InvoiceCf3 ?? srcInv.InvoiceCf3,
            InvoiceCf4 = overrides?.InvoiceCf4 ?? srcInv.InvoiceCf4,
            InvoiceCf5 = overrides?.InvoiceCf5 ?? srcInv.InvoiceCf5,
            InvoiceCf6 = overrides?.InvoiceCf6 ?? srcInv.InvoiceCf6,
            InvoiceCf7 = overrides?.InvoiceCf7 ?? srcInv.InvoiceCf7,
            InvoiceCf8 = overrides?.InvoiceCf8 ?? srcInv.InvoiceCf8,
            InvoiceCf9 = overrides?.InvoiceCf9 ?? srcInv.InvoiceCf9,
            InvoiceCf10 = overrides?.InvoiceCf10 ?? srcInv.InvoiceCf10,
            Remark = overrides?.Remark ?? srcInv.Remark
        };

        // Nếu overrideDetails != null dùng danh sách mới; ngược lại clone sâu toàn bộ Details từ HĐ nguồn
        List<InvoiceDtl>? dtlSource = overrideDetails;
        if (dtlSource == null && srcInv.Details.Count > 0)
        {
            dtlSource = srcInv.Details.OrderBy(d => d.Idx).Select(d => new InvoiceDtl
            {
                InvoiceDtlType = d.InvoiceDtlType,
                ProductId = d.ProductId,
                ProductName = d.ProductName,
                InventoryCode = d.InventoryCode,
                SpecCode = d.SpecCode,
                SpecName = d.SpecName,
                UnitCode = d.UnitCode,
                UnitName = d.UnitName,
                Qty = d.Qty,
                UnitPrice = d.UnitPrice,
                DiscountRate = d.DiscountRate,
                ValDiscount = d.ValDiscount,
                ValInvoice = d.ValInvoice,
                VatRateCode = d.VatRateCode,
                VatRate = d.VatRate,
                VatDesc = d.VatDesc,
                ValTax = d.ValTax,
                ValAfterTax = d.ValAfterTax,
                InvoiceDcf1 = d.InvoiceDcf1,
                InvoiceDcf2 = d.InvoiceDcf2,
                InvoiceDcf3 = d.InvoiceDcf3,
                InvoiceDcf4 = d.InvoiceDcf4,
                InvoiceDcf5 = d.InvoiceDcf5,
                Remark = d.Remark
            }).ToList();
        }
        // Khi có details thì luôn tính lại Amount từ dòng chi tiết
        if (dtlSource != null && dtlSource.Count > 0) clone.Amount = 0m;

        return await CreateFullInvoiceCoreAsync(clone, dtlSource, isCktm, prefix: isCktm ? "CPCKTM" : "CPINV", actor);
    }

    private async Task<(bool ok, string msg, Invoice? inv)> CreateFullInvoiceCoreAsync(Invoice inv, List<InvoiceDtl>? details, bool isCktm, string prefix, string? actor)
    {
        var nnt = await db.Nnts.FirstOrDefaultAsync(n => n.Id == inv.NntId);
        if (nnt == null) return (false, "Chọn người bán (NNT).", null);

        inv.FlagCktm = isCktm ? "1" : "0";
        var (hdrOk, hdrErr) = ValidateHeaderCommon(inv, isCktm);
        if (!hdrOk) return (false, hdrErr, null);

        var src = inv.SourceInvoiceCode.Trim().ToUpperInvariant();
        if (src == SourceInvoiceCodes.Adjust)
        {
            if (string.IsNullOrWhiteSpace(inv.InvoiceAdjType))
                return (false, "Loại điều chỉnh chưa được chọn.", null);
            inv.InvoiceAdjType = inv.InvoiceAdjType.Trim().ToUpperInvariant();
            // Guard LIVE zTemp.cs:30863-30916: điều chỉnh tăng/giảm bắt buộc RefNo
            if (InvoiceAdjTypes.IsIncreaseOrDecrease(inv.InvoiceAdjType) && string.IsNullOrWhiteSpace(inv.RefNo))
                return (false, "Invoice_Invoice_SaveX_InvoiceAdjTypeIsNotNull: Hóa đơn điều chỉnh tăng/giảm bắt buộc có Số tra cứu HĐ gốc (RefNo).", null);
        }
        else if (src == SourceInvoiceCodes.Replace)
        {
            inv.InvoiceAdjType = InvoiceAdjTypes.Normal;
            // Guard LIVE zTemp.cs:30924-30975: hóa đơn thay thế bắt buộc RefNo
            if (string.IsNullOrWhiteSpace(inv.RefNo))
                return (false, "Invoice_Invoice_SaveX_Input_Invoice_InvalidRefNo: Hóa đơn thay thế bắt buộc có Số tra cứu HĐ gốc (RefNo).", null);
        }
        else
        {
            inv.InvoiceAdjType = InvoiceAdjTypes.Normal;
        }

        // Guard & kiểm tra trạng thái HĐ gốc (RefNo): zTemp.cs:30982-31036, 34635-34641, 39181-39251
        Invoice? rootInv = null;
        if (!string.IsNullOrWhiteSpace(inv.RefNo))
        {
            var refNo = inv.RefNo.Trim();
            rootInv = await db.Invoices.FirstOrDefaultAsync(x => x.InvoiceCode == refNo || x.TctCode == refNo);
            if (rootInv == null)
                return (false, $"Không tìm thấy hóa đơn gốc có mã tra cứu (RefNo): {refNo}.", null);
            if (src == SourceInvoiceCodes.Adjust && rootInv.Status != InvoiceStatus.Accepted)
                return (false, "Chỉ được lập hóa đơn điều chỉnh cho hóa đơn gốc đã phát hành (Accepted/ISSUED).", null);
            if (src == SourceInvoiceCodes.Replace && rootInv.Status != InvoiceStatus.Accepted && rootInv.Status != InvoiceStatus.Cancelled)
                return (false, "Invoice_Invoice_SaveX_Input_Invoice_InvalidInvoiceStatusRefNo: Chỉ được lập hóa đơn thay thế cho hóa đơn gốc đã phát hành (Accepted/ISSUED) hoặc đã hủy (Cancelled/DELETED).", null);
            inv.RefNo = refNo;
            if (string.IsNullOrWhiteSpace(inv.InvoiceNoRoot))
                inv.InvoiceNoRoot = rootInv.No;
        }

        var (tt78Ok, tt78Err) = CheckInvoice78(inv, nnt);
        if (!tt78Ok) return (false, tt78Err, null);

        var (dtlOk, dtlErr, cleanDetails) = ApplyDetailsAndTotals(inv, details, isCktm);
        if (!dtlOk) return (false, dtlErr, null);

        if (string.IsNullOrWhiteSpace(inv.No))
            inv.No = (await db.Invoices.CountAsync(i => i.NntId == inv.NntId) + 1).ToString("D8");
        if (string.IsNullOrWhiteSpace(inv.Symbol))
            inv.Symbol = "1C" + DateTime.Today.ToString("yy") + "TAA";
        if (string.IsNullOrWhiteSpace(inv.FormNo))
            inv.FormNo = "1";
        if (string.IsNullOrWhiteSpace(inv.InvoiceCode))
            inv.InvoiceCode = $"{prefix}{DateTime.UtcNow:yyyyMMddHHmmss}{_rng.Next(100, 999)}";
        if (string.IsNullOrWhiteSpace(inv.EmailSend))
            inv.EmailSend = NullIfBlank(inv.CustomerNntEmail);

        inv.Status = InvoiceStatus.Draft;
        inv.FlagReplaced = "0";
        inv.FlagAdjusted = "0";
        var actorClean = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim();
        inv.CreateBy = actorClean;
        inv.LogLuDTimeUtc = DateTime.UtcNow;
        inv.LogLuBy = actorClean;
        inv.Details = cleanDetails;

        db.Invoices.Add(inv);
        await db.SaveChangesAsync();

        // Side-effect LIVE (zTemp.cs:39190-39251): INVOICEREPLACE hủy HĐ gốc + bật FlagReplaced="1"; INVOICEADJ bật FlagAdjusted="1"
        if (rootInv != null && src == SourceInvoiceCodes.Replace)
        {
            rootInv.FlagReplaced = "1";
            if (rootInv.Status != InvoiceStatus.Cancelled)
            {
                rootInv.Status = InvoiceStatus.Cancelled;
                rootInv.DeleteReason = string.IsNullOrWhiteSpace(inv.DeleteReason)
                    ? $"Bị thay thế bởi HĐ {inv.Symbol}-{inv.No} ({inv.InvoiceCode})"
                    : inv.DeleteReason;
            }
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
            rootInv.FlagAdjusted = "1";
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
        var okMsg = prefix switch
        {
            "CKTM" => "Tạo mới hóa đơn chiết khấu thương mại thành công!",
            "CPCKTM" => "Nhân bản & tạo mới hóa đơn chiết khấu thương mại thành công!",
            "CPINV" => "Nhân bản & tạo mới hóa đơn thành công!",
            _ => isCktm ? "Đã tạo hóa đơn chiết khấu thương mại (sai sót)." : "Đã tạo hóa đơn điều chỉnh / thay thế."
        };
        return (true, okMsg, inv);
    }

    private static (bool ok, string err) ValidateHeaderCommon(Invoice inv, bool isCktm)
    {
        if (string.IsNullOrWhiteSpace(inv.InvoiceType)) return (false, "Loại hóa đơn chưa được chọn.");
        if (string.IsNullOrWhiteSpace(inv.TInvoiceCode)) return (false, "Mẫu hóa đơn không được trống.");
        if (inv.IssuedDate == default) return (false, "Ngày hóa đơn không được trống.");

        if (isCktm)
        {
            // Guard từ invoice_CKTM.js:127-143, 411-427 + kiểm định dạng ngày DeclareDate
            if (string.IsNullOrWhiteSpace(inv.DeclareNo)) return (false, "Số bảng kê không được trống.");
            if (string.IsNullOrWhiteSpace(inv.DeclareDate)) return (false, "Ngày bảng kê không được trống.");
            if (!DateTime.TryParseExact(inv.DeclareDate.Trim(), new[] { "yyyy-MM-dd", "dd/MM/yyyy", "yyyy/MM/dd" },
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                return (false, "Ngày bảng kê (DeclareDate) không hợp lệ (định dạng yyyy-MM-dd).");
            inv.DeclareNo = inv.DeclareNo.Trim();
            inv.DeclareDate = inv.DeclareDate.Trim();
        }

        // Guard từ invoice.js:395-402 & invoice_CKTM.js:116-123
        if (!string.IsNullOrWhiteSpace(inv.BuyerMst) && string.IsNullOrWhiteSpace(inv.BuyerName))
            return (false, "Tên người mua không được bỏ trống khi có MST người mua.");

        if (string.IsNullOrWhiteSpace(inv.PaymentMethodCode)) return (false, "Hình thức thanh toán không được trống.");
        if (string.IsNullOrWhiteSpace(inv.CurrencyCode)) return (false, "Loại tiền chưa được chọn.");
        inv.CurrencyCode = inv.CurrencyCode.Trim().ToUpperInvariant();
        if (inv.CurrencyCode == "VND") inv.CurrencyRate = 1m;
        else if (inv.CurrencyRate <= 0) return (false, "Tỷ giá phải > 0.");

        // Guard LIVE zTemp.cs:30249-30334, 35088-35178: kiểm GovID & GovIDType
        if (!string.IsNullOrWhiteSpace(inv.GovId))
        {
            var govId = inv.GovId.Trim();
            var govIdType = (inv.GovIdType ?? "").Trim().ToUpperInvariant();
            if (!Regex.IsMatch(govId, @"^[a-zA-Z0-9]+$"))
                return (false, "Invoice_Invoice_SaveX_Input_InvalidGovIDCharacter: Số giấy tờ chỉ được chứa chữ và số.");
            if (govIdType == "CCCD")
            {
                if (govId.Length > 12) return (false, "Invoice_Invoice_SaveX_Input_InvalidGovIDLength: CCCD tối đa 12 ký tự.");
            }
            else if (govIdType == "HOCHIEU")
            {
                if (govId.Length > 20) return (false, "Invoice_Invoice_SaveX_Input_InvalidGovIDLength: Hộ chiếu tối đa 20 ký tự.");
            }
            else if (govIdType == "MADONVI")
            {
                if (govId.Length > 7) return (false, "Invoice_Invoice_SaveX_Input_InvalidGovIDLength: Mã đơn vị tối đa 7 ký tự.");
            }
            else
            {
                return (false, "Invoice_Invoice_SaveX_Input_InvalidGovIDType: Loại giấy tờ phải là CCCD, HOCHIEU hoặc MADONVI.");
            }
            inv.GovId = govId;
            inv.GovIdType = govIdType;
        }

        if (inv.VatRate < 0) return (false, "Thuế suất VAT không được âm.");
        return (true, "");
    }

    // Port 1:1 InvoiceHub.cs:4875-4972 (CheckInvoice78 — giới hạn độ dài trường theo Thông tư 78)
    public static (bool ok, string err) CheckInvoice78(Invoice inv, Nnt? seller)
    {
        static (bool, string) MaxLen(string col, string? val, int max)
        {
            if (string.IsNullOrEmpty(val)) return (true, "");
            var s = val.Trim();
            if (s.Length > max)
                return (false, $"Invoice_Invoice_CheckInvalid_{col}_Length_In_Range_(0_{max}): {col} vượt quá {max} ký tự.");
            return (true, "");
        }

        var checks = new[]
        {
            MaxLen("FormNo", inv.FormNo, 6),
            MaxLen("CustomerNNTName", inv.BuyerName, 400),
            MaxLen("CustomerNNTAddress", inv.BuyerAddress, 400),
            MaxLen("CustomerNNTPhone", inv.CustomerNntPhone, 20),
            MaxLen("CustomerNNTBankName", inv.CustomerNntBankName, 400),
            MaxLen("CustomerNNTEmail", inv.CustomerNntEmail, 50),
            MaxLen("CustomerNNTAccNo", inv.CustomerNntAccNo, 30),
            MaxLen("CustomerNNTBuyerName", inv.CustomerNntBuyerName, 400),
            MaxLen("CustomerMST", inv.BuyerMst, 14),
            MaxLen("InvoiceNo", inv.No, 8),
            MaxLen("EmailSend", inv.EmailSend, 50),
            MaxLen("CurrencyCode", inv.CurrencyCode, 3),
            MaxLen("MST", seller?.Mst, 14),
            MaxLen("NNTFullName", seller?.Name, 400),
            MaxLen("NNTFullAdress", seller?.Address, 400),
            MaxLen("NNTPhone", seller?.NntPhone, 20),
            MaxLen("NNTFax", seller?.NntFax, 20),
            MaxLen("NNTEmail", seller?.Email, 50),
            MaxLen("NNTWebsite", seller?.Website, 100),
            MaxLen("NNTAccNo", seller?.AccNo, 30),
            MaxLen("NNTBankName", seller?.BankName, 400)
        };
        foreach (var (ok, err) in checks)
            if (!ok) return (false, err);
        return (true, "");
    }

    // Công thức tính tiền/thuế 1:1:
    // - CKTM (FlagCKTM="1", invoice_CKTM.js:3408-3580, 4503-4558): DISCOUNT cộng DƯƠNG vào TotalValInvoice, TotalValDiscount, TotalValVAT và các bucket thuế suất!
    // - HĐ thường (FlagCKTM="0", invoice.js:3376-3460, 4477-4519): DISCOUNT TRỪ khỏi TotalValInvoice, TotalValVAT và các bucket thuế suất!
    // - HDBH (InvoiceType=="02GTTT" || "2", invoice_CKTM.js:7929-7963): TotalValVAT=0; nếu FlagGiamTru20 -> TotalGiamTru20 = TotalValInvoice * 0.01 * 0.20, TotalValPmt = TotalValInvoice - TotalGiamTru20 + TotalValFees.
    // - Guard LIVE zTemp.cs:34068-34127: kiểm khớp ValGoodsNotDeclareTax nếu client truyền khác tổng dòng KKKNT.
    private static (bool ok, string err, List<InvoiceDtl> cleanDetails) ApplyDetailsAndTotals(Invoice inv, List<InvoiceDtl>? details, bool isCktm)
    {
        var cleanDetails = new List<InvoiceDtl>();
        var isHdbh = inv.InvoiceType is "02GTTT" or "2";

        if (details != null && details.Count > 0)
        {
            int idx = 0, stt = 0;
            decimal totalValInvoice = 0m, sumDiscount = 0m, sumFees = 0m, sumTax = 0m;
            decimal vKkknt = 0m, vKct = 0m, v0 = 0m, v5 = 0m, t5 = 0m, v8 = 0m, t8 = 0m, v10 = 0m, t10 = 0m;
            decimal sumRawKkknt = 0m;

            foreach (var d in details)
            {
                var dtlType = string.IsNullOrWhiteSpace(d.InvoiceDtlType)
                    ? (isCktm ? InvoiceDtlTypes.Discount : InvoiceDtlTypes.Goods)
                    : d.InvoiceDtlType.Trim().ToUpperInvariant();
                if (!InvoiceDtlTypes.All.Contains(dtlType))
                    return (false, $"Loại dòng chi tiết không hợp lệ: {dtlType}.", cleanDetails);

                if (inv.SourceInvoiceCode != SourceInvoiceCodes.Adjust && dtlType == InvoiceDtlTypes.Goods && string.IsNullOrWhiteSpace(d.VatRateCode))
                    return (false, "Thuế suất chưa được chọn cho dòng hàng hóa.", cleanDetails);

                idx++;
                int lineStt = dtlType == InvoiceDtlTypes.Notes ? 0 : ++stt;
                var valInv = d.ValInvoice != 0
                    ? d.ValInvoice
                    : Math.Round(d.Qty * d.UnitPrice - d.ValDiscount, 2);
                var vatCode = string.IsNullOrWhiteSpace(d.VatRateCode)
                    ? (isHdbh ? "VATNULL" : "VAT10")
                    : d.VatRateCode.Trim().ToUpperInvariant();
                var vatRate = vatCode switch
                {
                    "KKKNT" or "VATNULL" or "KCT" or "VAT0" => 0m,
                    "VAT5" => 5m,
                    "VAT8" => 8m,
                    "VAT10" => 10m,
                    _ => d.VatRate >= 0 ? d.VatRate : 0m
                };
                if (isHdbh) vatRate = 0m;

                // FEES/PHI/NOTES không tính thuế GTGT (invoice.js:2820-2825, invoice_CKTM.js:2855-2859)
                var valTax = (dtlType is InvoiceDtlTypes.Fees or InvoiceDtlTypes.Phi or InvoiceDtlTypes.Notes || isHdbh)
                    ? 0m
                    : (d.ValTax != 0 ? d.ValTax : Math.Round(valInv * vatRate / 100m, 2));

                if (vatCode == "KKKNT" && dtlType != InvoiceDtlTypes.Notes && dtlType != InvoiceDtlTypes.Phi)
                    sumRawKkknt += valInv;

                if (dtlType == InvoiceDtlTypes.Notes)
                {
                    valTax = 0m;
                }
                else if (dtlType == InvoiceDtlTypes.Fees || dtlType == InvoiceDtlTypes.Phi)
                {
                    sumFees += valInv;
                    // Theo invoice_CKTM.js:3415-3420: FEES cộng vào TotalValFees (và không tính thuế), PHI không cộng vào TotalValInvoice
                }
                else if (dtlType == InvoiceDtlTypes.Discount)
                {
                    if (isCktm)
                    {
                        // CKTM (invoice_CKTM.js:3408-3412, 4503-4508): DISCOUNT cộng DƯƠNG!
                        totalValInvoice += valInv;
                        sumDiscount += Math.Abs(valInv);
                        sumTax += valTax;
                        AccumulateBucket(vatCode, valInv, valTax, ref vKkknt, ref vKct, ref v0, ref v5, ref t5, ref v8, ref t8, ref v10, ref t10);
                    }
                    else
                    {
                        // HĐ thường (invoice.js:3376-3460, 4477-4483): DISCOUNT TRỪ vào tiền hàng, tiền thuế và đúng bucket VAT!
                        var negVal = -Math.Abs(valInv);
                        var negTax = -Math.Abs(valTax);
                        totalValInvoice += negVal;
                        sumDiscount += Math.Abs(valInv);
                        sumTax += negTax;
                        AccumulateBucket(vatCode, negVal, negTax, ref vKkknt, ref vKct, ref v0, ref v5, ref t5, ref v8, ref t8, ref v10, ref t10);
                    }
                }
                else
                {
                    // GOODS / PROMOTION / VEHICLE / TRANSPORT / DIGITALTRANSPORT
                    totalValInvoice += valInv;
                    sumTax += valTax;
                    AccumulateBucket(vatCode, valInv, valTax, ref vKkknt, ref vKct, ref v0, ref v5, ref t5, ref v8, ref t8, ref v10, ref t10);
                }

                cleanDetails.Add(new InvoiceDtl
                {
                    Idx = idx,
                    Stt = lineStt,
                    InvoiceDtlType = dtlType,
                    ProductId = NullIfBlank(d.ProductId),
                    ProductName = NullIfBlank(d.ProductName),
                    InventoryCode = NullIfBlank(d.InventoryCode),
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
                    VatDesc = NullIfBlank(d.VatDesc) ?? vatCode switch { "VATNULL" or "KCT" => "KCT", "KKKNT" => "KKKNT", _ => $"{vatRate:0.##}%" },
                    ValTax = valTax,
                    ValAfterTax = Math.Round(valInv + valTax, 2),
                    InvoiceDcf1 = NullIfBlank(d.InvoiceDcf1),
                    InvoiceDcf2 = NullIfBlank(d.InvoiceDcf2),
                    InvoiceDcf3 = NullIfBlank(d.InvoiceDcf3),
                    InvoiceDcf4 = NullIfBlank(d.InvoiceDcf4),
                    InvoiceDcf5 = NullIfBlank(d.InvoiceDcf5),
                    Remark = NullIfBlank(d.Remark)
                });
            }

            // Guard LIVE zTemp.cs:34068-34127: nếu client gửi ValGoodsNotDeclareTax != 0 và không khớp tổng dòng KKKNT -> chặn
            if (inv.ValGoodsNotDeclareTax != 0m && inv.ValGoodsNotDeclareTax != sumRawKkknt && inv.ValGoodsNotDeclareTax != vKkknt)
                return (false, $"Invoice_InvoiceDtl_SaveX_Invalid_ValGoodsNotDeclareTax: ValGoodsNotDeclareTax ({inv.ValGoodsNotDeclareTax:0.##}) không khớp tổng dòng KKKNT ({sumRawKkknt:0.##}).", cleanDetails);

            inv.Amount = Math.Round(totalValInvoice, 2);
            inv.TotalValFees = Math.Round(sumFees, 2);
            inv.TotalValDiscount = Math.Round(sumDiscount, 2);
            var finalTax = isHdbh ? 0m : Math.Round(sumTax, 2);
            // Quan trọng: gán TotalValVatOverride = finalTax (kể cả 0m!) để KHÔNG bao giờ rơi ngược sang 10% với VAT0/KCT/KKKNT
            inv.TotalValVatOverride = finalTax;
            inv.ValGoodsNotDeclareTax = Math.Round(vKkknt, 2);
            inv.ValGoodsNotTaxable = Math.Round(vKct, 2);
            inv.ValGoodsNotChargeTax = Math.Round(v0, 2);
            inv.ValGoodsVat5 = Math.Round(v5, 2); inv.ValVat5 = Math.Round(t5, 2);
            inv.ValGoodsVat8 = Math.Round(v8, 2); inv.ValVat8 = Math.Round(t8, 2);
            inv.ValGoodsVat10 = Math.Round(v10, 2); inv.ValVat10 = Math.Round(t10, 2);

            if (isHdbh && inv.FlagGiamTru20)
            {
                inv.TotalGiamTru20 = Math.Round(inv.Amount * 0.01m * 0.20m, 2);
                inv.TotalValPmt = Math.Round(inv.Amount - inv.TotalGiamTru20 + inv.TotalValFees, 2);
            }
            else
            {
                inv.TotalGiamTru20 = 0m;
                inv.TotalValPmt = Math.Round(inv.Amount + finalTax + inv.TotalValFees, 2);
            }
        }
        else
        {
            if (inv.Amount <= 0 && inv.InvoiceAdjType != InvoiceAdjTypes.Info)
                return (false, "Tiền hàng phải > 0 (hoặc chọn loại điều chỉnh thông tin ADJ_INFO).", cleanDetails);
            var computedVat = isHdbh ? 0m : Math.Round(inv.Amount * inv.VatRate / 100m, 0);
            inv.TotalValVatOverride = computedVat;
            if (isHdbh && inv.FlagGiamTru20)
            {
                inv.TotalGiamTru20 = Math.Round(inv.Amount * 0.01m * 0.20m, 2);
                inv.TotalValPmt = Math.Round(inv.Amount - inv.TotalGiamTru20 + inv.TotalValFees, 2);
            }
            else
            {
                inv.TotalGiamTru20 = 0m;
                var discountSubtract = isCktm ? 0m : inv.TotalValDiscount;
                inv.TotalValPmt = Math.Round(inv.Amount + computedVat + inv.TotalValFees - discountSubtract, 2);
            }
        }

        return (true, "", cleanDetails);
    }

    private static void AccumulateBucket(
        string vatCode, decimal val, decimal tax,
        ref decimal vKkknt, ref decimal vKct, ref decimal v0,
        ref decimal v5, ref decimal t5, ref decimal v8, ref decimal t8, ref decimal v10, ref decimal t10)
    {
        switch (vatCode)
        {
            case "KKKNT": vKkknt += val; break;
            case "VATNULL":
            case "KCT": vKct += val; break;
            case "VAT0": v0 += val; break;
            case "VAT5": v5 += val; t5 += tax; break;
            case "VAT8": v8 += val; t8 += tax; break;
            case "VAT10": v10 += val; t10 += tax; break;
        }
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
