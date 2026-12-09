using Microsoft.AspNetCore.Mvc;
using MiniTVAN.Models;
using MiniTVAN.Services;

namespace MiniTVAN.Controllers;

/// <summary>
/// API v1 cho 10 màn port 1:1 Turbo-B Wave 1 (trả đủ cột GET/POST/PUT, partial-safe, không wipe cột khi omit).
/// </summary>
[ApiController]
[Microsoft.AspNetCore.Authorization.Authorize]
[Route("api/v1")]
[Produces("application/json")]
public class ApiV1TurboBController(ITurboBService tb) : ControllerBase
{
    // ===== 1. Mst_GuiTongHop / BindData_InvoiceGTH =====
    [HttpGet("mst-guitonghop/invoice-gth")]
    public async Task<IActionResult> GetInvoiceGths(
        [FromQuery] string? lkdlieu = null, [FromQuery] string? kdlieu = null,
        [FromQuery] string? tThai = null, [FromQuery] string? mst = null, [FromQuery] string? q = null)
    {
        var (ok, msg, items, bslThu) = await tb.GetInvoiceGthAsync(lkdlieu, kdlieu, tThai, mst, q);
        if (!ok) return BadRequest(new { ok = false, error = msg });
        return Ok(new { ok = true, itemsCount = items.Count, bslThu, items = items.Select(ToGthDto) });
    }

    [HttpGet("mst-guitonghop/invoice-gth/{id:int}")]
    public async Task<IActionResult> GetInvoiceGth(int id)
    {
        var item = await tb.GetInvoiceGthByIdAsync(id);
        return item == null ? NotFound(new { error = TurboBErrors.GthNotFound }) : Ok(ToGthDto(item));
    }

