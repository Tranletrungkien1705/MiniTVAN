using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MiniTVAN.Data;
using MiniTVAN.Models;

namespace MiniTVAN.Services;

public sealed record GenNetworkReq(
    string? Mst,
    string? OrgName,
    string? ShortName = null,
    string? Address = null,
    string? Email = null,
    string? UserCode = null,
    string? SolutionCode = "HDDT",
    string? PackageCode = "TVAN_PRO_1000",
    int LicenseQty = 1000,
    string? NetworkId = null
);

public sealed record AllocateLicenseReq(
    string Mst,
    string? UserCode = null,
    int Qty = 500,
    string? NetworkId = null,
    string? Remark = null
);

public interface INetworkProvisioningService
{
    Task<object> GetOverviewAsync(CancellationToken ct = default);
    Task<(bool ok, string msg, NetworkProvisionJob? job, MstSvMstNetwork? network)> GenNetworkAsync(GenNetworkReq req, string actor = "admin", CancellationToken ct = default);
    Task<(bool ok, string msg, string value, SeqCounter? counter)> NextSeqAsync(string seqKey, CancellationToken ct = default);
    Task<(bool ok, string msg, InvoiceLicense? license)> AllocateLicenseAsync(AllocateLicenseReq req, string actor = "admin", CancellationToken ct = default);
    Task<(bool ok, string msg, Nnt? nnt)> ActivateMstAsync(string mst, string actor = "admin", CancellationToken ct = default);
}

public interface ITvanExtendedService
{
    Task<(bool ok, string msg, ExternalTvanSyncLog? log)> ExecuteEfyActionAsync(string direction, string? mst, string? invoiceNo, string? refCode, string actor = "api", CancellationToken ct = default);
    Task<(bool ok, string msg, ExternalTvanSyncLog? log, TvanTransmissionQueueItem? queueItem)> ExecuteHiloSendAsync(int? invoiceId, string? mst, string? messageType, string actor = "api", CancellationToken ct = default);
    Task<(bool ok, string msg, ExternalTvanSyncLog? log)> ExecuteAccountingSyncAsync(string? mst, string? invoiceNo, bool pushFlag = true, string actor = "api", CancellationToken ct = default);
    Task<(bool ok, string msg, ExternalTvanSyncLog? log)> ExecuteEltsManualSyncAsync(string? networkId, string? mst, string actor = "api", CancellationToken ct = default);
}

public sealed class NetworkProvisioningService(AppDbContext db) : INetworkProvisioningService
{
    public async Task<object> GetOverviewAsync(CancellationToken ct = default)
    {
        var networks = await db.MstSvMstNetworks.AsNoTracking().CountAsync(ct);
        var activeNetworks = await db.MstSvMstNetworks.AsNoTracking().CountAsync(n => n.FlagActive == "1", ct);
        var orgsInNetwork = await db.MstSvOrgInNetworks.AsNoTracking().CountAsync(ct);
        var provisionJobs = await db.NetworkProvisionJobs.AsNoTracking().CountAsync(ct);
        var totalLicenses = await db.InvoiceLicenses.AsNoTracking().SumAsync(l => (long)l.TotalQty, ct);
        var remainLicenses = await db.InvoiceLicenses.AsNoTracking().SumAsync(l => (long)l.QtyRemain, ct);
        var activeCks = await db.NntCks.AsNoTracking().CountAsync(c => c.FlagActive == "1", ct);
        var tvanIntegs = await db.MstTvanIntegs.AsNoTracking().CountAsync(ct);
        var logNktn = await db.LogTctTransactions.AsNoTracking().CountAsync(ct);
        var solutions = await db.SysSolutions.AsNoTracking().CountAsync(ct);

        return new
        {
            networks,
            activeNetworks,
            orgsInNetwork,
            provisionJobs,
            totalLicenses,
            remainLicenses,
            activeCks,
            tvanIntegs,
            logNktn,
            solutions
        };
    }

    public async Task<(bool ok, string msg, NetworkProvisionJob? job, MstSvMstNetwork? network)> GenNetworkAsync(
        GenNetworkReq req,
        string actor = "admin",
        CancellationToken ct = default)
    {
        var mst = req.Mst?.Trim() ?? "";
        var orgName = req.OrgName?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(mst) || string.IsNullOrWhiteSpace(orgName))
            return (false, "Cần nhập MST và Tên doanh nghiệp để cấp phát Network.", null, null);

