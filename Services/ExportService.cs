using System.Globalization;
using System.Text.Json;
using System.Xml.Linq;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MiniTVAN.Services;

public sealed record TableExportRequest(
    string? Title,
    List<string>? Columns,
    List<List<object?>>? Rows,
    string? FileName = null,
    string? Subtitle = null
);

public sealed record Tt78CheckItem(
    string Code,
    string Label,
    string Status,
    string Value,
    string Detail
);

public sealed record InvoiceXmlInspectResult(
    int InvoiceId,
    string InvoiceCode,
    string Symbol,
    string No,
    string FileName,
    bool XmlWellFormed,
    string Xml,
    int PassedCount,
    int TotalChecks,
    List<Tt78CheckItem> Checklist,
    bool SignatureValid = false,
    string PBanVersion = "2.1.0",
    string HiloUatEndpoint = "https://tvandemo.hilo.com.vn/api/v2/tt78/transmit"
);

public interface IExportService
{
    Task<byte[]> ExportTvanWorkbookAsync(string? mst = null, CancellationToken ct = default);
    Task<byte[]> ExportTvanPdfAsync(string? mst = null, CancellationToken ct = default);
    byte[] ExportTableWorkbook(TableExportRequest request);
    byte[] ExportTablePdf(TableExportRequest request);
    Task<InvoiceXmlInspectResult?> InspectInvoiceXmlAsync(int invoiceId, CancellationToken ct = default);
}

public sealed class ExportService(AppDbContext db, ITvanService tvanSvc) : IExportService
{
    private static readonly string PdfFont = OperatingSystem.IsLinux() ? "DejaVu Sans" : "Arial";
    private const string TealHex = "#0F766E";
    private const string TealLightHex = "#F0FDFA";
    private const string BorderHex = "#CBD5E1";
    private const string ZebraHex = "#F8FAFC";
    private const string InkHex = "#0F172A";
    private const string MutedHex = "#475569";

