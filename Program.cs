using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MiniTVAN.Data;
using MiniTVAN.Endpoints;
using MiniTVAN.Models;
using MiniTVAN.Services;
using Serilog;
using VinaCore.Core;
using VinaCore.Core.Auth;

JwtSecurityTokenHandler.DefaultMapInboundClaims = false;

AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
FleetObs.ConfigureLogger("minitvan");   // Serilog + OpenSearch(Bonsai) + correlation-id

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog();
builder.WebHost.UseUrls($"http://0.0.0.0:{Environment.GetEnvironmentVariable("PORT") ?? "8080"}");

var conn = Environment.GetEnvironmentVariable("CONNECTION_STRING")
    ?? builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=minitvan.db";
var usePostgres = DbUtil.IsPostgres(conn);
builder.Services.AddDbContext<AppDbContext>(o =>
{
    if (usePostgres) o.UseNpgsql(DbUtil.ToNpgsql(conn));
    else o.UseSqlite(conn);
});
builder.Services.AddScoped<ITenantContext, TenantContext>();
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
builder.Services.AddScoped<IRecurringBillingService, RecurringBillingService>();
builder.Services.AddHostedService<AutoRenewalWorker>();
builder.Services.AddMiniTvanVinaPlatform(conn);
builder.Services.AddFleetObs();   // Redis cache + Swagger + endpoints explorer
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});
builder.Services.AddHttpClient();
builder.Services.AddControllers();