        var sln = string.IsNullOrWhiteSpace(req.SolutionCode) ? "HDDT" : req.SolutionCode.Trim().ToUpperInvariant();
        var pkg = string.IsNullOrWhiteSpace(req.PackageCode) ? "TVAN_PRO_1000" : req.PackageCode.Trim();
        var qty = Math.Max(50, req.LicenseQty);
        var nowStr = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

        string networkId;
        if (!string.IsNullOrWhiteSpace(req.NetworkId))
        {
            networkId = req.NetworkId.Trim().ToUpperInvariant();
        }
        else
        {
            var (_, _, seqVal, _) = await NextSeqAsync("NETWORK_ID", ct);
            networkId = seqVal;
        }

        // Step 1-3: Ensure NNT & Tenant Network record
        var nnt = await db.Nnts.FirstOrDefaultAsync(n => n.Mst == mst, ct);
        if (nnt == null)
        {
            nnt = new Nnt
            {
                Mst = mst,
                Name = orgName,
                ShortName = req.ShortName?.Trim() ?? (orgName.Length > 20 ? orgName[..20] : orgName),
                Address = req.Address?.Trim() ?? "Việt Nam",
                Email = req.Email?.Trim() ?? $"ketoan@{mst}.vn",
                RegStatus = RegStatus.Registered,
                RegisteredAt = DateTime.UtcNow,
                RegisterStatus = NntRegisterStatuses.Approve,
                TctStatus = "1",
                ProvinceCode = "01",
                GovTaxId = "10100",
                DlCode = "VINATVAN",
                PackageCode = pkg,
                QtyLicense = qty,
                FlagActive = "1",
                LogLuBy = actor,
                LogLuDTimeUtc = DateTime.UtcNow
            };
            db.Nnts.Add(nnt);
            await db.SaveChangesAsync(ct);
        }
        else
        {
            nnt.RegStatus = RegStatus.Registered;
            nnt.RegisterStatus = NntRegisterStatuses.Approve;
            nnt.TctStatus = "1";
            nnt.FlagActive = "1";
            nnt.PackageCode = pkg;
            nnt.RegisteredAt ??= DateTime.UtcNow;
            nnt.LogLuBy = actor;
            nnt.LogLuDTimeUtc = DateTime.UtcNow;
        }

        // Step 4: MstSv_Mst_Network
        var net = await db.MstSvMstNetworks.FirstOrDefaultAsync(x => x.NetworkID == networkId, ct);
        if (net == null)
        {
            net = new MstSvMstNetwork
            {
                NetworkID = networkId,
                NetworkName = orgName,
                GroupNetworkID = "VINATVAN",
                MST = mst,
                OrgIDSln = $"SLN_{sln}_{mst}",
                CoreAddr = "https://core.vinatvan.vn",
                PingAddr = "https://core.vinatvan.vn/ping",
                XSysAddr = "https://xsys.vinatvan.vn",
                WSUrlAddr = $"https://services.vinatvan.vn/v22/{networkId}/",
                DBUrlAddr = $"postgres://minitvan_{networkId.ToLowerInvariant()}",
                ProvisionStep = "11/11 FINISH",
                SchemaInitialized = true,
                FlagActive = "1",
                LogLUDTimeUTC = nowStr,
                LogLUBy = actor
            };
            db.MstSvMstNetworks.Add(net);
        }

        // Step 5: MstSv_OrgInNetwork
        var orgMap = await db.MstSvOrgInNetworks.FirstOrDefaultAsync(x => x.NetworkID == networkId && x.MST == mst, ct);
        if (orgMap == null)
        {
            db.MstSvOrgInNetworks.Add(new MstSvOrgInNetwork
            {
                NetworkID = networkId,
                OrgCode = mst,
                MST = mst,
                OrgIDSln = $"SLN_{sln}_{mst}",
                OrgParent = "0",
                FlagActive = "1",
                LogLUDTimeUTC = nowStr,
                LogLUBy = actor
            });
        }

