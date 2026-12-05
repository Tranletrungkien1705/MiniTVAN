using Microsoft.EntityFrameworkCore;
using MiniTVAN.Models;

namespace MiniTVAN.Data;

public partial class AppDbContext
{
    // MstProvinces và InvoiceLicenses hợp nhất vào AppDbContext.cs
    public DbSet<MstDepartment> MstDepartments => Set<MstDepartment>();
    public DbSet<MstCountry> MstCountries => Set<MstCountry>();
    public DbSet<MstNntType> MstNntTypes => Set<MstNntType>();
    public DbSet<MstCustomerNntType> MstCustomerNntTypes => Set<MstCustomerNntType>();
    public DbSet<SysModule> SysModules => Set<SysModule>();
    public DbSet<SysObjectInModule> SysObjectInModules => Set<SysObjectInModule>();
    // InvoiceLicenses hợp nhất vào AppDbContext.cs

    private void OnModelCreatingTurboBWave3(ModelBuilder b)
    {
        // MstProvince đã cấu hình trong AppDbContext.cs

        b.Entity<MstDepartment>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.DepartmentCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<MstCountry>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.CountryCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<MstNntType>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.NNTType }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<MstCustomerNntType>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.CustomerNNTType }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<SysModule>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ModuleCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        b.Entity<SysObjectInModule>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ModuleCode, x.ObjectCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

        // InvoiceLicense đã cấu hình trong AppDbContext.cs
    }
}
