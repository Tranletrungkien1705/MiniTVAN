using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Services;
using Xunit;

namespace MiniTVAN.Tests;

[Collection("VinaProcessEnvironment")]
public sealed class SeedAccountTests
{
    [Fact]
    public async Task Production_creates_accounts_only_from_the_environment()
    {
        await using var conn = new SqliteConnection("DataSource=:memory:");
        await conn.OpenAsync();
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        var old = Environment.GetEnvironmentVariable("TVAN_SEED_PASSWORD");
        try
        {
            Environment.SetEnvironmentVariable("TVAN_SEED_PASSWORD", null);
            await Seeder.SeedAsync(db, production: true);
            Assert.Equal(0, await db.SysUserAccounts.CountAsync());

            Environment.SetEnvironmentVariable("TVAN_SEED_PASSWORD", "Thu-Nghiem@2026");
            await Seeder.SeedAsync(db, production: true);
            var users = await db.SysUserAccounts.AsNoTracking().OrderBy(u => u.Id).ToListAsync();
            Assert.NotEmpty(users);
            Assert.All(users, u => Assert.True(TurboBService.VerifyPassword("Thu-Nghiem@2026", u.UserPasswordHash)));
        }
        finally { Environment.SetEnvironmentVariable("TVAN_SEED_PASSWORD", old); }
    }
}
