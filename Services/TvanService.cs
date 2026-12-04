using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Models;

namespace MiniTVAN.Services;

public record TvanDash(int Nnts, int Registered, int Invoices, int Sent, int Accepted, int Rejected, decimal AcceptedValue, List<Invoice> Recent);

public class InvoiceFilter
{
    public InvoiceStatus? Status { get; set; }
    public int? NntId { get; set; }
    public string? Mst { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public DateTime? NgayHdFrom { get; set; }
    public DateTime? NgayHdTo { get; set; }
    public string? FormNo { get; set; }
    public string? Sign { get; set; }
    public string? InvoiceNo { get; set; }
    public string? CustomerNntName { get; set; }
    public string? CustomerMst { get; set; }
    public string? CustomerNntBuyerName { get; set; }
    public string? GovId { get; set; }
    public string? SourceInvoiceCode { get; set; }
    public string? InvoiceStatusText { get; set; }
    public string? InvoiceCode { get; set; }
    public string? FlagCktm { get; set; }
    public string? Q { get; set; }
}

public class NntProfileInput
{
    public string? Mst { get; set; }
    public string? Name { get; set; }
    public string? ShortName { get; set; }
    public string? TradeName { get; set; }
    public string? Address { get; set; }
    public string? ProvinceCode { get; set; }
    public string? DistrictCode { get; set; }
    public string? WardCode { get; set; }
    public string? GovTaxId { get; set; }
    public string? PresentBy { get; set; }
    public string? DirectorName { get; set; }
    public string? NntPosition { get; set; }
    public string? ChiefAccountant { get; set; }
    public string? PresentIdNo { get; set; }
    public string? PresentIdType { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? BusinessRegNo { get; set; }
    public string? CertificateNo { get; set; }
    public DateTime? IssueDate { get; set; }
    public string? IssueBy { get; set; }
    public string? NntMobile { get; set; }
    public string? NntPhone { get; set; }
    public string? NntFax { get; set; }
    public string? ContactName { get; set; }
    public string? ContactPhone { get; set; }
    public string? Email { get; set; }
    public string? Website { get; set; }
    public string? AccNo { get; set; }
    public string? AccHolder { get; set; }
    public string? BankName { get; set; }
    public string? BizType { get; set; }
    public string? BizFieldCode { get; set; }
    public string? BizSizeCode { get; set; }
    public string? DlCode { get; set; }
    public string? MstTctnOut { get; set; }
    public string? MstTctnIn { get; set; }
    public string? Remark { get; set; }
    public string? FlagActive { get; set; }
}

public class MasterUpdateInput
{
    public string? MasterName { get; set; }
    public string? ContractNo { get; set; }
    public DateTime? ContractDate { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public int? TotalAllocatedInvoices { get; set; }
    public decimal? PricePerInvoice { get; set; }
    public string? DlCode { get; set; }
    public string? Address { get; set; }
    public string? ContactName { get; set; }
    public string? ContactPhone { get; set; }
    public string? ContactEmail { get; set; }
    public string? PackageIds { get; set; }
    public string? PaymentMethod { get; set; }
    public string? Status { get; set; }
    public string? Remark { get; set; }
    public List<MasterSubAccount>? SubAccounts { get; set; }
}

public class TempInvoiceUpdateInput
{
    public int? NntId { get; set; }
    public string? TInvoiceName { get; set; }
    public string? InvoiceType { get; set; }
    public string? FormNo { get; set; }
    public string? Symbol { get; set; }
    public string? InvoiceTGroupCode { get; set; }
    public string? BatchNo { get; set; }
    public int? StartInvoiceNo { get; set; }
    public int? EndInvoiceNo { get; set; }
    public string? FlagCqtCode { get; set; }
    public string? FlagStyleComma { get; set; }
    public string? FlagActive { get; set; }
    public string? Status { get; set; }
    public string? ReportbroJson { get; set; }
    public string? Note { get; set; }
    public List<TempInvoiceItem>? Items { get; set; }
}

public interface ITvanService
{
    Task<List<Nnt>> NntsAsync(string? q = null);
    Task<Nnt?> GetNntAsync(int id);
    Task<(bool ok, string msg, int id)> CreateNntAsync(Nnt n);
    Task<(bool ok, string msg, Nnt? nnt)> UpdateNntAdminAsync(int id, Nnt input, string? actor = null);
    Task<(bool ok, string msg, Nnt? nnt)> UpdateNntProfileAsync(int id, NntProfileInput input, bool requireFullFields = false, string? actor = null);
    Task<(bool ok, string msg, Nnt? nnt)> LockNntAsync(int id, bool locked, string? actor = null);
    Task<List<NntCks>> GetNntCksAsync(int nntId);
    Task<(bool ok, string msg, NntCks? cks)> AddNntCksAsync(int nntId, NntCks input);
    Task<(bool ok, string msg, NntCks? cks)> UpdateNntCksAsync(int nntId, int cksId, NntCks input);
    Task<(bool ok, string msg)> DeleteNntCksAsync(int nntId, int cksId);
    Task<(bool ok, string msg)> RegisterNntAsync(int id);
    Task<List<NetworkRegistration>> NetworksAsync(string? q = null);
    Task<NetworkRegistration?> GetNetworkAsync(int id);
    Task<(bool ok, string msg, NetworkRegistration? reg)> CreateNetworkAsync(Nnt nntInput, NetworkRegistration regInput, string? actor = null);
    Task<(bool ok, string msg, NetworkRegistration? reg)> CreateStandardRegistrationAsync(Nnt nntInput, NetworkRegistration regInput, string? password, string? confirmPassword, string? actor = null);
    Task<List<MasterRegistration>> MastersAsync(string? q = null);
    Task<MasterRegistration?> GetMasterAsync(int id);
    Task<(bool ok, string msg, MasterRegistration? master)> CreateMasterAsync(MasterRegistration input, List<MasterSubAccount>? subs, string? actor = null);
    Task<(bool ok, string msg, MasterRegistration? master)> UpdateMasterAsync(int id, MasterUpdateInput input, string? actor = null);
    Task<List<Invoice>> InvoicesAsync(InvoiceStatus? status, int? nntId, string? sourceInvoiceCode = null, string? flagCktm = null, string? q = null);
    Task<List<Invoice>> InvoicesFilteredAsync(InvoiceFilter filter);
    Task<Invoice?> GetInvoiceAsync(int id);
    Task<Invoice?> GetInvoiceByCodeAsync(string invoiceCode);
    Task<(bool ok, string msg, int id)> CreateInvoiceAsync(Invoice inv);
    Task<(bool ok, string msg, Invoice? inv)> CreateInvoiceSsAsync(Invoice inv, List<InvoiceDtl>? details, bool isCktm, string? actor = null);
    Task<(bool ok, string msg, Invoice? inv)> CreateInvoiceCktmAsync(Invoice inv, List<InvoiceDtl>? details, string? actor = null);
    Task<(bool ok, string msg, Invoice? inv)> UpdateInvoiceCktmAsync(int id, Invoice input, List<InvoiceDtl>? details, string? actor = null);
    Task<(bool ok, string msg, Invoice? inv)> SignInvoiceAsync(int id, DateTime? signedDate, string? serialNumberCa, string? actor = null);
    Task<(bool ok, string msg, Invoice? inv)> ProvideInvoiceNoAsync(int id, string? actor = null);
    Task<(bool ok, string msg)> DeleteDraftInvoiceAsync(int id, string? actor = null);
    Task<(bool ok, string msg, Invoice? inv)> SetInvoiceLockAsync(int id, bool isLocked, string? actor = null);
    Task<(bool ok, string msg, Invoice? inv)> CopyAndCreateInvoiceAsync(int sourceId, Invoice? overrides, List<InvoiceDtl>? overrideDetails, bool isCktm, string? actor = null);
    Task<(bool ok, string msg, string? tctCode, string status, int id)> ExternalIssueAsync(string sellerMst, string? sellerName, string buyerName, string? buyerMst, string? buyerAddress, decimal amount, decimal vatRate, string? docRef);
    Task<(bool ok, string msg)> TransmitAsync(int invoiceId);
    Task<(bool ok, string msg)> CancelAsync(int invoiceId);
    Task<List<TranMessage>> MessagesAsync(int invoiceId);
    Task<Invoice?> LookupByCodeAsync(string tctCode);
    Task<List<TempInvoice>> TempInvoicesAsync(string? q = null);
    Task<TempInvoice?> GetTempInvoiceAsync(int id);
    Task<(bool ok, string msg, TempInvoice? temp)> CreateTempInvoiceAsync(TempInvoice input, List<TempInvoiceItem>? items, string? actor = null);
    Task<(bool ok, string msg, TempInvoice? temp)> UpdateTempInvoiceAsync(int id, TempInvoiceUpdateInput input, string? actor = null);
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
        => InvoicesFilteredAsync(new InvoiceFilter
        {
            Status = status,
            NntId = nntId,
            SourceInvoiceCode = sourceInvoiceCode,
            FlagCktm = flagCktm,
            Q = q
        });

