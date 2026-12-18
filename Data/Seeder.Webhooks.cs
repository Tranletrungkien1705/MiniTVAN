using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Models;

namespace MiniTVAN.Data;

/// <summary>
/// Khởi tạo DDL (SQLite + PostgreSQL) và dữ liệu mẫu cho Webhook Endpoints, Deliveries, Attempts &amp; DLQ.
/// </summary>
public static partial class Seeder
{
    private const string WebhookAppCode = "MiniTVAN";
    private const string DefaultWebhookSecret = "whsec_vinatvan_cqt_hmac_2026";
    private const string DefaultWebhookSecretHint = "whsec_tvan_••••2026";
    private static readonly JsonSerializerOptions WebhookJsonOpts = new(JsonSerializerDefaults.Web);

    public static async Task EnsureWebhooksSchemaAndSeedAsync(AppDbContext db, CancellationToken ct = default)
    {
        await MigrateSqliteWebhooksAsync(db, ct);
        await MigratePostgresWebhooksAsync(db, ct);

        var secret = Environment.GetEnvironmentVariable("WEBHOOK_HMAC_SECRET") ?? DefaultWebhookSecret;
        var now = DateTime.UtcNow;

        if (!await db.WebhookEndpoints.AnyAsync(ct))
        {
            db.WebhookEndpoints.AddRange(
                new WebhookEndpoint
                {
                    Id = "ep-hilo-cqt",
                    AppCode = WebhookAppCode,
                    EndpointCode = "EP_HILO_CQT_UAT",
                    Name = "Cổng Hilo CQT UAT (Thông điệp 200/300)",
                    TargetUrl = "https://hilo-gateway.vinacore.vn/tct/v2/message-200",
                    EventTypesCsv = "tct.message.200.sent,tct.message.300.04ss_sent",
                    SigningSecretHint = DefaultWebhookSecretHint,
                    SigningSecret = secret,
                    Status = "ACTIVE",
                    TimeoutMs = 15000,
                    MaxRetries = 5,
                    LastPingStatus = 200,
                    LastPingLatencyMs = 112,
                    LastPingAtUtc = now.AddMinutes(-10).ToString("O"),
                    LastPingMessage = "HTTP 200 OK — Cổng Hilo CQT phản hồi bình thường",
                    CreatedAtUtc = now.AddDays(-30).ToString("O")
                },
                new WebhookEndpoint
                {
                    Id = "ep-erp-thanhcong",
                    AppCode = WebhookAppCode,
                    EndpointCode = "EP_ERP_THANHCONG",
                    Name = "ERP Thành Công Auto (Callback Cấp mã 202)",
                    TargetUrl = "https://erp.thanhcong-auto.vn/webhooks/tvan/code-issued",
                    EventTypesCsv = "tct.message.202.code_issued,erp.invoice.callback",
                    SigningSecretHint = DefaultWebhookSecretHint,
                    SigningSecret = secret,
                    Status = "ACTIVE",
                    TimeoutMs = 10000,
                    MaxRetries = 5,
                    LastPingStatus = 200,
                    LastPingLatencyMs = 89,
                    LastPingAtUtc = now.AddMinutes(-18).ToString("O"),
                    LastPingMessage = "HTTP 200 OK — ERP đồng bộ tức thì",
                    CreatedAtUtc = now.AddDays(-25).ToString("O")
                },
                new WebhookEndpoint
                {
                    Id = "ep-erp-haiphong",
                    AppCode = WebhookAppCode,
                    EndpointCode = "EP_ERP_HAIPHONG",
                    Name = "ERP Hải Phòng Logistics (Cảnh báo 204)",
                    TargetUrl = "https://erp.haiphong-logistics.vn/api/hooks/tct-error",
                    EventTypesCsv = "tct.message.204.error,erp.invoice.callback",
                    SigningSecretHint = DefaultWebhookSecretHint,
                    SigningSecret = secret,
                    Status = "DEGRADED",
                    TimeoutMs = 15000,
                    MaxRetries = 5,
                    LastPingStatus = 500,
                    LastPingLatencyMs = 3420,
                    LastPingAtUtc = now.AddMinutes(-38).ToString("O"),
                    LastPingMessage = "HTTP 500 Internal Server Error — chờ phát lại DLQ",
                    CreatedAtUtc = now.AddDays(-20).ToString("O")
                },
                new WebhookEndpoint
                {
                    Id = "ep-dms-minhduc",
                    AppCode = WebhookAppCode,
                    EndpointCode = "EP_DMS_MINHDUC",
                    Name = "DMS Minh Đức Motors (Callback HĐĐT)",
                    TargetUrl = "https://dms.minhduc-motors.vn/api/v1/einvoice/callback",
                    EventTypesCsv = "erp.invoice.callback,tct.message.202.code_issued",
                    SigningSecretHint = DefaultWebhookSecretHint,
                    SigningSecret = secret,
                    Status = "DEGRADED",
                    TimeoutMs = 15000,
                    MaxRetries = 5,
                    LastPingStatus = 408,
                    LastPingLatencyMs = 15012,
                    LastPingAtUtc = now.AddMinutes(-64).ToString("O"),
                    LastPingMessage = "HTTP 408 Request Timeout — endpoint phản hồi chậm",
                    CreatedAtUtc = now.AddDays(-14).ToString("O")
                }
            );
            await db.SaveChangesAsync(ct);
        }

        if (!await db.WebhookDeliveries.AnyAsync(d => d.AppCode == WebhookAppCode, ct))
        {
            var specs = new (string Id, string Code, string EndpointId, string EventType, string TargetUrl, string Status, int HttpCode, int Latency, int Retries, string ReqJson, string RespJson, string Err, int MinsAgo)[]
            {
                ("wh-tvan-001", "WH-TVAN-2026-001", "ep-hilo-cqt", "tct.message.200.sent", "https://hilo-gateway.vinacore.vn/tct/v2/message-200", "Delivered", 200, 118, 1,
                    """{"msgType":"200","mst":"0101243150","symbol":"1C26TAA","invoiceNo":"00001842","totalAmount":42500000,"signedXades":true}""",
                    """{"code":"200","ackId":"TCT-ACK-99102","accepted":true,"message":"Đã tiếp nhận thông điệp 200"}""", "", 15),
                ("wh-tvan-002", "WH-TVAN-2026-002", "ep-erp-thanhcong", "tct.message.202.code_issued", "https://erp.thanhcong-auto.vn/webhooks/tvan/code-issued", "Delivered", 200, 94, 1,
                    """{"msgType":"202","mst":"0101243150","symbol":"1C26TAA","invoiceNo":"00001842","tctCode":"0048A7F9B21C4E018899"}""",
                    """{"received":true,"erpDocId":"INV-ERP-88210","status":"CODE_SYNCED"}""", "", 22),
                ("wh-tvan-003", "WH-TVAN-2026-003", "ep-erp-haiphong", "tct.message.204.error", "https://erp.haiphong-logistics.vn/api/hooks/tct-error", "DLQ_Failed", 500, 3420, 5,
                    """{"msgType":"204","mst":"0201988123","symbol":"1C26TBB","invoiceNo":"00000419","errorCode":"XML-204-MST","detail":"Sai cấu trúc MST người mua"}""",
                    """{"error":"Internal Server Error","traceId":"erp-500-ab91"}""", "HTTP 500 Internal Server Error sau 5/5 lần thử — chuyển vào hàng đợi DLQ", 38),
                ("wh-tvan-004", "WH-TVAN-2026-004", "ep-hilo-cqt", "tct.message.300.04ss_sent", "https://hilo-gateway.vinacore.vn/tct/v2/notice-04ss", "Retrying", 504, 10042, 3,
                    """{"msgType":"300","form":"04/SS-HDDT","mst":"0101243150","refInvoice":"1C26TAA-00001799","action":"DIEU_CHINH","reason":"Cập nhật thuế suất GTGT 8%"}""",
                    """{"error":"Gateway Timeout","upstream":"tct-edge-hn-02"}""", "HTTP 504 Gateway Timeout từ cổng CQT — đang thử lại theo backoff", 47),
                ("wh-tvan-005", "WH-TVAN-2026-005", "ep-dms-minhduc", "erp.invoice.callback", "https://dms.minhduc-motors.vn/api/v1/einvoice/callback", "DLQ_Failed", 408, 15012, 5,
                    """{"event":"erp.invoice.callback","mst":"0314567890","symbol":"1C26TMN","invoiceNo":"00009104","tctCode":"0091C3D8E4102A771122","status":"Accepted"}""",
                    """{"error":"Request Timeout","timeoutMs":15000}""", "HTTP 408 Request Timeout — endpoint đối tác không phản hồi trong 15s", 64),
                ("wh-tvan-006", "WH-TVAN-2026-006", "ep-erp-thanhcong", "tct.message.202.code_issued", "https://accounting.saigon-tech.vn/hooks/hddt", "Delivered", 200, 141, 1,
                    """{"msgType":"202","mst":"0309112233","symbol":"1C26TSG","invoiceNo":"00005512","tctCode":"0077F1A2B3C4D5E60011"}""",
                    """{"ok":true,"synced":true}""", "", 80),
                ("wh-tvan-007", "WH-TVAN-2026-007", "ep-hilo-cqt", "tct.message.200.sent", "https://hilo-gateway.vinacore.vn/tct/v2/message-200", "Retrying", 502, 2310, 2,
                    """{"msgType":"200","mst":"0108765432","symbol":"1C26THN","invoiceNo":"00003318","totalAmount":18900000,"signedXades":true}""",
                    """{"error":"Bad Gateway","node":"tvan-relay-03"}""", "HTTP 502 Bad Gateway — trạm trung chuyển TVAN đang khởi động lại", 95),
                ("wh-tvan-008", "WH-TVAN-2026-008", "ep-erp-haiphong", "tct.message.204.error", "https://erp.danang-retail.vn/webhooks/einvoice-alert", "DLQ_Failed", 500, 1890, 5,
                    """{"msgType":"204","mst":"0401556677","symbol":"1C26TDN","invoiceNo":"00002109","errorCode":"CKS-EXPIRED","detail":"Chứng thư số đã hết hiệu lực tại thời điểm ký"}""",
                    """{"error":"NullReferenceException in WebhookReceiver"}""", "HTTP 500 từ ERP đối tác — hết 5 lượt thử lại, lưu DLQ", 125),
                ("wh-tvan-009", "WH-TVAN-2026-009", "ep-hilo-cqt", "tct.message.300.04ss_sent", "https://hilo-gateway.vinacore.vn/tct/v2/notice-04ss", "Delivered", 200, 165, 1,
                    """{"msgType":"300","form":"04/SS-HDDT","mst":"0101243150","refInvoice":"1C26TAA-00001710","action":"HUY","reason":"Hủy hóa đơn lập trùng đơn hàng"}""",
                    """{"code":"202","noticeCode":"TB04SS-2026-8841","accepted":true}""", "", 150),
                ("wh-tvan-010", "WH-TVAN-2026-010", "ep-dms-minhduc", "erp.invoice.callback", "https://portal.vietphat-energy.vn/api/webhook/tvan", "Retrying", 504, 12005, 4,
                    """{"event":"erp.invoice.callback","mst":"0105559988","symbol":"1C26TVP","invoiceNo":"00007721","tctCode":"0055E9A8B7C6D5E43321","status":"Accepted"}""",
                    """{"error":"Upstream Gateway Timeout"}""", "HTTP 504 Gateway Timeout — lượt thử 4/5 chờ chu kỳ kế tiếp", 180),
                ("wh-tvan-011", "WH-TVAN-2026-011", "ep-erp-thanhcong", "tct.message.202.code_issued", "https://erp.cantho-agri.vn/api/tvan-callback", "DLQ_Failed", 408, 15140, 5,
                    """{"msgType":"202","mst":"1801223344","symbol":"1C26TCT","invoiceNo":"00000912","tctCode":"0018B4C5D6E7F8A90044"}""",
                    """{"error":"Client Read Timeout"}""", "HTTP 408 Timeout — hàng đợi DLQ chờ quản trị viên phát lại", 215),
                ("wh-tvan-012", "WH-TVAN-2026-012", "ep-erp-thanhcong", "erp.invoice.callback", "https://erp.thanhcong-auto.vn/webhooks/tvan/callback", "Delivered", 200, 88, 1,
                    """{"event":"erp.invoice.callback","mst":"0101243150","symbol":"1C26TAA","invoiceNo":"00001839","tctCode":"0048A7F9B21C4E018870","status":"Accepted"}""",
                    """{"ok":true,"processedMs":14}""", "", 260)
            };

            var deliveries = new List<WebhookDelivery>(specs.Length);
            var attempts = new List<WebhookDeliveryAttempt>(specs.Length);
            var deadLetters = new List<WebhookDeadLetter>();

            foreach (var s in specs)
            {
                var sig = $"sha256={ComputeSeedHmacSha256Hex(s.ReqJson, secret)}";
                var created = now.AddMinutes(-s.MinsAgo - 4).ToString("O");
                var lastAt = now.AddMinutes(-s.MinsAgo).ToString("O");
                var historyEntry = new[]
                {
                    new
                    {
                        attemptNo = s.Retries,
                        timestampUtc = lastAt,
                        httpStatusCode = s.HttpCode,
                        status = s.Status,
                        latencyMs = s.Latency,
                        signatureHeader = sig,
                        responseBody = s.RespJson,
                        error = s.Err,
                        actor = "TVAN-Dispatcher",
                        note = s.Status == "Delivered" ? "Giao thành công ngay lần đầu" : "Ghi nhận sự cố khi đẩy webhook"
                    }
                };

                deliveries.Add(new WebhookDelivery
                {
                    Id = s.Id,
                    AppCode = WebhookAppCode,
                    DeliveryCode = s.Code,
                    EndpointId = s.EndpointId,
                    EventType = s.EventType,
                    TargetUrl = s.TargetUrl,
                    Status = s.Status,
                    HttpStatusCode = s.HttpCode,
                    LatencyMs = s.Latency,
                    RetryCount = s.Retries,
                    MaxRetries = 5,
                    SigningSecretHint = DefaultWebhookSecretHint,
                    SignatureHeader = sig,
                    RequestPayloadJson = s.ReqJson,
                    ResponsePayloadJson = s.RespJson,
                    AttemptHistoryJson = JsonSerializer.Serialize(historyEntry, WebhookJsonOpts),
                    LastError = s.Err,
                    CreatedAtUtc = created,
                    LastAttemptAtUtc = lastAt,
                    ReplayedAtUtc = null
                });

                attempts.Add(new WebhookDeliveryAttempt
                {
                    DeliveryId = s.Id,
                    DeliveryCode = s.Code,
                    EndpointId = s.EndpointId,
                    AttemptNo = s.Retries,
                    EventType = s.EventType,
                    TargetUrl = s.TargetUrl,
                    HttpStatusCode = s.HttpCode,
                    Status = s.Status,
                    LatencyMs = s.Latency,
                    HmacSignature = sig,
                    RequestPayloadJson = s.ReqJson,
                    ResponseBody = s.RespJson,
                    ErrorMessage = s.Err,
                    Actor = "TVAN-Dispatcher",
                    Note = s.Status == "Delivered" ? "Giao thành công ngay lần đầu" : "Ghi nhận sự cố khi đẩy webhook",
                    AttemptedAtUtc = lastAt
                });

                if (s.Status == "DLQ_Failed")
                {
                    deadLetters.Add(new WebhookDeadLetter
                    {
                        Id = $"dlq-{s.Id}",
                        DeliveryId = s.Id,
                        DeliveryCode = s.Code,
                        EndpointId = s.EndpointId,
                        EventType = s.EventType,
                        TargetUrl = s.TargetUrl,
                        FailureReason = s.Err,
                        HttpStatusCode = s.HttpCode,
                        RetryCount = s.Retries,
                        Status = "OPEN",
                        PayloadJson = s.ReqJson,
                        HmacSignature = sig,
                        MovedToDlqAtUtc = lastAt
                    });
                }
            }

            db.WebhookDeliveries.AddRange(deliveries);
            db.WebhookDeliveryAttempts.AddRange(attempts);
            if (deadLetters.Count > 0)
                db.WebhookDeadLetters.AddRange(deadLetters);
            await db.SaveChangesAsync(ct);
        }
    }

