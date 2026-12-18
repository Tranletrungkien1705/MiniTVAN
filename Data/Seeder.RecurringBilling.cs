using Microsoft.EntityFrameworkCore;
using MiniTVAN.Models;

namespace MiniTVAN.Data;

/// <summary>
/// Khởi tạo DDL (SQLite + PostgreSQL) và dữ liệu mẫu cho Gói cước Định kỳ &amp; Tự gia hạn TVAN / CA / HĐĐT.
/// </summary>
public static partial class Seeder
{
    public static async Task EnsureRecurringBillingSchemaAndSeedAsync(AppDbContext db, CancellationToken ct = default)
    {
        await MigrateSqliteRecurringBillingAsync(db, ct);
        await MigratePostgresRecurringBillingAsync(db, ct);

        if (!await db.SubscriptionPlans.AnyAsync(ct))
        {
            db.SubscriptionPlans.AddRange(
                new SubscriptionPlan
                {
                    PlanCode = "TVAN_PRO_MONTHLY",
                    PlanName = "Gói Truyền nhận TVAN Pro (Hàng tháng)",
                    Category = "TVAN",
                    BillingCycle = BillingCycleCodes.Monthly,
                    CycleMonths = 1,
                    UnitPrice = 1_200_000m,
                    VatRate = 10m,
                    IncludedInvoices = 500,
                    AutoRenewDefault = true,
                    Description = "Truyền nhận thông điệp 200/202/204/300 Hilo CQT, SLA 99.95% & cấp 500 số HĐ/tháng.",
                    IsActive = true
                },
                new SubscriptionPlan
                {
                    PlanCode = "CA_HSM_QUARTERLY",
                    PlanName = "Gói Chữ ký số HSM Cloud (Hàng quý)",
                    Category = "CA",
                    BillingCycle = BillingCycleCodes.Quarterly,
                    CycleMonths = 3,
                    UnitPrice = 2_700_000m,
                    VatRate = 10m,
                    IncludedInvoices = 1_500,
                    AutoRenewDefault = true,
                    Description = "Ký số XAdES-BES tốc độ cao không cần USB Token, gia hạn chứng thư số hàng quý.",
                    IsActive = true
                },
                new SubscriptionPlan
                {
                    PlanCode = "HDDT_ENT_QUARTERLY",
                    PlanName = "Gói Hóa đơn Điện tử Enterprise (Hàng quý)",
                    Category = "HDDT",
                    BillingCycle = BillingCycleCodes.Quarterly,
                    CycleMonths = 3,
                    UnitPrice = 4_500_000m,
                    VatRate = 8m,
                    IncludedInvoices = 3_000,
                    AutoRenewDefault = true,
                    Description = "Gói phát hành HĐĐT TT78 2.1.0 + Webhook callback ERP + lưu trữ XML 10 năm.",
                    IsActive = true
                },
                new SubscriptionPlan
                {
                    PlanCode = "TVAN_BUNDLE_SEMI",
                    PlanName = "Combo TVAN + CA HSM 6 tháng",
                    Category = "BUNDLE",
                    BillingCycle = BillingCycleCodes.SemiAnnual,
                    CycleMonths = 6,
                    UnitPrice = 9_600_000m,
                    VatRate = 10m,
                    IncludedInvoices = 6_000,
                    AutoRenewDefault = true,
                    Description = "Trọn gói truyền nhận CQT + ký số HSM + cảnh báo DLQ tự động trong 6 tháng.",
                    IsActive = true
                },
                new SubscriptionPlan
                {
                    PlanCode = "HDDT_UNLIMITED_ANNUAL",
                    PlanName = "Gói Tập đoàn TVAN + HĐĐT Toàn diện (Năm)",
                    Category = "BUNDLE",
                    BillingCycle = BillingCycleCodes.Annual,
                    CycleMonths = 12,
                    UnitPrice = 24_000_000m,
                    VatRate = 10m,
                    IncludedInvoices = 25_000,
                    AutoRenewDefault = true,
                    Description = "Hạn mức 25.000 hóa đơn/năm, multi-MST chi nhánh và kết nối ERP chuyên dụng.",
                    IsActive = true
                }
            );
            await db.SaveChangesAsync(ct);
        }

        if (!await db.BillingSchedules.AnyAsync(ct))
        {
            var nnts = await db.Nnts.AsNoTracking().OrderBy(n => n.Id).ToListAsync(ct);
            var primaryNnt = nnts.FirstOrDefault();
            if (primaryNnt != null)
            {
                var secondaryNnt = nnts.Skip(1).FirstOrDefault() ?? primaryNnt;
                var thirdNnt = nnts.Skip(2).FirstOrDefault() ?? primaryNnt;
                var plans = await db.SubscriptionPlans.AsNoTracking().ToListAsync(ct);
                var pMonthly = plans.First(p => p.PlanCode == "TVAN_PRO_MONTHLY");
                var pCa = plans.First(p => p.PlanCode == "CA_HSM_QUARTERLY");
                var pHddt = plans.First(p => p.PlanCode == "HDDT_ENT_QUARTERLY");
                var pSemi = plans.First(p => p.PlanCode == "TVAN_BUNDLE_SEMI");
                var pAnnual = plans.First(p => p.PlanCode == "HDDT_UNLIMITED_ANNUAL");

                var now = DateTime.UtcNow;
                var schedules = new List<BillingSchedule>
                {
                    BuildSeedSchedule("REC-TVAN-2026-001", primaryNnt, pMonthly, 2, 5m, "VNPAY", ScheduleStatusCodes.Active,
                        now.AddMonths(-3), now.AddDays(3), now.AddMonths(-1), 3,
                        "Chu kỳ định kỳ tháng tự động xuất HĐ cước TVAN & cấp quota 1.000 số/tháng"),
                    BuildSeedSchedule("REC-CA-2026-002", primaryNnt, pCa, 1, 0m, "AUTO_DEBIT", ScheduleStatusCodes.Active,
                        now.AddMonths(-6), now.AddDays(5), now.AddMonths(-3), 2,
                        "Gia hạn dịch vụ ký số HSM Cloud tập trung cho 3 chi nhánh"),
                    BuildSeedSchedule("REC-HDDT-2026-003", secondaryNnt, pHddt, 1, 10m, "BANK_TRANSFER", ScheduleStatusCodes.Active,
                        now.AddMonths(-3), now.AddDays(12), now.AddMonths(-3), 1,
                        "Chiết khấu 10% hợp đồng doanh nghiệp miền Nam"),
                    BuildSeedSchedule("REC-BND-2026-004", thirdNnt, pSemi, 1, 5m, "VNPAY", ScheduleStatusCodes.Paused,
                        now.AddMonths(-6), now.AddDays(18), now.AddMonths(-6), 1,
                        "Tạm dừng chờ doanh nghiệp nâng cấp chứng thư số mới"),
                    BuildSeedSchedule("REC-ANN-2026-005", primaryNnt, pAnnual, 1, 8m, "BANK_TRANSFER", ScheduleStatusCodes.Active,
                        now.AddMonths(-11), now.AddDays(2), now.AddMonths(-11), 1,
                        "Gói tập đoàn sắp đến kỳ gia hạn năm kế tiếp")
                };
                schedules[3].PausedAt = now.AddDays(-9);
                schedules[3].PauseReason = "Chờ gia hạn chứng thư số VNPT-CA trước khi phát hành kỳ tiếp theo";

                db.BillingSchedules.AddRange(schedules);
                await db.SaveChangesAsync(ct);

                var s1 = schedules[0];
                var s2 = schedules[1];
                var s3 = schedules[2];
                var s5 = schedules[4];

                db.RecurringRunHistories.AddRange(
                    new RecurringRunHistory
                    {
                        BillingScheduleId = s1.Id,
                        ScheduleCode = s1.ScheduleCode,
                        RunCode = "RUN-202610-001",
                        TriggerType = "AUTO_WORKER",
                        BillingPeriodLabel = now.AddMonths(-2).ToString("MM/yyyy"),
                        CycleNumber = 2,
                        InvoiceCode = "REC-INV-20261001",
                        OrderCode = "ORD-REC-20261001",
                        QuotaGranted = s1.IncludedInvoices,
                        AmountBeforeVat = s1.NetAmount,
                        VatAmount = s1.VatAmount,
                        TotalAmount = s1.GrossAmount,
                        Status = "SUCCESS",
                        ExecutedBy = "AutoRenewalWorker",
                        ExecutedAt = now.AddMonths(-2)
                    },
                    new RecurringRunHistory
                    {
                        BillingScheduleId = s1.Id,
                        ScheduleCode = s1.ScheduleCode,
                        RunCode = "RUN-202611-001",
                        TriggerType = "AUTO_WORKER",
                        BillingPeriodLabel = now.AddMonths(-1).ToString("MM/yyyy"),
                        CycleNumber = 3,
                        InvoiceCode = "REC-INV-20261101",
                        OrderCode = "ORD-REC-20261101",
                        QuotaGranted = s1.IncludedInvoices,
                        AmountBeforeVat = s1.NetAmount,
                        VatAmount = s1.VatAmount,
                        TotalAmount = s1.GrossAmount,
                        Status = "SUCCESS",
                        ExecutedBy = "AutoRenewalWorker",
                        ExecutedAt = now.AddMonths(-1)
                    },
                    new RecurringRunHistory
                    {
                        BillingScheduleId = s2.Id,
                        ScheduleCode = s2.ScheduleCode,
                        RunCode = "RUN-202609-002",
                        TriggerType = "AUTO_WORKER",
                        BillingPeriodLabel = $"Q{((now.AddMonths(-3).Month - 1) / 3) + 1}/{now.AddMonths(-3):yyyy}",
                        CycleNumber = 2,
                        InvoiceCode = "REC-INV-20260902",
                        OrderCode = "ORD-REC-20260902",
                        QuotaGranted = s2.IncludedInvoices,
                        AmountBeforeVat = s2.NetAmount,
                        VatAmount = s2.VatAmount,
                        TotalAmount = s2.GrossAmount,
                        Status = "SUCCESS",
                        ExecutedBy = "AutoRenewalWorker",
                        ExecutedAt = now.AddMonths(-3)
                    },
                    new RecurringRunHistory
                    {
                        BillingScheduleId = s3.Id,
                        ScheduleCode = s3.ScheduleCode,
                        RunCode = "RUN-202609-003",
                        TriggerType = "MANUAL_RUN_NOW",
                        BillingPeriodLabel = $"Q{((now.AddMonths(-3).Month - 1) / 3) + 1}/{now.AddMonths(-3):yyyy}",
                        CycleNumber = 1,
                        InvoiceCode = "REC-INV-20260903",
                        OrderCode = "ORD-REC-20260903",
                        QuotaGranted = s3.IncludedInvoices,
                        AmountBeforeVat = s3.NetAmount,
                        VatAmount = s3.VatAmount,
                        TotalAmount = s3.GrossAmount,
                        Status = "SUCCESS",
                        ExecutedBy = "ketoan.tvan",
                        ExecutedAt = now.AddMonths(-3)
                    },
                    new RecurringRunHistory
                    {
                        BillingScheduleId = s5.Id,
                        ScheduleCode = s5.ScheduleCode,
                        RunCode = "RUN-202601-005",
                        TriggerType = "AUTO_WORKER",
                        BillingPeriodLabel = $"Năm {now.AddMonths(-11):yyyy}",
                        CycleNumber = 1,
                        InvoiceCode = "REC-INV-20260105",
                        OrderCode = "ORD-REC-20260105",
                        QuotaGranted = s5.IncludedInvoices,
                        AmountBeforeVat = s5.NetAmount,
                        VatAmount = s5.VatAmount,
                        TotalAmount = s5.GrossAmount,
                        Status = "SUCCESS",
                        ExecutedBy = "AutoRenewalWorker",
                        ExecutedAt = now.AddMonths(-11)
                    }
                );
                await db.SaveChangesAsync(ct);
            }
        }
    }

