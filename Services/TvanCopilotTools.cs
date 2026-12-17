using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Models;
using VinaCore.Core;
using VinaCore.Core.Copilot;

namespace MiniTVAN.Services;

public static class TvanPlatformRegistration
{
    public static IServiceCollection AddMiniTvanVinaPlatform(this IServiceCollection services, string connectionString)
    {
        services.AddSingleton<IVinaCopilotTool, TvanCheckCqtTransmissionStatusTool>();
        services.AddSingleton<IVinaCopilotTool, TvanListFailedMessagesTool>();
        services.AddSingleton<IVinaCopilotTool, TvanGenerateLegalDocLinkTool>();
        services.AddSingleton<IVinaCopilotTool, TvanRetryFailedMessageTool>();

        services.AddVinaCorePlatform(opts =>
        {
            opts.ConnectionString = connectionString;
            opts.SystemCode = "MiniTVAN";
            opts.Persona = new VinaCopilotPersona(
                BotName: "TvanCopilot",
                SystemCode: "MiniTVAN",
                RoleTitle: "Trợ lý Vận hành TVAN & Kế toán thuế",
                WelcomeMessage: "Xin chào! Tôi là TvanCopilot — trợ lý Truyền nhận Hilo CQT TT78 & Kế toán Hóa đơn Điện tử. Bạn có thể kiểm tra trạng thái truyền nhận CQT 202/203/204/301, liệt kê thông điệp lỗi 204, lấy link tải 4 mẫu văn bản pháp lý TT78 (.pdf/.docx), hoặc gửi lại thông điệp lỗi (qua Thẻ Xác Nhận).",
                SuggestedPrompts:
                [
                    "Kiểm tra trạng thái truyền nhận Hilo CQT",
                    "Liệt kê các thông điệp TVAN bị lỗi hoặc chờ retry",
                    "Tạo link tải 4 mẫu biên bản và quyết định pháp lý TT78",
                    "Retry gửi lại thông điệp đang chờ"
                ],
                SystemInstruction: "Luôn trả lời chính xác dựa trên hàng đợi truyền nhận TvanTransmissionQueue, trạng thái hóa đơn TT78 2.1.0 và các văn bản pháp lý trong MiniTVAN.");
            opts.ResolveActor = TvanActorAuth.ResolveActor;
        });

        return services;
    }
}

internal static partial class TvanToolHelpers
{
    public static string GetString(IReadOnlyDictionary<string, object?> args, params string[] keys)
    {
        foreach (var k in keys)
        {
            if (args.TryGetValue(k, out var val) && val is not null)
            {
                var s = val.ToString()?.Trim();
                if (!string.IsNullOrEmpty(s)) return s;
            }
        }
        return string.Empty;
    }

    public static int? ExtractQueueId(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var m = QueueIdRegex().Match(raw);
        return m.Success && int.TryParse(m.Groups[1].Value, out var id) ? id : null;
    }

    public static string? ExtractMsgToken(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var m = MsgTokenRegex().Match(raw);
        return m.Success ? m.Value : null;
    }

    [GeneratedRegex(@"(?:#|id[:=\s]+)(\d+)\b", RegexOptions.IgnoreCase)]
    private static partial Regex QueueIdRegex();

    [GeneratedRegex(@"\b(?:INV|TD)\w{3,25}\b", RegexOptions.IgnoreCase)]
    private static partial Regex MsgTokenRegex();
}

