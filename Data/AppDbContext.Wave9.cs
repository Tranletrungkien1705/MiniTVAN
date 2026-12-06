using Microsoft.EntityFrameworkCore;
using MiniTVAN.Models;

namespace MiniTVAN.Data;

/// <summary>
/// Phần mở rộng DbContext cho các bảng bổ sung (MediaAssets, EmailTemplateDesigns, InvoiceCellTemplates).
/// </summary>
public partial class AppDbContext
{
    /// <summary>Bảng tệp tin và logo doanh nghiệp (CKFinder).</summary>
    public DbSet<MediaAsset> MediaAssets => Set<MediaAsset>();
    /// <summary>Bảng mẫu thiết kế Email giao dịch song ngữ.</summary>
    public DbSet<EmailTemplateDesign> EmailTemplateDesigns => Set<EmailTemplateDesign>();
    /// <summary>Bảng cấu hình ô lưới chi tiết hàng hóa (TD_*).</summary>
    public DbSet<InvoiceCellTemplate> InvoiceCellTemplates => Set<InvoiceCellTemplate>();

    /// <summary>
    /// Cấu hình khóa, chỉ mục và bộ lọc Multi-tenant cho các thực thể Wave 9.
    /// </summary>
    private void OnModelCreatingWave9(ModelBuilder b)
    {
        b.Entity<MediaAsset>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.FileCode }).IsUnique();
            e.HasIndex(x => new { x.OrgId, x.Folder });
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<EmailTemplateDesign>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.TemplateCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<InvoiceCellTemplate>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.TemplateKey }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
    }
}