    private static BillingSchedule BuildSeedSchedule(
        string code,
        Nnt nnt,
        SubscriptionPlan plan,
        int qty,
        decimal discountPct,
        string paymentMethod,
        string status,
        DateTime startDate,
        DateTime nextBillingDate,
        DateTime lastBilledAt,
        int cyclesCompleted,
        string notes)
    {
        var raw = Math.Round(plan.UnitPrice * qty, 0);
        var net = Math.Round(raw * (1m - discountPct / 100m), 0);
        var vat = Math.Round(net * plan.VatRate / 100m, 0);
        var gross = net + vat;

        return new BillingSchedule
        {
            ScheduleCode = code,
            NntId = nnt.Id,
            TaxCode = nnt.Mst,
            CustomerName = nnt.Name,
            CustomerEmail = nnt.Email,
            PlanId = plan.Id,
            PlanCode = plan.PlanCode,
            PlanName = plan.PlanName,
            Category = plan.Category,
            BillingCycle = plan.BillingCycle,
            CycleMonths = plan.CycleMonths,
            Quantity = qty,
            UnitPrice = plan.UnitPrice,
            DiscountPercent = discountPct,
            VatRate = plan.VatRate,
            NetAmount = net,
            VatAmount = vat,
            GrossAmount = gross,
            IncludedInvoices = plan.IncludedInvoices * qty,
            AutoRenew = true,
            AutoIssueInvoice = true,
            PaymentMethod = paymentMethod,
            Status = status,
            StartDate = startDate,
            NextBillingDate = nextBillingDate,
            LastBilledAt = lastBilledAt,
            CyclesCompleted = cyclesCompleted,
            TotalBilledAmount = gross * cyclesCompleted,
            Notes = notes,
            CreatedBy = "seed"
        };
    }

