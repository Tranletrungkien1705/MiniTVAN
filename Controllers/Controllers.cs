using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Models;
using MiniTVAN.Services;

namespace MiniTVAN.Controllers;

public class HomeController : Controller
{
    // SPA React ở "/". Trang tra cứu công khai /Lookup (Razor) giữ nguyên.
    public IActionResult Index() => Redirect("/index.html");
}

public class LegacyController(ITvanService svc) : Controller
{
    public async Task<IActionResult> Index() { ViewBag.Dash = await svc.DashboardAsync(); return View("~/Views/Home/Index.cshtml"); }
}

public class NntController(ITvanService svc) : Controller
{
    public async Task<IActionResult> Index() => View(await svc.NntsAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string mst, string name, string? address, string? email)
    {
        var (ok, msg, _) = await svc.CreateNntAsync(new Nnt { Mst = mst ?? "", Name = name ?? "", Address = address, Email = email });
        TempData[ok ? "Success" : "Error"] = msg; return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(int id)
    {
        var (ok, msg) = await svc.RegisterNntAsync(id);
        TempData[ok ? "Success" : "Error"] = msg; return RedirectToAction(nameof(Index));
    }

    // Port 1:1 Views/Mst_NNT/UpdateidnAdmin.cshtml — Mst_NNT
    [HttpGet("/Nnt/UpdateidnAdmin/{id:int?}")]
    [HttpGet("/Mst_NNT/UpdateidnAdmin/{id:int?}")]
    public async Task<IActionResult> UpdateidnAdmin(int? id)
    {
        var nnts = await svc.NntsAsync();
        ViewBag.Nnts = nnts;
        var model = id.HasValue ? await svc.GetNntAsync(id.Value) : nnts.FirstOrDefault();
        model ??= new Nnt();
        return View(model);
    }

    [HttpPost("/Nnt/UpdateidnAdmin/{id:int?}")]
    [HttpPost("/Mst_NNT/UpdateidnAdmin/{id:int?}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateidnAdmin(int id, Nnt form)
    {
        var (ok, msg, _) = await svc.UpdateNntAdminAsync(id, form, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(UpdateidnAdmin), new { id });
    }

    // Port 1:1 Views/Mst_NNT/Update.cshtml — Mst_NNT + Mst_OrgCKS
    [HttpGet("/Nnt/Update/{id:int?}")]
    [HttpGet("/Mst_NNT/Update/{id:int?}")]
    public async Task<IActionResult> Update(int? id)
    {
        var nnts = await svc.NntsAsync();
        ViewBag.Nnts = nnts;
        var model = id.HasValue ? await svc.GetNntAsync(id.Value) : nnts.FirstOrDefault();
        model ??= new Nnt();
        ViewBag.CksList = model.Id > 0 ? await svc.GetNntCksAsync(model.Id) : new List<NntCks>();
        return View(model);
    }

    [HttpPost("/Nnt/Update/{id:int?}")]
    [HttpPost("/Mst_NNT/Update/{id:int?}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, NntProfileInput form)
    {
        var (ok, msg, _) = await svc.UpdateNntProfileAsync(id, form, requireFullFields: true, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Update), new { id });
    }

    [HttpPost("/Nnt/Lock/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Lock(int id, bool locked = true)
    {
        var (ok, msg, _) = await svc.LockNntAsync(id, locked, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Update), new { id });
    }

    [HttpPost("/Nnt/SaveCks/{nntId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveCks(int nntId, int? cksId, NntCks form)
    {
        if (cksId.HasValue && cksId.Value > 0)
        {
            var (ok, msg, _) = await svc.UpdateNntCksAsync(nntId, cksId.Value, form);
            TempData[ok ? "Success" : "Error"] = msg;
        }
        else
        {
            var (ok, msg, _) = await svc.AddNntCksAsync(nntId, form);
            TempData[ok ? "Success" : "Error"] = msg;
        }
        return RedirectToAction(nameof(Update), new { id = nntId });
    }

    [HttpPost("/Nnt/DeleteCks/{nntId:int}/{cksId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCks(int nntId, int cksId)
    {
        var (ok, msg) = await svc.DeleteNntCksAsync(nntId, cksId);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Update), new { id = nntId });
    }
}

public class RegisterController(ITvanService svc) : Controller
{
    // Port 1:1 Views/Register/Create.cshtml — Đăng ký sử dụng dịch vụ HĐĐT chuẩn (Mst_NNT + OS_Inos_Org + Inos_LicOrder)
    [HttpGet("/Register/Create")]
    public async Task<IActionResult> Create()
    {
        var all = await svc.NetworksAsync();
        ViewBag.Registrations = all.Where(r => r.RegistrationType == "CREATE").ToList();
        return View(new Nnt { DlCode = "idocNet", QtyLicense = 1, NntType = "DN" });
    }

    [HttpPost("/Register/Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        Nnt nnt,
        string? packageIds,
        string? discountCode,
        decimal discountAmount,
        decimal totalAmount,
        decimal totalAmountActual,
        string? userCode,
        string? userFullName,
        string? password,
        string? confirmPassword,
        bool isUseCode = true,
        string? paymentMethod = "VNPAY",
        DateTime? contractStartDate = null,
        DateTime? contractEndDate = null,
        string? agencyTaxCode = null,
        string? partnerCode = null,
        string? orderRemark = null)
    {
        var reg = new NetworkRegistration
        {
            ShortName = nnt.ShortName,
            DlCode = nnt.DlCode,
            PackageIds = packageIds,
            QtyLicense = nnt.QtyLicense > 0 ? nnt.QtyLicense : 1,
            DiscountCode = discountCode,
            DiscountAmount = discountAmount,
            TotalAmount = totalAmount,
            TotalAmountActual = totalAmountActual,
            UserCode = userCode,
            UserFullName = userFullName,
            IsUseCode = isUseCode,
            PaymentMethod = paymentMethod,
            ContractStartDate = contractStartDate,
            ContractEndDate = contractEndDate,
            AgencyTaxCode = agencyTaxCode,
            PartnerCode = partnerCode,
            Remark = orderRemark
        };
        var (ok, msg, _) = await svc.CreateStandardRegistrationAsync(nnt, reg, password, confirmPassword, User?.Identity?.Name ?? "register");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Create));
    }

    // Port 1:1 Views/Register/CreateNetwork.cshtml — Mst_NNT + OS_Inos_Org + Inos_LicOrder
    [HttpGet("/Register/CreateNetwork")]
    public async Task<IActionResult> CreateNetwork()
    {
        ViewBag.Networks = await svc.NetworksAsync();
        return View(new Nnt { DlCode = "idocNet", QtyLicense = 1, NntType = "DN" });
    }

    [HttpPost("/Register/CreateNetwork")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateNetwork(Nnt nnt, string? packageIds, string? discountCode, decimal discountAmount, decimal totalAmount, decimal totalAmountActual, string? orderRemark)
    {
        var reg = new NetworkRegistration
        {
            ShortName = nnt.ShortName,
            DlCode = nnt.DlCode,
            PackageIds = packageIds,
            QtyLicense = nnt.QtyLicense > 0 ? nnt.QtyLicense : 1,
            DiscountCode = discountCode,
            DiscountAmount = discountAmount,
            TotalAmount = totalAmount,
            TotalAmountActual = totalAmountActual,
            Remark = orderRemark
        };
        var (ok, msg, _) = await svc.CreateNetworkAsync(nnt, reg, User?.Identity?.Name ?? "register");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(CreateNetwork));
    }

    // Port 1:1 Views/Register/CreateMaster.cshtml — MasterRegistration + MasterSubAccount
    [HttpGet("/Register/CreateMaster/{id:int?}")]
    public async Task<IActionResult> CreateMaster(int? id)
    {
        ViewBag.Masters = await svc.MastersAsync();
        var model = id.HasValue ? await svc.GetMasterAsync(id.Value) : null;
        model ??= new MasterRegistration
        {
            ContractDate = DateTime.Today,
            ExpiryDate = DateTime.Today.AddYears(1),
            TotalAllocatedInvoices = 5000,
            PricePerInvoice = 350m,
            DlCode = "idocNet",
            PaymentMethod = "BANK"
        };
        return View(model);
    }

    [HttpPost("/Register/CreateMaster/{id:int?}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateMaster(MasterRegistration form, List<MasterSubAccount>? subAccounts)
    {
        var (ok, msg, created) = await svc.CreateMasterAsync(form, subAccounts, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return ok ? RedirectToAction(nameof(CreateMaster), new { id = created!.Id }) : RedirectToAction(nameof(CreateMaster));
    }

    [HttpGet("/Register/ExportMastersCsv")]
    public async Task<IActionResult> ExportMastersCsv()
    {
        var masters = await svc.MastersAsync();
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("MasterCode,MasterName,MasterTaxCode,ContractNo,ContractDate,ExpiryDate,TotalAllocatedInvoices,PricePerInvoice,TotalAmount,Status,SubCompanies");
        foreach (var m in masters)
        {
            var subs = string.Join(" | ", m.SubAccounts.Select(s => $"{s.SubTaxCode}:{s.SubCompanyName}({s.AssignedQuota})"));
            sb.AppendLine($"\"{m.MasterCode}\",\"{m.MasterName.Replace("\"", "\"\"")}\",\"{m.MasterTaxCode}\",\"{m.ContractNo}\",{m.ContractDate:yyyy-MM-dd},{m.ExpiryDate:yyyy-MM-dd},{m.TotalAllocatedInvoices},{m.PricePerInvoice},{m.TotalAmount},{m.Status},\"{subs.Replace("\"", "\"\"")}\"");
        }
        var bytes = System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", "master-registrations.csv");
    }
}

public class InvoiceController(ITvanService svc) : Controller
{
    // Port 1:1 Views/Invoice_Invoice/Index.cshtml — Invoice_Invoice
    [HttpGet("/Invoice")]
    [HttpGet("/Invoice/Index")]
    [HttpGet("/Invoice_Invoice")]
    [HttpGet("/Invoice_Invoice/Index")]
    public async Task<IActionResult> Index([FromQuery] InvoiceFilter filter)
    {
        ViewBag.Filter = filter;
        ViewBag.Status = filter.Status;
        ViewBag.NntId = filter.NntId;
        ViewBag.Nnts = await svc.NntsAsync();
        return View(await svc.InvoicesFilteredAsync(filter));
    }

    [HttpPost("/Invoice/ProvideNo/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ProvideNo(int id)
    {
        var (ok, msg, _) = await svc.ProvideInvoiceNoAsync(id, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/Invoice/DeleteDraft/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteDraft(int id)
    {
        var (ok, msg) = await svc.DeleteDraftInvoiceAsync(id, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/Invoice/ToggleLock/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleLock(int id, bool isLocked)
    {
        var (ok, msg, _) = await svc.SetInvoiceLockAsync(id, isLocked, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("/Invoice/ExportCsv")]
    public async Task<IActionResult> ExportCsv([FromQuery] InvoiceFilter filter)
    {
        var rows = await svc.InvoicesFilteredAsync(filter);
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("InvoiceCode,FormNo,Symbol,No,IssuedDate,SellerMst,BuyerName,BuyerMst,AmountWithoutVAT,VATAmount,TotalAmount,Status,TctCode,SourceInvoiceCode,RefNo");
        foreach (var i in rows)
        {
            sb.AppendLine($"\"{i.InvoiceCode}\",\"{i.FormNo}\",\"{i.Symbol}\",\"{i.No}\",{i.IssuedDate:yyyy-MM-dd},\"{i.Nnt?.Mst}\",\"{i.BuyerName.Replace("\"", "\"\"")}\",\"{i.BuyerMst}\",{i.Amount},{i.VatAmount},{i.Total},{i.Status},\"{i.TctCode}\",\"{i.SourceInvoiceCode}\",\"{i.RefNo}\"");
        }
        var bytes = System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", "invoices-export.csv");
    }

    public async Task<IActionResult> Create() { ViewBag.Nnts = await svc.NntsAsync(); return View(); }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int nntId, string? symbol, string? no, string buyerName, string? buyerMst, string? buyerAddress, decimal amount, decimal vatRate, DateTime issuedDate)
    {
        var (ok, msg, id) = await svc.CreateInvoiceAsync(new Invoice
        {
            NntId = nntId, Symbol = symbol ?? "", No = no ?? "", BuyerName = buyerName ?? "", BuyerMst = buyerMst, BuyerAddress = buyerAddress,
            Amount = amount, VatRate = vatRate <= 0 ? 10 : vatRate, IssuedDate = issuedDate == default ? DateTime.Today : issuedDate
        });
        TempData[ok ? "Success" : "Error"] = msg;
        if (!ok) { ViewBag.Nnts = await svc.NntsAsync(); return RedirectToAction(nameof(Create)); }
        return RedirectToAction(nameof(Detail), new { id });
    }

    // Port 1:1 Views/Invoice_Invoice/Create_HD_SS.cshtml — Invoice_Invoice (HĐ điều chỉnh / thay thế)
    [HttpGet("/Invoice/Create_HD_SS")]
    [HttpGet("/Invoice_Invoice/Create_HD_SS")]
    public async Task<IActionResult> Create_HD_SS(int? refId)
    {
        ViewBag.Nnts = await svc.NntsAsync();
        ViewBag.RootInvoices = await svc.InvoicesAsync(null, null);
        var model = new Invoice
        {
            InvoiceType = "01GTKT",
            TInvoiceCode = "MAU_01GTKT_001",
            FormNo = "1",
            Symbol = "1C" + DateTime.Today.ToString("yy") + "TAA",
            SourceInvoiceCode = SourceInvoiceCodes.Adjust,
            InvoiceAdjType = InvoiceAdjTypes.Increase,
            FlagCktm = "0",
            PaymentMethodCode = "TMCK",
            CurrencyCode = "VND",
            CurrencyRate = 1m,
            IssuedDate = DateTime.Today
        };
        if (refId.HasValue)
        {
            var root = await svc.GetInvoiceAsync(refId.Value);
            if (root != null)
            {
                model.NntId = root.NntId;
                model.RefNo = root.InvoiceCode ?? root.TctCode;
                model.InvoiceNoRoot = root.No;
                model.BuyerName = root.BuyerName;
                model.BuyerMst = root.BuyerMst;
                model.BuyerAddress = root.BuyerAddress;
                model.CustomerNntCode = root.CustomerNntCode;
                model.CustomerNntBuyerName = root.CustomerNntBuyerName;
                model.CustomerNntEmail = root.CustomerNntEmail;
                model.CustomerNntPhone = root.CustomerNntPhone;
                model.CustomerNntAccNo = root.CustomerNntAccNo;
                model.CustomerNntBankName = root.CustomerNntBankName;
                model.GovIdType = root.GovIdType;
                model.GovId = root.GovId;
            }
        }
        return View(model);
    }

    [HttpPost("/Invoice/Create_HD_SS")]
    [HttpPost("/Invoice_Invoice/Create_HD_SS")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create_HD_SS(Invoice form, List<InvoiceDtl>? details)
    {
        var (ok, msg, created) = await svc.CreateInvoiceSsAsync(form, details, isCktm: false, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        if (!ok) return RedirectToAction(nameof(Create_HD_SS));
        return RedirectToAction(nameof(Detail), new { id = created!.Id });
    }

    // Port 1:1 Views/Invoice_Invoice/CreateCKTM_HD_SS.cshtml — Invoice_Invoice (HĐ chiết khấu thương mại sai sót)
    [HttpGet("/Invoice/CreateCKTM_HD_SS")]
    [HttpGet("/Invoice_Invoice/CreateCKTM_HD_SS")]
    public async Task<IActionResult> CreateCKTM_HD_SS(int? refId)
    {
        ViewBag.Nnts = await svc.NntsAsync();
        ViewBag.RootInvoices = await svc.InvoicesAsync(null, null);
        var model = new Invoice
        {
            InvoiceType = "01GTKT",
            TInvoiceCode = "MAU_01GTKT_CKTM",
            FormNo = "1",
            Symbol = "1C" + DateTime.Today.ToString("yy") + "TAA",
            SourceInvoiceCode = SourceInvoiceCodes.Adjust,
            InvoiceAdjType = InvoiceAdjTypes.Decrease,
            FlagCktm = "1",
            DeclareDate = DateTime.Today.ToString("yyyy-MM-dd"),
            PaymentMethodCode = "TMCK",
            CurrencyCode = "VND",
            CurrencyRate = 1m,
            IssuedDate = DateTime.Today
        };
        if (refId.HasValue)
        {
            var root = await svc.GetInvoiceAsync(refId.Value);
            if (root != null)
            {
                model.NntId = root.NntId;
                model.RefNo = root.InvoiceCode ?? root.TctCode;
                model.InvoiceNoRoot = root.No;
                model.BuyerName = root.BuyerName;
                model.BuyerMst = root.BuyerMst;
                model.BuyerAddress = root.BuyerAddress;
                model.CustomerNntCode = root.CustomerNntCode;
                model.CustomerNntBuyerName = root.CustomerNntBuyerName;
                model.CustomerNntEmail = root.CustomerNntEmail;
                model.CustomerNntPhone = root.CustomerNntPhone;
                model.CustomerNntAccNo = root.CustomerNntAccNo;
                model.CustomerNntBankName = root.CustomerNntBankName;
                model.GovIdType = root.GovIdType;
                model.GovId = root.GovId;
            }
        }
        return View(model);
    }

    [HttpPost("/Invoice/CreateCKTM_HD_SS")]
    [HttpPost("/Invoice_Invoice/CreateCKTM_HD_SS")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCKTM_HD_SS(Invoice form, List<InvoiceDtl>? details)
    {
        var (ok, msg, created) = await svc.CreateInvoiceSsAsync(form, details, isCktm: true, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        if (!ok) return RedirectToAction(nameof(CreateCKTM_HD_SS));
        return RedirectToAction(nameof(Detail), new { id = created!.Id });
    }

    // Port 1:1 Views/Invoice_Invoice/CreateCKTM.cshtml — Invoice_Invoice (Tạo mới HĐ chiết khấu thương mại)
    [HttpGet("/Invoice/CreateCKTM")]
    [HttpGet("/Invoice_Invoice/CreateCKTM")]
    public async Task<IActionResult> CreateCKTM(int? refId, string? sourceInvoiceCode = null)
    {
        ViewBag.Nnts = await svc.NntsAsync();
        ViewBag.RootInvoices = await svc.InvoicesAsync(null, null);
        var src = string.IsNullOrWhiteSpace(sourceInvoiceCode) ? SourceInvoiceCodes.Root : sourceInvoiceCode.Trim().ToUpperInvariant();
        if (!SourceInvoiceCodes.All.Contains(src)) src = SourceInvoiceCodes.Root;
        var model = new Invoice
        {
            InvoiceCode = $"CKTM{DateTime.UtcNow:yyyyMMddHHmmss}",
            InvoiceType = "01GTKT",
            TInvoiceCode = "MAU_01GTKT_CKTM",
            InvoiceTGroupCode = "MAUNVAT",
            FormNo = "1",
            Symbol = "1C" + DateTime.Today.ToString("yy") + "TAA",
            SourceInvoiceCode = src,
            InvoiceAdjType = src == SourceInvoiceCodes.Adjust ? InvoiceAdjTypes.AdjDecrease : InvoiceAdjTypes.Normal,
            FlagCktm = "1",
            DeclareDate = DateTime.Today.ToString("yyyy-MM-dd"),
            PaymentMethodCode = "TMCK",
            CurrencyCode = "VND",
            CurrencyRate = 1m,
            IssuedDate = DateTime.Today
        };
        if (refId.HasValue)
        {
            var root = await svc.GetInvoiceAsync(refId.Value);
            if (root != null)
            {
                model.NntId = root.NntId;
                model.RefNo = root.InvoiceCode ?? root.TctCode;
                model.InvoiceNoRoot = root.No;
                model.BuyerName = root.BuyerName;
                model.BuyerMst = root.BuyerMst;
                model.BuyerAddress = root.BuyerAddress;
                model.CustomerNntCode = root.CustomerNntCode;
                model.CustomerNntBuyerName = root.CustomerNntBuyerName;
                model.CustomerNntEmail = root.CustomerNntEmail;
                model.EmailSend = root.EmailSend ?? root.CustomerNntEmail;
                model.CustomerNntPhone = root.CustomerNntPhone;
                model.CustomerNntAccNo = root.CustomerNntAccNo;
                model.CustomerNntBankName = root.CustomerNntBankName;
                model.GovIdType = root.GovIdType;
                model.GovId = root.GovId;
            }
        }
        return View(model);
    }

    [HttpPost("/Invoice/CreateCKTM")]
    [HttpPost("/Invoice_Invoice/CreateCKTM")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCKTM(Invoice form, List<InvoiceDtl>? details, string? actionType = null)
    {
        var actor = User?.Identity?.Name ?? "admin";
        var (ok, msg, created) = await svc.CreateInvoiceCktmAsync(form, details, actor);
        if (!ok)
        {
            TempData["Error"] = msg;
            return RedirectToAction(nameof(CreateCKTM));
        }
        if (string.Equals(actionType, "sign", StringComparison.OrdinalIgnoreCase))
        {
            var (sok, smsg, _) = await svc.SignInvoiceAsync(created!.Id, DateTime.Today, form.SerialNumberCa, actor);
            TempData[sok ? "Success" : "Error"] = smsg;
            return RedirectToAction(nameof(Detail), new { id = created.Id });
        }
        TempData["Success"] = msg;
        return RedirectToAction(nameof(UpdateCKTM), new { id = created!.Id });
    }

    // Port 1:1 Views/Invoice_Invoice/UpdateCKTM.cshtml — Invoice_Invoice (Cập nhật HĐ chiết khấu thương mại)
    [HttpGet("/Invoice/UpdateCKTM/{id:int?}")]
    [HttpGet("/Invoice_Invoice/UpdateCKTM/{id:int?}")]
    public async Task<IActionResult> UpdateCKTM(int? id, string? invoiceCode = null)
    {
        var cktmList = await svc.InvoicesAsync(null, null, null, "1");
        ViewBag.CktmInvoices = cktmList;
        ViewBag.Nnts = await svc.NntsAsync();
        Invoice? model = null;
        if (id.HasValue) model = await svc.GetInvoiceAsync(id.Value);
        else if (!string.IsNullOrWhiteSpace(invoiceCode)) model = await svc.GetInvoiceByCodeAsync(invoiceCode);
        else model = cktmList.FirstOrDefault();
        model ??= new Invoice { FlagCktm = "1", IssuedDate = DateTime.Today };
        return View(model);
    }

    [HttpPost("/Invoice/UpdateCKTM/{id:int?}")]
    [HttpPost("/Invoice_Invoice/UpdateCKTM/{id:int?}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateCKTM(int id, Invoice form, List<InvoiceDtl>? details)
    {
        var (ok, msg, _) = await svc.UpdateInvoiceCktmAsync(id, form, details, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(UpdateCKTM), new { id });
    }

    [HttpPost("/Invoice/SignCKTM/{id:int}")]
    [HttpPost("/Invoice_Invoice/SignCKTM/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SignCKTM(int id, DateTime? signedDate, string? serialNumberCa)
    {
        var (ok, msg, _) = await svc.SignInvoiceAsync(id, signedDate, serialNumberCa, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(UpdateCKTM), new { id });
    }

    // Port 1:1 Views/Invoice_Invoice/CopyAndCreateCKTM.cshtml — Invoice_Invoice (Nhân bản & tạo mới HĐ CKTM)
    [HttpGet("/Invoice/CopyAndCreateCKTM/{sourceId:int?}")]
    [HttpGet("/Invoice_Invoice/CopyAndCreateCKTM/{sourceId:int?}")]
    public async Task<IActionResult> CopyAndCreateCKTM(int? sourceId, string? invoiceCode = null)
    {
        var all = await svc.InvoicesAsync(null, null);
        ViewBag.AllInvoices = all;
        ViewBag.Nnts = await svc.NntsAsync();
        Invoice? src = null;
        if (sourceId.HasValue) src = await svc.GetInvoiceAsync(sourceId.Value);
        else if (!string.IsNullOrWhiteSpace(invoiceCode)) src = await svc.GetInvoiceByCodeAsync(invoiceCode);
        else src = all.FirstOrDefault(x => x.FlagCktm == "1") ?? all.FirstOrDefault();

        ViewBag.SourceInvoice = src;
        var model = BuildCopyViewModel(src, isCktm: true);
        return View(model);
    }

    [HttpPost("/Invoice/CopyAndCreateCKTM/{sourceId:int?}")]
    [HttpPost("/Invoice_Invoice/CopyAndCreateCKTM/{sourceId:int?}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CopyAndCreateCKTM(int sourceId, Invoice form, List<InvoiceDtl>? details, string? actionType = null)
    {
        var actor = User?.Identity?.Name ?? "admin";
        var (ok, msg, created) = await svc.CopyAndCreateInvoiceAsync(sourceId, form, details, isCktm: true, actor);
        if (!ok)
        {
            TempData["Error"] = msg;
            return RedirectToAction(nameof(CopyAndCreateCKTM), new { sourceId });
        }
        if (string.Equals(actionType, "sign", StringComparison.OrdinalIgnoreCase))
        {
            var (sok, smsg, _) = await svc.SignInvoiceAsync(created!.Id, DateTime.Today, form.SerialNumberCa, actor);
            TempData[sok ? "Success" : "Error"] = smsg;
        }
        else TempData["Success"] = msg;
        return RedirectToAction(nameof(Detail), new { id = created!.Id });
    }

    // Port 1:1 Views/Invoice_Invoice/CopyAndCreate.cshtml — Invoice_Invoice (Nhân bản & tạo mới HĐ thường)
    [HttpGet("/Invoice/CopyAndCreate/{sourceId:int?}")]
    [HttpGet("/Invoice_Invoice/CopyAndCreate/{sourceId:int?}")]
    public async Task<IActionResult> CopyAndCreate(int? sourceId, string? invoiceCode = null)
    {
        var all = await svc.InvoicesAsync(null, null);
        ViewBag.AllInvoices = all;
        ViewBag.Nnts = await svc.NntsAsync();
        Invoice? src = null;
        if (sourceId.HasValue) src = await svc.GetInvoiceAsync(sourceId.Value);
        else if (!string.IsNullOrWhiteSpace(invoiceCode)) src = await svc.GetInvoiceByCodeAsync(invoiceCode);
        else src = all.FirstOrDefault(x => x.FlagCktm != "1") ?? all.FirstOrDefault();

        ViewBag.SourceInvoice = src;
        var model = BuildCopyViewModel(src, isCktm: false);
        return View(model);
    }

    [HttpPost("/Invoice/CopyAndCreate/{sourceId:int?}")]
    [HttpPost("/Invoice_Invoice/CopyAndCreate/{sourceId:int?}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CopyAndCreate(int sourceId, Invoice form, List<InvoiceDtl>? details, string? actionType = null)
    {
        var actor = User?.Identity?.Name ?? "admin";
        var (ok, msg, created) = await svc.CopyAndCreateInvoiceAsync(sourceId, form, details, isCktm: false, actor);
        if (!ok)
        {
            TempData["Error"] = msg;
            return RedirectToAction(nameof(CopyAndCreate), new { sourceId });
        }
        if (string.Equals(actionType, "sign", StringComparison.OrdinalIgnoreCase))
        {
            var (sok, smsg, _) = await svc.SignInvoiceAsync(created!.Id, DateTime.Today, form.SerialNumberCa, actor);
            TempData[sok ? "Success" : "Error"] = smsg;
        }
        else TempData["Success"] = msg;
        return RedirectToAction(nameof(Detail), new { id = created!.Id });
    }

    private static Invoice BuildCopyViewModel(Invoice? src, bool isCktm)
    {
        if (src == null)
        {
            return new Invoice
            {
                InvoiceCode = (isCktm ? "CPCKTM" : "CPINV") + DateTime.UtcNow.ToString("yyyyMMddHHmmss"),
                InvoiceType = "01GTKT",
                TInvoiceCode = isCktm ? "MAU_01GTKT_CKTM" : "MAU_01GTKT_001",
                InvoiceTGroupCode = "MAUNVAT",
                FormNo = "1",
                Symbol = "1C" + DateTime.Today.ToString("yy") + "TAA",
                SourceInvoiceCode = SourceInvoiceCodes.Root,
                InvoiceAdjType = InvoiceAdjTypes.Normal,
                FlagCktm = isCktm ? "1" : "0",
                DeclareDate = isCktm ? DateTime.Today.ToString("yyyy-MM-dd") : null,
                PaymentMethodCode = "TMCK",
                CurrencyCode = "VND",
                CurrencyRate = 1m,
                IssuedDate = DateTime.Today
            };
        }
        return new Invoice
        {
            NntId = src.NntId,
            InvoiceCode = (isCktm ? "CPCKTM" : "CPINV") + DateTime.UtcNow.ToString("yyyyMMddHHmmss"),
            InvoiceType = src.InvoiceType ?? "01GTKT",
            InvoiceType2 = src.InvoiceType2,
            TInvoiceCode = src.TInvoiceCode ?? (isCktm ? "MAU_01GTKT_CKTM" : "MAU_01GTKT_001"),
            InvoiceTGroupCode = src.InvoiceTGroupCode ?? "MAUNVAT",
            FormNo = src.FormNo ?? "1",
            Symbol = src.Symbol,
            No = "",
            SourceInvoiceCode = SourceInvoiceCodes.Root,
            InvoiceAdjType = InvoiceAdjTypes.Normal,
            RefNo = "",
            FlagCktm = isCktm ? "1" : "0",
            FlagConfirm = src.FlagConfirm,
            FlagGiamTru20 = src.FlagGiamTru20,
            DeclareNo = isCktm ? src.DeclareNo : null,
            DeclareDate = isCktm ? (src.DeclareDate ?? DateTime.Today.ToString("yyyy-MM-dd")) : null,
            IssuedDate = DateTime.Today,
            CustomerNntCode = src.CustomerNntCode,
            BuyerName = src.BuyerName,
            CustomerNntBuyerName = src.CustomerNntBuyerName,
            BuyerMst = src.BuyerMst,
            BuyerAddress = src.BuyerAddress,
            GovIdType = src.GovIdType,
            GovId = src.GovId,
            CustomerNntEmail = src.CustomerNntEmail,
            EmailSend = src.EmailSend ?? src.CustomerNntEmail,
            CustomerNntPhone = src.CustomerNntPhone,
            CustomerNntAccNo = src.CustomerNntAccNo,
            CustomerNntBankName = src.CustomerNntBankName,
            PaymentMethodCode = src.PaymentMethodCode,
            CurrencyCode = src.CurrencyCode,
            CurrencyRate = src.CurrencyCode == "VND" ? 1m : src.CurrencyRate,
            Amount = src.Amount,
            VatRate = src.VatRate,
            TotalValFees = src.TotalValFees,
            TotalValDiscount = src.TotalValDiscount,
            TotalValVatOverride = src.TotalValVatOverride,
            TotalValPmt = src.TotalValPmt,
            AmountInWords = src.AmountInWords,
            InvoiceCf1 = src.InvoiceCf1,
            InvoiceCf2 = src.InvoiceCf2,
            InvoiceCf3 = src.InvoiceCf3,
            InvoiceCf4 = src.InvoiceCf4,
            InvoiceCf5 = src.InvoiceCf5,
            InvoiceCf6 = src.InvoiceCf6,
            InvoiceCf7 = src.InvoiceCf7,
            InvoiceCf8 = src.InvoiceCf8,
            InvoiceCf9 = src.InvoiceCf9,
            InvoiceCf10 = src.InvoiceCf10,
            Remark = src.Remark,
            Details = src.Details.OrderBy(d => d.Idx).ToList()
        };
    }

    public async Task<IActionResult> Detail(int id)
    {
        var inv = await svc.GetInvoiceAsync(id);
        if (inv == null) return NotFound();
        ViewBag.Messages = await svc.MessagesAsync(id);
        return View(inv);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Transmit(int id)
    {
        var (ok, msg) = await svc.TransmitAsync(id);
        TempData[ok ? "Success" : "Error"] = msg; return RedirectToAction(nameof(Detail), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var (ok, msg) = await svc.CancelAsync(id);
        TempData[ok ? "Success" : "Error"] = msg; return RedirectToAction(nameof(Detail), new { id });
    }
}

public class TempInvoiceController(ITvanService svc) : Controller
{
    // Port 1:1 Views/Invoice_TempInvoice/CreateReportbro.cshtml — Invoice_TempInvoice
    [HttpGet("/TempInvoice/CreateReportbro/{id:int?}")]
    [HttpGet("/Invoice_TempInvoice/CreateReportbro/{id:int?}")]
    public async Task<IActionResult> CreateReportbro(int? id)
    {
        ViewBag.TempInvoices = await svc.TempInvoicesAsync();
        ViewBag.Nnts = await svc.NntsAsync();
        TempInvoice? model = id.HasValue ? await svc.GetTempInvoiceAsync(id.Value) : null;
        model ??= new TempInvoice
        {
            TInvoiceCode = $"RB_{DateTime.UtcNow:yyyyMMddHHmmss}",
            InvoiceType = "01GTKT",
            FormNo = "1",
            Symbol = "1C" + DateTime.Today.ToString("yy") + "TAA",
            InvoiceTGroupCode = "INVOICETEMGROUP_CUSTOMIZE",
            BatchNo = $"BK-{DateTime.Today:yyyyMMdd}-01",
            StartInvoiceNo = 1,
            EndInvoiceNo = 1000,
            FlagCqtCode = "C",
            Status = "DRAFT",
            ReportbroJson = "{\"version\":2,\"documentProperties\":{\"pageFormat\":\"A4\",\"unit\":\"mm\",\"orientation\":\"portrait\"},\"docElements\":[{\"elementType\":\"text\",\"id\":1,\"content\":\"MẪU HÓA ĐƠN ĐIỆN TỬ REPORTBRO\"}],\"parameters\":[]}"
        };
        return View(model);
    }

    [HttpPost("/TempInvoice/CreateReportbro/{id:int?}")]
    [HttpPost("/Invoice_TempInvoice/CreateReportbro/{id:int?}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateReportbro(int? id, TempInvoice form, List<TempInvoiceItem>? items)
    {
        var actor = User?.Identity?.Name ?? "admin";
        if (id.HasValue && id.Value > 0)
        {
            var upd = new TempInvoiceUpdateInput
            {
                NntId = form.NntId,
                TInvoiceName = form.TInvoiceName,
                InvoiceType = form.InvoiceType,
                FormNo = form.FormNo,
                Symbol = form.Symbol,
                InvoiceTGroupCode = form.InvoiceTGroupCode,
                BatchNo = form.BatchNo,
                StartInvoiceNo = form.StartInvoiceNo,
                EndInvoiceNo = form.EndInvoiceNo,
                FlagCqtCode = form.FlagCqtCode,
                FlagStyleComma = form.FlagStyleComma,
                FlagActive = form.FlagActive,
                Status = form.Status,
                ReportbroJson = form.ReportbroJson,
                Note = form.Note,
                Items = items ?? new List<TempInvoiceItem>()
            };
            var (ok, msg, updated) = await svc.UpdateTempInvoiceAsync(id.Value, upd, actor);
            TempData[ok ? "Success" : "Error"] = msg;
            return RedirectToAction(nameof(CreateReportbro), new { id = updated?.Id ?? id.Value });
        }

        var (cok, cmsg, created) = await svc.CreateTempInvoiceAsync(form, items, actor);
        TempData[cok ? "Success" : "Error"] = cmsg;
        return cok ? RedirectToAction(nameof(CreateReportbro), new { id = created!.Id }) : RedirectToAction(nameof(CreateReportbro));
    }

    [HttpGet("/TempInvoice/ExportCsv/{id:int}")]
    public async Task<IActionResult> ExportCsv(int id)
    {
        var temp = await svc.GetTempInvoiceAsync(id);
        if (temp == null) return NotFound();
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Idx,ItemCode,ItemName,Unit,Quantity,UnitPrice,AmountWithoutVAT,VatRate,VatAmount,TotalAmount,Note");
        foreach (var it in temp.Items.OrderBy(x => x.Idx))
        {
            sb.AppendLine($"{it.Idx},\"{it.ItemCode}\",\"{it.ItemName.Replace("\"", "\"\"")}\",\"{it.Unit}\",{it.Quantity},{it.UnitPrice},{it.AmountWithoutVat},{it.VatRate},{it.VatAmount},{it.TotalAmount},\"{it.Note?.Replace("\"", "\"\"")}\"");
        }
        var bytes = System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"temp-invoice-{temp.TInvoiceCode}.csv");
    }
}

public class LookupController(ITvanService svc) : Controller
{
    [Route("Lookup/{code?}")]
    public async Task<IActionResult> Index(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return View("Search");
        ViewBag.Code = code;
        var inv = await svc.LookupByCodeAsync(code);
        if (inv == null) { ViewBag.NotFound = true; return View("Search"); }
        return View(inv);
    }
}

public class OrgController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        Request.Cookies.TryGetValue(TenantContext.CookieName, out var curKey);
        ViewBag.CurrentKey = curKey ?? TenantContext.DefaultApiKey;
        return View(await db.Orgs.IgnoreQueryFilters().OrderBy(o => o.CreatedAt).ToListAsync());
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) { TempData["Error"] = "Cần tên tổ chức."; return RedirectToAction(nameof(Index)); }
        var org = new Org { Name = name.Trim(), ApiKey = "tvan_" + Guid.NewGuid().ToString("N") };
        db.Orgs.Add(org); await db.SaveChangesAsync();
        SetCookies(org.ApiKey, org.Name);
        TempData["Success"] = $"Đã tạo & chuyển sang \"{org.Name}\"."; return RedirectToAction("Index", "Home");
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Switch(string apiKey)
    {
        var org = await db.Orgs.IgnoreQueryFilters().FirstOrDefaultAsync(o => o.ApiKey == apiKey);
        if (org == null) { TempData["Error"] = "Không tìm thấy."; return RedirectToAction(nameof(Index)); }
        SetCookies(org.ApiKey, org.Name); return RedirectToAction("Index", "Home");
    }
    private void SetCookies(string k, string n)
    {
        var o = new CookieOptions { IsEssential = true, Expires = DateTimeOffset.UtcNow.AddDays(30) };
        Response.Cookies.Append(TenantContext.CookieName, k, o); Response.Cookies.Append("org_name", n, o);
    }
}
