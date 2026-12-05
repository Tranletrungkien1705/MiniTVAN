using Microsoft.AspNetCore.Mvc;
using MiniTVAN.Models;
using MiniTVAN.Services;

namespace MiniTVAN.Controllers;

// 1-4. Port 1:1 Register/SendMail.cshtml, SendMailActive.cshtml, SendMailIsDelete.cshtml, SendMailRegister.cshtml — Email_BatchSendEmail
public class RegisterSendMailWave5Controller(ITurboBWave5Service w5, ITvanService tvan) : Controller
{
    private async Task PrepareSendMailViewBagAsync(string templateType, string? q = null, string? mst = null)
    {
        var (items, total) = await w5.SearchSendMailLogsAsync(templateType, mst, null, q, 1, 20);
        ViewBag.Logs = items;
        ViewBag.Total = total;
        ViewBag.Nnts = await tvan.NntsAsync();
        ViewBag.Q = q ?? "";
        ViewBag.Mst = mst ?? "";
        ViewBag.TemplateType = templateType;
    }

    [HttpGet("/Register/SendMail")]
    public async Task<IActionResult> SendMail(string? q = null, string? mst = null)
    {
        await PrepareSendMailViewBagAsync("INVOICE_GUIDE", q, mst);
        var logs = ViewBag.Logs as List<SendMailTemplateLog>;
        return View("~/Views/Register/SendMail.cshtml", logs?.FirstOrDefault() ?? new SendMailTemplateLog { TemplateType = "INVOICE_GUIDE" });
    }

    [HttpGet("/Register/SendMailActive")]
    public async Task<IActionResult> SendMailActive(string? q = null, string? mst = null)
    {
        await PrepareSendMailViewBagAsync("ACCOUNT_ACTIVE", q, mst);
        var logs = ViewBag.Logs as List<SendMailTemplateLog>;
        return View("~/Views/Register/SendMailActive.cshtml", logs?.FirstOrDefault() ?? new SendMailTemplateLog { TemplateType = "ACCOUNT_ACTIVE" });
    }

    [HttpGet("/Register/SendMailIsDelete")]
    public async Task<IActionResult> SendMailIsDelete(string? q = null, string? mst = null)
    {
        await PrepareSendMailViewBagAsync("INVOICE_DELETED", q, mst);
        var logs = ViewBag.Logs as List<SendMailTemplateLog>;
        return View("~/Views/Register/SendMailIsDelete.cshtml", logs?.FirstOrDefault() ?? new SendMailTemplateLog { TemplateType = "INVOICE_DELETED" });
    }

    [HttpGet("/Register/SendMailRegister")]
    public async Task<IActionResult> SendMailRegister(string? q = null, string? mst = null)
    {
        await PrepareSendMailViewBagAsync("REGISTER_ORDER", q, mst);
        var logs = ViewBag.Logs as List<SendMailTemplateLog>;
        return View("~/Views/Register/SendMailRegister.cshtml", logs?.FirstOrDefault() ?? new SendMailTemplateLog { TemplateType = "REGISTER_ORDER" });
    }

