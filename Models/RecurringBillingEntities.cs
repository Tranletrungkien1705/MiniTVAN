using System.ComponentModel.DataAnnotations;

namespace MiniTVAN.Models;

/// <summary>
/// Hằng số chu kỳ, trạng thái và loại gói thuê bao định kỳ TVAN / CA / HĐĐT.
/// </summary>
public static class BillingCycleCodes
{
    public const string Monthly = "MONTHLY";
    public const string Quarterly = "QUARTERLY";
    public const string SemiAnnual = "SEMI_ANNUAL";
    public const string Annual = "ANNUAL";

    public static int ToMonths(string? cycle) => (cycle ?? Monthly).Trim().ToUpperInvariant() switch
    {
        Quarterly => 3,
        SemiAnnual => 6,
        Annual => 12,
        _ => 1
    };

    public static string Normalize(string? cycle) => (cycle ?? Monthly).Trim().ToUpperInvariant() switch
    {
        Quarterly => Quarterly,
        SemiAnnual => SemiAnnual,
        Annual => Annual,
        _ => Monthly
    };
}

public static class ScheduleStatusCodes
{
    public const string Active = "ACTIVE";
    public const string Paused = "PAUSED";
    public const string Cancelled = "CANCELLED";
    public const string Completed = "COMPLETED";
}

/// <summary>
/// Gói thuê bao định kỳ (TVAN truyền nhận, Chứng thư số CA/HSM, Hóa đơn điện tử).
/// </summary>
public class SubscriptionPlan : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string PlanCode { get; set; } = "";

    [Required]
    public string PlanName { get; set; } = "";

    /// <summary>TVAN | CA | HDDT | HSM | BUNDLE</summary>
    public string Category { get; set; } = "TVAN";

    /// <summary>MONTHLY | QUARTERLY | SEMI_ANNUAL | ANNUAL</summary>
    public string BillingCycle { get; set; } = BillingCycleCodes.Monthly;

    public int CycleMonths { get; set; } = 1;
    public decimal UnitPrice { get; set; }
    public decimal VatRate { get; set; } = 10m;
    public int IncludedInvoices { get; set; }
    public bool AutoRenewDefault { get; set; } = true;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Lịch xuất hóa đơn &amp; gia hạn tự động định kỳ cho đơn vị NNT (TVAN / CA / HĐĐT).
/// </summary>
public class BillingSchedule : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }

    [Required]
    public string ScheduleCode { get; set; } = "";

    public int NntId { get; set; }
    public Nnt? Nnt { get; set; }

    [Required]
    public string TaxCode { get; set; } = "";

    public string CustomerName { get; set; } = "";
    public string? CustomerEmail { get; set; }

    public int? PlanId { get; set; }
    public SubscriptionPlan? Plan { get; set; }
    public string PlanCode { get; set; } = "";
    public string PlanName { get; set; } = "";

    /// <summary>TVAN | CA | HDDT | HSM | BUNDLE</summary>
    public string Category { get; set; } = "TVAN";

    /// <summary>MONTHLY | QUARTERLY | SEMI_ANNUAL | ANNUAL</summary>
    public string BillingCycle { get; set; } = BillingCycleCodes.Monthly;

    public int CycleMonths { get; set; } = 1;
    public int Quantity { get; set; } = 1;
    public decimal UnitPrice { get; set; }
    public decimal DiscountPercent { get; set; }
    public decimal VatRate { get; set; } = 10m;
    public decimal NetAmount { get; set; }
    public decimal VatAmount { get; set; }
    public decimal GrossAmount { get; set; }
    public int IncludedInvoices { get; set; }

    public bool AutoRenew { get; set; } = true;
    public bool AutoIssueInvoice { get; set; } = true;
    public string PaymentMethod { get; set; } = "VNPAY";

    /// <summary>ACTIVE | PAUSED | CANCELLED | COMPLETED</summary>
    public string Status { get; set; } = ScheduleStatusCodes.Active;

    public DateTime StartDate { get; set; } = DateTime.UtcNow;
    public DateTime NextBillingDate { get; set; } = DateTime.UtcNow.AddMonths(1);
    public DateTime? LastBilledAt { get; set; }
    public DateTime? EndDate { get; set; }
    public int CyclesCompleted { get; set; }
    public int? MaxCycles { get; set; }
    public decimal TotalBilledAmount { get; set; }

    public DateTime? PausedAt { get; set; }
    public string? PauseReason { get; set; }
    public string? Notes { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

/// <summary>
/// Nhật ký thực thi mỗi kỳ xuất hóa đơn định kỳ / tự gia hạn (GenerateRecurringRun).
/// </summary>
public class RecurringRunHistory : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int BillingScheduleId { get; set; }
    public BillingSchedule? BillingSchedule { get; set; }

    [Required]
    public string ScheduleCode { get; set; } = "";

    [Required]
    public string RunCode { get; set; } = "";

    /// <summary>AUTO_WORKER | MANUAL_RUN_NOW</summary>
    public string TriggerType { get; set; } = "MANUAL_RUN_NOW";

    public string BillingPeriodLabel { get; set; } = "";
    public int CycleNumber { get; set; } = 1;
    public int? InvoiceId { get; set; }
    public string? InvoiceCode { get; set; }
    public int? PackageOrderId { get; set; }
    public string? OrderCode { get; set; }
    public int QuotaGranted { get; set; }
    public decimal AmountBeforeVat { get; set; }
    public decimal VatAmount { get; set; }
    public decimal TotalAmount { get; set; }

    /// <summary>SUCCESS | SKIPPED | FAILED</summary>
    public string Status { get; set; } = "SUCCESS";

    public string? ErrorMessage { get; set; }
    public string? ExecutedBy { get; set; }
    public DateTime ExecutedAt { get; set; } = DateTime.UtcNow;
}
