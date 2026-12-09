// Danh mục 134 màn hình React SPA chuyển đổi 1:1 (làm giàu cột nghiệp vụ & bổ sung Legal Docs TT78 + ToolGenNetWork + 17 TVAN Controllers)
const TVAN_SCREENS_MANIFEST_RAW = [
    {
        "index": 1,
        "folder": "Invoice_Invoice",
        "title": "Invoice Invoice — Detail",
        "sourceFile": "Detail.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/Detail.cshtml",
        "provenance": "port 1:1 Detail.cshtml",
        "apiEndpoint": "/api/v1/invoices/search",
        "reactRoute": "/invoices",
        "columns": [
            "Mã tra cứu (InvoiceCode)",
            "Mẫu số / Ký hiệu",
            "Số HĐ",
            "MST Người mua",
            "Tên đơn vị mua",
            "Tổng thanh toán",
            "Trạng thái CQT"
        ],
        "description": "Quản lý phát hành, ký số XAdES-BES, điều chỉnh/thay thế, in A4 và xuất XML TT78 2.1.0 cho hóa đơn điện tử."
    },
    {
        "index": 2,
        "folder": "InvoiceTempGroup",
        "title": "InvoiceTempGroup — Import",
        "sourceFile": "Import.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/InvoiceTempGroup/Import.cshtml",
        "provenance": "port 1:1 Import.cshtml",
        "apiEndpoint": "/api/v1/master-catalog/invoice-temp-group",
        "reactRoute": "/invoice-cell-templates",
        "columns": [
            "Mã nhóm mẫu",
            "Tên nhóm mẫu",
            "MST",
            "Loại VAT",
            "Thông tư",
            "Kiểu HH",
            "Trạng thái"
        ],
        "description": "Xây dựng và quản lý nhóm mẫu hóa đơn động theo 1VAT/NVAT và trường dữ liệu mở rộng."
    },
    {
        "index": 3,
        "folder": "SignGate_Home",
        "title": "SignGate Home — Index",
        "sourceFile": "Index.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/SignGate/Dev/V10/idN.MstSvCenter.Biz.Web/Views/Home/Index.cshtml",
        "provenance": "port 1:1 Index.cshtml",
        "apiEndpoint": "/api/v1/dashboard/summary",
        "reactRoute": "/",
        "columns": [
            "NetworkID",
            "CoreAddr",
            "Tổng NNT hoạt động",
            "Phiên ký số XAdES",
            "Trạng thái Gateway"
        ],
        "description": "Bảng điều phối trung tâm cổng ký số tập trung SignGate."
    },
    {
        "index": 4,
        "folder": "Invoice_Invoice",
        "title": "Invoice Invoice — Search",
        "sourceFile": "Search.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/Search.cshtml",
        "provenance": "port 1:1 Search.cshtml",
        "apiEndpoint": "/api/v1/invoices/search",
        "reactRoute": "/invoices",
        "columns": [
            "Mã tra cứu (InvoiceCode)",
            "Mẫu số / Ký hiệu",
            "Số HĐ",
            "MST Người mua",
            "Tên đơn vị mua",
            "Tổng thanh toán",
            "Trạng thái CQT"
        ],
        "description": "Quản lý phát hành, ký số XAdES-BES, điều chỉnh/thay thế, in A4 và xuất XML TT78 2.1.0 cho hóa đơn điện tử."
    },
    {
        "index": 5,
        "folder": "Invoice_Invoice",
        "title": "Invoice Invoice — ViewInvoice",
        "sourceFile": "ViewInvoice.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/ViewInvoice.cshtml",
        "provenance": "port 1:1 ViewInvoice.cshtml",
        "apiEndpoint": "/api/v1/invoices/search",
        "reactRoute": "/invoices",
        "columns": [
            "Mã tra cứu (InvoiceCode)",
            "Mẫu số / Ký hiệu",
            "Số HĐ",
            "MST Người mua",
            "Tên đơn vị mua",
            "Tổng thanh toán",
            "Trạng thái CQT"
        ],
        "description": "Quản lý phát hành, ký số XAdES-BES, điều chỉnh/thay thế, in A4 và xuất XML TT78 2.1.0 cho hóa đơn điện tử."
    },
    {
        "index": 10,
        "folder": "Invoice_Invoice",
        "title": "Invoice Invoice — 1VAT",
        "sourceFile": "1VAT.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/1VAT.cshtml",
        "provenance": "port 1:1 1VAT.cshtml",
        "apiEndpoint": "/api/v1/invoices/search",
        "reactRoute": "/invoices",
        "columns": [
            "Mã tra cứu (InvoiceCode)",
            "Mẫu số / Ký hiệu",
            "Số HĐ",
            "MST Người mua",
            "Tên đơn vị mua",
            "Tổng thanh toán",
            "Trạng thái CQT"
        ],
        "description": "Quản lý phát hành, ký số XAdES-BES, điều chỉnh/thay thế, in A4 và xuất XML TT78 2.1.0 cho hóa đơn điện tử."
    },
    {
        "index": 11,
        "folder": "Home",
        "title": "Home — About",
        "sourceFile": "About.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Home/About.cshtml",
        "provenance": "port 1:1 About.cshtml",
        "apiEndpoint": "/api/v1/home/about",
        "reactRoute": "/",
        "columns": [
            "Phiên bản VinaTVAN",
            "Đơn vị sử dụng",
            "MST",
            "Hạn mức còn lại",
            "Kênh hỗ trợ"
        ],
        "description": "Thông tin hệ thống, bản quyền sử dụng và tiếp nhận yêu cầu hỗ trợ kỹ thuật."
    },
    {
        "index": 12,
        "folder": "Register",
        "title": "Register — Active",
        "sourceFile": "Active.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Register/Active.cshtml",
        "provenance": "port 1:1 Active.cshtml",
        "apiEndpoint": "/api/v1/register/activations",
        "reactRoute": "/register-service",
        "columns": [
            "Mã đơn vị / MST",
            "Tên doanh nghiệp",
            "Mã thanh toán",
            "Gói dịch vụ",
            "Số lượng HĐ",
            "Số tiền TT",
            "Trạng thái ĐK"
        ],
        "description": "Đăng ký mở mạng lưới TVAN, kích hoạt tài khoản, gia hạn bản quyền và thanh toán VNPay."
    },
    {
        "index": 13,
        "folder": "Register",
        "title": "Register — ActiveAccount",
        "sourceFile": "ActiveAccount.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Register/ActiveAccount.cshtml",
        "provenance": "port 1:1 ActiveAccount.cshtml",
        "apiEndpoint": "/api/v1/register/activations",
        "reactRoute": "/register-service",
        "columns": [
            "Mã đơn vị / MST",
            "Tên doanh nghiệp",
            "Mã thanh toán",
            "Gói dịch vụ",
            "Số lượng HĐ",
            "Số tiền TT",
            "Trạng thái ĐK"
        ],
        "description": "Đăng ký mở mạng lưới TVAN, kích hoạt tài khoản, gia hạn bản quyền và thanh toán VNPay."
    },
    {
        "index": 14,
        "folder": "Map_UserInNotifyType",
        "title": "Map UserInNotifyType — BindDataMap_UserInNotifyType",
        "sourceFile": "BindDataMap_UserInNotifyType.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Map_UserInNotifyType/BindDataMap_UserInNotifyType.cshtml",
        "provenance": "port 1:1 BindDataMap_UserInNotifyType.cshtml",
        "apiEndpoint": "/api/v1/master-catalog/map-user-notify",
        "reactRoute": "/master-catalog/map-user-notify",
        "columns": [
            "UserCode",
            "NotifyType",
            "FlagNotify",
            "LogLUBy",
            "LogLUDTimeUTC"
        ],
        "description": "Thiết lập đăng ký nhận thông báo nghiệp vụ theo từng tài khoản."
    },
    {
        "index": 15,
        "folder": "Register",
        "title": "Register — BuyPackage",
        "sourceFile": "BuyPackage.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Register/BuyPackage.cshtml",
        "provenance": "port 1:1 BuyPackage.cshtml",
        "apiEndpoint": "/api/v1/packages/orders",
        "reactRoute": "/register-service",
        "columns": [
            "Mã đơn vị / MST",
            "Tên doanh nghiệp",
            "Mã thanh toán",
            "Gói dịch vụ",
            "Số lượng HĐ",
            "Số tiền TT",
            "Trạng thái ĐK"
        ],
        "description": "Đăng ký mở mạng lưới TVAN, kích hoạt tài khoản, gia hạn bản quyền và thanh toán VNPay."
    },
    {
        "index": 16,
        "folder": "Sys_User",
        "title": "Sys User — ChangePassword",
        "sourceFile": "ChangePassword.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Sys_User/ChangePassword.cshtml",
        "provenance": "port 1:1 ChangePassword.cshtml",
        "apiEndpoint": "/api/v1/master-catalog/sys-user",
        "reactRoute": "/master-catalog/sys-user",
        "columns": [
            "UserCode",
            "UserName",
            "Email",
            "MST",
            "DepartmentCode",
            "FlagSysAdmin",
            "FlagActive"
        ],
        "description": "Quản lý tài khoản đăng nhập, bảo mật mật khẩu và lịch sử phiên."
    },
    {
        "index": 17,
        "folder": "Mst_NNT",
        "title": "Mst NNT — CKS",
        "sourceFile": "CKS.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Mst_NNT/CKS.cshtml",
        "provenance": "port 1:1 CKS.cshtml",
        "apiEndpoint": "/api/v1/master-catalog/nnt-cks",
        "reactRoute": "/master-catalog/nnt-cks",
        "columns": [
            "MST",
            "Tên đơn vị (NNTFullName)",
            "Địa chỉ",
            "Cơ quan thuế",
            "Chữ ký số (CA)",
            "Gói dịch vụ",
            "Trạng thái TCT"
        ],
        "description": "Hồ sơ Người nộp thuế, quản lý Chứng thư số (Mst_OrgCKS) và tờ khai ngừng dịch vụ."
    },
    {
        "index": 18,
        "folder": "Home",
        "title": "Home — Contact",
        "sourceFile": "Contact.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Home/Contact.cshtml",
        "provenance": "port 1:1 Contact.cshtml",
        "apiEndpoint": "/api/v1/home/contacts",
        "reactRoute": "/",
        "columns": [
            "Phiên bản VinaTVAN",
            "Đơn vị sử dụng",
            "MST",
            "Hạn mức còn lại",
            "Kênh hỗ trợ"
        ],
        "description": "Thông tin hệ thống, bản quyền sử dụng và tiếp nhận yêu cầu hỗ trợ kỹ thuật."
    },
    {
        "index": 19,
        "folder": "Invoice_Invoice",
        "title": "Invoice Invoice — CopyAndCreate",
        "sourceFile": "CopyAndCreate.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/CopyAndCreate.cshtml",
        "provenance": "port 1:1 CopyAndCreate.cshtml",
        "apiEndpoint": "/api/v1/invoices/search",
        "reactRoute": "/invoices",
        "columns": [
            "Mã tra cứu (InvoiceCode)",
            "Mẫu số / Ký hiệu",
            "Số HĐ",
            "MST Người mua",
            "Tên đơn vị mua",
            "Tổng thanh toán",
            "Trạng thái CQT"
        ],
        "description": "Quản lý phát hành, ký số XAdES-BES, điều chỉnh/thay thế, in A4 và xuất XML TT78 2.1.0 cho hóa đơn điện tử."
    },
    {
        "index": 20,
        "folder": "Invoice_Invoice",
        "title": "Invoice Invoice — CopyAndCreateCKTM",
        "sourceFile": "CopyAndCreateCKTM.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/CopyAndCreateCKTM.cshtml",
        "provenance": "port 1:1 CopyAndCreateCKTM.cshtml",
        "apiEndpoint": "/api/v1/invoices/search",
        "reactRoute": "/invoices",
        "columns": [
            "Mã tra cứu (InvoiceCode)",
            "Mẫu số / Ký hiệu",
            "Số HĐ",
            "MST Người mua",
            "Tên đơn vị mua",
            "Tổng thanh toán",
            "Trạng thái CQT"
        ],
        "description": "Quản lý phát hành, ký số XAdES-BES, điều chỉnh/thay thế, in A4 và xuất XML TT78 2.1.0 cho hóa đơn điện tử."
    },
    {
        "index": 21,
        "folder": "Account",
        "title": "Account — Create",
        "sourceFile": "Create.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Account/Create.cshtml",
        "provenance": "port 1:1 Create.cshtml",
        "apiEndpoint": "/api/v1/master-catalog/sys-user",
        "reactRoute": "/master-catalog/sys-user",
        "columns": [
            "UserCode",
            "MST",
            "Trạng thái đăng nhập",
            "Địa chỉ IP",
            "Thời gian"
        ],
        "description": "Xác thực phiên làm việc, quên mật khẩu và đặt lại mật khẩu an toàn."
    },
    {
        "index": 22,
        "folder": "Invoice_Invoice",
        "title": "Invoice Invoice — Create_HD_SS",
        "sourceFile": "Create_HD_SS.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/Create_HD_SS.cshtml",
        "provenance": "port 1:1 Create_HD_SS.cshtml",
        "apiEndpoint": "/api/v1/invoices/search",
        "reactRoute": "/invoices",
        "columns": [
            "Mã tra cứu (InvoiceCode)",
            "Mẫu số / Ký hiệu",
            "Số HĐ",
            "MST Người mua",
            "Tên đơn vị mua",
            "Tổng thanh toán",
            "Trạng thái CQT"
        ],
        "description": "Quản lý phát hành, ký số XAdES-BES, điều chỉnh/thay thế, in A4 và xuất XML TT78 2.1.0 cho hóa đơn điện tử."
    },
    {
        "index": 23,
        "folder": "Invoice_Invoice",
        "title": "Invoice Invoice — CreateCKTM",
        "sourceFile": "CreateCKTM.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/CreateCKTM.cshtml",
        "provenance": "port 1:1 CreateCKTM.cshtml",
        "apiEndpoint": "/api/v1/invoices/search",
        "reactRoute": "/invoices",
        "columns": [
            "Mã tra cứu (InvoiceCode)",
            "Mẫu số / Ký hiệu",
            "Số HĐ",
            "MST Người mua",
            "Tên đơn vị mua",
            "Tổng thanh toán",
            "Trạng thái CQT"
        ],
        "description": "Quản lý phát hành, ký số XAdES-BES, điều chỉnh/thay thế, in A4 và xuất XML TT78 2.1.0 cho hóa đơn điện tử."
    },
    {
        "index": 24,
        "folder": "Invoice_Invoice",
        "title": "Invoice Invoice — CreateCKTM_HD_SS",
        "sourceFile": "CreateCKTM_HD_SS.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/CreateCKTM_HD_SS.cshtml",
        "provenance": "port 1:1 CreateCKTM_HD_SS.cshtml",
        "apiEndpoint": "/api/v1/invoices/search",
        "reactRoute": "/invoices",
        "columns": [
            "Mã tra cứu (InvoiceCode)",
            "Mẫu số / Ký hiệu",
            "Số HĐ",
            "MST Người mua",
            "Tên đơn vị mua",
            "Tổng thanh toán",
            "Trạng thái CQT"
        ],
        "description": "Quản lý phát hành, ký số XAdES-BES, điều chỉnh/thay thế, in A4 và xuất XML TT78 2.1.0 cho hóa đơn điện tử."
    },
    {
        "index": 25,
        "folder": "Register",
        "title": "Register — CreateMaster",
        "sourceFile": "CreateMaster.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Register/CreateMaster.cshtml",
        "provenance": "port 1:1 CreateMaster.cshtml",
        "apiEndpoint": "/api/v1/register/master",
        "reactRoute": "/register-service",
        "columns": [
            "Mã đơn vị / MST",
            "Tên doanh nghiệp",
            "Mã thanh toán",
            "Gói dịch vụ",
            "Số lượng HĐ",
            "Số tiền TT",
            "Trạng thái ĐK"
        ],
        "description": "Đăng ký mở mạng lưới TVAN, kích hoạt tài khoản, gia hạn bản quyền và thanh toán VNPay."
    },
    {
        "index": 26,
        "folder": "Register",
        "title": "Register — CreateNetwork",
        "sourceFile": "CreateNetwork.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Register/CreateNetwork.cshtml",
        "provenance": "port 1:1 CreateNetwork.cshtml",
        "apiEndpoint": "/api/v1/networks",
        "reactRoute": "/register-service",
        "columns": [
            "Mã đơn vị / MST",
            "Tên doanh nghiệp",
            "Mã thanh toán",
            "Gói dịch vụ",
            "Số lượng HĐ",
            "Số tiền TT",
            "Trạng thái ĐK"
        ],
        "description": "Đăng ký mở mạng lưới TVAN, kích hoạt tài khoản, gia hạn bản quyền và thanh toán VNPay."
    },
    {
        "index": 27,
        "folder": "Register",
        "title": "Register — CreateNetworkNoCreateOrg",
        "sourceFile": "CreateNetworkNoCreateOrg.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Register/CreateNetworkNoCreateOrg.cshtml",
        "provenance": "port 1:1 CreateNetworkNoCreateOrg.cshtml",
        "apiEndpoint": "/api/v1/register/network-no-org",
        "reactRoute": "/register-service",
        "columns": [
            "Mã đơn vị / MST",
            "Tên doanh nghiệp",
            "Mã thanh toán",
            "Gói dịch vụ",
            "Số lượng HĐ",
            "Số tiền TT",
            "Trạng thái ĐK"
        ],
        "description": "Đăng ký mở mạng lưới TVAN, kích hoạt tài khoản, gia hạn bản quyền và thanh toán VNPay."
    },
    {
        "index": 28,
        "folder": "Register",
        "title": "Register — CreateOld",
        "sourceFile": "CreateOld.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Register/CreateOld.cshtml",
        "provenance": "port 1:1 CreateOld.cshtml",
        "apiEndpoint": "/api/v1/register/create-old",
        "reactRoute": "/register-service",
        "columns": [
            "Mã đơn vị / MST",
            "Tên doanh nghiệp",
            "Mã thanh toán",
            "Gói dịch vụ",
            "Số lượng HĐ",
            "Số tiền TT",
            "Trạng thái ĐK"
        ],
        "description": "Đăng ký mở mạng lưới TVAN, kích hoạt tài khoản, gia hạn bản quyền và thanh toán VNPay."
    },
    {
        "index": 29,
        "folder": "Invoice_TempInvoice",
        "title": "Invoice TempInvoice — CreateReportbro",
        "sourceFile": "CreateReportbro.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_TempInvoice/CreateReportbro.cshtml",
        "provenance": "port 1:1 CreateReportbro.cshtml",
        "apiEndpoint": "/api/v1/temp-invoices/reportbro-template",
        "reactRoute": "/temp-invoices",
        "columns": [
            "Mã mẫu (TInvoiceCode)",
            "Tên mẫu",
            "Loại HĐ",
            "Mẫu số",
            "Ký hiệu",
            "Dải số từ-đến",
            "Số còn lại"
        ],
        "description": "Khởi tạo, duyệt phát hành và quản lý dải số mẫu hóa đơn điện tử."
    },
    {
        "index": 30,
        "folder": "Register",
        "title": "Register — CustomerX201VAT",
        "sourceFile": "CustomerX201VAT.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Register/CustomerX201VAT.cshtml",
        "provenance": "port 1:1 CustomerX201VAT.cshtml",
        "apiEndpoint": "/api/v1/templates/mau-khx20",
        "reactRoute": "/register-service",
        "columns": [
            "Mã đơn vị / MST",
            "Tên doanh nghiệp",
            "Mã thanh toán",
            "Gói dịch vụ",
            "Số lượng HĐ",
            "Số tiền TT",
            "Trạng thái ĐK"
        ],
        "description": "Đăng ký mở mạng lưới TVAN, kích hoạt tài khoản, gia hạn bản quyền và thanh toán VNPay."
    },
    {
        "index": 31,
        "folder": "Dashboard",
        "title": "Dashboard — DashboardLicense",
        "sourceFile": "DashboardLicense.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Dashboard/DashboardLicense.cshtml",
        "provenance": "port 1:1 DashboardLicense.cshtml",
        "apiEndpoint": "/api/v1/dashboard/license",
        "reactRoute": "/",
        "columns": [
            "MST",
            "Tổng HĐ đã cấp mã",
            "Đang truyền TCT",
            "HĐ còn lại (License)",
            "Doanh số chịu thuế"
        ],
        "description": "Thống kê điều hành phát hành hóa đơn và hạn mức sử dụng theo thời gian thực."
    },
    {
        "index": 32,
        "folder": "Dashboard",
        "title": "Dashboard — DashboardSummary",
        "sourceFile": "DashboardSummary.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Dashboard/DashboardSummary.cshtml",
        "provenance": "port 1:1 DashboardSummary.cshtml",
        "apiEndpoint": "/api/v1/dashboard/summary",
        "reactRoute": "/",
        "columns": [
            "MST",
            "Tổng HĐ đã cấp mã",
            "Đang truyền TCT",
            "HĐ còn lại (License)",
            "Doanh số chịu thuế"
        ],
        "description": "Thống kê điều hành phát hành hóa đơn và hạn mức sử dụng theo thời gian thực."
    },
    {
        "index": 33,
        "folder": "EmailTemplate",
        "title": "EmailTemplate — Email-INVOICE.DELETE",
        "sourceFile": "Email-INVOICE.DELETE.cshtml",
        "sourcePath": "2018.5.TVAN/Docs/Design/EmailTemplate/Email-INVOICE.DELETE.cshtml",
        "provenance": "port 1:1 Email-INVOICE.DELETE.cshtml",
        "apiEndpoint": "/api/v1/email-templates",
        "reactRoute": "/email-templates",
        "columns": [
            "TemplateCode",
            "Tiêu đề Email",
            "Ngôn ngữ (VI/EN)",
            "Trạng thái gửi",
            "Cập nhật cuối"
        ],
        "description": "Biên tập mẫu Email thông báo phát hành/xóa bỏ hóa đơn song ngữ và thử nghiệm gửi."
    },
    {
        "index": 34,
        "folder": "EmailTemplate",
        "title": "EmailTemplate — Email-INVOICE.DELETE(2)",
        "sourceFile": "Email-INVOICE.DELETE(2).cshtml",
        "sourcePath": "2018.5.TVAN/Docs/Design/EmailTemplate/Email-INVOICE.DELETE(2).cshtml",
        "provenance": "port 1:1 Email-INVOICE.DELETE(2).cshtml",
        "apiEndpoint": "/api/v1/email-templates",
        "reactRoute": "/email-templates",
        "columns": [
            "TemplateCode",
            "Tiêu đề Email",
            "Ngôn ngữ (VI/EN)",
            "Trạng thái gửi",
            "Cập nhật cuối"
        ],
        "description": "Biên tập mẫu Email thông báo phát hành/xóa bỏ hóa đơn song ngữ và thử nghiệm gửi."
    },
    {
        "index": 35,
        "folder": "EmailTemplate",
        "title": "EmailTemplate — Email-INVOICE.ISSUE.",
        "sourceFile": "Email-INVOICE.ISSUE..cshtml",
        "sourcePath": "2018.5.TVAN/Docs/Design/EmailTemplate/Email-INVOICE.ISSUE..cshtml",
        "provenance": "port 1:1 Email-INVOICE.ISSUE..cshtml",
        "apiEndpoint": "/api/v1/email-templates",
        "reactRoute": "/email-templates",
        "columns": [
            "TemplateCode",
            "Tiêu đề Email",
            "Ngôn ngữ (VI/EN)",
            "Trạng thái gửi",
            "Cập nhật cuối"
        ],
        "description": "Biên tập mẫu Email thông báo phát hành/xóa bỏ hóa đơn song ngữ và thử nghiệm gửi."
    },
    {
        "index": 36,
        "folder": "Account",
        "title": "Account — Forget",
        "sourceFile": "Forget.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Account/Forget.cshtml",
        "provenance": "port 1:1 Forget.cshtml",
        "apiEndpoint": "/api/v1/account/resets",
        "reactRoute": "/master-catalog/sys-user",
        "columns": [
            "UserCode",
            "MST",
            "Trạng thái đăng nhập",
            "Địa chỉ IP",
            "Thời gian"
        ],
        "description": "Xác thực phiên làm việc, quên mật khẩu và đặt lại mật khẩu an toàn."
    },
    {
        "index": 37,
        "folder": "Register",
        "title": "Register — ForgetPassword",
        "sourceFile": "ForgetPassword.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Register/ForgetPassword.cshtml",
        "provenance": "port 1:1 ForgetPassword.cshtml",
        "apiEndpoint": "/api/v1/register/reset-requests",
        "reactRoute": "/register-service",
        "columns": [
            "Mã đơn vị / MST",
            "Tên doanh nghiệp",
            "Mã thanh toán",
            "Gói dịch vụ",
            "Số lượng HĐ",
            "Số tiền TT",
            "Trạng thái ĐK"
        ],
        "description": "Đăng ký mở mạng lưới TVAN, kích hoạt tài khoản, gia hạn bản quyền và thanh toán VNPay."
    },
    {
        "index": 38,
        "folder": "Register",
        "title": "Register — FormInfoFull",
        "sourceFile": "FormInfoFull.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Register/FormInfoFull.cshtml",
        "provenance": "port 1:1 FormInfoFull.cshtml",
        "apiEndpoint": "/api/v1/register",
        "reactRoute": "/register-service",
        "columns": [
            "Mã đơn vị / MST",
            "Tên doanh nghiệp",
            "Mã thanh toán",
            "Gói dịch vụ",
            "Số lượng HĐ",
            "Số tiền TT",
            "Trạng thái ĐK"
        ],
        "description": "Đăng ký mở mạng lưới TVAN, kích hoạt tài khoản, gia hạn bản quyền và thanh toán VNPay."
    },
    {
        "index": 39,
        "folder": "Register",
        "title": "Register — FormInfoSimple",
        "sourceFile": "FormInfoSimple.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Register/FormInfoSimple.cshtml",
        "provenance": "port 1:1 FormInfoSimple.cshtml",
        "apiEndpoint": "/api/v1/register",
        "reactRoute": "/register-service",
        "columns": [
            "Mã đơn vị / MST",
            "Tên doanh nghiệp",
            "Mã thanh toán",
            "Gói dịch vụ",
            "Số lượng HĐ",
            "Số tiền TT",
            "Trạng thái ĐK"
        ],
        "description": "Đăng ký mở mạng lưới TVAN, kích hoạt tài khoản, gia hạn bản quyền và thanh toán VNPay."
    },
    {
        "index": 40,
        "folder": "Register",
        "title": "Register — GenerateQRCode",
        "sourceFile": "GenerateQRCode.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Register/GenerateQRCode.cshtml",
        "provenance": "port 1:1 GenerateQRCode.cshtml",
        "apiEndpoint": "/api/v1/register/qrcode",
        "reactRoute": "/register-service",
        "columns": [
            "Mã đơn vị / MST",
            "Tên doanh nghiệp",
            "Mã thanh toán",
            "Gói dịch vụ",
            "Số lượng HĐ",
            "Số tiền TT",
            "Trạng thái ĐK"
        ],
        "description": "Đăng ký mở mạng lưới TVAN, kích hoạt tài khoản, gia hạn bản quyền và thanh toán VNPay."
    },
    {
        "index": 41,
        "folder": "Sys_Access",
        "title": "Sys Access — GetFunction",
        "sourceFile": "GetFunction.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Sys_Access/GetFunction.cshtml",
        "provenance": "port 1:1 GetFunction.cshtml",
        "apiEndpoint": "/api/v1/master-catalog/sys-access",
        "reactRoute": "/master-catalog/sys-access",
        "columns": [
            "GroupCode",
            "ObjectCode",
            "Menu/Function",
            "LogLUBy",
            "LogLUDTimeUTC"
        ],
        "description": "Ma trận phân quyền chức năng theo nhóm người dùng."
    },
    {
        "index": 42,
        "folder": "Sys_Group",
        "title": "Sys Group — GetSysObject",
        "sourceFile": "GetSysObject.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Sys_Group/GetSysObject.cshtml",
        "provenance": "port 1:1 GetSysObject.cshtml",
        "apiEndpoint": "/api/v1/master-catalog/sys-group",
        "reactRoute": "/master-catalog/sys-group",
        "columns": [
            "GroupCode",
            "GroupName",
            "MST",
            "FlagActive"
        ],
        "description": "Quản lý nhóm quyền người dùng và phân quyền truy cập hệ thống."
    },
    {
        "index": 43,
        "folder": "Sys_Group",
        "title": "Sys Group — GetSysUser",
        "sourceFile": "GetSysUser.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Sys_Group/GetSysUser.cshtml",
        "provenance": "port 1:1 GetSysUser.cshtml",
        "apiEndpoint": "/api/v1/master-catalog/sys-group",
        "reactRoute": "/master-catalog/sys-group",
        "columns": [
            "GroupCode",
            "GroupName",
            "MST",
            "FlagActive"
        ],
        "description": "Quản lý nhóm quyền người dùng và phân quyền truy cập hệ thống."
    },
    {
        "index": 44,
        "folder": "DMS_Invoice",
        "title": "DMS Invoice — HoaDonCho",
        "sourceFile": "HoaDonCho.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/DMS_Invoice/HoaDonCho.cshtml",
        "provenance": "port 1:1 HoaDonCho.cshtml",
        "apiEndpoint": "/api/v1/dms-invoices",
        "reactRoute": "/catalog/dms-invoices",
        "columns": [
            "Mã giao dịch DMS",
            "MST bán",
            "Mẫu số / Ký hiệu",
            "Số HĐ chờ",
            "Tổng tiền",
            "Serial CKS",
            "Trạng thái ký"
        ],
        "description": "Hàng đợi hóa đơn chờ xuất & ký số đồng loạt từ hệ thống DMS/ERP."
    },
    {
        "index": 45,
        "folder": "Invoice_Invoice",
        "title": "Invoice Invoice — InvoiceOut",
        "sourceFile": "InvoiceOut.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/InvoiceOut.cshtml",
        "provenance": "port 1:1 InvoiceOut.cshtml",
        "apiEndpoint": "/api/v1/invoices/search",
        "reactRoute": "/invoices",
        "columns": [
            "Mã tra cứu (InvoiceCode)",
            "Mẫu số / Ký hiệu",
            "Số HĐ",
            "MST Người mua",
            "Tên đơn vị mua",
            "Tổng thanh toán",
            "Trạng thái CQT"
        ],
        "description": "Quản lý phát hành, ký số XAdES-BES, điều chỉnh/thay thế, in A4 và xuất XML TT78 2.1.0 cho hóa đơn điện tử."
    },
    {
        "index": 46,
        "folder": "Invoice_TempInvoice",
        "title": "Invoice TempInvoice — InvoiceTemGroup_Selected",
        "sourceFile": "InvoiceTemGroup_Selected.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_TempInvoice/InvoiceTemGroup_Selected.cshtml",
        "provenance": "port 1:1 InvoiceTemGroup_Selected.cshtml",
        "apiEndpoint": "/api/v1/master-catalog/invoice-temp-group",
        "reactRoute": "/temp-invoices",
        "columns": [
            "Mã mẫu (TInvoiceCode)",
            "Tên mẫu",
            "Loại HĐ",
            "Mẫu số",
            "Ký hiệu",
            "Dải số từ-đến",
            "Số còn lại"
        ],
        "description": "Khởi tạo, duyệt phát hành và quản lý dải số mẫu hóa đơn điện tử."
    },
    {
        "index": 47,
        "folder": "Home",
        "title": "Home — License",
        "sourceFile": "License.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Home/License.cshtml",
        "provenance": "port 1:1 License.cshtml",
        "apiEndpoint": "/api/v1/home/license",
        "reactRoute": "/",
        "columns": [
            "Phiên bản VinaTVAN",
            "Đơn vị sử dụng",
            "MST",
            "Hạn mức còn lại",
            "Kênh hỗ trợ"
        ],
        "description": "Thông tin hệ thống, bản quyền sử dụng và tiếp nhận yêu cầu hỗ trợ kỹ thuật."
    },
    {
        "index": 48,
        "folder": "Mst_NNT",
        "title": "Mst NNT — ListNNT",
        "sourceFile": "ListNNT.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Mst_NNT/ListNNT.cshtml",
        "provenance": "port 1:1 ListNNT.cshtml",
        "apiEndpoint": "/api/v1/master-catalog/nnt-list",
        "reactRoute": "/nnts",
        "columns": [
            "MST",
            "Tên đơn vị (NNTFullName)",
            "Địa chỉ",
            "Cơ quan thuế",
            "Chữ ký số (CA)",
            "Gói dịch vụ",
            "Trạng thái TCT"
        ],
        "description": "Hồ sơ Người nộp thuế, quản lý Chứng thư số (Mst_OrgCKS) và tờ khai ngừng dịch vụ."
    },
    {
        "index": 49,
        "folder": "Notify_Notify",
        "title": "Notify Notify — LoadData_NotifyDtl",
        "sourceFile": "LoadData_NotifyDtl.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Notify_Notify/LoadData_NotifyDtl.cshtml",
        "provenance": "port 1:1 LoadData_NotifyDtl.cshtml",
        "apiEndpoint": "/api/v1/notify-dtls",
        "reactRoute": "/catalog/notify-dtls",
        "columns": [
            "NotifyNo",
            "Loại thông báo",
            "Tiêu đề",
            "Thời điểm tạo",
            "Trạng thái đọc"
        ],
        "description": "Trung tâm tiếp nhận thông báo từ hệ thống TVAN và Cơ quan thuế."
    },
    {
        "index": 50,
        "folder": "Invoice_Invoice",
        "title": "Invoice Invoice — LoadDistrict",
        "sourceFile": "LoadDistrict.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/LoadDistrict.cshtml",
        "provenance": "port 1:1 LoadDistrict.cshtml",
        "apiEndpoint": "/api/v1/master-catalog/mst-district",
        "reactRoute": "/master-catalog/mst-district",
        "columns": [
            "Mã tra cứu (InvoiceCode)",
            "Mẫu số / Ký hiệu",
            "Số HĐ",
            "MST Người mua",
            "Tên đơn vị mua",
            "Tổng thanh toán",
            "Trạng thái CQT"
        ],
        "description": "Quản lý phát hành, ký số XAdES-BES, điều chỉnh/thay thế, in A4 và xuất XML TT78 2.1.0 cho hóa đơn điện tử."
    },
    {
        "index": 51,
        "folder": "WebAdmin_Invoice_TempInvoice",
        "title": "WebAdmin Invoice TempInvoice — LoadInvoice",
        "sourceFile": "LoadInvoice.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.WebAdmin/Views/Invoice_TempInvoice/LoadInvoice.cshtml",
        "provenance": "port 1:1 LoadInvoice.cshtml",
        "apiEndpoint": "/api/v1/master-catalog/temp-invoice",
        "reactRoute": "/master-catalog/temp-invoice",
        "columns": [
            "Mã mẫu",
            "MST đơn vị",
            "Mẫu số",
            "Ký hiệu",
            "Từ số",
            "Đến số",
            "Trạng thái"
        ],
        "description": "Quản trị danh sách mẫu hóa đơn toàn hệ thống TVAN."
    },
    {
        "index": 52,
        "folder": "Invoice_Invoice",
        "title": "Invoice Invoice — LoadInvoice_TempInvoice",
        "sourceFile": "LoadInvoice_TempInvoice.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/LoadInvoice_TempInvoice.cshtml",
        "provenance": "port 1:1 LoadInvoice_TempInvoice.cshtml",
        "apiEndpoint": "/api/v1/temp-invoices/load-invoices",
        "reactRoute": "/temp-invoices",
        "columns": [
            "Mã tra cứu (InvoiceCode)",
            "Mẫu số / Ký hiệu",
            "Số HĐ",
            "MST Người mua",
            "Tên đơn vị mua",
            "Tổng thanh toán",
            "Trạng thái CQT"
        ],
        "description": "Quản lý phát hành, ký số XAdES-BES, điều chỉnh/thay thế, in A4 và xuất XML TT78 2.1.0 cho hóa đơn điện tử."
    },
    {
        "index": 53,
        "folder": "Invoice_TempInvoice",
        "title": "Invoice TempInvoice — LoadInvoiceType",
        "sourceFile": "LoadInvoiceType.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_TempInvoice/LoadInvoiceType.cshtml",
        "provenance": "port 1:1 LoadInvoiceType.cshtml",
        "apiEndpoint": "/api/v1/master-catalog/invoice-type",
        "reactRoute": "/master-catalog/invoice-type",
        "columns": [
            "Mã mẫu (TInvoiceCode)",
            "Tên mẫu",
            "Loại HĐ",
            "Mẫu số",
            "Ký hiệu",
            "Dải số từ-đến",
            "Số còn lại"
        ],
        "description": "Khởi tạo, duyệt phát hành và quản lý dải số mẫu hóa đơn điện tử."
    },
    {
        "index": 54,
        "folder": "Invoice_TempInvoice",
        "title": "Invoice TempInvoice — LoadInvoiceTypeByTTType",
        "sourceFile": "LoadInvoiceTypeByTTType.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_TempInvoice/LoadInvoiceTypeByTTType.cshtml",
        "provenance": "port 1:1 LoadInvoiceTypeByTTType.cshtml",
        "apiEndpoint": "/api/v1/master-catalog/invoice-type",
        "reactRoute": "/master-catalog/invoice-type",
        "columns": [
            "Mã mẫu (TInvoiceCode)",
            "Tên mẫu",
            "Loại HĐ",
            "Mẫu số",
            "Ký hiệu",
            "Dải số từ-đến",
            "Số còn lại"
        ],
        "description": "Khởi tạo, duyệt phát hành và quản lý dải số mẫu hóa đơn điện tử."
    },
    {
        "index": 55,
        "folder": "Invoice_Invoice",
        "title": "Invoice Invoice — LoadMauHD",
        "sourceFile": "LoadMauHD.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/LoadMauHD.cshtml",
        "provenance": "port 1:1 LoadMauHD.cshtml",
        "apiEndpoint": "/api/v1/invoices/load-mau-hd",
        "reactRoute": "/invoices",
        "columns": [
            "Mã tra cứu (InvoiceCode)",
            "Mẫu số / Ký hiệu",
            "Số HĐ",
            "MST Người mua",
            "Tên đơn vị mua",
            "Tổng thanh toán",
            "Trạng thái CQT"
        ],
        "description": "Quản lý phát hành, ký số XAdES-BES, điều chỉnh/thay thế, in A4 và xuất XML TT78 2.1.0 cho hóa đơn điện tử."
    },
    {
        "index": 56,
        "folder": "LoadData",
        "title": "LoadData — LoadMst_District",
        "sourceFile": "LoadMst_District.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/LoadData/LoadMst_District.cshtml",
        "provenance": "port 1:1 LoadMst_District.cshtml",
        "apiEndpoint": "/api/v1/master-catalog/mst-district",
        "reactRoute": "/master-catalog/mst-district",
        "columns": [
            "Mã danh mục",
            "Tên danh mục",
            "Mã tỉnh / CQT",
            "Phạm vi",
            "FlagActive"
        ],
        "description": "Nạp dữ liệu danh mục chuẩn hành chính và cơ quan thuế cho biểu mẫu."
    },
    {
        "index": 57,
        "folder": "AdminBase",
        "title": "AdminBase — LoadMst_DistrictInSolution",
        "sourceFile": "LoadMst_DistrictInSolution.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/AdminBase/LoadMst_DistrictInSolution.cshtml",
        "provenance": "port 1:1 LoadMst_DistrictInSolution.cshtml",
        "apiEndpoint": "/api/v1/master-catalog/mst-district",
        "reactRoute": "/master-catalog/mst-district",
        "columns": [
            "Mã danh mục",
            "Tên hiển thị",
            "Giải pháp (HDDT/TVAN)",
            "FlagActive"
        ],
        "description": "Danh mục nền dùng chung theo từng phân hệ giải pháp."
    },
    {
        "index": 58,
        "folder": "LoadData",
        "title": "LoadData — LoadMst_GovTaxID",
        "sourceFile": "LoadMst_GovTaxID.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/LoadData/LoadMst_GovTaxID.cshtml",
        "provenance": "port 1:1 LoadMst_GovTaxID.cshtml",
        "apiEndpoint": "/api/v1/master-catalog/mst-govtaxid",
        "reactRoute": "/master-catalog/mst-govtaxid",
        "columns": [
            "Mã danh mục",
            "Tên danh mục",
            "Mã tỉnh / CQT",
            "Phạm vi",
            "FlagActive"
        ],
        "description": "Nạp dữ liệu danh mục chuẩn hành chính và cơ quan thuế cho biểu mẫu."
    },
    {
        "index": 59,
        "folder": "AdminBase",
        "title": "AdminBase — LoadMst_GovTaxIDInSolution",
        "sourceFile": "LoadMst_GovTaxIDInSolution.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/AdminBase/LoadMst_GovTaxIDInSolution.cshtml",
        "provenance": "port 1:1 LoadMst_GovTaxIDInSolution.cshtml",
        "apiEndpoint": "/api/v1/master-catalog/mst-govtaxid",
        "reactRoute": "/master-catalog/mst-govtaxid",
        "columns": [
            "Mã danh mục",
            "Tên hiển thị",
            "Giải pháp (HDDT/TVAN)",
            "FlagActive"
        ],
        "description": "Danh mục nền dùng chung theo từng phân hệ giải pháp."
    },
    {
        "index": 60,
        "folder": "WebAdmin_LoadData",
        "title": "WebAdmin LoadData — LoadMst_NNT",
        "sourceFile": "LoadMst_NNT.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.WebAdmin/Views/LoadData/LoadMst_NNT.cshtml",
        "provenance": "port 1:1 LoadMst_NNT.cshtml",
        "apiEndpoint": "/api/v1/master-catalog/nnt-list",
        "reactRoute": "/master-catalog/nnt-list",
        "columns": [
            "MST",
            "NNTFullName",
            "GovTaxID",
            "ProvinceCode",
            "RegisterStatus",
            "FlagActive"
        ],
        "description": "Danh sách Người nộp thuế nạp nhanh cho khối quản trị TVAN."
    },
    {
        "index": 61,
        "folder": "Invoice_Invoice",
        "title": "Invoice Invoice — LoadProductID",
        "sourceFile": "LoadProductID.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/LoadProductID.cshtml",
        "provenance": "port 1:1 LoadProductID.cshtml",
        "apiEndpoint": "/api/v1/product-ids",
        "reactRoute": "/catalog/product-ids",
        "columns": [
            "Mã tra cứu (InvoiceCode)",
            "Mẫu số / Ký hiệu",
            "Số HĐ",
            "MST Người mua",
            "Tên đơn vị mua",
            "Tổng thanh toán",
            "Trạng thái CQT"
        ],
        "description": "Quản lý phát hành, ký số XAdES-BES, điều chỉnh/thay thế, in A4 và xuất XML TT78 2.1.0 cho hóa đơn điện tử."
    },
    {
        "index": 62,
        "folder": "License",
        "title": "License — LoadProductOfPromotion",
        "sourceFile": "LoadProductOfPromotion.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/License/LoadProductOfPromotion.cshtml",
        "provenance": "port 1:1 LoadProductOfPromotion.cshtml",
        "apiEndpoint": "/api/v1/license/promotion-products",
        "reactRoute": "/catalog/promotions",
        "columns": [
            "Mã gói / KM",
            "MST đơn vị",
            "Tổng HĐ cấp phát",
            "Số lượng còn lại",
            "Mã giao dịch VNPay",
            "Trạng thái"
        ],
        "description": "Quản lý gói bản quyền, áp dụng khuyến mãi và đối soát thanh toán VNPay."
    },
    {
        "index": 63,
        "folder": "License",
        "title": "License — LoadPromotion",
        "sourceFile": "LoadPromotion.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/License/LoadPromotion.cshtml",
        "provenance": "port 1:1 LoadPromotion.cshtml",
        "apiEndpoint": "/api/v1/promotions",
        "reactRoute": "/catalog/promotions",
        "columns": [
            "Mã gói / KM",
            "MST đơn vị",
            "Tổng HĐ cấp phát",
            "Số lượng còn lại",
            "Mã giao dịch VNPay",
            "Trạng thái"
        ],
        "description": "Quản lý gói bản quyền, áp dụng khuyến mãi và đối soát thanh toán VNPay."
    },
    {
        "index": 64,
        "folder": "Invoice_Invoice",
        "title": "Invoice Invoice — LoadProvince",
        "sourceFile": "LoadProvince.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/LoadProvince.cshtml",
        "provenance": "port 1:1 LoadProvince.cshtml",
        "apiEndpoint": "/api/v1/master-catalog/mst-province",
        "reactRoute": "/master-catalog/mst-province",
        "columns": [
            "Mã tra cứu (InvoiceCode)",
            "Mẫu số / Ký hiệu",
            "Số HĐ",
            "MST Người mua",
            "Tên đơn vị mua",
            "Tổng thanh toán",
            "Trạng thái CQT"
        ],
        "description": "Quản lý phát hành, ký số XAdES-BES, điều chỉnh/thay thế, in A4 và xuất XML TT78 2.1.0 cho hóa đơn điện tử."
    },
    {
        "index": 65,
        "folder": "Invoice_Invoice",
        "title": "Invoice Invoice — LoadTableHangHoa",
        "sourceFile": "LoadTableHangHoa.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/LoadTableHangHoa.cshtml",
        "provenance": "port 1:1 LoadTableHangHoa.cshtml",
        "apiEndpoint": "/api/v1/invoices/tbody-template/NVAT",
        "reactRoute": "/invoice-cell-templates",
        "columns": [
            "Mã tra cứu (InvoiceCode)",
            "Mẫu số / Ký hiệu",
            "Số HĐ",
            "MST Người mua",
            "Tên đơn vị mua",
            "Tổng thanh toán",
            "Trạng thái CQT"
        ],
        "description": "Quản lý phát hành, ký số XAdES-BES, điều chỉnh/thay thế, in A4 và xuất XML TT78 2.1.0 cho hóa đơn điện tử."
    },
    {
        "index": 66,
        "folder": "Invoice_Invoice",
        "title": "Invoice Invoice — LoadTableHangHoa_Backup20210408",
        "sourceFile": "LoadTableHangHoa_Backup20210408.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/LoadTableHangHoa_Backup20210408.cshtml",
        "provenance": "port 1:1 LoadTableHangHoa_Backup20210408.cshtml",
        "apiEndpoint": "/api/v1/invoices/tbody-template/NVAT",
        "reactRoute": "/invoice-cell-templates",
        "columns": [
            "Mã tra cứu (InvoiceCode)",
            "Mẫu số / Ký hiệu",
            "Số HĐ",
            "MST Người mua",
            "Tên đơn vị mua",
            "Tổng thanh toán",
            "Trạng thái CQT"
        ],
        "description": "Quản lý phát hành, ký số XAdES-BES, điều chỉnh/thay thế, in A4 và xuất XML TT78 2.1.0 cho hóa đơn điện tử."
    },
    {
        "index": 67,
        "folder": "Invoice_Invoice",
        "title": "Invoice Invoice — LoadTableHangHoa_CKTM",
        "sourceFile": "LoadTableHangHoa_CKTM.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/LoadTableHangHoa_CKTM.cshtml",
        "provenance": "port 1:1 LoadTableHangHoa_CKTM.cshtml",
        "apiEndpoint": "/api/v1/invoices/tbody-template/NVAT",
        "reactRoute": "/invoice-cell-templates",
        "columns": [
            "Mã tra cứu (InvoiceCode)",
            "Mẫu số / Ký hiệu",
            "Số HĐ",
            "MST Người mua",
            "Tên đơn vị mua",
            "Tổng thanh toán",
            "Trạng thái CQT"
        ],
        "description": "Quản lý phát hành, ký số XAdES-BES, điều chỉnh/thay thế, in A4 và xuất XML TT78 2.1.0 cho hóa đơn điện tử."
    },
    {
        "index": 68,
        "folder": "Invoice_Invoice",
        "title": "Invoice Invoice — LoadTableHangHoaOLD",
        "sourceFile": "LoadTableHangHoaOLD.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/LoadTableHangHoaOLD.cshtml",
        "provenance": "port 1:1 LoadTableHangHoaOLD.cshtml",
        "apiEndpoint": "/api/v1/invoices/tbody-template/NVAT",
        "reactRoute": "/invoice-cell-templates",
        "columns": [
            "Mã tra cứu (InvoiceCode)",
            "Mẫu số / Ký hiệu",
            "Số HĐ",
            "MST Người mua",
            "Tên đơn vị mua",
            "Tổng thanh toán",
            "Trạng thái CQT"
        ],
        "description": "Quản lý phát hành, ký số XAdES-BES, điều chỉnh/thay thế, in A4 và xuất XML TT78 2.1.0 cho hóa đơn điện tử."
    },
    {
        "index": 69,
        "folder": "Invoice_ImportExcel",
        "title": "Invoice ImportExcel — LoadTableInvoice_ImportExcel",
        "sourceFile": "LoadTableInvoice_ImportExcel.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_ImportExcel/LoadTableInvoice_ImportExcel.cshtml",
        "provenance": "port 1:1 LoadTableInvoice_ImportExcel.cshtml",
        "apiEndpoint": "/api/v1/import-excel",
        "reactRoute": "/invoices",
        "columns": [
            "BatchCode",
            "MST",
            "Số dòng hợp lệ",
            "Số dòng lỗi",
            "Tổng tiền lô",
            "Trạng thái Import"
        ],
        "description": "Nhập khẩu dữ liệu hóa đơn hàng loạt từ tệp Excel và kiểm tra hợp lệ."
    },
    {
        "index": 70,
        "folder": "Account",
        "title": "Account — Login",
        "sourceFile": "Login.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Account/Login.cshtml",
        "provenance": "port 1:1 Login.cshtml",
        "apiEndpoint": "/api/v1/account/login-logs",
        "reactRoute": "/master-catalog/sys-user",
        "columns": [
            "UserCode",
            "MST",
            "Trạng thái đăng nhập",
            "Địa chỉ IP",
            "Thời gian"
        ],
        "description": "Xác thực phiên làm việc, quên mật khẩu và đặt lại mật khẩu an toàn."
    },
    {
        "index": 71,
        "folder": "Register",
        "title": "Register — Mau1VAT",
        "sourceFile": "Mau1VAT.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Register/Mau1VAT.cshtml",
        "provenance": "port 1:1 Mau1VAT.cshtml",
        "apiEndpoint": "/api/v1/templates/mau-1vat",
        "reactRoute": "/catalog/templates-mau-nvat",
        "columns": [
            "Mã đơn vị / MST",
            "Tên doanh nghiệp",
            "Mã thanh toán",
            "Gói dịch vụ",
            "Số lượng HĐ",
            "Số tiền TT",
            "Trạng thái ĐK"
        ],
        "description": "Đăng ký mở mạng lưới TVAN, kích hoạt tài khoản, gia hạn bản quyền và thanh toán VNPay."
    },
    {
        "index": 72,
        "folder": "Register",
        "title": "Register — MauBasic",
        "sourceFile": "MauBasic.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Register/MauBasic.cshtml",
        "provenance": "port 1:1 MauBasic.cshtml",
        "apiEndpoint": "/api/v1/templates/mau-basic",
        "reactRoute": "/catalog/templates-mau-nvat",
        "columns": [
            "Mã đơn vị / MST",
            "Tên doanh nghiệp",
            "Mã thanh toán",
            "Gói dịch vụ",
            "Số lượng HĐ",
            "Số tiền TT",
            "Trạng thái ĐK"
        ],
        "description": "Đăng ký mở mạng lưới TVAN, kích hoạt tài khoản, gia hạn bản quyền và thanh toán VNPay."
    },
    {
        "index": 73,
        "folder": "Invoice_Invoice",
        "title": "Invoice Invoice — MauDong_1VAT_Tbody",
        "sourceFile": "MauDong_1VAT_Tbody.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/MauDong_1VAT_Tbody.cshtml",
        "provenance": "port 1:1 MauDong_1VAT_Tbody.cshtml",
        "apiEndpoint": "/api/v1/invoices/tbody-template/1VAT",
        "reactRoute": "/invoice-cell-templates",
        "columns": [
            "Mã tra cứu (InvoiceCode)",
            "Mẫu số / Ký hiệu",
            "Số HĐ",
            "MST Người mua",
            "Tên đơn vị mua",
            "Tổng thanh toán",
            "Trạng thái CQT"
        ],
        "description": "Quản lý phát hành, ký số XAdES-BES, điều chỉnh/thay thế, in A4 và xuất XML TT78 2.1.0 cho hóa đơn điện tử."
    },
    {
        "index": 74,
        "folder": "Invoice_Invoice",
        "title": "Invoice Invoice — MauDong_1VAT_Tbody_Template",
        "sourceFile": "MauDong_1VAT_Tbody_Template.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/MauDong_1VAT_Tbody_Template.cshtml",
        "provenance": "port 1:1 MauDong_1VAT_Tbody_Template.cshtml",
        "apiEndpoint": "/api/v1/invoices/tbody-template/1VAT",
        "reactRoute": "/invoice-cell-templates",
        "columns": [
            "Mã tra cứu (InvoiceCode)",
            "Mẫu số / Ký hiệu",
            "Số HĐ",
            "MST Người mua",
            "Tên đơn vị mua",
            "Tổng thanh toán",
            "Trạng thái CQT"
        ],
        "description": "Quản lý phát hành, ký số XAdES-BES, điều chỉnh/thay thế, in A4 và xuất XML TT78 2.1.0 cho hóa đơn điện tử."
    },
    {
        "index": 75,
        "folder": "Invoice_Invoice",
        "title": "Invoice Invoice — MauDong_1VAT_Thead",
        "sourceFile": "MauDong_1VAT_Thead.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/MauDong_1VAT_Thead.cshtml",
        "provenance": "port 1:1 MauDong_1VAT_Thead.cshtml",
        "apiEndpoint": "/api/v1/invoices/tbody-template/1VAT",
        "reactRoute": "/invoice-cell-templates",
        "columns": [
            "Mã tra cứu (InvoiceCode)",
            "Mẫu số / Ký hiệu",
            "Số HĐ",
            "MST Người mua",
            "Tên đơn vị mua",
            "Tổng thanh toán",
            "Trạng thái CQT"
        ],
        "description": "Quản lý phát hành, ký số XAdES-BES, điều chỉnh/thay thế, in A4 và xuất XML TT78 2.1.0 cho hóa đơn điện tử."
    },
    {
        "index": 76,
        "folder": "Invoice_Invoice",
        "title": "Invoice Invoice — MauDong_NVAT_Tbody_Template",
        "sourceFile": "MauDong_NVAT_Tbody_Template.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/MauDong_NVAT_Tbody_Template.cshtml",
        "provenance": "port 1:1 MauDong_NVAT_Tbody_Template.cshtml",
        "apiEndpoint": "/api/v1/invoices/tbody-template/NVAT",
        "reactRoute": "/invoice-cell-templates",
        "columns": [
            "Mã tra cứu (InvoiceCode)",
            "Mẫu số / Ký hiệu",
            "Số HĐ",
            "MST Người mua",
            "Tên đơn vị mua",
            "Tổng thanh toán",
            "Trạng thái CQT"
        ],
        "description": "Quản lý phát hành, ký số XAdES-BES, điều chỉnh/thay thế, in A4 và xuất XML TT78 2.1.0 cho hóa đơn điện tử."
    },
    {
        "index": 77,
        "folder": "Invoice_Invoice",
        "title": "Invoice Invoice — MauDong_NVAT_Thead",
        "sourceFile": "MauDong_NVAT_Thead.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/MauDong_NVAT_Thead.cshtml",
        "provenance": "port 1:1 MauDong_NVAT_Thead.cshtml",
        "apiEndpoint": "/api/v1/invoices/tbody-template/NVAT",
        "reactRoute": "/invoice-cell-templates",
        "columns": [
            "Mã tra cứu (InvoiceCode)",
            "Mẫu số / Ký hiệu",
            "Số HĐ",
            "MST Người mua",
            "Tên đơn vị mua",
            "Tổng thanh toán",
            "Trạng thái CQT"
        ],
        "description": "Quản lý phát hành, ký số XAdES-BES, điều chỉnh/thay thế, in A4 và xuất XML TT78 2.1.0 cho hóa đơn điện tử."
    },
    {
        "index": 78,
        "folder": "Register",
        "title": "Register — MauKHX20",
        "sourceFile": "MauKHX20.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Register/MauKHX20.cshtml",
        "provenance": "port 1:1 MauKHX20.cshtml",
        "apiEndpoint": "/api/v1/templates/mau-khx20",
        "reactRoute": "/catalog/templates-mau-nvat",
        "columns": [
            "Mã đơn vị / MST",
            "Tên doanh nghiệp",
            "Mã thanh toán",
            "Gói dịch vụ",
            "Số lượng HĐ",
            "Số tiền TT",
            "Trạng thái ĐK"
        ],
        "description": "Đăng ký mở mạng lưới TVAN, kích hoạt tài khoản, gia hạn bản quyền và thanh toán VNPay."
    },
    {
        "index": 79,
        "folder": "Register",
        "title": "Register — MauNVAT",
        "sourceFile": "MauNVAT.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Register/MauNVAT.cshtml",
        "provenance": "port 1:1 MauNVAT.cshtml",
        "apiEndpoint": "/api/v1/templates/mau-nvat",
        "reactRoute": "/catalog/templates-mau-nvat",
        "columns": [
            "Mã đơn vị / MST",
            "Tên doanh nghiệp",
            "Mã thanh toán",
            "Gói dịch vụ",
            "Số lượng HĐ",
            "Số tiền TT",
            "Trạng thái ĐK"
        ],
        "description": "Đăng ký mở mạng lưới TVAN, kích hoạt tài khoản, gia hạn bản quyền và thanh toán VNPay."
    },
    {
        "index": 80,
        "folder": "Invoice_Invoice",
        "title": "Invoice Invoice — NVAT",
        "sourceFile": "NVAT.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/NVAT.cshtml",
        "provenance": "port 1:1 NVAT.cshtml",
        "apiEndpoint": "/api/v1/invoices/nvat",
        "reactRoute": "/invoices",
        "columns": [
            "Mã tra cứu (InvoiceCode)",
            "Mẫu số / Ký hiệu",
            "Số HĐ",
            "MST Người mua",
            "Tên đơn vị mua",
            "Tổng thanh toán",
            "Trạng thái CQT"
        ],
        "description": "Quản lý phát hành, ký số XAdES-BES, điều chỉnh/thay thế, in A4 và xuất XML TT78 2.1.0 cho hóa đơn điện tử."
    },
    {
        "index": 81,
        "folder": "Account",
        "title": "Account — Reset",
        "sourceFile": "Reset.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Account/Reset.cshtml",
        "provenance": "port 1:1 Reset.cshtml",
        "apiEndpoint": "/api/v1/account/resets",
        "reactRoute": "/master-catalog/sys-user",
        "columns": [
            "UserCode",
            "MST",
            "Trạng thái đăng nhập",
            "Địa chỉ IP",
            "Thời gian"
        ],
        "description": "Xác thực phiên làm việc, quên mật khẩu và đặt lại mật khẩu an toàn."
    },
    {
        "index": 82,
        "folder": "Register",
        "title": "Register — ResetPassword",
        "sourceFile": "ResetPassword.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Register/ResetPassword.cshtml",
        "provenance": "port 1:1 ResetPassword.cshtml",
        "apiEndpoint": "/api/v1/register/reset-requests",
        "reactRoute": "/register-service",
        "columns": [
            "Mã đơn vị / MST",
            "Tên doanh nghiệp",
            "Mã thanh toán",
            "Gói dịch vụ",
            "Số lượng HĐ",
            "Số tiền TT",
            "Trạng thái ĐK"
        ],
        "description": "Đăng ký mở mạng lưới TVAN, kích hoạt tài khoản, gia hạn bản quyền và thanh toán VNPay."
    },
    {
        "index": 83,
        "folder": "Report",
        "title": "Report — Rpt_InvoiceInvoice_ResultUsed",
        "sourceFile": "Rpt_InvoiceInvoice_ResultUsed.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Report/Rpt_InvoiceInvoice_ResultUsed.cshtml",
        "provenance": "port 1:1 Rpt_InvoiceInvoice_ResultUsed.cshtml",
        "apiEndpoint": "/api/v1/reports/invoice-usage",
        "reactRoute": "/reports",
        "columns": [
            "Kỳ báo cáo",
            "MST",
            "Mẫu số / Ký hiệu",
            "Số lượng sử dụng",
            "Từ số - Đến số",
            "Tình trạng TCT"
        ],
        "description": "Báo cáo tình hình sử dụng hóa đơn và kết xuất bảng kê Excel / PDF chuẩn."
    },
    {
        "index": 84,
        "folder": "WebAdmin_Report",
        "title": "WebAdmin Report — RptSv_Rpt_InvoiceSummary_01",
        "sourceFile": "RptSv_Rpt_InvoiceSummary_01.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.WebAdmin/Views/Report/RptSv_Rpt_InvoiceSummary_01.cshtml",
        "provenance": "port 1:1 RptSv_Rpt_InvoiceSummary_01.cshtml",
        "apiEndpoint": "/api/v1/report/invoice-summary-01",
        "reactRoute": "/reports",
        "columns": [
            "Tháng",
            "MST",
            "Mẫu số",
            "Ký hiệu",
            "Từ số",
            "Đến số",
            "Tổng số phát hành"
        ],
        "description": "Báo cáo tổng hợp tình hình phát hành hóa đơn WebAdmin mẫu BC01."
    },
    {
        "index": 85,
        "folder": "DMS_Invoice",
        "title": "DMS Invoice — Scripts",
        "sourceFile": "Scripts.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/DMS_Invoice/Scripts.cshtml",
        "provenance": "port 1:1 Scripts.cshtml",
        "apiEndpoint": "/api/v1/dms-invoices/sign-logs",
        "reactRoute": "/catalog/dms-invoices",
        "columns": [
            "Mã giao dịch DMS",
            "MST bán",
            "Mẫu số / Ký hiệu",
            "Số HĐ chờ",
            "Tổng tiền",
            "Serial CKS",
            "Trạng thái ký"
        ],
        "description": "Hàng đợi hóa đơn chờ xuất & ký số đồng loạt từ hệ thống DMS/ERP."
    },
    {
        "index": 86,
        "folder": "Hist_RegisterServices",
        "title": "Hist RegisterServices — Scripts_ESign",
        "sourceFile": "Scripts_ESign.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Hist_RegisterServices/Scripts_ESign.cshtml",
        "provenance": "port 1:1 Scripts_ESign.cshtml",
        "apiEndpoint": "/api/v1/hist-register-services",
        "reactRoute": "/temp-invoices",
        "columns": [
            "Mã tờ khai",
            "MST",
            "Hình thức ĐK (01/ĐKTĐ)",
            "Serial CKS",
            "Mã thông điệp 100/103",
            "Trạng thái"
        ],
        "description": "Lịch sử lập, ký số tờ khai 01/ĐKTĐ-HĐĐT gửi Tổng cục Thuế."
    },
    {
        "index": 87,
        "folder": "Hist_RegisterServices",
        "title": "Hist RegisterServices — Scripts_ESign_Server",
        "sourceFile": "Scripts_ESign_Server.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Hist_RegisterServices/Scripts_ESign_Server.cshtml",
        "provenance": "port 1:1 Scripts_ESign_Server.cshtml",
        "apiEndpoint": "/api/v1/hist-register-services",
        "reactRoute": "/temp-invoices",
        "columns": [
            "Mã tờ khai",
            "MST",
            "Hình thức ĐK (01/ĐKTĐ)",
            "Serial CKS",
            "Mã thông điệp 100/103",
            "Trạng thái"
        ],
        "description": "Lịch sử lập, ký số tờ khai 01/ĐKTĐ-HĐĐT gửi Tổng cục Thuế."
    },
    {
        "index": 88,
        "folder": "Invoice_Invoice",
        "title": "Invoice Invoice — Scripts_Invoice_ESign",
        "sourceFile": "Scripts_Invoice_ESign.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/Scripts_Invoice_ESign.cshtml",
        "provenance": "port 1:1 Scripts_Invoice_ESign.cshtml",
        "apiEndpoint": "/api/v1/invoices/esign/list",
        "reactRoute": "/invoices",
        "columns": [
            "Mã tra cứu (InvoiceCode)",
            "Mẫu số / Ký hiệu",
            "Số HĐ",
            "MST Người mua",
            "Tên đơn vị mua",
            "Tổng thanh toán",
            "Trạng thái CQT"
        ],
        "description": "Quản lý phát hành, ký số XAdES-BES, điều chỉnh/thay thế, in A4 và xuất XML TT78 2.1.0 cho hóa đơn điện tử."
    },
    {
        "index": 89,
        "folder": "Mst_GuiTongHop",
        "title": "Mst GuiTongHop — Scripts_TD400_ESign",
        "sourceFile": "Scripts_TD400_ESign.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Mst_GuiTongHop/Scripts_TD400_ESign.cshtml",
        "provenance": "port 1:1 Scripts_TD400_ESign.cshtml",
        "apiEndpoint": "/api/v1/master-catalog/td400-esign",
        "reactRoute": "/master-catalog/td400-esign",
        "columns": [
            "Số BTH (SBTHDLieu)",
            "MST",
            "Loại kỳ",
            "Kỳ dữ liệu",
            "Chế độ ký",
            "Mã thông điệp gửi",
            "Mã CQT phản hồi"
        ],
        "description": "Lập, ký số và truyền nhận Bảng tổng hợp dữ liệu hóa đơn điện tử TD400 tới CQT."
    },
    {
        "index": 90,
        "folder": "Invoice_TempInvoice",
        "title": "Invoice TempInvoice — Scripts_TemInvoice_ESign",
        "sourceFile": "Scripts_TemInvoice_ESign.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_TempInvoice/Scripts_TemInvoice_ESign.cshtml",
        "provenance": "port 1:1 Scripts_TemInvoice_ESign.cshtml",
        "apiEndpoint": "/api/v1/temp-invoices/esign/list",
        "reactRoute": "/temp-invoices",
        "columns": [
            "Mã mẫu (TInvoiceCode)",
            "Tên mẫu",
            "Loại HĐ",
            "Mẫu số",
            "Ký hiệu",
            "Dải số từ-đến",
            "Số còn lại"
        ],
        "description": "Khởi tạo, duyệt phát hành và quản lý dải số mẫu hóa đơn điện tử."
    },
    {
        "index": 91,
        "folder": "Invoice_Invoice",
        "title": "Invoice Invoice — SearchCustomer",
        "sourceFile": "SearchCustomer.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/SearchCustomer.cshtml",
        "provenance": "port 1:1 SearchCustomer.cshtml",
        "apiEndpoint": "/api/v1/invoice/search-customers",
        "reactRoute": "/catalog/customers",
        "columns": [
            "Mã tra cứu (InvoiceCode)",
            "Mẫu số / Ký hiệu",
            "Số HĐ",
            "MST Người mua",
            "Tên đơn vị mua",
            "Tổng thanh toán",
            "Trạng thái CQT"
        ],
        "description": "Quản lý phát hành, ký số XAdES-BES, điều chỉnh/thay thế, in A4 và xuất XML TT78 2.1.0 cho hóa đơn điện tử."
    },
    {
        "index": 92,
        "folder": "Register",
        "title": "Register — SendMail",
        "sourceFile": "SendMail.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Register/SendMail.cshtml",
        "provenance": "port 1:1 SendMail.cshtml",
        "apiEndpoint": "/api/v1/register/sendmail",
        "reactRoute": "/email-templates",
        "columns": [
            "Mã đơn vị / MST",
            "Tên doanh nghiệp",
            "Mã thanh toán",
            "Gói dịch vụ",
            "Số lượng HĐ",
            "Số tiền TT",
            "Trạng thái ĐK"
        ],
        "description": "Đăng ký mở mạng lưới TVAN, kích hoạt tài khoản, gia hạn bản quyền và thanh toán VNPay."
    },
    {
        "index": 93,
        "folder": "Register",
        "title": "Register — SendMailActive",
        "sourceFile": "SendMailActive.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Register/SendMailActive.cshtml",
        "provenance": "port 1:1 SendMailActive.cshtml",
        "apiEndpoint": "/api/v1/register/sendmail",
        "reactRoute": "/email-templates",
        "columns": [
            "Mã đơn vị / MST",
            "Tên doanh nghiệp",
            "Mã thanh toán",
            "Gói dịch vụ",
            "Số lượng HĐ",
            "Số tiền TT",
            "Trạng thái ĐK"
        ],
        "description": "Đăng ký mở mạng lưới TVAN, kích hoạt tài khoản, gia hạn bản quyền và thanh toán VNPay."
    },
    {
        "index": 94,
        "folder": "Register",
        "title": "Register — SendMailIsDelete",
        "sourceFile": "SendMailIsDelete.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Register/SendMailIsDelete.cshtml",
        "provenance": "port 1:1 SendMailIsDelete.cshtml",
        "apiEndpoint": "/api/v1/register/sendmail",
        "reactRoute": "/email-templates",
        "columns": [
            "Mã đơn vị / MST",
            "Tên doanh nghiệp",
            "Mã thanh toán",
            "Gói dịch vụ",
            "Số lượng HĐ",
            "Số tiền TT",
            "Trạng thái ĐK"
        ],
        "description": "Đăng ký mở mạng lưới TVAN, kích hoạt tài khoản, gia hạn bản quyền và thanh toán VNPay."
    },
    {
        "index": 95,
        "folder": "Register",
        "title": "Register — SendMailRegister",
        "sourceFile": "SendMailRegister.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Register/SendMailRegister.cshtml",
        "provenance": "port 1:1 SendMailRegister.cshtml",
        "apiEndpoint": "/api/v1/register/sendmail",
        "reactRoute": "/email-templates",
        "columns": [
            "Mã đơn vị / MST",
            "Tên doanh nghiệp",
            "Mã thanh toán",
            "Gói dịch vụ",
            "Số lượng HĐ",
            "Số tiền TT",
            "Trạng thái ĐK"
        ],
        "description": "Đăng ký mở mạng lưới TVAN, kích hoạt tài khoản, gia hạn bản quyền và thanh toán VNPay."
    },
    {
        "index": 96,
        "folder": "Notification",
        "title": "Notification — Setting",
        "sourceFile": "Setting.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Notification/Setting.cshtml",
        "provenance": "port 1:1 Setting.cshtml",
        "apiEndpoint": "/api/v1/notification/setting",
        "reactRoute": "/catalog/notify-dtls",
        "columns": [
            "NotifyType",
            "Mô tả sự kiện",
            "Kênh gửi (Email/Hub)",
            "Cấu hình mặc định"
        ],
        "description": "Cấu hình quy tắc phân phối thông báo tự động."
    },
    {
        "index": 97,
        "folder": "InvoiceTempGroup",
        "title": "InvoiceTempGroup — ShowAllInvoiceTempGroup",
        "sourceFile": "ShowAllInvoiceTempGroup.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/InvoiceTempGroup/ShowAllInvoiceTempGroup.cshtml",
        "provenance": "port 1:1 ShowAllInvoiceTempGroup.cshtml",
        "apiEndpoint": "/api/v1/master-catalog/invoice-temp-group",
        "reactRoute": "/invoice-cell-templates",
        "columns": [
            "Mã nhóm mẫu",
            "Tên nhóm mẫu",
            "MST",
            "Loại VAT",
            "Thông tư",
            "Kiểu HH",
            "Trạng thái"
        ],
        "description": "Xây dựng và quản lý nhóm mẫu hóa đơn động theo 1VAT/NVAT và trường dữ liệu mở rộng."
    },
    {
        "index": 98,
        "folder": "Sys_Access",
        "title": "Sys Access — ShowDetailData",
        "sourceFile": "ShowDetailData.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Sys_Access/ShowDetailData.cshtml",
        "provenance": "port 1:1 ShowDetailData.cshtml",
        "apiEndpoint": "/api/v1/master-catalog/sys-access",
        "reactRoute": "/master-catalog/sys-access",
        "columns": [
            "GroupCode",
            "ObjectCode",
            "Menu/Function",
            "LogLUBy",
            "LogLUDTimeUTC"
        ],
        "description": "Ma trận phân quyền chức năng theo nhóm người dùng."
    },
    {
        "index": 99,
        "folder": "Sys_User",
        "title": "Sys User — ShowPopupChangePassword",
        "sourceFile": "ShowPopupChangePassword.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Sys_User/ShowPopupChangePassword.cshtml",
        "provenance": "port 1:1 ShowPopupChangePassword.cshtml",
        "apiEndpoint": "/api/v1/master-catalog/sys-user",
        "reactRoute": "/master-catalog/sys-user",
        "columns": [
            "UserCode",
            "UserName",
            "Email",
            "MST",
            "DepartmentCode",
            "FlagSysAdmin",
            "FlagActive"
        ],
        "description": "Quản lý tài khoản đăng nhập, bảo mật mật khẩu và lịch sử phiên."
    },
    {
        "index": 100,
        "folder": "Sys_User",
        "title": "Sys User — ShowPopupChangePasswordCheckOld",
        "sourceFile": "ShowPopupChangePasswordCheckOld.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Sys_User/ShowPopupChangePasswordCheckOld.cshtml",
        "provenance": "port 1:1 ShowPopupChangePasswordCheckOld.cshtml",
        "apiEndpoint": "/api/v1/master-catalog/sys-user",
        "reactRoute": "/master-catalog/sys-user",
        "columns": [
            "UserCode",
            "UserName",
            "Email",
            "MST",
            "DepartmentCode",
            "FlagSysAdmin",
            "FlagActive"
        ],
        "description": "Quản lý tài khoản đăng nhập, bảo mật mật khẩu và lịch sử phiên."
    },
    {
        "index": 101,
        "folder": "Register",
        "title": "Register — ShowPopupGenNetwork",
        "sourceFile": "ShowPopupGenNetwork.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Register/ShowPopupGenNetwork.cshtml",
        "provenance": "port 1:1 ShowPopupGenNetwork.cshtml",
        "apiEndpoint": "/api/v1/networks",
        "reactRoute": "/register-service",
        "columns": [
            "Mã đơn vị / MST",
            "Tên doanh nghiệp",
            "Mã thanh toán",
            "Gói dịch vụ",
            "Số lượng HĐ",
            "Số tiền TT",
            "Trạng thái ĐK"
        ],
        "description": "Đăng ký mở mạng lưới TVAN, kích hoạt tài khoản, gia hạn bản quyền và thanh toán VNPay."
    },
    {
        "index": 102,
        "folder": "License",
        "title": "License — ShowPopupSelectPromotionProduct",
        "sourceFile": "ShowPopupSelectPromotionProduct.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/License/ShowPopupSelectPromotionProduct.cshtml",
        "provenance": "port 1:1 ShowPopupSelectPromotionProduct.cshtml",
        "apiEndpoint": "/api/v1/promotions",
        "reactRoute": "/catalog/promotions",
        "columns": [
            "Mã gói / KM",
            "MST đơn vị",
            "Tổng HĐ cấp phát",
            "Số lượng còn lại",
            "Mã giao dịch VNPay",
            "Trạng thái"
        ],
        "description": "Quản lý gói bản quyền, áp dụng khuyến mãi và đối soát thanh toán VNPay."
    },
    {
        "index": 103,
        "folder": "Mst_NNT",
        "title": "Mst NNT — StopService",
        "sourceFile": "StopService.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Mst_NNT/StopService.cshtml",
        "provenance": "port 1:1 StopService.cshtml",
        "apiEndpoint": "/api/v1/master-catalog/nnt-stop-service",
        "reactRoute": "/master-catalog/nnt-stop-service",
        "columns": [
            "MST",
            "Tên đơn vị (NNTFullName)",
            "Địa chỉ",
            "Cơ quan thuế",
            "Chữ ký số (CA)",
            "Gói dịch vụ",
            "Trạng thái TCT"
        ],
        "description": "Hồ sơ Người nộp thuế, quản lý Chứng thư số (Mst_OrgCKS) và tờ khai ngừng dịch vụ."
    },
    {
        "index": 104,
        "folder": "Invoice_Invoice_Templates",
        "title": "Invoice Invoice Templates — TD_ColumnDelete",
        "sourceFile": "TD_ColumnDelete.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/Templates/TD_ColumnDelete.cshtml",
        "provenance": "port 1:1 TD_ColumnDelete.cshtml",
        "apiEndpoint": "/api/v1/invoice-cell-templates",
        "reactRoute": "/invoice-cell-templates",
        "columns": [
            "TemplateKey",
            "DisplayName",
            "FieldBinding",
            "ControlType",
            "CssClass",
            "DecimalScale"
        ],
        "description": "Thiết kế cột lưới chi tiết hóa đơn động 1VAT / NVAT (TD_*, MauDong_*) chuẩn TT78."
    },
    {
        "index": 105,
        "folder": "Invoice_Invoice_Templates",
        "title": "Invoice Invoice Templates — TD_InvoiceDtlType",
        "sourceFile": "TD_InvoiceDtlType.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/Templates/TD_InvoiceDtlType.cshtml",
        "provenance": "port 1:1 TD_InvoiceDtlType.cshtml",
        "apiEndpoint": "/api/v1/invoice-cell-templates",
        "reactRoute": "/invoice-cell-templates",
        "columns": [
            "TemplateKey",
            "DisplayName",
            "FieldBinding",
            "ControlType",
            "CssClass",
            "DecimalScale"
        ],
        "description": "Thiết kế cột lưới chi tiết hóa đơn động 1VAT / NVAT (TD_*, MauDong_*) chuẩn TT78."
    },
    {
        "index": 106,
        "folder": "Invoice_Invoice_Templates",
        "title": "Invoice Invoice Templates — TD_ProductID",
        "sourceFile": "TD_ProductID.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/Templates/TD_ProductID.cshtml",
        "provenance": "port 1:1 TD_ProductID.cshtml",
        "apiEndpoint": "/api/v1/invoice-cell-templates",
        "reactRoute": "/invoice-cell-templates",
        "columns": [
            "TemplateKey",
            "DisplayName",
            "FieldBinding",
            "ControlType",
            "CssClass",
            "DecimalScale"
        ],
        "description": "Thiết kế cột lưới chi tiết hóa đơn động 1VAT / NVAT (TD_*, MauDong_*) chuẩn TT78."
    },
    {
        "index": 107,
        "folder": "Invoice_Invoice_Templates",
        "title": "Invoice Invoice Templates — TD_Qty",
        "sourceFile": "TD_Qty.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/Templates/TD_Qty.cshtml",
        "provenance": "port 1:1 TD_Qty.cshtml",
        "apiEndpoint": "/api/v1/invoice-cell-templates",
        "reactRoute": "/invoice-cell-templates",
        "columns": [
            "TemplateKey",
            "DisplayName",
            "FieldBinding",
            "ControlType",
            "CssClass",
            "DecimalScale"
        ],
        "description": "Thiết kế cột lưới chi tiết hóa đơn động 1VAT / NVAT (TD_*, MauDong_*) chuẩn TT78."
    },
    {
        "index": 108,
        "folder": "Invoice_Invoice_Templates",
        "title": "Invoice Invoice Templates — TD_RealNumber",
        "sourceFile": "TD_RealNumber.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/Templates/TD_RealNumber.cshtml",
        "provenance": "port 1:1 TD_RealNumber.cshtml",
        "apiEndpoint": "/api/v1/invoice-cell-templates",
        "reactRoute": "/invoice-cell-templates",
        "columns": [
            "TemplateKey",
            "DisplayName",
            "FieldBinding",
            "ControlType",
            "CssClass",
            "DecimalScale"
        ],
        "description": "Thiết kế cột lưới chi tiết hóa đơn động 1VAT / NVAT (TD_*, MauDong_*) chuẩn TT78."
    },
    {
        "index": 109,
        "folder": "Invoice_Invoice_Templates",
        "title": "Invoice Invoice Templates — TD_SpecName",
        "sourceFile": "TD_SpecName.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/Templates/TD_SpecName.cshtml",
        "provenance": "port 1:1 TD_SpecName.cshtml",
        "apiEndpoint": "/api/v1/invoice-cell-templates",
        "reactRoute": "/invoice-cell-templates",
        "columns": [
            "TemplateKey",
            "DisplayName",
            "FieldBinding",
            "ControlType",
            "CssClass",
            "DecimalScale"
        ],
        "description": "Thiết kế cột lưới chi tiết hóa đơn động 1VAT / NVAT (TD_*, MauDong_*) chuẩn TT78."
    },
    {
        "index": 110,
        "folder": "Invoice_Invoice_Templates",
        "title": "Invoice Invoice Templates — TD_SpecName_ProductID",
        "sourceFile": "TD_SpecName_ProductID.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/Templates/TD_SpecName_ProductID.cshtml",
        "provenance": "port 1:1 TD_SpecName_ProductID.cshtml",
        "apiEndpoint": "/api/v1/invoice-cell-templates",
        "reactRoute": "/invoice-cell-templates",
        "columns": [
            "TemplateKey",
            "DisplayName",
            "FieldBinding",
            "ControlType",
            "CssClass",
            "DecimalScale"
        ],
        "description": "Thiết kế cột lưới chi tiết hóa đơn động 1VAT / NVAT (TD_*, MauDong_*) chuẩn TT78."
    },
    {
        "index": 111,
        "folder": "Invoice_Invoice_Templates",
        "title": "Invoice Invoice Templates — TD_STT",
        "sourceFile": "TD_STT.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/Templates/TD_STT.cshtml",
        "provenance": "port 1:1 TD_STT.cshtml",
        "apiEndpoint": "/api/v1/invoice-cell-templates",
        "reactRoute": "/invoice-cell-templates",
        "columns": [
            "TemplateKey",
            "DisplayName",
            "FieldBinding",
            "ControlType",
            "CssClass",
            "DecimalScale"
        ],
        "description": "Thiết kế cột lưới chi tiết hóa đơn động 1VAT / NVAT (TD_*, MauDong_*) chuẩn TT78."
    },
    {
        "index": 112,
        "folder": "Invoice_Invoice_Templates",
        "title": "Invoice Invoice Templates — TD_Text",
        "sourceFile": "TD_Text.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/Templates/TD_Text.cshtml",
        "provenance": "port 1:1 TD_Text.cshtml",
        "apiEndpoint": "/api/v1/invoice-cell-templates",
        "reactRoute": "/invoice-cell-templates",
        "columns": [
            "TemplateKey",
            "DisplayName",
            "FieldBinding",
            "ControlType",
            "CssClass",
            "DecimalScale"
        ],
        "description": "Thiết kế cột lưới chi tiết hóa đơn động 1VAT / NVAT (TD_*, MauDong_*) chuẩn TT78."
    },
    {
        "index": 113,
        "folder": "Invoice_Invoice_Templates",
        "title": "Invoice Invoice Templates — TD_UnitName",
        "sourceFile": "TD_UnitName.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/Templates/TD_UnitName.cshtml",
        "provenance": "port 1:1 TD_UnitName.cshtml",
        "apiEndpoint": "/api/v1/invoice-cell-templates",
        "reactRoute": "/invoice-cell-templates",
        "columns": [
            "TemplateKey",
            "DisplayName",
            "FieldBinding",
            "ControlType",
            "CssClass",
            "DecimalScale"
        ],
        "description": "Thiết kế cột lưới chi tiết hóa đơn động 1VAT / NVAT (TD_*, MauDong_*) chuẩn TT78."
    },
    {
        "index": 114,
        "folder": "Invoice_Invoice_Templates",
        "title": "Invoice Invoice Templates — TD_VATRateCode",
        "sourceFile": "TD_VATRateCode.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/Templates/TD_VATRateCode.cshtml",
        "provenance": "port 1:1 TD_VATRateCode.cshtml",
        "apiEndpoint": "/api/v1/invoice-cell-templates",
        "reactRoute": "/invoice-cell-templates",
        "columns": [
            "TemplateKey",
            "DisplayName",
            "FieldBinding",
            "ControlType",
            "CssClass",
            "DecimalScale"
        ],
        "description": "Thiết kế cột lưới chi tiết hóa đơn động 1VAT / NVAT (TD_*, MauDong_*) chuẩn TT78."
    },
    {
        "index": 115,
        "folder": "Hist_RegisterServices",
        "title": "Hist RegisterServices — Template",
        "sourceFile": "Template.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Hist_RegisterServices/Template.cshtml",
        "provenance": "port 1:1 Template.cshtml",
        "apiEndpoint": "/api/v1/hist-register-services/template",
        "reactRoute": "/temp-invoices",
        "columns": [
            "Mã tờ khai",
            "MST",
            "Hình thức ĐK (01/ĐKTĐ)",
            "Serial CKS",
            "Mã thông điệp 100/103",
            "Trạng thái"
        ],
        "description": "Lịch sử lập, ký số tờ khai 01/ĐKTĐ-HĐĐT gửi Tổng cục Thuế."
    },
    {
        "index": 116,
        "folder": "InvoiceTempGroup",
        "title": "InvoiceTempGroup — Update",
        "sourceFile": "Update.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/InvoiceTempGroup/Update.cshtml",
        "provenance": "port 1:1 Update.cshtml",
        "apiEndpoint": "/api/v1/master-catalog/invoice-temp-group",
        "reactRoute": "/invoice-cell-templates",
        "columns": [
            "Mã nhóm mẫu",
            "Tên nhóm mẫu",
            "MST",
            "Loại VAT",
            "Thông tư",
            "Kiểu HH",
            "Trạng thái"
        ],
        "description": "Xây dựng và quản lý nhóm mẫu hóa đơn động theo 1VAT/NVAT và trường dữ liệu mở rộng."
    },
    {
        "index": 117,
        "folder": "Invoice_Invoice",
        "title": "Invoice Invoice — UpdateCKTM",
        "sourceFile": "UpdateCKTM.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Invoice_Invoice/UpdateCKTM.cshtml",
        "provenance": "port 1:1 UpdateCKTM.cshtml",
        "apiEndpoint": "/api/v1/invoices/search",
        "reactRoute": "/invoices",
        "columns": [
            "Mã tra cứu (InvoiceCode)",
            "Mẫu số / Ký hiệu",
            "Số HĐ",
            "MST Người mua",
            "Tên đơn vị mua",
            "Tổng thanh toán",
            "Trạng thái CQT"
        ],
        "description": "Quản lý phát hành, ký số XAdES-BES, điều chỉnh/thay thế, in A4 và xuất XML TT78 2.1.0 cho hóa đơn điện tử."
    },
    {
        "index": 118,
        "folder": "Mst_NNT",
        "title": "Mst NNT — UpdateidnAdmin",
        "sourceFile": "UpdateidnAdmin.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Mst_NNT/UpdateidnAdmin.cshtml",
        "provenance": "port 1:1 UpdateidnAdmin.cshtml",
        "apiEndpoint": "/api/v1/master-catalog/nnt-admin",
        "reactRoute": "/master-catalog/nnt-admin",
        "columns": [
            "MST",
            "Tên đơn vị (NNTFullName)",
            "Địa chỉ",
            "Cơ quan thuế",
            "Chữ ký số (CA)",
            "Gói dịch vụ",
            "Trạng thái TCT"
        ],
        "description": "Hồ sơ Người nộp thuế, quản lý Chứng thư số (Mst_OrgCKS) và tờ khai ngừng dịch vụ."
    },
    {
        "index": 119,
        "folder": "InvoiceTempGroup",
        "title": "InvoiceTempGroup — ViewCreate",
        "sourceFile": "ViewCreate.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/InvoiceTempGroup/ViewCreate.cshtml",
        "provenance": "port 1:1 ViewCreate.cshtml",
        "apiEndpoint": "/api/v1/master-catalog/invoice-temp-group",
        "reactRoute": "/invoice-cell-templates",
        "columns": [
            "Mã nhóm mẫu",
            "Tên nhóm mẫu",
            "MST",
            "Loại VAT",
            "Thông tư",
            "Kiểu HH",
            "Trạng thái"
        ],
        "description": "Xây dựng và quản lý nhóm mẫu hóa đơn động theo 1VAT/NVAT và trường dữ liệu mở rộng."
    },
    {
        "index": 120,
        "folder": "Register",
        "title": "Register — ViewInvoice1VAT",
        "sourceFile": "ViewInvoice1VAT.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Register/ViewInvoice1VAT.cshtml",
        "provenance": "port 1:1 ViewInvoice1VAT.cshtml",
        "apiEndpoint": "/api/v1/invoices/search",
        "reactRoute": "/invoices",
        "columns": [
            "Mã đơn vị / MST",
            "Tên doanh nghiệp",
            "Mã thanh toán",
            "Gói dịch vụ",
            "Số lượng HĐ",
            "Số tiền TT",
            "Trạng thái ĐK"
        ],
        "description": "Đăng ký mở mạng lưới TVAN, kích hoạt tài khoản, gia hạn bản quyền và thanh toán VNPay."
    },
    {
        "index": 121,
        "folder": "Register",
        "title": "Register — ViewInvoiceMultiPage",
        "sourceFile": "ViewInvoiceMultiPage.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Register/ViewInvoiceMultiPage.cshtml",
        "provenance": "port 1:1 ViewInvoiceMultiPage.cshtml",
        "apiEndpoint": "/api/v1/invoices/search",
        "reactRoute": "/invoices",
        "columns": [
            "Mã đơn vị / MST",
            "Tên doanh nghiệp",
            "Mã thanh toán",
            "Gói dịch vụ",
            "Số lượng HĐ",
            "Số tiền TT",
            "Trạng thái ĐK"
        ],
        "description": "Đăng ký mở mạng lưới TVAN, kích hoạt tài khoản, gia hạn bản quyền và thanh toán VNPay."
    },
    {
        "index": 122,
        "folder": "InvoiceTempGroup",
        "title": "InvoiceTempGroup — ViewUpdate",
        "sourceFile": "ViewUpdate.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/InvoiceTempGroup/ViewUpdate.cshtml",
        "provenance": "port 1:1 ViewUpdate.cshtml",
        "apiEndpoint": "/api/v1/master-catalog/invoice-temp-group",
        "reactRoute": "/invoice-cell-templates",
        "columns": [
            "Mã nhóm mẫu",
            "Tên nhóm mẫu",
            "MST",
            "Loại VAT",
            "Thông tư",
            "Kiểu HH",
            "Trạng thái"
        ],
        "description": "Xây dựng và quản lý nhóm mẫu hóa đơn động theo 1VAT/NVAT và trường dữ liệu mở rộng."
    },
    {
        "index": 123,
        "folder": "Register",
        "title": "Register — VnPayReturn",
        "sourceFile": "VnPayReturn.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/Register/VnPayReturn.cshtml",
        "provenance": "port 1:1 VnPayReturn.cshtml",
        "apiEndpoint": "/api/v1/register/vnpay-transactions",
        "reactRoute": "/register-service",
        "columns": [
            "Mã đơn vị / MST",
            "Tên doanh nghiệp",
            "Mã thanh toán",
            "Gói dịch vụ",
            "Số lượng HĐ",
            "Số tiền TT",
            "Trạng thái ĐK"
        ],
        "description": "Đăng ký mở mạng lưới TVAN, kích hoạt tài khoản, gia hạn bản quyền và thanh toán VNPay."
    },
    {
        "index": 124,
        "folder": "License",
        "title": "License — VnPayReturnLiceseAdd",
        "sourceFile": "VnPayReturnLiceseAdd.cshtml",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Views/License/VnPayReturnLiceseAdd.cshtml",
        "provenance": "port 1:1 VnPayReturnLiceseAdd.cshtml",
        "apiEndpoint": "/api/v1/register/vnpay-transactions",
        "reactRoute": "/register-service",
        "columns": [
            "Mã gói / KM",
            "MST đơn vị",
            "Tổng HĐ cấp phát",
            "Số lượng còn lại",
            "Mã giao dịch VNPay",
            "Trạng thái"
        ],
        "description": "Quản lý gói bản quyền, áp dụng khuyến mãi và đối soát thanh toán VNPay."
    },
    {
        "index": 121,
        "folder": "LegalDocs_TT78",
        "title": "Biên bản Điều chỉnh Hóa đơn (PDF & Word .docx)",
        "sourceFile": "MauBienBanDieuChinhHoaDon.docx",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/template/MauBienBanDieuChinhHoaDon.docx",
        "provenance": "port 1:1 MauBienBanDieuChinhHoaDon.docx",
        "apiEndpoint": "/api/v1/legal-docs/bien-ban-dieu-chinh/{invoiceId}.docx",
        "reactRoute": "/legal-docs",
        "columns": [
            "Số hóa đơn điều chỉnh",
            "MST Bên A",
            "MST Bên B",
            "Nội dung sai sót",
            "Nội dung sau điều chỉnh",
            "Xuất PDF/DOCX"
        ],
        "description": "Kết xuất Biên bản điều chỉnh hóa đơn theo NĐ 123/2020, NĐ 70/2025 & TT 32/2025 ra PDF Unicode và Word (.docx)."
    },
    {
        "index": 122,
        "folder": "LegalDocs_TT78",
        "title": "Biên bản Hủy Hóa đơn (PDF & Word .docx)",
        "sourceFile": "MauBienBanHuyHoaDon.docx",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/template/MauBienBanHuyHoaDon.docx",
        "provenance": "port 1:1 MauBienBanHuyHoaDon.docx",
        "apiEndpoint": "/api/v1/legal-docs/bien-ban-huy/{invoiceId}.docx",
        "reactRoute": "/legal-docs",
        "columns": [
            "Mẫu số / Ký hiệu / Số HĐ",
            "Bên mua",
            "Bên bán",
            "Bảng kê hàng hóa",
            "Bằng chữ tổng tiền",
            "Lý do hủy"
        ],
        "description": "Kết xuất Biên bản hủy hóa đơn có bảng kê chi tiết và số tiền bằng chữ chuẩn TT78."
    },
    {
        "index": 123,
        "folder": "LegalDocs_TT78",
        "title": "Biên bản Thay thế Hóa đơn (PDF & Word .docx)",
        "sourceFile": "MauBienBanThayTheHoaDon.docx",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/template/MauBienBanThayTheHoaDon.docx",
        "provenance": "port 1:1 MauBienBanThayTheHoaDon.docx",
        "apiEndpoint": "/api/v1/legal-docs/bien-ban-thay-the/{invoiceId}.docx",
        "reactRoute": "/legal-docs",
        "columns": [
            "HĐ thu hồi",
            "HĐ thay thế",
            "Lý do thay thế",
            "Nội dung trước/sau",
            "Đại diện Bên A/B"
        ],
        "description": "Kết xuất Biên bản thay thế hóa đơn đối chiếu cặp HĐ thu hồi & HĐ thay thế chuẩn pháp lý."
    },
    {
        "index": 124,
        "folder": "LegalDocs_TT78",
        "title": "Quyết định Áp dụng Hóa đơn Điện tử (PDF & Word .docx)",
        "sourceFile": "QDSuDungHDDT.docx",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/template/QDSuDungHDDT.docx",
        "provenance": "port 1:1 QDSuDungHDDT.docx",
        "apiEndpoint": "/api/v1/legal-docs/quyet-dinh-su-dung-hddt.docx",
        "reactRoute": "/legal-docs",
        "columns": [
            "Số quyết định",
            "Tên doanh nghiệp / MST",
            "Số ĐKKD",
            "Chứng thư số",
            "Mẫu số / Ký hiệu",
            "Ngày hiệu lực"
        ],
        "description": "Kết xuất Quyết định áp dụng hóa đơn điện tử 5 Điều chuẩn theo thông tin NNT và CKS."
    },
    {
        "index": 125,
        "folder": "ToolGenNetWork",
        "title": "ToolGenNetWork — Cấp phát Network & Tenant 11 bước",
        "sourceFile": "MstSvMstNetworkController.cs",
        "sourcePath": "2018.5.TVAN/ToolGenNetWork/V21/idN.TVAN.Biz.Web/Controllers/MstSvMstNetworkController.cs",
        "provenance": "port 1:1 ToolGenNetWork Pipeline",
        "apiEndpoint": "/api/v1/network-provisioning/gen-network",
        "reactRoute": "/network-provisioning",
        "columns": [
            "JobCode",
            "NetworkID",
            "MST",
            "OrgName",
            "SolutionCode",
            "LicenseQty",
            "ProvisionStep (11/11)"
        ],
        "description": "Pipeline tự động 11 bước khởi tạo Network, phân vùng schema tenant, cấp hạn mức license và kích hoạt MST."
    },
    {
        "index": 126,
        "folder": "ToolGenNetWork",
        "title": "ToolGenNetWork — MasterServer & OrgInNetwork",
        "sourceFile": "MasterServerController.cs / MstSvOrgInNetworkController.cs",
        "sourcePath": "2018.5.TVAN/ToolGenNetWork/V21/idN.TVAN.Biz.Web/Controllers/MstSvOrgInNetworkController.cs",
        "provenance": "port 1:1 MstSv_Mst_Network & OrgInNetwork",
        "apiEndpoint": "/api/v1/network-provisioning/networks",
        "reactRoute": "/network-provisioning",
        "columns": [
            "NetworkID",
            "NetworkName",
            "MST",
            "CoreAddr",
            "WSUrlAddr",
            "SchemaInitialized",
            "FlagActive"
        ],
        "description": "Quản trị cấu hình MasterServer, endpoint dịch vụ và ánh xạ tổ chức thành viên."
    },
    {
        "index": 127,
        "folder": "ToolGenNetWork",
        "title": "ToolGenNetWork — Bộ đếm Seq & Cấp phát License (Sys_UserLicense)",
        "sourceFile": "SeqController.cs / InvoicelicenseController.cs / SysUserLicenseController.cs",
        "sourcePath": "2018.5.TVAN/ToolGenNetWork/V21/idN.TVAN.Biz.Web/Controllers/SeqController.cs",
        "provenance": "port 1:1 Seq & License Allocation",
        "apiEndpoint": "/api/v1/network-provisioning/sequences",
        "reactRoute": "/network-provisioning",
        "columns": [
            "SeqKey",
            "Prefix",
            "CurrentValue",
            "MST",
            "TotalQty",
            "QtyRemain",
            "UserCode"
        ],
        "description": "Cấp số tuần tự TRAN_NO/TCT_TRAN_NO/NETWORK_ID và phân bổ hạn mức hóa đơn theo từng User."
    },
    {
        "index": 128,
        "folder": "ToolGenNetWork",
        "title": "ToolGenNetWork — Giải pháp Sys_Solution & Phân quyền Sys_Object/Module",
        "sourceFile": "SysSolutionController.cs / SysObjectInModulesController.cs / SysUserInGroupController.cs",
        "sourcePath": "2018.5.TVAN/ToolGenNetWork/V21/idN.TVAN.Biz.Web/Controllers/SysSolutionController.cs",
        "provenance": "port 1:1 Sys_Solution & RBAC Mapping",
        "apiEndpoint": "/api/v1/network-provisioning/solutions",
        "reactRoute": "/network-provisioning",
        "columns": [
            "SolutionCode",
            "SolutionName",
            "Version",
            "SchemaTemplate",
            "ObjectCode",
            "ModuleCode"
        ],
        "description": "Quản lý danh mục giải pháp, đối tượng phân quyền Sys_Object và đồng bộ ReportServer."
    },
    {
        "index": 129,
        "folder": "ToolGenNetWork",
        "title": "ToolGenNetWork — Danh mục INOS BizMeta, PaymentMethods & GovIDType",
        "sourceFile": "OSInosController.cs / MstPaymentMethodsController.cs / MstGovIDTypeController.cs",
        "sourcePath": "2018.5.TVAN/ToolGenNetWork/V21/idN.TVAN.Biz.Web/Controllers/MstPaymentMethodsController.cs",
        "provenance": "port 1:1 INOS Biz & Master Payment/GovID",
        "apiEndpoint": "/api/v1/network-provisioning/payment-methods",
        "reactRoute": "/network-provisioning",
        "columns": [
            "PaymentMethodCode",
            "PaymentMethodName",
            "GovIDType",
            "Category (BIZ_TYPE/FIELD/SIZE)",
            "FlagActive"
        ],
        "description": "Quản lý hình thức thanh toán hóa đơn, loại giấy tờ CCCD/CMND/Hộ chiếu và siêu dữ liệu doanh nghiệp INOS."
    },
    {
        "index": 130,
        "folder": "TVAN_Extended",
        "title": "Mst_OrgCKS — Quản trị Chữ ký số Tập trung Toàn NNT",
        "sourceFile": "Mst_OrgCKSController.cs",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Web/Controllers/Mst_OrgCKSController.cs",
        "provenance": "port 1:1 Mst_OrgCKS",
        "apiEndpoint": "/api/v1/tvan-extended/mst-org-cks",
        "reactRoute": "/network-provisioning",
        "columns": [
            "MST",
            "Tên đơn vị",
            "CANumber (Serial)",
            "CAOrg",
            "Subject",
            "Hiệu lực từ-đến",
            "FlagActive"
        ],
        "description": "Quản lý danh sách chứng thư số USB Token / HSM của toàn bộ doanh nghiệp trên hệ thống."
    },
    {
        "index": 131,
        "folder": "TVAN_Extended",
        "title": "Log_NKTN — Nhật ký Truyền nhận Thông điệp Thuế TCT & TBSS",
        "sourceFile": "LogNKTNController.cs",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Biz.WebDev/Controllers/LogNKTNController.cs",
        "provenance": "port 1:1 LogNKTN",
        "apiEndpoint": "/api/v1/tvan-extended/log-nktn",
        "reactRoute": "/network-provisioning",
        "columns": [
            "MessageRefCode",
            "MessageAction",
            "MSTSeller",
            "InvoiceCode",
            "TypeCode",
            "MessageStatus",
            "MessageResult"
        ],
        "description": "Tra cứu chi tiết nhật ký thông điệp 100/103/200/202/204/300/301 gửi nhận với Tổng cục Thuế."
    },
    {
        "index": 132,
        "folder": "TVAN_Extended",
        "title": "Mst_TVANInteg & Mst_Organization / TCGP / TCTN",
        "sourceFile": "MstTVANIntegController.cs / MstOrganizationTCGPController.cs",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Biz.WebDev/Controllers/MstTVANIntegController.cs",
        "provenance": "port 1:1 TVANInteg & Organization TCGP/TCTN",
        "apiEndpoint": "/api/v1/tvan-extended/mst-tvan-integ",
        "reactRoute": "/network-provisioning",
        "columns": [
            "OrgCode (MST)",
            "NetworkID",
            "MSTTCTN_In",
            "MSTTCTN_Out",
            "IntegrationMode",
            "EndpointUrl",
            "FlagActive"
        ],
        "description": "Cấu hình tuyến kết nối Tổ chức cung cấp giải pháp (TCGP) và Tổ chức truyền nhận (TCTN)."
    },
    {
        "index": 133,
        "folder": "TVAN_Extended",
        "title": "Cổng Kết nối Đối tác (OSEFYTVAN, OSHiloTVAN, OSAccounting, ELTS, invoiceHub)",
        "sourceFile": "OSEFYTVANController.cs / OSHiloTVANController.cs / invoiceHubController.cs",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Biz.WebDev/Controllers/OSHiloTVANController.cs",
        "provenance": "port 1:1 Gateway & Realtime Hub",
        "apiEndpoint": "/api/v1/tvan-extended/external-logs",
        "reactRoute": "/network-provisioning",
        "columns": [
            "Provider",
            "Direction",
            "RefCode",
            "MST",
            "InvoiceNo",
            "Status",
            "ResponseCode",
            "Summary"
        ],
        "description": "Điều phối gửi/nhận dữ liệu qua EFY-TVAN, Hilo CQT, Phần mềm Kế toán, ELTS và phát sự kiện realtime invoiceHub."
    },
    {
        "index": 134,
        "folder": "TVAN_Extended",
        "title": "Cấu hình Hóa đơn (DynamicComma, MessageTemplate, SortColumn, TypeCode, Mst_Order)",
        "sourceFile": "MstDynamicComma / MstMessageTemplate / MstSortColumnInvoice / MstOrder",
        "sourcePath": "2018.5.TVAN/Dev/V22.Dev/idN.TVAN.Biz.WebDev/Controllers/MstMessageTemplateController.cs",
        "provenance": "port 1:1 TVAN Config & Orders",
        "apiEndpoint": "/api/v1/tvan-extended/mst-message-templates",
        "reactRoute": "/network-provisioning",
        "columns": [
            "Mã cấu hình",
            "Tên / Mô tả",
            "NetworkID",
            "Kiểu dữ liệu / Dấu thập phân",
            "FlagActive"
        ],
        "description": "Quản trị dấu phân cách thập phân, mẫu XML thông điệp TT78, thứ tự cột hóa đơn và đơn hàng dịch vụ."
    }
];

