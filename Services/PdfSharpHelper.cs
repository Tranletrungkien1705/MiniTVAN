using PdfSharpCore;
using PdfSharpCore.Drawing;
using PdfSharpCore.Fonts;
using PdfSharpCore.Pdf;

namespace MiniTVAN.Services;

/// <summary>
/// Bộ dựng PDF thuần managed C# (<c>PdfSharpCore 1.3.65</c>, 0 MB native SkiaSharp) hỗ trợ đầy đủ Unicode tiếng Việt
/// qua font TrueType hệ thống (DejaVu Sans trên Linux Docker, Arial/Segoe UI/Tahoma trên Windows), chống OOM 512 MB Render.
/// </summary>
public sealed class PdfSharpWriter : IDisposable
{
    private static readonly object FontLock = new();
    private static bool _fontResolverInitialized;
    public const string FontFamilyName = "MiniTvanViSans";

    private static readonly XColor Teal = XColor.FromArgb(0x0F, 0x76, 0x6E);
    private static readonly XColor TealLight = XColor.FromArgb(0xF0, 0xFD, 0xFA);
    private static readonly XColor Slate = XColor.FromArgb(0x47, 0x55, 0x69);
    private static readonly XColor Ink = XColor.FromArgb(0x0F, 0x17, 0x2A);
    private static readonly XColor Zebra = XColor.FromArgb(0xF8, 0xFA, 0xFC);
    private static readonly XColor Border = XColor.FromArgb(0xCB, 0xD5, 0xE1);

    private readonly PdfDocument _doc;
    private readonly PageOrientation _orientation;
    private readonly bool _drawReportBanner;
    private readonly string _title;
    private readonly string _subtitle;
    private readonly string _metaRight;
    private readonly string _footerLeft;

    private const double Margin = 26;
    private const double FooterHeight = 20;

    private readonly List<PdfPage> _pages = new();
    private XGraphics? _gfx;
    private double _y;
    private double _pageWidth;
    private double _pageHeight;
    private double _contentWidth;
    private double _bottomLimit;

    public XFont FontTop { get; }
    public XFont FontTitle { get; }
    public XFont FontSub { get; }
    public XFont FontSection { get; }
    public XFont FontBody { get; }
    public XFont FontBodyBold { get; }
    public XFont FontBodyItalic { get; }
    public XFont FontTh { get; }
    public XFont FontTd { get; }
    public XFont FontLabel { get; }
    public XFont FontFooter { get; }

    private readonly XBrush _bTeal = new XSolidBrush(Teal);
    private readonly XBrush _bTealLight = new XSolidBrush(TealLight);
    private readonly XBrush _bSlate = new XSolidBrush(Slate);
    private readonly XBrush _bInk = new XSolidBrush(Ink);
    private readonly XBrush _bWhite = XBrushes.White;
    private readonly XBrush _bZebra = new XSolidBrush(Zebra);
    private readonly XBrush _bBannerSub = new XSolidBrush(XColor.FromArgb(0xCC, 0xFB, 0xF1));
    private readonly XPen _pTeal = new XPen(Teal, 1.0);
    private readonly XPen _pBorder = new XPen(Border, 0.5);

    /// <summary>Khổ giấy theo số cột để chữ còn đọc được.</summary>
    public static PageSize SizeFor(int columns) => columns > 28 ? PageSize.A2 : columns > 14 ? PageSize.A3 : PageSize.A4;

    private readonly PageSize _size;

    public PdfSharpWriter(
        string title,
        string subtitle = "",
        string metaRight = "",
        string footerLeft = "MiniTVAN · Hệ thống Hóa đơn Điện tử TT78",
        bool landscape = false,
        bool drawReportBanner = true,
        PageSize size = PageSize.A4)
    {
        EnsureFontResolver();
        _size = size;
        _doc = new PdfDocument();
        _doc.Info.Title = title;
        _doc.Info.Author = "VinaTVAN Enterprise";
        _orientation = landscape ? PageOrientation.Landscape : PageOrientation.Portrait;
        _drawReportBanner = drawReportBanner;
        _title = title;
        _subtitle = subtitle;
        _metaRight = metaRight;
        _footerLeft = footerLeft;

        var opts = new XPdfFontOptions(PdfFontEncoding.Unicode);
        FontTop = new XFont(FontFamilyName, 9.5, XFontStyle.Bold, opts);
        FontTitle = new XFont(FontFamilyName, 12.5, XFontStyle.Bold, opts);
        FontSub = new XFont(FontFamilyName, 8.2, XFontStyle.Regular, opts);
        FontSection = new XFont(FontFamilyName, 10.0, XFontStyle.Bold, opts);
        FontBody = new XFont(FontFamilyName, 9.5, XFontStyle.Regular, opts);
        FontBodyBold = new XFont(FontFamilyName, 9.5, XFontStyle.Bold, opts);
        FontBodyItalic = new XFont(FontFamilyName, 9.5, XFontStyle.Italic, opts);
        FontTh = new XFont(FontFamilyName, 7.8, XFontStyle.Bold, opts);
        FontTd = new XFont(FontFamilyName, 7.8, XFontStyle.Regular, opts);
        FontLabel = new XFont(FontFamilyName, 7.4, XFontStyle.Regular, opts);
        FontFooter = new XFont(FontFamilyName, 7.5, XFontStyle.Regular, opts);

        StartNewPage();
    }

