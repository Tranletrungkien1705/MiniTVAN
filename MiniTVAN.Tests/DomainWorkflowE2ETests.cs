using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniTVAN.Controllers;
using MiniTVAN.Data;
using MiniTVAN.Models;
using MiniTVAN.Services;
using VinaCore.Core;
using Xunit;

namespace MiniTVAN.Tests;

/// <summary>
/// Full HTTP E2E workflow for MiniTVAN:
/// Guest 401 guard -> Admin Login -> Create Invoice -> Validate TT78 2.1.0 + &lt;TgTTTBChu&gt; ->
/// Sign XAdES / Submit CQT Message -> Export XML &lt;HDon + PDF %PDF-.
/// </summary>
public sealed class DomainWorkflowE2ETests
{
    private static async Task<(WebApplication app, HttpClient guestClient, HttpClient adminClient, SqliteConnection efConn, string dbPath)> StartTestHostAsync()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"minitvan_e2e_{Guid.NewGuid():N}.db");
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
        builder.Services.AddFleetObs();
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        builder.Services.AddAuthorization();
        builder.Services.AddControllers().AddApplicationPart(typeof(ApiV1Controller).Assembly);

        var app = builder.Build();
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await Seeder.SeedAsync(db);
            var testHash = TurboBService.HashPassword("E2eTvan#2026");
            foreach (var u in await db.SysUserAccounts.Where(x => x.UserCode == "admin@dongdo.vn").ToListAsync())
                u.UserPasswordHash = testHash;
            await db.SaveChangesAsync();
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
        var guestClient = new HttpClient(new HttpClientHandler { UseCookies = false }) { BaseAddress = new Uri(addr) };
        var adminClient = new HttpClient(new HttpClientHandler { UseCookies = true, CookieContainer = new CookieContainer() })
        {
            BaseAddress = new Uri(addr)
        };
        return (app, guestClient, adminClient, efConn, dbPath);
    }

    [Fact]
    public async Task EndToEnd_CreateInvoice_ValidateTT78_SignXAdes_SubmitCqt_And_ExportXmlPdf()
    {
        var (app, guestClient, adminClient, efConn, dbPath) = await StartTestHostAsync();
        try
        {
            // 1. Guest 401 guard
            var guestCreate = await guestClient.PostAsJsonAsync("/api/v1/invoices", new { nntId = 1, buyerName = "Guest" });
            Assert.Equal(HttpStatusCode.Unauthorized, guestCreate.StatusCode);

            var guestXml = await guestClient.GetAsync("/api/v1/invoices/1/xml");
            Assert.Equal(HttpStatusCode.Unauthorized, guestXml.StatusCode);

            var guestPdf = await guestClient.GetAsync("/api/v1/invoices/1/pdf");
            Assert.Equal(HttpStatusCode.Unauthorized, guestPdf.StatusCode);

            var guestExport = await guestClient.GetAsync("/api/v1/export/tvan.xlsx");
            Assert.Equal(HttpStatusCode.Unauthorized, guestExport.StatusCode);

            // 2. Admin Login
            var loginResp = await adminClient.PostAsJsonAsync("/api/v1/account/login", new
            {
                userCodeLogin = "admin@dongdo.vn",
                passwordLogin = "E2eTvan#2026"
            });
            Assert.Equal(HttpStatusCode.OK, loginResp.StatusCode);

            // 3. Pick a registered NNT and create an invoice
            var nnts = await adminClient.GetFromJsonAsync<JsonElement>("/api/v1/nnts");
            Assert.True(nnts.GetArrayLength() > 0);
            int nntId = 0;
            foreach (var n in nnts.EnumerateArray())
            {
                if (n.GetProperty("regStatus").GetInt32() == (int)RegStatus.Registered)
                {
                    nntId = n.GetProperty("id").GetInt32();
                    break;
                }
            }
            if (nntId == 0)
            {
                var createNntResp = await adminClient.PostAsJsonAsync("/api/v1/nnts", new
                {
                    mst = "0109887766",
                    name = "Công ty E2E Phát Hành HĐĐT",
                    address = "Hà Nội"
                });
                Assert.Equal(HttpStatusCode.OK, createNntResp.StatusCode);
                nntId = (await createNntResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
                await adminClient.PostAsync($"/api/v1/nnts/{nntId}/register", null);
            }

            var createInvResp = await adminClient.PostAsJsonAsync("/api/v1/invoices", new
            {
                nntId,
                symbol = "1C26TAA",
                buyerName = "Công ty Cổ phần Kiểm thử E2E",
                buyerMst = "0108765432",
                buyerAddress = "Số 18 Cầu Giấy, Hà Nội",
                amount = 15000000m,
                vatRate = 10m,
                paymentMethodCode = "TM/CK",
                issuedDate = DateTime.Today
            });
            Assert.Equal(HttpStatusCode.OK, createInvResp.StatusCode);
            var invoiceId = (await createInvResp.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
            Assert.True(invoiceId > 0);

            // 4. Allocate sequential invoice number (SHDon) & Validate TT78 2.1.0 + <TgTTTBChu> via xml-inspect
            var provideNoResp = await adminClient.PostAsync($"/api/v1/invoices/{invoiceId}/provide-no", null);
            Assert.Equal(HttpStatusCode.OK, provideNoResp.StatusCode);

            var inspectPre = await adminClient.GetFromJsonAsync<JsonElement>($"/api/v1/invoices/{invoiceId}/xml-inspect");
            Assert.True(inspectPre.GetProperty("ok").GetBoolean());
            Assert.True(inspectPre.GetProperty("xmlWellFormed").GetBoolean());
            Assert.Equal("2.1.0", inspectPre.GetProperty("pBanVersion").GetString());
            var preXml = inspectPre.GetProperty("xml").GetString()!;
            Assert.Contains("<PBan>2.1.0</PBan>", preXml);
            Assert.Contains("<HDon>", preXml);
            Assert.Contains("<TgTTTBChu>", preXml);
            Assert.Contains("đồng", preXml, StringComparison.OrdinalIgnoreCase);

            // 5. Sign XAdES + Submit CQT Message
            var signResp = await adminClient.PostAsJsonAsync($"/api/v1/invoices/{invoiceId}/sign", new
            {
                signedDate = DateTime.Today,
                serialNumberCa = "54010102030405060708090A"
            });
            Assert.Equal(HttpStatusCode.OK, signResp.StatusCode);
            var signJson = await signResp.Content.ReadFromJsonAsync<JsonElement>();
            Assert.True(signJson.GetProperty("ok").GetBoolean());
            var invAfterSign = signJson.GetProperty("invoice");
            Assert.Equal((int)InvoiceStatus.Accepted, invAfterSign.GetProperty("status").GetInt32());
            Assert.False(string.IsNullOrWhiteSpace(invAfterSign.GetProperty("tctCode").GetString()));

            var inspectPost = await adminClient.GetFromJsonAsync<JsonElement>($"/api/v1/invoices/{invoiceId}/xml-inspect");
            Assert.True(inspectPost.GetProperty("signatureValid").GetBoolean());
            var postChecklist = inspectPost.GetProperty("checklist").EnumerateArray().ToList();
            var failedChecks = postChecklist.Where(c => c.GetProperty("status").GetString() == "FAIL")
                .Select(c => $"{c.GetProperty("code").GetString()}:{c.GetProperty("detail").GetString()}")
                .ToList();
            Assert.True(failedChecks.Count == 0, $"Unexpected TT78 FAIL checks: {string.Join("; ", failedChecks)}");
            Assert.True(inspectPost.GetProperty("passedCount").GetInt32() >= 10,
                $"Expected >=10 PASS checks, got {inspectPost.GetProperty("passedCount").GetInt32()}");

            var detailJson = await adminClient.GetFromJsonAsync<JsonElement>($"/api/v1/invoices/{invoiceId}");
            var messages = detailJson.GetProperty("messages");
            Assert.True(messages.GetArrayLength() >= 2);

            // 6. Export XML <HDon + PDF %PDF- + XLSX
            var xmlResp = await adminClient.GetAsync($"/api/v1/invoices/{invoiceId}/xml");
            Assert.Equal(HttpStatusCode.OK, xmlResp.StatusCode);
            var xmlContent = await xmlResp.Content.ReadAsStringAsync();
            Assert.Contains("<HDon>", xmlContent);
            Assert.Contains("<TgTTTBChu>", xmlContent);
            Assert.Contains("Signature", xmlContent);

            var pdfResp = await adminClient.GetAsync($"/api/v1/invoices/{invoiceId}/pdf");
            Assert.Equal(HttpStatusCode.OK, pdfResp.StatusCode);
            var pdfBytes = await pdfResp.Content.ReadAsByteArrayAsync();
            Assert.True(pdfBytes.Length > 300);
            Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(pdfBytes, 0, 5));
        }
        finally
        {
            guestClient.Dispose();
            adminClient.Dispose();
            await app.StopAsync();
            await app.DisposeAsync();
            await efConn.DisposeAsync();
            SqliteConnection.ClearAllPools();
            if (File.Exists(dbPath)) File.Delete(dbPath);
        }
    }

    [Fact]
    public async Task ForgetPassword_NeverReturnsResetCode_And_OnlyAdminCanListCodes()
    {
        var (app, guestClient, adminClient, efConn, dbPath) = await StartTestHostAsync();
        try
        {
            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                foreach (var u in await db.SysUserAccounts.Where(x => x.UserCode == "sales@dongdo.vn").ToListAsync())
                    u.UserPasswordHash = TurboBService.HashPassword("E2eTvan#2026");
                await db.SaveChangesAsync();
            }

            var forget = await guestClient.PostAsJsonAsync("/api/v1/account/forget", new { email = "admin@dongdo.vn" });
            Assert.Equal(HttpStatusCode.OK, forget.StatusCode);
            Assert.DoesNotContain("RST-", await forget.Content.ReadAsStringAsync());

            var legacy = await guestClient.PostAsJsonAsync("/api/v1/register/forget-password", new { email = "admin@dongdo.vn" });
            var legacyBody = await legacy.Content.ReadAsStringAsync();
            Assert.Equal(HttpStatusCode.OK, legacy.StatusCode);
            Assert.DoesNotContain("resetCode", legacyBody, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("tokenHash", legacyBody, StringComparison.OrdinalIgnoreCase);

            Assert.Equal(HttpStatusCode.Unauthorized, (await guestClient.GetAsync("/api/v1/account/resets")).StatusCode);

            (await adminClient.PostAsJsonAsync("/api/v1/account/login", new { userCodeLogin = "sales@dongdo.vn", passwordLogin = "E2eTvan#2026" })).EnsureSuccessStatusCode();
            Assert.Equal(HttpStatusCode.Forbidden, (await adminClient.GetAsync("/api/v1/account/resets")).StatusCode);

            (await adminClient.PostAsJsonAsync("/api/v1/account/login", new { userCodeLogin = "admin@dongdo.vn", passwordLogin = "E2eTvan#2026" })).EnsureSuccessStatusCode();
            Assert.Contains("RST-", await adminClient.GetStringAsync("/api/v1/account/resets"));
        }
        finally
        {
            guestClient.Dispose();
            adminClient.Dispose();
            await app.StopAsync();
            await app.DisposeAsync();
            await efConn.DisposeAsync();
            SqliteConnection.ClearAllPools();
            if (File.Exists(dbPath)) File.Delete(dbPath);
        }
    }
}
