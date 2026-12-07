using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Models;
using MiniTVAN.Services;

namespace MiniTVAN.Controllers;

public class HomeController : Controller
{
    // SPA React ở "/" (phục vụ trực tiếp, không redirect /index.html). Trang tra cứu công khai /Lookup (Razor) giữ nguyên.
    public IActionResult Index([FromServices] IWebHostEnvironment env)
        => PhysicalFile(Path.Combine(env.WebRootPath, "index.html"), "text/html; charset=utf-8");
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
        return View(new Nnt { DlCode = "VINATVAN", QtyLicense = 1, NntType = "DN" });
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
        string? verCode,
        string? password,
        string? confirmPassword,
        bool isUseCode = true,
        bool isAgreedTerms = false,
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
            VerCode = verCode,
            IsUseCode = isUseCode,
            IsAgreedTerms = isAgreedTerms,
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
        return View(new Nnt { DlCode = "VINATVAN", QtyLicense = 1, NntType = "DN" });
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

    // Port 1:1 Views/Register/CreateMaster.cshtml — Wizard 4 bước @model Mst_NNT + FormInfoFull + OS_Inos_Org + OS_Inos_User + Inos_LicOrder
    [HttpGet("/Register/CreateMaster/{id:int?}")]
    public async Task<IActionResult> CreateMaster(int? id)
    {
        var all = await svc.NetworksAsync();
        ViewBag.Registrations = all.Where(r => r.RegistrationType == "CREATE_MASTER").ToList();
        ViewBag.Packages = await svc.ServicePackagesAsync(activeOnly: true);
        var selectedReg = id.HasValue ? await svc.GetNetworkAsync(id.Value) : null;
        ViewBag.SelectedReg = selectedReg;
        var model = selectedReg?.Nnt ?? new Nnt { DlCode = "VINATVAN", QtyLicense = 1, NntType = "DN" };
        return View(model);
    }

    [HttpPost("/Register/CreateMaster/{id:int?}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateMaster(
        int? id,
        Nnt nnt,
        string? packageIds,
        string? discountCode,
        decimal discountAmount,
        decimal totalAmount,
        decimal totalAmountActual,
        string? userCode,
        string? userFullName,
        string? verCode,
        string? password,
        string? confirmPassword,
        bool isAgreedTerms = false,
        string? paymentMethod = "VNPAY",
        string? paymentAction = null,
        string? orderRemark = null)
    {
        if (id.HasValue && id.Value > 0)
        {
            var status = string.Equals(paymentAction, "later", StringComparison.OrdinalIgnoreCase) ? "LATER"
                : string.Equals(paymentAction, "pay", StringComparison.OrdinalIgnoreCase) ? "PAID"
                : null;
            var (uok, umsg, _) = await svc.UpdateMasterRegistrationAsync(id.Value, paymentMethod, status, nnt.ContactName, nnt.ContactPhone, orderRemark);
            TempData[uok ? "Success" : "Error"] = umsg;
            return RedirectToAction(nameof(CreateMaster), new { id = id.Value });
        }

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
            VerCode = verCode,
            IsAgreedTerms = isAgreedTerms,
            PaymentMethod = paymentMethod,
            OrderStatus = string.Equals(paymentAction, "later", StringComparison.OrdinalIgnoreCase) ? "LATER"
                : string.Equals(paymentAction, "pay", StringComparison.OrdinalIgnoreCase) ? "PAID"
                : "PENDING",
            Remark = orderRemark
        };
        var (ok, msg, created) = await svc.CreateMasterRegistrationAsync(nnt, reg, password, confirmPassword, User?.Identity?.Name ?? "register");
        TempData[ok ? "Success" : "Error"] = msg;
        return ok ? RedirectToAction(nameof(CreateMaster), new { id = created!.Id }) : RedirectToAction(nameof(CreateMaster));
    }