    public static void EnsureFontResolver()
    {
        if (_fontResolverInitialized) return;
        lock (FontLock)
        {
            if (_fontResolverInitialized) return;
            try
            {
                GlobalFontSettings.FontResolver = new TvanTrueTypeFontResolver();
            }
            catch (InvalidOperationException ex)
            {
                // Keep existing locked font resolver.
                Console.Error.WriteLine($"[MiniTVAN] FontResolver already initialized ({ex.GetType().Name})");
            }
            _fontResolverInitialized = true;
        }
    }

    private void StartNewPage()
    {
        _gfx?.Dispose();
        var page = _doc.AddPage();
        page.Size = _size;
        page.Orientation = _orientation;
        _pages.Add(page);

        _pageWidth = page.Width.Point;
        _pageHeight = page.Height.Point;
        _contentWidth = _pageWidth - 2 * Margin;
        _bottomLimit = _pageHeight - Margin - FooterHeight;

        _gfx = XGraphics.FromPdfPage(page);
        if (_drawReportBanner)
            DrawBannerHeader();
        else
            _y = Margin + 6;
    }

    private void DrawBannerHeader()
    {
        var g = _gfx!;
        double bannerH = 44;
        g.DrawRectangle(_bTeal, Margin, Margin, _contentWidth, bannerH);

        double rightW = string.IsNullOrWhiteSpace(_metaRight) ? 0 : 175;
        double leftW = _contentWidth - rightW - 22;

        g.DrawString(Truncate(g, _title, FontTitle, leftW), FontTitle, _bWhite,
            new XRect(Margin + 10, Margin + 7, leftW, 16), XStringFormats.TopLeft);
        if (!string.IsNullOrWhiteSpace(_subtitle))
        {
            g.DrawString(Truncate(g, _subtitle, FontSub, leftW), FontSub, _bBannerSub,
                new XRect(Margin + 10, Margin + 25, leftW, 13), XStringFormats.TopLeft);
        }

        if (!string.IsNullOrWhiteSpace(_metaRight))
        {
            var metaLines = _metaRight.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            double my = Margin + 8;
            foreach (var ln in metaLines.Take(2))
            {
                g.DrawString(Truncate(g, ln.Trim(), FontSub, rightW), FontSub, _bWhite,
                    new XRect(Margin + _contentWidth - rightW - 10, my, rightW, 13), XStringFormats.TopRight);
                my += 14;
            }
        }

        _y = Margin + bannerH + 10;
    }

    public void EnsureSpace(double needed)
    {
        if (_y + needed > _bottomLimit) StartNewPage();
    }

    public void AddVerticalGap(double gap = 6) => _y += gap;

    public void AddKpiRow(IReadOnlyList<(string Label, string Value, string Sub)> items)
    {
        if (items.Count == 0) return;
        EnsureSpace(46);
        var g = _gfx!;
        double gap = 8;
        double w = (_contentWidth - gap * (items.Count - 1)) / items.Count;
        for (int i = 0; i < items.Count; i++)
        {
            double x = Margin + i * (w + gap);
            g.DrawRectangle(_pBorder, _bTealLight, x, _y, w, 40);
            g.DrawString(Truncate(g, items[i].Label, FontLabel, w - 12), FontLabel, _bSlate,
                new XRect(x + 6, _y + 4, w - 12, 10), XStringFormats.TopLeft);
            g.DrawString(Truncate(g, items[i].Value, FontSection, w - 12), FontSection, _bTeal,
                new XRect(x + 6, _y + 15, w - 12, 13), XStringFormats.TopLeft);
            g.DrawString(Truncate(g, items[i].Sub, FontLabel, w - 12), FontLabel, _bSlate,
                new XRect(x + 6, _y + 28, w - 12, 10), XStringFormats.TopLeft);
        }
        _y += 48;
    }

