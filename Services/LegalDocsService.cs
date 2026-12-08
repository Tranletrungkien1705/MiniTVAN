using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Models;

namespace MiniTVAN.Services;

public sealed record LegalDocInput(
    string? Reason = null,
    string? BeforeContent = null,
    string? AfterContent = null,
    string? RepA = null,
    string? PosA = null,
    string? RepB = null,
    string? PosB = null,
    string? Mst = null,
    int? NntId = null,
    string? RegNo = null,
    string? ApplyDate = null,
    string? FormNo = null,
    string? Symbol = null
);

public sealed record LegalDocTable(
    List<string> Headers,
    List<double> WidthWeights,
    List<List<string>> Rows,
    List<bool>? RightAlign = null,
    List<bool>? CenterAlign = null
);

public sealed record LegalDocSection(
    string Heading,
    List<string> Lines,
    LegalDocTable? Table = null
);

public sealed record LegalDocModel(
    string DocType,
    string Title,
    string Subtitle,
    string DocNumber,
    string DateLine,
    string FileSlug,
    List<string> LegalBases,
    List<LegalDocSection> Sections,
    List<string> ClosingClauses,
    string LeftSignTitle,
    string LeftSignSub,
    string LeftSignName,
    string RightSignTitle,
    string RightSignSub,
    string RightSignName
);

public interface ILegalDocsService
{
    Task<LegalDocModel?> BuildAdjustMinutesAsync(int invoiceId, LegalDocInput? input = null, CancellationToken ct = default);
    Task<LegalDocModel?> BuildCancelMinutesAsync(int invoiceId, LegalDocInput? input = null, CancellationToken ct = default);
    Task<LegalDocModel?> BuildReplaceMinutesAsync(int invoiceId, LegalDocInput? input = null, CancellationToken ct = default);
    Task<LegalDocModel?> BuildUsageDecisionAsync(LegalDocInput? input = null, CancellationToken ct = default);
    byte[] RenderPdf(LegalDocModel model);
    byte[] RenderDocx(LegalDocModel model);
}

/// <summary>
/// Dịch vụ tạo 4 mẫu văn bản pháp lý TT78/NĐ123/NĐ70 (Biên bản điều chỉnh, Biên bản hủy,
/// Biên bản thay thế, Quyết định áp dụng HĐĐT) dưới cả hai định dạng PDF (PdfSharpCore) và Word (.docx OOXML).
/// </summary>
public sealed class LegalDocsService(AppDbContext db) : ILegalDocsService
{
    public async Task<LegalDocModel?> BuildAdjustMinutesAsync(int invoiceId, LegalDocInput? input = null, CancellationToken ct = default)
    {
        var inv = await LoadInvoiceAsync(invoiceId, ct);
        if (inv == null) return null;

        var refInv = await LoadReferenceInvoiceAsync(inv, ct);
        var target = refInv ?? inv;
        var seller = inv.Nnt;
        var now = DateTime.Now;

        var repA = NonEmpty(input?.RepA, seller?.PresentBy, seller?.ContactName, "Đại diện Bên A");
        var posA = NonEmpty(input?.PosA, seller?.NntPosition, "Giám đốc");
        var repB = NonEmpty(input?.RepB, inv.CustomerNntBuyerName, "Đại diện Bên B");
        var posB = NonEmpty(input?.PosB, "Đại diện hợp pháp");

        var reason = NonEmpty(input?.Reason, inv.DeleteReason, inv.Remark, "Điều chỉnh thông tin / số liệu trên hóa đơn điện tử theo thỏa thuận hai bên.");
        var targetTotal = target.Total;
        var curTotal = inv.Total;
        var beforeTxt = NonEmpty(
            input?.BeforeContent,
            $"Hóa đơn mẫu số {NonEmpty(target.FormNo, "1")}, ký hiệu {target.Symbol}, số {NonEmpty(target.No, "Chưa cấp")} ngày {FormatVnDate(target.IssuedDate)}: Tổng tiền chưa thuế {target.Amount:N0} đ, Thuế GTGT {target.VatAmount:N0} đ, Tổng thanh toán {targetTotal:N0} đ.");
        var afterTxt = NonEmpty(
            input?.AfterContent,
            refInv != null
                ? $"Điều chỉnh theo hóa đơn mẫu số {NonEmpty(inv.FormNo, "1")}, ký hiệu {inv.Symbol}, số {NonEmpty(inv.No, "Chưa cấp")}: Tổng tiền chưa thuế {inv.Amount:N0} đ, Thuế GTGT {inv.VatAmount:N0} đ, Tổng thanh toán {curTotal:N0} đ."
                : $"Thống nhất điều chỉnh lại thông tin hàng hóa/thuế suất theo đúng thực tế phát sinh (Tổng thanh toán: {curTotal:N0} đ).");

        var detailTable = BuildInvoiceLinesTable(inv);

        return new LegalDocModel(
            DocType: "bien-ban-dieu-chinh",
            Title: "BIÊN BẢN ĐIỀU CHỈNH HÓA ĐƠN",
            Subtitle: $"Hóa đơn mẫu số {NonEmpty(target.FormNo, "1")} · Ký hiệu {target.Symbol} · Số {NonEmpty(target.No, "Chưa cấp")}",
            DocNumber: $"BBĐC-{now:MM}01/{now:yyyy}",
            DateLine: $"Hôm nay, {FormatVnDateUpper(now)}, đại diện hai bên gồm có:",
            FileSlug: $"bien-ban-dieu-chinh-{SanitizeSlug(inv.InvoiceCode ?? inv.Id.ToString(CultureInfo.InvariantCulture))}",
            LegalBases:
            [
                "Căn cứ Nghị định 123/2020/NĐ-CP ngày 19/10/2020 của Chính phủ quy định về hóa đơn, chứng từ.",
                "Căn cứ Nghị định 70/2025/NĐ-CP ngày 20/03/2025 của Chính phủ (sửa đổi, bổ sung một số điều của Nghị định 123/2020/NĐ-CP).",
                "Căn cứ Thông tư 32/2025/TT-BTC ngày 31/05/2025 của Bộ Tài chính hướng dẫn thực hiện một số điều của Luật Quản lý thuế."
            ],
            Sections:
            [
                new LegalDocSection("BÊN A (BÊN BÁN)",
                [
                    $"Đơn vị: {NonEmpty(seller?.Name, "Đơn vị phát hành")}",
                    $"Địa chỉ: {NonEmpty(seller?.Address, "—")}",
                    $"Mã số thuế: {NonEmpty(seller?.Mst, "—")}",
                    $"Do Ông (Bà): {repA} — Chức vụ: {posA} làm đại diện."
                ]),
                new LegalDocSection("BÊN B (BÊN MUA)",
                [
                    $"Đơn vị / Người mua: {NonEmpty(inv.BuyerName, "Khách hàng")}",
                    $"Địa chỉ: {NonEmpty(inv.BuyerAddress, "—")}",
                    $"Mã số thuế: {NonEmpty(inv.BuyerMst, "Không có")}",
                    $"Do Ông (Bà): {repB} — Chức vụ: {posB} làm đại diện."
                ]),
                new LegalDocSection("NỘI DUNG THỎA THUẬN ĐIỀU CHỈNH",
                [
                    $"Hai bên thống nhất thỏa thuận điều chỉnh hóa đơn GTGT mẫu số: {NonEmpty(target.FormNo, "1")}, ký hiệu: {target.Symbol}, số: {NonEmpty(target.No, "Chưa cấp")}, lập {FormatVnDate(target.IssuedDate)} như sau:",
                    $"Lý do điều chỉnh: {reason}",
                    $"- Nội dung trước khi điều chỉnh: {beforeTxt}",
                    $"- Hai bên thống nhất điều chỉnh lại như sau: {afterTxt}"
                ], detailTable)
            ],
            ClosingClauses:
            [
                "Chúng tôi cam kết và hoàn toàn chịu trách nhiệm về việc điều chỉnh hóa đơn nêu trên.",
                "Biên bản được lập thành 02 (hai) bản, mỗi bên giữ 01 (một) bản, có giá trị pháp lý như nhau."
            ],
            LeftSignTitle: "ĐẠI DIỆN BÊN A",
            LeftSignSub: "(Ký, ghi rõ họ tên và đóng dấu)",
            LeftSignName: repA,
            RightSignTitle: "ĐẠI DIỆN BÊN B",
            RightSignSub: "(Ký, ghi rõ họ tên)",
            RightSignName: repB
        );
    }

