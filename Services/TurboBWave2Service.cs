using System.Security;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Models;

namespace MiniTVAN.Services;

public record NntListRow(
    int Id,
    string MST,
    string OrgID,
    string NNTFullName,
    string NNTAddress,
    string DistrictCode,
    string DistrictName,
    string ProvinceCode,
    string ProvinceName,
    string ContactName,
    string ContactEmail,
    string ContactPhone,
    string DLCode,
    string GovTaxID,
    string GovTaxName,
    string FlagActive,
    string TctStatus,
    string RegisterStatus);

public class NntServiceStopPatch
{
    public string? ServiceStopReason { get; set; }
    public string? ServiceStopDetails { get; set; }
    public string? ReqStopDate { get; set; }
    public string? ContentSigned { get; set; }
    public string? SignatureSerial { get; set; }
    public string? Status { get; set; }
}

public class MstGuiTongHopInfoPatch
{
    public string? LKDLieu { get; set; }
    public string? KDLieu { get; set; }
    public string? BSLThu { get; set; }
    public string? OrgID { get; set; }
    public string? XMLFilePath { get; set; }
    public string? MessageTCTNCode { get; set; }
    public string? XMLTCTNPath { get; set; }
    public string? MessageStatus { get; set; }
    public string? MessageTCTCode { get; set; }
    public string? MessageReplyCode { get; set; }
    public string? ReplyXMLPath { get; set; }
    public string? Remark { get; set; }
}

public class MstNotifyTypePatch
{
    public string? NotifyDesc { get; set; }
    public string? DefaultActive { get; set; }
}

public class NotifyNotifyDtlPatch
{
    public string? FlagRead { get; set; }
    public string? FlagActive { get; set; }
    public string? NnNotifyDesc { get; set; }
    public string? NnEffDateStart { get; set; }
    public string? NnEffDateEnd { get; set; }
}

public class RptDashboardPatch
{
    public decimal? TotalAmontAfterVAT { get; set; }
    public int? TotalQtyInvoice { get; set; }
    public int? TotalQty { get; set; }
    public int? TotalQtyIssued { get; set; }
    public int? TotalQtyUsed { get; set; }
    public int? TotalQtyCancel { get; set; }
    public int? QtyRemain { get; set; }
}

public record MapUserNotifyInput(string UserCode, string NotifyType, string FlagNotify);

public record NotificationSettingItemInput(string SolutionCode, string? SolutionName, string TypeCode, string? Description, bool Enable);

public class NotificationSettingSaveInput
{
    public bool? Sound { get; set; }
    public bool? Popup { get; set; }
    public long? UserId { get; set; }
    public string? NetworkId { get; set; }
    public List<NotificationSettingItemInput>? Items { get; set; }
}

public interface ITurboBWave2Service
{
    // 1. Mst_NNT/ListNNT & 5. LoadData/LoadMst_NNT
    Task<(List<NntListRow> items, List<MstDealer> dealers)> SearchNntListAsync(
        string? dlcode = null, string? mst = null, string? nntfullname = null,
        string? contactemail = null, string? contactphone = null, string? flagactive = null);
    Task<List<NntListRow>> LoadMstNntAsync(string? dlcode = null, string? mst = null, string? flagactive = "1");
    Task<(bool ok, string msg)> SoftDeleteNntByMstAsync(string mst, string actor = "admin");

    // 2 & 3. Mst_NNT/StopService & Mst_NNT/CKS
    Task<List<NntServiceStopRequest>> GetStopRequestsAsync(string? mst = null);
    Task<NntServiceStopRequest?> GetStopRequestByIdAsync(int id);
    Task<(bool ok, string msg, NntServiceStopRequest? item)> CreateStopRequestAsync(
        string mst, string reason, string details, string? reqStopDate = null, string actor = "admin");
    Task<(bool ok, string msg, string xml, NntServiceStopRequest? item)> GenerateStopServiceXmlAsync(
        string mst, string reason, string details, string actor = "admin");
    Task<(bool ok, string msg, NntServiceStopRequest? item)> SignAndSubmitStopServiceAsync(
        string mst, string reason, string details, string? contentSigned, string? signatureSerial = null, string actor = "admin");
    Task<(bool ok, string msg, NntServiceStopRequest? item)> UpdateStopRequestAsync(int id, NntServiceStopPatch patch, string actor = "admin");

    // 4. Mst_GuiTongHop/ShowModalLogTruyenNhan
    Task<List<MstGuiTongHopInfo>> GetGuiTongHopInfosAsync(string? lkdlieu = null, string? kdlieu = null, string? bslThu = null, string? orgId = null);
    Task<MstGuiTongHopInfo?> GetGuiTongHopInfoByIdAsync(int id);
    Task<(bool ok, string msg, MstGuiTongHopInfo? item)> CreateGuiTongHopInfoAsync(MstGuiTongHopInfo item, string actor = "admin");
    Task<(bool ok, string msg, MstGuiTongHopInfo? item)> UpdateGuiTongHopInfoAsync(int id, MstGuiTongHopInfoPatch patch, string actor = "admin");

    // 6. Sys_Access/ShowDetailData
    Task<(List<SysObject> menus, string selectedObjectCode, List<SysAccess> accesses)> GetSysAccessDetailAsync(string? objectCode = null);

    // 7 & 8. Sys_User/ShowPopupChangePassword & ShowPopupChangePasswordCheckOld
    Task<(bool ok, string msg)> AdminChangePasswordAsync(string usercode, string newPass, string confirmPass, string actor = "admin");
    Task<(bool ok, string msg)> ChangePasswordCheckOldAsync(string usercode, string oldPass, string newPass, string confirmPass, string actor = "admin");

    // 9. Map_UserInNotifyType/BindDataMap_UserInNotifyType
    Task<(List<MstNotifyType> notifyTypes, List<MstManageNotify> users, List<MapUserInNotifyType> mappings)> GetMapUserInNotifyTypeAsync(
        string? qUser = null, string? notifyType = null);
    Task<(bool ok, string msg, int savedCount)> SaveMapUserInNotifyTypeAsync(List<MapUserNotifyInput> items, string actor = "admin");
    Task<(bool ok, string msg, MstNotifyType? item)> CreateNotifyTypeAsync(MstNotifyType item, string actor = "admin");
    Task<(bool ok, string msg, MstNotifyType? item)> UpdateNotifyTypeAsync(string notifyType, MstNotifyTypePatch patch, string actor = "admin");

