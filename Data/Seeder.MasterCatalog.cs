using Microsoft.EntityFrameworkCore;
using MiniTVAN.Models;

namespace MiniTVAN.Data;

public static partial class Seeder
{
    private static async Task SeedMasterCatalogAsync(AppDbContext db)
    {
        var nowStr = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
        var todayStr = DateTime.Today.ToString("yyyy-MM-dd");

        if (!await db.MstGuiTongHops.AnyAsync(x => x.SBTHDLieu == "BTH-2026-0002"))
        {
            db.MstGuiTongHops.Add(new MstGuiTongHop
            {
                SBTHDLieu = "BTH-2026-0002",
                LKDLieu = "T",
                KDLieu = DateTime.Today.ToString("yyyy-MM"),
                BSLThu = "0",
                NntOrgID = "ORG02",
                PBan = "2.0.0",
                MSo = "01/TH-HĐĐT",
                Ten = "Bảng tổng hợp dữ liệu hóa đơn điện tử tháng",
                LDau = "1",
                TNNT = "Công ty TNHH Miền Nam",
                MST = "0312345678",
                NLap = todayStr,
                HDDIn = "0",
                LHHoa = "9",
                SerialNumberCA = "54010102030405060708090A0B0D",
                SignMode = "SERVER_HSM",
                MessageStatus = "SENT",
                MessageSentCode = "TD400-2026-0002",
                MaTDiep = "400",
                LogLUDTimeUTC = nowStr,
                LogLUBy = "seed"
            });
            await db.SaveChangesAsync();
        }

        if (!await db.NntServiceStopRequests.AnyAsync(x => x.MST == "0106888999"))
        {
            db.NntServiceStopRequests.Add(new NntServiceStopRequest
            {
                MST = "0106888999",
                NNTFullName = "Công ty CP Giải pháp Công nghệ Sao Việt",
                GovTaxName = "Chi cục Thuế Cầu Giấy",
                ServiceStopReason = "2",
                ServiceStopDetails = "Tạm ngừng theo đề nghị chuyển đổi mẫu hóa đơn điện tử",
                ReqStopDate = todayStr,
                SignatureSerial = "54010102030405060708090A0B0C",
                Status = "SUBMITTED",
                LogLUDTimeUTC = nowStr,
                LogLUBy = "seed"
            });
            await db.SaveChangesAsync();
        }
    }
}
