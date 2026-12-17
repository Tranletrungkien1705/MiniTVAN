using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Models;

namespace MiniTVAN.Services;

/// <summary>
/// Giao diện dịch vụ quản lý Tệp tin &amp; Hình ảnh thương hiệu (CKFinder connector / popup / standalone).
/// </summary>
public interface IMediaAssetService
{
    /// <summary>Tìm kiếm và phân trang tệp tin theo thư mục và từ khóa.</summary>
    Task<(List<MediaAsset> items, int total)> SearchAsync(string? folder = null, string? q = null, int page = 1, int pageSize = 30);
    /// <summary>Lấy chi tiết một tệp tin theo mã.</summary>
    Task<MediaAsset?> GetByCodeAsync(string fileCode);
    /// <summary>Tạo mới tệp tin trong kho tài nguyên CKFinder.</summary>
    Task<(bool ok, string msg, MediaAsset? item)> CreateAsync(MediaAssetReq req, string actor = "admin");
    /// <summary>Cập nhật từng phần thông tin tệp tin.</summary>
    Task<(bool ok, string msg, MediaAsset? item)> UpdateAsync(string fileCode, MediaAssetPatch patch, string actor = "admin");
    /// <summary>Xóa tệp tin theo mã.</summary>
    Task<(bool ok, string msg)> DeleteAsync(string fileCode);
    /// <summary>Lấy danh sách thư mục và số lượng tệp tương ứng (lệnh GetFolders của CKFinder connector).</summary>
    Task<Dictionary<string, int>> GetFoldersSummaryAsync();
}

/// <summary>
/// Giao diện dịch vụ quản lý &amp; kết xuất Mẫu Email giao dịch song ngữ Việt - Anh.
/// </summary>
public interface IEmailTemplateDesignService
{
    /// <summary>Lấy danh sách các mẫu thiết kế Email.</summary>
    Task<List<EmailTemplateDesign>> ListAsync(string? category = null, string? q = null);
    /// <summary>Lấy chi tiết một mẫu thiết kế Email theo mã.</summary>
    Task<EmailTemplateDesign?> GetByCodeAsync(string templateCode);
    /// <summary>Tạo mới một mẫu thiết kế Email.</summary>
    Task<(bool ok, string msg, EmailTemplateDesign? item)> CreateAsync(EmailTemplateDesignReq req, string actor = "admin");
    /// <summary>Cập nhật từng phần mẫu thiết kế Email (chống ghi đè null).</summary>
    Task<(bool ok, string msg, EmailTemplateDesign? item)> UpdateAsync(string templateCode, EmailTemplateDesignPatch patch, string actor = "admin");
    /// <summary>Kết xuất HTML xem trước từ mẫu thiết kế với dữ liệu hóa đơn và tùy chọn ghi nhật ký gửi.</summary>
    Task<(bool ok, string msg, string subject, string html, SendMailTemplateLog? log)> RenderAndDispatchAsync(EmailTemplateRenderReq req, string actor = "admin");
}

/// <summary>
/// Giao diện dịch vụ Khuyến mãi gói bản quyền &amp; Xử lý trả về VNPay License Add.
/// </summary>
public interface ILicensePromotionService
{
    /// <summary>Tải danh sách chương trình khuyến mãi tương thích với gói và số lượng đặt mua (LoadPromotion.cshtml).</summary>
    Task<List<EligiblePromotionDto>> LoadPromotionsForOrderAsync(LoadPromotionReq req);
    /// <summary>Tìm kiếm danh sách sản phẩm / gói thuộc chương trình khuyến mãi (ShowPopupSelectPromotionProduct.cshtml).</summary>
    Task<List<PromotionProductItemDto>> SearchPromotionProductsAsync(string? q = null, string? prmCodeSys = null);
    /// <summary>Xử lý kết quả thanh toán VNPay cho đơn hàng bổ sung License và cộng quỹ số hóa đơn (VnPayReturnLiceseAdd.cshtml).</summary>
    Task<(bool ok, string msg, PaymentOrderVnp? tx, InvoiceLicense? license)> ProcessVnPayReturnLicenseAddAsync(VnPayReturnInput input, string actor = "vnpay");
}

/// <summary>
/// Giao diện dịch vụ Cấu hình ô lưới &amp; mẫu dòng bảng hàng hóa hóa đơn (11 TD_*.cshtml &amp; MauDong_*_Tbody_Template).
/// </summary>
public interface IInvoiceCellTemplateService
{
    /// <summary>Lấy danh sách toàn bộ cấu hình ô lưới TD_*.</summary>
    Task<List<InvoiceCellTemplate>> ListAsync(string? vatMode = null, string? q = null);
    /// <summary>Lấy chi tiết cấu hình một ô lưới theo TemplateKey.</summary>
    Task<InvoiceCellTemplate?> GetByKeyAsync(string templateKey);
    /// <summary>Cập nhật từng phần cấu hình một ô lưới TD_*.</summary>
    Task<(bool ok, string msg, InvoiceCellTemplate? item)> UpdateAsync(string templateKey, InvoiceCellTemplatePatch patch);
    /// <summary>Lấy bộ cột hoàn chỉnh cho mẫu dòng Tbody (1VAT hoặc NVAT) kết hợp giữa SortColumns và CellTemplates.</summary>
    Task<object> GetTbodyTemplateBlueprintAsync(string vatMode = "NVAT");
}

