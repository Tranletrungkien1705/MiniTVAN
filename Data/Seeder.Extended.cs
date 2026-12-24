using Microsoft.EntityFrameworkCore;
using MiniTVAN.Models;

namespace MiniTVAN.Data;

/// <summary>
/// Seeder mở rộng &amp; migration DDL (ADO.NET DbCommand thuần) cho ToolGenNetWork (14 controller) &amp; 17 controller TVAN bổ sung.
/// </summary>
public static partial class Seeder
{
    private static async Task SeedExtendedAsync(AppDbContext db)
    {
        await MigrateSqliteExtendedAsync(db);
        await MigratePostgresExtendedAsync(db);

        var nowStr = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");

        if (!await db.SysSolutions.AnyAsync())
        {
            db.SysSolutions.AddRange(
                new SysSolution { SolutionCode = "HDDT", SolutionName = "Hóa đơn Điện tử TT78 (Q-Invoice)", Version = "V22.TT78", SchemaTemplate = "minitvan_tt78_std", DefaultWsUrl = "https://services.vinatvan.vn/hddt/v22/", FlagActive = "1" },
                new SysSolution { SolutionCode = "TVAN", SolutionName = "Truyền nhận Dữ liệu Hóa đơn TCT 2.1.0", Version = "V22.2.1.0", SchemaTemplate = "minitvan_tvan_gw", DefaultWsUrl = "https://tvandemo.hilo.com.vn/api/v2/tt78/", FlagActive = "1" },
                new SysSolution { SolutionCode = "SIGNGATE", SolutionName = "Hạ tầng Ký số XAdES-BES / HSM Tập trung", Version = "V2.0", SchemaTemplate = "minitvan_signgate", DefaultWsUrl = "https://sign.vinatvan.vn/api/v1/", FlagActive = "1" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.SeqCounters.AnyAsync())
        {
            db.SeqCounters.AddRange(
                new SeqCounter { SeqKey = "TRAN_NO", Prefix = "TRN", CurrentValue = 20260010, PaddingLength = 8 },
                new SeqCounter { SeqKey = "TCT_TRAN_NO", Prefix = "TCT", CurrentValue = 20260050, PaddingLength = 8 },
                new SeqCounter { SeqKey = "INVOICE_CODE", Prefix = "INV", CurrentValue = 20260025, PaddingLength = 8 },
                new SeqCounter { SeqKey = "FORM_NO", Prefix = "1", CurrentValue = 1, PaddingLength = 1 },
                new SeqCounter { SeqKey = "NETWORK_ID", Prefix = "NET", CurrentValue = 10, PaddingLength = 4 },
                new SeqCounter { SeqKey = "COMMON", Prefix = "SEQ", CurrentValue = 1000, PaddingLength = 6 }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstGovIdTypes.AnyAsync())
        {
            db.MstGovIdTypes.AddRange(
                new MstGovIdType { GovIDType = "CCCD", GovIDTypeName = "Căn cước công dân", FlagActive = "1" },
                new MstGovIdType { GovIDType = "CMND", GovIDTypeName = "Chứng minh nhân dân", FlagActive = "1" },
                new MstGovIdType { GovIDType = "HOCHIEU", GovIDTypeName = "Hộ chiếu", FlagActive = "1" },
                new MstGovIdType { GovIDType = "GPKD", GovIDTypeName = "Giấy phép đăng ký kinh doanh", FlagActive = "1" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstPaymentMethods.AnyAsync())
        {
            db.MstPaymentMethods.AddRange(
                new MstPaymentMethod { PaymentMethodCode = "TM", PaymentMethodName = "Tiền mặt", Remark = "Thanh toán tiền mặt", FlagActive = "1" },
                new MstPaymentMethod { PaymentMethodCode = "CK", PaymentMethodName = "Chuyển khoản", Remark = "Chuyển khoản ngân hàng", FlagActive = "1" },
                new MstPaymentMethod { PaymentMethodCode = "TMCK", PaymentMethodName = "Tiền mặt / Chuyển khoản", Remark = "Linh hoạt theo TT78", FlagActive = "1" },
                new MstPaymentMethod { PaymentMethodCode = "VNPAY", PaymentMethodName = "Cổng thanh toán VNPay QR", Remark = "Thanh toán trực tuyến", FlagActive = "1" },
                new MstPaymentMethod { PaymentMethodCode = "CARD", PaymentMethodName = "Thẻ thanh toán / POS", Remark = "Thẻ nội địa & quốc tế", FlagActive = "1" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.InosBizMetas.AnyAsync())
        {
            db.InosBizMetas.AddRange(
                new InosBizMeta { Category = "BIZ_TYPE", Code = "CP", Name = "Công ty Cổ phần", FlagActive = "1" },
                new InosBizMeta { Category = "BIZ_TYPE", Code = "TNHH", Name = "Công ty Trách nhiệm hữu hạn", FlagActive = "1" },
                new InosBizMeta { Category = "BIZ_TYPE", Code = "DNTN", Name = "Doanh nghiệp Tư nhân", FlagActive = "1" },
                new InosBizMeta { Category = "BIZ_FIELD", Code = "AUTO", Name = "Ô tô, Cơ khí & Vận tải", FlagActive = "1" },
                new InosBizMeta { Category = "BIZ_FIELD", Code = "IT", Name = "Công nghệ thông tin & Phần mềm", FlagActive = "1" },
                new InosBizMeta { Category = "BIZ_FIELD", Code = "COMMERCE", Name = "Thương mại & Dịch vụ", FlagActive = "1" },
                new InosBizMeta { Category = "BIZ_SIZE", Code = "SMALL", Name = "Doanh nghiệp nhỏ (< 50 nhân sự)", FlagActive = "1" },
                new InosBizMeta { Category = "BIZ_SIZE", Code = "MEDIUM", Name = "Doanh nghiệp vừa (50 - 200 nhân sự)", FlagActive = "1" },
                new InosBizMeta { Category = "BIZ_SIZE", Code = "LARGE", Name = "Doanh nghiệp lớn (> 200 nhân sự)", FlagActive = "1" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstSvMstNetworks.AnyAsync())
        {
            db.MstSvMstNetworks.AddRange(
                new MstSvMstNetwork
                {
                    NetworkID = "NET0001", NetworkName = "Công ty CP Ô tô Đông Đô", GroupNetworkID = "VINATVAN",
                    MST = "0101243150", OrgIDSln = "SLN_HDDT_0101243150",
                    CoreAddr = "https://core.vinatvan.vn", PingAddr = "https://core.vinatvan.vn/ping",
                    WSUrlAddr = "https://services.vinatvan.vn/v22/NET0001/", DBUrlAddr = "postgres://minitvan_net0001",
                    ProvisionStep = "11/11 FINISH", SchemaInitialized = true, FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed"
                },
                new MstSvMstNetwork
                {
                    NetworkID = "NET0002", NetworkName = "Công ty CP Giải pháp Công nghệ Sao Việt", GroupNetworkID = "VINATVAN",
                    MST = "0106888999", OrgIDSln = "SLN_HDDT_0106888999",
                    CoreAddr = "https://core.vinatvan.vn", PingAddr = "https://core.vinatvan.vn/ping",
                    WSUrlAddr = "https://services.vinatvan.vn/v22/NET0002/", DBUrlAddr = "postgres://minitvan_net0002",
                    ProvisionStep = "11/11 FINISH", SchemaInitialized = true, FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed"
                },
                new MstSvMstNetwork
                {
                    NetworkID = "NET0003", NetworkName = "Công ty TNHH Logistics Tân Cảng Phương Nam", GroupNetworkID = "VINATVAN",
                    MST = "0309112233", OrgIDSln = "SLN_HDDT_0309112233",
                    CoreAddr = "https://core.vinatvan.vn", PingAddr = "https://core.vinatvan.vn/ping",
                    WSUrlAddr = "https://services.vinatvan.vn/v22/NET0003/", DBUrlAddr = "postgres://minitvan_net0003",
                    ProvisionStep = "11/11 FINISH", SchemaInitialized = true, FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed"
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstSvOrgInNetworks.AnyAsync())
        {
            db.MstSvOrgInNetworks.AddRange(
                new MstSvOrgInNetwork { NetworkID = "NET0001", OrgCode = "0101243150", MST = "0101243150", OrgIDSln = "SLN_HDDT_0101243150", OrgParent = "0", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstSvOrgInNetwork { NetworkID = "NET0002", OrgCode = "0106888999", MST = "0106888999", OrgIDSln = "SLN_HDDT_0106888999", OrgParent = "0", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstSvOrgInNetwork { NetworkID = "NET0003", OrgCode = "0309112233", MST = "0309112233", OrgIDSln = "SLN_HDDT_0309112233", OrgParent = "0", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.NetworkProvisionJobs.AnyAsync())
        {
            db.NetworkProvisionJobs.AddRange(
                new NetworkProvisionJob
                {
                    JobCode = "PROV-2026-0001", NetworkID = "NET0001", MST = "0101243150", OrgName = "Công ty CP Ô tô Đông Đô",
                    SolutionCode = "HDDT", PackageCode = "TVAN_PRO_1000", LicenseQty = 5000, CurrentStep = 11, Status = "FINISHED",
                    StepLogJson = "[\"1. Queue MQ_Mst_Network\",\"2. Init AppPool & Route\",\"3. Clone Schema Tenant\",\"4. Insert MstSv_Mst_Network\",\"5. Insert MstSv_OrgInNetwork\",\"6. Hash UserPassword\",\"7. Seed Mst_NNT & Sys_User\",\"8. Cap phat Invoice_License\",\"9. Init DynamicComma & SortColumn\",\"10. Active FlagActive=1\",\"11. RegisterStatus=FINISH\"]",
                    ActivatedAt = DateTime.UtcNow.AddDays(-15), CreatedBy = "seed"
                },
                new NetworkProvisionJob
                {
                    JobCode = "PROV-2026-0002", NetworkID = "NET0002", MST = "0106888999", OrgName = "Công ty CP Giải pháp Công nghệ Sao Việt",
                    SolutionCode = "HDDT", PackageCode = "TVAN_5000", LicenseQty = 5000, CurrentStep = 11, Status = "FINISHED",
                    StepLogJson = "[\"1..11 Complete\"]", ActivatedAt = DateTime.UtcNow.AddDays(-10), CreatedBy = "seed"
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.SysUserLicenses.AnyAsync())
        {
            db.SysUserLicenses.AddRange(
                new SysUserLicense { UserCode = "admin@dongdo.vn", MST = "0101243150", NetworkID = "NET0001", LicenseQty = 3000, UsedQty = 142, FlagActive = "1", AssignedBy = "seed" },
                new SysUserLicense { UserCode = "kt@dongdo.vn", MST = "0101243150", NetworkID = "NET0001", LicenseQty = 2000, UsedQty = 58, FlagActive = "1", AssignedBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstOrganizations.AnyAsync())
        {
            db.MstOrganizations.AddRange(
                new MstOrganization { OrganizationCode = "ORG_VINATVAN", OrganizationName = "Tổ chức Truyền nhận Hóa đơn Điện tử VinaTVAN", OrganizationType = "TCTN", MST = "0108999001", Remark = "Cổng T-VAN chuẩn Tổng cục Thuế 2.1.0", EffStartDTime = "2024-01-01", EffEndDTime = "2030-12-31", FlagActive = "1" },
                new MstOrganization { OrganizationCode = "ORG_HILO_TCTN", OrganizationName = "Tổ chức Truyền nhận Hilo TVAN Gateway", OrganizationType = "TCTN", MST = "0106713804", Remark = "Cổng kết nối UAT/Production Hilo CQT", EffStartDTime = "2024-01-01", EffEndDTime = "2030-12-31", FlagActive = "1" },
                new MstOrganization { OrganizationCode = "ORG_EFY_TVAN", OrganizationName = "Tổ chức Cung cấp Giải pháp & TVAN EFY", OrganizationType = "TCGP", MST = "0102519041", Remark = "Đối tác liên thông chứng từ EFY", EffStartDTime = "2024-01-01", EffEndDTime = "2030-12-31", FlagActive = "1" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstOrganizationTcgps.AnyAsync())
        {
            db.MstOrganizationTcgps.AddRange(
                new MstOrganizationTcgp { MST = "0108999001", OrganizationName = "Công ty CP Công nghệ VinaCore (TCGP Q-Invoice)", EffStartDTime = "2024-01-01", EffEndDTime = "2030-12-31", FlagInit = "1", FlagActive = "1" },
                new MstOrganizationTcgp { MST = "0106713804", OrganizationName = "Công ty CP Dịch vụ T-VAN Hilo", EffStartDTime = "2024-01-01", EffEndDTime = "2030-12-31", FlagInit = "1", FlagActive = "1" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstOrganizationTctns.AnyAsync())
        {
            db.MstOrganizationTctns.AddRange(
                new MstOrganizationTctn { MST = "0108999001", OrganizationName = "Tổ chức Truyền nhận VinaTVAN CQT", ReceiveNo = "VTV00001", EffStartDTime = "2024-01-01", EffEndDTime = "2030-12-31", FlagConnect = "1", FlagActive = "1" },
                new MstOrganizationTctn { MST = "0106713804", OrganizationName = "Tổ chức Truyền nhận Hilo CQT Gateway", ReceiveNo = "HILO0001", EffStartDTime = "2024-01-01", EffEndDTime = "2030-12-31", FlagConnect = "1", FlagActive = "1" },
                new MstOrganizationTctn { MST = "0102519041", OrganizationName = "Tổ chức Truyền nhận EFY-TVAN", ReceiveNo = "EFY00001", EffStartDTime = "2024-01-01", EffEndDTime = "2030-12-31", FlagConnect = "1", FlagActive = "1" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstTvanIntegs.AnyAsync())
        {
            db.MstTvanIntegs.AddRange(
                new MstTvanInteg { OrgCode = "0101243150", NetworkID = "NET0001", MSTTCTN_In = "0108999001", MSTTCTN_Out = "0106713804", IntegrationMode = "TCT_HILO_2.1.0", EndpointUrl = "https://tvandemo.hilo.com.vn/api/v2/tt78/transmit", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstTvanInteg { OrgCode = "0106888999", NetworkID = "NET0002", MSTTCTN_In = "0108999001", MSTTCTN_Out = "0108999001", IntegrationMode = "TCT_VINATVAN_DIRECT", EndpointUrl = "https://tvan.vinatvan.vn/api/v2/transmit", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstTypeCodes.AnyAsync())
        {
            db.MstTypeCodes.AddRange(
                new MstTypeCode { TypeCode = "100", TypeDesc = "Tờ khai 01/ĐKTĐ-HĐĐT đăng ký / thay đổi thông tin sử dụng HĐĐT", TypeGroup = "DANG_KY_TCT", FlagActive = "1" },
                new MstTypeCode { TypeCode = "102", TypeDesc = "Thông báo tiếp nhận tờ khai 01/ĐKTĐ-HĐĐT", TypeGroup = "PHAN_HOI_TCT", FlagActive = "1" },
                new MstTypeCode { TypeCode = "103", TypeDesc = "Thông báo chấp nhận / không chấp nhận đăng ký sử dụng HĐĐT", TypeGroup = "PHAN_HOI_TCT", FlagActive = "1" },
                new MstTypeCode { TypeCode = "200", TypeDesc = "Thông điệp gửi dữ liệu Hóa đơn điện tử có mã của CQT", TypeGroup = "HOA_DON_CO_MA", FlagActive = "1" },
                new MstTypeCode { TypeCode = "202", TypeDesc = "Thông điệp CQT trả kết quả cấp mã Hóa đơn điện tử", TypeGroup = "PHAN_HOI_TCT", FlagActive = "1" },
                new MstTypeCode { TypeCode = "203", TypeDesc = "Thông điệp chuyển dữ liệu Hóa đơn điện tử không có mã tới CQT", TypeGroup = "HOA_DON_KHONG_MA", FlagActive = "1" },
                new MstTypeCode { TypeCode = "204", TypeDesc = "Thông báo CQT về kết quả kiểm tra dữ liệu HĐĐT (Lỗi / Không hợp lệ)", TypeGroup = "PHAN_HOI_TCT", FlagActive = "1" },
                new MstTypeCode { TypeCode = "300", TypeDesc = "Thông báo Hóa đơn điện tử có sai sót (Mẫu 04/SS-HĐĐT)", TypeGroup = "SAI_SOT_04SS", FlagActive = "1" },
                new MstTypeCode { TypeCode = "301", TypeDesc = "Thông báo CQT tiếp nhận và kết quả xử lý 04/SS-HĐĐT", TypeGroup = "PHAN_HOI_TCT", FlagActive = "1" },
                new MstTypeCode { TypeCode = "400", TypeDesc = "Bảng tổng hợp dữ liệu Hóa đơn điện tử gửi CQT (TD400)", TypeGroup = "BANG_TONG_HOP", FlagActive = "1" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstMessageTemplates.AnyAsync())
        {
            db.MstMessageTemplates.AddRange(
                new MstMessageTemplate { MessageTplCode = "TPL_MSG_200", NetworkID = "NET0001", MessageTplName = "Mẫu XML Thông điệp 200 (HĐ có mã CQT)", MessageTypeCode = "200", MessageTplContent = "<TDiep><TTChung><PBan>2.1.0</PBan><MLTDiep>200</MLTDiep></TTChung></TDiep>", MessageTplFileName = "msg_200_tt78.xml", FlagCreate = "1", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstMessageTemplate { MessageTplCode = "TPL_MSG_300", NetworkID = "NET0001", MessageTplName = "Mẫu XML Thông báo 04/SS-HĐĐT (300)", MessageTypeCode = "300", MessageTplContent = "<TDiep><TTChung><PBan>2.1.0</PBan><MLTDiep>300</MLTDiep></TTChung></TDiep>", MessageTplFileName = "msg_300_04ss.xml", FlagCreate = "1", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstMessageTemplate { MessageTplCode = "TPL_MSG_400", NetworkID = "NET0001", MessageTplName = "Mẫu XML Bảng tổng hợp TD400 (400)", MessageTypeCode = "400", MessageTplContent = "<TDiep><TTChung><PBan>2.1.0</PBan><MLTDiep>400</MLTDiep></TTChung></TDiep>", MessageTplFileName = "msg_400_bth.xml", FlagCreate = "1", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstDynamicCommas.AnyAsync())
        {
            db.MstDynamicCommas.AddRange(
                new MstDynamicComma { NetworkID = "NET0001", OrgCode = "0101243150", FlagStyle = "0", DecimalPrecision = 2, LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstDynamicComma { NetworkID = "NET0002", OrgCode = "0106888999", FlagStyle = "1", DecimalPrecision = 2, LogLUDTimeUTC = nowStr, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstSortColumnInvoices.AnyAsync())
        {
            db.MstSortColumnInvoices.AddRange(
                new MstSortColumnInvoice { NetworkID = "NET0001", ColumnCode = "STT", Idx = 1, ColumnName = "STT|(1)", ColumnType = "STATIC", DBPhysicalType = "TEXT", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstSortColumnInvoice { NetworkID = "NET0001", ColumnCode = "SpecName", Idx = 2, ColumnName = "Tên hàng hóa, dịch vụ|(2)", ColumnType = "STATIC", DBPhysicalType = "TEXT", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstSortColumnInvoice { NetworkID = "NET0001", ColumnCode = "UnitName", Idx = 3, ColumnName = "Đơn vị tính|(3)", ColumnType = "STATIC", DBPhysicalType = "TEXT", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstSortColumnInvoice { NetworkID = "NET0001", ColumnCode = "Qty", Idx = 4, ColumnName = "Số lượng|(4)", ColumnType = "STATIC", DBPhysicalType = "REALNUMBER", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstSortColumnInvoice { NetworkID = "NET0001", ColumnCode = "UnitPrice", Idx = 5, ColumnName = "Đơn giá|(5)", ColumnType = "STATIC", DBPhysicalType = "REALNUMBER", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" },
                new MstSortColumnInvoice { NetworkID = "NET0001", ColumnCode = "ValInvoice", Idx = 6, ColumnName = "Thành tiền chưa thuế|(6)", ColumnType = "STATIC", DBPhysicalType = "REALNUMBER", FlagActive = "1", LogLUDTimeUTC = nowStr, LogLUBy = "seed" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.LogTctTransactions.AnyAsync())
        {
            db.LogTctTransactions.AddRange(
                new LogTctTransaction { MessageRefCode = "VTV202600001001", MessageAction = "CAP_MA_CQT", MSTSeller = "0101243150", MSTBuyer = "8012345678", InvoiceCode = "INV202600001", TypeCode = "202", MessageStatus = "ACCEPTED", MessageResult = "202 - CQT đã cấp mã xác thực", Tag = "PBan2.1.0", XmlDigest = "sha256:9f82b1c40e12", DetailText = "Cơ quan thuế cấp mã 0026082512345678 thành công.", CreatedAt = DateTime.UtcNow.AddDays(-5) },
                new LogTctTransaction { MessageRefCode = "VTV202600001002", MessageAction = "DANG_KY_01DKTD", MSTSeller = "0101243150", MSTBuyer = "", InvoiceCode = "", TypeCode = "103", MessageStatus = "ACCEPTED", MessageResult = "103 - Chấp nhận tờ khai 01/ĐKTĐ-HĐĐT", Tag = "DKTD", XmlDigest = "sha256:1b42a9d0e811", DetailText = "Tổng cục Thuế phê duyệt đăng ký sử dụng HĐĐT có mã.", CreatedAt = DateTime.UtcNow.AddDays(-10) },
                new LogTctTransaction { MessageRefCode = "VTV202600001003", MessageAction = "GUI_SAI_SOT_04SS", MSTSeller = "0106888999", MSTBuyer = "0309112233", InvoiceCode = "INV202600004", TypeCode = "301", MessageStatus = "ACCEPTED", MessageResult = "301 - Tiếp nhận thông báo sai sót 04/SS", Tag = "04/SS-HĐĐT", XmlDigest = "sha256:7c22d4f01920", DetailText = "Cơ quan thuế xác nhận tiếp nhận 04/SS-HĐĐT.", CreatedAt = DateTime.UtcNow.AddDays(-2) }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.ExternalTvanSyncLogs.AnyAsync())
        {
            db.ExternalTvanSyncLogs.AddRange(
                new ExternalTvanSyncLog { Provider = "OSHILOTVAN", Direction = "SEND", RefCode = "HILO-SYNC-2026-01", MST = "0101243150", InvoiceNo = "00000001", Status = "ACCEPTED", ResponseCode = "202", Summary = "Đẩy thông điệp 200 sang Hilo CQT UAT thành công (202)." },
                new ExternalTvanSyncLog { Provider = "OSEFYTVAN", Direction = "RECEIVE", RefCode = "EFY-RECV-2026-01", MST = "0106888999", InvoiceNo = "00000004", Status = "SYNCED", ResponseCode = "200", Summary = "Đồng bộ phản hồi trạng thái ký từ cổng EFY-TVAN." },
                new ExternalTvanSyncLog { Provider = "OSACCOUNTING", Direction = "PUSH_FLAG", RefCode = "ACC-ERP-2026-01", MST = "0101243150", InvoiceNo = "00000001", Status = "PUSHED", ResponseCode = "200", Summary = "Cập nhật cờ đồng bộ hạch toán phần mềm kế toán (FlagPushOutSite=1)." }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.MstOrderRecords.AnyAsync())
        {
            db.MstOrderRecords.AddRange(
                new MstOrderRecord { OrderNo = "ORD-TVAN-2026-001", MST = "0101243150", CustomerName = "Công ty CP Ô tô Đông Đô", ProductName = "Gói TVAN PRO 5.000 hóa đơn + Ký số HSM", Qty = 1, Amount = 4_800_000m, PaymentMethodCode = "VNPAY", Status = "PAID" },
                new MstOrderRecord { OrderNo = "ORD-TVAN-2026-002", MST = "0106888999", CustomerName = "Công ty CP Giải pháp Công nghệ Sao Việt", ProductName = "Gói TVAN ENTERPRISE 10.000 hóa đơn", Qty = 1, Amount = 8_500_000m, PaymentMethodCode = "CK", Status = "PAID" }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.OsEfyTvanConfigs.AnyAsync())
        {
            db.OsEfyTvanConfigs.AddRange(
                new OsEfyTvanConfig
                {
                    ConfigCode = "OSEFY_CORE_HN",
                    SystemName = "Cổng Trung gian EFY-TVAN Khu vực Hà Nội",
                    ProviderCode = "OSEFYTVAN",
                    MstTvan = "0102519041",
                    EndpointUrl = "https://tvan-gw.vinatvan.vn/efy/v2/tt78",
                    SoapAction = "TransmitInvoiceTT78",
                    ProtocolVersion = "TT78-2.1.0",
                    TimeoutSeconds = 30,
                    RetryCount = 3,
                    FlagActive = "1",
                    Remark = "Tuyến kết nối chính chuẩn Thông tư 78/2021 & Nghị định 70/2025",
                    LogLUDTimeUTC = nowStr,
                    LogLUBy = "seed"
                },
                new OsEfyTvanConfig
                {
                    ConfigCode = "OSHILO_UAT_CQT",
                    SystemName = "Cổng Truyền nhận Hilo TVAN UAT Tổng cục Thuế",
                    ProviderCode = "OSHILOTVAN",
                    MstTvan = "0106713804",
                    EndpointUrl = "https://tvandemo.hilo.com.vn/api/v2/tt78/transmit",
                    SoapAction = "SendTctMessage200",
                    ProtocolVersion = "TT78-2.1.0",
                    TimeoutSeconds = 45,
                    RetryCount = 5,
                    FlagActive = "1",
                    Remark = "Môi trường kiểm thử truyền nhận thông điệp 200/202/300/400",
                    LogLUDTimeUTC = nowStr,
                    LogLUBy = "seed"
                },
                new OsEfyTvanConfig
                {
                    ConfigCode = "VINATVAN_DIRECT",
                    SystemName = "Hệ thống Trung gian VinaTVAN Core Gateway",
                    ProviderCode = "VINATVAN",
                    MstTvan = "0108999001",
                    EndpointUrl = "https://tvan.vinatvan.vn/api/v2/gateway",
                    SoapAction = "DispatchTctEnvelope",
                    ProtocolVersion = "TT78-2.1.0",
                    TimeoutSeconds = 30,
                    RetryCount = 3,
                    FlagActive = "1",
                    Remark = "Cổng định tuyến mặc định và dự phòng chuyển mạch tự động",
                    LogLUDTimeUTC = nowStr,
                    LogLUBy = "seed"
                }
            );
            await db.SaveChangesAsync();
        }
    }

    private static async Task ExecDdlCommandAsync(AppDbContext db, string sql)
    {
        var conn = db.Database.GetDbConnection();
        var wasOpen = conn.State == System.Data.ConnectionState.Open;
        if (!wasOpen) await conn.OpenAsync();
        try
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            if (!wasOpen) await conn.CloseAsync();
        }
    }

    private static async Task MigrateSqliteExtendedAsync(AppDbContext db)
    {
        if (!db.Database.IsSqlite()) return;
        var stmts = new[]
        {
            @"CREATE TABLE IF NOT EXISTS ""TvanMediaBundles"" (""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL, ""Scope"" TEXT NOT NULL, ""Images"" TEXT NOT NULL DEFAULT '', ""Videos"" TEXT NOT NULL DEFAULT '', ""Pdfs"" TEXT NOT NULL DEFAULT '');",
            @"CREATE UNIQUE INDEX IF NOT EXISTS ""IX_TvanMediaBundles_OrgId_Scope"" ON ""TvanMediaBundles"" (""OrgId"", ""Scope"");",
            @"CREATE TABLE IF NOT EXISTS ""MstSvMstNetworks"" (""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL, ""NetworkID"" TEXT NOT NULL DEFAULT '', ""NetworkName"" TEXT NOT NULL DEFAULT '', ""GroupNetworkID"" TEXT NOT NULL DEFAULT 'VINATVAN', ""MST"" TEXT NOT NULL DEFAULT '', ""OrgIDSln"" TEXT NULL, ""CoreAddr"" TEXT NULL, ""PingAddr"" TEXT NULL, ""XSysAddr"" TEXT NULL, ""WSUrlAddr"" TEXT NULL, ""DBUrlAddr"" TEXT NULL, ""ProvisionStep"" TEXT NOT NULL DEFAULT '11/11 FINISH', ""SchemaInitialized"" INTEGER NOT NULL DEFAULT 1, ""FlagActive"" TEXT NOT NULL DEFAULT '1', ""LogLUDTimeUTC"" TEXT NULL, ""LogLUBy"" TEXT NULL, ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP);",
            @"CREATE TABLE IF NOT EXISTS ""MstSvOrgInNetworks"" (""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL, ""NetworkID"" TEXT NOT NULL DEFAULT '', ""OrgCode"" TEXT NOT NULL DEFAULT '', ""MST"" TEXT NOT NULL DEFAULT '', ""OrgIDSln"" TEXT NULL, ""OrgParent"" TEXT NULL DEFAULT '0', ""FlagActive"" TEXT NOT NULL DEFAULT '1', ""LogLUDTimeUTC"" TEXT NULL, ""LogLUBy"" TEXT NULL);",
            @"CREATE TABLE IF NOT EXISTS ""NetworkProvisionJobs"" (""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL, ""JobCode"" TEXT NOT NULL DEFAULT '', ""NetworkID"" TEXT NOT NULL DEFAULT '', ""MST"" TEXT NOT NULL DEFAULT '', ""OrgName"" TEXT NOT NULL DEFAULT '', ""SolutionCode"" TEXT NOT NULL DEFAULT 'HDDT', ""PackageCode"" TEXT NOT NULL DEFAULT 'TVAN_PRO_1000', ""LicenseQty"" INTEGER NOT NULL DEFAULT 1000, ""CurrentStep"" INTEGER NOT NULL DEFAULT 11, ""Status"" TEXT NOT NULL DEFAULT 'FINISHED', ""StepLogJson"" TEXT NOT NULL DEFAULT '[]', ""ActivatedAt"" TEXT NULL, ""CreatedBy"" TEXT NULL, ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP);",
            @"CREATE TABLE IF NOT EXISTS ""SysSolutions"" (""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL, ""SolutionCode"" TEXT NOT NULL DEFAULT '', ""SolutionName"" TEXT NOT NULL DEFAULT '', ""Version"" TEXT NOT NULL DEFAULT 'V22.TT78', ""SchemaTemplate"" TEXT NOT NULL DEFAULT '', ""DefaultWsUrl"" TEXT NULL, ""FlagActive"" TEXT NOT NULL DEFAULT '1');",
            @"CREATE TABLE IF NOT EXISTS ""SeqCounters"" (""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL, ""SeqKey"" TEXT NOT NULL DEFAULT '', ""Prefix"" TEXT NOT NULL DEFAULT '', ""CurrentValue"" INTEGER NOT NULL DEFAULT 1, ""PaddingLength"" INTEGER NOT NULL DEFAULT 6, ""UpdatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP);",
            @"CREATE TABLE IF NOT EXISTS ""SysUserLicenses"" (""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL, ""UserCode"" TEXT NOT NULL DEFAULT '', ""MST"" TEXT NOT NULL DEFAULT '', ""NetworkID"" TEXT NOT NULL DEFAULT 'NET01', ""LicenseQty"" INTEGER NOT NULL DEFAULT 0, ""UsedQty"" INTEGER NOT NULL DEFAULT 0, ""FlagActive"" TEXT NOT NULL DEFAULT '1', ""AssignedBy"" TEXT NULL, ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP);",
            @"CREATE TABLE IF NOT EXISTS ""MstGovIdTypes"" (""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL, ""GovIDType"" TEXT NOT NULL DEFAULT '', ""GovIDTypeName"" TEXT NOT NULL DEFAULT '', ""FlagActive"" TEXT NOT NULL DEFAULT '1');",
            @"CREATE TABLE IF NOT EXISTS ""MstPaymentMethods"" (""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL, ""PaymentMethodCode"" TEXT NOT NULL DEFAULT '', ""NetworkID"" TEXT NOT NULL DEFAULT 'NET01', ""PaymentMethodName"" TEXT NOT NULL DEFAULT '', ""Remark"" TEXT NULL, ""FlagActive"" TEXT NOT NULL DEFAULT '1');",
            @"CREATE TABLE IF NOT EXISTS ""InosBizMetas"" (""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL, ""Category"" TEXT NOT NULL DEFAULT 'BIZ_FIELD', ""Code"" TEXT NOT NULL DEFAULT '', ""Name"" TEXT NOT NULL DEFAULT '', ""FlagActive"" TEXT NOT NULL DEFAULT '1');",
            @"CREATE TABLE IF NOT EXISTS ""MstTvanIntegs"" (""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL, ""OrgCode"" TEXT NOT NULL DEFAULT '', ""NetworkID"" TEXT NOT NULL DEFAULT 'NET01', ""MSTTCTN_In"" TEXT NULL, ""MSTTCTN_Out"" TEXT NULL, ""IntegrationMode"" TEXT NOT NULL DEFAULT 'TCT_DIRECT_HILO', ""EndpointUrl"" TEXT NULL, ""FlagActive"" TEXT NOT NULL DEFAULT '1', ""LogLUDTimeUTC"" TEXT NULL, ""LogLUBy"" TEXT NULL);",
            @"CREATE TABLE IF NOT EXISTS ""MstOrganizations"" (""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL, ""OrganizationCode"" TEXT NOT NULL DEFAULT '', ""OrganizationName"" TEXT NOT NULL DEFAULT '', ""OrganizationType"" TEXT NOT NULL DEFAULT 'TVAN', ""MST"" TEXT NULL, ""Remark"" TEXT NULL, ""EffStartDTime"" TEXT NULL, ""EffEndDTime"" TEXT NULL, ""FlagActive"" TEXT NOT NULL DEFAULT '1');",
            @"CREATE TABLE IF NOT EXISTS ""MstOrganizationTcgps"" (""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL, ""MST"" TEXT NOT NULL DEFAULT '', ""OrganizationName"" TEXT NOT NULL DEFAULT '', ""EffStartDTime"" TEXT NULL, ""EffEndDTime"" TEXT NULL, ""FlagInit"" TEXT NOT NULL DEFAULT '1', ""FlagActive"" TEXT NOT NULL DEFAULT '1');",
            @"CREATE TABLE IF NOT EXISTS ""MstOrganizationTctns"" (""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL, ""MST"" TEXT NOT NULL DEFAULT '', ""OrganizationName"" TEXT NOT NULL DEFAULT '', ""ReceiveNo"" TEXT NULL, ""EffStartDTime"" TEXT NULL, ""EffEndDTime"" TEXT NULL, ""FlagConnect"" TEXT NOT NULL DEFAULT '1', ""FlagActive"" TEXT NOT NULL DEFAULT '1');",
            @"CREATE TABLE IF NOT EXISTS ""MstTypeCodes"" (""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL, ""TypeCode"" TEXT NOT NULL DEFAULT '', ""TypeDesc"" TEXT NOT NULL DEFAULT '', ""TypeGroup"" TEXT NOT NULL DEFAULT 'TT78_MESSAGE', ""FlagActive"" TEXT NOT NULL DEFAULT '1');",
            @"CREATE TABLE IF NOT EXISTS ""MstMessageTemplates"" (""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL, ""MessageTplCode"" TEXT NOT NULL DEFAULT '', ""NetworkID"" TEXT NOT NULL DEFAULT 'NET01', ""MessageTplName"" TEXT NOT NULL DEFAULT '', ""MessageTypeCode"" TEXT NOT NULL DEFAULT '200', ""MessageTplContent"" TEXT NOT NULL DEFAULT '', ""MessageTplFileName"" TEXT NULL, ""FlagCreate"" TEXT NOT NULL DEFAULT '1', ""FlagActive"" TEXT NOT NULL DEFAULT '1', ""LogLUDTimeUTC"" TEXT NULL, ""LogLUBy"" TEXT NULL);",
            @"CREATE TABLE IF NOT EXISTS ""MstDynamicCommas"" (""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL, ""NetworkID"" TEXT NOT NULL DEFAULT 'NET01', ""OrgCode"" TEXT NOT NULL DEFAULT '', ""FlagStyle"" TEXT NOT NULL DEFAULT '0', ""DecimalPrecision"" INTEGER NOT NULL DEFAULT 2, ""LogLUDTimeUTC"" TEXT NULL, ""LogLUBy"" TEXT NULL);",
            @"CREATE TABLE IF NOT EXISTS ""MstSortColumnInvoices"" (""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL, ""NetworkID"" TEXT NOT NULL DEFAULT 'NET01', ""ColumnCode"" TEXT NOT NULL DEFAULT '', ""Idx"" INTEGER NOT NULL DEFAULT 0, ""ColumnName"" TEXT NOT NULL DEFAULT '', ""ColumnType"" TEXT NOT NULL DEFAULT 'STATIC', ""DBPhysicalType"" TEXT NOT NULL DEFAULT 'TEXT', ""FlagActive"" TEXT NOT NULL DEFAULT '1', ""LogLUDTimeUTC"" TEXT NULL, ""LogLUBy"" TEXT NULL);",
            @"CREATE TABLE IF NOT EXISTS ""LogTctTransactions"" (""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL, ""MessageRefCode"" TEXT NOT NULL DEFAULT '', ""MessageAction"" TEXT NOT NULL DEFAULT '', ""MSTSeller"" TEXT NOT NULL DEFAULT '', ""MSTBuyer"" TEXT NULL, ""InvoiceCode"" TEXT NULL, ""TypeCode"" TEXT NOT NULL DEFAULT '200', ""MessageStatus"" TEXT NOT NULL DEFAULT 'SENT', ""MessageResult"" TEXT NOT NULL DEFAULT '', ""Tag"" TEXT NULL, ""XmlDigest"" TEXT NULL, ""DetailText"" TEXT NULL, ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP);",
            @"CREATE TABLE IF NOT EXISTS ""ExternalTvanSyncLogs"" (""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL, ""Provider"" TEXT NOT NULL DEFAULT 'OSEFYTVAN', ""Direction"" TEXT NOT NULL DEFAULT 'SEND', ""RefCode"" TEXT NOT NULL DEFAULT '', ""MST"" TEXT NULL, ""InvoiceNo"" TEXT NULL, ""Status"" TEXT NOT NULL DEFAULT 'SUCCESS', ""ResponseCode"" TEXT NOT NULL DEFAULT '200', ""Summary"" TEXT NULL, ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP);",
            @"CREATE TABLE IF NOT EXISTS ""MstOrderRecords"" (""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL, ""OrderNo"" TEXT NOT NULL DEFAULT '', ""MST"" TEXT NOT NULL DEFAULT '', ""CustomerName"" TEXT NOT NULL DEFAULT '', ""ProductName"" TEXT NOT NULL DEFAULT '', ""Qty"" INTEGER NOT NULL DEFAULT 1, ""Amount"" TEXT NOT NULL DEFAULT '0', ""PaymentMethodCode"" TEXT NOT NULL DEFAULT 'VNPAY', ""Status"" TEXT NOT NULL DEFAULT 'PAID', ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP);",
            @"CREATE TABLE IF NOT EXISTS ""OsEfyTvanConfigs"" (""Id"" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, ""OrgId"" TEXT NOT NULL, ""ConfigCode"" TEXT NOT NULL DEFAULT '', ""SystemName"" TEXT NOT NULL DEFAULT '', ""ProviderCode"" TEXT NOT NULL DEFAULT 'OSEFYTVAN', ""MstTvan"" TEXT NOT NULL DEFAULT '0108999001', ""EndpointUrl"" TEXT NOT NULL DEFAULT '', ""SoapAction"" TEXT NULL, ""ProtocolVersion"" TEXT NOT NULL DEFAULT 'TT78-2.1.0', ""TimeoutSeconds"" INTEGER NOT NULL DEFAULT 30, ""RetryCount"" INTEGER NOT NULL DEFAULT 3, ""FlagActive"" TEXT NOT NULL DEFAULT '1', ""Remark"" TEXT NULL, ""LogLUDTimeUTC"" TEXT NULL, ""LogLUBy"" TEXT NULL, ""CreatedAt"" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP);"
        };
        foreach (var s in stmts) await ExecDdlCommandAsync(db, s);
    }

    private static async Task MigratePostgresExtendedAsync(AppDbContext db)
    {
        if (!db.Database.IsNpgsql()) return;
        var stmts = new[]
        {
            "CREATE TABLE IF NOT EXISTS minitvan.\"TvanMediaBundles\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"Scope\" text NOT NULL, \"Images\" text NOT NULL DEFAULT '', \"Videos\" text NOT NULL DEFAULT '', \"Pdfs\" text NOT NULL DEFAULT '')",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_TvanMediaBundles_OrgId_Scope\" ON minitvan.\"TvanMediaBundles\" (\"OrgId\", \"Scope\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"MstSvMstNetworks\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"NetworkID\" text NOT NULL DEFAULT '', \"NetworkName\" text NOT NULL DEFAULT '', \"GroupNetworkID\" text NOT NULL DEFAULT 'VINATVAN', \"MST\" text NOT NULL DEFAULT '', \"OrgIDSln\" text NULL, \"CoreAddr\" text NULL, \"PingAddr\" text NULL, \"XSysAddr\" text NULL, \"WSUrlAddr\" text NULL, \"DBUrlAddr\" text NULL, \"ProvisionStep\" text NOT NULL DEFAULT '11/11 FINISH', \"SchemaInitialized\" boolean NOT NULL DEFAULT true, \"FlagActive\" text NOT NULL DEFAULT '1', \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now())",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstSvMstNetworks_OrgId_NetworkID\" ON minitvan.\"MstSvMstNetworks\" (\"OrgId\", \"NetworkID\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"MstSvOrgInNetworks\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"NetworkID\" text NOT NULL DEFAULT '', \"OrgCode\" text NOT NULL DEFAULT '', \"MST\" text NOT NULL DEFAULT '', \"OrgIDSln\" text NULL, \"OrgParent\" text NULL DEFAULT '0', \"FlagActive\" text NOT NULL DEFAULT '1', \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL)",
            "CREATE TABLE IF NOT EXISTS minitvan.\"NetworkProvisionJobs\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"JobCode\" text NOT NULL DEFAULT '', \"NetworkID\" text NOT NULL DEFAULT '', \"MST\" text NOT NULL DEFAULT '', \"OrgName\" text NOT NULL DEFAULT '', \"SolutionCode\" text NOT NULL DEFAULT 'HDDT', \"PackageCode\" text NOT NULL DEFAULT 'TVAN_PRO_1000', \"LicenseQty\" int NOT NULL DEFAULT 1000, \"CurrentStep\" int NOT NULL DEFAULT 11, \"Status\" text NOT NULL DEFAULT 'FINISHED', \"StepLogJson\" text NOT NULL DEFAULT '[]', \"ActivatedAt\" timestamp NULL, \"CreatedBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now())",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_NetworkProvisionJobs_OrgId_JobCode\" ON minitvan.\"NetworkProvisionJobs\" (\"OrgId\", \"JobCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"SysSolutions\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"SolutionCode\" text NOT NULL DEFAULT '', \"SolutionName\" text NOT NULL DEFAULT '', \"Version\" text NOT NULL DEFAULT 'V22.TT78', \"SchemaTemplate\" text NOT NULL DEFAULT '', \"DefaultWsUrl\" text NULL, \"FlagActive\" text NOT NULL DEFAULT '1')",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SysSolutions_OrgId_SolutionCode\" ON minitvan.\"SysSolutions\" (\"OrgId\", \"SolutionCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"SeqCounters\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"SeqKey\" text NOT NULL DEFAULT '', \"Prefix\" text NOT NULL DEFAULT '', \"CurrentValue\" bigint NOT NULL DEFAULT 1, \"PaddingLength\" int NOT NULL DEFAULT 6, \"UpdatedAt\" timestamp NOT NULL DEFAULT now())",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SeqCounters_OrgId_SeqKey\" ON minitvan.\"SeqCounters\" (\"OrgId\", \"SeqKey\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"SysUserLicenses\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"UserCode\" text NOT NULL DEFAULT '', \"MST\" text NOT NULL DEFAULT '', \"NetworkID\" text NOT NULL DEFAULT 'NET01', \"LicenseQty\" int NOT NULL DEFAULT 0, \"UsedQty\" int NOT NULL DEFAULT 0, \"FlagActive\" text NOT NULL DEFAULT '1', \"AssignedBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now())",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_SysUserLicenses_OrgId_UserCode_MST\" ON minitvan.\"SysUserLicenses\" (\"OrgId\", \"UserCode\", \"MST\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"MstGovIdTypes\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"GovIDType\" text NOT NULL DEFAULT '', \"GovIDTypeName\" text NOT NULL DEFAULT '', \"FlagActive\" text NOT NULL DEFAULT '1')",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstGovIdTypes_OrgId_GovIDType\" ON minitvan.\"MstGovIdTypes\" (\"OrgId\", \"GovIDType\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"MstPaymentMethods\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"PaymentMethodCode\" text NOT NULL DEFAULT '', \"NetworkID\" text NOT NULL DEFAULT 'NET01', \"PaymentMethodName\" text NOT NULL DEFAULT '', \"Remark\" text NULL, \"FlagActive\" text NOT NULL DEFAULT '1')",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstPaymentMethods_OrgId_PaymentMethodCode\" ON minitvan.\"MstPaymentMethods\" (\"OrgId\", \"PaymentMethodCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"InosBizMetas\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"Category\" text NOT NULL DEFAULT 'BIZ_FIELD', \"Code\" text NOT NULL DEFAULT '', \"Name\" text NOT NULL DEFAULT '', \"FlagActive\" text NOT NULL DEFAULT '1')",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_InosBizMetas_OrgId_Category_Code\" ON minitvan.\"InosBizMetas\" (\"OrgId\", \"Category\", \"Code\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"MstTvanIntegs\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"OrgCode\" text NOT NULL DEFAULT '', \"NetworkID\" text NOT NULL DEFAULT 'NET01', \"MSTTCTN_In\" text NULL, \"MSTTCTN_Out\" text NULL, \"IntegrationMode\" text NOT NULL DEFAULT 'TCT_DIRECT_HILO', \"EndpointUrl\" text NULL, \"FlagActive\" text NOT NULL DEFAULT '1', \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstTvanIntegs_OrgId_OrgCode\" ON minitvan.\"MstTvanIntegs\" (\"OrgId\", \"OrgCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"MstOrganizations\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"OrganizationCode\" text NOT NULL DEFAULT '', \"OrganizationName\" text NOT NULL DEFAULT '', \"OrganizationType\" text NOT NULL DEFAULT 'TVAN', \"MST\" text NULL, \"Remark\" text NULL, \"EffStartDTime\" text NULL, \"EffEndDTime\" text NULL, \"FlagActive\" text NOT NULL DEFAULT '1')",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstOrganizations_OrgId_OrganizationCode\" ON minitvan.\"MstOrganizations\" (\"OrgId\", \"OrganizationCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"MstOrganizationTcgps\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"MST\" text NOT NULL DEFAULT '', \"OrganizationName\" text NOT NULL DEFAULT '', \"EffStartDTime\" text NULL, \"EffEndDTime\" text NULL, \"FlagInit\" text NOT NULL DEFAULT '1', \"FlagActive\" text NOT NULL DEFAULT '1')",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstOrganizationTcgps_OrgId_MST\" ON minitvan.\"MstOrganizationTcgps\" (\"OrgId\", \"MST\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"MstOrganizationTctns\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"MST\" text NOT NULL DEFAULT '', \"OrganizationName\" text NOT NULL DEFAULT '', \"ReceiveNo\" text NULL, \"EffStartDTime\" text NULL, \"EffEndDTime\" text NULL, \"FlagConnect\" text NOT NULL DEFAULT '1', \"FlagActive\" text NOT NULL DEFAULT '1')",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstOrganizationTctns_OrgId_MST\" ON minitvan.\"MstOrganizationTctns\" (\"OrgId\", \"MST\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"MstTypeCodes\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"TypeCode\" text NOT NULL DEFAULT '', \"TypeDesc\" text NOT NULL DEFAULT '', \"TypeGroup\" text NOT NULL DEFAULT 'TT78_MESSAGE', \"FlagActive\" text NOT NULL DEFAULT '1')",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstTypeCodes_OrgId_TypeCode\" ON minitvan.\"MstTypeCodes\" (\"OrgId\", \"TypeCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"MstMessageTemplates\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"MessageTplCode\" text NOT NULL DEFAULT '', \"NetworkID\" text NOT NULL DEFAULT 'NET01', \"MessageTplName\" text NOT NULL DEFAULT '', \"MessageTypeCode\" text NOT NULL DEFAULT '200', \"MessageTplContent\" text NOT NULL DEFAULT '', \"MessageTplFileName\" text NULL, \"FlagCreate\" text NOT NULL DEFAULT '1', \"FlagActive\" text NOT NULL DEFAULT '1', \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstMessageTemplates_OrgId_MessageTplCode\" ON minitvan.\"MstMessageTemplates\" (\"OrgId\", \"MessageTplCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"MstDynamicCommas\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"NetworkID\" text NOT NULL DEFAULT 'NET01', \"OrgCode\" text NOT NULL DEFAULT '', \"FlagStyle\" text NOT NULL DEFAULT '0', \"DecimalPrecision\" int NOT NULL DEFAULT 2, \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstDynamicCommas_OrgId_OrgCode\" ON minitvan.\"MstDynamicCommas\" (\"OrgId\", \"OrgCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"MstSortColumnInvoices\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"NetworkID\" text NOT NULL DEFAULT 'NET01', \"ColumnCode\" text NOT NULL DEFAULT '', \"Idx\" int NOT NULL DEFAULT 0, \"ColumnName\" text NOT NULL DEFAULT '', \"ColumnType\" text NOT NULL DEFAULT 'STATIC', \"DBPhysicalType\" text NOT NULL DEFAULT 'TEXT', \"FlagActive\" text NOT NULL DEFAULT '1', \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL)",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstSortColumnInvoices_OrgId_NetworkID_ColumnCode\" ON minitvan.\"MstSortColumnInvoices\" (\"OrgId\", \"NetworkID\", \"ColumnCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"LogTctTransactions\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"MessageRefCode\" text NOT NULL DEFAULT '', \"MessageAction\" text NOT NULL DEFAULT '', \"MSTSeller\" text NOT NULL DEFAULT '', \"MSTBuyer\" text NULL, \"InvoiceCode\" text NULL, \"TypeCode\" text NOT NULL DEFAULT '200', \"MessageStatus\" text NOT NULL DEFAULT 'SENT', \"MessageResult\" text NOT NULL DEFAULT '', \"Tag\" text NULL, \"XmlDigest\" text NULL, \"DetailText\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now())",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_LogTctTransactions_OrgId_MessageRefCode\" ON minitvan.\"LogTctTransactions\" (\"OrgId\", \"MessageRefCode\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"ExternalTvanSyncLogs\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"Provider\" text NOT NULL DEFAULT 'OSEFYTVAN', \"Direction\" text NOT NULL DEFAULT 'SEND', \"RefCode\" text NOT NULL DEFAULT '', \"MST\" text NULL, \"InvoiceNo\" text NULL, \"Status\" text NOT NULL DEFAULT 'SUCCESS', \"ResponseCode\" text NOT NULL DEFAULT '200', \"Summary\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now())",
            "CREATE TABLE IF NOT EXISTS minitvan.\"MstOrderRecords\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"OrderNo\" text NOT NULL DEFAULT '', \"MST\" text NOT NULL DEFAULT '', \"CustomerName\" text NOT NULL DEFAULT '', \"ProductName\" text NOT NULL DEFAULT '', \"Qty\" int NOT NULL DEFAULT 1, \"Amount\" numeric(18,2) NOT NULL DEFAULT 0, \"PaymentMethodCode\" text NOT NULL DEFAULT 'VNPAY', \"Status\" text NOT NULL DEFAULT 'PAID', \"CreatedAt\" timestamp NOT NULL DEFAULT now())",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_MstOrderRecords_OrgId_OrderNo\" ON minitvan.\"MstOrderRecords\" (\"OrgId\", \"OrderNo\")",
            "CREATE TABLE IF NOT EXISTS minitvan.\"OsEfyTvanConfigs\" (\"Id\" serial PRIMARY KEY, \"OrgId\" uuid NOT NULL, \"ConfigCode\" text NOT NULL DEFAULT '', \"SystemName\" text NOT NULL DEFAULT '', \"ProviderCode\" text NOT NULL DEFAULT 'OSEFYTVAN', \"MstTvan\" text NOT NULL DEFAULT '0108999001', \"EndpointUrl\" text NOT NULL DEFAULT '', \"SoapAction\" text NULL, \"ProtocolVersion\" text NOT NULL DEFAULT 'TT78-2.1.0', \"TimeoutSeconds\" int NOT NULL DEFAULT 30, \"RetryCount\" int NOT NULL DEFAULT 3, \"FlagActive\" text NOT NULL DEFAULT '1', \"Remark\" text NULL, \"LogLUDTimeUTC\" text NULL, \"LogLUBy\" text NULL, \"CreatedAt\" timestamp NOT NULL DEFAULT now())",
            "CREATE UNIQUE INDEX IF NOT EXISTS \"IX_OsEfyTvanConfigs_OrgId_ConfigCode\" ON minitvan.\"OsEfyTvanConfigs\" (\"OrgId\", \"ConfigCode\")"
        };
        foreach (var s in stmts)
        {
            try { await ExecDdlCommandAsync(db, s); }
            catch (Exception ex) { Console.Error.WriteLine($"[MiniTVAN] Seeder.Extended DDL skipped ({ex.GetType().Name})"); }
        }
    }
}
