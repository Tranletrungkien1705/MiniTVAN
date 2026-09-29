using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Models;
using MiniTVAN.Services;
using Serilog;

AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
FleetObs.ConfigureLogger("minitvan");   // Serilog + OpenSearch(Bonsai) + correlation-id

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog();
builder.WebHost.UseUrls($"http://0.0.0.0:{Environment.GetEnvironmentVariable("PORT") ?? "8080"}");

var conn = Environment.GetEnvironmentVariable("CONNECTION_STRING")
    ?? builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=minitvan.db";
builder.Services.AddDbContext<AppDbContext>(o =>
{
    if (DbUtil.IsPostgres(conn)) o.UseNpgsql(DbUtil.ToNpgsql(conn));
    else o.UseSqlite(conn);
});
builder.Services.AddScoped<ITenantContext, TenantContext>();
builder.Services.AddScoped<ITvanService, TvanService>();
builder.Services.AddFleetObs();   // Redis cache + Swagger + endpoints explorer
builder.Services.AddControllersWithViews();

var app = builder.Build();
using (var scope = app.Services.CreateScope())
    await Seeder.SeedAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>());

app.UseFleetObs();
FleetObs.ReportLicense(Environment.GetEnvironmentVariable("SSO_AUTHORITY") ?? "https://minisso.onrender.com", "minitvan");   // correlation middleware + request logging + swagger

app.Use(async (ctx, next) =>
{
    var key = ctx.Request.Headers["X-Api-Key"].FirstOrDefault();
    if (string.IsNullOrWhiteSpace(key)) ctx.Request.Cookies.TryGetValue(TenantContext.CookieName, out key);
    if (!string.IsNullOrWhiteSpace(key))
    {
        using var lookup = app.Services.CreateScope();
        var ldb = lookup.ServiceProvider.GetRequiredService<AppDbContext>();
        var org = await ldb.Orgs.FirstOrDefaultAsync(o => o.ApiKey == key);
        if (org != null) ctx.RequestServices.GetRequiredService<ITenantContext>().OrgId = org.Id;
    }
    await next();
});

app.UseStaticFiles();
app.MapGet("/healthz", () => "ok");
app.MapGet("/api/summary", async (ITvanService svc) =>
{
    var d = await svc.DashboardAsync();
    return Results.Ok(new { nnts = d.Nnts, registered = d.Registered, invoices = d.Invoices, accepted = d.Accepted, rejected = d.Rejected, acceptedValue = d.AcceptedValue });
});

// Tra cứu HĐ công khai theo mã CQT (xuyên tenant) — như trang tra cứu của Tổng cục Thuế.
app.MapGet("/api/lookup/{code}", async (string code, ITvanService svc) =>
{
    var i = await svc.LookupByCodeAsync(code);
    if (i == null) return Results.NotFound(new { error = "Không tìm thấy hóa đơn hợp lệ với mã này." });
    return Results.Ok(new { tctCode = i.TctCode, symbol = i.Symbol, no = i.No, seller = i.Nnt?.Name, sellerMst = i.Nnt?.Mst, buyer = i.BuyerName, i.Amount, i.VatAmount, i.Total, issued = i.IssuedDate, status = i.Status.ToString() });
});

// Webhook giả lập TCT đẩy kết quả về (minh họa luồng bất đồng bộ).
app.MapPost("/api/tct/callback", async (TctCallback cb, AppDbContext db) =>
{
    var inv = await db.Invoices.FirstOrDefaultAsync(i => i.TctCode == cb.TctCode);
    if (inv == null) return Results.NotFound();
    db.Messages.Add(new TranMessage { InvoiceId = inv.Id, NntId = inv.NntId, Type = MsgType.SendInvoice, Dir = MsgDir.In, Code = cb.Code, Text = cb.Text });
    await db.SaveChangesAsync();
    return Results.Ok(new { received = true });
});

