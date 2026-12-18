using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniTVAN.Models;
using MiniTVAN.Services;

namespace MiniTVAN.Controllers;

/// <summary>
/// API quản lý gói cước định kỳ, tự gia hạn TVAN / CA / HĐĐT và dự báo doanh thu MRR/ARR.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/recurring-schedules")]
public sealed class RecurringSchedulesController(IRecurringBillingService svc) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? q = null,
        [FromQuery] string? status = null,
        [FromQuery] string? cycle = null,
        [FromQuery] string? category = null,
        CancellationToken ct = default)
    {
        var result = await svc.ListAsync(q, status, cycle, category, ct);
        return Ok(new
        {
            items = result.Items.Select(ToDto),
            plans = result.Plans.Select(ToPlanDto),
            recentRuns = result.RecentRuns.Select(ToRunDto),
            summary = result.Summary
        });
    }

    [HttpGet("plans")]
    public async Task<IActionResult> Plans([FromQuery] bool activeOnly = true, CancellationToken ct = default)
    {
        var plans = await svc.ListPlansAsync(activeOnly, ct);
        return Ok(new { items = plans.Select(ToPlanDto) });
    }

    [HttpGet("forecast")]
    public async Task<IActionResult> Forecast([FromQuery] int months = 12, CancellationToken ct = default)
    {
        var forecast = await svc.GetForecastAsync(months, ct);
        return Ok(forecast);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken ct = default)
    {
        var detail = await svc.GetDetailAsync(id, ct);
        if (detail == null)
            return NotFound(new { error = "ERR_SCHEDULE_NOT_FOUND: Không tìm thấy lịch gói cước định kỳ." });
        return Ok(new
        {
            item = ToDto(detail.Schedule),
            runs = detail.Runs.Select(ToRunDto)
        });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] RecurringScheduleReq req, CancellationToken ct = default)
    {
        var actor = ResolveActor();
        var (ok, msg, item) = await svc.CreateScheduleAsync(ToInput(req), actor, ct);
        if (!ok) return BadRequest(new { ok = false, error = msg });
        return Ok(new { ok = true, msg, id = item!.Id, item = ToDto(item) });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] RecurringScheduleReq req, CancellationToken ct = default)
    {
        var actor = ResolveActor();
        var (ok, msg, item) = await svc.UpdateScheduleAsync(id, ToInput(req), actor, ct);
        if (!ok && msg.Contains("ERR_SCHEDULE_NOT_FOUND")) return NotFound(new { ok = false, error = msg });
        if (!ok) return BadRequest(new { ok = false, error = msg });
        return Ok(new { ok = true, msg, item = ToDto(item!) });
    }

    [HttpPost("{id:int}/pause")]
    public async Task<IActionResult> Pause(int id, [FromBody] PauseScheduleReq? req = null, CancellationToken ct = default)
    {
        var actor = ResolveActor();
        var (ok, msg, item) = await svc.PauseScheduleAsync(id, req?.Reason, actor, ct);
        if (!ok && msg.Contains("ERR_SCHEDULE_NOT_FOUND")) return NotFound(new { ok = false, error = msg });
        if (!ok) return BadRequest(new { ok = false, error = msg });
        return Ok(new { ok = true, msg, item = ToDto(item!) });
    }

    [HttpPost("{id:int}/resume")]
    public async Task<IActionResult> Resume(int id, [FromBody] ResumeScheduleReq? req = null, CancellationToken ct = default)
    {
        var actor = ResolveActor();
        var (ok, msg, item) = await svc.ResumeScheduleAsync(id, req?.NextBillingDate, actor, ct);
        if (!ok && msg.Contains("ERR_SCHEDULE_NOT_FOUND")) return NotFound(new { ok = false, error = msg });
        if (!ok) return BadRequest(new { ok = false, error = msg });
        return Ok(new { ok = true, msg, item = ToDto(item!) });
    }

    [HttpPost("{id:int}/run-now")]
    public async Task<IActionResult> RunNow(int id, CancellationToken ct = default)
    {
        var actor = ResolveActor();
        var (ok, msg, result) = await svc.GenerateRecurringRunAsync(id, "MANUAL_RUN_NOW", actor, ct);
        if (!ok && msg.Contains("ERR_SCHEDULE_NOT_FOUND")) return NotFound(new { ok = false, error = msg });
        if (!ok) return BadRequest(new { ok = false, error = msg });
        return Ok(new
        {
            ok = true,
            msg,
            item = ToDto(result!.Schedule),
            run = ToRunDto(result.Run),
            orderCode = result.Order.OrderCode,
            invoiceId = result.Invoice?.Id,
            invoiceCode = result.Invoice?.InvoiceCode
        });
    }

    private string ResolveActor() =>
        User?.Identity?.Name
        ?? User?.FindFirst("email")?.Value
        ?? Request.Headers["X-User"].FirstOrDefault()
        ?? "billing-operator";

    private static RecurringScheduleInput ToInput(RecurringScheduleReq r) => new()
    {
        TaxCode = r.TaxCode,
        NntId = r.NntId,
        PlanId = r.PlanId,
        PlanCode = r.PlanCode,
        PlanName = r.PlanName,
        Category = r.Category,
        BillingCycle = r.BillingCycle,
        Quantity = r.Quantity ?? 1,
        UnitPrice = r.UnitPrice,
        DiscountPercent = r.DiscountPercent,
        VatRate = r.VatRate,
        IncludedInvoices = r.IncludedInvoices,
        AutoRenew = r.AutoRenew,
        AutoIssueInvoice = r.AutoIssueInvoice,
        PaymentMethod = r.PaymentMethod,
        StartDate = r.StartDate,
        NextBillingDate = r.NextBillingDate,
        MaxCycles = r.MaxCycles,
        Notes = r.Notes
    };

    private static object ToPlanDto(SubscriptionPlan p) => new
    {
        p.Id,
        p.PlanCode,
        p.PlanName,
        p.Category,
        p.BillingCycle,
        p.CycleMonths,
        p.UnitPrice,
        p.VatRate,
        p.IncludedInvoices,
        p.AutoRenewDefault,
        p.Description,
        p.IsActive
    };

    private static object ToDto(BillingSchedule s) => new
    {
        s.Id,
        s.ScheduleCode,
        s.NntId,
        s.TaxCode,
        s.CustomerName,
        s.CustomerEmail,
        s.PlanId,
        s.PlanCode,
        s.PlanName,
        s.Category,
        s.BillingCycle,
        s.CycleMonths,
        s.Quantity,
        s.UnitPrice,
        s.DiscountPercent,
        s.VatRate,
        s.NetAmount,
        s.VatAmount,
        s.GrossAmount,
        s.IncludedInvoices,
        s.AutoRenew,
        s.AutoIssueInvoice,
        s.PaymentMethod,
        s.Status,
        s.StartDate,
        s.NextBillingDate,
        s.LastBilledAt,
        s.EndDate,
        s.CyclesCompleted,
        s.MaxCycles,
        s.TotalBilledAmount,
        s.PausedAt,
        s.PauseReason,
        s.Notes,
        s.CreatedBy,
        s.CreatedAt,
        s.UpdatedAt,
        mrrContribution = s.Status == ScheduleStatusCodes.Active && s.CycleMonths > 0
            ? Math.Round(s.GrossAmount / s.CycleMonths, 0)
            : 0m
    };

    private static object ToRunDto(RecurringRunHistory r) => new
    {
        r.Id,
        r.BillingScheduleId,
        r.ScheduleCode,
        r.RunCode,
        r.TriggerType,
        r.BillingPeriodLabel,
        r.CycleNumber,
        r.InvoiceId,
        r.InvoiceCode,
        r.PackageOrderId,
        r.OrderCode,
        r.QuotaGranted,
        r.AmountBeforeVat,
        r.VatAmount,
        r.TotalAmount,
        r.Status,
        r.ErrorMessage,
        r.ExecutedBy,
        r.ExecutedAt
    };

    public sealed record RecurringScheduleReq(
        string? TaxCode,
        int? NntId,
        int? PlanId,
        string? PlanCode,
        string? PlanName,
        string? Category,
        string? BillingCycle,
        int? Quantity,
        decimal? UnitPrice,
        decimal? DiscountPercent,
        decimal? VatRate,
        int? IncludedInvoices,
        bool? AutoRenew,
        bool? AutoIssueInvoice,
        string? PaymentMethod,
        DateTime? StartDate,
        DateTime? NextBillingDate,
        int? MaxCycles,
        string? Notes);

    public sealed record PauseScheduleReq(string? Reason);
    public sealed record ResumeScheduleReq(DateTime? NextBillingDate);
}
