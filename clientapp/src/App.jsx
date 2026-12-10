/**
 * App.jsx — Khung điều hướng 1 sidebar trái thu gọn + Mobile Drawer cho VinaTVAN Enterprise.
 * - Top Navbar (56px, #1d4ed8): Ngữ cảnh trang, Xuất Excel (.xlsx) / In PDF theo màn hình, XML TT78 / Hilo, Ctrl+K, Portal & MiniSSO.
 * - Sidebar trái thu gọn với đầy đủ 7 phân hệ nghiệp vụ & bộ lọc nhanh.
 */
import React, { useEffect, useMemo, useState } from 'react'
import { Link, NavLink, Outlet, Route, Routes, useLocation, useNavigate } from 'react-router-dom'
import { api } from './api'
import { CATALOG_REGISTRY } from './data/catalogRegistry'
import { CommandPalette, Icon } from './components/EnterprisePrimitives'
import { Modal } from './components/UiKit'
import { VinaAppRail, VinaCopilotDrawer, VinaPageExportProvider, useVinaPageExportContext } from './vinacore-ui/index.js'
import DashboardPage from './pages/DashboardPage'
import InvoicesPage from './pages/InvoicesPage'
import NntsPage from './pages/NntsPage'
import TempInvoicesPage from './pages/TempInvoicesPage'
import ServiceRegisterPage from './pages/ServiceRegisterPage'
import LookupPage from './pages/LookupPage'
import ReportsHubPage from './pages/ReportsHubPage'
import GenericModulePage from './pages/GenericModulePage'
import FileManagerPage from './pages/FileManagerPage'
import EmailTemplatesPage from './pages/EmailTemplatesPage'
import InvoiceTemplatesBuilderPage from './pages/InvoiceTemplatesBuilderPage'
import MasterCatalogPage from './pages/MasterCatalogPage'
import ScreensDirectoryPage from './pages/ScreensDirectoryPage'
import HiloInspectorPage from './pages/HiloInspectorPage'
import LegalDocsPage from './pages/LegalDocsPage'
import NetworkProvisioningPage from './pages/NetworkProvisioningPage'
import { TVAN_SCREENS_MANIFEST } from './data/screensManifest'

const TOTAL_MANIFEST_SCREENS = TVAN_SCREENS_MANIFEST.length

const catalogById = Object.fromEntries(CATALOG_REGISTRY.map(m => [m.id, m]))

function catItem(id, icon, overrideLabel) {
  const m = catalogById[id]
  if (!m) return null
  return {
    to: `/catalog/${m.id}`,
    label: overrideLabel || m.title,
    sub: m.code,
    icon,
  }
}

const OVERVIEW_PROCESS_TIERS = [
  {
    key: 'ov-t1',
    title: '1. Tổ chức NNT, CKS & Quota (B1–B2)',
    items: [
      { to: '/', label: 'Tổng quan Điều hành', icon: 'dashboard', end: true },
      { to: '/nnts', label: 'Khai báo NNT & Chữ ký số', icon: 'key' },
      { to: '/register-service', label: 'Cấp phép Quota, Gói & VNPay', icon: 'finance' },
      { to: '/network-provisioning', label: 'Cấp phát Network & Tích hợp', icon: 'layers', count: 14 },
    ],
  },
  {
    key: 'ov-t2',
    title: '2. Tiếp nhận XML & Kiểm định (B3–B4)',
    items: [
      { to: '/invoices', label: 'Hóa đơn Điện tử (1VAT / NVAT)', icon: 'order' },
      { to: '/temp-invoices', label: 'Mẫu hóa đơn & Dải số', icon: 'layers' },
      { to: '/hilo-inspector', label: 'Kiểm định 12 tiêu chí & Ký số', icon: 'shield', end: true },
      { to: '/lookup', label: 'Tra cứu Hóa đơn Mã CQT', icon: 'qr' },
    ],
  },
  {
    key: 'ov-t3',
    title: '3. Truyền nhận CQT & 202/204 (B5–B6)',
    items: [
      { to: '/catalog/log-truyen-nhan', label: 'Nhật ký Truyền nhận (100→103)', icon: 'chart' },
      { to: '/catalog/td400', label: 'Thông điệp TD400 & Outbox', icon: 'shield' },
      { to: '/hilo-inspector?code=204', label: 'Phản hồi 202/204 & Retry', icon: 'shield' },
      { to: '/legal-docs', label: 'Biên bản ĐC/Hủy/TT & 04/SS', icon: 'order', count: 4 },
    ],
  },
  {
    key: 'ov-t4',
    title: '4. Báo cáo GTGT & Master TVAN (B7)',
    items: [
      { to: '/reports', label: 'BC-26/AC, BK-01/GTGT & CSV', icon: 'chart', count: 4 },
      { to: '/master-catalog', label: 'Danh mục Master TVAN', icon: 'layers', count: 23 },
      { to: '/screens-directory', label: `Bản đồ ${TOTAL_MANIFEST_SCREENS} Màn hình React`, icon: 'grid', count: TOTAL_MANIFEST_SCREENS },
      { to: '/email-templates', label: 'Mẫu Email & Nhật ký gửi', icon: 'mail' },
    ],
  },
]

