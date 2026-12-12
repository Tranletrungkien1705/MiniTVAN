/**
 * NntsPage.jsx — Danh sách Người nộp thuế (Mst_NNT) & Chữ ký số.
 * Wave 2 Tier-A Full-Page Conversion:
 * - Click / Double-click / Mã MST / Xem chi tiết -> /nnts/:id (5-tab Full-Page Workspace, zero nested modals).
 */
import React, { useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { api, buildTableExportPayload, downloadCsvRows } from '../api'
import { Flash, Modal, PickerField, StatusBadge } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/index.js'

export default function NntsPage() {
  const navigate = useNavigate()
  const [rows, setRows] = useState([])
  const [q, setQ] = useState('')
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)
  const [showCreate, setShowCreate] = useState(false)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4500) }

  const load = async (kw = q) => {
    setLoading(true)
    try {
      const r = await api.nnts(kw)
      setRows(r.items)
    } catch (e) {
      flash(false, e.message)
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => { load('') }, [])

  const buildNntExport = () => buildTableExportPayload(
    'Danh sách Người nộp thuế (NNT) MiniTVAN',
    rows,
    [
      { key: 'mst', label: 'MST' },
      { key: 'name', label: 'Tên doanh nghiệp' },
      { key: 'provinceCode', label: 'Tỉnh/TP' },
      { key: 'govTaxId', label: 'CQT' },
      { key: 'email', label: 'Email' },
      { key: 'caNumber', label: 'Chứng thư số (CA)' },
      { label: 'Trạng thái ĐK TCT', format: r => r.regStatusText || String(r.regStatus ?? '') },
      { label: 'Hoạt động', format: r => (r.flagActive || '1') === '1' ? 'Hoạt động' : 'Ngưng' },
    ],
    `Tổng ${rows.length} đơn vị NNT`,
    'minitvan-danh-sach-nnt'
  )

  useVinaPageExport({
    label: 'Hồ sơ NNT & Chữ ký số',
    onExcel: () => api.exportTableExcel(buildNntExport()).catch(e => flash(false, e.message)),
    onPdf: () => api.exportTablePdf(buildNntExport(), { inline: true }).catch(e => flash(false, e.message)),
  }, [rows])

  const doRegister = async (id) => {
    try {
      const r = await api.registerNnt(id)
      flash(true, r.msg)
      load()
    } catch (e) {
      flash(false, e.message)
    }
  }

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h2 className="card-title">Hồ sơ Người nộp thuế &amp; Chữ ký số</h2>
            <div className="muted">Quản lý hồ sơ doanh nghiệp (55 trường), địa bàn CQT, chứng thư số (CKS), gói cước License &amp; lịch sử đăng ký TCT</div>
          </div>
          <div className="row">
            <button type="button" className="btn ghost sm" disabled={rows.length === 0} onClick={() => downloadCsvRows('danh_sach_nnt.csv', rows)}>
              Xuất CSV
            </button>
            <button type="button" className="btn sm" onClick={() => setShowCreate(true)}>+ Thêm NNT mới</button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <div className="filter-bar">
          <div className="f-item" style={{ flex: 1, minWidth: 240 }}>
            <label>Tìm kiếm (MST / Tên doanh nghiệp / Email)</label>
            <input value={q} onChange={e => setQ(e.target.value)} onKeyDown={e => e.key === 'Enter' && load(q)} placeholder="Nhập MST hoặc tên..." />
          </div>
          <button type="button" className="btn sm" onClick={() => load(q)}>Tìm kiếm</button>
          <button type="button" className="btn gray sm" onClick={() => { setQ(''); load('') }}>Làm mới</button>
        </div>

        <div className="table-wrap" data-no-row-detail="true">
          <table data-no-row-detail="true">
            <thead>
              <tr>
                <th>MST</th>
                <th>Tên đơn vị / Doanh nghiệp</th>
                <th>Tỉnh / CQT</th>
                <th>Email / SĐT</th>
                <th>Chứng thư số (CA)</th>
                <th>Trạng thái ĐK TCT</th>
                <th>Hoạt động</th>
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {loading && <tr><td colSpan={8} className="center muted" style={{ padding: 20 }}>Đang tải...</td></tr>}
              {!loading && rows.length === 0 && <tr><td colSpan={8} className="center muted" style={{ padding: 20 }}>Chưa có NNT nào.</td></tr>}
              {!loading && rows.map(n => (
                <tr
                  key={n.id}
                  className="clickable"
                  onClick={() => navigate(`/nnts/${n.id}`)}
                  onDoubleClick={() => navigate(`/nnts/${n.id}`)}
                  title="Nhấp hoặc nhấp đúp để mở hồ sơ NNT toàn trang"
                >
                  <td className="mono">
                    <Link
                      to={`/nnts/${n.id}`}
                      onClick={e => e.stopPropagation()}
                      style={{ color: 'var(--brand)', fontWeight: 700, textDecoration: 'none' }}
                    >
                      {n.mst}
                    </Link>
                  </td>
                  <td>
                    <div><b>{n.name}</b></div>
                    <div className="muted" style={{ fontSize: 11.5 }}>{n.address || '—'}</div>
                  </td>
                  <td className="mono">{n.provinceCode || '—'} / {n.govTaxId || '—'}</td>
                  <td>{n.email || '—'}<br /><span className="muted">{n.contactPhone || n.nntPhone || ''}</span></td>
                  <td className="mono">{n.caNumber || '—'}</td>
                  <td><StatusBadge value={n.regStatus} textOverride={n.regStatusText} cssOverride={n.regStatusCss} /></td>
                  <td><StatusBadge value={n.flagActive || '1'} /></td>
                  <td>
                    <div className="row" onClick={e => e.stopPropagation()} style={{ flexWrap: 'nowrap' }}>
                      <button type="button" className="btn ghost xs" onClick={() => navigate(`/nnts/${n.id}`)}>
                        Xem chi tiết
                      </button>
                      {n.regStatus !== 2 && (
                        <button type="button" className="btn success xs" onClick={() => doRegister(n.id)}>Đăng ký TCT</button>
                      )}
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      {showCreate && (
        <NntCreateModal
          onClose={() => setShowCreate(false)}
          onSaved={(text, createdId) => {
            setShowCreate(false)
            flash(true, text)
            if (createdId) navigate(`/nnts/${createdId}`)
            else load()
          }}
        />
      )}
    </div>
  )
}

function NntCreateModal({ onClose, onSaved }) {
  const [f, setF] = useState({
    mst: '', name: '', shortName: '', address: '', email: '',
    provinceCode: '101', districtCode: '', govTaxId: '', dlCode: '',
    presentBy: '', nntPosition: 'Giám đốc', contactName: '', contactPhone: '',
    accNo: '', bankName: '', caNumber: '', caOrg: ''
  })
  const [saving, setSaving] = useState(false)
  const [err, setErr] = useState('')

  const save = async (e) => {
    e.preventDefault(); setErr('')
    if (!f.mst.trim() || !f.name.trim()) return setErr('Cần nhập đủ MST và Tên doanh nghiệp.')
    setSaving(true)
    try {
      const res = await api.createNnt(f)
      onSaved(`Đã thêm Người nộp thuế ${f.mst} thành công!`, res?.id)
    } catch (ex) {
      setErr(ex.message)
    } finally {
      setSaving(false)
    }
  }

  return (
    <Modal
      title="Thêm mới Người nộp thuế"
      size="wide"
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="submit" form="nnt-create-form" className="btn" disabled={saving}>
            {saving ? 'Đang lưu...' : 'Lưu NNT'}
          </button>
        </>
      }
    >
      <form id="nnt-create-form" onSubmit={save}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
        <div className="form-grid">
          <div><label>Mã số thuế (MST) *</label><input name="mst" value={f.mst} onChange={e => setF({ ...f, mst: e.target.value })} placeholder="10 hoặc 13 số" required /></div>
          <div><label>Tên đầy đủ NNT *</label><input name="name" value={f.name} onChange={e => setF({ ...f, name: e.target.value })} placeholder="Công ty TNHH..." required /></div>
          <div><label>Tên viết tắt</label><input value={f.shortName} onChange={e => setF({ ...f, shortName: e.target.value })} /></div>
          <div><label>Địa chỉ</label><input value={f.address} onChange={e => setF({ ...f, address: e.target.value })} /></div>
          <div><label>Email</label><input value={f.email} onChange={e => setF({ ...f, email: e.target.value })} /></div>
          <div><label>Người đại diện pháp luật</label><input value={f.presentBy} onChange={e => setF({ ...f, presentBy: e.target.value })} /></div>
          <PickerField label="Tỉnh / Thành phố" type="province" value={f.provinceCode} onChange={v => setF({ ...f, provinceCode: v })} />
          <PickerField label="Quận / Huyện" type="district" value={f.districtCode} onChange={v => setF({ ...f, districtCode: v })} />
          <PickerField label="Cơ quan thuế quản lý" type="govTaxId" value={f.govTaxId} onChange={v => setF({ ...f, govTaxId: v })} />
          <PickerField label="Đại lý giới thiệu" type="dealer" value={f.dlCode} onChange={v => setF({ ...f, dlCode: v })} />
          <div><label>Số tài khoản NH</label><input value={f.accNo} onChange={e => setF({ ...f, accNo: e.target.value })} /></div>
          <div><label>Ngân hàng</label><input value={f.bankName} onChange={e => setF({ ...f, bankName: e.target.value })} /></div>
        </div>
      </form>
    </Modal>
  )
}