/// <summary>
/// Giao diện dịch vụ Thiết kế Nhóm mẫu hóa đơn (ViewCreate / ViewUpdate).
/// </summary>
public interface IInvoiceTempGroupBuilderService
{
    /// <summary>Lấy toàn bộ từ điển trường Bên bán, Bên mua và Trường tùy chỉnh để render checkbox thiết kế mẫu.</summary>
    Task<TempGroupBuilderMetadataDto> GetMetadataAsync(string? invoiceTGroupCode = null);
    /// <summary>Tạo mới hoặc cập nhật Nhóm mẫu hóa đơn kèm danh sách trường tùy chỉnh được chọn.</summary>
    Task<(bool ok, string msg, InvoiceTempGroup? item, List<InvoiceTempGroupField> fields)> SaveGroupWithFieldsAsync(InvoiceTempGroupReq req, bool isUpdate, string actor = "admin");
}

// ============================================================================
// Cài đặt các dịch vụ (Implementations)
// ============================================================================

/// <summary>
/// Dịch vụ quản lý kho tệp tin &amp; hình ảnh thương hiệu CKFinder.
/// </summary>
public class MediaAssetService(AppDbContext db) : IMediaAssetService
{
    private static readonly HashSet<string> AllowedFolders = new(StringComparer.OrdinalIgnoreCase)
    {
        "Logos", "Templates", "Certificates", "Attachments"
    };