// ── Việt hóa nhãn hiển thị (tiêu đề màn hình, tên cột) ─────────────────────────
const VI_TITLE_WORDS = [
    ['Invoice Invoice Templates', 'Mẫu hóa đơn'],
    ['Invoice TempInvoice', 'Mẫu hóa đơn'],
    ['Invoice ImportExcel', 'Nhập Excel hóa đơn'],
    ['Invoice Invoice', 'Hóa đơn'],
    ['InvoiceTempGroup', 'Nhóm mẫu hóa đơn'],
    ['Hist RegisterServices', 'Lịch sử đăng ký dịch vụ'],
    ['Map UserInNotifyType', 'Gán người dùng theo loại thông báo'],
    ['Mst GuiTongHop', 'Gửi tổng hợp'],
    ['Mst NNT', 'Người nộp thuế'],
    ['WebAdmin LoadData', 'Quản trị — Tải dữ liệu'],
    ['WebAdmin Invoice TempInvoice', 'Quản trị — Mẫu hóa đơn'],
    ['WebAdmin Report', 'Quản trị — Báo cáo'],
    ['EmailTemplate', 'Mẫu email'],
    ['DMS Invoice', 'Hóa đơn DMS'],
    ['Notify Notify', 'Thông báo'],
    ['Notification', 'Thông báo'],
    ['Sys Access', 'Truy cập hệ thống'],
    ['Sys Group', 'Nhóm quyền'],
    ['Sys User', 'Người dùng hệ thống'],
    ['SignGate Home', 'Cổng ký số — Trang chủ'],
    ['AdminBase', 'Quản trị cơ sở'],
    ['LoadData', 'Tải dữ liệu'],
    ['Dashboard', 'Bảng điều khiển'],
    ['Register', 'Đăng ký'],
    ['Account', 'Tài khoản'],
    ['License', 'Giấy phép'],
    ['Report', 'Báo cáo'],
    ['Home', 'Trang chủ'],
    ['ToolGenNetWork', 'Công cụ cấp phát mạng'],
    ['Index', 'Trang chủ'],
    ['Detail', 'Chi tiết'],
    ['Search', 'Tìm kiếm'],
    ['Create', 'Tạo mới'],
    ['Update', 'Cập nhật'],
    ['Login', 'Đăng nhập'],
    ['Forget', 'Quên mật khẩu'],
    ['Reset', 'Đặt lại mật khẩu'],
    ['About', 'Giới thiệu'],
    ['Contact', 'Liên hệ'],
    ['Import', 'Nhập dữ liệu'],
    ['Setting', 'Cài đặt'],
    ['Template', 'Mẫu'],
    ['Scripts', 'Tập lệnh'],
    ['Active', 'Kích hoạt'],
    ['ChangePassword', 'Đổi mật khẩu'],
    ['BuyPackage', 'Mua gói dịch vụ'],
    ['StopService', 'Ngừng dịch vụ'],
    ['SendMail', 'Gửi email'],
    ['ViewInvoice', 'Xem hóa đơn'],
    ['ViewCreate', 'Xem tạo mới'],
    ['ViewUpdate', 'Xem cập nhật'],
    ['InvoiceOut', 'Hóa đơn đầu ra'],
    ['HoaDonCho', 'Hóa đơn chờ'],
    ['CopyAndCreate', 'Sao chép và tạo mới'],
    ['LoadProvince', 'Tải tỉnh/thành'],
    ['LoadDistrict', 'Tải quận/huyện'],
    ['LoadProductID', 'Tải mã sản phẩm'],
    ['ListNNT', 'Danh sách NNT'],
    ['ShowPopup', 'Hiện cửa sổ'],
    ['ShowAll', 'Hiện tất cả'],
    ['ShowDetailData', 'Hiện chi tiết dữ liệu'],
]
const VI_COLUMN_WORDS = {
    NetworkID: 'Mã mạng (NetworkID)',
    CoreAddr: 'Địa chỉ lõi (CoreAddr)',
    FlagActive: 'Cờ hoạt động',
}
const viTitle = (t = '') => {
    let out = t
    for (const [en, vi] of VI_TITLE_WORDS) out = out.split(en).join(vi)
    return out.replace(/([a-zà-ỹ])([A-ZĐ])/g, '$1 $2')
}

export const TVAN_SCREENS_MANIFEST = TVAN_SCREENS_MANIFEST_RAW.map(s => ({
    ...s,
    title: viTitle(s.title),
    columns: (s.columns || []).map(c => VI_COLUMN_WORDS[c] || c),
}))
