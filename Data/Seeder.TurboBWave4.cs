using Microsoft.EntityFrameworkCore;
using MiniTVAN.Models;

namespace MiniTVAN.Data;

public static partial class Seeder
{
    private static async Task SeedTurboBWave4Async(AppDbContext db)
    {
        await MigrateSqliteTurboBWave4Async(db);
        await MigratePostgresTurboBWave4Async(db);

        var nowStr = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        var todayStr = DateTime.Today.ToString("yyyy-MM-dd");

        if (!await db.InvoiceCustomFields.AnyAsync())
        {
            db.InvoiceCustomFields.AddRange(
                new InvoiceCustomField { InvoiceCustomFieldCode = "InvoiceCF1", NetworkID = "NET01", InvoiceCustomFieldName = "Số hợp đồng kinh tế", DBPhysicalType = "nvarchar", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new InvoiceCustomField { InvoiceCustomFieldCode = "InvoiceCF2", NetworkID = "NET01", InvoiceCustomFieldName = "Số đơn đặt hàng (PO)", DBPhysicalType = "nvarchar", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new InvoiceCustomField { InvoiceCustomFieldCode = "InvoiceCF3", NetworkID = "NET01", InvoiceCustomFieldName = "Biển số xe vận chuyển", DBPhysicalType = "nvarchar", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new InvoiceCustomField { InvoiceCustomFieldCode = "InvoiceCF9", NetworkID = "NET01", InvoiceCustomFieldName = "Loại hóa đơn (Vật tư/Dịch vụ)", DBPhysicalType = "nvarchar", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.InvoiceDtlCustomFields.AnyAsync())
        {
            db.InvoiceDtlCustomFields.AddRange(
                new InvoiceDtlCustomField { InvoiceDtlCustomFieldCode = "InvoiceDCF1", NetworkID = "NET01", InvoiceDtlCustomFieldName = "Số lô / Số khung", DBPhysicalType = "nvarchar", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new InvoiceDtlCustomField { InvoiceDtlCustomFieldCode = "InvoiceDCF2", NetworkID = "NET01", InvoiceDtlCustomFieldName = "Hạn sử dụng / Số máy", DBPhysicalType = "nvarchar", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new InvoiceDtlCustomField { InvoiceDtlCustomFieldCode = "InvoiceDCF3", NetworkID = "NET01", InvoiceDtlCustomFieldName = "Ghi chú quy cách", DBPhysicalType = "nvarchar", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.InvoiceTempGroups.AnyAsync())
        {
            db.InvoiceTempGroups.AddRange(
                new InvoiceTempGroup
                {
                    InvoiceTGroupCode = "INVOICETEMGROUP_1VAT_STD",
                    MST = "0101243150",
                    NetworkID = "NET01",
                    VATType = "1VAT",
                    InvoiceTGroupName = "Mẫu hóa đơn GTGT 1 thuế suất chuẩn",
                    InvoiceTGroupBody = "<div class='inv-tpl'><h3>HÓA ĐƠN GIÁ TRỊ GIA TĂNG (1VAT)</h3></div>",
                    SpecPrdType = "SPEC",
                    FlagActive = "1",
                    TTType = "C",
                    LogLUDTimeUTC = nowStr,
                    LogLUBy = "seed"
                },
                new InvoiceTempGroup
                {
                    InvoiceTGroupCode = "INVOICETEMGROUP_NVAT_PRO",
                    MST = "0101243150",
                    NetworkID = "NET01",
                    VATType = "nVAT",
                    InvoiceTGroupName = "Mẫu hóa đơn GTGT nhiều thuế suất (nVAT)",
                    InvoiceTGroupBody = "<div class='inv-tpl'><h3>HÓA ĐƠN GIÁ TRỊ GIA TĂNG (nVAT)</h3></div>",
                    SpecPrdType = "PRODUCT_ID",
                    FlagActive = "1",
                    TTType = "C",
                    LogLUDTimeUTC = nowStr,
                    LogLUBy = "seed"
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.InvoiceTempGroupFields.AnyAsync())
        {
            db.InvoiceTempGroupFields.AddRange(
                new InvoiceTempGroupField { InvoiceTGroupCode = "INVOICETEMGROUP_1VAT_STD", DBFieldName = "InvoiceCF1", NetworkID = "NET01", TCFType = "Master", DBPhysicalType = "nvarchar", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new InvoiceTempGroupField { InvoiceTGroupCode = "INVOICETEMGROUP_1VAT_STD", DBFieldName = "InvoiceDCF1", NetworkID = "NET01", TCFType = "Detail", DBPhysicalType = "nvarchar", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.HistRegisterServices.AnyAsync())
        {
            db.HistRegisterServices.AddRange(
                new HistRegisterService
                {
                    HistID = "HRS-2026-0001",
                    MST = "0101243150",
                    NGui = todayStr,
                    HTDK = "1",
                    LHDon = "01GTKT",
                    HThuc = "1",
                    CMa = "1",
                    CMTMTTien = "0",
                    KCMa = "0",
                    PTGHDon = "1",
                    MTDiep = "V010124315020260001",
                    MLTDiep = "100",
                    KQua = "CQT đã tiếp nhận và chấp nhận tờ khai 01/ĐKTĐ-HĐĐT",
                    TThai = "ACCEPTED",
                    TCTRefNo = "TCT-100-20260001",
                    SerialNumberCA = "54010102030405060708090A0B0C",
                    SignMode = "CLIENT_TOKEN",
                    TCTTiepNhan = nowStr,
                    TCTChapNhan = nowStr,
                    TCTMessage = "102 - Tiếp nhận thành công",
                    LogLUDTimeUTC = nowStr,
                    LogLUBy = "seed"
                },
                new HistRegisterService
                {
                    HistID = "HRS-2026-0002",
                    MST = "0312345678",
                    NGui = todayStr,
                    HTDK = "2",
                    LHDon = "01GTKT",
                    HThuc = "1",
                    CMa = "1",
                    CMTMTTien = "1",
                    KCMa = "0",
                    PTGHDon = "2",
                    MTDiep = "V031234567820260002",
                    MLTDiep = "100",
                    KQua = "Chờ ký gửi cơ quan thuế",
                    TThai = "DRAFT",
                    SignMode = "SERVER_HSM",
                    LogLUDTimeUTC = nowStr,
                    LogLUBy = "seed"
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstGuiTongHops.AnyAsync())
        {
            db.MstGuiTongHops.Add(new MstGuiTongHop
            {
                SBTHDLieu = "BTH-2026-0001",
                LKDLieu = "N",
                KDLieu = todayStr,
                BSLThu = "0",
                NntOrgID = "ORG01",
                PBan = "2.0.0",
                MSo = "01/TH-HĐĐT",
                Ten = "Bảng tổng hợp dữ liệu hóa đơn điện tử",
                LDau = "1",
                TNNT = "Công ty CP Ô tô Đông Đô",
                MST = "0101243150",
                NLap = todayStr,
                HDDIn = "0",
                LHHoa = "9",
                SerialNumberCA = "54010102030405060708090A0B0C",
                SignMode = "CLIENT_TOKEN",
                MessageStatus = "ACCEPTED",
                MessageSentCode = "TD400-2026-0001",
                MaTDiep = "400",
                LogLUDTimeUTC = nowStr,
                LogLUBy = "seed"
            });
            await db.SaveChangesAsync();
        }

        if (!await db.InvoiceLicenseCreHists.AnyAsync())
        {
            db.InvoiceLicenseCreHists.Add(new InvoiceLicenseCreHist
            {
                MST = "0101243150",
                PackageCode = "Q-1000",
                PackageName = "Gói 1000 hóa đơn (Q-1000)",
                Qty = 1000,
                UnitPrice = 650000m,
                TotalAmount = 650000m,
                PaymentMethod = "CHUYEN_KHOAN",
                Status = "ACTIVE",
                StartDate = todayStr,
                EndDate = DateTime.Today.AddYears(1).ToString("yyyy-MM-dd"),
                LogLUDTimeUTC = nowStr,
                LogLUBy = "seed"
            });
            await db.SaveChangesAsync();
        }

        if (!await db.SupportContactTickets.AnyAsync())
        {
            db.SupportContactTickets.Add(new SupportContactTicket
            {
                TicketCode = "SUP-2026-0001",
                FullName = "Phạm Thu Hằng",
                Email = "kt@dongdo.vn",
                PhoneNo = "0988111222",
                MST = "0101243150",
                Subject = "Hỗ trợ cấu hình chữ ký số HSM",
                Message = "Đề nghị kích hoạt chữ ký số HSM cho chi nhánh Hà Nội.",
                Status = "RESOLVED",
                LogLUDTimeUTC = nowStr,
                LogLUBy = "seed"
            });
            await db.SaveChangesAsync();
        }

        // Đảm bảo có ít nhất 1 hóa đơn Nháp (Draft) để thử ký số trên Scripts_Invoice_ESign
        if (!await db.Invoices.AnyAsync(i => i.InvoiceCode == "INV2026DRAFT1"))
        {
            var primaryNnt = await db.Nnts.OrderBy(n => n.Id).FirstOrDefaultAsync();
            if (primaryNnt != null)
            {
                db.Invoices.Add(new Invoice
                {
                    NntId = primaryNnt.Id,
                    InvoiceCode = "INV2026DRAFT1",
                    InvoiceType = "01GTKT",
                    TInvoiceCode = "MAU_01GTKT_001",
                    FormNo = "1",
                    Symbol = "1C26TAA",
                    No = "00000099",
                    SourceInvoiceCode = SourceInvoiceCodes.Root,
                    InvoiceAdjType = InvoiceAdjTypes.Normal,
                    BuyerName = "Công ty TNHH Thương mại ABC",
                    BuyerMst = "0109998887",
                    BuyerAddress = "Cầu Giấy, Hà Nội",
                    CustomerNntEmail = "ketoan@abc.vn",
                    EmailSend = "ketoan@abc.vn",
                    PaymentMethodCode = "TMCK",
                    CurrencyCode = "VND",
                    CurrencyRate = 1m,
                    Amount = 25_000_000m,
                    VatRate = 10m,
                    ValGoodsVat10 = 25_000_000m,
                    ValVat10 = 2_500_000m,
                    TotalValPmt = 27_500_000m,
                    IssuedDate = DateTime.Today,
                    Status = InvoiceStatus.Draft,
                    CreateBy = "seed"
                });
                await db.SaveChangesAsync();
            }
        }

        // Đảm bảo có ít nhất 1 mẫu hóa đơn DRAFT để thử phát hành trên Scripts_TemInvoice_ESign
        if (!await db.TempInvoices.AnyAsync(t => t.TInvoiceCode == "MAU_01GTKT_DRAFT"))
        {
            var primaryNnt = await db.Nnts.OrderBy(n => n.Id).FirstOrDefaultAsync();
            db.TempInvoices.Add(new TempInvoice
            {
                NntId = primaryNnt?.Id,
                TInvoiceCode = "MAU_01GTKT_DRAFT",
                TInvoiceName = "Mẫu hóa đơn GTGT chờ phát hành",
                InvoiceType = "01GTKT",
                FormNo = "1",
                Symbol = "1C26TBB",
                InvoiceTGroupCode = "INVOICETEMGROUP_1VAT_STD",
                StartInvoiceNo = 1,
                EndInvoiceNo = 1000,
                QtyRemain = 1000,
                FlagCqtCode = "C",
                FlagActive = "1",
                Status = "DRAFT",
                Mst = primaryNnt?.Mst ?? "0101243150",
                NntName = primaryNnt?.Name ?? "Công ty CP Ô tô Đông Đô",
                CreateBy = "seed"
            });
            await db.SaveChangesAsync();
        }
    }

    private static async Task MigrateSqliteTurboBWave4Async(AppDbContext db)
    {
        if (!db.Database.IsSqlite()) return;

        var ddl = new[]
        {
            @"CREATE TABLE IF NOT EXISTS ""AccountSessionLogs"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""UserCode"" TEXT NOT NULL DEFAULT '',
                ""MST"" TEXT NULL,
                ""NetworkID"" TEXT NULL,
                ""RememberMe"" INTEGER NOT NULL DEFAULT 0,
                ""RedirectUrl"" TEXT NULL,
                ""IpAddress"" TEXT NULL,
                ""UserAgent"" TEXT NULL,
                ""Status"" TEXT NOT NULL DEFAULT 'SUCCESS',
                ""Message"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            )",
            @"CREATE INDEX IF NOT EXISTS ""IX_AccountSessionLogs_OrgId_UserCode_CreatedAt"" ON ""AccountSessionLogs"" (""OrgId"", ""UserCode"", ""CreatedAt"")",
            @"CREATE TABLE IF NOT EXISTS ""AccountPasswordResets"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""ResetCode"" TEXT NOT NULL DEFAULT '',
                ""UserCode"" TEXT NOT NULL DEFAULT '',
                ""Email"" TEXT NOT NULL DEFAULT '',
                ""MST"" TEXT NULL,
                ""RedirectUrl"" TEXT NULL,
                ""IpAddress"" TEXT NULL,
                ""MyHost"" TEXT NULL,
                ""Status"" TEXT NOT NULL DEFAULT 'PENDING',
                ""ExpiresAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                ""UsedAt"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_AccountPasswordResets_OrgId_ResetCode"" ON ""AccountPasswordResets"" (""OrgId"", ""ResetCode"")",
            @"CREATE TABLE IF NOT EXISTS ""SupportContactTickets"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""TicketCode"" TEXT NOT NULL DEFAULT '',
                ""FullName"" TEXT NOT NULL DEFAULT '',
                ""Email"" TEXT NOT NULL DEFAULT '',
                ""PhoneNo"" TEXT NULL,
                ""MST"" TEXT NULL,
                ""Subject"" TEXT NOT NULL DEFAULT '',
                ""Message"" TEXT NULL,
                ""Status"" TEXT NOT NULL DEFAULT 'OPEN',
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_SupportContactTickets_OrgId_TicketCode"" ON ""SupportContactTickets"" (""OrgId"", ""TicketCode"")",
            @"CREATE TABLE IF NOT EXISTS ""InvoiceLicenseCreHists"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""MST"" TEXT NOT NULL DEFAULT '',
                ""PackageCode"" TEXT NOT NULL DEFAULT '',
                ""PackageName"" TEXT NOT NULL DEFAULT '',
                ""Qty"" INTEGER NOT NULL DEFAULT 0,
                ""UnitPrice"" TEXT NOT NULL DEFAULT '0',
                ""TotalAmount"" TEXT NOT NULL DEFAULT '0',
                ""PaymentMethod"" TEXT NOT NULL DEFAULT 'CHUYEN_KHOAN',
                ""Status"" TEXT NOT NULL DEFAULT 'ACTIVE',
                ""StartDate"" TEXT NULL,
                ""EndDate"" TEXT NULL,
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            )",
            @"CREATE INDEX IF NOT EXISTS ""IX_InvoiceLicenseCreHists_OrgId_MST_CreatedAt"" ON ""InvoiceLicenseCreHists"" (""OrgId"", ""MST"", ""CreatedAt"")",
            @"CREATE TABLE IF NOT EXISTS ""InvoiceTempGroups"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""InvoiceTGroupCode"" TEXT NOT NULL DEFAULT '',
                ""MST"" TEXT NULL,
                ""NetworkID"" TEXT NULL,
                ""VATType"" TEXT NOT NULL DEFAULT '1VAT',
                ""InvoiceTGroupName"" TEXT NOT NULL DEFAULT '',
                ""InvoiceTGroupBody"" TEXT NULL,
                ""FilePathThumbnail"" TEXT NULL,
                ""SpecPrdType"" TEXT NOT NULL DEFAULT 'SPEC',
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""TTType"" TEXT NOT NULL DEFAULT 'C',
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InvoiceTempGroups_OrgId_InvoiceTGroupCode"" ON ""InvoiceTempGroups"" (""OrgId"", ""InvoiceTGroupCode"")",
            @"CREATE TABLE IF NOT EXISTS ""InvoiceTempGroupFields"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""InvoiceTGroupCode"" TEXT NOT NULL DEFAULT '',
                ""DBFieldName"" TEXT NOT NULL DEFAULT '',
                ""NetworkID"" TEXT NULL,
                ""TCFType"" TEXT NOT NULL DEFAULT 'Master',
                ""DBPhysicalType"" TEXT NULL,
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InvoiceTempGroupFields_OrgId_InvoiceTGroupCode_DBFieldName"" ON ""InvoiceTempGroupFields"" (""OrgId"", ""InvoiceTGroupCode"", ""DBFieldName"")",
            @"CREATE TABLE IF NOT EXISTS ""InvoiceCustomFields"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""InvoiceCustomFieldCode"" TEXT NOT NULL DEFAULT '',
                ""NetworkID"" TEXT NULL,
                ""InvoiceCustomFieldName"" TEXT NOT NULL DEFAULT '',
                ""DBPhysicalType"" TEXT NULL,
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InvoiceCustomFields_OrgId_InvoiceCustomFieldCode"" ON ""InvoiceCustomFields"" (""OrgId"", ""InvoiceCustomFieldCode"")",
            @"CREATE TABLE IF NOT EXISTS ""InvoiceDtlCustomFields"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""InvoiceDtlCustomFieldCode"" TEXT NOT NULL DEFAULT '',
                ""NetworkID"" TEXT NULL,
                ""InvoiceDtlCustomFieldName"" TEXT NOT NULL DEFAULT '',
                ""DBPhysicalType"" TEXT NULL,
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InvoiceDtlCustomFields_OrgId_InvoiceDtlCustomFieldCode"" ON ""InvoiceDtlCustomFields"" (""OrgId"", ""InvoiceDtlCustomFieldCode"")",
            @"CREATE TABLE IF NOT EXISTS ""HistRegisterServices"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""HistID"" TEXT NOT NULL DEFAULT '',
                ""MST"" TEXT NOT NULL DEFAULT '',
                ""NGui"" TEXT NOT NULL DEFAULT '',
                ""HTDK"" TEXT NOT NULL DEFAULT '1',
                ""LHDon"" TEXT NOT NULL DEFAULT '01GTKT',
                ""HThuc"" TEXT NOT NULL DEFAULT '1',
                ""CMa"" TEXT NOT NULL DEFAULT '1',
                ""CMTMTTien"" TEXT NOT NULL DEFAULT '0',
                ""KCMa"" TEXT NOT NULL DEFAULT '0',
                ""PTGHDon"" TEXT NOT NULL DEFAULT '1',
                ""MTDiep"" TEXT NULL,
                ""MLTDiep"" TEXT NOT NULL DEFAULT '100',
                ""MCCQT"" TEXT NULL,
                ""KQua"" TEXT NULL,
                ""MLoi"" TEXT NULL,
                ""HDXLy"" TEXT NULL,
                ""GChu"" TEXT NULL,
                ""MTa"" TEXT NULL,
                ""TThai"" TEXT NOT NULL DEFAULT 'SENT',
                ""TCTRefNo"" TEXT NULL,
                ""XmlBase64"" TEXT NULL,
                ""SerialNumberCA"" TEXT NULL,
                ""SignMode"" TEXT NOT NULL DEFAULT 'CLIENT_TOKEN',
                ""TCTTiepNhan"" TEXT NULL,
                ""TCTChapNhan"" TEXT NULL,
                ""TCTMessage"" TEXT NULL,
                ""UpdDTime"" TEXT NULL,
                ""UpdBy"" TEXT NULL,
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_HistRegisterServices_OrgId_HistID"" ON ""HistRegisterServices"" (""OrgId"", ""HistID"")",
            @"CREATE TABLE IF NOT EXISTS ""MstGuiTongHops"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""SBTHDLieu"" TEXT NOT NULL DEFAULT '',
                ""LKDLieu"" TEXT NOT NULL DEFAULT 'N',
                ""KDLieu"" TEXT NOT NULL DEFAULT '',
                ""BSLThu"" TEXT NOT NULL DEFAULT '0',
                ""NntOrgID"" TEXT NULL,
                ""PBan"" TEXT NOT NULL DEFAULT '2.0.0',
                ""MSo"" TEXT NOT NULL DEFAULT '01/TH-HĐĐT',
                ""Ten"" TEXT NOT NULL DEFAULT 'Bảng tổng hợp dữ liệu hóa đơn điện tử',
                ""LDau"" TEXT NOT NULL DEFAULT '1',
                ""TNNT"" TEXT NULL,
                ""MST"" TEXT NOT NULL DEFAULT '',
                ""NLap"" TEXT NOT NULL DEFAULT '',
                ""HDDIn"" TEXT NOT NULL DEFAULT '0',
                ""LHHoa"" TEXT NOT NULL DEFAULT '9',
                ""XMLFileSpec"" TEXT NULL,
                ""SerialNumberCA"" TEXT NULL,
                ""SignMode"" TEXT NOT NULL DEFAULT 'CLIENT_TOKEN',
                ""MessageStatus"" TEXT NOT NULL DEFAULT 'SENT',
                ""MessageSentCode"" TEXT NULL,
                ""MaTDiep"" TEXT NOT NULL DEFAULT '400',
                ""LogLUDTimeUTC"" TEXT NULL,
                ""LogLUBy"" TEXT NULL,
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MstGuiTongHops_OrgId_SBTHDLieu"" ON ""MstGuiTongHops"" (""OrgId"", ""SBTHDLieu"")"
        };

        foreach (var s in ddl)
        {
            await db.Database.ExecuteSqlRawAsync(s);
        }

        await EnsureSqliteColumnsAsync(db, "InvoiceLicenseCreHists", new (string col, string def)[]
        {
            ("StartDate", "TEXT NULL"),
            ("EndDate", "TEXT NULL")
        });
        await EnsureSqliteColumnsAsync(db, "InvoiceTempGroups", new (string col, string def)[]
        {
            ("NetworkID", "TEXT NULL")
        });
    }

    private static async Task MigratePostgresTurboBWave4Async(AppDbContext db)
    {
        if (!db.Database.IsNpgsql()) return;

        var sql = new[]
        {
            "CREATE TABLE IF NOT EXISTS minitvan.\"AccountSessionLogs\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"UserCode\" text NOT NULL DEFAULT '', \"MST\" text NULL, \"NetworkID\" text NULL, \"RememberMe\" boolean NOT NULL DEFAULT false, \"RedirectUrl\" text NULL, \"IpAddress\" text NULL, \"UserAgent\" text NULL, \"Status\" text NOT NULL DEFAULT 'SUCCESS', \"Message\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now())",
            "CREATE INDEX IF NOT EXISTS \"IX_AccountSessionLogs_OrgId_UserCode_CreatedAt\" ON minitvan.\"AccountSessionLogs\" (\"OrgId\", \"UserCode\", \"CreatedAt\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"AccountPasswordResets\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ResetCode\" text NOT NULL DEFAULT '', \"UserCode\" text NOT NULL DEFAULT '', \"Email\" text NOT NULL DEFAULT '', \"MST\" text NULL, \"RedirectUrl\" text NULL, \"IpAddress\" text NULL, \"MyHost\" text NULL, \"Status\" text NOT NULL DEFAULT 'PENDING', \"ExpiresAt\" timestamp NOT NULL DEFAULT now(), \"UsedAt\" timestamp NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now(), \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_AccountPasswordResets_OrgId_ResetCode\" ON minitvan.\"AccountPasswordResets\" (\"OrgId\", \"ResetCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"SupportContactTickets\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"TicketCode\" text NOT NULL DEFAULT '', \"FullName\" text NOT NULL DEFAULT '', \"Email\" text NOT NULL DEFAULT '', \"PhoneNo\" text NULL, \"MST\" text NULL, \"Subject\" text NOT NULL DEFAULT '', \"Message\" text NULL, \"Status\" text NOT NULL DEFAULT 'OPEN', \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now())",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SupportContactTickets_OrgId_TicketCode\" ON minitvan.\"SupportContactTickets\" (\"OrgId\", \"TicketCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"InvoiceLicenseCreHists\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"MST\" text NOT NULL DEFAULT '', \"PackageCode\" text NOT NULL DEFAULT '', \"PackageName\" text NOT NULL DEFAULT '', \"Qty\" int NOT NULL DEFAULT 0, \"UnitPrice\" numeric(18,2) NOT NULL DEFAULT 0, \"TotalAmount\" numeric(18,2) NOT NULL DEFAULT 0, \"PaymentMethod\" text NOT NULL DEFAULT 'CHUYEN_KHOAN', \"Status\" text NOT NULL DEFAULT 'ACTIVE', \"StartDate\" text NULL, \"EndDate\" text NULL, \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now())",
            "ALTER TABLE minitvan.\"InvoiceLicenseCreHists\" ADD COLUMN IF NOT EXISTS \"StartDate\" text NULL",
            "ALTER TABLE minitvan.\"InvoiceLicenseCreHists\" ADD COLUMN IF NOT EXISTS \"EndDate\" text NULL",
            "CREATE INDEX IF NOT EXISTS \"IX_InvoiceLicenseCreHists_OrgId_MST_CreatedAt\" ON minitvan.\"InvoiceLicenseCreHists\" (\"OrgId\", \"MST\", \"CreatedAt\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"InvoiceTempGroups\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"InvoiceTGroupCode\" text NOT NULL DEFAULT '', \"MST\" text NULL, \"NetworkID\" text NULL, \"VATType\" text NOT NULL DEFAULT '1VAT', \"InvoiceTGroupName\" text NOT NULL DEFAULT '', \"InvoiceTGroupBody\" text NULL, \"FilePathThumbnail\" text NULL, \"SpecPrdType\" text NOT NULL DEFAULT 'SPEC', \"FlagActive\" text NOT NULL DEFAULT '1', \"TTType\" text NOT NULL DEFAULT 'C', \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now())",
            "ALTER TABLE minitvan.\"InvoiceTempGroups\" ADD COLUMN IF NOT EXISTS \"NetworkID\" text NULL",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_InvoiceTempGroups_OrgId_InvoiceTGroupCode\" ON minitvan.\"InvoiceTempGroups\" (\"OrgId\", \"InvoiceTGroupCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"InvoiceTempGroupFields\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"InvoiceTGroupCode\" text NOT NULL DEFAULT '', \"DBFieldName\" text NOT NULL DEFAULT '', \"NetworkID\" text NULL, \"TCFType\" text NOT NULL DEFAULT 'Master', \"DBPhysicalType\" text NULL, \"FlagActive\" text NOT NULL DEFAULT '1', \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_InvoiceTempGroupFields_OrgId_InvoiceTGroupCode_DBFieldName\" ON minitvan.\"InvoiceTempGroupFields\" (\"OrgId\", \"InvoiceTGroupCode\", \"DBFieldName\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"InvoiceCustomFields\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"InvoiceCustomFieldCode\" text NOT NULL DEFAULT '', \"NetworkID\" text NULL, \"InvoiceCustomFieldName\" text NOT NULL DEFAULT '', \"DBPhysicalType\" text NULL, \"FlagActive\" text NOT NULL DEFAULT '1', \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_InvoiceCustomFields_OrgId_InvoiceCustomFieldCode\" ON minitvan.\"InvoiceCustomFields\" (\"OrgId\", \"InvoiceCustomFieldCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"InvoiceDtlCustomFields\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"InvoiceDtlCustomFieldCode\" text NOT NULL DEFAULT '', \"NetworkID\" text NULL, \"InvoiceDtlCustomFieldName\" text NOT NULL DEFAULT '', \"DBPhysicalType\" text NULL, \"FlagActive\" text NOT NULL DEFAULT '1', \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_InvoiceDtlCustomFields_OrgId_InvoiceDtlCustomFieldCode\" ON minitvan.\"InvoiceDtlCustomFields\" (\"OrgId\", \"InvoiceDtlCustomFieldCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"HistRegisterServices\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"HistID\" text NOT NULL DEFAULT '', \"MST\" text NOT NULL DEFAULT '', \"NGui\" text NOT NULL DEFAULT '', \"HTDK\" text NOT NULL DEFAULT '1', \"LHDon\" text NOT NULL DEFAULT '01GTKT', \"HThuc\" text NOT NULL DEFAULT '1', \"CMa\" text NOT NULL DEFAULT '1', \"CMTMTTien\" text NOT NULL DEFAULT '0', \"KCMa\" text NOT NULL DEFAULT '0', \"PTGHDon\" text NOT NULL DEFAULT '1', \"MTDiep\" text NULL, \"MLTDiep\" text NOT NULL DEFAULT '100', \"MCCQT\" text NULL, \"KQua\" text NULL, \"MLoi\" text NULL, \"HDXLy\" text NULL, \"GChu\" text NULL, \"MTa\" text NULL, \"TThai\" text NOT NULL DEFAULT 'SENT', \"TCTRefNo\" text NULL, \"XmlBase64\" text NULL, \"SerialNumberCA\" text NULL, \"SignMode\" text NOT NULL DEFAULT 'CLIENT_TOKEN', \"TCTTiepNhan\" text NULL, \"TCTChapNhan\" text NULL, \"TCTMessage\" text NULL, \"UpdDTime\" text NULL, \"UpdBy\" text NULL, \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now())",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_HistRegisterServices_OrgId_HistID\" ON minitvan.\"HistRegisterServices\" (\"OrgId\", \"HistID\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"MstGuiTongHops\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"SBTHDLieu\" text NOT NULL DEFAULT '', \"LKDLieu\" text NOT NULL DEFAULT 'N', \"KDLieu\" text NOT NULL DEFAULT '', \"BSLThu\" text NOT NULL DEFAULT '0', \"NntOrgID\" text NULL, \"PBan\" text NOT NULL DEFAULT '2.0.0', \"MSo\" text NOT NULL DEFAULT '01/TH-HĐĐT', \"Ten\" text NOT NULL DEFAULT 'Bảng tổng hợp dữ liệu hóa đơn điện tử', \"LDau\" text NOT NULL DEFAULT '1', \"TNNT\" text NULL, \"MST\" text NOT NULL DEFAULT '', \"NLap\" text NOT NULL DEFAULT '', \"HDDIn\" text NOT NULL DEFAULT '0', \"LHHoa\" text NOT NULL DEFAULT '9', \"XMLFileSpec\" text NULL, \"SerialNumberCA\" text NULL, \"SignMode\" text NOT NULL DEFAULT 'CLIENT_TOKEN', \"MessageStatus\" text NOT NULL DEFAULT 'SENT', \"MessageSentCode\" text NULL, \"MaTDiep\" text NOT NULL DEFAULT '400', \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now())",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstGuiTongHops_OrgId_SBTHDLieu\" ON minitvan.\"MstGuiTongHops\" (\"OrgId\", \"SBTHDLieu\")"
        };

        foreach (var s in sql)
        {
            try { await db.Database.ExecuteSqlRawAsync(s); } catch { }
        }
    }
}
