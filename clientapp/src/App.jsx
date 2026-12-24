/**
 * App.jsx — Khung điều hướng ngang chuẩn SkyCS Priority+ Topbar (VinaSkyTopbar) + Full-Width 100% cho VinaTVAN Enterprise.
 */
import React, { useEffect, useMemo, useState } from 'react'
import { NavLink, Outlet, Route, Routes, useLocation, useNavigate } from 'react-router-dom'
import {
  FileCheck2,
  Search,
  UserCircle2,
  LogOut,
  ExternalLink,
  Building2,
  FileSpreadsheet,
  Printer,
} from 'lucide-react'
import { api } from './api'
import { getCachedSsoAuthority } from './vinacore-ui/security/ssoAuthority'
import { CATALOG_REGISTRY } from './data/catalogRegistry'
import { CommandPalette } from './components/EnterprisePrimitives'
import { Modal, syncTvanMedia } from './components/UiKit'
import {
  VinaNotifBell,
  VinaRowDetailHost,
  VinaLanguageSwitcher,
  VinaCopilotDrawer,
  VinaPageExportProvider,
  useVinaPageExportContext,
} from './vinacore-ui/index.js'
import { VinaSkyTopbar } from './vinacore-ui/components/VinaSkyTopbar.jsx'

const IC = { size: 18, strokeWidth: 1.85, 'aria-hidden': true }
import DashboardPage from './pages/DashboardPage'
import InvoicesPage from './pages/InvoicesPage'
import InvoiceDetailPage from './pages/InvoiceDetailPage'
import NntsPage from './pages/NntsPage'
import NntDetailPage from './pages/NntDetailPage'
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
import DlqInspectorPage from './pages/DlqInspectorPage'
import RecurringInvoicesPage from './pages/RecurringInvoicesPage'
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
    title: '1. Người nộp thuế, Chữ ký số & Hạn mức',
    items: [
      { to: '/', label: 'Tổng quan Điều hành', icon: 'dashboard', end: true },
      { to: '/nnts', label: 'Khai báo người nộp thuế & Chữ ký số', icon: 'key' },
      { to: '/register-service', label: 'Gói cước & Thanh toán VNPay', icon: 'finance' },
      { to: '/recurring-billing', label: 'Gói cước Định kỳ & Tự gia hạn', icon: 'finance' },
      { to: '/network-provisioning', label: 'Cấp phát mạng lưới & Tích hợp', icon: 'layers', count: 14 },
    ],
  },
  {
    key: 'ov-t2',
    title: '2. Tiếp nhận & Kiểm tra hóa đơn',
    items: [
      { to: '/invoices', label: 'Hóa đơn điện tử', icon: 'order' },
      { to: '/temp-invoices', label: 'Mẫu hóa đơn & Dải số', icon: 'layers' },
      { to: '/hilo-inspector', label: 'Kiểm tra hóa đơn & Ký số', icon: 'shield', end: true },
      { to: '/lookup', label: 'Tra cứu hóa đơn', icon: 'qr' },
    ],
  },
  {
    key: 'ov-t3',
    title: '3. Truyền nhận Cơ quan thuế',
    items: [
      { to: '/catalog/log-truyen-nhan', label: 'Nhật ký truyền nhận', icon: 'chart' },
      { to: '/catalog/td400', label: 'Thông điệp gửi đi', icon: 'shield' },
      { to: '/hilo-inspector?code=204', label: 'Phản hồi lỗi & gửi lại', icon: 'shield' },
      { to: '/webhook-dlq', label: 'Sổ Webhook & DLQ', icon: 'shield' },
      { to: '/legal-docs', label: 'Biên bản & Văn bản pháp lý', icon: 'order', count: 4 },
    ],
  },
  {
    key: 'ov-t4',
    title: '4. Báo cáo & Danh mục',
    items: [
      { to: '/reports', label: 'Báo cáo thuế & Xuất CSV', icon: 'chart', count: 4 },
      { to: '/master-catalog', label: 'Danh mục dùng chung', icon: 'layers', count: 23 },
      { to: '/screens-directory', label: `Danh sách màn hình`, icon: 'grid', count: TOTAL_MANIFEST_SCREENS },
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
      { to: '/hilo-inspector', label: 'Hóa đơn & Cơ quan thuế', icon: 'shield' },
      { to: '/master-catalog', label: 'Danh mục dùng chung', icon: 'layers', count: 23 },
      { to: '/screens-directory', label: `Danh sách màn hình`, icon: 'grid', count: TOTAL_MANIFEST_SCREENS },
      { to: '/legal-docs', label: 'Biên bản & Quyết định pháp lý', icon: 'order', count: 4 },
      { to: '/network-provisioning', label: 'Cấp phát mạng lưới & Tích hợp', icon: 'layers', count: 14 },
      { to: '/lookup', label: 'Tra cứu hóa đơn', icon: 'qr' },
      { to: '/register-service', label: 'Gói bản quyền, KM & VNPay', icon: 'finance' },
      { to: '/recurring-billing', label: 'Gói cước Định kỳ & Tự gia hạn', icon: 'finance' },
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
        title: '1. Người nộp thuế & Chữ ký số',
        items: [
          { to: '/master-catalog', label: 'Tổng hợp danh mục', icon: 'layers', count: 23, end: true },
          { to: '/master-catalog/nnt-cks', label: 'Chữ ký số (CKS)', icon: 'key' },
          { to: '/master-catalog/nnt-list', label: 'Danh sách NNT', icon: 'building' },
          { to: '/master-catalog/nnt-stop-service', label: 'Ngừng dịch vụ', icon: 'shield' },
          { to: '/master-catalog/nnt-admin', label: 'Quản trị Admin', icon: 'settings' },
          { to: '/master-catalog/mst-nnttype', label: 'Phân loại NNT', icon: 'building' },
          { to: '/master-catalog/mst-dealer', label: 'Đại lý', icon: 'building' },
        ],
      },
      {
        key: 'mst-2',
        title: '2. Mẫu hóa đơn & Địa bàn thuế',
        items: [
          { to: '/master-catalog/invoice-temp-group', label: 'Nhóm mẫu hóa đơn', icon: 'layers' },
          { to: '/master-catalog/temp-invoice', label: 'Mẫu hóa đơn', icon: 'order' },
          { to: '/master-catalog/invoice-type', label: 'Loại hóa đơn', icon: 'order' },
          { to: '/master-catalog/mst-govtaxid', label: 'Cơ quan thuế', icon: 'building' },
          { to: '/master-catalog/mst-province', label: 'Tỉnh / Thành phố', icon: 'building' },
          { to: '/master-catalog/mst-district', label: 'Quận/Huyện', icon: 'building' },
          { to: '/master-catalog/mst-country', label: 'Quốc gia', icon: 'building' },
        ],
      },
      {
        key: 'mst-3',
        title: '3. Truyền nhận & Ký số',
        items: [
          { to: '/master-catalog/td400-esign', label: 'Ký số tờ khai', icon: 'shield' },
          { to: '/master-catalog/gth-items', label: 'Dữ liệu gửi tổng hợp', icon: 'layers' },
          { to: '/master-catalog/gth-logs', label: 'Nhật ký Cơ quan thuế', icon: 'chart' },
          { to: '/master-catalog/mst-customer-nnttype', label: 'Loại KH', icon: 'users' },
        ],
      },
      {
        key: 'mst-4',
        title: '4. Phân quyền & Danh sách màn hình',
        items: [
          { to: '/master-catalog/sys-group', label: 'Nhóm quyền', icon: 'shield' },
          { to: '/master-catalog/sys-user', label: 'Người dùng', icon: 'users' },
          { to: '/master-catalog/sys-access', label: 'Phân quyền', icon: 'key' },
          { to: '/master-catalog/sys-module', label: 'Phân hệ', icon: 'settings' },
          { to: '/master-catalog/mst-department', label: 'Phòng ban', icon: 'users' },
          { to: '/master-catalog/map-user-notify', label: 'TB User', icon: 'mail' },
          { to: '/screens-directory', label: `Danh sách màn hình`, icon: 'grid', count: TOTAL_MANIFEST_SCREENS },
        ],
      },
    ],
    items: [
      { to: '/master-catalog', label: 'Tổng hợp danh mục', icon: 'layers', count: 23, end: true },
      { to: '/master-catalog/nnt-cks', label: 'Chữ ký số (CKS)', icon: 'key' },
      { to: '/master-catalog/nnt-list', label: 'Danh sách NNT', icon: 'building' },
      { to: '/master-catalog/nnt-stop-service', label: 'Ngừng dịch vụ', icon: 'shield' },
      { to: '/master-catalog/nnt-admin', label: 'Quản trị Admin', icon: 'settings' },
      { to: '/master-catalog/td400-esign', label: 'Ký số tờ khai', icon: 'shield' },
      { to: '/master-catalog/gth-items', label: 'Dữ liệu gửi tổng hợp', icon: 'layers' },
      { to: '/master-catalog/gth-logs', label: 'Nhật ký Cơ quan thuế', icon: 'chart' },
      { to: '/master-catalog/mst-district', label: 'Quận/Huyện', icon: 'building' },
      { to: '/master-catalog/mst-govtaxid', label: 'Cơ quan thuế', icon: 'building' },
      { to: '/master-catalog/mst-province', label: 'Tỉnh / Thành phố', icon: 'building' },
      { to: '/master-catalog/mst-dealer', label: 'Đại lý', icon: 'building' },
      { to: '/master-catalog/mst-department', label: 'Phòng ban', icon: 'users' },
      { to: '/master-catalog/mst-country', label: 'Quốc gia', icon: 'building' },
      { to: '/master-catalog/mst-nnttype', label: 'Phân loại NNT', icon: 'building' },
      { to: '/master-catalog/mst-customer-nnttype', label: 'Loại KH', icon: 'users' },
      { to: '/master-catalog/invoice-temp-group', label: 'Nhóm mẫu hóa đơn', icon: 'layers' },
      { to: '/master-catalog/temp-invoice', label: 'Mẫu hóa đơn', icon: 'order' },
      { to: '/master-catalog/invoice-type', label: 'Loại hóa đơn', icon: 'order' },
      { to: '/master-catalog/sys-group', label: 'Nhóm quyền', icon: 'shield' },
      { to: '/master-catalog/sys-user', label: 'Người dùng', icon: 'users' },
      { to: '/master-catalog/sys-access', label: 'Phân quyền', icon: 'key' },
      { to: '/master-catalog/sys-module', label: 'Phân hệ', icon: 'settings' },
      { to: '/master-catalog/map-user-notify', label: 'TB User', icon: 'mail' },
      { to: '/screens-directory', label: `Danh sách màn hình`, icon: 'grid', count: TOTAL_MANIFEST_SCREENS },
    ],
  },
  {
    key: 'invoices',
    title: 'Hồ sơ thuế & Tờ khai',
    icon: 'order',
    tiers: [
      {
        key: 'inv-1',
        title: '1. Danh mục Người mua & Hàng hóa',
        items: [catItem('customers', 'users'), catItem('product-ids', 'warehouse'), catItem('invoice-types', 'order')].filter(Boolean),
      },
      {
        key: 'inv-2',
        title: '2. Mẫu hóa đơn & Thiết kế bảng',
        items: [
          { to: '/temp-invoices', label: 'Mẫu hóa đơn & Nhóm mẫu', icon: 'layers' },
          { to: '/invoice-cell-templates', label: 'Thiết kế bảng hóa đơn', icon: 'grid' },
          catItem('invoice-temp-groups', 'layers'),
          catItem('templates-mau-nvat', 'grid'),
        ].filter(Boolean),
      },
      {
        key: 'inv-3',
        title: '3. Lập & Phát hành hóa đơn',
        items: [{ to: '/invoices', label: 'Hóa đơn điện tử', icon: 'order' }],
      },
      {
        key: 'inv-4',
        title: '4. Điều chỉnh & Văn bản pháp lý',
        items: [{ to: '/legal-docs', label: 'Biên bản điều chỉnh / hủy & Quyết định', icon: 'order' }],
      },
    ],
    items: [
      { to: '/invoices', label: 'Hóa đơn điện tử', icon: 'order' },
      { to: '/legal-docs', label: 'Biên bản điều chỉnh / hủy & Quyết định', icon: 'order' },
      { to: '/temp-invoices', label: 'Mẫu hóa đơn & Nhóm mẫu', icon: 'layers' },
      { to: '/invoice-cell-templates', label: 'Thiết kế bảng hóa đơn', icon: 'grid' },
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
        title: '1. Cấp phát mạng lưới & Đầu vào',
        items: [
          { to: '/network-provisioning', label: 'Cấp phát mạng lưới & Đối tác', icon: 'layers' },
          catItem('input-invoices', 'order'),
          catItem('dms-invoices', 'warehouse'),
        ].filter(Boolean),
      },
      {
        key: 'tv-2',
        title: '2. Kiểm tra & Hàng đợi Cơ quan thuế',
        items: [{ to: '/hilo-inspector', label: 'Hàng đợi gửi/nhận Cơ quan thuế', icon: 'shield', end: true }],
      },
      {
        key: 'tv-3',
        title: '3. Thông điệp & Gửi tổng hợp',
        items: [catItem('td400', 'shield'), catItem('invoice-gth', 'layers')].filter(Boolean),
      },
      {
        key: 'tv-4',
        title: '4. Phản hồi lỗi & Nhật ký Cơ quan thuế',
        items: [
          { to: '/hilo-inspector?code=204', label: 'Xử lý lỗi phản hồi & gửi lại', icon: 'shield' },
          { to: '/webhook-dlq', label: 'Sổ Webhook & DLQ', icon: 'shield' },
          catItem('log-truyen-nhan', 'chart'),
        ].filter(Boolean),
      },
    ],
    items: [
      { to: '/hilo-inspector', label: 'Hàng đợi gửi/nhận Cơ quan thuế', icon: 'shield' },
      { to: '/webhook-dlq', label: 'Sổ Webhook & DLQ', icon: 'shield' },
      { to: '/network-provisioning', label: 'Cấp phát mạng lưới & Đối tác', icon: 'layers' },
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
        title: '1. Người nộp thuế & Chữ ký số',
        items: [{ to: '/nnts', label: 'Người nộp thuế & Chữ ký số', icon: 'key' }],
      },
      {
        key: 'cks-2',
        title: '2. Phân loại Đối tượng & Đại lý',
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
        title: '1. Báo cáo thuế & Sử dụng hóa đơn',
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
        title: '1. Người dùng & Phân quyền',
        items: [catItem('sys-users', 'users'), catItem('sys-groups', 'shield'), catItem('sys-modules', 'settings')].filter(Boolean),
      },
      {
        key: 'adm-2',
        title: '2. Địa bàn & Cơ quan thuế',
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


/** Chỉ các màn hình dạng bảng/báo cáo/chứng từ mới được hiển thị thanh Xuất Excel / PDF. */
const EXPORT_ROUTE_PREFIXES = [
  '/', '/invoices', '/nnts', '/temp-invoices', '/reports', '/master-catalog', '/catalog', '/legal-docs',
  '/recurring-billing', '/webhook-dlq', '/dlq-inspector', '/hilo-inspector', '/email-templates', '/file-manager',
]
function isExportRoute(pathname) {
  return EXPORT_ROUTE_PREFIXES.some(p => p === '/' ? pathname === '/' : (pathname === p || pathname.startsWith(`${p}/`)))
}

function matchItem(item, pathname) {
  if (item.end) return pathname === item.to
  return pathname === item.to || (item.to !== '/' && pathname.startsWith(item.to))
}

/**
 * Khung giao diện Enterprise ngang SkyCS (VinaSkyTopbar) + Subbar Xuất Excel/PDF theo ngữ cảnh màn hình + MiniSSO Session Modal.
 * @param {{ user: object, ssoInfo: object|null, onLogout: () => void }} props
 */
function Shell({ user, ssoInfo, onLogout }) {
  const { exportConfig } = useVinaPageExportContext()
  const [cmdOpen, setCmdOpen] = useState(false)
  const [sessionModalOpen, setSessionModalOpen] = useState(false)
  const [exportBusy, setExportBusy] = useState('')
  const loc = useLocation()
  const navigate = useNavigate()

  useEffect(() => {
    const onKeyDown = (e) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
        e.preventDefault()
        setCmdOpen(o => !o)
      } else if (e.key === 'Escape') {
        setCmdOpen(false)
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

  const paletteItems = useMemo(() => {
    const list = []
    for (const mod of MODULE_DEFS) {
      for (const it of mod.items) {
        list.push({ label: it.label, group: mod.title, path: it.to })
      }
    }
    return list
  }, [])

  const isNavLinkActive = (to, end) => {
    const curCode = new URLSearchParams(loc.search).get('code') || ''
    if (!to.includes('?')) {
      if (to === '/hilo-inspector' && loc.pathname === '/hilo-inspector' && curCode) return false
      return end ? loc.pathname === to : (loc.pathname === to || (to !== '/' && loc.pathname.startsWith(`${to}/`)))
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

  const skyGroups = useMemo(() => {
    return MODULE_DEFS.map(mod => {
      const seen = new Set()
      const merged = []
      const pushUnique = (it) => {
        if (!it || seen.has(it.to)) return
        seen.add(it.to)
        merged.push({
          id: `${mod.key}-${it.to}`,
          label: it.label,
          to: it.to,
          end: it.end,
          badge: it.count,
          active: isNavLinkActive(it.to, it.end),
        })
      }
      for (const it of mod.items) pushUnique(it)
      for (const tier of (mod.tiers || [])) {
        for (const it of (tier.items || [])) pushUnique(it)
      }
      return {
        id: mod.key,
        label: mod.title,
        items: merged,
      }
    })
  }, [loc.pathname, loc.search])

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

  const ssoAuthority = (ssoInfo?.ssoAuthority || ssoInfo?.authority || getCachedSsoAuthority() || '').replace(/\/+$/, '')
  const portalHref = ssoInfo?.portalUrl || `${ssoAuthority}/portal`
  const tenantBadge = user?.tenant || 'default'
  const displayName = user?.userName || user?.userCode || 'Người dùng'

  return (
    <div className="vsky-shell">
      <VinaRowDetailHost />
      <VinaSkyTopbar
        brandName="VinaTVAN"
        brandSub="HĐĐT"
        brandMark="TV"
        brandIcon={<FileCheck2 {...IC} />}
        onBrandClick={() => navigate('/')}
        groups={skyGroups}
        activePath={loc.pathname}
        onNavigate={(item) => { if (item?.to) navigate(item.to) }}
        showAppSwitcher={true}
        rightSlot={
          <>
            <button type="button" className="vc-tb-btn vtvan-cmd-btn" onClick={() => setCmdOpen(true)} title="Tìm nhanh chức năng (Ctrl+K)">
              <Search {...IC} />
              <span className="vtvan-top-label">Tìm nhanh</span>
              <span className="vtvan-kbd">Ctrl+K</span>
            </button>
            <VinaNotifBell />
            <VinaLanguageSwitcher />
            <button
              type="button"
              className="vc-tb-btn vtvan-user-btn"
              onClick={() => setSessionModalOpen(true)}
              title="Thông tin phiên đăng nhập MiniSSO"
            >
              <UserCircle2 {...IC} />
              <span className="vtvan-top-label">[{tenantBadge}] {displayName}</span>
            </button>
            <button type="button" className="vc-tb-btn vtvan-logout-btn" onClick={onLogout} title="Đăng xuất MiniSSO" aria-label="Đăng xuất">
              <LogOut {...IC} />
              <span className="vtvan-top-label">Đăng xuất</span>
            </button>
          </>
        }
      />

      <main className="vsky-main is-flush">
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
                <FileSpreadsheet size={15} strokeWidth={1.85} aria-hidden="true" />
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
                <Printer size={15} strokeWidth={1.85} aria-hidden="true" />
                <span>{exportBusy === 'pdf' ? 'Đang xuất...' : 'In / Tải PDF'}</span>
              </button>
            )}
            <span className="pill" title="Đơn vị & Tenant đang làm việc">
              <Building2 size={14} strokeWidth={1.85} aria-hidden="true" />
              <b>[{tenantBadge}] {displayName}</b> · MST {user?.mst || 'chưa có'}
            </span>
            <NavLink to="/lookup" className="btn ghost sm">Tra cứu hóa đơn</NavLink>
            <NavLink to="/invoices/new" className="btn sm">+ Lập Hóa đơn</NavLink>
          </div>
        </div>

        <div className="content-body">
          <Outlet />
        </div>
      </main>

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
                <LogOut size={16} strokeWidth={1.85} aria-hidden="true" /> Đăng xuất
              </button>
            </>
          }
        >
          <div className="dl">
            <div className="dl-item"><span className="k">Tenant</span><span className="v mono">{tenantBadge}</span></div>
            <div className="dl-item"><span className="k">Người dùng</span><span className="v">{displayName}</span></div>
            <div className="dl-item"><span className="k">Tài khoản / Email</span><span className="v">{user?.email || user?.userCode || '—'}</span></div>
            <div className="dl-item"><span className="k">MST làm việc</span><span className="v mono">{user?.mst || 'chưa có'}</span></div>
            <div className="dl-item"><span className="k">Vai trò</span><span className="v">{(user?.roles || ['Vận hành TVAN']).join(', ')}</span></div>
            <div className="dl-item">
              <span className="k">Cơ chế xác thực</span>
              <span className="v">{user?.sso ? 'MiniSSO OAuth2 / OIDC (vinacore-fleet-sso)' : 'Phiên cục bộ MiniTVAN'}</span>
            </div>
          </div>
          <div className="row" style={{ gap: 8, marginTop: 10 }}>
            <a className="btn ghost sm" href={portalHref} target="_blank" rel="noopener noreferrer">
              <ExternalLink size={15} strokeWidth={1.85} aria-hidden="true" /> Mở Cổng ứng dụng VinaCore
            </a>
            <a className="btn ghost sm" href={`${ssoAuthority}/privacy-consent`} target="_blank" rel="noopener noreferrer">
              Quản lý Quyền riêng tư trên MiniSSO
            </a>
          </div>
        </Modal>
      )}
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
    window.location.assign(`${base}?returnTo=${encodeURIComponent(window.location.pathname + window.location.search + window.location.hash)}`)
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
    } catch (err) { console.warn('[VinaCore]', err?.message || err); }
  }, [])

  const ssoRetrying = Boolean(
    ssoError &&
      (() => {
        try {
          return sessionStorage.getItem('vc_sso_retried') !== '1'
        } catch {
          return false
        }
      })()
  )

  useEffect(() => { if (session.authenticated) syncTvanMedia().catch(err => console.warn('[MiniTVAN] chưa đồng bộ được tệp đính kèm:', err?.message || err)) }, [session.authenticated])

  useEffect(() => {
    if (session.authenticated) {
      try { sessionStorage.removeItem('vc_sso_retried') } catch (err) { console.warn('[VinaCore]', err?.message || err); }
      return
    }
    if (isPublicRoute || !session.checked) return
    const base = session.ssoLoginUrl || '/api/auth/sso/login'
    const go = () =>
      window.location.assign(`${base}?returnTo=${encodeURIComponent(window.location.pathname + window.location.search + window.location.hash)}`)
    if (!ssoError) {
      go()
      return
    }
    try {
      if (sessionStorage.getItem('vc_sso_retried') !== '1') {
        const t = setTimeout(() => {
          try { sessionStorage.setItem('vc_sso_retried', '1') } catch (err) { console.warn('[VinaCore]', err?.message || err); }
          go()
        }, 1200)
        return () => clearTimeout(t)
      }
    } catch (err) { console.warn('[VinaCore]', err?.message || err); }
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
            mst: (prev?.mst === '' ? '' : prev?.mst) || '',
            roles: sso.roles?.length ? sso.roles : (prev?.roles || ['Vận hành TVAN']),
            sso: true,
          }
          try { localStorage.setItem('tvan_user', JSON.stringify(next)) } catch (err) { console.warn('[VinaCore]', err?.message || err); }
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
            mst: (prev?.mst === '' ? '' : prev?.mst) || '',
            roles: me.roles?.length ? me.roles : (prev?.roles || ['Vận hành TVAN']),
          }
          try { localStorage.setItem('tvan_user', JSON.stringify(next)) } catch (err) { console.warn('[VinaCore]', err?.message || err); }
          return next
        })
      } else if (sso && sso.authenticated === false && me && me.authenticated === false) {
        try { localStorage.removeItem('tvan_user') } catch (err) { console.warn('[VinaCore]', err?.message || err); }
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
    } catch (err) { console.warn('[VinaCore]', err?.message || err); }
    try { localStorage.removeItem('tvan_user') } catch (err) { console.warn('[VinaCore]', err?.message || err); }
    setUser(null)
    if (data?.ssoLogoutUrl) window.location.assign(data.ssoLogoutUrl)
    else setSession(s => ({ ...s, authenticated: false }))
  }

  if (isPublicRoute && !session.authenticated) {
    return (
      <VinaPageExportProvider>
        <div className="vsky-shell">
          <VinaRowDetailHost />
          <VinaSkyTopbar
            brandName="VinaTVAN"
            brandSub="Tra cứu HĐĐT"
            brandMark="TV"
            brandIcon={<FileCheck2 {...IC} />}
            groups={[]}
            showAppSwitcher={true}
            rightSlot={
              <>
                <VinaNotifBell />
                <VinaLanguageSwitcher />
                <button type="button" className="btn sm" onClick={startSsoLogin}>Đăng nhập MiniSSO</button>
              </>
            }
          />
          <main className="vsky-main">
            <LookupPage />
          </main>
        </div>
      </VinaPageExportProvider>
    )
  }

  if (!session.checked || (!session.authenticated && (!ssoError || ssoRetrying))) {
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
            Đăng nhập qua MiniSSO
          </button>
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
            <Route path="/invoices/new" element={<InvoiceDetailPage />} />
            <Route path="/invoices/:id" element={<InvoiceDetailPage />} />
            <Route path="/nnts" element={<NntsPage />} />
            <Route path="/nnts/:id" element={<NntDetailPage />} />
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
            <Route path="/recurring-billing" element={<RecurringInvoicesPage />} />
            <Route path="/webhook-dlq" element={<DlqInspectorPage />} />
            <Route path="/dlq-inspector" element={<DlqInspectorPage />} />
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