    public async Task<LegalDocModel?> BuildCancelMinutesAsync(int invoiceId, LegalDocInput? input = null, CancellationToken ct = default)
    {
        var inv = await LoadInvoiceAsync(invoiceId, ct);
        if (inv == null) return null;

        var seller = inv.Nnt;
        var now = DateTime.Now;
        var repA = NonEmpty(input?.RepA, seller?.PresentBy, seller?.ContactName, "Đại diện Bên bán");
        var posA = NonEmpty(input?.PosA, seller?.NntPosition, "Giám đốc");
        var repB = NonEmpty(input?.RepB, inv.CustomerNntBuyerName, "Đại diện Bên mua");
        var posB = NonEmpty(input?.PosB, "Đại diện hợp pháp");
        var reason = NonEmpty(input?.Reason, inv.DeleteReason, inv.RejectReason, inv.Remark, "Sai sót thông tin lập hóa đơn, hai bên thống nhất hủy bỏ theo quy định.");

        var words = !string.IsNullOrWhiteSpace(inv.AmountInWords)
            ? inv.AmountInWords
            : TvanService.BuildAmountInWords(inv.Total);

        var detailTable = BuildInvoiceLinesTable(inv);

        return new LegalDocModel(
            DocType: "bien-ban-huy",
            Title: "BIÊN BẢN HỦY HÓA ĐƠN",
            Subtitle: $"Số: BBH-{now:MM}01/{now:yyyy}",
            DocNumber: $"BBH-{now:MM}01/{now:yyyy}",
            DateLine: $"Hôm nay, {FormatVnDateUpper(now)}, chúng tôi gồm có:",
            FileSlug: $"bien-ban-huy-{SanitizeSlug(inv.InvoiceCode ?? inv.Id.ToString(CultureInfo.InvariantCulture))}",
            LegalBases:
            [
                "Căn cứ Nghị định 123/2020/NĐ-CP ngày 19/10/2020 của Chính phủ quy định về hóa đơn, chứng từ.",
                "Căn cứ Nghị định 70/2025/NĐ-CP ngày 20/03/2025 của Chính phủ sửa đổi, bổ sung một số điều của Nghị định 123/2020/NĐ-CP.",
                "Căn cứ Thông tư số 78/2021/TT-BTC ngày 17/09/2021 và Thông tư số 32/2025/TT-BTC của Bộ Tài chính."
            ],
            Sections:
            [
                new LegalDocSection("BÊN MUA",
                [
                    $"Đơn vị / Khách hàng: {NonEmpty(inv.BuyerName, "Khách hàng")}",
                    $"Địa chỉ: {NonEmpty(inv.BuyerAddress, "—")}",
                    $"Mã số thuế: {NonEmpty(inv.BuyerMst, "Không có")}",
                    $"Người đại diện: {repB} — Chức vụ: {posB}"
                ]),
                new LegalDocSection("BÊN BÁN",
                [
                    $"Đơn vị phát hành: {NonEmpty(seller?.Name, "Đơn vị bán hàng")}",
                    $"Địa chỉ: {NonEmpty(seller?.Address, "—")}",
                    $"Mã số thuế: {NonEmpty(seller?.Mst, "—")}",
                    $"Người đại diện: {repA} — Chức vụ: {posA}"
                ]),
                new LegalDocSection("THÔNG TIN HÓA ĐƠN XIN HỦY & CHI TIẾT HÀNG HÓA",
                [
                    "Chúng tôi cùng tiến hành lập biên bản về việc hủy hóa đơn GTGT như sau:",
                    $"1. Hóa đơn bị hủy mẫu số: {NonEmpty(inv.FormNo, "1")}, ký hiệu: {inv.Symbol}, số: {NonEmpty(inv.No, "Chưa cấp")} do {NonEmpty(seller?.Name, "Bên bán")} phát hành {FormatVnDate(inv.IssuedDate)}.",
                    $"2. Hàng hóa, dịch vụ ghi trên hóa đơn (Tổng cộng: {inv.Amount:N0} đ | Thuế GTGT: {inv.VatAmount:N0} đ | Tổng số: {inv.Total:N0} đ):",
                    $"   (Bằng chữ: {words})",
                    $"3. Lý do hủy hóa đơn: {reason}"
                ], detailTable)
            ],
            ClosingClauses:
            [
                "Vậy chúng tôi lập biên bản này để làm cơ sở hủy hóa đơn viết sai trên và cam kết không sử dụng hóa đơn trên để kê khai thuế GTGT.",
                "Chúng tôi cam kết và hoàn toàn chịu trách nhiệm về việc thu hồi và xóa bỏ hóa đơn này.",
                "Biên bản được hai bên nhất trí và lập thành 02 (hai) bản, Bên mua giữ 01 bản, Bên bán giữ 01 bản, có giá trị pháp lý như nhau."
            ],
            LeftSignTitle: "ĐẠI DIỆN BÊN MUA",
            LeftSignSub: "(Ký, ghi rõ họ tên)",
            LeftSignName: repB,
            RightSignTitle: "ĐẠI DIỆN BÊN BÁN",
            RightSignSub: "(Ký, ghi rõ họ tên và đóng dấu)",
            RightSignName: repA
        );
    }

