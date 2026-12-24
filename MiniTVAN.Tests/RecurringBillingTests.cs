using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using MiniTVAN.Controllers;
using MiniTVAN.Data;
using MiniTVAN.Models;
using MiniTVAN.Services;
using Xunit;

namespace MiniTVAN.Tests;

public sealed class RecurringBillingTests
{
    private static async Task<(AppDbContext db, RecurringBillingService svc, SqliteConnection conn)> NewCtxAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        await conn.OpenAsync();
        var opts = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opts, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        await Seeder.SeedAsync(db);
        var svc = new RecurringBillingService(db, NullLogger<RecurringBillingService>.Instance);
        return (db, svc, conn);
    }

    [Fact]
    public async Task Seeder_SeedsPlansSchedulesAndHistories_Idempotently()
    {
        var (db, svc, conn) = await NewCtxAsync();
        using (conn)
        {
            await Seeder.EnsureRecurringBillingSchemaAndSeedAsync(db);
            var overview = await svc.ListAsync();

            Assert.True(overview.Plans.Count >= 5);
            Assert.True(overview.Items.Count >= 5);
            Assert.True(overview.RecentRuns.Count >= 5);
            Assert.True(overview.Summary.Mrr > 0m);
            Assert.Equal(overview.Summary.Mrr * 12m, overview.Summary.Arr);
            Assert.True(overview.Summary.Active >= 4);
            Assert.True(overview.Summary.Paused >= 1);
        }
    }

    [Fact]
    public async Task RunNow_on_a_schedule_already_billed_elsewhere_creates_nothing()
    {
        var (db, svc, conn) = await NewCtxAsync();
        using var _conn = conn;
        var id = await db.BillingSchedules.Where(s => s.Status == ScheduleStatusCodes.Active).Select(s => s.Id).FirstAsync();
        await using var late = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        await late.BillingSchedules.FirstAsync(s => s.Id == id); // đọc trước khi nơi khác phát hành
        Assert.True((await svc.GenerateRecurringRunAsync(id, "MANUAL_RUN_NOW", "a")).ok);
        var before = (await db.PackageOrders.CountAsync(), await db.Invoices.CountAsync());

        var (ok, msg, _) = await new RecurringBillingService(late, NullLogger<RecurringBillingService>.Instance).GenerateRecurringRunAsync(id, "MANUAL_RUN_NOW", "b");
        Assert.False(ok);
        Assert.Equal("Lịch này vừa được phát hành, hãy tải lại.", msg);
        Assert.Equal(before, (await db.PackageOrders.CountAsync(), await db.Invoices.CountAsync()));
    }

    [Fact]
    public async Task RecurringBilling_CreateUpdatePauseResumeAndRunNow_UpdatesInvoiceLicenseAndForecast()
    {
        var (db, svc, conn) = await NewCtxAsync();
        using (conn)
        {
            var nntBefore = await db.Nnts.AsNoTracking().FirstAsync(n => n.Mst == "0101243150");
            var quotaBefore = nntBefore.QtyLicense;

            var (ok, _, created) = await svc.CreateScheduleAsync(new RecurringScheduleInput
            {
                TaxCode = "0101243150",
                PlanCode = "TVAN_PRO_MONTHLY",
                Category = "TVAN",
                BillingCycle = "QUARTERLY",
                Quantity = 2,
                UnitPrice = 2_000_000m,
                DiscountPercent = 10m,
                VatRate = 10m,
                IncludedInvoices = 1_500,
                AutoRenew = true,
                AutoIssueInvoice = true,
                PaymentMethod = "VNPAY",
                NextBillingDate = DateTime.UtcNow.AddDays(-1)
            }, "tester");

            Assert.True(ok);
            Assert.NotNull(created);
            Assert.Equal(3_600_000m, created!.NetAmount);
            Assert.Equal(360_000m, created.VatAmount);
            Assert.Equal(3_960_000m, created.GrossAmount);
            Assert.Equal(3, created.CycleMonths);

            var (updOk, _, updated) = await svc.UpdateScheduleAsync(created.Id, new RecurringScheduleInput
            {
                Quantity = 1,
                UnitPrice = 3_000_000m,
                DiscountPercent = 0m,
                VatRate = 8m,
                IncludedInvoices = 2_000,
                Notes = "Updated cycle terms"
            }, "tester");
            Assert.True(updOk);
            Assert.Equal(3_000_000m, updated!.NetAmount);
            Assert.Equal(240_000m, updated.VatAmount);
            Assert.Equal(3_240_000m, updated.GrossAmount);

            var (pauseOk, _, paused) = await svc.PauseScheduleAsync(created.Id, "Chờ đối soát hợp đồng", "tester");
            Assert.True(pauseOk);
            Assert.Equal(ScheduleStatusCodes.Paused, paused!.Status);
            Assert.Equal("Chờ đối soát hợp đồng", paused.PauseReason);

            var (resumeOk, _, resumed) = await svc.ResumeScheduleAsync(created.Id, DateTime.UtcNow.AddDays(-1), "tester");
            Assert.True(resumeOk);
            Assert.Equal(ScheduleStatusCodes.Active, resumed!.Status);
            Assert.Null(resumed.PauseReason);

            var prevNextDate = resumed.NextBillingDate;
            var (runOk, _, runResult) = await svc.GenerateRecurringRunAsync(created.Id, "MANUAL_RUN_NOW", "tester");
            Assert.True(runOk);
            Assert.NotNull(runResult);
            Assert.NotNull(runResult!.Invoice);
            Assert.Equal(InvoiceStatus.Accepted, runResult.Invoice!.Status);
            Assert.Equal(1, runResult.Schedule.CyclesCompleted);
            Assert.True(runResult.Schedule.NextBillingDate > prevNextDate);
            Assert.Equal(3_240_000m, runResult.Run.TotalAmount);
            Assert.Equal(2_000, runResult.Run.QuotaGranted);

            var nntAfter = await db.Nnts.AsNoTracking().FirstAsync(n => n.Mst == "0101243150");
            Assert.Equal(quotaBefore + 2_000, nntAfter.QtyLicense);

            var detail = await svc.GetDetailAsync(created.Id);
            Assert.NotNull(detail);
            Assert.Single(detail!.Runs);

            var forecast = await svc.GetForecastAsync(12);
            Assert.Equal(12, forecast.Months.Count);
            Assert.True(forecast.CurrentMrr > 0m);
            Assert.True(forecast.ByCategory.Count >= 1);
            Assert.True(forecast.ByCycle.Count >= 1);
        }
    }

    [Fact]
    public async Task AutoRenewalWorker_ProcessDueRenewals_ExecutesDueActiveSchedules()
    {
        var (db, svc, conn) = await NewCtxAsync();
        using (conn)
        {
            var (_, _, dueSchedule) = await svc.CreateScheduleAsync(new RecurringScheduleInput
            {
                TaxCode = "0101243150",
                PlanCode = "CA_HSM_QUARTERLY",
                BillingCycle = "MONTHLY",
                UnitPrice = 1_500_000m,
                VatRate = 10m,
                IncludedInvoices = 300,
                AutoRenew = true,
                AutoIssueInvoice = true,
                NextBillingDate = DateTime.UtcNow.AddMinutes(-5)
            }, "seed-test");

            var processed = await svc.ProcessDueRenewalsAsync();
            Assert.True(processed >= 1);

            var after = await db.BillingSchedules.AsNoTracking().FirstAsync(s => s.Id == dueSchedule!.Id);
            Assert.Equal(1, after.CyclesCompleted);
            Assert.True(after.NextBillingDate > DateTime.UtcNow);
        }
    }

    [Fact]
    public async Task RecurringSchedulesController_HandlesHttpLifecycle()
    {
        var (_, svc, conn) = await NewCtxAsync();
        using (conn)
        {
            var ctrl = new RecurringSchedulesController(svc)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext
                    {
                        User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "ketoan.test")], "test"))
                    }
                }
            };

            var listRes = await ctrl.List() as OkObjectResult;
            Assert.NotNull(listRes);
            Assert.Equal(200, listRes!.StatusCode);

            var forecastRes = await ctrl.Forecast(12) as OkObjectResult;
            Assert.NotNull(forecastRes);
            var forecast = Assert.IsType<RecurringForecastResult>(forecastRes!.Value);
            Assert.Equal(12, forecast.Months.Count);
        }
    }
}