    private static async Task MigrateSqliteRecurringBillingAsync(AppDbContext db, CancellationToken ct)
    {
        if (!db.Database.IsSqlite()) return;
        var ddl = new[]
        {
            """
            CREATE TABLE IF NOT EXISTS "SubscriptionPlans" (
                "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "PlanCode" TEXT NOT NULL DEFAULT '',
                "PlanName" TEXT NOT NULL DEFAULT '',
                "Category" TEXT NOT NULL DEFAULT 'TVAN',
                "BillingCycle" TEXT NOT NULL DEFAULT 'MONTHLY',
                "CycleMonths" INTEGER NOT NULL DEFAULT 1,
                "UnitPrice" TEXT NOT NULL DEFAULT '0',
                "VatRate" TEXT NOT NULL DEFAULT '10',
                "IncludedInvoices" INTEGER NOT NULL DEFAULT 0,
                "AutoRenewDefault" INTEGER NOT NULL DEFAULT 1,
                "Description" TEXT NULL,
                "IsActive" INTEGER NOT NULL DEFAULT 1,
                "CreatedAt" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            )
            """,
            """CREATE UNIQUE INDEX IF NOT EXISTS "IX_SubscriptionPlans_OrgId_PlanCode" ON "SubscriptionPlans" ("OrgId", "PlanCode")""",
            """
            CREATE TABLE IF NOT EXISTS "BillingSchedules" (
                "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "ScheduleCode" TEXT NOT NULL DEFAULT '',
                "NntId" INTEGER NOT NULL,
                "TaxCode" TEXT NOT NULL DEFAULT '',
                "CustomerName" TEXT NOT NULL DEFAULT '',
                "CustomerEmail" TEXT NULL,
                "PlanId" INTEGER NULL,
                "PlanCode" TEXT NOT NULL DEFAULT '',
                "PlanName" TEXT NOT NULL DEFAULT '',
                "Category" TEXT NOT NULL DEFAULT 'TVAN',
                "BillingCycle" TEXT NOT NULL DEFAULT 'MONTHLY',
                "CycleMonths" INTEGER NOT NULL DEFAULT 1,
                "Quantity" INTEGER NOT NULL DEFAULT 1,
                "UnitPrice" TEXT NOT NULL DEFAULT '0',
                "DiscountPercent" TEXT NOT NULL DEFAULT '0',
                "VatRate" TEXT NOT NULL DEFAULT '10',
                "NetAmount" TEXT NOT NULL DEFAULT '0',
                "VatAmount" TEXT NOT NULL DEFAULT '0',
                "GrossAmount" TEXT NOT NULL DEFAULT '0',
                "IncludedInvoices" INTEGER NOT NULL DEFAULT 0,
                "AutoRenew" INTEGER NOT NULL DEFAULT 1,
                "AutoIssueInvoice" INTEGER NOT NULL DEFAULT 1,
                "PaymentMethod" TEXT NOT NULL DEFAULT 'VNPAY',
                "Status" TEXT NOT NULL DEFAULT 'ACTIVE',
                "StartDate" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                "NextBillingDate" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                "LastBilledAt" TEXT NULL,
                "EndDate" TEXT NULL,
                "CyclesCompleted" INTEGER NOT NULL DEFAULT 0,
                "MaxCycles" INTEGER NULL,
                "TotalBilledAmount" TEXT NOT NULL DEFAULT '0',
                "PausedAt" TEXT NULL,
                "PauseReason" TEXT NULL,
                "Notes" TEXT NULL,
                "CreatedBy" TEXT NULL,
                "CreatedAt" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                "UpdatedAt" TEXT NULL
            )
            """,
            """CREATE UNIQUE INDEX IF NOT EXISTS "IX_BillingSchedules_OrgId_ScheduleCode" ON "BillingSchedules" ("OrgId", "ScheduleCode")""",
            """CREATE INDEX IF NOT EXISTS "IX_BillingSchedules_OrgId_Status_NextBillingDate" ON "BillingSchedules" ("OrgId", "Status", "NextBillingDate")""",
            """
            CREATE TABLE IF NOT EXISTS "RecurringRunHistories" (
                "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                "OrgId" TEXT NOT NULL,
                "BillingScheduleId" INTEGER NOT NULL,
                "ScheduleCode" TEXT NOT NULL DEFAULT '',
                "RunCode" TEXT NOT NULL DEFAULT '',
                "TriggerType" TEXT NOT NULL DEFAULT 'MANUAL_RUN_NOW',
                "BillingPeriodLabel" TEXT NOT NULL DEFAULT '',
                "CycleNumber" INTEGER NOT NULL DEFAULT 1,
                "InvoiceId" INTEGER NULL,
                "InvoiceCode" TEXT NULL,
                "PackageOrderId" INTEGER NULL,
                "OrderCode" TEXT NULL,
                "QuotaGranted" INTEGER NOT NULL DEFAULT 0,
                "AmountBeforeVat" TEXT NOT NULL DEFAULT '0',
                "VatAmount" TEXT NOT NULL DEFAULT '0',
                "TotalAmount" TEXT NOT NULL DEFAULT '0',
                "Status" TEXT NOT NULL DEFAULT 'SUCCESS',
                "ErrorMessage" TEXT NULL,
                "ExecutedBy" TEXT NULL,
                "ExecutedAt" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            )
            """,
            """CREATE UNIQUE INDEX IF NOT EXISTS "IX_RecurringRunHistories_OrgId_RunCode" ON "RecurringRunHistories" ("OrgId", "RunCode")""",
            """CREATE INDEX IF NOT EXISTS "IX_RecurringRunHistories_OrgId_BillingScheduleId_ExecutedAt" ON "RecurringRunHistories" ("OrgId", "BillingScheduleId", "ExecutedAt")"""
        };
        foreach (var s in ddl) await db.Database.ExecuteSqlRawAsync(s, ct);
    }

