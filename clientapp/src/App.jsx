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
import { ExportActions } from './components/UiKit'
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

const MODULE_DEFS = [
  {
    key: 'overview',
    title: 'Tổng quan',
    icon: 'dashboard',
    items: [
      { to: '/', label: 'Tổng quan Điều hành', icon: 'dashboard', end: true },
      { to: '/lookup', label: 'Tra cứu Hóa đơn Mã CQT', icon: 'qr' },
      { to: '/register-service', label: 'Gói bản quyền, KM & VNPay', icon: 'finance' },
      catItem('promotions', 'layers'),
    ].filter(Boolean),
  },
  {
    key: 'invoices',
    title: 'Hồ sơ thuế & Tờ khai',
    icon: 'order',
    items: [
      { to: '/invoices', label: 'Hóa đơn Điện tử (1VAT / NVAT)', icon: 'order' },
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
    items: [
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
 * Khung giao diện 2 tầng eCore+ Enterprise: Topbar phân hệ + Sub-Sidebar thu gọn + Command Palette Ctrl+K.
 * @param {{ user: object, onLogout: () => void }} props
 */
function Shell({ user, onLogout }) {
  const [navQuery, setNavQuery] = useState('')
  const [cmdOpen, setCmdOpen] = useState(false)
  const [collapsed, setCollapsed] = useState(() => {
    try { return localStorage.getItem('minitvan_sidebar_collapsed') === '1' } catch { return false }
  })
  const loc = useLocation()
  const navigate = useNavigate()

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
  const visibleSubItems = useMemo(() => {
    if (!q) return activeModule.items
    return activeModule.items.filter(it =>
      it.label.toLowerCase().includes(q) ||
      (it.sub || '').toLowerCase().includes(q) ||
      it.to.toLowerCase().includes(q)
    )
  }, [activeModule, q])

  const handleSelectTopTab = (mod) => {
    setNavQuery('')
    if (!mod.items.some(it => matchItem(it, loc.pathname))) {
      navigate(mod.items[0].to)
    }
  }

  return (
    <div className="ecore-shell">
      <header className="ecore-topbar">
        <Link to="/" className="ecore-brand" title="Trang chủ VinaTVAN">
          <div className="ecore-brand-mark">V</div>
          <div>
            <div className="ecore-brand-name">VinaTVAN</div>
            <div className="ecore-brand-sub">Hóa đơn Điện tử TT78</div>
          </div>
        </Link>

        <nav className="ecore-top-tabs" aria-label="Phân hệ chính">
          {MODULE_DEFS.map(mod => {
            const isActive = mod.key === activeModule.key
            return (
              <button
                key={mod.key}
                type="button"
                data-module={mod.key}
                className={`ecore-top-tab ${isActive ? 'active' : ''}`}
                onClick={() => handleSelectTopTab(mod)}
              >
                <Icon name={mod.icon} size={15} />
                <span>{mod.title}</span>
              </button>
            )
          })}
        </nav>

        <div className="ecore-top-right">
          <button type="button" className="ecore-top-btn" onClick={() => setCmdOpen(true)} title="Tìm nhanh chức năng (Ctrl+K)">
            <Icon name="search" size={14} />
            <span>Tìm nhanh</span>
            <span className="ecore-kbd">Ctrl+K</span>
          </button>
          <a
            className="ecore-top-btn"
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

      <div className="ecore-body">
        <aside className={`ecore-sidebar ${collapsed ? 'collapsed' : ''}`} aria-label="Menu phân hệ">
          <div className="ecore-sidebar-head">
            <span className="ecore-sidebar-title" title={activeModule.title}>{activeModule.title}</span>
            <button
              type="button"
              className="ecore-collapse-btn"
              onClick={() => setCollapsed(c => !c)}
              title={collapsed ? 'Mở rộng thanh bên' : 'Thu gọn thanh bên'}
              aria-label={collapsed ? 'Mở rộng thanh bên' : 'Thu gọn thanh bên'}
            >
              <Icon name={collapsed ? 'chevronRight' : 'chevronLeft'} size={15} />
            </button>
          </div>

          <div className="ecore-sidebar-search">
            <input
              placeholder="Lọc trong phân hệ..."
              value={navQuery}
              onChange={e => setNavQuery(e.target.value)}
            />
          </div>

          <nav className="ecore-subnav">
            {visibleSubItems.length === 0 && (
              <div className="muted center" style={{ padding: '14px 8px', fontSize: 12 }}>
                Không tìm thấy mục phù hợp.
              </div>
            )}
            {visibleSubItems.map(it => (
              <NavLink
                key={it.to}
                to={it.to}
                end={it.end}
                title={it.label}
                className={({ isActive }) => `ecore-sublink ${isActive ? 'active' : ''}`}
              >
                <Icon name={it.icon || activeModule.icon || 'order'} size={15} />
                <span style={{ overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>{it.label}</span>
                {it.count !== undefined && <span className="nav-badge">{it.count}</span>}
              </NavLink>
            ))}
          </nav>

          <div className="ecore-sidebar-foot">
            <div className="ecore-sidebar-foot-row">
              <span style={{ fontWeight: 600, color: 'var(--text)', overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>
                {user?.userName || user?.userCode}
              </span>
              <span className="mono" style={{ fontSize: 11 }}>{user?.mst || '0101243150'}</span>
            </div>
            <div className="ecore-sidebar-foot-row">
              <a href="/Lookup" target="_blank" rel="noopener noreferrer">Tra cứu công khai</a>
              <button type="button" className="link-btn" onClick={onLogout}>Đăng xuất</button>
            </div>
          </div>
        </aside>

        <div className="ecore-main">
          <div className="ecore-subbar">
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

  const handleLogout = () => {
    localStorage.removeItem('tvan_user')
    setUser(null)
  }

  if (!user) {
    return <LoginPage onLoginSuccess={u => setUser(u)} />
  }

  return (
    <Routes>
      <Route element={<Shell user={user} onLogout={handleLogout} />}>
        <Route path="/" element={<DashboardPage />} />
        <Route path="/invoices" element={<InvoicesPage />} />
        <Route path="/nnts" element={<NntsPage />} />
        <Route path="/temp-invoices" element={<TempInvoicesPage />} />
        <Route path="/invoice-cell-templates" element={<InvoiceTemplatesBuilderPage />} />
        <Route path="/register-service" element={<ServiceRegisterPage />} />
        <Route path="/lookup" element={<LookupPage />} />
        <Route path="/email-templates" element={<EmailTemplatesPage />} />
        <Route path="/file-manager" element={<FileManagerPage />} />
        <Route path="/reports" element={<ReportsHubPage />} />
        <Route path="/catalog/:moduleId" element={<GenericModulePage />} />
        <Route path="*" element={<DashboardPage />} />
      </Route>
    </Routes>
  )
}
