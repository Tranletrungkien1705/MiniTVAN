using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Models;

namespace MiniTVAN.Services;

public interface ITurboBWave4Service
{
    // 1. Account/Login
    Task<(bool ok, string msg, SysUserAccount? user, AccountSessionLog? log)> LoginAsync(AccountLoginReq req, string? ip = null, string? ua = null);
    Task<List<AccountSessionLog>> GetLoginLogsAsync(string? userCode = null);

    // 2. Account/Forget
    Task<(bool ok, string msg, AccountPasswordReset? reset)> RequestForgetPasswordAsync(AccountForgetReq req);
    Task<List<AccountPasswordReset>> GetPasswordResetsAsync(string? email = null);

    // 3. Account/Reset
    Task<(bool ok, string msg, SysUserAccount? user)> ResetPasswordAsync(AccountResetReq req, string actor = "reset");

    // 4. Home/About
    Task<HomeAboutViewModel> GetHomeAboutAsync(string? mst = null);

    // 5. Home/Contact
    Task<(List<SupportContactTicket> items, int total)> SearchContactTicketsAsync(string? q = null, string? status = null, int page = 1, int pageSize = 20);
    Task<SupportContactTicket?> GetContactTicketAsync(string ticketCode);
    Task<(bool ok, string msg, SupportContactTicket? item)> CreateContactTicketAsync(SupportContactReq req, string actor = "web");
    Task<(bool ok, string msg, SupportContactTicket? item)> UpdateContactTicketAsync(string ticketCode, SupportContactPatch patch, string actor = "admin");
    Task<(bool ok, string msg)> DeleteContactTicketAsync(string ticketCode);

    // 6. Home/License
    Task<HomeLicenseViewModel> GetHomeLicenseAsync(string? mst = null, string? fromdate = null, string? todate = null, int page = 1, int pageSize = 10);
    Task<(bool ok, string msg, InvoiceLicense? license, InvoiceLicenseCreHist? hist)> BuyLicenseAsync(BuyLicenseReq req, string actor = "admin");

    // 7. InvoiceTempGroup/Import
    Task<(List<InvoiceTempGroup> items, int total)> SearchTempGroupsAsync(string? mst = null, string? vatType = null, string? q = null, int page = 1, int pageSize = 20);
    Task<InvoiceTempGroup?> GetTempGroupAsync(string code);
    Task<List<InvoiceTempGroupField>> GetTempGroupFieldsAsync(string code);
    Task<List<InvoiceCustomField>> GetCustomFieldsAsync();
    Task<List<InvoiceDtlCustomField>> GetDtlCustomFieldsAsync();
    Task<(bool ok, string msg, InvoiceTempGroup? item)> CreateTempGroupImportAsync(InvoiceTempGroupReq req, string actor = "admin");
    Task<(bool ok, string msg, InvoiceTempGroup? item)> UpdateTempGroupAsync(string code, InvoiceTempGroupPatch patch, string actor = "admin");
    Task<(bool ok, string msg)> DeleteTempGroupAsync(string code);
    (bool ok, string msg, InvoiceTempGroupReq parsed) ParseTempGroupJson(string jsonText, string defaultMst);

    // 8 & 9. Hist_RegisterServices (Scripts_ESign & Scripts_ESign_Server)
    Task<(List<HistRegisterService> items, int total)> SearchHistRegisterServicesAsync(string? mst = null, string? tThai = null, string? q = null, int page = 1, int pageSize = 20);
    Task<HistRegisterService?> GetHistRegisterServiceAsync(string histId);
    string BuildTd100XmlBase64(HistRegisterServiceReq req);
    Task<(bool ok, string msg, HistRegisterService? item)> CreateHistRegisterServiceAsync(HistRegisterServiceReq req, bool serverMode, string actor = "admin");
    Task<(bool ok, string msg, HistRegisterService? item)> UpdateHistRegisterServiceAsync(string histId, HistRegisterServicePatch patch, string actor = "admin");
    Task<(bool ok, string msg)> DeleteHistRegisterServiceAsync(string histId);

    // 10. Invoice_Invoice/Scripts_Invoice_ESign
    Task<List<Invoice>> GetInvoicesForESignAsync(string? q = null, int? status = null);
    Task<(bool ok, string msg, string xmlBase64, Invoice? item)> PrepareInvoiceXmlBase64Async(string invoiceCode);
    Task<(bool ok, string msg, Invoice? item)> SignInvoiceESignAsync(InvoiceESignReq req, bool serverMode, string actor = "admin");

    // 11. Mst_GuiTongHop/Scripts_TD400_ESign
    Task<(List<MstGuiTongHop> items, int total)> SearchMstGuiTongHopAsync(string? lkdLieu = null, string? kdLieu = null, string? mst = null, int page = 1, int pageSize = 20);
    Task<MstGuiTongHop?> GetMstGuiTongHopAsync(string sbthdLieu);
    Task<(bool ok, string msg, string xmlBase64, string maTDiep)> BuildTd400XmlBase64Async(Td400ESignReq req);
    Task<(bool ok, string msg, MstGuiTongHop? item)> SaveMstGuiTongHopESignAsync(Td400ESignReq req, bool serverMode, string actor = "admin");
    Task<(bool ok, string msg, MstGuiTongHop? item)> UpdateMstGuiTongHopAsync(string sbthdLieu, MstGuiTongHopPatch patch, string actor = "admin");
    Task<(bool ok, string msg)> DeleteMstGuiTongHopAsync(string sbthdLieu);

    // 12. Invoice_TempInvoice/Scripts_TemInvoice_ESign
    Task<List<TempInvoice>> GetTempInvoicesForESignAsync(string? status = null, string? q = null);
    Task<(bool ok, string msg, TempInvoice? item)> IssuedTempInvoiceESignAsync(TempInvoiceIssuedESignReq req, string actor = "admin");
}

public class TurboBWave4Service(AppDbContext db) : ITurboBWave4Service
{
    private static readonly HashSet<string> ValidVatTypes = new(StringComparer.OrdinalIgnoreCase) { "1VAT", "nVAT" };
    private static readonly HashSet<string> ValidSpecPrdTypes = new(StringComparer.OrdinalIgnoreCase) { "SPEC", "PRODUCT_ID" };
    private static readonly HashSet<string> ValidLkdLieu = new(StringComparer.OrdinalIgnoreCase) { "N", "T", "Q" };
    private static readonly HashSet<string> ValidHtdk = new(StringComparer.OrdinalIgnoreCase) { "1", "2" };
    private static readonly HashSet<string> ValidHthuc = new(StringComparer.OrdinalIgnoreCase) { "1", "2" };
    private static readonly HashSet<string> ValidPtghdon = new(StringComparer.OrdinalIgnoreCase) { "1", "2" };

    private static string NowStr() => DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
    private static string NormFlag(string? v, string fallback = "1")
    {
        if (string.IsNullOrWhiteSpace(v)) return fallback;
        var s = v.Trim().ToLowerInvariant();
        if (s is "1" or "true" or "on" or "yes") return "1";
        if (s is "0" or "false" or "off" or "no") return "0";
        return fallback;
    }

