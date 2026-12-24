using Microsoft.AspNetCore.Mvc;
using MiniTVAN.Data;
using MiniTVAN.Models;
using MiniTVAN.Services;

namespace MiniTVAN.Controllers;

/// <summary>
/// API JSON cho SPA React & các màn port 1:1 TVAN (Wave 1 + Wave 2).
/// T-VAN: đăng ký NNT/Network → cập nhật Mst_NNT → phát hành/cập nhật/nhân bản HĐ gốc, sai sót, CKTM → ký điện tử & truyền TCT.
/// </summary>
[ApiController]
[Microsoft.AspNetCore.Authorization.Authorize]
[Route("api/v1")]
[Produces("application/json")]
public class ApiV1Controller(ITvanService svc, ICache cache, ITenantContext tenant) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard()
    {
        var key = $"tvan:dash:{tenant.OrgId}";
        var hit = await cache.GetAsync<DashDto>(key);
        if (hit != null) { Response.Headers["X-Cache"] = "HIT"; return Ok(hit); }
        var d = await svc.DashboardAsync();
        var dto = new DashDto(d.Nnts, d.Registered, d.Invoices, d.Sent, d.Accepted, d.Rejected, d.AcceptedValue);
        await cache.SetAsync(key, dto, TimeSpan.FromSeconds(30));
        Response.Headers["X-Cache"] = "MISS";
        return Ok(dto);
    }

    // ===== Mst_NNT (UpdateidnAdmin.cshtml) =====
    [HttpGet("nnts")]
    public async Task<IActionResult> Nnts([FromQuery] string? q = null)
        => Ok((await svc.NntsAsync(q)).Select(ToNntDto));

    [HttpGet("nnts/{id:int}")]
    public async Task<IActionResult> Nnt(int id)
    {
        var n = await svc.GetNntAsync(id);
        return n == null ? NotFound(new { error = "Không tìm thấy NNT." }) : Ok(ToNntDto(n));
    }

    [HttpPost("nnts")]
    public async Task<IActionResult> CreateNnt([FromBody] NntReq r)
    {
        var n = MapNnt(r);
        var (ok, msg, id) = await svc.CreateNntAsync(n);
        if (!ok) return BadRequest(new { error = msg });
        var created = await svc.GetNntAsync(id);
        return Ok(new { id, nnt = created == null ? null : ToNntDto(created) });
    }

    // Port 1:1 UpdateidnAdmin.cshtml — Mst_NNT + Biz LIVE WAS_Mst_NNT_Update_New20250527
    [HttpPut("nnts/{id:int}/admin")]
    public async Task<IActionResult> UpdateNntAdmin(int id, [FromBody] NntAdminReq r)
    {
        var existing = await svc.GetNntAsync(id);
        if (existing == null) return NotFound(new { ok = false, error = "Không tìm thấy đơn vị thành viên (NNT)." });
        var input = MapNnt(r);
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "admin";
        var (ok, msg, nnt) = await svc.UpdateNntAdminAsync(id, input, actor);
        return ok ? Ok(new { ok, msg, nnt = ToNntDto(nnt!) }) : BadRequest(new { ok, error = msg });
    }

    // Port 1:1 Mst_NNT/Update.cshtml — Partial-safe (không wipe cột khi omit) + Guard LIVE DateOfBirth/Gender + khóa MST
    [HttpPut("nnts/{id:int}")]
    [HttpPut("nnts/{id:int}/profile")]
    public async Task<IActionResult> UpdateNntProfile(int id, [FromBody] NntProfileUpdateReq r)
    {
        var existing = await svc.GetNntAsync(id);
        if (existing == null) return NotFound(new { ok = false, error = "ERR_NNT_NOT_FOUND: Không tìm thấy đơn vị (Mst_NNT)." });
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "admin";
        var input = new NntProfileInput
        {
            Mst = r.Mst,
            Name = r.Name,
            ShortName = r.ShortName,
            TradeName = r.TradeName,
            Address = r.Address,
            ProvinceCode = r.ProvinceCode,
            DistrictCode = r.DistrictCode,
            WardCode = r.WardCode,
            GovTaxId = r.GovTaxId,
            PresentBy = r.PresentBy,
            DirectorName = r.DirectorName,
            NntPosition = r.NntPosition,
            ChiefAccountant = r.ChiefAccountant,
            PresentIdNo = r.PresentIdNo,
            PresentIdType = r.PresentIdType,
            DateOfBirth = r.DateOfBirth,
            Gender = r.Gender,
            BusinessRegNo = r.BusinessRegNo,
            CertificateNo = r.CertificateNo,
            IssueDate = r.IssueDate,
            IssueBy = r.IssueBy,
            NntMobile = r.NntMobile,
            NntPhone = r.NntPhone,
            NntFax = r.NntFax,
            ContactName = r.ContactName,
            ContactPhone = r.ContactPhone,
            Email = r.Email,
            Website = r.Website,
            AccNo = r.AccNo,
            AccHolder = r.AccHolder,
            BankName = r.BankName,
            BizType = r.BizType,
            BizFieldCode = r.BizFieldCode,
            BizSizeCode = r.BizSizeCode,
            DlCode = r.DlCode,
            MstTctnOut = r.MstTctnOut,
            MstTctnIn = r.MstTctnIn,
            TctStatus = r.TctStatus,
            PackageCode = r.PackageCode,
            CaNumber = r.CaNumber,
            CaOrg = r.CaOrg,
            CaEffDTimeUtcStart = r.CaEffDTimeUtcStart,
            CaEffDTimeUtcEnd = r.CaEffDTimeUtcEnd,
            Remark = r.Remark,
            FlagActive = r.FlagActive
        };
        var (ok, msg, nnt) = await svc.UpdateNntProfileAsync(id, input, requireFullFields: false, actor);
        return ok ? Ok(new { ok, msg, nnt = ToNntDto(nnt!) }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("nnts/{id:int}/lock")]
    public async Task<IActionResult> LockNnt(int id, [FromBody] LockReq? r = null)
    {
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "admin";
        var (ok, msg, nnt) = await svc.LockNntAsync(id, r?.Locked ?? true, actor);
        if (!ok && msg.Contains("ERR_NNT_NOT_FOUND")) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg, nnt = ToNntDto(nnt!) }) : BadRequest(new { ok, error = msg });
    }

    [HttpGet("nnts/{id:int}/cks")]
    public async Task<IActionResult> GetNntCks(int id)
    {
        var existing = await svc.GetNntAsync(id);
        if (existing == null) return NotFound(new { error = "ERR_NNT_NOT_FOUND: Không tìm thấy NNT." });
        var list = await svc.GetNntCksAsync(id);
        return Ok(list.Select(c => new { c.Id, c.NntId, c.CaNumber, c.CaOrg, c.Subject, c.CaEffDTimeUtcStart, c.CaEffDTimeUtcEnd, c.CtsPath, hasPassword = !string.IsNullOrWhiteSpace(c.CtsPwd), c.FlagActive, c.CreatedAt, c.UpdatedAt }));
    }

    [HttpPost("nnts/{id:int}/cks")]
    public async Task<IActionResult> AddNntCks(int id, [FromBody] NntCksReq r)
    {
        var (ok, msg, cks) = await svc.AddNntCksAsync(id, new NntCks
        {
            CaNumber = r.CaNumber ?? "",
            CaOrg = r.CaOrg,
            Subject = r.Subject,
            CaEffDTimeUtcStart = r.CaEffDTimeUtcStart,
            CaEffDTimeUtcEnd = r.CaEffDTimeUtcEnd,
            CtsPath = r.CtsPath,
            CtsPwd = r.CtsPwd,
            FlagActive = r.FlagActive ?? "1"
        });
        if (!ok && msg.Contains("ERR_NNT_NOT_FOUND")) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg, cks = new { cks!.Id, cks.NntId, cks.CaNumber, cks.CaOrg, cks.Subject, cks.CaEffDTimeUtcStart, cks.CaEffDTimeUtcEnd, cks.CtsPath, hasPassword = !string.IsNullOrWhiteSpace(cks.CtsPwd), cks.FlagActive } }) : BadRequest(new { ok, error = msg });
    }

    [HttpPut("nnts/{id:int}/cks/{cksId:int}")]
    public async Task<IActionResult> UpdateNntCks(int id, int cksId, [FromBody] NntCksReq r)
    {
        var (ok, msg, cks) = await svc.UpdateNntCksAsync(id, cksId, new NntCks
        {
            CaNumber = r.CaNumber ?? "",
            CaOrg = r.CaOrg,
            Subject = r.Subject,
            CaEffDTimeUtcStart = r.CaEffDTimeUtcStart,
            CaEffDTimeUtcEnd = r.CaEffDTimeUtcEnd,
            CtsPath = r.CtsPath,
            CtsPwd = r.CtsPwd,
            FlagActive = r.FlagActive ?? ""
        });
        return ok ? Ok(new { ok, msg, cks = new { cks!.Id, cks.NntId, cks.CaNumber, cks.CaOrg, cks.Subject, cks.CaEffDTimeUtcStart, cks.CaEffDTimeUtcEnd, cks.CtsPath, hasPassword = !string.IsNullOrWhiteSpace(cks.CtsPwd), cks.FlagActive } }) : NotFound(new { ok, error = msg });
    }

    [HttpDelete("nnts/{id:int}/cks/{cksId:int}")]
    public async Task<IActionResult> DeleteNntCks(int id, int cksId)
    {
        var (ok, msg) = await svc.DeleteNntCksAsync(id, cksId);
        return ok ? Ok(new { ok, msg }) : NotFound(new { ok, error = msg });
    }

    [HttpPost("nnts/{id:int}/register")]
    public async Task<IActionResult> Register(int id)
    {
        var (ok, msg) = await svc.RegisterNntAsync(id);
        return ok ? Ok(new { ok, msg }) : BadRequest(new { ok, error = msg });
    }

    // ===== Register/CreateNetwork (CreateNetwork.cshtml — Mst_NNT + OS_Inos_Org + Inos_LicOrder) =====
    [HttpGet("networks")]
    public async Task<IActionResult> Networks([FromQuery] string? q = null)
        => Ok((await svc.NetworksAsync(q)).Select(ToNetworkDto));

    [HttpGet("networks/{id:int}")]
    public async Task<IActionResult> Network(int id)
    {
        var r = await svc.GetNetworkAsync(id);
        return r == null ? NotFound(new { error = "Không tìm thấy hồ sơ đăng ký mạng lưới." }) : Ok(ToNetworkDto(r));
    }

    [HttpPost("networks")]
    public async Task<IActionResult> CreateNetwork([FromBody] CreateNetworkReq r)
    {
        var nnt = MapNnt(r);
        var reg = new NetworkRegistration
        {
            Mst = r.Mst ?? "",
            OrgName = r.Name ?? "",
            ShortName = r.ShortName,
            DlCode = r.DlCode,
            PackageIds = r.PackageIds,
            QtyLicense = r.QtyLicense > 0 ? r.QtyLicense : 1,
            DiscountCode = r.DiscountCode,
            DiscountAmount = r.DiscountAmount,
            TotalAmount = r.TotalAmount,
            TotalAmountActual = r.TotalAmountActual,
            PaymentCode = r.PaymentCode ?? "",
            OrderStatus = r.OrderStatus ?? "PENDING",
            Remark = r.Remark
        };
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "register";
        var (ok, msg, created) = await svc.CreateNetworkAsync(nnt, reg, actor);
        return ok ? Ok(new { ok, msg, id = created!.Id, network = ToNetworkDto(created) }) : BadRequest(new { ok, error = msg });
    }

    // ===== Register/Create.cshtml (Đăng ký chuẩn NNT + tài khoản HĐĐT) =====
    [HttpGet("register")]
    public async Task<IActionResult> Registrations([FromQuery] string? q = null)
        => Ok((await svc.NetworksAsync(q)).Where(r => r.RegistrationType == "CREATE").Select(ToNetworkDto));

    [HttpGet("register/{id:int}")]
    public async Task<IActionResult> Registration(int id)
    {
        var r = await svc.GetNetworkAsync(id);
        return r == null ? NotFound(new { error = "Không tìm thấy hồ sơ đăng ký." }) : Ok(ToNetworkDto(r));
    }

    [HttpPost("register")]
    public async Task<IActionResult> CreateRegistration([FromBody] CreateStandardRegReq r)
    {
        var nnt = MapNnt(r);
        var reg = new NetworkRegistration
        {
            Mst = r.Mst ?? "",
            OrgName = r.Name ?? "",
            ShortName = r.ShortName,
            DlCode = r.DlCode,
            PackageIds = r.PackageIds,
            QtyLicense = r.QtyLicense > 0 ? r.QtyLicense : 1,
            DiscountCode = r.DiscountCode,
            DiscountAmount = r.DiscountAmount,
            TotalAmount = r.TotalAmount,
            TotalAmountActual = r.TotalAmountActual,
            PaymentCode = r.PaymentCode ?? "",
            OrderStatus = r.OrderStatus ?? "PENDING",
            UserCode = r.UserCode,
            UserFullName = r.UserFullName,
            VerCode = r.VerCode,
            IsUseCode = r.IsUseCode,
            IsAgreedTerms = r.IsAgreedTerms ?? true,
            PaymentMethod = r.PaymentMethod,
            ContractStartDate = r.ContractStartDate,
            ContractEndDate = r.ContractEndDate,
            AgencyTaxCode = r.AgencyTaxCode,
            PartnerCode = r.PartnerCode,
            Remark = r.Remark
        };
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "register";
        var (ok, msg, created) = await svc.CreateStandardRegistrationAsync(nnt, reg, r.Password, r.ConfirmPassword, actor);
        return ok ? Ok(new { ok, msg, id = created!.Id, registration = ToNetworkDto(created) }) : BadRequest(new { ok, error = msg });
    }

    // ===== Register/CreateMaster.cshtml (Wizard 4 bước @model Mst_NNT + FormInfoFull + OS_Inos_Org + OS_Inos_User + Inos_LicOrder) =====
    [HttpGet("register/master")]
    public async Task<IActionResult> MasterRegistrations([FromQuery] string? q = null)
        => Ok((await svc.NetworksAsync(q)).Where(r => r.RegistrationType == "CREATE_MASTER").Select(ToNetworkDto));

    [HttpGet("register/master/{id:int}")]
    public async Task<IActionResult> MasterRegistration(int id)
    {
        var r = await svc.GetNetworkAsync(id);
        return r == null ? NotFound(new { error = "Không tìm thấy hồ sơ đăng ký Master." }) : Ok(ToNetworkDto(r));
    }

    [HttpPost("register/master")]
    public async Task<IActionResult> CreateMasterRegistration([FromBody] CreateStandardRegReq r)
    {
        var nnt = MapNnt(r);
        var reg = new NetworkRegistration
        {
            Mst = r.Mst ?? "",
            OrgName = r.Name ?? "",
            ShortName = r.ShortName,
            DlCode = r.DlCode,
            PackageIds = r.PackageIds,
            QtyLicense = r.QtyLicense > 0 ? r.QtyLicense : 1,
            DiscountCode = r.DiscountCode,
            DiscountAmount = r.DiscountAmount,
            TotalAmount = r.TotalAmount,
            TotalAmountActual = r.TotalAmountActual,
            PaymentCode = r.PaymentCode ?? "",
            OrderStatus = r.OrderStatus ?? "PENDING",
            UserCode = r.UserCode,
            UserFullName = r.UserFullName,
            VerCode = r.VerCode,
            IsUseCode = r.IsUseCode,
            IsAgreedTerms = r.IsAgreedTerms ?? false,
            PaymentMethod = r.PaymentMethod,
            ContractStartDate = r.ContractStartDate,
            ContractEndDate = r.ContractEndDate,
            AgencyTaxCode = r.AgencyTaxCode,
            PartnerCode = r.PartnerCode,
            Remark = r.Remark
        };
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "register";
        var (ok, msg, created) = await svc.CreateMasterRegistrationAsync(nnt, reg, r.Password, r.ConfirmPassword, actor);
        return ok ? Ok(new { ok, msg, id = created!.Id, registration = ToNetworkDto(created) }) : BadRequest(new { ok, error = msg });
    }

    [HttpPut("register/master/{id:int}")]
    public async Task<IActionResult> UpdateMasterRegistration(int id, [FromBody] UpdateMasterWizardReq r)
    {
        var (ok, msg, updated) = await svc.UpdateMasterRegistrationAsync(id, r.PaymentMethod, r.OrderStatus, r.ContactName, r.ContactPhone, r.Remark);
        return ok ? Ok(new { ok, msg, registration = ToNetworkDto(updated!) }) : NotFound(new { ok = false, error = msg });
    }

    [HttpPost("register/master/{id:int}/payment")]
    public async Task<IActionResult> PayMasterOrder(int id, [FromBody] PayPackageOrderReq? r = null)
    {
        var (ok, msg, updated) = await svc.PayMasterOrderAsync(id, r?.PaymentMethod);
        return ok ? Ok(new { ok, msg, registration = ToNetworkDto(updated!) }) : NotFound(new { ok = false, error = msg });
    }

    [HttpPost("register/master/{id:int}/later")]
    public async Task<IActionResult> DeferMasterOrder(int id)
    {
        var (ok, msg, updated) = await svc.DeferMasterOrderAsync(id);
        return ok ? Ok(new { ok, msg, registration = ToNetworkDto(updated!) }) : NotFound(new { ok = false, error = msg });
    }

    // ===== Wave 4 Screen 1: Register/CreateNetworkNoCreateOrg (Không tạo mới Org) =====
    [HttpGet("register/network-no-org")]
    public async Task<IActionResult> NetworkNoCreateOrgs([FromQuery] string? q = null)
        => Ok((await svc.NetworksAsync(q)).Where(r => r.RegistrationType == "NETWORK_NO_ORG").Select(ToNetworkDto));

    [HttpPost("register/network-no-org")]
    public async Task<IActionResult> CreateNetworkNoCreateOrg([FromBody] CreateNetworkNoOrgReq r)
    {
        var nnt = MapNnt(r);
        var reg = new NetworkRegistration
        {
            ParentOrgId = r.ParentOrgId,
            InosNetworkCode = r.InosNetworkCode,
            PackageType = r.PackageType,
            IsAgreedTerms = r.IsAgreedTerms ?? true,
            Mst = r.Mst ?? "",
            OrgName = r.Name ?? "",
            ShortName = r.ShortName,
            DlCode = r.DlCode,
            PackageIds = r.PackageIds,
            QtyLicense = r.QtyLicense > 0 ? r.QtyLicense : 1,
            DiscountCode = r.DiscountCode,
            DiscountAmount = r.DiscountAmount,
            TotalAmount = r.TotalAmount,
            TotalAmountActual = r.TotalAmountActual,
            PaymentCode = r.PaymentCode ?? "",
            OrderStatus = r.OrderStatus ?? "PENDING",
            PaymentMethod = r.PaymentMethod ?? "VNPAY",
            Remark = r.Remark
        };
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "register";
        var (ok, msg, created) = await svc.CreateNetworkNoCreateOrgAsync(nnt, reg, actor);
        return ok ? Ok(new { ok, msg, id = created!.Id, registration = ToNetworkDto(created) }) : BadRequest(new { ok, error = msg });
    }

    // ===== Wave 4 Screen 2: Register/BuyPackage (Gói cước & Đơn hàng) =====
    [HttpGet("packages")]
    public async Task<IActionResult> ServicePackages([FromQuery] bool activeOnly = false)
        => Ok((await svc.ServicePackagesAsync(activeOnly)).Select(ToPackageDto));

    [HttpGet("packages/orders")]
    public async Task<IActionResult> PackageOrders([FromQuery] string? taxCode = null, [FromQuery] int? paymentStatus = null)
        => Ok((await svc.PackageOrdersAsync(taxCode, paymentStatus)).Select(ToPackageOrderDto));

    [HttpGet("packages/orders/{id:int}")]
    public async Task<IActionResult> PackageOrder(int id)
    {
        var o = await svc.GetPackageOrderAsync(id);
        return o == null ? NotFound(new { error = "ERR_ORDER_NOT_FOUND: Không tìm thấy đơn hàng." }) : Ok(ToPackageOrderDto(o));
    }

    [HttpPost("packages/orders")]
    public async Task<IActionResult> CreatePackageOrder([FromBody] CreatePackageOrderReq r)
    {
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "register";
        var (ok, msg, created) = await svc.CreatePackageOrderAsync(new PackageOrderCreateInput
        {
            TaxCode = r.TaxCode,
            PackageId = r.PackageId,
            PackageCode = r.PackageCode,
            PackageIds = r.PackageIds,
            Quantity = r.Quantity ?? 1,
            DiscountCode = r.DiscountCode,
            DiscountAmount = r.DiscountAmount,
            VatRate = r.VatRate,
            PaymentMethod = r.PaymentMethod,
            PayImmediately = r.PayImmediately ?? false,
            InvoiceBuyerName = r.InvoiceBuyerName,
            InvoiceBuyerTaxCode = r.InvoiceBuyerTaxCode,
            InvoiceBuyerAddress = r.InvoiceBuyerAddress,
            InvoiceBuyerEmail = r.InvoiceBuyerEmail,
            Remark = r.Remark
        }, actor);
        return ok ? Ok(new { ok, msg, id = created!.Id, order = ToPackageOrderDto(created) }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("packages/orders/{id:int}/pay")]
    public async Task<IActionResult> PayPackageOrder(int id, [FromBody] PayPackageOrderReq? r = null)
    {
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "payment";
        var (ok, msg, updated) = await svc.PayPackageOrderAsync(id, r?.PaymentMethod, actor);
        if (!ok && msg.Contains("ERR_ORDER_NOT_FOUND")) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg, order = ToPackageOrderDto(updated!) }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("packages/orders/{id:int}/cancel")]
    public async Task<IActionResult> CancelPackageOrder(int id)
    {
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "register";
        var (ok, msg, updated) = await svc.CancelPackageOrderAsync(id, actor);
        if (!ok && msg.Contains("ERR_ORDER_NOT_FOUND")) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg, order = ToPackageOrderDto(updated!) }) : BadRequest(new { ok, error = msg });
    }

    // ===== Wave 4 Screen 3: DMS_Invoice/HoaDonCho =====
    [HttpGet("dms-invoices")]
    public async Task<IActionResult> DmsInvoices(
        [FromQuery] string? taxCode = null,
        [FromQuery] string? invoiceNo = null,
        [FromQuery] string? buyerName = null,
        [FromQuery] int? status = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        var rows = await svc.DmsInvoicesAsync(new DmsInvoiceFilter
        {
            TaxCode = taxCode, InvoiceNo = invoiceNo, BuyerName = buyerName, Status = status, FromDate = fromDate, ToDate = toDate
        });
        return Ok(rows.Select(ToDmsInvoiceDto));
    }

    [HttpGet("dms-invoices/{id:int}")]
    public async Task<IActionResult> DmsInvoice(int id)
    {
        var d = await svc.GetDmsInvoiceAsync(id);
        return d == null ? NotFound(new { error = "ERR_DMS_INVOICE_NOT_FOUND: Không tìm thấy hóa đơn chờ DMS." }) : Ok(ToDmsInvoiceDto(d));
    }

    [HttpPost("dms-invoices")]
    public async Task<IActionResult> CreateDmsInvoice([FromBody] CreateDmsInvoiceReq r)
    {
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "dms";
        var (ok, msg, created) = await svc.CreateDmsInvoiceAsync(new DmsInvoice
        {
            RefId = r.RefId ?? "",
            TransactionId = r.TransactionId ?? "",
            TaxCode = r.TaxCode ?? "",
            InvoiceTemplate = r.InvoiceTemplate ?? "1",
            InvoiceSeries = r.InvoiceSeries ?? "1C26TAA",
            InvoiceNo = r.InvoiceNo,
            InvoiceDate = r.InvoiceDate ?? DateTime.Today,
            BuyerTaxCode = r.BuyerTaxCode,
            BuyerName = r.BuyerName ?? "",
            BuyerUnitName = r.BuyerUnitName,
            BuyerAddress = r.BuyerAddress,
            BuyerEmail = r.BuyerEmail,
            TotalAmountWithoutVat = r.TotalAmountWithoutVat,
            VatRate = r.VatRate ?? 10m,
            TotalVatAmount = r.TotalVatAmount ?? 0m,
            TotalAmount = r.TotalAmount ?? 0m,
            SourceType = r.SourceType ?? "DMS"
        }, actor);
        return ok ? Ok(new { ok, msg, id = created!.Id, dmsInvoice = ToDmsInvoiceDto(created) }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("dms-invoices/{id:int}/approve")]
    public async Task<IActionResult> ApproveDmsInvoice(int id)
    {
        var (ok, msg, updated) = await svc.ApproveDmsInvoiceAsync(id, User?.Identity?.Name ?? "admin");
        if (!ok && msg.Contains("ERR_DMS_INVOICE_NOT_FOUND")) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg, dmsInvoice = ToDmsInvoiceDto(updated!) }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("dms-invoices/{id:int}/reject")]
    public async Task<IActionResult> RejectDmsInvoice(int id, [FromBody] RejectDmsReq r)
    {
        var (ok, msg, updated) = await svc.RejectDmsInvoiceAsync(id, r.Reason, User?.Identity?.Name ?? "admin");
        if (!ok && msg.Contains("ERR_DMS_INVOICE_NOT_FOUND")) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg, dmsInvoice = ToDmsInvoiceDto(updated!) }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("dms-invoices/{id:int}/issue")]
    public async Task<IActionResult> IssueDmsInvoice(int id, [FromBody] IssueDmsReq? r = null)
    {
        var (ok, msg, updated, issued) = await svc.IssueDmsInvoiceAsync(id, r?.SerialNumberCa, User?.Identity?.Name ?? "admin");
        if (!ok && msg.Contains("ERR_DMS_INVOICE_NOT_FOUND")) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg, dmsInvoice = ToDmsInvoiceDto(updated!), issuedInvoice = issued == null ? null : ToDto(issued) }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("dms-invoices/batch-issue")]
    public async Task<IActionResult> BatchIssueDmsInvoices([FromBody] BatchIssueDmsReq r)
    {
        if (r.Ids == null || r.Ids.Count == 0) return BadRequest(new { ok = false, error = "Cần danh sách Ids." });
        var (okCount, failCount, messages) = await svc.BatchIssueDmsInvoicesAsync(r.Ids, r.SerialNumberCa, User?.Identity?.Name ?? "admin");
        return Ok(new { ok = okCount > 0, okCount, failCount, messages });
    }

    [HttpDelete("dms-invoices/{id:int}")]
    public async Task<IActionResult> DeleteDmsInvoice(int id)
    {
        var (ok, msg) = await svc.DeleteDmsInvoiceAsync(id, User?.Identity?.Name ?? "admin");
        if (!ok && msg.Contains("ERR_DMS_INVOICE_NOT_FOUND")) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg }) : BadRequest(new { ok, error = msg });
    }

    // ===== Wave 4 Screen 4: Register/MauNVAT (Cấu hình mẫu hóa đơn GTGT) =====
    [HttpGet("templates/mau-nvat")]
    public async Task<IActionResult> MauNvatTemplates(
        [FromQuery] string? invoiceTemplate = null,
        [FromQuery] string? invoiceSeries = null,
        [FromQuery] string? templateName = null,
        [FromQuery] string? taxCode = null,
        [FromQuery] string? groupCode = null)
        => Ok((await svc.InvoiceTemplateConfigsAsync(invoiceTemplate, invoiceSeries, templateName, taxCode, groupCode)).Select(ToTemplateConfigDto));

    [HttpGet("templates/mau-nvat/{id:int}")]
    public async Task<IActionResult> MauNvatTemplate(int id)
    {
        var t = await svc.GetInvoiceTemplateConfigAsync(id);
        return t == null ? NotFound(new { error = "ERR_TEMPLATE_NOT_FOUND: Không tìm thấy mẫu hóa đơn." }) : Ok(ToTemplateConfigDto(t));
    }

    [HttpPost("templates/mau-nvat")]
    public Task<IActionResult> CreateMauNvatTemplate([FromBody] CreateMauNvatReq r)
        => CreateTemplateByGroupAsync(r.GroupCode ?? "MAUNVAT", r);

    [HttpPut("templates/mau-nvat/{id:int}")]
    public async Task<IActionResult> UpdateMauNvatTemplate(int id, [FromBody] UpdateMauNvatReq r)
    {
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "admin";
        var (ok, msg, updated) = await svc.UpdateInvoiceTemplateConfigAsync(id, new InvoiceTemplateConfigUpdateInput
        {
            SellerName = r.SellerName,
            SellerAddress = r.SellerAddress,
            SellerPhone = r.SellerPhone,
            SellerBankAccount = r.SellerBankAccount,
            TemplateName = r.TemplateName,
            InvoiceTemplate = r.InvoiceTemplate,
            InvoiceSeries = r.InvoiceSeries,
            TemplateType = r.TemplateType,
            GroupCode = r.GroupCode,
            LogoPath = r.LogoPath,
            BackgroundFile = r.BackgroundFile,
            BannerColor = r.BannerColor,
            InvoiceTitleEn = r.InvoiceTitleEn,
            XmlContent = r.XmlContent,
            FooterNote = r.FooterNote,
            IsDefault = r.IsDefault,
            IsActive = r.IsActive
        }, actor);
        if (!ok && msg.Contains("ERR_TEMPLATE_NOT_FOUND")) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg, template = ToTemplateConfigDto(updated!) }) : BadRequest(new { ok, error = msg });
    }

    // ===== Wave 5 Screens 7, 8, 9: Mau1VAT / MauBasic / MauKHX20 =====
    [HttpGet("templates/mau-1vat")]
    public async Task<IActionResult> Mau1VatTemplates([FromQuery] string? invoiceTemplate = null, [FromQuery] string? invoiceSeries = null, [FromQuery] string? templateName = null, [FromQuery] string? taxCode = null)
        => Ok((await svc.InvoiceTemplateConfigsAsync(invoiceTemplate, invoiceSeries, templateName, taxCode, "MAU1VAT")).Select(ToTemplateConfigDto));

    [HttpPost("templates/mau-1vat")]
    public Task<IActionResult> CreateMau1VatTemplate([FromBody] CreateMauNvatReq r) => CreateTemplateByGroupAsync("MAU1VAT", r);

    [HttpPut("templates/mau-1vat/{id:int}")]
    public Task<IActionResult> UpdateMau1VatTemplate(int id, [FromBody] UpdateMauNvatReq r) => UpdateMauNvatTemplate(id, r);

    [HttpGet("templates/mau-basic")]
    public async Task<IActionResult> MauBasicTemplates([FromQuery] string? invoiceTemplate = null, [FromQuery] string? invoiceSeries = null, [FromQuery] string? templateName = null, [FromQuery] string? taxCode = null)
        => Ok((await svc.InvoiceTemplateConfigsAsync(invoiceTemplate, invoiceSeries, templateName, taxCode, "MAUBASIC")).Select(ToTemplateConfigDto));

    [HttpPost("templates/mau-basic")]
    public Task<IActionResult> CreateMauBasicTemplate([FromBody] CreateMauNvatReq r) => CreateTemplateByGroupAsync("MAUBASIC", r);

    [HttpPut("templates/mau-basic/{id:int}")]
    public Task<IActionResult> UpdateMauBasicTemplate(int id, [FromBody] UpdateMauNvatReq r) => UpdateMauNvatTemplate(id, r);

    [HttpGet("templates/mau-khx20")]
    public async Task<IActionResult> MauKhx20Templates([FromQuery] string? invoiceTemplate = null, [FromQuery] string? invoiceSeries = null, [FromQuery] string? templateName = null, [FromQuery] string? taxCode = null)
        => Ok((await svc.InvoiceTemplateConfigsAsync(invoiceTemplate, invoiceSeries, templateName, taxCode, "MAUKHX20")).Select(ToTemplateConfigDto));

    [HttpPost("templates/mau-khx20")]
    public Task<IActionResult> CreateMauKhx20Template([FromBody] CreateMauNvatReq r) => CreateTemplateByGroupAsync("MAUKHX20", r);

    [HttpPut("templates/mau-khx20/{id:int}")]
    public Task<IActionResult> UpdateMauKhx20Template(int id, [FromBody] UpdateMauNvatReq r) => UpdateMauNvatTemplate(id, r);

    private async Task<IActionResult> CreateTemplateByGroupAsync(string groupCode, CreateMauNvatReq r)
    {
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "admin";
        var (ok, msg, created) = await svc.CreateInvoiceTemplateConfigAsync(new InvoiceTemplateConfig
        {
            TaxCode = r.TaxCode ?? "",
            SellerName = r.SellerName ?? "",
            SellerAddress = r.SellerAddress,
            SellerPhone = r.SellerPhone,
            SellerBankAccount = r.SellerBankAccount,
            TemplateCode = r.TemplateCode ?? "",
            TemplateName = r.TemplateName ?? "",
            InvoiceTemplate = r.InvoiceTemplate ?? "",
            InvoiceSeries = r.InvoiceSeries ?? "",
            TemplateType = r.TemplateType ?? "C",
            GroupCode = groupCode,
            LogoPath = r.LogoPath,
            BackgroundFile = r.BackgroundFile,
            BannerColor = r.BannerColor,
            InvoiceTitleEn = r.InvoiceTitleEn,
            XmlContent = r.XmlContent,
            FooterNote = r.FooterNote,
            IsDefault = r.IsDefault ?? false,
            IsActive = r.IsActive ?? true
        }, actor);
        return ok ? Ok(new { ok, msg, id = created!.Id, template = ToTemplateConfigDto(created) }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("templates/mau-nvat/{id:int}/activate")]
    public async Task<IActionResult> ActivateMauNvatTemplate(int id, [FromQuery] bool setDefault = true)
    {
        var (ok, msg, updated) = await svc.ActivateInvoiceTemplateConfigAsync(id, setDefault, User?.Identity?.Name ?? "admin");
        if (!ok && msg.Contains("ERR_TEMPLATE_NOT_FOUND")) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg, template = ToTemplateConfigDto(updated!) }) : BadRequest(new { ok, error = msg });
    }

    [HttpDelete("templates/mau-nvat/{id:int}")]
    public async Task<IActionResult> DeleteMauNvatTemplate(int id)
    {
        var (ok, msg) = await svc.DeleteInvoiceTemplateConfigAsync(id);
        return ok ? Ok(new { ok, msg }) : NotFound(new { ok, error = msg });
    }

    // ===== Wave 4 Screen 5: Invoice_Invoice/InvoiceOut (Hóa đơn đầu vào) =====
    [HttpGet("input-invoices")]
    public async Task<IActionResult> InputInvoices([FromQuery] InvoiceInputFilter filter)
        => Ok((await svc.InvoiceInputsAsync(filter)).Select(ToInvoiceInputDto));

    [HttpGet("input-invoices/{id:int}")]
    public async Task<IActionResult> InputInvoice(int id)
    {
        var i = await svc.GetInvoiceInputAsync(id);
        return i == null ? NotFound(new { error = "Không tìm thấy hóa đơn đầu vào." }) : Ok(ToInvoiceInputDto(i));
    }

    [HttpPost("input-invoices")]
    public async Task<IActionResult> CreateInputInvoice([FromBody] CreateInvoiceInputReq r)
    {
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "admin";
        var (ok, msg, created) = await svc.CreateInvoiceInputAsync(new InvoiceInput
        {
            InvoiceCode = r.InvoiceCode ?? "",
            Mst = r.Mst ?? "",
            NntFullName = r.NntFullName ?? "",
            NntFullAddress = r.NntFullAddress,
            NntPhone = r.NntPhone,
            NntEmail = r.NntEmail,
            NntAccNo = r.NntAccNo,
            NntBankName = r.NntBankName,
            CustomerMst = r.CustomerMst ?? "",
            CustomerNntCode = r.CustomerNntCode,
            CustomerNntName = r.CustomerNntName ?? "",
            CustomerNntAddress = r.CustomerNntAddress,
            CustomerNntBuyerName = r.CustomerNntBuyerName,
            FormNo = r.FormNo ?? "",
            Sign = r.Sign ?? "",
            InvoiceNo = r.InvoiceNo ?? "",
            InvoiceDateUtc = r.InvoiceDateUtc ?? DateTime.Today,
            TInvoiceCode = r.TInvoiceCode,
            PaymentMethodCode = r.PaymentMethodCode ?? "TMCK",
            CurrencyCode = r.CurrencyCode ?? "VND",
            CurrencyRate = r.CurrencyRate ?? 1m,
            TotalValInvoice = r.TotalValInvoice,
            TotalValVat = r.TotalValVat,
            TotalValPmt = r.TotalValPmt ?? 0m,
            ValGoodsNotTaxable = r.ValGoodsNotTaxable ?? 0m,
            ValGoodsNotChargeTax = r.ValGoodsNotChargeTax ?? 0m,
            ValGoodsVat5 = r.ValGoodsVat5 ?? 0m,
            ValVat5 = r.ValVat5 ?? 0m,
            ValGoodsVat8 = r.ValGoodsVat8 ?? 0m,
            ValVat8 = r.ValVat8 ?? 0m,
            ValGoodsVat10 = r.ValGoodsVat10 ?? 0m,
            ValVat10 = r.ValVat10 ?? 0m,
            InvoiceVerifyCqtCode = r.InvoiceVerifyCqtCode,
            InvoiceStatus = r.InvoiceStatus ?? "PENDING",
            EmailSend = r.EmailSend,
            Remark = r.Remark
        }, actor);
        return ok ? Ok(new { ok, msg, id = created!.Id, invoiceInput = ToInvoiceInputDto(created) }) : BadRequest(new { ok, error = msg });
    }

    [HttpPut("input-invoices/{id:int}")]
    public async Task<IActionResult> UpdateInputInvoice(int id, [FromBody] UpdateInvoiceInputReq r)
    {
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "admin";
        var (ok, msg, updated) = await svc.UpdateInvoiceInputAsync(id, new InvoiceInputUpdateInput
        {
            NntFullName = r.NntFullName,
            NntFullAddress = r.NntFullAddress,
            NntPhone = r.NntPhone,
            NntEmail = r.NntEmail,
            CustomerNntName = r.CustomerNntName,
            CustomerNntAddress = r.CustomerNntAddress,
            CustomerNntBuyerName = r.CustomerNntBuyerName,
            PaymentMethodCode = r.PaymentMethodCode,
            CurrencyCode = r.CurrencyCode,
            CurrencyRate = r.CurrencyRate,
            TotalValInvoice = r.TotalValInvoice,
            TotalValVat = r.TotalValVat,
            TotalValPmt = r.TotalValPmt,
            ValGoodsNotTaxable = r.ValGoodsNotTaxable,
            ValGoodsNotChargeTax = r.ValGoodsNotChargeTax,
            ValGoodsVat5 = r.ValGoodsVat5,
            ValVat5 = r.ValVat5,
            ValGoodsVat8 = r.ValGoodsVat8,
            ValVat8 = r.ValVat8,
            ValGoodsVat10 = r.ValGoodsVat10,
            ValVat10 = r.ValVat10,
            InvoiceVerifyCqtCode = r.InvoiceVerifyCqtCode,
            InvoiceStatus = r.InvoiceStatus,
            EmailSend = r.EmailSend,
            Remark = r.Remark
        }, actor);
        if (!ok && msg.Contains("Không tìm thấy")) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg, invoiceInput = ToInvoiceInputDto(updated!) }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("input-invoices/{id:int}/verify")]
    public async Task<IActionResult> VerifyInputInvoice(int id, [FromBody] VerifyInvoiceInputReq r)
    {
        var (ok, msg, updated) = await svc.VerifyInvoiceInputAsync(id, r.Status ?? "APPROVED", r.VerifyCode, User?.Identity?.Name ?? "admin");
        if (!ok && msg.Contains("Không tìm thấy")) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg, invoiceInput = ToInvoiceInputDto(updated!) }) : BadRequest(new { ok, error = msg });
    }

    [HttpDelete("input-invoices/{id:int}")]
    public async Task<IActionResult> DeleteInputInvoice(int id)
    {
        var (ok, msg) = await svc.DeleteInvoiceInputAsync(id);
        if (!ok && msg.Contains("Không tìm thấy")) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg }) : BadRequest(new { ok, error = msg });
    }

    // ===== Wave 5 Screens 1..6 & 10: ForgetPassword, ResetPassword, Active, ActiveAccount, VnPayReturn, ShowPopupGenNetwork, AddCustomerNNT =====
    [Microsoft.AspNetCore.Authorization.AllowAnonymous]
    [HttpPost("register/forget-password")]
    public async Task<IActionResult> ForgetPasswordApi([FromBody] ForgetPasswordReq r)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var (ok, msg, req) = await svc.CreatePasswordResetAsync(r.Email ?? "", ip);
        return ok ? Ok(new { ok, msg, id = req!.Id, resetRequest = ToPasswordResetDto(req) }) : BadRequest(new { ok, error = msg });
    }

    [HttpGet("register/reset-requests")]
    public async Task<IActionResult> ResetRequestsApi([FromQuery] string? email = null)
        => Ok((await svc.PasswordResetRequestsAsync(email)).Select(ToPasswordResetDto));

    [Microsoft.AspNetCore.Authorization.AllowAnonymous]
    [HttpPost("register/reset-password")]
    public async Task<IActionResult> ResetPasswordApi([FromBody] ResetPasswordReq r)
    {
        var (ok, msg, req) = await svc.ResetPasswordAsync(r.Email ?? "", r.Code ?? "", r.Pass ?? "", r.ConfPass ?? "");
        return ok ? Ok(new { ok, msg, resetRequest = ToPasswordResetDto(req!) }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("register/active")]
    public async Task<IActionResult> ActiveMstApi([FromBody] ActiveMstReq r)
    {
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "active";
        var (ok, msg, log) = await svc.ActivateNntByMstAsync(r.Mst ?? "", actor);
        if (!ok && msg.Contains("ERR_NNT_NOT_FOUND")) return NotFound(new { ok = false, error = msg, log = log == null ? null : ToActivationLogDto(log) });
        return ok ? Ok(new { ok, msg, log = ToActivationLogDto(log!) }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("register/active-account")]
    public async Task<IActionResult> ActiveAccountApi([FromBody] ActiveAccountReq r)
    {
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "activate";
        var (ok, msg, log) = await svc.ActivateAccountAsync(r.Uuid ?? "", r.NetworkId ?? "", actor);
        return ok ? Ok(new { ok, msg, log = ToActivationLogDto(log!) }) : BadRequest(new { ok, error = msg, log = log == null ? null : ToActivationLogDto(log) });
    }

    [HttpGet("register/activations")]
    public async Task<IActionResult> ActivationsApi([FromQuery] string? mst = null)
        => Ok((await svc.UserActivationLogsAsync(mst)).Select(ToActivationLogDto));

    [HttpGet("register/vnpay-config")]
    public IActionResult VnPayConfigApi() => Ok(new { configured = TvanService.VnPayConfigured, canSimulate = TvanService.IsDevelopment });

    // Chỉ để thử trên máy dev: ở bản thật, ai xin được chữ ký là tự báo "đã thanh toán".
    [HttpPost("register/vnpay-sign")]
    public IActionResult ComputeVnPaySignApi([FromBody] VnPayReturnInput r)
        => !TvanService.IsDevelopment
            ? StatusCode(403, new { ok = false, error = "Kết quả thanh toán chỉ nhận từ cổng VNPay, không tự ký trên máy chủ." })
            : Ok(new { vnp_SecureHash = svc.ComputeVnPaySignature(r) });

    [HttpPost("register/vnpay-return")]
    public async Task<IActionResult> VnPayReturnApi([FromBody] VnPayReturnInput r)
    {
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "vnpay";
        var (ok, msg, tx) = await svc.ProcessVnPayReturnAsync(r, actor);
        if (!ok && msg.Contains("ERR_ORDER_NOT_FOUND")) return NotFound(new { ok = false, error = msg, transaction = tx == null ? null : ToVnPayTxDto(tx) });
        return ok ? Ok(new { ok, msg, transaction = ToVnPayTxDto(tx!) }) : BadRequest(new { ok, error = msg, transaction = tx == null ? null : ToVnPayTxDto(tx) });
    }

    [HttpGet("register/vnpay-transactions")]
    public async Task<IActionResult> VnPayTransactionsApi([FromQuery] string? txnRef = null)
        => Ok((await svc.PaymentOrderVnpsAsync(txnRef)).Select(ToVnPayTxDto));

    [HttpPost("register/check-order-status")]
    public async Task<IActionResult> CheckOrderStatusApi([FromBody] CheckOrderStatusReq r)
    {
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "gennetwork";
        var (ok, msg, res) = await svc.CheckOrderStatusAndGenNetworkAsync(r.PaymentCode, r.OrderId, r.Mst, actor);
        if (!ok && msg.Contains("ERR_ORDER_NOT_FOUND")) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg, result = res }) : BadRequest(new { ok, error = msg });
    }

    [HttpGet("customers")]
    public async Task<IActionResult> Customers([FromQuery] CustomerNntFilter filter)
        => Ok((await svc.CustomerNntsAsync(filter)).Select(ToCustomerNntDto));

    [HttpGet("customers/{id:int}")]
    public async Task<IActionResult> Customer(int id)
    {
        var c = await svc.GetCustomerNntAsync(id);
        return c == null ? NotFound(new { error = "ERR_CUSTOMER_NOT_FOUND: Không tìm thấy khách hàng." }) : Ok(ToCustomerNntDto(c));
    }

    [HttpPost("customers")]
    public async Task<IActionResult> CreateCustomer([FromBody] CreateCustomerNntReq r)
    {
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "admin";
        var (ok, msg, created) = await svc.CreateCustomerNntAsync(new CustomerNnt
        {
            Mst = r.Mst ?? "",
            CustomerNntCode = r.CustomerNntCode ?? "",
            CustomerMst = r.CustomerMst,
            NetworkId = r.NetworkId,
            AccCenterCode = r.AccCenterCode,
            CustomerNntName = r.CustomerNntName ?? "",
            CustomerNntType = r.CustomerNntType,
            CustomerNntAddress = r.CustomerNntAddress ?? "",
            CustomerNntEmail = r.CustomerNntEmail,
            CustomerNntPhone = r.CustomerNntPhone,
            CustomerNntFax = r.CustomerNntFax,
            ContactName = r.ContactName,
            ContactPhone = r.ContactPhone,
            ContactEmail = r.ContactEmail,
            CustomerNntDob = r.CustomerNntDob,
            ProvinceCode = r.ProvinceCode,
            ProvinceName = r.ProvinceName,
            DistrictCode = r.DistrictCode,
            DistrictName = r.DistrictName,
            AccNo = r.AccNo,
            BankName = r.BankName,
            GovIdType = r.GovIdType,
            GovId = r.GovId,
            Remark = r.Remark,
            FlagActive = r.FlagActive ?? "1"
        }, actor);
        return ok ? Ok(new { ok, msg, id = created!.Id, customer = ToCustomerNntDto(created) }) : BadRequest(new { ok, error = msg });
    }

    [HttpPut("customers/{id:int}")]
    public async Task<IActionResult> UpdateCustomer(int id, [FromBody] CustomerNntUpdateInput r)
    {
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "admin";
        var (ok, msg, updated) = await svc.UpdateCustomerNntAsync(id, r, actor);
        if (!ok && msg.Contains("ERR_CUSTOMER_NOT_FOUND")) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg, customer = ToCustomerNntDto(updated!) }) : BadRequest(new { ok, error = msg });
    }

    [HttpDelete("customers/{id:int}")]
    public async Task<IActionResult> DeleteCustomer(int id)
    {
        var (ok, msg) = await svc.DeleteCustomerNntAsync(id);
        if (!ok && msg.Contains("ERR_CUSTOMER_NOT_FOUND")) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg }) : BadRequest(new { ok, error = msg });
    }

    // ===== Wave 4 Screen 6: Report/Rpt_InvoiceInvoice_ResultUsed =====
    [HttpGet("reports/invoice-usage")]
    public async Task<IActionResult> InvoiceUsageReport(
        [FromQuery] string? mst = null,
        [FromQuery] string? invoiceType = null,
        [FromQuery] string? formNo = null,
        [FromQuery] string? sign = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        var rows = await svc.GetInvoiceUsageReportAsync(mst, invoiceType, formNo, sign, fromDate, toDate);
        return Ok(rows);
    }

    // ===== Invoice_Invoice (Wave 1 + Wave 2 + Wave 3 Index filters) =====
    [HttpGet("invoices")]
    public async Task<IActionResult> Invoices(
        [FromQuery] InvoiceStatus? status,
        [FromQuery] int? nntId,
        [FromQuery] string? mst = null,
        [FromQuery] DateTime? fromdate = null,
        [FromQuery] DateTime? todate = null,
        [FromQuery] DateTime? ngayhdfrom = null,
        [FromQuery] DateTime? ngayhdto = null,
        [FromQuery] string? formno = null,
        [FromQuery] string? sign = null,
        [FromQuery] string? invoiceNo = null,
        [FromQuery] string? customerNntName = null,
        [FromQuery] string? customerMst = null,
        [FromQuery] string? customerNntBuyerName = null,
        [FromQuery] string? govId = null,
        [FromQuery] string? sourceInvoiceCode = null,
        [FromQuery] string? invoiceAdjType = null,
        [FromQuery] string? invoiceStatus = null,
        [FromQuery] string? invoiceCode = null,
        [FromQuery] string? tctCode = null,
        [FromQuery] string? tInvoiceCode = null,
        [FromQuery] string? flagCktm = null,
        [FromQuery] bool? isprovide = null,
        [FromQuery] bool? issign = null,
        [FromQuery] string? q = null)
        => Ok((await svc.InvoicesFilteredAsync(new InvoiceFilter
        {
            Status = status,
            NntId = nntId,
            Mst = mst,
            FromDate = fromdate,
            ToDate = todate,
            NgayHdFrom = ngayhdfrom,
            NgayHdTo = ngayhdto,
            FormNo = formno,
            Sign = sign,
            InvoiceNo = invoiceNo,
            CustomerNntName = customerNntName,
            CustomerMst = customerMst,
            CustomerNntBuyerName = customerNntBuyerName,
            GovId = govId,
            SourceInvoiceCode = sourceInvoiceCode,
            InvoiceAdjType = invoiceAdjType,
            InvoiceStatusText = invoiceStatus,
            InvoiceCode = invoiceCode,
            TctCode = tctCode,
            TInvoiceCode = tInvoiceCode,
            FlagCktm = flagCktm,
            IsProvide = isprovide,
            IsSign = issign,
            Q = q
        })).Select(ToDto));

    // Port 1:1 Invoice_Invoice/Search.cshtml — Tìm kiếm hóa đơn phân trang (exact == vs LIKE)
    [HttpGet("invoices/search")]
    public async Task<IActionResult> SearchInvoices(
        [FromQuery] InvoiceStatus? status,
        [FromQuery] int? nntId,
        [FromQuery] string? mst = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] DateTime? ngayHdFrom = null,
        [FromQuery] DateTime? ngayHdTo = null,
        [FromQuery] string? formNo = null,
        [FromQuery] string? sign = null,
        [FromQuery] string? invoiceNo = null,
        [FromQuery] string? customerNntName = null,
        [FromQuery] string? customerMst = null,
        [FromQuery] string? customerNntBuyerName = null,
        [FromQuery] string? govId = null,
        [FromQuery] string? sourceInvoiceCode = null,
        [FromQuery] string? invoiceAdjType = null,
        [FromQuery] string? invoiceStatus = null,
        [FromQuery] string? invoiceCode = null,
        [FromQuery] string? tctCode = null,
        [FromQuery] string? tInvoiceCode = null,
        [FromQuery] string? flagCktm = null,
        [FromQuery] string? q = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var paged = await svc.SearchInvoicesPagedAsync(new InvoiceFilter
        {
            Status = status,
            NntId = nntId,
            Mst = mst,
            FromDate = fromDate,
            ToDate = toDate,
            NgayHdFrom = ngayHdFrom,
            NgayHdTo = ngayHdTo,
            FormNo = formNo,
            Sign = sign,
            InvoiceNo = invoiceNo,
            CustomerNntName = customerNntName,
            CustomerMst = customerMst,
            CustomerNntBuyerName = customerNntBuyerName,
            GovId = govId,
            SourceInvoiceCode = sourceInvoiceCode,
            InvoiceAdjType = invoiceAdjType,
            InvoiceStatusText = invoiceStatus,
            InvoiceCode = invoiceCode,
            TctCode = tctCode,
            TInvoiceCode = tInvoiceCode,
            FlagCktm = flagCktm,
            Q = q,
            Page = page,
            PageSize = pageSize
        });
        return Ok(new
        {
            totalCount = paged.TotalCount,
            page = paged.Page,
            pageSize = paged.PageSize,
            totalPages = paged.TotalPages,
            items = paged.Items.Select(ToDto)
        });
    }

    [HttpPost("invoices/{id:int}/provide-no")]
    public async Task<IActionResult> ProvideInvoiceNo(int id)
    {
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "admin";
        var (ok, msg, inv) = await svc.ProvideInvoiceNoAsync(id, actor);
        if (!ok && msg.Contains("Không tìm thấy")) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg, invoice = ToDto(inv!) }) : BadRequest(new { ok, error = msg });
    }

    [HttpDelete("invoices/{id:int}")]
    public async Task<IActionResult> DeleteDraftInvoice(int id)
    {
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "admin";
        var (ok, msg) = await svc.DeleteDraftInvoiceAsync(id, actor);
        if (!ok && msg.Contains("Không tìm thấy")) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("invoices/{id:int}/lock")]
    public async Task<IActionResult> LockInvoice(int id, [FromBody] LockReq? r = null)
    {
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "admin";
        var (ok, msg, inv) = await svc.SetInvoiceLockAsync(id, r?.Locked ?? true, actor);
        if (!ok) return NotFound(new { ok = false, error = msg });
        return Ok(new { ok, msg, invoice = ToDto(inv!) });
    }

    // ===== Invoice_TempInvoice (CreateReportbro.cshtml) =====
    [HttpGet("temp-invoices")]
    public async Task<IActionResult> TempInvoices([FromQuery] string? q = null)
        => Ok((await svc.TempInvoicesAsync(q)).Select(ToTempInvoiceDto));

    [HttpGet("temp-invoices/{id:int}")]
    public async Task<IActionResult> TempInvoice(int id)
    {
        var t = await svc.GetTempInvoiceAsync(id);
        return t == null ? NotFound(new { error = "Không tìm thấy mẫu hóa đơn / bảng kê tạm." }) : Ok(ToTempInvoiceDto(t));
    }

    [HttpGet("temp-invoices/reportbro-template")]
    public async Task<IActionResult> ReportbroTemplate([FromQuery] string? invoiceTGroupCode = null, [FromQuery] int? nntId = null)
    {
        var grp = string.IsNullOrWhiteSpace(invoiceTGroupCode) ? "INVOICETEMGROUP_CUSTOMIZE" : invoiceTGroupCode.Trim();
        var json = await svc.BuildReportbroTemplateAsync(grp, nntId);
        return Ok(new { invoiceTGroupCode = grp, nntId, reportbroJson = json });
    }

    [HttpPost("temp-invoices")]
    public async Task<IActionResult> CreateTempInvoice([FromBody] CreateTempInvoiceReq r)
    {
        var entity = new TempInvoice
        {
            NntId = r.NntId,
            TInvoiceCode = r.TInvoiceCode ?? "",
            TInvoiceName = r.TInvoiceName ?? "",
            InvoiceType = r.InvoiceType ?? "01GTKT",
            FormNo = r.FormNo ?? "1",
            Symbol = r.Symbol ?? "",
            InvoiceTGroupCode = r.InvoiceTGroupCode ?? "INVOICETEMGROUP_CUSTOMIZE",
            BatchNo = r.BatchNo,
            StartInvoiceNo = r.StartInvoiceNo ?? 1,
            EndInvoiceNo = r.EndInvoiceNo ?? 1000,
            FlagCqtCode = r.FlagCqtCode ?? "C",
            FlagStyleComma = r.FlagStyleComma ?? "0",
            FlagActive = r.FlagActive ?? "1",
            Status = r.Status ?? "DRAFT",
            EffDateStart = r.EffDateStart,
            ReportbroJson = r.ReportbroJson,
            Mst = r.Mst,
            NntName = r.NntName,
            NntAddress = r.NntAddress,
            NntPhone = r.NntPhone,
            NntFax = r.NntFax,
            NntEmail = r.NntEmail,
            NntWebsite = r.NntWebsite,
            NntAccNo = r.NntAccNo,
            NntBankName = r.NntBankName,
            Note = r.Note
        };
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "admin";
        var (ok, msg, created) = await svc.CreateTempInvoiceAsync(entity, actor);
        return ok ? Ok(new { ok, msg, id = created!.Id, tempInvoice = ToTempInvoiceDto(created) }) : BadRequest(new { ok, error = msg });
    }

    [HttpPut("temp-invoices/{id:int}")]
    public async Task<IActionResult> UpdateTempInvoice(int id, [FromBody] UpdateTempInvoiceReq r)
    {
        var existing = await svc.GetTempInvoiceAsync(id);
        if (existing == null) return NotFound(new { ok = false, error = "Không tìm thấy mẫu hóa đơn." });
        var upd = new TempInvoiceUpdateInput
        {
            NntId = r.NntId,
            TInvoiceName = r.TInvoiceName,
            InvoiceType = r.InvoiceType,
            FormNo = r.FormNo,
            Symbol = r.Symbol,
            InvoiceTGroupCode = r.InvoiceTGroupCode,
            BatchNo = r.BatchNo,
            StartInvoiceNo = r.StartInvoiceNo,
            EndInvoiceNo = r.EndInvoiceNo,
            FlagCqtCode = r.FlagCqtCode,
            FlagStyleComma = r.FlagStyleComma,
            FlagActive = r.FlagActive,
            Status = r.Status,
            EffDateStart = r.EffDateStart,
            ReportbroJson = r.ReportbroJson,
            Mst = r.Mst,
            NntName = r.NntName,
            NntAddress = r.NntAddress,
            NntPhone = r.NntPhone,
            NntFax = r.NntFax,
            NntEmail = r.NntEmail,
            NntWebsite = r.NntWebsite,
            NntAccNo = r.NntAccNo,
            NntBankName = r.NntBankName,
            Note = r.Note
        };
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "admin";
        var (ok, msg, updated) = await svc.UpdateTempInvoiceAsync(id, upd, actor);
        return ok ? Ok(new { ok, msg, tempInvoice = ToTempInvoiceDto(updated!) }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("temp-invoices/{id:int}/issued")]
    public async Task<IActionResult> IssuedTempInvoice(int id, [FromBody] IssuedTempReq? r = null)
    {
        var (ok, msg, updated) = await svc.IssuedTempInvoiceAsync(id, r?.EffDateStart, User?.Identity?.Name ?? "admin");
        if (!ok && msg.Contains("Không tìm thấy")) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg, tempInvoice = ToTempInvoiceDto(updated!) }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("temp-invoices/{id:int}/inactive")]
    public async Task<IActionResult> InActiveTempInvoice(int id, [FromBody] InActiveTempReq? r = null)
    {
        var (ok, msg, updated) = await svc.InActiveTempInvoiceAsync(id, r?.FlagActive ?? "0", User?.Identity?.Name ?? "admin");
        if (!ok && msg.Contains("Không tìm thấy")) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg, tempInvoice = ToTempInvoiceDto(updated!) }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("temp-invoices/{id:int}/cancel")]
    public async Task<IActionResult> CancelTempInvoice(int id, [FromBody] CancelTempReq? r = null)
    {
        var (ok, msg, updated) = await svc.CancelTempInvoiceAsync(id, r?.CancelReason, User?.Identity?.Name ?? "admin");
        if (!ok && msg.Contains("Không tìm thấy")) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg, tempInvoice = ToTempInvoiceDto(updated!) }) : BadRequest(new { ok, error = msg });
    }

    [HttpGet("invoices/{id:int}")]
    public async Task<IActionResult> Invoice(int id)
    {
        var i = await svc.GetInvoiceAsync(id);
        if (i == null) return NotFound(new { ok = false, error = $"{ErridNTVAN.Invoice_Invoice_CheckDB_InvoiceNotFound}: Không tìm thấy hóa đơn." });
        var msgs = await svc.MessagesAsync(id);
        return Ok(new
        {
            invoice = ToDto(i),
            messages = msgs.Select(m => new { type = m.Type.ToString(), dir = m.Dir == MsgDir.Out ? "Gửi TCT" : "TCT phản hồi", m.Code, m.Text, m.CreatedAt })
        });
    }

    // Partial PUT anti-wipe cho Invoice_Invoice/Detail
    [HttpPut("invoices/{id:int}")]
    public async Task<IActionResult> UpdateInvoicePartial(int id, [FromBody] InvoicePartialUpdateReq r)
    {
        var input = new InvoicePartialUpdateInput
        {
            BuyerName = r.BuyerName,
            CustomerNntBuyerName = r.CustomerNntBuyerName,
            BuyerMst = r.BuyerMst,
            BuyerAddress = r.BuyerAddress,
            CustomerNntPhone = r.CustomerNntPhone,
            CustomerNntEmail = r.CustomerNntEmail,
            EmailSend = r.EmailSend,
            CustomerNntAccNo = r.CustomerNntAccNo,
            CustomerNntBankName = r.CustomerNntBankName,
            PaymentMethodCode = r.PaymentMethodCode,
            Remark = r.Remark,
            DeleteReason = r.DeleteReason,
            FlagChange = r.FlagChange,
            InvoiceCf1 = r.InvoiceCf1,
            InvoiceCf2 = r.InvoiceCf2,
            InvoiceCf3 = r.InvoiceCf3,
            InvoiceCf4 = r.InvoiceCf4,
            InvoiceCf5 = r.InvoiceCf5,
            InvoiceCf6 = r.InvoiceCf6,
            InvoiceCf7 = r.InvoiceCf7,
            InvoiceCf8 = r.InvoiceCf8,
            InvoiceCf9 = r.InvoiceCf9,
            InvoiceCf10 = r.InvoiceCf10,
            TctRefNo = r.TctRefNo,
            TctChapNhan = r.TctChapNhan,
            TctMaLoi = r.TctMaLoi,
            TctLyDo = r.TctLyDo,
            TctCachXuLy = r.TctCachXuLy
        };
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "admin";
        var (ok, msg, updated) = await svc.UpdateInvoicePartialAsync(id, input, actor);
        if (!ok && msg.Contains(ErridNTVAN.Invoice_Invoice_CheckDB_InvoiceNotFound))
            return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg, invoice = ToDto(updated!) }) : BadRequest(new { ok, error = msg });
    }

    // Port 1:1 Invoice_Invoice/ViewInvoice.cshtml — Render 4 nhóm thuế + QR + Bằng chữ
    [HttpGet("invoices/{id:int}/view")]
    public async Task<IActionResult> ViewInvoiceJson(int id, [FromQuery] int pageSize = 50, [FromQuery] int page = 1)
    {
        var existing = await svc.GetInvoiceAsync(id);
        if (existing == null)
            return NotFound(new { ok = false, error = $"{ErridNTVAN.Invoice_Invoice_CheckDB_InvoiceNotFound}: Không tìm thấy hóa đơn." });
        var model = await svc.GetInvoiceRenderAsync(id, null, pageSize, page);
        return Ok(new
        {
            ok = true,
            invoice = ToDto(model!.Invoice),
            seller = model.Seller == null ? null : ToNntDto(model.Seller),
            taxSummary = new
            {
                model.ValGoodsNotDeclareTax,
                model.ValGoodsNotTaxable,
                model.ValGoodsNotChargeTax,
                model.ValGoodsVat5,
                model.ValVat5,
                model.ValGoodsVat8,
                model.ValVat8,
                model.ValGoodsVat10,
                model.ValVat10,
                model.TotalWithoutTax,
                model.TotalTax,
                model.TotalPayment
            },
            model.AmountInWords,
            model.QrPayload,
            model.QrDataUri,
            model.Page,
            model.PageSize,
            model.TotalPages,
            details = model.PageDetails.Select(ToInvoiceDtlDto),
            messages = model.Messages.Select(m => new { type = m.Type.ToString(), dir = m.Dir == MsgDir.Out ? "Gửi TCT" : "TCT phản hồi", m.Code, m.Text, m.CreatedAt })
        });
    }

    [HttpGet("invoices/{id:int}/xml")]
    public async Task<IActionResult> DownloadInvoiceXml(int id)
    {
        var inv = await svc.GetInvoiceAsync(id);
        if (inv == null)
            return NotFound(new { ok = false, error = $"{ErridNTVAN.Invoice_Invoice_CheckDB_InvoiceNotFound}: Không tìm thấy hóa đơn." });
        var xml = svc.BuildInvoiceXml(inv);
        var bytes = System.Text.Encoding.UTF8.GetBytes(xml);
        var safeNo = string.IsNullOrWhiteSpace(inv.No) ? inv.Id.ToString() : inv.No;
        return File(bytes, "application/xml; charset=utf-8", $"invoice-{inv.Symbol}-{safeNo}.xml");
    }

    [HttpGet("invoices/{id:int}/pdf")]
    public async Task<IActionResult> DownloadInvoicePdf(int id, [FromQuery] string? lang = null)
    {
        var render = await svc.GetInvoiceRenderAsync(id);
        if (render == null)
            return NotFound(new { ok = false, error = $"{ErridNTVAN.Invoice_Invoice_CheckDB_InvoiceNotFound}: Không tìm thấy hóa đơn." });
        var code = InvoiceI18n.ResolveLang(lang, Request.Headers["X-Vina-Lang"].FirstOrDefault());
        var labels = await InvoiceI18n.LoadAsync(HttpContext.RequestServices.GetService<IHttpClientFactory>(), code, HttpContext.RequestAborted);
        var bytes = svc.BuildInvoicePdfBytes(render, labels);
        var safeNo = string.IsNullOrWhiteSpace(render.Invoice.No) ? id.ToString() : render.Invoice.No;
        return File(bytes, "application/pdf", $"invoice-{render.Invoice.Symbol}-{safeNo}.pdf");
    }

    [HttpPost("invoices/{id:int}/print-converted")]
    public async Task<IActionResult> MarkPrintConverted(int id)
    {
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "admin";
        var (ok, msg, inv) = await svc.MarkPrintConvertedAsync(id, actor);
        if (!ok && msg.Contains(ErridNTVAN.Invoice_Invoice_CheckDB_InvoiceNotFound))
            return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg, invoice = ToDto(inv!) }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("invoices")]
    public async Task<IActionResult> CreateInvoice([FromBody] InvoiceReq r)
    {
        var (ok, msg, id) = await svc.CreateInvoiceAsync(MapInvoice(r));
        return ok ? Ok(new { id }) : BadRequest(new { error = msg });
    }

    // Port 1:1 Create_HD_SS.cshtml — Invoice_Invoice (FlagCKTM = "0")
    [HttpPost("invoices/ss")]
    public async Task<IActionResult> CreateInvoiceSs([FromBody] InvoiceSsReq r)
    {
        var inv = MapInvoice(r);
        var details = MapDetails(r.Details);
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "admin";
        var (ok, msg, created) = await svc.CreateInvoiceSsAsync(inv, details, isCktm: false, actor);
        return ok ? Ok(new { ok, msg, id = created!.Id, invoice = ToDto(created) }) : BadRequest(new { ok, error = msg });
    }

    // Port 1:1 CreateCKTM_HD_SS.cshtml — Invoice_Invoice (FlagCKTM = "1", bắt buộc DeclareNo/DeclareDate)
    [HttpPost("invoices/cktm-ss")]
    public async Task<IActionResult> CreateInvoiceCktmSs([FromBody] InvoiceSsReq r)
    {
        var inv = MapInvoice(r);
        var details = MapDetails(r.Details);
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "admin";
        var (ok, msg, created) = await svc.CreateInvoiceSsAsync(inv, details, isCktm: true, actor);
        return ok ? Ok(new { ok, msg, id = created!.Id, invoice = ToDto(created) }) : BadRequest(new { ok, error = msg });
    }

    // Port 1:1 CreateCKTM.cshtml — Invoice_Invoice (FlagCKTM = "1", mặc định INVOICEROOT)
    [HttpPost("invoices/cktm")]
    public async Task<IActionResult> CreateInvoiceCktm([FromBody] InvoiceSsReq r)
    {
        var inv = MapInvoice(r);
        var details = MapDetails(r.Details);
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "admin";
        var (ok, msg, created) = await svc.CreateInvoiceCktmAsync(inv, details, actor);
        return ok ? Ok(new { ok, msg, id = created!.Id, invoice = ToDto(created) }) : BadRequest(new { ok, error = msg });
    }

    // Port 1:1 UpdateCKTM.cshtml — Invoice_Invoice (chỉ cho cập nhật khi Status == Draft/PENDING)
    [HttpPut("invoices/cktm/{id:int}")]
    public async Task<IActionResult> UpdateInvoiceCktm(int id, [FromBody] InvoiceSsReq r)
    {
        var existing = await svc.GetInvoiceAsync(id);
        if (existing == null) return NotFound(new { ok = false, error = "Không tìm thấy hóa đơn cần cập nhật." });
        var inv = MapInvoice(r);
        var details = MapDetails(r.Details);
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "admin";
        var (ok, msg, updated) = await svc.UpdateInvoiceCktmAsync(id, inv, details, actor);
        return ok ? Ok(new { ok, msg, id = updated!.Id, invoice = ToDto(updated) }) : BadRequest(new { ok, error = msg });
    }

    // Port 1:1 UpdateCKTM.cshtml (KyDienTu / ESign — guard 60 ngày & trạng thái PENDING)
    [HttpPost("invoices/{id:int}/sign")]
    public async Task<IActionResult> SignInvoice(int id, [FromBody] SignInvoiceReq? r = null)
    {
        var existing = await svc.GetInvoiceAsync(id);
        if (existing == null) return NotFound(new { ok = false, error = "Không tìm thấy hóa đơn." });
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "admin";
        var (ok, msg, signed) = await svc.SignInvoiceAsync(id, r?.SignedDate, r?.SerialNumberCa, actor);
        return ok ? Ok(new { ok, msg, id = signed!.Id, invoice = ToDto(signed) }) : BadRequest(new { ok, error = msg });
    }

    // Port 1:1 CopyAndCreateCKTM.cshtml — Nhân bản hóa đơn sang HĐ CKTM gốc mới (SourceInvoiceCode = INVOICEROOT, FlagCKTM = 1)
    [HttpPost("invoices/{sourceId:int}/copy-cktm")]
    public async Task<IActionResult> CopyAndCreateCktm(int sourceId, [FromBody] InvoiceSsReq? r = null)
    {
        var src = await svc.GetInvoiceAsync(sourceId);
        if (src == null) return NotFound(new { ok = false, error = "Không tìm thấy hóa đơn nguồn để nhân bản." });
        var overrides = r == null ? null : MapInvoice(r);
        var details = MapDetails(r?.Details);
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "admin";
        var (ok, msg, created) = await svc.CopyAndCreateInvoiceAsync(sourceId, overrides, details, isCktm: true, actor);
        return ok ? Ok(new { ok, msg, id = created!.Id, invoice = ToDto(created) }) : BadRequest(new { ok, error = msg });
    }

    // Port 1:1 CopyAndCreate.cshtml — Nhân bản hóa đơn sang HĐ gốc mới thường (SourceInvoiceCode = INVOICEROOT, FlagCKTM = 0)
    [HttpPost("invoices/{sourceId:int}/copy")]
    public async Task<IActionResult> CopyAndCreate(int sourceId, [FromBody] InvoiceSsReq? r = null)
    {
        var src = await svc.GetInvoiceAsync(sourceId);
        if (src == null) return NotFound(new { ok = false, error = "Không tìm thấy hóa đơn nguồn để nhân bản." });
        var overrides = r == null ? null : MapInvoice(r);
        var details = MapDetails(r?.Details);
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "admin";
        var (ok, msg, created) = await svc.CopyAndCreateInvoiceAsync(sourceId, overrides, details, isCktm: false, actor);
        return ok ? Ok(new { ok, msg, id = created!.Id, invoice = ToDto(created) }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("invoices/{id:int}/transmit")]
    public async Task<IActionResult> Transmit(int id)
    {
        var (ok, msg) = await svc.TransmitAsync(id);
        return ok ? Ok(new { ok, msg }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("invoices/{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id)
    {
        var (ok, msg) = await svc.CancelAsync(id);
        return ok ? Ok(new { ok, msg }) : BadRequest(new { ok, error = msg });
    }

    // Tra cứu công khai theo mã CQT.
    [Microsoft.AspNetCore.Authorization.AllowAnonymous]
    [HttpGet("lookup/{code}")]
    public async Task<IActionResult> Lookup(string code)
    {
        var i = await svc.LookupByCodeAsync(code);
        if (i == null) return NotFound(new { error = "Không tìm thấy hóa đơn với mã CQT này." });
        var render = await svc.GetInvoiceRenderAsync(i.Id, null, 100, 1);
        return Ok(new
        {
            i.Id, i.FormNo, i.Symbol, i.No, i.InvoiceCode,
            seller = i.Nnt?.Name, sellerMst = i.Nnt?.Mst, sellerAddress = i.Nnt?.Address,
            i.BuyerName, i.BuyerMst, i.BuyerAddress, i.PaymentMethodCode,
            i.Amount, vat = i.VatAmount, total = i.Total,
            i.TctCode, i.TctRefNo, i.SerialNumberCa, i.SignedDate,
            status = Ui.Inv(i.Status).text, i.IssuedDate,
            amountInWords = render?.AmountInWords,
            qrDataUri = render?.QrDataUri,
            details = i.Details.OrderBy(d => d.Idx).Select(ToInvoiceDtlDto)
        });
    }

    // ===== Wave 6 Endpoints (12 màn) =====
    // 1. SearchCustomer: tìm khách hàng theo exact code/MST/phone + LIKE tên, gán vào Invoice
    [HttpGet("invoice/search-customers")]
    public async Task<IActionResult> SearchCustomersForInvoice([FromQuery] CustomerNntFilter filter)
    {
        var all = await svc.CustomerNntsAsync(filter);
        int ps = filter.PageSize > 0 ? filter.PageSize : 20;
        int pg = Math.Max(0, filter.Page);
        return Ok(new { total = all.Count, page = pg, pageSize = ps, items = all.Skip(pg * ps).Take(ps).Select(ToCustomerNntDto) });
    }

    [HttpPost("invoices/{invoiceId:int}/select-customer/{customerId:int}")]
    public async Task<IActionResult> SelectCustomerForInvoice(int invoiceId, int customerId)
    {
        var (ok, msg, inv) = await svc.AssignCustomerToInvoiceAsync(invoiceId, customerId, User?.Identity?.Name ?? "admin");
        if (!ok && (msg.Contains(ErridNTVAN.Invoice_Invoice_CheckDB_InvoiceNotFound) || msg.Contains(ErridNTVAN.Mst_CustomerNNT_CheckDB_CustomerNNTNotFound)))
            return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg, invoice = ToDto(inv!) }) : BadRequest(new { ok, error = msg });
    }

    // 2 & 3. LoadTableHangHoa + LoadTableHangHoa_CKTM
    [HttpGet("invoices/{invoiceId:int}/details")]
    public async Task<IActionResult> GetInvoiceDetails(int invoiceId)
    {
        var inv = await svc.GetInvoiceAsync(invoiceId);
        if (inv == null) return NotFound(new { ok = false, error = "Không tìm thấy hóa đơn." });
        return Ok(new { invoiceId = inv.Id, inv.InvoiceCode, inv.FlagCktm, inv.Amount, vat = inv.VatAmount, total = inv.Total, details = inv.Details.OrderBy(d => d.Idx).Select(ToInvoiceDtlDto) });
    }

    [HttpPost("invoices/{invoiceId:int}/details")]
    [HttpPost("invoices/{invoiceId:int}/cktm-details")]
    public async Task<IActionResult> SaveInvoiceDetails(int invoiceId, [FromBody] SaveHangHoaReq req)
    {
        var input = new SaveHangHoaInput
        {
            FlagCktm = req.FlagCktm,
            FlagGiamTru20 = req.FlagGiamTru20,
            DeclareNo = req.DeclareNo,
            DeclareDate = req.DeclareDate,
            Details = MapDetails(req.Details) ?? new List<InvoiceDtl>()
        };
        var (ok, msg, inv) = await svc.SaveInvoiceDetailsTableAsync(invoiceId, input, User?.Identity?.Name ?? "admin");
        if (!ok && msg.Contains(ErridNTVAN.Invoice_Invoice_CheckDB_InvoiceNotFound)) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg, invoice = ToDto(inv!) }) : BadRequest(new { ok, error = msg });
    }

    [HttpPut("invoice-details/{dtlId:int}")]
    public async Task<IActionResult> PatchInvoiceDetail(int dtlId, [FromBody] InvoiceDtlPatchInput patch)
    {
        var (ok, msg, dtl) = await svc.UpdateInvoiceDetailPartialAsync(dtlId, patch, User?.Identity?.Name ?? "admin");
        if (!ok && (msg.Contains(ErridNTVAN.Invoice_Invoice_SaveX_Input_InvoiceDtlTblNotFound) || msg.Contains(ErridNTVAN.Invoice_Invoice_CheckDB_InvoiceNotFound)))
            return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg, detail = ToInvoiceDtlDto(dtl!) }) : BadRequest(new { ok, error = msg });
    }

    [HttpDelete("invoice-details/{dtlId:int}")]
    public async Task<IActionResult> DeleteInvoiceDetail(int dtlId)
    {
        var (ok, msg) = await svc.DeleteInvoiceDetailAsync(dtlId);
        if (!ok && msg.Contains(ErridNTVAN.Invoice_Invoice_SaveX_Input_InvoiceDtlTblNotFound)) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg }) : BadRequest(new { ok, error = msg });
    }

    // 4. LoadInvoice_TempInvoice
    [HttpGet("temp-invoices/by-type")]
    public async Task<IActionResult> GetTempInvoicesByType([FromQuery] string? invoiceType = null, [FromQuery] string? status = null, [FromQuery] string? mst = null)
    {
        var items = await svc.TempInvoicesByTypeAsync(invoiceType, status, mst);
        return Ok(items.Select(t => new
        {
            t.Id, t.TInvoiceCode, t.TInvoiceName, t.InvoiceType, t.FormNo, t.Symbol, t.Status, t.Mst,
            t.StartInvoiceNo, t.EndInvoiceNo, t.QtyUsed,
            slConLai = Math.Max(0, (t.EndInvoiceNo - t.StartInvoiceNo + 1) - t.QtyUsed)
        }));
    }

    // 5. LoadTableInvoice_ImportExcel
    [HttpGet("import-excel")]
    public async Task<IActionResult> ListImportExcel([FromQuery] string? batchCode = null, [FromQuery] string? invoiceStatus = null, [FromQuery] string? invoiceCode = null)
        => Ok((await svc.InvoiceImportRowsAsync(batchCode, invoiceStatus, invoiceCode)).Select(ToImportRowDto));

    [HttpPost("import-excel")]
    public async Task<IActionResult> ImportExcel([FromBody] ImportExcelBatchReq req)
    {
        var rows = (req.Rows ?? new List<ImportExcelRowReq>()).Select(r => new InvoiceImportRow
        {
            NntId = r.NntId, BatchCode = req.BatchCode ?? "", FileName = req.FileName,
            Idx = r.Idx ?? 0, InvoiceCode = r.InvoiceCode ?? "", InvoiceNo = r.InvoiceNo,
            FormNo = r.FormNo ?? "1", Sign = r.Sign ?? "1C26TAA", InvoiceDateUtc = r.InvoiceDateUtc,
            CustomerNntCode = r.CustomerNntCode, CustomerNntName = r.CustomerNntName ?? "",
            CustomerNntAddress = r.CustomerNntAddress, CustomerNntBuyerName = r.CustomerNntBuyerName,
            CustomerMst = r.CustomerMst, CustomerNntPhone = r.CustomerNntPhone,
            CustomerNntAccNo = r.CustomerNntAccNo, CustomerNntBankName = r.CustomerNntBankName,
            CustomerNntEmail = r.CustomerNntEmail, EmailSend = r.EmailSend,
            PaymentMethodCode = r.PaymentMethodCode ?? "TMCK", CurrencyCode = r.CurrencyCode ?? "VND",
            CurrencyRate = r.CurrencyRate ?? 1m, GovIdType = r.GovIdType, GovId = r.GovId,
            InvoiceCf1 = r.InvoiceCf1, InvoiceCf2 = r.InvoiceCf2, InvoiceCf3 = r.InvoiceCf3,
            InvoiceCf4 = r.InvoiceCf4, InvoiceCf5 = r.InvoiceCf5,
            InvoiceCf6 = r.InvoiceCf6, InvoiceCf7 = r.InvoiceCf7, InvoiceCf8 = r.InvoiceCf8,
            InvoiceCf9 = r.InvoiceCf9, InvoiceCf10 = r.InvoiceCf10,
            InvoiceDtlType = r.InvoiceDtlType ?? InvoiceDtlTypes.Goods,
            SpecCode = r.SpecCode, SpecName = r.SpecName ?? "",
            VatRateCode = r.VatRateCode ?? "VAT10", VatRate = r.VatRate ?? 10m,
            UnitCode = r.UnitCode, UnitName = r.UnitName,
            UnitPrice = r.UnitPrice, Qty = r.Qty ?? 1m,
            ValInvoice = r.ValInvoice ?? 0m, ValTax = r.ValTax ?? 0m,
            InventoryCode = r.InventoryCode,
            DiscountRate = r.DiscountRate ?? 0m, ValDiscount = r.ValDiscount ?? 0m,
            RemarkDtl = r.RemarkDtl,
            InvoiceDcf1 = r.InvoiceDcf1, InvoiceDcf2 = r.InvoiceDcf2, InvoiceDcf3 = r.InvoiceDcf3,
            InvoiceDcf4 = r.InvoiceDcf4, InvoiceDcf5 = r.InvoiceDcf5,
            Remark = r.Remark
        }).ToList();
        var (ok, msg, saved) = await svc.ImportExcelRowsAsync(rows, req.BatchCode, req.FileName, User?.Identity?.Name ?? "excel");
        return ok ? Ok(new { ok, msg, count = saved.Count, rows = saved.Select(ToImportRowDto) }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("import-excel/save")]
    public async Task<IActionResult> SaveImportExcel([FromBody] SaveImportExcelReq? req = null)
    {
        var (okCount, failCount, messages, rows) = await svc.SaveImportedInvoicesAsync(req?.RowIds, req?.AllocateNoAndIssue ?? false, User?.Identity?.Name ?? "excel");
        return Ok(new { ok = okCount > 0, okCount, failCount, messages, rows = rows.Select(ToImportRowDto) });
    }

    // 6. InvoiceTemGroup_Selected
    [HttpGet("invoice-temp-groups")]
    public async Task<IActionResult> ListInvoiceTempGroups([FromQuery] string? vatType = null, [FromQuery] string? ttType = null, [FromQuery] string? flagActive = null, [FromQuery] string? q = null)
        => Ok((await svc.InvoiceTempGroupsAsync(vatType, ttType, flagActive, q)).Select(ToTempGroupDto));

    [HttpGet("invoice-temp-groups/{id:int}")]
    public async Task<IActionResult> GetInvoiceTempGroup(int id)
    {
        var g = await svc.GetInvoiceTempGroupAsync(id);
        return g == null ? NotFound(new { ok = false, error = "Không tìm thấy nhóm mẫu hóa đơn." }) : Ok(ToTempGroupDto(g));
    }

    [HttpPost("invoice-temp-groups")]
    public async Task<IActionResult> CreateInvoiceTempGroup([FromBody] InvoiceTempGroup input)
    {
        var (ok, msg, created) = await svc.CreateInvoiceTempGroupAsync(input);
        return ok ? Ok(new { ok, msg, id = created!.Id, group = ToTempGroupDto(created) }) : BadRequest(new { ok, error = msg });
    }

    [HttpPut("invoice-temp-groups/{id:int}")]
    public async Task<IActionResult> UpdateInvoiceTempGroup(int id, [FromBody] InvoiceTempGroupUpdateInput input)
    {
        var (ok, msg, updated) = await svc.UpdateInvoiceTempGroupAsync(id, input);
        if (!ok && msg.Contains(ErridNTVAN.Invoice_TempGroup_CheckDB_InvoiceTGroupCodeNotFound)) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg, group = ToTempGroupDto(updated!) }) : BadRequest(new { ok, error = msg });
    }

    // 7. LoadInvoiceTypeByTTType
    [HttpGet("invoice-nnt-types")]
    public async Task<IActionResult> ListMstInvoiceNntTypes([FromQuery] string? ttType = null)
        => Ok((await svc.MstInvoiceNntTypesAsync(ttType)).Select(t => new { t.Id, t.InvoiceNntTypeCode, t.Desc, t.TtType, t.FlagActive }));

    [HttpPost("temp-invoices/from-tttype")]
    public async Task<IActionResult> CreateTempInvoiceFromTtType([FromBody] TempInvoiceFromTtTypeInput input)
    {
        var (ok, msg, created) = await svc.CreateTempInvoiceFromTtTypeAsync(input, User?.Identity?.Name ?? "admin");
        return ok ? Ok(new { ok, msg, id = created!.Id, tempInvoice = ToTempInvoiceDto(created) }) : BadRequest(new { ok, error = msg });
    }

    // 8. Register/FormInfoFull
    [HttpPost("register/form-info-full")]
    public async Task<IActionResult> CreateFormInfoFull([FromBody] FormInfoFullInput input)
    {
        var (ok, msg, nnt) = await svc.SaveFormInfoFullAsync(null, input, User?.Identity?.Name ?? "register");
        return ok ? Ok(new { ok, msg, id = nnt!.Id, nnt = ToNntDto(nnt) }) : BadRequest(new { ok, error = msg });
    }

    [HttpPut("register/form-info-full/{id:int}")]
    public async Task<IActionResult> UpdateFormInfoFull(int id, [FromBody] FormInfoFullInput input)
    {
        var existing = await svc.GetNntAsync(id);
        if (existing == null) return NotFound(new { ok = false, error = "Không tìm thấy doanh nghiệp." });
        var (ok, msg, nnt) = await svc.SaveFormInfoFullAsync(id, input, User?.Identity?.Name ?? "register");
        return ok ? Ok(new { ok, msg, nnt = ToNntDto(nnt!) }) : BadRequest(new { ok, error = msg });
    }

    // 9, 10, 11. Render X20 1VAT / 1VAT / MultiPage
    [HttpGet("invoices/{id:int}/render")]
    public async Task<IActionResult> RenderInvoice(int id, [FromQuery] int pageSize = 10, [FromQuery] int page = 1)
    {
        var m = await svc.GetInvoiceRenderAsync(id, null, pageSize, page);
        if (m == null) return NotFound(new { ok = false, error = "Không tìm thấy hóa đơn." });
        return Ok(new
        {
            invoice = ToDto(m.Invoice),
            seller = m.Seller == null ? null : ToNntDto(m.Seller),
            m.Page, m.PageSize, m.TotalPages, m.AmountInWords, m.QrPayload,
            pageDetails = m.PageDetails.Select(ToInvoiceDtlDto)
        });
    }

    // 12. DMS_Invoice/Scripts
    [HttpPost("dms-invoices/check-cert")]
    public async Task<IActionResult> DmsCheckCert([FromBody] DmsCheckCertReq req)
    {
        var (ok, msg, cert) = await svc.DmsCheckCertificateInfoAsync(req.Mst ?? "", req.OrgId);
        return ok ? Ok(new { ok, msg, cert }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("dms-invoices/{id:int}/create-invoice")]
    public async Task<IActionResult> DmsCreateInvoiceForSign(int id, [FromBody] IssueDmsReq? req = null)
    {
        var (ok, msg, res) = await svc.DmsCreateInvoiceForSignAsync(id, req?.SerialNumberCa, User?.Identity?.Name ?? "dms-sign");
        if (!ok && msg.Contains(ErridNTVAN.OS_Invoice_InvoiceTemp_CheckDB_InvoiceNotFound)) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg, signData = res }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("dms-invoices/save-signed")]
    public async Task<IActionResult> DmsSaveSigned([FromBody] DmsSaveSignedDocInput input)
    {
        var (ok, msg, log) = await svc.DmsSaveSignedDocumentAndSendMailAsync(input, User?.Identity?.Name ?? "dms-sign");
        if (!ok && msg.Contains(ErridNTVAN.OS_Invoice_InvoiceTemp_CheckDB_InvoiceNotFound)) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg, log = ToDmsSignLogDto(log!) }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("dms-invoices/multi-sign-status")]
    public async Task<IActionResult> DmsMultiSignStatus([FromBody] DmsMultiSignReq req)
    {
        var (ok, msg, logs) = await svc.DmsUpdateMultiSignStatusAsync(req.Items ?? new List<DmsMultiSignItemInput>(), req.MultiSignCode, User?.Identity?.Name ?? "dms-sign");
        return ok ? Ok(new { ok, msg, logs = logs.Select(ToDmsSignLogDto) }) : BadRequest(new { ok, error = msg });
    }

    [HttpGet("dms-invoices/sign-logs")]
    public async Task<IActionResult> ListDmsSignLogs([FromQuery] string? osDmsRefNo = null, [FromQuery] string? invoiceCode = null)
        => Ok((await svc.DmsSignLogsAsync(osDmsRefNo, invoiceCode)).Select(ToDmsSignLogDto));

    // ===== Wave 7 Endpoints (12 màn) =====
    // 12. LoadProvince
    [HttpGet("provinces")]
    public async Task<IActionResult> ListProvinces([FromQuery] string? q = null, [FromQuery] bool activeOnly = true)
        => Ok((await svc.ProvincesAsync(q, activeOnly)).Select(ToProvinceDto));

    [HttpPost("provinces")]
    public async Task<IActionResult> CreateProvince([FromBody] MstProvince input)
    {
        var (ok, msg, item) = await svc.CreateProvinceAsync(input, User?.Identity?.Name ?? "admin");
        return ok ? Ok(new { ok, msg, id = item!.Id, province = ToProvinceDto(item) }) : BadRequest(new { ok, error = msg });
    }

    [HttpPut("provinces/{id:int}")]
    public async Task<IActionResult> UpdateProvince(int id, [FromBody] MstProvinceUpdateInput input)
    {
        var (ok, msg, item) = await svc.UpdateProvinceAsync(id, input, User?.Identity?.Name ?? "admin");
        if (!ok && msg.Contains(ErridNTVAN.Mst_Province_CheckDB_ProvinceNotFound)) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg, province = ToProvinceDto(item!) }) : BadRequest(new { ok, error = msg });
    }

    // 6. LoadDistrict (Trả [] khi provinceCode rỗng)
    [HttpGet("districts")]
    public async Task<IActionResult> ListDistricts([FromQuery] string? provinceCode = null, [FromQuery] string? q = null, [FromQuery] bool activeOnly = true)
        => Ok((await svc.DistrictsAsync(provinceCode, q, activeOnly)).Select(ToDistrictDto));

    [HttpPost("districts")]
    public async Task<IActionResult> CreateDistrict([FromBody] MstDistrict input)
    {
        var (ok, msg, item) = await svc.CreateDistrictAsync(input, User?.Identity?.Name ?? "admin");
        return ok ? Ok(new { ok, msg, id = item!.Id, district = ToDistrictDto(item) }) : BadRequest(new { ok, error = msg });
    }

    [HttpPut("districts/{id:int}")]
    public async Task<IActionResult> UpdateDistrict(int id, [FromBody] MstDistrictUpdateInput input)
    {
        var (ok, msg, item) = await svc.UpdateDistrictAsync(id, input, User?.Identity?.Name ?? "admin");
        if (!ok && msg.Contains(ErridNTVAN.Mst_District_CheckDB_DistrictNotFound)) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg, district = ToDistrictDto(item!) }) : BadRequest(new { ok, error = msg });
    }

    // 8. LoadInvoiceType
    [HttpGet("invoice-types")]
    public async Task<IActionResult> ListInvoiceTypes([FromQuery] string? ttType = null, [FromQuery] bool all = false, [FromQuery] string? q = null)
    {
        var list = all ? await svc.AllInvoiceTypesAsync(ttType, q) : await svc.InvoiceTypesAsync(ttType);
        return Ok(list.Select(ToInvoiceTypeDto));
    }

    [HttpPost("invoice-types")]
    public async Task<IActionResult> CreateInvoiceType([FromBody] MstInvoiceType input)
    {
        var (ok, msg, item) = await svc.CreateInvoiceTypeAsync(input, User?.Identity?.Name ?? "admin");
        return ok ? Ok(new { ok, msg, id = item!.Id, invoiceType = ToInvoiceTypeDto(item) }) : BadRequest(new { ok, error = msg });
    }

    [HttpPut("invoice-types/{id:int}")]
    public async Task<IActionResult> UpdateInvoiceType(int id, [FromBody] MstInvoiceTypeUpdateInput input)
    {
        var (ok, msg, item) = await svc.UpdateInvoiceTypeAsync(id, input, User?.Identity?.Name ?? "admin");
        if (!ok && msg.Contains(ErridNTVAN.Mst_InvoiceType_CheckDB_InvoiceTypeNotFound)) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg, invoiceType = ToInvoiceTypeDto(item!) }) : BadRequest(new { ok, error = msg });
    }

    // 9. LoadMauHD
    [HttpGet("invoices/load-mau-hd")]
    public async Task<IActionResult> LoadMauHd([FromQuery] string? invoiceType = null, [FromQuery] string? tInvoiceCode = null, [FromQuery] string? mst = null)
        => Ok(await svc.LoadMauHdAsync(invoiceType, tInvoiceCode, mst));

    // 7. LoadInvoice
    [HttpGet("temp-invoices/load-invoices")]
    public async Task<IActionResult> LoadInvoicesByTemp([FromQuery] string? tInvoiceCode = null, [FromQuery] string? networkId = null)
        => Ok((await svc.LoadInvoicesByTempCodeAsync(tInvoiceCode, networkId)).Select(ToDto));

    // 10. LoadProductID
    [HttpGet("product-ids")]
    public async Task<IActionResult> ListProductIds([FromQuery] string? specCode = null, [FromQuery] string? q = null, [FromQuery] bool activeOnly = true)
        => Ok((await svc.ProductIdsAsync(specCode, q, activeOnly)).Select(ToProductIdDto));

    [HttpPost("product-ids")]
    public async Task<IActionResult> CreateProductId([FromBody] PrdProductId input)
    {
        var (ok, msg, item) = await svc.CreateProductIdAsync(input, User?.Identity?.Name ?? "admin");
        return ok ? Ok(new { ok, msg, id = item!.Id, productId = ToProductIdDto(item) }) : BadRequest(new { ok, error = msg });
    }

    [HttpPut("product-ids/{id:int}")]
    public async Task<IActionResult> UpdateProductId(int id, [FromBody] PrdProductIdUpdateInput input)
    {
        var (ok, msg, item) = await svc.UpdateProductIdAsync(id, input, User?.Identity?.Name ?? "admin");
        if (!ok && msg.Contains(ErridNTVAN.Prd_ProductID_CheckDB_ProductIDNotFound)) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg, productId = ToProductIdDto(item!) }) : BadRequest(new { ok, error = msg });
    }

    // 1. Invoice_Invoice/1VAT
    [HttpPost("invoices/1vat")]
    public async Task<IActionResult> Create1VatInvoice([FromBody] Create1VatInvoiceReq req)
    {
        var input = new Create1VatInvoiceInput
        {
            NntId = req.NntId, Mst = req.Mst, TInvoiceCode = req.TInvoiceCode, FormNo = req.FormNo, Symbol = req.Symbol,
            BuyerName = req.BuyerName, BuyerMst = req.BuyerMst, BuyerAddress = req.BuyerAddress,
            CustomerNntCode = req.CustomerNntCode, CustomerNntBuyerName = req.CustomerNntBuyerName,
            CustomerNntEmail = req.CustomerNntEmail, CustomerNntPhone = req.CustomerNntPhone,
            CustomerNntAccNo = req.CustomerNntAccNo, CustomerNntBankName = req.CustomerNntBankName,
            PaymentMethodCode = req.PaymentMethodCode, CurrencyCode = req.CurrencyCode,
            CurrencyRate = req.CurrencyRate ?? 1m,
            VatRateCode = req.VatRateCode ?? "VAT10",
            FlagGiamTru20 = req.FlagGiamTru20, FlagCktm = req.FlagCktm,
            DeclareNo = req.DeclareNo, DeclareDate = req.DeclareDate, Remark = req.Remark,
            IssueImmediately = req.IssueImmediately,
            Details = MapDetails(req.Details) ?? new List<InvoiceDtl>()
        };
        var (ok, msg, inv) = await svc.Create1VatInvoiceAsync(input, User?.Identity?.Name ?? "1vat");
        return ok ? Ok(new { ok, msg, id = inv!.Id, invoice = ToDto(inv) }) : BadRequest(new { ok, error = msg });
    }

    // 2. Register/CreateOld
    [HttpGet("register/create-old")]
    public async Task<IActionResult> ListCreateOld([FromQuery] string? q = null)
        => Ok((await svc.NetworksAsync(q)).Where(r => r.RegistrationType == "CREATE_OLD").Select(ToNetworkDto));

    [HttpPost("register/create-old")]
    public async Task<IActionResult> CreateOldRegistration([FromBody] CreateStandardRegReq r)
    {
        var nnt = MapNnt(r);
        var reg = new NetworkRegistration
        {
            ShortName = r.ShortName, DlCode = r.DlCode, PackageIds = r.PackageIds,
            QtyLicense = r.QtyLicense > 0 ? r.QtyLicense : 1,
            DiscountCode = r.DiscountCode, DiscountAmount = r.DiscountAmount,
            TotalAmount = r.TotalAmount, TotalAmountActual = r.TotalAmountActual,
            PaymentCode = r.PaymentCode ?? "", OrderStatus = r.OrderStatus ?? "PENDING",
            UserCode = r.UserCode, UserFullName = r.UserFullName, VerCode = r.VerCode,
            IsUseCode = r.IsUseCode, IsAgreedTerms = r.IsAgreedTerms ?? false,
            PaymentMethod = r.PaymentMethod,
            ContractStartDate = r.ContractStartDate, ContractEndDate = r.ContractEndDate,
            AgencyTaxCode = r.AgencyTaxCode, PartnerCode = r.PartnerCode,
            Remark = r.Remark
        };
        var (ok, msg, created) = await svc.CreateOldRegistrationAsync(nnt, reg, r.Password, r.ConfirmPassword, User?.Identity?.Name ?? "register");
        return ok ? Ok(new { ok, msg, id = created!.Id, registration = ToNetworkDto(created) }) : BadRequest(new { ok, error = msg });
    }

    // 4. Register/FormInfoSimple
    [HttpPost("register/form-info-simple")]
    public async Task<IActionResult> CreateFormInfoSimple([FromBody] FormInfoSimpleInput input)
    {
        var (ok, msg, nnt) = await svc.SaveFormInfoSimpleAsync(null, input, User?.Identity?.Name ?? "register");
        return ok ? Ok(new { ok, msg, id = nnt!.Id, nnt = ToNntDto(nnt) }) : BadRequest(new { ok, error = msg });
    }

    [HttpPut("register/form-info-simple/{id:int}")]
    public async Task<IActionResult> UpdateFormInfoSimple(int id, [FromBody] FormInfoSimpleInput input)
    {
        var existing = await svc.GetNntAsync(id);
        if (existing == null) return NotFound(new { ok = false, error = $"{ErridNTVAN.Mst_NNT_CheckDB_NNTNotFound}: Không tìm thấy doanh nghiệp." });
        var (ok, msg, nnt) = await svc.SaveFormInfoSimpleAsync(id, input, User?.Identity?.Name ?? "register");
        return ok ? Ok(new { ok, msg, nnt = ToNntDto(nnt!) }) : BadRequest(new { ok, error = msg });
    }

    // 5. Register/GenerateQRCode
    [HttpGet("register/qrcode")]
    public IActionResult GenerateQrCode([FromQuery] string? qrcode = null)
    {
        var img = string.IsNullOrWhiteSpace(qrcode) ? "" : svc.GenerateQrSvgDataUri(qrcode);
        return Ok(new { ok = !string.IsNullOrEmpty(img), qrcode = qrcode ?? "", qrCodeImage = img });
    }

    // 3. Dashboard/DashboardLicense
    [HttpGet("dashboard/license")]
    public async Task<IActionResult> DashboardLicense([FromQuery] string? mst = null, [FromQuery] string? networkId = null, [FromQuery] string? parentId = null)
        => Ok(await svc.GetDashboardLicenseAsync(mst, networkId, parentId));

    [HttpPost("dashboard/license/increase")]
    public async Task<IActionResult> IncreaseLicenseQty([FromBody] IncreaseLicenseReq req)
    {
        var (ok, msg, lic) = await svc.IncreaseLicenseQtyAsync(req.Mst ?? "", req.AddQty, User?.Identity?.Name ?? "admin");
        return ok ? Ok(new { ok, msg, license = lic }) : BadRequest(new { ok, error = msg });
    }

    // 11. License/LoadProductOfPromotion
    [HttpGet("promotions")]
    public async Task<IActionResult> ListPromotions([FromQuery] string? prmCode = null, [FromQuery] string? prmMainType = null, [FromQuery] string? prmPrdType = null, [FromQuery] bool activeOnly = true)
        => Ok((await svc.PromotionsAsync(prmCode, prmMainType, prmPrdType, activeOnly)).Select(ToPromotionDto));

    [HttpPost("promotions")]
    public async Task<IActionResult> CreatePromotion([FromBody] PrmPromotion input)
    {
        var (ok, msg, prm) = await svc.CreatePromotionAsync(input);
        return ok ? Ok(new { ok, msg, id = prm!.Id, promotion = ToPromotionDto(prm) }) : BadRequest(new { ok, error = msg });
    }

    [HttpPut("promotions/{id:int}")]
    public async Task<IActionResult> UpdatePromotion(int id, [FromBody] PrmPromotionUpdateInput input)
    {
        var (ok, msg, prm) = await svc.UpdatePromotionAsync(id, input);
        if (!ok && msg.Contains("Không tìm thấy")) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg, promotion = ToPromotionDto(prm!) }) : BadRequest(new { ok, error = msg });
    }

    [HttpPost("promotions/apply")]
    public async Task<IActionResult> ApplyPromotion([FromBody] PromotionApplyInput input)
    {
        var (ok, msg, res) = await svc.ApplyPromotionAsync(input);
        return ok ? Ok(new { ok, msg, result = res }) : BadRequest(new { ok, error = msg });
    }

    private static Nnt MapNnt(NntReq r) => new()
    {
        Mst = r.Mst ?? "",
        Name = r.Name ?? "",
        ShortName = r.ShortName,
        Address = r.Address,
        Email = r.Email,
        MstParent = r.MstParent,
        BusinessRegNo = r.BusinessRegNo,
        PresentBy = r.PresentBy,
        NntPosition = r.NntPosition,
        PresentIdNo = r.PresentIdNo,
        PresentIdType = r.PresentIdType,
        DateOfBirth = r.DateOfBirth,
        Gender = r.Gender,
        ProvinceCode = r.ProvinceCode,
        DistrictCode = r.DistrictCode,
        GovTaxId = r.GovTaxId,
        NntMobile = r.NntMobile,
        NntPhone = r.NntPhone,
        NntFax = r.NntFax,
        RegisterStatus = r.RegisterStatus,
        TctStatus = r.TctStatus,
        Remark = r.Remark,
        AccNo = r.AccNo,
        AccHolder = r.AccHolder,
        BankName = r.BankName,
        CaNumber = r.CaNumber,
        CaOrg = r.CaOrg,
        CaEffDTimeUtcStart = r.CaEffDTimeUtcStart,
        CaEffDTimeUtcEnd = r.CaEffDTimeUtcEnd,
        ContactName = r.ContactName,
        ContactPhone = r.ContactPhone,
        Website = r.Website,
        BizType = r.BizType,
        BizFieldCode = r.BizFieldCode,
        BizSizeCode = r.BizSizeCode,
        DlCode = r.DlCode,
        PackageCode = r.PackageCode,
        NntType = r.NntType,
        QtyLicense = r.QtyLicense > 0 ? r.QtyLicense : 1,
        FlagActive = string.IsNullOrWhiteSpace(r.FlagActive) ? "1" : r.FlagActive
    };

    private static Invoice MapInvoice(InvoiceReq r) => new()
    {
        NntId = r.NntId,
        Symbol = r.Symbol ?? "",
        No = r.No ?? "",
        BuyerName = r.BuyerName ?? "",
        BuyerMst = r.BuyerMst,
        BuyerAddress = r.BuyerAddress,
        Amount = r.Amount,
        VatRate = Math.Max(0, r.VatRate ?? (r is InvoiceSsReq ? 0 : 10)),
        IssuedDate = r.IssuedDate == default ? DateTime.Today : r.IssuedDate,
        InvoiceCode = r.InvoiceCode,
        InvoiceType = r.InvoiceType,
        InvoiceType2 = r.InvoiceType2,
        TInvoiceCode = r.TInvoiceCode,
        InvoiceTGroupCode = r.InvoiceTGroupCode,
        FormNo = r.FormNo,
        SourceInvoiceCode = string.IsNullOrWhiteSpace(r.SourceInvoiceCode) ? SourceInvoiceCodes.Root : r.SourceInvoiceCode,
        InvoiceAdjType = string.IsNullOrWhiteSpace(r.InvoiceAdjType) ? InvoiceAdjTypes.Normal : r.InvoiceAdjType,
        RefNo = r.RefNo,
        InvoiceNoRoot = r.InvoiceNoRoot,
        DeleteReason = r.DeleteReason,
        FlagCktm = string.IsNullOrWhiteSpace(r.FlagCktm) ? "0" : r.FlagCktm,
        FlagConfirm = string.IsNullOrWhiteSpace(r.FlagConfirm) ? "0" : r.FlagConfirm,
        FlagGiamTru20 = r.FlagGiamTru20,
        DeclareNo = r.DeclareNo,
        DeclareDate = r.DeclareDate,
        CustomerNntCode = r.CustomerNntCode,
        CustomerNntBuyerName = r.CustomerNntBuyerName,
        CustomerNntPhone = r.CustomerNntPhone,
        CustomerNntEmail = r.CustomerNntEmail,
        EmailSend = r.EmailSend,
        CustomerNntAccNo = r.CustomerNntAccNo,
        CustomerNntBankName = r.CustomerNntBankName,
        GovIdType = r.GovIdType,
        GovId = r.GovId,
        PaymentMethodCode = string.IsNullOrWhiteSpace(r.PaymentMethodCode) ? "TMCK" : r.PaymentMethodCode,
        CurrencyCode = string.IsNullOrWhiteSpace(r.CurrencyCode) ? "VND" : r.CurrencyCode,
        CurrencyRate = r.CurrencyRate <= 0 ? 1m : r.CurrencyRate,
        TotalValFees = r.TotalValFees,
        TotalValDiscount = r.TotalValDiscount,
        ValGoodsNotDeclareTax = r.ValGoodsNotDeclareTax,
        AmountInWords = r.AmountInWords,
        InvoiceCf1 = r.InvoiceCf1,
        InvoiceCf2 = r.InvoiceCf2,
        InvoiceCf3 = r.InvoiceCf3,
        InvoiceCf4 = r.InvoiceCf4,
        InvoiceCf5 = r.InvoiceCf5,
        InvoiceCf6 = r.InvoiceCf6,
        InvoiceCf7 = r.InvoiceCf7,
        InvoiceCf8 = r.InvoiceCf8,
        InvoiceCf9 = r.InvoiceCf9,
        InvoiceCf10 = r.InvoiceCf10,
        AttachedFileName = r.AttachedFileName,
        AttachedFilePath = r.AttachedFilePath,
        Remark = r.Remark,
        SignedDate = r.SignedDate,
        SerialNumberCa = r.SerialNumberCa
    };

    private static List<InvoiceDtl>? MapDetails(List<InvoiceDtlReq>? rows)
        => rows == null ? null : rows.Select(d => new InvoiceDtl
        {
            InvoiceDtlType = d.InvoiceDtlType ?? InvoiceDtlTypes.Goods,
            ProductId = d.ProductId,
            ProductName = d.ProductName,
            InventoryCode = d.InventoryCode,
            SpecCode = d.SpecCode,
            SpecName = d.SpecName ?? "",
            UnitCode = d.UnitCode,
            UnitName = d.UnitName,
            Qty = d.Qty,
            UnitPrice = d.UnitPrice,
            DiscountRate = d.DiscountRate,
            ValDiscount = d.ValDiscount,
            ValInvoice = d.ValInvoice,
            VatRateCode = d.VatRateCode ?? "VAT10",
            VatRate = d.VatRate,
            VatDesc = d.VatDesc,
            ValTax = d.ValTax,
            ValAfterTax = d.ValAfterTax,
            InvoiceDcf1 = d.InvoiceDcf1,
            InvoiceDcf2 = d.InvoiceDcf2,
            InvoiceDcf3 = d.InvoiceDcf3,
            InvoiceDcf4 = d.InvoiceDcf4,
            InvoiceDcf5 = d.InvoiceDcf5,
            Remark = d.Remark
        }).ToList();

    private static object ToNntDto(Nnt n) => new
    {
        n.Id, n.Mst, n.Name, n.ShortName, n.Address, n.Email,
        regStatus = (int)n.RegStatus, regStatusText = Ui.Reg(n.RegStatus).text, regStatusCss = Ui.Reg(n.RegStatus).css,
        n.RegisteredAt, n.CreatedAt,
        n.MstParent, n.BusinessRegNo, n.PresentBy, n.NntPosition, n.PresentIdNo, n.PresentIdType,
        n.DateOfBirth, n.Gender,
        n.ProvinceCode, n.DistrictCode, n.GovTaxId,
        n.NntMobile, n.NntPhone, n.NntFax,
        n.RegisterStatus, n.TctStatus, n.Remark,
        n.AccNo, n.AccHolder, n.BankName,
        n.CaNumber, n.CaOrg, n.CaEffDTimeUtcStart, n.CaEffDTimeUtcEnd,
        n.ContactName, n.ContactPhone, n.Website,
        n.BizType, n.BizFieldCode, n.BizSizeCode,
        n.DlCode, n.PackageCode, n.NntType, n.QtyLicense, n.FlagActive,
        n.TradeName, n.WardCode, n.ChiefAccountant, n.CertificateNo, n.IssueDate, n.IssueBy, n.MstTctnOut, n.MstTctnIn,
        n.LogLuDTimeUtc, n.LogLuBy
    };

    private static object ToNetworkDto(NetworkRegistration r) => new
    {
        r.Id, r.NntId, r.CreatedOrgId, r.ParentOrgId, r.InosNetworkCode, r.PackageType, r.IsAgreedTerms,
        r.Mst, r.OrgName, r.ShortName,
        r.DlCode, r.SolutionCode, r.RegistrationType, r.PackageIds, r.QtyLicense,
        r.DiscountCode, r.DiscountAmount, r.TotalAmount, r.TotalAmountActual,
        r.PaymentCode, r.OrderStatus, r.UserCode, r.UserFullName, r.VerCode, r.IsUseCode,
        r.PaymentMethod, r.ContractStartDate, r.ContractEndDate, r.AgencyTaxCode, r.PartnerCode,
        r.Remark, r.CreatedAt,
        nnt = r.Nnt == null ? null : ToNntDto(r.Nnt)
    };

    private static object ToPackageDto(ServicePackage p) => new
    {
        p.Id, p.PackageCode, p.PackageName, p.Description, p.InvoiceQuantity, p.DurationMonths,
        p.UnitPrice, p.VatRate, p.SolutionCode, p.LicenseType, p.IsDiscountable, p.IsActive, p.CreatedAt
    };

    private static object ToPackageOrderDto(PackageOrder o) => new
    {
        o.Id, o.NntId, o.TaxCode, o.OrderCode, o.PackageId, o.PackageCode, o.PackageName,
        o.Quantity, o.InvoiceQuantity, o.DurationMonths, o.UnitPrice, o.SubTotal,
        o.DiscountCode, o.DiscountAmount, o.VatRate, o.VatAmount, o.TotalPrice,
        o.OrderDate, o.PaymentMethod, o.PaymentStatus,
        paymentStatusText = o.PaymentStatus switch { 1 => "Đã thanh toán", 2 => "Đã hủy", _ => "Chưa thanh toán" },
        o.ActivationDate, o.ExpiryDate,
        o.InvoiceBuyerName, o.InvoiceBuyerTaxCode, o.InvoiceBuyerAddress, o.InvoiceBuyerEmail,
        o.Remark, o.CreateBy, o.CreatedAt, o.UpdatedAt
    };

    private static object ToDmsInvoiceDto(DmsInvoice d) => new
    {
        d.Id, d.NntId, d.RefId, d.TransactionId, d.TaxCode, d.InvoiceTemplate, d.InvoiceSeries, d.InvoiceNo, d.InvoiceDate,
        d.BuyerTaxCode, d.BuyerName, d.BuyerUnitName, d.BuyerAddress, d.BuyerEmail,
        d.TotalAmountWithoutVat, d.VatRate, d.TotalVatAmount, d.TotalAmount,
        d.Status, statusText = d.Status switch { 1 => "Đã duyệt", 2 => "Từ chối / Lỗi", 3 => "Đã phát hành", _ => "Chờ duyệt" },
        d.IssuedInvoiceId, d.SourceType, d.DetailErr, d.SerialNumberCa, d.SignedDate, d.CreateBy, d.CreatedAt, d.UpdatedAt
    };

    private static object ToTemplateConfigDto(InvoiceTemplateConfig t) => new
    {
        t.Id, t.NntId, t.TaxCode, t.SellerName, t.SellerAddress, t.SellerPhone, t.SellerBankAccount,
        t.TemplateCode, t.TemplateName, t.InvoiceTemplate, t.InvoiceSeries, t.TemplateType, t.GroupCode,
        t.LogoPath, t.BackgroundFile, t.BannerColor, t.InvoiceTitleEn, t.XmlContent,
        t.FooterNote, t.IsDefault, t.IsActive, t.CreateBy, t.CreatedAt, t.UpdatedAt
    };

    private static object ToPasswordResetDto(PasswordResetRequest r) => new
    {
        r.Id, r.Email, r.RequestedByIp, r.Status, r.ExpiresAt, r.UsedAt, r.CreatedAt
    };

    private static object ToActivationLogDto(UserActivationLog l) => new
    {
        l.Id, l.NntId, l.NetworkRegistrationId, l.Mst, l.Uuid, l.NetworkId, l.UserCode, l.Email,
        l.ActivationType, l.Success, l.DetailErr, l.ActivatedAt, l.CreatedAt
    };

    private static object ToVnPayTxDto(PaymentOrderVnp t) => new
    {
        t.Id, t.PackageOrderId, t.NetworkRegistrationId, t.PmtOrdNo, t.VnpAmount, t.VnpBankCode, t.VnpBankTranNo,
        t.VnpCardType, t.VnpOrderInfo, t.VnpPayDate, t.VnpResponseCode, t.VnpTmnCode, t.VnpTransactionNo,
        t.VnpTxnRef, t.VnpSecureHashType, t.VnpSecureHash, t.IsSignatureValid, t.FlagShowPopup, t.ResultMessage, t.CreatedAt
    };

    private static object ToCustomerNntDto(CustomerNnt c) => new
    {
        c.Id, c.NntId, c.CustomerNntCode, c.Mst, c.CustomerMst, c.NetworkId, c.AccCenterCode,
        c.CustomerNntName, c.CustomerNntType, c.CustomerNntAddress, c.CustomerNntEmail,
        c.CustomerNntPhone, c.CustomerNntFax, c.ContactName, c.ContactPhone, c.ContactEmail,
        c.CustomerNntDob, c.ProvinceCode, c.ProvinceName, c.DistrictCode, c.DistrictName,
        c.AccNo, c.BankName, c.GovIdType, c.GovId, c.Remark, c.FlagActive,
        c.LogLuDTimeUtc, c.LogLuBy, c.CreatedAt
    };

    private static object ToInvoiceInputDto(InvoiceInput i) => new
    {
        i.Id, i.NntId, i.InvoiceCode, i.Mst, i.NntFullName, i.NntFullAddress, i.NntPhone, i.NntEmail, i.NntAccNo, i.NntBankName,
        i.CustomerMst, i.CustomerNntCode, i.CustomerNntName, i.CustomerNntAddress, i.CustomerNntBuyerName,
        i.FormNo, i.Sign, i.InvoiceNo, i.InvoiceDateUtc, i.TInvoiceCode,
        i.PaymentMethodCode, i.CurrencyCode, i.CurrencyRate,
        i.TotalValInvoice, i.TotalValVat, i.TotalValPmt,
        i.ValGoodsNotTaxable, i.ValGoodsNotChargeTax,
        i.ValGoodsVat5, i.ValVat5, i.ValGoodsVat8, i.ValVat8, i.ValGoodsVat10, i.ValVat10,
        i.InvoiceVerifyCqtCode, i.InvoiceStatus, i.FlagChange, i.EmailSend, i.Remark,
        i.CreateBy, i.CreatedAt, i.UpdatedAt
    };

    private static object ToTempInvoiceDto(TempInvoice t) => new
    {
        t.Id, t.NntId, nnt = t.Nnt?.Name, nntMst = t.Nnt?.Mst,
        t.TInvoiceCode, t.TInvoiceName, t.InvoiceType, t.FormNo, t.Symbol, t.InvoiceTGroupCode,
        t.BatchNo, t.StartInvoiceNo, t.EndInvoiceNo, t.LastInvoiceNo,
        t.QtyUsed, t.QtyCancel, t.QtyRemain,
        t.FlagCqtCode, t.FlagStyleComma, t.FlagActive, t.Status, t.EffDateStart,
        t.ReportbroJson,
        t.Mst, t.NntName, t.NntAddress, t.NntPhone, t.NntFax, t.NntEmail, t.NntWebsite, t.NntAccNo, t.NntBankName,
        t.Note, t.CreateBy, t.CreatedAt, t.UpdatedAt
    };

    private static object ToDto(Invoice i) => new
    {
        i.Id, i.NntId, i.InvoiceCode, i.InvoiceType, i.InvoiceType2, i.TInvoiceCode, i.InvoiceTGroupCode, i.FormNo,
        i.Symbol, i.No,
        nnt = i.Nnt?.Name, nntMst = i.Nnt?.Mst,
        i.SourceInvoiceCode, i.InvoiceAdjType, i.RefNo, i.InvoiceNoRoot, i.DeleteReason,
        i.FlagReplaced, i.FlagAdjusted,
        i.FlagCktm, i.FlagConfirm, i.FlagGiamTru20, i.TotalGiamTru20, i.DeclareNo, i.DeclareDate,
        i.CustomerNntCode, i.BuyerName, i.CustomerNntBuyerName, i.BuyerMst, i.BuyerAddress,
        i.CustomerNntPhone, i.CustomerNntEmail, i.EmailSend, i.CustomerNntAccNo, i.CustomerNntBankName,
        i.GovIdType, i.GovId,
        i.PaymentMethodCode, i.CurrencyCode, i.CurrencyRate,
        i.Amount, totalAmountWithoutVat = i.Amount, i.VatRate, vat = i.VatAmount, totalVatAmount = i.VatAmount,
        i.TotalValFees, i.TotalValDiscount, i.TotalValPmt, total = i.Total, totalAmount = i.Total,
        i.ValGoodsNotDeclareTax, i.ValGoodsNotTaxable, i.ValGoodsNotChargeTax,
        i.ValGoodsVat5, i.ValVat5, i.ValGoodsVat8, i.ValVat8, i.ValGoodsVat10, i.ValVat10,
        i.AmountInWords,
        i.InvoiceCf1, i.InvoiceCf2, i.InvoiceCf3, i.InvoiceCf4, i.InvoiceCf5,
        i.InvoiceCf6, i.InvoiceCf7, i.InvoiceCf8, i.InvoiceCf9, i.InvoiceCf10,
        i.AttachedFileName, i.AttachedFilePath, i.Remark,
        i.SignedDate, i.SerialNumberCa, i.CreateBy,
        i.SendEmailDTimeUtc, i.FlagChange, i.IsLocked,
        status = (int)i.Status, statusText = Ui.Inv(i.Status).text, statusCss = Ui.Inv(i.Status).css,
        i.TctCode, i.TctRefNo, i.TctChapNhan, i.TctMaLoi, i.TctLyDo, i.TctCachXuLy,
        i.RejectReason, i.IssuedDate, i.SentAt, i.CreatedAt, i.LogLuDTimeUtc, i.LogLuBy,
        details = i.Details.OrderBy(d => d.Idx).Select(ToInvoiceDtlDto)
    };

    private static object ToInvoiceDtlDto(InvoiceDtl d) => new
    {
        d.Id, d.InvoiceId, d.Idx, d.Stt, d.InvoiceDtlType, d.ProductId, d.ProductName, d.InventoryCode,
        d.SpecCode, d.SpecName, d.UnitCode, d.UnitName,
        d.Qty, d.UnitPrice, d.DiscountRate, d.ValDiscount, d.ValInvoice,
        d.VatRateCode, d.VatRate, d.VatDesc, d.ValTax, d.ValAfterTax,
        d.InvoiceDcf1, d.InvoiceDcf2, d.InvoiceDcf3, d.InvoiceDcf4, d.InvoiceDcf5,
        d.Remark
    };

    private static object ToImportRowDto(InvoiceImportRow r) => new
    {
        r.Id, r.NntId, r.BatchCode, r.FileName, r.Idx, r.InvoiceCode, r.InvoiceNo, r.FormNo, r.Sign,
        r.InvoiceDateUtc, r.InvoiceStatus, r.CustomerNntCode, r.CustomerNntName, r.CustomerNntAddress,
        r.CustomerNntBuyerName, r.CustomerMst, r.CustomerNntPhone, r.CustomerNntAccNo, r.CustomerNntBankName,
        r.CustomerNntEmail, r.EmailSend, r.MailSentDateTime, r.PaymentMethodCode, r.CurrencyCode, r.CurrencyRate,
        r.GovIdType, r.GovId, r.InvoiceCf1, r.InvoiceCf2, r.InvoiceCf3, r.InvoiceCf4, r.InvoiceCf5,
        r.InvoiceCf6, r.InvoiceCf7, r.InvoiceCf8, r.InvoiceCf9, r.InvoiceCf10, r.InvoiceDtlType,
        r.SpecCode, r.SpecName, r.VatRateCode, r.VatRate, r.UnitCode, r.UnitName, r.UnitPrice, r.Qty,
        r.ValInvoice, r.ValTax, r.InventoryCode, r.DiscountRate, r.ValDiscount, r.RemarkDtl,
        r.InvoiceDcf1, r.InvoiceDcf2, r.InvoiceDcf3, r.InvoiceDcf4, r.InvoiceDcf5,
        r.ValGoodsNotDeclareTax, r.ValGoodsNotTaxable, r.ValGoodsNotChargeTax,
        r.ValGoodsVat5, r.ValVat5, r.ValGoodsVat8, r.ValVat8, r.ValGoodsVat10, r.ValVat10,
        r.TotalValInvoice, r.TotalValVat, r.TotalValPmt,
        r.Remark, r.ImportResult, r.ErrorCode, r.ErrorDetail, r.CreatedInvoiceId, r.CreateBy, r.CreatedAt
    };

    private static object ToTempGroupDto(InvoiceTempGroup g) => new
    {
        g.Id, g.InvoiceTGroupCode, g.NetworkId, g.Mst, g.VatType, g.TtType,
        g.InvoiceTGroupName, g.InvoiceTGroupBody, g.FilePathThumbnail, g.SpecPrdType, g.FlagActive, g.CreatedAt
    };

    private static object ToDmsSignLogDto(DmsSignLog l) => new
    {
        l.Id, l.DmsInvoiceId, l.OsDmsRefNo, l.InvoiceCode, l.Mst, l.SerialNumberCa, l.CertSubject,
        l.MaTDiep, l.FileBase64, l.EmailSend, l.SignStatus, l.MultiSignCode, l.DetailErr, l.SignedDate,
        l.CreateBy, l.CreatedAt
    };

    private static object ToProvinceDto(MstProvince p) => new
    {
        p.Id, p.ProvinceCode, p.ProvinceName, p.FlagActive, p.LogLuDTimeUtc, p.LogLuBy, p.CreatedAt
    };

    private static object ToDistrictDto(MstDistrict d) => new
    {
        d.Id, d.DistrictCode, d.ProvinceCode, d.DistrictName, d.FlagActive, d.LogLuDTimeUtc, d.LogLuBy, d.CreatedAt
    };

    private static object ToInvoiceTypeDto(MstInvoiceType t) => new
    {
        t.Id, t.InvoiceType, t.NetworkId, t.InvoiceTypeName, t.Remark, t.FlagActive, t.TtType, t.LogLuDTimeUtc, t.LogLuBy, t.CreatedAt
    };

    private static object ToProductIdDto(PrdProductId p) => new
    {
        p.Id, p.ProductId, p.NetworkProductIdCode, p.SpecCode, p.MsSpecName, p.PrdCustomFieldCode,
        p.ProductionDate, p.LotNo, p.BuyDate, p.SecretNo, p.WarrantyStartDate, p.WarrantyExpiredDate,
        p.WarrantyDuration, p.RefNo1, p.RefBiz1, p.RefNo2, p.RefBiz2, p.RefNo3, p.RefBiz3, p.Buyer,
        p.ProductIdStatus, p.CustomField1, p.CustomField2, p.CustomField3, p.CustomField4, p.CustomField5,
        p.MspUnitCode, p.MspUnitName, p.MsCustomField1, p.FlagActive, p.LogLuDTimeUtc, p.LogLuBy, p.CreatedAt
    };

    private static object ToPromotionDto(PrmPromotion p) => new
    {
        p.Id, p.PrmCodeSys, p.NetworkId, p.PrmCode, p.PrmMainType, p.PrmPrdType, p.PrmName,
        p.BudgetVal, p.EffDTimeStart, p.EffDTimeEnd, p.FlagParallel, p.FlagMulti, p.FlagAllOrg,
        p.PrmStatus, p.FlagShow, p.MprmptPrmPrmTypeName, p.Remark, p.FlagActive,
        p.CreateBy, p.LogLuDTimeUtc, p.LogLuBy, p.CreatedAt,
        items = p.Items.Select(i => new { i.Id, i.Idx, i.MapIdx, i.Qty, i.UpDc, i.UpRateDc, i.UpDcMax, i.ValOrdDc, i.ValOrdRateDc, i.ValOrdDcMax, i.CurrencyCode, i.ExchangeRate, i.FlagOverwriteUpSell, i.SetCountOrd, i.FlagActive }),
        specs = p.Specs.Select(s => new { s.Id, s.Idx, s.MapIdx, s.RefCode, s.RefType, s.URefCode, s.URefName, s.UUnitCode, s.UVatRateCode, s.UVatRate, s.ProductImagePath, s.FlagActive })
    };

    // ===== Hilo CQT UAT Inspector & Message 202/203/204/301 Transmission Retry Queue =====
    [HttpGet("tvan/hilo-queue")]
    public async Task<IActionResult> GetHiloQueue([FromQuery] string? status = null, [FromQuery] string? responseCode = null)
    {
        var hasFilter = !string.IsNullOrWhiteSpace(status) || !string.IsNullOrWhiteSpace(responseCode);
        var items = await svc.GetHiloQueueAsync(status, responseCode);
        var allItems = hasFilter ? await svc.GetHiloQueueAsync(null, null) : items;
        return Ok(new
        {
            ok = true,
            total = items.Count,
            summary = new
            {
                accepted202 = allItems.Count(x => x.ResponseCode == "202" && x.Status == "ACCEPTED"),
                accepted203 = allItems.Count(x => x.ResponseCode == "203" && x.Status == "ACCEPTED"),
                rejected204 = allItems.Count(x => x.ResponseCode == "204"),
                notice301 = allItems.Count(x => x.ResponseCode == "301"),
                retryPending = allItems.Count(x => x.Status is "QUEUED" or "RETRY_SCHEDULED")
            },
            items
        });
    }

    [HttpPost("tvan/hilo-queue/push")]
    public async Task<IActionResult> PushToHiloQueue([FromBody] HiloQueuePushReq r)
    {
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "hilo-ops";
        var (ok, msg, item) = await svc.PushToHiloQueueAsync(r.InvoiceId, r.MessageType ?? "200", r.HiloEndpoint, r.SimulateCode, actor);
        return ok ? Ok(new { ok, msg, item }) : BadRequest(new { ok = false, error = msg });
    }

    [HttpPost("tvan/hilo-queue/{id:int}/retry")]
    public async Task<IActionResult> RetryHiloQueueItem(int id)
    {
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "hilo-ops";
        var (ok, msg, item) = await svc.RetryHiloQueueItemAsync(id, actor);
        if (item == null) return NotFound(new { ok = false, error = msg });
        return Ok(new { ok, msg, item });
    }

    [HttpPost("tvan/hilo-queue/retry-all")]
    public async Task<IActionResult> RetryAllHiloQueue()
    {
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "hilo-ops";
        var (retried, accepted, failed, items) = await svc.RetryAllHiloQueueAsync(actor);
        return Ok(new { ok = true, retried, accepted, failed, items, msg = $"Đã thử lại {retried} thông điệp: {accepted} thành công, {failed} chờ xử lý." });
    }

    [HttpPost("invoices/{id:int}/hilo-uat-validate")]
    public async Task<IActionResult> ValidateInvoiceForHiloUat(int id, [FromServices] IExportService exportSvc)
    {
        var inspect = await exportSvc.InspectInvoiceXmlAsync(id);
        if (inspect == null) return NotFound(new { ok = false, error = "Không tìm thấy hóa đơn." });
        var ready = inspect.XmlWellFormed && inspect.SignatureValid && inspect.PBanVersion == "2.1.0";
        return Ok(new
        {
            ok = true,
            readyForHilo = ready,
            inspect.InvoiceId,
            inspect.InvoiceCode,
            inspect.Symbol,
            inspect.No,
            inspect.PBanVersion,
            inspect.SignatureValid,
            inspect.HiloUatEndpoint,
            inspect.PassedCount,
            inspect.TotalChecks,
            inspect.Checklist,
            inspect.Xml
        });
    }
}