// Hệ ngoài (MiniService, DMS...) đẩy hóa đơn để phát hành + truyền TCT (cần X-Api-Key).
app.MapPost("/api/invoices", async (ExtInvoiceDto dto, ITvanService svc) =>
{
    var r = await svc.ExternalIssueAsync(dto.SellerMst ?? "", dto.SellerName, dto.BuyerName ?? "", dto.BuyerMst, dto.BuyerAddress, dto.Amount, dto.VatRate, dto.DocRef);
    return r.ok
        ? Results.Ok(new { id = r.id, tctCode = r.tctCode, status = r.status })
        : Results.BadRequest(new { id = r.id, status = r.status, error = r.msg, tctCode = r.tctCode });
});

app.MapPost("/api/orgs/register", async (RegisterOrgDto dto, AppDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(dto.Name)) return Results.BadRequest(new { error = "Cần Name." });
    var org = new Org { Name = dto.Name.Trim(), ApiKey = "tvan_" + Guid.NewGuid().ToString("N") };
    db.Orgs.Add(org); await db.SaveChangesAsync();
    return Results.Ok(new { orgId = org.Id, apiKey = org.ApiKey });
});

// Import NNT (người nộp thuế) thật từ danh sách đại lý HTC (dedupe theo Mst)
app.MapPost("/api/import/nnts", async (List<ImportNntDto> rows, AppDbContext db, ITenantContext tc) =>
{
    if (rows == null || rows.Count == 0) return Results.BadRequest(new { error = "Không có dữ liệu." });
    int added = 0, skipped = 0;
    var orgId = tc.OrgId;
    foreach (var row in rows)
    {
        if (string.IsNullOrWhiteSpace(row.Mst)) { skipped++; continue; }
        if (await db.Nnts.AnyAsync(n => n.OrgId == orgId && n.Mst == row.Mst.Trim())) { skipped++; continue; }
        db.Nnts.Add(new Nnt { OrgId = orgId, Mst = row.Mst.Trim(), Name = row.Name ?? row.Mst.Trim(), Address = row.Address, Email = row.Email, RegStatus = RegStatus.Registered, RegisteredAt = DateTime.UtcNow.AddDays(-30) });
        added++;
    }
    await db.SaveChangesAsync();
    return Results.Ok(new { added, skipped, total = added + skipped });
});

// Import hóa đơn thật từ HTC (dedupe theo NntId+Symbol+No)
app.MapPost("/api/import/invoices", async (List<ImportInvDto> rows, AppDbContext db, ITenantContext tc) =>
{
    if (rows == null || rows.Count == 0) return Results.BadRequest(new { error = "Không có dữ liệu." });
    int added = 0, skipped = 0;
    var orgId = tc.OrgId;
    foreach (var row in rows)
    {
        if (string.IsNullOrWhiteSpace(row.SellerMst) || string.IsNullOrWhiteSpace(row.No)) { skipped++; continue; }
        var nnt = await db.Nnts.FirstOrDefaultAsync(n => n.OrgId == orgId && n.Mst == row.SellerMst.Trim());
        if (nnt == null) { skipped++; continue; }
        var sym = (row.Symbol ?? "1C26TAA").Trim();
        var no = row.No.Trim();
        if (await db.Invoices.AnyAsync(i => i.OrgId == orgId && i.NntId == nnt.Id && i.Symbol == sym && i.No == no)) { skipped++; continue; }
        db.Invoices.Add(new Invoice
        {
            OrgId = orgId, NntId = nnt.Id, Symbol = sym, No = no,
            BuyerName = row.BuyerName ?? "", BuyerMst = row.BuyerMst, BuyerAddress = row.BuyerAddress,
            Amount = row.Amount, VatRate = row.VatRate > 0 ? row.VatRate : 10,
            IssuedDate = row.IssuedDate ?? DateTime.Today,
            Status = InvoiceStatus.Accepted,
            TctCode = row.TctCode ?? $"TC{DateTime.UtcNow:yyyyMMdd}{no.PadLeft(8, '0')}",
            SentAt = DateTime.UtcNow.AddDays(-7)
        });
        added++;
    }
    await db.SaveChangesAsync();
    return Results.Ok(new { added, skipped, total = added + skipped });
});