    private static string ComputeSeedHmacSha256Hex(string payload, string secret)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static async Task MigrateSqliteWebhooksAsync(AppDbContext db, CancellationToken ct)
    {
        if (!db.Database.IsSqlite()) return;
        var ddl = new[]
        {
            """
            CREATE TABLE IF NOT EXISTS "WebhookEndpoints" (
                "Id" TEXT NOT NULL PRIMARY KEY,
                "OrgId" TEXT NOT NULL,
                "AppCode" TEXT NOT NULL DEFAULT 'MiniTVAN',
                "EndpointCode" TEXT NOT NULL DEFAULT '',
                "Name" TEXT NOT NULL DEFAULT '',
                "TargetUrl" TEXT NOT NULL DEFAULT '',
                "EventTypesCsv" TEXT NOT NULL DEFAULT '',
                "SigningSecretHint" TEXT NOT NULL DEFAULT '',
                "SigningSecret" TEXT NOT NULL DEFAULT '',
                "Status" TEXT NOT NULL DEFAULT 'ACTIVE',
                "TimeoutMs" INTEGER NOT NULL DEFAULT 15000,
                "MaxRetries" INTEGER NOT NULL DEFAULT 5,
                "LastPingStatus" INTEGER NOT NULL DEFAULT 200,
                "LastPingLatencyMs" INTEGER NOT NULL DEFAULT 0,
                "LastPingAtUtc" TEXT NULL,
                "LastPingMessage" TEXT NOT NULL DEFAULT '',
                "CreatedAtUtc" TEXT NOT NULL DEFAULT ''
            )
            """,
            """CREATE UNIQUE INDEX IF NOT EXISTS "IX_WebhookEndpoints_OrgId_EndpointCode" ON "WebhookEndpoints" ("OrgId", "EndpointCode")""",
            """
            CREATE TABLE IF NOT EXISTS "WebhookDeliveries" (
                "Id" TEXT NOT NULL PRIMARY KEY,
                "OrgId" TEXT NOT NULL,
                "AppCode" TEXT NOT NULL DEFAULT 'MiniTVAN',
                "DeliveryCode" TEXT NOT NULL DEFAULT '',
                "EndpointId" TEXT NULL,
                "EventType" TEXT NOT NULL DEFAULT '',
                "TargetUrl" TEXT NOT NULL DEFAULT '',
                "Status" TEXT NOT NULL DEFAULT 'Delivered',
                "HttpStatusCode" INTEGER NOT NULL DEFAULT 200,
                "LatencyMs" INTEGER NOT NULL DEFAULT 0,
                "RetryCount" INTEGER NOT NULL DEFAULT 1,
                "MaxRetries" INTEGER NOT NULL DEFAULT 5,
                "SigningSecretHint" TEXT NOT NULL DEFAULT '',
                "SignatureHeader" TEXT NOT NULL DEFAULT '',
                "RequestPayloadJson" TEXT NOT NULL DEFAULT '',
                "ResponsePayloadJson" TEXT NOT NULL DEFAULT '',
                "AttemptHistoryJson" TEXT NOT NULL DEFAULT '[]',
                "LastError" TEXT NOT NULL DEFAULT '',
                "CreatedAtUtc" TEXT NOT NULL DEFAULT '',
                "LastAttemptAtUtc" TEXT NOT NULL DEFAULT '',
                "ReplayedAtUtc" TEXT NULL
            )
            """,
            """CREATE UNIQUE INDEX IF NOT EXISTS "IX_WebhookDeliveries_OrgId_DeliveryCode" ON "WebhookDeliveries" ("OrgId", "DeliveryCode")""",
            """CREATE INDEX IF NOT EXISTS "IX_WebhookDeliveries_OrgId_AppCode_Status" ON "WebhookDeliveries" ("OrgId", "AppCode", "Status")""",
            """
            CREATE TABLE IF NOT EXISTS "WebhookDeliveryAttempts" (
                "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "DeliveryId" TEXT NOT NULL DEFAULT '',
                "DeliveryCode" TEXT NOT NULL DEFAULT '',
                "EndpointId" TEXT NULL,
                "AttemptNo" INTEGER NOT NULL DEFAULT 1,
                "EventType" TEXT NOT NULL DEFAULT '',
                "TargetUrl" TEXT NOT NULL DEFAULT '',
                "HttpStatusCode" INTEGER NOT NULL DEFAULT 200,
                "Status" TEXT NOT NULL DEFAULT 'Delivered',
                "LatencyMs" INTEGER NOT NULL DEFAULT 0,
                "HmacSignature" TEXT NOT NULL DEFAULT '',
                "RequestPayloadJson" TEXT NOT NULL DEFAULT '',
                "ResponseBody" TEXT NOT NULL DEFAULT '',
                "ErrorMessage" TEXT NOT NULL DEFAULT '',
                "Actor" TEXT NOT NULL DEFAULT 'TVAN-Dispatcher',
                "Note" TEXT NOT NULL DEFAULT '',
                "AttemptedAtUtc" TEXT NOT NULL DEFAULT ''
            )
            """,
            """CREATE INDEX IF NOT EXISTS "IX_WebhookDeliveryAttempts_OrgId_DeliveryId_AttemptNo" ON "WebhookDeliveryAttempts" ("OrgId", "DeliveryId", "AttemptNo")""",
            """
            CREATE TABLE IF NOT EXISTS "WebhookDeadLetters" (
                "Id" TEXT NOT NULL PRIMARY KEY,
                "OrgId" TEXT NOT NULL,
                "DeliveryId" TEXT NOT NULL DEFAULT '',
                "DeliveryCode" TEXT NOT NULL DEFAULT '',
                "EndpointId" TEXT NULL,
                "EventType" TEXT NOT NULL DEFAULT '',
                "TargetUrl" TEXT NOT NULL DEFAULT '',
                "FailureReason" TEXT NOT NULL DEFAULT '',
                "HttpStatusCode" INTEGER NOT NULL DEFAULT 500,
                "RetryCount" INTEGER NOT NULL DEFAULT 5,
                "Status" TEXT NOT NULL DEFAULT 'OPEN',
                "PayloadJson" TEXT NOT NULL DEFAULT '',
                "HmacSignature" TEXT NOT NULL DEFAULT '',
                "MovedToDlqAtUtc" TEXT NOT NULL DEFAULT '',
                "ReplayedAtUtc" TEXT NULL,
                "ReplayedBy" TEXT NULL,
                "ResolutionNote" TEXT NULL
            )
            """,
            """CREATE INDEX IF NOT EXISTS "IX_WebhookDeadLetters_OrgId_DeliveryId" ON "WebhookDeadLetters" ("OrgId", "DeliveryId")""",
            """CREATE INDEX IF NOT EXISTS "IX_WebhookDeadLetters_OrgId_Status" ON "WebhookDeadLetters" ("OrgId", "Status")"""
        };
        foreach (var s in ddl) await db.Database.ExecuteSqlRawAsync(s, ct);
    }