    public async Task<LegalDocModel?> BuildReplaceMinutesAsync(int invoiceId, LegalDocInput? input = null, CancellationToken ct = default)
    {
        var inv = await LoadInvoiceAsync(invoiceId, ct);
        if (inv == null) return null;

        var refInv = await LoadReferenceInvoiceAsync(inv, ct);
        var recalled = refInv ?? inv;
        Invoice? replacement = null;
        if (refInv != null)
        {
            replacement = inv;
        }
        else if (!string.IsNullOrWhiteSpace(inv.InvoiceCode))
        {
            replacement = await db.Invoices.AsNoTracking()
                .FirstOrDefaultAsync(x => x.RefNo == inv.InvoiceCode && x.SourceInvoiceCode == SourceInvoiceCodes.Replace, ct);
        }

        var seller = inv.Nnt;
        var now = DateTime.Now;
        var repA = NonEmpty(input?.RepA, seller?.PresentBy, seller?.ContactName, "Đại diện Bên A");
        var posA = NonEmpty(input?.PosA, seller?.NntPosition, "Giám đốc");
        var repB = NonEmpty(input?.RepB, inv.CustomerNntBuyerName, "Đại diện Bên B");
        var posB = NonEmpty(input?.PosB, "Đại diện hợp pháp");

        var reason = NonEmpty(input?.Reason, inv.DeleteReason, inv.Remark, "Hóa đơn điện tử đã lập có sai sót thông tin hàng hóa/thuế suất cần lập hóa đơn thay thế.");
        var beforeTxt = NonEmpty(input?.BeforeContent,
            $"Hóa đơn số {NonEmpty(recalled.No, "Chưa cấp")} ({recalled.Symbol}) có tổng thanh toán {recalled.Total:N0} đ ghi nhận sai thông tin theo đề nghị rà soát.");
        var afterTxt = NonEmpty(input?.AfterContent,
            replacement != null
                ? $"Thay thế bằng hóa đơn số {NonEmpty(replacement.No, "Chưa cấp")} ({replacement.Symbol}), tổng thanh toán {replacement.Total:N0} đ đúng theo thỏa thuận."
                : "Lập hóa đơn điện tử thay thế mới phản ánh đúng nội dung, số lượng và giá trị giao dịch theo thỏa thuận.");

        var replaceRows = new List<List<string>>
        {
            new()
            {
                "1",
                NonEmpty(recalled.FormNo, "1"),
                recalled.Symbol,
                NonEmpty(recalled.No, "Chưa cấp"),
                recalled.IssuedDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                "Hóa đơn điện tử thu hồi (sai sót)"
            },
            new()
            {
                "2",
                NonEmpty(replacement?.FormNo, NonEmpty(inv.FormNo, "1")),
                replacement?.Symbol ?? inv.Symbol,
                replacement != null ? NonEmpty(replacement.No, "Chờ cấp số") : "HĐ thay thế mới",
                (replacement?.IssuedDate ?? now).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                "Hóa đơn điện tử thay thế"
            }
        };

        var compareTable = new LegalDocTable(
            ["STT", "Mẫu số", "Ký hiệu", "Số hóa đơn", "Ngày lập", "Phân loại trên biên bản"],
            [0.5, 0.7, 1.0, 1.1, 1.1, 2.2],
            replaceRows,
            CenterAlign: [true, true, false, false, true, false]);

        return new LegalDocModel(
            DocType: "bien-ban-thay-the",
            Title: "BIÊN BẢN THAY THẾ HÓA ĐƠN ĐIỆN TỬ",
            Subtitle: $"Thu hồi HĐ {recalled.Symbol}-{NonEmpty(recalled.No, "Chưa cấp")} · Lập hóa đơn thay thế",
            DocNumber: $"BBTT-{now:MM}01/{now:yyyy}",
            DateLine: $"Hôm nay, {FormatVnDateUpper(now)}, chúng tôi gồm:",
            FileSlug: $"bien-ban-thay-the-{SanitizeSlug(inv.InvoiceCode ?? inv.Id.ToString(CultureInfo.InvariantCulture))}",
            LegalBases:
            [
                "Căn cứ Nghị định 123/2020/NĐ-CP ngày 19/10/2020 của Chính phủ quy định về hóa đơn, chứng từ.",
                "Căn cứ Nghị định 70/2025/NĐ-CP ngày 20/03/2025 của Chính phủ (sửa đổi, bổ sung một số điều của Nghị định 123/2020/NĐ-CP).",
                "Căn cứ Thông tư 32/2025/TT-BTC ngày 31/05/2025 hướng dẫn thực hiện một số điều của Luật Quản lý thuế ngày 13/06/2019."
            ],
            Sections:
            [
                new LegalDocSection("BÊN A (BÊN BÁN)",
                [
                    $"Đơn vị: {NonEmpty(seller?.Name, "Đơn vị bán hàng")}",
                    $"Địa chỉ: {NonEmpty(seller?.Address, "—")}",
                    $"Mã số thuế: {NonEmpty(seller?.Mst, "—")}",
                    $"Người đại diện: {repA} — Chức vụ: {posA}"
                ]),
                new LegalDocSection("BÊN B (BÊN MUA)",
                [
                    $"Đơn vị / Khách hàng: {NonEmpty(inv.BuyerName, "Khách hàng")}",
                    $"Địa chỉ: {NonEmpty(inv.BuyerAddress, "—")}",
                    $"Mã số thuế: {NonEmpty(inv.BuyerMst, "Không có")}",
                    $"Do Ông (Bà): {repB} — Chức vụ: {posB} làm đại diện"
                ]),
                new LegalDocSection("XÁC NHẬN HÓA ĐƠN THU HỒI VÀ HÓA ĐƠN THAY THẾ",
                [
                    "Hai bên thống nhất lập biên bản thay thế hóa đơn điện tử sai sót xác nhận các thông tin sau:",
                    $"Lý do thay thế: {reason}",
                    $"Nội dung đã ghi sai: {beforeTxt}",
                    $"Nội dung đúng theo thỏa thuận: {afterTxt}"
                ], compareTable)
            ],
            ClosingClauses:
            [
                "Ý kiến khác: Không.",
                "Biên bản này được lập thành 02 (hai) bản, mỗi bên giữ 01 (một) bản có giá trị pháp lý như nhau. Bên A và Bên B đã đọc, hiểu rõ và hoàn toàn thống nhất từng nội dung và không có ý kiến gì thêm."
            ],
            LeftSignTitle: "BÊN A (BÊN BÁN)",
            LeftSignSub: "(Ký, ghi rõ họ tên và đóng dấu)",
            LeftSignName: repA,
            RightSignTitle: "BÊN B (BÊN MUA)",
            RightSignSub: "(Ký, ghi rõ họ tên)",
            RightSignName: repB
        );
    }

