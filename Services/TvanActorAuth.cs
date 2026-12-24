using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Models;
using VinaCore.Core.Copilot;

namespace MiniTVAN.Services;

/// <summary>
/// Signed HttpOnly actor session cookie & role resolver for MiniTVAN TvanCopilot + RBAC.
/// </summary>
public static class TvanActorAuth
{
    public const string CookieName = "vc_tvan_actor";

    public const string SecretVariable = "VINACORE_ACTOR_SECRET";

    private static readonly byte[] DevelopmentKey = RandomNumberGenerator.GetBytes(32);

    /// <summary>Khóa ký phiên. Mã nguồn công khai nên không có khóa viết sẵn: thiếu biến ngoài Development thì trả null và không nhận phiên nào.</summary>
    private static byte[]? SecretKey()
    {
        var raw = Env(SecretVariable)
            ?? WithPassword(Env("CONNECTION_STRING"))
            ?? WithPassword(Env("DATABASE_URL"));
        if (raw is not null) return SHA256.HashData(Encoding.UTF8.GetBytes($"MiniTVAN|{raw}"));
        return string.Equals(Env("ASPNETCORE_ENVIRONMENT"), "Development", StringComparison.OrdinalIgnoreCase) ? DevelopmentKey : null;
    }

    private static string? Env(string name) => Environment.GetEnvironmentVariable(name) is { } v && !string.IsNullOrWhiteSpace(v) ? v : null;

    // Chuỗi kết nối không có mật khẩu (SQLite) thì ai cũng đoán được, không dùng làm khóa.
    private static string? WithPassword(string? conn) =>
        conn is not null && System.Text.RegularExpressions.Regex.IsMatch(conn, @"(password|pwd)\s*=\s*[^;\s]|://[^:/@]+:[^@]+@", System.Text.RegularExpressions.RegexOptions.IgnoreCase) ? conn : null;

    private sealed record SignedSessionPayload(
        string UserId,
        string? Email,
        string? FullName,
        string[] Roles,
        long ExpiresAtUnix);

    public static async Task<string[]> ResolveRolesForUserAsync(AppDbContext? db, SysUserAccount user, CancellationToken ct = default)
    {
        var groups = new List<string>();
        if (db is not null)
        {
            groups = await db.SysUserInGroups.AsNoTracking()
                .Where(g => g.UserCode == user.UserCode)
                .Select(g => g.GroupCode)
                .ToListAsync(ct);
        }

        return ResolveRolesFromMetadata(user, groups);
    }

    public static string[] ResolveRolesFromMetadata(SysUserAccount user, IReadOnlyList<string>? groupCodes = null)
    {
        var roles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var groups = groupCodes ?? [];

        if (user.FlagSysAdmin == "1"
            || user.FlagDLAdmin == "1"
            || groups.Any(g => g.Contains("ADMIN", StringComparison.OrdinalIgnoreCase)))
        {
            roles.Add("Admin");
            roles.Add("Vận hành TVAN");
            roles.Add("Kế toán thuế");
        }

        var dept = user.DepartmentCode ?? string.Empty;
        var pos = user.Position ?? string.Empty;

        if (dept.Equals("KT", StringComparison.OrdinalIgnoreCase)
            || pos.Contains("Kế toán", StringComparison.OrdinalIgnoreCase)
            || groups.Any(g => g.Contains("KETOAN", StringComparison.OrdinalIgnoreCase))
            || user.UserCode.Contains("ketoan", StringComparison.OrdinalIgnoreCase))
        {
            roles.Add("Kế toán thuế");
        }

        if (dept.Equals("KD", StringComparison.OrdinalIgnoreCase)
            || dept.Equals("TVAN", StringComparison.OrdinalIgnoreCase)
            || pos.Contains("Vận hành", StringComparison.OrdinalIgnoreCase)
            || pos.Contains("Chuyên viên", StringComparison.OrdinalIgnoreCase)
            || user.FlagNNTAdmin == "1"
            || groups.Any(g => g.Contains("TVAN", StringComparison.OrdinalIgnoreCase) || g.Contains("OPS", StringComparison.OrdinalIgnoreCase)))
        {
            roles.Add("Vận hành TVAN");
        }

        if (roles.Count == 0)
        {
            roles.Add("Vận hành TVAN");
        }

        return roles.ToArray();
    }

