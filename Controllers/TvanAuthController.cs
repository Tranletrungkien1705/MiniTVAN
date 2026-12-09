using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Models;
using MiniTVAN.Services;
using VinaCore.Core.Consent;

namespace MiniTVAN.Controllers;

[ApiController]
[Microsoft.AspNetCore.Authorization.AllowAnonymous]
[Route("api/v1/account")]
[Produces("application/json")]
public sealed class TvanAuthController(AppDbContext db, ITenantContext tenant, VinaConsentStore? consentStore = null) : ControllerBase
{
    public sealed record RegisterAccountRequest(
        string? UserCode,
        string? Email,
        string? FullName,
        string? Phone,
        string? Password,
        string? Mst,
        string? Role,
        bool ConsentProfileAndLogin = false,
        bool ConsentPreferencesAndAiHistory = false);

    [HttpGet("me")]
    public IActionResult Me()
    {
        var actor = TvanActorAuth.ResolveActor(HttpContext);
        var isGuest = actor.Roles.Count == 1 && actor.Roles[0].Equals("Guest", StringComparison.OrdinalIgnoreCase);
        return Ok(new
        {
            authenticated = !isGuest,
            userCode = actor.UserId,
            fullName = actor.FullName,
            email = actor.Email,
            roles = actor.Roles
        });
    }

    [HttpPost("logout")]
    public IActionResult Logout()
    {
        TvanActorAuth.ClearCookie(Response);
        return Ok(new { ok = true, msg = "Đã đăng xuất phiên MiniTVAN." });
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterAccountRequest req, CancellationToken ct)
    {
        var email = (req.Email ?? req.UserCode ?? string.Empty).Trim();
        var fullName = (req.FullName ?? string.Empty).Trim();
        var check = VinaConsentValidator.ValidateRegistration(req.ConsentProfileAndLogin, email, fullName);
        if (!check.IsValid)
        {
            return BadRequest(new
            {
                ok = false,
                error = check.ErrorCode,
                message = check.Message
            });
        }

        var password = (req.Password ?? string.Empty).Trim();
        if (password.Length < 6)
        {
            return BadRequest(new
            {
                ok = false,
                error = "PASSWORD_TOO_SHORT",
                message = "Mật khẩu đăng ký phải có tối thiểu 6 ký tự."
            });
        }

        var userCode = string.IsNullOrWhiteSpace(req.UserCode) ? email.ToLowerInvariant() : req.UserCode.Trim();
        if (await db.SysUserAccounts.AnyAsync(u => u.UserCode.ToLower() == userCode.ToLower(), ct))
        {
            return BadRequest(new
            {
                ok = false,
                error = "USER_EXISTS",
                message = $"Tài khoản '{userCode}' đã tồn tại trên hệ thống."
            });
        }

        var roleText = (req.Role ?? "Vận hành TVAN").Trim();
        var isAccountant = roleText.Contains("Kế toán", StringComparison.OrdinalIgnoreCase);
        var mst = string.IsNullOrWhiteSpace(req.Mst) ? "0101243150" : req.Mst.Trim();

        var user = new SysUserAccount
        {
            OrgId = tenant.OrgId,
            UserCode = userCode,
            NetworkID = "NET01",
            UserName = fullName,
            UserPasswordHash = TurboBService.HashPassword(password),
            PhoneNo = string.IsNullOrWhiteSpace(req.Phone) ? null : req.Phone.Trim(),
            EMail = email.ToLowerInvariant(),
            MST = mst,
            OrganCode = "ORG01",
            DepartmentCode = isAccountant ? "KT" : "TVAN",
            Position = roleText,
            // P0-6: tự đăng ký KHÔNG BAO GIỜ được cấp quyền NNT Admin.
            FlagNNTAdmin = "0",
            FlagActive = "1",
            LogLUDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"),
            LogLUBy = "register"
        };

        db.SysUserAccounts.Add(user);
        if (isAccountant)
        {
            db.SysUserInGroups.Add(new SysUserInGroup
            {
                OrgId = tenant.OrgId,
                GroupCode = "GRP_KETOAN",
                UserCode = user.UserCode,
                MST = mst,
                LogLUBy = "register"
            });
        }
        await db.SaveChangesAsync(ct);

        var roles = await TvanActorAuth.ResolveRolesForUserAsync(db, user, ct);
        TvanActorAuth.IssueCookie(Response, user.UserCode, user.EMail, user.UserName, roles, rememberMe: true);

        if (consentStore is not null)
        {
            await consentStore.AcceptAsync(
                new AcceptConsentRequest(
                    UserId: user.UserCode,
                    Email: user.EMail ?? email,
                    FullName: user.UserName,
                    Phone: req.Phone,
                    Role: roles.FirstOrDefault(),
                    SystemCode: "MiniTVAN",
                    ConsentProfileAndLogin: req.ConsentProfileAndLogin,
                    ConsentPreferencesAndAiHistory: req.ConsentPreferencesAndAiHistory),
                HttpContext.Connection.RemoteIpAddress?.ToString(),
                Request.Headers.UserAgent.ToString(),
                ct);
        }

        return Ok(new
        {
            ok = true,
            msg = "Đăng ký tài khoản và ghi nhận đồng thuận NĐ 13/2023 thành công.",
            userCode = user.UserCode,
            userName = user.UserName,
            email = user.EMail,
            mst = user.MST,
            roles,
            consentRecorded = consentStore is not null
        });
    }
}