    private static async Task MigratePostgresRecurringBillingAsync(AppDbContext db, CancellationToken ct)
    {
        if (!db.Database.IsNpgsql()) return;
        var sql = new[]
        {
            """CREATE TABLE IF NOT EXISTS minitvan."SubscriptionPlans" ("Id" serial PRIMARY KEY, "OrgId" uuid NOT NULL, "PlanCode" text NOT NULL DEFAULT '', "PlanName" text NOT NULL DEFAULT '', "Category" text NOT NULL DEFAULT 'TVAN', "BillingCycle" text NOT NULL DEFAULT 'MONTHLY', "CycleMonths" int NOT NULL DEFAULT 1, "UnitPrice" numeric(18,2) NOT NULL DEFAULT 0, "VatRate" numeric(9,2) NOT NULL DEFAULT 10, "IncludedInvoices" int NOT NULL DEFAULT 0, "AutoRenewDefault" boolean NOT NULL DEFAULT true, "Description" text NULL, "IsActive" boolean NOT NULL DEFAULT true, "CreatedAt" timestamp NOT NULL DEFAULT now())""",
            """CREATE UNIQUE INDEX IF NOT EXISTS "IX_SubscriptionPlans_OrgId_PlanCode" ON minitvan."SubscriptionPlans" ("OrgId", "PlanCode")""",
            """CREATE TABLE IF NOT EXISTS minitvan."BillingSchedules" ("Id" serial PRIMARY KEY, "OrgId" uuid NOT NULL, "ScheduleCode" text NOT NULL DEFAULT '', "NntId" int NOT NULL, "TaxCode" text NOT NULL DEFAULT '', "CustomerName" text NOT NULL DEFAULT '', "CustomerEmail" text NULL, "PlanId" int NULL, "PlanCode" text NOT NULL DEFAULT '', "PlanName" text NOT NULL DEFAULT '', "Category" text NOT NULL DEFAULT 'TVAN', "BillingCycle" text NOT NULL DEFAULT 'MONTHLY', "CycleMonths" int NOT NULL DEFAULT 1, "Quantity" int NOT NULL DEFAULT 1, "UnitPrice" numeric(18,2) NOT NULL DEFAULT 0, "DiscountPercent" numeric(9,2) NOT NULL DEFAULT 0, "VatRate" numeric(9,2) NOT NULL DEFAULT 10, "NetAmount" numeric(18,2) NOT NULL DEFAULT 0, "VatAmount" numeric(18,2) NOT NULL DEFAULT 0, "GrossAmount" numeric(18,2) NOT NULL DEFAULT 0, "IncludedInvoices" int NOT NULL DEFAULT 0, "AutoRenew" boolean NOT NULL DEFAULT true, "AutoIssueInvoice" boolean NOT NULL DEFAULT true, "PaymentMethod" text NOT NULL DEFAULT 'VNPAY', "Status" text NOT NULL DEFAULT 'ACTIVE', "StartDate" timestamp NOT NULL DEFAULT now(), "NextBillingDate" timestamp NOT NULL DEFAULT now(), "LastBilledAt" timestamp NULL, "EndDate" timestamp NULL, "CyclesCompleted" int NOT NULL DEFAULT 0, "MaxCycles" int NULL, "TotalBilledAmount" numeric(18,2) NOT NULL DEFAULT 0, "PausedAt" timestamp NULL, "PauseReason" text NULL, "Notes" text NULL, "CreatedBy" text NULL, "CreatedAt" timestamp NOT NULL DEFAULT now(), "UpdatedAt" timestamp NULL)""",
            """CREATE UNIQUE INDEX IF NOT EXISTS "IX_BillingSchedules_OrgId_ScheduleCode" ON minitvan."BillingSchedules" ("OrgId", "ScheduleCode")""",
            """CREATE INDEX IF NOT EXISTS "IX_BillingSchedules_OrgId_Status_NextBillingDate" ON minitvan."BillingSchedules" ("OrgId", "Status", "NextBillingDate")""",
            """CREATE TABLE IF NOT EXISTS minitvan."RecurringRunHistories" ("Id" serial PRIMARY KEY, "OrgId" uuid NOT NULL, "BillingScheduleId" int NOT NULL, "ScheduleCode" text NOT NULL DEFAULT '', "RunCode" text NOT NULL DEFAULT '', "TriggerType" text NOT NULL DEFAULT 'MANUAL_RUN_NOW', "BillingPeriodLabel" text NOT NULL DEFAULT '', "CycleNumber" int NOT NULL DEFAULT 1, "InvoiceId" int NULL, "InvoiceCode" text NULL, "PackageOrderId" int NULL, "OrderCode" text NULL, "QuotaGranted" int NOT NULL DEFAULT 0, "AmountBeforeVat" numeric(18,2) NOT NULL DEFAULT 0, "VatAmount" numeric(18,2) NOT NULL DEFAULT 0, "TotalAmount" numeric(18,2) NOT NULL DEFAULT 0, "Status" text NOT NULL DEFAULT 'SUCCESS', "ErrorMessage" text NULL, "ExecutedBy" text NULL, "ExecutedAt" timestamp NOT NULL DEFAULT now())""",
            """CREATE UNIQUE INDEX IF NOT EXISTS "IX_RecurringRunHistories_OrgId_RunCode" ON minitvan."RecurringRunHistories" ("OrgId", "RunCode")""",
            """CREATE INDEX IF NOT EXISTS "IX_RecurringRunHistories_OrgId_BillingScheduleId_ExecutedAt" ON minitvan."RecurringRunHistories" ("OrgId", "BillingScheduleId", "ExecutedAt")"""
        };
        foreach (var s in sql)
        {
            try
            {
                await db.Database.ExecuteSqlRawAsync(s, ct);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[MiniTVAN] RecurringBilling Postgres DDL skipped ({ex.GetType().Name}): {ex.Message}");
            }
        }
    }
}
