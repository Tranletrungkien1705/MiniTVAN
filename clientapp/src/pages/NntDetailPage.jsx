/**
 * NntDetailPage.jsx — Không gian làm việc toàn trang (Full-Page Workspace) cho Hồ sơ Người nộp thuế (Mst_NNT — 55 trường).
 * - Thay thế hoàn toàn NntDetailModal + sub-modal pickedSub lồng nhau (0 nested modals).
 * - 5 Tab: 1. Hồ sơ Pháp lý NNT (55 trường) | 2. Chứng thư số (CKS) | 3. Gói cước & License | 4. Hóa đơn đã phát hành | 5. Lịch sử đăng ký CQT.
 */
import React, { useEffect, useState } from 'react'
import { Link, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import {
  api,
  fmtDate,
  fmtDateTime,
  fmtMoney,
  fmtNum,
  ISTATUS,
} from '../api'
import { Flash, PickerField, StatusBadge } from '../components/UiKit'

function toDateInput(v) {
  if (!v) return ''
  return String(v).slice(0, 10)
}

export default function NntDetailPage() {
  const { id } = useParams()
  const nntId = Number(id)
  const navigate = useNavigate()
  const [searchParams, setSearchParams] = useSearchParams()
  const validTabs = ['profile', 'cks', 'license', 'invoices', 'history']
  const tabParam = searchParams.get('tab') || 'profile'
  const activeTab = validTabs.includes(tabParam) ? tabParam : 'profile'

  const setActiveTab = (t) => {
    const next = new URLSearchParams(searchParams)
    next.set('tab', t)
    setSearchParams(next, { replace: true })
  }

  const [nnt, setNnt] = useState(null)
  const [form, setForm] = useState({})
  const [cksList, setCksList] = useState([])
  const [selectedCksId, setSelectedCksId] = useState(null)
  const [newCks, setNewCks] = useState({
    caNumber: '',
    caOrg: 'VNPT-CA',
    subject: '',
    caEffDTimeUtcStart: '2026-01-01',
    caEffDTimeUtcEnd: '2028-01-01',
    ctsPath: '',
  })
  const [licenseInfo, setLicenseInfo] = useState(null)
  const [orders, setOrders] = useState([])
  const [invoices, setInvoices] = useState([])
  const [histRegs, setHistRegs] = useState([])
  const [stops, setStops] = useState([])
  const [stopReq, setStopReq] = useState({ serviceStopReason: '1', serviceStopDetails: '' })
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [msg, setMsg] = useState(null)

  const flash = (ok, text) => {
    setMsg({ ok, text })
    if (ok) setTimeout(() => setMsg(null), 5000)
  }

  const loadAll = async () => {
    setLoading(true)
    try {
      const detail = await api.nntGet(nntId)
      setNnt(detail)
      setForm({
        ...detail,
        dateOfBirth: toDateInput(detail.dateOfBirth),
        issueDate: toDateInput(detail.issueDate),
        caEffDTimeUtcStart: toDateInput(detail.caEffDTimeUtcStart),
        caEffDTimeUtcEnd: toDateInput(detail.caEffDTimeUtcEnd),
      })

      const [cksRes, licRes, ordRes, invRes, histRes, stopRes] = await Promise.all([
        api.nntCksList(nntId).catch(() => ({ items: [] })),
        api.dashboardLicense(detail.mst).catch(() => null),
        api.packageOrders(detail.mst).catch(() => ({ items: [] })),
        api.invoicesSearch({ mst: detail.mst, page: 1, pageSize: 50 }).catch(() => ({ items: [] })),
        api.histRegisters({ mst: detail.mst, page: 1, pageSize: 30 }).catch(() => ({ items: [] })),
        api.stopServiceList(detail.mst).catch(() => ({ items: [] })),
      ])

      setCksList(cksRes.items || [])
      setLicenseInfo(licRes)
      setOrders(ordRes.items || [])
      setInvoices(invRes.items || [])
      setHistRegs(histRes.items || [])
      setStops(stopRes.items || [])
    } catch (e) {
      setMsg({ ok: false, text: e.message })
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => {
    if (nntId > 0) loadAll()
  }, [nntId])

  const saveProfile = async (e) => {
    e.preventDefault()
    if (!form.name?.trim()) return flash(false, 'Tên đơn vị không được để trống.')
    setSaving(true); setMsg(null)
    try {
      const payload = {
        ...form,
        dateOfBirth: form.dateOfBirth || null,
        issueDate: form.issueDate || null,
      }
      const r = await api.updateNntProfile(nntId, payload)
      flash(true, r.msg || 'Đã cập nhật hồ sơ NNT thành công!')
      await loadAll()
    } catch (ex) {
      flash(false, ex.message)
    } finally {
      setSaving(false)
    }
  }

  const doRegisterTct = async () => {
    setSaving(true); setMsg(null)
    try {
      const r = await api.registerNnt(nntId)
      flash(true, r.msg || 'Đã đăng ký sử dụng hóa đơn điện tử với TCT!')
      await loadAll()
    } catch (ex) {
      flash(false, ex.message)
    } finally {
      setSaving(false)
    }
  }

  const doToggleLock = async () => {
    const isCurrentlyActive = (nnt?.flagActive || '1') === '1'
    setSaving(true); setMsg(null)
    try {
      const r = await api.lockNnt(nntId, isCurrentlyActive)
      flash(true, r.msg || (isCurrentlyActive ? 'Đã khóa NNT.' : 'Đã mở khóa NNT.'))
      await loadAll()
    } catch (ex) {
      flash(false, ex.message)
    } finally {
      setSaving(false)
    }
  }

  const addCks = async (e) => {
    e.preventDefault(); setMsg(null)
    try {
      const r = await api.nntCksAdd(nntId, newCks)
      flash(true, r.msg || 'Đã thêm chứng thư số mới.')
      setNewCks({ caNumber: '', caOrg: 'VNPT-CA', subject: '', caEffDTimeUtcStart: '2026-01-01', caEffDTimeUtcEnd: '2028-01-01', ctsPath: '' })
      const c = await api.nntCksList(nntId)
      setCksList(c.items || [])
    } catch (ex) {
      flash(false, ex.message)
    }
  }

  const toggleCksActive = async (c) => {
    try {
      const nextFlag = c.flagActive === '1' ? '0' : '1'
      const r = await api.nntCksUpdate(nntId, c.id, { ...c, flagActive: nextFlag })
      flash(true, r.msg || 'Đã cập nhật trạng thái chứng thư số.')
      const list = await api.nntCksList(nntId)
      setCksList(list.items || [])
    } catch (ex) {
      flash(false, ex.message)
    }
  }

  const delCks = async (cksId) => {
    try {
      const r = await api.nntCksDelete(nntId, cksId)
      flash(true, r.msg || 'Đã xóa chứng thư số.')
      if (selectedCksId === cksId) setSelectedCksId(null)
      const list = await api.nntCksList(nntId)
      setCksList(list.items || [])
    } catch (ex) {
      flash(false, ex.message)
    }
  }

  const submitStop = async (e) => {
    e.preventDefault(); setMsg(null)
    try {
      const r = await api.stopServiceCreate({ mst: nnt.mst, ...stopReq })
      flash(true, r.msg || 'Đã gửi yêu cầu ngừng dịch vụ.')
      setStopReq({ serviceStopReason: '1', serviceStopDetails: '' })
      const s = await api.stopServiceList(nnt.mst)
      setStops(s.items || [])
    } catch (ex) {
      flash(false, ex.message)
    }
  }

  if (loading && !nnt) {
    return (
      <div className="card">
        <div className="row" style={{ marginBottom: 12 }}>
          <Link to="/nnts" className="btn ghost sm">← Quay lại danh sách NNT</Link>
        </div>
        <div className="muted" style={{ padding: 24, textAlign: 'center' }}>Đang tải hồ sơ Người nộp thuế #{nntId}...</div>
      </div>
    )
  }

  if (!nnt) {
    return (
      <div className="card">
        <Flash msg={msg || { ok: false, text: `Không tìm thấy Người nộp thuế #${nntId}.` }} />
        <Link to="/nnts" className="btn sm">← Quay lại danh sách NNT</Link>
      </div>
    )
  }

  const activeCksCount = cksList.filter(c => c.flagActive === '1').length
  const lic = licenseInfo?.license
  const remainLic = licenseInfo?.totalQtyRemain ?? lic?.qty ?? 0
  const totalLic = lic?.totalQty ?? nnt.qtyLicense ?? 0
  const selectedCks = cksList.find(c => c.id === selectedCksId) || null

  return (
    <div>
      {/* Header & Action Bar */}
      <div className="card">
        <div className="card-header" style={{ marginBottom: 12 }}>
          <div>
            <div className="row" style={{ gap: 8, marginBottom: 6 }}>
              <Link to="/nnts" className="btn ghost sm">← Quay lại danh sách</Link>
              <span className="muted">/</span>
              <span className="muted">Người nộp thuế &amp; Chữ ký số</span>
              <span className="muted">/</span>
              <b className="mono">{nnt.mst}</b>
            </div>
            <div className="row" style={{ gap: 10, alignItems: 'center' }}>
              <h2 className="card-title">{nnt.name}</h2>
              <StatusBadge value={nnt.regStatus} textOverride={nnt.regStatusText} cssOverride={nnt.regStatusCss} />
              <StatusBadge value={nnt.flagActive || '1'} />
            </div>
            <div className="muted mono" style={{ marginTop: 4 }}>
              MST: {nnt.mst} · Tỉnh/TP: {nnt.provinceCode || '—'} · CQT: {nnt.govTaxId || '—'} · Đại lý: {nnt.dlCode || '—'}
            </div>
          </div>

          <div className="row">
            <Link to={`/invoices/new?mst=${encodeURIComponent(nnt.mst)}`} className="btn sm">
              + Lập Hóa đơn cho NNT này
            </Link>
            {nnt.regStatus !== 2 && (
              <button type="button" className="btn success sm" disabled={saving} onClick={doRegisterTct}>
                Đăng ký sử dụng TCT
              </button>
            )}
            <button type="button" className="btn ghost sm" disabled={saving} onClick={doToggleLock}>
              {(nnt.flagActive || '1') === '1' ? 'Tạm khóa NNT' : 'Mở khóa NNT'}
            </button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        {/* 4 KPI Cards */}
        <div className="kpi-grid" style={{ marginBottom: 14 }}>
          <div className="kpi" style={{ cursor: 'default' }}>
            <div className="kpi-label">Trạng thái Đăng ký TCT</div>
            <div className="kpi-val" style={{ fontSize: 17 }}>{nnt.regStatusText || 'Chưa đăng ký'}</div>
            <div className="kpi-sub"><span>Ngày ĐK: {fmtDate(nnt.registeredAt)}</span><span>{nnt.tctStatus || nnt.registerStatus || '—'}</span></div>
          </div>
          <div className="kpi" style={{ cursor: 'default' }}>
            <div className="kpi-label">Chứng thư số (CKS)</div>
            <div className="kpi-val">{activeCksCount} / {cksList.length}</div>
            <div className="kpi-sub mono"><span>{nnt.caNumber || cksList[0]?.caNumber || 'Chưa gắn CKS'}</span></div>
          </div>
          <div className="kpi" style={{ cursor: 'default', borderColor: 'var(--brand-border)', background: 'var(--brand-soft)' }}>
            <div className="kpi-label" style={{ color: 'var(--brand)' }}>Hạn mức License còn lại</div>
            <div className="kpi-val" style={{ color: 'var(--brand)' }}>{fmtNum(remainLic)}</div>
            <div className="kpi-sub"><span>Tổng cấp: {fmtNum(totalLic)}</span><span>Gói: {nnt.packageCode || '—'}</span></div>
          </div>
          <div className="kpi" style={{ cursor: 'default' }}>
            <div className="kpi-label">Hóa đơn đã phát hành</div>
            <div className="kpi-val">{fmtNum(invoices.length)}</div>
            <div className="kpi-sub"><span>{orders.length} đơn gói cước</span><span>{histRegs.length} tờ khai 01/ĐKTĐ</span></div>
          </div>
        </div>

        {/* 5 Tabs */}
        <div className="tabs" role="tablist" style={{ marginBottom: 0 }}>
          <button type="button" role="tab" aria-selected={activeTab === 'profile'} className={`tab-btn ${activeTab === 'profile' ? 'active' : ''}`} onClick={() => setActiveTab('profile')}>
            1. Hồ sơ Pháp lý NNT (55 trường)
          </button>
          <button type="button" role="tab" aria-selected={activeTab === 'cks'} className={`tab-btn ${activeTab === 'cks' ? 'active' : ''}`} onClick={() => setActiveTab('cks')}>
            2. Chứng thư số ({cksList.length})
          </button>
          <button type="button" role="tab" aria-selected={activeTab === 'license'} className={`tab-btn ${activeTab === 'license' ? 'active' : ''}`} onClick={() => setActiveTab('license')}>
            3. Gói cước &amp; License ({orders.length})
          </button>
          <button type="button" role="tab" aria-selected={activeTab === 'invoices'} className={`tab-btn ${activeTab === 'invoices' ? 'active' : ''}`} onClick={() => setActiveTab('invoices')}>
            4. Hóa đơn đã phát hành ({invoices.length})
          </button>
          <button type="button" role="tab" aria-selected={activeTab === 'history'} className={`tab-btn ${activeTab === 'history' ? 'active' : ''}`} onClick={() => setActiveTab('history')}>
            5. Lịch sử đăng ký CQT ({histRegs.length + stops.length})
          </button>
        </div>
      </div>

      {/* TAB 1: Hồ sơ Pháp lý NNT (55 trường) */}
      {activeTab === 'profile' && (
        <form onSubmit={saveProfile}>
          <div className="card">
            <div className="section-h" style={{ marginTop: 0 }}>A. Định danh Pháp lý &amp; Giấy phép Kinh doanh</div>
            <div className="form-grid">
              <div><label>Mã số thuế (MST — khóa định danh)</label><input className="mono" value={form.mst || ''} readOnly /></div>
              <div><label>Tên đầy đủ NNT *</label><input value={form.name || ''} onChange={e => setForm({ ...form, name: e.target.value })} required /></div>
              <div><label>Tên viết tắt (ShortName)</label><input value={form.shortName || ''} onChange={e => setForm({ ...form, shortName: e.target.value })} /></div>
              <div><label>Tên giao dịch (TradeName)</label><input value={form.tradeName || ''} onChange={e => setForm({ ...form, tradeName: e.target.value })} /></div>
              <div><label>MST đơn vị trực thuộc (MSTParent)</label><input className="mono" value={form.mstParent || ''} onChange={e => setForm({ ...form, mstParent: e.target.value })} /></div>
              <div><label>Loại NNT (NNTType)</label><input value={form.nntType || ''} onChange={e => setForm({ ...form, nntType: e.target.value })} /></div>
              <div><label>Số Giấy phép KD (BusinessRegNo)</label><input value={form.businessRegNo || ''} onChange={e => setForm({ ...form, businessRegNo: e.target.value })} /></div>
              <div><label>Số GCN ĐKKD (CertificateNo)</label><input value={form.certificateNo || ''} onChange={e => setForm({ ...form, certificateNo: e.target.value })} /></div>
              <div><label>Ngày cấp ĐKKD (IssueDate)</label><input type="date" value={form.issueDate || ''} onChange={e => setForm({ ...form, issueDate: e.target.value })} /></div>
              <div><label>Nơi cấp ĐKKD (IssueBy)</label><input value={form.issueBy || ''} onChange={e => setForm({ ...form, issueBy: e.target.value })} /></div>
              <div><label>Loại hình tổ chức (BizType)</label><input value={form.bizType || ''} onChange={e => setForm({ ...form, bizType: e.target.value })} /></div>
              <div><label>Lĩnh vực hoạt động (BizFieldCode)</label><input value={form.bizFieldCode || ''} onChange={e => setForm({ ...form, bizFieldCode: e.target.value })} /></div>
              <div><label>Quy mô tổ chức (BizSizeCode)</label><input value={form.bizSizeCode || ''} onChange={e => setForm({ ...form, bizSizeCode: e.target.value })} /></div>
              <div>
                <label>Trạng thái hoạt động (FlagActive)</label>
                <select value={form.flagActive || '1'} onChange={e => setForm({ ...form, flagActive: e.target.value })}>
                  <option value="1">1 — Đang hoạt động</option>
                  <option value="0">0 — Ngưng hoạt động</option>
                </select>
              </div>
            </div>

            <div className="section-h">B. Địa chỉ Trụ sở, Địa bàn &amp; Cơ quan Thuế quản lý</div>
            <div className="form-grid">
              <div style={{ gridColumn: 'span 2' }}><label>Địa chỉ trụ sở (NNTAddress)</label><input value={form.address || ''} onChange={e => setForm({ ...form, address: e.target.value })} /></div>
              <PickerField label="Tỉnh / Thành phố (ProvinceCode)" type="province" value={form.provinceCode || ''} onChange={v => setForm({ ...form, provinceCode: v })} />
              <PickerField label="Quận / Huyện (DistrictCode)" type="district" value={form.districtCode || ''} onChange={v => setForm({ ...form, districtCode: v })} />
              <div><label>Mã Phường / Xã (WardCode)</label><input value={form.wardCode || ''} onChange={e => setForm({ ...form, wardCode: e.target.value })} /></div>
              <PickerField label="Cơ quan thuế (GovTaxID)" type="govTaxId" value={form.govTaxId || ''} onChange={v => setForm({ ...form, govTaxId: v })} />
              <PickerField label="Mã Đại lý (DLCode)" type="dealer" value={form.dlCode || ''} onChange={v => setForm({ ...form, dlCode: v })} />
            </div>

            <div className="section-h">C. Người đại diện Pháp luật &amp; Kế toán trưởng</div>
            <div className="form-grid">
              <div><label>Người đại diện (PresentBy)</label><input value={form.presentBy || ''} onChange={e => setForm({ ...form, presentBy: e.target.value })} /></div>
              <div><label>Chức vụ (NNTPosition)</label><input value={form.nntPosition || ''} onChange={e => setForm({ ...form, nntPosition: e.target.value })} /></div>
              <div>
                <label>Loại giấy tờ (PresentIDType)</label>
                <select value={form.presentIdType || ''} onChange={e => setForm({ ...form, presentIdType: e.target.value })}>
                  <option value="">— Chọn —</option>
                  <option value="CCCD">CCCD</option>
                  <option value="CMND">CMND</option>
                  <option value="HOCHIEU">Hộ chiếu</option>
                </select>
              </div>
              <div><label>Số giấy tờ (PresentIDNo)</label><input className="mono" value={form.presentIdNo || ''} onChange={e => setForm({ ...form, presentIdNo: e.target.value })} /></div>
              <div><label>Ngày sinh (DateOfBirth)</label><input type="date" value={form.dateOfBirth || ''} onChange={e => setForm({ ...form, dateOfBirth: e.target.value })} /></div>
              <div>
                <label>Giới tính (Gender)</label>
                <select value={form.gender || ''} onChange={e => setForm({ ...form, gender: e.target.value })}>
                  <option value="">— Chọn —</option>
                  <option value="1">Nam (1)</option>
                  <option value="0">Nữ (0)</option>
                </select>
              </div>
              <div><label>Kế toán trưởng (ChiefAccountant)</label><input value={form.chiefAccountant || ''} onChange={e => setForm({ ...form, chiefAccountant: e.target.value })} /></div>
            </div>

            <div className="section-h">D. Thông tin Liên hệ &amp; Tài khoản Ngân hàng</div>
            <div className="form-grid">
              <div><label>Email liên hệ (ContactEmail)</label><input value={form.email || ''} onChange={e => setForm({ ...form, email: e.target.value })} /></div>
              <div><label>ĐT Di động (NNTMobile)</label><input value={form.nntMobile || ''} onChange={e => setForm({ ...form, nntMobile: e.target.value })} /></div>
              <div><label>ĐT Cố định (NNTPhone)</label><input value={form.nntPhone || ''} onChange={e => setForm({ ...form, nntPhone: e.target.value })} /></div>
              <div><label>Fax (NNTFax)</label><input value={form.nntFax || ''} onChange={e => setForm({ ...form, nntFax: e.target.value })} /></div>
              <div><label>Người liên hệ (ContactName)</label><input value={form.contactName || ''} onChange={e => setForm({ ...form, contactName: e.target.value })} /></div>
              <div><label>SĐT Người liên hệ (ContactPhone)</label><input value={form.contactPhone || ''} onChange={e => setForm({ ...form, contactPhone: e.target.value })} /></div>
              <div><label>Website</label><input value={form.website || ''} onChange={e => setForm({ ...form, website: e.target.value })} /></div>
              <div><label>Số tài khoản NH (AccNo)</label><input className="mono" value={form.accNo || ''} onChange={e => setForm({ ...form, accNo: e.target.value })} /></div>
              <div><label>Chủ tài khoản (AccHolder)</label><input value={form.accHolder || ''} onChange={e => setForm({ ...form, accHolder: e.target.value })} /></div>
              <div><label>Tại ngân hàng (BankName)</label><input value={form.bankName || ''} onChange={e => setForm({ ...form, bankName: e.target.value })} /></div>
            </div>

            <div className="section-h">E. Truyền nhận TVAN, Chứng thư số mặc định &amp; Kiểm toán</div>
            <div className="form-grid">
              <div><label>Mã gói dịch vụ (PackageCode)</label><input value={form.packageCode || ''} onChange={e => setForm({ ...form, packageCode: e.target.value })} /></div>
              <div><label>Số lượng License (QtyLicense)</label><input value={form.qtyLicense ?? 1} readOnly /></div>
              <div><label>MST TCTN Đầu ra (MSTTCTN_Out)</label><input className="mono" value={form.mstTctnOut || ''} onChange={e => setForm({ ...form, mstTctnOut: e.target.value })} /></div>
              <div><label>MST TCTN Đầu vào (MSTTCTN_In)</label><input className="mono" value={form.mstTctnIn || ''} onChange={e => setForm({ ...form, mstTctnIn: e.target.value })} /></div>
              <div><label>Trạng thái ĐK (RegisterStatus)</label><input value={form.registerStatus || ''} readOnly /></div>
              <div><label>Trạng thái TCT (TCTStatus)</label><input value={form.tctStatus || ''} onChange={e => setForm({ ...form, tctStatus: e.target.value })} /></div>
              <div><label>Serial CTS mặc định (CANumber)</label><input className="mono" value={form.caNumber || ''} onChange={e => setForm({ ...form, caNumber: e.target.value })} /></div>
              <div><label>Tổ chức cấp CTS (CAOrg)</label><input value={form.caOrg || ''} onChange={e => setForm({ ...form, caOrg: e.target.value })} /></div>
              <div><label>Hiệu lực CTS từ (CAEffStart)</label><input type="date" value={form.caEffDTimeUtcStart || ''} onChange={e => setForm({ ...form, caEffDTimeUtcStart: e.target.value })} /></div>
              <div><label>Hiệu lực CTS đến (CAEffEnd)</label><input type="date" value={form.caEffDTimeUtcEnd || ''} onChange={e => setForm({ ...form, caEffDTimeUtcEnd: e.target.value })} /></div>
              <div style={{ gridColumn: 'span 2' }}><label>Ghi chú (Remark)</label><input value={form.remark || ''} onChange={e => setForm({ ...form, remark: e.target.value })} /></div>
              <div><label>Ngày khởi tạo (CreatedAt)</label><input value={fmtDateTime(nnt.createdAt)} readOnly /></div>
              <div><label>Ngày duyệt TCT (RegisteredAt)</label><input value={fmtDateTime(nnt.registeredAt)} readOnly /></div>
              <div><label>Cập nhật cuối (LogLUDTimeUTC)</label><input value={fmtDateTime(nnt.logLuDTimeUtc)} readOnly /></div>
              <div><label>Người cập nhật cuối (LogLUBy)</label><input value={nnt.logLuBy || '—'} readOnly /></div>
            </div>

            <div className="row" style={{ marginTop: 8 }}>
              <button type="submit" className="btn sm" disabled={saving}>{saving ? 'Đang lưu...' : 'Cập nhật Hồ sơ Pháp lý NNT'}</button>
              <Link to="/nnts" className="btn gray sm">Quay lại danh sách</Link>
            </div>
          </div>
        </form>
      )}

      {/* TAB 2: Chứng thư số (CKS) */}
      {activeTab === 'cks' && (
        <div className="card">
          <div className="section-h" style={{ marginTop: 0 }}>Thêm Chứng thư số mới (Mst_OrgCKS)</div>
          <form onSubmit={addCks} className="filter-bar">
            <div className="f-item"><label>Serial CA *</label><input value={newCks.caNumber} onChange={e => setNewCks({ ...newCks, caNumber: e.target.value })} required placeholder="5401..." /></div>
            <div className="f-item"><label>Tổ chức cấp CA</label><input value={newCks.caOrg} onChange={e => setNewCks({ ...newCks, caOrg: e.target.value })} /></div>
            <div className="f-item"><label>Subject</label><input value={newCks.subject} onChange={e => setNewCks({ ...newCks, subject: e.target.value })} placeholder="CN=..." /></div>
            <div className="f-item"><label>Hiệu lực từ</label><input type="date" value={newCks.caEffDTimeUtcStart} onChange={e => setNewCks({ ...newCks, caEffDTimeUtcStart: e.target.value })} /></div>
            <div className="f-item"><label>Hiệu lực đến</label><input type="date" value={newCks.caEffDTimeUtcEnd} onChange={e => setNewCks({ ...newCks, caEffDTimeUtcEnd: e.target.value })} /></div>
            <button type="submit" className="btn sm">+ Thêm CKS</button>
          </form>

          <div className="table-wrap" data-no-row-detail="true">
            <table>
              <thead>
                <tr>
                  <th>Serial CA</th>
                  <th>Tổ chức cấp</th>
                  <th>Chủ thể (Subject)</th>
                  <th>Hiệu lực</th>
                  <th>Trạng thái</th>
                  <th>Thao tác</th>
                </tr>
              </thead>
              <tbody>
                {cksList.length === 0 && <tr><td colSpan={6} className="center muted" style={{ padding: 18 }}>Chưa có chứng thư số nào.</td></tr>}
                {cksList.map(c => (
                  <tr
                    key={c.id}
                    className="clickable"
                    onClick={() => setSelectedCksId(prev => prev === c.id ? null : c.id)}
                  >
                    <td className="mono"><b>{c.caNumber}</b></td>
                    <td>{c.caOrg || '—'}</td>
                    <td>{c.subject || '—'}</td>
                    <td className="tnum">{toDateInput(c.caEffDTimeUtcStart) || '—'} → {toDateInput(c.caEffDTimeUtcEnd) || '—'}</td>
                    <td><StatusBadge value={c.flagActive} /></td>
                    <td onClick={e => e.stopPropagation()}>
                      <div className="row" style={{ flexWrap: 'nowrap' }}>
                        <button type="button" className="btn ghost xs" onClick={() => setSelectedCksId(prev => prev === c.id ? null : c.id)}>
                          {selectedCksId === c.id ? 'Thu gọn' : 'Chi tiết'}
                        </button>
                        <button type="button" className="btn ghost xs" onClick={() => toggleCksActive(c)}>
                          {c.flagActive === '1' ? 'Ngưng' : 'Kích hoạt'}
                        </button>
                        <button type="button" className="btn danger xs" onClick={() => delCks(c.id)}>Xóa</button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          {selectedCks && (
            <div style={{ marginTop: 14, padding: 14, border: '1px solid var(--brand-border)', borderRadius: 10, background: '#f8fafc' }}>
              <div className="row" style={{ justifyContent: 'space-between', marginBottom: 10 }}>
                <b>Chi tiết Chứng thư số · {selectedCks.caNumber}</b>
                <button type="button" className="btn gray xs" onClick={() => setSelectedCksId(null)}>Đóng chi tiết</button>
              </div>
              <div className="dl" style={{ marginBottom: 0 }}>
                <div className="dl-item"><span className="k">Serial CA</span><span className="v mono">{selectedCks.caNumber}</span></div>
                <div className="dl-item"><span className="k">Tổ chức cấp</span><span className="v">{selectedCks.caOrg || '—'}</span></div>
                <div className="dl-item"><span className="k">Subject</span><span className="v">{selectedCks.subject || '—'}</span></div>
                <div className="dl-item"><span className="k">Đường dẫn .pfx (CtsPath)</span><span className="v mono">{selectedCks.ctsPath || '—'}</span></div>
                <div className="dl-item"><span className="k">Bảo vệ mật khẩu</span><span className="v">{selectedCks.hasPassword ? 'Đã cấu hình' : 'Chưa đặt'}</span></div>
                <div className="dl-item"><span className="k">Ngày thêm</span><span className="v tnum">{fmtDateTime(selectedCks.createdAt)}</span></div>
              </div>
            </div>
          )}
        </div>
      )}

      {/* TAB 3: Gói cước & License */}
      {activeTab === 'license' && (
        <div className="card">
          <div className="section-h" style={{ marginTop: 0 }}>
            <span>Hạn mức Hóa đơn (InvoiceLicense)</span>
            <Link to="/register-service" className="btn ghost sm">Mua / Gia hạn Gói cước</Link>
          </div>
          <div className="dl">
            <div className="dl-item"><span className="k">MST / Mạng lưới</span><span className="v mono">{nnt.mst} · {lic?.networkID || 'NET01'}</span></div>
            <div className="dl-item"><span className="k">Tổng số HĐ được cấp</span><span className="v tnum">{fmtNum(lic?.totalQty ?? 0)}</span></div>
            <div className="dl-item"><span className="k">Đã thông báo phát hành</span><span className="v tnum">{fmtNum(lic?.totalQtyIssued ?? 0)}</span></div>
            <div className="dl-item"><span className="k">Đã sử dụng</span><span className="v tnum">{fmtNum(lic?.totalQtyUsed ?? 0)}</span></div>
            <div className="dl-item"><span className="k">Đã hủy</span><span className="v tnum">{fmtNum(lic?.totalQtyCancel ?? 0)}</span></div>
            <div className="dl-item"><span className="k">Chưa phát hành</span><span className="v tnum">{fmtNum(licenseInfo?.totalQtyNotIssued ?? 0)}</span></div>
            <div className="dl-item"><span className="k">Còn lại được sử dụng</span><span className="v tnum" style={{ color: 'var(--brand)' }}>{fmtNum(remainLic)}</span></div>
            <div className="dl-item"><span className="k">Cập nhật License cuối</span><span className="v tnum">{lic?.logLUDTimeUTC || '—'}</span></div>
          </div>

          <div className="section-h">Đơn hàng Gói cước dịch vụ (PackageOrder · {orders.length})</div>
          <div className="table-wrap" data-no-row-detail="true">
            <table>
              <thead>
                <tr>
                  <th>Mã đơn hàng</th>
                  <th>Gói cước</th>
                  <th className="right">SL HĐ</th>
                  <th className="right">Tổng tiền</th>
                  <th>Hình thức TT</th>
                  <th>Trạng thái</th>
                  <th>Hiệu lực</th>
                </tr>
              </thead>
              <tbody>
                {orders.length === 0 && <tr><td colSpan={7} className="center muted" style={{ padding: 18 }}>Chưa có đơn hàng gói cước cho MST này.</td></tr>}
                {orders.map(o => (
                  <tr key={o.id}>
                    <td className="mono"><b>{o.orderCode}</b></td>
                    <td>{o.packageName} <span className="muted mono">({o.packageCode})</span></td>
                    <td className="right tnum">{fmtNum(o.invoiceQuantity)}</td>
                    <td className="right tnum"><b>{fmtMoney(o.totalPrice)}</b></td>
                    <td>{o.paymentMethod || '—'}</td>
                    <td><StatusBadge value={o.paymentStatus === 1 ? 'PAID' : (o.paymentStatus === 2 ? 'CANCELLED' : 'PENDING')} textOverride={o.paymentStatusText} /></td>
                    <td className="tnum">{fmtDate(o.activationDate)} → {fmtDate(o.expiryDate)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {/* TAB 4: Hóa đơn đã phát hành (clicking jumps to /invoices/:id) */}
      {activeTab === 'invoices' && (
        <div className="card">
          <div className="section-h" style={{ marginTop: 0 }}>
            <span>Hóa đơn Điện tử đã lập của MST {nnt.mst} ({invoices.length})</span>
            <Link to={`/invoices/new?mst=${encodeURIComponent(nnt.mst)}`} className="btn sm">+ Lập hóa đơn mới</Link>
          </div>
          <div className="table-wrap" data-no-row-detail="true">
            <table>
              <thead>
                <tr>
                  <th>Mẫu / Ký hiệu</th>
                  <th>Số HĐ</th>
                  <th>Ngày lập</th>
                  <th>Người mua</th>
                  <th className="right">Tiền hàng</th>
                  <th className="right">VAT</th>
                  <th className="right">Tổng TT</th>
                  <th>Mã CQT</th>
                  <th>Trạng thái</th>
                  <th>Thao tác</th>
                </tr>
              </thead>
              <tbody>
                {invoices.length === 0 && <tr><td colSpan={10} className="center muted" style={{ padding: 18 }}>NNT này chưa phát sinh hóa đơn nào.</td></tr>}
                {invoices.map(inv => (
                  <tr
                    key={inv.id}
                    className="clickable"
                    onClick={() => navigate(`/invoices/${inv.id}`)}
                    onDoubleClick={() => navigate(`/invoices/${inv.id}`)}
                    title="Mở chi tiết hóa đơn toàn trang"
                  >
                    <td className="mono">{inv.formNo || '1'} / <b>{inv.symbol}</b></td>
                    <td className="mono">
                      <Link to={`/invoices/${inv.id}`} onClick={e => e.stopPropagation()} style={{ color: 'var(--brand)', fontWeight: 700, textDecoration: 'none' }}>
                        {inv.no || `#${inv.id}`}
                      </Link>
                    </td>
                    <td className="tnum">{fmtDate(inv.issuedDate)}</td>
                    <td>
                      <div><b>{inv.buyerName}</b></div>
                      {inv.buyerMst && <div className="muted mono" style={{ fontSize: 11.5 }}>MST: {inv.buyerMst}</div>}
                    </td>
                    <td className="right tnum">{fmtMoney(inv.amount)}</td>
                    <td className="right tnum">{fmtMoney(inv.vat)}</td>
                    <td className="right tnum"><b>{fmtMoney(inv.total)}</b></td>
                    <td className="mono">{inv.tctCode || '—'}</td>
                    <td><StatusBadge value={inv.status} textOverride={inv.statusText || ISTATUS[inv.status]} cssOverride={inv.statusCss} /></td>
                    <td onClick={e => e.stopPropagation()}>
                      <Link to={`/invoices/${inv.id}`} className="btn ghost xs">Mở hóa đơn →</Link>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {/* TAB 5: Lịch sử đăng ký CQT & Ngừng dịch vụ */}
      {activeTab === 'history' && (
        <div style={{ display: 'flex', flexDirection: 'column', gap: 16 }}>
          <div className="card" style={{ marginBottom: 0 }}>
            <div className="section-h" style={{ marginTop: 0 }}>Lịch sử Tờ khai Đăng ký 01/ĐKTĐ-HĐĐT gửi CQT ({histRegs.length})</div>
            <div className="table-wrap" data-no-row-detail="true">
              <table>
                <thead>
                  <tr>
                    <th>Mã hồ sơ (HistID)</th>
                    <th>MST</th>
                    <th>Hình thức ĐK</th>
                    <th>Loại HĐ</th>
                    <th>Phương thức gửi</th>
                    <th>Trạng thái CQT</th>
                    <th>Ngày cập nhật</th>
                  </tr>
                </thead>
                <tbody>
                  {histRegs.length === 0 && <tr><td colSpan={7} className="center muted" style={{ padding: 16 }}>Chưa có tờ khai 01/ĐKTĐ-HĐĐT cho MST này.</td></tr>}
                  {histRegs.map(h => (
                    <tr key={h.id || h.histID}>
                      <td className="mono"><b>{h.histID || `#${h.id}`}</b></td>
                      <td className="mono">{h.mst}</td>
                      <td>{h.htdk === '2' ? 'Thay đổi thông tin' : 'Đăng ký mới'}</td>
                      <td className="mono">{h.lhDon || '01GTKT'}</td>
                      <td>{h.ptgHDon || '—'}</td>
                      <td><StatusBadge value={h.tThai || 'PENDING'} /></td>
                      <td className="tnum">{h.logLUDTimeUTC || fmtDateTime(h.createdAt)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>

          <div className="card" style={{ marginBottom: 0 }}>
            <div className="section-h" style={{ marginTop: 0 }}>Yêu cầu Ngừng sử dụng Dịch vụ HĐĐT ({stops.length})</div>
            <form onSubmit={submitStop} className="filter-bar">
              <div className="f-item">
                <label>Lý do ngừng</label>
                <select value={stopReq.serviceStopReason} onChange={e => setStopReq({ ...stopReq, serviceStopReason: e.target.value })}>
                  <option value="1">1 — Hết hạn hợp đồng / Chuyển NCC</option>
                  <option value="2">2 — Tạm ngừng kinh doanh</option>
                  <option value="3">3 — Giải thể / Đóng MST</option>
                </select>
              </div>
              <div className="f-item" style={{ flex: 2 }}>
                <label>Chi tiết lý do *</label>
                <input value={stopReq.serviceStopDetails} onChange={e => setStopReq({ ...stopReq, serviceStopDetails: e.target.value })} required placeholder="Nhập chi tiết lý do ngừng dịch vụ..." />
              </div>
              <button type="submit" className="btn warning sm">Gửi yêu cầu ngừng DV</button>
            </form>

            <div className="table-wrap" data-no-row-detail="true">
              <table>
                <thead><tr><th>MST</th><th>Mã lý do</th><th>Chi tiết lý do</th><th>Ngày gửi</th><th>Trạng thái</th></tr></thead>
                <tbody>
                  {stops.length === 0 && <tr><td colSpan={5} className="center muted" style={{ padding: 16 }}>Chưa có yêu cầu ngừng dịch vụ.</td></tr>}
                  {stops.map(s => (
                    <tr key={s.id}>
                      <td className="mono">{s.mst}</td>
                      <td>{s.serviceStopReason}</td>
                      <td>{s.serviceStopDetails}</td>
                      <td className="tnum">{fmtDate(s.reqStopDate)}</td>
                      <td><StatusBadge value={s.status} /></td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        </div>
      )}
    </div>
  )
}
