/**
 * App.jsx — Khung điều hướng 2 tầng cho VinaTVAN Enterprise.
 * - Top Navbar (56px, #1d4ed8): Thương hiệu VinaTVAN, 6 tab phân hệ chính, Ctrl+K & Portal.
 * - Sub-Sidebar trắng có thể thu gọn: CHỈ hiển thị 4–9 màn hình thuộc phân hệ đang chọn.
 */
import React, { useEffect, useMemo, useState } from 'react'
import { Link, NavLink, Outlet, Route, Routes, useLocation, useNavigate } from 'react-router-dom'
import { api } from './api'
import { CATALOG_REGISTRY } from './data/catalogRegistry'
import { CommandPalette, Icon } from './components/EnterprisePrimitives'
import { ExportActions, Flash, Modal } from './components/UiKit'
import { VinaConsentCheckbox, VinaCopilotDrawer, submitVinaConsent } from './vinacore-ui/index.js'
import LoginPage from './pages/LoginPage'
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

function matchItem(item, pathname) {
  if (item.end) return pathname === item.to
  return pathname === item.to || (item.to !== '/' && pathname.startsWith(item.to))
}

/**
 * Khung giao diện 2 tầng VinaTVAN Enterprise: Topbar phân hệ + Sub-Sidebar thu gọn + Command Palette Ctrl+K.
 * @param {{ user: object, onLogout: () => void }} props
 */
