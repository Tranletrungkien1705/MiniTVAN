using System.ComponentModel.DataAnnotations;

namespace MiniTVAN.Models;

/// <summary>
/// Điểm nhận Webhook đối tác / CQT / ERP đã cấu hình chữ ký HMAC-SHA256.
/// </summary>
public class WebhookEndpoint : IOrgOwned
{
    public string Id { get; set; } = "";
    public Guid OrgId { get; set; }

    [Required]
    public string AppCode { get; set; } = "MiniTVAN";

    [Required]
    public string EndpointCode { get; set; } = "";

    [Required]
    public string Name { get; set; } = "";

    [Required]
    public string TargetUrl { get; set; } = "";

    public string EventTypesCsv { get; set; } = "";
    public string SigningSecretHint { get; set; } = "whsec_tvan_••••2026";
    public string SigningSecret { get; set; } = "";

    /// <summary>ACTIVE | DEGRADED | PAUSED</summary>
    public string Status { get; set; } = "ACTIVE";

    public int TimeoutMs { get; set; } = 15000;
    public int MaxRetries { get; set; } = 5;
    public int LastPingStatus { get; set; } = 200;
    public int LastPingLatencyMs { get; set; } = 92;
    public string? LastPingAtUtc { get; set; }
    public string LastPingMessage { get; set; } = "";
    public string CreatedAtUtc { get; set; } = DateTime.UtcNow.ToString("O");
}

/// <summary>
/// Bản ghi gửi sự kiện Webhook (tương thích ngược với Sổ Webhook &amp; DLQ).
/// </summary>
public class WebhookDelivery : IOrgOwned
{
    public string Id { get; set; } = "";
    public Guid OrgId { get; set; }
    public string AppCode { get; set; } = "MiniTVAN";
    public string DeliveryCode { get; set; } = "";
    public string? EndpointId { get; set; }
    public string EventType { get; set; } = "";
    public string TargetUrl { get; set; } = "";

    /// <summary>Delivered | Retrying | DLQ_Failed</summary>
    public string Status { get; set; } = "Delivered";

    public int HttpStatusCode { get; set; } = 200;
    public int LatencyMs { get; set; }
    public int RetryCount { get; set; } = 1;
    public int MaxRetries { get; set; } = 5;
    public string SigningSecretHint { get; set; } = "whsec_tvan_••••2026";
    public string SignatureHeader { get; set; } = "";
    public string RequestPayloadJson { get; set; } = "{}";
    public string ResponsePayloadJson { get; set; } = "{}";
    public string AttemptHistoryJson { get; set; } = "[]";
    public string LastError { get; set; } = "";
    public string CreatedAtUtc { get; set; } = DateTime.UtcNow.ToString("O");
    public string LastAttemptAtUtc { get; set; } = DateTime.UtcNow.ToString("O");
    public string? ReplayedAtUtc { get; set; }
}

/// <summary>
/// Từng lần thử gửi / phát lại / ping kiểm tra Webhook kèm chữ ký HMAC-SHA256 &amp; độ trễ.
/// </summary>
public class WebhookDeliveryAttempt : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string DeliveryId { get; set; } = "";
    public string DeliveryCode { get; set; } = "";
    public string? EndpointId { get; set; }
    public int AttemptNo { get; set; } = 1;
    public string EventType { get; set; } = "";
    public string TargetUrl { get; set; } = "";
    public int HttpStatusCode { get; set; } = 200;
    public string Status { get; set; } = "Delivered";
    public int LatencyMs { get; set; }
    public string HmacSignature { get; set; } = "";
    public string RequestPayloadJson { get; set; } = "{}";
    public string ResponseBody { get; set; } = "{}";
    public string ErrorMessage { get; set; } = "";
    public string Actor { get; set; } = "TVAN-Dispatcher";
    public string Note { get; set; } = "";
    public string AttemptedAtUtc { get; set; } = DateTime.UtcNow.ToString("O");
}

/// <summary>
/// Bản ghi trong hàng đợi lỗi Dead Letter Queue (DLQ) cần phát lại thủ công hoặc hàng loạt.
/// </summary>
public class WebhookDeadLetter : IOrgOwned
{
    public string Id { get; set; } = "";
    public Guid OrgId { get; set; }
    public string DeliveryId { get; set; } = "";
    public string DeliveryCode { get; set; } = "";
    public string? EndpointId { get; set; }
    public string EventType { get; set; } = "";
    public string TargetUrl { get; set; } = "";
    public string FailureReason { get; set; } = "";
    public int HttpStatusCode { get; set; } = 500;
    public int RetryCount { get; set; } = 5;

    /// <summary>OPEN | REPLAYED | RESOLVED</summary>
    public string Status { get; set; } = "OPEN";

    public string PayloadJson { get; set; } = "{}";
    public string HmacSignature { get; set; } = "";
    public string MovedToDlqAtUtc { get; set; } = DateTime.UtcNow.ToString("O");
    public string? ReplayedAtUtc { get; set; }
    public string? ReplayedBy { get; set; }
    public string? ResolutionNote { get; set; }
}