var ssoAuthority = Environment.GetEnvironmentVariable("SSO_AUTHORITY");
if (string.IsNullOrWhiteSpace(ssoAuthority))
{
    if (builder.Environment.IsProduction())
        throw new InvalidOperationException("SSO_AUTHORITY is required in Production.");
    ssoAuthority = "http://localhost:5099";
}
ssoAuthority = ssoAuthority.TrimEnd('/');
if (Uri.TryCreate(ssoAuthority, UriKind.Absolute, out var ssoUri) && string.Equals(ssoUri.Host, "minisso" + ".onrender.com", StringComparison.OrdinalIgnoreCase))
{
    ssoAuthority = "https://minisso-pw2f.onrender.com";
    Environment.SetEnvironmentVariable("SSO_AUTHORITY", ssoAuthority);
}
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.Authority = ssoAuthority;
        o.RequireHttpsMetadata = ssoAuthority.StartsWith("https", StringComparison.OrdinalIgnoreCase);
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = ssoAuthority,
            ValidateAudience = false,
            ValidateLifetime = true,
            NameClaimType = "name",
            RoleClaimType = "role"
        };
        o.Events = new JwtBearerEvents
        {
            OnMessageReceived = ctx =>
            {
                if (string.IsNullOrEmpty(ctx.Token)
                    && ctx.Request.Cookies.TryGetValue("vc_access_token", out var tok)
                    && !string.IsNullOrWhiteSpace(tok))
                {
                    ctx.Token = tok;
                }
                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddAuthorization();

var app = builder.Build();
app.UseForwardedHeaders();

static async Task InitializeDatabaseAsync(IServiceProvider services, Microsoft.Extensions.Logging.ILogger logger, string conn)
{
    await using var startupLock = await VinaCore.Core.Data.VinaSafeMigrator.LockStartupAsync(conn, "minitvan");
    using var scope = services.CreateScope();
    await Seeder.SeedAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>(), services.GetRequiredService<IHostEnvironment>().IsProduction());
    logger.LogInformation("Khởi tạo cơ sở dữ liệu MiniTVAN hoàn tất.");
}

if (usePostgres && !app.Environment.IsEnvironment("Testing"))
{
    app.Lifetime.ApplicationStarted.Register(() =>
    {
        _ = Task.Run(async () =>
        {
            for (var attempt = 1; attempt <= 2; attempt++)
            {
                try
                {
                    await InitializeDatabaseAsync(app.Services, app.Logger, conn);
                    return;
                }
                catch (Exception ex)
                {
                    app.Logger.LogError(ex, "Lỗi khi seed dữ liệu PostgreSQL trên nền (lần {Attempt}/2).", attempt);
                    if (attempt < 2)
                        await Task.Delay(TimeSpan.FromSeconds(3));
                }
            }
        });
    });
}
else
{
    await InitializeDatabaseAsync(app.Services, app.Logger, conn);
}

app.UseFleetObs();
FleetObs.ReportLicense(ssoAuthority, "minitvan");   // correlation middleware + request logging + swagger

app.UseVinaSsoSilentRefresh();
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
app.Use(MiniTVAN.Services.AccountGate.InvokeAsync);
app.Use(AccountWriteGuard.InvokeAsync);

app.Use(async (ctx, next) =>
{
    var key = ctx.Request.Headers["X-Api-Key"].FirstOrDefault();
    if (string.IsNullOrWhiteSpace(key)) ctx.Request.Cookies.TryGetValue(TenantContext.CookieName, out key);
    if (!string.IsNullOrWhiteSpace(key))
    {
        using var lookup = app.Services.CreateScope();
        var ldb = lookup.ServiceProvider.GetRequiredService<AppDbContext>();
        var org = await ldb.Orgs.FirstOrDefaultAsync(o => o.ApiKey == key);
        if (org != null)
        {
            ctx.RequestServices.GetRequiredService<ITenantContext>().OrgId = org.Id;
            // Khóa mặc định nằm công khai trong mã nguồn nên không được coi là xác thực ở Production.
            if (ctx.Request.Headers.ContainsKey("X-Api-Key")
                && !(app.Environment.IsProduction() && org.ApiKey == TenantContext.DefaultApiKey))
                ctx.Items["api_key_ok"] = true;
        }
    }
    await next();
});
app.Use(MiniTVAN.Services.SessionTenant.InvokeAsync);

app.Use(async (ctx, next) =>
{
    if (ctx.Request.Path.Equals("/index.html", StringComparison.OrdinalIgnoreCase))
    {
        ctx.Response.Redirect("/" + ctx.Request.QueryString.Value, permanent: true);
        return;
    }
    await next();
});
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapGet("/healthz", () => "ok");

// API cho hệ thống ngoài: phải đăng nhập hoặc gửi X-Api-Key hợp lệ.
static async ValueTask<object?> RequireCaller(EndpointFilterInvocationContext c, EndpointFilterDelegate next) =>
    c.HttpContext.User.Identity?.IsAuthenticated == true || c.HttpContext.Items.ContainsKey("api_key_ok")
        ? await next(c)
        : Results.Json(new { error = "Cần đăng nhập hoặc X-Api-Key hợp lệ." }, statusCode: 401);

app.MapGet("/api/summary", async (ITvanService svc) =>
{
    var d = await svc.DashboardAsync();
    return Results.Ok(new { nnts = d.Nnts, registered = d.Registered, invoices = d.Invoices, accepted = d.Accepted, rejected = d.Rejected, acceptedValue = d.AcceptedValue });
}).AddEndpointFilter(RequireCaller);

// Tra cứu HĐ công khai theo mã CQT (xuyên tenant) — như trang tra cứu của Tổng cục Thuế.
app.MapGet("/api/lookup/{code}", async (string code, ITvanService svc) =>
{
    var i = await svc.LookupByCodeAsync(code);
    if (i == null) return Results.NotFound(new { error = "Không tìm thấy hóa đơn hợp lệ với mã này." });
    return Results.Ok(new { tctCode = i.TctCode, symbol = i.Symbol, no = i.No, seller = i.Nnt?.Name, sellerMst = i.Nnt?.Mst, buyer = i.BuyerName, i.Amount, i.VatAmount, i.Total, issued = i.IssuedDate, status = i.Status.ToString() });
});

// Webhook giả lập TCT đẩy kết quả về (minh họa luồng bất đồng bộ).
app.MapPost("/api/tct/callback", async (TctCallback cb, AppDbContext db) =>
{
    var inv = await db.Invoices.FirstOrDefaultAsync(i => i.TctCode == cb.TctCode);
    if (inv == null) return Results.NotFound();
    db.Messages.Add(new TranMessage { InvoiceId = inv.Id, NntId = inv.NntId, Type = MsgType.SendInvoice, Dir = MsgDir.In, Code = cb.Code, Text = cb.Text });
    await db.SaveChangesAsync();
    return Results.Ok(new { received = true });
}).AddEndpointFilter(RequireCaller);

// Hệ ngoài (MiniService, DMS...) đẩy hóa đơn để phát hành + truyền TCT (cần X-Api-Key).
app.MapPost("/api/invoices", async (ExtInvoiceDto dto, ITvanService svc) =>
{
    var r = await svc.ExternalIssueAsync(dto.SellerMst ?? "", dto.SellerName, dto.BuyerName ?? "", dto.BuyerMst, dto.BuyerAddress, dto.Amount, dto.VatRate, dto.DocRef, dto.Lines);
    return r.ok
        ? Results.Ok(new { id = r.id, tctCode = r.tctCode, status = r.status })
        : Results.BadRequest(new { id = r.id, status = r.status, error = r.msg, tctCode = r.tctCode });
}).AddEndpointFilter(RequireCaller);

app.MapPost("/api/orgs/register", async (RegisterOrgDto dto, AppDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(dto.Name)) return Results.BadRequest(new { error = "Cần Name." });
    var org = new Org { Name = dto.Name.Trim(), ApiKey = "tvan_" + Guid.NewGuid().ToString("N") };
    db.Orgs.Add(org); await db.SaveChangesAsync();
    return Results.Ok(new { orgId = org.Id, apiKey = org.ApiKey });
}).RequireAuthorization(p => p.RequireAssertion(c => TvanActorAuth.IsAdmin(c.User)));

