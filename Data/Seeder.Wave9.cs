using Microsoft.EntityFrameworkCore;
using MiniTVAN.Models;

namespace MiniTVAN.Data;

/// <summary>
/// Phần mở rộng Seeder nạp dữ liệu mẫu doanh nghiệp Việt Nam phong phú và các bảng Wave 9
/// (CKFinder MediaAssets, EmailTemplateDesigns, InvoiceCellTemplates, 8+ NNT, 12+ Khách hàng, 15+ Hàng hóa, 12+ Hóa đơn đa dòng).
/// Đảm bảo idempotent tuyệt đối trên cả Neon PostgreSQL (schema minitvan) và SQLite.
/// </summary>
public static partial class Seeder
{
    private static async Task SeedWave9Async(AppDbContext db)
    {
        await MigrateSqliteWave9Async(db);
        await MigratePostgresWave9Async(db);

        // 1. Seed kho tài nguyên CKFinder (MediaAssets)
        if (!await db.MediaAssets.AnyAsync())
        {
            db.MediaAssets.AddRange(
                new MediaAsset
                {
                    FileCode = "LOGO_DONGDO_01", FileName = "logo-dongdo-auto.png", Folder = "Logos",
                    ContentType = "image/png", SizeBytes = 42810, PublicUrl = "/uploads/logos/logo-dongdo-auto.png",
                    Description = "Logo chính thức Công ty CP Ô tô Đông Đô (Header Hóa đơn GTGT)", UploadedBy = "seed"
                },
                new MediaAsset
                {
                    FileCode = "LOGO_QINVOICE_01", FileName = "logo-qinvoice-tvan.svg", Folder = "Logos",
                    ContentType = "image/svg+xml", SizeBytes = 12400, PublicUrl = "/uploads/logos/logo-qinvoice-tvan.svg",
                    Description = "Biểu tượng thương hiệu Q-Invoice TVAN Enterprise", UploadedBy = "seed"
                },
                new MediaAsset
                {
                    FileCode = "TPL_BG_TT78_A4", FileName = "khung-hoa-don-tt78-a4.png", Folder = "Templates",
                    ContentType = "image/png", SizeBytes = 184200, PublicUrl = "/uploads/templates/khung-hoa-don-tt78-a4.png",
                    Description = "Hình nền hoa văn trống đồng khổ A4 chuẩn Nghị định 123/TT78", UploadedBy = "seed"
                },
                new MediaAsset
                {
                    FileCode = "TPL_BG_X20_EN", FileName = "khung-song-ngu-x20.png", Folder = "Templates",
                    ContentType = "image/png", SizeBytes = 165900, PublicUrl = "/uploads/templates/khung-song-ngu-x20.png",
                    Description = "Hình nền mẫu hóa đơn song ngữ Việt - Anh X20", UploadedBy = "seed"
                },
                new MediaAsset
                {
                    FileCode = "CERT_VNPT_CA_01", FileName = "chung-thu-so-0101243150.cer", Folder = "Certificates",
                    ContentType = "application/x-x509-ca-cert", SizeBytes = 4096, PublicUrl = "/uploads/certificates/0101243150.cer",
                    Description = "Chứng thư số công khai VNPT-CA MST 0101243150", UploadedBy = "seed"
                },
                new MediaAsset
                {
                    FileCode = "DOC_HD_SD_TVAN", FileName = "huong-dan-ket-noi-tvan-cqt.pdf", Folder = "Attachments",
                    ContentType = "application/pdf", SizeBytes = 842100, PublicUrl = "/uploads/attachments/huong-dan-tvan.pdf",
                    Description = "Tài liệu hướng dẫn truyền nhận thông điệp XML chuẩn Tổng cục Thuế", UploadedBy = "seed"
                }
            );
            await db.SaveChangesAsync();
        }

        // 2. Seed 3 mẫu Email thiết kế song ngữ (Email-INVOICE.ISSUE., Email-INVOICE.DELETE, Email-INVOICE.DELETE(2))
        if (!await db.EmailTemplateDesigns.AnyAsync())
        {
            db.EmailTemplateDesigns.AddRange(
                new EmailTemplateDesign
                {
                    TemplateCode = "EMAIL_INVOICE_ISSUE",
                    TemplateName = "Hướng dẫn nhận Hóa đơn điện tử / Xác thực (Issue)",
                    Category = "ISSUE",
                    SourceFile = "Docs/Design/EmailTemplate/Email-INVOICE.ISSUE..cshtml",
                    Subject = "HƯỚNG DẪN NHẬN HÓA ĐƠN ĐIỆN TỬ / HÓA ĐƠN XÁC THỰC",
                    HtmlBodyVi = @"<h3 style=""color:#1d4ed8;text-transform:uppercase;text-align:center"">HƯỚNG DẪN NHẬN HÓA ĐƠN ĐIỆN TỬ / HÓA ĐƠN XÁC THỰC</h3>
<p>Kính gửi: Quý <b>{{CompanyName}}</b> (MST: {{MST}})</p>
<p>Quý khách vui lòng xem và tải hóa đơn điện tử tại <a href=""{{PortalUrl}}"">{{PortalUrl}}</a> với thông tin:</p>
<ul>
  <li>Mẫu số: <b>{{FormNo}}</b> · Ký hiệu: <b>{{Symbol}}</b> · Số hóa đơn: <b>{{InvoiceNo}}</b></li>
  <li>Ngày hóa đơn: <b>{{InvoiceDate}}</b> · Mã tra cứu CQT: <b>{{LookupCode}}</b></li>
</ul>
<p>Hóa đơn điện tử này đã được ký số hợp pháp và truyền nhận qua Tổ chức T-VAN tới Cơ quan Thuế.</p>
<p>Liên hệ hỗ trợ XHĐ: <b>{{ContactName}}</b> — ĐT: {{ContactPhone}} — Email: {{ContactEmail}}</p>",
                    HtmlBodyEn = @"<p><b>Dear Valued Customer ({{CompanyName}}),</b></p>
<p>Please view and download your official e-invoice at <a href=""{{PortalUrl}}"">{{PortalUrl}}</a>:</p>
<p>Form: <b>{{FormNo}}</b> | Serial: <b>{{Symbol}}</b> | Invoice No: <b>{{InvoiceNo}}</b> | Date: <b>{{InvoiceDate}}</b> | Lookup Code: <b>{{LookupCode}}</b></p>",
                    FlagActive = "1",
                    UpdatedBy = "seed"
                },
                new EmailTemplateDesign
                {
                    TemplateCode = "EMAIL_INVOICE_DELETE",
                    TemplateName = "Thông báo Xóa bỏ Hóa đơn điện tử (Thay thế)",
                    Category = "DELETE",
                    SourceFile = "Docs/Design/EmailTemplate/Email-INVOICE.DELETE.cshtml",
                    Subject = "THÔNG BÁO VỀ VIỆC XÓA HÓA ĐƠN ĐIỆN TỬ",
                    HtmlBodyVi = @"<h3 style=""color:#dc2626;text-transform:uppercase;text-align:center"">THÔNG BÁO VỀ VIỆC XÓA HÓA ĐƠN ĐIỆN TỬ</h3>
<p>Kính gửi: Quý <b>{{CompanyName}}</b></p>
<p>Hóa đơn điện tử của Quý khách đã được xóa bỏ (lập hóa đơn thay thế) với thông tin:</p>
<ul>
  <li>Mẫu số: <b>{{FormNo}}</b> · Ký hiệu: <b>{{Symbol}}</b> · Số hóa đơn: <b>{{InvoiceNo}}</b></li>
  <li>Ngày hóa đơn: <b>{{InvoiceDate}}</b> · Mã tra cứu: <b>{{LookupCode}}</b> · Ngày xóa: <b>{{DeletedDate}}</b></li>
</ul>
<p>Tra cứu trạng thái tại: <a href=""{{PortalUrl}}"">{{PortalUrl}}</a> · Liên hệ: <b>{{ContactName}}</b> ({{ContactPhone}})</p>",
                    HtmlBodyEn = @"<p><b>Dear Valued Customer,</b></p>
<p>Your e-invoice (Form <b>{{FormNo}}</b>, Serial <b>{{Symbol}}</b>, No <b>{{InvoiceNo}}</b>, Date <b>{{InvoiceDate}}</b>, Lookup Code <b>{{LookupCode}}</b>) was cancelled/deleted on <b>{{DeletedDate}}</b>.</p>",
                    FlagActive = "1",
                    UpdatedBy = "seed"
                },
                new EmailTemplateDesign
                {
                    TemplateCode = "EMAIL_INVOICE_DELETE_2",
                    TemplateName = "Thông báo Thu hồi / Hủy Hóa đơn điện tử (Revoke)",
                    Category = "REVOKE",
                    SourceFile = "Docs/Design/EmailTemplate/Email-INVOICE.DELETE(2).cshtml",
                    Subject = "THÔNG BÁO THU HỒI / XÓA HÓA ĐƠN ĐIỆN TỬ",
                    HtmlBodyVi = @"<h3 style=""color:#b45309;text-transform:uppercase;text-align:center"">THÔNG BÁO VỀ VIỆC THU HỒI / XÓA HÓA ĐƠN ĐIỆN TỬ</h3>
<p>Kính gửi: Quý <b>{{CompanyName}}</b></p>
<p>Hóa đơn điện tử của Quý khách đã được thu hồi/xóa bỏ trên hệ thống Q-Invoice T-VAN:</p>
<ul>
  <li>Mẫu số: <b>{{FormNo}}</b> · Ký hiệu: <b>{{Symbol}}</b> · Số hóa đơn: <b>{{InvoiceNo}}</b></li>
  <li>Ngày hóa đơn: <b>{{InvoiceDate}}</b> · Mã tra cứu: <b>{{LookupCode}}</b> · Ngày thu hồi: <b>{{DeletedDate}}</b></li>
</ul>
<p>Liên hệ bộ phận kế toán: <b>{{ContactName}}</b> ({{ContactPhone}} — {{ContactEmail}})</p>",
                    HtmlBodyEn = @"<p><b>Dear Valued Customer,</b></p>
<p>Your e-invoice <b>{{Symbol}}-{{InvoiceNo}}</b> (Lookup Code <b>{{LookupCode}}</b>) has been revoked/deleted on <b>{{DeletedDate}}</b>.</p>",
                    FlagActive = "1",
                    UpdatedBy = "seed"
                }
            );
            await db.SaveChangesAsync();
        }

        // 3. Seed 11 cấu hình ô lưới chi tiết hóa đơn (Templates/TD_*.cshtml)
        if (!await db.InvoiceCellTemplates.AnyAsync())
        {
            db.InvoiceCellTemplates.AddRange(
                new InvoiceCellTemplate { TemplateKey = "TD_STT", DisplayName = "Số thứ tự (STT)", FieldBinding = "Stt", ControlType = "READONLY", CssClass = "cell-50 center", DisplayOrder = 1, Support1Vat = true, SupportNvat = true, SampleHtml = "<td class=\"cell-50 center\">1</td>", Description = "Hiển thị số thứ tự dòng hàng hóa tự động" },
                new InvoiceCellTemplate { TemplateKey = "TD_ColumnDelete", DisplayName = "Nút Xóa dòng", FieldBinding = "ActionDelete", ControlType = "BUTTON", CssClass = "cell-50 center", DisplayOrder = 2, Support1Vat = true, SupportNvat = true, SampleHtml = "<td class=\"cell-50 center\"><button class=\"btn danger xs\">×</button></td>", Description = "Xóa dòng chi tiết khỏi lưới hóa đơn" },
                new InvoiceCellTemplate { TemplateKey = "TD_InvoiceDtlType", DisplayName = "Tính chất dòng hàng", FieldBinding = "InvoiceDtlType", ControlType = "SELECT", CssClass = "cell-120", DisplayOrder = 3, Support1Vat = true, SupportNvat = true, SampleHtml = "<select><option>GOODS</option><option>PROMOTION</option><option>DISCOUNT</option><option>NOTES</option><option>PHI</option></select>", Description = "Hàng hóa, Khuyến mại, Chiết khấu, Ghi chú, Phí khác" },
                new InvoiceCellTemplate { TemplateKey = "TD_ProductID", DisplayName = "Mã định danh / Số khung", FieldBinding = "ProductId", ControlType = "TEXT", CssClass = "cell-150", DisplayOrder = 4, Support1Vat = false, SupportNvat = true, SampleHtml = "<textarea name=\"ProductID\">OTO-SD-2026</textarea>", Description = "Mã ProductID / Số khung / Số máy đặc thù ngành ô tô & điện máy" },
                new InvoiceCellTemplate { TemplateKey = "TD_SpecName", DisplayName = "Tên hàng hóa, dịch vụ (SpecName)", FieldBinding = "SpecName", ControlType = "TEXT", CssClass = "cell-300", DisplayOrder = 5, Support1Vat = true, SupportNvat = true, SampleHtml = "<textarea name=\"SpecName\">Dịch vụ phần mềm Q-Invoice</textarea>", Description = "Ô nhập & tự tìm kiếm tên hàng hóa theo SpecCode" },
                new InvoiceCellTemplate { TemplateKey = "TD_SpecName_ProductID", DisplayName = "Tên hàng hóa kèm ProductID", FieldBinding = "SpecName+ProductId", ControlType = "TEXT", CssClass = "cell-300", DisplayOrder = 6, Support1Vat = true, SupportNvat = true, SampleHtml = "<textarea name=\"SpecName\">Xe ô tô Sedan 1.5AT</textarea>", Description = "Kết hợp chọn SpecCode và đồng bộ tự động mã ProductID" },
                new InvoiceCellTemplate { TemplateKey = "TD_UnitName", DisplayName = "Đơn vị tính", FieldBinding = "UnitName", ControlType = "TEXT", CssClass = "cell-100 center", DisplayOrder = 7, Support1Vat = true, SupportNvat = true, SampleHtml = "<input name=\"UnitName\" value=\"Chiếc\" />", Description = "Đơn vị tính hàng hóa/dịch vụ" },
                new InvoiceCellTemplate { TemplateKey = "TD_VATRateCode", DisplayName = "Thuế suất GTGT (NVAT)", FieldBinding = "VatRateCode", ControlType = "SELECT", CssClass = "cell-120", DisplayOrder = 8, Support1Vat = false, SupportNvat = true, SampleHtml = "<select><option>10%</option><option>8%</option><option>5%</option><option>0%</option><option>KCT</option><option>KKKNT</option></select>", Description = "Chọn thuế suất riêng cho từng dòng trong hóa đơn NVAT" },
                new InvoiceCellTemplate { TemplateKey = "TD_Qty", DisplayName = "Số lượng", FieldBinding = "Qty", ControlType = "NUMBER", CssClass = "cell-100 right", DecimalScale = 2, DisplayOrder = 9, Support1Vat = true, SupportNvat = true, SampleHtml = "<input type=\"number\" step=\"0.01\" value=\"1.00\" />", Description = "Số lượng hàng hóa tự tính thành tiền khi thay đổi" },
                new InvoiceCellTemplate { TemplateKey = "TD_RealNumber", DisplayName = "Trường số thực (Đơn giá / Tiền)", FieldBinding = "UnitPrice|ValInvoice|ValTax", ControlType = "REALNUMBER", CssClass = "cell-150 right", DecimalScale = 0, DisplayOrder = 10, Support1Vat = true, SupportNvat = true, SampleHtml = "<input type=\"number\" class=\"right\" value=\"1000000\" />", Description = "Định dạng số thực theo Mst_ColumnConfig & FlagStyleComma" },
                new InvoiceCellTemplate { TemplateKey = "TD_Text", DisplayName = "Trường động văn bản (DCF1..5)", FieldBinding = "InvoiceDcf1..5", ControlType = "TEXT", CssClass = "cell-150", DisplayOrder = 11, Support1Vat = true, SupportNvat = true, SampleHtml = "<input name=\"InvoiceDcf1\" placeholder=\"Số lô / Hạn dùng\" />", Description = "Render cột mở rộng động STATIC hoặc DYNAMIC theo mẫu thiết kế" }
            );
            await db.SaveChangesAsync();
        }

        // 4. Làm giàu dữ liệu doanh nghiệp Việt Nam idempotent (8+ NNT, 12+ KH, 15+ HH, 12+ Hóa đơn đa dòng)
        await SeedRichEnterpriseDataAsync(db);
    }