    // Port 1:1 Invoice_Invoice/Index.cshtml + Invoice_InvoiceController.strWhereClause_Invoice_Invoice_Mng
    public Task<List<Invoice>> InvoicesFilteredAsync(InvoiceFilter f)
    {
        var query = db.Invoices.Include(i => i.Nnt).Include(i => i.Details).AsQueryable();

        var resolvedStatus = f.Status;
        if (!resolvedStatus.HasValue && !string.IsNullOrWhiteSpace(f.InvoiceStatusText))
        {
            resolvedStatus = f.InvoiceStatusText.Trim().ToUpperInvariant() switch
            {
                "PENDING" or "DRAFT" => InvoiceStatus.Draft,
                "APPROVED" or "SENT" => InvoiceStatus.Sent,
                "ISSUED" or "ACCEPTED" => InvoiceStatus.Accepted,
                "REJECTED" => InvoiceStatus.Rejected,
                "CANCELED" or "CANCELLED" or "DELETED" => InvoiceStatus.Cancelled,
                _ => null
            };
        }

        if (resolvedStatus.HasValue) query = query.Where(i => i.Status == resolvedStatus.Value);
        if (f.NntId.HasValue) query = query.Where(i => i.NntId == f.NntId.Value);
        if (!string.IsNullOrWhiteSpace(f.Mst))
        {
            var mstPat = $"%{f.Mst.Trim()}%";
            query = query.Where(i => i.Nnt != null && EF.Functions.Like(i.Nnt.Mst, mstPat));
        }
        if (f.FromDate.HasValue)
        {
            var dt = f.FromDate.Value.Date;
            query = query.Where(i => i.CreatedAt >= dt);
        }
        if (f.ToDate.HasValue)
        {
            var dt = f.ToDate.Value.Date.AddDays(1);
            query = query.Where(i => i.CreatedAt < dt);
        }
        if (f.NgayHdFrom.HasValue)
        {
            var dt = f.NgayHdFrom.Value.Date;
            query = query.Where(i => i.IssuedDate >= dt);
        }
        if (f.NgayHdTo.HasValue)
        {
            var dt = f.NgayHdTo.Value.Date.AddDays(1);
            query = query.Where(i => i.IssuedDate < dt);
        }
        if (!string.IsNullOrWhiteSpace(f.FormNo))
        {
            var pat = $"%{f.FormNo.Trim()}%";
            query = query.Where(i => i.FormNo != null && EF.Functions.Like(i.FormNo, pat));
        }
        if (!string.IsNullOrWhiteSpace(f.Sign))
        {
            var pat = $"%{f.Sign.Trim()}%";
            query = query.Where(i => EF.Functions.Like(i.Symbol, pat));
        }
        if (!string.IsNullOrWhiteSpace(f.InvoiceNo))
        {
            var pat = $"%{f.InvoiceNo.Trim()}%";
            query = query.Where(i => EF.Functions.Like(i.No, pat));
        }
        if (!string.IsNullOrWhiteSpace(f.CustomerNntName))
        {
            var pat = $"%{f.CustomerNntName.Trim()}%";
            query = query.Where(i => EF.Functions.Like(i.BuyerName, pat));
        }
        if (!string.IsNullOrWhiteSpace(f.CustomerMst))
        {
            var pat = $"%{f.CustomerMst.Trim()}%";
            query = query.Where(i => i.BuyerMst != null && EF.Functions.Like(i.BuyerMst, pat));
        }
        if (!string.IsNullOrWhiteSpace(f.CustomerNntBuyerName))
        {
            var pat = $"%{f.CustomerNntBuyerName.Trim()}%";
            query = query.Where(i => i.CustomerNntBuyerName != null && EF.Functions.Like(i.CustomerNntBuyerName, pat));
        }
        if (!string.IsNullOrWhiteSpace(f.GovId))
        {
            var pat = $"%{f.GovId.Trim()}%";
            query = query.Where(i => i.GovId != null && EF.Functions.Like(i.GovId, pat));
        }
        if (!string.IsNullOrWhiteSpace(f.SourceInvoiceCode))
        {
            var src = f.SourceInvoiceCode.Trim().ToUpperInvariant();
            query = query.Where(i => i.SourceInvoiceCode == src);
        }
        if (!string.IsNullOrWhiteSpace(f.InvoiceCode))
        {
            var pat = $"%{f.InvoiceCode.Trim()}%";
            query = query.Where(i => i.InvoiceCode != null && EF.Functions.Like(i.InvoiceCode, pat));
        }
        if (!string.IsNullOrWhiteSpace(f.FlagCktm))
        {
            var fc = f.FlagCktm.Trim();
            query = query.Where(i => i.FlagCktm == fc);
        }
        if (!string.IsNullOrWhiteSpace(f.Q))
        {
            var pat = $"%{f.Q.Trim()}%";
            query = query.Where(i =>
                EF.Functions.Like(i.No, pat) ||
                EF.Functions.Like(i.Symbol, pat) ||
                EF.Functions.Like(i.BuyerName, pat) ||
                (i.BuyerMst != null && EF.Functions.Like(i.BuyerMst, pat)) ||
                (i.InvoiceCode != null && EF.Functions.Like(i.InvoiceCode, pat)) ||
                (i.TctCode != null && EF.Functions.Like(i.TctCode, pat)) ||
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
        if (existing.IsLocked)
            return (false, "ERR_INVOICE_LOCKED: Kỳ kê khai hóa đơn đã khóa, không thể chỉnh sửa.", null);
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
        if (inv.IsLocked)
            return (false, "ERR_INVOICE_LOCKED: Hóa đơn thuộc kỳ kê khai đã khóa, không thể ký số.", null);
        if (inv.Status != InvoiceStatus.Draft)
            return (false, "ERR_INVOICE_SIGNED: Trạng thái hóa đơn không hợp lệ! Chỉ ký điện tử hóa đơn Nháp (PENDING/Draft).", null);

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

    // ===== Wave 3: Invoice_Invoice/Index.cshtml actions =====
    public async Task<(bool ok, string msg, Invoice? inv)> ProvideInvoiceNoAsync(int id, string? actor = null)
    {
        var inv = await db.Invoices.Include(i => i.Nnt).Include(i => i.Details).FirstOrDefaultAsync(i => i.Id == id);
        if (inv == null) return (false, "Không tìm thấy hóa đơn.", null);
        if (inv.IsLocked) return (false, "ERR_INVOICE_LOCKED: Kỳ kê khai đã khóa, không thể cấp số.", null);
        if (inv.Status != InvoiceStatus.Draft) return (false, "ERR_INVOICE_SIGNED: Chỉ cấp số cho hóa đơn Nháp (PENDING).", null);
        if (string.IsNullOrWhiteSpace(inv.No))
        {
            var count = await db.Invoices.CountAsync(i => i.NntId == inv.NntId && i.No != "");
            inv.No = (count + 1).ToString("D8");
        }
        inv.LogLuDTimeUtc = DateTime.UtcNow;
        inv.LogLuBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim();
        await db.SaveChangesAsync();
        return (true, $"Đã cấp số hóa đơn: {inv.No}", inv);
    }

    public async Task<(bool ok, string msg)> DeleteDraftInvoiceAsync(int id, string? actor = null)
    {
        var inv = await db.Invoices.Include(i => i.Details).FirstOrDefaultAsync(i => i.Id == id);
        if (inv == null) return (false, "Không tìm thấy hóa đơn.");
        if (inv.IsLocked) return (false, "ERR_INVOICE_LOCKED: Hóa đơn thuộc kỳ kê khai đã khóa, không thể xóa.");
        if (inv.Status != InvoiceStatus.Draft)
            return (false, "ERR_INVOICE_SIGNED: Hóa đơn đã ký/phát hành không thể xóa trực tiếp, hãy lập hóa đơn thay thế/điều chỉnh.");
        db.Invoices.Remove(inv);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa hóa đơn nháp {inv.Symbol}-{inv.No}.");
    }

    public async Task<(bool ok, string msg, Invoice? inv)> SetInvoiceLockAsync(int id, bool isLocked, string? actor = null)
    {
        var inv = await db.Invoices.Include(i => i.Nnt).Include(i => i.Details).FirstOrDefaultAsync(i => i.Id == id);
        if (inv == null) return (false, "Không tìm thấy hóa đơn.", null);
        inv.IsLocked = isLocked;
        inv.LogLuDTimeUtc = DateTime.UtcNow;
        inv.LogLuBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim();
        await db.SaveChangesAsync();
        return (true, isLocked ? "Đã khóa hóa đơn." : "Đã mở khóa hóa đơn.", inv);
    }

    // ===== Wave 3: Mst_NNT/Update.cshtml (partial-safe, không wipe cột khi partial PUT, + LIVE WAS_Mst_NNT_Update_New20250527) =====
    public async Task<(bool ok, string msg, Nnt? nnt)> UpdateNntProfileAsync(int id, NntProfileInput input, bool requireFullFields = false, string? actor = null)
    {
        var n = await db.Nnts.FirstOrDefaultAsync(x => x.Id == id);
        if (n == null) return (false, "ERR_NNT_NOT_FOUND: Không tìm thấy doanh nghiệp (Mst_NNT).", null);

        // Guard không cho phép sửa MST (Mst_NNT/Update.cshtml:107 disabled-fix)
        if (!string.IsNullOrWhiteSpace(input.Mst) && !string.Equals(input.Mst.Trim(), n.Mst, StringComparison.OrdinalIgnoreCase))
            return (false, "ERR_UNAUTHORIZED_UPDATE: Không được phép thay đổi Mã số thuế (MST).", null);

        // Guard LIVE WAS_Mst_NNT_Update_New20250527 (Master.cs:26100-26135)
        if (input.DateOfBirth.HasValue && input.DateOfBirth.Value > DateTime.Now)
            return (false, "Mst_NNT_Update_InvalidDateOfBirth: Ngày sinh không được lớn hơn ngày hiện tại!", null);

        if (input.Gender != null)
        {
            var g = input.Gender.Trim();
            if (string.IsNullOrEmpty(g))
                return (false, "Mst_NNT_Update_GenderIsEmpty: Giới tính không được trống!", null);
            if (g != "0" && g != "1")
                return (false, "Mst_NNT_Update_InvalidGender: Giới tính phải là 0 (Nữ) hoặc 1 (Nam)!", null);
            n.Gender = g;
        }
        else if (requireFullFields && string.IsNullOrWhiteSpace(n.Gender))
        {
            return (false, "Mst_NNT_Update_GenderIsEmpty: Giới tính không được trống!", null);
        }

        if (input.Email != null)
        {
            var em = input.Email.Trim();
            if (requireFullFields && string.IsNullOrWhiteSpace(em))
                return (false, "ERR_EMAIL_INVALID: Email liên hệ không được trống!", null);
            if (!string.IsNullOrEmpty(em) && !_emailRegex.IsMatch(em))
                return (false, "ERR_EMAIL_INVALID: Email liên hệ không đúng định dạng!", null);
            if (!string.IsNullOrEmpty(em)) n.Email = em;
        }

        if (requireFullFields)
        {
            var nameVal = input.Name ?? n.Name;
            var addrVal = input.Address ?? n.Address;
            var presVal = input.PresentBy ?? input.DirectorName ?? n.PresentBy;
            if (string.IsNullOrWhiteSpace(nameVal)) return (false, "Mst_NNT_Update_InvalidNNTFullName: Tên doanh nghiệp không được trống!", null);
            if (string.IsNullOrWhiteSpace(addrVal)) return (false, "Mst_NNT_Update_InvalidNNTAddress: Địa chỉ không được trống!", null);
            if (string.IsNullOrWhiteSpace(presVal)) return (false, "Mst_NNT_Update_InvalidPresentBy: Người đại diện (Giám đốc) không được trống!", null);
        }
        else
        {
            if (input.Name != null && string.IsNullOrWhiteSpace(input.Name))
                return (false, "Mst_NNT_Update_InvalidNNTFullName: Tên doanh nghiệp không được trống!", null);
            if (input.Address != null && string.IsNullOrWhiteSpace(input.Address))
                return (false, "Mst_NNT_Update_InvalidNNTAddress: Địa chỉ không được trống!", null);
        }

        // Chỉ cập nhật các trường được gửi lên (non-null) → bảo toàn tuyệt đối cột cũ khi partial update
        if (input.Name != null) n.Name = input.Name.Trim();
        if (input.ShortName != null) n.ShortName = NullIfBlank(input.ShortName) ?? n.ShortName;
        if (input.TradeName != null) n.TradeName = NullIfBlank(input.TradeName);
        if (input.Address != null) n.Address = input.Address.Trim();
        if (input.ProvinceCode != null) n.ProvinceCode = NullIfBlank(input.ProvinceCode);
        if (input.DistrictCode != null) n.DistrictCode = NullIfBlank(input.DistrictCode);
        if (input.WardCode != null) n.WardCode = NullIfBlank(input.WardCode);
        if (input.GovTaxId != null) n.GovTaxId = NullIfBlank(input.GovTaxId);

        var director = input.PresentBy ?? input.DirectorName;
        if (director != null) n.PresentBy = NullIfBlank(director);
        if (input.NntPosition != null) n.NntPosition = NullIfBlank(input.NntPosition);
        if (input.ChiefAccountant != null) n.ChiefAccountant = NullIfBlank(input.ChiefAccountant);
        if (input.PresentIdNo != null) n.PresentIdNo = NullIfBlank(input.PresentIdNo);
        if (input.PresentIdType != null) n.PresentIdType = NullIfBlank(input.PresentIdType);
        if (input.DateOfBirth.HasValue) n.DateOfBirth = input.DateOfBirth;

        var certNo = input.CertificateNo ?? input.BusinessRegNo;
        if (input.BusinessRegNo != null) n.BusinessRegNo = NullIfBlank(input.BusinessRegNo);
        if (input.CertificateNo != null) n.CertificateNo = NullIfBlank(input.CertificateNo);
        else if (input.BusinessRegNo != null && string.IsNullOrWhiteSpace(n.CertificateNo)) n.CertificateNo = NullIfBlank(certNo);
        if (input.IssueDate.HasValue) n.IssueDate = input.IssueDate;
        if (input.IssueBy != null) n.IssueBy = NullIfBlank(input.IssueBy);

        if (input.NntMobile != null) n.NntMobile = NullIfBlank(input.NntMobile);
        if (input.NntPhone != null) n.NntPhone = NullIfBlank(input.NntPhone);
        if (input.NntFax != null) n.NntFax = NullIfBlank(input.NntFax);
        if (input.ContactName != null) n.ContactName = NullIfBlank(input.ContactName);
        if (input.ContactPhone != null) n.ContactPhone = NullIfBlank(input.ContactPhone);
        if (input.Website != null) n.Website = NullIfBlank(input.Website);
        if (input.AccNo != null) n.AccNo = NullIfBlank(input.AccNo);
        if (input.AccHolder != null) n.AccHolder = NullIfBlank(input.AccHolder);
        if (input.BankName != null) n.BankName = NullIfBlank(input.BankName);
        if (input.BizType != null) n.BizType = NullIfBlank(input.BizType);
        if (input.BizFieldCode != null) n.BizFieldCode = NullIfBlank(input.BizFieldCode);
        if (input.BizSizeCode != null) n.BizSizeCode = NullIfBlank(input.BizSizeCode);
        if (input.DlCode != null) n.DlCode = NullIfBlank(input.DlCode) ?? n.DlCode;
        if (input.MstTctnOut != null) n.MstTctnOut = NullIfBlank(input.MstTctnOut);
        if (input.MstTctnIn != null) n.MstTctnIn = NullIfBlank(input.MstTctnIn);
        if (input.Remark != null) n.Remark = NullIfBlank(input.Remark);
        if (input.FlagActive != null) n.FlagActive = input.FlagActive.Trim() == "0" ? "0" : "1";

        n.LogLuDTimeUtc = DateTime.UtcNow;
        n.LogLuBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim();
        await db.SaveChangesAsync();
        return (true, "Đã cập nhật thông tin NNT (Mst_NNT/Update).", n);
    }

    public async Task<(bool ok, string msg, Nnt? nnt)> LockNntAsync(int id, bool locked, string? actor = null)
    {
        var n = await db.Nnts.FirstOrDefaultAsync(x => x.Id == id);
        if (n == null) return (false, "ERR_NNT_NOT_FOUND: Không tìm thấy doanh nghiệp.", null);
        n.FlagActive = locked ? "0" : "1";
        n.LogLuDTimeUtc = DateTime.UtcNow;
        n.LogLuBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim();
        await db.SaveChangesAsync();
        return (true, locked ? $"Đã khóa tài khoản NNT {n.Mst}." : $"Đã mở khóa tài khoản NNT {n.Mst}.", n);
    }

    public Task<List<NntCks>> GetNntCksAsync(int nntId)
        => db.NntCks.Where(c => c.NntId == nntId).OrderByDescending(c => c.Id).ToListAsync();

    public async Task<(bool ok, string msg, NntCks? cks)> AddNntCksAsync(int nntId, NntCks input)
    {
        var n = await db.Nnts.FirstOrDefaultAsync(x => x.Id == nntId);
        if (n == null) return (false, "ERR_NNT_NOT_FOUND: Không tìm thấy doanh nghiệp.", null);
        if (string.IsNullOrWhiteSpace(input.CaNumber)) return (false, "Số seri chứng thư số (CANumber) không được trống.", null);
        var ca = input.CaNumber.Trim();
        if (await db.NntCks.AnyAsync(c => c.NntId == nntId && c.CaNumber == ca))
            return (false, $"Chứng thư số {ca} đã tồn tại cho đơn vị này.", null);

        var entity = new NntCks
        {
            NntId = nntId,
            CaNumber = ca,
            CaOrg = NullIfBlank(input.CaOrg),
            Subject = NullIfBlank(input.Subject),
            CaEffDTimeUtcStart = NullIfBlank(input.CaEffDTimeUtcStart),
            CaEffDTimeUtcEnd = NullIfBlank(input.CaEffDTimeUtcEnd),
            FlagActive = input.FlagActive == "0" ? "0" : "1"
        };
        db.NntCks.Add(entity);
        n.CaNumber = ca;
        n.CaOrg = entity.CaOrg ?? n.CaOrg;
        n.CaEffDTimeUtcStart = entity.CaEffDTimeUtcStart ?? n.CaEffDTimeUtcStart;
        n.CaEffDTimeUtcEnd = entity.CaEffDTimeUtcEnd ?? n.CaEffDTimeUtcEnd;
        await db.SaveChangesAsync();
        return (true, "Đã thêm chứng thư số (Mst_OrgCKS).", entity);
    }

    public async Task<(bool ok, string msg, NntCks? cks)> UpdateNntCksAsync(int nntId, int cksId, NntCks input)
    {
        var cks = await db.NntCks.FirstOrDefaultAsync(c => c.Id == cksId && c.NntId == nntId);
        if (cks == null) return (false, "Không tìm thấy chứng thư số.", null);
        if (!string.IsNullOrWhiteSpace(input.CaOrg)) cks.CaOrg = input.CaOrg.Trim();
        if (input.Subject != null) cks.Subject = NullIfBlank(input.Subject);
        if (input.CaEffDTimeUtcStart != null) cks.CaEffDTimeUtcStart = NullIfBlank(input.CaEffDTimeUtcStart);
        if (input.CaEffDTimeUtcEnd != null) cks.CaEffDTimeUtcEnd = NullIfBlank(input.CaEffDTimeUtcEnd);
        if (!string.IsNullOrWhiteSpace(input.FlagActive)) cks.FlagActive = input.FlagActive == "0" ? "0" : "1";
        cks.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return (true, "Đã cập nhật chứng thư số.", cks);
    }

    public async Task<(bool ok, string msg)> DeleteNntCksAsync(int nntId, int cksId)
    {
        var cks = await db.NntCks.FirstOrDefaultAsync(c => c.Id == cksId && c.NntId == nntId);
        if (cks == null) return (false, "Không tìm thấy chứng thư số.");
        db.NntCks.Remove(cks);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa chứng thư số {cks.CaNumber}.");
    }

    // ===== Wave 3: Register/Create.cshtml (Đăng ký chuẩn NNT + tài khoản + đơn hàng HDDT) =====
    public async Task<(bool ok, string msg, NetworkRegistration? reg)> CreateStandardRegistrationAsync(
        Nnt nntInput, NetworkRegistration regInput, string? password, string? confirmPassword, string? actor = null)
    {
        var packageIds = NullIfBlank(regInput.PackageIds);
        if (string.IsNullOrWhiteSpace(packageIds))
            return (false, "ERR_PACKAGE_REQUIRED: Vui lòng chọn ít nhất 1 gói dịch vụ (PackageIds)!", null);

        var dlCode = NullIfBlank(nntInput.DlCode) ?? NullIfBlank(regInput.DlCode) ?? "idocNet";
        var (mstOk, _) = ValidateMstChecksum(nntInput.Mst);
        if (!mstOk)
            return (false, "ERR_TAXCODE_INVALID: Mã số thuế không đúng định dạng hoặc sai checksum Mod 11!", null);

        var mst = nntInput.Mst!.Trim();
        if (await db.Nnts.AnyAsync(x => x.Mst == mst))
            return (false, $"ERR_TAXCODE_EXISTS: MST {mst} đã tồn tại trên hệ thống.", null);

        if (string.IsNullOrWhiteSpace(nntInput.Name)) return (false, "Tên doanh nghiệp (NNTFullName) không được trống!", null);
        var shortName = NullIfBlank(nntInput.ShortName) ?? NullIfBlank(regInput.ShortName) ?? mst;
        if (string.IsNullOrWhiteSpace(nntInput.Address)) return (false, "Địa chỉ trụ sở (NNTAddress) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.PresentBy)) return (false, "Người đại diện pháp luật (PresentBy) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.ProvinceCode)) return (false, "Tỉnh/Thành phố (ProvinceCode) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.DistrictCode)) return (false, "Quận/Huyện/Phường (DistrictCode) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.GovTaxId)) return (false, "Cơ quan thuế quản lý (GovTaxID) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.ContactName)) return (false, "Người liên hệ (ContactName) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.ContactPhone)) return (false, "Điện thoại liên hệ (ContactPhone) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.Email) || !_emailRegex.IsMatch(nntInput.Email.Trim()))
            return (false, "ERR_EMAIL_INVALID: Email liên hệ không hợp lệ!", null);

        if (!string.IsNullOrEmpty(password))
        {
            if (password.Trim().Length < 6)
                return (false, "Mật khẩu đăng ký phải có ít nhất 6 ký tự!", null);
            if (!string.IsNullOrEmpty(confirmPassword) && password != confirmPassword)
                return (false, "Nhập lại mật khẩu không khớp!", null);
        }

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
            NntPosition = NullIfBlank(nntInput.NntPosition) ?? "Giám đốc",
            PresentIdNo = NullIfBlank(nntInput.PresentIdNo),
            PresentIdType = NullIfBlank(nntInput.PresentIdType) ?? "CCCD",
            DateOfBirth = nntInput.DateOfBirth,
            Gender = NullIfBlank(nntInput.Gender),
            Address = nntInput.Address.Trim(),
            ProvinceCode = nntInput.ProvinceCode.Trim(),
            DistrictCode = nntInput.DistrictCode.Trim(),
            GovTaxId = nntInput.GovTaxId.Trim(),
            NntMobile = NullIfBlank(nntInput.NntMobile) ?? nntInput.ContactPhone.Trim(),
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

        var totalAmt = regInput.TotalAmount < 0 ? 0m : regInput.TotalAmount;
        var discountAmt = regInput.DiscountAmount < 0 ? 0m : regInput.DiscountAmount;
        var actualAmt = Math.Max(0m, totalAmt - discountAmt);
        var payCode = string.IsNullOrWhiteSpace(regInput.PaymentCode)
            ? $"REG{DateTime.UtcNow:yyyyMMddHHmmss}{_rng.Next(100, 999)}"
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
            RegistrationType = "CREATE",
            PackageIds = packageIds,
            QtyLicense = qtyLic,
            DiscountCode = NullIfBlank(regInput.DiscountCode),
            DiscountAmount = discountAmt,
            TotalAmount = totalAmt,
            TotalAmountActual = actualAmt,
            PaymentCode = payCode,
            OrderStatus = string.IsNullOrWhiteSpace(regInput.OrderStatus) ? "PENDING" : regInput.OrderStatus.Trim().ToUpperInvariant(),
            UserCode = NullIfBlank(regInput.UserCode) ?? nnt.Email,
            UserFullName = NullIfBlank(regInput.UserFullName) ?? nnt.ContactName,
            IsUseCode = regInput.IsUseCode,
            PaymentMethod = NullIfBlank(regInput.PaymentMethod) ?? "VNPAY",
            ContractStartDate = regInput.ContractStartDate ?? DateTime.Today,
            ContractEndDate = regInput.ContractEndDate ?? DateTime.Today.AddYears(1),
            AgencyTaxCode = NullIfBlank(regInput.AgencyTaxCode),
            PartnerCode = NullIfBlank(regInput.PartnerCode),
            Remark = NullIfBlank(regInput.Remark) ?? $"Đăng ký sử dụng HĐĐT — MST {nnt.Mst}"
        };
        db.NetworkRegistrations.Add(reg);
        db.Messages.Add(new TranMessage
        {
            NntId = nnt.Id,
            Type = MsgType.RegisterNnt,
            Dir = MsgDir.Out,
            Code = "100",
            Text = $"Register/Create MST {nnt.Mst} — Mã đơn hàng {payCode}, IsUseCode={reg.IsUseCode}"
        });
        await db.SaveChangesAsync();
        reg.Nnt = nnt;
        return (true, $"Đăng ký sử dụng dịch vụ HĐĐT thành công. Mã đơn hàng: {payCode}", reg);
    }

