using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Models;
using MiniTVAN.Services;
using Xunit;

namespace MiniTVAN.Tests;

/// <summary>Unit tests Wave 5 (10 màn Register/Invoice) + Audit Fix Wave 4.</summary>
public class Wave5Tests
{
    private static (AppDbContext db, ITvanService svc, SqliteConnection conn) NewSvc()
    {
        var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var db = new AppDbContext(opt, new TenantContext { OrgId = TenantContext.DefaultOrgId });
        db.Database.EnsureCreated();
        return (db, new TvanService(db), conn);
    }

    [Fact]
    public async Task Wave5_ForgetAndResetPassword_ValidatesAndPreventsReplay()
    {
        var (db, svc, conn) = NewSvc();
        using (conn)
        {
            var (badEmail, errEmail, _) = await svc.CreatePasswordResetAsync("not-an-email");
            Assert.False(badEmail);
            Assert.Contains("ERR_EMAIL_INVALID", errEmail);

            var (ok, _, req) = await svc.CreatePasswordResetAsync("User@Company.VN", "10.0.0.1");
            Assert.True(ok);
            Assert.Equal("user@company.vn", req!.Email);
            Assert.Equal("PENDING", req.Status);

            var (shortPwd, errShort, _) = await svc.ResetPasswordAsync("user@company.vn", req.ResetCode, "123", "123");
            Assert.False(shortPwd);
            Assert.Contains("ERR_PASSWORD_TOO_SHORT", errShort);

            var (mismatch, errMis, _) = await svc.ResetPasswordAsync("user@company.vn", req.ResetCode, "secret123", "secret999");
            Assert.False(mismatch);
            Assert.Contains("ERR_PASSWORD_MISMATCH", errMis);

            var (okReset, _, used) = await svc.ResetPasswordAsync("user@company.vn", req.ResetCode, "NewPass123", "NewPass123");
            Assert.True(okReset);
            Assert.Equal("USED", used!.Status);

            // Replay cùng mã phải bị chặn
            var (replay, errReplay, _) = await svc.ResetPasswordAsync("user@company.vn", req.ResetCode, "Another123", "Another123");
            Assert.False(replay);
            Assert.Contains("ERR_RESET_CODE_USED", errReplay);
        }
    }

    [Fact]
    public async Task Wave5_ActiveAndActiveAccount_UpdatesNntAndLogs()
    {
        var (db, svc, conn) = NewSvc();
        using (conn)
        {
            var (notFound, errNf, _) = await svc.ActivateNntByMstAsync("9999999999");
            Assert.False(notFound);
            Assert.Contains("ERR_NNT_NOT_FOUND", errNf);

            var (_, _, nntId) = await svc.CreateNntAsync(new Nnt { Mst = "0101243150", Name = "Cty Kích Hoạt", Email = "act@dongdo.vn" });
            var (okMst, _, log1) = await svc.ActivateNntByMstAsync("0101243150", "tester");
            Assert.True(okMst);
            Assert.True(log1!.Success);
            Assert.Equal(RegStatus.Registered, (await svc.GetNntAsync(nntId))!.RegStatus);

            // Đăng ký tài khoản + kích hoạt bằng UUID & NetworkID
            var org = new Org { Name = "Org Act", ApiKey = "k_act" };
            db.Orgs.Add(org);
            await db.SaveChangesAsync();
            db.NetworkRegistrations.Add(new NetworkRegistration
            {
                NntId = nntId,
                CreatedOrgId = org.Id,
                Mst = "0101243150",
                OrgName = "Org Act",
                PaymentCode = "PAY-ACT-1",
                VerCode = "UUID-ABC-999",
                UserCode = "admin@dongdo.vn",
                OrderStatus = "PENDING"
            });
            await db.SaveChangesAsync();

            var (badAcc, errAcc, _) = await svc.ActivateAccountAsync("WRONG", org.Id.ToString());
            Assert.False(badAcc);
            Assert.Contains("ERR_ACTIVATION_CODE_INVALID", errAcc);

            var (okAcc, _, log2) = await svc.ActivateAccountAsync("UUID-ABC-999", org.Id.ToString(), "tester");
            Assert.True(okAcc);
            Assert.True(log2!.Success);
            Assert.Equal("ACTIVE_ACCOUNT", log2.ActivationType);
        }
    }

