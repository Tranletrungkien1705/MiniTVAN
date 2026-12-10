using Microsoft.AspNetCore.Mvc;
using MiniTVAN.Data;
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

    /// <summary>
    /// P0: Đăng ký tài khoản cục bộ (ẩn danh + tự cấp cookie) đã bị vô hiệu hoá.
    /// Đăng ký tập trung thực hiện tại MiniSSO; phiên MiniTVAN chỉ được cấp qua luồng SSO.
    /// </summary>
    [HttpPost("register")]
    public IActionResult Register([FromBody] RegisterAccountRequest req)
    {
        return StatusCode(StatusCodes.Status410Gone, new
        {
            ok = false,
            error = "REGISTER_MOVED_TO_SSO",
            message = "Đăng ký tài khoản được thực hiện tập trung tại MiniSSO. Vui lòng đăng ký và đăng nhập qua MiniSSO."
        });
    }
}