    public void AddSectionHeading(string text)
    {
        EnsureSpace(20);
        _gfx!.DrawString(Truncate(_gfx!, text, FontSection, _contentWidth), FontSection, _bTeal,
            new XRect(Margin, _y, _contentWidth, 14), XStringFormats.TopLeft);
        _y += 16;
    }

    public void AddCenteredLine(string text, XFont font, XBrush? brush = null, double lineHeight = 14)
    {
        EnsureSpace(lineHeight + 2);
        _gfx!.DrawString(text, font, brush ?? _bInk,
            new XRect(Margin, _y, _contentWidth, lineHeight), XStringFormats.TopCenter);
        _y += lineHeight;
    }

    public void AddParagraph(string text, XFont? font = null, double indent = 0, double lineHeight = 13.5, XBrush? brush = null)
    {
        var f = font ?? FontBody;
        var b = brush ?? _bInk;
        var g = _gfx!;
        var lines = WrapText(g, text, f, _contentWidth - indent, 40);
        foreach (var line in lines)
        {
            EnsureSpace(lineHeight + 2);
            _gfx!.DrawString(line, f, b,
                new XRect(Margin + indent, _y, _contentWidth - indent, lineHeight), XStringFormats.TopLeft);
            _y += lineHeight;
        }
        _y += 2;
    }

    public void AddLabeledParagraph(string boldPrefix, string value, double lineHeight = 13.5)
    {
        var combined = string.IsNullOrWhiteSpace(value) ? boldPrefix : $"{boldPrefix} {value}";
        var g = _gfx!;
        var lines = WrapText(g, combined, FontBody, _contentWidth, 25);
        for (int i = 0; i < lines.Count; i++)
        {
            EnsureSpace(lineHeight + 2);
            if (i == 0 && !string.IsNullOrEmpty(boldPrefix) && lines[0].StartsWith(boldPrefix, StringComparison.Ordinal))
            {
                var prefixW = _gfx!.MeasureString(boldPrefix, FontBodyBold).Width;
                _gfx!.DrawString(boldPrefix, FontBodyBold, _bInk,
                    new XRect(Margin, _y, prefixW + 4, lineHeight), XStringFormats.TopLeft);
                var rest = lines[0][boldPrefix.Length..];
                _gfx!.DrawString(rest, FontBody, _bInk,
                    new XRect(Margin + prefixW, _y, _contentWidth - prefixW, lineHeight), XStringFormats.TopLeft);
            }
            else
            {
                _gfx!.DrawString(lines[i], FontBody, _bInk,
                    new XRect(Margin, _y, _contentWidth, lineHeight), XStringFormats.TopLeft);
            }
            _y += lineHeight;
        }
        _y += 1.5;
    }

    public void AddRule(double gapAfter = 6)
    {
        EnsureSpace(8);
        _gfx!.DrawLine(_pTeal, Margin, _y, Margin + _contentWidth, _y);
        _y += gapAfter;
    }

    public void AddSignatureColumns(string leftTitle, string leftSub, string leftName, string rightTitle, string rightSub, string rightName)
    {
        EnsureSpace(72);
        var g = _gfx!;
        double half = _contentWidth / 2;
        g.DrawString(leftTitle, FontBodyBold, _bInk, new XRect(Margin, _y + 4, half, 13), XStringFormats.TopCenter);
        g.DrawString(leftSub, FontBodyItalic, _bSlate, new XRect(Margin, _y + 18, half, 12), XStringFormats.TopCenter);
        g.DrawString(leftName, FontBody, _bInk, new XRect(Margin, _y + 52, half, 13), XStringFormats.TopCenter);

        g.DrawString(rightTitle, FontBodyBold, _bInk, new XRect(Margin + half, _y + 4, half, 13), XStringFormats.TopCenter);
        g.DrawString(rightSub, FontBodyItalic, _bSlate, new XRect(Margin + half, _y + 18, half, 12), XStringFormats.TopCenter);
        g.DrawString(rightName, FontBody, _bInk, new XRect(Margin + half, _y + 52, half, 13), XStringFormats.TopCenter);
        _y += 70;
    }