    // 10. Notify_Notify/LoadData_NotifyDtl
    Task<List<NotifyNotifyDtl>> GetNotifyDtlsAsync(string? userCode = null, string? flagRead = null, string? q = null);
    Task<NotifyNotifyDtl?> GetNotifyDtlByIdAsync(int id);
    Task<(bool ok, string msg, NotifyNotifyDtl? item)> CreateNotifyDtlAsync(NotifyNotifyDtl item, string actor = "admin");
    Task<(bool ok, string msg, int updatedCount)> MarkNotifyReadAsync(List<(string notifyNo, string flagRead)> items, string? userCode = null, string actor = "admin");
    Task<(bool ok, string msg, NotifyNotifyDtl? item)> UpdateNotifyDtlAsync(int id, NotifyNotifyDtlPatch patch, string actor = "admin");

    // 11. Notification/Setting
    Task<UserNotificationSetting> GetNotificationSettingAsync(string? userCode = null);
    Task<(bool ok, string msg, UserNotificationSetting setting)> SaveNotificationSettingAsync(string? userCode, NotificationSettingSaveInput input, string actor = "admin");

    // 12. Dashboard/DashboardSummary
    Task<(List<RptInvoiceForDashboard> rows, RptInvoiceForDashboard? licenseRow, List<Nnt> nnts)> GetDashboardSummaryAsync(string? mst = null);
    Task<(bool ok, string msg, RptInvoiceForDashboard? item)> UpsertDashboardMetricAsync(RptInvoiceForDashboard item);
    Task<(bool ok, string msg, RptInvoiceForDashboard? item)> UpdateDashboardMetricAsync(int id, RptDashboardPatch patch);
}