    [HttpPost("/Register/PayMaster/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PayMaster(int id, string? paymentMethod = "VNPAY")
    {
        var (ok, msg, _) = await svc.PayMasterOrderAsync(id, paymentMethod);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(CreateMaster), new { id });
    }

    [HttpPost("/Register/LaterMaster/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LaterMaster(int id)
    {
        var (ok, msg, _) = await svc.DeferMasterOrderAsync(id);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(CreateMaster), new { id });
    }

    // Port 1:1 Views/Register/CreateNetworkNoCreateOrg.cshtml — NetworkRegistration + Mst_NNT (không tạo mới Org)
    [HttpGet("/Register/CreateNetworkNoCreateOrg")]
    public async Task<IActionResult> CreateNetworkNoCreateOrg()
    {
        ViewBag.Orgs = await svc.GetOrgsAsync();
        ViewBag.Packages = await svc.ServicePackagesAsync(activeOnly: true);
        var all = await svc.NetworksAsync();
        ViewBag.Registrations = all.Where(r => r.RegistrationType == "NETWORK_NO_ORG").ToList();
        return View(new Nnt { DlCode = "VINATVAN", QtyLicense = 1, NntType = "DN" });
    }

    [HttpPost("/Register/CreateNetworkNoCreateOrg")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateNetworkNoCreateOrg(
        Nnt nnt,
        Guid? parentOrgId,
        string? inosNetworkCode,
        string? packageType,
        string? packageIds,
        string? discountCode,
        decimal discountAmount,
        decimal totalAmount,
        decimal totalAmountActual,
        string? paymentMethod,
        string? paymentAction = null,
        bool isAgreedTerms = false,
        string? orderRemark = null)
    {
        var reg = new NetworkRegistration
        {
            ParentOrgId = parentOrgId,
            InosNetworkCode = inosNetworkCode,
            PackageType = packageType,
            IsAgreedTerms = isAgreedTerms,
            ShortName = nnt.ShortName,
            DlCode = nnt.DlCode,
            PackageIds = packageIds,
            QtyLicense = nnt.QtyLicense > 0 ? nnt.QtyLicense : 1,
            DiscountCode = discountCode,
            DiscountAmount = discountAmount,
            TotalAmount = totalAmount,
            TotalAmountActual = totalAmountActual,
            PaymentMethod = paymentMethod,
            OrderStatus = string.Equals(paymentAction, "pay", StringComparison.OrdinalIgnoreCase) ? "PAID"
                : string.Equals(paymentAction, "later", StringComparison.OrdinalIgnoreCase) ? "LATER"
                : "PENDING",
            Remark = orderRemark
        };
        var (ok, msg, _) = await svc.CreateNetworkNoCreateOrgAsync(nnt, reg, User?.Identity?.Name ?? "register");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(CreateNetworkNoCreateOrg));
    }

    // Port 1:1 Views/Register/BuyPackage.cshtml — ServicePackage + PackageOrder
    [HttpGet("/Register/BuyPackage")]
    public async Task<IActionResult> BuyPackage(string? taxCode = null, int? paymentStatus = null)
    {
        ViewBag.Packages = await svc.ServicePackagesAsync(activeOnly: true);
        ViewBag.Nnts = await svc.NntsAsync();
        ViewBag.Orders = await svc.PackageOrdersAsync(taxCode, paymentStatus);
        ViewBag.TaxCode = taxCode;
        ViewBag.PaymentStatus = paymentStatus;
        return View(new PackageOrderCreateInput { Quantity = 1, PaymentMethod = "VNPAY" });
    }

    [HttpPost("/Register/BuyPackage")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BuyPackage(PackageOrderCreateInput input)
    {
        var (ok, msg, _) = await svc.CreatePackageOrderAsync(input, User?.Identity?.Name ?? "register");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(BuyPackage), new { taxCode = input.TaxCode });
    }

    [HttpPost("/Register/PayPackageOrder/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PayPackageOrder(int id, string? paymentMethod = null)
    {
        var (ok, msg, _) = await svc.PayPackageOrderAsync(id, paymentMethod, User?.Identity?.Name ?? "payment");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(BuyPackage));
    }

    [HttpPost("/Register/CancelPackageOrder/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelPackageOrder(int id)
    {
        var (ok, msg, _) = await svc.CancelPackageOrderAsync(id, User?.Identity?.Name ?? "register");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(BuyPackage));
    }

    // Port 1:1 Views/Register/MauNVAT.cshtml — InvoiceTemplateConfig (Mst_Template)
    [HttpGet("/Register/MauNVAT/{id:int?}")]
    public Task<IActionResult> MauNVAT(int? id, string? invoiceTemplate = null, string? invoiceSeries = null, string? templateName = null)
        => LoadTemplateConfigViewAsync("MAUNVAT", nameof(MauNVAT), id, invoiceTemplate, invoiceSeries, templateName);

    [HttpPost("/Register/MauNVAT/{id:int?}")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> MauNVAT(int? id, InvoiceTemplateConfig form)
        => SaveTemplateConfigViewAsync("MAUNVAT", nameof(MauNVAT), id, form);

    [HttpPost("/Register/ActivateMauNVAT/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ActivateMauNVAT(int id, bool setDefault = true)
    {
        var (ok, msg, _) = await svc.ActivateInvoiceTemplateConfigAsync(id, setDefault, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(MauNVAT), new { id });
    }

    [HttpPost("/Register/DeleteMauNVAT/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteMauNVAT(int id)
    {
        var (ok, msg) = await svc.DeleteInvoiceTemplateConfigAsync(id);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(MauNVAT));
    }

    // ===== Wave 5 Screens 1..9: Register/* =====
    // 1. Port 1:1 Views/Register/ForgetPassword.cshtml — PasswordResetRequest
    [HttpGet("/Register/ForgetPassword")]
    public async Task<IActionResult> ForgetPassword(string? email = null)
    {
        ViewBag.Requests = await svc.PasswordResetRequestsAsync(email);
        ViewBag.FilterEmail = email;
        return View();
    }

    [HttpPost("/Register/ForgetPassword")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgetPasswordPost(string email)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var (ok, msg, req) = await svc.CreatePasswordResetAsync(email, ip);
        TempData[ok ? "Success" : "Error"] = msg;
        return ok ? RedirectToAction(nameof(ResetPassword), new { email = req!.Email, code = req.ResetCode }) : RedirectToAction(nameof(ForgetPassword), new { email });
    }

    // 2. Port 1:1 Views/Register/ResetPassword.cshtml — PasswordResetRequest
    [HttpGet("/Register/ResetPassword")]
    public async Task<IActionResult> ResetPassword(string? email = null, string? code = null)
    {
        ViewBag.EmailReset = email;
        ViewBag.Code = code;
        ViewBag.Requests = await svc.PasswordResetRequestsAsync(email);
        return View();
    }

    [HttpPost("/Register/ResetPassword")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(string email, string code, string pass, string confPass)
    {
        var (ok, msg, _) = await svc.ResetPasswordAsync(email, code, pass, confPass);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(ResetPassword), new { email, code });
    }

    // 3. Port 1:1 Views/Register/Active.cshtml — Mst_NNT + UserActivationLog
    [HttpGet("/Register/Active")]
    public async Task<IActionResult> Active(string? mst = null)
    {
        if (!string.IsNullOrWhiteSpace(mst))
        {
            var (ok, msg, log) = await svc.ActivateNntByMstAsync(mst, User?.Identity?.Name ?? "active");
            ViewBag.Success = ok ? "1" : "0";
            ViewBag.Message = msg;
            ViewBag.ActiveLog = log;
        }
        ViewBag.Nnts = await svc.NntsAsync();
        ViewBag.Logs = await svc.UserActivationLogsAsync(mst);
        ViewBag.Mst = mst;
        return View();
    }

    [HttpPost("/Register/Active")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ActivePost(string mst)
    {
        var (ok, msg, _) = await svc.ActivateNntByMstAsync(mst, User?.Identity?.Name ?? "active");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Active), new { mst });
    }

    // 4. Port 1:1 Views/Register/ActiveAccount.cshtml — UserActivationLog + NetworkRegistration
    [HttpGet("/Register/ActiveAccount")]
    public async Task<IActionResult> ActiveAccount(string? uuid = null, string? networkid = null)
    {
        if (!string.IsNullOrWhiteSpace(uuid) || !string.IsNullOrWhiteSpace(networkid))
        {
            var (ok, msg, log) = await svc.ActivateAccountAsync(uuid ?? "", networkid ?? "", User?.Identity?.Name ?? "activate");
            ViewBag.Success = ok ? "1" : "0";
            ViewBag.DetailErr = ok ? "" : msg;
            ViewBag.Message = msg;
            ViewBag.ActiveLog = log;
        }
        ViewBag.Uuid = uuid;
        ViewBag.NetworkId = networkid;
        ViewBag.Registrations = await svc.NetworksAsync();
        ViewBag.Logs = await svc.UserActivationLogsAsync();
        return View();
    }

    [HttpPost("/Register/ActiveAccount")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ActiveAccountPost(string uuid, string networkid)
    {
        var (ok, msg, _) = await svc.ActivateAccountAsync(uuid, networkid, User?.Identity?.Name ?? "activate");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(ActiveAccount), new { uuid, networkid });
    }

    // 5. Port 1:1 Views/Register/VnPayReturn.cshtml — PaymentOrderVnp (PmtOrd_PaymentOrderVnp)
    [HttpGet("/Register/VnPayReturn")]
    public async Task<IActionResult> VnPayReturn(
        [FromQuery(Name = "vnp_TxnRef")] string? vnpTxnRef = null,
        [FromQuery(Name = "vnp_ResponseCode")] string? vnpResponseCode = null,
        [FromQuery(Name = "vnp_Amount")] string? vnpAmount = null,
        [FromQuery(Name = "vnp_BankCode")] string? vnpBankCode = null,
        [FromQuery(Name = "vnp_BankTranNo")] string? vnpBankTranNo = null,
        [FromQuery(Name = "vnp_CardType")] string? vnpCardType = null,
        [FromQuery(Name = "vnp_OrderInfo")] string? vnpOrderInfo = null,
        [FromQuery(Name = "vnp_PayDate")] string? vnpPayDate = null,
        [FromQuery(Name = "vnp_TmnCode")] string? vnpTmnCode = null,
        [FromQuery(Name = "vnp_TransactionNo")] string? vnpTransactionNo = null,
        [FromQuery(Name = "vnp_SecureHashType")] string? vnpSecureHashType = null,
        [FromQuery(Name = "vnp_SecureHash")] string? vnpSecureHash = null)
    {
        if (!string.IsNullOrWhiteSpace(vnpTxnRef))
        {
            var input = new VnPayReturnInput
            {
                VnpTxnRef = vnpTxnRef, VnpResponseCode = vnpResponseCode, VnpAmount = vnpAmount,
                VnpBankCode = vnpBankCode, VnpBankTranNo = vnpBankTranNo, VnpCardType = vnpCardType,
                VnpOrderInfo = vnpOrderInfo, VnpPayDate = vnpPayDate, VnpTmnCode = vnpTmnCode,
                VnpTransactionNo = vnpTransactionNo, VnpSecureHashType = vnpSecureHashType,
                VnpSecureHash = vnpSecureHash
            };
            var (_, msg, tx) = await svc.ProcessVnPayReturnAsync(input, User?.Identity?.Name ?? "vnpay");
            ViewBag.FlagShowPopup = tx?.FlagShowPopup ?? "0";
            ViewBag.ResultMessage = msg;
            ViewBag.CurrentTx = tx;
        }
        ViewBag.Orders = await svc.PackageOrdersAsync();
        ViewBag.Registrations = await svc.NetworksAsync();
        ViewBag.Transactions = await svc.PaymentOrderVnpsAsync();
        return View();
    }

    [HttpPost("/Register/VnPayReturn")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VnPayReturnPost(VnPayReturnInput input, bool autoSign = false)
    {
        if (autoSign && string.IsNullOrWhiteSpace(input.VnpSecureHash))
            input.VnpSecureHash = svc.ComputeVnPaySignature(input);
        var (ok, msg, tx) = await svc.ProcessVnPayReturnAsync(input, User?.Identity?.Name ?? "vnpay");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(VnPayReturn));
    }

    // 6. Port 1:1 Views/Register/ShowPopupGenNetwork.cshtml — NetworkRegistration + Org + Nnt
    [HttpGet("/Register/ShowPopupGenNetwork")]
    public async Task<IActionResult> ShowPopupGenNetwork(string? paymentCode = null, string? mst = null)
    {
        ViewBag.PaymentCode = paymentCode;
        ViewBag.Mst = mst;
        ViewBag.Registrations = await svc.NetworksAsync();
        ViewBag.Orders = await svc.PackageOrdersAsync();
        return View();
    }

    [HttpPost("/Register/CheckOrderStatus")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckOrderStatus(string? paymentCode = null, int? orderId = null, string? mst = null)
    {
        var (ok, msg, res) = await svc.CheckOrderStatusAndGenNetworkAsync(paymentCode, orderId, mst, User?.Identity?.Name ?? "gennetwork");
        TempData[ok && res?.Status == "APPROVED" ? "Success" : (ok ? "Success" : "Error")] = msg;
        return RedirectToAction(nameof(ShowPopupGenNetwork), new { paymentCode = res?.PaymentCode ?? paymentCode, mst = res?.Mst ?? mst });
    }

    // 7. Port 1:1 Views/Register/Mau1VAT.cshtml — InvoiceTemplateConfig (GroupCode = MAU1VAT)
    [HttpGet("/Register/Mau1VAT/{id:int?}")]
    public Task<IActionResult> Mau1VAT(int? id, string? invoiceTemplate = null, string? invoiceSeries = null, string? templateName = null)
        => LoadTemplateConfigViewAsync("MAU1VAT", nameof(Mau1VAT), id, invoiceTemplate, invoiceSeries, templateName);

    [HttpPost("/Register/Mau1VAT/{id:int?}")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Mau1VAT(int? id, InvoiceTemplateConfig form)
        => SaveTemplateConfigViewAsync("MAU1VAT", nameof(Mau1VAT), id, form);

    // 8. Port 1:1 Views/Register/MauBasic.cshtml — InvoiceTemplateConfig (GroupCode = MAUBASIC)
    [HttpGet("/Register/MauBasic/{id:int?}")]
    public Task<IActionResult> MauBasic(int? id, string? invoiceTemplate = null, string? invoiceSeries = null, string? templateName = null)
        => LoadTemplateConfigViewAsync("MAUBASIC", nameof(MauBasic), id, invoiceTemplate, invoiceSeries, templateName);

    [HttpPost("/Register/MauBasic/{id:int?}")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> MauBasic(int? id, InvoiceTemplateConfig form)
        => SaveTemplateConfigViewAsync("MAUBASIC", nameof(MauBasic), id, form);

    // 9. Port 1:1 Views/Register/MauKHX20.cshtml — InvoiceTemplateConfig (GroupCode = MAUKHX20)
    [HttpGet("/Register/MauKHX20/{id:int?}")]
    public Task<IActionResult> MauKHX20(int? id, string? invoiceTemplate = null, string? invoiceSeries = null, string? templateName = null)
        => LoadTemplateConfigViewAsync("MAUKHX20", nameof(MauKHX20), id, invoiceTemplate, invoiceSeries, templateName);

    [HttpPost("/Register/MauKHX20/{id:int?}")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> MauKHX20(int? id, InvoiceTemplateConfig form)
        => SaveTemplateConfigViewAsync("MAUKHX20", nameof(MauKHX20), id, form);

    [HttpPost("/Register/ActivateTemplate/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ActivateTemplate(int id, string returnAction = "MauNVAT", bool setDefault = true)
    {
        var (ok, msg, _) = await svc.ActivateInvoiceTemplateConfigAsync(id, setDefault, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(returnAction, new { id });
    }

    [HttpPost("/Register/DeleteTemplate/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteTemplate(int id, string returnAction = "MauNVAT")
    {
        var (ok, msg) = await svc.DeleteInvoiceTemplateConfigAsync(id);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(returnAction);
    }

    // Wave 6 Screen 8: Port 1:1 Views/Register/FormInfoFull.cshtml — Mst_NNT
    [HttpGet("/Register/FormInfoFull/{id:int?}")]
    public async Task<IActionResult> FormInfoFull(int? id)
    {
        var nnts = await svc.NntsAsync();
        ViewBag.Nnts = nnts;
        var model = id.HasValue && id.Value > 0 ? await svc.GetNntAsync(id.Value) : nnts.FirstOrDefault();
        model ??= new Nnt();
        return View(model);
    }

    [HttpPost("/Register/FormInfoFull/{id:int?}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> FormInfoFull(int? id, FormInfoFullInput input)
    {
        var (ok, msg, saved) = await svc.SaveFormInfoFullAsync(id, input, User?.Identity?.Name ?? "register");
        TempData[ok ? "Success" : "Error"] = msg;
        return saved != null ? RedirectToAction(nameof(FormInfoFull), new { id = saved.Id }) : RedirectToAction(nameof(FormInfoFull));
    }

    // Wave 6 Screen 9: Port 1:1 Views/Register/CustomerX201VAT.cshtml — Invoice_Invoice
    [HttpGet("/Register/CustomerX201VAT")]
    public async Task<IActionResult> CustomerX201VAT(int? id = null, string? invoiceCode = null)
    {
        ViewBag.Invoices = await svc.InvoicesAsync(null, null);
        var model = await svc.GetInvoiceRenderAsync(id, invoiceCode);
        return View(model);
    }

    // Wave 6 Screen 10: Port 1:1 Views/Register/ViewInvoice1VAT.cshtml — Invoice_Invoice
    [HttpGet("/Register/ViewInvoice1VAT")]
    public async Task<IActionResult> ViewInvoice1VAT(int? id = null, string? invoiceCode = null)
    {
        ViewBag.Invoices = await svc.InvoicesAsync(null, null);
        var model = await svc.GetInvoiceRenderAsync(id, invoiceCode);
        return View(model);
    }

    // Wave 6 Screen 11: Port 1:1 Views/Register/ViewInvoiceMultiPage.cshtml — Invoice_Invoice
    [HttpGet("/Register/ViewInvoiceMultiPage")]
    public async Task<IActionResult> ViewInvoiceMultiPage(int? id = null, string? invoiceCode = null, int pageSize = 10, int page = 1)
    {
        ViewBag.Invoices = await svc.InvoicesAsync(null, null);
        var model = await svc.GetInvoiceRenderAsync(id, invoiceCode, pageSize, page);
        return View(model);
    }

    // Wave 7 Screen 2: Port 1:1 Views/Register/CreateOld.cshtml — Đăng ký sử dụng dịch vụ HĐĐT (bản cũ 4 bước)
    [HttpGet("/Register/CreateOld")]
    public async Task<IActionResult> CreateOld()
    {
        var all = await svc.NetworksAsync();
        ViewBag.Registrations = all.Where(r => r.RegistrationType == "CREATE_OLD" || r.RegistrationType == "CREATE").ToList();
        ViewBag.Packages = await svc.ServicePackagesAsync(activeOnly: true);
        return View("~/Views/Register/CreateOld.cshtml", new Nnt { DlCode = "VINATVAN", QtyLicense = 1, NntType = "DN" });
    }

    [HttpPost("/Register/CreateOld")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateOld(
        Nnt nnt,
        string? packageIds,
        string? discountCode,
        decimal discountAmount,
        decimal totalAmount,
        decimal totalAmountActual,
        string? userCode,
        string? userFullName,
        string? verCode,
        string? password,
        string? confirmPassword,
        bool isUseCode = true,
        bool isAgreedTerms = false,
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
            VerCode = verCode,
            IsUseCode = isUseCode,
            IsAgreedTerms = isAgreedTerms,
            PaymentMethod = paymentMethod,
            ContractStartDate = contractStartDate,
            ContractEndDate = contractEndDate,
            AgencyTaxCode = agencyTaxCode,
            PartnerCode = partnerCode,
            Remark = orderRemark
        };
        var (ok, msg, _) = await svc.CreateOldRegistrationAsync(nnt, reg, password, confirmPassword, User?.Identity?.Name ?? "register");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(CreateOld));
    }

    // Wave 7 Screen 4: Port 1:1 Views/Register/FormInfoSimple.cshtml — Mst_NNT + agent/formInfoSimple
    [HttpGet("/Register/FormInfoSimple/{id:int?}")]
    [HttpGet("/agent/formInfoSimple/{id:int?}")]
    public async Task<IActionResult> FormInfoSimple(int? id)
    {
        var nnts = await svc.NntsAsync();
        ViewBag.Nnts = nnts;
        ViewBag.Provinces = await svc.ProvincesAsync(null, true);
        var model = id.HasValue && id.Value > 0 ? await svc.GetNntAsync(id.Value) : nnts.FirstOrDefault();
        model ??= new Nnt { DlCode = "VINATVAN" };
        ViewBag.Districts = await svc.DistrictsAsync(model.ProvinceCode, null, true);
        return View("~/Views/Register/FormInfoSimple.cshtml", model);
    }

    [HttpPost("/Register/FormInfoSimple/{id:int?}")]
    [HttpPost("/agent/formInfoSimple/{id:int?}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> FormInfoSimple(int? id, FormInfoSimpleInput input)
    {
        var (ok, msg, saved) = await svc.SaveFormInfoSimpleAsync(id, input, User?.Identity?.Name ?? "register");
        TempData[ok ? "Success" : "Error"] = msg;
        return saved != null ? RedirectToAction(nameof(FormInfoSimple), new { id = saved.Id }) : RedirectToAction(nameof(FormInfoSimple));
    }

    // Wave 7 Screen 5: Port 1:1 Views/Register/GenerateQRCode.cshtml — Sinh mã QR tra cứu / thanh toán
    [HttpGet("/Register/GenerateQRCode")]
    public IActionResult GenerateQRCode(string? qrcode = null, bool partial = false)
    {
        var payload = string.IsNullOrWhiteSpace(qrcode) ? "https://tracuuhoadon.qinvoice.vn/?code=TVAN-DEMO" : qrcode.Trim();
        ViewBag.Payload = payload;
        ViewBag.QrDataUri = svc.GenerateQrSvgDataUri(payload);
        ViewBag.IsPartial = partial;
        return View("~/Views/Register/GenerateQRCode.cshtml");
    }

    private async Task<IActionResult> LoadTemplateConfigViewAsync(
        string groupCode, string viewName, int? id, string? invoiceTemplate, string? invoiceSeries, string? templateName)
    {
        ViewBag.Templates = await svc.InvoiceTemplateConfigsAsync(invoiceTemplate, invoiceSeries, templateName, null, groupCode);
        var nnts = await svc.NntsAsync();
        ViewBag.Nnts = nnts;
        ViewBag.FilterTemplate = invoiceTemplate;
        ViewBag.FilterSeries = invoiceSeries;
        ViewBag.FilterName = templateName;
        var model = id.HasValue ? await svc.GetInvoiceTemplateConfigAsync(id.Value) : null;
        var firstNnt = nnts.FirstOrDefault();
        model ??= new InvoiceTemplateConfig
        {
            TaxCode = firstNnt?.Mst ?? "0101243150",
            SellerName = firstNnt?.Name ?? "Công ty CP Ô tô Đông Đô",
            SellerAddress = firstNnt?.Address,
            SellerPhone = firstNnt?.NntPhone,
            SellerBankAccount = firstNnt != null ? $"{firstNnt.AccNo} - {firstNnt.BankName}" : null,
            InvoiceTemplate = "1",
            InvoiceSeries = "1C" + DateTime.Today.ToString("yy") + "TAA",
            TemplateType = "C",
            GroupCode = groupCode,
            BannerColor = groupCode == "MAUKHX20" ? "#228B22" : null,
            InvoiceTitleEn = groupCode == "MAUKHX20" ? "V.A.T INVOICE" : null,
            XmlContent = groupCode == "MAU1VAT" ? svc.BuildMau1VatXmlPreview(firstNnt?.Mst ?? "0101243150", firstNnt?.Name) : null,
            IsActive = true
        };
        if (groupCode == "MAU1VAT" && string.IsNullOrWhiteSpace(model.XmlContent))
            model.XmlContent = svc.BuildMau1VatXmlPreview(model.TaxCode, model.SellerName);
        return View(viewName, model);
    }

    private async Task<IActionResult> SaveTemplateConfigViewAsync(string groupCode, string actionName, int? id, InvoiceTemplateConfig form)
    {
        var actor = User?.Identity?.Name ?? "admin";
        form.GroupCode = groupCode;
        if (id.HasValue && id.Value > 0)
        {
            var upd = new InvoiceTemplateConfigUpdateInput
            {
                SellerName = form.SellerName,
                SellerAddress = form.SellerAddress,
                SellerPhone = form.SellerPhone,
                SellerBankAccount = form.SellerBankAccount,
                TemplateName = form.TemplateName,
                InvoiceTemplate = form.InvoiceTemplate,
                InvoiceSeries = form.InvoiceSeries,
                TemplateType = form.TemplateType,
                GroupCode = groupCode,
                LogoPath = form.LogoPath,
                BackgroundFile = form.BackgroundFile,
                BannerColor = form.BannerColor,
                InvoiceTitleEn = form.InvoiceTitleEn,
                XmlContent = form.XmlContent,
                FooterNote = form.FooterNote,
                IsDefault = form.IsDefault,
                IsActive = form.IsActive
            };
            var (ok, msg, updated) = await svc.UpdateInvoiceTemplateConfigAsync(id.Value, upd, actor);
            TempData[ok ? "Success" : "Error"] = msg;
            return RedirectToAction(actionName, new { id = updated?.Id ?? id.Value });
        }

        var (cok, cmsg, created) = await svc.CreateInvoiceTemplateConfigAsync(form, actor);
        TempData[cok ? "Success" : "Error"] = cmsg;
        return cok ? RedirectToAction(actionName, new { id = created!.Id }) : RedirectToAction(actionName);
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
    public async Task<IActionResult> ProvideNo(int id, string? returnUrl = null)
    {
        var (ok, msg, _) = await svc.ProvideInvoiceNoAsync(id, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/Invoice/DeleteDraft/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteDraft(int id, string? returnUrl = null)
    {
        var (ok, msg) = await svc.DeleteDraftInvoiceAsync(id, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        if (ok && !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/Invoice/ToggleLock/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleLock(int id, bool isLocked, string? returnUrl = null)
    {
        var (ok, msg, _) = await svc.SetInvoiceLockAsync(id, isLocked, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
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

    // Wave 8 Screen 1: Port 1:1 Views/Invoice_Invoice/Detail.cshtml — Invoice_Invoice
    [HttpGet("/Invoice/Detail/{id:int?}")]
    [HttpGet("/Invoice_Invoice/Detail/{id:int?}")]
    public async Task<IActionResult> Detail(int? id = null, string? invoiceCode = null)
    {
        Invoice? inv = null;
        if (id.HasValue && id.Value > 0)
            inv = await svc.GetInvoiceAsync(id.Value);
        else if (!string.IsNullOrWhiteSpace(invoiceCode))
            inv = await svc.GetInvoiceByCodeAsync(invoiceCode);
        else
            inv = (await svc.InvoicesAsync(null, null)).FirstOrDefault();

        if (inv == null) return NotFound();
        ViewBag.Messages = await svc.MessagesAsync(inv.Id);
        ViewBag.RenderModel = await svc.GetInvoiceRenderAsync(inv.Id);
        ViewBag.AllInvoices = await svc.InvoicesAsync(null, null);
        return View("~/Views/Invoice_Invoice/Detail.cshtml", inv);
    }

    // Wave 8 Screen 2: Port 1:1 Views/Invoice_Invoice/Search.cshtml — Invoice_Invoice
    [HttpGet("/Invoice/Search")]
    [HttpGet("/Invoice_Invoice/Search")]
    public async Task<IActionResult> Search([FromQuery] InvoiceFilter filter)
    {
        var paged = await svc.SearchInvoicesPagedAsync(filter);
        ViewBag.Filter = filter;
        ViewBag.Nnts = await svc.NntsAsync();
        ViewBag.Page = paged.Page;
        ViewBag.PageSize = paged.PageSize;
        ViewBag.TotalCount = paged.TotalCount;
        ViewBag.TotalPages = paged.TotalPages;
        return View("~/Views/Invoice_Invoice/Search.cshtml", paged.Items);
    }

    // Wave 8 Screen 3: Port 1:1 Views/Invoice_Invoice/ViewInvoice.cshtml — Invoice_Invoice
    [HttpGet("/Invoice/ViewInvoice/{id:int?}")]
    [HttpGet("/Invoice_Invoice/ViewInvoice/{id:int?}")]
    public async Task<IActionResult> ViewInvoice(int? id = null, string? invoiceCode = null, int pageSize = 50, int page = 1)
    {
        if (id.HasValue && id.Value > 0 && await svc.GetInvoiceAsync(id.Value) == null)
            return NotFound();
        ViewBag.Invoices = await svc.InvoicesAsync(null, null);
        var model = await svc.GetInvoiceRenderAsync(id, invoiceCode, pageSize, page);
        return View("~/Views/Invoice_Invoice/ViewInvoice.cshtml", model);
    }

    [HttpGet("/Invoice/DownloadXml/{id:int}")]
    [HttpGet("/Invoice_Invoice/DownloadXml/{id:int}")]
    public async Task<IActionResult> DownloadXml(int id)
    {
        var inv = await svc.GetInvoiceAsync(id);
        if (inv == null) return NotFound();
        var xml = svc.BuildInvoiceXml(inv);
        var bytes = System.Text.Encoding.UTF8.GetBytes(xml);
        var safeNo = string.IsNullOrWhiteSpace(inv.No) ? inv.Id.ToString() : inv.No;
        return File(bytes, "application/xml; charset=utf-8", $"invoice-{inv.Symbol}-{safeNo}.xml");
    }

    [HttpGet("/Invoice/DownloadPdf/{id:int}")]
    [HttpGet("/Invoice_Invoice/DownloadPdf/{id:int}")]
    public async Task<IActionResult> DownloadPdf(int id)
    {
        var render = await svc.GetInvoiceRenderAsync(id);
        if (render == null) return NotFound();
        var bytes = svc.BuildInvoicePdfBytes(render);
        var safeNo = string.IsNullOrWhiteSpace(render.Invoice.No) ? id.ToString() : render.Invoice.No;
        return File(bytes, "application/pdf", $"invoice-{render.Invoice.Symbol}-{safeNo}.pdf");
    }

    [HttpPost("/Invoice/Sign/{id:int}")]
    [HttpPost("/Invoice_Invoice/Sign/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sign(int id, DateTime? signedDate, string? serialNumberCa)
    {
        var (ok, msg, _) = await svc.SignInvoiceAsync(id, signedDate, serialNumberCa, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Detail), new { id });
    }

    [HttpPost("/Invoice/PrintConverted/{id:int}")]
    [HttpPost("/Invoice_Invoice/PrintConverted/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PrintConverted(int id)
    {
        var (ok, msg, _) = await svc.MarkPrintConvertedAsync(id, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Detail), new { id });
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

    // Port 1:1 Views/Invoice_Invoice/InvoiceOut.cshtml — InvoiceInput (Quản lý hóa đơn đầu vào)
    [HttpGet("/Invoice/InvoiceOut")]
    [HttpGet("/Invoice_Invoice/InvoiceOut")]
    public async Task<IActionResult> InvoiceOut([FromQuery] InvoiceInputFilter filter)
    {
        ViewBag.Filter = filter;
        ViewBag.Nnts = await svc.NntsAsync();
        return View(await svc.InvoiceInputsAsync(filter));
    }

    [HttpPost("/Invoice/CreateInvoiceOut")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateInvoiceOut(InvoiceInput form)
    {
        var (ok, msg, _) = await svc.CreateInvoiceInputAsync(form, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(InvoiceOut));
    }

    [HttpPost("/Invoice/VerifyInvoiceOut/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyInvoiceOut(int id, string status, string? verifyCode = null)
    {
        var (ok, msg, _) = await svc.VerifyInvoiceInputAsync(id, status, verifyCode, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(InvoiceOut));
    }

    [HttpPost("/Invoice/DeleteInvoiceOut/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteInvoiceOut(int id)
    {
        var (ok, msg) = await svc.DeleteInvoiceInputAsync(id);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(InvoiceOut));
    }

    [HttpGet("/Invoice/ExportInvoiceOutCsv")]
    public async Task<IActionResult> ExportInvoiceOutCsv([FromQuery] InvoiceInputFilter filter)
    {
        var rows = await svc.InvoiceInputsAsync(filter);
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("InvoiceCode,FormNo,Sign,InvoiceNo,InvoiceDate,SellerMst,SellerName,CustomerMst,TotalValInvoice,TotalValVat,TotalValPmt,PaymentMethodCode,InvoiceStatus,VerifyCqtCode");
        foreach (var r in rows)
            sb.AppendLine($"\"{r.InvoiceCode}\",\"{r.FormNo}\",\"{r.Sign}\",\"{r.InvoiceNo}\",{r.InvoiceDateUtc:yyyy-MM-dd},\"{r.Mst}\",\"{r.NntFullName.Replace("\"", "\"\"")}\",\"{r.CustomerMst}\",{r.TotalValInvoice},{r.TotalValVat},{r.TotalValPmt},{r.PaymentMethodCode},{r.InvoiceStatus},\"{r.InvoiceVerifyCqtCode}\"");
        var bytes = System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", "hoa-don-dau-vao.csv");
    }

    // Wave 5 Screen 10: Port 1:1 Views/Invoice_Invoice/AddCustomerNNT.cshtml — Mst_CustomerNNT
    [HttpGet("/Invoice/AddCustomerNNT/{id:int?}")]
    [HttpGet("/Invoice_Invoice/AddCustomerNNT/{id:int?}")]
    public async Task<IActionResult> AddCustomerNNT(int? id, [FromQuery] CustomerNntFilter filter)
    {
        var all = await svc.CustomerNntsAsync(filter);
        int pageSize = filter.PageSize > 0 ? filter.PageSize : 10;
        int page = Math.Max(0, filter.Page);
        int totalCount = all.Count;
        int pageCount = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        if (page >= pageCount) page = pageCount - 1;
        ViewBag.Customers = all.Skip(page * pageSize).Take(pageSize).ToList();
        ViewBag.TotalCount = totalCount;
        ViewBag.Page = page;
        ViewBag.PageSize = pageSize;
        ViewBag.PageCount = pageCount;
        ViewBag.Filter = filter;
        var nnts = await svc.NntsAsync();
        ViewBag.Nnts = nnts;
        var model = id.HasValue && id.Value > 0 ? await svc.GetCustomerNntAsync(id.Value) : null;
        model ??= new CustomerNnt { Mst = nnts.FirstOrDefault()?.Mst ?? "0101243150", CustomerNntType = "DN", FlagActive = "1" };
        return View(model);
    }

    [HttpPost("/Invoice/AddCustomerNNT/{id:int?}")]
    [HttpPost("/Invoice_Invoice/AddCustomerNNT/{id:int?}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddCustomerNNT(int? id, CustomerNnt form)
    {
        var actor = User?.Identity?.Name ?? "admin";
        if (id.HasValue && id.Value > 0)
        {
            var upd = new CustomerNntUpdateInput
            {
                CustomerMst = form.CustomerMst,
                NetworkId = form.NetworkId,
                AccCenterCode = form.AccCenterCode,
                CustomerNntName = form.CustomerNntName,
                CustomerNntType = form.CustomerNntType,
                CustomerNntAddress = form.CustomerNntAddress,
                CustomerNntEmail = form.CustomerNntEmail,
                CustomerNntPhone = form.CustomerNntPhone,
                CustomerNntFax = form.CustomerNntFax,
                ContactName = form.ContactName,
                ContactPhone = form.ContactPhone,
                ContactEmail = form.ContactEmail,
                CustomerNntDob = form.CustomerNntDob,
                ProvinceCode = form.ProvinceCode,
                ProvinceName = form.ProvinceName,
                DistrictCode = form.DistrictCode,
                DistrictName = form.DistrictName,
                AccNo = form.AccNo,
                BankName = form.BankName,
                GovIdType = form.GovIdType,
                GovId = form.GovId,
                Remark = form.Remark,
                FlagActive = form.FlagActive
            };
            var (ok, msg, updated) = await svc.UpdateCustomerNntAsync(id.Value, upd, actor);
            TempData[ok ? "Success" : "Error"] = msg;
            return RedirectToAction(nameof(AddCustomerNNT), new { id = updated?.Id ?? id.Value });
        }

        var (cok, cmsg, created) = await svc.CreateCustomerNntAsync(form, actor);
        TempData[cok ? "Success" : "Error"] = cmsg;
        return cok ? RedirectToAction(nameof(AddCustomerNNT), new { id = created!.Id }) : RedirectToAction(nameof(AddCustomerNNT));
    }

    [HttpPost("/Invoice/DeleteCustomerNNT/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCustomerNNT(int id)
    {
        var (ok, msg) = await svc.DeleteCustomerNntAsync(id);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(AddCustomerNNT));
    }

    // Wave 6 Screen 1: Port 1:1 Views/Invoice_Invoice/SearchCustomer.cshtml — Mst_CustomerNNT
    [HttpGet("/Invoice/SearchCustomer")]
    [HttpGet("/Invoice_Invoice/SearchCustomer")]
    public async Task<IActionResult> SearchCustomer([FromQuery] CustomerNntFilter filter, int? invoiceId = null)
    {
        var all = await svc.CustomerNntsAsync(filter);
        int pageSize = filter.PageSize > 0 ? filter.PageSize : 10;
        int page = Math.Max(0, filter.Page);
        int totalCount = all.Count;
        int pageCount = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        if (page >= pageCount) page = pageCount - 1;
        ViewBag.Filter = filter;
        ViewBag.InvoiceId = invoiceId;
        ViewBag.Invoices = await svc.InvoicesAsync(InvoiceStatus.Draft, null);
        ViewBag.Page = page;
        ViewBag.PageSize = pageSize;
        ViewBag.PageCount = pageCount;
        ViewBag.TotalCount = totalCount;
        return View(all.Skip(page * pageSize).Take(pageSize).ToList());
    }

    [HttpPost("/Invoice/SelectCustomer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SelectCustomer(int invoiceId, int customerId)
    {
        var (ok, msg, _) = await svc.AssignCustomerToInvoiceAsync(invoiceId, customerId, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(SearchCustomer), new { invoiceId });
    }

    // Wave 6 Screen 2: Port 1:1 Views/Invoice_Invoice/LoadTableHangHoa.cshtml — Invoice_InvoiceDtl
    [HttpGet("/Invoice/LoadTableHangHoa/{invoiceId:int?}")]
    [HttpGet("/Invoice_Invoice/LoadTableHangHoa/{invoiceId:int?}")]
    public async Task<IActionResult> LoadTableHangHoa(int? invoiceId = null)
    {
        var invoices = await svc.InvoicesAsync(null, null);
        ViewBag.Invoices = invoices;
        var inv = invoiceId.HasValue && invoiceId.Value > 0
            ? await svc.GetInvoiceAsync(invoiceId.Value)
            : invoices.FirstOrDefault(i => i.FlagCktm == "0") ?? invoices.FirstOrDefault();
        return View(inv);
    }

    [HttpPost("/Invoice/LoadTableHangHoa/{invoiceId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveTableHangHoa(int invoiceId, SaveHangHoaInput input)
    {
        var (ok, msg, _) = await svc.SaveInvoiceDetailsTableAsync(invoiceId, input, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadTableHangHoa), new { invoiceId });
    }

    // Wave 6 Screen 3: Port 1:1 Views/Invoice_Invoice/LoadTableHangHoa_CKTM.cshtml — Invoice_InvoiceDtl
    [HttpGet("/Invoice/LoadTableHangHoa_CKTM/{invoiceId:int?}")]
    [HttpGet("/Invoice_Invoice/LoadTableHangHoa_CKTM/{invoiceId:int?}")]
    public async Task<IActionResult> LoadTableHangHoa_CKTM(int? invoiceId = null)
    {
        var invoices = await svc.InvoicesAsync(null, null);
        ViewBag.Invoices = invoices;
        var inv = invoiceId.HasValue && invoiceId.Value > 0
            ? await svc.GetInvoiceAsync(invoiceId.Value)
            : invoices.FirstOrDefault(i => i.FlagCktm == "1") ?? invoices.FirstOrDefault();
        return View(inv);
    }

    [HttpPost("/Invoice/LoadTableHangHoa_CKTM/{invoiceId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveTableHangHoaCktm(int invoiceId, SaveHangHoaInput input)
    {
        input.FlagCktm = true;
        var (ok, msg, _) = await svc.SaveInvoiceDetailsTableAsync(invoiceId, input, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadTableHangHoa_CKTM), new { invoiceId });
    }

    // Wave 6 Screen 4: Port 1:1 Views/Invoice_Invoice/LoadInvoice_TempInvoice.cshtml — Invoice_TempInvoice
    [HttpGet("/Invoice/LoadInvoice_TempInvoice")]
    [HttpGet("/Invoice_Invoice/LoadInvoice_TempInvoice")]
    public async Task<IActionResult> LoadInvoice_TempInvoice(string? invoiceType = null, string? status = null, string? mst = null)
    {
        ViewBag.InvoiceType = invoiceType;
        ViewBag.Status = status;
        ViewBag.Mst = mst;
        ViewBag.Nnts = await svc.NntsAsync();
        return View(await svc.TempInvoicesByTypeAsync(invoiceType, status, mst));
    }

    // Wave 7 Screen 1: Port 1:1 Views/Invoice_Invoice/1VAT.cshtml — Hóa đơn 1 thuế suất GTGT (Invoice_Invoice + Invoice_InvoiceDtl)
    [HttpGet("/Invoice/1VAT")]
    [HttpGet("/Invoice_Invoice/1VAT")]
    [ActionName("1VAT")]
    public async Task<IActionResult> OneVat(string? mst = null, string? tInvoiceCode = null, string? vatRateCode = "VAT10")
    {
        ViewBag.Nnts = await svc.NntsAsync();
        ViewBag.Temps = await svc.LoadMauHdAsync(null, null, mst);
        ViewBag.Customers = await svc.CustomerNntsAsync(null);
        ViewBag.RecentInvoices = await svc.InvoicesAsync(null, null);
        var model = new Create1VatInvoiceInput
        {
            Mst = mst,
            TInvoiceCode = tInvoiceCode,
            VatRateCode = string.IsNullOrWhiteSpace(vatRateCode) ? "VAT10" : vatRateCode,
            CurrencyCode = "VND",
            CurrencyRate = 1m,
            PaymentMethodCode = "TM/CK",
            Details = new List<InvoiceDtl>
            {
                new() { Idx = 1, Stt = 1, InvoiceDtlType = InvoiceDtlTypes.Goods, VatRateCode = "VAT10", VatRate = 10m, Qty = 1m, UnitName = "Cái" }
            }
        };
        return View("~/Views/Invoice_Invoice/1VAT.cshtml", model);
    }

    [HttpPost("/Invoice/1VAT")]
    [HttpPost("/Invoice_Invoice/1VAT")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> OneVatPost(Create1VatInvoiceInput input)
    {
        var (ok, msg, created) = await svc.Create1VatInvoiceAsync(input, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        if (ok && created != null)
            return RedirectToAction(nameof(LoadTableHangHoa), new { invoiceId = created.Id });
        return Redirect("/Invoice_Invoice/1VAT");
    }

    // Wave 7 Screen 12: Port 1:1 Views/Invoice_Invoice/LoadProvince.cshtml — Mst_Province
    [HttpGet("/Invoice/LoadProvince")]
    [HttpGet("/Invoice_Invoice/LoadProvince")]
    public async Task<IActionResult> LoadProvince(string? q = null, bool activeOnly = false, int page = 1, int pageSize = 20)
    {
        var all = await svc.ProvincesAsync(q, activeOnly);
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 5, 100);
        ViewBag.Query = q;
        ViewBag.ActiveOnly = activeOnly;
        ViewBag.Page = page;
        ViewBag.PageSize = pageSize;
        ViewBag.TotalCount = all.Count;
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(all.Count / (double)pageSize));
        var paged = all.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return View("~/Views/Invoice_Invoice/LoadProvince.cshtml", paged);
    }

    [HttpPost("/Invoice/LoadProvince")]
    [HttpPost("/Invoice_Invoice/LoadProvince")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateProvince(MstProvince input)
    {
        var (ok, msg, _) = await svc.CreateProvinceAsync(input, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return Redirect("/Invoice_Invoice/LoadProvince");
    }

    // Wave 7 Screen 6: Port 1:1 Views/Invoice_Invoice/LoadDistrict.cshtml — Mst_District (rỗng khi chưa chọn ProvinceCode)
    [HttpGet("/Invoice/LoadDistrict")]
    [HttpGet("/Invoice_Invoice/LoadDistrict")]
    public async Task<IActionResult> LoadDistrict(string? provinceCode = null, string? q = null, bool activeOnly = false, int page = 1, int pageSize = 20)
    {
        ViewBag.Provinces = await svc.ProvincesAsync(null, false);
        ViewBag.ProvinceCode = provinceCode;
        ViewBag.Query = q;
        ViewBag.ActiveOnly = activeOnly;
        var all = await svc.DistrictsAsync(provinceCode, q, activeOnly);
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 5, 100);
        ViewBag.Page = page;
        ViewBag.PageSize = pageSize;
        ViewBag.TotalCount = all.Count;
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(all.Count / (double)pageSize));
        var paged = all.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return View("~/Views/Invoice_Invoice/LoadDistrict.cshtml", paged);
    }

    [HttpPost("/Invoice/LoadDistrict")]
    [HttpPost("/Invoice_Invoice/LoadDistrict")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateDistrict(MstDistrict input)
    {
        var (ok, msg, _) = await svc.CreateDistrictAsync(input, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return Redirect($"/Invoice_Invoice/LoadDistrict?provinceCode={Uri.EscapeDataString(input.ProvinceCode ?? "")}");
    }

    // Wave 7 Screen 9: Port 1:1 Views/Invoice_Invoice/LoadMauHD.cshtml — Invoice_TempInvoice + itg_VATType
    [HttpGet("/Invoice/LoadMauHD")]
    [HttpGet("/Invoice_Invoice/LoadMauHD")]
    public async Task<IActionResult> LoadMauHD(string? invoiceType = null, string? tInvoiceCode = null, string? mst = null, int page = 1, int pageSize = 20)
    {
        var all = await svc.LoadMauHdAsync(invoiceType, tInvoiceCode, mst);
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 5, 100);
        ViewBag.InvoiceType = invoiceType;
        ViewBag.TInvoiceCode = tInvoiceCode;
        ViewBag.Mst = mst;
        ViewBag.Nnts = await svc.NntsAsync();
        ViewBag.InvoiceTypes = await svc.AllInvoiceTypesAsync(null, null);
        ViewBag.Page = page;
        ViewBag.PageSize = pageSize;
        ViewBag.TotalCount = all.Count;
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(all.Count / (double)pageSize));
        var paged = all.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return View("~/Views/Invoice_Invoice/LoadMauHD.cshtml", paged);
    }

    // Wave 7 Screen 10: Port 1:1 Views/Invoice_Invoice/LoadProductID.cshtml — Prd_ProductID
    [HttpGet("/Invoice/LoadProductID")]
    [HttpGet("/Invoice_Invoice/LoadProductID")]
    public async Task<IActionResult> LoadProductID(string? specCode = null, string? q = null, bool activeOnly = false, int page = 1, int pageSize = 20)
    {
        var all = await svc.ProductIdsAsync(specCode, q, activeOnly);
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 5, 100);
        ViewBag.SpecCode = specCode;
        ViewBag.Query = q;
        ViewBag.ActiveOnly = activeOnly;
        ViewBag.Page = page;
        ViewBag.PageSize = pageSize;
        ViewBag.TotalCount = all.Count;
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(all.Count / (double)pageSize));
        var paged = all.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return View("~/Views/Invoice_Invoice/LoadProductID.cshtml", paged);
    }

    [HttpPost("/Invoice/LoadProductID")]
    [HttpPost("/Invoice_Invoice/LoadProductID")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateProductID(PrdProductId input)
    {
        var (ok, msg, _) = await svc.CreateProductIdAsync(input, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return Redirect($"/Invoice_Invoice/LoadProductID?specCode={Uri.EscapeDataString(input.SpecCode ?? "")}");
    }
}

public class Invoice_ImportExcelController(ITvanService svc) : Controller
{
    // Wave 6 Screen 5: Port 1:1 Views/Invoice_ImportExcel/LoadTableInvoice_ImportExcel.cshtml — Invoice_ImportExcel
    [HttpGet("/Invoice_ImportExcel/LoadTableInvoice_ImportExcel")]
    public async Task<IActionResult> LoadTableInvoice_ImportExcel(string? batchCode = null, string? invoiceStatus = null, string? invoiceCode = null)
    {
        ViewBag.BatchCode = batchCode;
        ViewBag.InvoiceStatus = invoiceStatus;
        ViewBag.InvoiceCode = invoiceCode;
        ViewBag.Nnts = await svc.NntsAsync();
        return View(await svc.InvoiceImportRowsAsync(batchCode, invoiceStatus, invoiceCode));
    }

    [HttpPost("/Invoice_ImportExcel/ImportRows")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ImportRows(InvoiceImportRow row)
    {
        var (ok, msg, _) = await svc.ImportExcelRowsAsync(new List<InvoiceImportRow> { row }, row.BatchCode, row.FileName, User?.Identity?.Name ?? "excel");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadTableInvoice_ImportExcel), new { batchCode = row.BatchCode });
    }

    [HttpPost("/Invoice_ImportExcel/SaveInvoices")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveInvoices(List<int>? rowIds, bool allocateNoAndIssue = false)
    {
        var (okCount, failCount, msgs, _) = await svc.SaveImportedInvoicesAsync(rowIds, allocateNoAndIssue, User?.Identity?.Name ?? "excel");
        TempData[okCount > 0 ? "Success" : "Error"] = $"Xử lý import Excel: {okCount} thành công, {failCount} lỗi. {string.Join(" | ", msgs.Take(3))}";
        return RedirectToAction(nameof(LoadTableInvoice_ImportExcel));
    }
}

public class DMS_InvoiceController(ITvanService svc) : Controller
{
    // Port 1:1 Views/DMS_Invoice/HoaDonCho.cshtml — DmsInvoice
    [HttpGet("/DMS_Invoice/HoaDonCho")]
    [HttpGet("/DmsInvoice/HoaDonCho")]
    public async Task<IActionResult> HoaDonCho([FromQuery] DmsInvoiceFilter filter)
    {
        ViewBag.Filter = filter;
        ViewBag.Nnts = await svc.NntsAsync();
        return View(await svc.DmsInvoicesAsync(filter));
    }

    [HttpPost("/DMS_Invoice/CreateHoaDonCho")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateHoaDonCho(DmsInvoice form)
    {
        var (ok, msg, _) = await svc.CreateDmsInvoiceAsync(form, User?.Identity?.Name ?? "dms");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(HoaDonCho));
    }

    [HttpPost("/DMS_Invoice/Approve/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var (ok, msg, _) = await svc.ApproveDmsInvoiceAsync(id, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(HoaDonCho));
    }

    [HttpPost("/DMS_Invoice/Reject/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string reason)
    {
        var (ok, msg, _) = await svc.RejectDmsInvoiceAsync(id, reason, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(HoaDonCho));
    }

    [HttpPost("/DMS_Invoice/Issue/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Issue(int id, string? serialNumberCa = null)
    {
        var (ok, msg, _, _) = await svc.IssueDmsInvoiceAsync(id, serialNumberCa, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(HoaDonCho));
    }

    [HttpPost("/DMS_Invoice/BatchIssue")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BatchIssue(List<int>? ids, string? serialNumberCa = null)
    {
        if (ids == null || ids.Count == 0)
        {
            TempData["Error"] = "Vui lòng chọn ít nhất 1 hóa đơn chờ để phát hành hàng loạt.";
            return RedirectToAction(nameof(HoaDonCho));
        }
        var (okCount, failCount, msgs) = await svc.BatchIssueDmsInvoicesAsync(ids, serialNumberCa, User?.Identity?.Name ?? "admin");
        TempData[okCount > 0 ? "Success" : "Error"] = $"Phát hành hàng loạt: {okCount} thành công, {failCount} lỗi. {string.Join(" | ", msgs.Take(3))}";
        return RedirectToAction(nameof(HoaDonCho));
    }

    [HttpPost("/DMS_Invoice/Delete/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (ok, msg) = await svc.DeleteDmsInvoiceAsync(id, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(HoaDonCho));
    }

    // Wave 6 Screen 12: Port 1:1 Views/DMS_Invoice/Scripts.cshtml — DMS_Invoice (DmsSignLog)
    [HttpGet("/DMS_Invoice/Scripts")]
    [HttpGet("/DmsInvoice/Scripts")]
    public async Task<IActionResult> Scripts(string? osDmsRefNo = null, string? invoiceCode = null)
    {
        ViewBag.FilterRefNo = osDmsRefNo;
        ViewBag.FilterInvoiceCode = invoiceCode;
        ViewBag.DmsInvoices = await svc.DmsInvoicesAsync();
        ViewBag.Logs = await svc.DmsSignLogsAsync(osDmsRefNo, invoiceCode);
        return View();
    }

    [HttpPost("/DMS_Invoice/CreateInvoice")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateInvoiceForSign(int dmsInvoiceId, string? serialNumberCa = null)
    {
        var (ok, msg, _) = await svc.DmsCreateInvoiceForSignAsync(dmsInvoiceId, serialNumberCa, User?.Identity?.Name ?? "dms-sign");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Scripts));
    }

    [HttpPost("/DMS_Invoice/SaveDocumentAndSendMail")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveDocumentAndSendMail(DmsSaveSignedDocInput input)
    {
        var (ok, msg, _) = await svc.DmsSaveSignedDocumentAndSendMailAsync(input, User?.Identity?.Name ?? "dms-sign");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Scripts));
    }

    [HttpPost("/DMS_Invoice/UpdMultiSignStatus")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdMultiSignStatus(int dmsInvoiceId, string signStatus = "FINISH", string? multiSignCode = "1", string? detailErr = null)
    {
        var (ok, msg, _) = await svc.DmsUpdateMultiSignStatusAsync(
            new List<DmsMultiSignItemInput> { new() { DmsInvoiceId = dmsInvoiceId, SignStatus = signStatus, DetailErr = detailErr } },
            multiSignCode, User?.Identity?.Name ?? "dms-sign");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(Scripts));
    }
}

public class ReportController(ITvanService svc) : Controller
{
    // Port 1:1 Views/Report/Rpt_InvoiceInvoice_ResultUsed.cshtml — Rpt_InvoiceInvoice_ResultUsed (BC26/AC)
    [HttpGet("/Report/Rpt_InvoiceInvoice_ResultUsed")]
    public async Task<IActionResult> Rpt_InvoiceInvoice_ResultUsed(
        string? mst = null,
        string? invoicetype = null,
        string? formno = null,
        string? sign = null,
        int? year = null,
        string? quarter = null,
        int? month = null,
        DateTime? fromdate = null,
        DateTime? todate = null)
    {
        var (from, to) = ResolveReportDates(year, quarter, month, fromdate, todate);
        ViewBag.Nnts = await svc.NntsAsync();
        ViewBag.Mst = mst;
        ViewBag.InvoiceType = invoicetype;
        ViewBag.FormNo = formno;
        ViewBag.Sign = sign;
        ViewBag.Year = year ?? from.Year;
        ViewBag.Quarter = quarter;
        ViewBag.Month = month;
        ViewBag.FromDate = from;
        ViewBag.ToDate = to;
        var rows = await svc.GetInvoiceUsageReportAsync(mst, invoicetype, formno, sign, from, to);
        return View(rows);
    }

    [HttpGet("/Report/ExportResultUsedXml")]
    public async Task<IActionResult> ExportResultUsedXml(
        string? mst = null, string? invoicetype = null, string? formno = null, string? sign = null,
        int? year = null, string? quarter = null, int? month = null, DateTime? fromdate = null, DateTime? todate = null)
    {
        var (from, to) = ResolveReportDates(year, quarter, month, fromdate, todate);
        var rows = await svc.GetInvoiceUsageReportAsync(mst, invoicetype, formno, sign, from, to);
        var nnts = await svc.NntsAsync();
        var nnt = string.IsNullOrWhiteSpace(mst) ? nnts.FirstOrDefault() : nnts.FirstOrDefault(n => n.Mst == mst.Trim());
        var kieuKy = !string.IsNullOrWhiteSpace(quarter) ? "Q" : (month.HasValue ? "M" : "Y");
        var kyKk = !string.IsNullOrWhiteSpace(quarter) ? $"{quarter}/{from.Year}" : (month.HasValue ? $"{month}/{from.Year}" : $"{from.Year}");
        var xml = svc.BuildInvoiceUsageReportXml(rows, nnt?.Mst ?? mst ?? "", nnt?.Name ?? "", from, to, kieuKy, kyKk);
        var bytes = System.Text.Encoding.UTF8.GetBytes(xml);
        return File(bytes, "application/xml; charset=utf-8", $"BC26_AC_{from:yyyyMMdd}_{to:yyyyMMdd}.xml");
    }

    [HttpGet("/Report/ExportResultUsedCsv")]
    public async Task<IActionResult> ExportResultUsedCsv(
        string? mst = null, string? invoicetype = null, string? formno = null, string? sign = null,
        int? year = null, string? quarter = null, int? month = null, DateTime? fromdate = null, DateTime? todate = null)
    {
        var (from, to) = ResolveReportDates(year, quarter, month, fromdate, todate);
        var rows = await svc.GetInvoiceUsageReportAsync(mst, invoicetype, formno, sign, from, to);
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("TInvoiceCode,InvoiceType,FormNo,Sign,K1TongSo,K2Total,K2TotalUsed,K2TotalDel,K2TotalCancel,K3EndPeriodRemain");
        foreach (var r in rows)
            sb.AppendLine($"\"{r.TInvoiceCode}\",\"{r.InvoiceType}\",\"{r.FormNo}\",\"{r.Sign}\",{r.K1TongSo},{r.K2Total},{r.K2TotalUsed},{r.K2TotalDel},{r.K2TotalCancel},{r.K3EndPeriodRemain}");
        var bytes = System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"BC26_AC_{from:yyyyMMdd}_{to:yyyyMMdd}.csv");
    }

    private static (DateTime from, DateTime to) ResolveReportDates(int? year, string? quarter, int? month, DateTime? fromdate, DateTime? todate)
    {
        if (fromdate.HasValue && todate.HasValue) return (fromdate.Value.Date, todate.Value.Date);
        int y = year ?? DateTime.Today.Year;
        if (month is >= 1 and <= 12)
        {
            var f = new DateTime(y, month.Value, 1);
            return (f, f.AddMonths(1).AddDays(-1));
        }
        if (quarter is "1" or "2" or "3" or "4")
        {
            int q = int.Parse(quarter);
            var f = new DateTime(y, (q - 1) * 3 + 1, 1);
            return (f, f.AddMonths(3).AddDays(-1));
        }
        return (new DateTime(y, 1, 1), new DateTime(y, 12, 31));
    }
}

public class TempInvoiceController(ITvanService svc) : Controller
{
    // Port 1:1 Views/Invoice_TempInvoice/CreateReportbro.cshtml — Invoice_TempInvoice (TblInvoice_TempInvoice)
    [HttpGet("/TempInvoice/CreateReportbro/{id:int?}")]
    [HttpGet("/Invoice_TempInvoice/CreateReportbro/{id:int?}")]
    public async Task<IActionResult> CreateReportbro(int? id)
    {
        ViewBag.TempInvoices = await svc.TempInvoicesAsync();
        var nnts = await svc.NntsAsync();
        ViewBag.Nnts = nnts;
        TempInvoice? model = id.HasValue ? await svc.GetTempInvoiceAsync(id.Value) : null;
        if (model == null)
        {
            var firstNnt = nnts.FirstOrDefault();
            model = new TempInvoice
            {
                TInvoiceCode = $"RB_{DateTime.UtcNow:yyyyMMddHHmmss}",
                NntId = firstNnt?.Id,
                InvoiceType = "01GTKT",
                FormNo = "1",
                Symbol = "1C" + DateTime.Today.ToString("yy") + "TAA",
                InvoiceTGroupCode = "INVOICETEMGROUP_CUSTOMIZE",
                BatchNo = $"QDPH-{DateTime.Today:yyyyMMdd}-01",
                StartInvoiceNo = 1,
                EndInvoiceNo = 1000,
                FlagCqtCode = "C",
                FlagStyleComma = "0",
                FlagActive = "1",
                Status = "DRAFT",
                Mst = firstNnt?.Mst,
                NntName = firstNnt?.Name,
                NntAddress = firstNnt?.Address,
                NntPhone = firstNnt?.NntPhone,
                NntFax = firstNnt?.NntFax,
                NntEmail = firstNnt?.Email,
                NntWebsite = firstNnt?.Website,
                NntAccNo = firstNnt?.AccNo,
                NntBankName = firstNnt?.BankName,
                ReportbroJson = await svc.BuildReportbroTemplateAsync("INVOICETEMGROUP_CUSTOMIZE", firstNnt?.Id)
            };
        }
        return View(model);
    }

    [HttpPost("/TempInvoice/CreateReportbro/{id:int?}")]
    [HttpPost("/Invoice_TempInvoice/CreateReportbro/{id:int?}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateReportbro(int? id, TempInvoice form)
    {
        var actor = User?.Identity?.Name ?? "admin";
        if (id.HasValue && id.Value > 0)
        {
            // Không wipe 3 cột InvoiceTGroupCode/FlagStyleComma/FlagActive khi form không gửi lên
            string? FormVal(string key) => Request.Form.ContainsKey(key) ? Request.Form[key].ToString() : null;
            var upd = new TempInvoiceUpdateInput
            {
                NntId = form.NntId,
                TInvoiceName = form.TInvoiceName,
                InvoiceType = form.InvoiceType,
                FormNo = form.FormNo,
                Symbol = form.Symbol,
                InvoiceTGroupCode = FormVal("InvoiceTGroupCode"),
                BatchNo = form.BatchNo,
                StartInvoiceNo = form.StartInvoiceNo,
                EndInvoiceNo = form.EndInvoiceNo,
                FlagCqtCode = form.FlagCqtCode,
                FlagStyleComma = FormVal("FlagStyleComma"),
                FlagActive = FormVal("FlagActive"),
                Status = FormVal("Status"),
                EffDateStart = form.EffDateStart,
                ReportbroJson = form.ReportbroJson,
                Mst = form.Mst,
                NntName = form.NntName,
                NntAddress = form.NntAddress,
                NntPhone = form.NntPhone,
                NntFax = form.NntFax,
                NntEmail = form.NntEmail,
                NntWebsite = form.NntWebsite,
                NntAccNo = form.NntAccNo,
                NntBankName = form.NntBankName,
                Note = form.Note
            };
            var (ok, msg, updated) = await svc.UpdateTempInvoiceAsync(id.Value, upd, actor);
            TempData[ok ? "Success" : "Error"] = msg;
            return RedirectToAction(nameof(CreateReportbro), new { id = updated?.Id ?? id.Value });
        }

        var (cok, cmsg, created) = await svc.CreateTempInvoiceAsync(form, actor);
        TempData[cok ? "Success" : "Error"] = cmsg;
        return cok ? RedirectToAction(nameof(CreateReportbro), new { id = created!.Id }) : RedirectToAction(nameof(CreateReportbro));
    }

    [HttpPost("/TempInvoice/Issued/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Issued(int id, DateTime? effDateStart = null)
    {
        var (ok, msg, _) = await svc.IssuedTempInvoiceAsync(id, effDateStart, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(CreateReportbro), new { id });
    }

    [HttpPost("/TempInvoice/InActive/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> InActive(int id, string flagActive = "0")
    {
        var (ok, msg, _) = await svc.InActiveTempInvoiceAsync(id, flagActive, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(CreateReportbro), new { id });
    }

    [HttpPost("/TempInvoice/Cancel/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, string? cancelReason = null)
    {
        var (ok, msg, _) = await svc.CancelTempInvoiceAsync(id, cancelReason, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(CreateReportbro), new { id });
    }

    [HttpGet("/TempInvoice/ExportCsv/{id:int}")]
    public async Task<IActionResult> ExportCsv(int id)
    {
        var t = await svc.GetTempInvoiceAsync(id);
        if (t == null) return NotFound();
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("TInvoiceCode,TInvoiceName,InvoiceType,FormNo,Symbol,InvoiceTGroupCode,StartInvoiceNo,EndInvoiceNo,QtyRemain,Status,MST,NNTName,NNTAddress,NNTPhone,NNTFax,NNTEmail,NNTWebsite,NNTAccNo,NNTBankName");
        sb.AppendLine($"\"{t.TInvoiceCode}\",\"{t.TInvoiceName.Replace("\"", "\"\"")}\",\"{t.InvoiceType}\",\"{t.FormNo}\",\"{t.Symbol}\",\"{t.InvoiceTGroupCode}\",{t.StartInvoiceNo},{t.EndInvoiceNo},{t.QtyRemain},{t.Status},\"{t.Mst}\",\"{t.NntName}\",\"{t.NntAddress}\",\"{t.NntPhone}\",\"{t.NntFax}\",\"{t.NntEmail}\",\"{t.NntWebsite}\",\"{t.NntAccNo}\",\"{t.NntBankName}\"");
        var bytes = System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"temp-invoice-{t.TInvoiceCode}.csv");
    }

    // Wave 6 Screen 6: Port 1:1 Views/Invoice_TempInvoice/InvoiceTemGroup_Selected.cshtml — Invoice_TempGroup
    [HttpGet("/TempInvoice/InvoiceTemGroup_Selected")]
    [HttpGet("/Invoice_TempInvoice/InvoiceTemGroup_Selected")]
    public async Task<IActionResult> InvoiceTemGroup_Selected(string? vatType = null, string? ttType = null, string? q = null)
    {
        ViewBag.VatType = vatType;
        ViewBag.TtType = ttType;
        ViewBag.Q = q;
        return View(await svc.InvoiceTempGroupsAsync(vatType, ttType, null, q));
    }

    [HttpPost("/TempInvoice/CreateTempGroup")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateTempGroup(InvoiceTempGroup input)
    {
        var (ok, msg, _) = await svc.CreateInvoiceTempGroupAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(InvoiceTemGroup_Selected));
    }

    // Wave 6 Screen 7: Port 1:1 Views/Invoice_TempInvoice/LoadInvoiceTypeByTTType.cshtml — Mst_InvoiceNNTType
    [HttpGet("/TempInvoice/LoadInvoiceTypeByTTType")]
    [HttpGet("/Invoice_TempInvoice/LoadInvoiceTypeByTTType")]
    public async Task<IActionResult> LoadInvoiceTypeByTTType(string ttType = "TT78")
    {
        ViewBag.TtType = string.IsNullOrWhiteSpace(ttType) ? "TT78" : ttType.Trim().ToUpperInvariant();
        ViewBag.NntTypes = await svc.MstInvoiceNntTypesAsync(ViewBag.TtType);
        ViewBag.TempGroups = await svc.InvoiceTempGroupsAsync(null, ViewBag.TtType, "1");
        ViewBag.TempInvoices = await svc.TempInvoicesByTypeAsync();
        ViewBag.Nnts = await svc.NntsAsync();
        return View();
    }

    [HttpPost("/TempInvoice/LoadInvoiceTypeByTTType")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LoadInvoiceTypeByTTTypePost(TempInvoiceFromTtTypeInput input)
    {
        var (ok, msg, _) = await svc.CreateTempInvoiceFromTtTypeAsync(input, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadInvoiceTypeByTTType), new { ttType = input.TtType });
    }

    // Wave 7 Screen 7: Port 1:1 Views/Invoice_TempInvoice/LoadInvoice.cshtml — Invoice_Invoice theo mẫu TInvoiceCode
    [HttpGet("/TempInvoice/LoadInvoice")]
    [HttpGet("/Invoice_TempInvoice/LoadInvoice")]
    public async Task<IActionResult> LoadInvoice(string? tInvoiceCode = null, string? networkId = null, int page = 1, int pageSize = 20)
    {
        ViewBag.Templates = await svc.LoadMauHdAsync(null, null, null);
        ViewBag.TInvoiceCode = tInvoiceCode;
        ViewBag.NetworkId = networkId;
        var all = await svc.LoadInvoicesByTempCodeAsync(tInvoiceCode, networkId);
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 5, 100);
        ViewBag.Page = page;
        ViewBag.PageSize = pageSize;
        ViewBag.TotalCount = all.Count;
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(all.Count / (double)pageSize));
        var paged = all.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return View("~/Views/Invoice_TempInvoice/LoadInvoice.cshtml", paged);
    }

    // Wave 7 Screen 8: Port 1:1 Views/Invoice_TempInvoice/LoadInvoiceType.cshtml — Mst_InvoiceType
    [HttpGet("/TempInvoice/LoadInvoiceType")]
    [HttpGet("/Invoice_TempInvoice/LoadInvoiceType")]
    public async Task<IActionResult> LoadInvoiceType(string? ttType = null, string? q = null, int page = 1, int pageSize = 20)
    {
        var all = await svc.AllInvoiceTypesAsync(ttType, q);
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 5, 100);
        ViewBag.TtType = ttType;
        ViewBag.Query = q;
        ViewBag.Page = page;
        ViewBag.PageSize = pageSize;
        ViewBag.TotalCount = all.Count;
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(all.Count / (double)pageSize));
        var paged = all.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return View("~/Views/Invoice_TempInvoice/LoadInvoiceType.cshtml", paged);
    }

    [HttpPost("/TempInvoice/LoadInvoiceType")]
    [HttpPost("/Invoice_TempInvoice/LoadInvoiceType")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateInvoiceType(MstInvoiceType input)
    {
        var (ok, msg, _) = await svc.CreateInvoiceTypeAsync(input, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return Redirect($"/Invoice_TempInvoice/LoadInvoiceType?ttType={Uri.EscapeDataString(input.TtType ?? "")}");
    }
}

public class DashboardController(ITvanService svc, ITurboBWave3Service w3) : Controller
{
    // Wave 7 Screen 3 + TurboB W3 Screen 1: Port 1:1 Views/Dashboard/DashboardLicense.cshtml — Rpt_InvoiceForDashboard + Invoice_license
    [HttpGet("/Dashboard/DashboardLicense")]
    public async Task<IActionResult> DashboardLicense(string? mst = null, string? networkId = null, string? parentId = null)
    {
        ViewBag.Mst = mst;
        ViewBag.NetworkId = networkId;
        ViewBag.ParentId = parentId;
        ViewBag.Nnts = await svc.NntsAsync();
        ViewBag.SelectedLicense = await w3.GetDashboardLicenseAsync(mst);
        var model = await svc.GetDashboardLicenseAsync(mst, networkId, parentId);
        return View("~/Views/Dashboard/DashboardLicense.cshtml", model);
    }

    [HttpPost("/Dashboard/IncreaseLicense")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IncreaseLicense(string mst, int addQty)
    {
        var (ok, msg, _) = await svc.IncreaseLicenseQtyAsync(mst, addQty, User?.Identity?.Name ?? "admin");
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(DashboardLicense), new { mst });
    }
}

public class LicenseController(ITvanService svc) : Controller
{
    // Wave 7 Screen 11: Port 1:1 Views/License/LoadProductOfPromotion.cshtml — Prm_Promotion + Prm_PromotionPrm + Prm_PromotionPrmSpec
    [HttpGet("/License/LoadProductOfPromotion")]
    public async Task<IActionResult> LoadProductOfPromotion(string? prmCode = null, string? prmMainType = null, string? prmPrdType = null, bool activeOnly = false)
    {
        ViewBag.PrmCode = prmCode;
        ViewBag.PrmMainType = prmMainType;
        ViewBag.PrmPrdType = prmPrdType;
        ViewBag.ActiveOnly = activeOnly;
        var promos = await svc.PromotionsAsync(prmCode, prmMainType, prmPrdType, activeOnly);
        return View("~/Views/License/LoadProductOfPromotion.cshtml", promos);
    }

    [HttpPost("/License/ApplyPromotion")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyPromotion(PromotionApplyInput input)
    {
        var (ok, msg, res) = await svc.ApplyPromotionAsync(input);
        if (ok && res != null)
            TempData["Success"] = $"{msg} Giảm {res.DiscountAmount:N0} VNĐ -> Còn {res.FinalAmount:N0} VNĐ (Tặng: {res.BonusQty})";
        else
            TempData["Error"] = msg;
        return RedirectToAction(nameof(LoadProductOfPromotion), new { prmCode = input.PrmCodeSys });
    }

    [HttpPost("/License/CreatePromotion")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreatePromotion(PrmPromotion input)
    {
        var actor = User?.Identity?.Name ?? "admin";
        input.CreateBy = actor;
        input.LogLuBy = actor;
        input.LogLuDTimeUtc = DateTime.UtcNow;
        var (ok, msg, _) = await svc.CreatePromotionAsync(input);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction(nameof(LoadProductOfPromotion));
    }
}

public class LookupController(ITvanService svc) : Controller
{
    [Route("Lookup/{code?}")]
    public async Task<IActionResult> Index(string? code)
    {
        var samples = (await svc.InvoicesAsync(null, (int)InvoiceStatus.Accepted))
            .Where(x => !string.IsNullOrWhiteSpace(x.TctCode))
            .OrderByDescending(x => x.Id)
            .Take(4)
            .ToList();
        ViewBag.SampleInvoices = samples;
        if (string.IsNullOrWhiteSpace(code)) return View("Search");
        var cleanCode = code.Trim();
        ViewBag.Code = cleanCode;
        var inv = await svc.LookupByCodeAsync(cleanCode);
        if (inv == null) { ViewBag.NotFound = true; return View("Search"); }
        ViewBag.Render = await svc.GetInvoiceRenderAsync(inv.Id, null, 100, 1);
        ViewBag.CksList = await svc.GetNntCksAsync(inv.NntId);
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
