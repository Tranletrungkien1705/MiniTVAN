using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Models;

namespace MiniTVAN.Services;

public interface ITurboBWave5Service
{
    // 1-4. Register/SendMail* (SendMail, SendMailActive, SendMailIsDelete, SendMailRegister)
    Task<(List<SendMailTemplateLog> items, int total)> SearchSendMailLogsAsync(string? templateType = null, string? mst = null, string? status = null, string? q = null, int page = 1, int pageSize = 20);
    Task<SendMailTemplateLog?> GetSendMailLogAsync(string mailLogCode);
    Task<(bool ok, string msg, SendMailTemplateLog? item)> SaveAndSendMailAsync(SendMailReq req, string actor = "admin");
    Task<(bool ok, string msg, SendMailTemplateLog? item)> UpdateSendMailLogAsync(string mailLogCode, SendMailPatch patch, string actor = "admin");
    Task<(bool ok, string msg)> DeleteSendMailLogAsync(string mailLogCode);
    string RenderSendMailBodyHtml(SendMailTemplateLog log);

    // 5. InvoiceTempGroup/ShowAllInvoiceTempGroup
    Task<(List<InvoiceTempGroup> items, int total)> ShowAllInvoiceTempGroupAsync(string? mst = null, string? vatType = null, string? flagActive = null, string? q = null, int page = 1, int pageSize = 50);
    Task<(bool ok, string msg, InvoiceTempGroup? item)> SaveShowAllTempGroupAsync(InvoiceTempGroupReq req, string actor = "admin");
    Task<(bool ok, string msg, InvoiceTempGroup? item)> ToggleTempGroupActiveAsync(string code, string actor = "admin");

    // 6. Hist_RegisterServices/Template
    Task<(List<HistRegisterTemplateConfig> items, int total)> SearchHistTemplatesAsync(string? mst = null, string? viewType = null, string? q = null, int page = 1, int pageSize = 20);
    Task<HistRegisterTemplateConfig?> GetHistTemplateAsync(string templateCode);
    Task<(bool ok, string msg, HistRegisterTemplateConfig? item)> SaveHistTemplateAsync(HistRegisterTemplateReq req, string actor = "admin");
    Task<(bool ok, string msg, HistRegisterTemplateConfig? item)> UpdateHistTemplateAsync(string templateCode, HistRegisterTemplatePatch patch, string actor = "admin");
    Task<(bool ok, string msg)> DeleteHistTemplateAsync(string templateCode);

    // 7-11. Invoice_Invoice/NVAT & MauDong_* (1VAT_Thead, 1VAT_Tbody, NVAT_Thead, NVAT_Tbody)
    Task<List<MstVatRate>> GetVatRatesAsync(bool activeOnly = true);
    Task<List<TempInvoiceSortColumn>> GetSortColumnsAsync(string vatMode, string? tInvoiceCode = null);
    Task<List<MstColumnConfig>> GetColumnConfigsAsync(string? tableName = null);
    Task<(bool ok, string msg, TempInvoiceSortColumn? item)> UpsertSortColumnAsync(TempInvoiceSortColumnReq req, string actor = "admin");
    Task<(bool ok, string msg, TempInvoiceSortColumn? item)> UpdateSortColumnAsync(int id, TempInvoiceSortColumnPatch patch, string actor = "admin");
    Task<(bool ok, string msg)> DeleteSortColumnAsync(int id);
    (bool ok, string msg, NvatInvoiceCalcResult result) CalculateNvatInvoice(NvatInvoiceCalcReq req, IReadOnlyDictionary<string, MstVatRate>? vatMap = null);
    Task<(bool ok, string msg, Invoice? invoice, NvatInvoiceCalcResult? calc)> SaveNvatInvoiceAsync(NvatInvoiceCalcReq req, string actor = "admin");
    Task<List<Invoice>> GetNvatInvoicesAsync(string? q = null, string? vatMode = null);
    Task<Invoice?> GetNvatInvoiceAsync(string invoiceCode);
}

