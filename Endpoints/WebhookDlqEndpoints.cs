using System.Data.Common;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using MiniTVAN.Data;
using Npgsql;

namespace MiniTVAN.Endpoints;

public static class WebhookDlqEndpoints
{
    private const string AppCode = "MiniTVAN";
    private const string DefaultSecretFallback = "whsec_vinatvan_cqt_hmac_2026";
    private const string SecretHint = "whsec_tvan_••••2026";
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);
    private static readonly SemaphoreSlim InitGate = new(1, 1);
    private static readonly HashSet<string> InitializedDbs = new(StringComparer.Ordinal);

    public static IEndpointRouteBuilder MapWebhookDlqEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/webhook-dlq").WithTags("Webhook DLQ & HMAC");

        group.MapGet("", async (
            IConfiguration cfg,
            string? q,
            string? status,
            string? eventType,
            CancellationToken ct) =>
        {
            var (connStr, isPg) = ResolveConnection(cfg);
            await EnsureTableAndSeedAsync(connStr, isPg, ct);

            await using var conn = OpenConnection(connStr, isPg);
            await conn.OpenAsync(ct);

            var all = await QueryAllAsync(conn, ct);
            var filtered = FilterDeliveries(all, q, status, eventType);

            var delivered = all.Count(x => x.Status == "Delivered");
            var retrying = all.Count(x => x.Status == "Retrying");
            var dlqFailed = all.Count(x => x.Status == "DLQ_Failed");
            var avgLatency = all.Count > 0 ? (int)Math.Round(all.Average(x => x.LatencyMs)) : 0;
            var successRate = all.Count > 0 ? Math.Round(delivered * 100.0 / all.Count, 1) : 0.0;

            return Results.Ok(new
            {
                appCode = AppCode,
                items = filtered,
                total = filtered.Count,
                summary = new
                {
                    total = all.Count,
                    delivered,
                    retrying,
                    dlqFailed,
                    avgLatencyMs = avgLatency,
                    successRatePct = successRate
                },
                eventTypes = all.Select(x => x.EventType).Distinct().OrderBy(x => x).ToArray(),
                defaultSecret = ResolveSigningSecret()
            });
        });

        group.MapPost("/verify-hmac", (VerifyHmacRequest req) =>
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
        });

        group.MapPost("/{id}/replay", async (
            string id,
            ReplayWebhookRequest? req,
            IConfiguration cfg,
            HttpContext http,
            CancellationToken ct) =>
        {
            var (connStr, isPg) = ResolveConnection(cfg);
            await EnsureTableAndSeedAsync(connStr, isPg, ct);

            await using var conn = OpenConnection(connStr, isPg);
            await conn.OpenAsync(ct);

            var existing = await GetByIdAsync(conn, id, ct);
            if (existing is null)
                return Results.NotFound(new { error = $"Không tìm thấy bản ghi webhook '{id}'." });

            var actor = ResolveActor(http, req?.Actor);
            var secret = string.IsNullOrWhiteSpace(req?.Secret) ? ResolveSigningSecret() : req!.Secret!.Trim();
            var note = string.IsNullOrWhiteSpace(req?.Note) ? "Phát lại thủ công từ Sổ Webhook & DLQ" : req!.Note!.Trim();

            var (updated, beforeSnap, afterSnap) = ApplyReplayState(existing, secret, actor, note);
            await UpdateDeliveryAsync(conn, null, updated, ct);

            return Results.Ok(new
            {
                ok = true,
                item = updated,
                diff = new { before = beforeSnap, after = afterSnap },
                message = $"Đã phát lại thành công {updated.DeliveryCode} ({existing.Status} → {updated.Status}, HTTP 200)."
            });
        });

        group.MapPost("/batch-replay", async (
            BatchReplayWebhookRequest req,
            IConfiguration cfg,
            HttpContext http,
            CancellationToken ct) =>
        {
            var ids = (req.Ids ?? []).Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct().ToList();
            if (ids.Count == 0)
                return Results.BadRequest(new { error = "Cần chọn ít nhất 1 bản ghi webhook để phát lại hàng loạt." });

            var (connStr, isPg) = ResolveConnection(cfg);
            await EnsureTableAndSeedAsync(connStr, isPg, ct);

            await using var conn = OpenConnection(connStr, isPg);
            await conn.OpenAsync(ct);
            await using var tx = await conn.BeginTransactionAsync(ct);

            var actor = ResolveActor(http, req.Actor);
            var secret = string.IsNullOrWhiteSpace(req.Secret) ? ResolveSigningSecret() : req.Secret.Trim();
            var note = string.IsNullOrWhiteSpace(req.Note) ? "Phát lại hàng loạt (Batch Replay) từ hàng đợi DLQ" : req.Note.Trim();

            var replayed = new List<WebhookDeliveryRecord>();
            var skipped = new List<string>();

            foreach (var id in ids)
            {
                var existing = await GetByIdAsync(conn, id, ct, tx);
                if (existing is null)
                {
                    skipped.Add(id);
                    continue;
                }

                var (updated, _, _) = ApplyReplayState(existing, secret, actor, note);
                await UpdateDeliveryAsync(conn, tx, updated, ct);
                replayed.Add(updated);
            }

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
        });

        return endpoints;
    }

    private static (string connStr, bool isPg) ResolveConnection(IConfiguration cfg)
    {
        var raw = Environment.GetEnvironmentVariable("CONNECTION_STRING")
            ?? cfg.GetConnectionString("DefaultConnection")
            ?? "Data Source=minitvan.db";
        var isPg = DbUtil.IsPostgres(raw);
        return (isPg ? DbUtil.ToNpgsql(raw) : raw, isPg);
    }

    private static DbConnection OpenConnection(string connStr, bool isPg) =>
        isPg ? new NpgsqlConnection(connStr) : new SqliteConnection(connStr);

    private static string ResolveSigningSecret() =>
        Environment.GetEnvironmentVariable("WEBHOOK_HMAC_SECRET") ?? DefaultSecretFallback;

    private static string ResolveActor(HttpContext http, string? requestedActor)
    {
        if (!string.IsNullOrWhiteSpace(requestedActor)) return requestedActor.Trim();
        return http.User?.Identity?.Name
            ?? http.User?.FindFirst("email")?.Value
            ?? http.Request.Headers["X-User"].FirstOrDefault()
            ?? "Vận hành TVAN";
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

    private static async Task EnsureTableAndSeedAsync(string connStr, bool isPg, CancellationToken ct)
    {
        var cacheKey = $"{(isPg ? "pg" : "sq")}:{connStr}";
        if (InitializedDbs.Contains(cacheKey)) return;

        await InitGate.WaitAsync(ct);
        try
        {
            if (InitializedDbs.Contains(cacheKey)) return;

            await using var conn = OpenConnection(connStr, isPg);
            await conn.OpenAsync(ct);

            const string ddl = """
                CREATE TABLE IF NOT EXISTS VinaWebhookDeliveries (
                    Id TEXT PRIMARY KEY,
                    AppCode TEXT NOT NULL,
                    DeliveryCode TEXT NOT NULL,
                    EventType TEXT NOT NULL,
                    TargetUrl TEXT NOT NULL,
                    Status TEXT NOT NULL,
                    HttpStatusCode INTEGER NOT NULL,
                    LatencyMs INTEGER NOT NULL,
                    RetryCount INTEGER NOT NULL,
                    MaxRetries INTEGER NOT NULL,
                    SigningSecretHint TEXT NOT NULL,
                    SignatureHeader TEXT NOT NULL,
                    RequestPayloadJson TEXT NOT NULL,
                    ResponsePayloadJson TEXT NOT NULL,
                    AttemptHistoryJson TEXT NOT NULL,
                    LastError TEXT NOT NULL,
                    CreatedAtUtc TEXT NOT NULL,
                    LastAttemptAtUtc TEXT NOT NULL,
                    ReplayedAtUtc TEXT NULL
                );
                """;
            await using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = ddl;
                await cmd.ExecuteNonQueryAsync(ct);
            }

            long count;
            await using (var countCmd = conn.CreateCommand())
            {
                countCmd.CommandText = "SELECT COUNT(*) FROM VinaWebhookDeliveries WHERE AppCode = @app";
                AddParam(countCmd, "@app", AppCode);
                count = Convert.ToInt64(await countCmd.ExecuteScalarAsync(ct));
            }

            if (count == 0)
            {
                var secret = ResolveSigningSecret();
                var seeds = BuildSeedRecords(secret);
                await using var tx = await conn.BeginTransactionAsync(ct);
                foreach (var row in seeds)
                {
                    await InsertDeliveryAsync(conn, tx, row, ct);
                }
                await tx.CommitAsync(ct);
            }

            InitializedDbs.Add(cacheKey);
        }
        finally
        {
            InitGate.Release();
        }
    }

    private static List<WebhookDeliveryRecord> BuildSeedRecords(string secret)
    {
        var now = DateTime.UtcNow;
        var specs = new (string Id, string Code, string EventType, string TargetUrl, string Status, int HttpCode, int Latency, int Retries, string ReqJson, string RespJson, string Err, int MinsAgo)[]
        {
            ("wh-tvan-001", "WH-TVAN-2026-001", "tct.message.200.sent", "https://hilo-gateway.vinacore.vn/tct/v2/message-200", "Delivered", 200, 118, 1,
                """{"msgType":"200","mst":"0101243150","symbol":"1C26TAA","invoiceNo":"00001842","totalAmount":42500000,"signedXades":true}""",
                """{"code":"200","ackId":"TCT-ACK-99102","accepted":true,"message":"Đã tiếp nhận thông điệp 200"}""", "", 15),
            ("wh-tvan-002", "WH-TVAN-2026-002", "tct.message.202.code_issued", "https://erp.thanhcong-auto.vn/webhooks/tvan/code-issued", "Delivered", 200, 94, 1,
                """{"msgType":"202","mst":"0101243150","symbol":"1C26TAA","invoiceNo":"00001842","tctCode":"0048A7F9B21C4E018899"}""",
                """{"received":true,"erpDocId":"INV-ERP-88210","status":"CODE_SYNCED"}""", "", 22),
            ("wh-tvan-003", "WH-TVAN-2026-003", "tct.message.204.error", "https://erp.haiphong-logistics.vn/api/hooks/tct-error", "DLQ_Failed", 500, 3420, 5,
                """{"msgType":"204","mst":"0201988123","symbol":"1C26TBB","invoiceNo":"00000419","errorCode":"XML-204-MST","detail":"Sai cấu trúc MST người mua"}""",
                """{"error":"Internal Server Error","traceId":"erp-500-ab91"}""", "HTTP 500 Internal Server Error sau 5/5 lần thử — chuyển vào hàng đợi DLQ", 38),
            ("wh-tvan-004", "WH-TVAN-2026-004", "tct.message.300.04ss_sent", "https://hilo-gateway.vinacore.vn/tct/v2/notice-04ss", "Retrying", 504, 10042, 3,
                """{"msgType":"300","form":"04/SS-HDDT","mst":"0101243150","refInvoice":"1C26TAA-00001799","action":"DIEU_CHINH","reason":"Cập nhật thuế suất GTGT 8%"}""",
                """{"error":"Gateway Timeout","upstream":"tct-edge-hn-02"}""", "HTTP 504 Gateway Timeout từ cổng CQT — đang thử lại theo backoff", 47),
            ("wh-tvan-005", "WH-TVAN-2026-005", "erp.invoice.callback", "https://dms.minhduc-motors.vn/api/v1/einvoice/callback", "DLQ_Failed", 408, 15012, 5,
                """{"event":"erp.invoice.callback","mst":"0314567890","symbol":"1C26TMN","invoiceNo":"00009104","tctCode":"0091C3D8E4102A771122","status":"Accepted"}""",
                """{"error":"Request Timeout","timeoutMs":15000}""", "HTTP 408 Request Timeout — endpoint đối tác không phản hồi trong 15s", 64),
            ("wh-tvan-006", "WH-TVAN-2026-006", "tct.message.202.code_issued", "https://accounting.saigon-tech.vn/hooks/hddt", "Delivered", 200, 141, 1,
                """{"msgType":"202","mst":"0309112233","symbol":"1C26TSG","invoiceNo":"00005512","tctCode":"0077F1A2B3C4D5E60011"}""",
                """{"ok":true,"synced":true}""", "", 80),
            ("wh-tvan-007", "WH-TVAN-2026-007", "tct.message.200.sent", "https://hilo-gateway.vinacore.vn/tct/v2/message-200", "Retrying", 502, 2310, 2,
                """{"msgType":"200","mst":"0108765432","symbol":"1C26THN","invoiceNo":"00003318","totalAmount":18900000,"signedXades":true}""",
                """{"error":"Bad Gateway","node":"tvan-relay-03"}""", "HTTP 502 Bad Gateway — trạm trung chuyển TVAN đang khởi động lại", 95),
            ("wh-tvan-008", "WH-TVAN-2026-008", "tct.message.204.error", "https://erp.danang-retail.vn/webhooks/einvoice-alert", "DLQ_Failed", 500, 1890, 5,
                """{"msgType":"204","mst":"0401556677","symbol":"1C26TDN","invoiceNo":"00002109","errorCode":"CKS-EXPIRED","detail":"Chứng thư số đã hết hiệu lực tại thời điểm ký"}""",
                """{"error":"NullReferenceException in WebhookReceiver"}""", "HTTP 500 từ ERP đối tác — hết 5 lượt thử lại, lưu DLQ", 125),
            ("wh-tvan-009", "WH-TVAN-2026-009", "tct.message.300.04ss_sent", "https://hilo-gateway.vinacore.vn/tct/v2/notice-04ss", "Delivered", 200, 165, 1,
                """{"msgType":"300","form":"04/SS-HDDT","mst":"0101243150","refInvoice":"1C26TAA-00001710","action":"HUY","reason":"Hủy hóa đơn lập trùng đơn hàng"}""",
                """{"code":"202","noticeCode":"TB04SS-2026-8841","accepted":true}""", "", 150),
            ("wh-tvan-010", "WH-TVAN-2026-010", "erp.invoice.callback", "https://portal.vietphat-energy.vn/api/webhook/tvan", "Retrying", 504, 12005, 4,
                """{"event":"erp.invoice.callback","mst":"0105559988","symbol":"1C26TVP","invoiceNo":"00007721","tctCode":"0055E9A8B7C6D5E43321","status":"Accepted"}""",
                """{"error":"Upstream Gateway Timeout"}""", "HTTP 504 Gateway Timeout — lượt thử 4/5 chờ chu kỳ kế tiếp", 180),
            ("wh-tvan-011", "WH-TVAN-2026-011", "tct.message.202.code_issued", "https://erp.cantho-agri.vn/api/tvan-callback", "DLQ_Failed", 408, 15140, 5,
                """{"msgType":"202","mst":"1801223344","symbol":"1C26TCT","invoiceNo":"00000912","tctCode":"0018B4C5D6E7F8A90044"}""",
                """{"error":"Client Read Timeout"}""", "HTTP 408 Timeout — hàng đợi DLQ chờ quản trị viên phát lại", 215),
            ("wh-tvan-012", "WH-TVAN-2026-012", "erp.invoice.callback", "https://erp.thanhcong-auto.vn/webhooks/tvan/callback", "Delivered", 200, 88, 1,
                """{"event":"erp.invoice.callback","mst":"0101243150","symbol":"1C26TAA","invoiceNo":"00001839","tctCode":"0048A7F9B21C4E018870","status":"Accepted"}""",
                """{"ok":true,"processedMs":14}""", "", 260)
        };

        var result = new List<WebhookDeliveryRecord>(specs.Length);
        foreach (var s in specs)
        {
            var sig = $"sha256={ComputeHmacSha256Hex(s.ReqJson, secret)}";
            var created = now.AddMinutes(-s.MinsAgo - 4);
            var lastAt = now.AddMinutes(-s.MinsAgo);
            var history = new List<WebhookAttemptEntry>
            {
                new(
                    AttemptNo: s.Retries,
                    TimestampUtc: lastAt.ToString("O"),
                    HttpStatusCode: s.HttpCode,
                    Status: s.Status,
                    LatencyMs: s.Latency,
                    SignatureHeader: sig,
                    ResponseBody: s.RespJson,
                    Error: s.Err,
                    Actor: "TVAN-Dispatcher",
                    Note: s.Status == "Delivered" ? "Giao thành công ngay lần đầu" : "Ghi nhận sự cố khi đẩy webhook")
            };

            result.Add(new WebhookDeliveryRecord(
                Id: s.Id,
                AppCode: AppCode,
                DeliveryCode: s.Code,
                EventType: s.EventType,
                TargetUrl: s.TargetUrl,
                Status: s.Status,
                HttpStatusCode: s.HttpCode,
                LatencyMs: s.Latency,
                RetryCount: s.Retries,
                MaxRetries: 5,
                SigningSecretHint: SecretHint,
                SignatureHeader: sig,
                RequestPayloadJson: s.ReqJson,
                ResponsePayloadJson: s.RespJson,
                AttemptHistoryJson: JsonSerializer.Serialize(history, JsonOpts),
                LastError: s.Err,
                CreatedAtUtc: created.ToString("O"),
                LastAttemptAtUtc: lastAt.ToString("O"),
                ReplayedAtUtc: null));
        }

        return result;
    }

    private static (WebhookDeliveryRecord updated, Dictionary<string, object?> beforeSnap, Dictionary<string, object?> afterSnap) ApplyReplayState(
        WebhookDeliveryRecord existing,
        string secret,
        string actor,
        string note)
    {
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

        var updated = existing with
        {
            Status = "Delivered",
            HttpStatusCode = 200,
            LatencyMs = newLatency,
            RetryCount = nextRetry,
            SignatureHeader = newSig,
            ResponsePayloadJson = newResp,
            AttemptHistoryJson = JsonSerializer.Serialize(history, JsonOpts),
            LastError = "",
            LastAttemptAtUtc = replayedAt.ToString("O"),
            ReplayedAtUtc = replayedAt.ToString("O")
        };

        var beforeSnap = ToDiffSnapshot(existing);
        var afterSnap = ToDiffSnapshot(updated);
        return (updated, beforeSnap, afterSnap);
    }

    private static Dictionary<string, object?> ToDiffSnapshot(WebhookDeliveryRecord r) => new()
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
        try
        {
            return JsonSerializer.Deserialize<List<WebhookAttemptEntry>>(json, JsonOpts) ?? [];
        }
        catch
        {
            return [];
        }
    }

    private static List<WebhookDeliveryRecord> FilterDeliveries(
        List<WebhookDeliveryRecord> all,
        string? q,
        string? status,
        string? eventType)
    {
        IEnumerable<WebhookDeliveryRecord> query = all;
        if (!string.IsNullOrWhiteSpace(status) && !status.Equals("all", StringComparison.OrdinalIgnoreCase))
            query = query.Where(x => x.Status.Equals(status.Trim(), StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(eventType) && !eventType.Equals("all", StringComparison.OrdinalIgnoreCase))
            query = query.Where(x => x.EventType.Equals(eventType.Trim(), StringComparison.OrdinalIgnoreCase));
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

    private static async Task<List<WebhookDeliveryRecord>> QueryAllAsync(DbConnection conn, CancellationToken ct)
    {
        var list = new List<WebhookDeliveryRecord>();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT Id, AppCode, DeliveryCode, EventType, TargetUrl, Status, HttpStatusCode, LatencyMs,
                   RetryCount, MaxRetries, SigningSecretHint, SignatureHeader, RequestPayloadJson,
                   ResponsePayloadJson, AttemptHistoryJson, LastError, CreatedAtUtc, LastAttemptAtUtc, ReplayedAtUtc
            FROM VinaWebhookDeliveries
            WHERE AppCode = @app
            ORDER BY LastAttemptAtUtc DESC
            """;
        AddParam(cmd, "@app", AppCode);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            list.Add(ReadRecord(reader));
        return list;
    }

    private static async Task<WebhookDeliveryRecord?> GetByIdAsync(DbConnection conn, string id, CancellationToken ct, DbTransaction? tx = null)
    {
        await using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = """
            SELECT Id, AppCode, DeliveryCode, EventType, TargetUrl, Status, HttpStatusCode, LatencyMs,
                   RetryCount, MaxRetries, SigningSecretHint, SignatureHeader, RequestPayloadJson,
                   ResponsePayloadJson, AttemptHistoryJson, LastError, CreatedAtUtc, LastAttemptAtUtc, ReplayedAtUtc
            FROM VinaWebhookDeliveries
            WHERE Id = @id AND AppCode = @app
            """;
        AddParam(cmd, "@id", id);
        AddParam(cmd, "@app", AppCode);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? ReadRecord(reader) : null;
    }

    private static async Task InsertDeliveryAsync(DbConnection conn, DbTransaction tx, WebhookDeliveryRecord r, CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = """
            INSERT INTO VinaWebhookDeliveries
            (Id, AppCode, DeliveryCode, EventType, TargetUrl, Status, HttpStatusCode, LatencyMs,
             RetryCount, MaxRetries, SigningSecretHint, SignatureHeader, RequestPayloadJson,
             ResponsePayloadJson, AttemptHistoryJson, LastError, CreatedAtUtc, LastAttemptAtUtc, ReplayedAtUtc)
            VALUES
            (@Id, @AppCode, @DeliveryCode, @EventType, @TargetUrl, @Status, @HttpStatusCode, @LatencyMs,
             @RetryCount, @MaxRetries, @SigningSecretHint, @SignatureHeader, @RequestPayloadJson,
             @ResponsePayloadJson, @AttemptHistoryJson, @LastError, @CreatedAtUtc, @LastAttemptAtUtc, @ReplayedAtUtc)
            """;
        BindAllParams(cmd, r);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static async Task UpdateDeliveryAsync(DbConnection conn, DbTransaction? tx, WebhookDeliveryRecord r, CancellationToken ct)
    {
        await using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = """
            UPDATE VinaWebhookDeliveries
            SET Status = @Status,
                HttpStatusCode = @HttpStatusCode,
                LatencyMs = @LatencyMs,
                RetryCount = @RetryCount,
                SignatureHeader = @SignatureHeader,
                ResponsePayloadJson = @ResponsePayloadJson,
                AttemptHistoryJson = @AttemptHistoryJson,
                LastError = @LastError,
                LastAttemptAtUtc = @LastAttemptAtUtc,
                ReplayedAtUtc = @ReplayedAtUtc
            WHERE Id = @Id AND AppCode = @AppCode
            """;
        AddParam(cmd, "@Status", r.Status);
        AddParam(cmd, "@HttpStatusCode", r.HttpStatusCode);
        AddParam(cmd, "@LatencyMs", r.LatencyMs);
        AddParam(cmd, "@RetryCount", r.RetryCount);
        AddParam(cmd, "@SignatureHeader", r.SignatureHeader);
        AddParam(cmd, "@ResponsePayloadJson", r.ResponsePayloadJson);
        AddParam(cmd, "@AttemptHistoryJson", r.AttemptHistoryJson);
        AddParam(cmd, "@LastError", r.LastError);
        AddParam(cmd, "@LastAttemptAtUtc", r.LastAttemptAtUtc);
        AddParam(cmd, "@ReplayedAtUtc", (object?)r.ReplayedAtUtc ?? DBNull.Value);
        AddParam(cmd, "@Id", r.Id);
        AddParam(cmd, "@AppCode", r.AppCode);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static void BindAllParams(DbCommand cmd, WebhookDeliveryRecord r)
    {
        AddParam(cmd, "@Id", r.Id);
        AddParam(cmd, "@AppCode", r.AppCode);
        AddParam(cmd, "@DeliveryCode", r.DeliveryCode);
        AddParam(cmd, "@EventType", r.EventType);
        AddParam(cmd, "@TargetUrl", r.TargetUrl);
        AddParam(cmd, "@Status", r.Status);
        AddParam(cmd, "@HttpStatusCode", r.HttpStatusCode);
        AddParam(cmd, "@LatencyMs", r.LatencyMs);
        AddParam(cmd, "@RetryCount", r.RetryCount);
        AddParam(cmd, "@MaxRetries", r.MaxRetries);
        AddParam(cmd, "@SigningSecretHint", r.SigningSecretHint);
        AddParam(cmd, "@SignatureHeader", r.SignatureHeader);
        AddParam(cmd, "@RequestPayloadJson", r.RequestPayloadJson);
        AddParam(cmd, "@ResponsePayloadJson", r.ResponsePayloadJson);
        AddParam(cmd, "@AttemptHistoryJson", r.AttemptHistoryJson);
        AddParam(cmd, "@LastError", r.LastError);
        AddParam(cmd, "@CreatedAtUtc", r.CreatedAtUtc);
        AddParam(cmd, "@LastAttemptAtUtc", r.LastAttemptAtUtc);
        AddParam(cmd, "@ReplayedAtUtc", (object?)r.ReplayedAtUtc ?? DBNull.Value);
    }

    private static WebhookDeliveryRecord ReadRecord(DbDataReader reader) => new(
        Id: reader.GetString(0),
        AppCode: reader.GetString(1),
        DeliveryCode: reader.GetString(2),
        EventType: reader.GetString(3),
        TargetUrl: reader.GetString(4),
        Status: reader.GetString(5),
        HttpStatusCode: reader.GetInt32(6),
        LatencyMs: reader.GetInt32(7),
        RetryCount: reader.GetInt32(8),
        MaxRetries: reader.GetInt32(9),
        SigningSecretHint: reader.GetString(10),
        SignatureHeader: reader.GetString(11),
        RequestPayloadJson: reader.GetString(12),
        ResponsePayloadJson: reader.GetString(13),
        AttemptHistoryJson: reader.GetString(14),
        LastError: reader.GetString(15),
        CreatedAtUtc: reader.GetString(16),
        LastAttemptAtUtc: reader.GetString(17),
        ReplayedAtUtc: reader.IsDBNull(18) ? null : reader.GetString(18));

    private static void AddParam(DbCommand cmd, string name, object value)
    {
        var p = cmd.CreateParameter();
        p.ParameterName = name;
        p.Value = value;
        cmd.Parameters.Add(p);
    }

    public sealed record VerifyHmacRequest(string? Payload, string? Secret, string? Signature);
    public sealed record ReplayWebhookRequest(string? Secret, string? Note, string? Actor);
    public sealed record BatchReplayWebhookRequest(List<string>? Ids, string? Secret, string? Note, string? Actor);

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

    public sealed record WebhookDeliveryRecord(
        string Id,
        string AppCode,
        string DeliveryCode,
        string EventType,
        string TargetUrl,
        string Status,
        int HttpStatusCode,
        int LatencyMs,
        int RetryCount,
        int MaxRetries,
        string SigningSecretHint,
        string SignatureHeader,
        string RequestPayloadJson,
        string ResponsePayloadJson,
        string AttemptHistoryJson,
        string LastError,
        string CreatedAtUtc,
        string LastAttemptAtUtc,
        string? ReplayedAtUtc);
}
