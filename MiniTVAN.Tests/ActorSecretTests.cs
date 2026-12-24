using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Services;
using Xunit;

namespace MiniTVAN.Tests;

[CollectionDefinition("ActorSecret", DisableParallelization = true)]
public sealed class ActorSecretCollection;

[Collection("ActorSecret")]
public sealed class ActorSecretTests
{
    private static readonly string[] Names = ["VINACORE_ACTOR_SECRET", "CONNECTION_STRING", "DATABASE_URL", "ASPNETCORE_ENVIRONMENT"];

    // Các test khác đăng nhập bằng cookie nên cần có khóa.
    [ModuleInitializer]
    internal static void SetSecret()
    {
        Environment.SetEnvironmentVariable(Names[0], Guid.NewGuid().ToString("N"));
        Environment.SetEnvironmentVariable(TvanService.VnpSecretVariable, Guid.NewGuid().ToString("N"));
    }

    private static T With<T>(string?[] values, Func<T> run)
    {
        var old = Names.Select(Environment.GetEnvironmentVariable).ToArray();
        try { for (var i = 0; i < Names.Length; i++) Environment.SetEnvironmentVariable(Names[i], values[i]); return run(); }
        finally { for (var i = 0; i < Names.Length; i++) Environment.SetEnvironmentVariable(Names[i], old[i]); }
    }

    private static bool Accepts(string token)
    {
        var http = new DefaultHttpContext();
        http.Request.Headers.Cookie = $"{TvanActorAuth.CookieName}={token}";
        return TvanActorAuth.ResolveCookiePrincipal(http) is not null;
    }

    private static string? Issue()
    {
        var http = new DefaultHttpContext();
        return TvanActorAuth.IssueCookie(http.Response, "admin", null, "Admin", ["Admin"])
            ? http.Response.Headers.SetCookie.ToString().Split('=', 2)[1].Split(';')[0] : null;
    }

    private static string Forge(string raw)
    {
        static string B64(byte[] b) => Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var body = B64(Encoding.UTF8.GetBytes("{\"UserId\":\"admin\",\"Roles\":[\"Admin\"],\"ExpiresAtUnix\":99999999999}"));
        using var hmac = new HMACSHA256(SHA256.HashData(Encoding.UTF8.GetBytes($"MiniTVAN|{raw}")));
        return $"{body}.{B64(hmac.ComputeHash(Encoding.UTF8.GetBytes(body)))}";
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Production")]
    [InlineData("Development")]
    public void Phien_ky_bang_khoa_trong_ma_nguon_bi_tu_choi(string? environment)
    {
        const string sqlite = "Data Source=minitvan.db";
        Assert.False(With([null, null, null, environment], () => Accepts(Forge("minitvan-vinacore-session-key-2026"))));
        Assert.False(With([null, sqlite, null, environment], () => Accepts(Forge(sqlite))));
    }

    [Fact]
    public async Task VNPay_thieu_khoa_ngoai_Development_thi_tu_choi()
    {
        const string name = TvanService.VnpSecretVariable;
        var (oldKey, oldEnv) = (Environment.GetEnvironmentVariable(name), Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"));
        await using var conn = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();
        var tenant = new MiniTVAN.Data.TenantContext();
        await using var db = new MiniTVAN.Data.AppDbContext(new DbContextOptionsBuilder<MiniTVAN.Data.AppDbContext>().UseSqlite(conn).Options, tenant);
        await db.Database.EnsureCreatedAsync();
        db.PackageOrders.Add(new MiniTVAN.Models.PackageOrder { OrderCode = "DH1", Nnt = new MiniTVAN.Models.Nnt { Mst = "0101243150", Name = "Cty thử" }, Package = new MiniTVAN.Models.ServicePackage { PackageCode = "P1", PackageName = "Gói thử" } });
        await db.SaveChangesAsync();
        var svc = new TvanService(db);
        // chữ ký làm bằng khóa từng viết sẵn trong mã nguồn
        var forged = new VnPayReturnInput { VnpTxnRef = "DH1", VnpResponseCode = "00", VnpSecureHash = Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes("MINITVAN_VNP_SECRET" + "vnp_ResponseCode=00&vnp_TxnRef=DH1"))) };
        try
        {
            Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Production");
            Environment.SetEnvironmentVariable(name, null);
            Assert.Contains("ERR_VNPAY_NOT_CONFIGURED", (await svc.ProcessVnPayReturnAsync(forged)).msg);
            Assert.Throws<InvalidOperationException>(() => svc.ComputeVnPaySignature(forged));
            Environment.SetEnvironmentVariable(name, "khoa-that");
            Assert.Contains("ERR_VNPAY_SIGNATURE_INVALID", (await svc.ProcessVnPayReturnAsync(forged)).msg);
            Assert.Equal(0, (await db.PackageOrders.SingleAsync()).PaymentStatus);
        }
        finally
        {
            Environment.SetEnvironmentVariable(name, oldKey);
            Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", oldEnv);
        }
    }

    [Fact]
    public void Thieu_khoa_ngoai_Development_thi_khong_cap_phien()
    {
        Assert.Null(With<string?>([null, null, null, "Production"], Issue));
        Assert.Null(With<string?>([" ", null, null, null], Issue));
        Assert.True(With([null, null, null, "Development"], () => Accepts(Issue()!)));
        Assert.True(With(["khoa-that", null, null, "Production"], () => Accepts(Issue()!)));
        Assert.True(With([null, "Host=db;Username=u;Password=p", null, "Production"], () => Accepts(Issue()!)));
        Assert.True(With([null, null, "postgres://u:p@db/x", "Production"], () => Accepts(Issue()!)));
    }
}