public class TurboBWave5Service(AppDbContext db) : ITurboBWave5Service
{
    private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);
    private static readonly HashSet<string> ValidTemplateTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "INVOICE_GUIDE", "ACCOUNT_ACTIVE", "INVOICE_DELETED", "REGISTER_ORDER"
    };
    private static readonly HashSet<string> ValidViewTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "create", "update", "detail"
    };
    private static readonly HashSet<string> ValidHtdk = new(StringComparer.OrdinalIgnoreCase) { "1", "2" };
    private static readonly HashSet<string> ValidHthuc = new(StringComparer.OrdinalIgnoreCase) { "1", "2" };
    private static readonly HashSet<string> ValidPtghdon = new(StringComparer.OrdinalIgnoreCase) { "1", "2" };
    private static readonly HashSet<string> ValidVatTypes = new(StringComparer.OrdinalIgnoreCase) { "1VAT", "nVAT" };
    private static readonly HashSet<string> ValidSpecPrdTypes = new(StringComparer.OrdinalIgnoreCase) { "SPEC", "PRODUCT_ID" };

    private static string NowStr() => DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
    private static string Enc(string? v) => WebUtility.HtmlEncode(v ?? "");
    private static string NormFlag(string? v, string fallback = "1")
    {
        if (string.IsNullOrWhiteSpace(v)) return fallback;
        var s = v.Trim().ToLowerInvariant();
        if (s is "1" or "true" or "on" or "yes") return "1";
        if (s is "0" or "false" or "off" or "no") return "0";
        return fallback;
    }

    // ===== 1-4. Register/SendMail* =====
    public async Task<(List<SendMailTemplateLog> items, int total)> SearchSendMailLogsAsync(
        string? templateType = null, string? mst = null, string? status = null, string? q = null, int page = 1, int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 5, 100);
        var query = db.SendMailTemplateLogs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(templateType))
        {
            var tt = templateType.Trim().ToUpperInvariant();
            query = query.Where(x => x.TemplateType == tt);
        }
        if (!string.IsNullOrWhiteSpace(mst))
        {
            var m = mst.Trim();
            query = query.Where(x => x.MST == m);
        }
        if (!string.IsNullOrWhiteSpace(status))
        {
            var st = status.Trim().ToUpperInvariant();
            query = query.Where(x => x.Status == st);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{q.Trim()}%";
            query = query.Where(x =>
                EF.Functions.Like(x.MailLogCode, pat) ||
                EF.Functions.Like(x.RecipientEmail, pat) ||
                EF.Functions.Like(x.Subject, pat) ||
                (x.InvoiceNo != null && EF.Functions.Like(x.InvoiceNo, pat)) ||
                (x.LookupCode != null && EF.Functions.Like(x.LookupCode, pat)));
        }

        var total = await query.CountAsync();
        var items = await query.OrderByDescending(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        return (items, total);
    }

    public Task<SendMailTemplateLog?> GetSendMailLogAsync(string mailLogCode)
    {
        var code = (mailLogCode ?? "").Trim();
        return db.SendMailTemplateLogs.FirstOrDefaultAsync(x => x.MailLogCode == code);
    }

    public async Task<(bool ok, string msg, SendMailTemplateLog? item)> SaveAndSendMailAsync(SendMailReq req, string actor = "admin")
    {
        var ttype = string.IsNullOrWhiteSpace(req.TemplateType) ? "INVOICE_GUIDE" : req.TemplateType.Trim().ToUpperInvariant();
        if (!ValidTemplateTypes.Contains(ttype))
            return (false, $"{TurboBWave5Errors.EmailInvalidValue}: Loại mẫu email '{ttype}' không hợp lệ.", null);

        var to = (req.RecipientEmail ?? "").Trim();
        if (string.IsNullOrWhiteSpace(to))
            return (false, $"{TurboBWave5Errors.EmailToNotFound}: Email người nhận không được trống.", null);
        if (!EmailRegex.IsMatch(to))
            return (false, $"{TurboBWave5Errors.EmailToInvalid}: Email người nhận '{to}' không đúng định dạng.", null);

        if (!string.IsNullOrWhiteSpace(req.CcEmail))
        {
            foreach (var cc in req.CcEmail.Split(',', ';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (!EmailRegex.IsMatch(cc))
                    return (false, $"{TurboBWave5Errors.InvoiceInvalidEmailSend}: Email CC '{cc}' không hợp lệ.", null);
            }
        }

        var code = string.IsNullOrWhiteSpace(req.MailLogCode)
            ? $"MAIL-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}"
            : req.MailLogCode.Trim();

        if (await db.SendMailTemplateLogs.AnyAsync(x => x.MailLogCode == code))
            return (false, $"{TurboBWave5Errors.EmailBatchExist}: Mã email '{code}' đã tồn tại.", null);

        var defaultSubject = ttype switch
        {
            "ACCOUNT_ACTIVE" => "Kích hoạt tài khoản dịch vụ Hóa đơn điện tử Q-Invoice",
            "INVOICE_DELETED" => "THÔNG BÁO XÓA HÓA ĐƠN ĐIỆN TỬ",
            "REGISTER_ORDER" => "VinaTVAN thông báo tài khoản đăng nhập và xác nhận đơn đặt hàng phần mềm Q-invoice",
            _ => "HƯỚNG DẪN NHẬN HÓA ĐƠN ĐIỆN TỬ/ HÓA ĐƠN XÁC THỰC"
        };

        var log = new SendMailTemplateLog
        {
            MailLogCode = code,
            TemplateType = ttype,
            MST = string.IsNullOrWhiteSpace(req.MST) ? "0101243150" : req.MST.Trim(),
            CompanyName = string.IsNullOrWhiteSpace(req.CompanyName) ? "Công ty CP Công nghệ VinaTVAN" : req.CompanyName.Trim(),
            RecipientEmail = to,
            CcEmail = string.IsNullOrWhiteSpace(req.CcEmail) ? null : req.CcEmail.Trim(),
            Subject = string.IsNullOrWhiteSpace(req.Subject) ? defaultSubject : req.Subject.Trim(),
            InvoiceFormNo = string.IsNullOrWhiteSpace(req.InvoiceFormNo) ? "01GTKT0/001" : req.InvoiceFormNo.Trim(),
            InvoiceSymbol = string.IsNullOrWhiteSpace(req.InvoiceSymbol) ? "1C26TAA" : req.InvoiceSymbol.Trim(),
            InvoiceNo = string.IsNullOrWhiteSpace(req.InvoiceNo) ? "00000001" : req.InvoiceNo.Trim(),
            InvoiceDate = string.IsNullOrWhiteSpace(req.InvoiceDate) ? DateTime.Today.ToString("dd/MM/yyyy") : req.InvoiceDate.Trim(),
            LookupCode = string.IsNullOrWhiteSpace(req.LookupCode) ? "0026082512345678" : req.LookupCode.Trim(),
            DeletedDate = string.IsNullOrWhiteSpace(req.DeletedDate) ? (ttype == "INVOICE_DELETED" ? DateTime.Today.ToString("dd/MM/yyyy") : null) : req.DeletedDate.Trim(),
            PortalUrl = string.IsNullOrWhiteSpace(req.PortalUrl) ? "https://hoadontvan.com/tracuu/" : req.PortalUrl.Trim(),
            ActivationLink = string.IsNullOrWhiteSpace(req.ActivationLink) ? $"https://hoadontvan.com/register/active?mst={req.MST ?? "0101243150"}" : req.ActivationLink.Trim(),
            UserCode = string.IsNullOrWhiteSpace(req.UserCode) ? to : req.UserCode.Trim(),
            OrderCode = string.IsNullOrWhiteSpace(req.OrderCode) ? null : req.OrderCode.Trim(),
            OrderTotal = req.OrderTotal ?? 0m,
            ContactName = string.IsNullOrWhiteSpace(req.ContactName) ? "Nguyễn Thị Đông" : req.ContactName.Trim(),
            ContactPhone = string.IsNullOrWhiteSpace(req.ContactPhone) ? "0966593148" : req.ContactPhone.Trim(),
            ContactEmail = string.IsNullOrWhiteSpace(req.ContactEmail) ? "support@vinatvan.vn" : req.ContactEmail.Trim(),
            Status = string.IsNullOrWhiteSpace(req.Status) ? "SENT" : req.Status.Trim().ToUpperInvariant(),
            FlagActive = req.FlagActive ? "1" : "0",
            SentAt = NowStr(),
            LogLUDTimeUTC = NowStr(),
            LogLUBy = actor
        };
        log.BodyHtml = RenderSendMailBodyHtml(log);

        db.SendMailTemplateLogs.Add(log);
        await db.SaveChangesAsync();
        return (true, $"Đã tạo & gửi email '{log.MailLogCode}' tới {log.RecipientEmail}.", log);
    }

    public async Task<(bool ok, string msg, SendMailTemplateLog? item)> UpdateSendMailLogAsync(string mailLogCode, SendMailPatch p, string actor = "admin")
    {
        var code = (mailLogCode ?? "").Trim();
        var log = await db.SendMailTemplateLogs.FirstOrDefaultAsync(x => x.MailLogCode == code);
        if (log == null)
            return (false, $"{TurboBWave5Errors.EmailBatchNotFound}: Không tìm thấy bản ghi email '{code}'.", null);

        if (p.TemplateType != null)
        {
            var tt = p.TemplateType.Trim().ToUpperInvariant();
            if (!ValidTemplateTypes.Contains(tt))
                return (false, $"{TurboBWave5Errors.EmailInvalidValue}: TemplateType không hợp lệ.", null);
            log.TemplateType = tt;
        }
        if (p.RecipientEmail != null)
        {
            var to = p.RecipientEmail.Trim();
            if (!EmailRegex.IsMatch(to))
                return (false, $"{TurboBWave5Errors.EmailToInvalid}: Email người nhận '{to}' không hợp lệ.", null);
            log.RecipientEmail = to;
        }
        if (p.CcEmail != null)
        {
            if (string.IsNullOrWhiteSpace(p.CcEmail))
            {
                log.CcEmail = null;
            }
            else
            {
                foreach (var cc in p.CcEmail.Split(',', ';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    if (!EmailRegex.IsMatch(cc))
                        return (false, $"{TurboBWave5Errors.InvoiceInvalidEmailSend}: Email CC '{cc}' không hợp lệ.", null);
                }
                log.CcEmail = p.CcEmail.Trim();
            }
        }
        if (p.Subject != null)
        {
            if (string.IsNullOrWhiteSpace(p.Subject))
                return (false, $"{TurboBWave5Errors.EmailInvalidValue}: Tiêu đề email không được trống.", null);
            log.Subject = p.Subject.Trim();
        }
        if (p.MST != null) log.MST = p.MST.Trim();
        if (p.CompanyName != null) log.CompanyName = p.CompanyName.Trim();
        if (p.InvoiceFormNo != null) log.InvoiceFormNo = p.InvoiceFormNo.Trim();
        if (p.InvoiceSymbol != null) log.InvoiceSymbol = p.InvoiceSymbol.Trim();
        if (p.InvoiceNo != null) log.InvoiceNo = p.InvoiceNo.Trim();
        if (p.InvoiceDate != null) log.InvoiceDate = p.InvoiceDate.Trim();
        if (p.LookupCode != null) log.LookupCode = p.LookupCode.Trim();
        if (p.DeletedDate != null) log.DeletedDate = p.DeletedDate.Trim();
        if (p.PortalUrl != null) log.PortalUrl = p.PortalUrl.Trim();
        if (p.ActivationLink != null) log.ActivationLink = p.ActivationLink.Trim();
        if (p.UserCode != null) log.UserCode = string.IsNullOrWhiteSpace(p.UserCode) ? null : p.UserCode.Trim();
        if (p.OrderCode != null) log.OrderCode = string.IsNullOrWhiteSpace(p.OrderCode) ? null : p.OrderCode.Trim();
        if (p.OrderTotal.HasValue) log.OrderTotal = p.OrderTotal.Value;
        if (p.ContactName != null) log.ContactName = string.IsNullOrWhiteSpace(p.ContactName) ? null : p.ContactName.Trim();
        if (p.ContactPhone != null) log.ContactPhone = string.IsNullOrWhiteSpace(p.ContactPhone) ? null : p.ContactPhone.Trim();
        if (p.ContactEmail != null) log.ContactEmail = string.IsNullOrWhiteSpace(p.ContactEmail) ? null : p.ContactEmail.Trim();
        if (p.Status != null) log.Status = p.Status.Trim().ToUpperInvariant();
        if (p.FlagActive != null) log.FlagActive = NormFlag(p.FlagActive, log.FlagActive);

        log.BodyHtml = RenderSendMailBodyHtml(log);
        log.LogLUDTimeUTC = NowStr();
        log.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật bản ghi email '{code}'.", log);
    }

    public async Task<(bool ok, string msg)> DeleteSendMailLogAsync(string mailLogCode)
    {
        var code = (mailLogCode ?? "").Trim();
        var log = await db.SendMailTemplateLogs.FirstOrDefaultAsync(x => x.MailLogCode == code);
        if (log == null)
            return (false, $"{TurboBWave5Errors.EmailBatchNotFound}: Không tìm thấy bản ghi email '{code}'.");
        db.SendMailTemplateLogs.Remove(log);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa bản ghi email '{code}'.");
    }

    public string RenderSendMailBodyHtml(SendMailTemplateLog m)
    {
        return m.TemplateType switch
        {
            "ACCOUNT_ACTIVE" => $"<div class='mail-tpl'><h4>Chào mừng bạn đến với dịch vụ Hóa đơn điện tử Q-Invoice!</h4><p>Đơn vị: <strong>{Enc(m.CompanyName)}</strong> (MST: <strong>{Enc(m.MST)}</strong>)</p><p>Vui lòng kích hoạt tài khoản tại: <a href='{Enc(m.ActivationLink)}'>{Enc(m.ActivationLink)}</a></p><p>Q-Invoice Team</p></div>",
            "INVOICE_DELETED" => $"<div class='mail-tpl'><h4>THÔNG BÁO XÓA HÓA ĐƠN ĐIỆN TỬ</h4><p>Kính gửi: <strong>{Enc(m.CompanyName)}</strong></p><p>Hóa đơn Mẫu số <b>{Enc(m.InvoiceFormNo)}</b> · Ký hiệu <b>{Enc(m.InvoiceSymbol)}</b> · Số <b>{Enc(m.InvoiceNo)}</b> (Ngày {Enc(m.InvoiceDate)}) đã được xóa ngày <b>{Enc(m.DeletedDate)}</b>. Mã tra cứu: <b>{Enc(m.LookupCode)}</b>.</p></div>",
            "REGISTER_ORDER" => $"<div class='mail-tpl'><h4>Xác nhận tài khoản &amp; Đơn hàng Q-Invoice</h4><p>Kính gửi: <strong>{Enc(m.CompanyName)}</strong> (MST: <strong>{Enc(m.MST)}</strong>)</p><p>Tên đăng nhập: <b>{Enc(m.UserCode)}</b> · Đơn hàng: <b>{Enc(m.OrderCode)}</b> ({m.OrderTotal:N0} VNĐ)</p><p>Cổng đăng nhập: <a href='{Enc(m.PortalUrl)}'>{Enc(m.PortalUrl)}</a></p></div>",
            _ => $"<div class='mail-tpl'><h4>HƯỚNG DẪN NHẬN HÓA ĐƠN ĐIỆN TỬ</h4><p>Kính gửi: <strong>{Enc(m.CompanyName)}</strong></p><p>Mẫu số: <b>{Enc(m.InvoiceFormNo)}</b> · Ký hiệu: <b>{Enc(m.InvoiceSymbol)}</b> · Số HĐ: <b>{Enc(m.InvoiceNo)}</b> · Ngày: <b>{Enc(m.InvoiceDate)}</b> · Mã tra cứu: <b>{Enc(m.LookupCode)}</b></p><p>Tra cứu tại: <a href='{Enc(m.PortalUrl)}'>{Enc(m.PortalUrl)}</a></p></div>"
        };
    }

    // ===== 5. InvoiceTempGroup/ShowAllInvoiceTempGroup =====
    public async Task<(List<InvoiceTempGroup> items, int total)> ShowAllInvoiceTempGroupAsync(
        string? mst = null, string? vatType = null, string? flagActive = null, string? q = null, int page = 1, int pageSize = 50)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 5, 100);
        var query = db.InvoiceTempGroups.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(mst))
        {
            var m = mst.Trim();
            query = query.Where(x => x.Mst == m);
        }
        if (!string.IsNullOrWhiteSpace(vatType))
        {
            var vt = vatType.Trim().ToLowerInvariant();
            query = query.Where(x => x.VatType.ToLower() == vt);
        }
        if (!string.IsNullOrWhiteSpace(flagActive))
        {
            var fa = NormFlag(flagActive, "1");
            query = query.Where(x => x.FlagActive == fa);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{q.Trim()}%";
            query = query.Where(x =>
                EF.Functions.Like(x.InvoiceTGroupCode, pat) ||
                EF.Functions.Like(x.InvoiceTGroupName, pat) ||
                (x.Mst != null && EF.Functions.Like(x.Mst, pat)));
        }

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(x => x.FlagActive)
            .ThenBy(x => x.InvoiceTGroupName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .AsNoTracking().ToListAsync();
        return (items, total);
    }

    public async Task<(bool ok, string msg, InvoiceTempGroup? item)> SaveShowAllTempGroupAsync(InvoiceTempGroupReq req, string actor = "admin")
    {
        var code = (req.InvoiceTGroupCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return (false, $"{TurboBWave5Errors.TempGroupInvalidCode}: Mã loại mẫu không được trống.", null);

        var name = (req.InvoiceTGroupName ?? "").Trim();
        if (string.IsNullOrWhiteSpace(name))
            return (false, $"{TurboBWave5Errors.TempGroupInvalidName}: Tên loại mẫu không được trống.", null);

        var vatType = string.IsNullOrWhiteSpace(req.VATType) ? "1VAT" : req.VATType.Trim();
        if (!ValidVatTypes.Contains(vatType))
            return (false, $"{TurboBWave5Errors.TempGroupInvalidVatType}: VATType phải là '1VAT' hoặc 'nVAT'.", null);

        var specPrd = string.IsNullOrWhiteSpace(req.SpecPrdType) ? "SPEC" : req.SpecPrdType.Trim();
        if (!ValidSpecPrdTypes.Contains(specPrd))
            return (false, $"{TurboBWave5Errors.TempGroupInvalidSpecPrdType}: Spec_Prd_Type phải là 'SPEC' hoặc 'PRODUCT_ID'.", null);

        var existing = await db.InvoiceTempGroups.FirstOrDefaultAsync(x => x.InvoiceTGroupCode == code);
        if (existing == null)
        {
            existing = new InvoiceTempGroup
            {
                InvoiceTGroupCode = code,
                MST = string.IsNullOrWhiteSpace(req.MST) ? "0101243150" : req.MST.Trim(),
                NetworkID = "NET01",
                VATType = string.Equals(vatType, "1VAT", StringComparison.OrdinalIgnoreCase) ? "1VAT" : "nVAT",
                InvoiceTGroupName = name,
                InvoiceTGroupBody = req.InvoiceTGroupBody,
                FilePathThumbnail = req.FilePathThumbnail?.Trim(),
                SpecPrdType = specPrd.ToUpperInvariant(),
                FlagActive = NormFlag(req.FlagActive, "1"),
                TTType = string.IsNullOrWhiteSpace(req.TTType) ? "C" : req.TTType.Trim().ToUpperInvariant(),
                LogLUDTimeUTC = NowStr(),
                LogLUBy = actor
            };
            db.InvoiceTempGroups.Add(existing);
            await db.SaveChangesAsync();
            return (true, $"Đã tạo mới loại mẫu '{code}'.", existing);
        }

        existing.InvoiceTGroupName = name;
        if (!string.IsNullOrWhiteSpace(req.MST)) existing.MST = req.MST.Trim();
        existing.VATType = string.Equals(vatType, "1VAT", StringComparison.OrdinalIgnoreCase) ? "1VAT" : "nVAT";
        existing.SpecPrdType = specPrd.ToUpperInvariant();
        if (req.InvoiceTGroupBody != null) existing.InvoiceTGroupBody = req.InvoiceTGroupBody;
        if (req.FilePathThumbnail != null) existing.FilePathThumbnail = req.FilePathThumbnail.Trim();
        if (req.FlagActive != null) existing.FlagActive = NormFlag(req.FlagActive, existing.FlagActive);
        if (req.TTType != null) existing.TTType = req.TTType.Trim().ToUpperInvariant();
        existing.LogLUDTimeUTC = NowStr();
        existing.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật loại mẫu '{code}'.", existing);
    }

    public async Task<(bool ok, string msg, InvoiceTempGroup? item)> ToggleTempGroupActiveAsync(string code, string actor = "admin")
    {
        var c = (code ?? "").Trim();
        var item = await db.InvoiceTempGroups.FirstOrDefaultAsync(x => x.InvoiceTGroupCode == c);
        if (item == null)
            return (false, $"{TurboBWave5Errors.TempGroupNotFound}: Không tìm thấy loại mẫu '{c}'.", null);

        item.FlagActive = item.FlagActive == "1" ? "0" : "1";
        item.LogLUDTimeUTC = NowStr();
        item.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, $"Đã chuyển FlagActive của '{c}' thành '{item.FlagActive}'.", item);
    }

    // ===== 6. Hist_RegisterServices/Template =====
    public async Task<(List<HistRegisterTemplateConfig> items, int total)> SearchHistTemplatesAsync(
        string? mst = null, string? viewType = null, string? q = null, int page = 1, int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 5, 100);
        var query = db.HistRegisterTemplateConfigs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(mst))
        {
            var m = mst.Trim();
            query = query.Where(x => x.MST == m);
        }
        if (!string.IsNullOrWhiteSpace(viewType))
        {
            var vt = viewType.Trim().ToLowerInvariant();
            query = query.Where(x => x.ViewType == vt);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{q.Trim()}%";
            query = query.Where(x =>
                EF.Functions.Like(x.TemplateCode, pat) ||
                EF.Functions.Like(x.TemplateName, pat) ||
                EF.Functions.Like(x.MST, pat));
        }

        var total = await query.CountAsync();
        var items = await query.OrderByDescending(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        return (items, total);
    }

    public Task<HistRegisterTemplateConfig?> GetHistTemplateAsync(string templateCode)
    {
        var c = (templateCode ?? "").Trim();
        return db.HistRegisterTemplateConfigs.FirstOrDefaultAsync(x => x.TemplateCode == c);
    }

    public async Task<(bool ok, string msg, HistRegisterTemplateConfig? item)> SaveHistTemplateAsync(HistRegisterTemplateReq req, string actor = "admin")
    {
        var code = (req.TemplateCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return (false, $"{TurboBWave5Errors.HistRegisterInvalidHistId}: Mã template tờ khai không được trống.", null);

        var name = string.IsNullOrWhiteSpace(req.TemplateName) ? $"Mẫu 01/ĐKTĐ ({code})" : req.TemplateName.Trim();
        var mst = string.IsNullOrWhiteSpace(req.MST) ? "0101243150" : req.MST.Trim();
        var viewType = string.IsNullOrWhiteSpace(req.ViewType) ? "detail" : req.ViewType.Trim().ToLowerInvariant();
        if (!ValidViewTypes.Contains(viewType))
            return (false, $"{TurboBWave5Errors.HistRegisterInvalidHistId}: ViewType phải là create/update/detail.", null);

        var htdk = string.IsNullOrWhiteSpace(req.DefaultHTDK) ? "1" : req.DefaultHTDK.Trim();
        if (!ValidHtdk.Contains(htdk))
            return (false, $"{TurboBWave5Errors.HistRegisterInvalidHtdk}: HTDK phải là 1 hoặc 2.", null);

        var lhdon = string.IsNullOrWhiteSpace(req.DefaultLHDon) ? "01GTKT" : req.DefaultLHDon.Trim();
        var hthuc = string.IsNullOrWhiteSpace(req.DefaultHThuc) ? "1" : req.DefaultHThuc.Trim();
        if (!ValidHthuc.Contains(hthuc))
            return (false, $"{TurboBWave5Errors.HistRegisterInvalidHthuc}: HThuc phải là 1 hoặc 2.", null);

        var ptghdon = string.IsNullOrWhiteSpace(req.DefaultPTGHDon) ? "1" : req.DefaultPTGHDon.Trim();
        if (!ValidPtghdon.Contains(ptghdon))
            return (false, $"{TurboBWave5Errors.HistRegisterInvalidPtghdon}: PTGHDon phải là 1 hoặc 2.", null);

        var existing = await db.HistRegisterTemplateConfigs.FirstOrDefaultAsync(x => x.TemplateCode == code);
        if (existing == null)
        {
            existing = new HistRegisterTemplateConfig
            {
                TemplateCode = code,
                TemplateName = name,
                MST = mst,
                AddressAPIs = string.IsNullOrWhiteSpace(req.AddressAPIs) ? "http://127.0.0.1:8173/api/v1" : req.AddressAPIs.Trim(),
                CTSPath = req.CTSPath?.Trim(),
                ViewType = viewType,
                DefaultHTDK = htdk,
                DefaultLHDon = lhdon,
                DefaultHThuc = hthuc,
                DefaultPTGHDon = ptghdon,
                FlagActive = req.FlagActive ? "1" : "0",
                LogLUDTimeUTC = NowStr(),
                LogLUBy = actor
            };
            db.HistRegisterTemplateConfigs.Add(existing);
            await db.SaveChangesAsync();
            return (true, $"Đã tạo cấu hình template tờ khai '{code}'.", existing);
        }

        existing.TemplateName = name;
        existing.MST = mst;
        if (req.AddressAPIs != null) existing.AddressAPIs = req.AddressAPIs.Trim();
        if (req.CTSPath != null) existing.CTSPath = req.CTSPath.Trim();
        existing.ViewType = viewType;
        existing.DefaultHTDK = htdk;
        existing.DefaultLHDon = lhdon;
        existing.DefaultHThuc = hthuc;
        existing.DefaultPTGHDon = ptghdon;
        existing.FlagActive = req.FlagActive ? "1" : "0";
        existing.LogLUDTimeUTC = NowStr();
        existing.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật cấu hình template tờ khai '{code}'.", existing);
    }

    public async Task<(bool ok, string msg, HistRegisterTemplateConfig? item)> UpdateHistTemplateAsync(string templateCode, HistRegisterTemplatePatch p, string actor = "admin")
    {
        var c = (templateCode ?? "").Trim();
        var item = await db.HistRegisterTemplateConfigs.FirstOrDefaultAsync(x => x.TemplateCode == c);
        if (item == null)
            return (false, $"{TurboBWave5Errors.HistRegisterNotFound}: Không tìm thấy template '{c}'.", null);

        if (p.DefaultHTDK != null && !ValidHtdk.Contains(p.DefaultHTDK.Trim()))
            return (false, $"{TurboBWave5Errors.HistRegisterInvalidHtdk}: HTDK không hợp lệ.", null);
        if (p.DefaultHThuc != null && !ValidHthuc.Contains(p.DefaultHThuc.Trim()))
            return (false, $"{TurboBWave5Errors.HistRegisterInvalidHthuc}: HThuc không hợp lệ.", null);
        if (p.DefaultPTGHDon != null && !ValidPtghdon.Contains(p.DefaultPTGHDon.Trim()))
            return (false, $"{TurboBWave5Errors.HistRegisterInvalidPtghdon}: PTGHDon không hợp lệ.", null);
        if (p.ViewType != null && !ValidViewTypes.Contains(p.ViewType.Trim()))
            return (false, $"{TurboBWave5Errors.HistRegisterInvalidHistId}: ViewType không hợp lệ.", null);

        if (p.TemplateName != null) item.TemplateName = p.TemplateName.Trim();
        if (p.MST != null) item.MST = p.MST.Trim();
        if (p.AddressAPIs != null) item.AddressAPIs = p.AddressAPIs.Trim();
        if (p.CTSPath != null) item.CTSPath = p.CTSPath.Trim();
        if (p.ViewType != null) item.ViewType = p.ViewType.Trim().ToLowerInvariant();
        if (p.DefaultHTDK != null) item.DefaultHTDK = p.DefaultHTDK.Trim();
        if (p.DefaultLHDon != null) item.DefaultLHDon = p.DefaultLHDon.Trim();
        if (p.DefaultHThuc != null) item.DefaultHThuc = p.DefaultHThuc.Trim();
        if (p.DefaultPTGHDon != null) item.DefaultPTGHDon = p.DefaultPTGHDon.Trim();
        if (p.FlagActive != null) item.FlagActive = NormFlag(p.FlagActive, item.FlagActive);
        item.LogLUDTimeUTC = NowStr();
        item.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật template '{c}'.", item);
    }

    public async Task<(bool ok, string msg)> DeleteHistTemplateAsync(string templateCode)
    {
        var c = (templateCode ?? "").Trim();
        var item = await db.HistRegisterTemplateConfigs.FirstOrDefaultAsync(x => x.TemplateCode == c);
        if (item == null)
            return (false, $"{TurboBWave5Errors.HistRegisterNotFound}: Không tìm thấy template '{c}'.");
        db.HistRegisterTemplateConfigs.Remove(item);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa template '{c}'.");
    }

    // ===== 7-11. Invoice_Invoice/NVAT & MauDong_* =====
    public async Task<List<MstVatRate>> GetVatRatesAsync(bool activeOnly = true)
    {
        var q = db.MstVatRates.AsNoTracking().AsQueryable();
        if (activeOnly) q = q.Where(x => x.FlagActive == "1");
        var list = await q.ToListAsync();
        return list.OrderByDescending(x => x.VATRate).ThenBy(x => x.VATRateCode).ToList();
    }

    public Task<List<TempInvoiceSortColumn>> GetSortColumnsAsync(string vatMode, string? tInvoiceCode = null)
    {
        var mode = string.Equals(vatMode, "1VAT", StringComparison.OrdinalIgnoreCase) ? "1VAT" : "NVAT";
        var q = db.TempInvoiceSortColumns.AsNoTracking().Where(x => x.VATMode == mode && x.FlagActive == "1");
        if (!string.IsNullOrWhiteSpace(tInvoiceCode))
        {
            var tc = tInvoiceCode.Trim();
            q = q.Where(x => x.TInvoiceCode == tc);
        }
        return q.OrderBy(x => x.Idx).ThenBy(x => x.Id).AsNoTracking().ToListAsync();
    }

    public Task<List<MstColumnConfig>> GetColumnConfigsAsync(string? tableName = null)
    {
        var q = db.MstColumnConfigs.AsNoTracking().Where(x => x.FlagActive == "1");
        if (!string.IsNullOrWhiteSpace(tableName))
        {
            var tn = tableName.Trim();
            q = q.Where(x => x.TableName == tn);
        }
        return q.OrderBy(x => x.Id).AsNoTracking().ToListAsync();
    }

    public async Task<(bool ok, string msg, TempInvoiceSortColumn? item)> UpsertSortColumnAsync(TempInvoiceSortColumnReq req, string actor = "admin")
    {
        if (req.Idx <= 0)
            return (false, $"{TurboBWave5Errors.SortColumnInvalidIdx}: Thứ tự cột (Idx) phải > 0.", null);

        var colCode = (req.ColumnCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(colCode))
            return (false, $"{TurboBWave5Errors.ColumnConfigInvalidColumn}: ColumnCode không được trống.", null);

        var mode = string.Equals(req.VATMode, "1VAT", StringComparison.OrdinalIgnoreCase) ? "1VAT" : "NVAT";
        var tInv = string.IsNullOrWhiteSpace(req.TInvoiceCode) ? (mode == "1VAT" ? "MAU_01GTKT_001" : "MAU_NVAT_001") : req.TInvoiceCode.Trim();

        var existing = await db.TempInvoiceSortColumns.FirstOrDefaultAsync(x =>
            x.TInvoiceCode == tInv && x.VATMode == mode && x.ColumnCode == colCode);

        if (existing == null)
        {
            existing = new TempInvoiceSortColumn
            {
                NetworkID = "NET01",
                TInvoiceCode = tInv,
                VATMode = mode,
                ColumnCode = colCode,
                Idx = req.Idx,
                MST = string.IsNullOrWhiteSpace(req.MST) ? "0101243150" : req.MST.Trim(),
                ColumnName = string.IsNullOrWhiteSpace(req.ColumnName) ? colCode : req.ColumnName.Trim(),
                ColumnType = string.IsNullOrWhiteSpace(req.ColumnType) ? "STATIC" : req.ColumnType.Trim().ToUpperInvariant(),
                DBPhysicalType = string.IsNullOrWhiteSpace(req.DBPhysicalType) ? "TEXT" : req.DBPhysicalType.Trim().ToUpperInvariant(),
                FlagActive = req.FlagActive ? "1" : "0",
                LogLUDTimeUTC = NowStr(),
                LogLUBy = actor
            };
            db.TempInvoiceSortColumns.Add(existing);
        }
        else
        {
            existing.Idx = req.Idx;
            if (!string.IsNullOrWhiteSpace(req.ColumnName)) existing.ColumnName = req.ColumnName.Trim();
            if (!string.IsNullOrWhiteSpace(req.ColumnType)) existing.ColumnType = req.ColumnType.Trim().ToUpperInvariant();
            if (!string.IsNullOrWhiteSpace(req.DBPhysicalType)) existing.DBPhysicalType = req.DBPhysicalType.Trim().ToUpperInvariant();
            existing.FlagActive = req.FlagActive ? "1" : "0";
            existing.LogLUDTimeUTC = NowStr();
            existing.LogLUBy = actor;
        }
        await db.SaveChangesAsync();
        return (true, $"Đã lưu cấu hình cột '{colCode}' ({mode}).", existing);
    }

    public async Task<(bool ok, string msg, TempInvoiceSortColumn? item)> UpdateSortColumnAsync(int id, TempInvoiceSortColumnPatch p, string actor = "admin")
    {
        var item = await db.TempInvoiceSortColumns.FirstOrDefaultAsync(x => x.Id == id);
        if (item == null)
            return (false, $"{TurboBWave5Errors.ColumnConfigNotFound}: Không tìm thấy cấu hình cột Id={id}.", null);

        if (p.Idx.HasValue)
        {
            if (p.Idx.Value <= 0)
                return (false, $"{TurboBWave5Errors.SortColumnInvalidIdx}: Idx phải > 0.", null);
            item.Idx = p.Idx.Value;
        }
        if (p.VATMode != null) item.VATMode = string.Equals(p.VATMode, "1VAT", StringComparison.OrdinalIgnoreCase) ? "1VAT" : "NVAT";
        if (p.ColumnName != null) item.ColumnName = p.ColumnName.Trim();
        if (p.ColumnType != null) item.ColumnType = p.ColumnType.Trim().ToUpperInvariant();
        if (p.DBPhysicalType != null) item.DBPhysicalType = p.DBPhysicalType.Trim().ToUpperInvariant();
        if (p.FlagActive != null) item.FlagActive = NormFlag(p.FlagActive, item.FlagActive);
        item.LogLUDTimeUTC = NowStr();
        item.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật cột '{item.ColumnCode}'.", item);
    }

    public async Task<(bool ok, string msg)> DeleteSortColumnAsync(int id)
    {
        var item = await db.TempInvoiceSortColumns.FirstOrDefaultAsync(x => x.Id == id);
        if (item == null)
            return (false, $"{TurboBWave5Errors.ColumnConfigNotFound}: Không tìm thấy cấu hình cột Id={id}.");
        db.TempInvoiceSortColumns.Remove(item);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa cấu hình cột '{item.ColumnCode}'.");
    }

    public (bool ok, string msg, NvatInvoiceCalcResult result) CalculateNvatInvoice(
        NvatInvoiceCalcReq req, IReadOnlyDictionary<string, MstVatRate>? vatMap = null)
    {
        var res = new NvatInvoiceCalcResult();
        if (req.Lines == null || req.Lines.Count == 0)
            return (false, $"{TurboBWave5Errors.InvoiceDtlInvalidType}: Cần ít nhất 1 dòng hàng hóa/dịch vụ.", res);

        var isCktm = req.FlagCKTM == "1";
        var isHdbh = req.InvoiceType is "02GTTT" or "2";

        decimal totalValInvoice = 0m, totalValVat = 0m, totalFees = 0m, totalDiscount = 0m;
        decimal vKkknt = 0m, vKct = 0m, v0 = 0m, v5 = 0m, t5 = 0m, v8 = 0m, t8 = 0m, v10 = 0m, t10 = 0m;
        decimal sumRawKkknt = 0m;
        int idx = 0, stt = 0;

        foreach (var line in req.Lines)
        {
            var dtlType = string.IsNullOrWhiteSpace(line.InvoiceDtlType) ? InvoiceDtlTypes.Goods : line.InvoiceDtlType.Trim().ToUpperInvariant();
            if (!InvoiceDtlTypes.All.Contains(dtlType))
                return (false, $"{TurboBWave5Errors.InvoiceDtlInvalidType}: Loại dòng '{dtlType}' không hợp lệ.", res);

            var vatCode = string.IsNullOrWhiteSpace(line.VATRateCode)
                ? (isHdbh ? "VATNULL" : "VAT10")
                : line.VATRateCode.Trim().ToUpperInvariant();

            if (vatCode == "KCT") vatCode = "VATNULL";

            decimal vatRate;
            string vatDesc;
            if (vatMap != null && vatMap.TryGetValue(vatCode, out var mapped))
            {
                vatRate = mapped.VATRate;
                vatDesc = mapped.VATDesc;
            }
            else
            {
                (vatRate, vatDesc) = vatCode switch
                {
                    "VAT10" => (10m, "10%"),
                    "VAT8" => (8m, "8%"),
                    "VAT5" => (5m, "5%"),
                    "VAT0" => (0m, "0%"),
                    "VATNULL" => (0m, "KCT"),
                    "KKKNT" => (0m, "KKKNT"),
                    _ => (-1m, "")
                };
            }

            if (vatRate < 0m)
                return (false, $"{TurboBWave5Errors.InvoiceDtlInvalidVatRate}: Mã thuế suất '{vatCode}' không hợp lệ.", res);

            if (isHdbh) vatRate = 0m;

            var gross = line.Qty * line.UnitPrice;
            var discAmt = line.ValDiscount != 0m ? line.ValDiscount : Math.Round(gross * line.DiscountRate / 100m, 2);
            var valInv = line.ValInvoice ?? Math.Round(gross - discAmt, 2);
            var valTax = (dtlType is InvoiceDtlTypes.Fees or InvoiceDtlTypes.Phi or InvoiceDtlTypes.Notes || isHdbh)
                ? 0m
                : (line.ValTax ?? Math.Round(valInv * vatRate / 100m, 2));

            int lineStt = (dtlType == InvoiceDtlTypes.Notes || dtlType == InvoiceDtlTypes.Phi) ? 0 : ++stt;

            if (vatCode == "KKKNT" && dtlType != InvoiceDtlTypes.Notes && dtlType != InvoiceDtlTypes.Phi)
                sumRawKkknt += valInv;

            if (dtlType == InvoiceDtlTypes.Notes)
            {
                valTax = 0m;
            }
            else if (dtlType == InvoiceDtlTypes.Fees || dtlType == InvoiceDtlTypes.Phi)
            {
                totalFees += valInv;
                if (dtlType == InvoiceDtlTypes.Fees) totalValInvoice += valInv;
            }
            else if (dtlType == InvoiceDtlTypes.Discount)
            {
                if (isCktm)
                {
                    totalValInvoice += valInv;
                    totalDiscount += Math.Abs(valInv);
                    totalValVat += valTax;
                    AccumulateVatBucket(vatCode, valInv, valTax, ref vKkknt, ref vKct, ref v0, ref v5, ref t5, ref v8, ref t8, ref v10, ref t10);
                }
                else
                {
                    var negV = -Math.Abs(valInv);
                    var negT = -Math.Abs(valTax);
                    totalValInvoice += negV;
                    totalDiscount += Math.Abs(valInv);
                    totalValVat += negT;
                    AccumulateVatBucket(vatCode, negV, negT, ref vKkknt, ref vKct, ref v0, ref v5, ref t5, ref v8, ref t8, ref v10, ref t10);
                }
            }
            else
            {
                totalValInvoice += valInv;
                totalValVat += valTax;
                AccumulateVatBucket(vatCode, valInv, valTax, ref vKkknt, ref vKct, ref v0, ref v5, ref t5, ref v8, ref t8, ref v10, ref t10);
            }

            res.Lines.Add(new NvatInvoiceLineResult
            {
                Idx = idx++,
                Stt = lineStt,
                InvoiceDtlType = dtlType,
                SpecCode = line.SpecCode?.Trim(),
                SpecName = (line.SpecName ?? "").Trim(),
                ProductId = line.ProductId?.Trim(),
                UnitName = line.UnitName?.Trim(),
                Qty = line.Qty,
                UnitPrice = line.UnitPrice,
                DiscountRate = line.DiscountRate,
                ValDiscount = discAmt,
                VATRateCode = vatCode,
                VATRate = vatRate,
                VATDesc = vatDesc,
                ValInvoice = valInv,
                ValTax = valTax,
                ValAfterTax = Math.Round(valInv + valTax, 2),
                InvoiceDcf1 = line.InvoiceDcf1?.Trim(),
                InvoiceDcf2 = line.InvoiceDcf2?.Trim()
            });
        }

        if (req.ValGoodsNotDeclareTaxOverride.HasValue && req.ValGoodsNotDeclareTaxOverride.Value != 0m
            && req.ValGoodsNotDeclareTaxOverride.Value != sumRawKkknt && req.ValGoodsNotDeclareTaxOverride.Value != vKkknt)
        {
            return (false, $"{TurboBWave5Errors.InvoiceDtlInvalidValKkknt}: ValGoodsNotDeclareTax ({req.ValGoodsNotDeclareTaxOverride.Value:0.##}) không khớp tổng KKKNT ({vKkknt:0.##}).", res);
        }

        res.TotalValInvoice = Math.Round(totalValInvoice, 2);
        res.TotalValVAT = isHdbh ? 0m : Math.Round(totalValVat, 2);
        res.TotalValFees = Math.Round(totalFees, 2);
        res.TotalValDiscount = Math.Round(totalDiscount, 2);
        res.ValGoodsNotDeclareTax = Math.Round(vKkknt, 2);
        res.ValGoodsNotTaxable = Math.Round(vKct, 2);
        res.ValGoodsNotChargeTax = Math.Round(v0, 2);
        res.ValGoodsVat5 = Math.Round(v5, 2);
        res.ValVat5 = Math.Round(t5, 2);
        res.ValGoodsVat8 = Math.Round(v8, 2);
        res.ValVat8 = Math.Round(t8, 2);
        res.ValGoodsVat10 = Math.Round(v10, 2);
        res.ValVat10 = Math.Round(t10, 2);

        if (isHdbh && req.FlagGiamTru20)
        {
            res.TotalGiamTru20 = Math.Round(res.TotalValInvoice * 0.01m * 0.20m, 0);
            res.TotalValPmt = Math.Round(res.TotalValInvoice + res.TotalValFees - res.TotalGiamTru20, 2);
        }
        else
        {
            res.TotalValPmt = Math.Round(res.TotalValInvoice + res.TotalValVAT + res.TotalValFees, 2);
        }

        res.AmountInWords = NumberToVietnameseWords(res.TotalValPmt, req.CurrencyCode ?? "VND");
        return (true, "Tính toán nhiều mức thuế suất NVAT thành công.", res);
    }

    public async Task<(bool ok, string msg, Invoice? invoice, NvatInvoiceCalcResult? calc)> SaveNvatInvoiceAsync(NvatInvoiceCalcReq req, string actor = "admin")
    {
        if (!string.IsNullOrWhiteSpace(req.EmailSend) && !EmailRegex.IsMatch(req.EmailSend.Trim()))
            return (false, $"{TurboBWave5Errors.InvoiceInvalidEmailSend}: EmailSend '{req.EmailSend}' không hợp lệ.", null, null);

        var mst = string.IsNullOrWhiteSpace(req.SellerMst) ? "0101243150" : req.SellerMst.Trim();
        var nnt = await db.Nnts.FirstOrDefaultAsync(x => x.Mst == mst)
                  ?? await db.Nnts.OrderBy(x => x.Id).FirstOrDefaultAsync();
        if (nnt == null)
            return (false, "Không tìm thấy người nộp thuế (NNT) để lập hóa đơn.", null, null);

        var rates = await db.MstVatRates.AsNoTracking().Where(x => x.FlagActive == "1").ToListAsync();
        var vatMap = rates.ToDictionary(x => x.VATRateCode.ToUpperInvariant(), x => x, StringComparer.OrdinalIgnoreCase);

        var (calcOk, calcMsg, calc) = CalculateNvatInvoice(req, vatMap);
        if (!calcOk) return (false, calcMsg, null, calc);

        var invCode = string.IsNullOrWhiteSpace(req.InvoiceCode)
            ? $"NVAT{DateTime.UtcNow:yyyyMMddHHmmss}{Random.Shared.Next(10, 99)}"
            : req.InvoiceCode.Trim();

        if (await db.Invoices.AnyAsync(x => x.InvoiceCode == invCode))
            return (false, $"ErridNTVAN.Invoice_Invoice_CheckDB_InvoiceExist: Mã tra cứu '{invCode}' đã tồn tại.", null, calc);

        var no = (await db.Invoices.CountAsync(i => i.NntId == nnt.Id) + 1).ToString("D8");
        var vatMode = string.Equals(req.VATMode, "1VAT", StringComparison.OrdinalIgnoreCase) ? "MAU1VAT" : "MAUNVAT";

        var inv = new Invoice
        {
            NntId = nnt.Id,
            InvoiceCode = invCode,
            InvoiceType = string.IsNullOrWhiteSpace(req.InvoiceType) ? "01GTKT" : req.InvoiceType.Trim(),
            TInvoiceCode = string.IsNullOrWhiteSpace(req.TInvoiceCode) ? (vatMode == "MAU1VAT" ? "MAU_01GTKT_001" : "MAU_NVAT_001") : req.TInvoiceCode.Trim(),
            InvoiceTGroupCode = vatMode,
            FormNo = string.IsNullOrWhiteSpace(req.FormNo) ? "1" : req.FormNo.Trim(),
            Symbol = string.IsNullOrWhiteSpace(req.Symbol) ? "1C26TAA" : req.Symbol.Trim(),
            No = no,
            BuyerName = string.IsNullOrWhiteSpace(req.BuyerName) ? "Khách hàng lẻ" : req.BuyerName.Trim(),
            BuyerMst = string.IsNullOrWhiteSpace(req.BuyerMst) ? null : req.BuyerMst.Trim(),
            BuyerAddress = string.IsNullOrWhiteSpace(req.BuyerAddress) ? null : req.BuyerAddress.Trim(),
            EmailSend = string.IsNullOrWhiteSpace(req.EmailSend) ? null : req.EmailSend.Trim(),
            PaymentMethodCode = string.IsNullOrWhiteSpace(req.PaymentMethodCode) ? "TMCK" : req.PaymentMethodCode.Trim(),
            CurrencyCode = string.IsNullOrWhiteSpace(req.CurrencyCode) ? "VND" : req.CurrencyCode.Trim().ToUpperInvariant(),
            CurrencyRate = string.Equals(req.CurrencyCode, "VND", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(req.CurrencyCode) ? 1m : (req.CurrencyRate > 0 ? req.CurrencyRate : 1m),
            FlagCktm = req.FlagCKTM == "1" ? "1" : "0",
            FlagGiamTru20 = req.FlagGiamTru20,
            TotalGiamTru20 = calc.TotalGiamTru20,
            DeclareNo = string.IsNullOrWhiteSpace(req.DeclareNo) ? null : req.DeclareNo.Trim(),
            DeclareDate = string.IsNullOrWhiteSpace(req.DeclareDate) ? null : req.DeclareDate.Trim(),
            Amount = calc.TotalValInvoice,
            VatRate = vatMode == "MAU1VAT" && calc.Lines.Count > 0 ? calc.Lines[0].VATRate : 0m,
            TotalValFees = calc.TotalValFees,
            TotalValDiscount = calc.TotalValDiscount,
            TotalValVatOverride = calc.TotalValVAT,
            TotalValPmt = calc.TotalValPmt,
            ValGoodsNotDeclareTax = calc.ValGoodsNotDeclareTax,
            ValGoodsNotTaxable = calc.ValGoodsNotTaxable,
            ValGoodsNotChargeTax = calc.ValGoodsNotChargeTax,
            ValGoodsVat5 = calc.ValGoodsVat5,
            ValVat5 = calc.ValVat5,
            ValGoodsVat8 = calc.ValGoodsVat8,
            ValVat8 = calc.ValVat8,
            ValGoodsVat10 = calc.ValGoodsVat10,
            ValVat10 = calc.ValVat10,
            AmountInWords = calc.AmountInWords,
            IssuedDate = DateTime.Today,
            Status = InvoiceStatus.Draft,
            CreateBy = actor,
            LogLuDTimeUtc = DateTime.UtcNow,
            LogLuBy = actor,
            Details = calc.Lines.Select(l => new InvoiceDtl
            {
                Idx = l.Idx + 1,
                Stt = l.Stt,
                InvoiceDtlType = l.InvoiceDtlType,
                SpecCode = l.SpecCode,
                SpecName = l.SpecName,
                ProductId = l.ProductId,
                UnitName = l.UnitName,
                Qty = l.Qty,
                UnitPrice = l.UnitPrice,
                DiscountRate = l.DiscountRate,
                ValDiscount = l.ValDiscount,
                ValInvoice = l.ValInvoice,
                VatRateCode = l.VATRateCode,
                VatRate = l.VATRate,
                VatDesc = l.VATDesc,
                ValTax = l.ValTax,
                ValAfterTax = l.ValAfterTax,
                InvoiceDcf1 = l.InvoiceDcf1,
                InvoiceDcf2 = l.InvoiceDcf2
            }).ToList()
        };

        db.Invoices.Add(inv);
        await db.SaveChangesAsync();
        return (true, $"Đã lưu hóa đơn {vatMode} '{inv.InvoiceCode}' (Tổng thanh toán: {inv.TotalValPmt:N0} VNĐ).", inv, calc);
    }

    public async Task<List<Invoice>> GetNvatInvoicesAsync(string? q = null, string? vatMode = null)
    {
        var query = db.Invoices.AsNoTracking().Include(x => x.Details).Include(x => x.Nnt).AsQueryable();
        if (!string.IsNullOrWhiteSpace(vatMode))
        {
            var g = string.Equals(vatMode, "1VAT", StringComparison.OrdinalIgnoreCase) ? "MAU1VAT" : "MAUNVAT";
            query = query.Where(x => x.InvoiceTGroupCode == g);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{q.Trim()}%";
            query = query.Where(x =>
                (x.InvoiceCode != null && EF.Functions.Like(x.InvoiceCode, pat)) ||
                EF.Functions.Like(x.BuyerName, pat) ||
                EF.Functions.Like(x.No, pat));
        }
        return await query.OrderByDescending(x => x.Id).Take(30).AsNoTracking().ToListAsync();
    }

    public Task<Invoice?> GetNvatInvoiceAsync(string invoiceCode)
    {
        var c = (invoiceCode ?? "").Trim();
        return db.Invoices.Include(x => x.Details).Include(x => x.Nnt).FirstOrDefaultAsync(x => x.InvoiceCode == c);
    }

    private static void AccumulateVatBucket(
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

    private static string NumberToVietnameseWords(decimal amount, string currencyCode)
    {
        var n = (long)Math.Round(Math.Abs(amount), 0, MidpointRounding.AwayFromZero);
        var suffix = currencyCode.Equals("USD", StringComparison.OrdinalIgnoreCase) ? " đô la Mỹ" : " đồng";
        if (n == 0) return "Không" + suffix;

        string[] units = { "", "một", "hai", "ba", "bốn", "năm", "sáu", "bảy", "tám", "chín" };
        string[] scales = { "", " nghìn", " triệu", " tỷ", " nghìn tỷ" };
        var parts = new List<string>();
        int i = 0;
        while (n > 0 && i < scales.Length)
        {
            var chunk = (int)(n % 1000);
            if (chunk > 0)
            {
                bool full = n / 1000 > 0;
                int h = chunk / 100, t = (chunk % 100) / 10, u = chunk % 10;
                var s = "";
                if (h > 0 || full) s += (h > 0 ? units[h] : "không") + " trăm";
                if (t > 1)
                {
                    s += (s.Length > 0 ? " " : "") + units[t] + " mươi";
                    if (u == 1) s += " mốt";
                    else if (u == 5) s += " lăm";
                    else if (u > 0) s += " " + units[u];
                }
                else if (t == 1)
                {
                    s += (s.Length > 0 ? " " : "") + "mười";
                    if (u == 5) s += " lăm";
                    else if (u > 0) s += " " + units[u];
                }
                else if (u > 0)
                {
                    s += s.Length > 0 ? " linh " + units[u] : units[u];
                }
                parts.Insert(0, s.Trim() + scales[i]);
            }
            n /= 1000;
            i++;
        }
        var text = string.Join(" ", parts).Trim();
        if (amount < 0) text = "âm " + text;
        return char.ToUpperInvariant(text[0]) + text[1..] + suffix;
    }
}