    private static async Task MigratePostgresWebhooksAsync(AppDbContext db, CancellationToken ct)
    {
        if (!db.Database.IsNpgsql()) return;
        var sql = new[]
        {
            """CREATE TABLE IF NOT EXISTS minitvan."WebhookEndpoints" ("Id" text PRIMARY KEY, "OrgId" uuid NOT NULL, "AppCode" text NOT NULL DEFAULT 'MiniTVAN', "EndpointCode" text NOT NULL DEFAULT '', "Name" text NOT NULL DEFAULT '', "TargetUrl" text NOT NULL DEFAULT '', "EventTypesCsv" text NOT NULL DEFAULT '', "SigningSecretHint" text NOT NULL DEFAULT '', "SigningSecret" text NOT NULL DEFAULT '', "Status" text NOT NULL DEFAULT 'ACTIVE', "TimeoutMs" int NOT NULL DEFAULT 15000, "MaxRetries" int NOT NULL DEFAULT 5, "LastPingStatus" int NOT NULL DEFAULT 200, "LastPingLatencyMs" int NOT NULL DEFAULT 0, "LastPingAtUtc" text NULL, "LastPingMessage" text NOT NULL DEFAULT '', "CreatedAtUtc" text NOT NULL DEFAULT '')""",
            """CREATE UNIQUE INDEX IF NOT EXISTS "IX_WebhookEndpoints_OrgId_EndpointCode" ON minitvan."WebhookEndpoints" ("OrgId", "EndpointCode")""",
            """CREATE TABLE IF NOT EXISTS minitvan."WebhookDeliveries" ("Id" text PRIMARY KEY, "OrgId" uuid NOT NULL, "AppCode" text NOT NULL DEFAULT 'MiniTVAN', "DeliveryCode" text NOT NULL DEFAULT '', "EndpointId" text NULL, "EventType" text NOT NULL DEFAULT '', "TargetUrl" text NOT NULL DEFAULT '', "Status" text NOT NULL DEFAULT 'Delivered', "HttpStatusCode" int NOT NULL DEFAULT 200, "LatencyMs" int NOT NULL DEFAULT 0, "RetryCount" int NOT NULL DEFAULT 1, "MaxRetries" int NOT NULL DEFAULT 5, "SigningSecretHint" text NOT NULL DEFAULT '', "SignatureHeader" text NOT NULL DEFAULT '', "RequestPayloadJson" text NOT NULL DEFAULT '', "ResponsePayloadJson" text NOT NULL DEFAULT '', "AttemptHistoryJson" text NOT NULL DEFAULT '[]', "LastError" text NOT NULL DEFAULT '', "CreatedAtUtc" text NOT NULL DEFAULT '', "LastAttemptAtUtc" text NOT NULL DEFAULT '', "ReplayedAtUtc" text NULL)""",
            """CREATE UNIQUE INDEX IF NOT EXISTS "IX_WebhookDeliveries_OrgId_DeliveryCode" ON minitvan."WebhookDeliveries" ("OrgId", "DeliveryCode")""",
            """CREATE INDEX IF NOT EXISTS "IX_WebhookDeliveries_OrgId_AppCode_Status" ON minitvan."WebhookDeliveries" ("OrgId", "AppCode", "Status")""",
            """CREATE TABLE IF NOT EXISTS minitvan."WebhookDeliveryAttempts" ("Id" serial PRIMARY KEY, "OrgId" uuid NOT NULL, "DeliveryId" text NOT NULL DEFAULT '', "DeliveryCode" text NOT NULL DEFAULT '', "EndpointId" text NULL, "AttemptNo" int NOT NULL DEFAULT 1, "EventType" text NOT NULL DEFAULT '', "TargetUrl" text NOT NULL DEFAULT '', "HttpStatusCode" int NOT NULL DEFAULT 200, "Status" text NOT NULL DEFAULT 'Delivered', "LatencyMs" int NOT NULL DEFAULT 0, "HmacSignature" text NOT NULL DEFAULT '', "RequestPayloadJson" text NOT NULL DEFAULT '', "ResponseBody" text NOT NULL DEFAULT '', "ErrorMessage" text NOT NULL DEFAULT '', "Actor" text NOT NULL DEFAULT 'TVAN-Dispatcher', "Note" text NOT NULL DEFAULT '', "AttemptedAtUtc" text NOT NULL DEFAULT '')""",
            """CREATE INDEX IF NOT EXISTS "IX_WebhookDeliveryAttempts_OrgId_DeliveryId_AttemptNo" ON minitvan."WebhookDeliveryAttempts" ("OrgId", "DeliveryId", "AttemptNo")""",
            """CREATE TABLE IF NOT EXISTS minitvan."WebhookDeadLetters" ("Id" text PRIMARY KEY, "OrgId" uuid NOT NULL, "DeliveryId" text NOT NULL DEFAULT '', "DeliveryCode" text NOT NULL DEFAULT '', "EndpointId" text NULL, "EventType" text NOT NULL DEFAULT '', "TargetUrl" text NOT NULL DEFAULT '', "FailureReason" text NOT NULL DEFAULT '', "HttpStatusCode" int NOT NULL DEFAULT 500, "RetryCount" int NOT NULL DEFAULT 5, "Status" text NOT NULL DEFAULT 'OPEN', "PayloadJson" text NOT NULL DEFAULT '', "HmacSignature" text NOT NULL DEFAULT '', "MovedToDlqAtUtc" text NOT NULL DEFAULT '', "ReplayedAtUtc" text NULL, "ReplayedBy" text NULL, "ResolutionNote" text NULL)""",
            """CREATE INDEX IF NOT EXISTS "IX_WebhookDeadLetters_OrgId_DeliveryId" ON minitvan."WebhookDeadLetters" ("OrgId", "DeliveryId")""",
            """CREATE INDEX IF NOT EXISTS "IX_WebhookDeadLetters_OrgId_Status" ON minitvan."WebhookDeadLetters" ("OrgId", "Status")"""
        };
        foreach (var s in sql)
        {
            try
            {
                await db.Database.ExecuteSqlRawAsync(s, ct);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[MiniTVAN] Webhooks Postgres DDL skipped ({ex.GetType().Name}): {ex.Message}");
            }
        }
    }
}
