using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniTVAN.Controllers;
using MiniTVAN.Data;
using MiniTVAN.Services;
using VinaCore.Core;
using Xunit;

namespace MiniTVAN.Tests;

public sealed class TvanCopilotAndConsentTests
{
    private static async Task<(WebApplication app, HttpClient client, SqliteConnection efConn, string dbPath)> StartServerAsync()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"minitvan_vc_{Guid.NewGuid():N}.db");
        var efConn = new SqliteConnection("DataSource=:memory:");
        await efConn.OpenAsync();

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(efConn));
        builder.Services.AddScoped<ITenantContext>(_ => new TenantContext { OrgId = TenantContext.DefaultOrgId });
        builder.Services.AddScoped<ITvanService, TvanService>();
        builder.Services.AddScoped<ITurboBService, TurboBService>();
        builder.Services.AddScoped<ITurboBWave2Service, TurboBWave2Service>();
        builder.Services.AddScoped<ITurboBWave3Service, TurboBWave3Service>();
        builder.Services.AddScoped<ITurboBWave4Service, TurboBWave4Service>();
        builder.Services.AddScoped<ITurboBWave5Service, TurboBWave5Service>();
        builder.Services.AddScoped<IMediaAssetService, MediaAssetService>();
        builder.Services.AddScoped<IEmailTemplateDesignService, EmailTemplateDesignService>();
        builder.Services.AddScoped<ILicensePromotionService, LicensePromotionService>();
        builder.Services.AddScoped<IInvoiceCellTemplateService, InvoiceCellTemplateService>();
        builder.Services.AddScoped<IInvoiceTempGroupBuilderService, InvoiceTempGroupBuilderService>();
        builder.Services.AddScoped<IExportService, ExportService>();
        builder.Services.AddScoped<ILegalDocsService, LegalDocsService>();
        builder.Services.AddScoped<INetworkProvisioningService, NetworkProvisioningService>();
        builder.Services.AddScoped<ITvanExtendedService, TvanExtendedService>();
        builder.Services.AddMiniTvanVinaPlatform($"Data Source={dbPath}");
        builder.Services.AddAuthentication(Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();
        builder.Services.AddAuthorization();
        builder.Services.AddControllers().AddApplicationPart(typeof(TvanAuthController).Assembly);

        var app = builder.Build();
        using (var scope = app.Services.CreateScope())
        {
            await Seeder.SeedAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>());
        }

        app.UseAuthentication();
        app.Use(async (ctx, next) =>
        {
            if (!(ctx.User?.Identity?.IsAuthenticated ?? false))
            {
                var cookiePrincipal = TvanActorAuth.ResolveCookiePrincipal(ctx);
                if (cookiePrincipal is not null) ctx.User = cookiePrincipal;
            }
            await next();
        });
        app.UseAuthorization();
        app.UseVinaCorePlatform();
        app.MapControllers();
        await app.StartAsync();

        var addr = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        var handler = new HttpClientHandler { UseCookies = true, CookieContainer = new CookieContainer() };
        return (app, new HttpClient(handler) { BaseAddress = new Uri(addr) }, efConn, dbPath);
    }

    private static async Task CleanupAsync(WebApplication app, HttpClient client, SqliteConnection efConn, string dbPath)
    {
        client.Dispose();
        await app.StopAsync();
        await app.DisposeAsync();
        await efConn.DisposeAsync();
        SqliteConnection.ClearAllPools();
        if (File.Exists(dbPath)) File.Delete(dbPath);
    }

    [Fact]
    public async Task Consent_And_AccountRegister_EnforceTier1Consent400And200()
    {
        var (app, client, efConn, dbPath) = await StartServerAsync();
        try
        {
            var policyRes = await client.GetAsync("/api/v1/consent/policy");
            Assert.Equal(HttpStatusCode.OK, policyRes.StatusCode);
            Assert.Equal("2026.1", JsonDocument.Parse(await policyRes.Content.ReadAsStringAsync()).RootElement.GetProperty("policyVersion").GetString());

            // 1. Standalone /consent/accept blocks false and accepts true
            var badConsent = await client.PostAsJsonAsync("/api/v1/consent/accept", new
            {
                userId = "ketoan@dongdo.vn",
                email = "ketoan@dongdo.vn",
                fullName = "Kế toán trưởng",
                systemCode = "MiniTVAN",
                consentProfileAndLogin = false,
                consentPreferencesAndAiHistory = true
            });
            Assert.Equal(HttpStatusCode.BadRequest, badConsent.StatusCode);

            var okConsent = await client.PostAsJsonAsync("/api/v1/consent/accept", new
            {
                userId = "ketoan@dongdo.vn",
                email = "ketoan@dongdo.vn",
                fullName = "Kế toán trưởng",
                systemCode = "MiniTVAN",
                consentProfileAndLogin = true,
                consentPreferencesAndAiHistory = true
            });
            Assert.Equal(HttpStatusCode.OK, okConsent.StatusCode);

            // 2. /account/register blocks 400 if Tier-1 consent is false
            var badReg = await client.PostAsJsonAsync("/api/v1/account/register", new
            {
                email = "newtvan@dongdo.vn",
                fullName = "Nguyễn Minh Thuế",
                password = "User@1234",
                role = "Vận hành TVAN",
                consentProfileAndLogin = false,
                consentPreferencesAndAiHistory = false
            });
            Assert.Equal(HttpStatusCode.BadRequest, badReg.StatusCode);

            // 3. /account/register succeeds 200 when Tier-1 consent is true + records consent + persists SysUserAccount
            var okReg = await client.PostAsJsonAsync("/api/v1/account/register", new
            {
                email = "newtvan@dongdo.vn",
                fullName = "Nguyễn Minh Thuế",
                phone = "0901234567",
                password = "User@1234",
                role = "Vận hành TVAN",
                consentProfileAndLogin = true,
                consentPreferencesAndAiHistory = true
            });
            Assert.Equal(HttpStatusCode.OK, okReg.StatusCode);
            var regJson = JsonDocument.Parse(await okReg.Content.ReadAsStringAsync()).RootElement;
            Assert.True(regJson.GetProperty("ok").GetBoolean());
            Assert.True(regJson.GetProperty("consentRecorded").GetBoolean());

            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.True(await db.SysUserAccounts.AnyAsync(u => u.UserCode == "newtvan@dongdo.vn"));
        }
        finally
        {
            await CleanupAsync(app, client, efConn, dbPath);
        }
    }

    [Fact]
    public async Task TvanCopilot_EnforcesRbac_GeneratesLegalDocs_And_ConfirmsRetryHiloMessage()
    {
        var (app, guestClient, efConn, dbPath) = await StartServerAsync();
        try
        {
            // 1. Guest sees only check_cqt_transmission_status + generate_legal_doc_link
            var guestMeta = JsonDocument.Parse(await (await guestClient.GetAsync("/api/v1/copilot/meta")).Content.ReadAsStringAsync()).RootElement;
            Assert.Equal("TvanCopilot", guestMeta.GetProperty("persona").GetProperty("botName").GetString());
            var guestTools = guestMeta.GetProperty("allowedTools").EnumerateArray().Select(t => t.GetProperty("name").GetString()).ToList();
            Assert.Contains("check_cqt_transmission_status", guestTools);
            Assert.Contains("generate_legal_doc_link", guestTools);
            Assert.DoesNotContain("retry_failed_tvan_message", guestTools);

            var guestBlocked = await guestClient.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Retry gửi lại thông điệp đang chờ" });
            Assert.Equal(HttpStatusCode.Forbidden, guestBlocked.StatusCode);
            Assert.True(JsonDocument.Parse(await guestBlocked.Content.ReadAsStringAsync()).RootElement.GetProperty("blockedByRbac").GetBoolean());

            var addr = guestClient.BaseAddress!;

            // 2. Login as Kế toán thuế (ketoan@dongdo.vn / 123456): 3 read tools allowed, blocked 403 on retry
            var accHandler = new HttpClientHandler { UseCookies = true, CookieContainer = new CookieContainer() };
            using var accClient = new HttpClient(accHandler) { BaseAddress = addr };
            var accLogin = await accClient.PostAsJsonAsync("/api/v1/account/login", new { userCodeLogin = "ketoan@dongdo.vn", passwordLogin = "123456" });
            Assert.Equal(HttpStatusCode.OK, accLogin.StatusCode);

            var cqtRes = await accClient.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Kiểm tra trạng thái truyền nhận Hilo CQT" });
            Assert.Equal(HttpStatusCode.OK, cqtRes.StatusCode);
            Assert.Equal("check_cqt_transmission_status", JsonDocument.Parse(await cqtRes.Content.ReadAsStringAsync()).RootElement.GetProperty("toolExecuted").GetString());

            var legalRes = await accClient.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Tạo link tải 4 mẫu biên bản và quyết định pháp lý TT78" });
            Assert.Equal(HttpStatusCode.OK, legalRes.StatusCode);
            var legalJson = JsonDocument.Parse(await legalRes.Content.ReadAsStringAsync()).RootElement;
            Assert.Equal("generate_legal_doc_link", legalJson.GetProperty("toolExecuted").GetString());
            var links = legalJson.GetProperty("exportLinks").EnumerateArray().Select(l => l.GetProperty("url").GetString()).ToList();
            Assert.Equal(4, links.Count);

            // Download one returned legal PDF link and verify real %PDF-
            var pdfBytes = await accClient.GetByteArrayAsync(links[0]!);
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdfBytes, 0, 5));

            var accMutBlocked = await accClient.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Retry gửi lại thông điệp đang chờ" });
            Assert.Equal(HttpStatusCode.Forbidden, accMutBlocked.StatusCode);
            Assert.True(JsonDocument.Parse(await accMutBlocked.Content.ReadAsStringAsync()).RootElement.GetProperty("blockedByRbac").GetBoolean());

            // 3. Login as Vận hành TVAN (sales@dongdo.vn / 123456): all 4 tools allowed + Confirm Card before retry mutation
            var opsHandler = new HttpClientHandler { UseCookies = true, CookieContainer = new CookieContainer() };
            using var opsClient = new HttpClient(opsHandler) { BaseAddress = addr };
            var opsLogin = await opsClient.PostAsJsonAsync("/api/v1/account/login", new { userCodeLogin = "sales@dongdo.vn", passwordLogin = "123456" });
            Assert.Equal(HttpStatusCode.OK, opsLogin.StatusCode);

            var opsMeta = JsonDocument.Parse(await (await opsClient.GetAsync("/api/v1/copilot/meta")).Content.ReadAsStringAsync()).RootElement;
            Assert.Equal(4, opsMeta.GetProperty("allowedTools").GetArrayLength());

            var failedRes = await opsClient.PostAsJsonAsync("/api/v1/copilot/chat", new { message = "Liệt kê các thông điệp TVAN bị lỗi hoặc chờ retry" });
            Assert.Equal(HttpStatusCode.OK, failedRes.StatusCode);
            Assert.Equal("list_failed_tvan_messages", JsonDocument.Parse(await failedRes.Content.ReadAsStringAsync()).RootElement.GetProperty("toolExecuted").GetString());

            int retryQueueId;
            using (var scope = app.Services.CreateScope())
            {
                var qItem = await scope.ServiceProvider.GetRequiredService<AppDbContext>()
                    .TvanTransmissionQueue.FirstAsync(q => q.Status == "RETRY_SCHEDULED");
                retryQueueId = qItem.Id;
                Assert.Equal(1, qItem.AttemptCount);
            }

            var stageRes = await opsClient.PostAsJsonAsync("/api/v1/copilot/chat", new { message = $"Retry gửi lại thông điệp #{retryQueueId}" });
            Assert.Equal(HttpStatusCode.OK, stageRes.StatusCode);
            var actionId = JsonDocument.Parse(await stageRes.Content.ReadAsStringAsync()).RootElement.GetProperty("pendingAction").GetProperty("actionId").GetString();
            Assert.False(string.IsNullOrWhiteSpace(actionId));

            // Confirm-Before-Write invariant: queue item still RETRY_SCHEDULED before confirm
            using (var scope = app.Services.CreateScope())
            {
                var qItem = await scope.ServiceProvider.GetRequiredService<AppDbContext>()
                    .TvanTransmissionQueue.FirstAsync(q => q.Id == retryQueueId);
                Assert.Equal("RETRY_SCHEDULED", qItem.Status);
                Assert.Equal(1, qItem.AttemptCount);
            }

            // Confirm triggers real RetryHiloQueueItemAsync
            var confirmRes = await opsClient.PostAsync($"/api/v1/copilot/confirm/{actionId}", null);
            Assert.Equal(HttpStatusCode.OK, confirmRes.StatusCode);

            using (var scope = app.Services.CreateScope())
            {
                var qItem = await scope.ServiceProvider.GetRequiredService<AppDbContext>()
                    .TvanTransmissionQueue.FirstAsync(q => q.Id == retryQueueId);
                Assert.Equal("ACCEPTED", qItem.Status);
                Assert.Equal("202", qItem.ResponseCode);
                Assert.Equal(2, qItem.AttemptCount);
            }
        }
        finally
        {
            await CleanupAsync(app, guestClient, efConn, dbPath);
        }
    }
}