    // ===== 1. Account/Login =====
    public async Task<(bool ok, string msg, SysUserAccount? user, AccountSessionLog? log)> LoginAsync(AccountLoginReq req, string? ip = null, string? ua = null)
    {
        var uc = (req.UserCodeLogin ?? "").Trim();
        var pwd = req.PasswordLogin ?? "";

        if (string.IsNullOrWhiteSpace(uc))
        {
            return (false, $"{TurboBWave4Errors.SysUserNotFound}: Tên truy cập không được trống.", null, null);
        }
        if (string.IsNullOrWhiteSpace(pwd) || pwd.Trim().Length < 6)
        {
            var failLog = new AccountSessionLog
            {
                UserCode = uc,
                RememberMe = req.RememberMe,
                RedirectUrl = req.RedirectUrl,
                IpAddress = ip,
                UserAgent = ua,
                Status = "FAILED",
                Message = $"{TurboBWave4Errors.SysUserInvalidPassword}: Mật khẩu không được trống và phải >= 6 ký tự."
            };
            db.AccountSessionLogs.Add(failLog);
            await db.SaveChangesAsync();
            return (false, failLog.Message!, null, failLog);
        }

        var user = await db.SysUserAccounts.FirstOrDefaultAsync(u => u.UserCode == uc);
        if (user == null || user.FlagActive != "1")
        {
            var failLog = new AccountSessionLog
            {
                UserCode = uc,
                RememberMe = req.RememberMe,
                RedirectUrl = req.RedirectUrl,
                IpAddress = ip,
                UserAgent = ua,
                Status = "FAILED",
                Message = $"{TurboBWave4Errors.SysUserNotFound}: Không tìm thấy tài khoản hoạt động '{uc}'."
            };
            db.AccountSessionLogs.Add(failLog);
            await db.SaveChangesAsync();
            return (false, failLog.Message!, null, failLog);
        }

        if (user.FlagBG == "1")
        {
            var failLog = new AccountSessionLog
            {
                UserCode = uc,
                MST = user.MST,
                NetworkID = user.NetworkID,
                RememberMe = req.RememberMe,
                RedirectUrl = req.RedirectUrl,
                IpAddress = ip,
                UserAgent = ua,
                Status = "FAILED",
                Message = $"{TurboBWave4Errors.SysUserInvalidFlagBG}: Tài khoản '{uc}' đang bị khóa/tạm ngưng."
            };
            db.AccountSessionLogs.Add(failLog);
            await db.SaveChangesAsync();
            return (false, failLog.Message!, null, failLog);
        }

        if (!TurboBService.VerifyPassword(pwd.Trim(), user.UserPasswordHash))
        {
            var failLog = new AccountSessionLog
            {
                UserCode = uc,
                MST = user.MST,
                NetworkID = user.NetworkID,
                RememberMe = req.RememberMe,
                RedirectUrl = req.RedirectUrl,
                IpAddress = ip,
                UserAgent = ua,
                Status = "FAILED",
                Message = $"{TurboBWave4Errors.SysUserInvalidPassword}: Mật khẩu không đúng."
            };
            db.AccountSessionLogs.Add(failLog);
            await db.SaveChangesAsync();
            return (false, failLog.Message!, null, failLog);
        }

        var okLog = new AccountSessionLog
        {
            UserCode = user.UserCode,
            MST = user.MST,
            NetworkID = user.NetworkID,
            RememberMe = req.RememberMe,
            RedirectUrl = string.IsNullOrWhiteSpace(req.RedirectUrl) ? "/Home/About" : req.RedirectUrl.Trim(),
            IpAddress = ip,
            UserAgent = ua,
            Status = "SUCCESS",
            Message = "Đăng nhập thành công."
        };
        db.AccountSessionLogs.Add(okLog);
        await db.SaveChangesAsync();
        return (true, "Đăng nhập thành công.", user, okLog);
    }

