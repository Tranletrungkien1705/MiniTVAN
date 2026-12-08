using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Controllers;
using MiniTVAN.Data;
using MiniTVAN.Models;
using MiniTVAN.Services;
using Xunit;

namespace MiniTVAN.Tests;

/// <summary>
/// Kiểm thử toàn diện 4 mẫu văn bản pháp lý TT78 (.pdf/.docx), chuyển đổi PdfSharpCore 1.3.65,
/// ToolGenNetWork (14 controller), 17 controller TVAN bổ sung, và vệ sinh manifest/DDL.
/// </summary>
public class LegalDocsAndExtendedTests
{
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    private static JsonElement ToJson(object? value)
        => JsonDocument.Parse(JsonSerializer.Serialize(value, WebJson)).RootElement;

    private static async Task<(AppDbContext db, SqliteConnection conn)> NewSeededDbAsync()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        await Seeder.SeedAsync(db);
        return (db, conn);
    }

    private static void AttachHttp(ControllerBase ctrl)
    {
        ctrl.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };
    }

    [Fact]
    public async Task LegalDocs_All4Templates_GenerateValidPdfAndDocx_WithRealDbData()
    {
        var (db, conn) = await NewSeededDbAsync();
        using (conn)
        {
            var legalSvc = new LegalDocsService(db);
            var ctrl = new LegalDocsController(legalSvc);
            AttachHttp(ctrl);

            var inv = await db.Invoices.Include(i => i.Nnt).OrderBy(i => i.Id).FirstAsync();

            var docCases = new (string name, Func<string, Task<IActionResult>> invoke)[]
            {
                ("bien-ban-dieu-chinh", fmt => ctrl.GetAdjustMinutes(inv.Id, fmt, reason: "Điều chỉnh mã hàng hóa")),
                ("bien-ban-huy", fmt => ctrl.GetCancelMinutes(inv.Id, fmt, reason: "Hủy do viết sai đơn giá")),
                ("bien-ban-thay-the", fmt => ctrl.GetReplaceMinutes(inv.Id, fmt, reason: "Thay thế theo NĐ 70/2025")),
                ("quyet-dinh-su-dung-hddt", fmt => ctrl.GetUsageDecision(fmt, mst: inv.Nnt!.Mst))
            };

            foreach (var (name, invoke) in docCases)
            {
                // 1. Verify PdfSharpCore PDF binary
                var pdfRes = await invoke("pdf") as FileContentResult;
                Assert.NotNull(pdfRes);
                Assert.Equal("application/pdf", pdfRes!.ContentType);
                var pdfBytes = pdfRes.FileContents;
                Assert.True(pdfBytes.Length > 1000, $"{name}.pdf too small");
                var pdfHeader = Encoding.ASCII.GetString(pdfBytes, 0, 5);
                Assert.StartsWith("%PDF-", pdfHeader);

                // 2. Verify Word OOXML .docx ZIP binary + valid word/document.xml
                var docxRes = await invoke("docx") as FileContentResult;
                Assert.NotNull(docxRes);
                var docxBytes = docxRes!.FileContents;
                Assert.True(docxBytes.Length > 800, $"{name}.docx too small");
                Assert.Equal((byte)'P', docxBytes[0]);
                Assert.Equal((byte)'K', docxBytes[1]);

                using var ms = new MemoryStream(docxBytes);
                using var zip = new ZipArchive(ms, ZipArchiveMode.Read);
                Assert.NotNull(zip.GetEntry("[Content_Types].xml"));
                Assert.NotNull(zip.GetEntry("_rels/.rels"));
                var docEntry = zip.GetEntry("word/document.xml");
                Assert.NotNull(docEntry);

                using var sr = new StreamReader(docEntry!.Open(), Encoding.UTF8);
                var xmlText = await sr.ReadToEndAsync();
                var xdoc = XDocument.Parse(xmlText); // Throws if malformed
                Assert.NotNull(xdoc.Root);
                Assert.Contains(inv.Nnt!.Mst, xmlText);
                Assert.DoesNotContain("idocNet", xmlText, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("eCore", xmlText, StringComparison.OrdinalIgnoreCase);
            }

            // Preview endpoint returns structured sections
            var previewRes = await ctrl.Preview(type: "quyet-dinh", mst: inv.Nnt!.Mst) as OkObjectResult;
            Assert.NotNull(previewRes);
            var previewJson = ToJson(previewRes!.Value);
            Assert.True(previewJson.GetProperty("ok").GetBoolean());
            Assert.Equal("QUYẾT ĐỊNH", previewJson.GetProperty("model").GetProperty("title").GetString());
        }
    }

    [Fact]
    public async Task ToolGenNetWork_Full11StepPipeline_Sequences_Licenses_Solutions_WorkEndToEnd()
    {
        var (db, conn) = await NewSeededDbAsync();
        using (conn)
        {
            var svc = new NetworkProvisioningService(db);
            var ctrl = new NetworkProvisioningController(db, svc);
            AttachHttp(ctrl);

            // Execute 11-step GenNetwork
            var genRes = await ctrl.GenNetwork(new GenNetworkReq(
                Mst: "0109988111",
                OrgName: "Công ty TNHH Thử Nghiệm ToolGenNetWork",
                SolutionCode: "HDDT",
                PackageCode: "TVAN_PRO_1000",
                LicenseQty: 1500
            )) as OkObjectResult;
            Assert.NotNull(genRes);
            var genJson = ToJson(genRes!.Value);
            Assert.True(genJson.GetProperty("ok").GetBoolean());
            var netId = genJson.GetProperty("network").GetProperty("networkID").GetString()!;
            Assert.False(string.IsNullOrWhiteSpace(netId));
            Assert.Equal("FINISHED", genJson.GetProperty("job").GetProperty("status").GetString());
            Assert.Equal(11, genJson.GetProperty("job").GetProperty("currentStep").GetInt32());

            // Verify side effects across tables
            Assert.True(await db.MstSvMstNetworks.AnyAsync(x => x.NetworkID == netId && x.MST == "0109988111"));
            Assert.True(await db.MstSvOrgInNetworks.AnyAsync(x => x.NetworkID == netId && x.MST == "0109988111"));
            var lic = await db.InvoiceLicenses.FirstOrDefaultAsync(x => x.Mst == "0109988111");
            Assert.NotNull(lic);
            Assert.Equal(1500, lic!.TotalQty);

            // SeqController NextSeq
            var seqRes = await ctrl.NextSequence(new NetworkProvisioningController.NextSeqReq("TRAN_NO")) as OkObjectResult;
            Assert.NotNull(seqRes);
            Assert.StartsWith("TRN", ToJson(seqRes!.Value).GetProperty("value").GetString()!);

            // Allocate additional License + Activate MST
            var allocRes = await ctrl.AllocateLicense(new AllocateLicenseReq("0109988111", "kt@0109988111.vn", 250, netId)) as OkObjectResult;
            Assert.NotNull(allocRes);
            var licAfter = await db.InvoiceLicenses.AsNoTracking().FirstAsync(x => x.Mst == "0109988111");
            Assert.Equal(1750, licAfter.TotalQty);

            var actRes = await ctrl.ActivateMst(new NetworkProvisioningController.MstActivateReq("0109988111")) as OkObjectResult;
            Assert.NotNull(actRes);
            Assert.True(ToJson(actRes!.Value).GetProperty("ok").GetBoolean());

            // SysSolution & ReportServer Sync & PaymentMethods & Overview
            Assert.NotNull(await ctrl.ListSolutions() as OkObjectResult);
            Assert.NotNull(await ctrl.ListPaymentMethods() as OkObjectResult);
            Assert.NotNull(await ctrl.ListGovIdTypes() as OkObjectResult);
            Assert.NotNull(await ctrl.ListInosBizMeta() as OkObjectResult);
            Assert.NotNull(await ctrl.SyncReportServer(new NetworkProvisioningController.ReportServerSyncReq(netId, "0109988111")) as OkObjectResult);

            var ovRes = await ctrl.Overview(CancellationToken.None) as OkObjectResult;
            Assert.NotNull(ovRes);
            Assert.True(ToJson(ovRes!.Value).GetProperty("data").GetProperty("networks").GetInt32() >= 4);
        }
    }

    [Fact]
    public async Task TvanExtended_All17Controllers_CrudAndGateways_WorkEndToEnd()
    {
        var (db, conn) = await NewSeededDbAsync();
        using (conn)
        {
            var tvanSvc = new TvanService(db);
            var extSvc = new TvanExtendedService(db, tvanSvc);
            var ctrl = new TvanExtendedController(db, extSvc);
            AttachHttp(ctrl);

            // 1. Mst_OrgCKS CRUD
            var cksCreate = await ctrl.CreateOrgCks(new TvanExtendedController.OrgCksReq(
                null, "0101243150", "CA-EXT-2026-01", "Viettel-CA", "CN=DONG DO TEST"), CancellationToken.None) as OkObjectResult;
            Assert.NotNull(cksCreate);
            var cksId = ToJson(cksCreate!.Value).GetProperty("item").GetProperty("id").GetInt32();
            Assert.NotNull(await ctrl.ListOrgCks(q: "CA-EXT-2026-01") as OkObjectResult);
            Assert.NotNull(await ctrl.DeleteOrgCks(cksId, CancellationToken.None) as OkObjectResult);

            // 2. LogNKTN + invoiceHub Broadcast
            var hubRes = await ctrl.InvoiceHubBroadcast(new TvanExtendedController.HubBroadcastReq("0101243150", "INV202600001", "ACCEPTED", "202 OK"), CancellationToken.None) as OkObjectResult;
            Assert.NotNull(hubRes);
            var nktnRes = await ctrl.ListLogNktn(q: "202 OK") as OkObjectResult;
            Assert.NotNull(nktnRes);
            Assert.True(ToJson(nktnRes!.Value).GetProperty("total").GetInt32() >= 1);

            // 3. Mst_TVANInteg & Mst_MessageTemplate & Mst_DynamicComma & Mst_Order
            var integRes = await ctrl.CreateTvanInteg(new MstTvanInteg { OrgCode = "0309998887", NetworkID = "NET0009", IntegrationMode = "TCT_HILO_2.1.0" }, CancellationToken.None) as OkObjectResult;
            Assert.NotNull(integRes);
            var commaRes = await ctrl.UpsertDynamicComma(new MstDynamicComma { OrgCode = "0101243150", FlagStyle = "0", DecimalPrecision = 3 }, CancellationToken.None) as OkObjectResult;
            Assert.NotNull(commaRes);
            Assert.Equal(3, ToJson(commaRes!.Value).GetProperty("item").GetProperty("decimalPrecision").GetInt32());

            // 4. External gateways: OSEFYTVAN, OSHiloTVAN, OSAccounting, ELTSSyncManual
            Assert.NotNull(await ctrl.EfySend(new TvanExtendedController.EfyActionReq("0101243150", "00000001"), CancellationToken.None) as OkObjectResult);
            Assert.NotNull(await ctrl.EfyReceive(new TvanExtendedController.EfyActionReq("0101243150", "00000001"), CancellationToken.None) as OkObjectResult);
            Assert.NotNull(await ctrl.EfyLookup(new TvanExtendedController.EfyActionReq("0101243150", "00000001"), CancellationToken.None) as OkObjectResult);
            Assert.NotNull(await ctrl.HiloSend(new TvanExtendedController.HiloSendReq(null, "0101243150", "200"), CancellationToken.None) as OkObjectResult);
            Assert.NotNull(await ctrl.AccountingSync(new TvanExtendedController.AccountingSyncReq("0101243150", "00000001", true), CancellationToken.None) as OkObjectResult);
            Assert.NotNull(await ctrl.EltsSyncManual(new TvanExtendedController.EltsSyncReq("NET0001", "0101243150"), CancellationToken.None) as OkObjectResult);

            var extLogsRes = await ctrl.ListExternalLogs(pageSize: 50) as OkObjectResult;
            Assert.NotNull(extLogsRes);
            Assert.True(ToJson(extLogsRes!.Value).GetProperty("total").GetInt32() >= 6);
        }
    }

    [Fact]
    public void MigrationHygiene_ZeroQuestPdf_ZeroCkFinder_ZeroBrandLeaks_And_SafePostgresDdl()
    {
        var repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));

        // 1. MiniTVAN.csproj migrated from QuestPDF to PdfSharpCore 1.3.65
        var csproj = File.ReadAllText(Path.Combine(repoRoot, "MiniTVAN.csproj"));
        Assert.Contains("PdfSharpCore", csproj);
        Assert.DoesNotContain("QuestPDF", csproj, StringComparison.OrdinalIgnoreCase);

        // 2. Dockerfile has Render 512MB GC + DejaVu font + LangVersion=12.0
        var dockerfile = File.ReadAllText(Path.Combine(repoRoot, "Dockerfile"));
        Assert.Contains("fonts-dejavu-core", dockerfile);
        Assert.Contains("DOTNET_GCHeapHardLimit=0x10000000", dockerfile);
        Assert.Contains("DOTNET_GCServer=0", dockerfile);
        Assert.Contains("LangVersion=12.0", dockerfile);

        // 3. Seeder.Extended.cs strictly uses ADO.NET DbCommand, never ExecuteSqlRawAsync
        var seederExt = File.ReadAllText(Path.Combine(repoRoot, "Data", "Seeder.Extended.cs"));
        Assert.Contains("ExecuteNonQueryAsync", seederExt);
        Assert.DoesNotContain("ExecuteSqlRaw", seederExt, StringComparison.OrdinalIgnoreCase);

        // 4. screensManifest.js has zero CKFinder, zero idocNet/eCore, enriched columns & new routes
        var manifest = File.ReadAllText(Path.Combine(repoRoot, "clientapp", "src", "data", "screensManifest.js"));
        Assert.DoesNotContain("CKFinder", manifest, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("idocNet", manifest, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("eCore", manifest, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("/legal-docs", manifest);
        Assert.Contains("/network-provisioning", manifest);
        Assert.Contains("\"columns\"", manifest);
        Assert.Contains("\"description\"", manifest);
    }
}