public sealed class TvanCheckCqtTransmissionStatusTool(IServiceScopeFactory scopeFactory) : IVinaCopilotTool
{
    public string Name => "check_cqt_transmission_status";
    public string DisplayName => "Kiểm tra trạng thái truyền nhận CQT";
    public string Description => "Thống kê và tra cứu trạng thái truyền nhận hóa đơn điện tử sang Hilo CQT (202/203/204/301).";
    public CopilotAccessMode AccessMode => CopilotAccessMode.ReadOnly;
    public IReadOnlyList<string> AllowedRoles => ["Vận hành TVAN", "Kế toán thuế", "Admin", "Guest"];
    public IReadOnlyList<VinaCopilotParameter> Parameters =>
    [
        new("mst", "string", "Mã số thuế người nộp thuế cần lọc (tùy chọn)", false),
        new("query", "string", "Từ khóa tìm kiếm mã thông điệp / hóa đơn", false)
    ];
    public IReadOnlyList<string> VietnameseKeywords =>
        ["trang thai", "truyen nhan", "cqt", "hilo", "transmission status", "202", "203", "301"];

    public async Task<CopilotToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, object?> arguments,
        CopilotActorContext actor,
        CancellationToken ct = default)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var mst = TvanToolHelpers.GetString(arguments, "mst");
        var q = db.TvanTransmissionQueue.AsNoTracking().OrderByDescending(x => x.Id).AsQueryable();
        if (!string.IsNullOrWhiteSpace(mst))
        {
            q = q.Where(x => x.Mst.Contains(mst));
        }

        var items = await q.Take(10).AsNoTracking().ToListAsync(ct);
        var accepted = await db.TvanTransmissionQueue.AsNoTracking().CountAsync(x => x.Status == "ACCEPTED", ct);
        var pendingRetry = await db.TvanTransmissionQueue.AsNoTracking().CountAsync(x => x.Status == "RETRY_SCHEDULED" || x.Status == "FAILED" || x.ResponseCode == "204", ct);
        var totalInvoices = await db.Invoices.AsNoTracking().CountAsync(ct);
        var acceptedInvoices = await db.Invoices.AsNoTracking().CountAsync(i => i.Status == InvoiceStatus.Accepted, ct);

        var rows = items.Select(x => (IReadOnlyList<string>)
        [
            $"#{x.Id}",
            x.InvoiceCode,
            $"{x.Symbol}/{x.InvoiceNo}",
            $"TT{x.MessageType}",
            x.MTDiep,
            x.Status,
            x.ResponseCode,
            x.AttemptCount.ToString()
        ]).ToList();

        return new CopilotToolResult(
            Summary: $"Truyền nhận Hilo CQT: {accepted} thông điệp ACCEPTED (202/203/301), {pendingRetry} thông điệp đang lỗi/chờ retry (204). Tổng hóa đơn trong hệ thống: {acceptedInvoices}/{totalInvoices} đã được CQT cấp mã.",
            Table: rows.Count > 0
                ? new CopilotTableData("Trạng thái truyền nhận Hilo CQT", ["Queue", "Mã HĐ", "Ký hiệu/Số", "Loại TĐ", "Mã thông điệp", "Trạng thái", "Mã KQ", "Số lần thử"], rows)
                : null,
            ExportLinks:
            [
                new CopilotExportLink("Xuất Excel TVAN (.xlsx)", "xlsx", "/api/v1/export/tvan.xlsx"),
                new CopilotExportLink("In PDF Truyền nhận TCT (.pdf)", "pdf", "/api/v1/export/tvan.pdf")
            ]);
    }
}

public sealed class TvanListFailedMessagesTool(IServiceScopeFactory scopeFactory) : IVinaCopilotTool
{
    public string Name => "list_failed_tvan_messages";
    public string DisplayName => "Danh sách thông điệp TVAN lỗi / chờ Retry";
    public string Description => "Liệt kê các thông điệp truyền nhận Hilo CQT trả mã lỗi 204, FAILED hoặc đang xếp lịch retry.";
    public CopilotAccessMode AccessMode => CopilotAccessMode.ReadOnly;
    public IReadOnlyList<string> AllowedRoles => ["Vận hành TVAN", "Kế toán thuế", "Admin"];
    public IReadOnlyList<VinaCopilotParameter> Parameters =>
    [
        new("query", "string", "Từ khóa tìm kiếm thông điệp lỗi", false)
    ];
    public IReadOnlyList<string> VietnameseKeywords =>
        ["thong diep loi", "bi loi", "liet ke", "danh sach loi", "cho retry", "failed message", "ma 204", "loi 204"];