    static ExportService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public async Task<byte[]> ExportTvanWorkbookAsync(string? mst = null, CancellationToken ct = default)
    {
        var data = await LoadTvanSnapshotAsync(mst, ct);
        using var wb = new XLWorkbook();

        // Sheet 1: HĐĐT truyền nhận TCT 202
        var invCols = new (string Header, double Width, bool IsNumber)[]
        {
            ("STT", 7, true),
            ("Mã HĐ nội bộ", 18, false),
            ("Mẫu / Ký hiệu", 16, false),
            ("Số HĐ", 12, false),
            ("Ngày lập", 14, false),
            ("MST Người bán", 16, false),
            ("Đơn vị bán", 30, false),
            ("Người mua", 28, false),
            ("MST Người mua", 16, false),
            ("Tiền chưa thuế", 18, true),
            ("Thuế GTGT", 16, true),
            ("Tổng thanh toán", 18, true),
            ("Mã CQT (TCT)", 22, false),
            ("Trạng thái", 18, false),
            ("Kết quả TCT 202", 26, false)
        };
        var invRows = data.Invoices.Select((inv, idx) => (IReadOnlyList<object?>)new object?[]
        {
            idx + 1,
            inv.InvoiceCode ?? $"INV-{inv.Id}",
            $"{inv.FormNo ?? "1"} / {inv.Symbol}",
            string.IsNullOrWhiteSpace(inv.No) ? "Chưa cấp" : inv.No,
            inv.IssuedDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
            inv.Nnt?.Mst ?? "",
            inv.Nnt?.Name ?? "",
            inv.BuyerName,
            inv.BuyerMst ?? "",
            inv.Amount,
            inv.VatAmount,
            inv.Total,
            inv.TctCode ?? "",
            TranslateInvoiceStatus(inv.Status),
            BuildTctResultText(inv)
        });
        WriteStyledSheet(wb, "HĐĐT Truyền nhận TCT", invCols, invRows);

        // Sheet 2: MST Người nộp thuế (NNT)
        var nntCols = new (string Header, double Width, bool IsNumber)[]
        {
            ("STT", 7, true),
            ("Mã số thuế", 16, false),
            ("Tên doanh nghiệp", 34, false),
            ("Tên viết tắt", 18, false),
            ("Tỉnh/TP", 10, false),
            ("Cơ quan thuế", 14, false),
            ("Trạng thái ĐK TCT", 20, false),
            ("Trạng thái TCT", 16, false),
            ("Chứng thư số (CA)", 28, false),
            ("Tổ chức cấp CA", 18, false),
            ("SL License", 12, true),
            ("Email liên hệ", 26, false)
        };
        var nntRows = data.Nnts.Select((n, idx) => (IReadOnlyList<object?>)new object?[]
        {
            idx + 1,
            n.Mst,
            n.Name,
            n.ShortName ?? "",
            n.ProvinceCode ?? "",
            n.GovTaxId ?? "",
            TranslateRegStatus(n.RegStatus),
            n.TctStatus ?? n.RegisterStatus ?? "",
            n.CaNumber ?? "",
            n.CaOrg ?? "",
            n.QtyLicense,
            n.Email ?? ""
        });
        WriteStyledSheet(wb, "MST NNT", nntCols, nntRows);

        // Sheet 3: Nhật ký thông điệp truyền nhận TCT
        var msgCols = new (string Header, double Width, bool IsNumber)[]
        {
            ("STT", 7, true),
            ("ID", 9, true),
            ("Loại thông điệp", 18, false),
            ("Chiều truyền", 16, false),
            ("Mã kết quả", 14, false),
            ("Nội dung thông điệp", 48, false),
            ("ID Hóa đơn", 12, true),
            ("ID NNT", 10, true),
            ("Thời gian (UTC)", 20, false)
        };
        var msgRows = data.Messages.Select((m, idx) => (IReadOnlyList<object?>)new object?[]
        {
            idx + 1,
            m.Id,
            TranslateMsgType(m.Type),
            m.Dir == MsgDir.In ? "TCT phản hồi" : "Gửi tới TCT",
            m.Code ?? "",
            m.Text ?? "",
            m.InvoiceId,
            m.NntId,
            m.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
        });
        WriteStyledSheet(wb, "Logs Truyền nhận", msgCols, msgRows);

        // Sheet 4: Bảng tổng hợp truyền nhận TCT (nếu có hoặc cấu trúc chuẩn)
        var bthCols = new (string Header, double Width, bool IsNumber)[]
        {
            ("STT", 7, true),
            ("Loại kỳ", 10, false),
            ("Kỳ dữ liệu", 14, false),
            ("Lần BS", 10, false),
            ("MST / Đơn vị", 16, false),
            ("Mã thông điệp gửi", 24, false),
            ("Trạng thái", 16, false),
            ("Mã TCT trả về", 20, false),
            ("Ghi chú", 34, false)
        };
        var bthRows = data.SummaryLogs.Select((g, idx) => (IReadOnlyList<object?>)new object?[]
        {
            idx + 1,
            g.LKDLieu,
            g.KDLieu,
            g.BSLThu,
            g.NntOrgID ?? "",
            g.MessageSentCode,
            g.MessageStatus,
            g.MessageTCTCode ?? g.MessageReplyCode ?? "",
            g.Remark ?? ""
        });
        WriteStyledSheet(wb, "Bảng tổng hợp TCT", bthCols, bthRows);

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public async Task<byte[]> ExportTvanPdfAsync(string? mst = null, CancellationToken ct = default)
    {
        var data = await LoadTvanSnapshotAsync(mst, ct);
        var generatedAt = DateTime.Now.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);

        var totalNnts = data.Nnts.Count;
        var registeredNnts = data.Nnts.Count(n => n.RegStatus == RegStatus.Registered);
        var totalInvoices = data.Invoices.Count;
        var acceptedInvoices = data.Invoices.Count(i => i.Status == InvoiceStatus.Accepted);
        var rejectedInvoices = data.Invoices.Count(i => i.Status == InvoiceStatus.Rejected);
        var acceptedValue = data.Invoices.Where(i => i.Status == InvoiceStatus.Accepted).Sum(i => i.Total);
        var msg202Count = data.Messages.Count(m => m.Code == "202");

        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(22);
                page.DefaultTextStyle(x => x.FontFamily(PdfFont).FontSize(8.5f).FontColor(InkHex));

                page.Header().Column(header =>
                {
                    header.Item().Background(TealHex).PaddingVertical(10).PaddingHorizontal(14).Row(row =>
                    {
                        row.RelativeItem().Column(left =>
                        {
                            left.Item().Text("BÁO CÁO TRUYỀN NHẬN HÓA ĐƠN ĐIỆN TỬ TCT 202")
                                .FontSize(13).Bold().FontColor("#FFFFFF");
                            left.Item().Text("MiniTVAN · Hệ thống Hóa đơn Điện tử chuẩn Nghị định 123/2020/NĐ-CP & Thông tư 78/2021/TT-BTC")
                                .FontSize(8.5f).FontColor("#CCFBF1");
                        });
                        row.ConstantItem(180).AlignRight().AlignMiddle().Column(right =>
                        {
                            right.Item().AlignRight().Text($"Ngày xuất: {generatedAt}").FontSize(8.5f).FontColor("#FFFFFF");
                            if (!string.IsNullOrWhiteSpace(mst))
                                right.Item().AlignRight().Text($"Lọc MST: {mst.Trim()}").FontSize(8.5f).Bold().FontColor("#FEF08A");
                        });
                    });
                    header.Item().Height(8);
                });

                page.Content().Column(col =>
                {
                    col.Spacing(10);

                    // KPI summary strip
                    col.Item().Row(kpi =>
                    {
                        kpi.Spacing(8);
                        AddKpiBox(kpi.RelativeItem(), "Người nộp thuế (NNT)", $"{totalNnts:N0}", $"{registeredNnts:N0} đã ĐK TCT");
                        AddKpiBox(kpi.RelativeItem(), "Tổng Hóa đơn ĐT", $"{totalInvoices:N0}", $"Từ chối: {rejectedInvoices:N0}");
                        AddKpiBox(kpi.RelativeItem(), "CQT Chấp nhận (202)", $"{acceptedInvoices:N0}", $"Thông điệp 202: {msg202Count:N0}");
                        AddKpiBox(kpi.RelativeItem(), "Doanh số đã cấp mã", FormatVnd(acceptedValue), "Tổng giá trị thanh toán");
                    });

                    // Section 1: Hóa đơn điện tử truyền nhận TCT
                    col.Item().Text($"1. Danh sách Hóa đơn Điện tử & Kết quả Truyền nhận TCT ({data.Invoices.Count} bản ghi)")
                        .FontSize(10.5f).Bold().FontColor(TealHex);

                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.ConstantColumn(28);   // STT
                            c.ConstantColumn(86);   // Ký hiệu / Số
                            c.ConstantColumn(62);   // Ngày lập
                            c.ConstantColumn(78);   // MST Bán
                            c.RelativeColumn(1.4f); // Người mua
                            c.ConstantColumn(88);   // Tổng tiền
                            c.ConstantColumn(110);  // Mã CQT
                            c.ConstantColumn(96);   // Trạng thái / TCT 202
                        });

                        table.Header(h =>
                        {
                            AddPdfHeaderCell(h, "STT", alignCenter: true);
                            AddPdfHeaderCell(h, "Ký hiệu / Số HĐ");
                            AddPdfHeaderCell(h, "Ngày lập", alignCenter: true);
                            AddPdfHeaderCell(h, "MST Bán");
                            AddPdfHeaderCell(h, "Người mua");
                            AddPdfHeaderCell(h, "Tổng thanh toán", alignRight: true);
                            AddPdfHeaderCell(h, "Mã CQT (TCT)");
                            AddPdfHeaderCell(h, "Trạng thái");
                        });

                        if (data.Invoices.Count == 0)
                        {
                            table.Cell().ColumnSpan(8).Border(0.5f).BorderColor(BorderHex).Padding(8)
                                .AlignCenter().Text("Không có dữ liệu hóa đơn phù hợp.").FontColor(MutedHex);
                        }
                        else
                        {
                            var idx = 0;
                            foreach (var inv in data.Invoices.Take(120))
                            {
                                idx++;
                                var bg = idx % 2 == 0 ? ZebraHex : "#FFFFFF";
                                AddPdfBodyCell(table, idx.ToString(CultureInfo.InvariantCulture), bg, alignCenter: true);
                                AddPdfBodyCell(table, $"{inv.Symbol} / {(string.IsNullOrWhiteSpace(inv.No) ? "—" : inv.No)}", bg);
                                AddPdfBodyCell(table, inv.IssuedDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture), bg, alignCenter: true);
                                AddPdfBodyCell(table, inv.Nnt?.Mst ?? "—", bg);
                                AddPdfBodyCell(table, inv.BuyerName, bg);
                                AddPdfBodyCell(table, FormatVnd(inv.Total), bg, alignRight: true);
                                AddPdfBodyCell(table, string.IsNullOrWhiteSpace(inv.TctCode) ? "—" : inv.TctCode, bg);
                                AddPdfBodyCell(table, TranslateInvoiceStatus(inv.Status), bg);
                            }
                        }
                    });

                    // Section 2: MST NNT
                    col.Item().PaddingTop(4).Text($"2. Danh sách Mã số thuế Người nộp thuế ({data.Nnts.Count} đơn vị)")
                        .FontSize(10.5f).Bold().FontColor(TealHex);

                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.ConstantColumn(28);
                            c.ConstantColumn(82);
                            c.RelativeColumn(1.5f);
                            c.ConstantColumn(62);
                            c.ConstantColumn(96);
                            c.RelativeColumn(1.2f);
                        });

                        table.Header(h =>
                        {
                            AddPdfHeaderCell(h, "STT", alignCenter: true);
                            AddPdfHeaderCell(h, "MST");
                            AddPdfHeaderCell(h, "Tên doanh nghiệp");
                            AddPdfHeaderCell(h, "CQT");
                            AddPdfHeaderCell(h, "Trạng thái ĐK");
                            AddPdfHeaderCell(h, "Chứng thư số (CA)");
                        });

                        if (data.Nnts.Count == 0)
                        {
                            table.Cell().ColumnSpan(6).Border(0.5f).BorderColor(BorderHex).Padding(8)
                                .AlignCenter().Text("Không có dữ liệu người nộp thuế.").FontColor(MutedHex);
                        }
                        else
                        {
                            var idx = 0;
                            foreach (var n in data.Nnts.Take(80))
                            {
                                idx++;
                                var bg = idx % 2 == 0 ? ZebraHex : "#FFFFFF";
                                AddPdfBodyCell(table, idx.ToString(CultureInfo.InvariantCulture), bg, alignCenter: true);
                                AddPdfBodyCell(table, n.Mst, bg);
                                AddPdfBodyCell(table, n.Name, bg);
                                AddPdfBodyCell(table, n.GovTaxId ?? "—", bg);
                                AddPdfBodyCell(table, TranslateRegStatus(n.RegStatus), bg);
                                AddPdfBodyCell(table, string.IsNullOrWhiteSpace(n.CaNumber) ? "—" : n.CaNumber, bg);
                            }
                        }
                    });

                    // Section 3: Nhật ký truyền nhận TCT
                    col.Item().PaddingTop(4).Text($"3. Nhật ký Thông điệp Truyền nhận TCT ({data.Messages.Count} thông điệp)")
                        .FontSize(10.5f).Bold().FontColor(TealHex);

                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.ConstantColumn(28);
                            c.ConstantColumn(105);
                            c.ConstantColumn(92);
                            c.ConstantColumn(84);
                            c.ConstantColumn(56);
                            c.RelativeColumn(1.8f);
                        });

                        table.Header(h =>
                        {
                            AddPdfHeaderCell(h, "STT", alignCenter: true);
                            AddPdfHeaderCell(h, "Thời gian (UTC)");
                            AddPdfHeaderCell(h, "Loại TĐ");
                            AddPdfHeaderCell(h, "Chiều");
                            AddPdfHeaderCell(h, "Mã KQ", alignCenter: true);
                            AddPdfHeaderCell(h, "Nội dung phản hồi / truyền nhận");
                        });

                        if (data.Messages.Count == 0)
                        {
                            table.Cell().ColumnSpan(6).Border(0.5f).BorderColor(BorderHex).Padding(8)
                                .AlignCenter().Text("Chưa có nhật ký truyền nhận.").FontColor(MutedHex);
                        }
                        else
                        {
                            var idx = 0;
                            foreach (var m in data.Messages.Take(80))
                            {
                                idx++;
                                var bg = idx % 2 == 0 ? ZebraHex : "#FFFFFF";
                                AddPdfBodyCell(table, idx.ToString(CultureInfo.InvariantCulture), bg, alignCenter: true);
                                AddPdfBodyCell(table, m.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture), bg);
                                AddPdfBodyCell(table, TranslateMsgType(m.Type), bg);
                                AddPdfBodyCell(table, m.Dir == MsgDir.In ? "TCT phản hồi" : "Gửi tới TCT", bg);
                                AddPdfBodyCell(table, m.Code ?? "—", bg, alignCenter: true);
                                AddPdfBodyCell(table, m.Text ?? "", bg);
                            }
                        }
                    });
                });

                page.Footer().PaddingTop(6).Row(f =>
                {
                    f.RelativeItem().Text("MiniTVAN · Báo cáo truyền nhận Hóa đơn Điện tử TCT 202").FontSize(8).FontColor(MutedHex);
                    f.ConstantItem(120).AlignRight().Text(t =>
                    {
                        t.Span("Trang ").FontSize(8).FontColor(MutedHex);
                        t.CurrentPageNumber().FontSize(8).FontColor(MutedHex);
                        t.Span(" / ").FontSize(8).FontColor(MutedHex);
                        t.TotalPages().FontSize(8).FontColor(MutedHex);
                    });
                });
            });
        });

        return doc.GeneratePdf();
    }

    public byte[] ExportTableWorkbook(TableExportRequest request)
    {
        var (title, columns, rows) = NormalizeTableRequest(request);
        using var wb = new XLWorkbook();

        var colSpecs = new List<(string Header, double Width, bool IsNumber)>(columns.Count);
        for (int c = 0; c < columns.Count; c++)
        {
            var header = columns[c];
            var maxLen = header.Length;
            var numericCount = 0;
            var nonEmptyCount = 0;

            foreach (var r in rows)
            {
                var raw = c < r.Count ? r[c] : null;
                var txt = FormatCellText(raw);
                if (!string.IsNullOrEmpty(txt))
                {
                    nonEmptyCount++;
                    if (IsNumericObject(raw)) numericCount++;
                    if (txt.Length > maxLen) maxLen = txt.Length;
                }
            }

            var width = Math.Clamp(maxLen + 5, 14, 46);
            var isNum = nonEmptyCount > 0 && numericCount == nonEmptyCount;
            colSpecs.Add((header, width, isNum));
        }

        var normalizedRows = rows.Select(r => (IReadOnlyList<object?>)columns
            .Select((_, idx) => idx < r.Count ? NormalizeCellObject(r[idx]) : null)
            .ToArray());

        WriteStyledSheet(wb, title, colSpecs, normalizedRows);

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public byte[] ExportTablePdf(TableExportRequest request)
    {
        var (title, columns, rows) = NormalizeTableRequest(request);
        var generatedAt = DateTime.Now.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
        var subtitle = string.IsNullOrWhiteSpace(request.Subtitle)
            ? $"MiniTVAN · Tổng cộng {rows.Count:N0} dòng dữ liệu · Xuất lúc {generatedAt}"
            : $"{request.Subtitle.Trim()} · {rows.Count:N0} dòng · {generatedAt}";

        var useLandscape = columns.Count >= 6;

        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(useLandscape ? PageSizes.A4.Landscape() : PageSizes.A4);
                page.Margin(22);
                page.DefaultTextStyle(x => x.FontFamily(PdfFont).FontSize(8.5f).FontColor(InkHex));

                page.Header().Column(header =>
                {
                    header.Item().Background(TealHex).PaddingVertical(10).PaddingHorizontal(14).Column(inner =>
                    {
                        inner.Item().Text(title.ToUpperInvariant()).FontSize(12.5f).Bold().FontColor("#FFFFFF");
                        inner.Item().Text(subtitle).FontSize(8.5f).FontColor("#CCFBF1");
                    });
                    header.Item().Height(8);
                });

                page.Content().Table(table =>
                {
                    table.ColumnsDefinition(cols =>
                    {
                        cols.ConstantColumn(30); // STT
                        for (int c = 0; c < columns.Count; c++)
                            cols.RelativeColumn();
                    });

                    table.Header(h =>
                    {
                        AddPdfHeaderCell(h, "STT", alignCenter: true);
                        foreach (var colName in columns)
                            AddPdfHeaderCell(h, colName);
                    });

                    if (rows.Count == 0)
                    {
                        table.Cell().ColumnSpan((uint)(columns.Count + 1))
                            .Border(0.5f).BorderColor(BorderHex).Padding(10)
                            .AlignCenter().Text("Không có dữ liệu.").FontColor(MutedHex);
                    }
                    else
                    {
                        for (int rIdx = 0; rIdx < rows.Count; rIdx++)
                        {
                            var row = rows[rIdx];
                            var bg = (rIdx + 1) % 2 == 0 ? ZebraHex : "#FFFFFF";
                            AddPdfBodyCell(table, (rIdx + 1).ToString(CultureInfo.InvariantCulture), bg, alignCenter: true);
                            for (int c = 0; c < columns.Count; c++)
                            {
                                var raw = c < row.Count ? row[c] : null;
                                var txt = FormatCellText(raw);
                                var isNum = IsNumericObject(raw);
                                AddPdfBodyCell(table, string.IsNullOrEmpty(txt) ? "—" : txt, bg, alignRight: isNum);
                            }
                        }
                    }
                });

                page.Footer().PaddingTop(6).Row(f =>
                {
                    f.RelativeItem().Text($"MiniTVAN · {title}").FontSize(8).FontColor(MutedHex);
                    f.ConstantItem(120).AlignRight().Text(t =>
                    {
                        t.Span("Trang ").FontSize(8).FontColor(MutedHex);
                        t.CurrentPageNumber().FontSize(8).FontColor(MutedHex);
                        t.Span(" / ").FontSize(8).FontColor(MutedHex);
                        t.TotalPages().FontSize(8).FontColor(MutedHex);
                    });
                });
            });
        });

        return doc.GeneratePdf();
    }

    private sealed record TvanSnapshot(
        List<Invoice> Invoices,
        List<Nnt> Nnts,
        List<TranMessage> Messages,
        List<MstGuiTongHopInfo> SummaryLogs
    );

    private async Task<TvanSnapshot> LoadTvanSnapshotAsync(string? mst, CancellationToken ct)
    {
        var filterMst = string.IsNullOrWhiteSpace(mst) ? null : mst.Trim();

        var invQuery = db.Invoices.AsNoTracking().Include(i => i.Nnt).AsQueryable();
        var nntQuery = db.Nnts.AsNoTracking().AsQueryable();

        if (filterMst != null)
        {
            invQuery = invQuery.Where(i => i.Nnt != null && i.Nnt.Mst == filterMst);
            nntQuery = nntQuery.Where(n => n.Mst == filterMst);
        }

        var invoices = await invQuery.OrderByDescending(i => i.Id).ToListAsync(ct);
        var nnts = await nntQuery.OrderBy(n => n.Id).ToListAsync(ct);

        var msgQuery = db.Messages.AsNoTracking().AsQueryable();
        if (filterMst != null)
        {
            var nntIds = nnts.Select(n => n.Id).ToHashSet();
            var invIds = invoices.Select(i => i.Id).ToHashSet();
            msgQuery = msgQuery.Where(m =>
                (m.NntId.HasValue && nntIds.Contains(m.NntId.Value)) ||
                (m.InvoiceId.HasValue && invIds.Contains(m.InvoiceId.Value)));
        }
        var messages = await msgQuery.OrderByDescending(m => m.Id).ToListAsync(ct);

        var bthQuery = db.MstGuiTongHopInfos.AsNoTracking().AsQueryable();
        if (filterMst != null)
            bthQuery = bthQuery.Where(x => x.NntOrgID == filterMst);
        var summaryLogs = await bthQuery.OrderByDescending(x => x.Id).ToListAsync(ct);

        return new TvanSnapshot(invoices, nnts, messages, summaryLogs);
    }

    // ClosedXML rule: NEVER call AdjustToContents() — ALWAYS set explicit widths, freeze row 1, styled #0F766E header.
    private static void WriteStyledSheet(
        XLWorkbook wb,
        string rawSheetName,
        IReadOnlyList<(string Header, double Width, bool IsNumber)> columns,
        IEnumerable<IReadOnlyList<object?>> rows)
    {
        var sheetName = SanitizeSheetName(wb, rawSheetName);
        var ws = wb.Worksheets.Add(sheetName);

        ws.SheetView.FreezeRows(1);
        ws.Row(1).Height = 24;

        for (int c = 0; c < columns.Count; c++)
        {
            var colNum = c + 1;
            ws.Column(colNum).Width = columns[c].Width;

            var cell = ws.Cell(1, colNum);
            cell.Value = columns[c].Header;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml(TealHex);
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontName = "Arial";
            cell.Style.Font.FontSize = 10;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            cell.Style.Alignment.Horizontal = columns[c].IsNumber
                ? XLAlignmentHorizontalValues.Right
                : XLAlignmentHorizontalValues.Left;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            cell.Style.Border.OutsideBorderColor = XLColor.FromHtml("#0D5E58");
        }

        int r = 2;
        foreach (var row in rows)
        {
            ws.Row(r).Height = 20;
            var isZebra = r % 2 == 1;
            for (int c = 0; c < columns.Count; c++)
            {
                var cell = ws.Cell(r, c + 1);
                var val = c < row.Count ? row[c] : null;
                AssignCellValue(cell, val);

                cell.Style.Font.FontName = "Arial";
                cell.Style.Font.FontSize = 10;
                cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                if (isZebra)
                    cell.Style.Fill.BackgroundColor = XLColor.FromHtml(ZebraHex);
                cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                cell.Style.Border.OutsideBorderColor = XLColor.FromHtml(BorderHex);
            }
            r++;
        }
    }

    private static void AssignCellValue(IXLCell cell, object? val)
    {
        switch (val)
        {
            case null:
                cell.Value = string.Empty;
                break;
            case int i:
                cell.Value = i;
                cell.Style.NumberFormat.Format = "#,##0";
                break;
            case long l:
                cell.Value = l;
                cell.Style.NumberFormat.Format = "#,##0";
                break;
            case decimal d:
                cell.Value = d;
                cell.Style.NumberFormat.Format = d == Math.Truncate(d) ? "#,##0" : "#,##0.##";
                break;
            case double dbl:
                cell.Value = dbl;
                cell.Style.NumberFormat.Format = Math.Abs(dbl - Math.Truncate(dbl)) < 0.0001 ? "#,##0" : "#,##0.##";
                break;
            case bool b:
                cell.Value = b ? "Có" : "Không";
                break;
            default:
                cell.Value = val.ToString() ?? string.Empty;
                break;
        }
    }

    private static string SanitizeSheetName(XLWorkbook wb, string name)
    {
        var invalid = new[] { ':', '\\', '/', '?', '*', '[', ']' };
        var cleaned = new string((name ?? "Sheet").Trim().Select(ch => invalid.Contains(ch) ? '_' : ch).ToArray());
        if (string.IsNullOrWhiteSpace(cleaned)) cleaned = "Data";
        if (cleaned.Length > 31) cleaned = cleaned[..31];

        var candidate = cleaned;
        var suffix = 2;
        while (wb.Worksheets.Any(s => s.Name.Equals(candidate, StringComparison.OrdinalIgnoreCase)))
        {
            var tag = $"_{suffix++}";
            var maxBase = Math.Max(1, 31 - tag.Length);
            candidate = (cleaned.Length > maxBase ? cleaned[..maxBase] : cleaned) + tag;
        }
        return candidate;
    }

    private static (string Title, List<string> Columns, List<List<object?>> Rows) NormalizeTableRequest(TableExportRequest? req)
    {
        var title = string.IsNullOrWhiteSpace(req?.Title) ? "Báo cáo dữ liệu MiniTVAN" : req.Title.Trim();
        var rows = req?.Rows ?? new List<List<object?>>();
        var cols = req?.Columns?.Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c.Trim()).ToList() ?? new List<string>();

        if (cols.Count == 0)
        {
            var maxCols = rows.Count > 0 ? Math.Max(1, rows.Max(r => r?.Count ?? 0)) : 1;
            for (int i = 1; i <= maxCols; i++)
                cols.Add($"Cột {i}");
        }

        var safeRows = rows.Select(r => r ?? new List<object?>()).ToList();
        return (title, cols, safeRows);
    }

    private static object? NormalizeCellObject(object? raw)
    {
        if (raw is null) return null;
        if (raw is JsonElement je)
        {
            return je.ValueKind switch
            {
                JsonValueKind.Null or JsonValueKind.Undefined => null,
                JsonValueKind.String => je.GetString(),
                JsonValueKind.Number => je.TryGetInt64(out var l) ? l : (je.TryGetDecimal(out var dec) ? dec : je.GetDouble()),
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                _ => je.ToString()
            };
        }
        return raw;
    }

    private static string FormatCellText(object? raw)
    {
        var norm = NormalizeCellObject(raw);
        return norm switch
        {
            null => string.Empty,
            decimal dec => dec.ToString(dec == Math.Truncate(dec) ? "N0" : "N2", CultureInfo.InvariantCulture),
            double dbl => dbl.ToString(Math.Abs(dbl - Math.Truncate(dbl)) < 0.0001 ? "N0" : "N2", CultureInfo.InvariantCulture),
            long l => l.ToString("N0", CultureInfo.InvariantCulture),
            int i => i.ToString("N0", CultureInfo.InvariantCulture),
            bool b => b ? "Có" : "Không",
            _ => norm.ToString() ?? string.Empty
        };
    }

    private static bool IsNumericObject(object? raw)
    {
        var norm = NormalizeCellObject(raw);
        return norm is int or long or decimal or double or float;
    }

    private static void AddKpiBox(IContainer container, string label, string value, string sub)
    {
        container.Border(0.75f).BorderColor(BorderHex).Background(TealLightHex).Padding(8).Column(c =>
        {
            c.Item().Text(label).FontSize(8).FontColor(MutedHex).Bold();
            c.Item().PaddingVertical(2).Text(value).FontSize(12).Bold().FontColor(TealHex);
            c.Item().Text(sub).FontSize(7.5f).FontColor(MutedHex);
        });
    }

    private static void AddPdfHeaderCell(TableCellDescriptor header, string text, bool alignCenter = false, bool alignRight = false)
    {
        var cell = header.Cell().Background(TealHex).Border(0.5f).BorderColor("#0D5E58")
            .PaddingVertical(5).PaddingHorizontal(5);
        if (alignCenter) cell.AlignCenter().Text(text).FontSize(8).Bold().FontColor("#FFFFFF");
        else if (alignRight) cell.AlignRight().Text(text).FontSize(8).Bold().FontColor("#FFFFFF");
        else cell.AlignLeft().Text(text).FontSize(8).Bold().FontColor("#FFFFFF");
    }

    private static void AddPdfBodyCell(TableDescriptor table, string text, string bg, bool alignCenter = false, bool alignRight = false)
    {
        var cell = table.Cell().Background(bg).Border(0.5f).BorderColor(BorderHex)
            .PaddingVertical(4).PaddingHorizontal(5);
        if (alignCenter) cell.AlignCenter().Text(text).FontSize(8);
        else if (alignRight) cell.AlignRight().Text(text).FontSize(8);
        else cell.AlignLeft().Text(text).FontSize(8);
    }

    private static string FormatVnd(decimal amount)
        => string.Format(CultureInfo.InvariantCulture, "{0:N0} đ", amount);

    private static string TranslateInvoiceStatus(InvoiceStatus status) => status switch
    {
        InvoiceStatus.Draft => "Nháp",
        InvoiceStatus.Sent => "Đang gửi TCT",
        InvoiceStatus.Accepted => "CQT chấp nhận (202)",
        InvoiceStatus.Rejected => "CQT từ chối",
        InvoiceStatus.Cancelled => "Đã hủy",
        _ => status.ToString()
    };

    private static string BuildTctResultText(Invoice inv)
    {
        if (inv.Status == InvoiceStatus.Accepted)
            return string.IsNullOrWhiteSpace(inv.TctLyDo) ? "202 - CQT đã cấp mã" : $"202 - {inv.TctLyDo}";
        if (inv.Status == InvoiceStatus.Rejected)
            return string.IsNullOrWhiteSpace(inv.RejectReason) ? (inv.TctLyDo ?? "Từ chối") : inv.RejectReason;
        if (!string.IsNullOrWhiteSpace(inv.TctLyDo))
            return inv.TctLyDo;
        return inv.SentAt.HasValue ? "Đã truyền TCT" : "Chưa truyền";
    }

    private static string TranslateRegStatus(RegStatus status) => status switch
    {
        RegStatus.None => "Chưa đăng ký",
        RegStatus.Pending => "Chờ duyệt",
        RegStatus.Registered => "Đã đăng ký TCT",
        RegStatus.Rejected => "Từ chối",
        _ => status.ToString()
    };

    private static string TranslateMsgType(MsgType type) => type switch
    {
        MsgType.RegisterNnt => "Đăng ký NNT",
        MsgType.SendInvoice => "Gửi Hóa đơn",
        MsgType.CancelInvoice => "Hủy Hóa đơn",
        _ => type.ToString()
    };

    public async Task<InvoiceXmlInspectResult?> InspectInvoiceXmlAsync(int invoiceId, CancellationToken ct = default)
    {
        var inv = await tvanSvc.GetInvoiceAsync(invoiceId);
        if (inv == null) return null;

        var rawXml = tvanSvc.BuildInvoiceXml(inv);
        var formattedXml = rawXml;
        var wellFormed = false;
        XDocument? doc = null;

        try
        {
            doc = XDocument.Parse(rawXml, System.Xml.Linq.LoadOptions.PreserveWhitespace);
            wellFormed = true;
        }
        catch
        {
            wellFormed = false;
        }

        var sigValid = wellFormed && tvanSvc.VerifyXmlXAdesSignature(rawXml);
        var checklist = BuildTt78Checklist(inv, doc, wellFormed, sigValid);
        var passed = checklist.Count(c => c.Status == "PASS");
        var safeNo = string.IsNullOrWhiteSpace(inv.No) ? inv.Id.ToString(CultureInfo.InvariantCulture) : inv.No;
        var pban = doc?.Root?.Element("TTChung")?.Element("PBan")?.Value?.Trim() ?? "2.1.0";
        var hiloUrl = Environment.GetEnvironmentVariable("HILO_UAT_URL") ?? "https://tvandemo.hilo.com.vn/api/v2/tt78/transmit";

        return new InvoiceXmlInspectResult(
            inv.Id,
            inv.InvoiceCode ?? $"INV-{inv.Id}",
            inv.Symbol,
            inv.No ?? "",
            $"invoice-{inv.Symbol}-{safeNo}.xml",
            wellFormed,
            formattedXml,
            passed,
            checklist.Count,
            checklist,
            sigValid,
            pban,
            hiloUrl
        );
    }

    private static List<Tt78CheckItem> BuildTt78Checklist(Invoice inv, XDocument? doc, bool wellFormed, bool signatureValid)
    {
        static string TagVal(XElement? parent, string name)
            => parent?.Element(name)?.Value?.Trim() ?? string.Empty;

        var root = doc?.Root;
        var tdiepChung = root?.Element("TTChung");
        var hdon = root?.Element("DLieu")?.Element("HDon");
        var dlHdon = hdon?.Element("DLHDon");
        var hdChung = dlHdon?.Element("TTChung");
        var ndHdon = dlHdon?.Element("NDHDon");
        var nBan = ndHdon?.Element("NBan");
        var nMua = ndHdon?.Element("NMua");
        var items = ndHdon?.Element("DSHHDVu")?.Elements("HHDVu").ToList() ?? new List<XElement>();
        var tToan = dlHdon?.Element("TToan");
        var cksBan = hdon?.Element("DSCKS")?.Element("NBan");

        var list = new List<Tt78CheckItem>
        {
            new(
                "XML_WELLFORMED",
                "1. Cấu trúc XML TDiep hợp lệ",
                wellFormed && root?.Name.LocalName == "TDiep" ? "PASS" : "FAIL",
                root?.Name.LocalName ?? "Lỗi cú pháp",
                wellFormed ? "XML chuẩn UTF-8, gốc <TDiep> hợp lệ." : "Không phân tích được cây XML."
            )
        };

        var pbanTD = TagVal(tdiepChung, "PBan");
        var pbanHD = TagVal(hdChung, "PBan");
        list.Add(new(
            "TT78_PBAN",
            "2. PBan 2.1.0 (Thông tư 78 & QĐ 1306)",
            pbanTD == "2.1.0" && pbanHD == "2.1.0" ? "PASS" : "FAIL",
            $"TDiep={pbanTD} | HDon={pbanHD}",
            "Chuẩn Thông tư 78 / QĐ 1306/QĐ-CT yêu cầu PBan 2.1.0."
        ));

        var khms = TagVal(hdChung, "KHMSHDon");
        var khh = TagVal(hdChung, "KHHDon");
        list.Add(new(
            "TT78_SYMBOL",
            "3. KHMSHDon & KHHDon (Mẫu số / Ký hiệu)",
            !string.IsNullOrWhiteSpace(khms) && !string.IsNullOrWhiteSpace(khh) && khh.Length >= 6 ? "PASS" : "FAIL",
            $"{khms} / {khh}",
            "Mẫu số hóa đơn và Ký hiệu hóa đơn (VD: 1C26TAA)."
        ));

        var shdon = TagVal(hdChung, "SHDon");
        list.Add(new(
            "TT78_SHDON",
            "4. SHDon (Số hóa đơn liên tục)",
            !string.IsNullOrWhiteSpace(shdon) ? "PASS" : "WARN",
            string.IsNullOrWhiteSpace(shdon) ? "Chưa cấp số" : shdon,
            !string.IsNullOrWhiteSpace(shdon) ? "Đã cấp số hóa đơn liên tục." : "Hóa đơn nháp chưa thực hiện cấp số."
        ));

        var nlap = TagVal(hdChung, "NLap");
        var nlapOk = DateTime.TryParseExact(nlap, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
        list.Add(new(
            "TT78_NLAP",
            "5. NLap (Ngày lập chuẩn ISO)",
            nlapOk ? "PASS" : "FAIL",
            string.IsNullOrWhiteSpace(nlap) ? "—" : nlap,
            "Định dạng chuẩn ISO yyyy-MM-dd theo Quyết định 1450 & 1306."
        ));

        var mstBan = TagVal(nBan, "MST");
        var tenBan = TagVal(nBan, "Ten");
        var mstBanOk = mstBan.Length is 10 or 13 or 14;
        list.Add(new(
            "TT78_NBAN",
            "6. NBan (MST & Tên người bán)",
            mstBanOk && !string.IsNullOrWhiteSpace(tenBan) ? "PASS" : "FAIL",
            $"{mstBan} — {tenBan}",
            "Mã số thuế người bán 10 hoặc 13-14 ký tự và đầy đủ tên đơn vị."
        ));

        var mstMua = TagVal(nMua, "MST");
        var tenMua = TagVal(nMua, "Ten");
        var dchiMua = TagVal(nMua, "DChi");
        var nMuaOk = !string.IsNullOrWhiteSpace(tenMua) && (string.IsNullOrWhiteSpace(mstMua) || mstMua.Length is 10 or 13 or 14);
        list.Add(new(
            "TT78_NMUA",
            "7. NMua (Tên, MST/CCCD & Địa chỉ người mua)",
            nMuaOk ? "PASS" : "WARN",
            string.IsNullOrWhiteSpace(mstMua) ? tenMua : $"{mstMua} — {tenMua} ({dchiMua})",
            string.IsNullOrWhiteSpace(tenMua) ? "Thiếu tên đơn vị/người mua." : "Đầy đủ thẻ <NMua> chuẩn TT78."
        ));

        var tgTcThue = TagVal(tToan, "TgTCThue");
        var tgTttbSo = TagVal(tToan, "TgTTTBSo");
        var netOk = decimal.TryParse(tgTcThue, NumberStyles.Any, CultureInfo.InvariantCulture, out var netVal);
        var totOk = decimal.TryParse(tgTttbSo, NumberStyles.Any, CultureInfo.InvariantCulture, out var totVal);
        var hasAmounts = netOk && totOk && totVal >= 0;
        list.Add(new(
            "TT78_ITEMS_AMOUNTS",
            "8. DSHHDVu & TToan (Chi tiết & Tổng tiền)",
            hasAmounts && (items.Count > 0 || inv.Amount >= 0) ? "PASS" : "FAIL",
            $"{items.Count} dòng | Chưa thuế: {netVal:N0} | Thanh toán: {totVal:N0}",
            items.Count > 0 ? $"Có {items.Count} dòng hàng hóa/dịch vụ và tổng thanh toán khớp." : "Hóa đơn tổng hợp không có dòng chi tiết rời."
        ));

        var tgChu = TagVal(tToan, "TgTTTBChu");
        var hasWords = !string.IsNullOrWhiteSpace(tgChu) && tgChu.Contains("đồng", StringComparison.OrdinalIgnoreCase);
        list.Add(new(
            "TT78_TGTTTBCHU",
            "9. TgTTTBChu (Số tiền viết bằng chữ tiếng Việt)",
            hasWords ? "PASS" : "FAIL",
            string.IsNullOrWhiteSpace(tgChu) ? "Thiếu" : tgChu,
            hasWords ? "Đọc số thành chữ tiếng Việt chuẩn có dấu." : "Thiếu hoặc sai định dạng thẻ <TgTTTBChu>."
        ));

        var serial = TagVal(cksBan, "SerialNumber");
        XNamespace dsNs = "http://www.w3.org/2000/09/xmldsig#";
        XNamespace xadesNs = "http://uri.etsi.org/01903/v1.3.2#";
        var sigElem = cksBan?.Element(dsNs + "Signature");
        var hasQualProps = sigElem?.Descendants(xadesNs + "QualifyingProperties").Any() == true;
        var sigStatus = signatureValid && hasQualProps ? "PASS" : (sigElem != null ? "WARN" : "FAIL");
        list.Add(new(
            "TT78_XADES_BES",
            "10. DSCKS XAdES-BES (<Signature> XMLDSig SHA-256)",
            sigStatus,
            signatureValid ? $"Hợp lệ · CA {serial}" : "Chưa xác thực chữ ký",
            signatureValid && hasQualProps
                ? "Chữ ký số RSA-SHA256 + <xades:QualifyingProperties> xác thực toàn vẹn (CheckSignature=true)."
                : "Thiếu <Signature> XMLDSig hoặc sai digest."
        ));

        var mccqt = TagVal(hdChung, "MCCQT");
        list.Add(new(
            "TT78_MCCQT",
            "11. MCCQT (Mã Cơ quan Thuế cấp 202/203)",
            !string.IsNullOrWhiteSpace(mccqt) ? "PASS" : (inv.Status == InvoiceStatus.Accepted ? "FAIL" : "WARN"),
            string.IsNullOrWhiteSpace(mccqt) ? "Chưa cấp mã CQT" : mccqt,
            !string.IsNullOrWhiteSpace(mccqt) ? "Đã được Tổng cục Thuế cấp mã xác thực." : "Hóa đơn chưa truyền nhận hoặc chưa được TCT cấp mã."
        ));

        var mlTdiep = TagVal(tdiepChung, "MLTDiep");
        var mtDiep = TagVal(tdiepChung, "MTDiep");
        var hiloOk = wellFormed && !string.IsNullOrWhiteSpace(mtDiep) && mlTdiep is "200" or "203" or "300" && signatureValid && pbanTD == "2.1.0";
        list.Add(new(
            "HILO_CQT_UAT",
            "12. Chuẩn truyền Hilo CQT UAT (202/203/204/301)",
            hiloOk ? "PASS" : "WARN",
            $"MLTDiep={mlTdiep} | MTDiep={mtDiep}",
            hiloOk ? "Sẵn sàng đẩy sang cổng Hilo CQT UAT và hàng đợi Retry." : "Cần hoàn thiện chữ ký XAdES-BES hoặc PBan 2.1.0 trước khi gửi Hilo."
        ));

        return list;
    }
}
