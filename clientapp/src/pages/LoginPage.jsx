/**
 * LoginPage.jsx — Cổng đăng nhập tập trung MiniSSO (OAuth2 / OIDC) + fallback nội bộ cho VinaTVAN Enterprise.
 * Tuân thủ NĐ 13/2023/NĐ-CP: Đồng thuận chỉ nằm trên trang Đăng ký tập trung, KHÔNG hiển thị trên màn hình Đăng nhập.
 */
import React, { useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../api'
import { Icon } from '../components/EnterprisePrimitives'
import { Flash } from '../components/UiKit'

/**
 * Trang đăng nhập cổng hóa đơn điện tử VinaTVAN TT78.
 * @param {{ onLoginSuccess: (user: object) => void, ssoInfo?: object }} props
 */
export default function LoginPage({ onLoginSuccess, ssoInfo }) {
  const [userCodeLogin, setUserCodeLogin] = useState('admin@dongdo.vn')
  const [passwordLogin, setPasswordLogin] = useState('123456')
  const [showPass, setShowPass] = useState(false)
  const [rememberMe, setRememberMe] = useState(true)
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)

  const ssoAuthority = (ssoInfo?.ssoAuthority || 'https://minisso.onrender.com').replace(/\/$/, '')
  const returnTo = typeof window !== 'undefined' ? `${window.location.pathname}${window.location.search}` || '/' : '/'
  const ssoLoginHref = `/api/auth/sso/login?returnTo=${encodeURIComponent(returnTo)}`
  const ssoRegisterHref = ssoInfo?.ssoRegisterUrl || `${ssoAuthority}/register`
  const ssoPortalHref = ssoInfo?.ssoPortalUrl || `${ssoAuthority}/portal`

  const handleLocalLogin = async (e) => {
    e.preventDefault()
    setLoading(true); setMsg(null)
    try {
      const res = await api.login({ userCodeLogin, passwordLogin, rememberMe })
      const user = {
        userCode: res.userCode || userCodeLogin,
        userName: res.userName || userCodeLogin,
        email: res.email || res.userCode || userCodeLogin,
        mst: res.mst || '0101243150',
        roles: res.roles || ['Vận hành TVAN'],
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
      <div className="login-card" style={{ maxWidth: 460 }}>
        <div style={{ display: 'flex', alignItems: 'center', gap: 12, marginBottom: 14 }}>
          <div className="brand-mark">V</div>
          <div style={{ flex: 1 }}>
            <h1 style={{ margin: 0, fontSize: 19, fontWeight: 800, color: '#0f172a' }}>VinaTVAN Enterprise</h1>
            <div className="muted" style={{ fontSize: 12.5 }}>Cổng Hóa đơn Điện tử &amp; Truyền nhận Thuế</div>
          </div>
          <span className="pill"><Icon name="shield" size={12} /> TT78/2021</span>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <div style={{ display: 'flex', flexDirection: 'column', gap: 10, marginTop: 10 }}>
          <a
            href={ssoLoginHref}
            className="btn"
            style={{ width: '100%', padding: '11px 14px', justifyContent: 'center', fontWeight: 700, textDecoration: 'none' }}
          >
            Đăng nhập tập trung qua MiniSSO
          </a>

          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 8, flexWrap: 'wrap', fontSize: 12.5 }}>
            <a href={ssoRegisterHref} target="_blank" rel="noreferrer" style={{ color: 'var(--brand)', fontWeight: 600 }}>
              Đăng ký tài khoản mới →
            </a>
            <a href={ssoPortalHref} className="muted" style={{ textDecoration: 'none' }}>
              ← Cổng Ứng dụng VinaCore
            </a>
          </div>
        </div>

        <details style={{ marginTop: 16, paddingTop: 12, borderTop: '1px solid var(--border)' }}>
          <summary className="muted" style={{ cursor: 'pointer', fontSize: 12.5, fontWeight: 600 }}>
            Đăng nhập nội bộ (Tài khoản cục bộ VinaTVAN)
          </summary>

          <form onSubmit={handleLocalLogin} style={{ marginTop: 12 }}>
            <div style={{ marginBottom: 10 }}>
              <label htmlFor="tvan-login-user">Tài khoản đăng nhập</label>
              <input
                id="tvan-login-user"
                name="userCodeLogin"
                value={userCodeLogin}
                onChange={e => setUserCodeLogin(e.target.value)}
                placeholder="admin@dongdo.vn"
                required
              />
            </div>
            <div style={{ marginBottom: 10 }}>
              <label htmlFor="tvan-login-pass">Mật khẩu</label>
              <div style={{ position: 'relative' }}>
                <input
                  id="tvan-login-pass"
                  name="passwordLogin"
                  type={showPass ? 'text' : 'password'}
                  value={passwordLogin}
                  onChange={e => setPasswordLogin(e.target.value)}
                  placeholder="123456"
                  required
                  style={{ paddingRight: 40 }}
                />
                <button
                  type="button"
                  onClick={() => setShowPass(s => !s)}
                  title={showPass ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'}
                  aria-label={showPass ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'}
                  style={{ position: 'absolute', right: 6, top: '50%', transform: 'translateY(-50%)', border: 0, background: 'none', cursor: 'pointer', fontSize: 16, lineHeight: 1 }}
                >
                  {showPass ? '🙈' : '👁'}
                </button>
              </div>
            </div>
            <label style={{ display: 'flex', alignItems: 'center', gap: 8, marginBottom: 12, fontWeight: 400, cursor: 'pointer' }}>
              <input
                type="checkbox"
                checked={rememberMe}
                onChange={e => setRememberMe(e.target.checked)}
                style={{ width: 'auto', minHeight: 'auto' }}
              />
              <span>Ghi nhớ phiên đăng nhập 14 ngày</span>
            </label>
            <button type="submit" className="btn ghost" style={{ width: '100%', padding: '9px 14px' }} disabled={loading}>
              {loading ? 'Đang xác thực...' : 'Đăng nhập nội bộ'}
            </button>
          </form>

          <div style={{ marginTop: 12 }}>
            <div className="muted" style={{ fontSize: 11.5, marginBottom: 6 }}>Tài khoản mẫu:</div>
            <div style={{ display: 'flex', flexWrap: 'wrap', gap: 6 }}>
              <button
                type="button"
                className="btn gray xs"
                onClick={() => { setUserCodeLogin('admin@dongdo.vn'); setPasswordLogin('123456') }}
              >
                Admin Đông Đô
              </button>
              <button
                type="button"
                className="btn gray xs"
                onClick={() => { setUserCodeLogin('ketoan@dongdo.vn'); setPasswordLogin('123456') }}
              >
                Kế toán Thuế
              </button>
              <Link to="/lookup" className="btn gray xs" style={{ textDecoration: 'none' }}>
                Tra cứu HĐ (Không cần ĐN)
              </Link>
            </div>
          </div>
        </details>
      </div>
    </div>
  )
}
