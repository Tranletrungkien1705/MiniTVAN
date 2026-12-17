using System.Text.Json;

namespace MiniTVAN.Services;

/// <summary>
/// Invoice PDF/HTML label dictionary. Fetches {SSO_AUTHORITY}/api/v1/i18n/{lang}?ns=invoice
/// and falls back to built-in VI/EN labels for missing keys or when SSO is unreachable.
/// </summary>
public static class InvoiceI18n
{
    private static readonly Dictionary<string, string> Vi = new()
    {
        ["title"] = "HÓA ĐƠN GIÁ TRỊ GIA TĂNG (BẢN THỂ HIỆN TT78/2021)",
        ["form_no"] = "Mẫu số", ["symbol"] = "Ký hiệu", ["inv_no"] = "Số HĐ", ["no_number"] = "Chưa cấp số",
        ["lookup_code"] = "Mã tra cứu", ["cqt_code"] = "Mã CQT", ["not_issued"] = "Chưa cấp",
        ["footer"] = "Hóa đơn", ["sign_serial"] = "Ký số",
        ["issue_date"] = "Ngày lập", ["status"] = "Trạng thái", ["subtotal"] = "Tiền chưa thuế",
        ["vat"] = "Thuế GTGT", ["total_payment"] = "Tổng thanh toán", ["standard"] = "Chuẩn TT78 2.1.0",
        ["sec_parties"] = "I. THÔNG TIN NGƯỜI BÁN & NGƯỜI MUA", ["seller"] = "Đơn vị bán hàng:",
        ["seller_addr"] = "Địa chỉ người bán:", ["buyer"] = "Họ tên / Đơn vị mua:", ["buyer_addr"] = "Địa chỉ người mua:",
        ["payment"] = "Hình thức thanh toán:", ["currency"] = "Loại tiền", ["tax_code"] = "MST",
        ["sec_items"] = "II. CHI TIẾT HÀNG HÓA, DỊCH VỤ",
        ["col_no"] = "STT", ["col_name"] = "Tên hàng hóa, dịch vụ", ["col_unit"] = "ĐVT", ["col_qty"] = "SL",
        ["col_price"] = "Đơn giá", ["col_amount"] = "Thành tiền", ["col_vat"] = "Thuế", ["col_tax"] = "Tiền thuế", ["col_total"] = "Tổng cộng",
        ["no_lines"] = "Hóa đơn tổng hợp không có dòng chi tiết.",
        ["in_words"] = "Tổng tiền viết bằng chữ:", ["cert"] = "Chứng thư số người bán:", ["signed_date"] = "Ngày ký",
        ["buyer_sig"] = "NGƯỜI MUA HÀNG", ["buyer_sig_hint"] = "(Ký, ghi rõ họ tên)",
        ["seller_sig"] = "NGƯỜI BÁN HÀNG", ["seller_sig_hint"] = "(Ký điện tử hợp lệ)", ["issuer"] = "Đơn vị phát hành",
        ["not_taxable"] = "KCT", ["zero_pct"] = "0%"
    };

    private static readonly Dictionary<string, string> En = new()
    {
        ["title"] = "VALUE-ADDED TAX INVOICE (TT78/2021 REPRESENTATION)",
        ["form_no"] = "Form No.", ["symbol"] = "Series", ["inv_no"] = "Invoice No.", ["no_number"] = "Not numbered",
        ["lookup_code"] = "Lookup code", ["cqt_code"] = "Tax authority code", ["not_issued"] = "Not issued",
        ["footer"] = "Invoice", ["sign_serial"] = "Signature",
        ["issue_date"] = "Issue date", ["status"] = "Status", ["subtotal"] = "Amount before tax",
        ["vat"] = "VAT", ["total_payment"] = "Total payment", ["standard"] = "TT78 2.1.0 standard",
        ["sec_parties"] = "I. SELLER & BUYER INFORMATION", ["seller"] = "Seller:",
        ["seller_addr"] = "Seller address:", ["buyer"] = "Buyer name / company:", ["buyer_addr"] = "Buyer address:",
        ["payment"] = "Payment method:", ["currency"] = "Currency", ["tax_code"] = "Tax ID",
        ["sec_items"] = "II. GOODS & SERVICES DETAIL",
        ["col_no"] = "No.", ["col_name"] = "Description", ["col_unit"] = "Unit", ["col_qty"] = "Qty",
        ["col_price"] = "Unit price", ["col_amount"] = "Amount", ["col_vat"] = "VAT", ["col_tax"] = "Tax amount", ["col_total"] = "Total",
        ["no_lines"] = "This summary invoice has no detail lines.",
        ["in_words"] = "Amount in words:", ["cert"] = "Seller digital certificate:", ["signed_date"] = "Signed on",
        ["buyer_sig"] = "BUYER", ["buyer_sig_hint"] = "(Sign, full name)",
        ["seller_sig"] = "SELLER", ["seller_sig_hint"] = "(Valid e-signature)", ["issuer"] = "Issuer",
        ["not_taxable"] = "Non-taxable", ["zero_pct"] = "0%"
    };

    public static string ResolveLang(string? queryLang, string? headerLang)
    {
        var raw = (string.IsNullOrWhiteSpace(queryLang) ? headerLang : queryLang)?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(raw) || raw.Length > 12 || !raw.All(c => char.IsLetter(c) || c == '-')) return "vi";
        return raw;
    }

    public static async Task<IReadOnlyDictionary<string, string>> LoadAsync(
        IHttpClientFactory? httpFactory, string lang, CancellationToken ct = default)
    {
        var map = new Dictionary<string, string>(lang.StartsWith("en") ? En : Vi);
        var authority = Environment.GetEnvironmentVariable("SSO_AUTHORITY")?.TrimEnd('/');
        if (httpFactory == null || string.IsNullOrWhiteSpace(authority)) return map;
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(3));
            var http = httpFactory.CreateClient();
            using var resp = await http.GetAsync($"{authority}/api/v1/i18n/{Uri.EscapeDataString(lang)}?ns=invoice", cts.Token);
            if (!resp.IsSuccessStatusCode) return map;
            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(cts.Token));
            var root = doc.RootElement;
            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("messages", out var m)) root = m;
            if (root.ValueKind != JsonValueKind.Object) return map;
            foreach (var p in root.EnumerateObject())
            {
                if (p.Value.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(p.Value.GetString())) continue;
                var key = p.Name.StartsWith("invoice.") ? p.Name["invoice.".Length..] : p.Name;
                if (map.ContainsKey(key)) map[key] = p.Value.GetString()!;
            }
        }
        catch (Exception ex)
        {
            /* SSO unreachable → built-in VI/EN fallback */
            Console.Error.WriteLine($"[MiniTVAN] SSO i18n fetch fallback ({ex.GetType().Name})");
        }
        return map;
    }

    public static IReadOnlyDictionary<string, string> Defaults(string lang = "vi") =>
        lang.StartsWith("en") ? En : Vi;
}
