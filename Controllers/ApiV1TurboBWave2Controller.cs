using Microsoft.AspNetCore.Mvc;
using MiniTVAN.Models;
using MiniTVAN.Services;

namespace MiniTVAN.Controllers;

/// <summary>
/// API v1 cho 12 màn port 1:1 Turbo-B Wave 2 (trả đủ cột GET/POST/PUT, partial-safe, không wipe cột khi omit).
/// </summary>
[ApiController]
[Microsoft.AspNetCore.Authorization.Authorize]
[Route("api/v1")]
[Produces("application/json")]
public class ApiV1TurboBWave2Controller(ITurboBWave2Service w2) : ControllerBase
{
    // ===== 1 & 5. Mst_NNT/ListNNT & LoadData/LoadMst_NNT =====
    [HttpGet("mst-nnt/list")]
    public async Task<IActionResult> ListNnt(
        [FromQuery] string? dlcode = null, [FromQuery] string? mst = null, [FromQuery] string? nntfullname = null,
        [FromQuery] string? contactemail = null, [FromQuery] string? contactphone = null, [FromQuery] string? flagactive = null)
    {
        var (items, dealers) = await w2.SearchNntListAsync(dlcode, mst, nntfullname, contactemail, contactphone, flagactive);
        return Ok(new { ok = true, itemsCount = items.Count, items, dealers });
    }

    [HttpGet("loaddata/mst-nnt")]
    public async Task<IActionResult> LoadMstNnt([FromQuery] string? dlcode = null, [FromQuery] string? mst = null, [FromQuery] string? flagactive = "1")
        => Ok(await w2.LoadMstNntAsync(dlcode, mst, flagactive));

    // ===== 2 & 3. Mst_NNT/StopService & Mst_NNT/CKS =====
    [HttpGet("mst-nnt/stop-service")]
    public async Task<IActionResult> GetStopRequests([FromQuery] string? mst = null)
        => Ok((await w2.GetStopRequestsAsync(mst)).Select(ToStopDto));

    [HttpGet("mst-nnt/stop-service/{id:int}")]
    public async Task<IActionResult> GetStopRequest(int id)
    {
        var req = await w2.GetStopRequestByIdAsync(id);
        return req == null ? NotFound(new { error = $"Không tìm thấy hồ sơ ngừng dịch vụ Id={id}." }) : Ok(ToStopDto(req));
    }

