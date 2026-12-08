/**
 * LoginPage.jsx — Đăng nhập & Đăng ký Tài khoản Cổng Hóa đơn Điện tử VinaTVAN (kèm NĐ 13/2023 Consent).
 */
import React, { useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../api'
import { Icon } from '../components/EnterprisePrimitives'
import { Flash } from '../components/UiKit'
import { VinaConsentCheckbox, submitVinaConsent } from '../vinacore-ui/index.js'

/**
 * Trang đăng nhập / đăng ký cổng hóa đơn điện tử VinaTVAN TT78.
 * @param {{ onLoginSuccess: (user: object) => void }} props
 */
export default function LoginPage({ onLoginSuccess }) {
  const [mode, setMode] = useState('login') // 'login' | 'register'
  const [userCodeLogin, setUserCodeLogin] = useState('admin@dongdo.vn')
  const [passwordLogin, setPasswordLogin] = useState('123456')
  const [rememberMe, setRememberMe] = useState(true)

  const [regEmail, setRegEmail] = useState('')
  const [regFullName, setRegFullName] = useState('')
  const [regPhone, setRegPhone] = useState('')
  const [regMst, setRegMst] = useState('0101243150')
  const [regRole, setRegRole] = useState('Vận hành TVAN')
  const [regPassword, setRegPassword] = useState('')

  const [tier1, setTier1] = useState(true)
  const [tier2, setTier2] = useState(true)
  const [consentErr, setConsentErr] = useState(false)
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)

  const handleLogin = async (e) => {
    e.preventDefault()
    if (!tier1) {
      setConsentErr(true)
      setMsg({ ok: false, text: 'Vui lòng xác nhận đồng ý lưu trữ thông tin cá nhân Mức 1 (NĐ 13/2023/NĐ-CP) trước khi tiếp tục.' })
      return
    }
    setConsentErr(false)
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
      await submitVinaConsent('', {
        userId: user.userCode,
        email: user.email.includes('@') ? user.email : `${user.userCode}@minitvan.local`,
        fullName: user.userName,
        role: user.roles[0] || 'Vận hành TVAN',
        systemCode: 'MiniTVAN',
        consentProfileAndLogin: tier1,
        consentPreferencesAndAiHistory: tier2,
      }).catch(() => {})
      localStorage.setItem('tvan_user', JSON.stringify(user))
      onLoginSuccess(user)
    } catch (err) {
      setMsg({ ok: false, text: err.message })
    } finally {
      setLoading(false)
    }
  }

  const handleRegister = async (e) => {
    e.preventDefault()
    if (!tier1) {
      setConsentErr(true)
      setMsg({ ok: false, text: 'Bạn cần tích đồng ý Mức 1 (NĐ 13/2023/NĐ-CP) để đăng ký tài khoản.' })
      return
    }
    setConsentErr(false)
    setLoading(true); setMsg(null)
    try {
      const resp = await fetch('/api/v1/account/register', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        credentials: 'include',
        body: JSON.stringify({
          userCode: regEmail.trim(),
          email: regEmail.trim(),
          fullName: regFullName.trim(),
          phone: regPhone.trim(),
          password: regPassword,
          mst: regMst.trim() || '0101243150',
          role: regRole,
          consentProfileAndLogin: tier1,
          consentPreferencesAndAiHistory: tier2,
        })
      })
      const data = await resp.json().catch(() => ({}))
      if (!resp.ok || !data.ok) {
        throw new Error(data.message || data.error || `Đăng ký thất bại (${resp.status})`)
      }
      const user = {
        userCode: data.userCode || regEmail.trim(),
        userName: data.userName || regFullName.trim(),
        email: data.email || regEmail.trim(),
        mst: data.mst || regMst.trim() || '0101243150',
        roles: data.roles || [regRole],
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
      <div className="login-card" style={{ maxWidth: 490 }}>
        <div style={{ display: 'flex', alignItems: 'center', gap: 12, marginBottom: 14 }}>
          <div className="brand-mark">V</div>
          <div style={{ flex: 1 }}>
            <h1 style={{ margin: 0, fontSize: 19, fontWeight: 800, color: '#0f172a' }}>VinaTVAN Enterprise</h1>
            <div className="muted" style={{ fontSize: 12.5 }}>Cổng Hóa đơn Điện tử &amp; Truyền nhận Thuế</div>
          </div>
          <span className="pill"><Icon name="shield" size={12} /> TT78/2021</span>
        </div>

        <div className="tabs" style={{ width: '100%', marginBottom: 14 }}>
          <button
            type="button"
            className={`tab-btn ${mode === 'login' ? 'active' : ''}`}
            style={{ flex: 1 }}
            onClick={() => { setMode('login'); setMsg(null); setConsentErr(false) }}
          >
            Đăng nhập
          </button>
          <button
            type="button"
            className={`tab-btn ${mode === 'register' ? 'active' : ''}`}
            style={{ flex: 1 }}
            onClick={() => { setMode('register'); setMsg(null); setConsentErr(false) }}
          >
            Đăng ký tài khoản
          </button>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        {mode === 'login' ? (
          <form onSubmit={handleLogin}>
            <div style={{ marginBottom: 10 }}>
              <label>Tài khoản đăng nhập</label>
              <input
                name="userCodeLogin"
                value={userCodeLogin}
                onChange={e => setUserCodeLogin(e.target.value)}
                placeholder="admin@dongdo.vn"
                required
              />
            </div>
            <div style={{ marginBottom: 10 }}>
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
            <div style={{ marginBottom: 10 }}>
              <VinaConsentCheckbox
                consentProfileAndLogin={tier1}
                consentPreferencesAndAiHistory={tier2}
                onChangeTier1={setTier1}
                onChangeTier2={setTier2}
                showError={consentErr}
              />
            </div>
            <div className="row" style={{ marginBottom: 12 }}>
              <label style={{ display: 'flex', alignItems: 'center', gap: 6, margin: 0, cursor: 'pointer' }}>
                <input type="checkbox" checked={rememberMe} onChange={e => setRememberMe(e.target.checked)} />
                Ghi nhớ đăng nhập
              </label>
              <div className="sp" />
              <div className="row" style={{ gap: 4 }}>
                <button type="button" className="btn xs ghost" onClick={() => { setUserCodeLogin('admin@dongdo.vn'); setPasswordLogin('123456') }}>Admin</button>
                <button type="button" className="btn xs ghost" onClick={() => { setUserCodeLogin('ketoan@dongdo.vn'); setPasswordLogin('123456') }}>Kế toán</button>
                <button type="button" className="btn xs ghost" onClick={() => { setUserCodeLogin('sales@dongdo.vn'); setPasswordLogin('123456') }}>Vận hành</button>
              </div>
            </div>
            <button type="submit" className="btn" style={{ width: '100%', padding: '10px 14px' }} disabled={loading || !tier1}>
              {loading ? 'Đang xác thực...' : 'Đăng nhập hệ thống'}
            </button>
          </form>
        ) : (
          <form onSubmit={handleRegister}>
            <div className="form-grid" style={{ marginBottom: 10 }}>
              <div>
                <label>Họ và tên *</label>
                <input value={regFullName} onChange={e => setRegFullName(e.target.value)} placeholder="Nguyễn Minh Thuế" required />
              </div>
              <div>
                <label>Email đăng nhập *</label>
                <input type="email" value={regEmail} onChange={e => setRegEmail(e.target.value)} placeholder="name@doanhnghiep.vn" required />
              </div>
              <div>
                <label>Số điện thoại</label>
                <input value={regPhone} onChange={e => setRegPhone(e.target.value)} placeholder="0901234567" />
              </div>
              <div>
                <label>Mã số thuế (MST)</label>
                <input value={regMst} onChange={e => setRegMst(e.target.value)} placeholder="0101243150" />
              </div>
              <div>
                <label>Vai trò nghiệp vụ</label>
                <select value={regRole} onChange={e => setRegRole(e.target.value)}>
                  <option value="Vận hành TVAN">Vận hành TVAN</option>
                  <option value="Kế toán thuế">Kế toán thuế</option>
                </select>
              </div>
              <div>
                <label>Mật khẩu (&ge; 6 ký tự) *</label>
                <input type="password" minLength={6} value={regPassword} onChange={e => setRegPassword(e.target.value)} placeholder="Tối thiểu 6 ký tự" required />
              </div>
            </div>
            <div style={{ marginBottom: 12 }}>
              <VinaConsentCheckbox
                consentProfileAndLogin={tier1}
                consentPreferencesAndAiHistory={tier2}
                onChangeTier1={setTier1}
                onChangeTier2={setTier2}
                showError={consentErr}
              />
            </div>
            <button type="submit" className="btn" style={{ width: '100%', padding: '10px 14px' }} disabled={loading || !tier1}>
              {loading ? 'Đang tạo tài khoản...' : 'Đăng ký tài khoản VinaTVAN'}
            </button>
          </form>
        )}

        <div style={{ marginTop: 14, paddingTop: 12, borderTop: '1px solid var(--border)', display: 'flex', justifyContent: 'space-between', fontSize: 12, flexWrap: 'wrap', gap: 8 }}>
          <Link to="/lookup" style={{ color: 'var(--brand)', textDecoration: 'none', fontWeight: 600 }}>Tra cứu Hóa đơn CQT</Link>
          <a href="https://minisso.onrender.com/customer" style={{ color: 'var(--muted)', textDecoration: 'none', fontWeight: 500 }}>Cổng Khách hàng</a>
        </div>
      </div>
    </div>
  )
}