    /// <inheritdoc />
    public async Task<(List<MediaAsset> items, int total)> SearchAsync(string? folder = null, string? q = null, int page = 1, int pageSize = 30)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 5, 100);
        var query = db.MediaAssets.AsNoTracking().Where(x => x.FlagActive == "1");
        if (!string.IsNullOrWhiteSpace(folder))
        {
            var f = folder.Trim();
            query = query.Where(x => x.Folder == f);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{q.Trim()}%";
            query = query.Where(x =>
                EF.Functions.Like(x.FileCode, pat) ||
                EF.Functions.Like(x.FileName, pat) ||
                (x.Description != null && EF.Functions.Like(x.Description, pat)));
        }
        var total = await query.CountAsync();
        var items = await query.OrderByDescending(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).AsNoTracking().ToListAsync();
        return (items, total);
    }

    /// <inheritdoc />
    public Task<MediaAsset?> GetByCodeAsync(string fileCode)
    {
        var c = (fileCode ?? "").Trim();
        return db.MediaAssets.FirstOrDefaultAsync(x => x.FileCode == c);
    }

    /// <inheritdoc />
    public async Task<(bool ok, string msg, MediaAsset? item)> CreateAsync(MediaAssetReq req, string actor = "admin")
    {
        var fileName = (req.FileName ?? "").Trim();
        if (string.IsNullOrWhiteSpace(fileName))
            return (false, $"{Wave9Errors.MediaInvalidName}: Tên tệp tin không được để trống.", null);

        var code = string.IsNullOrWhiteSpace(req.FileCode)
            ? $"FILE-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}"
            : req.FileCode.Trim().ToUpperInvariant();

        if (await db.MediaAssets.AnyAsync(x => x.FileCode == code))
            return (false, $"{Wave9Errors.MediaDuplicateCode}: Mã tệp tin '{code}' đã tồn tại.", null);

        var folder = string.IsNullOrWhiteSpace(req.Folder) ? "Logos" : req.Folder.Trim();
        if (!AllowedFolders.Contains(folder)) folder = "Attachments";

        var publicUrl = string.IsNullOrWhiteSpace(req.PublicUrl)
            ? $"/uploads/{folder.ToLowerInvariant()}/{fileName}"
            : req.PublicUrl.Trim();

        var entity = new MediaAsset
        {
            FileCode = code,
            FileName = fileName,
            Folder = folder,
            ContentType = string.IsNullOrWhiteSpace(req.ContentType) ? GuessMime(fileName) : req.ContentType.Trim(),
            SizeBytes = req.SizeBytes > 0 ? req.SizeBytes : 24576,
            PublicUrl = publicUrl,
            Description = string.IsNullOrWhiteSpace(req.Description) ? null : req.Description.Trim(),
            UploadedBy = actor,
            FlagActive = "1",
            CreatedAt = DateTime.UtcNow
        };
        db.MediaAssets.Add(entity);
        await db.SaveChangesAsync();
        return (true, $"Đã tải lên tệp tin '{entity.FileName}' vào thư mục {entity.Folder}.", entity);
    }

    /// <inheritdoc />
    public async Task<(bool ok, string msg, MediaAsset? item)> UpdateAsync(string fileCode, MediaAssetPatch patch, string actor = "admin")
    {
        var c = (fileCode ?? "").Trim();
        var item = await db.MediaAssets.FirstOrDefaultAsync(x => x.FileCode == c);
        if (item == null)
            return (false, $"{Wave9Errors.MediaNotFound}: Không tìm thấy tệp tin '{c}'.", null);

        if (patch.FileName != null)
        {
            if (string.IsNullOrWhiteSpace(patch.FileName))
                return (false, $"{Wave9Errors.MediaInvalidName}: Tên tệp tin không được để trống.", null);
            item.FileName = patch.FileName.Trim();
        }
        if (patch.Folder != null && AllowedFolders.Contains(patch.Folder.Trim()))
            item.Folder = patch.Folder.Trim();
        if (patch.PublicUrl != null && !string.IsNullOrWhiteSpace(patch.PublicUrl))
            item.PublicUrl = patch.PublicUrl.Trim();
        if (patch.Description != null)
            item.Description = string.IsNullOrWhiteSpace(patch.Description) ? null : patch.Description.Trim();
        if (patch.FlagActive != null)
            item.FlagActive = patch.FlagActive.Trim() == "0" ? "0" : "1";

        item.UploadedBy = actor;
        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật tệp tin '{item.FileCode}'.", item);
    }

    /// <inheritdoc />
    public async Task<(bool ok, string msg)> DeleteAsync(string fileCode)
    {
        var c = (fileCode ?? "").Trim();
        var item = await db.MediaAssets.FirstOrDefaultAsync(x => x.FileCode == c);
        if (item == null)
            return (false, $"{Wave9Errors.MediaNotFound}: Không tìm thấy tệp tin '{c}'.");
        db.MediaAssets.Remove(item);
        await db.SaveChangesAsync();
        return (true, $"Đã xóa tệp tin '{c}'.");
    }

    /// <inheritdoc />
    public async Task<Dictionary<string, int>> GetFoldersSummaryAsync()
    {
        var rows = await db.MediaAssets.AsNoTracking()
            .Where(x => x.FlagActive == "1")
            .GroupBy(x => x.Folder)
            .Select(g => new { Folder = g.Key, Count = g.Count() })
            .ToListAsync();

        var result = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            ["Logos"] = 0,
            ["Templates"] = 0,
            ["Certificates"] = 0,
            ["Attachments"] = 0
        };
        foreach (var r in rows)
            result[r.Folder] = r.Count;
        return result;
    }

    private static string GuessMime(string fileName)
    {
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        return ext switch
        {
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".svg" => "image/svg+xml",
            ".pdf" => "application/pdf",
            ".xml" => "application/xml",
            ".pfx" or ".cer" => "application/x-pkcs12",
            _ => "application/octet-stream"
        };
    }
}

