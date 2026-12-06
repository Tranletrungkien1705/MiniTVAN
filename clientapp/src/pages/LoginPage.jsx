import React, { useState } from 'react'
import { api } from '../api'
import { Flash } from '../components/UiKit'

export default function LoginPage({ onLoginSuccess }) {
  const [userCodeLogin, setUserCodeLogin] = useState('admin@dongdo.vn')
  const [passwordLogin, setPasswordLogin] = useState('123456')
  const [rememberMe, setRememberMe] = useState(true)
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)

  const handleSubmit = async (e) => {
    e.preventDefault()
    setLoading(true); setMsg(null)
    try {
      const res = await api.login({ userCodeLogin, passwordLogin, rememberMe })
      const user = {
        userCode: res.userCode || userCodeLogin,
        userName: res.userName || userCodeLogin,
        mst: res.mst || '0101243150',
      }
      localStorage.setItem('tvan_user', JSON.stringify(user))
      onLoginSuccess(user)
    } catch (err) {
      setMsg({ ok: false, text: err.message })
    } finally {
      setLoading(false)
    }
  }

  return (
    <div className="login-wrap">
      <div className="login-card">
        <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', marginBottom: 14 }}>
          <div>
            <h1 style={{ margin: 0, fontSize: 22, color: '#0f172a' }}>🧾 MiniTVAN</h1>
            <div className="muted" style={{ fontSize: 12.5 }}>Hệ thống Hóa đơn điện tử &amp; Truyền nhận T-VAN</div>
          </div>
          <span className="pill">React SPA</span>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <form onSubmit={handleSubmit}>
          <div style={{ marginBottom: 12 }}>
            <label>Tài khoản đăng nhập (UserCode)</label>
            <input
              name="userCodeLogin"
              value={userCodeLogin}
              onChange={e => setUserCodeLogin(e.target.value)}
              placeholder="admin@dongdo.vn"
              required
            />
          </div>
          <div style={{ marginBottom: 12 }}>
            <label>Mật khẩu</label>
            <input
              type="password"
              name="passwordLogin"
              value={passwordLogin}
              onChange={e => setPasswordLogin(e.target.value)}
              placeholder="••••••"
              required
            />
          </div>
          <div className="row" style={{ marginBottom: 16 }}>
            <label style={{ display: 'flex', alignItems: 'center', gap: 6, margin: 0, cursor: 'pointer' }}>
              <input type="checkbox" checked={rememberMe} onChange={e => setRememberMe(e.target.checked)} />
              Ghi nhớ đăng nhập
            </label>
            <div className="sp" />
            <span className="muted" style={{ fontSize: 11.5 }}>Demo: admin@dongdo.vn / 123456</span>
          </div>
          <button type="submit" className="btn" style={{ width: '100%', padding: '10px 14px' }} disabled={loading}>
            {loading ? 'Đang xác thực...' : 'Đăng nhập hệ thống'}
          </button>
        </form>

        <div style={{ marginTop: 16, paddingTop: 12, borderTop: '1px solid var(--border)', display: 'flex', justifyContent: 'space-between', fontSize: 12 }}>
          <a href="/Legacy" style={{ color: 'var(--primary)', textDecoration: 'none' }}>Giao diện Razor cũ</a>
          <a href="/Lookup" style={{ color: 'var(--muted)', textDecoration: 'none' }}>Tra cứu CQT công khai</a>
        </div>
      </div>
    </div>
  )
}