public class TurboBWave2Service(AppDbContext db) : ITurboBWave2Service
{
    private static readonly Dictionary<string, string> ProvinceMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["01"] = "Thành phố Hà Nội",
        ["31"] = "Thành phố Hải Phòng",
        ["48"] = "Thành phố Đà Nẵng",
        ["79"] = "Thành phố Hồ Chí Minh",
        ["92"] = "Thành phố Cần Thơ"
    };

    private static readonly Dictionary<string, string> StopReasonLabels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["1"] = "Đường truyền mạng không đảm bảo",
        ["2"] = "Thời gian giao dịch quá lâu",
        ["3"] = "Dịch vụ không đáp ứng được yêu cầu",
        ["4"] = "Lý do khác"
    };

    // ===== 1 & 5. Mst_NNT/ListNNT & LoadData/LoadMst_NNT =====
    public async Task<(List<NntListRow> items, List<MstDealer> dealers)> SearchNntListAsync(
        string? dlcode = null, string? mst = null, string? nntfullname = null,
        string? contactemail = null, string? contactphone = null, string? flagactive = null)
    {
        var query = db.Nnts.AsQueryable();
        if (!string.IsNullOrWhiteSpace(dlcode))
        {
            var dl = dlcode.Trim();
            query = query.Where(n => n.DlCode == dl);
        }
        if (!string.IsNullOrWhiteSpace(mst))
        {
            var m = mst.Trim();
            query = query.Where(n => n.Mst == m);
        }
        if (!string.IsNullOrWhiteSpace(flagactive))
        {
            var fa = flagactive.Trim();
            query = query.Where(n => n.FlagActive == fa);
        }
        if (!string.IsNullOrWhiteSpace(nntfullname))
        {
            var p = $"%{nntfullname.Trim()}%";
            query = query.Where(n => EF.Functions.Like(n.Name, p));
        }
        if (!string.IsNullOrWhiteSpace(contactemail))
        {
            var p = $"%{contactemail.Trim()}%";
            query = query.Where(n => EF.Functions.Like(n.Email ?? "", p));
        }
        if (!string.IsNullOrWhiteSpace(contactphone))
        {
            var p = $"%{contactphone.Trim()}%";
            query = query.Where(n => EF.Functions.Like(n.ContactPhone ?? "", p) || EF.Functions.Like(n.NntMobile ?? "", p));
        }

        var nnts = await query.OrderBy(n => n.Mst).AsNoTracking().ToListAsync();
        var districtMap = await db.MstDistricts
            .GroupBy(d => d.DistrictCode)
            .Select(g => new { Code = g.Key, Name = g.First().DistrictName })
            .ToDictionaryAsync(x => x.Code, x => x.Name);
        var govTaxMap = await db.MstGovTaxIds
            .GroupBy(g => g.GovTaxID)
            .Select(g => new { Code = g.Key, Name = g.First().GovTaxName })
            .ToDictionaryAsync(x => x.Code, x => x.Name);

        var rows = nnts.Select(n => new NntListRow(
            n.Id,
            n.Mst,
            n.Mst,
            n.Name,
            n.Address ?? "",
            n.DistrictCode ?? "",
            n.DistrictCode != null && districtMap.TryGetValue(n.DistrictCode, out var dn) ? dn : "",
            n.ProvinceCode ?? "",
            n.ProvinceCode != null && ProvinceMap.TryGetValue(n.ProvinceCode, out var pn) ? pn : (n.ProvinceCode ?? ""),
            n.ContactName ?? n.PresentBy ?? "",
            n.Email ?? "",
            n.ContactPhone ?? n.NntMobile ?? "",
            n.DlCode ?? "",
            n.GovTaxId ?? "",
            n.GovTaxId != null && govTaxMap.TryGetValue(n.GovTaxId, out var gn) ? gn : "",
            n.FlagActive,
            n.TctStatus ?? "",
            n.RegisterStatus ?? ""
        )).ToList();

        var dealers = await db.MstDealers.AsNoTracking().Where(d => d.FlagActive == "1").OrderBy(d => d.DLCode).ToListAsync();
        return (rows, dealers);
    }

    public async Task<List<NntListRow>> LoadMstNntAsync(string? dlcode = null, string? mst = null, string? flagactive = "1")
    {
        var (items, _) = await SearchNntListAsync(dlcode: dlcode, mst: mst, flagactive: flagactive);
        return items;
    }

    public async Task<(bool ok, string msg)> SoftDeleteNntByMstAsync(string mst, string actor = "admin")
    {
        if (string.IsNullOrWhiteSpace(mst))
            return (false, "Chưa chọn mã số thuế cần xóa!");

        var m = mst.Trim();
        var nnt = await db.Nnts.FirstOrDefaultAsync(x => x.Mst == m);
        if (nnt == null)
            return (false, $"Không tìm thấy người nộp thuế '{m}'.");

        nnt.FlagActive = "0";
        nnt.LogLuDTimeUtc = DateTime.UtcNow;
        nnt.LogLuBy = actor;
        await db.SaveChangesAsync();
        return (true, $"Đã ngừng kích hoạt NNT '{m}'.");
    }

    // ===== 2 & 3. Mst_NNT/StopService & Mst_NNT/CKS =====
    public async Task<List<NntServiceStopRequest>> GetStopRequestsAsync(string? mst = null)
    {
        var q = db.NntServiceStopRequests.AsQueryable();
        if (!string.IsNullOrWhiteSpace(mst))
        {
            var m = mst.Trim();
            q = q.Where(x => x.MST == m);
        }
        return await q.OrderByDescending(x => x.Id).AsNoTracking().ToListAsync();
    }

    public Task<NntServiceStopRequest?> GetStopRequestByIdAsync(int id)
        => db.NntServiceStopRequests.FirstOrDefaultAsync(x => x.Id == id);

    public async Task<(bool ok, string msg, NntServiceStopRequest? item)> CreateStopRequestAsync(
        string mst, string reason, string details, string? reqStopDate = null, string actor = "admin")
    {
        if (string.IsNullOrWhiteSpace(mst))
            return (false, "Mã số thuế (MST) không được để trống.", null);
        var r = string.IsNullOrWhiteSpace(reason) ? "1" : reason.Trim();
        if (!StopReasonLabels.ContainsKey(r))
            return (false, "Lý do ngừng dịch vụ phải từ 1 đến 4.", null);

        if (r == "4" && string.IsNullOrWhiteSpace(details))
            return (false, "Vui lòng nhập chi tiết lý do khác khi chọn Lý do khác.", null);

        var finalDetails = string.IsNullOrWhiteSpace(details) ? StopReasonLabels[r] : details.Trim();
        var m = mst.Trim();
        var nnt = await db.Nnts.FirstOrDefaultAsync(x => x.Mst == m);
        var govTaxName = "Tổng cục Thuế";
        if (nnt != null && !string.IsNullOrWhiteSpace(nnt.GovTaxId))
        {
            var gt = await db.MstGovTaxIds.FirstOrDefaultAsync(g => g.GovTaxID == nnt.GovTaxId);
            if (gt != null) govTaxName = gt.GovTaxName;
        }

        var req = new NntServiceStopRequest
        {
            MST = m,
            NNTFullName = nnt?.Name ?? m,
            GovTaxName = govTaxName,
            ServiceStopReason = r,
            ServiceStopDetails = finalDetails,
            ReqStopDate = string.IsNullOrWhiteSpace(reqStopDate) ? DateTime.Today.ToString("yyyy-MM-dd") : reqStopDate.Trim(),
            Status = "DRAFT",
            LogLUDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"),
            LogLUBy = actor
        };
        req.XmlContent = BuildStopServiceXml(req);
        db.NntServiceStopRequests.Add(req);
        await db.SaveChangesAsync();
        return (true, "Đã lưu hồ sơ đề nghị ngừng dịch vụ T-VAN (03-ĐK/T-VAN).", req);
    }

    public async Task<(bool ok, string msg, string xml, NntServiceStopRequest? item)> GenerateStopServiceXmlAsync(
        string mst, string reason, string details, string actor = "admin")
    {
        var (ok, msg, item) = await CreateStopRequestAsync(mst, reason, details, null, actor);
        if (!ok || item == null) return (false, msg, "", null);
        return (true, "OK", item.XmlContent ?? BuildStopServiceXml(item), item);
    }

    public async Task<(bool ok, string msg, NntServiceStopRequest? item)> SignAndSubmitStopServiceAsync(
        string mst, string reason, string details, string? contentSigned, string? signatureSerial = null, string actor = "admin")
    {
        if (string.IsNullOrWhiteSpace(mst))
            return (false, "Mã số thuế (MST) không được để trống.", null);
        if (string.IsNullOrWhiteSpace(details))
            return (false, "Vui lòng chọn hoặc nhập lý do ngừng dịch vụ.", null);

        var m = mst.Trim();
        var r = string.IsNullOrWhiteSpace(reason) ? "1" : reason.Trim();
        if (!StopReasonLabels.ContainsKey(r))
            return (false, "Lý do ngừng dịch vụ phải từ 1 đến 4.", null);
        if (r == "4" && string.IsNullOrWhiteSpace(details))
            return (false, "Vui lòng nhập chi tiết lý do khác khi chọn Lý do khác.", null);

        var existing = await db.NntServiceStopRequests
            .Where(x => x.MST == m && x.Status == "DRAFT")
            .OrderByDescending(x => x.Id)
            .FirstOrDefaultAsync();

        if (existing == null)
        {
            var created = await CreateStopRequestAsync(m, r, details, null, actor);
            if (!created.ok || created.item == null) return created;
            existing = created.item;
        }

        existing.ServiceStopReason = r;
        existing.ServiceStopDetails = details.Trim();
        existing.XmlContent ??= BuildStopServiceXml(existing);
        existing.ContentSigned = string.IsNullOrWhiteSpace(contentSigned)
            ? Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(existing.XmlContent))
            : contentSigned.Trim();
        existing.SignatureSerial = string.IsNullOrWhiteSpace(signatureSerial) ? "54010102030405060708090A0B0C" : signatureSerial.Trim();
        existing.Status = "SUBMITTED";
        existing.LogLUDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        existing.LogLUBy = actor;

        var nnt = await db.Nnts.FirstOrDefaultAsync(x => x.Mst == m);
        if (nnt != null)
        {
            nnt.TctStatus = "STOP_SUBMITTED";
            nnt.Remark = $"Đề nghị ngừng dịch vụ T-VAN ({existing.ReqStopDate}): {existing.ServiceStopDetails}";
            nnt.LogLuDTimeUtc = DateTime.UtcNow;
            nnt.LogLuBy = actor;
        }

        await db.SaveChangesAsync();
        return (true, "Đã ký số và nộp tờ khai 03-ĐK/T-VAN ngừng dịch vụ thành công.", existing);
    }

    public async Task<(bool ok, string msg, NntServiceStopRequest? item)> UpdateStopRequestAsync(int id, NntServiceStopPatch patch, string actor = "admin")
    {
        var req = await db.NntServiceStopRequests.FirstOrDefaultAsync(x => x.Id == id);
        if (req == null) return (false, $"Không tìm thấy hồ sơ ngừng dịch vụ Id={id}.", null);

        if (patch.ServiceStopReason != null)
        {
            var pr = patch.ServiceStopReason.Trim();
            if (!StopReasonLabels.ContainsKey(pr))
                return (false, "Lý do ngừng dịch vụ phải từ 1 đến 4.", null);
            req.ServiceStopReason = pr;
        }
        if (patch.ServiceStopDetails != null) req.ServiceStopDetails = patch.ServiceStopDetails.Trim();
        if (req.ServiceStopReason == "4" && string.IsNullOrWhiteSpace(req.ServiceStopDetails))
            return (false, "Vui lòng nhập chi tiết lý do khác khi chọn Lý do khác.", null);
        if (patch.ReqStopDate != null) req.ReqStopDate = patch.ReqStopDate.Trim();
        if (patch.ContentSigned != null) req.ContentSigned = patch.ContentSigned.Trim();
        if (patch.SignatureSerial != null) req.SignatureSerial = patch.SignatureSerial.Trim();
        if (patch.Status != null) req.Status = patch.Status.Trim().ToUpperInvariant();
        req.XmlContent = BuildStopServiceXml(req);
        req.LogLUDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        req.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, "Đã cập nhật hồ sơ ngừng dịch vụ.", req);
    }

    private static string BuildStopServiceXml(NntServiceStopRequest req)
    {
        var esc = SecurityElement.Escape;
        return $"""
                <DKyNgungTVAN>
                  <MauSo>03-ĐK/T-VAN</MauSo>
                  <MST>{esc(req.MST)}</MST>
                  <TenNNT>{esc(req.NNTFullName ?? "")}</TenNNT>
                  <CoQuanThue>{esc(req.GovTaxName ?? "")}</CoQuanThue>
                  <NgayDeNghiNgung>{esc(req.ReqStopDate)}</NgayDeNghiNgung>
                  <MaLyDo>{esc(req.ServiceStopReason)}</MaLyDo>
                  <LyDoChiTiet>{esc(req.ServiceStopDetails)}</LyDoChiTiet>
                </DKyNgungTVAN>
                """;
    }

    // ===== 4. Mst_GuiTongHop/ShowModalLogTruyenNhan =====
    public async Task<List<MstGuiTongHopInfo>> GetGuiTongHopInfosAsync(string? lkdlieu = null, string? kdlieu = null, string? bslThu = null, string? orgId = null)
    {
        var q = db.MstGuiTongHopInfos.AsQueryable();
        if (!string.IsNullOrWhiteSpace(lkdlieu))
        {
            var l = lkdlieu.Trim().ToUpperInvariant();
            q = q.Where(x => x.LKDLieu == l);
        }
        if (!string.IsNullOrWhiteSpace(kdlieu))
        {
            var k = kdlieu.Trim();
            q = q.Where(x => x.KDLieu == k);
        }
        if (!string.IsNullOrWhiteSpace(bslThu))
        {
            var b = bslThu.Trim();
            q = q.Where(x => x.BSLThu == b);
        }
        if (!string.IsNullOrWhiteSpace(orgId))
        {
            var o = orgId.Trim();
            q = q.Where(x => x.NntOrgID == o);
        }
        return await q.OrderByDescending(x => x.Id).AsNoTracking().ToListAsync();
    }

    public Task<MstGuiTongHopInfo?> GetGuiTongHopInfoByIdAsync(int id)
        => db.MstGuiTongHopInfos.FirstOrDefaultAsync(x => x.Id == id);

    public async Task<(bool ok, string msg, MstGuiTongHopInfo? item)> CreateGuiTongHopInfoAsync(MstGuiTongHopInfo item, string actor = "admin")
    {
        if (string.IsNullOrWhiteSpace(item.KDLieu) || string.IsNullOrWhiteSpace(item.MessageSentCode))
            return (false, "Cần nhập KDLieu và MessageSentCode.", null);

        item.LKDLieu = string.IsNullOrWhiteSpace(item.LKDLieu) ? "N" : item.LKDLieu.Trim().ToUpperInvariant();
        item.KDLieu = item.KDLieu.Trim();
        item.BSLThu = string.IsNullOrWhiteSpace(item.BSLThu) ? "0" : item.BSLThu.Trim();
        item.MessageSentCode = item.MessageSentCode.Trim();
        item.MessageStatus = string.IsNullOrWhiteSpace(item.MessageStatus) ? "SENT" : item.MessageStatus.Trim();
        item.LogLUDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        item.LogLUBy = actor;

        if (await db.MstGuiTongHopInfos.AnyAsync(x => x.MessageSentCode == item.MessageSentCode))
            return (false, $"{TurboBWave2Errors.MstGuiTongHopInfoExist}: Mã thông điệp gửi '{item.MessageSentCode}' đã tồn tại.", null);

        db.MstGuiTongHopInfos.Add(item);
        await db.SaveChangesAsync();
        return (true, "Đã lưu log truyền nhận BTH.", item);
    }

    public async Task<(bool ok, string msg, MstGuiTongHopInfo? item)> UpdateGuiTongHopInfoAsync(int id, MstGuiTongHopInfoPatch patch, string actor = "admin")
    {
        var item = await db.MstGuiTongHopInfos.FirstOrDefaultAsync(x => x.Id == id);
        if (item == null) return (false, $"{TurboBWave2Errors.MstGuiTongHopInfoNotFound}: Không tìm thấy log truyền nhận Id={id}.", null);

        if (patch.LKDLieu != null) item.LKDLieu = patch.LKDLieu.Trim().ToUpperInvariant();
        if (patch.KDLieu != null) item.KDLieu = patch.KDLieu.Trim();
        if (patch.BSLThu != null) item.BSLThu = patch.BSLThu.Trim();
        if (patch.OrgID != null) item.NntOrgID = patch.OrgID.Trim();
        if (patch.XMLFilePath != null) item.XMLFilePath = patch.XMLFilePath.Trim();
        if (patch.MessageTCTNCode != null) item.MessageTCTNCode = patch.MessageTCTNCode.Trim();
        if (patch.XMLTCTNPath != null) item.XMLTCTNPath = patch.XMLTCTNPath.Trim();
        if (patch.MessageStatus != null) item.MessageStatus = patch.MessageStatus.Trim();
        if (patch.MessageTCTCode != null) item.MessageTCTCode = patch.MessageTCTCode.Trim();
        if (patch.MessageReplyCode != null) item.MessageReplyCode = patch.MessageReplyCode.Trim();
        if (patch.ReplyXMLPath != null) item.ReplyXMLPath = patch.ReplyXMLPath.Trim();
        if (patch.Remark != null) item.Remark = patch.Remark.Trim();

        item.LogLUDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        item.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, "Đã cập nhật log truyền nhận.", item);
    }

    // ===== 6. Sys_Access/ShowDetailData =====
    public async Task<(List<SysObject> menus, string selectedObjectCode, List<SysAccess> accesses)> GetSysAccessDetailAsync(string? objectCode = null)
    {
        var menus = await db.SysObjects
            .Where(o => o.ObjectType == "MENU" && o.FlagActive == "1")
            .OrderBy(o => o.ObjectCode)
            .AsNoTracking().ToListAsync();

        var selected = string.IsNullOrWhiteSpace(objectCode)
            ? (menus.FirstOrDefault()?.ObjectCode ?? "")
            : objectCode.Trim();

        var accesses = string.IsNullOrEmpty(selected)
            ? new List<SysAccess>()
            : await db.SysAccesses
                .Where(a => a.ObjectCode == selected)
                .OrderBy(a => a.GroupCode)
                .AsNoTracking().ToListAsync();

        return (menus, selected, accesses);
    }

    // ===== 7 & 8. Sys_User/ShowPopupChangePassword & CheckOld =====
    public async Task<(bool ok, string msg)> AdminChangePasswordAsync(string usercode, string newPass, string confirmPass, string actor = "admin")
    {
        if (string.IsNullOrWhiteSpace(usercode))
            return (false, "Mã người dùng không được trống!");
        if (string.IsNullOrWhiteSpace(newPass) || newPass.Trim().Length < 6)
            return (false, $"{TurboBErrors.SysUserInvalidPasswordNew}: Mật khẩu mới phải >= 6 ký tự!");
        if (newPass.Trim() != (confirmPass ?? "").Trim())
            return (false, $"{TurboBErrors.SysUserInvalidPasswordNew}: Nhập lại mật khẩu không đúng, xin vui lòng nhập lại!");

        var uc = usercode.Trim();
        var user = await db.SysUserAccounts.FirstOrDefaultAsync(u => u.UserCode == uc);
        if (user == null)
            return (false, $"Mã người dùng '{uc}' không có trong hệ thống!");

        user.UserPasswordHash = TurboBService.HashPassword(newPass.Trim());
        user.LogLUDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        user.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, "Đổi mật khẩu thành công!");
    }

    public async Task<(bool ok, string msg)> ChangePasswordCheckOldAsync(string usercode, string oldPass, string newPass, string confirmPass, string actor = "admin")
    {
        if (string.IsNullOrWhiteSpace(usercode))
            return (false, "Mã người dùng không được trống!");
        if (string.IsNullOrWhiteSpace(oldPass))
            return (false, $"{TurboBErrors.SysUserInvalidPasswordOld}: Mật khẩu cũ không được trống!");
        if (string.IsNullOrWhiteSpace(newPass) || newPass.Trim().Length < 6)
            return (false, $"{TurboBErrors.SysUserInvalidPasswordNew}: Mật khẩu mới phải >= 6 ký tự!");
        if (newPass.Trim() != (confirmPass ?? "").Trim())
            return (false, $"{TurboBErrors.SysUserInvalidPasswordNew}: Nhập lại mật khẩu không đúng, xin vui lòng nhập lại!");

        var uc = usercode.Trim();
        var user = await db.SysUserAccounts.FirstOrDefaultAsync(u => u.UserCode == uc);
        if (user == null)
            return (false, $"Mã người dùng '{uc}' không có trong hệ thống!");

        if (!TurboBService.VerifyPassword(oldPass, user.UserPasswordHash))
            return (false, $"{TurboBErrors.SysUserInvalidPasswordOld}: Mật khẩu cũ không đúng!");

        user.UserPasswordHash = TurboBService.HashPassword(newPass.Trim());
        user.LogLUDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        user.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, "Đổi mật khẩu thành công!");
    }

    // ===== 9. Map_UserInNotifyType/BindDataMap_UserInNotifyType =====
    public async Task<(List<MstNotifyType> notifyTypes, List<MstManageNotify> users, List<MapUserInNotifyType> mappings)> GetMapUserInNotifyTypeAsync(
        string? qUser = null, string? notifyType = null)
    {
        var ntQuery = db.MstNotifyTypes.AsQueryable();
        if (!string.IsNullOrWhiteSpace(notifyType))
        {
            var nt = notifyType.Trim();
            ntQuery = ntQuery.Where(x => x.NotifyType == nt);
        }
        var notifyTypes = await ntQuery.OrderBy(x => x.Id).AsNoTracking().ToListAsync();

        var userQuery = db.MstManageNotifies.AsQueryable();
        if (!string.IsNullOrWhiteSpace(qUser))
        {
            var p = $"%{qUser.Trim()}%";
            userQuery = userQuery.Where(u => EF.Functions.Like(u.UserCode, p) || EF.Functions.Like(u.UserName, p));
        }
        var users = await userQuery.OrderBy(u => u.UserCode).AsNoTracking().ToListAsync();

        var userCodes = users.Select(u => u.UserCode).ToList();
        var mappings = await db.MapUserInNotifyTypes
            .AsNoTracking()
            .Where(m => userCodes.Contains(m.UserCode))
            .ToListAsync();

        return (notifyTypes, users, mappings);
    }

    public async Task<(bool ok, string msg, int savedCount)> SaveMapUserInNotifyTypeAsync(List<MapUserNotifyInput> items, string actor = "admin")
    {
        if (items == null || items.Count == 0)
            return (false, $"{TurboBWave2Errors.MapUserInNotifyTypeInvalid}: Không có dữ liệu phân quyền thông báo.", 0);

        var nowStr = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        var count = 0;
        foreach (var row in items)
        {
            if (string.IsNullOrWhiteSpace(row.UserCode) || string.IsNullOrWhiteSpace(row.NotifyType)) continue;
            var uc = row.UserCode.Trim();
            var nt = row.NotifyType.Trim();
            var fn = row.FlagNotify == "1" ? "1" : "0";

            var existing = await db.MapUserInNotifyTypes.FirstOrDefaultAsync(x => x.UserCode == uc && x.NotifyType == nt);
            if (existing == null)
            {
                db.MapUserInNotifyTypes.Add(new MapUserInNotifyType
                {
                    UserCode = uc,
                    NotifyType = nt,
                    FlagNotify = fn,
                    LogLUDTimeUTC = nowStr,
                    LogLUBy = actor
                });
            }
            else
            {
                existing.FlagNotify = fn;
                existing.LogLUDTimeUTC = nowStr;
                existing.LogLUBy = actor;
            }
            count++;
        }

        await db.SaveChangesAsync();
        return (true, $"Đã lưu {count} phân quyền nhận thông báo.", count);
    }

    public async Task<(bool ok, string msg, MstNotifyType? item)> CreateNotifyTypeAsync(MstNotifyType item, string actor = "admin")
    {
        if (string.IsNullOrWhiteSpace(item.NotifyType) || string.IsNullOrWhiteSpace(item.NotifyDesc))
            return (false, "Cần nhập NotifyType và NotifyDesc.", null);

        item.NotifyType = item.NotifyType.Trim();
        item.NotifyDesc = item.NotifyDesc.Trim();
        item.DefaultActive = item.DefaultActive == "0" ? "0" : "1";
        item.LogLUDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        item.LogLUBy = actor;

        if (await db.MstNotifyTypes.AnyAsync(x => x.NotifyType == item.NotifyType))
            return (false, $"NotifyType '{item.NotifyType}' đã tồn tại.", null);

        db.MstNotifyTypes.Add(item);
        await db.SaveChangesAsync();
        return (true, "Đã thêm loại thông báo.", item);
    }

    public async Task<(bool ok, string msg, MstNotifyType? item)> UpdateNotifyTypeAsync(string notifyType, MstNotifyTypePatch patch, string actor = "admin")
    {
        var nt = notifyType.Trim();
        var item = await db.MstNotifyTypes.FirstOrDefaultAsync(x => x.NotifyType == nt);
        if (item == null) return (false, $"Không tìm thấy loại thông báo '{nt}'.", null);

        if (patch.NotifyDesc != null) item.NotifyDesc = patch.NotifyDesc.Trim();
        if (patch.DefaultActive != null) item.DefaultActive = patch.DefaultActive == "0" ? "0" : "1";
        item.LogLUDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        item.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, "Đã cập nhật loại thông báo.", item);
    }

    // ===== 10. Notify_Notify/LoadData_NotifyDtl =====
    public async Task<List<NotifyNotifyDtl>> GetNotifyDtlsAsync(string? userCode = null, string? flagRead = null, string? q = null)
    {
        var query = db.NotifyNotifyDtls.Where(x => x.FlagActive == "1");
        if (!string.IsNullOrWhiteSpace(userCode))
        {
            var uc = userCode.Trim();
            query = query.Where(x => x.UserCode == uc);
        }
        if (!string.IsNullOrWhiteSpace(flagRead))
        {
            var fr = flagRead.Trim();
            query = query.Where(x => x.FlagRead == fr);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var p = $"%{q.Trim()}%";
            query = query.Where(x => EF.Functions.Like(x.NotifyNo, p) || EF.Functions.Like(x.NnNotifyDesc, p));
        }
        return await query.OrderByDescending(x => x.Id).AsNoTracking().ToListAsync();
    }

    public Task<NotifyNotifyDtl?> GetNotifyDtlByIdAsync(int id)
        => db.NotifyNotifyDtls.FirstOrDefaultAsync(x => x.Id == id);

    public async Task<(bool ok, string msg, NotifyNotifyDtl? item)> CreateNotifyDtlAsync(NotifyNotifyDtl item, string actor = "admin")
    {
        if (string.IsNullOrWhiteSpace(item.NotifyNo) || string.IsNullOrWhiteSpace(item.NnNotifyDesc))
            return (false, "Cần nhập NotifyNo và nội dung thông báo.", null);

        item.NotifyNo = item.NotifyNo.Trim();
        item.UserCode = string.IsNullOrWhiteSpace(item.UserCode) ? "admin@dongdo.vn" : item.UserCode.Trim();
        item.FlagRead = item.FlagRead == "1" ? "1" : "0";
        item.FlagActive = item.FlagActive == "0" ? "0" : "1";
        var nowStr = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        item.CreateDTimeUTC = string.IsNullOrWhiteSpace(item.CreateDTimeUTC) ? nowStr : item.CreateDTimeUTC.Trim();
        item.CreateBy = string.IsNullOrWhiteSpace(item.CreateBy) ? actor : item.CreateBy.Trim();
        item.LogLUDTimeUTC = nowStr;
        item.LogLUBy = actor;

        if (await db.NotifyNotifyDtls.AnyAsync(x => x.NotifyNo == item.NotifyNo && x.UserCode == item.UserCode))
            return (false, $"{TurboBWave2Errors.NotifyDtlExist}: Thông báo '{item.NotifyNo}' cho '{item.UserCode}' đã tồn tại.", null);

        db.NotifyNotifyDtls.Add(item);
        await db.SaveChangesAsync();
        return (true, "Đã tạo thông báo.", item);
    }

    public async Task<(bool ok, string msg, int updatedCount)> MarkNotifyReadAsync(
        List<(string notifyNo, string flagRead)> items, string? userCode = null, string actor = "admin")
    {
        if (items == null || items.Count == 0)
            return (false, "Chưa chọn thông báo.", 0);

        var nowStr = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        var count = 0;
        foreach (var (no, fr) in items)
        {
            if (string.IsNullOrWhiteSpace(no)) continue;
            var nn = no.Trim();
            var q = db.NotifyNotifyDtls.Where(x => x.NotifyNo == nn);
            if (!string.IsNullOrWhiteSpace(userCode))
            {
                var uc = userCode.Trim();
                q = q.Where(x => x.UserCode == uc);
            }
            var rows = await q.ToListAsync();
            foreach (var row in rows)
            {
                row.FlagRead = fr == "1" ? "1" : "0";
                row.LogLUDTimeUTC = nowStr;
                row.LogLUBy = actor;
                count++;
            }
        }

        await db.SaveChangesAsync();
        if (count == 0)
            return (false, $"{TurboBWave2Errors.NotifyDtlNotFound}: Không tìm thấy thông báo cần cập nhật.", 0);
        return (true, $"Đã cập nhật trạng thái đọc cho {count} thông báo.", count);
    }

    public async Task<(bool ok, string msg, NotifyNotifyDtl? item)> UpdateNotifyDtlAsync(int id, NotifyNotifyDtlPatch patch, string actor = "admin")
    {
        var item = await db.NotifyNotifyDtls.FirstOrDefaultAsync(x => x.Id == id);
        if (item == null) return (false, $"{TurboBWave2Errors.NotifyDtlNotFound}: Không tìm thấy thông báo Id={id}.", null);

        if (patch.FlagRead != null) item.FlagRead = patch.FlagRead == "1" ? "1" : "0";
        if (patch.FlagActive != null) item.FlagActive = patch.FlagActive == "0" ? "0" : "1";
        if (patch.NnNotifyDesc != null) item.NnNotifyDesc = patch.NnNotifyDesc.Trim();
        if (patch.NnEffDateStart != null) item.NnEffDateStart = patch.NnEffDateStart.Trim();
        if (patch.NnEffDateEnd != null) item.NnEffDateEnd = patch.NnEffDateEnd.Trim();
        item.LogLUDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        item.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, "Đã cập nhật thông báo.", item);
    }

    // ===== 11. Notification/Setting =====
    public async Task<UserNotificationSetting> GetNotificationSettingAsync(string? userCode = null)
    {
        var uc = string.IsNullOrWhiteSpace(userCode) ? "admin@dongdo.vn" : userCode.Trim();
        var setting = await db.UserNotificationSettings
            .Include(s => s.Items)
            .FirstOrDefaultAsync(s => s.UserCode == uc);

        if (setting == null)
        {
            setting = new UserNotificationSetting
            {
                UserCode = uc,
                UserId = 1001,
                NetworkId = "NET01",
                Sound = true,
                Popup = true,
                LogLUDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"),
                LogLUBy = "system",
                Items = new List<UserNotificationSettingItem>
                {
                    new() { SolutionCode = "HDDT", SolutionName = "Hóa đơn điện tử T-VAN", TypeCode = "INVOICE_SIGN", Description = "Thông báo khi phát hành / ký số hóa đơn", Enable = true },
                    new() { SolutionCode = "TVAN_TCT", SolutionName = "Truyền nhận Tổng cục Thuế", TypeCode = "TCT_CALLBACK", Description = "Thông báo kết quả tiếp nhận từ TCT", Enable = true },
                    new() { SolutionCode = "System", SolutionName = "Bảo trì & Nâng cấp hệ thống", TypeCode = "SYS_MAINT", Description = "Thông báo bảo trì định kỳ", Enable = true }
                }
            };
            db.UserNotificationSettings.Add(setting);
            await db.SaveChangesAsync();
        }
        return setting;
    }

    public async Task<(bool ok, string msg, UserNotificationSetting setting)> SaveNotificationSettingAsync(
        string? userCode, NotificationSettingSaveInput input, string actor = "admin")
    {
        var setting = await GetNotificationSettingAsync(userCode);
        if (input.Sound.HasValue) setting.Sound = input.Sound.Value;
        if (input.Popup.HasValue) setting.Popup = input.Popup.Value;
        if (input.UserId.HasValue) setting.UserId = input.UserId.Value;
        if (input.NetworkId != null) setting.NetworkId = input.NetworkId.Trim();

        if (input.Items != null)
        {
            foreach (var it in input.Items)
            {
                if (string.IsNullOrWhiteSpace(it.SolutionCode)) continue;
                var sc = it.SolutionCode.Trim();
                var tc = it.TypeCode?.Trim() ?? "";
                var existing = setting.Items.FirstOrDefault(x =>
                    string.Equals(x.SolutionCode, sc, StringComparison.Ordinal) &&
                    (string.IsNullOrEmpty(tc) || string.Equals(x.TypeCode, tc, StringComparison.Ordinal)));

                if (existing != null)
                {
                    existing.Enable = it.Enable;
                    if (!string.IsNullOrWhiteSpace(it.SolutionName)) existing.SolutionName = it.SolutionName.Trim();
                    if (it.Description != null) existing.Description = it.Description.Trim();
                }
                else
                {
                    setting.Items.Add(new UserNotificationSettingItem
                    {
                        SolutionCode = sc,
                        SolutionName = string.IsNullOrWhiteSpace(it.SolutionName) ? sc : it.SolutionName.Trim(),
                        TypeCode = string.IsNullOrWhiteSpace(tc) ? sc.ToUpperInvariant() : tc,
                        Description = it.Description?.Trim(),
                        Enable = it.Enable
                    });
                }
            }
        }

        setting.LogLUDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        setting.LogLUBy = actor;
        await db.SaveChangesAsync();
        return (true, "Cập nhật cấu hình thông báo thành công!", setting);
    }

    // ===== 12. Dashboard/DashboardSummary =====
    public async Task<(List<RptInvoiceForDashboard> rows, RptInvoiceForDashboard? licenseRow, List<Nnt> nnts)> GetDashboardSummaryAsync(string? mst = null)
    {
        var nnts = await db.Nnts.AsNoTracking().OrderBy(n => n.Mst).ToListAsync();
        var targetMst = string.IsNullOrWhiteSpace(mst)
            ? (nnts.FirstOrDefault()?.Mst ?? "0101243150")
            : mst.Trim();

        var rows = await db.RptInvoiceForDashboards
            .Where(r => r.MST == targetMst)
            .OrderBy(r => r.Id)
            .AsNoTracking().ToListAsync();

        // Nếu MST chưa có dòng trong RptInvoiceForDashboards thì tổng hợp trực tiếp từ bảng Invoices
        if (rows.Count == 0)
        {
            var nnt = nnts.FirstOrDefault(n => n.Mst == targetMst);
            var nntId = nnt?.Id ?? 0;
            var invs = nntId > 0
                ? await db.Invoices.AsNoTracking().Where(i => i.NntId == nntId).ToListAsync()
                : new List<Invoice>();

            var today = DateTime.Today;
            var monthStart = new DateTime(today.Year, today.Month, 1);
            var quarterStart = new DateTime(today.Year, ((today.Month - 1) / 3) * 3 + 1, 1);
            var yearStart = new DateTime(today.Year, 1, 1);

            decimal SumTotal(IEnumerable<Invoice> src) => src.Sum(i => i.TotalValPmt > 0 ? i.TotalValPmt : i.Total);

            var dayInvs = invs.Where(i => i.IssuedDate.Date == today).ToList();
            var monthInvs = invs.Where(i => i.IssuedDate.Date >= monthStart && i.IssuedDate.Date <= today).ToList();
            var quarterInvs = invs.Where(i => i.IssuedDate.Date >= quarterStart && i.IssuedDate.Date <= today).ToList();
            var yearInvs = invs.Where(i => i.IssuedDate.Date >= yearStart && i.IssuedDate.Date <= today).ToList();

            var totalQtyUsed = invs.Count(i => i.Status == InvoiceStatus.Accepted);
            var totalQtyCancel = invs.Count(i => i.Status == InvoiceStatus.Cancelled);
            var totalQtyIssued = 1000;
            rows = new List<RptInvoiceForDashboard>
            {
                new() { MST = targetMst, ReportType = "InvoiceInvoiceDate", TotalQtyInvoice = dayInvs.Count, TotalAmontAfterVAT = SumTotal(dayInvs), TotalQty = 1000, TotalQtyIssued = totalQtyIssued, TotalQtyUsed = totalQtyUsed, TotalQtyCancel = totalQtyCancel, QtyRemain = Math.Max(0, totalQtyIssued - totalQtyUsed - totalQtyCancel) },
                new() { MST = targetMst, ReportType = "InvoiceInvoiceMonth", TotalQtyInvoice = monthInvs.Count, TotalAmontAfterVAT = SumTotal(monthInvs) },
                new() { MST = targetMst, ReportType = "InvoiceInvoiceQuarter", TotalQtyInvoice = quarterInvs.Count, TotalAmontAfterVAT = SumTotal(quarterInvs) },
                new() { MST = targetMst, ReportType = "InvoiceInvoiceYear", TotalQtyInvoice = yearInvs.Count, TotalAmontAfterVAT = SumTotal(yearInvs) },
                new() { MST = targetMst, ReportType = "InvoiceCreateDate", TotalQtyInvoice = invs.Count(i => i.CreatedAt.Date == today) },
                new() { MST = targetMst, ReportType = "InvoicePending", TotalQtyInvoice = invs.Count(i => i.Status == InvoiceStatus.Draft) }
            };
        }

        var licenseRow = rows.FirstOrDefault(r => r.TotalQty > 0 || r.TotalQtyIssued > 0) ?? rows.FirstOrDefault();
        return (rows, licenseRow, nnts);
    }

    public async Task<(bool ok, string msg, RptInvoiceForDashboard? item)> UpsertDashboardMetricAsync(RptInvoiceForDashboard item)
    {
        if (string.IsNullOrWhiteSpace(item.MST) || string.IsNullOrWhiteSpace(item.ReportType))
            return (false, "Cần nhập MST và ReportType.", null);

        var mst = item.MST.Trim();
        var rt = item.ReportType.Trim();
        var existing = await db.RptInvoiceForDashboards.FirstOrDefaultAsync(x => x.MST == mst && x.ReportType == rt);
        if (existing == null)
        {
            item.MST = mst;
            item.ReportType = rt;
            db.RptInvoiceForDashboards.Add(item);
            await db.SaveChangesAsync();
            return (true, "Đã tạo chỉ số Dashboard.", item);
        }

        existing.TotalAmontAfterVAT = item.TotalAmontAfterVAT;
        existing.TotalQtyInvoice = item.TotalQtyInvoice;
        existing.TotalQty = item.TotalQty;
        existing.TotalQtyIssued = item.TotalQtyIssued;
        existing.TotalQtyUsed = item.TotalQtyUsed;
        existing.TotalQtyCancel = item.TotalQtyCancel;
        existing.QtyRemain = item.QtyRemain;
        await db.SaveChangesAsync();
        return (true, "Đã cập nhật chỉ số Dashboard.", existing);
    }

    public async Task<(bool ok, string msg, RptInvoiceForDashboard? item)> UpdateDashboardMetricAsync(int id, RptDashboardPatch patch)
    {
        var item = await db.RptInvoiceForDashboards.FirstOrDefaultAsync(x => x.Id == id);
        if (item == null) return (false, $"Không tìm thấy chỉ số Dashboard Id={id}.", null);

        if (patch.TotalAmontAfterVAT.HasValue) item.TotalAmontAfterVAT = patch.TotalAmontAfterVAT.Value;
        if (patch.TotalQtyInvoice.HasValue) item.TotalQtyInvoice = patch.TotalQtyInvoice.Value;
        if (patch.TotalQty.HasValue) item.TotalQty = patch.TotalQty.Value;
        if (patch.TotalQtyIssued.HasValue) item.TotalQtyIssued = patch.TotalQtyIssued.Value;
        if (patch.TotalQtyUsed.HasValue) item.TotalQtyUsed = patch.TotalQtyUsed.Value;
        if (patch.TotalQtyCancel.HasValue) item.TotalQtyCancel = patch.TotalQtyCancel.Value;
        if (patch.QtyRemain.HasValue) item.QtyRemain = patch.QtyRemain.Value;
        await db.SaveChangesAsync();
        return (true, "Đã cập nhật chỉ số Dashboard.", item);
    }
}
