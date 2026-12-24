using System.Security.Claims;

namespace MiniTVAN.Services;

/// <summary>Chỉ quản trị viên được tạo, sửa, xóa tài khoản nội bộ và phân quyền: tài khoản đó đăng nhập được vào app nên ai ghi được là tự lên quản trị được.</summary>
public static class AccountWriteGuard
{
    private static readonly string[] Protected =
    [
        "/api/v1/sys-users",
        "/api/v1/sys-groups",
        "/api/v1/sys-access",
        "/api/v1/sys-modules",
        "/api/v1/sys-objects",
        "/api/v1/master-catalog/sys-user",
        "/api/v1/master-catalog/sys-group",
        "/api/v1/master-catalog/sys-access",
        "/api/v1/master-catalog/sys-module",
        "/api/v1/network-provisioning/sys-objects",
        "/api/v1/network-provisioning/sys-object-in-modules",
        "/api/v1/network-provisioning/sys-user-in-groups"
    ];

    // Người dùng tự đổi mật khẩu của mình: dịch vụ đã kiểm mật khẩu cũ.
    private static readonly string[] OwnPassword = ["/api/v1/sys-users/change-password", "/api/v1/sys-users/change-password-check-old"];

    public static bool NeedsAdmin(string method, PathString path)
    {
        if (HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method)) return false;
        if (OwnPassword.Any(p => path.StartsWithSegments(p))) return false;
        return Protected.Any(p => path.StartsWithSegments(p));
    }

    public static bool IsAdmin(ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true
        && user.Claims.Any(c => (c.Type == "role" || c.Type == ClaimTypes.Role) && (c.Value.Equals("Admin", StringComparison.OrdinalIgnoreCase) || c.Value.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase)));

    public static async Task InvokeAsync(HttpContext ctx, RequestDelegate next)
    {
        if (NeedsAdmin(ctx.Request.Method, ctx.Request.Path) && !IsAdmin(ctx.User))
        {
            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
            await ctx.Response.WriteAsJsonAsync(new { ok = false, error = "Chỉ quản trị viên được thay đổi tài khoản và phân quyền." });
            return;
        }
        await next(ctx);
    }
}