    public void AddTable(
        IReadOnlyList<string> headers,
        IReadOnlyList<double> weightHints,
        IReadOnlyList<IReadOnlyList<string>> rows,
        IReadOnlyList<bool>? rightAlign = null,
        IReadOnlyList<bool>? centerAlign = null,
        string emptyText = "Không có dữ liệu.")
    {
        int colCount = headers.Count;
        if (colCount == 0) return;

        double totalWeight = weightHints.Count == colCount ? weightHints.Sum() : colCount;
        var colWidths = new double[colCount];
        for (int i = 0; i < colCount; i++)
        {
            double w = weightHints.Count == colCount ? weightHints[i] : 1.0;
            colWidths[i] = _contentWidth * (w / totalWeight);
        }
        // Cột ngắn cạnh cột dài vẫn phải đủ chỗ cho lề, nếu không bề rộng chữ thành số âm và không xuất được.
        double minWidth = Math.Min(30, _contentWidth / colCount);
        if (colWidths.Any(w => w < minWidth))
            for (int i = 0; i < colCount; i++)
                colWidths[i] = minWidth + (_contentWidth - minWidth * colCount) * (weightHints.Count == colCount ? weightHints[i] : 1.0) / totalWeight;

        void DrawHeader()
        {
            EnsureSpace(22);
            var g = _gfx!;
            double x = Margin;
            g.DrawRectangle(_bTeal, Margin, _y, _contentWidth, 19);
            for (int c = 0; c < colCount; c++)
            {
                var fmt = centerAlign != null && c < centerAlign.Count && centerAlign[c]
                    ? XStringFormats.TopCenter
                    : rightAlign != null && c < rightAlign.Count && rightAlign[c]
                        ? XStringFormats.TopRight
                        : XStringFormats.TopLeft;
                g.DrawString(Truncate(g, headers[c], FontTh, colWidths[c] - 6), FontTh, _bWhite,
                    new XRect(x + 3, _y + 4.5, colWidths[c] - 6, 12), fmt);
                x += colWidths[c];
            }
            _y += 19;
        }

        DrawHeader();

        if (rows.Count == 0)
        {
            EnsureSpace(22);
            var g = _gfx!;
            g.DrawRectangle(_pBorder, _bZebra, Margin, _y, _contentWidth, 20);
            g.DrawString(emptyText, FontTd, _bSlate, new XRect(Margin, _y + 5, _contentWidth, 12), XStringFormats.TopCenter);
            _y += 24;
            return;
        }

        for (int r = 0; r < rows.Count; r++)
        {
            var row = rows[r];
            var g = _gfx!;
            var wrappedCells = new List<List<string>>(colCount);
            int maxLines = 1;
            for (int c = 0; c < colCount; c++)
            {
                var val = c < row.Count ? row[c] : "";
                var lines = WrapText(g, val, FontTd, Math.Max(16, colWidths[c] - 6), 3);
                wrappedCells.Add(lines);
                if (lines.Count > maxLines) maxLines = lines.Count;
            }

            double rowH = Math.Max(17, maxLines * 10.5 + 5);
            if (_y + rowH > _bottomLimit)
            {
                StartNewPage();
                DrawHeader();
                g = _gfx!;
            }

            if (r % 2 == 1)
                g.DrawRectangle(_bZebra, Margin, _y, _contentWidth, rowH);

            double x = Margin;
            for (int c = 0; c < colCount; c++)
            {
                var fmt = centerAlign != null && c < centerAlign.Count && centerAlign[c]
                    ? XStringFormats.TopCenter
                    : rightAlign != null && c < rightAlign.Count && rightAlign[c]
                        ? XStringFormats.TopRight
                        : XStringFormats.TopLeft;
                double cy = _y + 3;
                foreach (var line in wrappedCells[c])
                {
                    g.DrawString(line, FontTd, _bInk, new XRect(x + 3, cy, colWidths[c] - 6, 10.5), fmt);
                    cy += 10.5;
                }
                g.DrawLine(_pBorder, x, _y, x, _y + rowH);
                x += colWidths[c];
            }
            g.DrawLine(_pBorder, Margin + _contentWidth, _y, Margin + _contentWidth, _y + rowH);
            g.DrawLine(_pBorder, Margin, _y + rowH, Margin + _contentWidth, _y + rowH);
            _y += rowH;
        }
        _y += 6;
    }

