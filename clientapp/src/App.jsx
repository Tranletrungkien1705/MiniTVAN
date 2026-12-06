/**
 * App.jsx — Khung điều hướng thương mại QInvoice TVAN Enterprise.
 * Tích hợp Sidebar phân nhóm với biểu tượng SVG, Topbar cố định kèm Breadcrumb,
 * và Hộp tìm nhanh toàn cục Ctrl+K (CommandPalette).
 */
import React, { useEffect, useMemo, useState } from 'react'
import { NavLink, Outlet, Route, Routes, useLocation, useNavigate } from 'react-router-dom'
import { CATALOG_REGISTRY } from './data/catalogRegistry'
import { CommandPalette, Icon } from './components/EnterprisePrimitives'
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

const CORE_GROUPS = [
  {
    key: 'core',
    title: '1. Nghiệp vụ Hóa đơn & T-VAN',
    icon: 'dashboard',
    items: [
      { to: '/', label: 'Tổng quan Điều hành', icon: 'dashboard', end: true },
      { to: '/invoices', label: 'Hóa đơn Điện tử (1VAT / NVAT)', icon: 'order' },
      { to: '/nnts', label: 'Người nộp thuế & Chữ ký số', icon: 'building' },
      { to: '/temp-invoices', label: 'Mẫu hóa đơn & Nhóm mẫu', icon: 'layers' },
      { to: '/invoice-cell-templates', label: 'Thiết kế Lưới & Cột Hóa đơn', icon: 'grid' },
      { to: '/register-service', label: 'Gói bản quyền, KM & VNPay', icon: 'finance' },
      { to: '/lookup', label: 'Tra cứu Hóa đơn Mã CQT', icon: 'qr' },
      { to: '/email-templates', label: 'Mẫu Email & Nhật ký gửi', icon: 'mail' },
      { to: '/file-manager', label: 'Kho Tài nguyên & Logo', icon: 'folder' },
      { to: '/reports', label: 'Trung tâm Báo cáo & Xuất CSV', icon: 'chart', count: 4 },
    ]
  }
]

const GROUP_ICONS = {
  '2. Khách hàng, Hàng hóa & Mẫu': 'warehouse',
  '3. Đầu vào, DMS & Truyền nhận CQT': 'shield',
  '4. Danh mục Địa bàn & Đối tác': 'building',
  '5. Hệ thống, Phân quyền & Hỗ trợ': 'settings',
}

/**
 * Khung giao diện chính bao gồm Sidebar, Topbar, Breadcrumb và Command Palette Ctrl+K.
 * @param {{ user: object, onLogout: () => void }} props
 */