    [HttpPost("mst-guitonghop/invoice-gth")]
    public async Task<IActionResult> CreateInvoiceGth([FromBody] InvoiceGthReq r)
    {
        var (ok, msg, item) = await tb.CreateInvoiceGthAsync(new InvoiceGthItem
        {
            Mst = r.Mst ?? "",
            LKDLieu = r.LKDLieu ?? "N",
            KDLieu = r.KDLieu ?? "",
            BSLThu = r.BSLThu ?? "0",
            InvoiceCode = r.InvoiceCode ?? "",
            Sign = r.Sign,
            FormNo = r.FormNo,
            InvoiceNo = r.InvoiceNo,
            InvoiceDateUTC = r.InvoiceDateUTC,
            CustomerNNTBuyerName = r.CustomerNNTBuyerName,
            CustomerNNTCode = r.CustomerNNTCode,
            CustomerMST = r.CustomerMST,
            IidtlSpecCode = r.IidtlSpecCode,
            IidtlSpecName = r.IidtlSpecName,
            IidtlUnitName = r.IidtlUnitName,
            IidtlQty = r.IidtlQty ?? 0m,
            TotalValInvoice = r.TotalValInvoice ?? 0m,
            VATDesc = r.VATDesc,
            TotalValVAT = r.TotalValVAT ?? 0m,
            TotalValPmt = r.TotalValPmt ?? 0m,
            TThai = r.TThai ?? "0",
            LHDCLQuan = r.LHDCLQuan,
            IiRefSign = r.IiRefSign,
            IiRefFormNo = r.IiRefFormNo,
            IiRefInvoiceNo = r.IiRefInvoiceNo,
            LKDLieuDC = r.LKDLieuDC,
            KDLieuDC = r.KDLieuDC,
            SoThongBao = r.SoThongBao,
            NgayThongBao = r.NgayThongBao,
            Remark = r.Remark
        });
        return ok ? Ok(new { ok = true, msg, item = ToGthDto(item!) }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPut("mst-guitonghop/invoice-gth/{id:int}")]
    public async Task<IActionResult> UpdateInvoiceGth(int id, [FromBody] InvoiceGthReq r)
    {
        var (ok, msg, item) = await tb.UpdateInvoiceGthAsync(id, new InvoiceGthPatch
        {
            Mst = r.Mst,
            LKDLieu = r.LKDLieu,
            KDLieu = r.KDLieu,
            BSLThu = r.BSLThu,
            Sign = r.Sign,
            FormNo = r.FormNo,
            InvoiceNo = r.InvoiceNo,
            InvoiceDateUTC = r.InvoiceDateUTC,
            CustomerNNTBuyerName = r.CustomerNNTBuyerName,
            CustomerNNTCode = r.CustomerNNTCode,
            CustomerMST = r.CustomerMST,
            IidtlSpecCode = r.IidtlSpecCode,
            IidtlSpecName = r.IidtlSpecName,
            IidtlUnitName = r.IidtlUnitName,
            IidtlQty = r.IidtlQty,
            TotalValInvoice = r.TotalValInvoice,
            VATDesc = r.VATDesc,
            TotalValVAT = r.TotalValVAT,
            TotalValPmt = r.TotalValPmt,
            TThai = r.TThai,
            LHDCLQuan = r.LHDCLQuan,
            IiRefSign = r.IiRefSign,
            IiRefFormNo = r.IiRefFormNo,
            IiRefInvoiceNo = r.IiRefInvoiceNo,
            LKDLieuDC = r.LKDLieuDC,
            KDLieuDC = r.KDLieuDC,
            SoThongBao = r.SoThongBao,
            NgayThongBao = r.NgayThongBao,
            Remark = r.Remark
        });
        if (!ok && msg.Contains(TurboBErrors.GthNotFound)) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok = true, msg, item = ToGthDto(item!) }) : BadRequest(new { ok = false, error = msg });
    }

    // ===== 2. Sys_User / ChangePassword =====
    [HttpGet("sys-users")]
    public async Task<IActionResult> GetSysUsers([FromQuery] string? flagActive = null, [FromQuery] string? q = null)
        => Ok((await tb.GetSysUsersAsync(flagActive, q)).Select(ToUserDto));

    [HttpGet("sys-users/{userCode}")]
    public async Task<IActionResult> GetSysUser(string userCode)
    {
        var u = await tb.GetSysUserByCodeAsync(userCode);
        return u == null ? NotFound(new { error = $"Mã người dùng '{userCode}' không có trong hệ thống!" }) : Ok(ToUserDto(u));
    }

    [HttpPost("sys-users")]
    public async Task<IActionResult> CreateSysUser([FromBody] SysUserCreateReq r)
    {
        var (ok, msg, u) = await tb.CreateSysUserAsync(new SysUserAccount
        {
            UserCode = r.UserCode ?? "",
            NetworkID = r.NetworkID,
            UserName = r.UserName ?? "",
            PhoneNo = r.PhoneNo,
            EMail = r.EMail,
            MST = r.MST,
            OrganCode = r.OrganCode,
            DepartmentCode = r.DepartmentCode,
            Position = r.Position,
            UUID = r.UUID,
            FlagDLAdmin = r.FlagDLAdmin ?? "0",
            FlagSysAdmin = r.FlagSysAdmin ?? "0",
            FlagNNTAdmin = r.FlagNNTAdmin ?? "0",
            FlagActive = r.FlagActive ?? "1",
            FlagBG = r.FlagBG ?? "0",
            ACId = r.ACId,
            ACAvatar = r.ACAvatar,
            ACEmail = r.ACEmail,
            ACLanguage = r.ACLanguage,
            ACName = r.ACName,
            ACPhone = r.ACPhone,
            ACTimeZone = r.ACTimeZone,
            MoOrganCode = r.MoOrganCode,
            MoOrganName = r.MoOrganName,
            MdeptDepartmentCode = r.MdeptDepartmentCode,
            MdeptDepartmentName = r.MdeptDepartmentName,
            MnntOrgID = r.MnntOrgID,
            CustomerCodeSys = r.CustomerCodeSys
        }, r.Password ?? "", Actor());
        return ok ? Ok(new { ok = true, msg, user = ToUserDto(u!) }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPut("sys-users/{userCode}")]
    public async Task<IActionResult> UpdateSysUser(string userCode, [FromBody] SysUserPatch r)
    {
        var (ok, msg, u) = await tb.UpdateSysUserAsync(userCode, r, Actor());
        if (!ok && msg.Contains("không có trong hệ thống")) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok = true, msg, user = ToUserDto(u!) }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPost("sys-users/change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordReq r)
    {
        var (ok, msg) = await tb.ChangePasswordAsync(r.UserCode ?? "", r.UserPassword ?? "", r.UserPasswordNew ?? "", r.ConfirmUserPasswordNew ?? "", Actor());
        return ok ? Ok(new { ok = true, msg }) : BadRequest(new { ok = false, error = msg });
    }

    // ===== 3. Sys_Access / GetFunction =====
    [HttpGet("sys-objects")]
    public async Task<IActionResult> GetSysObjects([FromQuery] string? objectType = null, [FromQuery] string? flagActive = "1")
        => Ok(await tb.GetSysObjectsAsync(objectType, flagActive));

    [HttpPost("sys-objects")]
    public async Task<IActionResult> CreateSysObject([FromBody] SysObjectReq r)
    {
        var (ok, msg, obj) = await tb.CreateSysObjectAsync(new SysObject
        {
            ObjectCode = r.ObjectCode ?? "",
            ObjectName = r.ObjectName ?? "",
            ServiceCode = r.ServiceCode,
            ObjectType = r.ObjectType ?? "FUNC",
            FlagExecModal = r.FlagExecModal ?? "0",
            FlagActive = r.FlagActive ?? "1"
        }, Actor());
        return ok ? Ok(new { ok = true, msg, item = obj }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpGet("sys-access/functions")]
    public async Task<IActionResult> GetFunctionsForMenu([FromQuery] string objectcode = "")
    {
        var (funcs, selected) = await tb.GetFunctionsForMenuAsync(objectcode);
        return Ok(new { objectCode = objectcode, selectedList = selected, functions = funcs });
    }

    [HttpPost("sys-access/functions")]
    public async Task<IActionResult> SaveFuncObjectInMenu([FromBody] SaveFuncInMenuReq r)
    {
        var (ok, msg) = await tb.SaveFuncObjectInMenuAsync(r.MenuCode ?? "", r.LstFuncCode ?? new(), Actor());
        return ok ? Ok(new { ok = true, msg }) : BadRequest(new { ok = false, error = msg });
    }

    // ===== 4 & 5. Sys_Group / GetSysObject & GetSysUser =====
    [HttpGet("sys-groups")]
    public async Task<IActionResult> GetSysGroups([FromQuery] string? flagActive = null)
        => Ok(await tb.GetSysGroupsAsync(flagActive));

    [HttpPost("sys-groups")]
    public async Task<IActionResult> CreateSysGroup([FromBody] SysGroupReq r)
    {
        var (ok, msg, grp) = await tb.CreateSysGroupAsync(new SysGroup
        {
            GroupCode = r.GroupCode ?? "",
            GroupName = r.GroupName ?? "",
            FlagActive = r.FlagActive ?? "1",
            MST = r.MST
        }, Actor());
        return ok ? Ok(new { ok = true, msg, group = grp }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPut("sys-groups/{groupCode}")]
    public async Task<IActionResult> UpdateSysGroup(string groupCode, [FromBody] SysGroupPatch r)
    {
        var (ok, msg, grp) = await tb.UpdateSysGroupAsync(groupCode, r, Actor());
        if (!ok && msg.Contains(TurboBWave3Errors.SysGroupNotFound)) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok = true, msg, group = grp }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpGet("sys-groups/{groupCode}/objects")]
    public async Task<IActionResult> GetSysGroupObjects(string groupCode)
    {
        var (objs, selected) = await tb.GetSysObjectsForGroupAsync(groupCode);
        return Ok(new { groupCode, selectedObjectCodes = selected, objects = objs });
    }

    [HttpPost("sys-groups/{groupCode}/objects")]
    public async Task<IActionResult> SaveSysGroupObjects(string groupCode, [FromBody] SaveGroupObjectsReq r)
    {
        var (ok, msg) = await tb.SaveObjectInGroupAsync(groupCode, r.ObjectCodes ?? new(), Actor());
        return ok ? Ok(new { ok = true, msg }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpGet("sys-groups/{groupCode}/users")]
    public async Task<IActionResult> GetSysGroupUsers(string groupCode)
    {
        var (users, selected) = await tb.GetSysUsersForGroupAsync(groupCode);
        return Ok(new { groupCode, selectedUserCodes = selected, users = users.Select(ToUserDto) });
    }

    [HttpPost("sys-groups/{groupCode}/users")]
    public async Task<IActionResult> SaveSysGroupUsers(string groupCode, [FromBody] SaveGroupUsersReq r)
    {
        var (ok, msg) = await tb.SaveUserInGroupAsync(groupCode, r.UserCodes ?? new(), Actor());
        return ok ? Ok(new { ok = true, msg }) : BadRequest(new { ok = false, error = msg });
    }

    // ===== 6 & 7. Mst_District =====
    [HttpGet("mst-districts")]
    public async Task<IActionResult> GetMstDistricts([FromQuery] string? provinceCode = null, [FromQuery] bool inSolution = false)
        => Ok(await tb.LoadMstDistrictAsync(provinceCode, inSolution, requireProvince: true));

    [HttpPost("mst-districts")]
    public async Task<IActionResult> CreateMstDistrict([FromBody] MstDistrictReq r)
    {
        var (ok, msg, item) = await tb.CreateMstDistrictAsync(new MstDistrict
        {
            DistrictCode = r.DistrictCode ?? "",
            ProvinceCode = r.ProvinceCode ?? "",
            DistrictName = r.DistrictName ?? "",
            FlagActive = r.FlagActive ?? "1",
            Scope = r.Scope ?? "BOTH"
        }, Actor());
        return ok ? Ok(new { ok = true, msg, item }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPut("mst-districts/{districtCode}")]
    public async Task<IActionResult> UpdateMstDistrict(string districtCode, [FromBody] MstDistrictPatch r)
    {
        var (ok, msg, item) = await tb.UpdateMstDistrictAsync(districtCode, r, Actor());
        if (!ok && msg.Contains(TurboBWave3Errors.MstDistrictNotFound)) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok = true, msg, item }) : BadRequest(new { ok = false, error = msg });
    }

    // ===== 8 & 9. Mst_GovTaxID =====
    [HttpGet("mst-govtaxids")]
    public async Task<IActionResult> GetMstGovTaxIds(
        [FromQuery] string? provinceCode = null, [FromQuery] string? districtCode = null, [FromQuery] bool inSolution = false)
        => Ok(await tb.LoadMstGovTaxIdAsync(provinceCode, districtCode, inSolution, requireDistrict: !string.IsNullOrEmpty(districtCode) || string.IsNullOrEmpty(provinceCode)));

    [HttpPost("mst-govtaxids")]
    public async Task<IActionResult> CreateMstGovTaxId([FromBody] MstGovTaxIdReq r)
    {
        var (ok, msg, item) = await tb.CreateMstGovTaxIdAsync(new MstGovTaxId
        {
            GovTaxID = r.GovTaxID ?? "",
            NetworkID = r.NetworkID,
            GovTaxIDParent = r.GovTaxIDParent,
            GovTaxIDBUCode = r.GovTaxIDBUCode,
            GovTaxIDBUPattern = r.GovTaxIDBUPattern,
            ProvinceCode = r.ProvinceCode ?? "",
            DistrictCode = r.DistrictCode,
            GovTaxIDLevel = r.GovTaxIDLevel,
            GovTaxName = r.GovTaxName ?? "",
            Level = r.Level,
            Address = r.Address,
            ContactEmail = r.ContactEmail,
            ContactPhone = r.ContactPhone,
            FlagActive = r.FlagActive ?? "1",
            Scope = r.Scope ?? "BOTH"
        }, Actor());
        return ok ? Ok(new { ok = true, msg, item }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPut("mst-govtaxids/{govTaxId}")]
    public async Task<IActionResult> UpdateMstGovTaxId(string govTaxId, [FromBody] MstGovTaxIdPatch r)
    {
        var (ok, msg, item) = await tb.UpdateMstGovTaxIdAsync(govTaxId, r, Actor());
        if (!ok && msg.Contains(TurboBWave3Errors.MstGovTaxIdNotFound)) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok = true, msg, item }) : BadRequest(new { ok = false, error = msg });
    }

    // ===== 10. RptSv_Rpt_InvoiceSummary_01 =====
    [HttpGet("report/invoice-summary-01")]
    public async Task<IActionResult> GetRptInvoiceSummary01([FromQuery] string? fromdate = null, [FromQuery] string? todate = null, [FromQuery] string? mst = null)
    {
        var (ok, msg, rows) = await tb.GetRptInvoiceSummary01Async(fromdate, todate, mst);
        return ok ? Ok(rows) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPost("report/invoice-summary-01")]
    public async Task<IActionResult> CreateRptInvoiceSummary01([FromBody] RptSummary01Req r)
    {
        var (ok, msg, row) = await tb.CreateRptInvoiceSummary01Async(new RptSvInvoiceSummary01
        {
            Month = r.Month ?? "",
            MST = r.MST ?? "",
            FormNo = r.FormNo ?? "",
            Sign = r.Sign ?? "",
            InvoiceType = r.InvoiceType ?? "01GTKT",
            NNTFullName = r.NNTFullName,
            NNTAddress = r.NNTAddress,
            StartInvoiceNo = r.StartInvoiceNo ?? 0,
            EndInvoiceNo = r.EndInvoiceNo ?? 0,
            TotalIssued = r.TotalIssued ?? 0,
            InvoiceNoFrom = r.InvoiceNoFrom,
            InvoiceNoTo = r.InvoiceNoTo,
            InvoiceTotal = r.InvoiceTotal ?? 0,
            TotalUsed = r.TotalUsed ?? 0,
            TotalDel = r.TotalDel ?? 0,
            ListInvoiceNoDel = r.ListInvoiceNoDel
        }, Actor());
        return ok ? Ok(new { ok = true, msg, item = row }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPut("report/invoice-summary-01/{id:int}")]
    public async Task<IActionResult> UpdateRptInvoiceSummary01(int id, [FromBody] RptSummary01Patch r)
    {
        var (ok, msg, row) = await tb.UpdateRptInvoiceSummary01Async(id, r, Actor());
        return ok ? Ok(new { ok = true, msg, item = row }) : NotFound(new { ok = false, error = msg });
    }

    private string Actor() => User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "admin";

    private static object ToGthDto(InvoiceGthItem x) => new
    {
        x.Id, x.Mst, x.LKDLieu, x.KDLieu, x.BSLThu,
        x.InvoiceCode, x.Sign, x.FormNo, x.InvoiceNo, x.InvoiceDateUTC,
        x.CustomerNNTBuyerName, x.CustomerNNTCode, x.CustomerMST,
        iidtl_SpecCode = x.IidtlSpecCode, iidtl_SpecName = x.IidtlSpecName, iidtl_UnitName = x.IidtlUnitName, iidtl_Qty = x.IidtlQty,
        x.TotalValInvoice, x.VATDesc, x.TotalValVAT, x.TotalValPmt,
        x.TThai, TThaiLabel = InvoiceGthStatuses.Label(x.TThai),
        x.LHDCLQuan, iiRef_Sign = x.IiRefSign, iiRef_FormNo = x.IiRefFormNo, iiRef_InvoiceNo = x.IiRefInvoiceNo,
        x.LKDLieuDC, x.KDLieuDC, x.SoThongBao, x.NgayThongBao, x.Remark,
        x.CreatedAt, x.UpdatedAt
    };

    private static object ToUserDto(SysUserAccount u) => new
    {
        u.Id, u.UserCode, u.NetworkID, u.UserName, u.PhoneNo, u.EMail, u.MST,
        u.OrganCode, u.DepartmentCode, u.Position, u.UUID,
        u.FlagDLAdmin, u.FlagSysAdmin, u.FlagNNTAdmin, u.FlagActive, u.FlagBG,
        u.ACId, u.ACAvatar, u.ACEmail, u.ACLanguage, u.ACName, u.ACPhone, u.ACTimeZone,
        u.MoOrganCode, u.MoOrganName, u.MdeptDepartmentCode, u.MdeptDepartmentName,
        u.MnntOrgID, u.CustomerCodeSys, u.LogLUDTimeUTC, u.LogLUBy, u.CreatedAt
    };

    public record InvoiceGthReq(
        string? Mst, string? LKDLieu, string? KDLieu, string? BSLThu,
        string? InvoiceCode, string? Sign, string? FormNo, string? InvoiceNo, string? InvoiceDateUTC,
        string? CustomerNNTBuyerName, string? CustomerNNTCode, string? CustomerMST,
        string? IidtlSpecCode, string? IidtlSpecName, string? IidtlUnitName, decimal? IidtlQty,
        decimal? TotalValInvoice, string? VATDesc, decimal? TotalValVAT, decimal? TotalValPmt,
        string? TThai, string? LHDCLQuan, string? IiRefSign, string? IiRefFormNo, string? IiRefInvoiceNo,
        string? LKDLieuDC, string? KDLieuDC, string? SoThongBao, string? NgayThongBao, string? Remark);

    public record SysUserCreateReq(
        string? UserCode, string? Password, string? NetworkID, string? UserName, string? PhoneNo, string? EMail,
        string? MST, string? OrganCode, string? DepartmentCode, string? Position, string? UUID,
        string? FlagDLAdmin, string? FlagSysAdmin, string? FlagNNTAdmin, string? FlagActive, string? FlagBG,
        string? ACId, string? ACAvatar, string? ACEmail, string? ACLanguage, string? ACName, string? ACPhone, string? ACTimeZone,
        string? MoOrganCode, string? MoOrganName, string? MdeptDepartmentCode, string? MdeptDepartmentName, string? MnntOrgID, string? CustomerCodeSys);

    public record ChangePasswordReq(string? UserCode, string? UserPassword, string? UserPasswordNew, string? ConfirmUserPasswordNew);
    public record SysObjectReq(string? ObjectCode, string? ObjectName, string? ServiceCode, string? ObjectType, string? FlagExecModal, string? FlagActive);
    public record SaveFuncInMenuReq(string? MenuCode, List<string>? LstFuncCode);
    public record SysGroupReq(string? GroupCode, string? GroupName, string? FlagActive, string? MST);
    public record SaveGroupObjectsReq(List<string>? ObjectCodes);
    public record SaveGroupUsersReq(List<string>? UserCodes);
    public record MstDistrictReq(string? DistrictCode, string? ProvinceCode, string? DistrictName, string? FlagActive, string? Scope);
    public record MstGovTaxIdReq(
        string? GovTaxID, string? NetworkID, string? GovTaxIDParent, string? GovTaxIDBUCode, string? GovTaxIDBUPattern,
        string? ProvinceCode, string? DistrictCode, string? GovTaxIDLevel, string? GovTaxName, string? Level,
        string? Address, string? ContactEmail, string? ContactPhone, string? FlagActive, string? Scope);
    public record RptSummary01Req(
        string? Month, string? MST, string? FormNo, string? Sign, string? InvoiceType,
        string? NNTFullName, string? NNTAddress, int? StartInvoiceNo, int? EndInvoiceNo, int? TotalIssued,
        string? InvoiceNoFrom, string? InvoiceNoTo, int? InvoiceTotal, int? TotalUsed, int? TotalDel, string? ListInvoiceNoDel);
}