function Shell({ user, onLogout }) {
  const [navQuery, setNavQuery] = useState('')
  const [cmdOpen, setCmdOpen] = useState(false)
  const [mobileNavOpen, setMobileNavOpen] = useState(false)
  const [showConsent, setShowConsent] = useState(false)
  const [consentName, setConsentName] = useState(user?.userName || 'Kế toán / Vận hành TVAN')
  const [consentEmail, setConsentEmail] = useState(user?.email || user?.userCode || 'admin@dongdo.vn')
  const [consentTier1, setConsentTier1] = useState(true)
  const [consentTier2, setConsentTier2] = useState(true)
  const [consentBusy, setConsentBusy] = useState(false)
  const [consentMsg, setConsentMsg] = useState(null)
  const [collapsed, setCollapsed] = useState(() => {
    try { return localStorage.getItem('minitvan_sidebar_collapsed') === '1' } catch { return false }
  })
  const loc = useLocation()
  const navigate = useNavigate()

  useEffect(() => {
    setMobileNavOpen(false)
  }, [loc.pathname])

  useEffect(() => {
    if (showConsent) {
      setConsentMsg(null)
      setConsentName(user?.userName || user?.userCode || 'Kế toán / Vận hành TVAN')
      const rawEmail = user?.email || user?.userCode || 'admin@dongdo.vn'
      setConsentEmail(rawEmail.includes('@') ? rawEmail : `${rawEmail}@minitvan.local`)
    }
  }, [showConsent, user])

  useEffect(() => {
    try { localStorage.setItem('minitvan_sidebar_collapsed', collapsed ? '1' : '0') } catch {}
  }, [collapsed])

  useEffect(() => {
    const onKeyDown = (e) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
        e.preventDefault()
        setCmdOpen(o => !o)
      } else if (e.key === 'Escape') {
        setCmdOpen(false)
        setMobileNavOpen(false)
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

  const q = navQuery.trim().toLowerCase()
  const visibleTiers = useMemo(() => {
    const rawTiers = activeModule.tiers || [{ key: activeModule.key, title: activeModule.title, items: activeModule.items }]
    return rawTiers
      .map(tier => ({
        ...tier,
        items: !q
          ? tier.items
          : tier.items.filter(it =>
              it.label.toLowerCase().includes(q) ||
              (it.sub || '').toLowerCase().includes(q) ||
              it.to.toLowerCase().includes(q)
            ),
      }))
      .filter(tier => tier.items.length > 0)
  }, [activeModule, q])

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

  const handleSelectTopTab = (mod) => {
    setNavQuery('')
    setMobileNavOpen(false)
    if (!mod.items.some(it => matchItem(it, loc.pathname))) {
      navigate(mod.items[0].to)
    }
  }

  const saveConsentModal = async (e) => {
    e.preventDefault()
    setConsentMsg(null)
    setConsentBusy(true)
    try {
      const saved = await submitVinaConsent('', {
        userId: user?.userCode || consentEmail.trim(),
        email: consentEmail.trim(),
        fullName: consentName.trim(),
        role: (user?.roles || [])[0] || 'Vận hành TVAN',
        systemCode: 'MiniTVAN',
        consentProfileAndLogin: consentTier1,
        consentPreferencesAndAiHistory: consentTier2,
      })
      setConsentMsg({ ok: true, text: `Đã lưu đồng thuận NĐ 13/2023 (phiên bản ${saved.policyVersion || '2026.1'}).` })
    } catch (err) {
      setConsentMsg({ ok: false, text: err.message })
    } finally {
      setConsentBusy(false)
    }
  }

  return (
    <div className="vtvan-shell">
      <header className="vtvan-topbar">
        <button
          type="button"
          className="vc-hamburger-btn"
          onClick={() => setMobileNavOpen(v => !v)}
          aria-label="Mở menu điều hướng"
          style={{ background: 'rgba(255,255,255,0.16)', color: '#fff', borderColor: 'rgba(255,255,255,0.28)' }}
        >
          ☰
        </button>
        <Link to="/" className="vtvan-brand" title="Trang chủ VinaTVAN" onClick={() => setMobileNavOpen(false)}>
          <div className="vtvan-brand-mark">V</div>
          <div>
            <div className="vtvan-brand-name">VinaTVAN</div>
            <div className="vtvan-brand-sub">Hóa đơn Điện tử TT78</div>
          </div>
        </Link>

        <nav className="vtvan-top-tabs" aria-label="Phân hệ chính">
          {MODULE_DEFS.map(mod => {
            const isActive = mod.key === activeModule.key
            return (
              <button
                key={mod.key}
                type="button"
                data-module={mod.key}
                className={`vtvan-top-tab ${isActive ? 'active' : ''}`}
                onClick={() => handleSelectTopTab(mod)}
              >
                <Icon name={mod.icon} size={15} />
                <span>{mod.title}</span>
              </button>
            )
          })}
        </nav>

        <div className="vtvan-top-right">
          <button type="button" className="vtvan-top-btn" onClick={() => setCmdOpen(true)} title="Tìm nhanh chức năng (Ctrl+K)">
            <Icon name="search" size={14} />
            <span>Tìm nhanh</span>
            <span className="vtvan-kbd">Ctrl+K</span>
          </button>
          <a
            className="vtvan-top-btn"
            href="https://minisso.onrender.com/portal"
            target="_blank"
            rel="noopener noreferrer"
            title="Cổng ứng dụng VinaCore Cloud"
          >
            <Icon name="external" size={14} />
            <span>Portal</span>
          </a>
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
        <aside className={`vtvan-sidebar ${collapsed ? 'collapsed' : ''} ${mobileNavOpen ? 'mobile-open' : ''}`} aria-label="Menu phân hệ">
          <div className="vtvan-sidebar-head">
            <span className="vtvan-sidebar-title" title={activeModule.title}>{activeModule.title}</span>
            <div style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
              <button
                type="button"
                className="vtvan-collapse-btn"
                onClick={() => setCollapsed(c => !c)}
                title={collapsed ? 'Mở rộng thanh bên' : 'Thu gọn thanh bên'}
                aria-label={collapsed ? 'Mở rộng thanh bên' : 'Thu gọn thanh bên'}
              >
                <Icon name={collapsed ? 'chevronRight' : 'chevronLeft'} size={15} />
              </button>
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
              placeholder="Lọc trong phân hệ..."
              value={navQuery}
              onChange={e => setNavQuery(e.target.value)}
            />
          </div>

          <nav className="vtvan-subnav">
            {visibleTiers.length === 0 && (
              <div className="muted center" style={{ padding: '14px 8px', fontSize: 12 }}>
                Không tìm thấy mục phù hợp.
              </div>
            )}
            {visibleTiers.map(tier => (
              <React.Fragment key={tier.key}>
                <div className="vtvan-subsec">
                  <span>{tier.title}</span>
                  <span>{tier.items.length}</span>
                </div>
                {tier.items.map(it => (
                  <NavLink
                    key={`${tier.key}-${it.to}`}
                    to={it.to}
                    end={it.end}
                    title={it.label}
                    onClick={() => setMobileNavOpen(false)}
                    className={({ isActive }) => `vtvan-sublink ${isSidebarLinkActive(it.to, isActive) ? 'active' : ''}`}
                  >
                    <Icon name={it.icon || activeModule.icon || 'order'} size={15} />
                    <span style={{ overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>{it.label}</span>
                    {it.count !== undefined && <span className="nav-badge">{it.count}</span>}
                  </NavLink>
                ))}
              </React.Fragment>
            ))}
          </nav>

          <div className="vtvan-sidebar-foot">
            <div className="vtvan-sidebar-foot-row">
              <span style={{ fontWeight: 600, color: 'var(--text)', overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>
                {user?.userName || user?.userCode}
              </span>
              <span className="mono" style={{ fontSize: 11 }}>{user?.mst || '0101243150'}</span>
            </div>
            <div className="vtvan-sidebar-foot-row">
              <button type="button" className="link-btn" onClick={() => { setShowConsent(true); setMobileNavOpen(false) }}>Quyền riêng tư NĐ 13/2023</button>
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
            </div>
            <div className="row">
              <span className="pill" title="Đơn vị đang làm việc">
                <Icon name="building" size={13} />
                <b>{user?.userName || user?.userCode}</b> · MST {user?.mst || '0101243150'}
              </span>
              <ExportActions
                onExcel={() => api.exportTvanExcel()}
                onPdf={() => api.exportTvanPdf('', { inline: true })}
              />
              <NavLink to="/hilo-inspector" className="btn ghost sm" title="Kiểm định XML TT78 2.1.0, chữ ký XAdES-BES & hàng đợi Hilo CQT">
                <Icon name="shield" size={14} /> XML TT78 / Hilo
              </NavLink>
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

      {showConsent && (
        <Modal
          title="Quyền riêng tư & Đồng thuận Dữ liệu (NĐ 13/2023)"
          onClose={() => setShowConsent(false)}
          footer={
            <>
              <button type="button" className="btn gray" onClick={() => setShowConsent(false)}>Đóng</button>
              <button type="submit" form="vtvan-consent-form" className="btn" disabled={consentBusy || !consentTier1}>
                {consentBusy ? 'Đang lưu...' : 'Lưu xác nhận'}
              </button>
            </>
          }
        >
          <form id="vtvan-consent-form" onSubmit={saveConsentModal}>
            {consentMsg && <Flash msg={consentMsg} onClose={() => setConsentMsg(null)} />}
            <div className="form-grid" style={{ marginBottom: 10 }}>
              <div><label>Họ và tên *</label><input value={consentName} onChange={e => setConsentName(e.target.value)} required /></div>
              <div><label>Email *</label><input type="email" value={consentEmail} onChange={e => setConsentEmail(e.target.value)} required /></div>
            </div>
            <VinaConsentCheckbox
              consentProfileAndLogin={consentTier1}
              consentPreferencesAndAiHistory={consentTier2}
              onChangeTier1={setConsentTier1}
              onChangeTier2={setConsentTier2}
              showError={!consentTier1}
            />
          </form>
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

  useEffect(() => {
    fetch('/api/v1/account/me', { credentials: 'include' })
      .then(r => (r.ok ? r.json() : null))
      .then(d => {
        if (!d) return
        if (d.authenticated) {
          setUser(prev => ({
            ...(prev || {}),
            userCode: d.userCode,
            userName: d.fullName || d.userCode,
            email: d.email || prev?.email || d.userCode,
            roles: d.roles || prev?.roles || ['Vận hành TVAN'],
          }))
        }
      })
      .catch(() => {})
  }, [])

  const handleLogout = () => {
    fetch('/api/v1/account/logout', { method: 'POST', credentials: 'include' }).catch(() => {})
    localStorage.removeItem('tvan_user')
    setUser(null)
  }

  return (
    <>
      {!user ? (
        <Routes>
          <Route
            path="/lookup"
            element={
              <div style={{ maxWidth: 1120, margin: '28px auto', padding: '0 20px' }}>
                <div style={{ marginBottom: 12, display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                  <Link to="/" className="btn ghost sm">← Về trang đăng nhập VinaTVAN</Link>
                </div>
                <LookupPage />
              </div>
            }
          />
          <Route path="*" element={<LoginPage onLoginSuccess={u => setUser(u)} />} />
        </Routes>
      ) : (
        <Routes>
          <Route element={<Shell user={user} onLogout={handleLogout} />}>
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
        roleLabel={user ? ((user.roles || []).join(', ') || 'Vận hành TVAN') : 'Guest (Đăng nhập để xem lỗi/retry)'}
        providerLabel="Gemini 3.5 Flash AI"
        welcomeMessage="Xin chào! Tôi là TvanCopilot — trợ lý Vận hành TVAN & Kế toán Thuế. Bạn có thể kiểm tra trạng thái truyền nhận Hilo CQT, liệt kê thông điệp lỗi 204, lấy link tải 4 mẫu văn bản pháp lý TT78 hoặc retry thông điệp lỗi (qua Thẻ Xác Nhận)."
        suggestedPrompts={[
          'Kiểm tra trạng thái truyền nhận Hilo CQT',
          'Liệt kê các thông điệp TVAN bị lỗi hoặc chờ retry',
          'Tạo link tải 4 mẫu biên bản và quyết định pháp lý TT78',
          'Retry gửi lại thông điệp đang chờ'
        ]}
      />
    </>
  )
}
