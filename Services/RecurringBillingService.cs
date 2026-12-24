using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Models;

namespace MiniTVAN.Services;

public interface IRecurringBillingService
{
    Task<RecurringOverviewResult> ListAsync(string? q = null, string? status = null, string? cycle = null, string? category = null, CancellationToken ct = default);
    Task<List<SubscriptionPlan>> ListPlansAsync(bool activeOnly = true, CancellationToken ct = default);
    Task<RecurringDetailResult?> GetDetailAsync(int id, CancellationToken ct = default);
    Task<(bool ok, string msg, BillingSchedule? item)> CreateScheduleAsync(RecurringScheduleInput input, string? actor = null, CancellationToken ct = default);
    Task<(bool ok, string msg, BillingSchedule? item)> UpdateScheduleAsync(int id, RecurringScheduleInput input, string? actor = null, CancellationToken ct = default);
    Task<(bool ok, string msg, BillingSchedule? item)> PauseScheduleAsync(int id, string? reason = null, string? actor = null, CancellationToken ct = default);
    Task<(bool ok, string msg, BillingSchedule? item)> ResumeScheduleAsync(int id, DateTime? nextBillingDate = null, string? actor = null, CancellationToken ct = default);
    Task<(bool ok, string msg, RecurringRunResult? result)> GenerateRecurringRunAsync(int id, string triggerType = "MANUAL_RUN_NOW", string? actor = null, CancellationToken ct = default);
    Task<RecurringForecastResult> GetForecastAsync(int months = 12, CancellationToken ct = default);
    Task<int> ProcessDueRenewalsAsync(CancellationToken ct = default);
}