const MODULE_DEFS = [
  {
    key: 'overview',
    title: 'Tổng quan',
    icon: 'dashboard',
    tiers: OVERVIEW_PROCESS_TIERS,
    items: [
      { to: '/', label: 'Tổng quan Điều hành', icon: 'dashboard', end: true },
      { to: '/hilo-inspector', label: 'XML TT78 2.1.0 & Hilo CQT', icon: 'shield' },
      { to: '/master-catalog', label: 'Danh mục Master TVAN', icon: 'layers', count: 23 },
      { to: '/screens-directory', label: `Bản đồ ${TOTAL_MANIFEST_SCREENS} Màn hình React`, icon: 'grid', count: TOTAL_MANIFEST_SCREENS },
      { to: '/legal-docs', label: 'Biên bản & QĐ Pháp lý TT78', icon: 'order', count: 4 },
      { to: '/network-provisioning', label: 'Cấp phát Network & Tích hợp', icon: 'layers', count: 14 },
      { to: '/lookup', label: 'Tra cứu Hóa đơn Mã CQT', icon: 'qr' },
      { to: '/register-service', label: 'Gói bản quyền, KM & VNPay', icon: 'finance' },
      catItem('promotions', 'layers'),
    ].filter(Boolean),
  },
  {
    key: 'master',
    title: 'Danh mục Master',
    icon: 'layers',
    tiers: [
      {
        key: 'mst-1',
        title: '1. Tổ chức NNT & Chữ ký số (B1)',
        items: [
          { to: '/master-catalog', label: 'Tổng hợp 23 Danh mục Master', icon: 'layers', count: 23, end: true },
          { to: '/master-catalog/nnt-cks', label: 'Mst_NNT — Chữ ký số (CKS)', icon: 'key' },
          { to: '/master-catalog/nnt-list', label: 'Mst_NNT — Danh sách NNT', icon: 'building' },
          { to: '/master-catalog/nnt-stop-service', label: 'Mst_NNT — Ngừng dịch vụ', icon: 'shield' },
          { to: '/master-catalog/nnt-admin', label: 'Mst_NNT — Quản trị Admin', icon: 'settings' },
          { to: '/master-catalog/mst-nnttype', label: 'Mst_NNTType — Phân loại NNT', icon: 'building' },
          { to: '/master-catalog/mst-dealer', label: 'Mst_Dealer — Đại lý TVAN', icon: 'building' },
        ],
      },
      {
        key: 'mst-2',
        title: '2. Mẫu HĐ & Địa bàn Thuế (B2)',
        items: [
          { to: '/master-catalog/invoice-temp-group', label: 'InvoiceTempGroup — Nhóm mẫu HĐ', icon: 'layers' },
          { to: '/master-catalog/temp-invoice', label: 'Invoice_TempInvoice — Mẫu hóa đơn', icon: 'order' },
          { to: '/master-catalog/invoice-type', label: 'Invoice_TempInvoice — Loại HĐ', icon: 'order' },
          { to: '/master-catalog/mst-govtaxid', label: 'LoadData/AdminBase — Cơ quan thuế', icon: 'building' },
          { to: '/master-catalog/mst-province', label: 'Mst_Province — Tỉnh / Thành phố', icon: 'building' },
          { to: '/master-catalog/mst-district', label: 'LoadData/AdminBase — Quận/Huyện', icon: 'building' },
          { to: '/master-catalog/mst-country', label: 'Mst_Country — Quốc gia', icon: 'building' },
        ],
      },
      {
        key: 'mst-3',
        title: '3. Truyền nhận GTH & ESign (B3–B6)',
        items: [
          { to: '/master-catalog/td400-esign', label: 'Mst_GuiTongHop — TD400 ESign', icon: 'shield' },
          { to: '/master-catalog/gth-items', label: 'Mst_GuiTongHop — Dữ liệu GTH', icon: 'layers' },
          { to: '/master-catalog/gth-logs', label: 'Mst_GuiTongHop — Nhật ký CQT', icon: 'chart' },
          { to: '/master-catalog/mst-customer-nnttype', label: 'Mst_CustomerNNTType — Loại KH', icon: 'users' },
        ],
      },
      {
        key: 'mst-4',
        title: '4. Phân quyền & Bản đồ (B7)',
        items: [
          { to: '/master-catalog/sys-group', label: 'Sys_Group — Nhóm quyền', icon: 'shield' },
          { to: '/master-catalog/sys-user', label: 'Sys_User — Người dùng', icon: 'users' },
          { to: '/master-catalog/sys-access', label: 'Sys_Access — Phân quyền', icon: 'key' },
          { to: '/master-catalog/sys-module', label: 'Sys_Modules — Phân hệ', icon: 'settings' },
          { to: '/master-catalog/mst-department', label: 'Mst_Department — Phòng ban', icon: 'users' },
          { to: '/master-catalog/map-user-notify', label: 'Map_UserInNotifyType — TB User', icon: 'mail' },
          { to: '/screens-directory', label: `Bản đồ ${TOTAL_MANIFEST_SCREENS} Màn hình React`, icon: 'grid', count: TOTAL_MANIFEST_SCREENS },
        ],
      },
    ],
    items: [
      { to: '/master-catalog', label: 'Tổng hợp 23 Danh mục Master', icon: 'layers', count: 23, end: true },
      { to: '/master-catalog/nnt-cks', label: 'Mst_NNT — Chữ ký số (CKS)', icon: 'key' },
      { to: '/master-catalog/nnt-list', label: 'Mst_NNT — Danh sách NNT', icon: 'building' },
      { to: '/master-catalog/nnt-stop-service', label: 'Mst_NNT — Ngừng dịch vụ', icon: 'shield' },
      { to: '/master-catalog/nnt-admin', label: 'Mst_NNT — Quản trị Admin', icon: 'settings' },
      { to: '/master-catalog/td400-esign', label: 'Mst_GuiTongHop — TD400 ESign', icon: 'shield' },
      { to: '/master-catalog/gth-items', label: 'Mst_GuiTongHop — Dữ liệu GTH', icon: 'layers' },
      { to: '/master-catalog/gth-logs', label: 'Mst_GuiTongHop — Nhật ký CQT', icon: 'chart' },
      { to: '/master-catalog/mst-district', label: 'LoadData/AdminBase — Quận/Huyện', icon: 'building' },
      { to: '/master-catalog/mst-govtaxid', label: 'LoadData/AdminBase — Cơ quan thuế', icon: 'building' },
      { to: '/master-catalog/mst-province', label: 'Mst_Province — Tỉnh / Thành phố', icon: 'building' },
      { to: '/master-catalog/mst-dealer', label: 'Mst_Dealer — Đại lý TVAN', icon: 'building' },
      { to: '/master-catalog/mst-department', label: 'Mst_Department — Phòng ban', icon: 'users' },
      { to: '/master-catalog/mst-country', label: 'Mst_Country — Quốc gia', icon: 'building' },
      { to: '/master-catalog/mst-nnttype', label: 'Mst_NNTType — Phân loại NNT', icon: 'building' },
      { to: '/master-catalog/mst-customer-nnttype', label: 'Mst_CustomerNNTType — Loại KH', icon: 'users' },
      { to: '/master-catalog/invoice-temp-group', label: 'InvoiceTempGroup — Nhóm mẫu HĐ', icon: 'layers' },
      { to: '/master-catalog/temp-invoice', label: 'Invoice_TempInvoice — Mẫu hóa đơn', icon: 'order' },
      { to: '/master-catalog/invoice-type', label: 'Invoice_TempInvoice — Loại HĐ', icon: 'order' },
      { to: '/master-catalog/sys-group', label: 'Sys_Group — Nhóm quyền', icon: 'shield' },
      { to: '/master-catalog/sys-user', label: 'Sys_User — Người dùng', icon: 'users' },
      { to: '/master-catalog/sys-access', label: 'Sys_Access — Phân quyền', icon: 'key' },
      { to: '/master-catalog/sys-module', label: 'Sys_Modules — Phân hệ', icon: 'settings' },
      { to: '/master-catalog/map-user-notify', label: 'Map_UserInNotifyType — TB User', icon: 'mail' },
      { to: '/screens-directory', label: `Bản đồ ${TOTAL_MANIFEST_SCREENS} Màn hình React`, icon: 'grid', count: TOTAL_MANIFEST_SCREENS },
    ],
  },
  {
    key: 'invoices',
    title: 'Hồ sơ thuế & Tờ khai',
    icon: 'order',
    tiers: [
      {
        key: 'inv-1',
        title: '1. Danh mục Người mua & Hàng hóa (B1–B2)',
        items: [catItem('customers', 'users'), catItem('product-ids', 'warehouse'), catItem('invoice-types', 'order')].filter(Boolean),
      },
      {
        key: 'inv-2',
        title: '2. Mẫu HĐ & Lưới thiết kế (B2)',
        items: [
          { to: '/temp-invoices', label: 'Mẫu hóa đơn & Nhóm mẫu', icon: 'layers' },
          { to: '/invoice-cell-templates', label: 'Thiết kế Lưới & Cột Hóa đơn', icon: 'grid' },
          catItem('invoice-temp-groups', 'layers'),
          catItem('templates-mau-nvat', 'grid'),
        ].filter(Boolean),
      },
      {
        key: 'inv-3',
        title: '3. Lập & Phát hành XML TT78 (B3)',
        items: [{ to: '/invoices', label: 'Hóa đơn Điện tử (1VAT / NVAT)', icon: 'order' }],
      },
      {
        key: 'inv-4',
        title: '4. Điều chỉnh & Văn bản 04/SS (B6)',
        items: [{ to: '/legal-docs', label: 'Biên bản ĐC / Hủy / TT & QĐ TT78', icon: 'order' }],
      },
    ],
    items: [
      { to: '/invoices', label: 'Hóa đơn Điện tử (1VAT / NVAT)', icon: 'order' },
      { to: '/legal-docs', label: 'Biên bản ĐC / Hủy / TT & QĐ TT78', icon: 'order' },
      { to: '/temp-invoices', label: 'Mẫu hóa đơn & Nhóm mẫu', icon: 'layers' },
      { to: '/invoice-cell-templates', label: 'Thiết kế Lưới & Cột Hóa đơn', icon: 'grid' },
      catItem('customers', 'users'),
      catItem('product-ids', 'warehouse'),
      catItem('invoice-temp-groups', 'layers'),
      catItem('templates-mau-nvat', 'grid'),
      catItem('invoice-types', 'order'),
    ].filter(Boolean),
  },
  {
    key: 'tvan',
    title: 'Truyền nhận TVAN',
    icon: 'shield',
    tiers: [
      {
        key: 'tv-1',
        title: '1. Cấp phát Network & Đầu vào (B1–B3)',
        items: [
          { to: '/network-provisioning', label: 'Cấp phát Network & Đối tác TVAN', icon: 'layers' },
          catItem('input-invoices', 'order'),
          catItem('dms-invoices', 'warehouse'),
        ].filter(Boolean),
      },
      {
        key: 'tv-2',
        title: '2. Kiểm định & Hàng đợi Hilo CQT (B4–B5)',
        items: [{ to: '/hilo-inspector', label: 'Hilo CQT & Queue 202/203/204/301', icon: 'shield', end: true }],
      },
      {
        key: 'tv-3',
        title: '3. Thông điệp TD400 & GTH (B5)',
        items: [catItem('td400', 'shield'), catItem('invoice-gth', 'layers')].filter(Boolean),
      },
      {
        key: 'tv-4',
        title: '4. Phản hồi 204 & Nhật ký CQT (B6–B7)',
        items: [
          { to: '/hilo-inspector?code=204', label: 'Xử lý Lỗi 204 & Retry CQT', icon: 'shield' },
          catItem('log-truyen-nhan', 'chart'),
        ].filter(Boolean),
      },
    ],
    items: [
      { to: '/hilo-inspector', label: 'Hilo CQT & Queue 202/203/204/301', icon: 'shield' },
      { to: '/network-provisioning', label: 'Cấp phát Network & Đối tác TVAN', icon: 'layers' },
      catItem('input-invoices', 'order'),
      catItem('dms-invoices', 'warehouse'),
      catItem('invoice-gth', 'layers'),
      catItem('td400', 'shield'),
      catItem('log-truyen-nhan', 'chart'),
    ].filter(Boolean),
  },
  {
    key: 'cks',
    title: 'Chứng thư số & Chữ ký',
    icon: 'key',
    tiers: [
      {
        key: 'cks-1',
        title: '1. Tổ chức NNT & Chữ ký số (B1)',
        items: [{ to: '/nnts', label: 'Người nộp thuế & Chữ ký số', icon: 'key' }],
      },
      {
        key: 'cks-2',
        title: '2. Phân loại Đối tượng & Đại lý (B1–B2)',
        items: [catItem('mst-nnttypes', 'building'), catItem('mst-customer-nnttypes', 'users'), catItem('mst-dealers', 'building')].filter(Boolean),
      },
    ],
    items: [
      { to: '/nnts', label: 'Người nộp thuế & Chữ ký số', icon: 'key' },
      catItem('mst-nnttypes', 'building'),
      catItem('mst-customer-nnttypes', 'users'),
      catItem('mst-dealers', 'building'),
    ].filter(Boolean),
  },
  {
    key: 'reports',
    title: 'Báo cáo',
    icon: 'chart',
    tiers: [
      {
        key: 'rep-1',
        title: '1. Báo cáo Thuế & Sử dụng HĐ (B7)',
        items: [{ to: '/reports', label: 'Trung tâm Báo cáo & Xuất CSV', icon: 'chart', count: 4 }],
      },
      {
        key: 'rep-2',
        title: '2. Thông báo, Email & Tài nguyên',
        items: [
          { to: '/email-templates', label: 'Mẫu Email & Nhật ký gửi', icon: 'mail' },
          { to: '/file-manager', label: 'Kho Tài nguyên & Logo', icon: 'folder' },
          catItem('notify-dtls', 'mail'),
        ].filter(Boolean),
      },
    ],
    items: [
      { to: '/reports', label: 'Trung tâm Báo cáo & Xuất CSV', icon: 'chart', count: 4 },
      { to: '/email-templates', label: 'Mẫu Email & Nhật ký gửi', icon: 'mail' },
      { to: '/file-manager', label: 'Kho Tài nguyên & Logo', icon: 'folder' },
      catItem('notify-dtls', 'mail'),
    ].filter(Boolean),
  },
  {
    key: 'admin',
    title: 'Quản trị',
    icon: 'settings',
    tiers: [
      {
        key: 'adm-1',
        title: '1. Người dùng & Phân quyền RBAC',
        items: [catItem('sys-users', 'users'), catItem('sys-groups', 'shield'), catItem('sys-modules', 'settings')].filter(Boolean),
      },
      {
        key: 'adm-2',
        title: '2. Địa bàn & Cơ quan Thuế CQT',
        items: [catItem('mst-provinces', 'building'), catItem('mst-districts', 'building'), catItem('mst-govtaxids', 'building'), catItem('mst-countries', 'building')].filter(Boolean),
      },
      {
        key: 'adm-3',
        title: '3. Phòng ban & Liên hệ Hỗ trợ',
        items: [catItem('mst-departments', 'users'), catItem('home-contacts', 'mail')].filter(Boolean),
      },
    ],
    items: [
      catItem('sys-users', 'users'),
      catItem('sys-groups', 'shield'),
      catItem('sys-modules', 'settings'),
      catItem('mst-provinces', 'building'),
      catItem('mst-districts', 'building'),
      catItem('mst-govtaxids', 'building'),
      catItem('mst-departments', 'users'),
      catItem('mst-countries', 'building'),
      catItem('home-contacts', 'mail'),
    ].filter(Boolean),
  },
]