public record DashDto(int Nnts, int Registered, int Invoices, int Sent, int Accepted, int Rejected, decimal AcceptedValue);

public class NntReq
{
    public string? Mst { get; set; }
    public string Name { get; set; } = "";
    public string? ShortName { get; set; }
    public string? Address { get; set; }
    public string? Email { get; set; }
    public string? MstParent { get; set; }
    public string? BusinessRegNo { get; set; }
    public string? PresentBy { get; set; }
    public string? NntPosition { get; set; }
    public string? PresentIdNo { get; set; }
    public string? PresentIdType { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? ProvinceCode { get; set; }
    public string? DistrictCode { get; set; }
    public string? GovTaxId { get; set; }
    public string? NntMobile { get; set; }
    public string? NntPhone { get; set; }
    public string? NntFax { get; set; }
    public string? RegisterStatus { get; set; }
    public string? TctStatus { get; set; }
    public string? Remark { get; set; }
    public string? AccNo { get; set; }
    public string? AccHolder { get; set; }
    public string? BankName { get; set; }
    public string? CaNumber { get; set; }
    public string? CaOrg { get; set; }
    public string? CaEffDTimeUtcStart { get; set; }
    public string? CaEffDTimeUtcEnd { get; set; }
    public string? ContactName { get; set; }
    public string? ContactPhone { get; set; }
    public string? Website { get; set; }
    public string? BizType { get; set; }
    public string? BizFieldCode { get; set; }
    public string? BizSizeCode { get; set; }
    public string? DlCode { get; set; }
    public string? PackageCode { get; set; }
    public string? NntType { get; set; }
    public int QtyLicense { get; set; } = 1;
    public string? FlagActive { get; set; }
}

public class NntAdminReq : NntReq { }

public class CreateNetworkReq : NntReq
{
    public string? PackageIds { get; set; }
    public string? DiscountCode { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal TotalAmountActual { get; set; }
    public string? PaymentCode { get; set; }
    public string? OrderStatus { get; set; }
}

public class InvoiceReq
{
    public int NntId { get; set; }
    public string? Symbol { get; set; }
    public string? No { get; set; }
    public string BuyerName { get; set; } = "";
    public string? BuyerMst { get; set; }
    public string? BuyerAddress { get; set; }
    public decimal Amount { get; set; }
    public decimal? VatRate { get; set; }   // bỏ trống mới dùng mặc định; 0 là thuế suất 0%
    public DateTime IssuedDate { get; set; }
    public string? InvoiceCode { get; set; }
    public string? InvoiceType { get; set; }
    public string? InvoiceType2 { get; set; }
    public string? TInvoiceCode { get; set; }
    public string? InvoiceTGroupCode { get; set; }
    public string? FormNo { get; set; }
    public string? SourceInvoiceCode { get; set; }
    public string? InvoiceAdjType { get; set; }
    public string? RefNo { get; set; }
    public string? InvoiceNoRoot { get; set; }
    public string? DeleteReason { get; set; }
    public string? FlagCktm { get; set; }
    public string? FlagConfirm { get; set; }
    public bool FlagGiamTru20 { get; set; }
    public string? DeclareNo { get; set; }
    public string? DeclareDate { get; set; }
    public string? CustomerNntCode { get; set; }
    public string? CustomerNntBuyerName { get; set; }
    public string? CustomerNntPhone { get; set; }
    public string? CustomerNntEmail { get; set; }
    public string? EmailSend { get; set; }
    public string? CustomerNntAccNo { get; set; }
    public string? CustomerNntBankName { get; set; }
    public string? GovIdType { get; set; }
    public string? GovId { get; set; }
    public string? PaymentMethodCode { get; set; }
    public string? CurrencyCode { get; set; }
    public decimal CurrencyRate { get; set; } = 1m;
    public decimal TotalValFees { get; set; }
    public decimal TotalValDiscount { get; set; }
    public decimal ValGoodsNotDeclareTax { get; set; }
    public string? AmountInWords { get; set; }
    public string? InvoiceCf1 { get; set; }
    public string? InvoiceCf2 { get; set; }
    public string? InvoiceCf3 { get; set; }
    public string? InvoiceCf4 { get; set; }
    public string? InvoiceCf5 { get; set; }
    public string? InvoiceCf6 { get; set; }
    public string? InvoiceCf7 { get; set; }
    public string? InvoiceCf8 { get; set; }
    public string? InvoiceCf9 { get; set; }
    public string? InvoiceCf10 { get; set; }
    public string? AttachedFileName { get; set; }
    public string? AttachedFilePath { get; set; }
    public string? Remark { get; set; }
    public DateTime? SignedDate { get; set; }
    public string? SerialNumberCa { get; set; }
}

public class InvoiceSsReq : InvoiceReq
{
    public List<InvoiceDtlReq>? Details { get; set; }
}

public class SignInvoiceReq
{
    public DateTime? SignedDate { get; set; }
    public string? SerialNumberCa { get; set; }
}

public class InvoiceDtlReq
{
    public string? InvoiceDtlType { get; set; }
    public string? ProductId { get; set; }
    public string? ProductName { get; set; }
    public string? InventoryCode { get; set; }
    public string? SpecCode { get; set; }
    public string? SpecName { get; set; }
    public string? UnitCode { get; set; }
    public string? UnitName { get; set; }
    public decimal Qty { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountRate { get; set; }
    public decimal ValDiscount { get; set; }
    public decimal ValInvoice { get; set; }
    public string? VatRateCode { get; set; }
    public decimal VatRate { get; set; }
    public string? VatDesc { get; set; }
    public decimal ValTax { get; set; }
    public decimal ValAfterTax { get; set; }
    public string? InvoiceDcf1 { get; set; }
    public string? InvoiceDcf2 { get; set; }
    public string? InvoiceDcf3 { get; set; }
    public string? InvoiceDcf4 { get; set; }
    public string? InvoiceDcf5 { get; set; }
    public string? Remark { get; set; }
}

public class NntProfileUpdateReq
{
    public string? Mst { get; set; }
    public string? Name { get; set; }
    public string? ShortName { get; set; }
    public string? TradeName { get; set; }
    public string? Address { get; set; }
    public string? ProvinceCode { get; set; }
    public string? DistrictCode { get; set; }
    public string? WardCode { get; set; }
    public string? GovTaxId { get; set; }
    public string? PresentBy { get; set; }
    public string? DirectorName { get; set; }
    public string? NntPosition { get; set; }
    public string? ChiefAccountant { get; set; }
    public string? PresentIdNo { get; set; }
    public string? PresentIdType { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? BusinessRegNo { get; set; }
    public string? CertificateNo { get; set; }
    public DateTime? IssueDate { get; set; }
    public string? IssueBy { get; set; }
    public string? NntMobile { get; set; }
    public string? NntPhone { get; set; }
    public string? NntFax { get; set; }
    public string? ContactName { get; set; }
    public string? ContactPhone { get; set; }
    public string? Email { get; set; }
    public string? Website { get; set; }
    public string? AccNo { get; set; }
    public string? AccHolder { get; set; }
    public string? BankName { get; set; }
    public string? BizType { get; set; }
    public string? BizFieldCode { get; set; }
    public string? BizSizeCode { get; set; }
    public string? DlCode { get; set; }
    public string? MstTctnOut { get; set; }
    public string? MstTctnIn { get; set; }
    public string? TctStatus { get; set; }
    public string? PackageCode { get; set; }
    public string? CaNumber { get; set; }
    public string? CaOrg { get; set; }
    public string? CaEffDTimeUtcStart { get; set; }
    public string? CaEffDTimeUtcEnd { get; set; }
    public string? Remark { get; set; }
    public string? FlagActive { get; set; }
}

public class LockReq { public bool Locked { get; set; } = true; }

public class NntCksReq
{
    public string? CaNumber { get; set; }
    public string? CaOrg { get; set; }
    public string? Subject { get; set; }
    public string? CaEffDTimeUtcStart { get; set; }
    public string? CaEffDTimeUtcEnd { get; set; }
    public string? CtsPath { get; set; }
    public string? CtsPwd { get; set; }
    public string? FlagActive { get; set; }
}

public class CreateStandardRegReq : CreateNetworkReq
{
    public string? UserCode { get; set; }
    public string? UserFullName { get; set; }
    public string? VerCode { get; set; }
    public string? Password { get; set; }
    public string? ConfirmPassword { get; set; }
    public bool IsUseCode { get; set; } = true;
    public bool? IsAgreedTerms { get; set; }
    public string? PaymentMethod { get; set; }
    public DateTime? ContractStartDate { get; set; }
    public DateTime? ContractEndDate { get; set; }
    public string? AgencyTaxCode { get; set; }
    public string? PartnerCode { get; set; }
}

public class UpdateMasterWizardReq
{
    public string? PaymentMethod { get; set; }
    public string? OrderStatus { get; set; }
    public string? ContactName { get; set; }
    public string? ContactPhone { get; set; }
    public string? Remark { get; set; }
}

public class CreateTempInvoiceReq
{
    public int? NntId { get; set; }
    public string? TInvoiceCode { get; set; }
    public string? TInvoiceName { get; set; }
    public string? InvoiceType { get; set; }
    public string? FormNo { get; set; }
    public string? Symbol { get; set; }
    public string? InvoiceTGroupCode { get; set; }
    public string? BatchNo { get; set; }
    public int? StartInvoiceNo { get; set; }
    public int? EndInvoiceNo { get; set; }
    public string? FlagCqtCode { get; set; }
    public string? FlagStyleComma { get; set; }
    public string? FlagActive { get; set; }
    public string? Status { get; set; }
    public DateTime? EffDateStart { get; set; }
    public string? ReportbroJson { get; set; }
    public string? Mst { get; set; }
    public string? NntName { get; set; }
    public string? NntAddress { get; set; }
    public string? NntPhone { get; set; }
    public string? NntFax { get; set; }
    public string? NntEmail { get; set; }
    public string? NntWebsite { get; set; }
    public string? NntAccNo { get; set; }
    public string? NntBankName { get; set; }
    public string? Note { get; set; }
}

public class UpdateTempInvoiceReq
{
    public int? NntId { get; set; }
    public string? TInvoiceName { get; set; }
    public string? InvoiceType { get; set; }
    public string? FormNo { get; set; }
    public string? Symbol { get; set; }
    public string? InvoiceTGroupCode { get; set; }
    public string? BatchNo { get; set; }
    public int? StartInvoiceNo { get; set; }
    public int? EndInvoiceNo { get; set; }
    public string? FlagCqtCode { get; set; }
    public string? FlagStyleComma { get; set; }
    public string? FlagActive { get; set; }
    public string? Status { get; set; }
    public DateTime? EffDateStart { get; set; }
    public string? ReportbroJson { get; set; }
    public string? Mst { get; set; }
    public string? NntName { get; set; }
    public string? NntAddress { get; set; }
    public string? NntPhone { get; set; }
    public string? NntFax { get; set; }
    public string? NntEmail { get; set; }
    public string? NntWebsite { get; set; }
    public string? NntAccNo { get; set; }
    public string? NntBankName { get; set; }
    public string? Note { get; set; }
}

public class IssuedTempReq { public DateTime? EffDateStart { get; set; } }
public class InActiveTempReq { public string? FlagActive { get; set; } }
public class CancelTempReq { public string? CancelReason { get; set; } }

// ===== Wave 4 Request Models =====
public class CreateNetworkNoOrgReq : CreateNetworkReq
{
    public Guid? ParentOrgId { get; set; }
    public string? InosNetworkCode { get; set; }
    public string? PackageType { get; set; }
    public bool? IsAgreedTerms { get; set; }
    public string? PaymentMethod { get; set; }
}

public class CreatePackageOrderReq
{
    public string? TaxCode { get; set; }
    public int? PackageId { get; set; }
    public string? PackageCode { get; set; }
    public string? PackageIds { get; set; }
    public int? Quantity { get; set; }
    public string? DiscountCode { get; set; }
    public decimal? DiscountAmount { get; set; }
    public decimal? VatRate { get; set; }
    public string? PaymentMethod { get; set; }
    public bool? PayImmediately { get; set; }
    public string? InvoiceBuyerName { get; set; }
    public string? InvoiceBuyerTaxCode { get; set; }
    public string? InvoiceBuyerAddress { get; set; }
    public string? InvoiceBuyerEmail { get; set; }
    public string? Remark { get; set; }
}

public class PayPackageOrderReq { public string? PaymentMethod { get; set; } }

public class CreateDmsInvoiceReq
{
    public string? RefId { get; set; }
    public string? TransactionId { get; set; }
    public string? TaxCode { get; set; }
    public string? InvoiceTemplate { get; set; }
    public string? InvoiceSeries { get; set; }
    public string? InvoiceNo { get; set; }
    public DateTime? InvoiceDate { get; set; }
    public string? BuyerTaxCode { get; set; }
    public string? BuyerName { get; set; }
    public string? BuyerUnitName { get; set; }
    public string? BuyerAddress { get; set; }
    public string? BuyerEmail { get; set; }
    public decimal TotalAmountWithoutVat { get; set; }
    public decimal? VatRate { get; set; }
    public decimal? TotalVatAmount { get; set; }
    public decimal? TotalAmount { get; set; }
    public string? SourceType { get; set; }
}

public class RejectDmsReq { public string? Reason { get; set; } }
public class IssueDmsReq { public string? SerialNumberCa { get; set; } }
public class BatchIssueDmsReq { public List<int>? Ids { get; set; } public string? SerialNumberCa { get; set; } }

public class CreateMauNvatReq
{
    public string? TaxCode { get; set; }
    public string? SellerName { get; set; }
    public string? SellerAddress { get; set; }
    public string? SellerPhone { get; set; }
    public string? SellerBankAccount { get; set; }
    public string? TemplateCode { get; set; }
    public string? TemplateName { get; set; }
    public string? InvoiceTemplate { get; set; }
    public string? InvoiceSeries { get; set; }
    public string? TemplateType { get; set; }
    public string? GroupCode { get; set; }
    public string? LogoPath { get; set; }
    public string? BackgroundFile { get; set; }
    public string? BannerColor { get; set; }
    public string? InvoiceTitleEn { get; set; }
    public string? XmlContent { get; set; }
    public string? FooterNote { get; set; }
    public bool? IsDefault { get; set; }
    public bool? IsActive { get; set; }
}

public class UpdateMauNvatReq
{
    public string? SellerName { get; set; }
    public string? SellerAddress { get; set; }
    public string? SellerPhone { get; set; }
    public string? SellerBankAccount { get; set; }
    public string? TemplateName { get; set; }
    public string? InvoiceTemplate { get; set; }
    public string? InvoiceSeries { get; set; }
    public string? TemplateType { get; set; }
    public string? GroupCode { get; set; }
    public string? LogoPath { get; set; }
    public string? BackgroundFile { get; set; }
    public string? BannerColor { get; set; }
    public string? InvoiceTitleEn { get; set; }
    public string? XmlContent { get; set; }
    public string? FooterNote { get; set; }
    public bool? IsDefault { get; set; }
    public bool? IsActive { get; set; }
}

public class CreateInvoiceInputReq
{
    public string? InvoiceCode { get; set; }
    public string? Mst { get; set; }
    public string? NntFullName { get; set; }
    public string? NntFullAddress { get; set; }
    public string? NntPhone { get; set; }
    public string? NntEmail { get; set; }
    public string? NntAccNo { get; set; }
    public string? NntBankName { get; set; }
    public string? CustomerMst { get; set; }
    public string? CustomerNntCode { get; set; }
    public string? CustomerNntName { get; set; }
    public string? CustomerNntAddress { get; set; }
    public string? CustomerNntBuyerName { get; set; }
    public string? FormNo { get; set; }
    public string? Sign { get; set; }
    public string? InvoiceNo { get; set; }
    public DateTime? InvoiceDateUtc { get; set; }
    public string? TInvoiceCode { get; set; }
    public string? PaymentMethodCode { get; set; }
    public string? CurrencyCode { get; set; }
    public decimal? CurrencyRate { get; set; }
    public decimal TotalValInvoice { get; set; }
    public decimal TotalValVat { get; set; }
    public decimal? TotalValPmt { get; set; }
    public decimal? ValGoodsNotTaxable { get; set; }
    public decimal? ValGoodsNotChargeTax { get; set; }
    public decimal? ValGoodsVat5 { get; set; }
    public decimal? ValVat5 { get; set; }
    public decimal? ValGoodsVat8 { get; set; }
    public decimal? ValVat8 { get; set; }
    public decimal? ValGoodsVat10 { get; set; }
    public decimal? ValVat10 { get; set; }
    public string? InvoiceVerifyCqtCode { get; set; }
    public string? InvoiceStatus { get; set; }
    public string? EmailSend { get; set; }
    public string? Remark { get; set; }
}

public class UpdateInvoiceInputReq
{
    public string? NntFullName { get; set; }
    public string? NntFullAddress { get; set; }
    public string? NntPhone { get; set; }
    public string? NntEmail { get; set; }
    public string? CustomerNntName { get; set; }
    public string? CustomerNntAddress { get; set; }
    public string? CustomerNntBuyerName { get; set; }
    public string? PaymentMethodCode { get; set; }
    public string? CurrencyCode { get; set; }
    public decimal? CurrencyRate { get; set; }
    public decimal? TotalValInvoice { get; set; }
    public decimal? TotalValVat { get; set; }
    public decimal? TotalValPmt { get; set; }
    public decimal? ValGoodsNotTaxable { get; set; }
    public decimal? ValGoodsNotChargeTax { get; set; }
    public decimal? ValGoodsVat5 { get; set; }
    public decimal? ValVat5 { get; set; }
    public decimal? ValGoodsVat8 { get; set; }
    public decimal? ValVat8 { get; set; }
    public decimal? ValGoodsVat10 { get; set; }
    public decimal? ValVat10 { get; set; }
    public string? InvoiceVerifyCqtCode { get; set; }
    public string? InvoiceStatus { get; set; }
    public string? EmailSend { get; set; }
    public string? Remark { get; set; }
}

public class VerifyInvoiceInputReq { public string? Status { get; set; } public string? VerifyCode { get; set; } }

// ===== Wave 5 Request Models =====
public class ForgetPasswordReq { public string? Email { get; set; } }
public class ResetPasswordReq { public string? Email { get; set; } public string? Code { get; set; } public string? Pass { get; set; } public string? ConfPass { get; set; } }
public class ActiveMstReq { public string? Mst { get; set; } }
public class ActiveAccountReq { public string? Uuid { get; set; } public string? NetworkId { get; set; } }
public class CheckOrderStatusReq { public string? PaymentCode { get; set; } public int? OrderId { get; set; } public string? Mst { get; set; } }

public class CreateCustomerNntReq
{
    public string? Mst { get; set; }
    public string? CustomerNntCode { get; set; }
    public string? CustomerMst { get; set; }
    public string? NetworkId { get; set; }
    public string? AccCenterCode { get; set; }
    public string? CustomerNntName { get; set; }
    public string? CustomerNntType { get; set; }
    public string? CustomerNntAddress { get; set; }
    public string? CustomerNntEmail { get; set; }
    public string? CustomerNntPhone { get; set; }
    public string? CustomerNntFax { get; set; }
    public string? ContactName { get; set; }
    public string? ContactPhone { get; set; }
    public string? ContactEmail { get; set; }
    public string? CustomerNntDob { get; set; }
    public string? ProvinceCode { get; set; }
    public string? ProvinceName { get; set; }
    public string? DistrictCode { get; set; }
    public string? DistrictName { get; set; }
    public string? AccNo { get; set; }
    public string? BankName { get; set; }
    public string? GovIdType { get; set; }
    public string? GovId { get; set; }
    public string? Remark { get; set; }
    public string? FlagActive { get; set; }
}

// ===== Wave 6 Request Models =====
public class SaveHangHoaReq
{
    public bool FlagCktm { get; set; }
    public bool? FlagGiamTru20 { get; set; }
    public string? DeclareNo { get; set; }
    public string? DeclareDate { get; set; }
    public List<InvoiceDtlReq>? Details { get; set; }
}

public class ImportExcelRowReq
{
    public int? NntId { get; set; }
    public int? Idx { get; set; }
    public string? InvoiceCode { get; set; }
    public string? InvoiceNo { get; set; }
    public string? FormNo { get; set; }
    public string? Sign { get; set; }
    public string? InvoiceDateUtc { get; set; }
    public string? CustomerNntCode { get; set; }
    public string? CustomerNntName { get; set; }
    public string? CustomerNntAddress { get; set; }
    public string? CustomerNntBuyerName { get; set; }
    public string? CustomerMst { get; set; }
    public string? CustomerNntPhone { get; set; }
    public string? CustomerNntAccNo { get; set; }
    public string? CustomerNntBankName { get; set; }
    public string? CustomerNntEmail { get; set; }
    public string? EmailSend { get; set; }
    public string? PaymentMethodCode { get; set; }
    public string? CurrencyCode { get; set; }
    public decimal? CurrencyRate { get; set; }
    public string? GovIdType { get; set; }
    public string? GovId { get; set; }
    public string? InvoiceCf1 { get; set; }
    public string? InvoiceCf2 { get; set; }
    public string? InvoiceCf3 { get; set; }
    public string? InvoiceCf4 { get; set; }
    public string? InvoiceCf5 { get; set; }
    public string? InvoiceCf6 { get; set; }
    public string? InvoiceCf7 { get; set; }
    public string? InvoiceCf8 { get; set; }
    public string? InvoiceCf9 { get; set; }
    public string? InvoiceCf10 { get; set; }
    public string? InvoiceDtlType { get; set; }
    public string? SpecCode { get; set; }
    public string? SpecName { get; set; }
    public string? VatRateCode { get; set; }
    public decimal? VatRate { get; set; }
    public string? UnitCode { get; set; }
    public string? UnitName { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal? Qty { get; set; }
    public decimal? ValInvoice { get; set; }
    public decimal? ValTax { get; set; }
    public string? InventoryCode { get; set; }
    public decimal? DiscountRate { get; set; }
    public decimal? ValDiscount { get; set; }
    public string? RemarkDtl { get; set; }
    public string? InvoiceDcf1 { get; set; }
    public string? InvoiceDcf2 { get; set; }
    public string? InvoiceDcf3 { get; set; }
    public string? InvoiceDcf4 { get; set; }
    public string? InvoiceDcf5 { get; set; }
    public string? Remark { get; set; }
}

public class ImportExcelBatchReq
{
    public string? BatchCode { get; set; }
    public string? FileName { get; set; }
    public List<ImportExcelRowReq>? Rows { get; set; }
}

public class SaveImportExcelReq
{
    public List<int>? RowIds { get; set; }
    public bool AllocateNoAndIssue { get; set; }
}

public class DmsCheckCertReq { public string? Mst { get; set; } public string? OrgId { get; set; } }
public class DmsMultiSignReq { public string? MultiSignCode { get; set; } public List<DmsMultiSignItemInput>? Items { get; set; } }

// ===== Wave 7 Request Models =====
public class Create1VatInvoiceReq
{
    public int? NntId { get; set; }
    public string? Mst { get; set; }
    public string? TInvoiceCode { get; set; }
    public string? FormNo { get; set; }
    public string? Symbol { get; set; }
    public string? BuyerName { get; set; }
    public string? BuyerMst { get; set; }
    public string? BuyerAddress { get; set; }
    public string? CustomerNntCode { get; set; }
    public string? CustomerNntBuyerName { get; set; }
    public string? CustomerNntEmail { get; set; }
    public string? CustomerNntPhone { get; set; }
    public string? CustomerNntAccNo { get; set; }
    public string? CustomerNntBankName { get; set; }
    public string? PaymentMethodCode { get; set; }
    public string? CurrencyCode { get; set; }
    public decimal? CurrencyRate { get; set; }
    public string? VatRateCode { get; set; }
    public bool FlagGiamTru20 { get; set; }
    public bool FlagCktm { get; set; }
    public string? DeclareNo { get; set; }
    public string? DeclareDate { get; set; }
    public string? Remark { get; set; }
    public bool IssueImmediately { get; set; }
    public List<InvoiceDtlReq>? Details { get; set; }
}

public class IncreaseLicenseReq { public string? Mst { get; set; } public int AddQty { get; set; } }

public class InvoicePartialUpdateReq
{
    public string? BuyerName { get; set; }
    public string? CustomerNntBuyerName { get; set; }
    public string? BuyerMst { get; set; }
    public string? BuyerAddress { get; set; }
    public string? CustomerNntPhone { get; set; }
    public string? CustomerNntEmail { get; set; }
    public string? EmailSend { get; set; }
    public string? CustomerNntAccNo { get; set; }
    public string? CustomerNntBankName { get; set; }
    public string? PaymentMethodCode { get; set; }
    public string? Remark { get; set; }
    public string? DeleteReason { get; set; }
    public string? FlagChange { get; set; }
    public string? InvoiceCf1 { get; set; }
    public string? InvoiceCf2 { get; set; }
    public string? InvoiceCf3 { get; set; }
    public string? InvoiceCf4 { get; set; }
    public string? InvoiceCf5 { get; set; }
    public string? InvoiceCf6 { get; set; }
    public string? InvoiceCf7 { get; set; }
    public string? InvoiceCf8 { get; set; }
    public string? InvoiceCf9 { get; set; }
    public string? InvoiceCf10 { get; set; }
    public string? TctRefNo { get; set; }
    public string? TctChapNhan { get; set; }
    public string? TctMaLoi { get; set; }
    public string? TctLyDo { get; set; }
    public string? TctCachXuLy { get; set; }
}

public class HiloQueuePushReq
{
    public int InvoiceId { get; set; }
    public string? MessageType { get; set; }
    public string? HiloEndpoint { get; set; }
    public string? SimulateCode { get; set; }
}