// ====================================================================================
// PORT 1:1 — Invoice_Invoice/MauDong_NVAT_Tbody.cshtml  →  bảng Invoice_InvoiceDtl
// Trang: /invoicedtl.html
// ====================================================================================

// Danh sách NNT (bên bán) — dùng cho ô chọn MST của màn tạo khách hàng.
app.MapGet("/api/nnts", async (ITvanService svc) =>
{
    var rows = await svc.NntsAsync();
    return Results.Ok(rows.Select(n => new { n.Id, n.Mst, n.Name, regStatus = n.RegStatus.ToString() }));
});

// Danh sách hoá đơn cho ô chọn của trang chi tiết (đích trước đó chỉ có POST /api/invoices).
app.MapGet("/api/invoices", async (ITvanService svc) =>
{
    var rows = await svc.InvoicesAsync(null, null);
    return Results.Ok(rows.Select(i => new
    {
        i.Id, i.Symbol, i.No, i.FormNo, i.BuyerName, i.Amount, i.VatRate,
        i.TctCode, i.SourceInvoiceCode, i.RefNo, status = i.Status.ToString(), issued = i.IssuedDate
    }));
});

app.MapGet("/api/invoicedtls", async (int invoiceId, ITvanService svc) =>
{
    var rows = await svc.InvoiceDtlsAsync(invoiceId);
    return Results.Ok(rows.Select(d => new
    {
        d.Id, d.Idx, d.Stt, d.InvoiceDtlType, d.SpecCode, d.SpecName, d.ProductId, d.ProductName,
        d.VatRateCode, d.VatRate, d.VatDesc, d.UnitCode, d.UnitName, d.UnitPrice, d.Qty,
        d.ValInvoice, d.ValTax, d.InventoryCode, d.DiscountRate, d.ValDiscount, d.InvoiceDtlStatus,
        d.Remark, d.InvoiceDcf1, d.InvoiceDcf2, d.InvoiceDcf3, d.InvoiceDcf4, d.InvoiceDcf5,
        d.LogLuDTimeUtc, d.LogLuBy
    }));
});

app.MapPost("/api/invoicedtls", async (InvoiceDtlDto dto, ITvanService svc) =>
{
    var r = await svc.CreateInvoiceDtlAsync(new InvoiceDtl
    {
        InvoiceId = dto.InvoiceId,
        InvoiceDtlType = dto.InvoiceDtlType ?? InvoiceDtlTypes.Goods,
        SpecCode = dto.SpecCode, SpecName = dto.SpecName, ProductId = dto.ProductId, ProductName = dto.ProductName,
        VatRateCode = dto.VatRateCode, VatRate = dto.VatRate, VatDesc = dto.VatDesc,
        UnitCode = dto.UnitCode, UnitName = dto.UnitName, UnitPrice = dto.UnitPrice, Qty = dto.Qty,
        ValInvoice = dto.ValInvoice, InventoryCode = dto.InventoryCode,
        DiscountRate = dto.DiscountRate, ValDiscount = dto.ValDiscount, Remark = dto.Remark,
        InvoiceDcf1 = dto.InvoiceDcf1, InvoiceDcf2 = dto.InvoiceDcf2, InvoiceDcf3 = dto.InvoiceDcf3,
        InvoiceDcf4 = dto.InvoiceDcf4, InvoiceDcf5 = dto.InvoiceDcf5, LogLuBy = dto.LogLuBy
    });
    return r.ok ? Results.Ok(new { id = r.id, message = r.msg }) : Results.BadRequest(new { error = r.msg });
});