    public Task<List<AccountSessionLog>> GetLoginLogsAsync(string? userCode = null)
    {
        var q = db.AccountSessionLogs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(userCode))
        {
            var uc = userCode.Trim();
            q = q.Where(x => x.UserCode == uc);
        }
        return q.OrderByDescending(x => x.Id).Take(30).AsNoTracking().ToListAsync();
    }

    // ===== 2. Account/Forget =====
    public async Task<(bool ok, string msg, AccountPasswordReset? reset)> RequestForgetPasswordAsync(AccountForgetReq req)
    {
        var email = (req.Email ?? "").Trim();
        if (string.IsNullOrWhiteSpace(email))
            return (false, $"{TurboBWave4Errors.SysUserNotFound}: Email không được trống.", null);

        var user = await db.SysUserAccounts.FirstOrDefaultAsync(u =>
            u.FlagActive == "1" && (u.EMail == email || u.UserCode == email));
        if (user == null)
            return (false, $"{TurboBWave4Errors.SysUserNotFound}: Không tìm thấy tài khoản với email '{email}'.", null);

        var mst = (req.MST ?? "").Trim();
        if (!string.IsNullOrWhiteSpace(mst) && !string.IsNullOrWhiteSpace(user.MST) && user.MST != mst)
            return (false, $"{TurboBWave4Errors.SysUserNotFound}: Mã số thuế '{mst}' không khớp tài khoản.", null);

        var code = $"RST-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
        var reset = new AccountPasswordReset
        {
            ResetCode = code,
            UserCode = user.UserCode,
            Email = string.IsNullOrWhiteSpace(user.EMail) ? email : user.EMail!,
            MST = string.IsNullOrWhiteSpace(mst) ? user.MST : mst,
            RedirectUrl = req.RedirectUrl,
            IpAddress = req.IpAddress,
            MyHost = req.MyHost,
            Status = "PENDING",
            ExpiresAt = DateTime.UtcNow.AddHours(24),
            LogLUDTimeUTC = NowStr(),
            LogLUBy = user.UserCode
        };
        db.AccountPasswordResets.Add(reset);
        await db.SaveChangesAsync();
        return (true, "Đã ghi nhận yêu cầu khôi phục mật khẩu. Vui lòng liên hệ quản trị viên để nhận mã xác nhận.", reset);
    }

    public Task<List<AccountPasswordReset>> GetPasswordResetsAsync(string? email = null)
    {
        var q = db.AccountPasswordResets.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(email))
        {
            var e = email.Trim();
            q = q.Where(x => x.Email == e || x.UserCode == e);
        }
        return q.OrderByDescending(x => x.Id).Take(20).AsNoTracking().ToListAsync();
    }

    // ===== 3. Account/Reset =====
    public async Task<(bool ok, string msg, SysUserAccount? user)> ResetPasswordAsync(AccountResetReq req, string actor = "reset")
    {
        var email = (req.Email ?? "").Trim();
        if (string.IsNullOrWhiteSpace(email))
            return (false, $"{TurboBWave4Errors.SysUserNotFound}: Email không được trống.", null);

        var pwdNew = req.PasswordNew ?? "";
        var pwdConfirm = req.PasswordConfirm ?? "";
        if (string.IsNullOrWhiteSpace(pwdNew) || pwdNew.Trim().Length < 6)
            return (false, $"{TurboBWave4Errors.SysUserInvalidPasswordNew}: Mật khẩu mới không được trống và phải từ 6 ký tự trở lên.", null);

        if (!string.Equals(pwdNew.Trim(), pwdConfirm.Trim(), StringComparison.Ordinal))
            return (false, $"{TurboBWave4Errors.SysUserInvalidPasswordNew}: Xác nhận mật khẩu không khớp.", null);

        var user = await db.SysUserAccounts.FirstOrDefaultAsync(u =>
            u.FlagActive == "1" && (u.EMail == email || u.UserCode == email));
        if (user == null)
            return (false, $"{TurboBWave4Errors.SysUserNotFound}: Không tìm thấy tài khoản '{email}'.", null);

        if (string.IsNullOrWhiteSpace(req.ResetCode))
            return (false, $"{TurboBWave4Errors.SysUserInvalidPasswordNew}: Mã xác nhận đặt lại mật khẩu (ResetCode) không được trống.", null);

        var rc = req.ResetCode.Trim();
        var resetRow = await db.AccountPasswordResets.FirstOrDefaultAsync(r => r.ResetCode == rc);
        if (resetRow == null || (resetRow.Email != (user.EMail ?? email) && resetRow.UserCode != user.UserCode))
            return (false, $"{TurboBWave4Errors.SysUserInvalidPasswordNew}: Mã xác nhận đặt lại mật khẩu '{rc}' không hợp lệ.", null);
        if (resetRow.Status != "PENDING" || resetRow.ExpiresAt < DateTime.UtcNow)
            return (false, $"{TurboBWave4Errors.SysUserInvalidPasswordNew}: Mã xác nhận '{rc}' đã được sử dụng hoặc hết hạn.", null);

        resetRow.Status = "USED";
        resetRow.UsedAt = DateTime.UtcNow;
        resetRow.IpAddress = req.IpAddress ?? resetRow.IpAddress;
        resetRow.MyHost = req.MyHost ?? resetRow.MyHost;
        resetRow.LogLUDTimeUTC = NowStr();
        resetRow.LogLUBy = actor;

        user.UserPasswordHash = TurboBService.HashPassword(pwdNew.Trim());
        user.LogLUDTimeUTC = NowStr();
        user.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, $"Đặt lại mật khẩu thành công cho '{user.UserCode}'.", user);
    }

    // ===== 4. Home/About =====
    public async Task<HomeAboutViewModel> GetHomeAboutAsync(string? mst = null)
    {
        var targetMst = string.IsNullOrWhiteSpace(mst)
            ? (await db.InvoiceLicenses.AsNoTracking().OrderBy(x => x.Id).Select(x => x.Mst).FirstOrDefaultAsync() ?? "0101243150")
            : mst.Trim();

        var lic = await db.InvoiceLicenses.AsNoTracking().FirstOrDefaultAsync(x => x.Mst == targetMst)
                  ?? new InvoiceLicense { Mst = targetMst, NetworkId = "NET01", FlagActive = "1" };

        var reports = await db.RptInvoiceForDashboards.AsNoTracking()
            .Where(x => x.MST == targetMst)
            .OrderBy(x => x.Id)
            .ToListAsync();

        var vm = new HomeAboutViewModel
        {
            MST = targetMst,
            Datetime = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
            License = lic,
            Reports = reports,
            TotalQty = lic.TotalQty,
            TotalQtyIssued = lic.TotalQtyIssued,
            TotalQtyUsed = lic.TotalQtyUsed,
            TotalQtyRemain = Math.Max(0, lic.TotalQty - lic.TotalQtyUsed)
        };

        foreach (var item in reports)
        {
            switch (item.ReportType)
            {
                case "InvoiceInvoiceDate":
                    vm.DoanhThuNgay = item.TotalAmontAfterVAT.ToString("N0");
                    vm.HoaDonTrongNgay = item.TotalQtyInvoice.ToString("N0");
                    break;
                case "InvoiceInvoiceMonth":
                    vm.DoanhThuThang = item.TotalAmontAfterVAT.ToString("N0");
                    vm.HoaDonTrongThang = item.TotalQtyInvoice.ToString("N0");
                    break;
                case "InvoiceInvoiceQuarter":
                    vm.DoanhThuQuy = item.TotalAmontAfterVAT.ToString("N0");
                    vm.HoaDonTrongQuy = item.TotalQtyInvoice.ToString("N0");
                    break;
                case "InvoiceInvoiceYear":
                    vm.DoanhThuNam = item.TotalAmontAfterVAT.ToString("N0");
                    vm.HoaDonTrongNam = item.TotalQtyInvoice.ToString("N0");
                    break;
                case "InvoiceCreateDate":
                    vm.HoaDonTaoTrongNgay = item.TotalQtyInvoice.ToString("N0");
                    break;
                case "InvoicePending":
                    vm.HoaDonChoKy = item.TotalQtyInvoice.ToString("N0");
                    break;
            }
        }
        return vm;
    }

    // ===== 5. Home/Contact =====
    public async Task<(List<SupportContactTicket> items, int total)> SearchContactTicketsAsync(
        string? q = null, string? status = null, int page = 1, int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 5, 100);
        var query = db.SupportContactTickets.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
        {
            var st = status.Trim().ToUpperInvariant();
            query = query.Where(x => x.Status == st);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{q.Trim()}%";
            query = query.Where(x =>
                EF.Functions.Like(x.TicketCode, pat) ||
                EF.Functions.Like(x.FullName, pat) ||
                EF.Functions.Like(x.Email, pat) ||
                EF.Functions.Like(x.Subject, pat));
        }

        var total = await query.CountAsync();
        var items = await query.OrderByDescending(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        return (items, total);
    }

    public Task<SupportContactTicket?> GetContactTicketAsync(string ticketCode)
    {
        var code = (ticketCode ?? "").Trim();
        return db.SupportContactTickets.FirstOrDefaultAsync(x => x.TicketCode == code);
    }

    public async Task<(bool ok, string msg, SupportContactTicket? item)> CreateContactTicketAsync(SupportContactReq req, string actor = "web")
    {
        var fullName = (req.FullName ?? "").Trim();
        var email = (req.Email ?? "").Trim();
        var subject = (req.Subject ?? "").Trim();
        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(subject))
            return (false, "Họ tên, Email và Tiêu đề không được trống.", null);

        var code = $"SUP-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";
        var item = new SupportContactTicket
        {
            TicketCode = code,
            FullName = fullName,
            Email = email,
            PhoneNo = req.PhoneNo?.Trim(),
            MST = req.MST?.Trim(),
            Subject = subject,
            Message = req.Message?.Trim(),
            Status = "OPEN",
            LogLUDTimeUTC = NowStr(),
            LogLUBy = actor
        };
        db.SupportContactTickets.Add(item);
        await db.SaveChangesAsync();
        return (true, $"Đã tiếp nhận yêu cầu hỗ trợ '{code}'.", item);
    }

    public async Task<(bool ok, string msg, SupportContactTicket? item)> UpdateContactTicketAsync(string ticketCode, SupportContactPatch p, string actor = "admin")
    {
        var code = (ticketCode ?? "").Trim();
        var item = await db.SupportContactTickets.FirstOrDefaultAsync(x => x.TicketCode == code);
        if (item == null) return (false, $"Không tìm thấy phiếu liên hệ '{code}'.", null);

        if (p.FullName != null) item.FullName = p.FullName.Trim();
        if (p.PhoneNo != null) item.PhoneNo = p.PhoneNo.Trim();
        if (p.Subject != null) item.Subject = p.Subject.Trim();
        if (p.Message != null) item.Message = p.Message.Trim();
        if (p.Status != null) item.Status = p.Status.Trim().ToUpperInvariant();
        item.LogLUDTimeUTC = NowStr();
        item.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật phiếu liên hệ '{code}'.", item);
    }

    public async Task<(bool ok, string msg)> DeleteContactTicketAsync(string ticketCode)
    {
        var code = (ticketCode ?? "").Trim();
        var item = await db.SupportContactTickets.FirstOrDefaultAsync(x => x.TicketCode == code);
        if (item == null) return (false, $"Không tìm thấy phiếu liên hệ '{code}'.");
        db.SupportContactTickets.Remove(item);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa phiếu liên hệ '{code}'.");
    }

    // ===== 6. Home/License =====
    public async Task<HomeLicenseViewModel> GetHomeLicenseAsync(
        string? mst = null, string? fromdate = null, string? todate = null, int page = 1, int pageSize = 10)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 5, 100);
        var targetMst = string.IsNullOrWhiteSpace(mst)
            ? (await db.InvoiceLicenses.AsNoTracking().OrderBy(x => x.Id).Select(x => x.Mst).FirstOrDefaultAsync() ?? "0101243150")
            : mst.Trim();

        var lic = await db.InvoiceLicenses.AsNoTracking().FirstOrDefaultAsync(x => x.Mst == targetMst)
                  ?? new InvoiceLicense { Mst = targetMst, NetworkId = "NET01", FlagActive = "1" };

        var q = db.TempInvoices.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(mst))
            q = q.Where(t => t.Mst == targetMst);

        if (DateTime.TryParse(fromdate, out var df))
            q = q.Where(t => t.CreatedAt >= df.Date);
        if (DateTime.TryParse(todate, out var dt))
            q = q.Where(t => t.CreatedAt <= dt.Date.AddDays(1));

        var total = await q.CountAsync();
        var temps = await q.OrderByDescending(t => t.Id).Skip((page - 1) * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        var hist = await db.InvoiceLicenseCreHists.AsNoTracking()
            .Where(h => h.MST == targetMst)
            .OrderByDescending(h => h.Id)
            .Take(20)
            .ToListAsync();

        return new HomeLicenseViewModel
        {
            MST = targetMst,
            License = lic,
            TempInvoices = temps,
            History = hist,
            Total = total,
            Page = page,
            PageSize = pageSize,
            TotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize))
        };
    }

    public async Task<(bool ok, string msg, InvoiceLicense? license, InvoiceLicenseCreHist? hist)> BuyLicenseAsync(BuyLicenseReq req, string actor = "admin")
    {
        var mst = (req.MST ?? "").Trim();
        if (string.IsNullOrWhiteSpace(mst))
            return (false, $"{TurboBWave4Errors.InvoiceLicenseNotFound}: MST không được trống.", null, null);

        var addedQty = (req.DirectQty ?? 0) > 0
            ? req.DirectQty!.Value
            : (req.Q200Qty * 200) + (req.Q500Qty * 500) + (req.Q1000Qty * 1000);

        var totalAmt = (req.InitQty * 1_000_000m) + (req.Q200Qty * 200_000m) + (req.Q500Qty * 425_000m) + (req.Q1000Qty * 650_000m);
        if (addedQty <= 0 && req.InitQty <= 0)
            return (false, $"{TurboBWave4Errors.InvoiceLicenseInvalidQty}: Số lượng license mua thêm phải > 0.", null, null);

        var lic = await db.InvoiceLicenses.FirstOrDefaultAsync(x => x.Mst == mst);
        if (lic == null)
        {
            lic = new InvoiceLicense
            {
                Mst = mst,
                NetworkId = "NET01",
                TotalQty = addedQty,
                Qty = addedQty,
                QtyRemain = addedQty,
                FlagActive = "1",
                LogLUDTimeUTC = NowStr(),
                LogLUBy = actor
            };
            db.InvoiceLicenses.Add(lic);
        }
        else
        {
            lic.TotalQty += addedQty;
            lic.Qty = addedQty;
            lic.QtyRemain = Math.Max(0, lic.TotalQty - lic.TotalQtyUsed - lic.TotalQtyCancel);
            lic.FlagActive = "1";
            lic.LogLUDTimeUTC = NowStr();
            lic.LogLUBy = actor;
        }

        var pkgSummary = req.DirectQty > 0 ? $"CUSTOM-{addedQty}"
            : string.Join("+", new[]
            {
                req.InitQty > 0 ? $"INITx{req.InitQty}" : null,
                req.Q200Qty > 0 ? $"Q200x{req.Q200Qty}" : null,
                req.Q500Qty > 0 ? $"Q500x{req.Q500Qty}" : null,
                req.Q1000Qty > 0 ? $"Q1000x{req.Q1000Qty}" : null
            }.Where(s => s != null));

        var hist = new InvoiceLicenseCreHist
        {
            MST = mst,
            PackageCode = string.IsNullOrWhiteSpace(pkgSummary) ? "LICENSE" : pkgSummary,
            PackageName = $"Mua License ({addedQty:N0} hóa đơn)",
            Qty = addedQty,
            UnitPrice = addedQty > 0 ? Math.Round(totalAmt / addedQty, 2) : totalAmt,
            TotalAmount = totalAmt > 0 ? totalAmt : addedQty * 650m,
            PaymentMethod = string.IsNullOrWhiteSpace(req.PaymentMethod) ? "CHUYEN_KHOAN" : req.PaymentMethod.Trim(),
            Status = "ACTIVE",
            StartDate = DateTime.Today.ToString("yyyy-MM-dd"),
            EndDate = DateTime.Today.AddYears(1).ToString("yyyy-MM-dd"),
            LogLUDTimeUTC = NowStr(),
            LogLUBy = actor
        };
        db.InvoiceLicenseCreHists.Add(hist);
        await db.SaveChangesAsync();
        return (true, $"Đã mua thêm {addedQty:N0} hóa đơn license cho MST '{mst}'.", lic, hist);
    }

    // ===== 7. InvoiceTempGroup/Import =====
    public async Task<(List<InvoiceTempGroup> items, int total)> SearchTempGroupsAsync(
        string? mst = null, string? vatType = null, string? q = null, int page = 1, int pageSize = 20)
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
            var vt = vatType.Trim();
            query = query.Where(x => x.VatType == vt);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{q.Trim()}%";
            query = query.Where(x =>
                EF.Functions.Like(x.InvoiceTGroupCode, pat) ||
                EF.Functions.Like(x.InvoiceTGroupName, pat));
        }

        var total = await query.CountAsync();
        var items = await query.OrderByDescending(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        return (items, total);
    }

    public Task<InvoiceTempGroup?> GetTempGroupAsync(string code)
    {
        var c = (code ?? "").Trim();
        return db.InvoiceTempGroups.FirstOrDefaultAsync(x => x.InvoiceTGroupCode == c);
    }

    public Task<List<InvoiceTempGroupField>> GetTempGroupFieldsAsync(string code)
    {
        var c = (code ?? "").Trim();
        return db.InvoiceTempGroupFields.AsNoTracking().Where(x => x.InvoiceTGroupCode == c).OrderBy(x => x.Id).ToListAsync();
    }

    public Task<List<InvoiceCustomField>> GetCustomFieldsAsync() =>
        db.InvoiceCustomFields.AsNoTracking().Where(x => x.FlagActive == "1").OrderBy(x => x.Id).ToListAsync();

    public Task<List<InvoiceDtlCustomField>> GetDtlCustomFieldsAsync() =>
        db.InvoiceDtlCustomFields.AsNoTracking().Where(x => x.FlagActive == "1").OrderBy(x => x.Id).ToListAsync();

    public async Task<(bool ok, string msg, InvoiceTempGroup? item)> CreateTempGroupImportAsync(InvoiceTempGroupReq req, string actor = "admin")
    {
        var code = (req.InvoiceTGroupCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return (false, $"{TurboBWave4Errors.InvoiceTempGroupInvalidCode}: Mã loại mẫu không được trống.", null);

        var name = (req.InvoiceTGroupName ?? "").Trim();
        if (string.IsNullOrWhiteSpace(name))
            return (false, $"{TurboBWave4Errors.InvoiceTempGroupInvalidName}: Tên loại mẫu không được trống.", null);

        var vatType = (req.VATType ?? "").Trim();
        if (!ValidVatTypes.Contains(vatType))
            return (false, $"{TurboBWave4Errors.InvoiceTempGroupInvalidVatType}: Loại hóa đơn VAT phải là '1VAT' hoặc 'nVAT'.", null);

        var specPrd = string.IsNullOrWhiteSpace(req.SpecPrdType) ? "SPEC" : req.SpecPrdType.Trim();
        if (!ValidSpecPrdTypes.Contains(specPrd))
            return (false, $"{TurboBWave4Errors.InvoiceTempGroupInvalidSpecPrdType}: Spec_Prd_Type phải là 'SPEC' hoặc 'PRODUCT_ID'.", null);

        if (await db.InvoiceTempGroups.AnyAsync(x => x.InvoiceTGroupCode == code))
            return (false, $"{TurboBWave4Errors.InvoiceTempGroupExist}: Mã nhóm mẫu '{code}' đã tồn tại.", null);

        var item = new InvoiceTempGroup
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
        db.InvoiceTempGroups.Add(item);

        if (req.Fields != null)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var f in req.Fields)
            {
                var fn = (f.DBFieldName ?? "").Trim();
                if (string.IsNullOrWhiteSpace(fn) || !seen.Add(fn)) continue;
                db.InvoiceTempGroupFields.Add(new InvoiceTempGroupField
                {
                    InvoiceTGroupCode = code,
                    DBFieldName = fn,
                    NetworkID = "NET01",
                    TCFType = string.Equals(f.TCFType, "Detail", StringComparison.OrdinalIgnoreCase) ? "Detail" : "Master",
                    DBPhysicalType = string.IsNullOrWhiteSpace(f.DBPhysicalType) ? "nvarchar" : f.DBPhysicalType.Trim(),
                    FlagActive = "1",
                    LogLUDTimeUTC = NowStr(),
                    LogLUBy = actor
                });
            }
        }

        await db.SaveChangesAsync();
        return (true, $"Đã tạo loại mẫu hóa đơn '{code}'.", item);
    }

    public async Task<(bool ok, string msg, InvoiceTempGroup? item)> UpdateTempGroupAsync(string code, InvoiceTempGroupPatch p, string actor = "admin")
    {
        var c = (code ?? "").Trim();
        var item = await db.InvoiceTempGroups.FirstOrDefaultAsync(x => x.InvoiceTGroupCode == c);
        if (item == null)
            return (false, $"{TurboBWave4Errors.InvoiceTempGroupNotFound}: Không tìm thấy loại mẫu '{c}'.", null);

        if (p.VATType != null)
        {
            var vt = p.VATType.Trim();
            if (!ValidVatTypes.Contains(vt))
                return (false, $"{TurboBWave4Errors.InvoiceTempGroupInvalidVatType}: VATType không hợp lệ.", null);
            item.VATType = string.Equals(vt, "1VAT", StringComparison.OrdinalIgnoreCase) ? "1VAT" : "nVAT";
        }
        if (p.SpecPrdType != null)
        {
            var sp = p.SpecPrdType.Trim();
            if (!ValidSpecPrdTypes.Contains(sp))
                return (false, $"{TurboBWave4Errors.InvoiceTempGroupInvalidSpecPrdType}: Spec_Prd_Type không hợp lệ.", null);
            item.SpecPrdType = sp.ToUpperInvariant();
        }
        if (p.InvoiceTGroupName != null)
        {
            if (string.IsNullOrWhiteSpace(p.InvoiceTGroupName))
                return (false, $"{TurboBWave4Errors.InvoiceTempGroupInvalidName}: Tên loại mẫu không được trống.", null);
            item.InvoiceTGroupName = p.InvoiceTGroupName.Trim();
        }
        if (p.MST != null) item.MST = p.MST.Trim();
        if (p.InvoiceTGroupBody != null) item.InvoiceTGroupBody = p.InvoiceTGroupBody;
        if (p.FilePathThumbnail != null) item.FilePathThumbnail = p.FilePathThumbnail.Trim();
        if (p.FlagActive != null) item.FlagActive = NormFlag(p.FlagActive, item.FlagActive);
        if (p.TTType != null) item.TTType = p.TTType.Trim().ToUpperInvariant();
        item.LogLUDTimeUTC = NowStr();
        item.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật loại mẫu '{c}'.", item);
    }

    public async Task<(bool ok, string msg)> DeleteTempGroupAsync(string code)
    {
        var c = (code ?? "").Trim();
        var item = await db.InvoiceTempGroups.FirstOrDefaultAsync(x => x.InvoiceTGroupCode == c);
        if (item == null) return (false, $"{TurboBWave4Errors.InvoiceTempGroupNotFound}: Không tìm thấy loại mẫu '{c}'.");
        var fields = await db.InvoiceTempGroupFields.Where(f => f.InvoiceTGroupCode == c).ToListAsync();
        db.InvoiceTempGroupFields.RemoveRange(fields);
        db.InvoiceTempGroups.Remove(item);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa loại mẫu '{c}'.");
    }

    public (bool ok, string msg, InvoiceTempGroupReq parsed) ParseTempGroupJson(string jsonText, string defaultMst)
    {
        if (string.IsNullOrWhiteSpace(jsonText))
            return (false, "Nội dung file JSON rỗng.", new InvoiceTempGroupReq());
        try
        {
            using var doc = JsonDocument.Parse(jsonText);
            var root = doc.RootElement;
            string GetStr(string prop1, string? prop2 = null)
            {
                if (root.TryGetProperty(prop1, out var el) && el.ValueKind == JsonValueKind.String) return el.GetString() ?? "";
                if (prop2 != null && root.TryGetProperty(prop2, out var el2) && el2.ValueKind == JsonValueKind.String) return el2.GetString() ?? "";
                return "";
            }
            var title = GetStr("Title", "InvoiceTGroupName");
            var vat = GetStr("VatType", "VATType");
            var vatNorm = string.Equals(vat, "nVAT", StringComparison.OrdinalIgnoreCase) ? "nVAT" : "1VAT";
            var code = GetStr("InvoiceTGroupCode");
            if (string.IsNullOrWhiteSpace(code))
                code = $"INVOICETEMGROUP_{DateTime.UtcNow:yyMMddHHmmss}";
            var req = new InvoiceTempGroupReq
            {
                InvoiceTGroupCode = code,
                InvoiceTGroupName = string.IsNullOrWhiteSpace(title) ? "Mẫu ReportBro Import" : title,
                VATType = vatNorm,
                MST = string.IsNullOrWhiteSpace(GetStr("MST")) ? defaultMst : GetStr("MST"),
                FilePathThumbnail = GetStr("ImageUrl", "FilePathThumbnail"),
                SpecPrdType = "SPEC",
                InvoiceTGroupBody = jsonText
            };
            return (true, "Đã đọc cấu trúc JSON mẫu hóa đơn.", req);
        }
        catch (Exception ex)
        {
            return (false, $"File JSON không hợp lệ: {ex.Message}", new InvoiceTempGroupReq());
        }
    }

    // ===== 8 & 9. Hist_RegisterServices (Scripts_ESign & Scripts_ESign_Server) =====
    public async Task<(List<HistRegisterService> items, int total)> SearchHistRegisterServicesAsync(
        string? mst = null, string? tThai = null, string? q = null, int page = 1, int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 5, 100);
        var query = db.HistRegisterServices.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(mst))
        {
            var m = mst.Trim();
            query = query.Where(x => x.MST == m);
        }
        if (!string.IsNullOrWhiteSpace(tThai))
        {
            var t = tThai.Trim().ToUpperInvariant();
            query = query.Where(x => x.TThai == t);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{q.Trim()}%";
            query = query.Where(x =>
                EF.Functions.Like(x.HistID, pat) ||
                EF.Functions.Like(x.MST, pat) ||
                EF.Functions.Like(x.MTDiep ?? "", pat));
        }

        var total = await query.CountAsync();
        var items = await query.OrderByDescending(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        return (items, total);
    }

    public Task<HistRegisterService?> GetHistRegisterServiceAsync(string histId)
    {
        var id = (histId ?? "").Trim();
        return db.HistRegisterServices.FirstOrDefaultAsync(x => x.HistID == id);
    }

    public string BuildTd100XmlBase64(HistRegisterServiceReq req)
    {
        var mst = (req.MST ?? "0101243150").Trim();
        var mtdiep = $"V{mst}{DateTime.UtcNow:yyyyMMddHHmmss}";
        var xml = $"<TDiep><TTChung><PBan>2.0.0</PBan><MNGui>TVAN</MNGui><MNNhan>TCT</MNNhan><MLTDiep>100</MLTDiep><MTDiep>{mtdiep}</MTDiep></TTChung><DLieu><TKhai><DLTKhai><TTChung><MSo>01/ĐKTĐ-HĐĐT</MSo><MST>{System.Security.SecurityElement.Escape(mst)}</MST><HTDK>{System.Security.SecurityElement.Escape(req.HTDK ?? "1")}</HTDK><LHDon>{System.Security.SecurityElement.Escape(req.LHDon ?? "01GTKT")}</LHDon><HThuc>{System.Security.SecurityElement.Escape(req.HThuc ?? "1")}</HThuc><PTGHDon>{System.Security.SecurityElement.Escape(req.PTGHDon ?? "1")}</PTGHDon><NLap>{DateTime.Today:yyyy-MM-dd}</NLap></TTChung></DLTKhai></TKhai></DLieu></TDiep>";
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(xml));
    }

    public async Task<(bool ok, string msg, HistRegisterService? item)> CreateHistRegisterServiceAsync(
        HistRegisterServiceReq req, bool serverMode, string actor = "admin")
    {
        var mst = (req.MST ?? "").Trim();
        if (string.IsNullOrWhiteSpace(mst))
            return (false, $"{TurboBWave4Errors.HistRegisterNotFound}: MST không được trống.", null);

        var htdk = string.IsNullOrWhiteSpace(req.HTDK) ? "1" : req.HTDK.Trim();
        if (!ValidHtdk.Contains(htdk))
            return (false, $"{TurboBWave4Errors.HistRegisterInvalidHtdk}: HTDK phải là '1' hoặc '2'.", null);

        var lhdon = (req.LHDon ?? "01GTKT").Trim();
        if (string.IsNullOrWhiteSpace(lhdon))
            return (false, $"{TurboBWave4Errors.HistRegisterInvalidLhdon}: LHDon không được trống.", null);

        var hthuc = string.IsNullOrWhiteSpace(req.HThuc) ? "1" : req.HThuc.Trim();
        if (!ValidHthuc.Contains(hthuc))
            return (false, $"{TurboBWave4Errors.HistRegisterInvalidHthuc}: HThuc phải là '1' hoặc '2'.", null);

        var ptghdon = string.IsNullOrWhiteSpace(req.PTGHDon) ? "1" : req.PTGHDon.Trim();
        if (!ValidPtghdon.Contains(ptghdon))
            return (false, $"{TurboBWave4Errors.HistRegisterInvalidPtghdon}: PTGHDon phải là '1' hoặc '2'.", null);

        var histId = string.IsNullOrWhiteSpace(req.HistID)
            ? $"HRS-{DateTime.UtcNow:yyyyMMddHHmmssfff}"
            : req.HistID.Trim();
        if (await db.HistRegisterServices.AnyAsync(x => x.HistID == histId))
            return (false, $"{TurboBWave4Errors.HistRegisterExist}: Hồ sơ '{histId}' đã tồn tại.", null);

        var serial = req.SerialNumberCA?.Trim();
        if (serverMode)
        {
            var nnt = await db.Nnts.AsNoTracking().FirstOrDefaultAsync(n => n.Mst == mst);
            var cks = nnt != null ? await db.NntCks.AsNoTracking().FirstOrDefaultAsync(c => c.NntId == nnt.Id && c.FlagActive == "1") : null;
            if (string.IsNullOrWhiteSpace(req.CtsPath) && string.IsNullOrWhiteSpace(cks?.CtsPath) && string.IsNullOrWhiteSpace(nnt?.CaNumber))
                return (false, "Không tìm thấy chứng thư số Server HSM đang hoạt động cho NNT.", null);
            if (cks != null && DateTime.TryParse(cks.CaEffDTimeUtcEnd, out var endDt) && endDt < DateTime.UtcNow)
                return (false, "Chứng thư số hết hạn.", null);
            serial ??= cks?.CaNumber ?? nnt?.CaNumber ?? $"HSM-{mst}";
        }
        else
        {
            if (string.IsNullOrWhiteSpace(serial) && string.IsNullOrWhiteSpace(req.XmlBase64))
                return (false, "Cần SerialNumberCA từ USB Token hoặc XmlBase64 đã ký.", null);
            serial ??= $"TOKEN-{mst}";
        }

        var xmlBase64 = string.IsNullOrWhiteSpace(req.XmlBase64) ? BuildTd100XmlBase64(req) : req.XmlBase64.Trim();
        var mtdiep = $"V{mst}{DateTime.UtcNow:yyyyMMddHHmmss}";
        var now = NowStr();
        var item = new HistRegisterService
        {
            HistID = histId,
            MST = mst,
            NGui = string.IsNullOrWhiteSpace(req.NGui) ? DateTime.Today.ToString("yyyy-MM-dd") : req.NGui.Trim(),
            HTDK = htdk,
            LHDon = lhdon,
            HThuc = hthuc,
            CMa = NormFlag(req.CMa, hthuc == "1" ? "1" : "0"),
            CMTMTTien = NormFlag(req.CMTMTTien, "0"),
            KCMa = NormFlag(req.KCMa, hthuc == "2" ? "1" : "0"),
            PTGHDon = ptghdon,
            MTDiep = mtdiep,
            MLTDiep = "100",
            KQua = serverMode ? "Đã ký Server HSM và gửi CQT thành công" : "Đã ký USB Token và gửi CQT thành công",
            GChu = req.GChu?.Trim(),
            MTa = req.MTa?.Trim(),
            TThai = "SENT",
            TCTRefNo = $"TCT-100-{DateTime.UtcNow:HHmmss}",
            XmlBase64 = xmlBase64,
            SerialNumberCA = serial,
            SignMode = serverMode ? "SERVER_HSM" : "CLIENT_TOKEN",
            TCTTiepNhan = now,
            TCTMessage = "102 - Đã tiếp nhận tờ khai",
            UpdDTime = now,
            UpdBy = actor,
            LogLUDTimeUTC = now,
            LogLUBy = actor
        };
        db.HistRegisterServices.Add(item);
        await db.SaveChangesAsync();
        return (true, $"Ký gửi CQT tờ khai 01/ĐKTĐ-HĐĐT thành công ({item.SignMode}).", item);
    }

    public async Task<(bool ok, string msg, HistRegisterService? item)> UpdateHistRegisterServiceAsync(
        string histId, HistRegisterServicePatch p, string actor = "admin")
    {
        var id = (histId ?? "").Trim();
        var item = await db.HistRegisterServices.FirstOrDefaultAsync(x => x.HistID == id);
        if (item == null)
            return (false, $"{TurboBWave4Errors.HistRegisterNotFound}: Không tìm thấy hồ sơ '{id}'.", null);

        if (p.HTDK != null)
        {
            if (!ValidHtdk.Contains(p.HTDK.Trim()))
                return (false, $"{TurboBWave4Errors.HistRegisterInvalidHtdk}: HTDK không hợp lệ.", null);
            item.HTDK = p.HTDK.Trim();
        }
        if (p.LHDon != null) item.LHDon = p.LHDon.Trim();
        if (p.HThuc != null)
        {
            if (!ValidHthuc.Contains(p.HThuc.Trim()))
                return (false, $"{TurboBWave4Errors.HistRegisterInvalidHthuc}: HThuc không hợp lệ.", null);
            item.HThuc = p.HThuc.Trim();
        }
        if (p.CMa != null) item.CMa = NormFlag(p.CMa, item.CMa);
        if (p.CMTMTTien != null) item.CMTMTTien = NormFlag(p.CMTMTTien, item.CMTMTTien);
        if (p.KCMa != null) item.KCMa = NormFlag(p.KCMa, item.KCMa);
        if (p.PTGHDon != null)
        {
            if (!ValidPtghdon.Contains(p.PTGHDon.Trim()))
                return (false, $"{TurboBWave4Errors.HistRegisterInvalidPtghdon}: PTGHDon không hợp lệ.", null);
            item.PTGHDon = p.PTGHDon.Trim();
        }
        if (p.KQua != null) item.KQua = p.KQua.Trim();
        if (p.TThai != null) item.TThai = p.TThai.Trim().ToUpperInvariant();
        if (p.GChu != null) item.GChu = p.GChu.Trim();
        if (p.MTa != null) item.MTa = p.MTa.Trim();
        if (p.XmlBase64 != null) item.XmlBase64 = p.XmlBase64.Trim();

        item.UpdDTime = NowStr();
        item.UpdBy = actor;
        item.LogLUDTimeUTC = NowStr();
        item.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật hồ sơ '{id}'.", item);
    }

    public async Task<(bool ok, string msg)> DeleteHistRegisterServiceAsync(string histId)
    {
        var id = (histId ?? "").Trim();
        var item = await db.HistRegisterServices.FirstOrDefaultAsync(x => x.HistID == id);
        if (item == null) return (false, $"{TurboBWave4Errors.HistRegisterNotFound}: Không tìm thấy hồ sơ '{id}'.");
        db.HistRegisterServices.Remove(item);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa hồ sơ '{id}'.");
    }

    // ===== 10. Invoice_Invoice/Scripts_Invoice_ESign =====
    public async Task<List<Invoice>> GetInvoicesForESignAsync(string? q = null, int? status = null)
    {
        var query = db.Invoices.Include(i => i.Nnt).AsNoTracking().AsQueryable();
        if (status.HasValue)
        {
            var st = (InvoiceStatus)status.Value;
            query = query.Where(i => i.Status == st);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{q.Trim()}%";
            query = query.Where(i =>
                EF.Functions.Like(i.InvoiceCode ?? "", pat) ||
                EF.Functions.Like(i.No, pat) ||
                EF.Functions.Like(i.BuyerName, pat));
        }
        return await query.OrderByDescending(i => i.Id).Take(50).AsNoTracking().ToListAsync();
    }

    public async Task<(bool ok, string msg, string xmlBase64, Invoice? item)> PrepareInvoiceXmlBase64Async(string invoiceCode)
    {
        var code = (invoiceCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return (false, $"{TurboBWave4Errors.InvoiceNotFound}: Số tra cứu hóa đơn không được trống.", "", null);

        var inv = await db.Invoices.Include(i => i.Nnt).FirstOrDefaultAsync(i => i.InvoiceCode == code);
        if (inv == null)
            return (false, $"{TurboBWave4Errors.InvoiceNotFound}: Không tìm thấy hóa đơn '{code}'.", "", null);

        var xml = $"<TDiep><TTChung><PBan>2.0.0</PBan><MLTDiep>200</MLTDiep><MTDiep>TD200-{code}</MTDiep></TTChung><DLieu><HDon><TTChung><KHMSHDon>{inv.FormNo}</KHMSHDon><KHHDon>{inv.Symbol}</KHHDon><SHDon>{inv.No}</SHDon><NLap>{inv.IssuedDate:yyyy-MM-dd}</NLap></TTChung><NDHDon><NBan><Ten>{System.Security.SecurityElement.Escape(inv.Nnt?.Name ?? "")}</Ten><MST>{inv.Nnt?.Mst}</MST></NBan><NMua><Ten>{System.Security.SecurityElement.Escape(inv.BuyerName)}</Ten><MST>{inv.BuyerMst}</MST></NMua><TToan><TgTTToan>{inv.Total}</TgTTToan></TToan></NDHDon></HDon></DLieu></TDiep>";
        return (true, "Đã sinh XML TD200.", Convert.ToBase64String(Encoding.UTF8.GetBytes(xml)), inv);
    }

    public async Task<(bool ok, string msg, Invoice? item)> SignInvoiceESignAsync(InvoiceESignReq req, bool serverMode, string actor = "admin")
    {
        var code = (req.InvoiceCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return (false, $"{TurboBWave4Errors.InvoiceNotFound}: Số tra cứu hóa đơn không được trống.", null);

        var inv = await db.Invoices.Include(i => i.Nnt).FirstOrDefaultAsync(i => i.InvoiceCode == code);
        if (inv == null)
            return (false, $"{TurboBWave4Errors.InvoiceNotFound}: Không tìm thấy hóa đơn '{code}'.", null);

        if (inv.IsLocked || inv.Status != InvoiceStatus.Draft)
            return (false, $"{TurboBWave4Errors.InvoiceStatusNotMatched}: Hóa đơn '{code}' không ở trạng thái Nháp/chờ ký hoặc đã khóa.", null);

        var today = DateTime.Today;
        var sDate = (req.SignedDate ?? today).Date;
        var oldest = today.AddDays(-60);
        if (sDate < oldest || sDate > today.AddDays(1))
            return (false, $"{TurboBWave4Errors.InvoiceSign60Day}: Ngày ký không được thay đổi quá 60 ngày ({sDate:yyyy-MM-dd}).", null);

        var serial = req.SerialNumberCA?.Trim();
        if (serverMode)
        {
            var cks = await db.NntCks.AsNoTracking().FirstOrDefaultAsync(c => c.NntId == inv.NntId && c.FlagActive == "1");
            if (string.IsNullOrWhiteSpace(req.CtsPath) && string.IsNullOrWhiteSpace(cks?.CtsPath) && string.IsNullOrWhiteSpace(inv.Nnt?.CaNumber))
                return (false, "Chữ ký số Server HSM không tồn tại.", null);
            if (cks != null && DateTime.TryParse(cks.CaEffDTimeUtcEnd, out var endDt) && endDt < DateTime.UtcNow)
                return (false, "Chứng thư số hết hạn.", null);
            serial ??= cks?.CaNumber ?? inv.Nnt?.CaNumber ?? $"HSM-{inv.Nnt?.Mst}";
        }
        else
        {
            if (string.IsNullOrWhiteSpace(serial) && string.IsNullOrWhiteSpace(req.XmlSignedBase64))
                return (false, "Cần SerialNumberCA hoặc XmlSignedBase64 khi ký USB Token.", null);
            serial ??= $"TOKEN-{inv.Nnt?.Mst}";
        }

        inv.SignedDate = sDate;
        inv.SerialNumberCa = serial;
        if (!string.IsNullOrWhiteSpace(req.EmailSend)) inv.EmailSend = req.EmailSend.Trim();
        inv.Status = InvoiceStatus.Accepted;
        inv.TctCode = string.IsNullOrWhiteSpace(inv.TctCode) ? $"TC{DateTime.UtcNow:yyyyMMddHHmmss}{inv.Id}" : inv.TctCode;
        inv.SentAt = DateTime.UtcNow;
        inv.LogLuDTimeUtc = DateTime.UtcNow;
        inv.LogLuBy = actor;

        db.Messages.Add(new TranMessage
        {
            InvoiceId = inv.Id,
            NntId = inv.NntId,
            Type = MsgType.SendInvoice,
            Dir = MsgDir.In,
            Code = "202",
            Text = $"Ký số ({(serverMode ? "SERVER_HSM" : "CLIENT_TOKEN")}) và phát hành thành công (Serial: {serial})."
        });
        await db.SaveChangesAsync();
        return (true, $"Ký điện tử thành công hóa đơn '{code}' ({sDate:yyyy-MM-dd}).", inv);
    }

    // ===== 11. Mst_GuiTongHop/Scripts_TD400_ESign =====
    public async Task<(List<MstGuiTongHop> items, int total)> SearchMstGuiTongHopAsync(
        string? lkdLieu = null, string? kdLieu = null, string? mst = null, int page = 1, int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 5, 100);
        var query = db.MstGuiTongHops.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(lkdLieu))
        {
            var l = lkdLieu.Trim().ToUpperInvariant();
            query = query.Where(x => x.LKDLieu == l);
        }
        if (!string.IsNullOrWhiteSpace(kdLieu))
        {
            var k = kdLieu.Trim();
            query = query.Where(x => x.KDLieu == k);
        }
        if (!string.IsNullOrWhiteSpace(mst))
        {
            var m = mst.Trim();
            query = query.Where(x => x.MST == m);
        }

        var total = await query.CountAsync();
        var items = await query.OrderByDescending(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        return (items, total);
    }

    public Task<MstGuiTongHop?> GetMstGuiTongHopAsync(string sbthdLieu)
    {
        var code = (sbthdLieu ?? "").Trim();
        return db.MstGuiTongHops.FirstOrDefaultAsync(x => x.SBTHDLieu == code);
    }

    public async Task<(bool ok, string msg, string xmlBase64, string maTDiep)> BuildTd400XmlBase64Async(Td400ESignReq req)
    {
        var lkd = (req.LKDLieu ?? "N").Trim().ToUpperInvariant();
        if (!ValidLkdLieu.Contains(lkd))
            return (false, $"{TurboBWave4Errors.MstGuiTongHopInvalidLkdLieu}: LKDLieu phải là N, T hoặc Q.", "", "400");

        var kd = string.IsNullOrWhiteSpace(req.KDLieu) ? DateTime.Today.ToString("yyyy-MM-dd") : req.KDLieu.Trim();
        var rows = await db.InvoiceGthItems.AsNoTracking().Where(x => x.LKDLieu == lkd).Take(50).ToListAsync();
        var sb = new StringBuilder();
        sb.Append($"<TDiep><TTChung><PBan>2.0.0</PBan><MLTDiep>400</MLTDiep><MTDiep>TD400-{DateTime.UtcNow:yyyyMMddHHmmss}</MTDiep></TTChung><DLieu><BTHDLieu><TTChung><LKDLieu>{lkd}</LKDLieu><KDLieu>{System.Security.SecurityElement.Escape(kd)}</KDLieu><BSLThu>{System.Security.SecurityElement.Escape(req.BSLThu ?? "0")}</BSLThu><MST>{System.Security.SecurityElement.Escape(req.MST ?? "0101243150")}</MST></TTChung><DSDLieu>");
        foreach (var r in rows)
        {
            sb.Append($"<DLieu><SHDon>{System.Security.SecurityElement.Escape(r.InvoiceNo ?? "")}</SHDon><KHHDon>{System.Security.SecurityElement.Escape(r.Sign ?? "")}</KHHDon><TgTTToan>{r.TotalValPmt}</TgTTToan></DLieu>");
        }
        sb.Append("</DSDLieu></BTHDLieu></DLieu></TDiep>");
        return (true, "Đã sinh XML TD400.", Convert.ToBase64String(Encoding.UTF8.GetBytes(sb.ToString())), "400");
    }

    public async Task<(bool ok, string msg, MstGuiTongHop? item)> SaveMstGuiTongHopESignAsync(
        Td400ESignReq req, bool serverMode, string actor = "admin")
    {
        var lkd = (req.LKDLieu ?? "N").Trim().ToUpperInvariant();
        if (!ValidLkdLieu.Contains(lkd))
            return (false, $"{TurboBWave4Errors.MstGuiTongHopInvalidLkdLieu}: LKDLieu phải là N, T hoặc Q.", null);

        var kd = string.IsNullOrWhiteSpace(req.KDLieu) ? DateTime.Today.ToString("yyyy-MM-dd") : req.KDLieu.Trim();
        var mst = string.IsNullOrWhiteSpace(req.MST) ? "0101243150" : req.MST.Trim();
        var sbth = string.IsNullOrWhiteSpace(req.SBTHDLieu)
            ? $"BTH-{DateTime.UtcNow:yyyyMMddHHmmssfff}"
            : req.SBTHDLieu.Trim();

        if (await db.MstGuiTongHops.AnyAsync(x => x.SBTHDLieu == sbth))
            return (false, $"{TurboBWave4Errors.MstGuiTongHopExist}: Số bảng tổng hợp '{sbth}' đã tồn tại.", null);

        var serial = req.SerialNumberCA?.Trim();
        if (serverMode)
        {
            var nnt = await db.Nnts.AsNoTracking().FirstOrDefaultAsync(n => n.Mst == mst);
            var cks = nnt != null ? await db.NntCks.AsNoTracking().FirstOrDefaultAsync(c => c.NntId == nnt.Id && c.FlagActive == "1") : null;
            if (string.IsNullOrWhiteSpace(req.CtsPath) && string.IsNullOrWhiteSpace(cks?.CtsPath) && string.IsNullOrWhiteSpace(nnt?.CaNumber))
                return (false, "Chữ ký số Server HSM không tồn tại.", null);
            if (cks != null && DateTime.TryParse(cks.CaEffDTimeUtcEnd, out var endDt) && endDt < DateTime.UtcNow)
                return (false, "Chứng thư số hết hạn.", null);
            serial ??= cks?.CaNumber ?? nnt?.CaNumber ?? $"HSM-{mst}";
        }
        else
        {
            if (string.IsNullOrWhiteSpace(serial) && string.IsNullOrWhiteSpace(req.XMLFileSpec))
                return (false, "Cần SerialNumberCA hoặc XMLFileSpec khi ký USB Token.", null);
            serial ??= $"TOKEN-{mst}";
        }

        var xmlBase64 = req.XMLFileSpec?.Trim();
        if (string.IsNullOrWhiteSpace(xmlBase64))
        {
            var built = await BuildTd400XmlBase64Async(req);
            xmlBase64 = built.xmlBase64;
        }

        var item = new MstGuiTongHop
        {
            SBTHDLieu = sbth,
            LKDLieu = lkd,
            KDLieu = kd,
            BSLThu = string.IsNullOrWhiteSpace(req.BSLThu) ? "0" : req.BSLThu.Trim(),
            NntOrgID = "ORG01",
            PBan = "2.0.0",
            MSo = "01/TH-HĐĐT",
            Ten = "Bảng tổng hợp dữ liệu hóa đơn điện tử",
            LDau = NormFlag(req.LDau, "1"),
            TNNT = string.IsNullOrWhiteSpace(req.TNNT) ? "Công ty CP Ô tô Đông Đô" : req.TNNT.Trim(),
            MST = mst,
            NLap = string.IsNullOrWhiteSpace(req.NLap) ? DateTime.Today.ToString("yyyy-MM-dd") : req.NLap.Trim(),
            HDDIn = string.IsNullOrWhiteSpace(req.HDDIn) ? "0" : req.HDDIn.Trim(),
            LHHoa = string.IsNullOrWhiteSpace(req.LHHoa) ? "9" : req.LHHoa.Trim(),
            XMLFileSpec = xmlBase64,
            SerialNumberCA = serial,
            SignMode = serverMode ? "SERVER_HSM" : "CLIENT_TOKEN",
            MessageStatus = "SENT",
            MessageSentCode = $"TD400-{DateTime.UtcNow:yyyyMMddHHmmss}",
            MaTDiep = "400",
            LogLUDTimeUTC = NowStr(),
            LogLUBy = actor
        };
        db.MstGuiTongHops.Add(item);
        await db.SaveChangesAsync();
        return (true, $"Gửi báo cáo tổng hợp TD400 thành công ({sbth}).", item);
    }

    public async Task<(bool ok, string msg, MstGuiTongHop? item)> UpdateMstGuiTongHopAsync(
        string sbthdLieu, MstGuiTongHopPatch p, string actor = "admin")
    {
        var code = (sbthdLieu ?? "").Trim();
        var item = await db.MstGuiTongHops.FirstOrDefaultAsync(x => x.SBTHDLieu == code);
        if (item == null)
            return (false, $"{TurboBWave4Errors.MstGuiTongHopNotFound}: Không tìm thấy bảng tổng hợp '{code}'.", null);

        if (p.LKDLieu != null)
        {
            var l = p.LKDLieu.Trim().ToUpperInvariant();
            if (!ValidLkdLieu.Contains(l))
                return (false, $"{TurboBWave4Errors.MstGuiTongHopInvalidLkdLieu}: LKDLieu không hợp lệ.", null);
            item.LKDLieu = l;
        }
        if (p.KDLieu != null) item.KDLieu = p.KDLieu.Trim();
        if (p.BSLThu != null) item.BSLThu = p.BSLThu.Trim();
        if (p.NLap != null) item.NLap = p.NLap.Trim();
        if (p.HDDIn != null) item.HDDIn = p.HDDIn.Trim();
        if (p.LHHoa != null) item.LHHoa = p.LHHoa.Trim();
        if (p.MessageStatus != null) item.MessageStatus = p.MessageStatus.Trim().ToUpperInvariant();
        if (p.XMLFileSpec != null) item.XMLFileSpec = p.XMLFileSpec.Trim();

        item.LogLUDTimeUTC = NowStr();
        item.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật bảng tổng hợp '{code}'.", item);
    }

    public async Task<(bool ok, string msg)> DeleteMstGuiTongHopAsync(string sbthdLieu)
    {
        var code = (sbthdLieu ?? "").Trim();
        var item = await db.MstGuiTongHops.FirstOrDefaultAsync(x => x.SBTHDLieu == code);
        if (item == null) return (false, $"{TurboBWave4Errors.MstGuiTongHopNotFound}: Không tìm thấy bảng tổng hợp '{code}'.");
        db.MstGuiTongHops.Remove(item);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa bảng tổng hợp '{code}'.");
    }

    // ===== 12. Invoice_TempInvoice/Scripts_TemInvoice_ESign =====
    public async Task<List<TempInvoice>> GetTempInvoicesForESignAsync(string? status = null, string? q = null)
    {
        var query = db.TempInvoices.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(status))
        {
            var st = status.Trim().ToUpperInvariant();
            query = query.Where(t => t.Status == st);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{q.Trim()}%";
            query = query.Where(t =>
                EF.Functions.Like(t.TInvoiceCode, pat) ||
                EF.Functions.Like(t.TInvoiceName, pat) ||
                EF.Functions.Like(t.Symbol, pat));
        }
        return await query.OrderByDescending(t => t.Id).Take(50).AsNoTracking().ToListAsync();
    }

    public async Task<(bool ok, string msg, TempInvoice? item)> IssuedTempInvoiceESignAsync(TempInvoiceIssuedESignReq req, string actor = "admin")
    {
        var code = (req.TInvoiceCode ?? "").Trim();
        if (string.IsNullOrWhiteSpace(code))
            return (false, $"{TurboBWave4Errors.TempInvoiceNotFound}: Mã mẫu hóa đơn không được trống.", null);

        var t = await db.TempInvoices.FirstOrDefaultAsync(x => x.TInvoiceCode == code);
        if (t == null)
            return (false, $"{TurboBWave4Errors.TempInvoiceNotFound}: Không tìm thấy mẫu hóa đơn '{code}'.", null);

        if (t.Status == "CANCEL" || t.Status == "ISSUED")
            return (false, $"{TurboBWave4Errors.TempInvoiceStatusNotMatched}: Mẫu hóa đơn '{code}' có trạng thái '{t.Status}', không thể phát hành.", null);

        if (t.StartInvoiceNo <= 0 || t.EndInvoiceNo < t.StartInvoiceNo)
            return (false, $"{TurboBWave4Errors.TempInvoiceInvalidRange}: Dải số ({t.StartInvoiceNo}..{t.EndInvoiceNo}) không hợp lệ.", null);

        if (!req.EffDateStart.HasValue || req.EffDateStart.Value.Date < DateTime.Today)
            return (false, $"{TurboBWave4Errors.TempInvoiceInvalidEffDate}: Ngày phát hành không được trống hoặc nhỏ hơn ngày hiện tại.", null);

        t.Status = "ISSUED";
        t.FlagActive = "1";
        t.EffDateStart = req.EffDateStart.Value.Date;
        t.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return (true, $"Cập nhật trạng thái phát hành mẫu '{t.TInvoiceCode}' thành công!", t);
    }
}