    public async Task<LegalDocModel?> BuildUsageDecisionAsync(LegalDocInput? input = null, CancellationToken ct = default)
    {
        Nnt? nnt = null;
        if (input?.NntId is > 0)
            nnt = await db.Nnts.AsNoTracking().FirstOrDefaultAsync(n => n.Id == input.NntId.Value, ct);
        if (nnt == null && !string.IsNullOrWhiteSpace(input?.Mst))
            nnt = await db.Nnts.AsNoTracking().FirstOrDefaultAsync(n => n.Mst == input.Mst.Trim(), ct);
        nnt ??= await db.Nnts.AsNoTracking().OrderBy(n => n.Id).FirstOrDefaultAsync(ct);
        if (nnt == null) return null;

        var tempInv = await db.TempInvoices.AsNoTracking()
            .Where(t => t.NntId == nnt.Id || t.Mst == nnt.Mst)
            .OrderByDescending(t => t.Id)
            .FirstOrDefaultAsync(ct);

        var govTaxName = "Cục Thuế quản lý trực tiếp";
        if (!string.IsNullOrWhiteSpace(nnt.GovTaxId))
        {
            var gov = await db.MstGovTaxIds.AsNoTracking().FirstOrDefaultAsync(g => g.GovTaxID == nnt.GovTaxId, ct);
            if (!string.IsNullOrWhiteSpace(gov?.GovTaxName)) govTaxName = gov.GovTaxName;
        }

        var now = DateTime.Now;
        var soQd = $"QĐ{now:MM}01/{now:yyyy}";
        var regNo = NonEmpty(input?.RegNo, nnt.BusinessRegNo, nnt.CertificateNo, $"{nnt.Mst}-GPKD");
        var applyDate = NonEmpty(input?.ApplyDate, (nnt.RegisteredAt ?? now).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));
        var formNo = NonEmpty(input?.FormNo, tempInv?.FormNo, "1");
        var symbol = NonEmpty(input?.Symbol, tempInv?.Symbol, "1C26TAA");
        var caOrg = NonEmpty(nnt.CaOrg, "VNPT-CA");
        var caSerial = NonEmpty(nnt.CaNumber, "540101020304050607");
        var directorName = NonEmpty(input?.RepA, nnt.PresentBy, nnt.ContactName, "Giám đốc đơn vị");