// DeleteHangHoa(this, specCode) — nút xoá dòng ở nguồn (MauDong_NVAT_Tbody.cshtml:135).
app.MapDelete("/api/invoicedtls/{id:int}", async (int id, ITvanService svc) =>
{
    var r = await svc.DeleteInvoiceDtlAsync(id);
    return r.ok ? Results.Ok(new { message = r.msg }) : Results.BadRequest(new { error = r.msg });
});

// ====================================================================================
// PORT 1:1 — Invoice_Invoice/AddCustomerNNT.cshtml  →  bảng Mst_CustomerNNT
// Trang: /addcustomernnt.html
// ====================================================================================
app.MapGet("/api/customernnts", async (string? mst, string? code, string? name, string? phone, string? email, string? flagActive, ITvanService svc) =>
{
    var rows = await svc.CustomerNntsAsync(mst, code, name, phone, email, flagActive);
    return Results.Ok(rows.Select(c => new
    {
        c.Id, c.CustomerNntCode, c.Mst, c.AccCenterCode, c.CustomerNntName, c.CustomerNntType,
        c.CustomerNntAddress, c.CustomerNntEmail, c.CustomerNntPhone, c.CustomerNntFax,
        c.ContactName, c.ContactPhone, c.ContactEmail, c.CustomerNntDob, c.CustomerMst,
        c.ProvinceCode, c.ProvinceName, c.DistrictCode, c.DistrictName, c.AccNo, c.BankName,
        c.GovIdType, c.GovId, c.Remark, c.FlagActive, c.LogLuDTimeUtc, c.LogLuBy,
        c.CustomerNntAddressFull
    }));
});

app.MapPost("/api/customernnts", async (CustomerNntDto dto, ITvanService svc) =>
{
    var r = await svc.CreateCustomerNntAsync(new CustomerNnt
    {
        CustomerNntCode = dto.CustomerNntCode ?? "", Mst = dto.Mst ?? "",
        AccCenterCode = dto.AccCenterCode, CustomerNntName = dto.CustomerNntName,
        CustomerNntType = dto.CustomerNntType ?? "", CustomerNntAddress = dto.CustomerNntAddress,
        CustomerNntEmail = dto.CustomerNntEmail, CustomerNntPhone = dto.CustomerNntPhone,
        CustomerNntFax = dto.CustomerNntFax, ContactName = dto.ContactName, ContactPhone = dto.ContactPhone,
        ContactEmail = dto.ContactEmail ?? "", CustomerNntDob = dto.CustomerNntDob, CustomerMst = dto.CustomerMst,
        ProvinceCode = dto.ProvinceCode, ProvinceName = dto.ProvinceName,
        DistrictCode = dto.DistrictCode, DistrictName = dto.DistrictName,
        AccNo = dto.AccNo, BankName = dto.BankName, GovIdType = dto.GovIdType, GovId = dto.GovId,
        Remark = dto.Remark, LogLuBy = dto.LogLuBy
    });
    return r.ok ? Results.Ok(new { id = r.id, message = r.msg }) : Results.BadRequest(new { error = r.msg });
});

// Danh mục cho 3 combobox của màn nguồn (AddCustomerNNT.cshtml:67-78, :163-174, :211-222).
// Nguồn nạp từ Mst_CustomerNNTType / Mst_Province / Mst_GovIDType (Invoice_InvoiceController.cs:14076-14106);
// đích chưa port 3 bảng master đó nên trả danh mục tối thiểu — đã khai ở báo cáo §5.
app.MapGet("/api/customernnts/catalogs", () => Results.Ok(new
{
    customerNntTypes = new[] {
        new { code = "TCHUC",  name = "Tổ chức" },
        new { code = "CANHAN", name = "Cá nhân" } },
    govIdTypes = new[] {
        new { code = "CCCD",     name = "Căn cước công dân" },
        new { code = "CMND",     name = "Chứng minh nhân dân" },
        new { code = "HOCHIEU",  name = "Hộ chiếu" } }
}));

