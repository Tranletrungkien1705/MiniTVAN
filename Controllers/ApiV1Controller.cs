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
        return Ok(list.Select(c => new { c.Id, c.NntId, c.CaNumber, c.CaOrg, c.Subject, c.CaEffDTimeUtcStart, c.CaEffDTimeUtcEnd, c.FlagActive, c.CreatedAt, c.UpdatedAt }));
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
            FlagActive = r.FlagActive ?? "1"
        });
        if (!ok && msg.Contains("ERR_NNT_NOT_FOUND")) return NotFound(new { ok = false, error = msg });
        return ok ? Ok(new { ok, msg, cks = new { cks!.Id, cks.NntId, cks.CaNumber, cks.CaOrg, cks.Subject, cks.CaEffDTimeUtcStart, cks.CaEffDTimeUtcEnd, cks.FlagActive } }) : BadRequest(new { ok, error = msg });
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
            FlagActive = r.FlagActive ?? ""
        });
        return ok ? Ok(new { ok, msg, cks = new { cks!.Id, cks.NntId, cks.CaNumber, cks.CaOrg, cks.Subject, cks.CaEffDTimeUtcStart, cks.CaEffDTimeUtcEnd, cks.FlagActive } }) : NotFound(new { ok, error = msg });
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
            IsUseCode = r.IsUseCode,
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

    // ===== Register/CreateMaster.cshtml (Đăng ký gói Master + công ty con) =====
    [HttpGet("masters")]
    public async Task<IActionResult> Masters([FromQuery] string? q = null)
        => Ok((await svc.MastersAsync(q)).Select(ToMasterDto));

    [HttpGet("masters/{id:int}")]
    public async Task<IActionResult> Master(int id)
    {
        var m = await svc.GetMasterAsync(id);
        return m == null ? NotFound(new { error = "Không tìm thấy hồ sơ Master." }) : Ok(ToMasterDto(m));
    }

    [HttpPost("masters")]
    public async Task<IActionResult> CreateMaster([FromBody] CreateMasterReq r)
    {
        var entity = new MasterRegistration
        {
            MasterCode = r.MasterCode ?? "",
            MasterName = r.MasterName ?? "",
            MasterTaxCode = r.MasterTaxCode ?? "",
            ContractNo = r.ContractNo ?? "",
            ContractDate = r.ContractDate ?? DateTime.Today,
            ExpiryDate = r.ExpiryDate ?? DateTime.Today.AddYears(1),
            TotalAllocatedInvoices = r.TotalAllocatedInvoices,
            PricePerInvoice = r.PricePerInvoice,
            DlCode = r.DlCode,
            Address = r.Address,
            ContactName = r.ContactName,
            ContactPhone = r.ContactPhone,
            ContactEmail = r.ContactEmail,
            PackageIds = r.PackageIds,
            PaymentMethod = r.PaymentMethod,
            Status = r.Status ?? "PENDING",
            Remark = r.Remark
        };
        var subs = r.SubAccounts?.Select(s => new MasterSubAccount
        {
            SubTaxCode = s.SubTaxCode ?? "",
            SubCompanyName = s.SubCompanyName ?? "",
            AssignedQuota = s.AssignedQuota,
            UsedQuota = s.UsedQuota,
            IsActive = s.IsActive ?? true,
            Remark = s.Remark
        }).ToList();
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "admin";
        var (ok, msg, created) = await svc.CreateMasterAsync(entity, subs, actor);
        return ok ? Ok(new { ok, msg, id = created!.Id, master = ToMasterDto(created) }) : BadRequest(new { ok, error = msg });
    }

    [HttpPut("masters/{id:int}")]
    public async Task<IActionResult> UpdateMaster(int id, [FromBody] UpdateMasterReq r)
    {
        var existing = await svc.GetMasterAsync(id);
        if (existing == null) return NotFound(new { ok = false, error = "Không tìm thấy hồ sơ Master." });
        var upd = new MasterUpdateInput
        {
            MasterName = r.MasterName,
            ContractNo = r.ContractNo,
            ContractDate = r.ContractDate,
            ExpiryDate = r.ExpiryDate,
            TotalAllocatedInvoices = r.TotalAllocatedInvoices,
            PricePerInvoice = r.PricePerInvoice,
            DlCode = r.DlCode,
            Address = r.Address,
            ContactName = r.ContactName,
            ContactPhone = r.ContactPhone,
            ContactEmail = r.ContactEmail,
            PackageIds = r.PackageIds,
            PaymentMethod = r.PaymentMethod,
            Status = r.Status,
            Remark = r.Remark,
            SubAccounts = r.SubAccounts?.Select(s => new MasterSubAccount
            {
                SubTaxCode = s.SubTaxCode ?? "",
                SubCompanyName = s.SubCompanyName ?? "",
                AssignedQuota = s.AssignedQuota,
                UsedQuota = s.UsedQuota,
                IsActive = s.IsActive ?? true,
                Remark = s.Remark
            }).ToList()
        };
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "admin";
        var (ok, msg, updated) = await svc.UpdateMasterAsync(id, upd, actor);
        return ok ? Ok(new { ok, msg, master = ToMasterDto(updated!) }) : BadRequest(new { ok, error = msg });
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
        [FromQuery] string? invoiceStatus = null,
        [FromQuery] string? invoiceCode = null,
        [FromQuery] string? flagCktm = null,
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
            InvoiceStatusText = invoiceStatus,
            InvoiceCode = invoiceCode,
            FlagCktm = flagCktm,
            Q = q
        })).Select(ToDto));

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
    public IActionResult ReportbroTemplate()
        => Ok(new
        {
            invoiceTGroupCode = "INVOICETEMGROUP_CUSTOMIZE",
            reportbroJson = "{\"version\":2,\"documentProperties\":{\"pageFormat\":\"A4\",\"unit\":\"mm\",\"orientation\":\"portrait\"},\"docElements\":[{\"elementType\":\"text\",\"id\":1,\"x\":10,\"y\":10,\"width\":190,\"height\":20,\"content\":\"HÓA ĐƠN GIÁ TRỊ GIA TĂNG (REPORTBRO)\"}],\"parameters\":[{\"id\":1,\"name\":\"Items\",\"type\":\"array\"}]}"
        });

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
            ReportbroJson = r.ReportbroJson,
            Note = r.Note
        };
        var items = r.Items?.Select(it => new TempInvoiceItem
        {
            ItemCode = it.ItemCode,
            ItemName = it.ItemName ?? "",
            Unit = it.Unit,
            Quantity = it.Quantity,
            UnitPrice = it.UnitPrice,
            VatRate = it.VatRate,
            Note = it.Note
        }).ToList();
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "admin";
        var (ok, msg, created) = await svc.CreateTempInvoiceAsync(entity, items, actor);
        return ok ? Ok(new { ok, msg, id = created!.Id, tempInvoice = ToTempInvoiceDto(created) }) : BadRequest(new { ok, error = msg });
    }

    [HttpPut("temp-invoices/{id:int}")]
    public async Task<IActionResult> UpdateTempInvoice(int id, [FromBody] UpdateTempInvoiceReq r)
    {
        var existing = await svc.GetTempInvoiceAsync(id);
        if (existing == null) return NotFound(new { ok = false, error = "Không tìm thấy mẫu hóa đơn / bảng kê tạm." });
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
            ReportbroJson = r.ReportbroJson,
            Note = r.Note,
            Items = r.Items?.Select(it => new TempInvoiceItem
            {
                ItemCode = it.ItemCode,
                ItemName = it.ItemName ?? "",
                Unit = it.Unit,
                Quantity = it.Quantity,
                UnitPrice = it.UnitPrice,
                VatRate = it.VatRate,
                Note = it.Note
            }).ToList()
        };
        var actor = User?.Identity?.Name ?? Request.Headers["X-User"].FirstOrDefault() ?? "admin";
        var (ok, msg, updated) = await svc.UpdateTempInvoiceAsync(id, upd, actor);
        return ok ? Ok(new { ok, msg, tempInvoice = ToTempInvoiceDto(updated!) }) : BadRequest(new { ok, error = msg });
    }

    [HttpGet("invoices/{id:int}")]
    public async Task<IActionResult> Invoice(int id)
    {
        var i = await svc.GetInvoiceAsync(id);
        if (i == null) return NotFound(new { error = "Không tìm thấy hóa đơn." });
        var msgs = await svc.MessagesAsync(id);
        return Ok(new
        {
            invoice = ToDto(i),
            messages = msgs.Select(m => new { type = m.Type.ToString(), dir = m.Dir == MsgDir.Out ? "Gửi TCT" : "TCT phản hồi", m.Code, m.Text, m.CreatedAt })
        });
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
    [HttpGet("lookup/{code}")]
    public async Task<IActionResult> Lookup(string code)
    {
        var i = await svc.LookupByCodeAsync(code);
        if (i == null) return NotFound(new { error = "Không tìm thấy hóa đơn với mã CQT này." });
        return Ok(new { i.Symbol, i.No, seller = i.Nnt?.Name, sellerMst = i.Nnt?.Mst, i.BuyerName, i.BuyerMst, i.Amount, vat = i.VatAmount, total = i.Total, i.TctCode, status = Ui.Inv(i.Status).text, i.IssuedDate });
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
        VatRate = r.VatRate < 0 ? 0 : (r.VatRate == 0 && r is not InvoiceSsReq ? 10 : r.VatRate),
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
        r.Id, r.NntId, r.CreatedOrgId, r.Mst, r.OrgName, r.ShortName,
        r.DlCode, r.SolutionCode, r.RegistrationType, r.PackageIds, r.QtyLicense,
        r.DiscountCode, r.DiscountAmount, r.TotalAmount, r.TotalAmountActual,
        r.PaymentCode, r.OrderStatus, r.UserCode, r.UserFullName, r.IsUseCode,
        r.PaymentMethod, r.ContractStartDate, r.ContractEndDate, r.AgencyTaxCode, r.PartnerCode,
        r.Remark, r.CreatedAt,
        nnt = r.Nnt == null ? null : ToNntDto(r.Nnt)
    };

    private static object ToMasterDto(MasterRegistration m) => new
    {
        m.Id, m.MasterCode, m.MasterName, m.MasterTaxCode, m.ContractNo,
        m.ContractDate, m.ExpiryDate, m.TotalAllocatedInvoices, m.PricePerInvoice, m.TotalAmount,
        allocatedToSubs = m.SubAccounts.Sum(s => s.AssignedQuota),
        remainingQuota = m.TotalAllocatedInvoices - m.SubAccounts.Sum(s => s.AssignedQuota),
        m.DlCode, m.Address, m.ContactName, m.ContactPhone, m.ContactEmail,
        m.PackageIds, m.PaymentMethod, m.Status, m.Remark, m.CreateBy, m.CreatedAt, m.UpdatedAt,
        subAccounts = m.SubAccounts.Select(s => new
        {
            s.Id, s.MasterRegistrationId, s.SubTaxCode, s.SubCompanyName,
            s.AssignedQuota, s.UsedQuota, s.IsActive, s.Remark
        })
    };

    private static object ToTempInvoiceDto(TempInvoice t) => new
    {
        t.Id, t.NntId, nnt = t.Nnt?.Name, nntMst = t.Nnt?.Mst,
        t.TInvoiceCode, t.TInvoiceName, t.InvoiceType, t.FormNo, t.Symbol, t.InvoiceTGroupCode,
        t.BatchNo, t.StartInvoiceNo, t.EndInvoiceNo, t.LastInvoiceNo,
        t.QtyUsed, t.QtyCancel, t.QtyRemain,
        t.FlagCqtCode, t.FlagStyleComma, t.FlagActive, t.Status,
        t.ReportbroJson, t.TotalAmountWithoutVat, t.TotalVatAmount, t.TotalAmount,
        t.Note, t.CreateBy, t.CreatedAt, t.UpdatedAt,
        items = t.Items.OrderBy(i => i.Idx).Select(it => new
        {
            it.Id, it.Idx, it.ItemCode, it.ItemName, it.Unit,
            it.Quantity, it.UnitPrice, it.AmountWithoutVat, it.VatRate, it.VatAmount, it.TotalAmount, it.Note
        })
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
        i.TctCode, i.RejectReason, i.IssuedDate, i.SentAt, i.CreatedAt, i.LogLuDTimeUtc, i.LogLuBy,
        details = i.Details.OrderBy(d => d.Idx).Select(d => new
        {
            d.Id, d.Idx, d.Stt, d.InvoiceDtlType, d.ProductId, d.ProductName, d.InventoryCode,
            d.SpecCode, d.SpecName, d.UnitCode, d.UnitName,
            d.Qty, d.UnitPrice, d.DiscountRate, d.ValDiscount, d.ValInvoice,
            d.VatRateCode, d.VatRate, d.VatDesc, d.ValTax, d.ValAfterTax,
            d.InvoiceDcf1, d.InvoiceDcf2, d.InvoiceDcf3, d.InvoiceDcf4, d.InvoiceDcf5,
            d.Remark
        })
    };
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
    public decimal VatRate { get; set; }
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
    public string? FlagActive { get; set; }
}

