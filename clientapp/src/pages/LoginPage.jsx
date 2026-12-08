/**
 * LoginPage.jsx — Màn hình đăng nhập Cổng Hóa đơn Điện tử VinaTVAN.
 */
import React, { useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../api'
import { Icon } from '../components/EnterprisePrimitives'
import { Flash } from '../components/UiKit'

/**
 * Trang đăng nhập cổng hóa đơn điện tử VinaTVAN TT78.
 * @param {{ onLoginSuccess: (user: object) => void }} props
 */
export default function LoginPage({ onLoginSuccess }) {
  const [userCodeLogin, setUserCodeLogin] = useState('admin@dongdo.vn')
  const [passwordLogin, setPasswordLogin] = useState('')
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
        <div style={{ display: 'flex', alignItems: 'center', gap: 12, marginBottom: 18 }}>
          <div className="brand-mark">V</div>
          <div style={{ flex: 1 }}>
            <h1 style={{ margin: 0, fontSize: 19, fontWeight: 800, color: '#0f172a' }}>VinaTVAN Enterprise</h1>
            <div className="muted" style={{ fontSize: 12.5 }}>Cổng Hóa đơn Điện tử &amp; Truyền nhận Thuế</div>
          </div>
          <span className="pill"><Icon name="shield" size={12} /> TT78/2021</span>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <form onSubmit={handleSubmit}>
          <div style={{ marginBottom: 12 }}>
            <label>Tài khoản đăng nhập</label>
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
              placeholder="Nhập mật khẩu đăng nhập..."
              required
            />
          </div>
          <div className="row" style={{ marginBottom: 16 }}>
            <label style={{ display: 'flex', alignItems: 'center', gap: 6, margin: 0, cursor: 'pointer' }}>
              <input type="checkbox" checked={rememberMe} onChange={e => setRememberMe(e.target.checked)} />
              Ghi nhớ đăng nhập
            </label>
            <div className="sp" />
            <span className="muted" style={{ fontSize: 11.5 }}>Tài khoản mặc định: admin@dongdo.vn</span>
          </div>
          <button type="submit" className="btn" style={{ width: '100%', padding: '10px 14px' }} disabled={loading}>
            {loading ? 'Đang xác thực...' : 'Đăng nhập hệ thống'}
          </button>
        </form>

        <div style={{ marginTop: 16, paddingTop: 12, borderTop: '1px solid var(--border)', display: 'flex', justifyContent: 'space-between', fontSize: 12 }}>
          <Link to="/lookup" style={{ color: 'var(--brand)', textDecoration: 'none', fontWeight: 600 }}>Tra cứu Hóa đơn CQT</Link>
          <a href="https://minisso.onrender.com/customer" style={{ color: 'var(--muted)', textDecoration: 'none', fontWeight: 500 }}>Cổng Khách hàng</a>
        </div>
      </div>
    </div>
  )
}