// ====================================================================================
// PORT 1:1 — Mst_GuiTongHop/BindData_InvoiceGTH.cshtml  →  view InvoiceGTH
// Trang: /binddata-invoicegth.html
// ====================================================================================
app.MapGet("/api/gth/invoices", async (DateTime? fromDate, DateTime? toDate, int? nntId, ITvanService svc) =>
    Results.Ok(await svc.InvoiceGthAsync(fromDate, toDate, nntId)));

// ====================================================================================
// PORT 1:1 — InvoiceInvoiceController.cs (WA_Invoice_Invoice_AllocatedInv) → Invoice_TempInvoice
// Trang: /allocatedinv.html   |   CẤP SỐ HOÁ ĐƠN
// ====================================================================================
app.MapGet("/api/tempinvoices", async (string? mst, string? tInvoiceStatus, string? tenMau, ITvanService svc) =>
{
    var rows = await svc.TempInvoicesAsync(mst, tInvoiceStatus, tenMau);
    return Results.Ok(rows.Select(t => new
    {
        t.Id, t.TInvoiceCode, t.Mst, t.InvoiceType, t.TInvoiceName, t.FormNo, t.Sign,
        t.EffDateStart, t.EffDateEnd, t.InvoiceTGroupCode, t.TtType,
        t.StartInvoiceNo, t.EndInvoiceNo, t.LastInvoiceNo, t.LastInvoiceDateUtc,
        t.QtyUsed, t.QtyCancel, t.QtyRemain, t.CurrentInvoiceNo,
        t.TInvoiceStatus, t.FlagCqtCode, t.FlagGuiDd, t.FlagActive, t.Remark, t.LogLuDTimeUtc, t.LogLuBy
    }));
});

// AllocatedInv(lstData) — Invoice_InvoiceController.cs:4197. Nguồn nhận danh sách; đích nhận 1 HĐ/lần.
app.MapPost("/api/invoices/{id:int}/allocate", async (int id, AllocateDto dto, ITvanService svc) =>
{
    var r = await svc.AllocatedInvAsync(id, dto.InvoiceDate, dto.UserCode);
    return r.ok
        ? Results.Ok(new { invoiceNo = r.invoiceNo, formNo = r.formNo, message = r.msg })
        : Results.BadRequest(new { error = r.msg });
});