    /// <returns>false khi máy chủ chưa có khóa ký phiên.</returns>
    public static bool IssueCookie(HttpResponse response, string userId, string? email, string? fullName, IEnumerable<string> roles, bool rememberMe = true)
    {
        var payload = new SignedSessionPayload(
            UserId: userId,
            Email: email,
            FullName: fullName,
            Roles: roles.Where(r => !string.IsNullOrWhiteSpace(r)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
            ExpiresAtUnix: DateTimeOffset.UtcNow.Add(rememberMe ? TimeSpan.FromDays(14) : TimeSpan.FromHours(8)).ToUnixTimeSeconds());

        var jsonBytes = JsonSerializer.SerializeToUtf8Bytes(payload);
        var b64 = Base64UrlEncode(jsonBytes);
        if (ComputeSignature(b64) is not { } sig) return false;

        response.Cookies.Append(CookieName, $"{b64}.{sig}", new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Path = "/",
            Expires = rememberMe ? DateTimeOffset.UtcNow.AddDays(14) : DateTimeOffset.UtcNow.AddHours(8)
        });
        return true;
    }

    public static bool IsAdmin(ClaimsPrincipal? user) => user is not null && AccountWriteGuard.IsAdmin(user);

    public static void ClearCookie(HttpResponse response)
    {
        response.Cookies.Delete(CookieName, new CookieOptions { Path = "/" });
    }

    public static ClaimsPrincipal? ResolveCookiePrincipal(HttpContext http)
    {
        if (http.Request.Cookies.TryGetValue(CookieName, out var rawToken) && TryVerifyToken(rawToken, out var parsed) && parsed is not null)
        {
            var roles = parsed.Roles.Length > 0 ? parsed.Roles : ["Vận hành TVAN"];
            var claims = new List<Claim>
            {
                new(ClaimTypes.Name, parsed.FullName ?? parsed.UserId),
                new(ClaimTypes.NameIdentifier, parsed.UserId),
                new("sub", parsed.UserId),
                new("name", parsed.FullName ?? parsed.UserId),
                new("email", parsed.Email ?? parsed.UserId),
                new("tenant", "VinaCore")
            };
            foreach (var r in roles)
            {
                claims.Add(new Claim("role", r));
                claims.Add(new Claim(ClaimTypes.Role, r));
            }
            return new ClaimsPrincipal(new ClaimsIdentity(claims, "TvanCookie"));
        }
        return null;
    }

    public static CopilotActorContext ResolveActor(HttpContext http)
    {
        if (http.User.Identity?.IsAuthenticated == true)
        {
            return VinaCopilotEndpoints.DefaultResolveActor(http, null);
        }

        if (http.Request.Cookies.TryGetValue(CookieName, out var rawToken) && TryVerifyToken(rawToken, out var parsed) && parsed is not null)
        {
            return new CopilotActorContext(
                UserId: parsed.UserId,
                Email: parsed.Email,
                FullName: parsed.FullName,
                Roles: parsed.Roles.Length > 0 ? parsed.Roles : ["Vận hành TVAN"],
                IpAddress: http.Connection.RemoteIpAddress?.ToString());
        }

        return new CopilotActorContext(
            UserId: "guest",
            Email: null,
            FullName: "Khách truy cập",
            Roles: ["Guest"],
            IpAddress: http.Connection.RemoteIpAddress?.ToString());
    }

    private static bool TryVerifyToken(string? rawToken, out SignedSessionPayload? payload)
    {
        payload = null;
        if (string.IsNullOrWhiteSpace(rawToken)) return false;

        var parts = rawToken.Split('.', 2);
        if (parts.Length != 2) return false;

        if (ComputeSignature(parts[0]) is not { } expectedSig) return false;
        if (!CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(parts[1]), Encoding.ASCII.GetBytes(expectedSig)))
        {
            return false;
        }

        try
        {
            var json = Base64UrlDecode(parts[0]);
            var parsed = JsonSerializer.Deserialize<SignedSessionPayload>(json);
            if (parsed is null || string.IsNullOrWhiteSpace(parsed.UserId)) return false;
            if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() > parsed.ExpiresAtUnix) return false;
            payload = parsed;
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string? ComputeSignature(string data)
    {
        if (SecretKey() is not { } key) return null;
        using var hmac = new HMACSHA256(key);
        return Base64UrlEncode(hmac.ComputeHash(Encoding.UTF8.GetBytes(data)));
    }

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] Base64UrlDecode(string s)
    {
        var padded = s.Replace('-', '+').Replace('_', '/');
        var mod = padded.Length % 4;
        if (mod > 0) padded = padded.PadRight(padded.Length + (4 - mod), '=');
        return Convert.FromBase64String(padded);
    }
}