/// <summary>
/// Dịch vụ quản lý và kết xuất Mẫu Email giao dịch song ngữ Việt - Anh.
/// </summary>
public class EmailTemplateDesignService(AppDbContext db) : IEmailTemplateDesignService
{
    private static readonly Regex EmailRx = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    /// <inheritdoc />
    public async Task<List<EmailTemplateDesign>> ListAsync(string? category = null, string? q = null)
    {
        var query = db.EmailTemplateDesigns.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(category))
        {
            var cat = category.Trim().ToUpperInvariant();
            query = query.Where(x => x.Category == cat);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{q.Trim()}%";
            query = query.Where(x =>
                EF.Functions.Like(x.TemplateCode, pat) ||
                EF.Functions.Like(x.TemplateName, pat) ||
                EF.Functions.Like(x.Subject, pat));
        }
        return await query.OrderBy(x => x.Id).AsNoTracking().ToListAsync();
    }

    /// <inheritdoc />
    public Task<EmailTemplateDesign?> GetByCodeAsync(string templateCode)
    {
        var c = (templateCode ?? "").Trim().ToUpperInvariant();
        return db.EmailTemplateDesigns.FirstOrDefaultAsync(x => x.TemplateCode == c);
    }

    /// <inheritdoc />
    public async Task<(bool ok, string msg, EmailTemplateDesign? item)> CreateAsync(EmailTemplateDesignReq req, string actor = "admin")
    {
        var code = (req.TemplateCode ?? "").Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(req.TemplateName))
            return (false, "Mã mẫu và Tên mẫu Email không được để trống.", null);
        if (await db.EmailTemplateDesigns.AnyAsync(x => x.TemplateCode == code))
            return (false, $"{Wave9Errors.EmailTemplateDuplicate}: Mẫu '{code}' đã tồn tại.", null);

        var entity = new EmailTemplateDesign
        {
            TemplateCode = code,
            TemplateName = req.TemplateName.Trim(),
            Category = string.IsNullOrWhiteSpace(req.Category) ? "ISSUE" : req.Category.Trim().ToUpperInvariant(),
            SourceFile = string.IsNullOrWhiteSpace(req.SourceFile) ? null : req.SourceFile.Trim(),
            Subject = string.IsNullOrWhiteSpace(req.Subject) ? req.TemplateName.Trim() : req.Subject.Trim(),
            HtmlBodyVi = req.HtmlBodyVi ?? "",
            HtmlBodyEn = req.HtmlBodyEn ?? "",
            FlagActive = req.FlagActive == "0" ? "0" : "1",
            UpdatedBy = actor,
            UpdatedAt = DateTime.UtcNow
        };
        db.EmailTemplateDesigns.Add(entity);
        await db.SaveChangesAsync();
        return (true, $"Đã tạo mẫu Email '{entity.TemplateCode}'.", entity);
    }

    /// <inheritdoc />
    public async Task<(bool ok, string msg, EmailTemplateDesign? item)> UpdateAsync(string templateCode, EmailTemplateDesignPatch patch, string actor = "admin")
    {
        var c = (templateCode ?? "").Trim().ToUpperInvariant();
        var item = await db.EmailTemplateDesigns.FirstOrDefaultAsync(x => x.TemplateCode == c);
        if (item == null)
            return (false, $"{Wave9Errors.EmailTemplateNotFound}: Không tìm thấy mẫu Email '{c}'.", null);

        if (patch.TemplateName != null && !string.IsNullOrWhiteSpace(patch.TemplateName)) item.TemplateName = patch.TemplateName.Trim();
        if (patch.Category != null && !string.IsNullOrWhiteSpace(patch.Category)) item.Category = patch.Category.Trim().ToUpperInvariant();
        if (patch.Subject != null && !string.IsNullOrWhiteSpace(patch.Subject)) item.Subject = patch.Subject.Trim();
        if (patch.HtmlBodyVi != null) item.HtmlBodyVi = patch.HtmlBodyVi;
        if (patch.HtmlBodyEn != null) item.HtmlBodyEn = patch.HtmlBodyEn;
        if (patch.FlagActive != null) item.FlagActive = patch.FlagActive.Trim() == "0" ? "0" : "1";
        item.UpdatedBy = actor;
        item.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        return (true, $"Đã lưu cập nhật mẫu Email '{item.TemplateCode}'.", item);
    }

    /// <inheritdoc />
    public async Task<(bool ok, string msg, string subject, string html, SendMailTemplateLog? log)> RenderAndDispatchAsync(EmailTemplateRenderReq req, string actor = "admin")
    {
        var c = (req.TemplateCode ?? "EMAIL_INVOICE_ISSUE").Trim().ToUpperInvariant();
        var tpl = await db.EmailTemplateDesigns.AsNoTracking().FirstOrDefaultAsync(x => x.TemplateCode == c);
        if (tpl == null)
            return (false, $"{Wave9Errors.EmailTemplateNotFound}: Không tìm thấy mẫu Email '{c}'.", "", "", null);

        string Enc(string? v, string fb) => WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(v) ? fb : v.Trim());

        var tokens = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["{{CompanyName}}"] = Enc(req.CompanyName, "Công ty CP Ô tô Đông Đô"),
            ["{{MST}}"] = Enc(req.MST, "0101243150"),
            ["{{FormNo}}"] = Enc(req.FormNo, "1"),
            ["{{Symbol}}"] = Enc(req.Symbol, "1C26TAA"),
            ["{{InvoiceNo}}"] = Enc(req.InvoiceNo, "00000001"),
            ["{{InvoiceDate}}"] = Enc(req.InvoiceDate, DateTime.Today.ToString("dd/MM/yyyy")),
            ["{{LookupCode}}"] = Enc(req.LookupCode, "0026082512345678"),
            ["{{DeletedDate}}"] = Enc(req.DeletedDate, DateTime.Today.ToString("dd/MM/yyyy")),
            ["{{PortalUrl}}"] = Enc(req.PortalUrl, "https://hoadontvan.com/tracuu/"),
            ["{{ContactName}}"] = Enc(req.ContactName, "Phạm Thu Hằng"),
            ["{{ContactPhone}}"] = Enc(req.ContactPhone, "0988111222"),
            ["{{ContactEmail}}"] = Enc(req.ContactEmail, "kt@dongdo.vn")
        };

        string Substitute(string src)
        {
            var outStr = src ?? "";
            foreach (var kv in tokens)
                outStr = outStr.Replace(kv.Key, kv.Value, StringComparison.OrdinalIgnoreCase);
            return outStr;
        }

        var htmlVi = Substitute(tpl.HtmlBodyVi);
        var htmlEn = Substitute(tpl.HtmlBodyEn);
        var combinedHtml = $@"<div style=""max-width:760px;margin:0 auto;background:#ffffff;border:1px solid #e2e8f0;border-radius:10px;padding:24px;font-family:'Be Vietnam Pro',Segoe UI,sans-serif;color:#0f172a;line-height:1.55"">
            {htmlVi}
            {(string.IsNullOrWhiteSpace(htmlEn) ? "" : $@"<hr style=""margin:22px 0;border:none;border-top:1px dashed #cbd5e1""/>{htmlEn}")}
        </div>";

        SendMailTemplateLog? log = null;
        if (req.DispatchLog)
        {
            var to = (req.RecipientEmail ?? "").Trim();
            if (string.IsNullOrWhiteSpace(to) || !EmailRx.IsMatch(to))
                return (false, "Email người nhận không hợp lệ để ghi nhật ký gửi.", tpl.Subject, combinedHtml, null);

            var nowStr = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
            log = new SendMailTemplateLog
            {
                MailLogCode = $"MAIL-TPL-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}",
                TemplateType = tpl.Category == "ISSUE" ? "INVOICE_GUIDE" : "INVOICE_DELETED",
                MST = req.MST ?? "0101243150",
                CompanyName = req.CompanyName ?? "Công ty CP Ô tô Đông Đô",
                RecipientEmail = to,
                Subject = tpl.Subject,
                InvoiceFormNo = req.FormNo ?? "1",
                InvoiceSymbol = req.Symbol ?? "1C26TAA",
                InvoiceNo = req.InvoiceNo ?? "00000001",
                InvoiceDate = req.InvoiceDate ?? DateTime.Today.ToString("dd/MM/yyyy"),
                LookupCode = req.LookupCode ?? "0026082512345678",
                DeletedDate = tpl.Category == "ISSUE" ? null : (req.DeletedDate ?? DateTime.Today.ToString("dd/MM/yyyy")),
                PortalUrl = req.PortalUrl ?? "https://hoadontvan.com/tracuu/",
                ContactName = req.ContactName ?? "Phạm Thu Hằng",
                ContactPhone = req.ContactPhone ?? "0988111222",
                ContactEmail = req.ContactEmail ?? "kt@dongdo.vn",
                BodyHtml = combinedHtml,
                Status = "SENT",
                FlagActive = "1",
                SentAt = nowStr,
                LogLUDTimeUTC = nowStr,
                LogLUBy = actor
            };
            db.SendMailTemplateLogs.Add(log);
            await db.SaveChangesAsync();
        }

        return (true, req.DispatchLog ? $"Đã kết xuất và gửi thử Email theo mẫu '{tpl.TemplateCode}'." : $"Đã kết xuất xem trước mẫu '{tpl.TemplateCode}'.", tpl.Subject, combinedHtml, log);
    }
}