    // ===== Wave 3: Register/CreateMaster.cshtml (Đăng ký gói Master / Khách hàng lớn) =====
    public Task<List<MasterRegistration>> MastersAsync(string? q = null)
    {
        var query = db.MasterRegistrations.Include(m => m.SubAccounts).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{q.Trim()}%";
            query = query.Where(m =>
                EF.Functions.Like(m.MasterCode, pat) ||
                EF.Functions.Like(m.MasterName, pat) ||
                EF.Functions.Like(m.MasterTaxCode, pat) ||
                EF.Functions.Like(m.ContractNo, pat));
        }
        return query.OrderByDescending(m => m.Id).ToListAsync();
    }

    public Task<MasterRegistration?> GetMasterAsync(int id)
        => db.MasterRegistrations.Include(m => m.SubAccounts).FirstOrDefaultAsync(m => m.Id == id);

    public async Task<(bool ok, string msg, MasterRegistration? master)> CreateMasterAsync(
        MasterRegistration input, List<MasterSubAccount>? subs, string? actor = null)
    {
        if (string.IsNullOrWhiteSpace(input.MasterName))
            return (false, "Tên đơn vị Master không được trống!", null);
        var (mstOk, _) = ValidateMstChecksum(input.MasterTaxCode);
        if (!mstOk)
            return (false, "ERR_TAXCODE_INVALID: MST Master không hợp lệ theo checksum Mod 11!", null);
        if (string.IsNullOrWhiteSpace(input.ContractNo))
            return (false, "Số hợp đồng Master (ContractNo) không được trống!", null);
        if (input.TotalAllocatedInvoices <= 0)
            return (false, "Tổng số hóa đơn phân bổ (TotalAllocatedInvoices) phải > 0!", null);
        if (input.PricePerInvoice < 0)
            return (false, "Đơn giá / hóa đơn không được âm!", null);

        var contractDate = input.ContractDate == default ? DateTime.Today : input.ContractDate.Date;
        var expiryDate = input.ExpiryDate == default ? contractDate.AddYears(1) : input.ExpiryDate.Date;
        if (expiryDate < contractDate || expiryDate < DateTime.Today)
            return (false, "ERR_CONTRACT_EXPIRED: Ngày hết hạn hợp đồng Master không hợp lệ hoặc đã hết hạn!", null);

        var (subOk, subErr, cleanSubs) = ValidateMasterSubAccounts(subs, input.TotalAllocatedInvoices);
        if (!subOk) return (false, subErr, null);

        var masterCode = string.IsNullOrWhiteSpace(input.MasterCode)
            ? $"MST{DateTime.UtcNow:yyyyMMddHHmmss}{_rng.Next(10, 99)}"
            : input.MasterCode.Trim();
        if (await db.MasterRegistrations.AnyAsync(m => m.MasterCode == masterCode))
            return (false, $"Mã hồ sơ Master {masterCode} đã tồn tại.", null);

        var entity = new MasterRegistration
        {
            MasterCode = masterCode,
            MasterName = input.MasterName.Trim(),
            MasterTaxCode = input.MasterTaxCode.Trim(),
            ContractNo = input.ContractNo.Trim(),
            ContractDate = contractDate,
            ExpiryDate = expiryDate,
            TotalAllocatedInvoices = input.TotalAllocatedInvoices,
            PricePerInvoice = input.PricePerInvoice,
            TotalAmount = Math.Round(input.TotalAllocatedInvoices * input.PricePerInvoice, 2),
            DlCode = NullIfBlank(input.DlCode) ?? "idocNet",
            Address = NullIfBlank(input.Address),
            ContactName = NullIfBlank(input.ContactName),
            ContactPhone = NullIfBlank(input.ContactPhone),
            ContactEmail = NullIfBlank(input.ContactEmail),
            PackageIds = NullIfBlank(input.PackageIds) ?? "TVAN_MASTER",
            PaymentMethod = NullIfBlank(input.PaymentMethod) ?? "BANK",
            Status = string.IsNullOrWhiteSpace(input.Status) ? "PENDING" : input.Status.Trim().ToUpperInvariant(),
            Remark = NullIfBlank(input.Remark),
            CreateBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim(),
            SubAccounts = cleanSubs
        };
        db.MasterRegistrations.Add(entity);
        await db.SaveChangesAsync();
        return (true, $"Đã tạo hồ sơ Master {entity.MasterCode} thành công!", entity);
    }