        // Step 6-8: License & SysUserLicense allocation
        var lic = await db.InvoiceLicenses.FirstOrDefaultAsync(l => l.Mst == mst, ct);
        if (lic == null)
        {
            lic = new InvoiceLicense
            {
                NntId = nnt.Id,
                Mst = mst,
                NetworkId = networkId,
                TotalQty = qty,
                QtyRemain = qty,
                Qty = qty,
                FlagActive = "1",
                LogLuBy = actor,
                LogLuDTimeUtc = DateTime.UtcNow
            };
            db.InvoiceLicenses.Add(lic);
        }
        else
        {
            lic.NetworkId = networkId;
            lic.TotalQty += qty;
            lic.QtyRemain += qty;
            lic.Qty = lic.TotalQty;
            lic.LogLuBy = actor;
            lic.LogLuDTimeUtc = DateTime.UtcNow;
        }

        var userCode = string.IsNullOrWhiteSpace(req.UserCode) ? (nnt.Email ?? $"admin@{mst}.vn") : req.UserCode.Trim();
        var userLic = await db.SysUserLicenses.FirstOrDefaultAsync(u => u.UserCode == userCode && u.MST == mst, ct);
        if (userLic == null)
        {
            db.SysUserLicenses.Add(new SysUserLicense
            {
                UserCode = userCode,
                MST = mst,
                NetworkID = networkId,
                LicenseQty = qty,
                FlagActive = "1",
                AssignedBy = actor
            });
        }
        else
        {
            userLic.LicenseQty += qty;
            userLic.NetworkID = networkId;
        }

        // Step 9: Init Mst_DynamicComma & Mst_TVANInteg & Mst_NNT CKS
        if (!await db.MstDynamicCommas.AnyAsync(c => c.OrgCode == mst, ct))
        {
            db.MstDynamicCommas.Add(new MstDynamicComma
            {
                NetworkID = networkId,
                OrgCode = mst,
                FlagStyle = "0",
                DecimalPrecision = 2,
                LogLUDTimeUTC = nowStr,
                LogLUBy = actor
            });
        }

        if (!await db.MstTvanIntegs.AnyAsync(t => t.OrgCode == mst, ct))
        {
            db.MstTvanIntegs.Add(new MstTvanInteg
            {
                OrgCode = mst,
                NetworkID = networkId,
                MSTTCTN_In = "0108999001",
                MSTTCTN_Out = "0106713804",
                IntegrationMode = "TCT_HILO_2.1.0",
                EndpointUrl = "https://tvandemo.hilo.com.vn/api/v2/tt78/transmit",
                FlagActive = "1",
                LogLUDTimeUTC = nowStr,
                LogLUBy = actor
            });
        }

        if (!await db.NntCks.AnyAsync(c => c.NntId == nnt.Id, ct))
        {
            var autoCaSerial = $"5401{mst.PadLeft(10, '0')}{DateTime.UtcNow:HHmm}";
            db.NntCks.Add(new NntCks
            {
                NntId = nnt.Id,
                CaNumber = autoCaSerial,
                CaOrg = "VNPT-CA",
                Subject = $"CN={orgName}, MST={mst}",
                CaEffDTimeUtcStart = DateTime.UtcNow.ToString("yyyy-MM-dd 00:00:00", CultureInfo.InvariantCulture),
                CaEffDTimeUtcEnd = DateTime.UtcNow.AddYears(3).ToString("yyyy-MM-dd 23:59:59", CultureInfo.InvariantCulture),
                CtsPath = $"/certs/{networkId.ToLowerInvariant()}/{mst}.cer",
                FlagActive = "1"
            });
        }

        // Step 10-11: Provision Job + LogNKTN
        var steps = new[]
        {
            "1. Tiếp nhận yêu cầu hàng đợi MQ_Mst_Network",
            $"2. Khởi tạo phân vùng tenant {networkId} & AppPool route",
            $"3. Khởi tạo schema & danh mục chuẩn giải pháp {sln}",
            "4. Ghi nhận MasterServer MstSv_Mst_Network",
            "5. Ánh xạ tổ chức MstSv_OrgInNetwork",
            "6. Thiết lập tài khoản quản trị & mật khẩu mã hóa",
            "7. Khởi tạo hồ sơ Người nộp thuế (Mst_NNT)",
            $"8. Cấp phát hạn mức {qty:N0} hóa đơn (Invoice_License & Sys_UserLicense)",
            "9. Nạp cấu hình DynamicComma, SortColumn & TVANInteg",
            $"10. Kích hoạt trạng thái FlagActive=1 cho {networkId}",
            $"11. Hoàn tất kích hoạt MST {mst} (RegisterStatus=FINISH)"
        };