    [HttpPost("/Register/SendMail/Save")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSendMail(SendMailReq req)
    {
        var (ok, msg, item) = await w5.SaveAndSendMailAsync(req, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        var action = (req.TemplateType ?? "").Trim().ToUpperInvariant() switch
        {
            "ACCOUNT_ACTIVE" => nameof(SendMailActive),
            "INVOICE_DELETED" => nameof(SendMailIsDelete),
            "REGISTER_ORDER" => nameof(SendMailRegister),
            _ => nameof(SendMail)
        };
        return RedirectToAction(action);
    }

    [HttpPost("/Register/SendMail/Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSendMail(string mailLogCode, string? templateType = null)
    {
        var (ok, msg) = await w5.DeleteSendMailLogAsync(mailLogCode);
        TempData[ok ? "Success" : "Error"] = msg;
        var action = (templateType ?? "").Trim().ToUpperInvariant() switch
        {
            "ACCOUNT_ACTIVE" => nameof(SendMailActive),
            "INVOICE_DELETED" => nameof(SendMailIsDelete),
            "REGISTER_ORDER" => nameof(SendMailRegister),
            _ => nameof(SendMail)
        };
        return RedirectToAction(action);
    }
}

// 5. Port 1:1 InvoiceTempGroup/ShowAllInvoiceTempGroup.cshtml — Invoice_TempGroup
public class InvoiceTempGroupWave5Controller(ITurboBWave5Service w5, ITurboBWave4Service w4, ITvanService tvan) : Controller
{
    [HttpGet("/InvoiceTempGroup/ShowAllInvoiceTempGroup")]
    public async Task<IActionResult> ShowAllInvoiceTempGroup(string? mst = null, string? vatType = null, string? flagActive = null, string? q = null)
    {
        var (items, total) = await w5.ShowAllInvoiceTempGroupAsync(mst, vatType, flagActive, q, 1, 50);
        ViewBag.Nnts = await tvan.NntsAsync();
        ViewBag.Mst = mst ?? "";
        ViewBag.VatType = vatType ?? "";
        ViewBag.FlagActive = flagActive ?? "";
        ViewBag.Q = q ?? "";
        ViewBag.Total = total;
        return View("~/Views/InvoiceTempGroup/ShowAllInvoiceTempGroup.cshtml", items);
    }

    [HttpPost("/InvoiceTempGroup/ShowAllInvoiceTempGroup/Save")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(InvoiceTempGroupReq req)
    {
        var (ok, msg, _) = await w5.SaveShowAllTempGroupAsync(req, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(ShowAllInvoiceTempGroup));
    }

    [HttpPost("/InvoiceTempGroup/ShowAllInvoiceTempGroup/ToggleActive")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(string invoiceTGroupCode)
    {
        var (ok, msg, _) = await w5.ToggleTempGroupActiveAsync(invoiceTGroupCode, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(ShowAllInvoiceTempGroup));
    }

    [HttpPost("/InvoiceTempGroup/ShowAllInvoiceTempGroup/Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string invoiceTGroupCode)
    {
        var (ok, msg) = await w4.DeleteTempGroupAsync(invoiceTGroupCode);
        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            return ok ? Json(new { Success = true, Messages = new[] { msg } }) : BadRequest(new { Success = false, Detail = msg });
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(ShowAllInvoiceTempGroup));
    }
}

// 6. Port 1:1 Hist_RegisterServices/Template.cshtml — Hist_RegisterServices
public class HistRegisterServicesWave5Controller(ITurboBWave5Service w5, ITurboBWave4Service w4, ITvanService tvan) : Controller
{
    [HttpGet("/Hist_RegisterServices/Template")]
    public async Task<IActionResult> Template(string? mst = null, string? viewType = null, string? q = null)
    {
        var (templates, total) = await w5.SearchHistTemplatesAsync(mst, viewType, q, 1, 20);
        var (histItems, _) = await w4.SearchHistRegisterServicesAsync(mst, null, q, 1, 15);
        ViewBag.Nnts = await tvan.NntsAsync();
        ViewBag.Templates = templates;
        ViewBag.HistItems = histItems;
        ViewBag.Mst = mst ?? "";
        ViewBag.ViewType = string.IsNullOrWhiteSpace(viewType) ? "detail" : viewType;
        ViewBag.Q = q ?? "";
        ViewBag.Total = total;
        ViewBag.AddressAPIs = templates.FirstOrDefault()?.AddressAPIs ?? "http://127.0.0.1:8173/api/v1";
        ViewBag.CTSPath = templates.FirstOrDefault()?.CTSPath ?? @"C:\Certs\0101243150_token.pfx";
        return View("~/Views/Hist_RegisterServices/Template.cshtml", histItems.FirstOrDefault() ?? new HistRegisterService());
    }

    [HttpPost("/Hist_RegisterServices/Template/Save")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(HistRegisterTemplateReq req)
    {
        var (ok, msg, _) = await w5.SaveHistTemplateAsync(req, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Template));
    }

    [HttpPost("/Hist_RegisterServices/Template/Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string templateCode)
    {
        var (ok, msg) = await w5.DeleteHistTemplateAsync(templateCode);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Template));
    }
}

// 7-11. Port 1:1 Invoice_Invoice/NVAT.cshtml & MauDong_1VAT_Thead/Tbody, MauDong_NVAT_Thead/Tbody
public class InvoiceInvoiceWave5Controller(ITurboBWave5Service w5, ITvanService tvan) : Controller
{
    private async Task PrepareNvatViewBagsAsync(string vatMode = "NVAT")
    {
        ViewBag.Nnts = await tvan.NntsAsync();
        ViewBag.ListMst_VATRate = await w5.GetVatRatesAsync();
        ViewBag.SortColumnsNVAT = await w5.GetSortColumnsAsync("NVAT");
        ViewBag.SortColumns1VAT = await w5.GetSortColumnsAsync("1VAT");
        ViewBag.ColumnConfigs = await w5.GetColumnConfigsAsync();
        ViewBag.VATMode = vatMode;
    }

    [HttpGet("/Invoice_Invoice/NVAT")]
    public async Task<IActionResult> NVAT(string? q = null, string? vatMode = null)
    {
        var mode = string.Equals(vatMode, "1VAT", StringComparison.OrdinalIgnoreCase) ? "1VAT" : "NVAT";
        await PrepareNvatViewBagsAsync(mode);
        var invoices = await w5.GetNvatInvoicesAsync(q, null);
        ViewBag.Invoices = invoices;
        ViewBag.Q = q ?? "";
        var firstWithDetails = invoices.FirstOrDefault(i => i.Details.Count > 0);
        ViewBag.SampleDetails = firstWithDetails != null
            ? firstWithDetails.Details.OrderBy(d => d.Idx).ToList()
            : new List<InvoiceDtl>
        {
            new() { Idx = 1, Stt = 1, InvoiceDtlType = "GOODS", SpecCode = "SP10", SpecName = "Phần mềm Hóa đơn điện tử (10%)", UnitName = "Gói", Qty = 1m, UnitPrice = 2000000m, ValInvoice = 2000000m, VatRateCode = "VAT10", VatRate = 10m, VatDesc = "10%", ValTax = 200000m, ValAfterTax = 2200000m },
            new() { Idx = 2, Stt = 2, InvoiceDtlType = "GOODS", SpecCode = "SP08", SpecName = "Dịch vụ chữ ký số HSM (8%)", UnitName = "Năm", Qty = 1m, UnitPrice = 1000000m, ValInvoice = 1000000m, VatRateCode = "VAT8", VatRate = 8m, VatDesc = "8%", ValTax = 80000m, ValAfterTax = 1080000m },
            new() { Idx = 3, Stt = 3, InvoiceDtlType = "GOODS", SpecCode = "SP05", SpecName = "Thiết bị token chuyên dụng (5%)", UnitName = "Cái", Qty = 2m, UnitPrice = 500000m, ValInvoice = 1000000m, VatRateCode = "VAT5", VatRate = 5m, VatDesc = "5%", ValTax = 50000m, ValAfterTax = 1050000m },
            new() { Idx = 4, Stt = 4, InvoiceDtlType = "GOODS", SpecCode = "SP00", SpecName = "Hàng xuất khẩu (0%)", UnitName = "Lô", Qty = 1m, UnitPrice = 500000m, ValInvoice = 500000m, VatRateCode = "VAT0", VatRate = 0m, VatDesc = "0%", ValTax = 0m, ValAfterTax = 500000m },
            new() { Idx = 5, Stt = 5, InvoiceDtlType = "GOODS", SpecCode = "SPKCT", SpecName = "Phần mềm không chịu thuế (KCT)", UnitName = "Bản", Qty = 1m, UnitPrice = 500000m, ValInvoice = 500000m, VatRateCode = "VATNULL", VatRate = 0m, VatDesc = "KCT", ValTax = 0m, ValAfterTax = 500000m },
            new() { Idx = 6, Stt = 6, InvoiceDtlType = "GOODS", SpecCode = "SPKKK", SpecName = "Khoản thu hộ (KKKNT)", UnitName = "Khoản", Qty = 1m, UnitPrice = 300000m, ValInvoice = 300000m, VatRateCode = "KKKNT", VatRate = 0m, VatDesc = "KKKNT", ValTax = 0m, ValAfterTax = 300000m }
        };
        return View("~/Views/Invoice_Invoice/NVAT.cshtml");
    }

    [HttpPost("/Invoice_Invoice/NVAT/Calculate")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Calculate([FromBody] NvatInvoiceCalcReq req)
    {
        var rates = await w5.GetVatRatesAsync();
        var map = rates.ToDictionary(x => x.VATRateCode.ToUpperInvariant(), x => x, StringComparer.OrdinalIgnoreCase);
        var (ok, msg, result) = w5.CalculateNvatInvoice(req, map);
        return ok ? Ok(new { ok = true, msg, result }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPost("/Invoice_Invoice/NVAT/Save")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveNvat([FromBody] NvatInvoiceCalcReq req)
    {
        var (ok, msg, inv, calc) = await w5.SaveNvatInvoiceAsync(req, User?.Identity?.Name ?? "admin");
        return ok
            ? Ok(new { ok = true, msg, invoiceCode = inv!.InvoiceCode, no = inv.No, totalValPmt = inv.TotalValPmt, calc })
            : BadRequest(new { ok = false, error = msg });
    }

    [HttpPost("/Invoice_Invoice/NVAT/SaveSortColumn")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSortColumn(TempInvoiceSortColumnReq req)
    {
        var (ok, msg, _) = await w5.UpsertSortColumnAsync(req, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(NVAT), new { vatMode = req.VATMode });
    }

    [HttpGet("/Invoice_Invoice/MauDong_1VAT_Thead")]
    public async Task<IActionResult> MauDong_1VAT_Thead()
    {
        ViewData["IsDirectPage"] = true;
        ViewBag.ListTempInvoice_SortColumnInvoice = await w5.GetSortColumnsAsync("1VAT");
        return View("~/Views/Invoice_Invoice/MauDong_1VAT_Thead.cshtml");
    }

    [HttpGet("/Invoice_Invoice/MauDong_1VAT_Tbody")]
    public async Task<IActionResult> MauDong_1VAT_Tbody()
    {
        ViewData["IsDirectPage"] = true;
        ViewBag.ListTempInvoice_SortColumnInvoice = await w5.GetSortColumnsAsync("1VAT");
        ViewBag.ListMst_VATRate = await w5.GetVatRatesAsync();
        var invs = await w5.GetNvatInvoicesAsync(null, "1VAT");
        var dtls = invs.FirstOrDefault()?.Details.OrderBy(d => d.Idx).ToList() ?? new List<InvoiceDtl>
        {
            new() { Idx = 1, Stt = 1, InvoiceDtlType = "GOODS", SpecCode = "SP10", SpecName = "Hàng hóa mẫu 1VAT", UnitName = "Cái", Qty = 2m, UnitPrice = 1000000m, ValInvoice = 2000000m, VatRateCode = "VAT10", VatRate = 10m, VatDesc = "10%", ValTax = 200000m, ValAfterTax = 2200000m }
        };
        return View("~/Views/Invoice_Invoice/MauDong_1VAT_Tbody.cshtml", dtls);
    }

    [HttpGet("/Invoice_Invoice/MauDong_NVAT_Thead")]
    public async Task<IActionResult> MauDong_NVAT_Thead()
    {
        ViewData["IsDirectPage"] = true;
        ViewBag.ListTempInvoice_SortColumnInvoice = await w5.GetSortColumnsAsync("NVAT");
        return View("~/Views/Invoice_Invoice/MauDong_NVAT_Thead.cshtml");
    }

    [HttpGet("/Invoice_Invoice/MauDong_NVAT_Tbody")]
    public async Task<IActionResult> MauDong_NVAT_Tbody()
    {
        ViewData["IsDirectPage"] = true;
        ViewBag.ListTempInvoice_SortColumnInvoice = await w5.GetSortColumnsAsync("NVAT");
        ViewBag.ListMst_VATRate = await w5.GetVatRatesAsync();
        var invs = await w5.GetNvatInvoicesAsync(null, "NVAT");
        var dtls = invs.FirstOrDefault()?.Details.OrderBy(d => d.Idx).ToList() ?? new List<InvoiceDtl>
        {
            new() { Idx = 1, Stt = 1, InvoiceDtlType = "GOODS", SpecCode = "SP10", SpecName = "Hàng hóa 10%", ProductId = "PRD01", UnitName = "Cái", Qty = 1m, UnitPrice = 1000000m, ValInvoice = 1000000m, VatRateCode = "VAT10", VatRate = 10m, VatDesc = "10%", ValTax = 100000m, ValAfterTax = 1100000m },
            new() { Idx = 2, Stt = 2, InvoiceDtlType = "GOODS", SpecCode = "SP08", SpecName = "Dịch vụ 8%", ProductId = "PRD02", UnitName = "Gói", Qty = 1m, UnitPrice = 500000m, ValInvoice = 500000m, VatRateCode = "VAT8", VatRate = 8m, VatDesc = "8%", ValTax = 40000m, ValAfterTax = 540000m }
        };
        return View("~/Views/Invoice_Invoice/MauDong_NVAT_Tbody.cshtml", dtls);
    }
}