    public async Task<(bool ok, string msg, MasterRegistration? master)> UpdateMasterAsync(int id, MasterUpdateInput input, string? actor = null)
    {
        var existing = await db.MasterRegistrations.Include(m => m.SubAccounts).FirstOrDefaultAsync(m => m.Id == id);
        if (existing == null) return (false, "Không tìm thấy hồ sơ Master.", null);

        var newQuota = input.TotalAllocatedInvoices ?? existing.TotalAllocatedInvoices;
        var newPrice = input.PricePerInvoice ?? existing.PricePerInvoice;
        var newContractDate = input.ContractDate ?? existing.ContractDate;
        var newExpiryDate = input.ExpiryDate ?? existing.ExpiryDate;
        if (newQuota <= 0) return (false, "Tổng số hóa đơn phân bổ phải > 0.", null);
        if (newPrice < 0) return (false, "Đơn giá không được âm.", null);
        if (newExpiryDate < newContractDate) return (false, "ERR_CONTRACT_EXPIRED: Ngày hết hạn phải >= ngày hợp đồng.", null);

        if (input.SubAccounts != null)
        {
            var (subOk, subErr, cleanSubs) = ValidateMasterSubAccounts(input.SubAccounts, newQuota);
            if (!subOk) return (false, subErr, null);
            if (existing.SubAccounts.Count > 0) db.MasterSubAccounts.RemoveRange(existing.SubAccounts);
            existing.SubAccounts = cleanSubs;
        }
        else if (existing.SubAccounts.Sum(s => s.AssignedQuota) > newQuota)
        {
            return (false, "ERR_QUOTA_EXCEEDED: Tổng hạn mức đã cấp cho công ty con vượt quá hạn mức Master mới!", null);
        }

        if (input.MasterName != null) existing.MasterName = input.MasterName.Trim();
        if (input.ContractNo != null) existing.ContractNo = input.ContractNo.Trim();
        existing.ContractDate = newContractDate;
        existing.ExpiryDate = newExpiryDate;
        existing.TotalAllocatedInvoices = newQuota;
        existing.PricePerInvoice = newPrice;
        existing.TotalAmount = Math.Round(newQuota * newPrice, 2);
        if (input.DlCode != null) existing.DlCode = NullIfBlank(input.DlCode);
        if (input.Address != null) existing.Address = NullIfBlank(input.Address);
        if (input.ContactName != null) existing.ContactName = NullIfBlank(input.ContactName);
        if (input.ContactPhone != null) existing.ContactPhone = NullIfBlank(input.ContactPhone);
        if (input.ContactEmail != null) existing.ContactEmail = NullIfBlank(input.ContactEmail);
        if (input.PackageIds != null) existing.PackageIds = NullIfBlank(input.PackageIds);
        if (input.PaymentMethod != null) existing.PaymentMethod = NullIfBlank(input.PaymentMethod);
        if (input.Status != null) existing.Status = input.Status.Trim().ToUpperInvariant();
        if (input.Remark != null) existing.Remark = NullIfBlank(input.Remark);
        existing.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật hồ sơ Master {existing.MasterCode}.", existing);
    }