// Import NNT (người nộp thuế) thật từ danh sách đại lý HTC (dedupe theo Mst)
app.MapPost("/api/import/nnts", async (List<ImportNntDto> rows, AppDbContext db, ITenantContext tc) =>
{
    if (rows == null || rows.Count == 0) return Results.BadRequest(new { error = "Không có dữ liệu." });
    int added = 0, skipped = 0;
    var orgId = tc.OrgId;
    foreach (var row in rows)
    {
        if (string.IsNullOrWhiteSpace(row.Mst)) { skipped++; continue; }
        if (await db.Nnts.AnyAsync(n => n.OrgId == orgId && n.Mst == row.Mst.Trim())) { skipped++; continue; }
        db.Nnts.Add(new Nnt { OrgId = orgId, Mst = row.Mst.Trim(), Name = row.Name ?? row.Mst.Trim(), Address = row.Address, Email = row.Email, RegStatus = RegStatus.Registered, RegisteredAt = DateTime.UtcNow.AddDays(-30) });
        added++;
    }
    await db.SaveChangesAsync();
    return Results.Ok(new { added, skipped, total = added + skipped });
}).AddEndpointFilter(RequireCaller);

// Import hóa đơn thật từ HTC (dedupe theo NntId+Symbol+No)
app.MapPost("/api/import/invoices", async (List<ImportInvDto> rows, AppDbContext db, ITenantContext tc) =>
{
    if (rows == null || rows.Count == 0) return Results.BadRequest(new { error = "Không có dữ liệu." });
    int added = 0, skipped = 0;
    var orgId = tc.OrgId;
    foreach (var row in rows)
    {
        if (string.IsNullOrWhiteSpace(row.SellerMst) || string.IsNullOrWhiteSpace(row.No)) { skipped++; continue; }
        var nnt = await db.Nnts.FirstOrDefaultAsync(n => n.OrgId == orgId && n.Mst == row.SellerMst.Trim());
        if (nnt == null) { skipped++; continue; }
        var sym = (row.Symbol ?? "1C26TAA").Trim();
        var no = row.No.Trim();
        if (await db.Invoices.AnyAsync(i => i.OrgId == orgId && i.NntId == nnt.Id && i.Symbol == sym && i.No == no)) { skipped++; continue; }
        db.Invoices.Add(new Invoice
        {
            OrgId = orgId, NntId = nnt.Id, Symbol = sym, No = no,
            BuyerName = row.BuyerName ?? "", BuyerMst = row.BuyerMst, BuyerAddress = row.BuyerAddress,
            Amount = row.Amount, VatRate = row.VatRate is >= 0 and var rate ? rate : 10,
            IssuedDate = row.IssuedDate ?? DateTime.Today,
            Status = InvoiceStatus.Accepted,
            TctCode = row.TctCode ?? $"TC{DateTime.UtcNow:yyyyMMdd}{no.PadLeft(8, '0')}",
            SentAt = DateTime.UtcNow.AddDays(-7)
        });
        added++;
    }
    await db.SaveChangesAsync();
    return Results.Ok(new { added, skipped, total = added + skipped });
}).AddEndpointFilter(RequireCaller);

app.UseVinaCorePlatform();
app.MapGroup("").RequireAuthorization().MapWebhookDlqEndpoints();
app.MapControllers();
app.MapVinaSsoAuthEndpoints(o =>
{
    o.Authority = ssoAuthority;
});
app.MapFallbackToFile("index.html");
app.Run();

record TctCallback(string TctCode, string Code, string Text);
record ExtInvoiceDto(string? SellerMst, string? SellerName, string? BuyerName, string? BuyerMst, string? BuyerAddress, decimal Amount, decimal? VatRate, string? DocRef, List<ExtInvoiceLine>? Lines = null);
record RegisterOrgDto(string Name);
record ImportNntDto(string? Mst, string? Name, string? Address, string? Email);
record ImportInvDto(string? SellerMst, string? Symbol, string? No, string? BuyerName, string? BuyerMst, string? BuyerAddress, decimal Amount, decimal? VatRate, DateTime? IssuedDate, string? TctCode);