    public async Task<CopilotToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, object?> arguments,
        CopilotActorContext actor,
        CancellationToken ct = default)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var failed = await db.TvanTransmissionQueue.AsNoTracking()
            .Where(x => x.Status == "FAILED" || x.Status == "RETRY_SCHEDULED" || x.ResponseCode == "204" || x.Status == "QUEUED")
            .OrderByDescending(x => x.Id)
            .Take(15)
            .ToListAsync(ct);

        var rows = failed.Select(x => (IReadOnlyList<string>)
        [
            $"#{x.Id}",
            x.InvoiceCode,
            x.MTDiep,
            x.Status,
            x.ResponseCode,
            $"{x.AttemptCount}/{x.MaxAttempts}",
            x.LastError ?? x.ResponseDetail ?? "Chờ gửi Hilo CQT"
        ]).ToList();

        return new CopilotToolResult(
            Summary: failed.Count > 0
                ? $"Phát hiện {failed.Count} thông điệp TVAN đang lỗi/chờ retry (ví dụ #{failed[0].Id} {failed[0].InvoiceCode} mã {failed[0].ResponseCode})."
                : "Không có thông điệp TVAN nào đang lỗi hoặc chờ retry — tất cả đều đã CQT chấp nhận.",
            Table: rows.Count > 0
                ? new CopilotTableData("Thông điệp TVAN lỗi / chờ Retry (204)", ["Queue", "Mã HĐ", "Mã thông điệp", "Trạng thái", "Mã KQ", "Thử lại", "Chi tiết lỗi"], rows)
                : null,
            ExportLinks:
            [
                new CopilotExportLink("Xuất Excel Nhật ký TVAN", "xlsx", "/api/v1/export/tvan.xlsx"),
                new CopilotExportLink("In PDF Truyền nhận", "pdf", "/api/v1/export/tvan.pdf")
            ]);
    }
}

public sealed class TvanGenerateLegalDocLinkTool(IServiceScopeFactory scopeFactory) : IVinaCopilotTool
{
    public string Name => "generate_legal_doc_link";
    public string DisplayName => "Tạo link 4 mẫu Biên bản & QĐ Pháp lý TT78";
    public string Description => "Trả về liên kết tải trực tiếp PDF & Word (.docx) cho Biên bản điều chỉnh, Biên bản hủy, Biên bản thay thế hóa đơn và Quyết định áp dụng HĐĐT.";
    public CopilotAccessMode AccessMode => CopilotAccessMode.ReadOnly;
    public IReadOnlyList<string> AllowedRoles => ["Vận hành TVAN", "Kế toán thuế", "Admin", "Guest"];
    public IReadOnlyList<VinaCopilotParameter> Parameters =>
    [
        new("invoiceCode", "string", "Mã hoặc số hóa đơn cần xuất biên bản (tùy chọn)", false),
        new("query", "string", "Loại biên bản hoặc thông tin hóa đơn", false)
    ];
    public IReadOnlyList<string> VietnameseKeywords =>
        ["bien ban", "quyet dinh", "phap ly", "legal doc", "dieu chinh", "bien ban huy", "thay the", "tao link", "mau van ban"];