/// <summary>
/// Dịch vụ Khuyến mãi gói bản quyền &amp; Xử lý trả về VNPay License Add (LoadPromotion, ShowPopupSelectPromotionProduct, VnPayReturnLiceseAdd).
/// </summary>
public class LicensePromotionService(AppDbContext db, ITvanService tvan) : ILicensePromotionService
{
    /// <inheritdoc />
    public async Task<List<EligiblePromotionDto>> LoadPromotionsForOrderAsync(LoadPromotionReq req)
    {
        var promotions = await tvan.PromotionsAsync(activeOnly: true);
        var orderAmt = Math.Max(0m, req.OrderAmount);
        var qty = Math.Max(1, req.Qty);
        var result = new List<EligiblePromotionDto>();

        foreach (var prm in promotions)
        {
            var (_, _, applyRes) = await tvan.ApplyPromotionAsync(new PromotionApplyInput
            {
                PrmCodeSys = prm.PrmCodeSys,
                OrderAmount = orderAmt,
                Qty = qty,
                VoucherCode = req.VoucherCode
            });

            var discount = applyRes?.DiscountAmount ?? 0m;
            var products = prm.Specs.Select(sp => new PromotionProductItemDto
            {
                PrmCodeSys = prm.PrmCodeSys,
                PrmCode = prm.PrmCode,
                RefCode = sp.RefCode,
                RefType = sp.RefType,
                ProductName = sp.URefName ?? sp.RefCode,
                UnitCode = sp.UUnitCode ?? "GOI",
                VatRateCode = sp.UVatRateCode ?? "VAT10",
                VatRate = sp.UVatRate ?? 10m,
                ValPrice = orderAmt,
                DiscountValue = discount,
                DiscountRate = orderAmt > 0 ? Math.Round(discount * 100m / orderAmt, 2) : 0m,
                ImageUrl = sp.ProductImagePath ?? "/images/no-image.png"
            }).ToList();

            result.Add(new EligiblePromotionDto
            {
                PrmCodeSys = prm.PrmCodeSys,
                PrmCode = prm.PrmCode,
                PrmName = prm.PrmName,
                PrmMainType = prm.PrmMainType,
                PrmPrdType = prm.PrmPrdType,
                Description = prm.MprmptPrmPrmTypeName ?? prm.Remark,
                EstimatedDiscount = discount,
                FinalAmount = Math.Max(0m, orderAmt - discount),
                Products = products
            });
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<List<PromotionProductItemDto>> SearchPromotionProductsAsync(string? q = null, string? prmCodeSys = null)
    {
        var promotions = await tvan.PromotionsAsync(activeOnly: true);
        if (!string.IsNullOrWhiteSpace(prmCodeSys))
            promotions = promotions.Where(p => string.Equals(p.PrmCodeSys, prmCodeSys.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();

        var prodCatalog = await db.PrdProductIds.AsNoTracking().Where(p => p.FlagActive == "1").ToListAsync();
        var priceMap = prodCatalog
            .GroupBy(p => p.SpecCode, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                g => g.Key,
                g => decimal.TryParse(g.First().CustomField2, out var v) ? v : 1_500_000m,
                StringComparer.OrdinalIgnoreCase);

        var items = new List<PromotionProductItemDto>();
        foreach (var prm in promotions)
        {
            var firstItem = prm.Items.OrderBy(i => i.Idx).FirstOrDefault();
            foreach (var sp in prm.Specs)
            {
                var name = sp.URefName ?? sp.RefCode;
                if (!string.IsNullOrWhiteSpace(q))
                {
                    var kw = q.Trim();
                    if (!name.Contains(kw, StringComparison.OrdinalIgnoreCase) &&
                        !sp.RefCode.Contains(kw, StringComparison.OrdinalIgnoreCase) &&
                        !prm.PrmCode.Contains(kw, StringComparison.OrdinalIgnoreCase))
                        continue;
                }
                var price = priceMap.TryGetValue(sp.RefCode, out var p) ? p : 1_500_000m;
                items.Add(new PromotionProductItemDto
                {
                    PrmCodeSys = prm.PrmCodeSys,
                    PrmCode = prm.PrmCode,
                    RefCode = sp.RefCode,
                    RefType = sp.RefType,
                    ProductName = name,
                    UnitCode = sp.UUnitCode ?? "GOI",
                    VatRateCode = sp.UVatRateCode ?? "VAT10",
                    VatRate = sp.UVatRate ?? 10m,
                    ValPrice = price,
                    DiscountValue = firstItem?.UpDc ?? firstItem?.ValOrdDc ?? 0m,
                    DiscountRate = firstItem?.UpRateDc ?? firstItem?.ValOrdRateDc ?? 0m,
                    ImageUrl = sp.ProductImagePath ?? "/images/no-image.png"
                });
            }
        }
        return items;
    }

    /// <inheritdoc />
    public async Task<(bool ok, string msg, PaymentOrderVnp? tx, InvoiceLicense? license)> ProcessVnPayReturnLicenseAddAsync(VnPayReturnInput input, string actor = "vnpay")
    {
        var txnRef = (input.VnpTxnRef ?? "").Trim();
        var orderBefore = await db.PackageOrders.AsNoTracking().FirstOrDefaultAsync(o => o.OrderCode == txnRef);
        var wasPending = orderBefore != null && orderBefore.PaymentStatus == 0;

        var (ok, msg, tx) = await tvan.ProcessVnPayReturnAsync(input, actor);
        InvoiceLicense? lic = null;

        if (ok && orderBefore != null)
        {
            lic = await db.InvoiceLicenses.FirstOrDefaultAsync(l => l.Mst == orderBefore.TaxCode);
            if (wasPending && orderBefore.InvoiceQuantity > 0)
            {
                if (lic == null)
                {
                    lic = new InvoiceLicense
                    {
                        NntId = orderBefore.NntId,
                        Mst = orderBefore.TaxCode,
                        NetworkId = orderBefore.TaxCode,
                        TotalQty = orderBefore.InvoiceQuantity,
                        TotalQtyIssued = 0,
                        TotalQtyUsed = 0,
                        TotalQtyCancel = 0,
                        QtyRemain = orderBefore.InvoiceQuantity,
                        Qty = orderBefore.InvoiceQuantity,
                        FlagActive = "1",
                        LogLuDTimeUtc = DateTime.UtcNow,
                        LogLuBy = actor
                    };
                    db.InvoiceLicenses.Add(lic);
                }
                else
                {
                    lic.TotalQty += orderBefore.InvoiceQuantity;
                    lic.QtyRemain += orderBefore.InvoiceQuantity;
                    lic.Qty += orderBefore.InvoiceQuantity;
                    lic.LogLuDTimeUtc = DateTime.UtcNow;
                    lic.LogLuBy = actor;
                }

                db.InvoiceLicenseCreHists.Add(new InvoiceLicenseCreHist
                {
                    MST = orderBefore.TaxCode,
                    PackageCode = orderBefore.PackageCode,
                    PackageName = $"{orderBefore.PackageName} (VNPay: {txnRef})",
                    Qty = orderBefore.InvoiceQuantity,
                    UnitPrice = orderBefore.UnitPrice,
                    TotalAmount = orderBefore.TotalPrice,
                    LogLUDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"),
                    LogLUBy = actor
                });
                await db.SaveChangesAsync();
            }
        }
        return (ok, msg, tx, lic);
    }
}

/// <summary>
/// Dịch vụ Cấu hình ô lưới &amp; mẫu dòng bảng hàng hóa hóa đơn (11 TD_*.cshtml &amp; MauDong_*_Tbody_Template).
/// </summary>
public class InvoiceCellTemplateService(AppDbContext db) : IInvoiceCellTemplateService
{
    /// <inheritdoc />
    public async Task<List<InvoiceCellTemplate>> ListAsync(string? vatMode = null, string? q = null)
    {
        var query = db.InvoiceCellTemplates.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(vatMode))
        {
            var m = vatMode.Trim().ToUpperInvariant();
            if (m == "1VAT") query = query.Where(x => x.Support1Vat);
            else if (m == "NVAT") query = query.Where(x => x.SupportNvat);
        }
        if (!string.IsNullOrWhiteSpace(q))
        {
            var pat = $"%{q.Trim()}%";
            query = query.Where(x =>
                EF.Functions.Like(x.TemplateKey, pat) ||
                EF.Functions.Like(x.DisplayName, pat) ||
                EF.Functions.Like(x.FieldBinding, pat));
        }
        return await query.OrderBy(x => x.DisplayOrder).ThenBy(x => x.Id).AsNoTracking().ToListAsync();
    }

    /// <inheritdoc />
    public Task<InvoiceCellTemplate?> GetByKeyAsync(string templateKey)
    {
        var k = (templateKey ?? "").Trim().ToUpperInvariant();
        return db.InvoiceCellTemplates.FirstOrDefaultAsync(x => x.TemplateKey.ToUpper() == k);
    }

    /// <inheritdoc />
    public async Task<(bool ok, string msg, InvoiceCellTemplate? item)> UpdateAsync(string templateKey, InvoiceCellTemplatePatch patch)
    {
        var item = await GetByKeyAsync(templateKey);
        if (item == null)
            return (false, $"{Wave9Errors.CellTemplateNotFound}: Không tìm thấy cấu hình ô lưới '{templateKey}'.", null);

        if (patch.DisplayName != null && !string.IsNullOrWhiteSpace(patch.DisplayName)) item.DisplayName = patch.DisplayName.Trim();
        if (patch.CssClass != null && !string.IsNullOrWhiteSpace(patch.CssClass)) item.CssClass = patch.CssClass.Trim();
        if (patch.DecimalScale.HasValue) item.DecimalScale = Math.Clamp(patch.DecimalScale.Value, 0, 6);
        if (patch.Support1Vat.HasValue) item.Support1Vat = patch.Support1Vat.Value;
        if (patch.SupportNvat.HasValue) item.SupportNvat = patch.SupportNvat.Value;
        if (patch.DisplayOrder.HasValue) item.DisplayOrder = patch.DisplayOrder.Value;
        if (patch.SampleHtml != null) item.SampleHtml = patch.SampleHtml;
        if (patch.FlagActive != null) item.FlagActive = patch.FlagActive.Trim() == "0" ? "0" : "1";
        item.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        return (true, $"Đã cập nhật ô lưới '{item.TemplateKey}'.", item);
    }

    /// <inheritdoc />
    public async Task<object> GetTbodyTemplateBlueprintAsync(string vatMode = "NVAT")
    {
        var mode = string.Equals(vatMode?.Trim(), "1VAT", StringComparison.OrdinalIgnoreCase) ? "1VAT" : "NVAT";
        var cells = await ListAsync(mode);
        var sortCols = await db.TempInvoiceSortColumns.AsNoTracking()
            .Where(x => x.VATMode == mode && x.FlagActive == "1")
            .OrderBy(x => x.Idx)
            .ToListAsync();

        return new
        {
            vatMode = mode,
            templateName = mode == "1VAT" ? "MauDong_1VAT_Tbody_Template" : "MauDong_NVAT_Tbody_Template",
            cellsCount = cells.Count,
            cells,
            sortColumns = sortCols
        };
    }
}

/// <summary>
/// Dịch vụ Thiết kế Nhóm mẫu hóa đơn (InvoiceTempGroup/ViewCreate &amp; ViewUpdate).
/// </summary>
public class InvoiceTempGroupBuilderService(AppDbContext db, ITurboBWave4Service w4) : IInvoiceTempGroupBuilderService
{
    private static readonly Dictionary<string, string> DefaultSellerFields = new()
    {
        ["MST"] = "Mã số thuế đơn vị bán",
        ["NNTFullName"] = "Tên đơn vị bán hàng",
        ["NNTAddress"] = "Địa chỉ trụ sở đơn vị bán",
        ["NNTPhone"] = "Số điện thoại",
        ["NNTFax"] = "Số Fax",
        ["NNTEmail"] = "Email liên hệ",
        ["NNTWebsite"] = "Website",
        ["AccNo"] = "Số tài khoản ngân hàng",
        ["BankName"] = "Tên ngân hàng"
    };

    private static readonly Dictionary<string, string> DefaultBuyerFields = new()
    {
        ["CustomerNNTBuyerName"] = "Họ tên người mua hàng",
        ["CustomerNNTName"] = "Tên đơn vị mua hàng",
        ["CustomerMST"] = "Mã số thuế người mua",
        ["CustomerNNTAddress"] = "Địa chỉ người mua",
        ["CustomerNNTPhone"] = "Số điện thoại người mua",
        ["CustomerNNTEmail"] = "Email nhận hóa đơn",
        ["CustomerNNTAccNo"] = "Số tài khoản người mua",
        ["CustomerNNTBankName"] = "Ngân hàng người mua",
        ["PaymentMethodCode"] = "Hình thức thanh toán"
    };

    /// <inheritdoc />
    public async Task<TempGroupBuilderMetadataDto> GetMetadataAsync(string? invoiceTGroupCode = null)
    {
        var cf = await w4.GetCustomFieldsAsync();
        var dcf = await w4.GetDtlCustomFieldsAsync();
        var selected = new List<string>();
        if (!string.IsNullOrWhiteSpace(invoiceTGroupCode))
        {
            var fields = await w4.GetTempGroupFieldsAsync(invoiceTGroupCode);
            selected = fields.Select(f => f.DBFieldName).ToList();
        }
        return new TempGroupBuilderMetadataDto
        {
            SellerFields = DefaultSellerFields,
            BuyerFields = DefaultBuyerFields,
            InvoiceCustomFields = cf,
            InvoiceDtlCustomFields = dcf,
            SelectedFieldNames = selected
        };
    }

    /// <inheritdoc />
    public async Task<(bool ok, string msg, InvoiceTempGroup? item, List<InvoiceTempGroupField> fields)> SaveGroupWithFieldsAsync(InvoiceTempGroupReq req, bool isUpdate, string actor = "admin")
    {
        if (!isUpdate)
        {
            var (ok, msg, created) = await w4.CreateTempGroupImportAsync(req, actor);
            var fields = created != null ? await w4.GetTempGroupFieldsAsync(created.InvoiceTGroupCode) : new List<InvoiceTempGroupField>();
            return (ok, msg, created, fields);
        }

        var code = (req.InvoiceTGroupCode ?? "").Trim();
        var (okUpd, msgUpd, updated) = await w4.UpdateTempGroupAsync(code, new InvoiceTempGroupPatch
        {
            InvoiceTGroupName = req.InvoiceTGroupName,
            MST = req.MST,
            VATType = req.VATType,
            SpecPrdType = req.SpecPrdType,
            FilePathThumbnail = req.FilePathThumbnail,
            InvoiceTGroupBody = req.InvoiceTGroupBody,
            FlagActive = req.FlagActive
        }, actor);

        if (!okUpd || updated == null)
            return (false, msgUpd, null, new List<InvoiceTempGroupField>());

        if (req.Fields != null)
        {
            var oldFields = await db.InvoiceTempGroupFields.Where(f => f.InvoiceTGroupCode == code).ToListAsync();
            db.InvoiceTempGroupFields.RemoveRange(oldFields);
            foreach (var f in req.Fields.Where(x => !string.IsNullOrWhiteSpace(x.DBFieldName)))
            {
                db.InvoiceTempGroupFields.Add(new InvoiceTempGroupField
                {
                    InvoiceTGroupCode = code,
                    DBFieldName = f.DBFieldName.Trim(),
                    TCFType = string.IsNullOrWhiteSpace(f.TCFType) ? "Master" : f.TCFType.Trim(),
                    LogLUDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"),
                    LogLUBy = actor
                });
            }
            await db.SaveChangesAsync();
        }

        var savedFields = await w4.GetTempGroupFieldsAsync(code);
        return (true, $"Đã cập nhật nhóm mẫu '{code}' ({savedFields.Count} trường tùy chỉnh).", updated, savedFields);
    }
}
