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
    public bool? IsProvide { get; set; }           // PENDING && InvoiceNo == null (Chờ cấp số)
    public bool? IsSign { get; set; }              // PENDING && InvoiceNo != null (Đã cấp số, chờ ký)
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
    public string? TctStatus { get; set; }
    public string? PackageCode { get; set; }
    public string? CaNumber { get; set; }
    public string? CaOrg { get; set; }
    public string? CaEffDTimeUtcStart { get; set; }
    public string? CaEffDTimeUtcEnd { get; set; }
    public string? Remark { get; set; }
    public string? FlagActive { get; set; }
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
    public DateTime? EffDateStart { get; set; }
    public string? ReportbroJson { get; set; }
    public string? Mst { get; set; }
    public string? NntName { get; set; }
    public string? NntAddress { get; set; }
    public string? NntPhone { get; set; }
    public string? NntFax { get; set; }
    public string? NntEmail { get; set; }
    public string? NntWebsite { get; set; }
    public string? NntAccNo { get; set; }
    public string? NntBankName { get; set; }
    public string? Note { get; set; }
}

// ===== Wave 4 Input DTOs (Partial-safe với nullable decimal?/int?/bool?) =====
public class PackageOrderCreateInput
{
    public string? TaxCode { get; set; }
    public int? PackageId { get; set; }
    public string? PackageCode { get; set; }
    public int Quantity { get; set; } = 1;
    public string? DiscountCode { get; set; }
    public decimal? DiscountAmount { get; set; }
    public string? PaymentMethod { get; set; }
    public bool PayImmediately { get; set; } = false;
    public string? InvoiceBuyerName { get; set; }
    public string? InvoiceBuyerTaxCode { get; set; }
    public string? InvoiceBuyerAddress { get; set; }
    public string? InvoiceBuyerEmail { get; set; }
    public string? Remark { get; set; }
}

public class DmsInvoiceFilter
{
    public string? TaxCode { get; set; }
    public string? InvoiceNo { get; set; }
    public string? BuyerName { get; set; }
    public int? Status { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
}

public class InvoiceTemplateConfigUpdateInput
{
    public string? SellerName { get; set; }
    public string? SellerAddress { get; set; }
    public string? SellerPhone { get; set; }
    public string? SellerBankAccount { get; set; }
    public string? TemplateName { get; set; }
    public string? InvoiceTemplate { get; set; }
    public string? InvoiceSeries { get; set; }
    public string? TemplateType { get; set; }
    public string? LogoPath { get; set; }
    public string? BackgroundFile { get; set; }
    public string? FooterNote { get; set; }
    public bool? IsDefault { get; set; }
    public bool? IsActive { get; set; }
}

public class InvoiceInputFilter
{
    public string? CustomerMst { get; set; }
    public string? Mst { get; set; }
    public string? NntFullName { get; set; }
    public string? FormNo { get; set; }
    public string? Sign { get; set; }
    public string? InvoiceNo { get; set; }
    public string? InvoiceCode { get; set; }
    public string? InvoiceStatus { get; set; }
    public DateTime? NgayHdFrom { get; set; }
    public DateTime? NgayHdTo { get; set; }
}

public class InvoiceInputUpdateInput
{
    public string? NntFullName { get; set; }
    public string? NntFullAddress { get; set; }
    public string? NntPhone { get; set; }
    public string? NntEmail { get; set; }
    public string? CustomerNntName { get; set; }
    public string? CustomerNntAddress { get; set; }
    public string? CustomerNntBuyerName { get; set; }
    public string? PaymentMethodCode { get; set; }
    public string? CurrencyCode { get; set; }
    public decimal? CurrencyRate { get; set; }
    public decimal? TotalValInvoice { get; set; }
    public decimal? TotalValVat { get; set; }
    public decimal? TotalValPmt { get; set; }
    public decimal? ValGoodsNotTaxable { get; set; }
    public decimal? ValGoodsNotChargeTax { get; set; }
    public decimal? ValGoodsVat5 { get; set; }
    public decimal? ValVat5 { get; set; }
    public decimal? ValGoodsVat8 { get; set; }
    public decimal? ValVat8 { get; set; }
    public decimal? ValGoodsVat10 { get; set; }
    public decimal? ValVat10 { get; set; }
    public string? InvoiceVerifyCqtCode { get; set; }
    public string? InvoiceStatus { get; set; }
    public string? EmailSend { get; set; }
    public string? Remark { get; set; }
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
    Task<(bool ok, string msg, NetworkRegistration? reg)> CreateMasterRegistrationAsync(Nnt nntInput, NetworkRegistration regInput, string? password, string? confirmPassword, string? actor = null);
    Task<(bool ok, string msg, NetworkRegistration? reg)> UpdateMasterRegistrationAsync(int id, string? paymentMethod, string? orderStatus, string? contactName, string? contactPhone, string? remark);
    Task<(bool ok, string msg, NetworkRegistration? reg)> PayMasterOrderAsync(int id, string? paymentMethod = null);
    Task<(bool ok, string msg, NetworkRegistration? reg)> DeferMasterOrderAsync(int id);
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
    Task<(bool ok, string msg, TempInvoice? temp)> CreateTempInvoiceAsync(TempInvoice input, string? actor = null);
    Task<(bool ok, string msg, TempInvoice? temp)> UpdateTempInvoiceAsync(int id, TempInvoiceUpdateInput input, string? actor = null);
    Task<(bool ok, string msg, TempInvoice? temp)> IssuedTempInvoiceAsync(int id, DateTime? effDateStart = null, string? actor = null);
    Task<(bool ok, string msg, TempInvoice? temp)> InActiveTempInvoiceAsync(int id, string flagActive = "0", string? actor = null);
    Task<(bool ok, string msg, TempInvoice? temp)> CancelTempInvoiceAsync(int id, string? cancelReason = null, string? actor = null);
    Task<string> BuildReportbroTemplateAsync(string? invoiceTGroupCode, int? nntId);
    // Wave 4
    Task<List<Org>> GetOrgsAsync();
    Task<(bool ok, string msg, NetworkRegistration? reg)> CreateNetworkNoCreateOrgAsync(Nnt nntInput, NetworkRegistration regInput, string? actor = null);
    Task<List<ServicePackage>> ServicePackagesAsync(bool activeOnly = false);
    Task<List<PackageOrder>> PackageOrdersAsync(string? taxCode = null, int? paymentStatus = null);
    Task<PackageOrder?> GetPackageOrderAsync(int id);
    Task<(bool ok, string msg, PackageOrder? order)> CreatePackageOrderAsync(PackageOrderCreateInput input, string? actor = null);
    Task<(bool ok, string msg, PackageOrder? order)> PayPackageOrderAsync(int orderId, string? paymentMethod = null, string? actor = null);
    Task<(bool ok, string msg, PackageOrder? order)> CancelPackageOrderAsync(int orderId, string? actor = null);
    Task<List<DmsInvoice>> DmsInvoicesAsync(DmsInvoiceFilter? filter = null);
    Task<DmsInvoice?> GetDmsInvoiceAsync(int id);
    Task<(bool ok, string msg, DmsInvoice? dms)> CreateDmsInvoiceAsync(DmsInvoice input, string? actor = null);
    Task<(bool ok, string msg, DmsInvoice? dms)> ApproveDmsInvoiceAsync(int id, string? actor = null);
    Task<(bool ok, string msg, DmsInvoice? dms)> RejectDmsInvoiceAsync(int id, string? reason, string? actor = null);
    Task<(bool ok, string msg, DmsInvoice? dms, Invoice? issued)> IssueDmsInvoiceAsync(int id, string? serialNumberCa = null, string? actor = null);
    Task<(int okCount, int failCount, List<string> messages)> BatchIssueDmsInvoicesAsync(List<int> ids, string? serialNumberCa = null, string? actor = null);
    Task<(bool ok, string msg)> DeleteDmsInvoiceAsync(int id, string? actor = null);
    Task<List<InvoiceTemplateConfig>> InvoiceTemplateConfigsAsync(string? invoiceTemplate = null, string? invoiceSeries = null, string? templateName = null, string? taxCode = null);
    Task<InvoiceTemplateConfig?> GetInvoiceTemplateConfigAsync(int id);
    Task<(bool ok, string msg, InvoiceTemplateConfig? tpl)> CreateInvoiceTemplateConfigAsync(InvoiceTemplateConfig input, string? actor = null);
    Task<(bool ok, string msg, InvoiceTemplateConfig? tpl)> UpdateInvoiceTemplateConfigAsync(int id, InvoiceTemplateConfigUpdateInput input, string? actor = null);
    Task<(bool ok, string msg, InvoiceTemplateConfig? tpl)> ActivateInvoiceTemplateConfigAsync(int id, bool setDefault = true, string? actor = null);
    Task<(bool ok, string msg)> DeleteInvoiceTemplateConfigAsync(int id);
    Task<List<InvoiceInput>> InvoiceInputsAsync(InvoiceInputFilter? filter = null);
    Task<InvoiceInput?> GetInvoiceInputAsync(int id);
    Task<(bool ok, string msg, InvoiceInput? inv)> CreateInvoiceInputAsync(InvoiceInput input, string? actor = null);
    Task<(bool ok, string msg, InvoiceInput? inv)> UpdateInvoiceInputAsync(int id, InvoiceInputUpdateInput input, string? actor = null);
    Task<(bool ok, string msg, InvoiceInput? inv)> VerifyInvoiceInputAsync(int id, string status, string? verifyCode = null, string? actor = null);
    Task<(bool ok, string msg)> DeleteInvoiceInputAsync(int id);
    Task<List<RptInvoiceResultUsedRow>> GetInvoiceUsageReportAsync(string? mst = null, string? invoiceType = null, string? formNo = null, string? sign = null, DateTime? fromDate = null, DateTime? toDate = null);
    string BuildInvoiceUsageReportXml(List<RptInvoiceResultUsedRow> rows, string mst, string? sellerName, DateTime fromDate, DateTime toDate, string kieuKy = "Q", string kyKk = "1/2026");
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
        if (f.IsProvide == true) query = query.Where(i => i.Status == InvoiceStatus.Draft && (i.No == null || i.No == ""));
        if (f.IsSign == true) query = query.Where(i => i.Status == InvoiceStatus.Draft && i.No != null && i.No != "");
        if (f.NntId.HasValue) query = query.Where(i => i.NntId == f.NntId.Value);
        if (!string.IsNullOrWhiteSpace(f.Mst))
        {
            var mstExact = f.Mst.Trim();
            query = query.Where(i => i.Nnt != null && i.Nnt.Mst == mstExact);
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
            var formExact = f.FormNo.Trim();
            query = query.Where(i => i.FormNo == formExact);
        }
        if (!string.IsNullOrWhiteSpace(f.Sign))
        {
            var signExact = f.Sign.Trim();
            query = query.Where(i => i.Symbol == signExact);
        }
        if (!string.IsNullOrWhiteSpace(f.InvoiceNo))
        {
            var noExact = f.InvoiceNo.Trim();
            query = query.Where(i => i.No == noExact);
        }
        if (!string.IsNullOrWhiteSpace(f.CustomerNntName))
        {
            var pat = $"%{f.CustomerNntName.Trim()}%";
            query = query.Where(i => EF.Functions.Like(i.BuyerName, pat));
        }
        if (!string.IsNullOrWhiteSpace(f.CustomerMst))
        {
            var cmstExact = f.CustomerMst.Trim();
            query = query.Where(i => i.BuyerMst == cmstExact);
        }
        if (!string.IsNullOrWhiteSpace(f.CustomerNntBuyerName))
        {
            var pat = $"%{f.CustomerNntBuyerName.Trim()}%";
            query = query.Where(i => i.CustomerNntBuyerName != null && EF.Functions.Like(i.CustomerNntBuyerName, pat));
        }
        if (!string.IsNullOrWhiteSpace(f.GovId))
        {
            var govExact = f.GovId.Trim();
            query = query.Where(i => i.GovId == govExact);
        }
        if (!string.IsNullOrWhiteSpace(f.SourceInvoiceCode))
        {
            var src = f.SourceInvoiceCode.Trim().ToUpperInvariant();
            query = query.Where(i => i.SourceInvoiceCode == src);
        }
        if (!string.IsNullOrWhiteSpace(f.InvoiceCode))
        {
            var codeExact = f.InvoiceCode.Trim();
            query = query.Where(i => i.InvoiceCode == codeExact);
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
        if (string.IsNullOrWhiteSpace(inv.InvoiceType)) inv.InvoiceType = "01GTKT";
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
        if (inv.IsLocked) return (false, "ERR_INVOICE_LOCKED: Hóa đơn thuộc kỳ kê khai đã khóa, không thể ký & gửi TCT.");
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
        if (!string.IsNullOrWhiteSpace(inv.No))
            return (false, "ERR_INVOICE_HAS_NO: Hóa đơn nháp đã cấp số (InvoiceNo), không được phép xóa trực tiếp.");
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
            var posVal = input.NntPosition ?? n.NntPosition;
            var provVal = input.ProvinceCode ?? n.ProvinceCode;
            var distVal = input.DistrictCode ?? n.DistrictCode;
            var govVal = input.GovTaxId ?? n.GovTaxId;
            var cNameVal = input.ContactName ?? n.ContactName;
            var cPhoneVal = input.ContactPhone ?? n.ContactPhone;
            var dlVal = input.DlCode ?? n.DlCode;
            var dobVal = input.DateOfBirth ?? n.DateOfBirth;
            if (string.IsNullOrWhiteSpace(nameVal)) return (false, "Mst_NNT_Update_InvalidNNTFullName: Tên doanh nghiệp không được trống!", null);
            if (string.IsNullOrWhiteSpace(addrVal)) return (false, "Mst_NNT_Update_InvalidNNTAddress: Địa chỉ không được trống!", null);
            if (string.IsNullOrWhiteSpace(presVal)) return (false, "Mst_NNT_Update_InvalidPresentBy: Người đại diện (Giám đốc) không được trống!", null);
            if (string.IsNullOrWhiteSpace(posVal)) return (false, "Chức vụ (NNTPosition) không được trống!", null);
            if (string.IsNullOrWhiteSpace(provVal)) return (false, "Tỉnh/Thành phố (ProvinceCode) không được trống!", null);
            if (string.IsNullOrWhiteSpace(distVal)) return (false, "Xã/Phường (DistrictCode) không được trống!", null);
            if (string.IsNullOrWhiteSpace(govVal)) return (false, "Cơ quan thuế quản lý (GovTaxID) không được trống!", null);
            if (string.IsNullOrWhiteSpace(cNameVal)) return (false, "Người liên hệ (ContactName) không được trống!", null);
            if (string.IsNullOrWhiteSpace(cPhoneVal)) return (false, "Điện thoại liên hệ (ContactPhone) không được trống!", null);
            if (string.IsNullOrWhiteSpace(dlVal)) return (false, "Mã đại lý (DLCode) không được trống!", null);
            if (!dobVal.HasValue) return (false, "Ngày sinh (DateOfBirth) không được trống!", null);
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
        if (input.TctStatus != null) n.TctStatus = NullIfBlank(input.TctStatus);
        if (input.PackageCode != null) n.PackageCode = NullIfBlank(input.PackageCode);
        if (input.CaNumber != null) n.CaNumber = NullIfBlank(input.CaNumber);
        if (input.CaOrg != null) n.CaOrg = NullIfBlank(input.CaOrg);
        if (input.CaEffDTimeUtcStart != null) n.CaEffDTimeUtcStart = NullIfBlank(input.CaEffDTimeUtcStart);
        if (input.CaEffDTimeUtcEnd != null) n.CaEffDTimeUtcEnd = NullIfBlank(input.CaEffDTimeUtcEnd);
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
            CtsPath = NullIfBlank(input.CtsPath),
            CtsPwd = NullIfBlank(input.CtsPwd),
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
        if (input.CtsPath != null) cks.CtsPath = NullIfBlank(input.CtsPath);
        if (input.CtsPwd != null) cks.CtsPwd = NullIfBlank(input.CtsPwd);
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
        => await CreateRegistrationCoreAsync("CREATE", nntInput, regInput, password, confirmPassword, actor);

    // ===== Wave 3: Register/CreateMaster.cshtml (Wizard 4 bước @model Mst_NNT + FormInfoFull + OS_Inos_Org + OS_Inos_User + Inos_LicOrder) =====
    public async Task<(bool ok, string msg, NetworkRegistration? reg)> CreateMasterRegistrationAsync(
        Nnt nntInput, NetworkRegistration regInput, string? password, string? confirmPassword, string? actor = null)
        => await CreateRegistrationCoreAsync("CREATE_MASTER", nntInput, regInput, password, confirmPassword, actor);

    public async Task<(bool ok, string msg, NetworkRegistration? reg)> UpdateMasterRegistrationAsync(
        int id, string? paymentMethod, string? orderStatus, string? contactName, string? contactPhone, string? remark)
    {
        var reg = await db.NetworkRegistrations.Include(r => r.Nnt).FirstOrDefaultAsync(r => r.Id == id);
        if (reg == null) return (false, "Không tìm thấy hồ sơ đăng ký Master.", null);
        if (!string.IsNullOrWhiteSpace(paymentMethod)) reg.PaymentMethod = paymentMethod.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(orderStatus)) reg.OrderStatus = orderStatus.Trim().ToUpperInvariant();
        if (contactName != null && reg.Nnt != null) reg.Nnt.ContactName = NullIfBlank(contactName);
        if (contactPhone != null && reg.Nnt != null) reg.Nnt.ContactPhone = NullIfBlank(contactPhone);
        if (remark != null) reg.Remark = NullIfBlank(remark);
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật hồ sơ đăng ký {reg.PaymentCode}.", reg);
    }