public class CreateStandardRegReq : CreateNetworkReq
{
    public string? UserCode { get; set; }
    public string? UserFullName { get; set; }
    public string? Password { get; set; }
    public string? ConfirmPassword { get; set; }
    public bool IsUseCode { get; set; } = true;
    public string? PaymentMethod { get; set; }
    public DateTime? ContractStartDate { get; set; }
    public DateTime? ContractEndDate { get; set; }
    public string? AgencyTaxCode { get; set; }
    public string? PartnerCode { get; set; }
}

public class MasterSubReq
{
    public string? SubTaxCode { get; set; }
    public string? SubCompanyName { get; set; }
    public int AssignedQuota { get; set; }
    public int UsedQuota { get; set; }
    public bool? IsActive { get; set; }
    public string? Remark { get; set; }
}

public class CreateMasterReq
{
    public string? MasterCode { get; set; }
    public string? MasterName { get; set; }
    public string? MasterTaxCode { get; set; }
    public string? ContractNo { get; set; }
    public DateTime? ContractDate { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public int TotalAllocatedInvoices { get; set; }
    public decimal PricePerInvoice { get; set; }
    public string? DlCode { get; set; }
    public string? Address { get; set; }
    public string? ContactName { get; set; }
    public string? ContactPhone { get; set; }
    public string? ContactEmail { get; set; }
    public string? PackageIds { get; set; }
    public string? PaymentMethod { get; set; }
    public string? Status { get; set; }
    public string? Remark { get; set; }
    public List<MasterSubReq>? SubAccounts { get; set; }
}

public class UpdateMasterReq
{
    public string? MasterName { get; set; }
    public string? ContractNo { get; set; }
    public DateTime? ContractDate { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public int? TotalAllocatedInvoices { get; set; }
    public decimal? PricePerInvoice { get; set; }
    public string? DlCode { get; set; }
    public string? Address { get; set; }
    public string? ContactName { get; set; }
    public string? ContactPhone { get; set; }
    public string? ContactEmail { get; set; }
    public string? PackageIds { get; set; }
    public string? PaymentMethod { get; set; }
    public string? Status { get; set; }
    public string? Remark { get; set; }
    public List<MasterSubReq>? SubAccounts { get; set; }
}

public class TempInvoiceItemReq
{
    public string? ItemCode { get; set; }
    public string? ItemName { get; set; }
    public string? Unit { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal VatRate { get; set; } = 10m;
    public string? Note { get; set; }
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
    public string? ReportbroJson { get; set; }
    public string? Note { get; set; }
    public List<TempInvoiceItemReq>? Items { get; set; }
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
    public string? ReportbroJson { get; set; }
    public string? Note { get; set; }
    public List<TempInvoiceItemReq>? Items { get; set; }
}