const SSO_REGISTER_URL = 'https://minisso.onrender.com/register'

/** Chỉ các màn hình dạng bảng/báo cáo/chứng từ mới được hiển thị thanh Xuất Excel / PDF. */
const EXPORT_ROUTE_PREFIXES = [
  '/invoices', '/nnts', '/temp-invoices', '/reports', '/master-catalog', '/catalog', '/legal-docs',
]
function isExportRoute(pathname) {
  return EXPORT_ROUTE_PREFIXES.some(p => pathname === p || pathname.startsWith(`${p}/`))
}

function matchItem(item, pathname) {
  if (item.end) return pathname === item.to
  return pathname === item.to || (item.to !== '/' && pathname.startsWith(item.to))
}

/**
 * Khung giao diện Enterprise 1 Sidebar trái + Topbar Xuất Excel/PDF theo ngữ cảnh màn hình + MiniSSO Session Modal.
 * @param {{ user: object, ssoInfo: object|null, onLogout: () => void }} props
 */
function Shell({ user, ssoInfo, onLogout }) {
  const { exportConfig } = useVinaPageExportContext()
  const [navQuery, setNavQuery] = useState('')
  const [cmdOpen, setCmdOpen] = useState(false)
  const [mobileNavOpen, setMobileNavOpen] = useState(false)
  const [sessionModalOpen, setSessionModalOpen] = useState(false)
  const [exportBusy, setExportBusy] = useState('')
  const [sidebarCollapsed, setSidebarCollapsed] = useState(false)
  const loc = useLocation()
  const navigate = useNavigate()

  useEffect(() => {
    setMobileNavOpen(false)
  }, [loc.pathname])

  useEffect(() => {
    const onKeyDown = (e) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
        e.preventDefault()
        setCmdOpen(o => !o)
      } else if (e.key === 'Escape') {
        setCmdOpen(false)
        setMobileNavOpen(false)
        setSessionModalOpen(false)
      }
    }
    window.addEventListener('keydown', onKeyDown)
    return () => window.removeEventListener('keydown', onKeyDown)
  }, [])

  const { activeModule, activeItem } = useMemo(() => {
    for (const mod of MODULE_DEFS) {
      const hit = mod.items.find(it => matchItem(it, loc.pathname))
      if (hit) return { activeModule: mod, activeItem: hit }
    }
    return { activeModule: MODULE_DEFS[0], activeItem: MODULE_DEFS[0].items[0] }
  }, [loc.pathname])

  const activeTierKey = useMemo(() => {
    const tiers = activeModule.tiers || []
    const hit = tiers.find(t => t.items.some(it => matchItem(it, loc.pathname))) || tiers[0]
    return hit?.key
  }, [activeModule, loc.pathname])

  const [openModules, setOpenModules] = useState(() => ({ [activeModule.key]: true }))
  const [openTiers, setOpenTiers] = useState(() => (activeTierKey ? { [activeTierKey]: true } : {}))
  useEffect(() => {
    setOpenModules(prev => (prev[activeModule.key] ? prev : { ...prev, [activeModule.key]: true }))
    if (activeTierKey) {
      setOpenTiers(prev => (prev[activeTierKey] ? prev : { ...prev, [activeTierKey]: true }))
    }
  }, [activeModule.key, activeTierKey])

  const paletteItems = useMemo(() => {
    const list = []
    for (const mod of MODULE_DEFS) {
      for (const it of mod.items) {
        list.push({ label: it.label, group: mod.title, path: it.to })
      }
    }
    return list
  }, [])

  const q = navQuery.trim().toLowerCase()
  const filteredModules = useMemo(() => {
    return MODULE_DEFS.map(mod => {
      const rawTiers = mod.tiers || [{ key: mod.key, title: mod.title, items: mod.items }]
      const tiers = rawTiers
        .map(tier => {
          const tierMatch = q && tier.title.toLowerCase().includes(q)
          const items = (!q || tierMatch)
            ? tier.items
            : tier.items.filter(it =>
                it.label.toLowerCase().includes(q) ||
                (it.sub || '').toLowerCase().includes(q) ||
                it.to.toLowerCase().includes(q)
              )
          return { ...tier, items }
        })
        .filter(tier => tier.items.length > 0)
      return { ...mod, tiers }
    }).filter(mod => mod.tiers.length > 0)
  }, [q])

  const isSidebarLinkActive = (to, routerActive) => {
    const curCode = new URLSearchParams(loc.search).get('code') || ''
    if (!to.includes('?')) {
      if (to === '/hilo-inspector' && loc.pathname === '/hilo-inspector' && curCode) return false
      return routerActive
    }
    const [base, query] = to.split('?')
    if (loc.pathname !== base) return false
    const want = new URLSearchParams(query)
    const cur = new URLSearchParams(loc.search)
    for (const [k, v] of want.entries()) {
      if (cur.get(k) !== v) return false
    }
    return true
  }

  const toggleModule = (key) => {
    setOpenModules(prev => ({ ...prev, [key]: !prev[key] }))
  }

  const toggleTier = (key) => {
    setOpenTiers(prev => ({ ...prev, [key]: !prev[key] }))
  }

  // Chỉ hiện nút xuất khi màn hình thuộc allowlist VÀ đã đăng ký handler xuất.
  const exportAllowed = isExportRoute(loc.pathname)
  const excelHandler = exportAllowed ? (exportConfig?.onExportExcel || exportConfig?.onExcel) : null
  const pdfHandler = exportAllowed ? (exportConfig?.onExportPdf || exportConfig?.onPdf) : null

  const runPageExport = async (kind) => {
    if (exportBusy) return
    const fn = kind === 'excel' ? excelHandler : pdfHandler
    if (!fn) return
    setExportBusy(kind)
    try {
      await fn()
    } finally {
      setExportBusy('')
    }
  }

  const ssoAuthority = (ssoInfo?.authority || 'https://minisso.onrender.com').replace(/\/+$/, '')
  const portalHref = ssoInfo?.portalUrl || `${ssoAuthority}/portal`
  const tenantBadge = user?.tenant || 'default'
  const displayName = user?.userName || user?.userCode || 'Người dùng'

  return (
    <div style={{ display: 'flex', width: '100%', minHeight: '100vh' }}>
    <VinaAppRail activeKey="INVOICE" userInitial={(displayName || 'U').trim().charAt(0).toUpperCase()} />
    <div className="vtvan-shell" style={{ flex: 1, minWidth: 0 }}>
      <header className="vtvan-topbar">
        <button
          type="button"
          className="vc-hamburger-btn"
          onClick={() => setMobileNavOpen(v => !v)}
          aria-label="Mở menu điều hướng"
          style={{ background: '#fff', color: '#0e223d', borderColor: '#e2e8f0' }}
        >
          ☰
        </button>
        <button
          type="button"
          className="vtvan-top-btn vtvan-desktop-toggle"
          onClick={() => setSidebarCollapsed(c => !c)}
          title={sidebarCollapsed ? 'Mở rộng thanh bên' : 'Thu gọn thanh bên'}
          aria-label={sidebarCollapsed ? 'Mở rộng thanh bên' : 'Thu gọn thanh bên'}
        >
          {sidebarCollapsed ? '☰' : '⇄'}
        </button>
        <Link to="/" className="vtvan-brand" title="Trang chủ VinaTVAN" onClick={() => setMobileNavOpen(false)}>
          <div className="vtvan-brand-mark">V</div>
          <div>
            <div className="vtvan-brand-name">VinaTVAN</div>
            <div className="vtvan-brand-sub">Hóa đơn Điện tử TT78</div>
          </div>
        </Link>

        <div className="vc-top-context" title={`${activeModule.title} / ${activeItem.label}`}>
          {activeModule.title} / <b>{activeItem.label}</b>
        </div>

        <div className="vtvan-top-right">
          <button type="button" className="vtvan-top-btn" onClick={() => setCmdOpen(true)} title="Tìm nhanh chức năng (Ctrl+K)">
            <Icon name="search" size={14} />
            <span>Tìm nhanh</span>
            <span className="vtvan-kbd">Ctrl+K</span>
          </button>
          <button
            type="button"
            className="vtvan-top-btn"
            onClick={() => setSessionModalOpen(true)}
            title="Thông tin phiên đăng nhập MiniSSO"
          >
            <Icon name="users" size={14} />
            <span>[{tenantBadge}] {displayName}</span>
          </button>
          <button type="button" className="vtvan-top-btn" onClick={onLogout} title="Đăng xuất MiniSSO">
            <Icon name="logout" size={14} />
            <span>Đăng xuất</span>
          </button>
        </div>
      </header>

      <div className="vtvan-body">
        {mobileNavOpen && (
          <div
            className="mobile-nav-backdrop vc-mobile-backdrop"
            onClick={() => setMobileNavOpen(false)}
            aria-hidden="true"
          />
        )}
        <aside className={`vtvan-sidebar ${sidebarCollapsed ? 'collapsed' : ''} ${mobileNavOpen ? 'mobile-open' : ''}`} aria-label="Menu điều hướng chính">
          <div className="vtvan-sidebar-head">
            <span className="vtvan-sidebar-title" title={activeModule.title}>VinaTVAN Menu</span>
            <div style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
              <button
                type="button"
                className="vc-sidebar-close"
                onClick={() => setMobileNavOpen(false)}
                aria-label="Đóng menu"
                style={{ background: '#f1f5f9', color: '#0f172a', border: '1px solid var(--border)' }}
              >
                ✕
              </button>
            </div>
          </div>

          <div className="vtvan-sidebar-search">
            <input
              placeholder="Tìm trong toàn bộ menu..."
              value={navQuery}
              onChange={e => setNavQuery(e.target.value)}
            />
          </div>

          <nav className="vtvan-subnav">
            {filteredModules.length === 0 && (
              <div className="muted center" style={{ padding: '14px 8px', fontSize: 12 }}>
                Không tìm thấy mục phù hợp.
              </div>
            )}
            {filteredModules.map(mod => {
              const isOpen = Boolean(openModules[mod.key] || q)
              const isActiveMod = mod.key === activeModule.key
              return (
                <div key={mod.key} className="vtvan-mod-block">
                  <button
                    type="button"
                    className={`vtvan-mod-toggle ${isActiveMod ? 'active' : ''}`}
                    onClick={() => toggleModule(mod.key)}
                    aria-expanded={isOpen}
                  >
                    <span className="vtvan-mod-toggle-left">
                      <Icon name={mod.icon || 'layers'} size={15} />
                      <span>{mod.title}</span>
                    </span>
                    <span className="vtvan-acc-chev" aria-hidden="true">{isOpen ? '▾' : '▸'}</span>
                  </button>
                  {isOpen && (
                    <div className="vtvan-mod-items">
                      {mod.tiers.map(tier => {
                        const tierOpen = Boolean(openTiers[tier.key] || q)
                        return (
                        <React.Fragment key={tier.key}>
                          <button
                            type="button"
                            className="vtvan-subsec"
                            onClick={() => toggleTier(tier.key)}
                            aria-expanded={tierOpen}
                          >
                            <span>{tierOpen ? '▾' : '▸'} {tier.title}</span>
                            <span>{tier.items.length}</span>
                          </button>
                          {tierOpen && tier.items.map(it => (
                            <NavLink
                              key={`${tier.key}-${it.to}`}
                              to={it.to}
                              end={it.end}
                              title={it.label}
                              onClick={() => setMobileNavOpen(false)}
                              className={({ isActive }) => `vtvan-sublink ${isSidebarLinkActive(it.to, isActive) ? 'active' : ''}`}
                            >
                              <Icon name={it.icon || mod.icon || 'order'} size={15} />
                              <span style={{ overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>{it.label}</span>
                              {it.count !== undefined && <span className="nav-badge">{it.count}</span>}
                            </NavLink>
                          ))}
                        </React.Fragment>
                        )
                      })}
                    </div>
                  )}
                </div>
              )
            })}
          </nav>

          <div className="vtvan-sidebar-foot">
            <div className="vtvan-sidebar-foot-row">
              <span style={{ fontWeight: 600, color: 'var(--text)', overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>
                [{tenantBadge}] {displayName}
              </span>
              <span className="mono" style={{ fontSize: 11 }}>{user?.mst || '0101243150'}</span>
            </div>
            <div className="vtvan-sidebar-foot-row">
              <button type="button" className="link-btn" onClick={() => { setSessionModalOpen(true); setMobileNavOpen(false) }}>
                Tài khoản MiniSSO
              </button>
              <button type="button" className="link-btn" onClick={onLogout}>Đăng xuất</button>
            </div>
          </div>
        </aside>

        <div className="vtvan-main">
          <div className="vtvan-subbar">
            <div className="breadcrumb">
              <span>VinaTVAN</span>
              <span>/</span>
              <span>{activeModule.title}</span>
              <span>/</span>
              <strong>{activeItem.label}</strong>
              {exportConfig?.label && <span className="muted">({exportConfig.label})</span>}
            </div>
            <div className="row">
              {excelHandler && (
                <button
                  type="button"
                  className="btn ghost sm"
                  disabled={exportBusy !== ''}
                  onClick={() => runPageExport('excel')}
                  title={exportConfig?.label ? `Xuất Excel (.xlsx): ${exportConfig.label}` : 'Xuất Excel (.xlsx) màn hình hiện tại'}
                >
                  <Icon name="order" size={13} />
                  <span>{exportBusy === 'excel' ? 'Đang xuất...' : 'Xuất Excel (.xlsx)'}</span>
                </button>
              )}
              {pdfHandler && (
                <button
                  type="button"
                  className="btn ghost sm"
                  disabled={exportBusy !== ''}
                  onClick={() => runPageExport('pdf')}
                  title={exportConfig?.label ? `In / Tải PDF: ${exportConfig.label}` : 'In / Tải PDF màn hình hiện tại'}
                >
                  <Icon name="printer" size={13} />
                  <span>{exportBusy === 'pdf' ? 'Đang xuất...' : 'In / Tải PDF'}</span>
                </button>
              )}
              <span className="pill" title="Đơn vị & Tenant đang làm việc">
                <Icon name="building" size={13} />
                <b>[{tenantBadge}] {displayName}</b> · MST {user?.mst || '0101243150'}
              </span>
              <NavLink to="/lookup" className="btn ghost sm">Tra cứu CQT</NavLink>
              <NavLink to="/invoices" className="btn sm">+ Lập Hóa đơn</NavLink>
            </div>
          </div>

          <main className="content-body">
            <Outlet />
          </main>
        </div>
      </div>

      <CommandPalette
        open={cmdOpen}
        onClose={() => setCmdOpen(false)}
        items={paletteItems}
        onNavigate={(path) => navigate(path)}
      />

      {sessionModalOpen && (
        <Modal
          title="Phiên đăng nhập tập trung MiniSSO"
          onClose={() => setSessionModalOpen(false)}
          footer={
            <>
              <button type="button" className="btn gray" onClick={() => setSessionModalOpen(false)}>Đóng</button>
              <button
                type="button"
                className="btn danger"
                onClick={() => { setSessionModalOpen(false); onLogout() }}
              >
                <Icon name="logout" size={14} /> Đăng xuất
              </button>
            </>
          }
        >
          <div className="dl">
            <div className="dl-item"><span className="k">Tenant</span><span className="v mono">{tenantBadge}</span></div>
            <div className="dl-item"><span className="k">Người dùng</span><span className="v">{displayName}</span></div>
            <div className="dl-item"><span className="k">Tài khoản / Email</span><span className="v">{user?.email || user?.userCode || '—'}</span></div>
            <div className="dl-item"><span className="k">MST làm việc</span><span className="v mono">{user?.mst || '0101243150'}</span></div>
            <div className="dl-item"><span className="k">Vai trò</span><span className="v">{(user?.roles || ['Vận hành TVAN']).join(', ')}</span></div>
            <div className="dl-item">
              <span className="k">Cơ chế xác thực</span>
              <span className="v">{user?.sso ? 'MiniSSO OAuth2 / OIDC (vinacore-fleet-sso)' : 'Phiên cục bộ MiniTVAN'}</span>
            </div>
          </div>
          <div className="row" style={{ gap: 8, marginTop: 10 }}>
            <a className="btn ghost sm" href={portalHref} target="_blank" rel="noopener noreferrer">
              <Icon name="external" size={13} /> Mở Cổng ứng dụng VinaCore
            </a>
            <a className="btn ghost sm" href={`${ssoAuthority}/privacy-consent`} target="_blank" rel="noopener noreferrer">
              Quản lý Quyền riêng tư trên MiniSSO
            </a>
          </div>
        </Modal>
      )}
    </div>
    </div>
  )
}

/**
 * Thành phần gốc điều phối định tuyến toàn bộ hệ thống VinaTVAN Enterprise.
 */
export default function App() {
  const [user, setUser] = useState(() => {
    try {
      const raw = localStorage.getItem('tvan_user')
      return raw ? JSON.parse(raw) : null
    } catch { return null }
  })
  const [ssoInfo, setSsoInfo] = useState(null)
  const [session, setSession] = useState({ checked: false, authenticated: false, ssoLoginUrl: '' })
  const [ssoError, setSsoError] = useState('')
  const appLoc = useLocation()
  const isPublicRoute = appLoc.pathname === '/lookup'

  const startSsoLogin = () => {
    const base = session?.ssoLoginUrl || '/api/auth/sso/login'
    window.location.assign(`${base}?returnTo=${encodeURIComponent(window.location.pathname + window.location.search)}`)
  }

  useEffect(() => {
    try {
      const params = new URLSearchParams(window.location.search)
      const err = params.get('sso_error')
      if (err) {
        setSsoError(err)
        params.delete('sso_error')
        const qs = params.toString()
        window.history.replaceState(null, '', window.location.pathname + (qs ? `?${qs}` : '') + window.location.hash)
      }
    } catch {}
  }, [])

  useEffect(() => {
    if (!isPublicRoute && session.checked && !session.authenticated && !ssoError) {
      const base = session.ssoLoginUrl || '/api/auth/sso/login'
      window.location.assign(`${base}?returnTo=${encodeURIComponent(window.location.pathname + window.location.search)}`)
    }
  }, [isPublicRoute, session, ssoError])

  useEffect(() => {
    let active = true
    Promise.allSettled([api.ssoSession(), api.accountMe()]).then(([ssoRes, meRes]) => {
      if (!active) return
      const sso = ssoRes.status === 'fulfilled' ? ssoRes.value : null
      const me = meRes.status === 'fulfilled' ? meRes.value : null
      if (sso) setSsoInfo(sso)
      setSession({
        checked: true,
        authenticated: Boolean(sso?.authenticated || me?.authenticated),
        ssoLoginUrl: sso?.ssoLoginUrl || sso?.loginUrl || '',
      })

      if (sso?.authenticated) {
        setUser(prev => {
          const next = {
            ...(prev || {}),
            userCode: sso.userCode || sso.email || prev?.userCode || 'sso-user',
            userName: sso.fullName || sso.userCode || prev?.userName || 'SSO User',
            email: sso.email || prev?.email || sso.userCode || '',
            tenant: sso.tenant || 'default',
            mst: prev?.mst || '0101243150',
            roles: sso.roles?.length ? sso.roles : (prev?.roles || ['Vận hành TVAN']),
            sso: true,
          }
          try { localStorage.setItem('tvan_user', JSON.stringify(next)) } catch {}
          return next
        })
      } else if (me?.authenticated) {
        setUser(prev => {
          const next = {
            ...(prev || {}),
            userCode: me.userCode,
            userName: me.fullName || me.userCode,
            email: me.email || prev?.email || me.userCode,
            tenant: prev?.tenant || 'default',
            mst: prev?.mst || '0101243150',
            roles: me.roles?.length ? me.roles : (prev?.roles || ['Vận hành TVAN']),
          }
          try { localStorage.setItem('tvan_user', JSON.stringify(next)) } catch {}
          return next
        })
      } else if (sso && sso.authenticated === false && me && me.authenticated === false) {
        try { localStorage.removeItem('tvan_user') } catch {}
        setUser(null)
      }
    })
    return () => { active = false }
  }, [])

  const handleLogout = async () => {
    let data = null
    try {
      const [, ssoRes] = await Promise.allSettled([api.accountLogout(), api.ssoLogout()])
      data = ssoRes.status === 'fulfilled' ? ssoRes.value : null
    } catch {}
    try { localStorage.removeItem('tvan_user') } catch {}
    setUser(null)
    if (data?.ssoLogoutUrl) window.location.assign(data.ssoLogoutUrl)
    else setSession(s => ({ ...s, authenticated: false }))
  }

  if (isPublicRoute && !session.authenticated) {
    return (
      <VinaPageExportProvider>
        <div style={{ maxWidth: 1120, margin: '28px auto', padding: '0 20px' }}>
          <div style={{ marginBottom: 12, display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
            <Link to="/" className="btn ghost sm">← Về trang đăng nhập VinaTVAN</Link>
          </div>
          <LookupPage />
        </div>
      </VinaPageExportProvider>
    )
  }

  if (!session.checked || (!session.authenticated && !ssoError)) {
    return (
      <div style={{ minHeight: '100dvh', display: 'grid', placeItems: 'center', background: '#0f172a', color: '#e2e8f0', padding: 20, textAlign: 'center' }}>
        <div style={{ fontSize: 15, fontWeight: 600 }}>Đang đồng bộ phiên đăng nhập tập trung MiniSSO...</div>
      </div>
    )
  }

  if (!session.authenticated) {
    return (
      <div style={{ minHeight: '100dvh', display: 'grid', placeItems: 'center', background: '#0f172a', padding: 20 }}>
        <div className="login-card" style={{ textAlign: 'center' }}>
          <h2 style={{ margin: '0 0 8px' }}>VinaTVAN</h2>
          <p className="muted" style={{ margin: '0 0 16px' }}>
            Đăng nhập tập trung qua MiniSSO không thành công ({ssoError}). Vui lòng thử lại.
          </p>
          <button type="button" className="btn" style={{ width: '100%' }} onClick={startSsoLogin}>
            Đăng nhập tập trung qua MiniSSO
          </button>
          <div style={{ marginTop: 12 }}>
            <a href={SSO_REGISTER_URL} target="_blank" rel="noopener noreferrer">Đăng ký tài khoản mới</a>
          </div>
        </div>
      </div>
    )
  }

  return (
    <VinaPageExportProvider>
      {(
        <Routes>
          <Route element={<Shell user={user || {}} ssoInfo={ssoInfo} onLogout={handleLogout} />}>
            <Route path="/" element={<DashboardPage />} />
            <Route path="/hilo-inspector" element={<HiloInspectorPage />} />
            <Route path="/invoices" element={<InvoicesPage />} />
            <Route path="/nnts" element={<NntsPage />} />
            <Route path="/temp-invoices" element={<TempInvoicesPage />} />
            <Route path="/invoice-cell-templates" element={<InvoiceTemplatesBuilderPage />} />
            <Route path="/register-service" element={<ServiceRegisterPage />} />
            <Route path="/lookup" element={<LookupPage />} />
            <Route path="/email-templates" element={<EmailTemplatesPage />} />
            <Route path="/file-manager" element={<FileManagerPage />} />
            <Route path="/reports" element={<ReportsHubPage />} />
            <Route path="/master-catalog" element={<MasterCatalogPage />} />
            <Route path="/master-catalog/:catalogKey" element={<MasterCatalogPage />} />
            <Route path="/screens-directory" element={<ScreensDirectoryPage />} />
            <Route path="/legal-docs" element={<LegalDocsPage />} />
            <Route path="/network-provisioning" element={<NetworkProvisioningPage />} />
            <Route path="/catalog/:moduleId" element={<GenericModulePage />} />
            <Route path="*" element={<DashboardPage />} />
          </Route>
        </Routes>
      )}
      <VinaCopilotDrawer
        key={user?.userCode || 'guest'}
        botName="TvanCopilot"
        roleLabel={user ? `[${user.tenant || 'default'}] ${(user.roles || []).join(', ') || 'Vận hành TVAN'}` : 'Guest (Đăng nhập để xem lỗi/retry)'}
        providerLabel="Gemini 3.5 Flash AI"
        welcomeMessage="Xin chào! Tôi là TvanCopilot — trợ lý Vận hành TVAN & Kế toán Thuế. Bạn có thể kiểm tra trạng thái truyền nhận Hilo CQT, liệt kê thông điệp lỗi 204, lấy link tải 4 mẫu văn bản pháp lý TT78 hoặc retry thông điệp lỗi (qua Thẻ Xác Nhận)."
        suggestedPrompts={[
          'Kiểm tra trạng thái truyền nhận Hilo CQT',
          'Liệt kê các thông điệp TVAN bị lỗi hoặc chờ retry',
          'Tạo link tải 4 mẫu biên bản và quyết định pháp lý TT78',
          'Retry gửi lại thông điệp đang chờ'
        ]}
      />
    </VinaPageExportProvider>
  )
}