    private static (bool ok, string err, List<MasterSubAccount> clean) ValidateMasterSubAccounts(List<MasterSubAccount>? subs, int totalQuota)
    {
        var clean = new List<MasterSubAccount>();
        if (subs == null || subs.Count == 0) return (true, "", clean);

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int sumQuota = 0;
        foreach (var s in subs)
        {
            if (string.IsNullOrWhiteSpace(s.SubTaxCode) && string.IsNullOrWhiteSpace(s.SubCompanyName)) continue;
            var (mstOk, _) = ValidateMstChecksum(s.SubTaxCode);
            if (!mstOk) return (false, $"ERR_TAXCODE_INVALID: MST công ty con '{s.SubTaxCode}' không hợp lệ!", clean);
            var tax = s.SubTaxCode.Trim();
            if (!seen.Add(tax)) return (false, $"Trùng MST công ty con: {tax}.", clean);
            if (string.IsNullOrWhiteSpace(s.SubCompanyName)) return (false, $"Tên công ty con cho MST {tax} không được trống.", clean);
            if (s.AssignedQuota <= 0) return (false, $"Hạn mức phân bổ cho MST {tax} phải > 0.", clean);
            sumQuota += s.AssignedQuota;
            clean.Add(new MasterSubAccount
            {
                SubTaxCode = tax,
                SubCompanyName = s.SubCompanyName.Trim(),
                AssignedQuota = s.AssignedQuota,
                UsedQuota = Math.Max(0, s.UsedQuota),
                IsActive = s.IsActive,
                Remark = NullIfBlank(s.Remark)
            });
        }
        if (sumQuota > totalQuota)
            return (false, $"ERR_QUOTA_EXCEEDED: Tổng hạn mức phân bổ cho các công ty con ({sumQuota}) vượt quá tổng hạn mức Master ({totalQuota})!", clean);

        return (true, "", clean);
    }

