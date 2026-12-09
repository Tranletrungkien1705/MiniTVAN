using Microsoft.AspNetCore.Mvc;
using MiniTVAN.Models;
using MiniTVAN.Services;

namespace MiniTVAN.Controllers;

/// <summary>
/// API v1 cho 11 màn port 1:1 Turbo-B Wave 5 (SendMail*, ShowAllInvoiceTempGroup, Hist_RegisterServices/Template, NVAT &amp; MauDong_*).
/// </summary>
[ApiController]
[Microsoft.AspNetCore.Authorization.Authorize]
[Route("api/v1")]
[Produces("application/json")]
public class ApiV1TurboBWave5Controller(ITurboBWave5Service w5, ITurboBWave4Service w4) : ControllerBase
{
    private string Actor() => User?.Identity?.Name ?? "api";

    // ===== 1-4. Register/SendMail* =====
    [HttpGet("register/sendmail")]
    public async Task<IActionResult> GetSendMails([FromQuery] string? templateType = null, [FromQuery] string? mst = null, [FromQuery] string? status = null, [FromQuery] string? q = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var (items, total) = await w5.SearchSendMailLogsAsync(templateType, mst, status, q, page, pageSize);
        return Ok(new { ok = true, total, items });
    }

    [HttpGet("register/sendmail/{mailLogCode}")]
    public async Task<IActionResult> GetSendMail(string mailLogCode)
    {
        var item = await w5.GetSendMailLogAsync(mailLogCode);
        return item == null ? NotFound(new { ok = false, error = $"{TurboBWave5Errors.EmailBatchNotFound}: Không tìm thấy '{mailLogCode}'." }) : Ok(item);
    }

    [HttpPost("register/sendmail")]
    public async Task<IActionResult> CreateSendMail([FromBody] SendMailReq req)
    {
        var (ok, msg, item) = await w5.SaveAndSendMailAsync(req, Actor());
        return ok ? Ok(new { ok = true, msg, item }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPut("register/sendmail/{mailLogCode}")]
    public async Task<IActionResult> UpdateSendMail(string mailLogCode, [FromBody] SendMailPatch patch)
    {
        var (ok, msg, item) = await w5.UpdateSendMailLogAsync(mailLogCode, patch, Actor());
        if (!ok && msg.Contains(TurboBWave5Errors.EmailBatchNotFound)) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok = true, msg, item }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpDelete("register/sendmail/{mailLogCode}")]
    public async Task<IActionResult> DeleteSendMail(string mailLogCode)
    {
        var (ok, msg) = await w5.DeleteSendMailLogAsync(mailLogCode);
        return ok ? Ok(new { ok = true, msg }) : NotFound(new { ok = false, error = msg });
    }