    private static async Task SeedRichEnterpriseDataAsync(AppDbContext db)
    {
        // 4.1 Bổ sung 6+ Người nộp thuế (NNT) Việt Nam chuẩn MST -> Tổng >= 8 NNT
        var extraNnts = new[]
        {
            new Nnt { Mst = "0106888999", Name = "Công ty CP Giải pháp Công nghệ Sao Việt", ShortName = "SAOVIET_TECH", Address = "Tầng 12, Tòa nhà Keangnam, Nam Từ Liêm, Hà Nội", Email = "ketoan@saoviettech.vn", RegStatus = RegStatus.Registered, RegisteredAt = DateTime.UtcNow.AddDays(-60), PresentBy = "Trần Quốc Bảo", NntPosition = "Giám đốc", ProvinceCode = "01", DistrictCode = "0119", GovTaxId = "10100", NntPhone = "02438889999", RegisterStatus = NntRegisterStatuses.Approve, TctStatus = "1", AccNo = "102200334455", BankName = "BIDV - CN Cầu Giấy", CaNumber = "54010099887766554433221100AA", CaOrg = "Viettel-CA", CaEffDTimeUtcStart = "2025-03-01 00:00:00", CaEffDTimeUtcEnd = "2028-03-01 00:00:00", DlCode = "VINATVAN", PackageCode = "TVAN_5000", NntType = "DN", QtyLicense = 10, FlagActive = "1" },
            new Nnt { Mst = "0309112233", Name = "Công ty TNHH Logistics Tân Cảng Phương Nam", ShortName = "PHUONGNAM_LOG", Address = "Số 72 Lê Thánh Tôn, Quận 1, TP. Hồ Chí Minh", Email = "finance@phuongnamlog.vn", RegStatus = RegStatus.Registered, RegisteredAt = DateTime.UtcNow.AddDays(-45), PresentBy = "Võ Thị Thanh Thảo", NntPosition = "Tổng Giám đốc", ProvinceCode = "79", DistrictCode = "7901", GovTaxId = "70100", NntPhone = "02839112233", RegisterStatus = NntRegisterStatuses.Approve, TctStatus = "1", AccNo = "0071005566778", BankName = "Vietcombank - CN TP.HCM", CaNumber = "54020011223344556677889900BB", CaOrg = "BKAV-CA", CaEffDTimeUtcStart = "2025-02-15 00:00:00", CaEffDTimeUtcEnd = "2028-02-15 00:00:00", DlCode = "VINATVAN", PackageCode = "TVAN_1000", NntType = "DN", QtyLicense = 4, FlagActive = "1" },
            new Nnt { Mst = "0401556677", Name = "Công ty CP Dược phẩm Miền Trung Danapharm", ShortName = "DANAPHARM", Address = "158 Nguyễn Văn Linh, Hải Châu, TP. Đà Nẵng", Email = "tckt@danapharm.vn", RegStatus = RegStatus.Registered, RegisteredAt = DateTime.UtcNow.AddDays(-35), PresentBy = "Nguyễn Hữu Phước", NntPosition = "Giám đốc tài chính", ProvinceCode = "48", DistrictCode = "4801", GovTaxId = "40100", NntPhone = "02363556677", RegisterStatus = NntRegisterStatuses.Approve, TctStatus = "1", AccNo = "0041009988771", BankName = "VietinBank - CN Đà Nẵng", CaNumber = "54030055667788990011223344CC", CaOrg = "VNPT-CA", CaEffDTimeUtcStart = "2025-05-01 00:00:00", CaEffDTimeUtcEnd = "2028-05-01 00:00:00", DlCode = "VINATVAN", PackageCode = "TVAN_1000", NntType = "DN", QtyLicense = 3, FlagActive = "1" },
            new Nnt { Mst = "3600445566", Name = "Công ty TNHH Thép & Cơ khí Biên Hòa", ShortName = "BIENHOA_STEEL", Address = "KCN Amata, TP. Biên Hòa, Đồng Nai", Email = "hoadon@bienhoasteel.vn", RegStatus = RegStatus.Registered, RegisteredAt = DateTime.UtcNow.AddDays(-25), PresentBy = "Đặng Văn Hùng", NntPosition = "Giám đốc", ProvinceCode = "79", DistrictCode = "7903", GovTaxId = "70100", NntPhone = "02513445566", RegisterStatus = NntRegisterStatuses.Approve, TctStatus = "1", AccNo = "1902233445566", BankName = "Techcombank - CN Đồng Nai", CaNumber = "54040022334455667788990011DD", CaOrg = "FPT-CA", CaEffDTimeUtcStart = "2025-06-01 00:00:00", CaEffDTimeUtcEnd = "2028-06-01 00:00:00", DlCode = "VINATVAN", PackageCode = "TVAN_5000", NntType = "DN", QtyLicense = 6, FlagActive = "1" },
            new Nnt { Mst = "0201778899", Name = "Công ty CP Thương mại Cảng Hải Phòng", ShortName = "HAIPHONG_PORT", Address = "Số 8 Hoàng Diệu, Hồng Bàng, TP. Hải Phòng", Email = "ketoan@haiphongport.vn", RegStatus = RegStatus.Registered, RegisteredAt = DateTime.UtcNow.AddDays(-20), PresentBy = "Phạm Anh Tuấn", NntPosition = "Phó Tổng Giám đốc", ProvinceCode = "31", DistrictCode = "3101", GovTaxId = "30100", NntPhone = "02253778899", RegisterStatus = NntRegisterStatuses.Approve, TctStatus = "1", AccNo = "110000778899", BankName = "ACB - CN Hải Phòng", CaNumber = "54050033445566778899001122EE", CaOrg = "MISA-CA", CaEffDTimeUtcStart = "2025-07-01 00:00:00", CaEffDTimeUtcEnd = "2028-07-01 00:00:00", DlCode = "VINATVAN", PackageCode = "TVAN_1000", NntType = "DN", QtyLicense = 2, FlagActive = "1" },
            new Nnt { Mst = "1801334455", Name = "Công ty TNHH Nông sản Xuất khẩu Tây Đô", ShortName = "TAYDO_AGRI", Address = "Số 55 Hòa Bình, Ninh Kiều, TP. Cần Thơ", Email = "contact@taydoagri.vn", RegStatus = RegStatus.None, PresentBy = "Huỳnh Minh Khang", NntPosition = "Giám đốc", ProvinceCode = "92", DistrictCode = "9201", GovTaxId = "90100", NntPhone = "02923334455", RegisterStatus = NntRegisterStatuses.Pending, DlCode = "VINATVAN", PackageCode = "TVAN_300", NntType = "DN", QtyLicense = 1, FlagActive = "1" }
        };

        var existingMsts = new HashSet<string>(await db.Nnts.Select(n => n.Mst).ToListAsync(), StringComparer.OrdinalIgnoreCase);
        var addedNnts = false;
        foreach (var n in extraNnts)
        {
            if (!existingMsts.Contains(n.Mst))
            {
                db.Nnts.Add(n);
                addedNnts = true;
            }
        }
        if (addedNnts) await db.SaveChangesAsync();

        var allNnts = await db.Nnts.ToListAsync();
        var primaryNnt = allNnts.FirstOrDefault(n => n.Mst == "0101243150") ?? allNnts.FirstOrDefault();

        // 4.2 Bổ sung Chứng thư số (NntCks) cho các NNT đã đăng ký
        var existingCksCa = new HashSet<string>(await db.NntCks.Select(c => c.CaNumber).ToListAsync(), StringComparer.OrdinalIgnoreCase);
        var addedCks = false;
        foreach (var n in allNnts.Where(x => !string.IsNullOrWhiteSpace(x.CaNumber)))
        {
            if (!existingCksCa.Contains(n.CaNumber!))
            {
                db.NntCks.Add(new NntCks
                {
                    NntId = n.Id,
                    CaNumber = n.CaNumber!,
                    CaOrg = n.CaOrg ?? "VNPT-CA",
                    Subject = $"CN={n.Name}, MST={n.Mst}",
                    CaEffDTimeUtcStart = n.CaEffDTimeUtcStart ?? "2025-01-01 00:00:00",
                    CaEffDTimeUtcEnd = n.CaEffDTimeUtcEnd ?? "2028-01-01 00:00:00",
                    CtsPath = $"cert/{n.Mst}.pfx",
                    FlagActive = "1"
                });
                addedCks = true;
            }
        }
        if (addedCks) await db.SaveChangesAsync();

        // 4.3 Bổ sung Danh bạ Khách hàng (CustomerNnts) -> >= 12 Khách hàng
        if (primaryNnt != null)
        {
            var existingCusCodes = new HashSet<string>(await db.CustomerNnts.Select(c => c.CustomerNntCode).ToListAsync(), StringComparer.OrdinalIgnoreCase);
            var extraCustomers = new[]
            {
                new CustomerNnt { NntId = primaryNnt.Id, Mst = primaryNnt.Mst, CustomerNntCode = "KH003", CustomerMst = "0106888999", CustomerNntName = "Công ty CP Giải pháp Công nghệ Sao Việt", CustomerNntType = "DN", CustomerNntAddress = "Tòa nhà Keangnam, Nam Từ Liêm, Hà Nội", CustomerNntEmail = "ketoan@saoviettech.vn", CustomerNntPhone = "02438889999", ContactName = "Trần Quốc Bảo", ProvinceCode = "01", ProvinceName = "TP. Hà Nội", AccNo = "102200334455", BankName = "BIDV Cầu Giấy", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
                new CustomerNnt { NntId = primaryNnt.Id, Mst = primaryNnt.Mst, CustomerNntCode = "KH004", CustomerMst = "0309112233", CustomerNntName = "Công ty TNHH Logistics Tân Cảng Phương Nam", CustomerNntType = "DN", CustomerNntAddress = "72 Lê Thánh Tôn, Q.1, TP.HCM", CustomerNntEmail = "finance@phuongnamlog.vn", CustomerNntPhone = "02839112233", ContactName = "Võ Thị Thanh Thảo", ProvinceCode = "79", ProvinceName = "TP. Hồ Chí Minh", AccNo = "0071005566778", BankName = "Vietcombank TP.HCM", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
                new CustomerNnt { NntId = primaryNnt.Id, Mst = primaryNnt.Mst, CustomerNntCode = "KH005", CustomerMst = "0401556677", CustomerNntName = "Công ty CP Dược phẩm Miền Trung Danapharm", CustomerNntType = "DN", CustomerNntAddress = "158 Nguyễn Văn Linh, Hải Châu, Đà Nẵng", CustomerNntEmail = "tckt@danapharm.vn", CustomerNntPhone = "02363556677", ContactName = "Nguyễn Hữu Phước", ProvinceCode = "48", ProvinceName = "TP. Đà Nẵng", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
                new CustomerNnt { NntId = primaryNnt.Id, Mst = primaryNnt.Mst, CustomerNntCode = "KH006", CustomerMst = "3600445566", CustomerNntName = "Công ty TNHH Thép & Cơ khí Biên Hòa", CustomerNntType = "DN", CustomerNntAddress = "KCN Amata, Biên Hòa, Đồng Nai", CustomerNntEmail = "hoadon@bienhoasteel.vn", CustomerNntPhone = "02513445566", ContactName = "Đặng Văn Hùng", ProvinceCode = "79", ProvinceName = "TP. Hồ Chí Minh", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
                new CustomerNnt { NntId = primaryNnt.Id, Mst = primaryNnt.Mst, CustomerNntCode = "KH007", CustomerMst = "0201778899", CustomerNntName = "Công ty CP Thương mại Cảng Hải Phòng", CustomerNntType = "DN", CustomerNntAddress = "Số 8 Hoàng Diệu, Hồng Bàng, Hải Phòng", CustomerNntEmail = "ketoan@haiphongport.vn", CustomerNntPhone = "02253778899", ContactName = "Phạm Anh Tuấn", ProvinceCode = "31", ProvinceName = "TP. Hải Phòng", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
                new CustomerNnt { NntId = primaryNnt.Id, Mst = primaryNnt.Mst, CustomerNntCode = "KH008", CustomerMst = "1801334455", CustomerNntName = "Công ty TNHH Nông sản Xuất khẩu Tây Đô", CustomerNntType = "DN", CustomerNntAddress = "55 Hòa Bình, Ninh Kiều, Cần Thơ", CustomerNntEmail = "contact@taydoagri.vn", CustomerNntPhone = "02923334455", ContactName = "Huỳnh Minh Khang", ProvinceCode = "92", ProvinceName = "TP. Cần Thơ", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
                new CustomerNnt { NntId = primaryNnt.Id, Mst = primaryNnt.Mst, CustomerNntCode = "KH009", CustomerMst = "0105998877", CustomerNntName = "Tập đoàn Viễn thông & Hạ tầng Số Việt", CustomerNntType = "DN", CustomerNntAddress = "88 Láng Hạ, Đống Đa, Hà Nội", CustomerNntEmail = "ap@hatangsoviet.vn", CustomerNntPhone = "02435558899", ContactName = "Lý Minh Tâm", ProvinceCode = "01", ProvinceName = "TP. Hà Nội", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
                new CustomerNnt { NntId = primaryNnt.Id, Mst = primaryNnt.Mst, CustomerNntCode = "KH010", CustomerMst = "0314667788", CustomerNntName = "Công ty TNHH Siêu thị Điện máy Gia Khang", CustomerNntType = "DN", CustomerNntAddress = "310 Cộng Hòa, Tân Bình, TP.HCM", CustomerNntEmail = "ketoan@giakhang.vn", CustomerNntPhone = "02838112244", ContactName = "Trương Gia Khang", ProvinceCode = "79", ProvinceName = "TP. Hồ Chí Minh", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
                new CustomerNnt { NntId = primaryNnt.Id, Mst = primaryNnt.Mst, CustomerNntCode = "KH011", CustomerMst = "0108112200", CustomerNntName = "Bệnh viện Đa khoa Quốc tế Hồng Ngọc", CustomerNntType = "TOCHUC", CustomerNntAddress = "55 Yên Ninh, Ba Đình, Hà Nội", CustomerNntEmail = "taichinh@hongngochospital.vn", CustomerNntPhone = "02439275568", ContactName = "Nguyễn Lan Phương", ProvinceCode = "01", ProvinceName = "TP. Hà Nội", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
                new CustomerNnt { NntId = primaryNnt.Id, Mst = primaryNnt.Mst, CustomerNntCode = "KH012", CustomerMst = "", CustomerNntName = "Khách lẻ - Nguyễn Đức Mạnh", CustomerNntType = "CN", CustomerNntAddress = "14 Trần Hưng Đạo, Hoàn Kiếm, Hà Nội", CustomerNntEmail = "ducmanh.ng@gmail.com", CustomerNntPhone = "0913456789", ContactName = "Nguyễn Đức Mạnh", ProvinceCode = "01", ProvinceName = "TP. Hà Nội", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow }
            };
            var addedCus = false;
            foreach (var c in extraCustomers)
            {
                if (!existingCusCodes.Contains(c.CustomerNntCode))
                {
                    db.CustomerNnts.Add(c);
                    addedCus = true;
                }
            }
            if (addedCus) await db.SaveChangesAsync();
        }

        // 4.4 Bổ sung Danh mục Hàng hóa / Dịch vụ (PrdProductIds) -> >= 15 mặt hàng
        var existingProdIds = new HashSet<string>(await db.PrdProductIds.Select(p => p.ProductId).ToListAsync(), StringComparer.OrdinalIgnoreCase);
        var extraProducts = new[]
        {
            new PrdProductId { ProductId = "OTO-SUV-2026-001", NetworkProductIdCode = "NET-OTO-003", SpecCode = "CAR-SUV", MsSpecName = "Xe ô tô SUV 7 chỗ Turbo 2.0AT", PrdCustomFieldCode = "AUTO", LotNo = "LOT-2026-03", WarrantyDuration = 60, ProductIdStatus = "ACTIVE", CustomField1 = "ENG-SUV-778811", CustomField2 = "920000000", MspUnitCode = "CHIEC", MspUnitName = "Chiếc", MsCustomField1 = "Đông Đô Auto", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
            new PrdProductId { ProductId = "OTO-EV-2026-001", NetworkProductIdCode = "NET-OTO-004", SpecCode = "CAR-EV", MsSpecName = "Xe ô tô điện đô thị EV-Compact", PrdCustomFieldCode = "AUTO", LotNo = "LOT-2026-04", WarrantyDuration = 72, ProductIdStatus = "ACTIVE", CustomField1 = "BAT-EV-990011", CustomField2 = "640000000", MspUnitCode = "CHIEC", MspUnitName = "Chiếc", MsCustomField1 = "Đông Đô Auto", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
            new PrdProductId { ProductId = "PK-BD-20000KM", NetworkProductIdCode = "NET-PK-001", SpecCode = "SVC-BD20K", MsSpecName = "Gói bảo dưỡng định kỳ 20.000 km", PrdCustomFieldCode = "SVC", LotNo = "SVC-2026", WarrantyDuration = 6, ProductIdStatus = "ACTIVE", CustomField1 = "SVC-20K", CustomField2 = "4500000", MspUnitCode = "GOI", MspUnitName = "Gói", MsCustomField1 = "Xưởng DV Đông Đô", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
            new PrdProductId { ProductId = "PK-LOP-MICHELIN", NetworkProductIdCode = "NET-PK-002", SpecCode = "PART-TIRE", MsSpecName = "Lốp ô tô Michelin Primacy 4 215/55R17", PrdCustomFieldCode = "PART", LotNo = "TIRE-2026", WarrantyDuration = 24, ProductIdStatus = "ACTIVE", CustomField1 = "MICH-215", CustomField2 = "3450000", MspUnitCode = "CHIEC", MspUnitName = "Chiếc", MsCustomField1 = "Michelin", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
            new PrdProductId { ProductId = "PK-ACQUY-GS", NetworkProductIdCode = "NET-PK-003", SpecCode = "PART-BAT", MsSpecName = "Ắc quy khô GS MF 60Ah 12V", PrdCustomFieldCode = "PART", LotNo = "BAT-2026", WarrantyDuration = 12, ProductIdStatus = "ACTIVE", CustomField1 = "GS-60AH", CustomField2 = "1850000", MspUnitCode = "BINH", MspUnitName = "Bình", MsCustomField1 = "GS Battery", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
            new PrdProductId { ProductId = "TVAN-LIC-300", NetworkProductIdCode = "NET-TVAN-300", SpecCode = "DV-TVAN-300", MsSpecName = "Gói dịch vụ hóa đơn điện tử 300 số", PrdCustomFieldCode = "SOFT", LotNo = "LIC-2026", WarrantyDuration = 12, ProductIdStatus = "ACTIVE", CustomField1 = "SN-TVAN-300", CustomField2 = "690000", MspUnitCode = "GOI", MspUnitName = "Gói", MsCustomField1 = "Q-Invoice", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
            new PrdProductId { ProductId = "TVAN-LIC-5000", NetworkProductIdCode = "NET-TVAN-5000", SpecCode = "DV-TVAN-5000", MsSpecName = "Gói dịch vụ hóa đơn điện tử 5.000 số", PrdCustomFieldCode = "SOFT", LotNo = "LIC-2026", WarrantyDuration = 24, ProductIdStatus = "ACTIVE", CustomField1 = "SN-TVAN-5000", CustomField2 = "4800000", MspUnitCode = "GOI", MspUnitName = "Gói", MsCustomField1 = "Q-Invoice", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
            new PrdProductId { ProductId = "TVAN-CA-HSM-01", NetworkProductIdCode = "NET-HSM-01", SpecCode = "DV-HSM", MsSpecName = "Chứng thư số HSM ký tốc độ cao 12 tháng", PrdCustomFieldCode = "SOFT", LotNo = "HSM-2026", WarrantyDuration = 12, ProductIdStatus = "ACTIVE", CustomField1 = "HSM-12M", CustomField2 = "1800000", MspUnitCode = "GOI", MspUnitName = "Gói", MsCustomField1 = "VinaTVAN CA", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
            new PrdProductId { ProductId = "LOG-CONT-40FT", NetworkProductIdCode = "NET-LOG-01", SpecCode = "SVC-CONT40", MsSpecName = "Dịch vụ vận chuyển Container 40ft Bắc - Nam", PrdCustomFieldCode = "LOG", LotNo = "LOG-2026", WarrantyDuration = 0, ProductIdStatus = "ACTIVE", CustomField1 = "CONT40", CustomField2 = "18500000", MspUnitCode = "CHUYEN", MspUnitName = "Chuyến", MsCustomField1 = "Phương Nam Logistics", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
            new PrdProductId { ProductId = "PHARM-VITC-1000", NetworkProductIdCode = "NET-PH-01", SpecCode = "MED-VITC", MsSpecName = "Viên sủi Vitamin C 1000mg (Hộp 20 viên)", PrdCustomFieldCode = "MED", LotNo = "PH-2026-01", WarrantyDuration = 24, ProductIdStatus = "ACTIVE", CustomField1 = "VITC-1000", CustomField2 = "68000", MspUnitCode = "HOP", MspUnitName = "Hộp", MsCustomField1 = "Danapharm", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
            new PrdProductId { ProductId = "STEEL-CUON-D10", NetworkProductIdCode = "NET-ST-01", SpecCode = "MAT-STEEL", MsSpecName = "Thép cuộn xây dựng Hòa Phát D10 CB240", PrdCustomFieldCode = "MAT", LotNo = "ST-2026", WarrantyDuration = 0, ProductIdStatus = "ACTIVE", CustomField1 = "HP-D10", CustomField2 = "14200000", MspUnitCode = "TAN", MspUnitName = "Tấn", MsCustomField1 = "Biên Hòa Steel", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
            new PrdProductId { ProductId = "IT-ERP-IMPL", NetworkProductIdCode = "NET-IT-01", SpecCode = "SVC-ERP", MsSpecName = "Dịch vụ triển khai tích hợp API ERP-TVAN", PrdCustomFieldCode = "SOFT", LotNo = "IT-2026", WarrantyDuration = 12, ProductIdStatus = "ACTIVE", CustomField1 = "API-ERP", CustomField2 = "25000000", MspUnitCode = "HOPDONG", MspUnitName = "Hợp đồng", MsCustomField1 = "Sao Việt Tech", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow },
            new PrdProductId { ProductId = "FEE-DANGKIEM", NetworkProductIdCode = "NET-FEE-01", SpecCode = "PHI-DK", MsSpecName = "Phí hộ đăng kiểm & lệ phí đường bộ", PrdCustomFieldCode = "FEE", LotNo = "FEE-2026", WarrantyDuration = 0, ProductIdStatus = "ACTIVE", CustomField1 = "PHI-01", CustomField2 = "2400000", MspUnitCode = "LAN", MspUnitName = "Lần", MsCustomField1 = "Phí thu hộ", FlagActive = "1", LogLuBy = "seed", LogLuDTimeUtc = DateTime.UtcNow }
        };
        var addedProd = false;
        foreach (var p in extraProducts)
        {
            if (!existingProdIds.Contains(p.ProductId))
            {
                db.PrdProductIds.Add(p);
                addedProd = true;
            }
        }
        if (addedProd) await db.SaveChangesAsync();

        // 4.5 Bổ sung Dải số / Mẫu hóa đơn (TempInvoices) -> >= 6 mẫu
        if (primaryNnt != null)
        {
            var existingTpls = new HashSet<string>(await db.TempInvoices.Select(t => t.TInvoiceCode).ToListAsync(), StringComparer.OrdinalIgnoreCase);
            var nntSaoViet = allNnts.FirstOrDefault(n => n.Mst == "0106888999");
            var nntPhuongNam = allNnts.FirstOrDefault(n => n.Mst == "0309112233");
            var nntDanapharm = allNnts.FirstOrDefault(n => n.Mst == "0401556677");

            var extraTemps = new[]
            {
                new TempInvoice { NntId = primaryNnt.Id, TInvoiceCode = "MAU_NVAT_001", TInvoiceName = "Mẫu GTGT Nhiều thuế suất (NVAT)", InvoiceType = "01GTKT", FormNo = "1", Symbol = "1C26TAA", InvoiceTGroupCode = "MAUNVAT", BatchNo = "QDPH-2026-002", StartInvoiceNo = 1, EndInvoiceNo = 10000, LastInvoiceNo = 12, QtyUsed = 12, QtyRemain = 9988, FlagCqtCode = "C", FlagActive = "1", Status = "ISSUED", EffDateStart = DateTime.Today.AddMonths(-6), Mst = primaryNnt.Mst, NntName = primaryNnt.Name, NntAddress = primaryNnt.Address, CreateBy = "seed" },
                new TempInvoice { NntId = primaryNnt.Id, TInvoiceCode = "MAU_01GTKT_001", TInvoiceName = "Mẫu GTGT 1 thuế suất (1VAT)", InvoiceType = "01GTKT", FormNo = "1", Symbol = "1C26T1V", InvoiceTGroupCode = "MAU1VAT", BatchNo = "QDPH-2026-003", StartInvoiceNo = 1, EndInvoiceNo = 3000, LastInvoiceNo = 5, QtyUsed = 5, QtyRemain = 2995, FlagCqtCode = "C", FlagActive = "1", Status = "ISSUED", EffDateStart = DateTime.Today.AddMonths(-4), Mst = primaryNnt.Mst, NntName = primaryNnt.Name, NntAddress = primaryNnt.Address, CreateBy = "seed" },
                new TempInvoice { NntId = nntSaoViet?.Id ?? primaryNnt.Id, TInvoiceCode = "MAU_SV_01GTKT", TInvoiceName = "Mẫu HĐĐT Sao Việt Tech (Không mã CQT)", InvoiceType = "01GTKT", FormNo = "1", Symbol = "1K26TSV", InvoiceTGroupCode = "MAUNVAT", BatchNo = "QDPH-SV-2026", StartInvoiceNo = 1, EndInvoiceNo = 5000, LastInvoiceNo = 18, QtyUsed = 18, QtyRemain = 4982, FlagCqtCode = "K", FlagActive = "1", Status = "ISSUED", EffDateStart = DateTime.Today.AddMonths(-5), Mst = nntSaoViet?.Mst ?? primaryNnt.Mst, NntName = nntSaoViet?.Name ?? primaryNnt.Name, CreateBy = "seed" },
                new TempInvoice { NntId = nntPhuongNam?.Id ?? primaryNnt.Id, TInvoiceCode = "MAU_PN_LOG01", TInvoiceName = "Mẫu HĐĐT Logistics Phương Nam", InvoiceType = "01GTKT", FormNo = "1", Symbol = "1C26TPN", InvoiceTGroupCode = "MAU1VAT", BatchNo = "QDPH-PN-2026", StartInvoiceNo = 1, EndInvoiceNo = 2000, LastInvoiceNo = 4, QtyUsed = 4, QtyRemain = 1996, FlagCqtCode = "C", FlagActive = "1", Status = "ISSUED", EffDateStart = DateTime.Today.AddMonths(-3), Mst = nntPhuongNam?.Mst ?? primaryNnt.Mst, NntName = nntPhuongNam?.Name ?? primaryNnt.Name, CreateBy = "seed" },
                new TempInvoice { NntId = nntDanapharm?.Id ?? primaryNnt.Id, TInvoiceCode = "MAU_DP_PHARM", TInvoiceName = "Mẫu HĐĐT Dược phẩm Danapharm (5%)", InvoiceType = "01GTKT", FormNo = "1", Symbol = "1C26TDP", InvoiceTGroupCode = "MAUNVAT", BatchNo = "QDPH-DP-2026", StartInvoiceNo = 1, EndInvoiceNo = 1500, LastInvoiceNo = 0, QtyUsed = 0, QtyRemain = 1500, FlagCqtCode = "C", FlagActive = "1", Status = "DRAFT", EffDateStart = DateTime.Today, Mst = nntDanapharm?.Mst ?? primaryNnt.Mst, NntName = nntDanapharm?.Name ?? primaryNnt.Name, CreateBy = "seed" }
            };
            var addedTpl = false;
            foreach (var t in extraTemps)
            {
                if (!existingTpls.Contains(t.TInvoiceCode))
                {
                    db.TempInvoices.Add(t);
                    addedTpl = true;
                }
            }
            if (addedTpl) await db.SaveChangesAsync();
        }

        // 4.6 Bổ sung 10+ Hóa đơn điện tử đa dòng trải đều 6 tháng & các trạng thái (Draft, Sent, Accepted, Rejected, Cancelled)
        if (primaryNnt != null)
        {
            var existingInvCodes = new HashSet<string>(await db.Invoices.Where(i => i.InvoiceCode != null).Select(i => i.InvoiceCode!).ToListAsync(), StringComparer.OrdinalIgnoreCase);
            var nntSv = allNnts.FirstOrDefault(n => n.Mst == "0106888999") ?? primaryNnt;
            var nntPn = allNnts.FirstOrDefault(n => n.Mst == "0309112233") ?? primaryNnt;
            var nntDp = allNnts.FirstOrDefault(n => n.Mst == "0401556677") ?? primaryNnt;
            var nntBh = allNnts.FirstOrDefault(n => n.Mst == "3600445566") ?? primaryNnt;
            var nntHp = allNnts.FirstOrDefault(n => n.Mst == "0201778899") ?? primaryNnt;

            var seedInvoices = new List<(Invoice inv, TranMessage[] msgs)>
            {
                (
                    new Invoice
                    {
                        NntId = nntHp.Id, InvoiceCode = "INV202600004", InvoiceType = "01GTKT", TInvoiceCode = "MAU_NVAT_001", FormNo = "1", Symbol = "1C26THP", No = "00000004",
                        BuyerName = "Công ty CP Giải pháp Công nghệ Sao Việt", BuyerMst = "0106888999", BuyerAddress = "Keangnam, Nam Từ Liêm, Hà Nội", EmailSend = "ketoan@saoviettech.vn",
                        PaymentMethodCode = "CK", CurrencyCode = "VND", CurrencyRate = 1m, Amount = 924_500_000m, VatRate = 10m, ValGoodsVat10 = 924_500_000m, ValVat10 = 92_450_000m, TotalValPmt = 1_016_950_000m,
                        IssuedDate = DateTime.Today.AddMonths(-4).AddDays(-3), Status = InvoiceStatus.Accepted, TctCode = "0026082500000004", SerialNumberCa = nntHp.CaNumber, SignedDate = DateTime.UtcNow.AddMonths(-4), SentAt = DateTime.UtcNow.AddMonths(-4), CreateBy = "seed",
                        Details = new List<InvoiceDtl>
                        {
                            new() { Idx = 1, Stt = 1, InvoiceDtlType = "GOODS", ProductId = "OTO-SUV-2026-001", SpecCode = "CAR-SUV", SpecName = "Xe ô tô SUV 7 chỗ Turbo 2.0AT", UnitName = "Chiếc", Qty = 1, UnitPrice = 920_000_000m, ValInvoice = 920_000_000m, VatRateCode = "VAT10", VatRate = 10m, VatDesc = "10%", ValTax = 92_000_000m, ValAfterTax = 1_012_000_000m },
                            new() { Idx = 2, Stt = 2, InvoiceDtlType = "GOODS", ProductId = "PK-BD-20000KM", SpecCode = "SVC-BD20K", SpecName = "Gói bảo dưỡng định kỳ 20.000 km", UnitName = "Gói", Qty = 1, UnitPrice = 4_500_000m, ValInvoice = 4_500_000m, VatRateCode = "VAT10", VatRate = 10m, VatDesc = "10%", ValTax = 450_000m, ValAfterTax = 4_950_000m }
                        }
                    },
                    new[] {
                        new TranMessage { NntId = nntHp.Id, Type = MsgType.SendInvoice, Dir = MsgDir.Out, Code = "200", Text = "Gửi TĐ 200 HĐ 1C26THP-00000004 tới TCT", CreatedAt = DateTime.UtcNow.AddMonths(-4) },
                        new TranMessage { NntId = nntHp.Id, Type = MsgType.SendInvoice, Dir = MsgDir.In, Code = "202", Text = "TCT cấp mã CQT: 0026082500000004", CreatedAt = DateTime.UtcNow.AddMonths(-4) }
                    }
                ),
                (
                    new Invoice
                    {
                        NntId = nntSv.Id, InvoiceCode = "INV202600005", InvoiceType = "01GTKT", TInvoiceCode = "MAU_SV_01GTKT", FormNo = "1", Symbol = "1K26TSV", No = "00000005",
                        BuyerName = "Tập đoàn Viễn thông & Hạ tầng Số Việt", BuyerMst = "0105998877", BuyerAddress = "88 Láng Hạ, Đống Đa, Hà Nội", EmailSend = "ap@hatangsoviet.vn",
                        PaymentMethodCode = "TMCK", CurrencyCode = "VND", CurrencyRate = 1m, Amount = 29_800_000m, VatRate = 10m, ValGoodsVat10 = 25_000_000m, ValVat10 = 2_500_000m, ValGoodsVat8 = 4_800_000m, ValVat8 = 384_000m, TotalValPmt = 32_684_000m,
                        IssuedDate = DateTime.Today.AddMonths(-3).AddDays(-8), Status = InvoiceStatus.Accepted, TctCode = "0026082500000005", SerialNumberCa = nntSv.CaNumber, SignedDate = DateTime.UtcNow.AddMonths(-3), SentAt = DateTime.UtcNow.AddMonths(-3), CreateBy = "seed",
                        Details = new List<InvoiceDtl>
                        {
                            new() { Idx = 1, Stt = 1, InvoiceDtlType = "GOODS", ProductId = "IT-ERP-IMPL", SpecCode = "SVC-ERP", SpecName = "Dịch vụ triển khai tích hợp API ERP-TVAN", UnitName = "Hợp đồng", Qty = 1, UnitPrice = 25_000_000m, ValInvoice = 25_000_000m, VatRateCode = "VAT10", VatRate = 10m, VatDesc = "10%", ValTax = 2_500_000m, ValAfterTax = 27_500_000m },
                            new() { Idx = 2, Stt = 2, InvoiceDtlType = "GOODS", ProductId = "TVAN-LIC-5000", SpecCode = "DV-TVAN-5000", SpecName = "Gói dịch vụ hóa đơn điện tử 5.000 số", UnitName = "Gói", Qty = 1, UnitPrice = 4_800_000m, ValInvoice = 4_800_000m, VatRateCode = "VAT8", VatRate = 8m, VatDesc = "8%", ValTax = 384_000m, ValAfterTax = 5_184_000m }
                        }
                    },
                    new[] {
                        new TranMessage { NntId = nntSv.Id, Type = MsgType.SendInvoice, Dir = MsgDir.Out, Code = "203", Text = "Gửi dữ liệu HĐ không mã 1K26TSV-00000005", CreatedAt = DateTime.UtcNow.AddMonths(-3) },
                        new TranMessage { NntId = nntSv.Id, Type = MsgType.SendInvoice, Dir = MsgDir.In, Code = "204", Text = "TCT xác nhận tiếp nhận hợp lệ", CreatedAt = DateTime.UtcNow.AddMonths(-3) }
                    }
                ),
                (
                    new Invoice
                    {
                        NntId = nntPn.Id, InvoiceCode = "INV202600006", InvoiceType = "01GTKT", TInvoiceCode = "MAU_PN_LOG01", FormNo = "1", Symbol = "1C26TPN", No = "00000006",
                        BuyerName = "Công ty TNHH Thép & Cơ khí Biên Hòa", BuyerMst = "3600445566", BuyerAddress = "KCN Amata, Biên Hòa, Đồng Nai", EmailSend = "hoadon@bienhoasteel.vn",
                        PaymentMethodCode = "CK", CurrencyCode = "VND", CurrencyRate = 1m, Amount = 37_000_000m, VatRate = 8m, ValGoodsVat8 = 37_000_000m, ValVat8 = 2_960_000m, TotalValPmt = 39_960_000m,
                        IssuedDate = DateTime.Today.AddMonths(-2).AddDays(-5), Status = InvoiceStatus.Accepted, TctCode = "0026082500000006", SerialNumberCa = nntPn.CaNumber, SignedDate = DateTime.UtcNow.AddMonths(-2), SentAt = DateTime.UtcNow.AddMonths(-2), CreateBy = "seed",
                        Details = new List<InvoiceDtl>
                        {
                            new() { Idx = 1, Stt = 1, InvoiceDtlType = "TRANSPORT", ProductId = "LOG-CONT-40FT", SpecCode = "SVC-CONT40", SpecName = "Vận chuyển Container 40ft Cát Lái - Hải Phòng", UnitName = "Chuyến", Qty = 2, UnitPrice = 18_500_000m, ValInvoice = 37_000_000m, VatRateCode = "VAT8", VatRate = 8m, VatDesc = "8%", ValTax = 2_960_000m, ValAfterTax = 39_960_000m }
                        }
                    },
                    new[] {
                        new TranMessage { NntId = nntPn.Id, Type = MsgType.SendInvoice, Dir = MsgDir.In, Code = "202", Text = "TCT cấp mã CQT: 0026082500000006", CreatedAt = DateTime.UtcNow.AddMonths(-2) }
                    }
                ),
                (
                    new Invoice
                    {
                        NntId = nntDp.Id, InvoiceCode = "INV202600007", InvoiceType = "01GTKT", TInvoiceCode = "MAU_DP_PHARM", FormNo = "1", Symbol = "1C26TDP", No = "00000007",
                        BuyerName = "Bệnh viện Đa khoa Quốc tế Hồng Ngọc", BuyerMst = "0108112200", BuyerAddress = "55 Yên Ninh, Ba Đình, Hà Nội", EmailSend = "taichinh@hongngochospital.vn",
                        PaymentMethodCode = "CK", CurrencyCode = "VND", CurrencyRate = 1m, Amount = 13_600_000m, VatRate = 5m, ValGoodsVat5 = 13_600_000m, ValVat5 = 680_000m, TotalValPmt = 14_280_000m,
                        IssuedDate = DateTime.Today.AddMonths(-1).AddDays(-12), Status = InvoiceStatus.Accepted, TctCode = "0026082500000007", SerialNumberCa = nntDp.CaNumber, SignedDate = DateTime.UtcNow.AddMonths(-1), SentAt = DateTime.UtcNow.AddMonths(-1), CreateBy = "seed",
                        Details = new List<InvoiceDtl>
                        {
                            new() { Idx = 1, Stt = 1, InvoiceDtlType = "GOODS", ProductId = "PHARM-VITC-1000", SpecCode = "MED-VITC", SpecName = "Viên sủi Vitamin C 1000mg (Hộp 20 viên)", UnitName = "Hộp", Qty = 200, UnitPrice = 68_000m, ValInvoice = 13_600_000m, VatRateCode = "VAT5", VatRate = 5m, VatDesc = "5%", ValTax = 680_000m, ValAfterTax = 14_280_000m }
                        }
                    },
                    new[] {
                        new TranMessage { NntId = nntDp.Id, Type = MsgType.SendInvoice, Dir = MsgDir.In, Code = "202", Text = "TCT cấp mã CQT: 0026082500000007", CreatedAt = DateTime.UtcNow.AddMonths(-1) }
                    }
                ),
                (
                    new Invoice
                    {
                        NntId = nntBh.Id, InvoiceCode = "INV202600008", InvoiceType = "01GTKT", TInvoiceCode = "MAU_NVAT_001", FormNo = "1", Symbol = "1C26TBH", No = "00000008",
                        BuyerName = "Công ty CP Thương mại Cảng Hải Phòng", BuyerMst = "0201778899", BuyerAddress = "Số 8 Hoàng Diệu, Hải Phòng", EmailSend = "ketoan@haiphongport.vn",
                        PaymentMethodCode = "CK", CurrencyCode = "VND", CurrencyRate = 1m, Amount = 142_000_000m, VatRate = 10m, ValGoodsVat10 = 142_000_000m, ValVat10 = 14_200_000m, TotalValPmt = 156_200_000m,
                        IssuedDate = DateTime.Today.AddDays(-18), Status = InvoiceStatus.Sent, SerialNumberCa = nntBh.CaNumber, SignedDate = DateTime.UtcNow.AddDays(-18), SentAt = DateTime.UtcNow.AddDays(-18), CreateBy = "seed",
                        Details = new List<InvoiceDtl>
                        {
                            new() { Idx = 1, Stt = 1, InvoiceDtlType = "GOODS", ProductId = "STEEL-CUON-D10", SpecCode = "MAT-STEEL", SpecName = "Thép cuộn xây dựng Hòa Phát D10 CB240", UnitName = "Tấn", Qty = 10, UnitPrice = 14_200_000m, ValInvoice = 142_000_000m, VatRateCode = "VAT10", VatRate = 10m, VatDesc = "10%", ValTax = 14_200_000m, ValAfterTax = 156_200_000m }
                        }
                    },
                    new[] {
                        new TranMessage { NntId = nntBh.Id, Type = MsgType.SendInvoice, Dir = MsgDir.Out, Code = "200", Text = "Đã ký số & gửi TĐ 200 chờ CQT cấp mã", CreatedAt = DateTime.UtcNow.AddDays(-18) }
                    }
                ),
                (
                    new Invoice
                    {
                        NntId = nntHp.Id, InvoiceCode = "INV202600009", InvoiceType = "01GTKT", TInvoiceCode = "MAU_NVAT_001", FormNo = "1", Symbol = "1C26THP", No = "00000009",
                        BuyerName = "Công ty TNHH Siêu thị Điện máy Gia Khang", BuyerMst = "0314667788", BuyerAddress = "310 Cộng Hòa, Tân Bình, TP.HCM", EmailSend = "ketoan@giakhang.vn",
                        PaymentMethodCode = "TMCK", CurrencyCode = "VND", CurrencyRate = 1m, Amount = 642_400_000m, VatRate = 10m, ValGoodsVat10 = 640_000_000m, ValVat10 = 64_000_000m, TotalValFees = 2_400_000m, TotalValPmt = 706_400_000m,
                        IssuedDate = DateTime.Today.AddDays(-9), Status = InvoiceStatus.Accepted, TctCode = "0026082500000009", SerialNumberCa = nntHp.CaNumber, SignedDate = DateTime.UtcNow.AddDays(-9), SentAt = DateTime.UtcNow.AddDays(-9), CreateBy = "seed",
                        Details = new List<InvoiceDtl>
                        {
                            new() { Idx = 1, Stt = 1, InvoiceDtlType = "VEHICLE", ProductId = "OTO-EV-2026-001", SpecCode = "CAR-EV", SpecName = "Xe ô tô điện đô thị EV-Compact", UnitName = "Chiếc", Qty = 1, UnitPrice = 640_000_000m, ValInvoice = 640_000_000m, VatRateCode = "VAT10", VatRate = 10m, VatDesc = "10%", ValTax = 64_000_000m, ValAfterTax = 704_000_000m },
                            new() { Idx = 2, Stt = 2, InvoiceDtlType = "PHI", ProductId = "FEE-DANGKIEM", SpecCode = "PHI-DK", SpecName = "Phí hộ đăng kiểm & lệ phí đường bộ (KCT)", UnitName = "Lần", Qty = 1, UnitPrice = 2_400_000m, ValInvoice = 2_400_000m, VatRateCode = "VATNULL", VatRate = 0m, VatDesc = "KCT", ValTax = 0m, ValAfterTax = 2_400_000m }
                        }
                    },
                    new[] {
                        new TranMessage { NntId = nntHp.Id, Type = MsgType.SendInvoice, Dir = MsgDir.In, Code = "202", Text = "TCT cấp mã CQT: 0026082500000009", CreatedAt = DateTime.UtcNow.AddDays(-9) }
                    }
                ),
                (
                    new Invoice
                    {
                        NntId = nntBh.Id, InvoiceCode = "INV202600010", InvoiceType = "01GTKT", TInvoiceCode = "MAU_NVAT_001", FormNo = "1", Symbol = "1C26TBH", No = "00000010",
                        BuyerName = "Công ty TNHH Nông sản Xuất khẩu Tây Đô", BuyerMst = "1801334455", BuyerAddress = "55 Hòa Bình, Ninh Kiều, Cần Thơ", EmailSend = "contact@taydoagri.vn",
                        PaymentMethodCode = "CK", CurrencyCode = "VND", CurrencyRate = 1m, Amount = 17_500_000m, VatRate = 10m, ValGoodsVat10 = 17_500_000m, ValVat10 = 1_750_000m, TotalValPmt = 19_250_000m,
                        IssuedDate = DateTime.Today.AddDays(-6), Status = InvoiceStatus.Rejected, TctMaLoi = "2001", TctLyDo = "Sai định dạng mã số thuế người mua trên tờ khai truyền nhận", SerialNumberCa = nntBh.CaNumber, SignedDate = DateTime.UtcNow.AddDays(-6), SentAt = DateTime.UtcNow.AddDays(-6), CreateBy = "seed",
                        Details = new List<InvoiceDtl>
                        {
                            new() { Idx = 1, Stt = 1, InvoiceDtlType = "GOODS", ProductId = "PK-LOP-MICHELIN", SpecCode = "PART-TIRE", SpecName = "Lốp ô tô Michelin Primacy 4 215/55R17", UnitName = "Chiếc", Qty = 4, UnitPrice = 3_450_000m, ValInvoice = 13_800_000m, VatRateCode = "VAT10", VatRate = 10m, VatDesc = "10%", ValTax = 1_380_000m, ValAfterTax = 15_180_000m },
                            new() { Idx = 2, Stt = 2, InvoiceDtlType = "GOODS", ProductId = "PK-ACQUY-GS", SpecCode = "PART-BAT", SpecName = "Ắc quy khô GS MF 60Ah 12V", UnitName = "Bình", Qty = 2, UnitPrice = 1_850_000m, ValInvoice = 3_700_000m, VatRateCode = "VAT10", VatRate = 10m, VatDesc = "10%", ValTax = 370_000m, ValAfterTax = 4_070_000m }
                        }
                    },
                    new[] {
                        new TranMessage { NntId = nntBh.Id, Type = MsgType.SendInvoice, Dir = MsgDir.In, Code = "204", Text = "CQT từ chối (Mã lỗi 2001): Kiểm tra lại thông tin MST", CreatedAt = DateTime.UtcNow.AddDays(-6) }
                    }
                ),
                (
                    new Invoice
                    {
                        NntId = nntSv.Id, InvoiceCode = "INV202600011", InvoiceType = "01GTKT", TInvoiceCode = "MAU_01GTKT_001", FormNo = "1", Symbol = "1C26T1V", No = "00000011",
                        BuyerName = "Công ty CP Dược phẩm Miền Trung Danapharm", BuyerMst = "0401556677", BuyerAddress = "158 Nguyễn Văn Linh, Hải Châu, Đà Nẵng", EmailSend = "tckt@danapharm.vn",
                        PaymentMethodCode = "TMCK", CurrencyCode = "VND", CurrencyRate = 1m, Amount = 3_600_000m, VatRate = 10m, ValGoodsVat10 = 3_600_000m, ValVat10 = 360_000m, TotalValPmt = 3_960_000m,
                        IssuedDate = DateTime.Today.AddDays(-4), Status = InvoiceStatus.Cancelled, DeleteReason = "Thay đổi thông tin gói bản quyền sang 5.000 số", TctCode = "0026082500000011", CreateBy = "seed",
                        Details = new List<InvoiceDtl>
                        {
                            new() { Idx = 1, Stt = 1, InvoiceDtlType = "GOODS", ProductId = "TVAN-CA-HSM-01", SpecCode = "DV-HSM", SpecName = "Chứng thư số HSM ký tốc độ cao 12 tháng", UnitName = "Gói", Qty = 2, UnitPrice = 1_800_000m, ValInvoice = 3_600_000m, VatRateCode = "VAT10", VatRate = 10m, VatDesc = "10%", ValTax = 360_000m, ValAfterTax = 3_960_000m }
                        }
                    },
                    new[] {
                        new TranMessage { NntId = nntSv.Id, Type = MsgType.CancelInvoice, Dir = MsgDir.Out, Code = "04/SS-HĐĐT", Text = "Gửi TB 04/SS-HĐĐT hủy hóa đơn 1C26T1V-00000011", CreatedAt = DateTime.UtcNow.AddDays(-3) }
                    }
                ),
                (
                    new Invoice
                    {
                        NntId = nntPn.Id, InvoiceCode = "INV202600012", InvoiceType = "01GTKT", TInvoiceCode = "MAU_PN_LOG01", FormNo = "1", Symbol = "1C26TPN", No = "00000012",
                        BuyerName = "Công ty TNHH Logistics Tân Cảng Phương Nam", BuyerMst = "0309112233", BuyerAddress = "72 Lê Thánh Tôn, Q.1, TP.HCM", EmailSend = "finance@phuongnamlog.vn",
                        PaymentMethodCode = "TMCK", CurrencyCode = "VND", CurrencyRate = 1m, Amount = 486_900_000m, VatRate = 10m, ValGoodsVat10 = 480_000_000m, ValVat10 = 48_000_000m, ValGoodsVat8 = 6_900_000m, ValVat8 = 552_000m, TotalValPmt = 535_452_000m,
                        IssuedDate = DateTime.Today.AddDays(-2), Status = InvoiceStatus.Accepted, TctCode = "0026082500000012", SerialNumberCa = nntPn.CaNumber, SignedDate = DateTime.UtcNow.AddDays(-2), SentAt = DateTime.UtcNow.AddDays(-2), CreateBy = "seed",
                        Details = new List<InvoiceDtl>
                        {
                            new() { Idx = 1, Stt = 1, InvoiceDtlType = "VEHICLE", ProductId = "OTO-SD-2026", SpecCode = "CAR01", SpecName = "Xe ô tô Sedan 1.5AT màu trắng", UnitName = "Chiếc", Qty = 1, UnitPrice = 480_000_000m, ValInvoice = 480_000_000m, VatRateCode = "VAT10", VatRate = 10m, VatDesc = "10%", ValTax = 48_000_000m, ValAfterTax = 528_000_000m },
                            new() { Idx = 2, Stt = 2, InvoiceDtlType = "GOODS", ProductId = "PK-LOP-MICHELIN", SpecCode = "PART-TIRE", SpecName = "Bộ 2 lốp dự phòng Michelin Primacy 4", UnitName = "Chiếc", Qty = 2, UnitPrice = 3_450_000m, ValInvoice = 6_900_000m, VatRateCode = "VAT8", VatRate = 8m, VatDesc = "8%", ValTax = 552_000m, ValAfterTax = 7_452_000m }
                        }
                    },
                    new[] {
                        new TranMessage { NntId = nntPn.Id, Type = MsgType.SendInvoice, Dir = MsgDir.In, Code = "202", Text = "TCT cấp mã CQT: 0026082500000012", CreatedAt = DateTime.UtcNow.AddDays(-2) }
                    }
                ),
                (
                    new Invoice
                    {
                        NntId = primaryNnt.Id, InvoiceCode = "INV202600013", InvoiceType = "01GTKT", TInvoiceCode = "MAU_01GTKT_001", FormNo = "1", Symbol = "1C26T1V", No = "",
                        BuyerName = "Khách lẻ - Nguyễn Đức Mạnh", BuyerAddress = "14 Trần Hưng Đạo, Hoàn Kiếm, Hà Nội", EmailSend = "ducmanh.ng@gmail.com",
                        PaymentMethodCode = "TM", CurrencyCode = "VND", CurrencyRate = 1m, Amount = 6_350_000m, VatRate = 10m, ValGoodsVat10 = 6_350_000m, ValVat10 = 635_000m, TotalValPmt = 6_985_000m,
                        IssuedDate = DateTime.Today, Status = InvoiceStatus.Draft, CreateBy = "seed",
                        Details = new List<InvoiceDtl>
                        {
                            new() { Idx = 1, Stt = 1, InvoiceDtlType = "GOODS", ProductId = "PK-BD-20000KM", SpecCode = "SVC-BD20K", SpecName = "Gói bảo dưỡng định kỳ 20.000 km", UnitName = "Gói", Qty = 1, UnitPrice = 4_500_000m, ValInvoice = 4_500_000m, VatRateCode = "VAT10", VatRate = 10m, VatDesc = "10%", ValTax = 450_000m, ValAfterTax = 4_950_000m },
                            new() { Idx = 2, Stt = 2, InvoiceDtlType = "GOODS", ProductId = "PK-ACQUY-GS", SpecCode = "PART-BAT", SpecName = "Ắc quy khô GS MF 60Ah 12V", UnitName = "Bình", Qty = 1, UnitPrice = 1_850_000m, ValInvoice = 1_850_000m, VatRateCode = "VAT10", VatRate = 10m, VatDesc = "10%", ValTax = 185_000m, ValAfterTax = 2_035_000m }
                        }
                    },
                    Array.Empty<TranMessage>()
                )
            };

            foreach (var (inv, msgs) in seedInvoices)
            {
                if (existingInvCodes.Contains(inv.InvoiceCode!)) continue;
                db.Invoices.Add(inv);
                await db.SaveChangesAsync();
                if (msgs.Length > 0)
                {
                    foreach (var m in msgs) m.InvoiceId = inv.Id;
                    db.Messages.AddRange(msgs);
                    await db.SaveChangesAsync();
                }
            }
        }
    }

    private static async Task MigrateSqliteWave9Async(AppDbContext db)
    {
        if (!db.Database.IsSqlite()) return;
        var ddl = new[]
        {
            @"CREATE TABLE IF NOT EXISTS ""MediaAssets"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""FileCode"" TEXT NOT NULL DEFAULT '',
                ""FileName"" TEXT NOT NULL DEFAULT '',
                ""Folder"" TEXT NOT NULL DEFAULT 'Logos',
                ""ContentType"" TEXT NOT NULL DEFAULT 'image/png',
                ""SizeBytes"" INTEGER NOT NULL DEFAULT 0,
                ""PublicUrl"" TEXT NOT NULL DEFAULT '',
                ""Description"" TEXT NULL,
                ""UploadedBy"" TEXT NULL,
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MediaAssets_OrgId_FileCode"" ON ""MediaAssets"" (""OrgId"", ""FileCode"")",
            @"CREATE INDEX IF NOT EXISTS ""IX_MediaAssets_OrgId_Folder"" ON ""MediaAssets"" (""OrgId"", ""Folder"")",
            @"CREATE TABLE IF NOT EXISTS ""EmailTemplateDesigns"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""TemplateCode"" TEXT NOT NULL DEFAULT '',
                ""TemplateName"" TEXT NOT NULL DEFAULT '',
                ""Category"" TEXT NOT NULL DEFAULT 'ISSUE',
                ""SourceFile"" TEXT NULL,
                ""Subject"" TEXT NOT NULL DEFAULT '',
                ""HtmlBodyVi"" TEXT NOT NULL DEFAULT '',
                ""HtmlBodyEn"" TEXT NOT NULL DEFAULT '',
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""UpdatedBy"" TEXT NULL,
                ""UpdatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_EmailTemplateDesigns_OrgId_TemplateCode"" ON ""EmailTemplateDesigns"" (""OrgId"", ""TemplateCode"")",
            @"CREATE TABLE IF NOT EXISTS ""InvoiceCellTemplates"" (
                ""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                ""OrgId"" TEXT NOT NULL,
                ""TemplateKey"" TEXT NOT NULL DEFAULT '',
                ""DisplayName"" TEXT NOT NULL DEFAULT '',
                ""FieldBinding"" TEXT NOT NULL DEFAULT '',
                ""ControlType"" TEXT NOT NULL DEFAULT 'TEXT',
                ""CssClass"" TEXT NOT NULL DEFAULT 'cell-150',
                ""DecimalScale"" INTEGER NOT NULL DEFAULT 0,
                ""Support1Vat"" INTEGER NOT NULL DEFAULT 1,
                ""SupportNvat"" INTEGER NOT NULL DEFAULT 1,
                ""DisplayOrder"" INTEGER NOT NULL DEFAULT 0,
                ""SampleHtml"" TEXT NULL,
                ""Description"" TEXT NULL,
                ""FlagActive"" TEXT NOT NULL DEFAULT '1',
                ""UpdatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            )",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_InvoiceCellTemplates_OrgId_TemplateKey"" ON ""InvoiceCellTemplates"" (""OrgId"", ""TemplateKey"")"
        };
        foreach (var s in ddl) await db.Database.ExecuteSqlRawAsync(s);
    }

    private static async Task MigratePostgresWave9Async(AppDbContext db)
    {
        if (!db.Database.IsNpgsql()) return;
        var sql = new[]
        {
            "CREATE TABLE IF NOT EXISTS minitvan.\"MediaAssets\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"FileCode\" text NOT NULL DEFAULT '', \"FileName\" text NOT NULL DEFAULT '', \"Folder\" text NOT NULL DEFAULT 'Logos', \"ContentType\" text NOT NULL DEFAULT 'image/png', \"SizeBytes\" bigint NOT NULL DEFAULT 0, \"PublicUrl\" text NOT NULL DEFAULT '', \"Description\" text NULL, \"UploadedBy\" text NULL, \"FlagActive\" text NOT NULL DEFAULT '1', \"CreatedAt\" timestamp NOT NULL DEFAULT now())",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MediaAssets_OrgId_FileCode\" ON minitvan.\"MediaAssets\" (\"OrgId\", \"FileCode\")",
            "CREATE INDEX IF NOT EXISTS \"IX_MediaAssets_OrgId_Folder\" ON minitvan.\"MediaAssets\" (\"OrgId\", \"Folder\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"EmailTemplateDesigns\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"TemplateCode\" text NOT NULL DEFAULT '', \"TemplateName\" text NOT NULL DEFAULT '', \"Category\" text NOT NULL DEFAULT 'ISSUE', \"SourceFile\" text NULL, \"Subject\" text NOT NULL DEFAULT '', \"HtmlBodyVi\" text NOT NULL DEFAULT '', \"HtmlBodyEn\" text NOT NULL DEFAULT '', \"FlagActive\" text NOT NULL DEFAULT '1', \"UpdatedBy\" text NULL, \"UpdatedAt\" timestamp NOT NULL DEFAULT now())",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_EmailTemplateDesigns_OrgId_TemplateCode\" ON minitvan.\"EmailTemplateDesigns\" (\"OrgId\", \"TemplateCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"InvoiceCellTemplates\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"TemplateKey\" text NOT NULL DEFAULT '', \"DisplayName\" text NOT NULL DEFAULT '', \"FieldBinding\" text NOT NULL DEFAULT '', \"ControlType\" text NOT NULL DEFAULT 'TEXT', \"CssClass\" text NOT NULL DEFAULT 'cell-150', \"DecimalScale\" int NOT NULL DEFAULT 0, \"Support1Vat\" boolean NOT NULL DEFAULT true, \"SupportNvat\" boolean NOT NULL DEFAULT true, \"DisplayOrder\" int NOT NULL DEFAULT 0, \"SampleHtml\" text NULL, \"Description\" text NULL, \"FlagActive\" text NOT NULL DEFAULT '1', \"UpdatedAt\" timestamp NOT NULL DEFAULT now())",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_InvoiceCellTemplates_OrgId_TemplateKey\" ON minitvan.\"InvoiceCellTemplates\" (\"OrgId\", \"TemplateKey\")"
        };
        foreach (var s in sql) try { await db.Database.ExecuteSqlRawAsync(s); } catch (Exception ex) { Console.Error.WriteLine($"[MiniTVAN] Seeder.Wave9 DDL skipped ({ex.GetType().Name})"); }
    }
}