        var jobCode = $"PROV-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        var job = new NetworkProvisionJob
        {
            JobCode = jobCode,
            NetworkID = networkId,
            MST = mst,
            OrgName = orgName,
            SolutionCode = sln,
            PackageCode = pkg,
            LicenseQty = qty,
            CurrentStep = 11,
            Status = "FINISHED",
            StepLogJson = JsonSerializer.Serialize(steps),
            ActivatedAt = DateTime.UtcNow,
            CreatedBy = actor
        };
        db.NetworkProvisionJobs.Add(job);

        db.LogTctTransactions.Add(new LogTctTransaction
        {
            MessageRefCode = $"PROV_{jobCode}",
            MessageAction = "TOOL_GEN_NETWORK",
            MSTSeller = mst,
            TypeCode = "103",
            MessageStatus = "ACCEPTED",
            MessageResult = $"Cấp phát thành công Network {networkId} ({qty:N0} HĐ)",
            Tag = "ToolGenNetWork",
            DetailText = string.Join(" -> ", steps)
        });

        await db.SaveChangesAsync(ct);
        return (true, $"Đã cấp phát & kích hoạt Network {networkId} cho MST {mst} (11/11 bước).", job, net);
    }

    public async Task<(bool ok, string msg, string value, SeqCounter? counter)> NextSeqAsync(string seqKey, CancellationToken ct = default)
    {
        var key = string.IsNullOrWhiteSpace(seqKey) ? "COMMON" : seqKey.Trim().ToUpperInvariant();
        var counter = await db.SeqCounters.FirstOrDefaultAsync(x => x.SeqKey == key, ct);
        if (counter == null)
        {
            counter = new SeqCounter
            {
                SeqKey = key,
                Prefix = key.Length >= 3 ? key[..3] : key,
                CurrentValue = 1,
                PaddingLength = 6
            };
            db.SeqCounters.Add(counter);
        }
        else
        {
            counter.CurrentValue++;
            counter.UpdatedAt = DateTime.UtcNow;
        }
        await db.SaveChangesAsync(ct);
        var formatted = counter.Prefix + counter.CurrentValue.ToString(CultureInfo.InvariantCulture).PadLeft(Math.Max(1, counter.PaddingLength), '0');
        return (true, $"Cấp số tuần tự {key}: {formatted}", formatted, counter);
    }

    public async Task<(bool ok, string msg, InvoiceLicense? license)> AllocateLicenseAsync(AllocateLicenseReq req, string actor = "admin", CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(req.Mst) || req.Qty <= 0)
            return (false, "Cần MST hợp lệ và số lượng cấp phát > 0.", null);

        var mst = req.Mst.Trim();
        var nnt = await db.Nnts.FirstOrDefaultAsync(n => n.Mst == mst, ct);
        if (nnt == null) return (false, $"Không tìm thấy MST {mst}.", null);

        var lic = await db.InvoiceLicenses.FirstOrDefaultAsync(l => l.Mst == mst, ct);
        if (lic == null)
        {
            lic = new InvoiceLicense
            {
                NntId = nnt.Id,
                Mst = mst,
                NetworkId = req.NetworkId ?? "NET0001",
                TotalQty = req.Qty,
                QtyRemain = req.Qty,
                Qty = req.Qty,
                FlagActive = "1",
                LogLuBy = actor,
                LogLuDTimeUtc = DateTime.UtcNow
            };
            db.InvoiceLicenses.Add(lic);
        }
        else
        {
            lic.TotalQty += req.Qty;
            lic.QtyRemain += req.Qty;
            lic.Qty = lic.TotalQty;
            lic.LogLuBy = actor;
            lic.LogLuDTimeUtc = DateTime.UtcNow;
        }

        nnt.QtyLicense += 1;
        db.InvoiceLicenseCreHists.Add(new InvoiceLicenseCreHist
        {
            MST = mst,
            PackageCode = nnt.PackageCode ?? "TVAN_ADDON",
            PackageName = string.IsNullOrWhiteSpace(req.Remark) ? $"Cấp phát +{req.Qty:N0} hóa đơn (ToolGenNetWork)" : req.Remark.Trim(),
            Qty = req.Qty,
            UnitPrice = 1000m,
            TotalAmount = req.Qty * 1000m,
            PaymentMethod = "TOOL_GEN_NETWORK",
            Status = "APPROVED",
            LogLUDTimeUTC = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
            LogLUBy = actor
        });

        if (!string.IsNullOrWhiteSpace(req.UserCode))
        {
            var uc = req.UserCode.Trim();
            var ul = await db.SysUserLicenses.FirstOrDefaultAsync(x => x.UserCode == uc && x.MST == mst, ct);
            if (ul == null)
            {
                db.SysUserLicenses.Add(new SysUserLicense { UserCode = uc, MST = mst, NetworkID = lic.NetworkId ?? "NET0001", LicenseQty = req.Qty, AssignedBy = actor });
            }
            else
            {
                ul.LicenseQty += req.Qty;
            }
        }

        await db.SaveChangesAsync(ct);
        return (true, $"Đã cấp phát +{req.Qty:N0} số hóa đơn cho MST {mst}.", lic);
    }

    public async Task<(bool ok, string msg, Nnt? nnt)> ActivateMstAsync(string mst, string actor = "admin", CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(mst)) return (false, "Cần MST để kích hoạt.", null);
        var clean = mst.Trim();
        var nnt = await db.Nnts.FirstOrDefaultAsync(n => n.Mst == clean, ct);
        if (nnt == null) return (false, $"Không tìm thấy MST {clean}.", null);

        nnt.RegStatus = RegStatus.Registered;
        nnt.RegisterStatus = NntRegisterStatuses.Approve;
        nnt.TctStatus = "1";
        nnt.FlagActive = "1";
        nnt.RegisteredAt ??= DateTime.UtcNow;
        nnt.LogLuBy = actor;
        nnt.LogLuDTimeUtc = DateTime.UtcNow;

        db.UserActivationLogs.Add(new UserActivationLog
        {
            NntId = nnt.Id,
            Mst = clean,
            Uuid = Guid.NewGuid().ToString("N"),
            UserCode = nnt.Email ?? actor,
            Email = nnt.Email,
            ActivationType = "ACTIVE_MST",
            Success = true,
            ActivatedAt = DateTime.UtcNow
        });

        db.LogTctTransactions.Add(new LogTctTransaction
        {
            MessageRefCode = $"ACT_{clean}_{DateTime.UtcNow:yyyyMMddHHmmss}",
            MessageAction = "ACTIVE_MST",
            MSTSeller = clean,
            TypeCode = "103",
            MessageStatus = "ACCEPTED",
            MessageResult = $"Kích hoạt MST {clean} thành công",
            Tag = "Activation"
        });

        await db.SaveChangesAsync(ct);
        return (true, $"Đã kích hoạt MST {clean} ({nnt.Name}) sang trạng thái hoạt động TCT.", nnt);
    }
}

