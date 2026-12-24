using MiniTVAN.Services;
using Xunit;

namespace MiniTVAN.Tests;

public sealed class WideTablePdfTests
{
    [Theory]
    [InlineData(24)]
    [InlineData(50)]
    public void Bang_nhieu_cot_van_xuat_duoc_pdf(int columns)
    {
        var headers = Enumerable.Range(1, columns).Select(i => i == 1 ? "1" : new string('a', 60)).ToList();
        var rows = new List<List<object?>> { headers.Select(h => (object?)h).ToList() };
        var bytes = new ExportService(null!, null!).ExportTablePdf(new TableExportRequest("Bảng rộng", headers, rows));
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
    }
}