    public async Task<CopilotToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, object?> arguments,
        CopilotActorContext actor,
        CancellationToken ct = default)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var query = TvanToolHelpers.GetString(arguments, "query");
        var code = TvanToolHelpers.GetString(arguments, "invoiceCode", "code");
        if (string.IsNullOrWhiteSpace(code))
        {
            code = TvanToolHelpers.ExtractMsgToken(query) ?? string.Empty;
        }

        Invoice? inv = null;
        if (!string.IsNullOrWhiteSpace(code))
        {
            var cLower = code.ToLowerInvariant();
            inv = await db.Invoices.AsNoTracking().Include(i => i.Nnt)
                .FirstOrDefaultAsync(i => (i.InvoiceCode != null && i.InvoiceCode.ToLower().Contains(cLower)) || (i.No != null && i.No.ToLower().Contains(cLower)), ct);
        }
        inv ??= await db.Invoices.AsNoTracking().Include(i => i.Nnt).OrderBy(i => i.Id).FirstOrDefaultAsync(ct);

        var invId = inv?.Id ?? 1;
        var mst = inv?.Nnt?.Mst ?? (await db.Nnts.AsNoTracking().OrderBy(n => n.Id).FirstOrDefaultAsync(ct))?.Mst ?? "0101243150";
        var invLabel = $"{inv?.Symbol ?? "1C26TAA"}/{inv?.No ?? "00000001"}";

        var adjPdf = $"/api/v1/legal-docs/bien-ban-dieu-chinh/{invId}.pdf";
        var adjDocx = $"/api/v1/legal-docs/bien-ban-dieu-chinh/{invId}.docx";
        var cancelPdf = $"/api/v1/legal-docs/bien-ban-huy/{invId}.pdf";
        var cancelDocx = $"/api/v1/legal-docs/bien-ban-huy/{invId}.docx";
        var repPdf = $"/api/v1/legal-docs/bien-ban-thay-the/{invId}.pdf";
        var repDocx = $"/api/v1/legal-docs/bien-ban-thay-the/{invId}.docx";
        var decPdf = $"/api/v1/legal-docs/quyet-dinh-su-dung-hddt.pdf?mst={Uri.EscapeDataString(mst)}";
        var decDocx = $"/api/v1/legal-docs/quyet-dinh-su-dung-hddt.docx?mst={Uri.EscapeDataString(mst)}";

        var rows = new List<IReadOnlyList<string>>
        {
            new[] { "1. Biên bản Điều chỉnh HĐĐT", invLabel, adjPdf, adjDocx },
            new[] { "2. Biên bản Hủy HĐĐT", invLabel, cancelPdf, cancelDocx },
            new[] { "3. Biên bản Thay thế HĐĐT", invLabel, repPdf, repDocx },
            new[] { "4. Quyết định áp dụng HĐĐT TT78", $"MST {mst}", decPdf, decDocx }
        };

        return new CopilotToolResult(
            Summary: $"Đã tạo đầy đủ 4 liên kết văn bản pháp lý TT78 (.pdf & .docx) cho hóa đơn {invLabel} (ID #{invId}, MST {mst}).",
            Table: new CopilotTableData("4 Mẫu Văn bản Pháp lý TT78/NĐ123", ["Văn bản", "Đối tượng", "Đường dẫn PDF", "Đường dẫn Word (.docx)"], rows),
            ExportLinks:
            [
                new CopilotExportLink("BB Điều chỉnh (.pdf)", "pdf", adjPdf),
                new CopilotExportLink("BB Hủy (.pdf)", "pdf", cancelPdf),
                new CopilotExportLink("BB Thay thế (.pdf)", "pdf", repPdf),
                new CopilotExportLink("QĐ Áp dụng HĐĐT (.pdf)", "pdf", decPdf)
            ],
            EntityCode: inv?.InvoiceCode ?? invLabel);
    }
}

public sealed class TvanRetryFailedMessageTool(IServiceScopeFactory scopeFactory) : IVinaCopilotTool
{
    public string Name => "retry_failed_tvan_message";
    public string DisplayName => "Retry thông điệp truyền nhận TVAN";
    public string Description => "Gửi lại thông điệp TVAN bị lỗi / mã 204 trong hàng đợi sang cổng Hilo CQT và cập nhật trạng thái xác thực XAdES-BES.";
    public CopilotAccessMode AccessMode => CopilotAccessMode.Mutating;
    public IReadOnlyList<string> AllowedRoles => ["Vận hành TVAN", "Admin"];
    public IReadOnlyList<VinaCopilotParameter> Parameters =>
    [
        new("queueId", "integer", "ID dòng hàng đợi truyền nhận (tùy chọn — bỏ trống tự lấy dòng 204/lỗi mới nhất)", false),
        new("query", "string", "Mô tả yêu cầu retry hoặc mã thông điệp", false)
    ];
    public IReadOnlyList<string> VietnameseKeywords =>
        ["retry", "gui lai", "thu lai", "day lai", "khac phuc", "retransmit"];

