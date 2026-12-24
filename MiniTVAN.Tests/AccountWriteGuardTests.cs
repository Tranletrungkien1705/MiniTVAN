using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using MiniTVAN.Services;
using Xunit;

namespace MiniTVAN.Tests;

public sealed class AccountWriteGuardTests
{
    private static async Task<int> StatusAsync(string method, string path, string? role, Action<HttpContext>? setup = null)
    {
        var ctx = new DefaultHttpContext();
        ctx.Response.Body = new MemoryStream();
        ctx.Request.Method = method;
        ctx.Request.Path = path;
        if (role is not null) ctx.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("role", role)], "test"));
        setup?.Invoke(ctx);
        await AccountWriteGuard.InvokeAsync(ctx, _ => Task.CompletedTask);
        return ctx.Response.StatusCode;
    }

    [Theory]
    [InlineData("POST", "/api/v1/sys-users")]
    [InlineData("PUT", "/API/V1/Sys-Users/NV01")]
    [InlineData("POST", "/api/v1/sys-users/admin-change-password")]
    [InlineData("POST", "/api/v1/sys-groups/ADMIN/users")]
    [InlineData("POST", "/api/v1/master-catalog/sys-user")]
    [InlineData("POST", "/api/v1/network-provisioning/sys-user-in-groups")]
    public async Task Only_admins_write_accounts(string method, string path)
    {
        Assert.Equal(403, await StatusAsync(method, path, "User"));
        Assert.Equal(200, await StatusAsync(method, path, "Admin"));
        Assert.Equal(200, await StatusAsync(method, path, "SuperAdmin"));
    }

    [Theory]
    [InlineData("GET", "/api/v1/sys-users/list")]
    [InlineData("POST", "/api/v1/sys-users/change-password")]
    [InlineData("POST", "/api/v1/sys-users/change-password-check-old")]
    [InlineData("POST", "/api/v1/account/login")]
    public async Task Other_calls_stay_open(string method, string path) => Assert.Equal(200, await StatusAsync(method, path, "User"));
}