    public byte[] Finish()
    {
        _gfx?.Dispose();
        _gfx = null;

        int total = _pages.Count;
        for (int i = 0; i < total; i++)
        {
            var page = _pages[i];
            using var g = XGraphics.FromPdfPage(page, XGraphicsPdfPageOptions.Append);
            double pw = page.Width.Point;
            double ph = page.Height.Point;
            double fy = ph - Margin - 10;
            g.DrawLine(_pBorder, Margin, fy - 4, pw - Margin, fy - 4);
            g.DrawString(_footerLeft, FontFooter, _bSlate, new XRect(Margin, fy, pw - 2 * Margin - 90, 12), XStringFormats.TopLeft);
            g.DrawString($"Trang {i + 1} / {total}", FontFooter, _bSlate, new XRect(pw - Margin - 90, fy, 90, 12), XStringFormats.TopRight);
        }

        using var ms = new MemoryStream();
        _doc.Save(ms, false);
        return ms.ToArray();
    }

    public void Dispose()
    {
        _gfx?.Dispose();
        _doc.Dispose();
    }

    private static string Truncate(XGraphics g, string text, XFont font, double maxWidth)
    {
        if (string.IsNullOrEmpty(text)) return "";
        if (g.MeasureString(text, font).Width <= maxWidth) return text;
        int len = text.Length;
        while (len > 1 && g.MeasureString(text[..len] + "…", font).Width > maxWidth) len--;
        return len <= 1 ? text[..1] : text[..len] + "…";
    }

    private static List<string> WrapText(XGraphics g, string text, XFont font, double maxWidth, int maxLines)
    {
        var result = new List<string>();
        if (string.IsNullOrWhiteSpace(text)) { result.Add(""); return result; }
        var clean = text.Replace('\r', ' ').Replace('\n', ' ').Trim();
        if (g.MeasureString(clean, font).Width <= maxWidth) { result.Add(clean); return result; }

        var words = clean.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var cur = "";
        foreach (var w in words)
        {
            var candidate = cur.Length == 0 ? w : $"{cur} {w}";
            if (g.MeasureString(candidate, font).Width <= maxWidth)
            {
                cur = candidate;
            }
            else
            {
                if (cur.Length > 0)
                {
                    result.Add(cur);
                    if (result.Count >= maxLines)
                    {
                        result[^1] = Truncate(g, result[^1] + " " + w, font, maxWidth);
                        return result;
                    }
                    cur = g.MeasureString(w, font).Width <= maxWidth ? w : Truncate(g, w, font, maxWidth);
                }
                else
                {
                    result.Add(Truncate(g, w, font, maxWidth));
                    if (result.Count >= maxLines) return result;
                    cur = "";
                }
            }
        }
        if (cur.Length > 0 && result.Count < maxLines) result.Add(cur);
        return result.Count == 0 ? new List<string> { "" } : result;
    }

    private sealed class TvanTrueTypeFontResolver : IFontResolver
    {
        private readonly byte[] _regular;
        private readonly byte[] _bold;
        private readonly byte[] _italic;

        public string DefaultFontName => FontFamilyName;

        public TvanTrueTypeFontResolver()
        {
            _regular = LoadFirstFont(
                "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
                "/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf",
                @"C:\Windows\Fonts\arial.ttf",
                @"C:\Windows\Fonts\segoeui.ttf",
                @"C:\Windows\Fonts\tahoma.ttf");

            _bold = LoadFirstFontOrNull(
                "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",
                "/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf",
                @"C:\Windows\Fonts\arialbd.ttf",
                @"C:\Windows\Fonts\segoeuib.ttf",
                @"C:\Windows\Fonts\tahomabd.ttf") ?? _regular;

            _italic = LoadFirstFontOrNull(
                "/usr/share/fonts/truetype/dejavu/DejaVuSans-Oblique.ttf",
                "/usr/share/fonts/truetype/liberation/LiberationSans-Italic.ttf",
                @"C:\Windows\Fonts\ariali.ttf",
                @"C:\Windows\Fonts\segoeuii.ttf") ?? _regular;
        }

        private static byte[] LoadFirstFont(params string[] paths) =>
            LoadFirstFontOrNull(paths) ?? throw new FileNotFoundException($"Không tìm thấy font TrueType Unicode tiếng Việt: {string.Join(", ", paths)}");

        private static byte[]? LoadFirstFontOrNull(params string[] paths)
        {
            foreach (var p in paths)
            {
                if (File.Exists(p)) return File.ReadAllBytes(p);
            }
            return null;
        }

        public byte[] GetFont(string faceName) => faceName switch
        {
            "vt-bold" => _bold,
            "vt-italic" => _italic,
            _ => _regular
        };

        public FontResolverInfo ResolveTypeface(string familyName, bool isBold, bool isItalic)
        {
            if (isBold) return new FontResolverInfo("vt-bold");
            if (isItalic) return new FontResolverInfo("vt-italic");
            return new FontResolverInfo("vt-regular");
        }
    }
}