public sealed class RecurringScheduleInput
{
    public string? TaxCode { get; set; }
    public int? NntId { get; set; }
    public int? PlanId { get; set; }
    public string? PlanCode { get; set; }
    public string? PlanName { get; set; }
    public string? Category { get; set; }
    public string? BillingCycle { get; set; }
    public int Quantity { get; set; } = 1;
    public decimal? UnitPrice { get; set; }
    public decimal? DiscountPercent { get; set; }
    public decimal? VatRate { get; set; }
    public int? IncludedInvoices { get; set; }
    public bool? AutoRenew { get; set; }
    public bool? AutoIssueInvoice { get; set; }
    public string? PaymentMethod { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? NextBillingDate { get; set; }
    public int? MaxCycles { get; set; }
    public string? Notes { get; set; }
}

public sealed record RecurringSummaryDto(
    int Total,
    int Active,
    int Paused,
    int Cancelled,
    int Completed,
    decimal Mrr,
    decimal Arr,
    int DueNext7Days,
    int AutoRenewCount,
    decimal TotalBilledAmount,
    int TotalQuotaGranted);

public sealed record RecurringOverviewResult(
    List<BillingSchedule> Items,
    List<SubscriptionPlan> Plans,
    List<RecurringRunHistory> RecentRuns,
    RecurringSummaryDto Summary);

public sealed record RecurringDetailResult(
    BillingSchedule Schedule,
    List<RecurringRunHistory> Runs);

public sealed record RecurringRunResult(
    BillingSchedule Schedule,
    RecurringRunHistory Run,
    PackageOrder Order,
    Invoice? Invoice);

public sealed record ForecastMonthPoint(
    string MonthKey,
    string MonthLabel,
    int ProjectedRenewals,
    int ProjectedQuotaInvoices,
    decimal ProjectedNetRevenue,
    decimal ProjectedVatAmount,
    decimal ProjectedGrossRevenue);

public sealed record ForecastBreakdownItem(
    string Key,
    int ActiveCount,
    decimal Mrr,
    decimal AnnualizedRevenue);

public sealed record RecurringForecastResult(
    decimal CurrentMrr,
    decimal CurrentArr,
    int ActiveSchedules,
    List<ForecastMonthPoint> Months,
    List<ForecastBreakdownItem> ByCategory,
    List<ForecastBreakdownItem> ByCycle);

public sealed class RecurringBillingService(AppDbContext db, ILogger<RecurringBillingService> logger) : IRecurringBillingService
{
    public async Task<RecurringOverviewResult> ListAsync(
        string? q = null,
        string? status = null,
        string? cycle = null,
        string? category = null,
        CancellationToken ct = default)
    {
        var all = await db.BillingSchedules
            .AsNoTracking()
            .Include(s => s.Nnt)
            .Include(s => s.Plan)
            .OrderBy(s => s.NextBillingDate)
            .ThenByDescending(s => s.Id)
            .ToListAsync(ct);

        var plans = (await db.SubscriptionPlans
            .AsNoTracking()
            .Where(p => p.IsActive)
            .ToListAsync(ct))
            .OrderBy(p => p.CycleMonths)
            .ThenBy(p => p.UnitPrice)
            .ToList();

        var recentRuns = await db.RecurringRunHistories
            .AsNoTracking()
            .OrderByDescending(r => r.ExecutedAt)
            .ThenByDescending(r => r.Id)
            .Take(30)
            .ToListAsync(ct);

        IEnumerable<BillingSchedule> query = all;
        if (!string.IsNullOrWhiteSpace(status) && !status.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            var st = status.Trim().ToUpperInvariant();
            query = query.Where(x => x.Status.Equals(st, StringComparison.OrdinalIgnoreCase));
        }
        if (!string.IsNullOrWhiteSpace(cycle) && !cycle.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            var cy = BillingCycleCodes.Normalize(cycle);
            query = query.Where(x => x.BillingCycle.Equals(cy, StringComparison.OrdinalIgnoreCase));
        }
        if (!string.IsNullOrWhiteSpace(category) && !category.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            var cat = category.Trim().ToUpperInvariant();
            query = query.Where(x => x.Category.Equals(cat, StringComparison.OrdinalIgnoreCase));
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(x =>
                x.ScheduleCode.Contains(term, StringComparison.OrdinalIgnoreCase)
                || x.TaxCode.Contains(term, StringComparison.OrdinalIgnoreCase)
                || x.CustomerName.Contains(term, StringComparison.OrdinalIgnoreCase)
                || x.PlanCode.Contains(term, StringComparison.OrdinalIgnoreCase)
                || x.PlanName.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        var now = DateTime.UtcNow;
        var activeList = all.Where(x => x.Status == ScheduleStatusCodes.Active).ToList();
        var mrr = Math.Round(activeList.Sum(x => x.CycleMonths > 0 ? x.GrossAmount / x.CycleMonths : x.GrossAmount), 0);
        var arr = Math.Round(mrr * 12m, 0);
        var dueNext7 = activeList.Count(x => x.NextBillingDate <= now.AddDays(7));
        var totalBilled = all.Sum(x => x.TotalBilledAmount);
        var totalQuota = await db.RecurringRunHistories.AsNoTracking().SumAsync(r => (int?)r.QuotaGranted, ct) ?? 0;

        var summary = new RecurringSummaryDto(
            Total: all.Count,
            Active: activeList.Count,
            Paused: all.Count(x => x.Status == ScheduleStatusCodes.Paused),
            Cancelled: all.Count(x => x.Status == ScheduleStatusCodes.Cancelled),
            Completed: all.Count(x => x.Status == ScheduleStatusCodes.Completed),
            Mrr: mrr,
            Arr: arr,
            DueNext7Days: dueNext7,
            AutoRenewCount: activeList.Count(x => x.AutoRenew),
            TotalBilledAmount: totalBilled,
            TotalQuotaGranted: totalQuota);

        return new RecurringOverviewResult(query.ToList(), plans, recentRuns, summary);
    }

    public async Task<List<SubscriptionPlan>> ListPlansAsync(bool activeOnly = true, CancellationToken ct = default)
    {
        var query = db.SubscriptionPlans.AsNoTracking().AsQueryable();
        if (activeOnly) query = query.Where(p => p.IsActive);
        var list = await query.ToListAsync(ct);
        return list.OrderBy(p => p.CycleMonths).ThenBy(p => p.UnitPrice).ToList();
    }

    public async Task<RecurringDetailResult?> GetDetailAsync(int id, CancellationToken ct = default)
    {
        var schedule = await db.BillingSchedules
            .AsNoTracking()
            .Include(s => s.Nnt)
            .Include(s => s.Plan)
            .FirstOrDefaultAsync(s => s.Id == id, ct);
        if (schedule == null) return null;

        var runs = await db.RecurringRunHistories
            .AsNoTracking()
            .Where(r => r.BillingScheduleId == id)
            .OrderByDescending(r => r.ExecutedAt)
            .ThenByDescending(r => r.Id)
            .ToListAsync(ct);

        return new RecurringDetailResult(schedule, runs);
    }

    public async Task<(bool ok, string msg, BillingSchedule? item)> CreateScheduleAsync(
        RecurringScheduleInput input,
        string? actor = null,
        CancellationToken ct = default)
    {
        Nnt? nnt = null;
        if (input.NntId.HasValue && input.NntId.Value > 0)
            nnt = await db.Nnts.FirstOrDefaultAsync(n => n.Id == input.NntId.Value, ct);
        else if (!string.IsNullOrWhiteSpace(input.TaxCode))
        {
            var tax = input.TaxCode.Trim();
            nnt = await db.Nnts.FirstOrDefaultAsync(n => n.Mst == tax, ct);
        }

        if (nnt == null)
            return (false, "ERR_NNT_NOT_FOUND: Không tìm thấy Người nộp thuế (MST) hợp lệ trên hệ thống.", null);

        SubscriptionPlan? plan = null;
        if (input.PlanId.HasValue && input.PlanId.Value > 0)
            plan = await db.SubscriptionPlans.FirstOrDefaultAsync(p => p.Id == input.PlanId.Value, ct);
        else if (!string.IsNullOrWhiteSpace(input.PlanCode))
        {
            var pc = input.PlanCode.Trim();
            plan = await db.SubscriptionPlans.FirstOrDefaultAsync(p => p.PlanCode == pc, ct);
        }

        var cycle = BillingCycleCodes.Normalize(input.BillingCycle ?? plan?.BillingCycle);
        var cycleMonths = BillingCycleCodes.ToMonths(cycle);
        var category = (input.Category ?? plan?.Category ?? "TVAN").Trim().ToUpperInvariant();
        var qty = input.Quantity > 0 ? input.Quantity : 1;
        var unitPrice = input.UnitPrice ?? plan?.UnitPrice ?? 0m;
        if (unitPrice <= 0m)
            return (false, "ERR_INVALID_PRICE: Đơn giá chu kỳ phải lớn hơn 0.", null);

        var discountPct = Math.Clamp(input.DiscountPercent ?? 0m, 0m, 80m);
        var vatRate = Math.Clamp(input.VatRate ?? plan?.VatRate ?? 10m, 0m, 20m);
        var (net, vat, gross) = ComputeAmounts(unitPrice, qty, discountPct, vatRate);
        var includedInvoices = input.IncludedInvoices ?? ((plan?.IncludedInvoices ?? 500) * qty);

        var start = (input.StartDate ?? DateTime.UtcNow).ToUniversalTime();
        var nextBill = input.NextBillingDate?.ToUniversalTime() ?? start.AddMonths(cycleMonths);
        var scheduleCode = $"REC-{category}-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(100, 999)}";

        var schedule = new BillingSchedule
        {
            ScheduleCode = scheduleCode,
            NntId = nnt.Id,
            TaxCode = nnt.Mst,
            CustomerName = nnt.Name,
            CustomerEmail = nnt.Email,
            PlanId = plan?.Id,
            PlanCode = plan?.PlanCode ?? (input.PlanCode?.Trim() ?? $"{category}_{cycle}"),
            PlanName = !string.IsNullOrWhiteSpace(input.PlanName) ? input.PlanName.Trim() : (plan?.PlanName ?? $"Gói {category} định kỳ"),
            Category = category,
            BillingCycle = cycle,
            CycleMonths = cycleMonths,
            Quantity = qty,
            UnitPrice = unitPrice,
            DiscountPercent = discountPct,
            VatRate = vatRate,
            NetAmount = net,
            VatAmount = vat,
            GrossAmount = gross,
            IncludedInvoices = Math.Max(0, includedInvoices),
            AutoRenew = input.AutoRenew ?? plan?.AutoRenewDefault ?? true,
            AutoIssueInvoice = input.AutoIssueInvoice ?? true,
            PaymentMethod = string.IsNullOrWhiteSpace(input.PaymentMethod) ? "VNPAY" : input.PaymentMethod.Trim().ToUpperInvariant(),
            Status = ScheduleStatusCodes.Active,
            StartDate = start,
            NextBillingDate = nextBill,
            MaxCycles = input.MaxCycles is > 0 ? input.MaxCycles : null,
            Notes = string.IsNullOrWhiteSpace(input.Notes) ? null : input.Notes.Trim(),
            CreatedBy = string.IsNullOrWhiteSpace(actor) ? "billing" : actor.Trim()
        };

        db.BillingSchedules.Add(schedule);
        await db.SaveChangesAsync(ct);
        schedule.Nnt = nnt;
        schedule.Plan = plan;
        return (true, $"Đã tạo lịch thu cước định kỳ {schedule.ScheduleCode} cho MST {nnt.Mst}.", schedule);
    }

    public async Task<(bool ok, string msg, BillingSchedule? item)> UpdateScheduleAsync(
        int id,
        RecurringScheduleInput input,
        string? actor = null,
        CancellationToken ct = default)
    {
        var schedule = await db.BillingSchedules.Include(s => s.Nnt).FirstOrDefaultAsync(s => s.Id == id, ct);
        if (schedule == null)
            return (false, "ERR_SCHEDULE_NOT_FOUND: Không tìm thấy lịch gói cước định kỳ.", null);

        SubscriptionPlan? plan = null;
        if (input.PlanId.HasValue && input.PlanId.Value > 0)
            plan = await db.SubscriptionPlans.FirstOrDefaultAsync(p => p.Id == input.PlanId.Value, ct);
        else if (!string.IsNullOrWhiteSpace(input.PlanCode))
        {
            var pc = input.PlanCode.Trim();
            plan = await db.SubscriptionPlans.FirstOrDefaultAsync(p => p.PlanCode == pc, ct);
        }

        if (plan != null)
        {
            schedule.PlanId = plan.Id;
            schedule.PlanCode = plan.PlanCode;
            schedule.PlanName = string.IsNullOrWhiteSpace(input.PlanName) ? plan.PlanName : input.PlanName.Trim();
            schedule.Category = string.IsNullOrWhiteSpace(input.Category) ? plan.Category : input.Category.Trim().ToUpperInvariant();
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(input.PlanName)) schedule.PlanName = input.PlanName.Trim();
            if (!string.IsNullOrWhiteSpace(input.Category)) schedule.Category = input.Category.Trim().ToUpperInvariant();
        }

        var cycle = BillingCycleCodes.Normalize(input.BillingCycle ?? schedule.BillingCycle);
        schedule.BillingCycle = cycle;
        schedule.CycleMonths = BillingCycleCodes.ToMonths(cycle);
        schedule.Quantity = input.Quantity > 0 ? input.Quantity : schedule.Quantity;
        schedule.UnitPrice = input.UnitPrice ?? plan?.UnitPrice ?? schedule.UnitPrice;
        if (schedule.UnitPrice <= 0m)
            return (false, "ERR_INVALID_PRICE: Đơn giá chu kỳ phải lớn hơn 0.", null);

        schedule.DiscountPercent = Math.Clamp(input.DiscountPercent ?? schedule.DiscountPercent, 0m, 80m);
        schedule.VatRate = Math.Clamp(input.VatRate ?? schedule.VatRate, 0m, 20m);
        var (net, vat, gross) = ComputeAmounts(schedule.UnitPrice, schedule.Quantity, schedule.DiscountPercent, schedule.VatRate);
        schedule.NetAmount = net;
        schedule.VatAmount = vat;
        schedule.GrossAmount = gross;

        if (input.IncludedInvoices.HasValue)
            schedule.IncludedInvoices = Math.Max(0, input.IncludedInvoices.Value);
        else if (plan != null)
            schedule.IncludedInvoices = plan.IncludedInvoices * schedule.Quantity;

        if (input.AutoRenew.HasValue) schedule.AutoRenew = input.AutoRenew.Value;
        if (input.AutoIssueInvoice.HasValue) schedule.AutoIssueInvoice = input.AutoIssueInvoice.Value;
        if (!string.IsNullOrWhiteSpace(input.PaymentMethod)) schedule.PaymentMethod = input.PaymentMethod.Trim().ToUpperInvariant();
        if (input.NextBillingDate.HasValue) schedule.NextBillingDate = input.NextBillingDate.Value.ToUniversalTime();
        if (input.MaxCycles.HasValue) schedule.MaxCycles = input.MaxCycles.Value > 0 ? input.MaxCycles.Value : null;
        if (input.Notes != null) schedule.Notes = string.IsNullOrWhiteSpace(input.Notes) ? null : input.Notes.Trim();
        schedule.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        return (true, $"Đã cập nhật lịch định kỳ {schedule.ScheduleCode}.", schedule);
    }

    public async Task<(bool ok, string msg, BillingSchedule? item)> PauseScheduleAsync(
        int id,
        string? reason = null,
        string? actor = null,
        CancellationToken ct = default)
    {
        var schedule = await db.BillingSchedules.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (schedule == null)
            return (false, "ERR_SCHEDULE_NOT_FOUND: Không tìm thấy lịch gói cước định kỳ.", null);
        if (schedule.Status == ScheduleStatusCodes.Cancelled || schedule.Status == ScheduleStatusCodes.Completed)
            return (false, $"ERR_INVALID_STATE: Không thể tạm dừng lịch đang ở trạng thái {schedule.Status}.", null);

        schedule.Status = ScheduleStatusCodes.Paused;
        schedule.PausedAt = DateTime.UtcNow;
        schedule.PauseReason = string.IsNullOrWhiteSpace(reason) ? "Tạm dừng theo yêu cầu quản trị viên" : reason.Trim();
        schedule.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Paused recurring schedule {ScheduleCode} by {Actor}", schedule.ScheduleCode, actor ?? "system");
        return (true, $"Đã tạm dừng tự gia hạn cho lịch {schedule.ScheduleCode}.", schedule);
    }

    public async Task<(bool ok, string msg, BillingSchedule? item)> ResumeScheduleAsync(
        int id,
        DateTime? nextBillingDate = null,
        string? actor = null,
        CancellationToken ct = default)
    {
        var schedule = await db.BillingSchedules.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (schedule == null)
            return (false, "ERR_SCHEDULE_NOT_FOUND: Không tìm thấy lịch gói cước định kỳ.", null);
        if (schedule.Status == ScheduleStatusCodes.Cancelled)
            return (false, "ERR_INVALID_STATE: Lịch đã hủy, vui lòng tạo lịch mới.", null);

        schedule.Status = ScheduleStatusCodes.Active;
        schedule.PausedAt = null;
        schedule.PauseReason = null;
        if (nextBillingDate.HasValue)
            schedule.NextBillingDate = nextBillingDate.Value.ToUniversalTime();
        else if (schedule.NextBillingDate < DateTime.UtcNow)
            schedule.NextBillingDate = DateTime.UtcNow.AddDays(1);
        schedule.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Resumed recurring schedule {ScheduleCode} by {Actor}", schedule.ScheduleCode, actor ?? "system");
        return (true, $"Đã kích hoạt lại tự gia hạn cho lịch {schedule.ScheduleCode}.", schedule);
    }

    public async Task<(bool ok, string msg, RecurringRunResult? result)> GenerateRecurringRunAsync(
        int id,
        string triggerType = "MANUAL_RUN_NOW",
        string? actor = null,
        CancellationToken ct = default)
    {
        var schedule = await db.BillingSchedules
            .Include(s => s.Nnt)
            .FirstOrDefaultAsync(s => s.Id == id, ct);
        if (schedule == null)
            return (false, "ERR_SCHEDULE_NOT_FOUND: Không tìm thấy lịch gói cước định kỳ.", null);

        if (schedule.Status == ScheduleStatusCodes.Cancelled || schedule.Status == ScheduleStatusCodes.Completed)
            return (false, $"ERR_INVALID_STATE: Lịch {schedule.ScheduleCode} đang ở trạng thái {schedule.Status}, không thể phát hành kỳ mới.", null);

        var nnt = schedule.Nnt ?? await db.Nnts.FirstOrDefaultAsync(n => n.Id == schedule.NntId, ct);
        if (nnt == null)
            return (false, "ERR_NNT_NOT_FOUND: Không tìm thấy NNT liên kết với lịch định kỳ.", null);

        var now = DateTime.UtcNow;
        var nextCycle = schedule.CyclesCompleted + 1;
        var periodLabel = FormatPeriodLabel(schedule.NextBillingDate, schedule.BillingCycle);
        var execActor = string.IsNullOrWhiteSpace(actor)
            ? (triggerType == "AUTO_WORKER" ? "AutoRenewalWorker" : "billing-operator")
            : actor.Trim();

        // Nhận kỳ trước, chung giao dịch với đơn và hóa đơn: nút bấm tay và tác vụ nền cùng lúc thì chỉ một bên phát hành được.
        var baseNext = schedule.NextBillingDate > now ? schedule.NextBillingDate : now;
        var newNext = baseNext.AddMonths(schedule.CycleMonths);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var claimed = await db.BillingSchedules
            .Where(s => s.Id == schedule.Id && s.NextBillingDate == schedule.NextBillingDate)
            .ExecuteUpdateAsync(u => u.SetProperty(s => s.NextBillingDate, newNext), ct);
        if (claimed == 0)
            return (false, "Lịch này vừa được phát hành, hãy tải lại.", null);

        // Đảm bảo có ServicePackage hợp lệ làm khóa ngoại cho PackageOrder
        var svcPkg = await db.ServicePackages.FirstOrDefaultAsync(p => p.IsActive, ct);
        if (svcPkg == null)
        {
            svcPkg = new ServicePackage
            {
                PackageCode = schedule.PlanCode,
                PackageName = schedule.PlanName,
                InvoiceQuantity = schedule.IncludedInvoices,
                DurationMonths = schedule.CycleMonths,
                UnitPrice = schedule.UnitPrice,
                VatRate = schedule.VatRate,
                SolutionCode = "HDDT",
                LicenseType = schedule.Category,
                IsActive = true
            };
            db.ServicePackages.Add(svcPkg);
            await db.SaveChangesAsync(ct);
        }

        var orderCode = $"ORDREC{now:yyyyMMddHHmmss}{Random.Shared.Next(100, 999)}";
        var order = new PackageOrder
        {
            NntId = nnt.Id,
            TaxCode = nnt.Mst,
            OrderCode = orderCode,
            PackageId = svcPkg.Id,
            PackageCode = schedule.PlanCode,
            PackageName = $"{schedule.PlanName} ({periodLabel})",
            Quantity = schedule.Quantity,
            InvoiceQuantity = schedule.IncludedInvoices,
            DurationMonths = schedule.CycleMonths,
            UnitPrice = schedule.UnitPrice,
            SubTotal = Math.Round(schedule.UnitPrice * schedule.Quantity, 0),
            DiscountCode = schedule.DiscountPercent > 0 ? $"REC_{schedule.DiscountPercent:0}PCT" : null,
            DiscountAmount = Math.Round(schedule.UnitPrice * schedule.Quantity - schedule.NetAmount, 0),
            VatRate = schedule.VatRate,
            VatAmount = schedule.VatAmount,
            TotalPrice = schedule.GrossAmount,
            OrderDate = now,
            PaymentMethod = schedule.PaymentMethod,
            PaymentStatus = 1,
            ActivationDate = now,
            ExpiryDate = now.AddMonths(schedule.CycleMonths),
            InvoiceBuyerName = nnt.Name,
            InvoiceBuyerTaxCode = nnt.Mst,
            InvoiceBuyerAddress = nnt.Address,
            InvoiceBuyerEmail = nnt.Email,
            Remark = $"Tự động gia hạn kỳ #{nextCycle} từ lịch {schedule.ScheduleCode}",
            CreateBy = execActor
        };
        db.PackageOrders.Add(order);

        Invoice? invoice = null;
        string? invoiceCode = null;
        if (schedule.AutoIssueInvoice)
        {
            var lastNo = await db.Invoices
                .AsNoTracking()
                .Where(i => i.NntId == nnt.Id && i.Symbol == "1C26TAA")
                .OrderByDescending(i => i.No)
                .Select(i => i.No)
                .FirstOrDefaultAsync(ct);
            var nextNoInt = int.TryParse(lastNo, out var parsed) ? parsed + 1 : 1;
            var nextNo = nextNoInt.ToString("D8");
            invoiceCode = $"REC{now:yyyyMMddHHmmss}{Random.Shared.Next(10, 99)}";
            var tctCode = $"00REC{now:yyyyMMddHHmmss}{Random.Shared.Next(1000, 9999)}";

            invoice = new Invoice
            {
                NntId = nnt.Id,
                InvoiceCode = invoiceCode,
                InvoiceType = "01GTKT",
                TInvoiceCode = "MAU_01GTKT_001",
                FormNo = "1",
                Symbol = "1C26TAA",
                No = nextNo,
                SourceInvoiceCode = SourceInvoiceCodes.Root,
                InvoiceAdjType = InvoiceAdjTypes.Normal,
                CustomerNntCode = nnt.Mst,
                BuyerName = nnt.PresentBy ?? nnt.Name,
                CustomerNntBuyerName = nnt.Name,
                BuyerMst = nnt.Mst,
                BuyerAddress = nnt.Address ?? "Việt Nam",
                CustomerNntEmail = nnt.Email,
                EmailSend = nnt.Email,
                PaymentMethodCode = schedule.PaymentMethod == "BANK_TRANSFER" ? "CK" : "TMCK",
                CurrencyCode = "VND",
                CurrencyRate = 1m,
                Amount = schedule.NetAmount,
                VatRate = schedule.VatRate,
                TotalValVatOverride = schedule.VatAmount,
                TotalValPmt = schedule.GrossAmount,
                IssuedDate = now.Date,
                Status = InvoiceStatus.Accepted,
                TctCode = tctCode,
                SentAt = now,
                SignedDate = now,
                Remark = $"Hóa đơn cước định kỳ {schedule.PlanName} · Kỳ {periodLabel}",
                CreateBy = execActor,
                Details = new List<InvoiceDtl>
                {
                    new()
                    {
                        Idx = 1,
                        Stt = 1,
                        InvoiceDtlType = InvoiceDtlTypes.Goods,
                        SpecCode = schedule.PlanCode,
                        SpecName = $"{schedule.PlanName} — Kỳ {periodLabel} (+{schedule.IncludedInvoices:N0} HĐ)",
                        UnitCode = "GOI",
                        UnitName = "Gói",
                        Qty = schedule.Quantity,
                        UnitPrice = schedule.UnitPrice,
                        DiscountRate = schedule.DiscountPercent,
                        ValDiscount = Math.Round(schedule.UnitPrice * schedule.Quantity - schedule.NetAmount, 0),
                        ValInvoice = schedule.NetAmount,
                        VatRateCode = $"VAT{(int)schedule.VatRate}",
                        VatRate = schedule.VatRate,
                        VatDesc = $"{schedule.VatRate:0}%",
                        ValTax = schedule.VatAmount,
                        ValAfterTax = schedule.GrossAmount
                    }
                }
            };
            db.Invoices.Add(invoice);
        }

        // Cộng hạn mức hóa đơn vào NNT & InvoiceLicense
        nnt.PackageCode = schedule.PlanCode;
        nnt.QtyLicense += schedule.IncludedInvoices;
        nnt.LogLuDTimeUtc = now;
        nnt.LogLuBy = execActor;

        var lic = await db.InvoiceLicenses.FirstOrDefaultAsync(l => l.Mst == nnt.Mst, ct);
        if (lic != null)
        {
            lic.TotalQty += schedule.IncludedInvoices;
            lic.QtyRemain += schedule.IncludedInvoices;
            lic.LogLuDTimeUtc = now;
            lic.LogLuBy = execActor;
        }

        db.Messages.Add(new TranMessage
        {
            NntId = nnt.Id,
            Type = MsgType.RegisterNnt,
            Dir = MsgDir.Out,
            Code = "200",
            Text = $"Gia hạn định kỳ {schedule.ScheduleCode} kỳ #{nextCycle} ({periodLabel}): +{schedule.IncludedInvoices} HĐ cho MST {nnt.Mst}"
        });

        await db.SaveChangesAsync(ct);

        var runCode = $"RUN-{now:yyyyMMddHHmmss}-{Random.Shared.Next(100, 999)}";
        var run = new RecurringRunHistory
        {
            BillingScheduleId = schedule.Id,
            ScheduleCode = schedule.ScheduleCode,
            RunCode = runCode,
            TriggerType = triggerType,
            BillingPeriodLabel = periodLabel,
            CycleNumber = nextCycle,
            InvoiceId = invoice?.Id,
            InvoiceCode = invoiceCode,
            PackageOrderId = order.Id,
            OrderCode = order.OrderCode,
            QuotaGranted = schedule.IncludedInvoices,
            AmountBeforeVat = schedule.NetAmount,
            VatAmount = schedule.VatAmount,
            TotalAmount = schedule.GrossAmount,
            Status = "SUCCESS",
            ExecutedBy = execActor,
            ExecutedAt = now
        };
        db.RecurringRunHistories.Add(run);

        schedule.CyclesCompleted = nextCycle;
        schedule.LastBilledAt = now;
        schedule.TotalBilledAmount += schedule.GrossAmount;
        schedule.NextBillingDate = newNext;
        if (schedule.MaxCycles.HasValue && nextCycle >= schedule.MaxCycles.Value)
            schedule.Status = ScheduleStatusCodes.Completed;
        else if (schedule.Status == ScheduleStatusCodes.Paused)
            schedule.Status = ScheduleStatusCodes.Active;
        schedule.UpdatedAt = now;

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return (true,
            $"Đã phát hành kỳ #{nextCycle} ({periodLabel}) cho {schedule.ScheduleCode}: đơn {order.OrderCode}, cộng {schedule.IncludedInvoices:N0} HĐ.",
            new RecurringRunResult(schedule, run, order, invoice));
    }

    public async Task<RecurringForecastResult> GetForecastAsync(int months = 12, CancellationToken ct = default)
    {
        months = Math.Clamp(months, 3, 24);
        var active = await db.BillingSchedules
            .AsNoTracking()
            .Where(s => s.Status == ScheduleStatusCodes.Active)
            .ToListAsync(ct);

        var mrr = Math.Round(active.Sum(s => s.CycleMonths > 0 ? s.GrossAmount / s.CycleMonths : s.GrossAmount), 0);
        var arr = Math.Round(mrr * 12m, 0);

        var startMonth = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var monthPoints = new List<ForecastMonthPoint>(months);

        for (var i = 0; i < months; i++)
        {
            var mStart = startMonth.AddMonths(i);
            var mEnd = mStart.AddMonths(1);
            var renewals = 0;
            var quota = 0;
            decimal net = 0m, vat = 0m, gross = 0m;

            foreach (var s in active)
            {
                var stepMonths = Math.Max(1, s.CycleMonths);
                var cursor = s.NextBillingDate;
                var guard = 0;
                while (cursor < mStart && guard < 120)
                {
                    cursor = cursor.AddMonths(stepMonths);
                    guard++;
                }
                if (cursor >= mStart && cursor < mEnd)
                {
                    if (!s.MaxCycles.HasValue || (s.CyclesCompleted + 1 + guard) <= s.MaxCycles.Value)
                    {
                        renewals++;
                        quota += s.IncludedInvoices;
                        net += s.NetAmount;
                        vat += s.VatAmount;
                        gross += s.GrossAmount;
                    }
                }
            }

            monthPoints.Add(new ForecastMonthPoint(
                MonthKey: mStart.ToString("yyyy-MM"),
                MonthLabel: $"T{mStart:MM/yyyy}",
                ProjectedRenewals: renewals,
                ProjectedQuotaInvoices: quota,
                ProjectedNetRevenue: net,
                ProjectedVatAmount: vat,
                ProjectedGrossRevenue: gross));
        }

        var byCategory = active
            .GroupBy(s => s.Category)
            .Select(g =>
            {
                var catMrr = Math.Round(g.Sum(x => x.CycleMonths > 0 ? x.GrossAmount / x.CycleMonths : x.GrossAmount), 0);
                return new ForecastBreakdownItem(g.Key, g.Count(), catMrr, catMrr * 12m);
            })
            .OrderByDescending(x => x.Mrr)
            .ToList();

        var byCycle = active
            .GroupBy(s => s.BillingCycle)
            .Select(g =>
            {
                var cyMrr = Math.Round(g.Sum(x => x.CycleMonths > 0 ? x.GrossAmount / x.CycleMonths : x.GrossAmount), 0);
                return new ForecastBreakdownItem(g.Key, g.Count(), cyMrr, cyMrr * 12m);
            })
            .OrderByDescending(x => x.Mrr)
            .ToList();

        return new RecurringForecastResult(mrr, arr, active.Count, monthPoints, byCategory, byCycle);
    }

    public async Task<int> ProcessDueRenewalsAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var dueIds = await db.BillingSchedules
            .AsNoTracking()
            .Where(s => s.Status == ScheduleStatusCodes.Active && s.AutoRenew && s.NextBillingDate <= now)
            .OrderBy(s => s.NextBillingDate)
            .Select(s => s.Id)
            .Take(25)
            .ToListAsync(ct);

        var processed = 0;
        foreach (var id in dueIds)
        {
            var (ok, msg, _) = await GenerateRecurringRunAsync(id, "AUTO_WORKER", "AutoRenewalWorker", ct);
            if (ok) processed++;
            else logger.LogWarning("AutoRenewalWorker skipped schedule {Id}: {Msg}", id, msg);
        }
        return processed;
    }

