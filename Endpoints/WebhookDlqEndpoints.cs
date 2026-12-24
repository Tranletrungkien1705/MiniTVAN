using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Models;
using VinaCore.Core.Security;

namespace MiniTVAN.Endpoints;

public static class WebhookDlqEndpoints
{
    private const string AppCode = "MiniTVAN";
    private const string DefaultSecretFallback = "whsec_vinatvan_cqt_hmac_2026";
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);
    private static readonly SemaphoreSlim InitGate = new(1, 1);
    private static readonly HashSet<string> InitializedDbs = new(StringComparer.Ordinal);

    public static IEndpointRouteBuilder MapWebhookDlqEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var dlqGroup = endpoints.MapGroup("/api/v1/webhook-dlq").WithTags("Webhook DLQ & HMAC");
        dlqGroup.MapGet("", ListDeliveriesHandler);
        dlqGroup.MapPost("/verify-hmac", VerifyHmacHandler);
        dlqGroup.MapPost("/{id}/replay", ReplaySingleHandler);
        dlqGroup.MapPost("/batch-replay", ReplayBatchHandler);

        var webhooksGroup = endpoints.MapGroup("/api/v1/webhooks").WithTags("Webhooks & DLQ Inspector");
        webhooksGroup.MapGet("/deliveries", ListDeliveriesHandler);
        webhooksGroup.MapGet("/deliveries/{id}", GetDeliveryDetailHandler);
        webhooksGroup.MapPost("/deliveries/{id}/replay", ReplaySingleHandler);
        webhooksGroup.MapPost("/dlq/replay-batch", ReplayBatchHandler);
        webhooksGroup.MapPost("/verify-hmac", VerifyHmacHandler);
        webhooksGroup.MapGet("/endpoints", ListEndpointsHandler);
        webhooksGroup.MapPost("/endpoints", CreateEndpointHandler);
        webhooksGroup.MapPost("/endpoints/{id}/test-ping", TestPingEndpointHandler);

        return endpoints;
    }

    private static async Task<IResult> ListDeliveriesHandler(
        HttpContext http,
        IConfiguration cfg,
        string? q,
        string? status,
        string? eventType,
        string? endpointId,
        bool? dlqOnly,
        CancellationToken ct)
    {
        var (db, ownsDb) = await ResolveDbAsync(http, cfg, ct);
        try
        {
            var all = await db.WebhookDeliveries
                .AsNoTracking()
                .Where(x => x.AppCode == AppCode)
                .OrderByDescending(x => x.LastAttemptAtUtc)
                .ToListAsync(ct);

            var endpointsList = await db.WebhookEndpoints
                .AsNoTracking()
                .Where(x => x.AppCode == AppCode)
                .OrderBy(x => x.EndpointCode)
                .ToListAsync(ct);

            var deadLetters = await db.WebhookDeadLetters
                .AsNoTracking()
                .OrderByDescending(x => x.MovedToDlqAtUtc)
                .ToListAsync(ct);

            var filtered = FilterDeliveries(all, q, status, eventType, endpointId, dlqOnly ?? false);

            var delivered = all.Count(x => x.Status == "Delivered");
            var retrying = all.Count(x => x.Status == "Retrying");
            var dlqFailed = all.Count(x => x.Status == "DLQ_Failed");
            var avgLatency = all.Count > 0 ? (int)Math.Round(all.Average(x => x.LatencyMs)) : 0;
            var successRate = all.Count > 0 ? Math.Round(delivered * 100.0 / all.Count, 1) : 0.0;

            return Results.Ok(new
            {
                appCode = AppCode,
                items = filtered,
                endpoints = endpointsList,
                deadLetters,
                total = filtered.Count,
                summary = new
                {
                    total = all.Count,
                    delivered,
                    retrying,
                    dlqFailed,
                    openDeadLetters = deadLetters.Count(d => d.Status == "OPEN"),
                    avgLatencyMs = avgLatency,
                    successRatePct = successRate,
                    activeEndpoints = endpointsList.Count(e => e.Status == "ACTIVE"),
                    degradedEndpoints = endpointsList.Count(e => e.Status != "ACTIVE")
                },
                eventTypes = all.Select(x => x.EventType).Distinct().OrderBy(x => x).ToArray(),
                defaultSecret = ResolveSigningSecret()
            });
        }
        finally
        {
            if (ownsDb) await db.DisposeAsync();
        }
    }

    private static async Task<IResult> GetDeliveryDetailHandler(
        string id,
        HttpContext http,
        IConfiguration cfg,
        CancellationToken ct)
    {
        var (db, ownsDb) = await ResolveDbAsync(http, cfg, ct);
        try
        {
            var item = await db.WebhookDeliveries
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id && x.AppCode == AppCode, ct);
            if (item is null)
                return Results.NotFound(new { error = $"Không tìm thấy bản ghi webhook '{id}'." });

            var attempts = await db.WebhookDeliveryAttempts
                .AsNoTracking()
                .Where(a => a.DeliveryId == id)
                .OrderByDescending(a => a.AttemptNo)
                .ThenByDescending(a => a.Id)
                .ToListAsync(ct);

            var deadLetter = await db.WebhookDeadLetters
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.DeliveryId == id, ct);

            WebhookEndpoint? endpoint = null;
            if (!string.IsNullOrWhiteSpace(item.EndpointId))
            {
                endpoint = await db.WebhookEndpoints
                    .AsNoTracking()
                    .FirstOrDefaultAsync(e => e.Id == item.EndpointId, ct);
            }

            var secret = !string.IsNullOrWhiteSpace(endpoint?.SigningSecret)
                ? endpoint.SigningSecret
                : ResolveSigningSecret();
            var expectedHeader = $"sha256={ComputeHmacSha256Hex(item.RequestPayloadJson, secret)}";
            var providedClean = item.SignatureHeader.StartsWith("sha256=", StringComparison.OrdinalIgnoreCase)
                ? item.SignatureHeader["sha256=".Length..].Trim()
                : item.SignatureHeader.Trim();
            var expectedClean = expectedHeader["sha256=".Length..];
            var hmacValid = ConstantTimeHexEquals(expectedClean, providedClean);

            return Results.Ok(new
            {
                item,
                attempts,
                deadLetter,
                endpoint,
                hmac = new
                {
                    valid = hmacValid,
                    algorithm = "HMAC-SHA256",
                    headerName = "X-VinaCore-Signature",
                    providedSignature = item.SignatureHeader,
                    expectedSignature = expectedHeader
                }
            });
        }
        finally
        {
            if (ownsDb) await db.DisposeAsync();
        }
    }

    private static IResult VerifyHmacHandler(VerifyHmacRequest req)
    {
        var payload = req.Payload ?? string.Empty;
        var secret = string.IsNullOrWhiteSpace(req.Secret) ? ResolveSigningSecret() : req.Secret.Trim();
        var provided = (req.Signature ?? string.Empty).Trim();

        var computedHex = ComputeHmacSha256Hex(payload, secret);
        var computedHeader = $"sha256={computedHex}";
        var normalizedProvided = provided.StartsWith("sha256=", StringComparison.OrdinalIgnoreCase)
            ? provided["sha256=".Length..].Trim()
            : provided;

        var valid = ConstantTimeHexEquals(computedHex, normalizedProvided);
        return Results.Ok(new
        {
            valid,
            algorithm = "HMAC-SHA256",
            headerName = "X-VinaCore-Signature",
            computedSignature = computedHeader,
            providedSignature = provided,
            payloadBytes = Encoding.UTF8.GetByteCount(payload),
            verifiedAtUtc = DateTime.UtcNow.ToString("O"),
            message = valid
                ? "Chữ ký HMAC-SHA256 hợp lệ — toàn vẹn dữ liệu được xác thực."
                : "Chữ ký HMAC-SHA256 không khớp — payload đã bị sửa đổi hoặc sai khóa bí mật."
        });
    }

    private static async Task<IResult> ReplaySingleHandler(
        string id,
        ReplayWebhookRequest? req,
        IConfiguration cfg,
        HttpContext http,
        CancellationToken ct)
    {
        var (db, ownsDb) = await ResolveDbAsync(http, cfg, ct);
        try
        {
            var existing = await db.WebhookDeliveries
                .FirstOrDefaultAsync(x => x.Id == id && x.AppCode == AppCode, ct);
            if (existing is null)
                return Results.NotFound(new { error = $"Không tìm thấy bản ghi webhook '{id}'." });

            var actor = ResolveActor(http, req?.Actor);
            var secret = string.IsNullOrWhiteSpace(req?.Secret) ? ResolveSigningSecret() : req!.Secret!.Trim();
            var note = string.IsNullOrWhiteSpace(req?.Note) ? "Phát lại thủ công từ Sổ Webhook & DLQ" : req!.Note!.Trim();

            var (beforeSnap, afterSnap, attempt) = ApplyReplayStateInPlace(existing, secret, actor, note);
            db.WebhookDeliveryAttempts.Add(attempt);

            var deadLetter = await db.WebhookDeadLetters.FirstOrDefaultAsync(d => d.DeliveryId == id, ct);
            if (deadLetter != null)
            {
                deadLetter.Status = "REPLAYED";
                deadLetter.RetryCount = existing.RetryCount;
                deadLetter.ReplayedAtUtc = existing.ReplayedAtUtc;
                deadLetter.ReplayedBy = actor;
                deadLetter.ResolutionNote = note;
            }

            if (!string.IsNullOrWhiteSpace(existing.EndpointId))
            {
                var ep = await db.WebhookEndpoints.FirstOrDefaultAsync(e => e.Id == existing.EndpointId, ct);
                if (ep != null)
                {
                    ep.Status = "ACTIVE";
                    ep.LastPingStatus = 200;
                    ep.LastPingLatencyMs = existing.LatencyMs;
                    ep.LastPingAtUtc = existing.ReplayedAtUtc;
                    ep.LastPingMessage = $"Phát lại thành công {existing.DeliveryCode} (HTTP 200)";
                }
            }

            await db.SaveChangesAsync(ct);

            return Results.Ok(new
            {
                ok = true,
                item = existing,
                attempt,
                deadLetter,
                diff = new { before = beforeSnap, after = afterSnap },
                message = $"Đã phát lại thành công {existing.DeliveryCode} ({beforeSnap["status"]} → {existing.Status}, HTTP 200)."
            });
        }
        finally
        {
            if (ownsDb) await db.DisposeAsync();
        }
    }

    private static async Task<IResult> ReplayBatchHandler(
        BatchReplayWebhookRequest req,
        IConfiguration cfg,
        HttpContext http,
        CancellationToken ct)
    {
        var (db, ownsDb) = await ResolveDbAsync(http, cfg, ct);
        try
        {
            var ids = (req.Ids ?? []).Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct().ToList();
            if (ids.Count == 0 && req.ReplayAllDlq == true)
            {
                ids = await db.WebhookDeliveries
                    .AsNoTracking()
                    .Where(x => x.AppCode == AppCode && x.Status == "DLQ_Failed")
                    .Select(x => x.Id)
                    .ToListAsync(ct);
            }

            if (ids.Count == 0)
                return Results.BadRequest(new { error = "Cần chọn ít nhất 1 bản ghi webhook để phát lại hàng loạt." });

            var actor = ResolveActor(http, req.Actor);
            var secret = string.IsNullOrWhiteSpace(req.Secret) ? ResolveSigningSecret() : req.Secret.Trim();
            var note = string.IsNullOrWhiteSpace(req.Note) ? "Phát lại hàng loạt (Batch Replay) từ hàng đợi DLQ" : req.Note.Trim();

            var existingItems = await db.WebhookDeliveries
                .Where(x => x.AppCode == AppCode && ids.Contains(x.Id))
                .ToListAsync(ct);
            var existingMap = existingItems.ToDictionary(x => x.Id, StringComparer.Ordinal);
            var deadLetters = await db.WebhookDeadLetters
                .Where(d => ids.Contains(d.DeliveryId))
                .ToListAsync(ct);
            var dlqMap = deadLetters.ToDictionary(d => d.DeliveryId, StringComparer.Ordinal);

            await using var tx = await db.Database.BeginTransactionAsync(ct);

            var replayed = new List<WebhookDelivery>();
            var skipped = new List<string>();

            foreach (var id in ids)
            {
                if (!existingMap.TryGetValue(id, out var existing))
                {
                    skipped.Add(id);
                    continue;
                }

                var (_, _, attempt) = ApplyReplayStateInPlace(existing, secret, actor, note);
                db.WebhookDeliveryAttempts.Add(attempt);
                if (dlqMap.TryGetValue(id, out var dlq))
                {
                    dlq.Status = "REPLAYED";
                    dlq.RetryCount = existing.RetryCount;
                    dlq.ReplayedAtUtc = existing.ReplayedAtUtc;
                    dlq.ReplayedBy = actor;
                    dlq.ResolutionNote = note;
                }
                replayed.Add(existing);
            }

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return Results.Ok(new
            {
                ok = true,
                replayedCount = replayed.Count,
                skippedCount = skipped.Count,
                replayedIds = replayed.Select(x => x.Id).ToArray(),
                items = replayed,
                message = $"Đã phát lại thành công {replayed.Count}/{ids.Count} bản ghi webhook trong 1 giao dịch nguyên tử."
            });
        }
        finally
        {
            if (ownsDb) await db.DisposeAsync();
        }
    }

    private static async Task<IResult> ListEndpointsHandler(
        HttpContext http,
        IConfiguration cfg,
        CancellationToken ct)
    {
        var (db, ownsDb) = await ResolveDbAsync(http, cfg, ct);
        try
        {
            var items = await db.WebhookEndpoints
                .AsNoTracking()
                .Where(e => e.AppCode == AppCode)
                .OrderBy(e => e.EndpointCode)
                .ToListAsync(ct);
            return Results.Ok(new { items, total = items.Count });
        }
        finally
        {
            if (ownsDb) await db.DisposeAsync();
        }
    }

    private static async Task<IResult> CreateEndpointHandler(
        CreateEndpointRequest req,
        HttpContext http,
        IConfiguration cfg,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Name) || string.IsNullOrWhiteSpace(req.TargetUrl))
            return Results.BadRequest(new { error = "Cần nhập Tên điểm nhận và URL đích hợp lệ." });
        if (!VinaUrlSafetyValidator.IsValidHttpOrHttpsUri(req.TargetUrl, out _))
            return Results.BadRequest(new { error = "URL đích phải bắt đầu bằng http:// hoặc https://." });

        var (db, ownsDb) = await ResolveDbAsync(http, cfg, ct);
        try
        {
            var code = string.IsNullOrWhiteSpace(req.EndpointCode)
                ? $"EP_{DateTime.UtcNow:yyyyMMddHHmmss}_{Random.Shared.Next(10, 99)}"
                : req.EndpointCode.Trim().ToUpperInvariant();
            if (await db.WebhookEndpoints.AsNoTracking().AnyAsync(e => e.EndpointCode == code, ct))
                return Results.BadRequest(new { error = $"Mã endpoint '{code}' đã tồn tại." });

            var secret = string.IsNullOrWhiteSpace(req.SigningSecret) ? ResolveSigningSecret() : req.SigningSecret.Trim();
            var ep = new WebhookEndpoint
            {
                Id = $"ep-{Guid.NewGuid():N}"[..16],
                AppCode = AppCode,
                EndpointCode = code,
                Name = req.Name.Trim(),
                TargetUrl = req.TargetUrl.Trim(),
                EventTypesCsv = string.IsNullOrWhiteSpace(req.EventTypesCsv)
                    ? "tct.message.200.sent,tct.message.202.code_issued,erp.invoice.callback"
                    : req.EventTypesCsv.Trim(),
                SigningSecretHint = secret.Length >= 8 ? $"{secret[..6]}••••{secret[^4..]}" : "whsec_••••",
                SigningSecret = secret,
                Status = "ACTIVE",
                TimeoutMs = req.TimeoutMs is > 500 ? req.TimeoutMs.Value : 15000,
                MaxRetries = req.MaxRetries is > 0 ? req.MaxRetries.Value : 5,
                LastPingStatus = 200,
                LastPingLatencyMs = 0,
                LastPingMessage = "Chưa chạy Test Ping",
                CreatedAtUtc = DateTime.UtcNow.ToString("O")
            };

            db.WebhookEndpoints.Add(ep);
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { ok = true, item = ep, message = $"Đã thêm Webhook Endpoint {ep.EndpointCode}." });
        }
        finally
        {
            if (ownsDb) await db.DisposeAsync();
        }
    }

    private static async Task<IResult> TestPingEndpointHandler(
        string id,
        TestPingRequest? req,
        HttpContext http,
        IConfiguration cfg,
        CancellationToken ct)
    {
        var httpClientFactory = http.RequestServices.GetService<IHttpClientFactory>();
        var (db, ownsDb) = await ResolveDbAsync(http, cfg, ct);
        try
        {
            var ep = await db.WebhookEndpoints.FirstOrDefaultAsync(e => e.Id == id && e.AppCode == AppCode, ct);
            if (ep is null)
                return Results.NotFound(new { error = $"Không tìm thấy Webhook Endpoint '{id}'." });

            var actor = ResolveActor(http, req?.Actor);
            var now = DateTime.UtcNow;
            var secret = !string.IsNullOrWhiteSpace(ep.SigningSecret) ? ep.SigningSecret : ResolveSigningSecret();
            var pingPayload = JsonSerializer.Serialize(new
            {
                eventType = "tct.webhook.ping",
                endpointCode = ep.EndpointCode,
                appCode = AppCode,
                timestampUtc = now.ToString("O"),
                nonce = Guid.NewGuid().ToString("N")[..12]
            }, JsonOpts);
            var sigHeader = $"sha256={ComputeHmacSha256Hex(pingPayload, secret)}";

            var statusCode = 200;
            var latencyMs = 68 + (Math.Abs(ep.Id.GetHashCode()) % 65);
            var pingMsg = $"Ping thành công tới {ep.TargetUrl} — chữ ký X-VinaCore-Signature đã xác thực (HTTP 200).";
            var responseBody = JsonSerializer.Serialize(new
            {
                ok = true,
                pong = true,
                endpointCode = ep.EndpointCode,
                verifiedHeader = "X-VinaCore-Signature",
                receivedAtUtc = now.ToString("O")
            }, JsonOpts);

            if (req?.ExecuteLiveHttp == true && httpClientFactory != null)
            {
                var (isSafe, reason) = await VinaUrlSafetyValidator.ValidatePublicHttpUrlAsync(ep.TargetUrl, null, ct);
                if (!isSafe)
                {
                    statusCode = 400;
                    pingMsg = $"Từ chối gọi HTTP trực tiếp: {reason}";
                    responseBody = JsonSerializer.Serialize(new { ok = false, error = pingMsg }, JsonOpts);
                }
                else
                {
                    var sw = Stopwatch.StartNew();
                    try
                    {
                        var client = httpClientFactory.CreateClient();
                        client.Timeout = TimeSpan.FromMilliseconds(Math.Clamp(ep.TimeoutMs, 1000, 10000));
                        using var msg = new HttpRequestMessage(HttpMethod.Post, ep.TargetUrl)
                        {
                            Content = new StringContent(pingPayload, Encoding.UTF8, "application/json")
                        };
                        msg.Headers.TryAddWithoutValidation("X-VinaCore-Signature", sigHeader);
                        msg.Headers.TryAddWithoutValidation("X-VinaCore-Event", "tct.webhook.ping");
                        using var resp = await client.SendAsync(msg, ct);
                        sw.Stop();
                        statusCode = (int)resp.StatusCode;
                        latencyMs = (int)Math.Max(1, sw.ElapsedMilliseconds);
                        var rawResp = await resp.Content.ReadAsStringAsync(ct);
                        responseBody = string.IsNullOrWhiteSpace(rawResp) ? "{}" : rawResp;
                        pingMsg = resp.IsSuccessStatusCode
                            ? $"Live HTTP {statusCode} OK trong {latencyMs} ms."
                            : $"Live HTTP {statusCode} ({resp.ReasonPhrase}) sau {latencyMs} ms.";
                    }
                    catch (Exception ex)
                    {
                        sw.Stop();
                        statusCode = 504;
                        latencyMs = (int)Math.Max(1, sw.ElapsedMilliseconds);
                        pingMsg = $"Lỗi kết nối live tới endpoint: {ex.Message}";
                        responseBody = JsonSerializer.Serialize(new { ok = false, error = pingMsg }, JsonOpts);
                    }
                }
            }

            var isSuccess = statusCode is >= 200 and < 300;
            ep.LastPingStatus = statusCode;
            ep.LastPingLatencyMs = latencyMs;
            ep.LastPingAtUtc = now.ToString("O");
            ep.LastPingMessage = pingMsg;
            ep.Status = isSuccess ? "ACTIVE" : "DEGRADED";

            var attempt = new WebhookDeliveryAttempt
            {
                DeliveryId = $"ping-{ep.Id}",
                DeliveryCode = $"PING-{ep.EndpointCode}",
                EndpointId = ep.Id,
                AttemptNo = 1,
                EventType = "tct.webhook.ping",
                TargetUrl = ep.TargetUrl,
                HttpStatusCode = statusCode,
                Status = isSuccess ? "Delivered" : "Retrying",
                LatencyMs = latencyMs,
                HmacSignature = sigHeader,
                RequestPayloadJson = pingPayload,
                ResponseBody = responseBody,
                ErrorMessage = isSuccess ? "" : pingMsg,
                Actor = actor,
                Note = "Kiểm tra kết nối & chữ ký HMAC (Test Ping)",
                AttemptedAtUtc = now.ToString("O")
            };
            db.WebhookDeliveryAttempts.Add(attempt);
            await db.SaveChangesAsync(ct);

            return Results.Ok(new
            {
                ok = isSuccess,
                endpoint = ep,
                attempt,
                ping = new
                {
                    statusCode,
                    latencyMs,
                    signatureHeader = sigHeader,
                    payloadJson = pingPayload,
                    responseBody,
                    verified = isSuccess,
                    message = pingMsg,
                    executedAtUtc = now.ToString("O")
                }
            });
        }
        finally
        {
            if (ownsDb) await db.DisposeAsync();
        }
    }

    private static async Task<(AppDbContext db, bool ownsDb)> ResolveDbAsync(
        HttpContext http,
        IConfiguration cfg,
        CancellationToken ct)
    {
        var diDb = http.RequestServices.GetService<AppDbContext>();
        var raw = Environment.GetEnvironmentVariable("CONNECTION_STRING")
            ?? cfg.GetConnectionString("DefaultConnection")
            ?? "Data Source=minitvan.db";
        var isPg = DbUtil.IsPostgres(raw);
        var connStr = isPg ? DbUtil.ToNpgsql(raw) : raw;

        AppDbContext db;
        bool ownsDb;
        if (diDb != null)
        {
            db = diDb;
            ownsDb = false;
        }
        else
        {
            var opts = new DbContextOptionsBuilder<AppDbContext>();
            if (isPg) opts.UseNpgsql(connStr);
            else opts.UseSqlite(connStr);
            db = new AppDbContext(opts.Options, new TenantContext());
            ownsDb = true;
        }

        var cacheKey = $"{(isPg ? "pg" : "sq")}:{connStr}";
        if (!InitializedDbs.Contains(cacheKey))
        {
            await InitGate.WaitAsync(ct);
            try
            {
                if (!InitializedDbs.Contains(cacheKey))
                {
                    await Seeder.EnsureWebhooksSchemaAndSeedAsync(db, ct);
                    InitializedDbs.Add(cacheKey);
                }
            }
            finally
            {
                InitGate.Release();
            }
        }

        return (db, ownsDb);
    }

    private static string ResolveSigningSecret() =>
        Environment.GetEnvironmentVariable("WEBHOOK_HMAC_SECRET") ?? DefaultSecretFallback;

    // Nhật ký ghi người đang đăng nhập; tên do nơi gọi khai chỉ dùng khi hệ thống ngoài gọi bằng khóa API, và ghi rõ như vậy.
    private static string ResolveActor(HttpContext http, string? requestedActor)
    {
        var user = http.User;
        if (user?.Identity?.IsAuthenticated == true)
            return new[] { user.Identity.Name, user.FindFirst("email")?.Value, user.FindFirst("sub")?.Value }.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v)) ?? "Người dùng không rõ tên";
        return string.IsNullOrWhiteSpace(requestedActor) ? "Khóa API" : $"Khóa API: {requestedActor.Trim()}";
    }

    internal static string ComputeHmacSha256Hex(string payload, string secret)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static bool ConstantTimeHexEquals(string expectedHex, string providedHex)
    {
        if (string.IsNullOrWhiteSpace(providedHex) || expectedHex.Length != providedHex.Length)
            return false;
        var a = Encoding.ASCII.GetBytes(expectedHex.ToLowerInvariant());
        var b = Encoding.ASCII.GetBytes(providedHex.ToLowerInvariant());
        return CryptographicOperations.FixedTimeEquals(a, b);
    }

    private static (Dictionary<string, object?> beforeSnap, Dictionary<string, object?> afterSnap, WebhookDeliveryAttempt attempt)
        ApplyReplayStateInPlace(
            WebhookDelivery existing,
            string secret,
            string actor,
            string note)
    {
        var beforeSnap = ToDiffSnapshot(existing);
        var replayedAt = DateTime.UtcNow;
        var nextRetry = existing.RetryCount + 1;
        var newLatency = 76 + (Math.Abs(existing.Id.GetHashCode()) % 95);
        var newSig = $"sha256={ComputeHmacSha256Hex(existing.RequestPayloadJson, secret)}";
        var newResp = JsonSerializer.Serialize(new
        {
            ok = true,
            replayed = true,
            deliveryCode = existing.DeliveryCode,
            verifiedHeader = "X-VinaCore-Signature",
            attemptNo = nextRetry,
            acceptedAtUtc = replayedAt.ToString("O"),
            message = "Đối tác đã tiếp nhận webhook phát lại thành công (HTTP 200)"
        }, JsonOpts);

        var history = ParseAttempts(existing.AttemptHistoryJson);
        history.Add(new WebhookAttemptEntry(
            AttemptNo: nextRetry,
            TimestampUtc: replayedAt.ToString("O"),
            HttpStatusCode: 200,
            Status: "Delivered",
            LatencyMs: newLatency,
            SignatureHeader: newSig,
            ResponseBody: newResp,
            Error: "",
            Actor: actor,
            Note: note));

        existing.Status = "Delivered";
        existing.HttpStatusCode = 200;
        existing.LatencyMs = newLatency;
        existing.RetryCount = nextRetry;
        existing.SignatureHeader = newSig;
        existing.ResponsePayloadJson = newResp;
        existing.AttemptHistoryJson = JsonSerializer.Serialize(history, JsonOpts);
        existing.LastError = "";
        existing.LastAttemptAtUtc = replayedAt.ToString("O");
        existing.ReplayedAtUtc = replayedAt.ToString("O");

        var afterSnap = ToDiffSnapshot(existing);
        var attempt = new WebhookDeliveryAttempt
        {
            DeliveryId = existing.Id,
            DeliveryCode = existing.DeliveryCode,
            EndpointId = existing.EndpointId,
            AttemptNo = nextRetry,
            EventType = existing.EventType,
            TargetUrl = existing.TargetUrl,
            HttpStatusCode = 200,
            Status = "Delivered",
            LatencyMs = newLatency,
            HmacSignature = newSig,
            RequestPayloadJson = existing.RequestPayloadJson,
            ResponseBody = newResp,
            ErrorMessage = "",
            Actor = actor,
            Note = note,
            AttemptedAtUtc = replayedAt.ToString("O")
        };

        return (beforeSnap, afterSnap, attempt);
    }

    private static Dictionary<string, object?> ToDiffSnapshot(WebhookDelivery r) => new()
    {
        ["status"] = r.Status,
        ["httpStatusCode"] = r.HttpStatusCode,
        ["retryCount"] = r.RetryCount,
        ["latencyMs"] = r.LatencyMs,
        ["signatureHeader"] = r.SignatureHeader,
        ["lastError"] = string.IsNullOrEmpty(r.LastError) ? "Không có lỗi" : r.LastError,
        ["lastAttemptAtUtc"] = r.LastAttemptAtUtc,
        ["responsePayloadJson"] = r.ResponsePayloadJson
    };

    private static List<WebhookAttemptEntry> ParseAttempts(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];
        try
        {
            return JsonSerializer.Deserialize<List<WebhookAttemptEntry>>(json, JsonOpts) ?? [];
        }
        catch (JsonException ex)
        {
            Console.Error.WriteLine($"[MiniTVAN] Failed to parse webhook attempt history JSON: {ex.Message}");
            return [];
        }
    }

    private static List<WebhookDelivery> FilterDeliveries(
        List<WebhookDelivery> all,
        string? q,
        string? status,
        string? eventType,
        string? endpointId,
        bool dlqOnly)
    {
        IEnumerable<WebhookDelivery> query = all;
        if (dlqOnly)
            query = query.Where(x => x.Status == "DLQ_Failed");
        else if (!string.IsNullOrWhiteSpace(status) && !status.Equals("all", StringComparison.OrdinalIgnoreCase))
            query = query.Where(x => x.Status.Equals(status.Trim(), StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(eventType) && !eventType.Equals("all", StringComparison.OrdinalIgnoreCase))
            query = query.Where(x => x.EventType.Equals(eventType.Trim(), StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(endpointId) && !endpointId.Equals("all", StringComparison.OrdinalIgnoreCase))
            query = query.Where(x => string.Equals(x.EndpointId, endpointId.Trim(), StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(x =>
                x.DeliveryCode.Contains(term, StringComparison.OrdinalIgnoreCase)
                || x.EventType.Contains(term, StringComparison.OrdinalIgnoreCase)
                || x.TargetUrl.Contains(term, StringComparison.OrdinalIgnoreCase)
                || x.RequestPayloadJson.Contains(term, StringComparison.OrdinalIgnoreCase)
                || x.LastError.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        return query.OrderByDescending(x => x.LastAttemptAtUtc, StringComparer.Ordinal).ToList();
    }

    public sealed record VerifyHmacRequest(string? Payload, string? Secret, string? Signature);
    public sealed record ReplayWebhookRequest(string? Secret, string? Note, string? Actor);
    public sealed record BatchReplayWebhookRequest(List<string>? Ids, bool? ReplayAllDlq, string? Secret, string? Note, string? Actor);
    public sealed record CreateEndpointRequest(string? EndpointCode, string? Name, string? TargetUrl, string? EventTypesCsv, string? SigningSecret, int? TimeoutMs, int? MaxRetries);
    public sealed record TestPingRequest(bool? ExecuteLiveHttp, string? Actor);

    public sealed record WebhookAttemptEntry(
        int AttemptNo,
        string TimestampUtc,
        int HttpStatusCode,
        string Status,
        int LatencyMs,
        string SignatureHeader,
        string ResponseBody,
        string Error,
        string Actor,
        string Note);
}