    // ===== Wave 3: Invoice_TempInvoice/CreateReportbro.cshtml =====
    public Task<List<TempInvoice>> TempInvoicesAsync(string? q = null)
    {
        var query = db.TempInvoices.Include(t => t.Nnt).Include(t => t.Items.OrderBy(i => i.Idx)).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{q.Trim()}%";
            query = query.Where(t =>
                EF.Functions.Like(t.TInvoiceCode, pat) ||
                EF.Functions.Like(t.TInvoiceName, pat) ||
                EF.Functions.Like(t.Symbol, pat) ||
                (t.BatchNo != null && EF.Functions.Like(t.BatchNo, pat)));
        }
        return query.OrderByDescending(t => t.Id).ToListAsync();
    }

    public Task<TempInvoice?> GetTempInvoiceAsync(int id)
        => db.TempInvoices.Include(t => t.Nnt).Include(t => t.Items.OrderBy(i => i.Idx)).FirstOrDefaultAsync(t => t.Id == id);

    public async Task<(bool ok, string msg, TempInvoice? temp)> CreateTempInvoiceAsync(
        TempInvoice input, List<TempInvoiceItem>? items, string? actor = null)
    {
        if (string.IsNullOrWhiteSpace(input.TInvoiceName))
            return (false, "Tên mẫu hóa đơn / bảng kê tạm (TInvoiceName) không được trống!", null);

        var code = string.IsNullOrWhiteSpace(input.TInvoiceCode)
            ? $"RB_{DateTime.UtcNow:yyyyMMddHHmmss}_{_rng.Next(10, 99)}"
            : input.TInvoiceCode.Trim();
        if (await db.TempInvoices.AnyAsync(t => t.TInvoiceCode == code))
            return (false, $"Mã mẫu hóa đơn {code} đã tồn tại.", null);

        var startNo = input.StartInvoiceNo > 0 ? input.StartInvoiceNo : 1;
        var endNo = input.EndInvoiceNo > 0 ? input.EndInvoiceNo : 1000;
        if (startNo > endNo)
            return (false, "Số hóa đơn bắt đầu không được lớn hơn số kết thúc.", null);

        var (okItems, itemErr, cleanItems, sumNoVat, sumVat, sumTotal) = BuildTempInvoiceItems(items);
        if (!okItems) return (false, itemErr, null);

        var entity = new TempInvoice
        {
            NntId = input.NntId,
            TInvoiceCode = code,
            TInvoiceName = input.TInvoiceName.Trim(),
            InvoiceType = string.IsNullOrWhiteSpace(input.InvoiceType) ? "01GTKT" : input.InvoiceType.Trim(),
            FormNo = string.IsNullOrWhiteSpace(input.FormNo) ? "1" : input.FormNo.Trim(),
            Symbol = string.IsNullOrWhiteSpace(input.Symbol) ? "1C" + DateTime.Today.ToString("yy") + "TAA" : input.Symbol.Trim(),
            InvoiceTGroupCode = string.IsNullOrWhiteSpace(input.InvoiceTGroupCode) ? "INVOICETEMGROUP_CUSTOMIZE" : input.InvoiceTGroupCode.Trim(),
            BatchNo = NullIfBlank(input.BatchNo) ?? $"BK-{DateTime.UtcNow:yyyyMMdd}-{_rng.Next(100, 999)}",
            StartInvoiceNo = startNo,
            EndInvoiceNo = endNo,
            LastInvoiceNo = Math.Max(0, input.LastInvoiceNo),
            QtyUsed = Math.Max(0, input.QtyUsed),
            QtyCancel = Math.Max(0, input.QtyCancel),
            QtyRemain = Math.Max(0, endNo - startNo + 1 - input.QtyUsed - input.QtyCancel),
            FlagCqtCode = string.IsNullOrWhiteSpace(input.FlagCqtCode) ? "C" : input.FlagCqtCode.Trim().ToUpperInvariant(),
            FlagStyleComma = string.IsNullOrWhiteSpace(input.FlagStyleComma) ? "0" : input.FlagStyleComma.Trim(),
            FlagActive = input.FlagActive == "0" ? "0" : "1",
            Status = string.IsNullOrWhiteSpace(input.Status) ? "DRAFT" : input.Status.Trim().ToUpperInvariant(),
            ReportbroJson = NullIfBlank(input.ReportbroJson),
            TotalAmountWithoutVat = sumNoVat,
            TotalVatAmount = sumVat,
            TotalAmount = sumTotal,
            Note = NullIfBlank(input.Note),
            CreateBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim(),
            Items = cleanItems
        };
        db.TempInvoices.Add(entity);
        await db.SaveChangesAsync();
        return (true, $"Đã lưu mẫu ReportBro & bảng kê tạm {entity.TInvoiceCode}.", entity);
    }