    public async Task<CopilotToolResult> ExecuteAsync(
        IReadOnlyDictionary<string, object?> arguments,
        CopilotActorContext actor,
        CancellationToken ct = default)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var tvanSvc = scope.ServiceProvider.GetRequiredService<ITvanService>();

        var query = TvanToolHelpers.GetString(arguments, "query");
        int? targetId = null;
        if (arguments.TryGetValue("queueId", out var qIdObj) && qIdObj is not null && int.TryParse(qIdObj.ToString(), out var parsedId))
        {
            targetId = parsedId;
        }
        targetId ??= TvanToolHelpers.ExtractQueueId(query);

        TvanTransmissionQueueItem? target = null;
        if (targetId.HasValue)
        {
            target = await db.TvanTransmissionQueue.AsNoTracking().FirstOrDefaultAsync(x => x.Id == targetId.Value, ct);
        }

        if (target is null)
        {
            var token = TvanToolHelpers.ExtractMsgToken(query);
            if (!string.IsNullOrWhiteSpace(token))
            {
                var tLower = token.ToLowerInvariant();
                target = await db.TvanTransmissionQueue.AsNoTracking()
                    .FirstOrDefaultAsync(x => x.MTDiep.ToLower().Contains(tLower) || x.InvoiceCode.ToLower().Contains(tLower), ct);
            }
        }

        target ??= await db.TvanTransmissionQueue.AsNoTracking()
            .Where(x => x.Status == "FAILED" || x.Status == "RETRY_SCHEDULED" || x.Status == "QUEUED" || x.ResponseCode == "204")
            .OrderByDescending(x => x.Id)
            .FirstOrDefaultAsync(ct);

        if (target is null)
        {
            return new CopilotToolResult(
                Summary: "Không tìm thấy thông điệp TVAN nào đang lỗi hoặc chờ retry trong hàng đợi.",
                ExportLinks:
                [
                    new CopilotExportLink("Xuất Excel TVAN", "xlsx", "/api/v1/export/tvan.xlsx")
                ]);
        }

        var (ok, msg, updated) = await tvanSvc.RetryHiloQueueItemAsync(target.Id, actor.UserId);
        var finalItem = updated ?? target;
        var rows = new List<IReadOnlyList<string>>
        {
            new[]
            {
                $"#{finalItem.Id}",
                finalItem.InvoiceCode,
                finalItem.MTDiep,
                finalItem.Status,
                finalItem.ResponseCode,
                $"{finalItem.AttemptCount}/{finalItem.MaxAttempts}",
                finalItem.ResponseDetail ?? msg
            }
        };

        return new CopilotToolResult(
            Summary: ok
                ? $"Retry thành công thông điệp #{finalItem.Id} ({finalItem.MTDiep}): {msg}"
                : $"Đã thực hiện retry thông điệp #{finalItem.Id} ({finalItem.MTDiep}): {msg}",
            Table: new CopilotTableData("Kết quả Retry Hilo CQT", ["Queue", "Mã HĐ", "Mã thông điệp", "Trạng thái", "Mã KQ", "Lần thử", "Chi tiết"], rows),
            ExportLinks:
            [
                new CopilotExportLink("Xuất Excel Truyền nhận", "xlsx", "/api/v1/export/tvan.xlsx"),
                new CopilotExportLink("In PDF Báo cáo CQT", "pdf", "/api/v1/export/tvan.pdf")
            ],
            EntityCode: finalItem.MTDiep);
    }
}