        var invoiceTypesTable = new LegalDocTable(
            ["STT", "Tên loại hóa đơn", "Mẫu số", "Ký hiệu", "Mục đích sử dụng"],
            [0.45, 2.0, 0.8, 1.0, 2.4],
            [
                ["1", "Hóa đơn giá trị gia tăng (GTGT)", formNo, symbol, "Sử dụng lập hóa đơn điện tử khi cung ứng hàng hóa và dịch vụ."]
            ],
            CenterAlign: [true, false, true, true, false]);

        return new LegalDocModel(
            DocType: "quyet-dinh-su-dung-hddt",
            Title: "QUYẾT ĐỊNH",
            Subtitle: $"V/v: Áp dụng Hóa đơn điện tử — {nnt.Name} (MST: {nnt.Mst})",
            DocNumber: soQd,
            DateLine: $"Hà Nội, {FormatVnDateUpper(now)} · Số: {soQd}",
            FileSlug: $"quyet-dinh-su-dung-hddt-{SanitizeSlug(nnt.Mst)}",
            LegalBases:
            [
                "Căn cứ Nghị định 123/2020/NĐ-CP ngày 19/10/2020 và Nghị định 70/2025/NĐ-CP ngày 20/03/2025 của Chính phủ quy định về hóa đơn, chứng từ.",
                "Căn cứ Thông tư số 78/2021/TT-BTC ngày 17/09/2021 và Thông tư số 32/2025/TT-BTC của Bộ Tài chính hướng dẫn thực hiện hóa đơn điện tử.",
                $"Căn cứ Giấy chứng nhận đăng ký kinh doanh số: {regNo}.",
                "Xét đề nghị của Phòng Tài chính Kế toán và bộ phận Công nghệ thông tin."
            ],
            Sections:
            [
                new LegalDocSection("ĐIỀU 1. ÁP DỤNG HÓA ĐƠN ĐIỆN TỬ & HẠ TẦNG THIẾT BỊ",
                [
                    $"Áp dụng hình thức hóa đơn điện tử tại {nnt.Name} (MST: {nnt.Mst}) từ ngày {applyDate} trên cơ sở hệ thống thiết bị và các bộ phận kỹ thuật liên quan:",
                    $"1. Hệ thống thiết bị: Sử dụng phần mềm hóa đơn điện tử Q-Invoice VinaTVAN tại địa chỉ https://vinatvan.vn và chứng thư số {caOrg}, số seri: {caSerial}.",
                    "2. Phần mềm ứng dụng: Phần mềm Hóa đơn điện tử được phát triển và vận hành bởi Công ty Cổ phần Công nghệ VinaCore (VinaTVAN).",
                    "3. Đơn vị chịu trách nhiệm kỹ thuật: Công ty Cổ phần Công nghệ VinaCore bảo đảm hệ thống tuân thủ chuẩn dữ liệu TT78 2.1.0, an toàn bảo mật và vận hành liên tục 24/24."
                ]),
                new LegalDocSection("ĐIỀU 2. DANH MỤC HÓA ĐƠN ĐIỆN TỬ ĐĂNG KÝ SỬ DỤNG",
                [
                    "Đăng ký áp dụng loại hóa đơn điện tử khi bán hàng hóa và cung ứng dịch vụ theo bảng sau:"
                ], invoiceTypesTable),
                new LegalDocSection("ĐIỀU 3. QUY TRÌNH KHỞI TẠO, LẬP, LUÂN CHUYỂN & LƯU TRỮ DỮ LIỆU",
                [
                    "Định dạng truyền - nhận - lưu trữ của hóa đơn là định dạng XML chuẩn Thông tư 78 (PBan 2.1.0); định dạng hiển thị được quy định bởi XSLT; chữ ký số sử dụng chuẩn XMLDSig / XAdES-BES.",
                    "Các hóa đơn sau khi lập được lưu trữ tập trung trên hạ tầng máy chủ bảo mật của VinaTVAN, có giải pháp sao lưu dự phòng định kỳ đảm bảo chống mất mát và phục hồi nhanh chóng.",
                    "Hóa đơn có sai sót đủ điều kiện xử lý sẽ được điều chỉnh, thay thế hoặc hủy thông qua phần mềm Hóa đơn điện tử VinaTVAN và truyền thông điệp 04/SS-HĐĐT tới Cơ quan Thuế theo quy định."
                ]),
                new LegalDocSection("ĐIỀU 4. TRÁCH NHIỆM CỦA CÁC BỘ PHẬN LIÊN QUAN",
                [
                    "1. Bộ phận Kế toán: Khởi tạo, lập, kiểm soát và xử lý dữ liệu hóa đơn điện tử (Điều chỉnh, Thay thế, Hủy, Chuyển đổi hóa đơn sang chứng từ giấy).",
                    "2. Bộ phận Công nghệ thông tin: Phối hợp với VinaTVAN đảm bảo kết nối ổn định 24/24 và thực hiện sao lưu dữ liệu hóa đơn điện tử định kỳ theo quy định của doanh nghiệp.",
                    "3. Đơn vị cung cấp giải pháp VinaTVAN: Hỗ trợ nghiệp vụ, bảo trì và cập nhật tính năng phù hợp quy định pháp luật hiện hành, kết chuyển hóa đơn lên cổng tra cứu https://hoadontvan.com phục vụ khách hàng và cơ quan chức năng."
                ]),
                new LegalDocSection("ĐIỀU 5. HIỆU LỰC THI HÀNH",
                [
                    $"Quyết định này có hiệu lực thi hành kể từ ngày {applyDate}. Các bộ phận liên quan như Phòng Kế toán, Phòng Công nghệ thông tin chịu trách nhiệm thi hành quyết định này.",
                    $"Nơi nhận: {govTaxName}; Như Điều 5 (để thực hiện); Lưu văn thư."
                ])
            ],
            ClosingClauses: [],
            LeftSignTitle: "PHÒNG TÀI CHÍNH KẾ TOÁN",
            LeftSignSub: "(Đề xuất trình ký)",
            LeftSignName: NonEmpty(nnt.ChiefAccountant, nnt.ContactName, "Kế toán trưởng"),
            RightSignTitle: "GIÁM ĐỐC",
            RightSignSub: "(Ký tên, đóng dấu)",
            RightSignName: directorName
        );
    }

    public byte[] RenderPdf(LegalDocModel model)
    {
        using var pdf = new PdfSharpWriter(
            model.Title,
            model.Subtitle,
            model.DocNumber,
            $"MiniTVAN · {model.Title} ({model.DocNumber})",
            landscape: false,
            drawReportBanner: false);

        pdf.AddCenteredLine("CỘNG HÒA XÃ HỘI CHỦ NGHĨA VIỆT NAM", pdf.FontTop, lineHeight: 14);
        pdf.AddCenteredLine("Độc lập - Tự do - Hạnh phúc", pdf.FontBodyBold, lineHeight: 13);
        pdf.AddCenteredLine("---------------o0o---------------", pdf.FontSub, lineHeight: 13);
        pdf.AddVerticalGap(4);
        pdf.AddCenteredLine(model.Title, pdf.FontTitle, lineHeight: 17);
        if (!string.IsNullOrWhiteSpace(model.Subtitle))
            pdf.AddCenteredLine(model.Subtitle, pdf.FontBodyItalic, lineHeight: 14);
        pdf.AddRule(8);

        foreach (var basis in model.LegalBases)
            pdf.AddParagraph($"- {basis}", pdf.FontBodyItalic, indent: 6, lineHeight: 13);

        pdf.AddVerticalGap(3);
        pdf.AddParagraph(model.DateLine, pdf.FontBodyBold, lineHeight: 13.5);
        pdf.AddVerticalGap(3);

        foreach (var sec in model.Sections)
        {
            pdf.AddSectionHeading(sec.Heading);
            foreach (var line in sec.Lines)
                pdf.AddParagraph(line, pdf.FontBody, lineHeight: 13.5);
            if (sec.Table != null)
            {
                pdf.AddVerticalGap(3);
                pdf.AddTable(
                    sec.Table.Headers,
                    sec.Table.WidthWeights,
                    sec.Table.Rows,
                    sec.Table.RightAlign,
                    sec.Table.CenterAlign);
            }
            pdf.AddVerticalGap(2);
        }

        foreach (var clause in model.ClosingClauses)
            pdf.AddParagraph(clause, pdf.FontBody, lineHeight: 13.5);

        pdf.AddVerticalGap(10);
        pdf.AddSignatureColumns(
            model.LeftSignTitle, model.LeftSignSub, model.LeftSignName,
            model.RightSignTitle, model.RightSignSub, model.RightSignName);

        return pdf.Finish();
    }

    public byte[] RenderDocx(LegalDocModel model)
    {
        XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
        XNamespace r = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

        XElement Para(string text, bool bold = false, bool italic = false, string align = "left", int fontSizeHalfPts = 24, int spaceAfter = 100)
        {
            var pPr = new XElement(w + "pPr",
                new XElement(w + "spacing", new XAttribute(w + "before", "0"), new XAttribute(w + "after", spaceAfter.ToString(CultureInfo.InvariantCulture)), new XAttribute(w + "line", "276"), new XAttribute(w + "lineRule", "auto")),
                new XElement(w + "jc", new XAttribute(w + "val", align)));
            var rPr = new XElement(w + "rPr",
                new XElement(w + "rFonts", new XAttribute(w + "ascii", "Times New Roman"), new XAttribute(w + "hAnsi", "Times New Roman"), new XAttribute(w + "cs", "Times New Roman")),
                new XElement(w + "sz", new XAttribute(w + "val", fontSizeHalfPts.ToString(CultureInfo.InvariantCulture))),
                new XElement(w + "szCs", new XAttribute(w + "val", fontSizeHalfPts.ToString(CultureInfo.InvariantCulture))));
            if (bold) rPr.Add(new XElement(w + "b"));
            if (italic) rPr.Add(new XElement(w + "i"));
            return new XElement(w + "p", pPr, new XElement(w + "r", rPr, new XElement(w + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), text)));
        }

        XElement Cell(string text, bool bold = false, string align = "left", string? fill = null, int widthDxa = 1500)
        {
            var tcPr = new XElement(w + "tcPr",
                new XElement(w + "tcW", new XAttribute(w + "w", widthDxa.ToString(CultureInfo.InvariantCulture)), new XAttribute(w + "type", "dxa")));
            if (!string.IsNullOrEmpty(fill))
                tcPr.Add(new XElement(w + "shd", new XAttribute(w + "val", "clear"), new XAttribute(w + "color", "auto"), new XAttribute(w + "fill", fill)));
            return new XElement(w + "tc", tcPr, Para(text, bold: bold, align: align, fontSizeHalfPts: 21, spaceAfter: 40));
        }

        XElement BuildDocxTable(LegalDocTable tbl)
        {
            var totalW = 9360.0;
            var sumWeight = tbl.WidthWeights.Count == tbl.Headers.Count ? tbl.WidthWeights.Sum() : tbl.Headers.Count;
            var widths = Enumerable.Range(0, tbl.Headers.Count)
                .Select(i => (int)Math.Round(totalW * ((tbl.WidthWeights.Count == tbl.Headers.Count ? tbl.WidthWeights[i] : 1.0) / sumWeight)))
                .ToArray();

            var tblEl = new XElement(w + "tbl",
                new XElement(w + "tblPr",
                    new XElement(w + "tblW", new XAttribute(w + "w", "9360"), new XAttribute(w + "type", "dxa")),
                    new XElement(w + "tblBorders",
                        new XElement(w + "top", new XAttribute(w + "val", "single"), new XAttribute(w + "sz", "4"), new XAttribute(w + "space", "0"), new XAttribute(w + "color", "64748B")),
                        new XElement(w + "left", new XAttribute(w + "val", "single"), new XAttribute(w + "sz", "4"), new XAttribute(w + "space", "0"), new XAttribute(w + "color", "64748B")),
                        new XElement(w + "bottom", new XAttribute(w + "val", "single"), new XAttribute(w + "sz", "4"), new XAttribute(w + "space", "0"), new XAttribute(w + "color", "64748B")),
                        new XElement(w + "right", new XAttribute(w + "val", "single"), new XAttribute(w + "sz", "4"), new XAttribute(w + "space", "0"), new XAttribute(w + "color", "64748B")),
                        new XElement(w + "insideH", new XAttribute(w + "val", "single"), new XAttribute(w + "sz", "4"), new XAttribute(w + "space", "0"), new XAttribute(w + "color", "CBD5E1")),
                        new XElement(w + "insideV", new XAttribute(w + "val", "single"), new XAttribute(w + "sz", "4"), new XAttribute(w + "space", "0"), new XAttribute(w + "color", "CBD5E1")))),
                new XElement(w + "tr",
                    tbl.Headers.Select((h, c) => Cell(h, bold: true, align: "center", fill: "E2E8F0", widthDxa: widths[c]))));

            foreach (var row in tbl.Rows)
            {
                tblEl.Add(new XElement(w + "tr",
                    Enumerable.Range(0, tbl.Headers.Count).Select(c =>
                    {
                        var align = tbl.CenterAlign != null && c < tbl.CenterAlign.Count && tbl.CenterAlign[c]
                            ? "center"
                            : tbl.RightAlign != null && c < tbl.RightAlign.Count && tbl.RightAlign[c]
                                ? "right"
                                : "left";
                        var val = c < row.Count ? row[c] : "";
                        return Cell(val, bold: false, align: align, widthDxa: widths[c]);
                    })));
            }
            return tblEl;
        }

        var body = new XElement(w + "body",
            Para("CỘNG HÒA XÃ HỘI CHỦ NGHĨA VIỆT NAM", bold: true, align: "center", fontSizeHalfPts: 26, spaceAfter: 40),
            Para("Độc lập - Tự do - Hạnh phúc", bold: true, align: "center", fontSizeHalfPts: 24, spaceAfter: 40),
            Para("---------------o0o---------------", align: "center", fontSizeHalfPts: 22, spaceAfter: 120),
            Para(model.Title, bold: true, align: "center", fontSizeHalfPts: 30, spaceAfter: 60),
            Para(model.Subtitle, italic: true, align: "center", fontSizeHalfPts: 24, spaceAfter: 140));

        foreach (var basis in model.LegalBases)
            body.Add(Para($"- {basis}", italic: true, fontSizeHalfPts: 22, spaceAfter: 60));

        body.Add(Para(model.DateLine, bold: true, fontSizeHalfPts: 24, spaceAfter: 100));

        foreach (var sec in model.Sections)
        {
            body.Add(Para(sec.Heading, bold: true, fontSizeHalfPts: 24, spaceAfter: 60));
            foreach (var line in sec.Lines)
                body.Add(Para(line, fontSizeHalfPts: 23, spaceAfter: 60));
            if (sec.Table != null)
            {
                body.Add(BuildDocxTable(sec.Table));
                body.Add(Para("", spaceAfter: 80));
            }
        }

        foreach (var clause in model.ClosingClauses)
            body.Add(Para(clause, fontSizeHalfPts: 23, spaceAfter: 80));

        // Signature two-column borderless table
        body.Add(new XElement(w + "tbl",
            new XElement(w + "tblPr",
                new XElement(w + "tblW", new XAttribute(w + "w", "9360"), new XAttribute(w + "type", "dxa")),
                new XElement(w + "tblBorders",
                    new XElement(w + "top", new XAttribute(w + "val", "none")),
                    new XElement(w + "left", new XAttribute(w + "val", "none")),
                    new XElement(w + "bottom", new XAttribute(w + "val", "none")),
                    new XElement(w + "right", new XAttribute(w + "val", "none")),
                    new XElement(w + "insideH", new XAttribute(w + "val", "none")),
                    new XElement(w + "insideV", new XAttribute(w + "val", "none")))),
            new XElement(w + "tr",
                new XElement(w + "tc",
                    new XElement(w + "tcPr", new XElement(w + "tcW", new XAttribute(w + "w", "4680"), new XAttribute(w + "type", "dxa"))),
                    Para(model.LeftSignTitle, bold: true, align: "center", fontSizeHalfPts: 23, spaceAfter: 40),
                    Para(model.LeftSignSub, italic: true, align: "center", fontSizeHalfPts: 21, spaceAfter: 360),
                    Para(model.LeftSignName, bold: true, align: "center", fontSizeHalfPts: 23, spaceAfter: 40)),
                new XElement(w + "tc",
                    new XElement(w + "tcPr", new XElement(w + "tcW", new XAttribute(w + "w", "4680"), new XAttribute(w + "type", "dxa"))),
                    Para(model.RightSignTitle, bold: true, align: "center", fontSizeHalfPts: 23, spaceAfter: 40),
                    Para(model.RightSignSub, italic: true, align: "center", fontSizeHalfPts: 21, spaceAfter: 360),
                    Para(model.RightSignName, bold: true, align: "center", fontSizeHalfPts: 23, spaceAfter: 40)))));

        body.Add(new XElement(w + "sectPr",
            new XElement(w + "pgSz", new XAttribute(w + "w", "11906"), new XAttribute(w + "h", "16838")),
            new XElement(w + "pgMar",
                new XAttribute(w + "top", "1134"), new XAttribute(w + "right", "1134"),
                new XAttribute(w + "bottom", "1134"), new XAttribute(w + "left", "1417"))));

        var docXml = new XDocument(
            new XDeclaration("1.0", "UTF-8", "yes"),
            new XElement(w + "document",
                new XAttribute(XNamespace.Xmlns + "w", w.NamespaceName),
                new XAttribute(XNamespace.Xmlns + "r", r.NamespaceName),
                body));

        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteZipEntry(zip, "[Content_Types].xml", """
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
  <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
  <Default Extension="xml" ContentType="application/xml"/>
  <Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/>
  <Override PartName="/word/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml"/>
</Types>
""");
            WriteZipEntry(zip, "_rels/.rels", """
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/>
</Relationships>
""");
            WriteZipEntry(zip, "word/_rels/document.xml.rels", """
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/>
</Relationships>
""");
            WriteZipEntry(zip, "word/styles.xml", """
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<w:styles xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">
  <w:style w:type="paragraph" w:default="1" w:styleId="Normal">
    <w:name w:val="Normal"/>
    <w:rPr>
      <w:rFonts w:ascii="Times New Roman" w:hAnsi="Times New Roman" w:cs="Times New Roman"/>
      <w:sz w:val="24"/>
      <w:szCs w:val="24"/>
    </w:rPr>
  </w:style>
</w:styles>
""");
            var entry = zip.CreateEntry("word/document.xml", CompressionLevel.Optimal);
            using var es = entry.Open();
            using var xw = System.Xml.XmlWriter.Create(es, new System.Xml.XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = false });
            docXml.Save(xw);
        }
        return ms.ToArray();
    }

    private static void WriteZipEntry(ZipArchive zip, string path, string content)
    {
        var e = zip.CreateEntry(path, CompressionLevel.Optimal);
        using var s = e.Open();
        using var sw = new StreamWriter(s, new UTF8Encoding(false));
        sw.Write(content.Trim());
    }

    private async Task<Invoice?> LoadInvoiceAsync(int invoiceId, CancellationToken ct)
        => await db.Invoices.AsNoTracking()
            .Include(i => i.Nnt)
            .Include(i => i.Details)
            .FirstOrDefaultAsync(i => i.Id == invoiceId, ct);

    private async Task<Invoice?> LoadReferenceInvoiceAsync(Invoice inv, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(inv.RefNo)) return null;
        return await db.Invoices.AsNoTracking()
            .Include(i => i.Nnt)
            .Include(i => i.Details)
            .FirstOrDefaultAsync(i => i.InvoiceCode == inv.RefNo || i.No == inv.RefNo, ct);
    }

    private static LegalDocTable BuildInvoiceLinesTable(Invoice inv)
    {
        var rows = inv.Details.OrderBy(d => d.Idx).Select((d, i) => new List<string>
        {
            (i + 1).ToString(CultureInfo.InvariantCulture),
            d.SpecName,
            NonEmpty(d.UnitName, "Lần"),
            d.Qty.ToString("0.##", CultureInfo.InvariantCulture),
            d.UnitPrice.ToString("N0", CultureInfo.InvariantCulture),
            d.ValInvoice.ToString("N0", CultureInfo.InvariantCulture)
        }).ToList();

        if (rows.Count == 0)
        {
            rows.Add(new List<string>
            {
                "1",
                $"Hàng hóa / dịch vụ theo hóa đơn {inv.Symbol}-{NonEmpty(inv.No, "Chưa cấp")}",
                "Gói",
                "1",
                inv.Amount.ToString("N0", CultureInfo.InvariantCulture),
                inv.Amount.ToString("N0", CultureInfo.InvariantCulture)
            });
        }

        return new LegalDocTable(
            ["STT", "Tên hàng hóa, dịch vụ", "Đơn vị tính", "Số lượng", "Đơn giá", "Thành tiền"],
            [0.45, 2.7, 0.85, 0.75, 1.1, 1.2],
            rows,
            RightAlign: [false, false, false, true, true, true],
            CenterAlign: [true, false, true, false, false, false]);
    }

    private static string NonEmpty(params string?[] candidates)
    {
        foreach (var c in candidates)
            if (!string.IsNullOrWhiteSpace(c)) return c.Trim();
        return "";
    }

    private static string FormatVnDate(DateTime dt)
        => $"ngày {dt.Day:00} tháng {dt.Month:00} năm {dt.Year}";

    private static string FormatVnDateUpper(DateTime dt)
        => $"ngày {dt.Day:00} tháng {dt.Month:00} năm {dt.Year}";

    private static string SanitizeSlug(string input)
    {
        var clean = new string(input.Trim().Select(ch => char.IsLetterOrDigit(ch) ? char.ToLowerInvariant(ch) : '-').ToArray());
        while (clean.Contains("--", StringComparison.Ordinal)) clean = clean.Replace("--", "-", StringComparison.Ordinal);
        return clean.Trim('-');
    }
}