    public async Task<(bool ok, string msg, TempInvoice? temp)> UpdateTempInvoiceAsync(int id, TempInvoiceUpdateInput input, string? actor = null)
    {
        var existing = await db.TempInvoices.Include(t => t.Items).FirstOrDefaultAsync(t => t.Id == id);
        if (existing == null) return (false, "Không tìm thấy mẫu hóa đơn / bảng kê tạm.", null);

        var startNo = input.StartInvoiceNo ?? existing.StartInvoiceNo;
        var endNo = input.EndInvoiceNo ?? existing.EndInvoiceNo;
        if (startNo > endNo) return (false, "Số bắt đầu không được lớn hơn số kết thúc.", null);

        if (input.Items != null)
        {
            var (okItems, itemErr, cleanItems, sumNoVat, sumVat, sumTotal) = BuildTempInvoiceItems(input.Items);
            if (!okItems) return (false, itemErr, null);
            if (existing.Items.Count > 0) db.TempInvoiceItems.RemoveRange(existing.Items);
            existing.Items = cleanItems;
            existing.TotalAmountWithoutVat = sumNoVat;
            existing.TotalVatAmount = sumVat;
            existing.TotalAmount = sumTotal;
        }

        if (input.NntId.HasValue) existing.NntId = input.NntId;
        if (input.TInvoiceName != null) existing.TInvoiceName = input.TInvoiceName.Trim();
        if (input.InvoiceType != null) existing.InvoiceType = input.InvoiceType.Trim();
        if (input.FormNo != null) existing.FormNo = input.FormNo.Trim();
        if (input.Symbol != null) existing.Symbol = input.Symbol.Trim();
        if (input.InvoiceTGroupCode != null) existing.InvoiceTGroupCode = input.InvoiceTGroupCode.Trim();
        if (input.BatchNo != null) existing.BatchNo = NullIfBlank(input.BatchNo);
        existing.StartInvoiceNo = startNo;
        existing.EndInvoiceNo = endNo;
        existing.QtyRemain = Math.Max(0, endNo - startNo + 1 - existing.QtyUsed - existing.QtyCancel);
        if (input.FlagCqtCode != null) existing.FlagCqtCode = input.FlagCqtCode.Trim().ToUpperInvariant();
        if (input.FlagStyleComma != null) existing.FlagStyleComma = input.FlagStyleComma.Trim();
        if (input.FlagActive != null) existing.FlagActive = input.FlagActive == "0" ? "0" : "1";
        if (input.Status != null) existing.Status = input.Status.Trim().ToUpperInvariant();
        if (input.ReportbroJson != null) existing.ReportbroJson = NullIfBlank(input.ReportbroJson);
        if (input.Note != null) existing.Note = NullIfBlank(input.Note);
        existing.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật mẫu ReportBro {existing.TInvoiceCode}.", existing);
    }

