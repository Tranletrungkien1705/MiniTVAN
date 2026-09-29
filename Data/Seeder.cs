using Microsoft.EntityFrameworkCore;
using MiniTVAN.Models;
namespace MiniTVAN.Data;

public static class Seeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        await db.Database.EnsureCreatedAsync();
        // 🔴 BẪY #28: EnsureCreated là NO-OP khi .db đã tồn tại ⇒ bảng/cột thêm
        // sau đó KHÔNG được tạo, build xanh mà chạy lên chết "no such table".
        await MigrateSqliteAuto.RunAsync(db);
        await MigrateSqliteAsync(db);          // BẮT BUỘC: EnsureCreated là NO-OP khi file .db đã có sẵn
        await MigratePostgresAsync(db);
        if (!await db.Orgs.AnyAsync(o => o.Id == TenantContext.DefaultOrgId))
        { db.Orgs.Add(new Org { Id = TenantContext.DefaultOrgId, Name = "Demo TVAN", ApiKey = TenantContext.DefaultApiKey }); await db.SaveChangesAsync(); }

        if (!await db.Nnts.AnyAsync())
        {
            var seller = new Nnt { Mst = "0101243150", Name = "Công ty CP Ô tô Đông Đô", Address = "Hà Nội", Email = "kt@dongdo.vn", RegStatus = RegStatus.Registered, RegisteredAt = DateTime.UtcNow.AddDays(-10) };
            var seller2 = new Nnt { Mst = "0312345678", Name = "Công ty TNHH Miền Nam", Address = "TP.HCM", RegStatus = RegStatus.None };
            db.Nnts.AddRange(seller, seller2); await db.SaveChangesAsync();

            var inv1 = new Invoice { NntId = seller.Id, Symbol = "1C26TAA", No = "00000001", BuyerName = "Nguyễn Văn A", BuyerMst = "8012345678", BuyerAddress = "Hà Nội", Amount = 500_000_000, VatRate = 10, IssuedDate = DateTime.Today.AddDays(-5), Status = InvoiceStatus.Accepted, TctCode = "0026082512345678", SentAt = DateTime.UtcNow.AddDays(-5), FormNo = "1", SourceInvoiceCode = SourceInvoiceCodes.Root, CustomerNntCode = "KH001" };
            var inv2 = new Invoice { NntId = seller.Id, Symbol = "1C26TAA", No = "00000002", BuyerName = "Trần Thị B", BuyerAddress = "Hải Phòng", Amount = 30_000_000, VatRate = 10, IssuedDate = DateTime.Today.AddDays(-1), Status = InvoiceStatus.Draft, FormNo = "1", SourceInvoiceCode = SourceInvoiceCodes.Root, CustomerNntCode = "KH002" };
            // HĐ điều chỉnh (TThai='2') và HĐ đã huỷ (TThai='1') để bảng tổng hợp có đủ nhánh CASE của
            // nguồn (Invoice.cs:20287-20297); RefNo trỏ mã tra cứu của HĐ gốc để cột iiRef_* có dữ liệu.
            var inv3 = new Invoice { NntId = seller.Id, Symbol = "1C26TAA", No = "00000003", BuyerName = "Nguyễn Văn A", BuyerMst = "8012345678", BuyerAddress = "Hà Nội", Amount = 20_000_000, VatRate = 10, IssuedDate = DateTime.Today.AddDays(-3), Status = InvoiceStatus.Accepted, TctCode = "0026082512345679", SentAt = DateTime.UtcNow.AddDays(-3), FormNo = "1", SourceInvoiceCode = SourceInvoiceCodes.Adj, RefNo = "0026082512345678", CustomerNntCode = "KH001", CustomerNntBuyerName = "Nguyễn Văn A (điều chỉnh)" };
            var inv4 = new Invoice { NntId = seller.Id, Symbol = "1C26TAA", No = "00000004", BuyerName = "Lê Văn E", BuyerAddress = "Đà Nẵng", Amount = 12_000_000, VatRate = 10, IssuedDate = DateTime.Today.AddDays(-2), Status = InvoiceStatus.Cancelled, TctCode = "0026082512345680", SentAt = DateTime.UtcNow.AddDays(-2), FormNo = "1", SourceInvoiceCode = SourceInvoiceCodes.Root, CustomerNntCode = "KH001" };
            db.Invoices.AddRange(inv1, inv2, inv3, inv4); await db.SaveChangesAsync();
            db.Messages.AddRange(
                new TranMessage { InvoiceId = inv1.Id, NntId = seller.Id, Type = MsgType.SendInvoice, Dir = MsgDir.Out, Code = "300", Text = "Gửi HĐ 1C26TAA-00000001", CreatedAt = DateTime.UtcNow.AddDays(-5) },
                new TranMessage { InvoiceId = inv1.Id, NntId = seller.Id, Type = MsgType.SendInvoice, Dir = MsgDir.In, Code = "202", Text = "TCT cấp mã: 0026082512345678", CreatedAt = DateTime.UtcNow.AddDays(-5) });
            await db.SaveChangesAsync();
        }

        await SeedInvoiceDtlAsync(db);
        await SeedCustomerNntAsync(db);
        await SeedTempInvoiceAsync(db);
        await SeedGthInfoAsync(db);
    }

    // ---- Seed MẪU hoá đơn (port 1:1 InvoiceInvoiceController.cs — Invoice_TempInvoice) ----
    // Hai mẫu để test được CẢ HAI nhánh sinh số của nguồn (Invoice.cs:16579-16645):
    //   TT78 → số = LastInvoiceNo + 1, 7 chữ số, reset khi năm trong FormNo lệch năm hiện tại
    //   TT68 → số = StartInvoiceNo + QtyUsed, 8 chữ số
    // Mẫu thứ ba cố tình để dãy số CẠN để test guard biên (Start + QtyUsed - 1 > EndInvoiceNo).
    private static async Task SeedTempInvoiceAsync(AppDbContext db)
    {
        if (await db.TempInvoices.AnyAsync()) return;
        var nnt = await db.Nnts.OrderBy(n => n.Id).FirstOrDefaultAsync();
        if (nnt == null) return;
        var yy = DateTime.Today.ToString("yy");
        db.TempInvoices.AddRange(
            new InvoiceTempInvoice
            {
                TInvoiceCode = "TI-TT78", Mst = nnt.Mst, InvoiceType = "01GTKT", TInvoiceName = "Mẫu GTGT TT78",
                FormNo = "C" + yy + "TAA", Sign = "1C" + yy + "TAA", TtType = TtTypes.Tt78,
                InvoiceTGroupCode = "MAUNVAT", EffDateStart = DateTime.Today.AddYears(-1),
                StartInvoiceNo = 1, EndInvoiceNo = 1_000_000, LastInvoiceNo = "0000004", QtyUsed = 4, QtyRemain = 999_996,
                TInvoiceStatus = TInvoiceStatuses.Issued, FlagCqtCode = "C", FlagGuiDd = "1", LogLuBy = "seed"
            },
            new InvoiceTempInvoice
            {
                TInvoiceCode = "TI-TT68", Mst = nnt.Mst, InvoiceType = "01GTKT", TInvoiceName = "Mẫu GTGT TT68 (cũ)",
                FormNo = "C" + yy + "TBB", Sign = "1C" + yy + "TBB", TtType = TtTypes.Tt68,
                InvoiceTGroupCode = "MAU1VAT", EffDateStart = DateTime.Today.AddYears(-2),
                StartInvoiceNo = 500, EndInvoiceNo = 1_500, QtyUsed = 0, QtyRemain = 1_001,
                TInvoiceStatus = TInvoiceStatuses.Issued, FlagCqtCode = "K", LogLuBy = "seed"
            },
            // Dãy số đã dùng hết: Start 10 + QtyUsed 5 - 1 = 14 > EndInvoiceNo 13 ⇒ guard biên phải nổ.
            new InvoiceTempInvoice
            {
                TInvoiceCode = "TI-HET", Mst = nnt.Mst, InvoiceType = "01GTKT", TInvoiceName = "Mẫu đã cạn dãy số",
                FormNo = "C" + yy + "TCC", Sign = "1C" + yy + "TCC", TtType = TtTypes.Tt68,
                InvoiceTGroupCode = "MAU1VAT", EffDateStart = DateTime.Today.AddYears(-1),
                StartInvoiceNo = 10, EndInvoiceNo = 13, QtyUsed = 4, QtyRemain = 0,
                TInvoiceStatus = TInvoiceStatuses.Issued, FlagCqtCode = "C", LogLuBy = "seed"
            },
            // Mẫu CHƯA phát hành (PENDING) + đã tắt — để test guard FlagActive/CheckDB của nguồn.
            new InvoiceTempInvoice
            {
                TInvoiceCode = "TI-TAT", Mst = nnt.Mst, InvoiceType = "01GTKT", TInvoiceName = "Mẫu đã ngừng dùng",
                FormNo = "C" + yy + "TDD", Sign = "1C" + yy + "TDD", TtType = TtTypes.Tt78,
                EffDateStart = DateTime.Today.AddYears(-1), StartInvoiceNo = 1, EndInvoiceNo = 100,
                QtyUsed = 0, QtyRemain = 100, TInvoiceStatus = TInvoiceStatuses.Pending,
                FlagActive = "0", LogLuBy = "seed"
            });
        await db.SaveChangesAsync();

        // Bốn HĐ seed sẵn đều ĐÃ có số ⇒ gán mẫu TT78 và trạng thái ISSUED cho khớp thực tế; thêm
        // 2 HĐ PENDING chưa cấp số (No = "" thay cho NULL của nguồn) để màn cấp số có việc làm.
        var ti = await db.TempInvoices.FirstAsync(t => t.TInvoiceCode == "TI-TT78");
        foreach (var i in await db.Invoices.ToListAsync())
        {
            i.TInvoiceCode = ti.TInvoiceCode;
            i.SrcStatus = i.Status switch
            {
                InvoiceStatus.Accepted => SrcInvoiceStatuses.Issued,
                InvoiceStatus.Cancelled => SrcInvoiceStatuses.Canceled,
                _ => SrcInvoiceStatuses.Pending
            };
            if (i.SrcStatus == SrcInvoiceStatuses.Issued) { i.IssuedDTimeUtc = i.SentAt; i.IssuedBy = "seed"; }
        }
        var chuaCapSo = new[]
        {
            new Invoice { NntId = nnt.Id, Symbol = ti.Sign, No = "", FormNo = ti.FormNo, TInvoiceCode = ti.TInvoiceCode,
                          BuyerName = "Công ty TNHH Thương mại An Phát", BuyerMst = "0102345678", BuyerAddress = "Số 12 Lê Duẩn, Hà Nội",
                          Amount = 80_000_000, VatRate = 10, IssuedDate = DateTime.Today, Status = InvoiceStatus.Draft,
                          SrcStatus = SrcInvoiceStatuses.Pending, CustomerNntCode = "KH001" },
            new Invoice { NntId = nnt.Id, Symbol = ti.Sign, No = "", FormNo = ti.FormNo, TInvoiceCode = ti.TInvoiceCode,
                          BuyerName = "Nguyễn Thị D", BuyerAddress = "45 Nguyễn Trãi, Hà Nội",
                          Amount = 15_000_000, VatRate = 8, IssuedDate = DateTime.Today, Status = InvoiceStatus.Draft,
                          SrcStatus = SrcInvoiceStatuses.Pending, CustomerNntCode = "KH002" }
        };
        db.Invoices.AddRange(chuaCapSo);
        await db.SaveChangesAsync();
        // Mỗi HĐ mới 1 dòng chi tiết Idx=1 cho khớp tổng tiền (nếu không thì bảng tổng hợp lệch).
        foreach (var x in chuaCapSo)
            db.InvoiceDtls.Add(new InvoiceDtl
            {
                InvoiceId = x.Id, Idx = 1, Stt = 1, InvoiceDtlType = InvoiceDtlTypes.Goods,
                SpecCode = "SP-CHUA-CAP-SO", SpecName = "Hàng hoá HĐ chưa cấp số", UnitCode = "CAI", UnitName = "Cái",
                VatRateCode = "VAT" + x.VatRate.ToString("0"), VatRate = x.VatRate, VatDesc = x.VatRate.ToString("0.##") + "%",
                Qty = 1, UnitPrice = x.Amount, ValInvoice = x.Amount, ValTax = x.VatAmount,
                InvoiceDtlStatus = SrcInvoiceStatuses.Pending, LogLuBy = "seed"
            });
        await db.SaveChangesAsync();
    }

    // ---- Seed log truyền nhận (port 1:1 ShowModalLogTruyenNhan.cshtml — Mst_GuiTongHopInfo) ----
    private static async Task SeedGthInfoAsync(AppDbContext db)
    {
        if (await db.GthInfos.AnyAsync()) return;
        var thang = DateTime.Today.AddMonths(-1);
        db.GthInfos.AddRange(
            new GuiTongHopInfo
            {
                LkDLieu = "T", KDLieu = thang.ToString("MM/yyyy"), BsLThu = "0", OrgIdSrc = "1",
                MessageSentCode = "SENT-" + thang.ToString("yyyyMM") + "-0001",
                XmlFilePath = "upload/" + thang.ToString("yyyy-MM-dd") + "/td400.sent.xml",
                MessageTctnCode = "TCTN-" + thang.ToString("yyyyMM") + "-0001",
                XmlTctnPath = "upload/" + thang.ToString("yyyy-MM-dd") + "/td400.tctn.xml",
                MessageTctCode = "TCT-" + thang.ToString("yyyyMM") + "-0001",
                MessageReplyCode = "REPLY-" + thang.ToString("yyyyMM") + "-0001",
                ReplyXmlPath = "upload/" + thang.ToString("yyyy-MM-dd") + "/td400.reply.xml",
                MessageStatus = "ACCEPTED", Remark = "TCT chấp nhận bảng tổng hợp", LogLuBy = "seed"
            },
            new GuiTongHopInfo
            {
                LkDLieu = "T", KDLieu = DateTime.Today.ToString("MM/yyyy"), BsLThu = "0", OrgIdSrc = "1",
                MessageSentCode = "SENT-" + DateTime.Today.ToString("yyyyMM") + "-0001",
                XmlFilePath = "upload/" + DateTime.Today.ToString("yyyy-MM-dd") + "/td400.sent.xml",
                MessageStatus = "SENT", Remark = "Đã gửi, chờ TCT phản hồi", LogLuBy = "seed"
            });
        await db.SaveChangesAsync();
    }

    // ---- Seed chi tiết hàng hoá (port 1:1 MauDong_NVAT_Tbody.cshtml — Invoice_InvoiceDtl) ----
    // Số dòng đúng luật nguồn: Idx đánh lại từ 1, Stt bỏ qua NOTES/PHI (MauDong_NVAT_Tbody.cshtml:97-101),
    // ValInvoice = Qty × UnitPrice (invoice.js:2798-2802), ValTax = ValInvoice × VatRate/100 (invoice.js:2820-2825).
    private static async Task SeedInvoiceDtlAsync(AppDbContext db)
    {
        if (await db.InvoiceDtls.AnyAsync()) return;
        var inv = await db.Invoices.OrderBy(i => i.Id).FirstOrDefaultAsync();
        if (inv == null) return;
        var rows = new List<InvoiceDtl>
        {
            new() { InvoiceId = inv.Id, Idx = 1, Stt = 1, InvoiceDtlType = InvoiceDtlTypes.Vehicle,
                    SpecCode = "HRV-G", SpecName = "Xe Honda HR-V G", UnitCode = "CHIEC", UnitName = "Chiếc",
                    VatRateCode = "VAT10", VatRate = 10, VatDesc = "10%", Qty = 1, UnitPrice = 450_000_000,
                    ValInvoice = 450_000_000, ValTax = 45_000_000, InvoiceDtlStatus = "PENDING", LogLuBy = "seed" },
            new() { InvoiceId = inv.Id, Idx = 2, Stt = 2, InvoiceDtlType = InvoiceDtlTypes.Goods,
                    SpecCode = "PK-THAM", SpecName = "Thảm lót sàn + phụ kiện", UnitCode = "BO", UnitName = "Bộ",
                    VatRateCode = "VAT10", VatRate = 10, VatDesc = "10%", Qty = 2, UnitPrice = 25_000_000,
                    ValInvoice = 50_000_000, ValTax = 5_000_000, InvoiceDtlStatus = "PENDING", LogLuBy = "seed" },
            // NOTES: dòng ghi chú — Stt = 0 vì nguồn không tăng số thứ tự cho loại này.
            // ValInvoice/ValTax = 0 nên tổng 2 dòng trên vẫn khớp Amount 500.000.000 / VatRate 10 của hoá đơn seed.
            new() { InvoiceId = inv.Id, Idx = 3, Stt = 0, InvoiceDtlType = InvoiceDtlTypes.Notes,
                    SpecName = "Xe giao kèm 1 năm bảo hiểm vật chất", InvoiceDtlStatus = "PENDING", LogLuBy = "seed" }
        };
        db.InvoiceDtls.AddRange(rows);

        // Các hoá đơn còn lại: mỗi HĐ 1 dòng Idx=1, vì bảng tổng hợp chỉ lấy dòng Idx='1'
        // (Invoice.cs:20311-20313) — không có dòng này thì cột iidtl_* rỗng.
        var khac = await db.Invoices.Where(i => i.Id != inv.Id).OrderBy(i => i.Id).ToListAsync();
        foreach (var x in khac)
            db.InvoiceDtls.Add(new InvoiceDtl
            {
                InvoiceId = x.Id, Idx = 1, Stt = 1, InvoiceDtlType = InvoiceDtlTypes.Goods,
                SpecCode = "SP-" + x.No, SpecName = "Hàng hoá trên HĐ " + x.Symbol + "-" + x.No,
                UnitCode = "CAI", UnitName = "Cái", VatRateCode = "VAT10", VatRate = x.VatRate,
                VatDesc = x.VatRate.ToString("0.##") + "%", Qty = 1, UnitPrice = x.Amount,
                ValInvoice = x.Amount, ValTax = x.VatAmount, InvoiceDtlStatus = "PENDING", LogLuBy = "seed"
            });
        await db.SaveChangesAsync();
    }

    // ---- Seed khách hàng NNT (port 1:1 AddCustomerNNT.cshtml — Mst_CustomerNNT) ----
    private static async Task SeedCustomerNntAsync(AppDbContext db)
    {
        if (await db.CustomerNnts.AnyAsync()) return;
        var nnt = await db.Nnts.OrderBy(n => n.Id).FirstOrDefaultAsync();
        if (nnt == null) return;
        db.CustomerNnts.AddRange(
            new CustomerNnt { CustomerNntCode = "KH001", Mst = nnt.Mst, CustomerNntName = "Công ty TNHH Thương mại An Phát",
                CustomerNntType = "TCHUC", CustomerNntAddress = "Số 12 Lê Duẩn", ProvinceCode = "01", ProvinceName = "Hà Nội",
                DistrictCode = "001", DistrictName = "Phường Cửa Nam", CustomerMst = "0102345678",
                CustomerNntEmail = "ketoan@anphat.vn", ContactEmail = "ketoan@anphat.vn", ContactName = "Phạm Văn C",
                ContactPhone = "0912345678", AccNo = "0011004567890", BankName = "Vietcombank CN Hà Nội", LogLuBy = "seed" },
            new CustomerNnt { CustomerNntCode = "KH002", Mst = nnt.Mst, CustomerNntName = "Nguyễn Thị D",
                CustomerNntType = "CANHAN", CustomerNntAddress = "45 Nguyễn Trãi", ProvinceCode = "01", ProvinceName = "Hà Nội",
                DistrictCode = "002", DistrictName = "Phường Thanh Xuân", GovIdType = "CCCD", GovId = "001190012345",
                CustomerNntDob = new DateTime(1990, 5, 20), ContactEmail = "d.nguyen@example.vn",
                CustomerNntPhone = "0987654321", LogLuBy = "seed" });
        await db.SaveChangesAsync();
    }

    // ================================================================================================
    // BẪY #28 — `EnsureCreatedAsync()` KHÔNG làm gì khi file .db đã tồn tại: bảng/cột mới thêm sau đó
    // sẽ KHÔNG được tạo, build vẫn 0 Errors nhưng runtime báo `SQLite Error 1: no such table/column`.
    // Bốn app fleet (MiniWMS/MiniDMS/MiniContract/MiniLoyalty) đã sập vì đúng chỗ này.
    // Cách vá ở đây — KHÔNG gõ tay DDL:
    //   (1) Bảng thiếu: sinh DDL từ metadata EF bằng GenerateCreateScript() rồi chèn IF NOT EXISTS.
    //   (2) Cột thiếu: đọc pragma_table_info('<bảng>') TRƯỚC khi ALTER, tên/kiểu cột lấy từ metadata EF.
    //   (3) Cột NOT NULL thêm vào bảng đã có dòng: SQLite thêm dạng NULL rồi backfill, vì
    //       `ALTER TABLE ... ADD COLUMN ... NOT NULL` không có DEFAULT sẽ lỗi.
    // ================================================================================================
    private static async Task MigrateSqliteAsync(AppDbContext db)
    {
        if (!db.Database.IsSqlite()) return;

        // ---- (1) Bảng thiếu: DDL sinh từ metadata EF, thêm IF NOT EXISTS để idempotent ----
        var script = db.Database.GenerateCreateScript();
        foreach (var raw in System.Text.RegularExpressions.Regex.Split(script, @";\s*\r?\n"))
        {
            var s = raw.Trim();
            if (s.Length == 0) continue;
            s = System.Text.RegularExpressions.Regex.Replace(
                s, @"^CREATE TABLE\s+", "CREATE TABLE IF NOT EXISTS ",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            s = System.Text.RegularExpressions.Regex.Replace(
                s, @"^CREATE (UNIQUE )?INDEX\s+", "CREATE $1INDEX IF NOT EXISTS ",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            try { await db.Database.ExecuteSqlRawAsync(s); } catch { /* câu đã có sẵn thì bỏ qua */ }
        }

        // ---- (2)+(3) Cột thiếu: so metadata EF với pragma_table_info ----
        // Giá trị backfill cho cột NOT NULL: chuỗi rỗng/0 là mặc định chung, nhưng 3 cột nghiệp vụ dưới
        // đây phải có giá trị ĐÚNG NGHIỆP VỤ, không phải '' (SrcStatus='' sẽ làm guard PENDING sai).
        var backfillNghiepVu = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Invoices.SrcStatus"] = "'PENDING'",       // Const.Main.BE.cs:906 — HĐ cũ coi như chờ ký
            ["Invoices.FlagReplaced"] = "'0'",          // zTemp.cs:3578 — Flag.Inactive
            ["Invoices.FlagAdjusted"] = "'0'"           // zTemp.cs:3610 — Flag.Inactive
        };

        foreach (var et in db.Model.GetEntityTypes())
        {
            var bang = et.GetTableName();
            if (string.IsNullOrEmpty(bang)) continue;
            var daCo = await ColumnsOfAsync(db, bang);
            if (daCo.Count == 0) continue;                  // bảng chưa tồn tại — bước (1) đã lo
            foreach (var p in et.GetProperties())
            {
                var cot = p.GetColumnName();
                if (string.IsNullOrEmpty(cot) || daCo.Contains(cot)) continue;
                var kieu = p.GetColumnType() ?? "TEXT";
                try
                {
                    // Chuoi SQL dung bien trung gian (khong truyen interpolated-string truc tiep) de
                    // tranh canh bao EF1002: ten bang/cot/kieu o day lay tu METADATA EF, khong tu input.
                    string sqlAdd = "ALTER TABLE \"" + bang + "\" ADD COLUMN \"" + cot + "\" " + kieu + " NULL";
                    await db.Database.ExecuteSqlRawAsync(sqlAdd);
                    if (!p.IsNullable)
                    {
                        var mac = backfillNghiepVu.TryGetValue(bang + "." + cot, out var v)
                            ? v
                            : (kieu.Contains("TEXT", StringComparison.OrdinalIgnoreCase) ? "''" : "0");
                        string sqlFix = "UPDATE \"" + bang + "\" SET \"" + cot + "\" = " + mac + " WHERE \"" + cot + "\" IS NULL";
                        await db.Database.ExecuteSqlRawAsync(sqlFix);
                    }
                }
                catch { /* cột đã có do lần chạy trước */ }
            }
        }
    }

    // Đọc danh sách cột THẬT của một bảng SQLite — phải đọc trước khi ALTER, không đoán.
    private static async Task<HashSet<string>> ColumnsOfAsync(AppDbContext db, string bang)
    {
        var ket = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var conn = db.Database.GetDbConnection();
        if (conn.State != System.Data.ConnectionState.Open) await conn.OpenAsync();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "select name from pragma_table_info($b)";
        var p = cmd.CreateParameter(); p.ParameterName = "$b"; p.Value = bang; cmd.Parameters.Add(p);
        using var rd = await cmd.ExecuteReaderAsync();
        while (await rd.ReadAsync()) ket.Add(rd.GetString(0));
        return ket;
    }

    private static async Task MigratePostgresAsync(AppDbContext db)
    {
        if (!db.Database.IsNpgsql()) return;

        // Cùng bẫy #28 với SQLite: DB Postgres đã tồn tại thì EnsureCreated không tạo BẢNG MỚI.
        // Sinh DDL từ metadata EF + IF NOT EXISTS (không gõ tay), rồi mới tới các ALTER riêng bên dưới.
        var script = db.Database.GenerateCreateScript();
        foreach (var raw in System.Text.RegularExpressions.Regex.Split(script, @";\s*\r?\n"))
        {
            var s = raw.Trim();
            if (s.Length == 0) continue;
            s = System.Text.RegularExpressions.Regex.Replace(s, @"^CREATE TABLE\s+", "CREATE TABLE IF NOT EXISTS ", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            s = System.Text.RegularExpressions.Regex.Replace(s, @"^CREATE (UNIQUE )?INDEX\s+", "CREATE $1INDEX IF NOT EXISTS ", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            s = System.Text.RegularExpressions.Regex.Replace(s, @"^CREATE SCHEMA\s+", "CREATE SCHEMA IF NOT EXISTS ", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            try { await db.Database.ExecuteSqlRawAsync(s); } catch { }
        }
        // Cột thiếu: tên + kiểu lấy từ metadata EF, KHÔNG gõ tay.
        foreach (var et in db.Model.GetEntityTypes())
        {
            var bang = et.GetTableName(); var schema = et.GetSchema() ?? "minitvan";
            if (string.IsNullOrEmpty(bang)) continue;
            foreach (var p in et.GetProperties())
            {
                var cot = p.GetColumnName(); var kieu = p.GetColumnType();
                if (string.IsNullOrEmpty(cot) || string.IsNullOrEmpty(kieu)) continue;
                string sqlAddPg = "ALTER TABLE " + schema + ".\"" + bang + "\" ADD COLUMN IF NOT EXISTS \"" + cot + "\" " + kieu + " NULL";
                try { await db.Database.ExecuteSqlRawAsync(sqlAddPg); } catch { }
            }
        }
        foreach (var (bang, cot, mac) in new[] {
            ("Invoices", "SrcStatus", "'PENDING'"), ("Invoices", "FlagReplaced", "'0'"), ("Invoices", "FlagAdjusted", "'0'") })
        {
            string sqlFixPg = "UPDATE minitvan.\"" + bang + "\" SET \"" + cot + "\" = " + mac + " WHERE \"" + cot + "\" IS NULL";
            try { await db.Database.ExecuteSqlRawAsync(sqlFixPg); } catch { }
        }

        var def = TenantContext.DefaultOrgId;
        var tables = new[] { "Nnts", "Invoices", "Messages", "InvoiceDtls", "CustomerNnts" };
        var sql = new List<string> {
            "CREATE TABLE IF NOT EXISTS minitvan.\"Orgs\" (\"Id\" uuid PRIMARY KEY, \"Name\" text NOT NULL DEFAULT '', \"ApiKey\" text NOT NULL DEFAULT '', \"CreatedAt\" timestamp NOT NULL DEFAULT now())",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_Orgs_ApiKey\" ON minitvan.\"Orgs\" (\"ApiKey\")" };
        // 5 cột thêm trên Invoices cho bảng tổng hợp TD400 (Invoice.cs:20274-20313).
        foreach (var c in new[] { "FormNo", "SourceInvoiceCode", "RefNo", "CustomerNntCode", "CustomerNntBuyerName" })
            sql.Add($"ALTER TABLE minitvan.\"Invoices\" ADD COLUMN IF NOT EXISTS \"{c}\" text NULL");
        foreach (var t in tables) sql.Add($"ALTER TABLE minitvan.\"{t}\" ADD COLUMN IF NOT EXISTS \"OrgId\" uuid NOT NULL DEFAULT '{def}'");
        foreach (var s in sql) try { await db.Database.ExecuteSqlRawAsync(s); } catch { }
    }
}
