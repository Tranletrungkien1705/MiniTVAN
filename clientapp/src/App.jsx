import React, { useMemo, useState } from 'react'
import { NavLink, Outlet, Route, Routes, useLocation } from 'react-router-dom'
import { CATALOG_REGISTRY } from './data/catalogRegistry'
import LoginPage from './pages/LoginPage'
import DashboardPage from './pages/DashboardPage'
import InvoicesPage from './pages/InvoicesPage'
import NntsPage from './pages/NntsPage'
import TempInvoicesPage from './pages/TempInvoicesPage'
import ServiceRegisterPage from './pages/ServiceRegisterPage'
import LookupPage from './pages/LookupPage'
import ReportsHubPage from './pages/ReportsHubPage'
import GenericModulePage from './pages/GenericModulePage'

const CORE_GROUPS = [
  {
    key: 'core',
    title: '1. Nghiệp vụ Cốt lõi T-VAN',
    items: [
      { to: '/', label: 'Tổng quan TVAN', end: true },
      { to: '/invoices', label: 'Hóa đơn ĐT (Đa dòng & CQT)' },
      { to: '/nnts', label: 'Người nộp thuế (Mst_NNT) & CKS' },
      { to: '/temp-invoices', label: 'Mẫu hóa đơn & Dải số' },
      { to: '/register-service', label: 'Đăng ký dịch vụ & Gói cước' },
      { to: '/lookup', label: 'Tra cứu Hóa đơn (Mã CQT)' },
      { to: '/reports', label: 'Trung tâm Báo cáo & CSV', count: 4 },
    ]
  }
]

function Shell({ user, onLogout }) {
  const [navQuery, setNavQuery] = useState('')
  const [openGroups, setOpenGroups] = useState({
    core: true,
    '2. Khách hàng, Hàng hóa & Mẫu': true,
    '3. Đầu vào, DMS & Truyền nhận CQT': true,
    '4. Danh mục Địa bàn & Đối tác': false,
    '5. Hệ thống, Phân quyền & Hỗ trợ': false,
  })
  const loc = useLocation()

  const dynamicGroups = useMemo(() => {
    const map = new Map()
    for (const m of CATALOG_REGISTRY) {
      if (!map.has(m.group)) map.set(m.group, [])
      map.get(m.group).push(m)
    }
    return Array.from(map.entries()).map(([title, items]) => ({
      key: title,
      title,
      items: items.map(m => ({ to: `/catalog/${m.id}`, label: m.title, sub: m.code }))
    }))
  }, [])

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
          <h1>🧾 MiniTVAN</h1>
          <span>React SPA</span>
        </div>
        <div className="sidebar-search">
          <input
            placeholder="Tìm nhanh phân hệ T-VAN..."
            value={navQuery}
            onChange={e => setNavQuery(e.target.value)}
          />
        </div>
        <nav className="sidebar-nav">
          {[...CORE_GROUPS, ...dynamicGroups].map(g => {
            const visible = filterItems(g.items)
            if (visible.length === 0) return null
            const isOpen = q ? true : Boolean(openGroups[g.key])
            return (
              <div key={g.key}>
                <div className="nav-group-title" onClick={() => toggleGroup(g.key)}>
                  <span>{g.title}</span>
                  <span>{isOpen ? '▾' : '▸'} {visible.length}</span>
                </div>
                {isOpen && visible.map(it => (
                  <NavLink key={it.to} to={it.to} end={it.end} className={({ isActive }) => `nav-link ${isActive ? 'active' : ''}`}>
                    <span style={{ overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>{it.label}</span>
                    {it.count !== undefined && <span className="cnt">{it.count}</span>}
                  </NavLink>
                ))}
              </div>
            )
          })}
        </nav>
        <div className="sidebar-footer">
          <a href="/Legacy">Chế độ Razor cũ</a>
          <button type="button" className="link-btn" onClick={onLogout}>Đăng xuất</button>
        </div>
      </aside>

      <div className="main-col">
        <header className="topbar">
          <div className="topbar-title">
            <span>Cổng Hóa đơn điện tử &amp; Truyền nhận dữ liệu T-VAN</span>
            <span className="pill">{loc.pathname}</span>
          </div>
          <div className="topbar-actions">
            <span className="muted" style={{ fontSize: 12.5 }}>👤 <b>{user?.userName || user?.userCode}</b> ({user?.mst || '0101243150'})</span>
            <NavLink to="/invoices" className="btn ghost sm">+ Lập Hóa đơn</NavLink>
            <NavLink to="/nnts" className="btn ghost sm">NNT &amp; CKS</NavLink>
            <NavLink to="/reports" className="btn sm">Báo cáo CSV</NavLink>
          </div>
        </header>
        <main className="content">
          <Outlet />
        </main>
      </div>
    </div>
  )
}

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
        <Route path="/register-service" element={<ServiceRegisterPage />} />
        <Route path="/lookup" element={<LookupPage />} />
        <Route path="/reports" element={<ReportsHubPage />} />
        <Route path="/catalog/:moduleId" element={<GenericModulePage />} />
        <Route path="*" element={<DashboardPage />} />
      </Route>
    </Routes>
  )
}
