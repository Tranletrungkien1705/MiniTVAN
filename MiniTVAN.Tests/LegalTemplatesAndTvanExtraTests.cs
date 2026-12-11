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
/// Kiểm thử toàn diện 4 mẫu văn bản pháp lý chính thức TT78/TT32 (/api/v1/legal-templates),
/// 5 phân hệ TVAN Core &amp; ToolGenNetWork (/api/v1/tvan-extra/*), và kiểm định vệ sinh mã nguồn.
/// </summary>
public class LegalTemplatesAndTvanExtraTests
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
    public async Task LegalTemplates_List_All4PdfAndDocx_And_404OnInvalidCode()
    {
        var (db, conn) = await NewSeededDbAsync();
        using (conn)
        {
            var legalSvc = new LegalDocsService(db);
            var ctrl = new LegalTemplatesController(legalSvc);
            AttachHttp(ctrl);

            // 1. GET /api/v1/legal-templates returns all 4 official TT78/TT32 templates
            var listRes = ctrl.ListTemplates() as OkObjectResult;
            Assert.NotNull(listRes);
            var listJson = ToJson(listRes!.Value);
            Assert.True(listJson.GetProperty("ok").GetBoolean());
            Assert.Equal(4, listJson.GetProperty("total").GetInt32());

            var items = listJson.GetProperty("items").EnumerateArray().ToList();
            var expectedCodes = new[]
            {
                "MauBienBanDieuChinhHoaDon",
                "MauBienBanHuyHoaDon",
                "MauBienBanThayTheHoaDon",
                "QDSuDungHDDT"
            };
            foreach (var code in expectedCodes)
            {
                var found = items.FirstOrDefault(x => x.GetProperty("code").GetString() == code);
                Assert.Equal(JsonValueKind.Object, found.ValueKind);
                Assert.False(string.IsNullOrWhiteSpace(found.GetProperty("name").GetString()));
                Assert.False(string.IsNullOrWhiteSpace(found.GetProperty("decreeRef").GetString()));
                Assert.False(string.IsNullOrWhiteSpace(found.GetProperty("description").GetString()));
                Assert.Equal($"/api/v1/legal-templates/{code}/pdf", found.GetProperty("pdfUrl").GetString());
                Assert.Equal($"/api/v1/legal-templates/{code}/docx", found.GetProperty("docxUrl").GetString());
                Assert.True(found.GetProperty("fields").GetArrayLength() >= 6);
            }

            // 2. All 4 codes produce valid A4 Unicode PDF (%PDF-, > 1KB) & valid OOXML .docx (PK zip + XML + Vietnamese)
            foreach (var code in expectedCodes)
            {
                var pdfRes = await ctrl.GetTemplatePdf(
                    code,
                    sellerName: "Công ty Cổ phần Thương mại Hoàng Gia Việt Nam",
                    sellerTaxCode: "0108765432",
                    buyerName: "Công ty TNHH Thiết bị Y tế An Khang",
                    buyerTaxCode: "0319876543",
                    invoiceSymbol: "1C26THG",
                    invoiceNo: "00000888",
                    invoiceDate: "20/06/2026",
                    reason: "Điều chỉnh đơn giá theo phụ lục hợp đồng",
                    decisionNo: "QĐ-88/2026",
                    inline: true) as FileContentResult;

                Assert.NotNull(pdfRes);
                Assert.Equal("application/pdf", pdfRes!.ContentType);
                Assert.True(pdfRes.FileContents.Length > 1024, $"{code} PDF must be > 1KB");
                Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdfRes.FileContents, 0, 5));

                var docxRes = await ctrl.GetTemplateDocx(
                    code,
                    sellerName: "Công ty Cổ phần Thương mại Hoàng Gia Việt Nam",
                    sellerTaxCode: "0108765432",
                    buyerName: "Công ty TNHH Thiết bị Y tế An Khang",
                    buyerTaxCode: "0319876543",
                    invoiceSymbol: "1C26THG",
                    invoiceNo: "00000888",
                    invoiceDate: "20/06/2026",
                    reason: "Điều chỉnh đơn giá theo phụ lục hợp đồng",
                    decisionNo: "QĐ-88/2026") as FileContentResult;

                Assert.NotNull(docxRes);
                Assert.Equal("application/vnd.openxmlformats-officedocument.wordprocessingml.document", docxRes!.ContentType);
                Assert.True(docxRes.FileContents.Length > 1024, $"{code} DOCX must be > 1KB");
                Assert.Equal((byte)'P', docxRes.FileContents[0]);
                Assert.Equal((byte)'K', docxRes.FileContents[1]);

                using var ms = new MemoryStream(docxRes.FileContents);
                using var zip = new ZipArchive(ms, ZipArchiveMode.Read);
                Assert.NotNull(zip.GetEntry("[Content_Types].xml"));
                Assert.NotNull(zip.GetEntry("_rels/.rels"));
                Assert.NotNull(zip.GetEntry("word/_rels/document.xml.rels"));
                var docEntry = zip.GetEntry("word/document.xml");
                Assert.NotNull(docEntry);

                using var sr = new StreamReader(docEntry!.Open(), Encoding.UTF8);
                var xmlText = await sr.ReadToEndAsync();
                var xdoc = XDocument.Parse(xmlText);
                Assert.NotNull(xdoc.Root);
                Assert.Contains("CỘNG HÒA XÃ HỘI CHỦ NGHĨA VIỆT NAM", xmlText);
                Assert.Contains("Công ty Cổ phần Thương mại Hoàng Gia Việt Nam", xmlText);
                Assert.Contains("0108765432", xmlText);
                Assert.DoesNotContain("idocNet", xmlText, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("eCore", xmlText, StringComparison.OrdinalIgnoreCase);
            }

            // 3. Invalid code returns 404 NotFound
            Assert.IsType<NotFoundObjectResult>(await ctrl.GetTemplatePdf("MauKhongTonTai"));
            Assert.IsType<NotFoundObjectResult>(await ctrl.GetTemplateDocx("MauKhongTonTai"));
        }
    }

    [Fact]
    public async Task TvanExtra_All5Endpoints_CrudAndAutoProvision_WorkEndToEnd()
    {
        var (db, conn) = await NewSeededDbAsync();
        using (conn)
        {
            var tvanSvc = new TvanService(db);
            var netSvc = new NetworkProvisioningService(db);
            var extSvc = new TvanExtendedService(db, tvanSvc);
            var ctrl = new TvanExtraController(db, netSvc, extSvc);
            AttachHttp(ctrl);

            // 1. /api/v1/tvan-extra/mst-org-cks (GET + POST + PUT + DELETE)
            var cksCreate = await ctrl.CreateOrgCks(new TvanExtraController.ExtraOrgCksReq(
                Mst: "0101243150",
                CaNumber: "5401EXTRA2026001",
                CaOrg: "Viettel-CA",
                Subject: "CN=Đông Đô Extra Test")) as OkObjectResult;
            Assert.NotNull(cksCreate);
            var cksId = ToJson(cksCreate!.Value).GetProperty("item").GetProperty("id").GetInt32();

            var cksList = await ctrl.ListOrgCks(q: "5401EXTRA2026001") as OkObjectResult;
            Assert.NotNull(cksList);
            Assert.Equal(1, ToJson(cksList!.Value).GetProperty("total").GetInt32());

            var cksUpd = await ctrl.UpdateOrgCks(cksId, new TvanExtraController.ExtraOrgCksReq(CaOrg: "VNPT-CA", FlagActive: "1")) as OkObjectResult;
            Assert.NotNull(cksUpd);
            Assert.Equal("VNPT-CA", ToJson(cksUpd!.Value).GetProperty("item").GetProperty("caOrg").GetString());

            Assert.IsType<OkObjectResult>(await ctrl.DeleteOrgCks(cksId));

            // 2. /api/v1/tvan-extra/log-nktn (GET + POST + PUT + DELETE)
            var logCreate = await ctrl.CreateLogNktn(new LogTctTransaction
            {
                MessageRefCode = "NKTN-EXTRA-001",
                MessageAction = "SEND_TT78",
                MSTSeller = "0101243150",
                InvoiceCode = "INV202600001",
                TypeCode = "200",
                MessageStatus = "SENT",
                MessageResult = "Đang gửi CQT"
            }) as OkObjectResult;
            Assert.NotNull(logCreate);
            var logId = ToJson(logCreate!.Value).GetProperty("item").GetProperty("id").GetInt32();

            var logList = await ctrl.ListLogNktn(q: "NKTN-EXTRA-001") as OkObjectResult;
            Assert.NotNull(logList);
            Assert.Equal(1, ToJson(logList!.Value).GetProperty("total").GetInt32());

            var logUpd = await ctrl.UpdateLogNktn(logId, new LogTctTransaction { MessageStatus = "ACCEPTED", MessageResult = "202 - CQT đã cấp mã" }) as OkObjectResult;
            Assert.NotNull(logUpd);
            Assert.Equal("ACCEPTED", ToJson(logUpd!.Value).GetProperty("item").GetProperty("messageStatus").GetString());

            Assert.IsType<OkObjectResult>(await ctrl.DeleteLogNktn(logId));

            // 3. /api/v1/tvan-extra/osefy-tvan (GET seeded + POST + PUT + test-sync + DELETE)
            var efySeeded = await ctrl.ListOsEfyTvan() as OkObjectResult;
            Assert.NotNull(efySeeded);
            Assert.True(ToJson(efySeeded!.Value).GetProperty("total").GetInt32() >= 3);

            var efyCreate = await ctrl.CreateOsEfyTvan(new TvanExtraController.ExtraOsEfyReq(
                ConfigCode: "OSEFY_EXTRA_TEST",
                SystemName: "Cổng Trung gian TVAN Miền Nam",
                ProviderCode: "OSEFYTVAN",
                MstTvan: "0309888777",
                EndpointUrl: "https://tvan-mn.vinatvan.vn/api/v2/tt78",
                TimeoutSeconds: 45,
                RetryCount: 4)) as OkObjectResult;
            Assert.NotNull(efyCreate);
            var efyId = ToJson(efyCreate!.Value).GetProperty("item").GetProperty("id").GetInt32();

            var efyUpd = await ctrl.UpdateOsEfyTvan(efyId, new TvanExtraController.ExtraOsEfyReq(TimeoutSeconds: 60, Remark: "Đã nâng timeout")) as OkObjectResult;
            Assert.NotNull(efyUpd);
            Assert.Equal(60, ToJson(efyUpd!.Value).GetProperty("item").GetProperty("timeoutSeconds").GetInt32());

            var efyTest = await ctrl.TestSyncOsEfyTvan(efyId) as OkObjectResult;
            Assert.NotNull(efyTest);
            Assert.True(ToJson(efyTest!.Value).GetProperty("ok").GetBoolean());

            Assert.IsType<OkObjectResult>(await ctrl.DeleteOsEfyTvan(efyId));

            // 4. /api/v1/tvan-extra/mst-tvan-integ (GET + POST + PUT + DELETE)
            var integCreate = await ctrl.CreateTvanInteg(new MstTvanInteg
            {
                OrgCode = "0317776655",
                NetworkID = "NET0001",
                IntegrationMode = "TCT_HILO_2.1.0",
                EndpointUrl = "https://tvandemo.hilo.com.vn/api/v2/tt78"
            }) as OkObjectResult;
            Assert.NotNull(integCreate);
            var integId = ToJson(integCreate!.Value).GetProperty("item").GetProperty("id").GetInt32();

            var integList = await ctrl.ListTvanInteg(q: "0317776655") as OkObjectResult;
            Assert.NotNull(integList);
            Assert.Equal(1, ToJson(integList!.Value).GetProperty("total").GetInt32());

            var integUpd = await ctrl.UpdateTvanInteg(integId, new MstTvanInteg { IntegrationMode = "TCT_VINATVAN_DIRECT" }) as OkObjectResult;
            Assert.NotNull(integUpd);
            Assert.Equal("TCT_VINATVAN_DIRECT", ToJson(integUpd!.Value).GetProperty("item").GetProperty("integrationMode").GetString());

            Assert.IsType<OkObjectResult>(await ctrl.DeleteTvanInteg(integId));

            // 5. /api/v1/tvan-extra/gen-network (POST auto-provision + GET list)
            var provRes = await ctrl.ProvisionNetwork(new GenNetworkReq(
                Mst: "0318889991",
                OrgName: "Công ty Cổ phần Logistics Biển Đông",
                Email: "admin@biendonglogistics.vn",
                SolutionCode: "HDDT",
                PackageCode: "TVAN_PRO_2000",
                LicenseQty: 2000)) as OkObjectResult;
            Assert.NotNull(provRes);
            var provJson = ToJson(provRes!.Value);
            Assert.True(provJson.GetProperty("ok").GetBoolean());

            var genNetId = provJson.GetProperty("networkId").GetString()!;
            Assert.False(string.IsNullOrWhiteSpace(genNetId));
            Assert.Equal("SLN_HDDT_0318889991", provJson.GetProperty("orgId").GetString());
            Assert.True(provJson.GetProperty("dbConfig").GetProperty("schemaInitialized").GetBoolean());
            Assert.Equal("admin@biendonglogistics.vn", provJson.GetProperty("adminUser").GetString());
            Assert.Equal(JsonValueKind.Object, provJson.GetProperty("cks").ValueKind);
            Assert.False(string.IsNullOrWhiteSpace(provJson.GetProperty("cks").GetProperty("caNumber").GetString()));

            var listNetRes = await ctrl.ListProvisionedNetworks(q: "0318889991") as OkObjectResult;
            Assert.NotNull(listNetRes);
            var listNetJson = ToJson(listNetRes!.Value);
            Assert.True(listNetJson.GetProperty("total").GetInt32() >= 1);
            Assert.Contains(listNetJson.GetProperty("items").EnumerateArray(), x => x.GetProperty("networkID").GetString() == genNetId);
        }
    }

    [Fact]
    public void ClientApp_ZeroCkFinder_ZeroBrandLeaks_InNewAndManifestFiles()
    {
        var repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        var filesToCheck = new[]
        {
            Path.Combine(repoRoot, "clientapp", "src", "data", "screensManifest.js"),
            Path.Combine(repoRoot, "clientapp", "src", "pages", "LegalDocsPage.jsx"),
            Path.Combine(repoRoot, "clientapp", "src", "pages", "NetworkProvisioningPage.jsx"),
            Path.Combine(repoRoot, "Controllers", "LegalTemplatesController.cs"),
            Path.Combine(repoRoot, "Controllers", "TvanExtraController.cs"),
            Path.Combine(repoRoot, "Services", "LegalDocsService.cs")
        };

        foreach (var path in filesToCheck)
        {
            var text = File.ReadAllText(path);
            Assert.DoesNotContain("CKFinder", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("idocNet", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("eCore", text, StringComparison.OrdinalIgnoreCase);
        }
    }
}