    // ===== 5. InvoiceTempGroup/ShowAllInvoiceTempGroup =====
    [HttpGet("invoice-temp-groups/all")]
    public async Task<IActionResult> GetShowAllTempGroups([FromQuery] string? mst = null, [FromQuery] string? vatType = null, [FromQuery] string? flagActive = null, [FromQuery] string? q = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
    {
        var (items, total) = await w5.ShowAllInvoiceTempGroupAsync(mst, vatType, flagActive, q, page, pageSize);
        return Ok(new { ok = true, total, items });
    }

    [HttpGet("invoice-temp-groups/all/{code}")]
    public async Task<IActionResult> GetShowAllTempGroup(string code)
    {
        var item = await w4.GetTempGroupAsync(code);
        return item == null ? NotFound(new { ok = false, error = $"{TurboBWave5Errors.TempGroupNotFound}: Không tìm thấy '{code}'." }) : Ok(item);
    }

    [HttpPost("invoice-temp-groups/all")]
    public async Task<IActionResult> SaveShowAllTempGroup([FromBody] InvoiceTempGroupReq req)
    {
        var (ok, msg, item) = await w5.SaveShowAllTempGroupAsync(req, Actor());
        return ok ? Ok(new { ok = true, msg, item }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPut("invoice-temp-groups/all/{code}")]
    public async Task<IActionResult> UpdateShowAllTempGroup(string code, [FromBody] InvoiceTempGroupPatch patch)
    {
        var (ok, msg, item) = await w4.UpdateTempGroupAsync(code, patch, Actor());
        if (!ok && msg.Contains(TurboBWave5Errors.TempGroupNotFound)) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok = true, msg, item }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpDelete("invoice-temp-groups/all/{code}")]
    public async Task<IActionResult> DeleteShowAllTempGroup(string code)
    {
        var (ok, msg) = await w4.DeleteTempGroupAsync(code);
        return ok ? Ok(new { ok = true, msg }) : NotFound(new { ok = false, error = msg });
    }

    // ===== 6. Hist_RegisterServices/Template =====
    [HttpGet("hist-register-services/template")]
    public async Task<IActionResult> GetHistTemplates([FromQuery] string? mst = null, [FromQuery] string? viewType = null, [FromQuery] string? q = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var (items, total) = await w5.SearchHistTemplatesAsync(mst, viewType, q, page, pageSize);
        return Ok(new { ok = true, total, items });
    }

    [HttpGet("hist-register-services/template/{code}")]
    public async Task<IActionResult> GetHistTemplate(string code)
    {
        var item = await w5.GetHistTemplateAsync(code);
        return item == null ? NotFound(new { ok = false, error = $"{TurboBWave5Errors.HistRegisterNotFound}: Không tìm thấy '{code}'." }) : Ok(item);
    }

    [HttpPost("hist-register-services/template")]
    public async Task<IActionResult> SaveHistTemplate([FromBody] HistRegisterTemplateReq req)
    {
        var (ok, msg, item) = await w5.SaveHistTemplateAsync(req, Actor());
        return ok ? Ok(new { ok = true, msg, item }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPut("hist-register-services/template/{code}")]
    public async Task<IActionResult> UpdateHistTemplate(string code, [FromBody] HistRegisterTemplatePatch patch)
    {
        var (ok, msg, item) = await w5.UpdateHistTemplateAsync(code, patch, Actor());
        if (!ok && msg.Contains(TurboBWave5Errors.HistRegisterNotFound)) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok = true, msg, item }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpDelete("hist-register-services/template/{code}")]
    public async Task<IActionResult> DeleteHistTemplate(string code)
    {
        var (ok, msg) = await w5.DeleteHistTemplateAsync(code);
        return ok ? Ok(new { ok = true, msg }) : NotFound(new { ok = false, error = msg });
    }

    // ===== 7-11. Invoice_Invoice/NVAT & MauDong_* =====
    [HttpGet("invoices/nvat/metadata")]
    public async Task<IActionResult> GetNvatMetadata()
    {
        var vatRates = await w5.GetVatRatesAsync();
        var colsNvat = await w5.GetSortColumnsAsync("NVAT");
        var cols1Vat = await w5.GetSortColumnsAsync("1VAT");
        var colConfigs = await w5.GetColumnConfigsAsync();
        return Ok(new { ok = true, vatRates, sortColumnsNVAT = colsNvat, sortColumns1VAT = cols1Vat, columnConfigs = colConfigs });
    }

    [HttpPost("invoices/nvat/calculate")]
    public async Task<IActionResult> CalculateNvat([FromBody] NvatInvoiceCalcReq req)
    {
        var rates = await w5.GetVatRatesAsync();
        var map = rates.ToDictionary(x => x.VATRateCode.ToUpperInvariant(), x => x, StringComparer.OrdinalIgnoreCase);
        var (ok, msg, result) = w5.CalculateNvatInvoice(req, map);
        return ok ? Ok(new { ok = true, msg, result }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpGet("invoices/nvat")]
    public async Task<IActionResult> GetNvatInvoices([FromQuery] string? q = null, [FromQuery] string? vatMode = null)
    {
        var items = await w5.GetNvatInvoicesAsync(q, vatMode);
        return Ok(new
        {
            ok = true,
            total = items.Count,
            items = items.Select(i => new
            {
                i.Id,
                i.InvoiceCode,
                i.InvoiceType,
                i.TInvoiceCode,
                i.InvoiceTGroupCode,
                i.FormNo,
                i.Symbol,
                i.No,
                i.BuyerName,
                i.BuyerMst,
                i.Amount,
                totalValVat = i.VatAmount,
                i.TotalValFees,
                i.TotalValDiscount,
                i.TotalGiamTru20,
                i.TotalValPmt,
                i.ValGoodsNotDeclareTax,
                i.ValGoodsNotTaxable,
                i.ValGoodsNotChargeTax,
                i.ValGoodsVat5,
                i.ValVat5,
                i.ValGoodsVat8,
                i.ValVat8,
                i.ValGoodsVat10,
                i.ValVat10,
                i.AmountInWords,
                detailsCount = i.Details.Count
            })
        });
    }

    [HttpGet("invoices/nvat/{invoiceCode}")]
    public async Task<IActionResult> GetNvatInvoice(string invoiceCode)
    {
        var inv = await w5.GetNvatInvoiceAsync(invoiceCode);
        if (inv == null)
            return NotFound(new { ok = false, error = $"ErridNTVAN.Invoice_Invoice_CheckDB_InvoiceNotFound: Không tìm thấy '{invoiceCode}'." });

        return Ok(new
        {
            ok = true,
            inv.Id,
            inv.InvoiceCode,
            inv.InvoiceType,
            inv.TInvoiceCode,
            inv.InvoiceTGroupCode,
            inv.FormNo,
            inv.Symbol,
            inv.No,
            inv.BuyerName,
            inv.BuyerMst,
            inv.BuyerAddress,
            inv.EmailSend,
            inv.Amount,
            totalValVat = inv.VatAmount,
            inv.TotalValFees,
            inv.TotalValDiscount,
            inv.TotalGiamTru20,
            inv.TotalValPmt,
            inv.ValGoodsNotDeclareTax,
            inv.ValGoodsNotTaxable,
            inv.ValGoodsNotChargeTax,
            inv.ValGoodsVat5,
            inv.ValVat5,
            inv.ValGoodsVat8,
            inv.ValVat8,
            inv.ValGoodsVat10,
            inv.ValVat10,
            inv.AmountInWords,
            details = inv.Details.OrderBy(d => d.Idx).Select(d => new
            {
                d.Idx, d.Stt, d.InvoiceDtlType, d.SpecCode, d.SpecName, d.ProductId, d.UnitName,
                d.Qty, d.UnitPrice, d.DiscountRate, d.ValDiscount, d.ValInvoice,
                d.VatRateCode, d.VatRate, d.VatDesc, d.ValTax, d.ValAfterTax, d.InvoiceDcf1, d.InvoiceDcf2
            })
        });
    }

    [HttpPost("invoices/nvat")]
    public async Task<IActionResult> SaveNvatInvoice([FromBody] NvatInvoiceCalcReq req)
    {
        var (ok, msg, inv, calc) = await w5.SaveNvatInvoiceAsync(req, Actor());
        return ok ? Ok(new { ok = true, msg, invoiceCode = inv!.InvoiceCode, no = inv.No, totalValPmt = inv.TotalValPmt, calc }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPost("invoices/nvat/sort-columns")]
    public async Task<IActionResult> UpsertSortColumn([FromBody] TempInvoiceSortColumnReq req)
    {
        var (ok, msg, item) = await w5.UpsertSortColumnAsync(req, Actor());
        return ok ? Ok(new { ok = true, msg, item }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPut("invoices/nvat/sort-columns/{id:int}")]
    public async Task<IActionResult> UpdateSortColumn(int id, [FromBody] TempInvoiceSortColumnPatch patch)
    {
        var (ok, msg, item) = await w5.UpdateSortColumnAsync(id, patch, Actor());
        if (!ok && msg.Contains(TurboBWave5Errors.ColumnConfigNotFound)) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok = true, msg, item }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpDelete("invoices/nvat/sort-columns/{id:int}")]
    public async Task<IActionResult> DeleteSortColumn(int id)
    {
        var (ok, msg) = await w5.DeleteSortColumnAsync(id);
        return ok ? Ok(new { ok = true, msg }) : NotFound(new { ok = false, error = msg });
    }
}