    private static (bool ok, string err, List<TempInvoiceItem> items, decimal sumNoVat, decimal sumVat, decimal sumTotal) BuildTempInvoiceItems(List<TempInvoiceItem>? raw)
    {
        var clean = new List<TempInvoiceItem>();
        decimal sumNoVat = 0m, sumVat = 0m, sumTotal = 0m;
        if (raw == null || raw.Count == 0) return (true, "", clean, 0m, 0m, 0m);

        int idx = 0;
        foreach (var r in raw)
        {
            if (string.IsNullOrWhiteSpace(r.ItemName) && string.IsNullOrWhiteSpace(r.ItemCode) && r.Quantity == 0 && r.UnitPrice == 0)
                continue;
            if (r.Quantity < 0)
                return (false, $"ERR_INVALID_QUANTITY: Số lượng dòng '{r.ItemName}' không được âm!", clean, 0, 0, 0);
            if (r.UnitPrice < 0)
                return (false, $"ERR_INVALID_UNITPRICE: Đơn giá dòng '{r.ItemName}' không được âm!", clean, 0, 0, 0);
            if (r.VatRate < 0)
                return (false, $"Thuế suất VAT dòng '{r.ItemName}' không được âm!", clean, 0, 0, 0);

            idx++;
            var amt = Math.Round(r.Quantity * r.UnitPrice, 2);
            var vat = Math.Round(amt * r.VatRate / 100m, 2);
            var tot = Math.Round(amt + vat, 2);
            sumNoVat += amt;
            sumVat += vat;
            sumTotal += tot;
            clean.Add(new TempInvoiceItem
            {
                Idx = idx,
                ItemCode = NullIfBlank(r.ItemCode),
                ItemName = string.IsNullOrWhiteSpace(r.ItemName) ? $"Hàng hóa #{idx}" : r.ItemName.Trim(),
                Unit = NullIfBlank(r.Unit),
                Quantity = r.Quantity,
                UnitPrice = r.UnitPrice,
                AmountWithoutVat = amt,
                VatRate = r.VatRate,
                VatAmount = vat,
                TotalAmount = tot,
                Note = NullIfBlank(r.Note)
            });
        }
        return (true, "", clean, Math.Round(sumNoVat, 2), Math.Round(sumVat, 2), Math.Round(sumTotal, 2));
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