    public async Task<(bool ok, string msg, NetworkRegistration? reg)> PayMasterOrderAsync(int id, string? paymentMethod = null)
    {
        var reg = await db.NetworkRegistrations.Include(r => r.Nnt).FirstOrDefaultAsync(r => r.Id == id);
        if (reg == null) return (false, "Không tìm thấy đơn hàng đăng ký.", null);
        if (!string.IsNullOrWhiteSpace(paymentMethod)) reg.PaymentMethod = paymentMethod.Trim().ToUpperInvariant();
        reg.OrderStatus = "PAID";
        if (reg.Nnt != null)
        {
            reg.Nnt.RegStatus = RegStatus.Registered;
            reg.Nnt.RegisterStatus = NntRegisterStatuses.Approve;
            reg.Nnt.RegisteredAt ??= DateTime.UtcNow;
        }
        await db.SaveChangesAsync();
        return (true, $"Thanh toán đơn hàng {reg.PaymentCode} thành công.", reg);
    }

    public async Task<(bool ok, string msg, NetworkRegistration? reg)> DeferMasterOrderAsync(int id)
    {
        var reg = await db.NetworkRegistrations.Include(r => r.Nnt).FirstOrDefaultAsync(r => r.Id == id);
        if (reg == null) return (false, "Không tìm thấy đơn hàng đăng ký.", null);
        reg.PaymentMethod = "LATER";
        reg.OrderStatus = "LATER";
        await db.SaveChangesAsync();
        return (true, $"Đã lưu trạng thái thanh toán sau cho đơn hàng {reg.PaymentCode}.", reg);
    }