    [Fact]
    public async Task Wave5_VnPayReturn_And_ShowPopupGenNetwork_FullLifecycle()
    {
        var (db, svc, conn) = NewSvc();
        using (conn)
        {
            var (_, _, nntId) = await svc.CreateNntAsync(new Nnt { Mst = "0101243150", Name = "Cty VNPay", QtyLicense = 2 });
            var pkg = new ServicePackage { PackageCode = "TVAN_500", PackageName = "Gói 500", InvoiceQuantity = 500, UnitPrice = 1_000_000m, IsActive = true };
            db.ServicePackages.Add(pkg);
            await db.SaveChangesAsync();

            var (okOrd, _, ord) = await svc.CreatePackageOrderAsync(new PackageOrderCreateInput { TaxCode = "0101243150", PackageId = pkg.Id, Quantity = 1 });
            Assert.True(okOrd);

            // Chữ ký sai -> bị từ chối FlagShowPopup = "0"
            var badInput = new VnPayReturnInput { VnpTxnRef = ord!.OrderCode, VnpResponseCode = "00", VnpAmount = "100000000", VnpSecureHash = "TAMPERED" };
            var (badSig, errSig, badTx) = await svc.ProcessVnPayReturnAsync(badInput);
            Assert.False(badSig);
            Assert.Contains("ERR_VNPAY_SIGNATURE_INVALID", errSig);
            Assert.Equal("0", badTx!.FlagShowPopup);

            // Chữ ký hợp lệ + ResponseCode = "00" -> Paid + cộng quota
            var validInput = new VnPayReturnInput
            {
                VnpTxnRef = ord.OrderCode, VnpResponseCode = "00", VnpAmount = "100000000",
                VnpBankCode = "NCB", VnpTransactionNo = "14102026"
            };
            validInput.VnpSecureHash = svc.ComputeVnPaySignature(validInput);
            var (okVnp, _, okTx) = await svc.ProcessVnPayReturnAsync(validInput);
            Assert.True(okVnp);
            Assert.Equal("1", okTx!.FlagShowPopup);
            Assert.Equal(1, (await svc.GetPackageOrderAsync(ord.Id))!.PaymentStatus);
            Assert.Equal(502, (await svc.GetNntAsync(nntId))!.QtyLicense);

            // ShowPopupGenNetwork: CheckOrderStatus tạo Org & chuyển OrderStatus = GENERATED
            db.NetworkRegistrations.Add(new NetworkRegistration
            {
                NntId = nntId, Mst = "0101243150", OrgName = "Cty VNPay", PaymentCode = "GEN-001", OrderStatus = "PAID"
            });
            await db.SaveChangesAsync();
            var (okGen, _, genRes) = await svc.CheckOrderStatusAndGenNetworkAsync(paymentCode: "GEN-001");
            Assert.True(okGen);
            Assert.Equal("APPROVED", genRes!.Status);
            Assert.NotNull(genRes.GeneratedOrgId);
        }
    }

    [Fact]
    public async Task Wave5_Mau1Vat_MauBasic_MauKhx20_SyncsTempInvoiceAndExactSeries()
    {
        var (db, svc, conn) = NewSvc();
        using (conn)
        {
            await svc.CreateNntAsync(new Nnt { Mst = "0101243150", Name = "Cty Mẫu" });

            var (ok1, _, m1) = await svc.CreateInvoiceTemplateConfigAsync(new InvoiceTemplateConfig
            {
                TaxCode = "0101243150", TemplateCode = "T1VAT", TemplateName = "Mẫu 1VAT", InvoiceTemplate = "1", InvoiceSeries = "1C26T1V", GroupCode = "MAU1VAT",
                XmlContent = svc.BuildMau1VatXmlPreview("0101243150", "Cty Mẫu")
            });
            Assert.True(ok1);
            var (ok2, _, m2) = await svc.CreateInvoiceTemplateConfigAsync(new InvoiceTemplateConfig
            {
                TaxCode = "0101243150", TemplateCode = "TBASIC", TemplateName = "Mẫu Basic", InvoiceTemplate = "1", InvoiceSeries = "1C26TBS", GroupCode = "MAUBASIC"
            });
            Assert.True(ok2);
            var (ok3, _, m3) = await svc.CreateInvoiceTemplateConfigAsync(new InvoiceTemplateConfig
            {
                TaxCode = "0101243150", TemplateCode = "TX20", TemplateName = "Mẫu X20", InvoiceTemplate = "1", InvoiceSeries = "1C26TX2", GroupCode = "MAUKHX20",
                BannerColor = "#228B22", InvoiceTitleEn = "V.A.T INVOICE"
            });
            Assert.True(ok3);

            // Đồng bộ vào TempInvoice
            Assert.Equal(3, await db.TempInvoices.CountAsync());
            // Lọc exact InvoiceSeries: prefix "1C26T" phải trả 0
            Assert.Empty(await svc.InvoiceTemplateConfigsAsync(invoiceSeries: "1C26T"));
            Assert.Single(await svc.InvoiceTemplateConfigsAsync(invoiceSeries: "1C26TX2", groupCode: "MAUKHX20"));

            // Partial PUT giữ nguyên BannerColor & InvoiceTitleEn
            var (okUpd, _, upd) = await svc.UpdateInvoiceTemplateConfigAsync(m3!.Id, new InvoiceTemplateConfigUpdateInput { FooterNote = "Ghi chú mới" });
            Assert.True(okUpd);
            Assert.Equal("#228B22", upd!.BannerColor);
            Assert.Equal("V.A.T INVOICE", upd.InvoiceTitleEn);
            Assert.Equal("MAUKHX20", upd.GroupCode);
        }
    }