public sealed class TvanExtendedService(AppDbContext db, ITvanService tvanSvc) : ITvanExtendedService
{
    public async Task<(bool ok, string msg, ExternalTvanSyncLog? log)> ExecuteEfyActionAsync(
        string direction,
        string? mst,
        string? invoiceNo,
        string? refCode,
        string actor = "api",
        CancellationToken ct = default)
    {
        var dir = string.IsNullOrWhiteSpace(direction) ? "SEND" : direction.Trim().ToUpperInvariant();
        var code = string.IsNullOrWhiteSpace(refCode) ? $"EFY-{DateTime.UtcNow:yyyyMMddHHmmss}" : refCode.Trim();
        var log = new ExternalTvanSyncLog
        {
            Provider = "OSEFYTVAN",
            Direction = dir,
            RefCode = code,
            MST = mst?.Trim() ?? "0101243150",
            InvoiceNo = invoiceNo?.Trim(),
            Status = "SUCCESS",
            ResponseCode = "200",
            Summary = dir switch
            {
                "RECEIVE" => $"Tiếp nhận phản hồi hóa đơn {invoiceNo ?? "—"} từ cổng EFY-TVAN.",
                "LOOKUP" => $"Tra cứu trạng thái CQT qua đối tác EFY-TVAN cho mã {code}.",
                _ => $"Truyền bản ghi hóa đơn {invoiceNo ?? code} sang cổng EFY-TVAN thành công."
            }
        };
        db.ExternalTvanSyncLogs.Add(log);
        db.LogTctTransactions.Add(new LogTctTransaction
        {
            MessageRefCode = $"{code}_{Guid.NewGuid().ToString("N")[..4]}",
            MessageAction = $"EFY_{dir}",
            MSTSeller = log.MST ?? "0101243150",
            TypeCode = "200",
            MessageStatus = "SENT",
            MessageResult = log.Summary ?? "OK",
            Tag = "OSEFYTVAN"
        });
        await db.SaveChangesAsync(ct);
        return (true, log.Summary ?? "Thành công", log);
    }

