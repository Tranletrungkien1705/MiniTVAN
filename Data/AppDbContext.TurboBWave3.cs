using Microsoft.EntityFrameworkCore;
using MiniTVAN.Models;

namespace MiniTVAN.Data;

public partial class AppDbContext
{
    public DbSet<MstProvince> MstProvinces => Set<MstProvince>();
    public DbSet<MstDepartment> MstDepartments => Set<MstDepartment>();
    public DbSet<MstCountry> MstCountries => Set<MstCountry>();
    public DbSet<MstNntType> MstNntTypes => Set<MstNntType>();
    public DbSet<MstCustomerNntType> MstCustomerNntTypes => Set<MstCustomerNntType>();
    public DbSet<SysModule> SysModules => Set<SysModule>();
    public DbSet<SysObjectInModule> SysObjectInModules => Set<SysObjectInModule>();
    public DbSet<InvoiceLicense> InvoiceLicenses => Set<InvoiceLicense>();

    private void OnModelCreatingTurboBWave3(ModelBuilder b)
    {
        b.Entity<MstProvince>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ProvinceCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });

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

        b.Entity<InvoiceLicense>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.MST }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
    }
}
