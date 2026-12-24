using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Models;
using MiniTVAN.Services;
using Xunit;

namespace MiniTVAN.Tests;

/// <summary>Hóa đơn nhận từ hệ ngoài (MiniService) và ghi đúng tổ chức của phiên.</summary>
public class BugFixes1224Tests
{
    private const string Mst = "0101243150";
    private static AppDbContext Db(SqliteConnection conn, Guid? org = null)
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options, new TenantContext { OrgId = org ?? TenantContext.DefaultOrgId });
        db.Database.EnsureCreated();
        return db;
    }
    private static SqliteConnection Open() { var c = new SqliteConnection("DataSource=:memory:"); c.Open(); return c; }
    private static readonly List<ExtInvoiceLine> Lines =
    [
        new("Công thay dầu", 2, 200_000, 8, Amount: 400_000, VatAmount: 32_000),
        new("Dầu máy", 4, 250_000, 10, Amount: 1_000_000, VatAmount: 100_000),
        new("Phụ tùng xuất khẩu", 1, 100_000, 0, Amount: 100_000, VatAmount: 0)
    ];

    [Fact]
    public async Task Nhan_hoa_don_giu_du_dong_va_thue_tung_muc()
    {
        using var conn = Open(); using var db = Db(conn);
        var r = await new TvanService(db).ExternalIssueAsync(Mst, "Xưởng", "Khách", null, null, 1_500_000, 8.8m, "RO-1", Lines);
        Assert.True(r.ok, r.msg);
        var inv = await db.Invoices.Include(i => i.Details).SingleAsync();
        Assert.Equal([400_000m, 1_000_000m, 100_000m], inv.Details.OrderBy(d => d.Idx).Select(d => d.ValInvoice));
        Assert.Equal([8m, 10m, 0m], inv.Details.OrderBy(d => d.Idx).Select(d => d.VatRate));
        Assert.Equal((132_000m, 1_632_000m, 32_000m, 100_000m, 100_000m), (inv.VatAmount, inv.Total, inv.ValVat8, inv.ValVat10, inv.ValGoodsNotChargeTax));
    }

    [Fact]
    public async Task Thue_0_phan_tram_giu_nguyen_bo_trong_moi_la_10()
    {
        using var conn = Open(); using var db = Db(conn); var svc = new TvanService(db);
        await svc.ExternalIssueAsync(Mst, null, "Khách", null, null, 1_000_000, 0, "A");
        await svc.ExternalIssueAsync(Mst, null, "Khách", null, null, 1_000_000, null, "B");
        Assert.Equal(1_000_000, (await db.Invoices.SingleAsync(i => i.ExternalRef == "A")).Total);
        Assert.Equal(1_100_000, (await db.Invoices.SingleAsync(i => i.ExternalRef == "B")).Total);
    }

    [Fact]
    public async Task Gui_lai_cung_docRef_tra_hoa_don_cu()
    {
        using var conn = Open(); using var db = Db(conn); var svc = new TvanService(db);
        var a = await svc.ExternalIssueAsync(Mst, null, "Khách", null, null, 1_500_000, 8.8m, "RO-1", Lines);
        var b = await svc.ExternalIssueAsync(Mst, null, "Khách", null, null, 1_500_000, 8.8m, "RO-1", Lines);
        Assert.True(b.ok);
        Assert.Equal((a.id, a.tctCode), (b.id, b.tctCode));
        Assert.False((await svc.ExternalIssueAsync(Mst, null, "Khách", null, null, 900_000, 10, "RO-1")).ok);   // khác số tiền thì báo, không im lặng trả hóa đơn cũ
        Assert.Equal(1, await db.Invoices.CountAsync());
        await svc.CancelAsync(a.id);
        var again = await svc.ExternalIssueAsync(Mst, null, "Khách", null, null, 900_000, 10, "RO-1");
        Assert.True(again.ok); Assert.NotEqual(a.id, again.id);
    }

    [Fact]
    public async Task Bi_tu_choi_roi_gui_lai_thi_sua_tren_chinh_hoa_don_do()
    {
        using var conn = Open(); using var db = Db(conn); var svc = new TvanService(db);
        var bad = await svc.ExternalIssueAsync(Mst, null, "", null, null, 1_000_000, 10, "RO-2");
        Assert.False(bad.ok);
        var good = await svc.ExternalIssueAsync(Mst, null, "Khách", null, null, 1_500_000, 8.8m, "RO-2", Lines);
        Assert.True(good.ok, good.msg); Assert.Equal(bad.id, good.id);
        Assert.Equal(3, await db.InvoiceDtls.CountAsync());
    }

    [Fact]
    public async Task Noi_goi_cu_khong_dong_hoac_dong_khong_khop_van_phat_hanh_duoc()
    {
        using var conn = Open(); using var db = Db(conn); var svc = new TvanService(db);
        Assert.True((await svc.ExternalIssueAsync(Mst, null, "Khách", null, null, 1_000_000, 10, null)).ok);
        Assert.True((await svc.ExternalIssueAsync(Mst, null, "Khách", null, null, 1_000_000, 10, null)).ok);   // không docRef thì không chống trùng
        Assert.True((await svc.ExternalIssueAsync(Mst, null, "Khách", null, null, 1_400_000, 9.43m, "RO-3", [new("Công nội bộ", 1, 2_400_000, 8)])).ok);
        Assert.False((await svc.ExternalIssueAsync(Mst, null, "Khách", null, null, 1_400_000, 10, "RO-4", [new("Sai tổng", 1, 1, 10, Amount: 5)])).ok);
        Assert.Equal(3, await db.Invoices.CountAsync());
    }

    [Fact]
    public async Task OrgId_lay_tu_phien_khong_nhan_tu_nguoi_goi()
    {
        using var conn = Open(); using var db = Db(conn); var other = Guid.NewGuid();
        var n = new Nnt { Mst = Mst, Name = "X", OrgId = other };
        db.Nnts.Add(n); await db.SaveChangesAsync();
        Assert.Equal(TenantContext.DefaultOrgId, n.OrgId);
        n.OrgId = other; n.Name = "Y"; await db.SaveChangesAsync();
        Assert.Equal((TenantContext.DefaultOrgId, "Y"), (n.OrgId, n.Name));
    }

    [Fact]
    public async Task Tep_dinh_kem_chi_don_vi_minh_thay()
    {
        using var conn = Open(); using var a = Db(conn);
        a.TvanMediaBundles.Add(new TvanMediaBundle { Scope = "HD-1", Images = "/a.jpg" }); await a.SaveChangesAsync();
        using var b = Db(conn, Guid.NewGuid());
        Assert.Equal((1, 0), (await a.TvanMediaBundles.CountAsync(), await b.TvanMediaBundles.CountAsync()));
    }
}