// ====================================================================================
// PORT 1:1 — Invoice_InvoiceController.cs (Approved dòng 3631 / Issued dòng 3875) → Invoice_Invoice
// Trang: /approved.html   |   KÝ SỐ + PHÁT HÀNH HOÁ ĐƠN
// ====================================================================================
app.MapGet("/api/invoices/lifecycle", async (string? srcStatus, ITvanService svc) =>
{
    var rows = await svc.InvoicesAsync(null, null);
    if (!string.IsNullOrWhiteSpace(srcStatus))
        rows = rows.Where(i => string.Equals(i.SrcStatus, srcStatus.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
    return Results.Ok(rows.Select(i => new
    {
        i.Id, i.FormNo, i.Symbol, i.No, i.TInvoiceCode, i.SrcStatus, status = i.Status.ToString(),
        sellerMst = i.Nnt?.Mst, seller = i.Nnt?.Name, i.BuyerName, i.Amount, i.VatAmount, i.Total,
        issuedDate = i.IssuedDate, i.SignedDate, i.MccqtMtt, i.ApprDTimeUtc, i.ApprBy,
        i.IssuedDTimeUtc, i.IssuedBy, i.EmailSend, i.TctCode, i.RefNo, i.SourceInvoiceCode,
        i.FlagReplaced, i.FlagAdjusted, i.InvoiceFilePath, i.DaCapSo
    }));
});

// Approved(model, signdate) — Invoice_InvoiceController.cs:3631.
app.MapPost("/api/invoices/{id:int}/approve", async (int id, ApproveDto dto, ITvanService svc) =>
{
    var r = await svc.ApprovedAsync(id, dto.SignedDate, dto.Mccqt, dto.UserMst, dto.FlagBg == "1", dto.UserCode);
    return r.ok ? Results.Ok(new { message = r.msg }) : Results.BadRequest(new { error = r.msg });
});

// Issued(lstInvoice_Invoice) — Invoice_InvoiceController.cs:3875.
app.MapPost("/api/invoices/{id:int}/issue", async (int id, IssueDto dto, ITvanService svc) =>
{
    var r = await svc.IssuedAsync(id, dto.EmailSend, dto.UserMst, dto.FlagBg == "1", dto.UserCode);
    return r.ok ? Results.Ok(new { message = r.msg }) : Results.BadRequest(new { error = r.msg });
});

// ====================================================================================
// PORT 1:1 — Mst_GuiTongHop/ShowModalLogTruyenNhan.cshtml → bảng Mst_GuiTongHopInfo
// Trang: /logtruyennhan.html   |   LOG TRUYỀN NHẬN DỮ LIỆU VỚI CƠ QUAN THUẾ
// ====================================================================================
app.MapGet("/api/gth/logs", async (string? lkDLieu, string? kDLieu, string? messageStatus, string? ghiChu, ITvanService svc) =>
{
    var rows = await svc.GthInfosAsync(lkDLieu, kDLieu, messageStatus, ghiChu);
    // 3 giá trị urlXML* được GHÉP Ở VIEW nguồn (ShowModalLogTruyenNhan.cshtml:41-43), không phải cột DB.
    var rpst = Environment.GetEnvironmentVariable("BaseReportServerAPIAddress") ?? "/";
    return Results.Ok(rows.Select(g => new
    {
        g.Id, g.LkDLieu, g.KDLieu, g.BsLThu, g.OrgIdSrc, g.MessageSentCode, g.XmlFilePath,
        g.MessageTctnCode, g.XmlTctnPath, g.MessageStatus, g.MessageTctCode, g.MessageReplyCode,
        g.ReplyXmlPath, g.Remark, g.LogLuDTimeUtc, g.LogLuBy,
        urlXmlFilePath = string.IsNullOrWhiteSpace(g.XmlFilePath) ? null : rpst + GuiTongHopInfo.ReportServerApiFile + g.XmlFilePath,
        urlXmlTctnPath = string.IsNullOrWhiteSpace(g.XmlTctnPath) ? null : rpst + GuiTongHopInfo.ReportServerApiFile + g.XmlTctnPath,
        urlReplyXmlPath = string.IsNullOrWhiteSpace(g.ReplyXmlPath) ? null : rpst + GuiTongHopInfo.ReportServerApiFile + g.ReplyXmlPath
    }));
});

app.MapPost("/api/gth/logs", async (GthLogDto dto, ITvanService svc) =>
{
    var r = await svc.GthInfoSaveAsync(new GuiTongHopInfo
    {
        LkDLieu = dto.LkDLieu ?? "", KDLieu = dto.KDLieu ?? "", BsLThu = dto.BsLThu ?? "0",
        OrgIdSrc = dto.OrgIdSrc, MessageSentCode = dto.MessageSentCode, XmlFilePath = dto.XmlFilePath,
        MessageTctnCode = dto.MessageTctnCode, XmlTctnPath = dto.XmlTctnPath,
        MessageStatus = dto.MessageStatus, MessageTctCode = dto.MessageTctCode,
        MessageReplyCode = dto.MessageReplyCode, ReplyXmlPath = dto.ReplyXmlPath,
        Remark = dto.Remark, LogLuBy = dto.LogLuBy
    });
    return r.ok ? Results.Ok(new { id = r.id, message = r.msg }) : Results.BadRequest(new { error = r.msg });
});

app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
app.Run();

record TctCallback(string TctCode, string Code, string Text);
record ExtInvoiceDto(string? SellerMst, string? SellerName, string? BuyerName, string? BuyerMst, string? BuyerAddress, decimal Amount, decimal VatRate, string? DocRef);
record RegisterOrgDto(string Name);
record ImportNntDto(string? Mst, string? Name, string? Address, string? Email);
record ImportInvDto(string? SellerMst, string? Symbol, string? No, string? BuyerName, string? BuyerMst, string? BuyerAddress, decimal Amount, decimal VatRate, DateTime? IssuedDate, string? TctCode);

// Ô nhập của dòng chi tiết — đúng bộ name="Lst_Invoice_InvoiceDtl[i].<Cột>" của nguồn
// (MauDong_NVAT_Tbody.cshtml:104-117 + :213). ValTax/Idx/Stt/InvoiceDtlStatus do server tính nên không nhận.
record InvoiceDtlDto(
    int InvoiceId, string? InvoiceDtlType, string? SpecCode, string? SpecName, string? ProductId, string? ProductName,
    string? VatRateCode, decimal VatRate, string? VatDesc, string? UnitCode, string? UnitName,
    decimal UnitPrice, decimal Qty, decimal ValInvoice, string? InventoryCode,
    decimal DiscountRate, decimal ValDiscount, string? Remark,
    string? InvoiceDcf1, string? InvoiceDcf2, string? InvoiceDcf3, string? InvoiceDcf4, string? InvoiceDcf5,
    string? LogLuBy);

// Ô nhập của màn tạo khách hàng — đúng bộ name="Invoice_<Cột>" của nguồn (AddCustomerNNT.cshtml:34-218).
record CustomerNntDto(
    string? CustomerNntCode, string? Mst, string? AccCenterCode, string? CustomerNntName, string? CustomerNntType,
    string? CustomerNntAddress, string? CustomerNntEmail, string? CustomerNntPhone, string? CustomerNntFax,
    string? ContactName, string? ContactPhone, string? ContactEmail, DateTime? CustomerNntDob, string? CustomerMst,
    string? ProvinceCode, string? ProvinceName, string? DistrictCode, string? DistrictName,
    string? AccNo, string? BankName, string? GovIdType, string? GovId, string? Remark, string? LogLuBy);

// Ô nhập màn cấp số — nguồn AllocatedInvBefore(tInvoiceCode, soluong, ngayhoadon)
// (Invoice_InvoiceController.cs:4243). Đích cấp cho HĐ đã có sẵn nên chỉ cần ngày hoá đơn;
// tInvoiceCode lấy từ chính hoá đơn (Invoice.cs:16371 `dtDB_Invoice_Invoice.Rows[0]["TInvoiceCode"]`).
record AllocateDto(DateTime? InvoiceDate, string? UserCode);

// Ô nhập màn ký số — nguồn Approved(model, signdate) (Invoice_InvoiceController.cs:3631).
// Mccqt: nguồn đọc từ XML thông điệp đã ký `td.DLieu.HDon.MCCQT` (zTemp.cs:2386); đích nhận trực tiếp
// vì không có luồng ký token/HSM. UserMst/FlagBg: nguồn lấy từ Sys_User_GetAbilityViewOfUser (zTemp.cs:2347).
record ApproveDto(DateTime? SignedDate, string? Mccqt, string? UserMst, string? FlagBg, string? UserCode);

// Ô nhập màn phát hành — nguồn Issued(lstInvoice_Invoice) (Invoice_InvoiceController.cs:3875).
record IssueDto(string? EmailSend, string? UserMst, string? FlagBg, string? UserCode);

// Ô nhập log truyền nhận — đúng bộ id/name của modal nguồn (ShowModalLogTruyenNhan.cshtml:63-140).
record GthLogDto(
    string? LkDLieu, string? KDLieu, string? BsLThu, string? OrgIdSrc,
    string? MessageSentCode, string? XmlFilePath, string? MessageTctnCode, string? XmlTctnPath,
    string? MessageStatus, string? MessageTctCode, string? MessageReplyCode, string? ReplyXmlPath,
    string? Remark, string? LogLuBy);
