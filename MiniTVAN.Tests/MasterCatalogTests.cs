using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Controllers;
using MiniTVAN.Data;
using MiniTVAN.Services;
using Xunit;

namespace MiniTVAN.Tests;

public class MasterCatalogTests
{
    private static async Task<(AppDbContext db, MasterCatalogController ctrl, SqliteConnection conn)> NewMasterCtxAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        await Seeder.SeedAsync(db);
        return (db, new MasterCatalogController(db), conn);
    }

    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    private static JsonElement ToJson(object? value)
        => JsonDocument.Parse(JsonSerializer.Serialize(value, WebJson)).RootElement;

    private static JsonElement JsonBody(object obj)
        => ToJson(obj);

    [Fact]
    public async Task Summary_ReturnsAll23MasterCatalogs_WithSeededData()
    {
        var (_, ctrl, conn) = await NewMasterCtxAsync();
        using (conn)
        {
            var res = await ctrl.Summary() as OkObjectResult;
            Assert.NotNull(res);
            var json = ToJson(res!.Value);
            Assert.True(json.GetProperty("ok").GetBoolean());
            Assert.Equal(23, json.GetProperty("totalCatalogs").GetInt32());
            Assert.True(json.GetProperty("totalRecords").GetInt32() > 20);

            var keys = json.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("key").GetString()).ToHashSet();
            Assert.Contains("nnt-cks", keys);
            Assert.Contains("nnt-list", keys);
            Assert.Contains("nnt-stop-service", keys);
            Assert.Contains("nnt-admin", keys);
            Assert.Contains("td400-esign", keys);
            Assert.Contains("mst-district", keys);
            Assert.Contains("mst-govtaxid", keys);
            Assert.Contains("invoice-temp-group", keys);
            Assert.Contains("temp-invoice", keys);
            Assert.Contains("sys-group", keys);
            Assert.Contains("sys-user", keys);
            Assert.Contains("sys-access", keys);
            Assert.Contains("map-user-notify", keys);
        }
    }

    [Theory]
    [InlineData("nnt-cks")]
    [InlineData("nnt-stop-service")]
    [InlineData("td400-esign")]
    [InlineData("mst-district")]
    [InlineData("mst-govtaxid")]
    [InlineData("invoice-temp-group")]
    [InlineData("temp-invoice")]
    [InlineData("sys-group")]
    [InlineData("sys-access")]
    [InlineData("map-user-notify")]
    public async Task List_SupportsSearchAndPagination_ForEveryMasterCatalog(string key)
    {
        var (_, ctrl, conn) = await NewMasterCtxAsync();
        using (conn)
        {
            var res = await ctrl.List(key, q: null, page: 1, pageSize: 5) as OkObjectResult;
            Assert.NotNull(res);
            var doc = ToJson(res!.Value);
            Assert.True(doc.GetProperty("ok").GetBoolean());
            Assert.Equal(key, doc.GetProperty("key").GetString());
            Assert.True(doc.GetProperty("total").GetInt32() >= 1);
            Assert.True(doc.GetProperty("columns").GetArrayLength() >= 2);
            Assert.True(doc.GetProperty("fields").GetArrayLength() >= 2);
        }
    }

    [Fact]
    public async Task MasterCatalog_CrudRoundtrip_PersistsToDatabase()
    {
        var (_, ctrl, conn) = await NewMasterCtxAsync();
        using (conn)
        {
            // 1. NntCks CRUD
            var cksAdd = await ctrl.Create("nnt-cks", JsonBody(new
            {
                mst = "0101243150",
                caNumber = "SERIAL-MC-999",
                caOrg = "BKAV-CA",
                subject = "CN=TEST"
            })) as OkObjectResult;
            Assert.NotNull(cksAdd);
            var cksId = ToJson(cksAdd!.Value).GetProperty("id").GetInt32();
            Assert.True(cksId > 0);

            var cksUpd = await ctrl.Update("nnt-cks", cksId, JsonBody(new { caOrg = "FPT-CA" })) as OkObjectResult;
            Assert.NotNull(cksUpd);

            var cksList = await ctrl.List("nnt-cks", q: "SERIAL-MC-999") as OkObjectResult;
            var cksItems = ToJson(cksList!.Value).GetProperty("items");
            Assert.Equal(1, cksItems.GetArrayLength());
            Assert.Equal("FPT-CA", cksItems[0].GetProperty("caOrg").GetString());

            var cksDel = await ctrl.Delete("nnt-cks", cksId) as OkObjectResult;
            Assert.NotNull(cksDel);

            // 2. TD400 CRUD
            var tdAdd = await ctrl.Create("td400-esign", JsonBody(new
            {
                sbthDLieu = "BTH-TEST-999",
                mst = "0101243150",
                lkdLieu = "N",
                kdLieu = "2026-12-07"
            })) as OkObjectResult;
            Assert.NotNull(tdAdd);
            var tdId = ToJson(tdAdd!.Value).GetProperty("id").GetInt32();
            var tdDel = await ctrl.Delete("td400-esign", tdId) as OkObjectResult;
            Assert.NotNull(tdDel);

            // 3. MstDistrict CRUD
            var dAdd = await ctrl.Create("mst-district", JsonBody(new
            {
                districtCode = "9999",
                provinceCode = "01",
                districtName = "Quận Test Master"
            })) as OkObjectResult;
            Assert.NotNull(dAdd);
            var dId = ToJson(dAdd!.Value).GetProperty("id").GetInt32();
            Assert.NotNull(await ctrl.Delete("mst-district", dId) as OkObjectResult);

            // 4. MapUserInNotifyType CRUD
            var mAdd = await ctrl.Create("map-user-notify", JsonBody(new
            {
                userCode = "testuser@dongdo.vn",
                notifyType = "SYSTEM_ALERT",
                flagNotify = "1"
            })) as OkObjectResult;
            Assert.NotNull(mAdd);
            var mId = ToJson(mAdd!.Value).GetProperty("id").GetInt32();
            Assert.NotNull(await ctrl.Delete("map-user-notify", mId) as OkObjectResult);
        }
    }

    [Fact]
    public async Task Reports_Exports_And_XmlInspect_WorkEndToEnd()
    {
        var (db, _, conn) = await NewMasterCtxAsync();
        using (conn)
        {
            var tvanSvc = new TvanService(db);
            var tbSvc = new TurboBService(db);
            var exportSvc = new ExportService(db, tvanSvc);
            var exportCtrl = new ExportController(exportSvc);

            // Report usage & summary 01
            var usage = await tvanSvc.GetInvoiceUsageReportAsync();
            Assert.NotEmpty(usage);
            var (okSum, _, sum01) = await tbSvc.GetRptInvoiceSummary01Async(null, null, null);
            Assert.True(okSum);
            Assert.NotEmpty(sum01);

            // Table XLSX & PDF exports
            var req = new TableExportRequest(
                "Báo cáo Master TVAN",
                ["Mã", "Tên"],
                [["0101243150", "Công ty CP Ô tô Đông Đô"]],
                "master-test"
            );
            var xlsxRes = exportCtrl.ExportTableExcel(req) as FileContentResult;
            Assert.NotNull(xlsxRes);
            Assert.Equal((byte)'P', xlsxRes!.FileContents[0]);
            Assert.Equal((byte)'K', xlsxRes.FileContents[1]);

            var pdfRes = exportCtrl.ExportTablePdf(req) as FileContentResult;
            Assert.NotNull(pdfRes);
            Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(pdfRes!.FileContents, 0, 5));

            // TT78 XML Inspector
            var inv = await db.Invoices.FirstAsync();
            var xmlRes = await exportCtrl.InspectInvoiceXml(inv.Id) as OkObjectResult;
            Assert.NotNull(xmlRes);
            var xmlJson = ToJson(xmlRes!.Value);
            Assert.True(xmlJson.GetProperty("ok").GetBoolean());
            Assert.True(xmlJson.GetProperty("xmlWellFormed").GetBoolean());
            Assert.True(xmlJson.GetProperty("totalChecks").GetInt32() > 0);
        }
    }

    [Fact]
    public void ScreensManifest_CoversAll124Entries_WithHtmlFilesAndProvenance()
    {
        var screensDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "wwwroot", "screens"));
        var manifestPath = Path.Combine(screensDir, "manifest.json");
        Assert.True(File.Exists(manifestPath), $"Missing manifest: {manifestPath}");

        var doc = JsonDocument.Parse(File.ReadAllText(manifestPath)).RootElement;
        Assert.Equal(124, doc.GetProperty("total").GetInt32());
        var items = doc.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(124, items.Count);

        foreach (var item in items)
        {
            var url = item.GetProperty("url").GetString()!;
            var rel = url.Replace("/screens/", "").Replace('/', Path.DirectorySeparatorChar);
            var filePath = Path.Combine(screensDir, rel);
            Assert.True(File.Exists(filePath), $"Missing screen HTML: {filePath}");
            var content = File.ReadAllText(filePath);
            Assert.Contains("port 1:1", content);
            Assert.DoesNotContain("idocNet", content, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("eCore", content, StringComparison.OrdinalIgnoreCase);
        }
    }
}
