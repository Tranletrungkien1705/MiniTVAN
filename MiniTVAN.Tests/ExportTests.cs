using System.Text;
using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Controllers;
using MiniTVAN.Data;
using MiniTVAN.Services;
using Xunit;

namespace MiniTVAN.Tests;

public class ExportTests
{
    private static async Task<(AppDbContext db, ExportService svc, SqliteConnection conn)> NewCtxAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        await Seeder.SeedAsync(db);
        return (db, new ExportService(db, new TvanService(db)), conn);
    }

    private static void AssertZipMagicBytes(byte[] bytes)
    {
        Assert.NotNull(bytes);
        Assert.True(bytes.Length > 100);
        Assert.Equal((byte)'P', bytes[0]);
        Assert.Equal((byte)'K', bytes[1]);
        Assert.Equal(0x03, bytes[2]);
        Assert.Equal(0x04, bytes[3]);
    }

    private static void AssertPdfMagicBytes(byte[] bytes)
    {
        Assert.NotNull(bytes);
        Assert.True(bytes.Length > 500);
        var head = Encoding.ASCII.GetString(bytes, 0, Math.Min(8, bytes.Length));
        Assert.StartsWith("%PDF-", head);
    }

    [Fact]
    public async Task ExportTvanWorkbook_ProducesValidMultiSheetXlsx_WithStyledHeaderAndRows()
    {
        var (_, svc, conn) = await NewCtxAsync();
        using (conn)
        {
            var bytes = await svc.ExportTvanWorkbookAsync();
            AssertZipMagicBytes(bytes);

            using var ms = new MemoryStream(bytes);
            using var wb = new XLWorkbook(ms);

            Assert.True(wb.Worksheets.Count >= 4);

            var invSheet = wb.Worksheet("HĐĐT Truyền nhận TCT");
            var nntSheet = wb.Worksheet("MST NNT");
            var logSheet = wb.Worksheet("Logs Truyền nhận");

            Assert.True(invSheet.RowsUsed().Count() > 1);
            Assert.True(nntSheet.RowsUsed().Count() > 1);
            Assert.True(logSheet.RowsUsed().Count() > 1);

            Assert.Equal(1, invSheet.SheetView.SplitRow);
            Assert.Equal(XLColor.FromHtml("#0F766E").Color.ToArgb(), invSheet.Cell(1, 1).Style.Fill.BackgroundColor.Color.ToArgb());
            Assert.Equal(XLColor.White.Color.ToArgb(), invSheet.Cell(1, 1).Style.Font.FontColor.Color.ToArgb());
            Assert.True(invSheet.Cell(1, 1).Style.Font.Bold);
            Assert.True(invSheet.Column(1).Width >= 7);
        }
    }

    [Fact]
    public async Task ExportTvanPdf_ProducesValidPdfMagicBytes()
    {
        var (_, svc, conn) = await NewCtxAsync();
        using (conn)
        {
            var bytes = await svc.ExportTvanPdfAsync();
            AssertPdfMagicBytes(bytes);

            var tail = Encoding.ASCII.GetString(bytes, Math.Max(0, bytes.Length - 32), Math.Min(32, bytes.Length));
            Assert.Contains("%%EOF", tail);
        }
    }

    [Fact]
    public void ExportTableWorkbook_GenericJson_ProducesValidStyledXlsx()
    {
        using var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        using var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        var svc = new ExportService(db, new TvanService(db));

        const string json = """
        {
          "title": "Báo cáo Hóa đơn Tổng hợp",
          "columns": ["Số HĐ", "Khách hàng", "Tổng tiền"],
          "rows": [
            ["00000001", "Công ty Cổ phần Sao Việt", 15000000],
            ["00000002", "Công ty TNHH Bình Minh", 8500000]
          ]
        }
        """;
        var req = JsonSerializer.Deserialize<TableExportRequest>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.NotNull(req);

        var bytes = svc.ExportTableWorkbook(req!);
        AssertZipMagicBytes(bytes);

        using var ms = new MemoryStream(bytes);
        using var wb = new XLWorkbook(ms);
        Assert.Single(wb.Worksheets);
        var ws = wb.Worksheets.First();
        Assert.Equal(3, ws.RowsUsed().Count());
        Assert.Equal("Số HĐ", ws.Cell(1, 1).GetString());
        Assert.Equal("Công ty Cổ phần Sao Việt", ws.Cell(2, 2).GetString());
        Assert.Equal(15000000d, ws.Cell(2, 3).GetDouble());
        Assert.Equal(1, ws.SheetView.SplitRow);
    }

    [Fact]
    public void ExportTablePdf_GenericJson_ProducesValidPdf()
    {
        using var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        using var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        var svc = new ExportService(db, new TvanService(db));

        var req = new TableExportRequest(
            "Bảng kê Hóa đơn Bán ra",
            new List<string> { "Ký hiệu", "Số HĐ", "Người mua", "Thành tiền" },
            new List<List<object?>>
            {
                new() { "1C26TAA", "00000001", "Công ty CP Hòa Phát", 22000000m },
                new() { "1C26TAA", "00000002", "Công ty TNHH An Khang", 11500000m }
            });

        var bytes = svc.ExportTablePdf(req);
        AssertPdfMagicBytes(bytes);
    }

    [Fact]
    public async Task ExportController_AllFourEndpoints_ReturnValidPayloads()
    {
        var (_, svc, conn) = await NewCtxAsync();
        using (conn)
        {
            var ctrl = new ExportController(svc)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext()
                }
            };

            var xlsxRes = Assert.IsType<FileContentResult>(await ctrl.ExportTvanExcel());
            Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", xlsxRes.ContentType);
            AssertZipMagicBytes(xlsxRes.FileContents);

            var pdfRes = Assert.IsType<FileContentResult>(await ctrl.ExportTvanPdf(inline: true));
            Assert.Equal("application/pdf", pdfRes.ContentType);
            Assert.Contains("inline", ctrl.Response.Headers["Content-Disposition"].ToString());
            AssertPdfMagicBytes(pdfRes.FileContents);

            var req = new TableExportRequest(
                "Xuất thử nghiệm",
                new List<string> { "Mã", "Tên" },
                new List<List<object?>> { new() { "M01", "Dữ liệu TVAN" } });

            var tblXlsx = Assert.IsType<FileContentResult>(ctrl.ExportTableExcel(req));
            AssertZipMagicBytes(tblXlsx.FileContents);

            var tblPdf = Assert.IsType<FileContentResult>(ctrl.ExportTablePdf(req));
            AssertPdfMagicBytes(tblPdf.FileContents);

            Assert.IsType<BadRequestObjectResult>(ctrl.ExportTableExcel(null));
            Assert.IsType<BadRequestObjectResult>(ctrl.ExportTablePdf(null));
        }
    }

    [Fact]
    public async Task InspectInvoiceXml_ReturnsWellFormedXmlAndTt78Checklist()
    {
        var (db, svc, conn) = await NewCtxAsync();
        using (conn)
        {
            var inv = await db.Invoices.OrderBy(i => i.Id).FirstAsync();
            var ctrl = new ExportController(svc)
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
            };

            var okRes = Assert.IsType<OkObjectResult>(await ctrl.InspectInvoiceXml(inv.Id));
            Assert.NotNull(okRes.Value);

            var inspect = await svc.InspectInvoiceXmlAsync(inv.Id);
            Assert.NotNull(inspect);
            Assert.True(inspect!.XmlWellFormed);
            Assert.True(inspect.SignatureValid);
            Assert.Equal("2.1.0", inspect.PBanVersion);
            Assert.Contains("<TDiep>", inspect.Xml);
            Assert.Contains("<PBan>2.1.0</PBan>", inspect.Xml);
            Assert.Contains("<KHMSHDon>", inspect.Xml);
            Assert.Contains("<DSHHDVu>", inspect.Xml);
            Assert.Contains("<TgTTTBChu>", inspect.Xml);
            Assert.Contains("<NMua>", inspect.Xml);
            Assert.Contains("<Signature", inspect.Xml);
            Assert.Contains("QualifyingProperties", inspect.Xml);
            Assert.Equal(12, inspect.TotalChecks);
            Assert.True(inspect.PassedCount >= 10);
            Assert.Contains(inspect.Checklist, c => c.Code == "TT78_PBAN" && c.Status == "PASS");
            Assert.Contains(inspect.Checklist, c => c.Code == "TT78_XADES_BES" && c.Status == "PASS");
            Assert.Contains(inspect.Checklist, c => c.Code == "TT78_SYMBOL" && c.Status == "PASS");

            Assert.IsType<NotFoundObjectResult>(await ctrl.InspectInvoiceXml(999999));
        }
    }

    [Fact]
    public async Task HiloQueue_Push204AndRetry_TransitionsToAcceptedAndSignsXades()
    {
        var (db, _, conn) = await NewCtxAsync();
        using (conn)
        {
            var tvan = new TvanService(db);
            var inv = await db.Invoices.OrderBy(i => i.Id).FirstAsync();

            var queue = await tvan.GetHiloQueueAsync();
            Assert.Contains(queue, q => q.ResponseCode == "202");
            Assert.Contains(queue, q => q.ResponseCode == "203");
            Assert.Contains(queue, q => q.ResponseCode == "204");
            Assert.Contains(queue, q => q.ResponseCode == "301");

            var (pushOk, _, pushed) = await tvan.PushToHiloQueueAsync(inv.Id, "200", simulateCode: "204", actor: "test");
            Assert.True(pushOk);
            Assert.NotNull(pushed);
            Assert.Equal("RETRY_SCHEDULED", pushed!.Status);
            Assert.True(pushed.SignatureValid);

            var (retryOk, _, retried) = await tvan.RetryHiloQueueItemAsync(pushed.Id, "test");
            Assert.True(retryOk);
            Assert.NotNull(retried);
            Assert.Equal("ACCEPTED", retried!.Status);
            Assert.Equal("202", retried.ResponseCode);
            Assert.Equal(2, retried.AttemptCount);
        }
    }
}