    private static (decimal net, decimal vat, decimal gross) ComputeAmounts(
        decimal unitPrice,
        int qty,
        decimal discountPct,
        decimal vatRate)
    {
        var raw = Math.Round(unitPrice * qty, 0);
        var net = Math.Round(raw * (1m - discountPct / 100m), 0);
        var vat = Math.Round(net * vatRate / 100m, 0);
        return (net, vat, net + vat);
    }

    private static string FormatPeriodLabel(DateTime dt, string cycle) => cycle switch
    {
        BillingCycleCodes.Quarterly => $"Q{((dt.Month - 1) / 3) + 1}/{dt:yyyy}",
        BillingCycleCodes.SemiAnnual => $"H{(dt.Month <= 6 ? 1 : 2)}/{dt:yyyy}",
        BillingCycleCodes.Annual => $"Năm {dt:yyyy}",
        _ => $"T{dt:MM/yyyy}"
    };
}

/// <summary>
/// Worker chạy nền kiểm tra và tự động gia hạn các gói thuê bao TVAN / CA / HĐĐT đến hạn.
/// </summary>
public sealed class AutoRenewalWorker(
    IServiceScopeFactory scopeFactory,
    IHostEnvironment env,
    ILogger<AutoRenewalWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (env.IsEnvironment("Testing"))
            return;

        try
        {
            await Task.Delay(TimeSpan.FromSeconds(20), stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                // Hai tiến trình cùng chạy lúc deploy: tiến trình sau đợi rồi mới xét, để không làm trùng.
                await using var one = await VinaCore.Core.Data.VinaSafeMigrator.LockStartupAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.GetConnectionString()!, "minitvan-recurring", stoppingToken);
                var svc = scope.ServiceProvider.GetRequiredService<IRecurringBillingService>();
                var count = await svc.ProcessDueRenewalsAsync(stoppingToken);
                if (count > 0)
                    logger.LogInformation("AutoRenewalWorker processed {Count} due recurring schedules.", count);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "AutoRenewalWorker encountered an error during sweep.");
            }

            try
            {
                await Task.Delay(TimeSpan.FromMinutes(15), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