function Shell({ user, onLogout }) {
  const [navQuery, setNavQuery] = useState('')
  const [cmdOpen, setCmdOpen] = useState(false)
  const [openGroups, setOpenGroups] = useState({
    core: true,
    '2. Khách hàng, Hàng hóa & Mẫu': true,
    '3. Đầu vào, DMS & Truyền nhận CQT': true,
    '4. Danh mục Địa bàn & Đối tác': false,
    '5. Hệ thống, Phân quyền & Hỗ trợ': false,
  })
  const loc = useLocation()
  const navigate = useNavigate()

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

  const dynamicGroups = useMemo(() => {
    const map = new Map()
    for (const m of CATALOG_REGISTRY) {
      if (!map.has(m.group)) map.set(m.group, [])
      map.get(m.group).push(m)
    }
    return Array.from(map.entries()).map(([title, items]) => ({
      key: title,
      title,
      icon: GROUP_ICONS[title] || 'layers',
      items: items.map(m => ({ to: `/catalog/${m.id}`, label: m.title, sub: m.code, icon: GROUP_ICONS[title] || 'layers' }))
    }))
  }, [])

  const allGroups = useMemo(() => [...CORE_GROUPS, ...dynamicGroups], [dynamicGroups])

  const paletteItems = useMemo(() => {
    const list = []
    for (const g of allGroups) {
      for (const it of g.items) {
        list.push({ label: it.label, group: g.title, path: it.to })
      }
    }
    return list
  }, [allGroups])

  const activeNav = useMemo(() => {
    for (const g of allGroups) {
      const hit = g.items.find(it => (it.end ? loc.pathname === it.to : loc.pathname.startsWith(it.to) && it.to !== '/'))
      if (hit) return { group: g.title, label: hit.label }
    }
    return { group: '1. Nghiệp vụ Hóa đơn & T-VAN', label: 'Tổng quan Điều hành' }
  }, [allGroups, loc.pathname])

  const q = navQuery.trim().toLowerCase()
  const filterItems = (items) => {
    if (!q) return items
    return items.filter(it =>
      it.label.toLowerCase().includes(q) ||
      (it.sub || '').toLowerCase().includes(q) ||
      it.to.toLowerCase().includes(q)
    )
  }

  const toggleGroup = (k) => setOpenGroups(p => ({ ...p, [k]: !p[k] }))

  return (
    <div className="app-shell">
      <aside className="sidebar">
        <div className="sidebar-brand">
          <div className="brand-mark">Q</div>
          <div className="brand-info">
            <div className="brand-title">QInvoice TVAN Enterprise</div>
            <div className="brand-sub">Cổng Hóa đơn Điện tử &amp; Thuế</div>
          </div>
        </div>
        <div className="sidebar-search">
          <input
            placeholder="Lọc danh mục chức năng..."
            value={navQuery}
            onChange={e => setNavQuery(e.target.value)}
          />
        </div>
        <nav className="sidebar-nav">
          {allGroups.map(g => {
            const visible = filterItems(g.items)
            if (visible.length === 0) return null
            const isOpen = q ? true : Boolean(openGroups[g.key])
            return (
              <div key={g.key} className="nav-group">
                <button type="button" className="nav-group-btn" onClick={() => toggleGroup(g.key)}>
                  <span>{g.title}</span>
                  <span>{isOpen ? '▾' : '▸'} {visible.length}</span>
                </button>
                {isOpen && visible.map(it => (
                  <NavLink key={it.to} to={it.to} end={it.end} className={({ isActive }) => `nav-link ${isActive ? 'active' : ''}`}>
                    <Icon name={it.icon || g.icon || 'order'} size={15} />
                    <span style={{ overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>{it.label}</span>
                    {it.count !== undefined && <span className="nav-badge">{it.count}</span>}
                  </NavLink>
                ))}
              </div>
            )
          })}
        </nav>
        <div className="sidebar-footer">
          <a href="/Legacy">Giao diện Cổ điển</a>
          <button type="button" className="link-btn" onClick={onLogout}>Đăng xuất</button>
        </div>
      </aside>

      <div className="main-area">
        <header className="topbar">
          <div className="topbar-left">
            <div className="breadcrumb">
              <span>{activeNav.group}</span>
              <span>/</span>
              <strong>{activeNav.label}</strong>
            </div>
          </div>
          <div className="topbar-right">
            <button type="button" className="cmd-trigger" onClick={() => setCmdOpen(true)}>
              <Icon name="search" size={14} />
              <span>Tìm nhanh chức năng...</span>
              <span className="kbd">Ctrl+K</span>
            </button>
            <span className="pill" title="Đơn vị đang làm việc">
              <Icon name="users" size={13} />
              <b>{user?.userName || user?.userCode}</b> · {user?.mst || '0101243150'}
            </span>
            <NavLink to="/invoices" className="btn ghost sm">+ Lập Hóa đơn</NavLink>
            <NavLink to="/reports" className="btn sm">Báo cáo</NavLink>
          </div>
        </header>
        <main className="content-body">
          <Outlet />
        </main>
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
 * Thành phần gốc điều phối định tuyến toàn bộ hệ thống QInvoice TVAN Enterprise.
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