    public async Task<(bool ok, string msg, ExternalTvanSyncLog? log, TvanTransmissionQueueItem? queueItem)> ExecuteHiloSendAsync(
        int? invoiceId,
        string? mst,
        string? messageType,
        string actor = "api",
        CancellationToken ct = default)
    {
        Invoice? inv = null;
        if (invoiceId is > 0)
            inv = await db.Invoices.Include(i => i.Nnt).FirstOrDefaultAsync(i => i.Id == invoiceId.Value, ct);
        inv ??= await db.Invoices.Include(i => i.Nnt).OrderByDescending(i => i.Id).FirstOrDefaultAsync(ct);

        TvanTransmissionQueueItem? qItem = null;
        if (inv != null)
        {
            var (_, _, item) = await tvanSvc.PushToHiloQueueAsync(inv.Id, messageType ?? "200", actor: actor);
            qItem = item;
        }

        var log = new ExternalTvanSyncLog
        {
            Provider = "OSHILOTVAN",
            Direction = "SEND",
            RefCode = qItem?.MTDiep ?? $"HILO-{DateTime.UtcNow:yyyyMMddHHmmss}",
            MST = mst ?? inv?.Nnt?.Mst ?? "0101243150",
            InvoiceNo = inv?.No ?? "—",
            Status = qItem?.Status ?? "ACCEPTED",
            ResponseCode = qItem?.ResponseCode ?? "202",
            Summary = $"Đẩy thông điệp {(messageType ?? "200")} sang cổng Hilo CQT UAT cho HĐ {inv?.Symbol}-{inv?.No} -> KQ {qItem?.ResponseCode ?? "202"}."
        };
        db.ExternalTvanSyncLogs.Add(log);
        await db.SaveChangesAsync(ct);
        return (true, log.Summary ?? "Đã đẩy Hilo CQT", log, qItem);
    }

    public async Task<(bool ok, string msg, ExternalTvanSyncLog? log)> ExecuteAccountingSyncAsync(
        string? mst,
        string? invoiceNo,
        bool pushFlag = true,
        string actor = "api",
        CancellationToken ct = default)
    {
        var log = new ExternalTvanSyncLog
        {
            Provider = "OSACCOUNTING",
            Direction = pushFlag ? "PUSH_FLAG" : "SYNC",
            RefCode = $"ACC-{DateTime.UtcNow:yyyyMMddHHmmss}",
            MST = mst?.Trim() ?? "0101243150",
            InvoiceNo = invoiceNo?.Trim() ?? "ALL",
            Status = "SYNCED",
            ResponseCode = "200",
            Summary = pushFlag
                ? $"Cập nhật FlagPushOutSite=1 cho hóa đơn {invoiceNo ?? "theo lô"} kết nối phần mềm kế toán."
                : $"Đồng bộ danh sách hóa đơn từ hệ thống Kế toán (MST {mst ?? "0101243150"})."
        };
        db.ExternalTvanSyncLogs.Add(log);
        await db.SaveChangesAsync(ct);
        return (true, log.Summary ?? "Đồng bộ Kế toán thành công", log);
    }

    public async Task<(bool ok, string msg, ExternalTvanSyncLog? log)> ExecuteEltsManualSyncAsync(
        string? networkId,
        string? mst,
        string actor = "api",
        CancellationToken ct = default)
    {
        var netId = networkId?.Trim() ?? "NET0001";
        var log = new ExternalTvanSyncLog
        {
            Provider = "ELTS_SYNC",
            Direction = "SYNC",
            RefCode = $"ELTS-{netId}-{DateTime.UtcNow:HHmmss}",
            MST = mst?.Trim() ?? "0101243150",
            Status = "SYNCED",
            ResponseCode = "200",
            Summary = $"Đồng bộ thủ công cấu hình liên thông ELTS & MasterServer cho Network {netId} hoàn tất."
        };
        db.ExternalTvanSyncLogs.Add(log);
        await db.SaveChangesAsync(ct);
        return (true, log.Summary ?? "Đồng bộ ELTS thành công", log);
    }
}