    [Fact]
    public async Task Wave5_AddCustomerNnt_FullColumns_ExactFilterAndPartialUpdate()
    {
        var (db, svc, conn) = NewSvc();
        using (conn)
        {
            await svc.CreateNntAsync(new Nnt { Mst = "0101243150", Name = "Cty Bán" });

            var (ok, _, cus) = await svc.CreateCustomerNntAsync(new CustomerNnt
            {
                Mst = "0101243150", CustomerNntCode = "KH900", CustomerMst = "0312345673",
                CustomerNntName = "Công ty TNHH Sao Mai", CustomerNntAddress = "Hà Nội",
                ContactName = "Chị Hoa", ContactEmail = "hoa@saomai.vn",
                GovIdType = "CCCD", GovId = "001090001234", AccNo = "123456", BankName = "ACB"
            }, "kien");
            Assert.True(ok);

            // Trùng mã KH -> ERR_CUSTOMER_CODE_DUPLICATE
            var (dup, errDup, _) = await svc.CreateCustomerNntAsync(new CustomerNnt
            {
                Mst = "0101243150", CustomerNntCode = "KH900", CustomerNntName = "Trùng", CustomerNntAddress = "HN", ContactEmail = "a@b.vn"
            });
            Assert.False(dup);
            Assert.Contains("ERR_CUSTOMER_CODE_DUPLICATE", errDup);

            // Exact CustomerNntCode: prefix "KH9" trả 0
            Assert.Empty(await svc.CustomerNntsAsync(new CustomerNntFilter { CustomerNntCode = "KH9" }));
            // LIKE CustomerNntName
            Assert.Single(await svc.CustomerNntsAsync(new CustomerNntFilter { CustomerNntName = "sao mai" }));

            // Partial PUT chỉ sửa Remark -> giữ nguyên AccNo, BankName, GovId
            var (okUpd, _, upd) = await svc.UpdateCustomerNntAsync(cus!.Id, new CustomerNntUpdateInput { Remark = "VIP" });
            Assert.True(okUpd);
            Assert.Equal("123456", upd!.AccNo);
            Assert.Equal("001090001234", upd.GovId);
            Assert.Equal("VIP", upd.Remark);
        }
    }

    [Fact]
    public async Task Wave4Audit_BuyPackageMultiPkg_DmsExact_RptK1Split()
    {
        var (db, svc, conn) = NewSvc();
        using (conn)
        {
            var (_, _, nntId) = await svc.CreateNntAsync(new Nnt { Mst = "0101243150", Name = "Cty W4 Fix" });
            db.ServicePackages.AddRange(
                new ServicePackage { PackageCode = "PKG_A", PackageName = "Gói A", InvoiceQuantity = 300, UnitPrice = 500_000m, IsActive = true },
                new ServicePackage { PackageCode = "PKG_B", PackageName = "Gói B", InvoiceQuantity = 500, UnitPrice = 800_000m, IsActive = true }
            );
            await db.SaveChangesAsync();

            var (okMulti, _, ordMulti) = await svc.CreatePackageOrderAsync(new PackageOrderCreateInput
            {
                TaxCode = "0101243150", PackageIds = "PKG_A;PKG_B", Quantity = 1, DiscountAmount = 100_000m
            });
            Assert.True(okMulti);
            Assert.Equal("PKG_A;PKG_B", ordMulti!.PackageCode);
            Assert.Equal(800, ordMulti.InvoiceQuantity);
            Assert.Equal(1_200_000m, ordMulti.TotalPrice); // 1.3M - 100k = 1.2M (no hardcoded VAT 10%)

            // DMS exact match: prefix "DMS-" không khớp "DMS-001"
            await svc.CreateDmsInvoiceAsync(new DmsInvoice { RefId = "DMS-001", TaxCode = "0101243150", BuyerName = "Anh Dũng", TotalAmountWithoutVat = 1_000_000m });
            Assert.Empty(await svc.DmsInvoicesAsync(new DmsInvoiceFilter { InvoiceNo = "DMS-" }));
            Assert.Single(await svc.DmsInvoicesAsync(new DmsInvoiceFilter { InvoiceNo = "DMS-001" }));

            // Rpt K1BeginPeriod vs K1InPeriod tách biệt
            await svc.CreateTempInvoiceAsync(new TempInvoice { NntId = nntId, TInvoiceCode = "RPT-SPLIT", TInvoiceName = "Dải split", InvoiceType = "01GTKT", FormNo = "1", Symbol = "1C26TAA", StartInvoiceNo = 1, EndInvoiceNo = 50 });
            var rows = await svc.GetInvoiceUsageReportAsync("0101243150", "01GTKT", "1", "1C26TAA", DateTime.Today.AddDays(-1), DateTime.Today);
            Assert.Single(rows);
            Assert.True(string.IsNullOrEmpty(rows[0].K1BeginPeriodStart));
            Assert.False(string.IsNullOrEmpty(rows[0].K1InPeriodStart));
        }
    }
}