    [HttpPost("mst-nnt/stop-service")]
    public async Task<IActionResult> CreateStopRequest([FromBody] StopServiceReq r)
    {
        var (ok, msg, item) = await w2.CreateStopRequestAsync(r.MST ?? "", r.ServiceStopReason ?? "1", r.ServiceStopDetails ?? "", r.ReqStopDate, "api");
        return ok ? Ok(new { ok = true, msg, item = ToStopDto(item!) }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPost("mst-nnt/stop-service/cks-submit")]
    public async Task<IActionResult> SignAndSubmitStopService([FromBody] StopServiceSignReq r)
    {
        var (ok, msg, item) = await w2.SignAndSubmitStopServiceAsync(r.MST ?? "", r.ServiceStopReason ?? "1", r.ServiceStopDetails ?? "", r.ContentSigned, r.SignatureSerial, "api");
        return ok ? Ok(new { ok = true, msg, item = ToStopDto(item!) }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPut("mst-nnt/stop-service/{id:int}")]
    public async Task<IActionResult> UpdateStopRequest(int id, [FromBody] NntServiceStopPatch patch)
    {
        var (ok, msg, item) = await w2.UpdateStopRequestAsync(id, patch, "api");
        if (!ok) return msg.Contains("Không tìm thấy") ? NotFound(new { ok = false, error = msg }) : BadRequest(new { ok = false, error = msg });
        return Ok(new { ok = true, msg, item = ToStopDto(item!) });
    }

    // ===== 4. Mst_GuiTongHop/ShowModalLogTruyenNhan =====
    [HttpGet("mst-guitonghop/log-truyen-nhan")]
    public async Task<IActionResult> GetLogTruyenNhan(
        [FromQuery] string? lkdLieu = null, [FromQuery] string? kdLieu = null, [FromQuery] string? bslThu = null, [FromQuery] string? orgID = null)
        => Ok((await w2.GetGuiTongHopInfosAsync(lkdLieu, kdLieu, bslThu, orgID)).Select(ToLogDto));

    [HttpGet("mst-guitonghop/log-truyen-nhan/{id:int}")]
    public async Task<IActionResult> GetLogTruyenNhanById(int id)
    {
        var item = await w2.GetGuiTongHopInfoByIdAsync(id);
        return item == null ? NotFound(new { error = $"Không tìm thấy log Id={id}." }) : Ok(ToLogDto(item));
    }

    [HttpPost("mst-guitonghop/log-truyen-nhan")]
    public async Task<IActionResult> CreateLogTruyenNhan([FromBody] GuiTongHopInfoReq r)
    {
        var (ok, msg, item) = await w2.CreateGuiTongHopInfoAsync(new MstGuiTongHopInfo
        {
            LKDLieu = r.LKDLieu ?? "N",
            KDLieu = r.KDLieu ?? "",
            BSLThu = r.BSLThu ?? "0",
            NntOrgID = r.OrgID,
            MessageSentCode = r.MessageSentCode ?? "",
            XMLFilePath = r.XMLFilePath,
            MessageTCTNCode = r.MessageTCTNCode,
            XMLTCTNPath = r.XMLTCTNPath,
            MessageStatus = r.MessageStatus ?? "SENT",
            MessageTCTCode = r.MessageTCTCode,
            MessageReplyCode = r.MessageReplyCode,
            ReplyXMLPath = r.ReplyXMLPath,
            Remark = r.Remark
        }, "api");
        return ok ? Ok(new { ok = true, msg, item = ToLogDto(item!) }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPut("mst-guitonghop/log-truyen-nhan/{id:int}")]
    public async Task<IActionResult> UpdateLogTruyenNhan(int id, [FromBody] MstGuiTongHopInfoPatch patch)
    {
        var (ok, msg, item) = await w2.UpdateGuiTongHopInfoAsync(id, patch, "api");
        if (!ok) return NotFound(new { ok = false, error = msg });
        return Ok(new { ok = true, msg, item = ToLogDto(item!) });
    }

    // ===== 6. Sys_Access/ShowDetailData =====
    [HttpGet("sys-access/detail/{objectCode}")]
    public async Task<IActionResult> GetSysAccessDetail(string objectCode)
    {
        var (_, selected, accesses) = await w2.GetSysAccessDetailAsync(objectCode);
        return Ok(new { objectCode = selected, totalRow = accesses.Count, groups = accesses.Select(a => new { a.GroupCode, a.ObjectCode, a.LogLUDTimeUTC, a.LogLUBy }) });
    }

    // ===== 7 & 8. Sys_User/ShowPopupChangePassword & CheckOld =====
    [HttpPost("sys-users/admin-change-password")]
    public async Task<IActionResult> AdminChangePassword([FromBody] AdminChangePassReq r)
    {
        var (ok, msg) = await w2.AdminChangePasswordAsync(r.UserCode ?? "", r.PassNew ?? "", r.ConfPass ?? "", "api");
        return ok ? Ok(new { ok = true, msg }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPost("sys-users/change-password-check-old")]
    public async Task<IActionResult> ChangePasswordCheckOld([FromBody] CheckOldChangePassReq r)
    {
        var (ok, msg) = await w2.ChangePasswordCheckOldAsync(r.UserCode ?? "", r.PassOld ?? "", r.PassNew ?? "", r.ConfPass ?? "", "api");
        return ok ? Ok(new { ok = true, msg }) : BadRequest(new { ok = false, error = msg });
    }

    // ===== 9. Map_UserInNotifyType =====
    [HttpGet("map-user-notify")]
    public async Task<IActionResult> GetMapUserNotify([FromQuery] string? q = null, [FromQuery] string? notifyType = null)
    {
        var (notifyTypes, users, mappings) = await w2.GetMapUserInNotifyTypeAsync(q, notifyType);
        return Ok(new { notifyTypes, users, mappings });
    }

    [HttpPost("map-user-notify")]
    public async Task<IActionResult> SaveMapUserNotify([FromBody] List<MapUserNotifyInput> items)
    {
        var (ok, msg, savedCount) = await w2.SaveMapUserInNotifyTypeAsync(items, "api");
        return ok ? Ok(new { ok = true, msg, savedCount }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPost("notify-types")]
    public async Task<IActionResult> CreateNotifyType([FromBody] NotifyTypeReq r)
    {
        var (ok, msg, item) = await w2.CreateNotifyTypeAsync(new MstNotifyType
        {
            NotifyType = r.NotifyType ?? "",
            NotifyDesc = r.NotifyDesc ?? "",
            DefaultActive = r.DefaultActive ?? "1"
        }, "api");
        return ok ? Ok(new { ok = true, msg, item }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPut("notify-types/{notifyType}")]
    public async Task<IActionResult> UpdateNotifyType(string notifyType, [FromBody] MstNotifyTypePatch patch)
    {
        var (ok, msg, item) = await w2.UpdateNotifyTypeAsync(notifyType, patch, "api");
        if (!ok) return NotFound(new { ok = false, error = msg });
        return Ok(new { ok = true, msg, item });
    }

    // ===== 10. Notify_Notify/LoadData_NotifyDtl =====
    [HttpGet("notify-dtls")]
    public async Task<IActionResult> GetNotifyDtls([FromQuery] string? userCode = null, [FromQuery] string? flagRead = null, [FromQuery] string? q = null)
        => Ok((await w2.GetNotifyDtlsAsync(userCode, flagRead, q)).Select(ToNotifyDtlDto));

    [HttpGet("notify-dtls/{id:int}")]
    public async Task<IActionResult> GetNotifyDtl(int id)
    {
        var item = await w2.GetNotifyDtlByIdAsync(id);
        return item == null ? NotFound(new { error = $"Không tìm thấy thông báo Id={id}." }) : Ok(ToNotifyDtlDto(item));
    }

    [HttpPost("notify-dtls")]
    public async Task<IActionResult> CreateNotifyDtl([FromBody] NotifyDtlReq r)
    {
        var (ok, msg, item) = await w2.CreateNotifyDtlAsync(new NotifyNotifyDtl
        {
            NotifyNo = r.NotifyNo ?? "",
            UserCode = r.UserCode ?? "admin@dongdo.vn",
            FlagRead = r.FlagRead ?? "0",
            FlagActive = r.FlagActive ?? "1",
            NnNotifyDesc = r.NnNotifyDesc ?? "",
            NnEffDateStart = r.NnEffDateStart,
            NnEffDateEnd = r.NnEffDateEnd
        }, "api");
        return ok ? Ok(new { ok = true, msg, item = ToNotifyDtlDto(item!) }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPut("notify-dtls/{id:int}")]
    public async Task<IActionResult> UpdateNotifyDtl(int id, [FromBody] NotifyNotifyDtlPatch patch)
    {
        var (ok, msg, item) = await w2.UpdateNotifyDtlAsync(id, patch, "api");
        if (!ok) return NotFound(new { ok = false, error = msg });
        return Ok(new { ok = true, msg, item = ToNotifyDtlDto(item!) });
    }

    [HttpPost("notify-dtls/mark-read")]
    public async Task<IActionResult> MarkNotifyRead([FromBody] List<MarkNotifyReadReq> items)
    {
        var tuples = items.Select(x => (x.NotifyNo ?? "", x.FlagRead ?? "1")).ToList();
        var (ok, msg, updatedCount) = await w2.MarkNotifyReadAsync(tuples, null, "api");
        return ok ? Ok(new { ok = true, msg, updatedCount }) : BadRequest(new { ok = false, error = msg });
    }

    // ===== 11. Notification/Setting =====
    [HttpGet("notification/setting")]
    public async Task<IActionResult> GetNotificationSetting([FromQuery] string? userCode = null)
    {
        var s = await w2.GetNotificationSettingAsync(userCode);
        return Ok(ToSettingDto(s));
    }

    [HttpPut("notification/setting")]
    public async Task<IActionResult> SaveNotificationSetting([FromQuery] string? userCode, [FromBody] NotificationSettingSaveInput input)
    {
        var (ok, msg, setting) = await w2.SaveNotificationSettingAsync(userCode, input, "api");
        return ok ? Ok(new { ok = true, msg, setting = ToSettingDto(setting) }) : BadRequest(new { ok = false, error = msg });
    }

    // ===== 12. Dashboard/DashboardSummary =====
    [HttpGet("dashboard/summary")]
    public async Task<IActionResult> GetDashboardSummary([FromQuery] string? mst = null)
    {
        var (rows, licenseRow, _) = await w2.GetDashboardSummaryAsync(mst);
        return Ok(new { mst = mst ?? licenseRow?.MST ?? "0101243150", rows = rows.Select(ToDashDto), license = licenseRow == null ? null : ToDashDto(licenseRow) });
    }

    [HttpPost("dashboard/summary")]
    public async Task<IActionResult> UpsertDashboardMetric([FromBody] DashboardMetricReq r)
    {
        var (ok, msg, item) = await w2.UpsertDashboardMetricAsync(new RptInvoiceForDashboard
        {
            MST = r.MST ?? "",
            ReportType = r.ReportType ?? "",
            TotalAmontAfterVAT = r.TotalAmontAfterVAT ?? 0m,
            TotalQtyInvoice = r.TotalQtyInvoice ?? 0,
            TotalQty = r.TotalQty ?? 0,
            TotalQtyIssued = r.TotalQtyIssued ?? 0,
            TotalQtyUsed = r.TotalQtyUsed ?? 0,
            TotalQtyCancel = r.TotalQtyCancel ?? 0,
            QtyRemain = r.QtyRemain ?? 0
        });
        return ok ? Ok(new { ok = true, msg, item = ToDashDto(item!) }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPut("dashboard/summary/{id:int}")]
    public async Task<IActionResult> UpdateDashboardMetric(int id, [FromBody] RptDashboardPatch patch)
    {
        var (ok, msg, item) = await w2.UpdateDashboardMetricAsync(id, patch);
        if (!ok) return NotFound(new { ok = false, error = msg });
        return Ok(new { ok = true, msg, item = ToDashDto(item!) });
    }

    private static object ToStopDto(NntServiceStopRequest x) => new
    {
        x.Id, x.MST, x.NNTFullName, x.GovTaxName, x.ServiceStopReason, x.ServiceStopDetails,
        x.ReqStopDate, x.XmlContent, x.ContentSigned, x.SignatureSerial, x.Status, x.LogLUDTimeUTC, x.LogLUBy
    };

    private static object ToLogDto(MstGuiTongHopInfo x) => new
    {
        x.Id, x.LKDLieu, x.KDLieu, x.BSLThu, OrgID = x.NntOrgID, x.MessageSentCode, x.XMLFilePath,
        x.MessageTCTNCode, x.XMLTCTNPath, x.MessageStatus, x.MessageTCTCode, x.MessageReplyCode,
        x.ReplyXMLPath, x.Remark, x.LogLUDTimeUTC, x.LogLUBy
    };

    private static object ToNotifyDtlDto(NotifyNotifyDtl x) => new
    {
        x.Id, x.NotifyNo, x.UserCode, x.CreateDTimeUTC, x.CreateBy, x.FlagRead, x.FlagActive,
        x.LogLUDTimeUTC, x.LogLUBy, x.NnNotifyDesc, x.NnEffDateStart, x.NnEffDateEnd
    };

    private static object ToSettingDto(UserNotificationSetting s) => new
    {
        s.Id, s.UserCode, s.UserId, s.NetworkId, s.Sound, s.Popup, s.LogLUDTimeUTC, s.LogLUBy,
        Items = s.Items.Select(i => new { i.Id, i.SolutionCode, i.SolutionName, i.TypeCode, i.Description, i.Enable })
    };

    private static object ToDashDto(RptInvoiceForDashboard r) => new
    {
        r.Id, r.MST, r.ReportType, r.TotalAmontAfterVAT, r.TotalQtyInvoice,
        r.TotalQty, r.TotalQtyIssued, r.TotalQtyUsed, r.TotalQtyCancel, r.QtyRemain
    };
}

public record StopServiceReq(string? MST, string? ServiceStopReason, string? ServiceStopDetails, string? ReqStopDate);
public record StopServiceSignReq(string? MST, string? ServiceStopReason, string? ServiceStopDetails, string? ContentSigned, string? SignatureSerial);
public record GuiTongHopInfoReq(string? LKDLieu, string? KDLieu, string? BSLThu, string? OrgID, string? MessageSentCode, string? XMLFilePath, string? MessageTCTNCode, string? XMLTCTNPath, string? MessageStatus, string? MessageTCTCode, string? MessageReplyCode, string? ReplyXMLPath, string? Remark);
public record AdminChangePassReq(string? UserCode, string? PassNew, string? ConfPass);
public record CheckOldChangePassReq(string? UserCode, string? PassOld, string? PassNew, string? ConfPass);
public record NotifyTypeReq(string? NotifyType, string? NotifyDesc, string? DefaultActive);
public record NotifyDtlReq(string? NotifyNo, string? UserCode, string? FlagRead, string? FlagActive, string? NnNotifyDesc, string? NnEffDateStart, string? NnEffDateEnd);
public record MarkNotifyReadReq(string? NotifyNo, string? FlagRead);
public record DashboardMetricReq(string? MST, string? ReportType, decimal? TotalAmontAfterVAT, int? TotalQtyInvoice, int? TotalQty, int? TotalQtyIssued, int? TotalQtyUsed, int? TotalQtyCancel, int? QtyRemain);