    private async Task<(bool ok, string msg, NetworkRegistration? reg)> CreateRegistrationCoreAsync(
        string registrationType, Nnt nntInput, NetworkRegistration regInput, string? password, string? confirmPassword, string? actor)
    {
        var packageIds = NullIfBlank(regInput.PackageIds);
        if (string.IsNullOrWhiteSpace(packageIds))
            return (false, "ERR_PACKAGE_REQUIRED: Vui lòng chọn ít nhất 1 gói dịch vụ (PackageIds)!", null);

        var dlCode = NullIfBlank(nntInput.DlCode) ?? NullIfBlank(regInput.DlCode);
        if (string.IsNullOrWhiteSpace(dlCode))
            return (false, "Mã đại lý (DLCode) không được trống!", null);

        var (mstOk, _) = ValidateMstChecksum(nntInput.Mst);
        if (!mstOk)
            return (false, "ERR_TAXCODE_INVALID: Mã số thuế không đúng định dạng hoặc sai checksum Mod 11!", null);

        var mst = nntInput.Mst!.Trim();
        if (await db.Nnts.AnyAsync(x => x.Mst == mst))
            return (false, $"ERR_TAXCODE_EXISTS: MST {mst} đã tồn tại trên hệ thống.", null);

        if (string.IsNullOrWhiteSpace(nntInput.Name)) return (false, "Tên doanh nghiệp (NNTFullName) không được trống!", null);
        var shortName = NullIfBlank(nntInput.ShortName) ?? NullIfBlank(regInput.ShortName);
        if (string.IsNullOrWhiteSpace(shortName)) return (false, "Tên viết tắt (ShortName) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.PresentBy)) return (false, "Người đại diện pháp luật (PresentBy) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.NntPosition)) return (false, "Chức vụ (NNTPosition) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.Address)) return (false, "Địa chỉ trụ sở (NNTAddress) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.ProvinceCode)) return (false, "Tỉnh/Thành phố (ProvinceCode) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.DistrictCode)) return (false, "Quận/Huyện/Phường (DistrictCode) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.GovTaxId)) return (false, "Cơ quan thuế quản lý (GovTaxID) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.ContactName)) return (false, "Người liên hệ (ContactName) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.ContactPhone)) return (false, "Điện thoại liên hệ (ContactPhone) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.Email) || !_emailRegex.IsMatch(nntInput.Email.Trim()))
            return (false, "ERR_EMAIL_INVALID: Email liên hệ không hợp lệ!", null);

        var userCode = NullIfBlank(regInput.UserCode);
        if (string.IsNullOrWhiteSpace(userCode))
            return (false, "Tên đăng nhập (Usercode) không được trống!", null);
        if (string.IsNullOrWhiteSpace(regInput.VerCode))
            return (false, "Mã xác thực (VerCode) không được trống!", null);
        if (string.IsNullOrWhiteSpace(password))
            return (false, "Mật khẩu đăng ký (Password) không được trống!", null);
        if (password.Trim().Length < 6)
            return (false, "Mật khẩu đăng ký phải có ít nhất 6 ký tự!", null);
        if (string.IsNullOrWhiteSpace(confirmPassword) || password != confirmPassword)
            return (false, "Nhập lại mật khẩu (Repassword) không khớp!", null);
        if (!regInput.IsAgreedTerms)
            return (false, "Vui lòng đồng ý điều khoản sử dụng dịch vụ!", null);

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
            RegistrationType = registrationType,
            IsAgreedTerms = regInput.IsAgreedTerms,
            PackageIds = packageIds,
            QtyLicense = qtyLic,
            DiscountCode = NullIfBlank(regInput.DiscountCode),
            DiscountAmount = discountAmt,
            TotalAmount = totalAmt,
            TotalAmountActual = actualAmt,
            PaymentCode = payCode,
            OrderStatus = string.IsNullOrWhiteSpace(regInput.OrderStatus) ? "PENDING" : regInput.OrderStatus.Trim().ToUpperInvariant(),
            UserCode = userCode,
            UserFullName = NullIfBlank(regInput.UserFullName) ?? nnt.ContactName,
            VerCode = regInput.VerCode!.Trim(),
            IsUseCode = regInput.IsUseCode,
            PaymentMethod = NullIfBlank(regInput.PaymentMethod) ?? "VNPAY",
            ContractStartDate = regInput.ContractStartDate ?? DateTime.Today,
            ContractEndDate = regInput.ContractEndDate ?? DateTime.Today.AddYears(1),
            AgencyTaxCode = NullIfBlank(regInput.AgencyTaxCode),
            PartnerCode = NullIfBlank(regInput.PartnerCode),
            Remark = NullIfBlank(regInput.Remark) ?? $"{registrationType} — MST {nnt.Mst}"
        };
        db.NetworkRegistrations.Add(reg);
        db.Messages.Add(new TranMessage
        {
            NntId = nnt.Id,
            Type = MsgType.RegisterNnt,
            Dir = MsgDir.Out,
            Code = "100",
            Text = $"{registrationType} MST {nnt.Mst} — Mã đơn hàng {payCode}, User={userCode}"
        });
        await db.SaveChangesAsync();
        reg.Nnt = nnt;
        return (true, $"Đăng ký sử dụng dịch vụ HĐĐT thành công. Mã đơn hàng: {payCode}", reg);
    }

    // ===== Wave 3: Invoice_TempInvoice/CreateReportbro.cshtml (TblInvoice_TempInvoice + Lifecycle LIVE) =====
    public Task<List<TempInvoice>> TempInvoicesAsync(string? q = null)
    {
        var query = db.TempInvoices.Include(t => t.Nnt).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{q.Trim()}%";
            query = query.Where(t =>
                EF.Functions.Like(t.TInvoiceCode, pat) ||
                EF.Functions.Like(t.TInvoiceName, pat) ||
                EF.Functions.Like(t.Symbol, pat) ||
                (t.Mst != null && EF.Functions.Like(t.Mst, pat)) ||
                (t.BatchNo != null && EF.Functions.Like(t.BatchNo, pat)));
        }
        return query.OrderByDescending(t => t.Id).ToListAsync();
    }

    public Task<TempInvoice?> GetTempInvoiceAsync(int id)
        => db.TempInvoices.Include(t => t.Nnt).FirstOrDefaultAsync(t => t.Id == id);

    public async Task<(bool ok, string msg, TempInvoice? temp)> CreateTempInvoiceAsync(TempInvoice input, string? actor = null)
    {
        if (string.IsNullOrWhiteSpace(input.TInvoiceName))
            return (false, "Tên mẫu hóa đơn (TInvoiceName) không được trống!", null);

        var code = string.IsNullOrWhiteSpace(input.TInvoiceCode)
            ? $"RB_{DateTime.UtcNow:yyyyMMddHHmmss}_{_rng.Next(10, 99)}"
            : input.TInvoiceCode.Trim();
        if (await db.TempInvoices.AnyAsync(t => t.TInvoiceCode == code))
            return (false, $"Mã mẫu hóa đơn {code} đã tồn tại.", null);

        var startNo = input.StartInvoiceNo > 0 ? input.StartInvoiceNo : 1;
        var endNo = input.EndInvoiceNo > 0 ? input.EndInvoiceNo : 1000;
        if (startNo > endNo)
            return (false, "Số hóa đơn bắt đầu không được lớn hơn số kết thúc.", null);

        var nnt = input.NntId.HasValue ? await db.Nnts.FirstOrDefaultAsync(n => n.Id == input.NntId.Value) : null;
        if (nnt == null && !string.IsNullOrWhiteSpace(input.Mst))
            nnt = await db.Nnts.FirstOrDefaultAsync(n => n.Mst == input.Mst.Trim());

        var entity = new TempInvoice
        {
            NntId = nnt?.Id ?? input.NntId,
            TInvoiceCode = code,
            TInvoiceName = input.TInvoiceName.Trim(),
            InvoiceType = string.IsNullOrWhiteSpace(input.InvoiceType) ? "01GTKT" : input.InvoiceType.Trim(),
            FormNo = string.IsNullOrWhiteSpace(input.FormNo) ? "1" : input.FormNo.Trim(),
            Symbol = string.IsNullOrWhiteSpace(input.Symbol) ? "1C" + DateTime.Today.ToString("yy") + "TAA" : input.Symbol.Trim(),
            InvoiceTGroupCode = string.IsNullOrWhiteSpace(input.InvoiceTGroupCode) ? "INVOICETEMGROUP_CUSTOMIZE" : input.InvoiceTGroupCode.Trim(),
            BatchNo = NullIfBlank(input.BatchNo) ?? $"QDPH-{DateTime.UtcNow:yyyyMMdd}-{_rng.Next(100, 999)}",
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
            EffDateStart = input.EffDateStart,
            ReportbroJson = NullIfBlank(input.ReportbroJson),
            Mst = NullIfBlank(input.Mst) ?? nnt?.Mst,
            NntName = NullIfBlank(input.NntName) ?? nnt?.Name,
            NntAddress = NullIfBlank(input.NntAddress) ?? nnt?.Address,
            NntPhone = NullIfBlank(input.NntPhone) ?? nnt?.NntPhone,
            NntFax = NullIfBlank(input.NntFax) ?? nnt?.NntFax,
            NntEmail = NullIfBlank(input.NntEmail) ?? nnt?.Email,
            NntWebsite = NullIfBlank(input.NntWebsite) ?? nnt?.Website,
            NntAccNo = NullIfBlank(input.NntAccNo) ?? nnt?.AccNo,
            NntBankName = NullIfBlank(input.NntBankName) ?? nnt?.BankName,
            Note = NullIfBlank(input.Note),
            CreateBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim()
        };
        db.TempInvoices.Add(entity);
        await db.SaveChangesAsync();
        return (true, $"Đã lưu mẫu ReportBro {entity.TInvoiceCode}.", entity);
    }

    public async Task<(bool ok, string msg, TempInvoice? temp)> UpdateTempInvoiceAsync(int id, TempInvoiceUpdateInput input, string? actor = null)
    {
        var existing = await db.TempInvoices.FirstOrDefaultAsync(t => t.Id == id);
        if (existing == null) return (false, "Không tìm thấy mẫu hóa đơn.", null);

        var startNo = input.StartInvoiceNo ?? existing.StartInvoiceNo;
        var endNo = input.EndInvoiceNo ?? existing.EndInvoiceNo;
        if (startNo > endNo) return (false, "Số bắt đầu không được lớn hơn số kết thúc.", null);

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
        if (input.EffDateStart.HasValue) existing.EffDateStart = input.EffDateStart;
        if (input.ReportbroJson != null) existing.ReportbroJson = NullIfBlank(input.ReportbroJson);
        if (input.Mst != null) existing.Mst = NullIfBlank(input.Mst);
        if (input.NntName != null) existing.NntName = NullIfBlank(input.NntName);
        if (input.NntAddress != null) existing.NntAddress = NullIfBlank(input.NntAddress);
        if (input.NntPhone != null) existing.NntPhone = NullIfBlank(input.NntPhone);
        if (input.NntFax != null) existing.NntFax = NullIfBlank(input.NntFax);
        if (input.NntEmail != null) existing.NntEmail = NullIfBlank(input.NntEmail);
        if (input.NntWebsite != null) existing.NntWebsite = NullIfBlank(input.NntWebsite);
        if (input.NntAccNo != null) existing.NntAccNo = NullIfBlank(input.NntAccNo);
        if (input.NntBankName != null) existing.NntBankName = NullIfBlank(input.NntBankName);
        if (input.Note != null) existing.Note = NullIfBlank(input.Note);
        existing.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật mẫu ReportBro {existing.TInvoiceCode}.", existing);
    }

    public async Task<(bool ok, string msg, TempInvoice? temp)> IssuedTempInvoiceAsync(int id, DateTime? effDateStart = null, string? actor = null)
    {
        var t = await db.TempInvoices.FirstOrDefaultAsync(x => x.Id == id);
        if (t == null) return (false, "Không tìm thấy mẫu hóa đơn.", null);
        if (t.Status == "CANCEL") return (false, "Mẫu hóa đơn đã hủy, không thể phát hành!", null);
        if (t.Status == "ISSUED") return (false, "Mẫu hóa đơn đã ở trạng thái ISSUED.", null);
        t.Status = "ISSUED";
        t.FlagActive = "1";
        t.EffDateStart = effDateStart ?? DateTime.Today;
        t.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return (true, $"Hóa đơn mẫu {t.TInvoiceCode} đã phát hành (ISSUED) thành công!", t);
    }

    public async Task<(bool ok, string msg, TempInvoice? temp)> InActiveTempInvoiceAsync(int id, string flagActive = "0", string? actor = null)
    {
        var t = await db.TempInvoices.FirstOrDefaultAsync(x => x.Id == id);
        if (t == null) return (false, "Không tìm thấy mẫu hóa đơn.", null);
        if (t.Status == "CANCEL") return (false, "Mẫu hóa đơn đã hủy, không thể đổi trạng thái hoạt động!", null);
        var fa = flagActive == "1" ? "1" : "0";
        t.FlagActive = fa;
        t.Status = fa == "1" ? "ISSUED" : "INACTIVE";
        t.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return (true, fa == "1" ? $"Đã kích hoạt lại mẫu {t.TInvoiceCode}." : $"Đã ngừng sử dụng mẫu {t.TInvoiceCode} (INACTIVE).", t);
    }

    public async Task<(bool ok, string msg, TempInvoice? temp)> CancelTempInvoiceAsync(int id, string? cancelReason = null, string? actor = null)
    {
        var t = await db.TempInvoices.FirstOrDefaultAsync(x => x.Id == id);
        if (t == null) return (false, "Không tìm thấy mẫu hóa đơn.", null);
        if (t.Status == "CANCEL") return (false, "Mẫu hóa đơn đã được hủy trước đó.", null);
        t.Status = "CANCEL";
        t.FlagActive = "0";
        if (!string.IsNullOrWhiteSpace(cancelReason)) t.Note = cancelReason.Trim();
        t.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return (true, $"Đã hủy mẫu hóa đơn {t.TInvoiceCode} (CANCEL).", t);
    }

    public async Task<string> BuildReportbroTemplateAsync(string? invoiceTGroupCode, int? nntId)
    {
        var grp = string.IsNullOrWhiteSpace(invoiceTGroupCode) ? "INVOICETEMGROUP_CUSTOMIZE" : invoiceTGroupCode.Trim();
        var nnt = nntId.HasValue
            ? await db.Nnts.FirstOrDefaultAsync(n => n.Id == nntId.Value)
            : await db.Nnts.FirstOrDefaultAsync();
        var title = grp.Contains("02GTTT", StringComparison.OrdinalIgnoreCase)
            ? "HÓA ĐƠN BÁN HÀNG (MẪU REPORTBRO)"
            : "HÓA ĐƠN GIÁ TRỊ GIA TĂNG (MẪU REPORTBRO)";
        var payload = new
        {
            version = 2,
            invoiceTGroupCode = grp,
            documentProperties = new { pageFormat = "A4", unit = "mm", orientation = "portrait" },
            docElements = new object[]
            {
                new { elementType = "text", id = 1, content = title },
                new { elementType = "text", id = 2, content = $"Đơn vị bán: {nnt?.Name ?? ""} | MST: {nnt?.Mst ?? ""}" },
                new { elementType = "text", id = 3, content = $"Địa chỉ: {nnt?.Address ?? ""} | ĐT: {nnt?.NntPhone ?? ""}" }
            },
            data = new
            {
                MST = nnt?.Mst ?? "",
                NNTFullName = nnt?.Name ?? "",
                NNTAddress = nnt?.Address ?? "",
                NNTPhone = nnt?.NntPhone ?? "",
                NNTFax = nnt?.NntFax ?? "",
                NNTEmail = nnt?.Email ?? "",
                NNTWebsite = nnt?.Website ?? "",
                NNTAccNo = nnt?.AccNo ?? "",
                NNTBankName = nnt?.BankName ?? ""
            }
        };
        return System.Text.Json.JsonSerializer.Serialize(payload, new System.Text.Json.JsonSerializerOptions
        {
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        });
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

    // ===== Wave 4 Screen 1: Register/CreateNetworkNoCreateOrg.cshtml =====
    public Task<List<Org>> GetOrgsAsync()
        => db.Orgs.IgnoreQueryFilters().OrderBy(o => o.Name).ToListAsync();

    public async Task<(bool ok, string msg, NetworkRegistration? reg)> CreateNetworkNoCreateOrgAsync(
        Nnt nntInput, NetworkRegistration regInput, string? actor = null)
    {
        if (!regInput.ParentOrgId.HasValue || regInput.ParentOrgId.Value == Guid.Empty)
            return (false, "ERR_PARENTORG_REQUIRED: Bắt buộc chọn tổ chức Inos cha (ParentOrgID) hiện hữu!", null);

        var parentOrg = await db.Orgs.IgnoreQueryFilters().FirstOrDefaultAsync(o => o.Id == regInput.ParentOrgId.Value);
        if (parentOrg == null)
            return (false, "ERR_NETWORK_LOCKED: Không tìm thấy tổ chức mạng lưới cha hoặc mạng lưới đã bị khóa!", null);

        if (!regInput.IsAgreedTerms)
            return (false, "Vui lòng đồng ý điều khoản sử dụng dịch vụ trước khi lưu liên kết!", null);

        var packageIds = NullIfBlank(regInput.PackageIds);
        if (string.IsNullOrWhiteSpace(packageIds))
            return (false, "ERR_PACKAGE_REQUIRED: Vui lòng chọn ít nhất 1 gói dịch vụ!", null);

        var (mstOk, _) = ValidateMstChecksum(nntInput.Mst);
        if (!mstOk)
            return (false, "ERR_TAXCODE_INVALID: Mã số thuế không đúng định dạng hoặc sai checksum Mod 11!", null);

        var mst = nntInput.Mst!.Trim();
        if (await db.Nnts.AnyAsync(x => x.Mst == mst))
            return (false, $"ERR_TAXCODE_EXISTS: MST {mst} đã tồn tại trong mạng lưới!", null);

        if (string.IsNullOrWhiteSpace(nntInput.Name)) return (false, "Tên doanh nghiệp (NNTFullName) không được trống!", null);
        var shortName = NullIfBlank(nntInput.ShortName) ?? NullIfBlank(regInput.ShortName) ?? mst;
        if (string.IsNullOrWhiteSpace(nntInput.Address)) return (false, "Địa chỉ (NNTAddress) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.PresentBy)) return (false, "Người đại diện pháp luật (PresentBy) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.ProvinceCode)) return (false, "Mã tỉnh/thành phố (ProvinceCode) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.DistrictCode)) return (false, "Mã quận/huyện/phường (DistrictCode) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.GovTaxId)) return (false, "Cơ quan thuế quản lý (GovTaxID) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.ContactName)) return (false, "Người liên hệ (ContactName) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.ContactPhone)) return (false, "Điện thoại liên hệ (ContactPhone) không được trống!", null);
        if (string.IsNullOrWhiteSpace(nntInput.Email) || !_emailRegex.IsMatch(nntInput.Email.Trim()))
            return (false, "ERR_EMAIL_INVALID: Email liên hệ không hợp lệ!", null);

        var dlCode = NullIfBlank(nntInput.DlCode) ?? NullIfBlank(regInput.DlCode) ?? "idocNet";
        var qtyLic = regInput.QtyLicense > 0 ? regInput.QtyLicense : (nntInput.QtyLicense > 0 ? nntInput.QtyLicense : 1);

        // Không tạo mới bảng ghi Org — gắn kết vào ParentOrgId hiện hữu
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
            ? $"NNO{DateTime.UtcNow:yyyyMMddHHmmss}{_rng.Next(100, 999)}"
            : regInput.PaymentCode.Trim();

        var reg = new NetworkRegistration
        {
            NntId = nnt.Id,
            CreatedOrgId = null,
            ParentOrgId = parentOrg.Id,
            InosNetworkCode = NullIfBlank(regInput.InosNetworkCode) ?? parentOrg.ShortName ?? parentOrg.Name,
            PackageType = NullIfBlank(regInput.PackageType) ?? "HDDT",
            IsAgreedTerms = regInput.IsAgreedTerms,
            Mst = nnt.Mst,
            OrgName = nnt.Name,
            ShortName = shortName,
            DlCode = dlCode,
            SolutionCode = "HDDT",
            RegistrationType = "NETWORK_NO_ORG",
            PackageIds = packageIds,
            QtyLicense = qtyLic,
            DiscountCode = NullIfBlank(regInput.DiscountCode),
            DiscountAmount = discountAmt,
            TotalAmount = totalAmt,
            TotalAmountActual = actualAmt,
            PaymentCode = payCode,
            OrderStatus = string.IsNullOrWhiteSpace(regInput.OrderStatus) ? "PENDING" : regInput.OrderStatus.Trim().ToUpperInvariant(),
            PaymentMethod = NullIfBlank(regInput.PaymentMethod) ?? "VNPAY",
            Remark = NullIfBlank(regInput.Remark) ?? $"Liên kết mạng lưới {parentOrg.Name} (không tạo Org mới)"
        };
        db.NetworkRegistrations.Add(reg);
        db.Messages.Add(new TranMessage
        {
            NntId = nnt.Id,
            Type = MsgType.RegisterNnt,
            Dir = MsgDir.Out,
            Code = "100",
            Text = $"CreateNetworkNoCreateOrg MST {nnt.Mst} -> ParentOrg {parentOrg.Name} ({payCode})"
        });
        await db.SaveChangesAsync();
        reg.Nnt = nnt;
        return (true, $"Đăng ký mạng lưới không tạo mới tổ chức thành công. Mã đơn hàng: {payCode}", reg);
    }

    // ===== Wave 4 Screen 2: Register/BuyPackage.cshtml =====
    public async Task<List<ServicePackage>> ServicePackagesAsync(bool activeOnly = false)
    {
        var query = db.ServicePackages.AsQueryable();
        if (activeOnly) query = query.Where(p => p.IsActive);
        var list = await query.ToListAsync();
        return list.OrderBy(p => p.UnitPrice).ToList();
    }

    public Task<List<PackageOrder>> PackageOrdersAsync(string? taxCode = null, int? paymentStatus = null)
    {
        var query = db.PackageOrders.Include(o => o.Nnt).Include(o => o.Package).AsQueryable();
        if (!string.IsNullOrWhiteSpace(taxCode))
        {
            var tax = taxCode.Trim();
            query = query.Where(o => o.TaxCode == tax);
        }
        if (paymentStatus.HasValue)
            query = query.Where(o => o.PaymentStatus == paymentStatus.Value);
        return query.OrderByDescending(o => o.Id).ToListAsync();
    }

    public Task<PackageOrder?> GetPackageOrderAsync(int id)
        => db.PackageOrders.Include(o => o.Nnt).Include(o => o.Package).FirstOrDefaultAsync(o => o.Id == id);

    public async Task<(bool ok, string msg, PackageOrder? order)> CreatePackageOrderAsync(PackageOrderCreateInput input, string? actor = null)
    {
        var (mstOk, _) = ValidateMstChecksum(input.TaxCode);
        if (!mstOk)
            return (false, "ERR_TAXCODE_INVALID: Mã số thuế đơn vị mua gói không hợp lệ!", null);
        var tax = input.TaxCode!.Trim();
        var nnt = await db.Nnts.FirstOrDefaultAsync(n => n.Mst == tax);
        if (nnt == null)
            return (false, $"ERR_TAXCODE_NOT_EXISTS: Không tìm thấy NNT với MST {tax} trên hệ thống!", null);

        ServicePackage? pkg = null;
        if (input.PackageId.HasValue && input.PackageId.Value > 0)
            pkg = await db.ServicePackages.FirstOrDefaultAsync(p => p.Id == input.PackageId.Value);
        else if (!string.IsNullOrWhiteSpace(input.PackageCode))
        {
            var code = input.PackageCode.Trim();
            pkg = await db.ServicePackages.FirstOrDefaultAsync(p => p.PackageCode == code);
        }
        if (pkg == null || !pkg.IsActive)
            return (false, "ERR_PACKAGE_NOT_FOUND: Không tìm thấy gói cước hợp lệ hoặc gói đã ngừng cung cấp!", null);

        var qty = input.Quantity > 0 ? input.Quantity : 1;
        var subTotal = Math.Round(pkg.UnitPrice * qty, 0);
        decimal discount = 0m;
        var discCode = NullIfBlank(input.DiscountCode)?.ToUpperInvariant();
        if (input.DiscountAmount.HasValue)
        {
            if (input.DiscountAmount.Value < 0 || input.DiscountAmount.Value > subTotal)
                return (false, "Số tiền giảm giá không hợp lệ!", null);
            discount = input.DiscountAmount.Value;
        }
        else if (!string.IsNullOrEmpty(discCode) && pkg.IsDiscountable)
        {
            discount = discCode switch
            {
                "KM10" => Math.Round(subTotal * 0.10m, 0),
                "KM20" => Math.Round(subTotal * 0.20m, 0),
                "TVAN50" => Math.Min(subTotal, 500_000m),
                _ => 0m
            };
        }

        var taxable = Math.Max(0m, subTotal - discount);
        var vatAmt = Math.Round(taxable * pkg.VatRate / 100m, 0);
        var total = taxable + vatAmt;
        var orderCode = $"ORD{DateTime.UtcNow:yyyyMMddHHmmss}{_rng.Next(100, 999)}";
        var payMethod = string.IsNullOrWhiteSpace(input.PaymentMethod) ? "VNPAY" : input.PaymentMethod.Trim().ToUpperInvariant();

        var order = new PackageOrder
        {
            NntId = nnt.Id,
            TaxCode = nnt.Mst,
            OrderCode = orderCode,
            PackageId = pkg.Id,
            PackageCode = pkg.PackageCode,
            PackageName = pkg.PackageName,
            Quantity = qty,
            InvoiceQuantity = pkg.InvoiceQuantity * qty,
            DurationMonths = pkg.DurationMonths,
            UnitPrice = pkg.UnitPrice,
            SubTotal = subTotal,
            DiscountCode = discCode,
            DiscountAmount = discount,
            VatRate = pkg.VatRate,
            VatAmount = vatAmt,
            TotalPrice = total,
            OrderDate = DateTime.UtcNow,
            PaymentMethod = payMethod,
            PaymentStatus = input.PayImmediately ? 1 : 0,
            ActivationDate = input.PayImmediately ? DateTime.UtcNow : null,
            ExpiryDate = input.PayImmediately ? DateTime.UtcNow.AddMonths(pkg.DurationMonths) : null,
            InvoiceBuyerName = NullIfBlank(input.InvoiceBuyerName) ?? nnt.Name,
            InvoiceBuyerTaxCode = NullIfBlank(input.InvoiceBuyerTaxCode) ?? nnt.Mst,
            InvoiceBuyerAddress = NullIfBlank(input.InvoiceBuyerAddress) ?? nnt.Address,
            InvoiceBuyerEmail = NullIfBlank(input.InvoiceBuyerEmail) ?? nnt.Email,
            Remark = NullIfBlank(input.Remark),
            CreateBy = string.IsNullOrWhiteSpace(actor) ? "register" : actor.Trim()
        };
        db.PackageOrders.Add(order);

        if (input.PayImmediately)
        {
            nnt.PackageCode = pkg.PackageCode;
            nnt.QtyLicense += order.InvoiceQuantity;
            nnt.LogLuDTimeUtc = DateTime.UtcNow;
            db.Messages.Add(new TranMessage
            {
                NntId = nnt.Id,
                Type = MsgType.RegisterNnt,
                Dir = MsgDir.Out,
                Code = "102",
                Text = $"Kích hoạt gói {pkg.PackageCode} (+{order.InvoiceQuantity} HĐ) cho MST {nnt.Mst} — {orderCode}"
            });
        }

        await db.SaveChangesAsync();
        order.Nnt = nnt;
        order.Package = pkg;
        return (true, $"Đã tạo đơn mua gói {pkg.PackageName} ({orderCode}).", order);
    }

    public async Task<(bool ok, string msg, PackageOrder? order)> PayPackageOrderAsync(int orderId, string? paymentMethod = null, string? actor = null)
    {
        var order = await db.PackageOrders.Include(o => o.Nnt).Include(o => o.Package).FirstOrDefaultAsync(o => o.Id == orderId);
        if (order == null) return (false, "ERR_ORDER_NOT_FOUND: Không tìm thấy đơn hàng gói cước.", null);
        if (order.PaymentStatus == 1) return (false, "ERR_ORDER_EXISTS: Đơn hàng này đã được thanh toán và kích hoạt trước đó.", null);
        if (order.PaymentStatus == 2) return (false, "ERR_PAYMENT_FAILED: Đơn hàng đã bị hủy, không thể thanh toán.", null);

        if (!string.IsNullOrWhiteSpace(paymentMethod)) order.PaymentMethod = paymentMethod.Trim().ToUpperInvariant();
        order.PaymentStatus = 1;
        order.ActivationDate = DateTime.UtcNow;
        order.ExpiryDate = DateTime.UtcNow.AddMonths(order.DurationMonths);
        order.UpdatedAt = DateTime.UtcNow;

        if (order.Nnt != null)
        {
            order.Nnt.PackageCode = order.PackageCode;
            order.Nnt.QtyLicense += order.InvoiceQuantity;
            order.Nnt.LogLuDTimeUtc = DateTime.UtcNow;
            order.Nnt.LogLuBy = string.IsNullOrWhiteSpace(actor) ? "payment" : actor.Trim();
            db.Messages.Add(new TranMessage
            {
                NntId = order.NntId,
                Type = MsgType.RegisterNnt,
                Dir = MsgDir.In,
                Code = "200",
                Text = $"Thanh toán thành công {order.OrderCode}: cộng {order.InvoiceQuantity} HĐ vào MST {order.TaxCode}"
            });
        }
        await db.SaveChangesAsync();
        return (true, $"Thanh toán & kích hoạt gói {order.PackageName} thành công!", order);
    }

    public async Task<(bool ok, string msg, PackageOrder? order)> CancelPackageOrderAsync(int orderId, string? actor = null)
    {
        var order = await db.PackageOrders.Include(o => o.Nnt).FirstOrDefaultAsync(o => o.Id == orderId);
        if (order == null) return (false, "ERR_ORDER_NOT_FOUND: Không tìm thấy đơn hàng.", null);
        if (order.PaymentStatus == 1) return (false, "ERR_PAYMENT_FAILED: Đơn hàng đã thanh toán, không thể hủy.", null);
        order.PaymentStatus = 2;
        order.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return (true, $"Đã hủy đơn hàng {order.OrderCode}.", order);
    }

    // ===== Wave 4 Screen 3: DMS_Invoice/HoaDonCho.cshtml =====
    public Task<List<DmsInvoice>> DmsInvoicesAsync(DmsInvoiceFilter? filter = null)
    {
        var query = db.DmsInvoices.Include(d => d.Nnt).AsQueryable();
        if (filter != null)
        {
            if (!string.IsNullOrWhiteSpace(filter.TaxCode))
            {
                var tax = filter.TaxCode.Trim();
                query = query.Where(d => d.TaxCode == tax);
            }
            if (!string.IsNullOrWhiteSpace(filter.InvoiceNo))
            {
                var pat = $"%{filter.InvoiceNo.Trim()}%";
                query = query.Where(d => (d.InvoiceNo != null && EF.Functions.Like(d.InvoiceNo, pat)) || EF.Functions.Like(d.TransactionId, pat) || EF.Functions.Like(d.RefId, pat));
            }
            if (!string.IsNullOrWhiteSpace(filter.BuyerName))
            {
                var pat = $"%{filter.BuyerName.Trim()}%";
                query = query.Where(d => EF.Functions.Like(d.BuyerName, pat) || (d.BuyerUnitName != null && EF.Functions.Like(d.BuyerUnitName, pat)));
            }
            if (filter.Status.HasValue)
                query = query.Where(d => d.Status == filter.Status.Value);
            if (filter.FromDate.HasValue)
            {
                var f = filter.FromDate.Value.Date;
                query = query.Where(d => d.InvoiceDate >= f);
            }
            if (filter.ToDate.HasValue)
            {
                var t = filter.ToDate.Value.Date.AddDays(1);
                query = query.Where(d => d.InvoiceDate < t);
            }
        }
        return query.OrderByDescending(d => d.Id).ToListAsync();
    }

    public Task<DmsInvoice?> GetDmsInvoiceAsync(int id)
        => db.DmsInvoices.Include(d => d.Nnt).FirstOrDefaultAsync(d => d.Id == id);

    public async Task<(bool ok, string msg, DmsInvoice? dms)> CreateDmsInvoiceAsync(DmsInvoice input, string? actor = null)
    {
        var tax = (input.TaxCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(tax))
            return (false, "MST người bán (TaxCode) không được trống!", null);
        var nnt = await db.Nnts.FirstOrDefaultAsync(n => n.Mst == tax);
        if (nnt == null)
            return (false, $"ERR_TAXCODE_NOT_EXISTS: Không tìm thấy NNT với MST {tax}!", null);
        if (string.IsNullOrWhiteSpace(input.BuyerName))
            return (false, "Tên người mua (BuyerName) không được trống!", null);
        if (input.TotalAmountWithoutVat < 0 || input.VatRate < 0)
            return (false, "ERR_INVALID_DATA_FORMAT: Tiền hàng và thuế suất không được âm!", null);

        var txId = string.IsNullOrWhiteSpace(input.TransactionId)
            ? $"TXN-DMS-{DateTime.UtcNow:yyyyMMddHHmmss}{_rng.Next(10, 99)}"
            : input.TransactionId.Trim();
        if (await db.DmsInvoices.AnyAsync(d => d.TransactionId == txId))
            return (false, $"Mã tra cứu giao dịch {txId} đã tồn tại.", null);

        var vatAmt = input.TotalVatAmount > 0 ? input.TotalVatAmount : Math.Round(input.TotalAmountWithoutVat * input.VatRate / 100m, 0);
        var totalAmt = input.TotalAmount > 0 ? input.TotalAmount : input.TotalAmountWithoutVat + vatAmt;

        var entity = new DmsInvoice
        {
            NntId = nnt.Id,
            RefId = string.IsNullOrWhiteSpace(input.RefId) ? $"DMS-{DateTime.UtcNow:yyyyMMddHHmmss}" : input.RefId.Trim(),
            TransactionId = txId,
            TaxCode = tax,
            InvoiceTemplate = string.IsNullOrWhiteSpace(input.InvoiceTemplate) ? "1" : input.InvoiceTemplate.Trim(),
            InvoiceSeries = string.IsNullOrWhiteSpace(input.InvoiceSeries) ? "1C26TAA" : input.InvoiceSeries.Trim().ToUpperInvariant(),
            InvoiceNo = NullIfBlank(input.InvoiceNo),
            InvoiceDate = input.InvoiceDate == default ? DateTime.Today : input.InvoiceDate.Date,
            BuyerTaxCode = NullIfBlank(input.BuyerTaxCode),
            BuyerName = input.BuyerName.Trim(),
            BuyerUnitName = NullIfBlank(input.BuyerUnitName) ?? input.BuyerName.Trim(),
            BuyerAddress = NullIfBlank(input.BuyerAddress),
            BuyerEmail = NullIfBlank(input.BuyerEmail),
            TotalAmountWithoutVat = input.TotalAmountWithoutVat,
            VatRate = input.VatRate,
            TotalVatAmount = vatAmt,
            TotalAmount = totalAmt,
            Status = 0,
            SourceType = string.IsNullOrWhiteSpace(input.SourceType) ? "DMS" : input.SourceType.Trim().ToUpperInvariant(),
            CreateBy = string.IsNullOrWhiteSpace(actor) ? "dms" : actor.Trim()
        };
        db.DmsInvoices.Add(entity);
        await db.SaveChangesAsync();
        entity.Nnt = nnt;
        return (true, $"Đã tiếp nhận hóa đơn chờ DMS {entity.TransactionId}.", entity);
    }

    public async Task<(bool ok, string msg, DmsInvoice? dms)> ApproveDmsInvoiceAsync(int id, string? actor = null)
    {
        var dms = await db.DmsInvoices.Include(d => d.Nnt).FirstOrDefaultAsync(d => d.Id == id);
        if (dms == null) return (false, "ERR_DMS_INVOICE_NOT_FOUND: Không tìm thấy hóa đơn chờ DMS.", null);
        if (dms.Status == 3) return (false, "ERR_STATUS_LOCKED: Hóa đơn đã phát hành chính thức, không thể duyệt lại.", null);
        dms.Status = 1;
        dms.DetailErr = null;
        dms.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return (true, $"Đã duyệt hóa đơn chờ {dms.TransactionId}.", dms);
    }

    public async Task<(bool ok, string msg, DmsInvoice? dms)> RejectDmsInvoiceAsync(int id, string? reason, string? actor = null)
    {
        var dms = await db.DmsInvoices.Include(d => d.Nnt).FirstOrDefaultAsync(d => d.Id == id);
        if (dms == null) return (false, "ERR_DMS_INVOICE_NOT_FOUND: Không tìm thấy hóa đơn chờ DMS.", null);
        if (dms.Status == 3) return (false, "ERR_STATUS_LOCKED: Hóa đơn đã phát hành chính thức, không thể từ chối.", null);
        if (string.IsNullOrWhiteSpace(reason)) return (false, "Vui lòng nhập lý do từ chối.", null);
        dms.Status = 2;
        dms.DetailErr = reason.Trim();
        dms.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return (true, $"Đã từ chối hóa đơn chờ {dms.TransactionId}.", dms);
    }

    public async Task<(bool ok, string msg, DmsInvoice? dms, Invoice? issued)> IssueDmsInvoiceAsync(int id, string? serialNumberCa = null, string? actor = null)
    {
        var dms = await db.DmsInvoices.Include(d => d.Nnt).FirstOrDefaultAsync(d => d.Id == id);
        if (dms == null) return (false, "ERR_DMS_INVOICE_NOT_FOUND: Không tìm thấy hóa đơn chờ DMS.", null, null);
        if (dms.Status == 3) return (false, "ERR_STATUS_LOCKED: Hóa đơn DMS đã được phát hành chính thức.", null, null);
        if (dms.Status == 2) return (false, "ERR_STATUS_LOCKED: Hóa đơn đang ở trạng thái từ chối/lỗi.", null, null);

        var nnt = dms.Nnt ?? await db.Nnts.FirstOrDefaultAsync(n => n.Mst == dms.TaxCode);
        if (nnt == null) return (false, "ERR_TAXCODE_NOT_EXISTS: Không tìm thấy NNT người bán.", null, null);
        if (nnt.FlagActive == "0" || nnt.QtyLicense <= 0)
            return (false, "ERR_QUOTA_EXHAUSTED: Doanh nghiệp đã hết hạn mức phát hành hoặc đang bị khóa!", null, null);

        var invNo = dms.InvoiceNo;
        if (string.IsNullOrWhiteSpace(invNo))
        {
            var maxNo = await db.Invoices.Where(i => i.NntId == nnt.Id).CountAsync() + 1;
            invNo = maxNo.ToString("D8");
        }

        var serialCa = NullIfBlank(serialNumberCa) ?? nnt.CaNumber ?? "5401010203040506";
        var invCode = dms.TransactionId;
        if (await db.Invoices.AnyAsync(i => i.InvoiceCode == invCode))
            invCode = $"{dms.TransactionId}_{_rng.Next(10, 99)}";

        var inv = new Invoice
        {
            NntId = nnt.Id,
            InvoiceCode = invCode,
            InvoiceType = "01GTKT",
            InvoiceType2 = dms.SourceType,
            FormNo = dms.InvoiceTemplate,
            Symbol = dms.InvoiceSeries,
            No = invNo,
            SourceInvoiceCode = SourceInvoiceCodes.Root,
            InvoiceAdjType = InvoiceAdjTypes.Normal,
            BuyerName = string.IsNullOrWhiteSpace(dms.BuyerUnitName) ? dms.BuyerName : dms.BuyerUnitName,
            CustomerNntBuyerName = dms.BuyerName,
            BuyerMst = dms.BuyerTaxCode,
            BuyerAddress = dms.BuyerAddress,
            CustomerNntEmail = dms.BuyerEmail,
            EmailSend = dms.BuyerEmail,
            Amount = dms.TotalAmountWithoutVat,
            VatRate = dms.VatRate,
            TotalValVatOverride = dms.TotalVatAmount,
            TotalValPmt = dms.TotalAmount,
            IssuedDate = dms.InvoiceDate,
            SignedDate = DateTime.UtcNow,
            SerialNumberCa = serialCa,
            Status = InvoiceStatus.Draft,
            CreateBy = string.IsNullOrWhiteSpace(actor) ? "dms_issue" : actor.Trim(),
            Remark = $"Phát hành từ DMS RefId={dms.RefId}"
        };
        inv.Details.Add(new InvoiceDtl
        {
            Idx = 1,
            Stt = 1,
            InvoiceDtlType = InvoiceDtlTypes.Goods,
            SpecCode = dms.RefId,
            SpecName = $"Hàng hóa dịch vụ theo chứng từ DMS {dms.RefId}",
            UnitName = "Lô",
            Qty = 1,
            UnitPrice = dms.TotalAmountWithoutVat,
            ValInvoice = dms.TotalAmountWithoutVat,
            VatRateCode = $"VAT{(int)dms.VatRate}",
            VatRate = dms.VatRate,
            ValTax = dms.TotalVatAmount,
            ValAfterTax = dms.TotalAmount
        });
        db.Invoices.Add(inv);
        await db.SaveChangesAsync();

        if (nnt.RegStatus == RegStatus.Registered)
        {
            inv.Status = InvoiceStatus.Accepted;
            inv.SentAt = DateTime.UtcNow;
            inv.TctCode = $"00{DateTime.UtcNow:yyMMdd}{inv.Id:D8}";
        }

        dms.Status = 3;
        dms.IssuedInvoiceId = inv.Id;
        dms.InvoiceNo = inv.No;
        dms.SignedDate = inv.SignedDate;
        dms.SerialNumberCa = serialCa;
        dms.DetailErr = null;
        dms.UpdatedAt = DateTime.UtcNow;

        db.Messages.Add(new TranMessage
        {
            InvoiceId = inv.Id,
            NntId = nnt.Id,
            Type = MsgType.SendInvoice,
            Dir = MsgDir.Out,
            Code = inv.Status == InvoiceStatus.Accepted ? "202" : "300",
            Text = $"Phát hành hóa đơn DMS {dms.RefId} -> Invoice #{inv.Id} ({inv.Symbol}-{inv.No})"
        });
        await db.SaveChangesAsync();
        return (true, $"Đã phát hành chính thức hóa đơn {inv.Symbol}-{inv.No} từ DMS.", dms, inv);
    }

    public async Task<(int okCount, int failCount, List<string> messages)> BatchIssueDmsInvoicesAsync(List<int> ids, string? serialNumberCa = null, string? actor = null)
    {
        int okCount = 0, failCount = 0;
        var msgs = new List<string>();
        foreach (var id in ids.Distinct())
        {
            var (ok, msg, _, _) = await IssueDmsInvoiceAsync(id, serialNumberCa, actor);
            if (ok) okCount++; else failCount++;
            msgs.Add(msg);
        }
        return (okCount, failCount, msgs);
    }

    public async Task<(bool ok, string msg)> DeleteDmsInvoiceAsync(int id, string? actor = null)
    {
        var dms = await db.DmsInvoices.FirstOrDefaultAsync(d => d.Id == id);
        if (dms == null) return (false, "ERR_DMS_INVOICE_NOT_FOUND: Không tìm thấy hóa đơn chờ DMS.");
        if (dms.Status == 3) return (false, "ERR_STATUS_LOCKED: Hóa đơn đã phát hành chính thức không thể xóa.");
        db.DmsInvoices.Remove(dms);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa hóa đơn chờ DMS {dms.TransactionId}.");
    }

    // ===== Wave 4 Screen 4: Register/MauNVAT.cshtml =====
    private static readonly Regex _tt78TemplateRegex = new(@"^([1-6]|([1-6]/\d{3})|(0[1-6][A-Z0-9]+/\d{3}))$", RegexOptions.Compiled);
    private static readonly Regex _tt78SeriesRegex = new(@"^[0-9A-Z]{6,8}$", RegexOptions.Compiled);
    private static readonly HashSet<string> _allowedImgExt = new(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg", ".svg" };

    public Task<List<InvoiceTemplateConfig>> InvoiceTemplateConfigsAsync(
        string? invoiceTemplate = null, string? invoiceSeries = null, string? templateName = null, string? taxCode = null)
    {
        var query = db.InvoiceTemplateConfigs.Include(t => t.Nnt).AsQueryable();
        if (!string.IsNullOrWhiteSpace(taxCode))
        {
            var tax = taxCode.Trim();
            query = query.Where(t => t.TaxCode == tax);
        }
        if (!string.IsNullOrWhiteSpace(invoiceTemplate))
        {
            var formNo = invoiceTemplate.Trim();
            query = query.Where(t => t.InvoiceTemplate == formNo);
        }
        if (!string.IsNullOrWhiteSpace(invoiceSeries))
        {
            var pat = $"%{invoiceSeries.Trim()}%";
            query = query.Where(t => EF.Functions.Like(t.InvoiceSeries, pat));
        }
        if (!string.IsNullOrWhiteSpace(templateName))
        {
            var pat = $"%{templateName.Trim()}%";
            query = query.Where(t => EF.Functions.Like(t.TemplateName, pat) || EF.Functions.Like(t.TemplateCode, pat));
        }
        return query.OrderByDescending(t => t.IsDefault).ThenByDescending(t => t.Id).ToListAsync();
    }

    public Task<InvoiceTemplateConfig?> GetInvoiceTemplateConfigAsync(int id)
        => db.InvoiceTemplateConfigs.Include(t => t.Nnt).FirstOrDefaultAsync(t => t.Id == id);

    public async Task<(bool ok, string msg, InvoiceTemplateConfig? tpl)> CreateInvoiceTemplateConfigAsync(InvoiceTemplateConfig input, string? actor = null)
    {
        var (mstOk, _) = ValidateMstChecksum(input.TaxCode);
        if (!mstOk)
            return (false, "ERR_TAXCODE_INVALID: MST đơn vị phát hành mẫu không hợp lệ!", null);
        var tax = input.TaxCode!.Trim();
        var nnt = await db.Nnts.FirstOrDefaultAsync(n => n.Mst == tax);

        var formNo = (input.InvoiceTemplate ?? "").Trim().ToUpperInvariant();
        if (!_tt78TemplateRegex.IsMatch(formNo))
            return (false, "ERR_TEMPLATE_CODE_INVALID: Mẫu số hóa đơn không đúng chuẩn TT78 (VD: 1, 2, 1/001)!", null);

        var series = (input.InvoiceSeries ?? "").Trim().ToUpperInvariant();
        if (!_tt78SeriesRegex.IsMatch(series))
            return (false, "ERR_TEMPLATE_CODE_INVALID: Ký hiệu hóa đơn phải gồm 6-8 ký tự chữ hoa và số (VD: 1C26TAA)!", null);

        if (string.IsNullOrWhiteSpace(input.TemplateName))
            return (false, "Tên mẫu hóa đơn (TemplateName) không được trống!", null);

        if (!IsValidImagePath(input.LogoPath) || !IsValidImagePath(input.BackgroundFile))
            return (false, "ERR_FILE_FORMAT_INVALID: File logo/nền chỉ chấp nhận định dạng .png, .jpg, .jpeg, .svg!", null);

        if (await db.InvoiceTemplateConfigs.AnyAsync(t => t.TaxCode == tax && t.InvoiceTemplate == formNo && t.InvoiceSeries == series))
            return (false, $"ERR_SERIES_DUPLICATE: Mẫu số {formNo} - Ký hiệu {series} đã tồn tại cho MST {tax}!", null);

        var code = string.IsNullOrWhiteSpace(input.TemplateCode)
            ? $"MAUNVAT_{DateTime.UtcNow:yyyyMMddHHmmss}_{_rng.Next(10, 99)}"
            : input.TemplateCode.Trim().ToUpperInvariant();
        if (await db.InvoiceTemplateConfigs.AnyAsync(t => t.TemplateCode == code))
            return (false, $"ERR_TEMPLATE_CODE_INVALID: Mã mẫu {code} đã tồn tại!", null);

        if (input.IsDefault)
        {
            var others = await db.InvoiceTemplateConfigs.Where(t => t.TaxCode == tax && t.IsDefault).ToListAsync();
            foreach (var o in others) o.IsDefault = false;
        }

        var entity = new InvoiceTemplateConfig
        {
            NntId = nnt?.Id,
            TaxCode = tax,
            SellerName = string.IsNullOrWhiteSpace(input.SellerName) ? (nnt?.Name ?? tax) : input.SellerName.Trim(),
            SellerAddress = NullIfBlank(input.SellerAddress) ?? nnt?.Address,
            SellerPhone = NullIfBlank(input.SellerPhone) ?? nnt?.NntPhone,
            SellerBankAccount = NullIfBlank(input.SellerBankAccount),
            TemplateCode = code,
            TemplateName = input.TemplateName.Trim(),
            InvoiceTemplate = formNo,
            InvoiceSeries = series,
            TemplateType = string.IsNullOrWhiteSpace(input.TemplateType) ? "C" : input.TemplateType.Trim().ToUpperInvariant(),
            GroupCode = "MAUNVAT",
            LogoPath = NullIfBlank(input.LogoPath),
            BackgroundFile = NullIfBlank(input.BackgroundFile),
            FooterNote = NullIfBlank(input.FooterNote),
            IsDefault = input.IsDefault,
            IsActive = input.IsActive,
            CreateBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim()
        };
        db.InvoiceTemplateConfigs.Add(entity);
        await db.SaveChangesAsync();
        return (true, $"Đã tạo cấu hình mẫu hóa đơn {entity.TemplateCode} ({entity.InvoiceTemplate}-{entity.InvoiceSeries}).", entity);
    }

    public async Task<(bool ok, string msg, InvoiceTemplateConfig? tpl)> UpdateInvoiceTemplateConfigAsync(int id, InvoiceTemplateConfigUpdateInput input, string? actor = null)
    {
        var existing = await db.InvoiceTemplateConfigs.FirstOrDefaultAsync(t => t.Id == id);
        if (existing == null) return (false, "ERR_TEMPLATE_NOT_FOUND: Không tìm thấy mẫu hóa đơn.", null);

        var formNo = input.InvoiceTemplate != null ? input.InvoiceTemplate.Trim().ToUpperInvariant() : existing.InvoiceTemplate;
        var series = input.InvoiceSeries != null ? input.InvoiceSeries.Trim().ToUpperInvariant() : existing.InvoiceSeries;
        if (!_tt78TemplateRegex.IsMatch(formNo))
            return (false, "ERR_TEMPLATE_CODE_INVALID: Mẫu số hóa đơn không đúng chuẩn TT78!", null);
        if (!_tt78SeriesRegex.IsMatch(series))
            return (false, "ERR_TEMPLATE_CODE_INVALID: Ký hiệu hóa đơn không đúng chuẩn TT78!", null);

        if ((formNo != existing.InvoiceTemplate || series != existing.InvoiceSeries) &&
            await db.InvoiceTemplateConfigs.AnyAsync(t => t.Id != id && t.TaxCode == existing.TaxCode && t.InvoiceTemplate == formNo && t.InvoiceSeries == series))
            return (false, $"ERR_SERIES_DUPLICATE: Mẫu số {formNo} - Ký hiệu {series} đã tồn tại!", null);

        if (!IsValidImagePath(input.LogoPath) || !IsValidImagePath(input.BackgroundFile))
            return (false, "ERR_FILE_FORMAT_INVALID: File logo/nền chỉ chấp nhận .png, .jpg, .jpeg, .svg!", null);

        if (input.IsDefault == true)
        {
            var others = await db.InvoiceTemplateConfigs.Where(t => t.Id != id && t.TaxCode == existing.TaxCode && t.IsDefault).ToListAsync();
            foreach (var o in others) o.IsDefault = false;
        }

        if (input.SellerName != null) existing.SellerName = input.SellerName.Trim();
        if (input.SellerAddress != null) existing.SellerAddress = NullIfBlank(input.SellerAddress);
        if (input.SellerPhone != null) existing.SellerPhone = NullIfBlank(input.SellerPhone);
        if (input.SellerBankAccount != null) existing.SellerBankAccount = NullIfBlank(input.SellerBankAccount);
        if (input.TemplateName != null) existing.TemplateName = input.TemplateName.Trim();
        existing.InvoiceTemplate = formNo;
        existing.InvoiceSeries = series;
        if (input.TemplateType != null) existing.TemplateType = input.TemplateType.Trim().ToUpperInvariant();
        if (input.LogoPath != null) existing.LogoPath = NullIfBlank(input.LogoPath);
        if (input.BackgroundFile != null) existing.BackgroundFile = NullIfBlank(input.BackgroundFile);
        if (input.FooterNote != null) existing.FooterNote = NullIfBlank(input.FooterNote);
        if (input.IsDefault.HasValue) existing.IsDefault = input.IsDefault.Value;
        if (input.IsActive.HasValue) existing.IsActive = input.IsActive.Value;
        existing.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật mẫu hóa đơn {existing.TemplateCode}.", existing);
    }

    public async Task<(bool ok, string msg, InvoiceTemplateConfig? tpl)> ActivateInvoiceTemplateConfigAsync(int id, bool setDefault = true, string? actor = null)
    {
        var existing = await db.InvoiceTemplateConfigs.FirstOrDefaultAsync(t => t.Id == id);
        if (existing == null) return (false, "ERR_TEMPLATE_NOT_FOUND: Không tìm thấy mẫu hóa đơn.", null);

        existing.IsActive = true;
        if (setDefault)
        {
            var others = await db.InvoiceTemplateConfigs.Where(t => t.Id != id && t.TaxCode == existing.TaxCode && t.IsDefault).ToListAsync();
            foreach (var o in others) o.IsDefault = false;
            existing.IsDefault = true;
        }
        existing.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return (true, $"Đã kích hoạt mẫu hóa đơn {existing.TemplateCode}.", existing);
    }

    public async Task<(bool ok, string msg)> DeleteInvoiceTemplateConfigAsync(int id)
    {
        var existing = await db.InvoiceTemplateConfigs.FirstOrDefaultAsync(t => t.Id == id);
        if (existing == null) return (false, "ERR_TEMPLATE_NOT_FOUND: Không tìm thấy mẫu hóa đơn.");
        db.InvoiceTemplateConfigs.Remove(existing);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa mẫu hóa đơn {existing.TemplateCode}.");
    }

    private static bool IsValidImagePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return true;
        var ext = Path.GetExtension(path.Trim());
        return !string.IsNullOrEmpty(ext) && _allowedImgExt.Contains(ext);
    }

    // ===== Wave 4 Screen 5: Invoice_Invoice/InvoiceOut.cshtml (Quản lý Hóa đơn đầu vào) =====
    public Task<List<InvoiceInput>> InvoiceInputsAsync(InvoiceInputFilter? filter = null)
    {
        var query = db.InvoiceInputs.Include(i => i.Nnt).AsQueryable();
        if (filter != null)
        {
            if (!string.IsNullOrWhiteSpace(filter.CustomerMst))
            {
                var cmst = filter.CustomerMst.Trim();
                query = query.Where(i => i.CustomerMst == cmst);
            }
            if (!string.IsNullOrWhiteSpace(filter.Mst))
            {
                var mst = filter.Mst.Trim();
                query = query.Where(i => i.Mst == mst);
            }
            if (!string.IsNullOrWhiteSpace(filter.NntFullName))
            {
                var pat = $"%{filter.NntFullName.Trim()}%";
                query = query.Where(i => EF.Functions.Like(i.NntFullName, pat));
            }
            if (!string.IsNullOrWhiteSpace(filter.FormNo))
            {
                var formNo = filter.FormNo.Trim();
                query = query.Where(i => i.FormNo == formNo);
            }
            if (!string.IsNullOrWhiteSpace(filter.Sign))
            {
                var sign = filter.Sign.Trim();
                query = query.Where(i => i.Sign == sign);
            }
            if (!string.IsNullOrWhiteSpace(filter.InvoiceNo))
            {
                var invNo = filter.InvoiceNo.Trim();
                query = query.Where(i => i.InvoiceNo == invNo);
            }
            if (!string.IsNullOrWhiteSpace(filter.InvoiceCode))
            {
                var code = filter.InvoiceCode.Trim();
                query = query.Where(i => i.InvoiceCode == code);
            }
            if (!string.IsNullOrWhiteSpace(filter.InvoiceStatus))
            {
                var st = filter.InvoiceStatus.Trim().ToUpperInvariant();
                query = query.Where(i => i.InvoiceStatus == st);
            }
            if (filter.NgayHdFrom.HasValue)
            {
                var f = filter.NgayHdFrom.Value.Date;
                query = query.Where(i => i.InvoiceDateUtc >= f);
            }
            if (filter.NgayHdTo.HasValue)
            {
                var t = filter.NgayHdTo.Value.Date.AddDays(1);
                query = query.Where(i => i.InvoiceDateUtc < t);
            }
        }
        return query.OrderByDescending(i => i.InvoiceDateUtc).ThenByDescending(i => i.Id).ToListAsync();
    }

    public Task<InvoiceInput?> GetInvoiceInputAsync(int id)
        => db.InvoiceInputs.Include(i => i.Nnt).FirstOrDefaultAsync(i => i.Id == id);

    public async Task<(bool ok, string msg, InvoiceInput? inv)> CreateInvoiceInputAsync(InvoiceInput input, string? actor = null)
    {
        var (mstOk, _) = ValidateMstChecksum(input.Mst);
        if (!mstOk)
            return (false, "ERR_TAXCODE_INVALID: MST bên bán hóa đơn đầu vào không hợp lệ!", null);
        var (cmstOk, _) = ValidateMstChecksum(input.CustomerMst);
        if (!cmstOk)
            return (false, "ERR_TAXCODE_INVALID: MST bên mua hóa đơn đầu vào không hợp lệ!", null);
        if (string.IsNullOrWhiteSpace(input.NntFullName))
            return (false, "Tên bên bán (NNTFullName) không được trống!", null);
        if (string.IsNullOrWhiteSpace(input.FormNo) || string.IsNullOrWhiteSpace(input.Sign) || string.IsNullOrWhiteSpace(input.InvoiceNo))
            return (false, "Mẫu số, Ký hiệu và Số hóa đơn đầu vào không được trống!", null);
        if (input.TotalValInvoice < 0 || input.TotalValVat < 0 || input.TotalValPmt < 0)
            return (false, "Giá trị hóa đơn đầu vào không được âm!", null);

        var mst = input.Mst!.Trim();
        var cmst = input.CustomerMst!.Trim();
        var formNo = input.FormNo.Trim();
        var sign = input.Sign.Trim().ToUpperInvariant();
        var invNo = input.InvoiceNo.Trim();

        if (await db.InvoiceInputs.AnyAsync(i => i.Mst == mst && i.FormNo == formNo && i.Sign == sign && i.InvoiceNo == invNo))
            return (false, $"ERR_INVOICE_INPUT_EXISTS: Hóa đơn đầu vào {mst} - {formNo}/{sign}/{invNo} đã tồn tại!", null);

        var code = string.IsNullOrWhiteSpace(input.InvoiceCode)
            ? $"INP-{DateTime.UtcNow:yyyyMMddHHmmss}-{_rng.Next(10, 99)}"
            : input.InvoiceCode.Trim();
        if (await db.InvoiceInputs.AnyAsync(i => i.InvoiceCode == code))
            return (false, $"Số tra cứu hóa đơn đầu vào {code} đã tồn tại!", null);

        var buyerNnt = await db.Nnts.FirstOrDefaultAsync(n => n.Mst == cmst);
        var totalPmt = input.TotalValPmt > 0 ? input.TotalValPmt : input.TotalValInvoice + input.TotalValVat;

        var entity = new InvoiceInput
        {
            NntId = buyerNnt?.Id,
            InvoiceCode = code,
            Mst = mst,
            NntFullName = input.NntFullName.Trim(),
            NntFullAddress = NullIfBlank(input.NntFullAddress),
            NntPhone = NullIfBlank(input.NntPhone),
            NntEmail = NullIfBlank(input.NntEmail),
            NntAccNo = NullIfBlank(input.NntAccNo),
            NntBankName = NullIfBlank(input.NntBankName),
            CustomerMst = cmst,
            CustomerNntCode = NullIfBlank(input.CustomerNntCode),
            CustomerNntName = string.IsNullOrWhiteSpace(input.CustomerNntName) ? (buyerNnt?.Name ?? cmst) : input.CustomerNntName.Trim(),
            CustomerNntAddress = NullIfBlank(input.CustomerNntAddress) ?? buyerNnt?.Address,
            CustomerNntBuyerName = NullIfBlank(input.CustomerNntBuyerName),
            FormNo = formNo,
            Sign = sign,
            InvoiceNo = invNo,
            InvoiceDateUtc = input.InvoiceDateUtc == default ? DateTime.Today : input.InvoiceDateUtc.Date,
            TInvoiceCode = NullIfBlank(input.TInvoiceCode),
            PaymentMethodCode = string.IsNullOrWhiteSpace(input.PaymentMethodCode) ? "TMCK" : input.PaymentMethodCode.Trim().ToUpperInvariant(),
            CurrencyCode = string.IsNullOrWhiteSpace(input.CurrencyCode) ? "VND" : input.CurrencyCode.Trim().ToUpperInvariant(),
            CurrencyRate = input.CurrencyRate > 0 ? input.CurrencyRate : 1m,
            TotalValInvoice = input.TotalValInvoice,
            TotalValVat = input.TotalValVat,
            TotalValPmt = totalPmt,
            ValGoodsNotTaxable = input.ValGoodsNotTaxable,
            ValGoodsNotChargeTax = input.ValGoodsNotChargeTax,
            ValGoodsVat5 = input.ValGoodsVat5,
            ValVat5 = input.ValVat5,
            ValGoodsVat8 = input.ValGoodsVat8,
            ValVat8 = input.ValVat8,
            ValGoodsVat10 = input.ValGoodsVat10,
            ValVat10 = input.ValVat10,
            InvoiceVerifyCqtCode = NullIfBlank(input.InvoiceVerifyCqtCode),
            InvoiceStatus = string.IsNullOrWhiteSpace(input.InvoiceStatus) ? "PENDING" : input.InvoiceStatus.Trim().ToUpperInvariant(),
            FlagChange = string.IsNullOrWhiteSpace(input.FlagChange) ? "1" : input.FlagChange.Trim(),
            EmailSend = NullIfBlank(input.EmailSend),
            Remark = NullIfBlank(input.Remark),
            CreateBy = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim()
        };
        db.InvoiceInputs.Add(entity);
        await db.SaveChangesAsync();
        return (true, $"Đã lưu hóa đơn đầu vào {entity.Sign}-{entity.InvoiceNo} ({entity.InvoiceCode}).", entity);
    }

    public async Task<(bool ok, string msg, InvoiceInput? inv)> UpdateInvoiceInputAsync(int id, InvoiceInputUpdateInput input, string? actor = null)
    {
        var existing = await db.InvoiceInputs.FirstOrDefaultAsync(i => i.Id == id);
        if (existing == null) return (false, "Không tìm thấy hóa đơn đầu vào.", null);

        if (input.TotalValInvoice.HasValue && input.TotalValInvoice.Value < 0) return (false, "Tiền hàng không được âm.", null);
        if (input.TotalValVat.HasValue && input.TotalValVat.Value < 0) return (false, "Tiền thuế không được âm.", null);
        if (input.TotalValPmt.HasValue && input.TotalValPmt.Value < 0) return (false, "Tổng thanh toán không được âm.", null);

        if (input.NntFullName != null) existing.NntFullName = input.NntFullName.Trim();
        if (input.NntFullAddress != null) existing.NntFullAddress = NullIfBlank(input.NntFullAddress);
        if (input.NntPhone != null) existing.NntPhone = NullIfBlank(input.NntPhone);
        if (input.NntEmail != null) existing.NntEmail = NullIfBlank(input.NntEmail);
        if (input.CustomerNntName != null) existing.CustomerNntName = input.CustomerNntName.Trim();
        if (input.CustomerNntAddress != null) existing.CustomerNntAddress = NullIfBlank(input.CustomerNntAddress);
        if (input.CustomerNntBuyerName != null) existing.CustomerNntBuyerName = NullIfBlank(input.CustomerNntBuyerName);
        if (input.PaymentMethodCode != null) existing.PaymentMethodCode = input.PaymentMethodCode.Trim().ToUpperInvariant();
        if (input.CurrencyCode != null) existing.CurrencyCode = input.CurrencyCode.Trim().ToUpperInvariant();
        if (input.CurrencyRate.HasValue) existing.CurrencyRate = input.CurrencyRate.Value;
        if (input.TotalValInvoice.HasValue) existing.TotalValInvoice = input.TotalValInvoice.Value;
        if (input.TotalValVat.HasValue) existing.TotalValVat = input.TotalValVat.Value;
        if (input.TotalValPmt.HasValue) existing.TotalValPmt = input.TotalValPmt.Value;
        if (input.ValGoodsNotTaxable.HasValue) existing.ValGoodsNotTaxable = input.ValGoodsNotTaxable.Value;
        if (input.ValGoodsNotChargeTax.HasValue) existing.ValGoodsNotChargeTax = input.ValGoodsNotChargeTax.Value;
        if (input.ValGoodsVat5.HasValue) existing.ValGoodsVat5 = input.ValGoodsVat5.Value;
        if (input.ValVat5.HasValue) existing.ValVat5 = input.ValVat5.Value;
        if (input.ValGoodsVat8.HasValue) existing.ValGoodsVat8 = input.ValGoodsVat8.Value;
        if (input.ValVat8.HasValue) existing.ValVat8 = input.ValVat8.Value;
        if (input.ValGoodsVat10.HasValue) existing.ValGoodsVat10 = input.ValGoodsVat10.Value;
        if (input.ValVat10.HasValue) existing.ValVat10 = input.ValVat10.Value;
        if (input.InvoiceVerifyCqtCode != null) existing.InvoiceVerifyCqtCode = NullIfBlank(input.InvoiceVerifyCqtCode);
        if (input.InvoiceStatus != null) existing.InvoiceStatus = input.InvoiceStatus.Trim().ToUpperInvariant();
        if (input.EmailSend != null) existing.EmailSend = NullIfBlank(input.EmailSend);
        if (input.Remark != null) existing.Remark = NullIfBlank(input.Remark);
        existing.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật hóa đơn đầu vào {existing.InvoiceCode}.", existing);
    }

    public async Task<(bool ok, string msg, InvoiceInput? inv)> VerifyInvoiceInputAsync(int id, string status, string? verifyCode = null, string? actor = null)
    {
        var existing = await db.InvoiceInputs.FirstOrDefaultAsync(i => i.Id == id);
        if (existing == null) return (false, "Không tìm thấy hóa đơn đầu vào.", null);
        var st = (status ?? "").Trim().ToUpperInvariant();
        if (st is not ("APPROVED" or "REJECTED" or "CANCELLED" or "PENDING"))
            return (false, "Trạng thái hóa đơn đầu vào phải là PENDING/APPROVED/REJECTED/CANCELLED.", null);
        existing.InvoiceStatus = st;
        if (!string.IsNullOrWhiteSpace(verifyCode)) existing.InvoiceVerifyCqtCode = verifyCode.Trim();
        existing.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật trạng thái hóa đơn đầu vào {existing.InvoiceCode} → {st}.", existing);
    }

    public async Task<(bool ok, string msg)> DeleteInvoiceInputAsync(int id)
    {
        var existing = await db.InvoiceInputs.FirstOrDefaultAsync(i => i.Id == id);
        if (existing == null) return (false, "Không tìm thấy hóa đơn đầu vào.");
        if (existing.InvoiceStatus == "APPROVED")
            return (false, "ERR_STATUS_LOCKED: Hóa đơn đầu vào đã duyệt hợp lệ không thể xóa.");
        db.InvoiceInputs.Remove(existing);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa hóa đơn đầu vào {existing.InvoiceCode}.");
    }

    // ===== Wave 4 Screen 6: Report/Rpt_InvoiceInvoice_ResultUsed.cshtml =====
    public async Task<List<RptInvoiceResultUsedRow>> GetInvoiceUsageReportAsync(
        string? mst = null, string? invoiceType = null, string? formNo = null, string? sign = null, DateTime? fromDate = null, DateTime? toDate = null)
    {
        var from = (fromDate ?? new DateTime(DateTime.Today.Year, 1, 1)).Date;
        var to = (toDate ?? DateTime.Today).Date.AddDays(1);

        var tempQuery = db.TempInvoices.Include(t => t.Nnt).AsQueryable();
        var invQuery = db.Invoices.Include(i => i.Nnt).AsQueryable();

        if (!string.IsNullOrWhiteSpace(mst))
        {
            var m = mst.Trim();
            tempQuery = tempQuery.Where(t => t.Nnt != null && t.Nnt.Mst == m);
            invQuery = invQuery.Where(i => i.Nnt != null && i.Nnt.Mst == m);
        }
        if (!string.IsNullOrWhiteSpace(invoiceType))
        {
            var it = invoiceType.Trim();
            tempQuery = it == "01GTKT"
                ? tempQuery.Where(t => t.InvoiceType == it || string.IsNullOrEmpty(t.InvoiceType))
                : tempQuery.Where(t => t.InvoiceType == it);
            invQuery = it == "01GTKT"
                ? invQuery.Where(i => i.InvoiceType == it || string.IsNullOrEmpty(i.InvoiceType))
                : invQuery.Where(i => i.InvoiceType == it);
        }
        if (!string.IsNullOrWhiteSpace(formNo))
        {
            var fn = formNo.Trim();
            tempQuery = tempQuery.Where(t => t.FormNo == fn);
            invQuery = invQuery.Where(i => i.FormNo == fn);
        }
        if (!string.IsNullOrWhiteSpace(sign))
        {
            var sg = sign.Trim();
            tempQuery = tempQuery.Where(t => t.Symbol == sg);
            invQuery = invQuery.Where(i => i.Symbol == sg);
        }

        var temps = await tempQuery.ToListAsync();
        var invs = await invQuery.ToListAsync();

        var groups = new Dictionary<string, (TempInvoice? tpl, List<Invoice> list)>(StringComparer.OrdinalIgnoreCase);
        foreach (var t in temps)
        {
            var key = $"{t.InvoiceType ?? "01GTKT"}|{t.FormNo ?? "1"}|{t.Symbol ?? ""}";
            if (!groups.ContainsKey(key)) groups[key] = (t, new List<Invoice>());
        }
        foreach (var i in invs)
        {
            var key = $"{i.InvoiceType ?? "01GTKT"}|{i.FormNo ?? "1"}|{i.Symbol ?? ""}";
            if (!groups.TryGetValue(key, out var g)) g = (null, new List<Invoice>());
            g.list.Add(i);
            groups[key] = g;
        }

        var rows = new List<RptInvoiceResultUsedRow>();
        foreach (var kv in groups)
        {
            var tpl = kv.Value.tpl;
            var allInvs = kv.Value.list;
            var parts = kv.Key.Split('|');
            var invType = parts[0];
            var fNo = parts[1];
            var sym = parts[2];

            var beforePeriodCount = allInvs.Count(i => i.IssuedDate < from && i.Status != InvoiceStatus.Draft);
            var inPeriod = allInvs.Where(i => i.IssuedDate >= from && i.IssuedDate < to && i.Status != InvoiceStatus.Draft).ToList();
            var usedList = inPeriod.Where(i => i.Status is InvoiceStatus.Accepted or InvoiceStatus.Sent).ToList();
            var cancelList = inPeriod.Where(i => i.Status == InvoiceStatus.Cancelled).ToList();
            var delList = inPeriod.Where(i => i.Status == InvoiceStatus.Rejected).ToList();

            int rangeStart = tpl?.StartInvoiceNo ?? 1;
            int rangeEnd = tpl?.EndInvoiceNo ?? Math.Max(1000, beforePeriodCount + inPeriod.Count);
            int totalCap = Math.Max(0, rangeEnd - rangeStart + 1);
            int k1Start = rangeStart + beforePeriodCount;
            int k1TongSo = Math.Max(0, rangeEnd - k1Start + 1);

            var orderedNos = inPeriod.Select(i => i.No).Where(n => !string.IsNullOrWhiteSpace(n)).OrderBy(n => n).ToList();
            int k2Total = usedList.Count + delList.Count + cancelList.Count;
            int k3Remain = Math.Max(0, k1TongSo - k2Total);
            int k3Start = k3Remain > 0 ? k1Start + k2Total : 0;

            rows.Add(new RptInvoiceResultUsedRow
            {
                TInvoiceCode = tpl?.TInvoiceCode ?? $"AUTO_{fNo}_{sym}",
                InvoiceType = invType,
                InvoiceTypeName = invType == "02GTTT" ? "Hóa đơn bán hàng" : "Hóa đơn GTGT",
                FormNo = fNo,
                Sign = sym,
                K1TongSo = k1TongSo,
                K1BeginPeriodStart = beforePeriodCount == 0 && tpl != null ? rangeStart.ToString("D8") : (k1Start <= rangeEnd ? k1Start.ToString("D8") : ""),
                K1BeginPeriodEnd = k1Start <= rangeEnd ? rangeEnd.ToString("D8") : "",
                K1InPeriodStart = tpl != null && tpl.CreatedAt >= from && tpl.CreatedAt < to ? rangeStart.ToString("D8") : "",
                K1InPeriodEnd = tpl != null && tpl.CreatedAt >= from && tpl.CreatedAt < to ? rangeEnd.ToString("D8") : "",
                K2TongSoStart = orderedNos.FirstOrDefault(),
                K2TongSoEnd = orderedNos.LastOrDefault(),
                K2Total = k2Total,
                K2TotalUsed = usedList.Count,
                K2TotalDel = delList.Count,
                K2ListInvoiceNoDel = string.Join(", ", delList.Select(d => d.No)),
                K2TotalLost = 0,
                K2ListInvoiceNoLost = "",
                K2TotalCancel = cancelList.Count,
                K2CancelFrom = cancelList.OrderBy(c => c.No).Select(c => c.No).FirstOrDefault(),
                K2CancelTo = cancelList.OrderBy(c => c.No).Select(c => c.No).LastOrDefault(),
                K3EndPeriodStart = k3Remain > 0 ? k3Start.ToString("D8") : "",
                K3EndPeriodEnd = k3Remain > 0 ? rangeEnd.ToString("D8") : "",
                K3EndPeriodRemain = k3Remain
            });
        }
        return rows.OrderBy(r => r.FormNo).ThenBy(r => r.Sign).ToList();
    }

    public string BuildInvoiceUsageReportXml(
        List<RptInvoiceResultUsedRow> rows, string mst, string? sellerName, DateTime fromDate, DateTime toDate, string kieuKy = "Q", string kyKk = "1/2026")
    {
        static string Esc(string? s) => System.Security.SecurityElement.Escape(s ?? "") ?? "";
        var sb = new System.Text.StringBuilder();
        sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
        sb.Append("<HSoThueDTu xmlns=\"http://kekhaithue.gdt.gov.vn/TKhaiThue\">");
        sb.Append("<HSoKhaiThue><TTinChung>");
        sb.Append("<TTinDVu><maDVu>Q-Invoice</maDVu><tenDVu>Dich vu hoa don dien tu MiniTVAN</tenDVu><pbanDVu>1.0.1</pbanDVu><ttinNhaCCapDVu>idocNet</ttinNhaCCapDVu></TTinDVu>");
        sb.Append($"<TTinTKhaiThue><TKhaiThue><maTKhai>BC26/AC</maTKhai><tenTKhai>Báo cáo tình hình sử dụng hóa đơn</tenTKhai><KyKKhaiThue><kieuKy>{Esc(kieuKy)}</kieuKy><kyKKhai>{Esc(kyKk)}</kyKKhai><kyKKhaiTuNgay>{fromDate:yyyy-MM-dd}</kyKKhaiTuNgay><kyKKhaiDenNgay>{toDate:yyyy-MM-dd}</kyKKhaiDenNgay></KyKKhaiThue><NNT><mst>{Esc(mst)}</mst><tenNNT>{Esc(sellerName)}</tenNNT></NNT></TKhaiThue></TTinTKhaiThue>");
        sb.Append("</TTinChung><CTieuTKhaiChinh><ChiTiet>");
        int stt = 0;
        foreach (var r in rows)
        {
            stt++;
            sb.Append($"<Dong id=\"{stt}\">");
            sb.Append($"<tenLoaiHDon>{Esc(r.InvoiceTypeName)}</tenLoaiHDon>");
            sb.Append($"<mauSoHDon>{Esc(r.FormNo)}</mauSoHDon>");
            sb.Append($"<kyHieuHDon>{Esc(r.Sign)}</kyHieuHDon>");
            sb.Append($"<tongSo>{r.K1TongSo}</tongSo>");
            sb.Append($"<daSuDung>{r.K2TotalUsed}</daSuDung>");
            sb.Append($"<xoaBo>{r.K2TotalDel}</xoaBo>");
            sb.Append($"<mat>{r.K2TotalLost}</mat>");
            sb.Append($"<huy>{r.K2TotalCancel}</huy>");
            sb.Append($"<tonCuoiKy>{r.K3EndPeriodRemain}</tonCuoiKy>");
            sb.Append("</Dong>");
        }
        sb.Append("</ChiTiet></CTieuTKhaiChinh></HSoKhaiThue></HSoThueDTu>");
        return sb.ToString();
    }

    private static string? NullIfBlank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
