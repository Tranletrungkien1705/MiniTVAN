import React, { useEffect, useState } from 'react'
import { api, buildTableExportPayload, downloadCsvRows, fmtDate } from '../api'
import { ExportActions, Flash, Modal, PickerField, StatusBadge, getPropCI } from '../components/UiKit'

export default function NntsPage() {
  const [rows, setRows] = useState([])
  const [q, setQ] = useState('')
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)
  const [showCreate, setShowCreate] = useState(false)
  const [openNnt, setOpenNnt] = useState(null)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4500) }

  const load = async (kw = q) => {
    setLoading(true)
    try {
      const r = await api.nnts(kw)
      setRows(r.items)
    } catch (e) { flash(false, e.message) }
    finally { setLoading(false) }
  }

  useEffect(() => { load('') }, [])

  const doRegister = async (id) => {
    try {
      const r = await api.registerNnt(id)
      flash(true, r.msg)
      load()
    } catch (e) { flash(false, e.message) }
  }

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h2 className="card-title">Hồ sơ Người nộp thuế &amp; Chữ ký số</h2>
            <div className="muted">Quản lý hồ sơ doanh nghiệp, địa bàn CQT, chứng thư số (CKS), đăng ký TCT và ngừng dịch vụ</div>
          </div>
          <div className="row">
            <ExportActions
              disabled={rows.length === 0}
              onExcel={() => api.exportTableExcel(buildTableExportPayload(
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
                '',
                'minitvan-danh-sach-nnt'
              ))}
              onPdf={() => api.exportTablePdf(buildTableExportPayload(
                'Danh sách Người nộp thuế (NNT) MiniTVAN',
                rows,
                [
                  { key: 'mst', label: 'MST' },
                  { key: 'name', label: 'Tên doanh nghiệp' },
                  { key: 'govTaxId', label: 'CQT' },
                  { key: 'email', label: 'Email' },
                  { key: 'caNumber', label: 'Chứng thư số (CA)' },
                  { label: 'Trạng thái ĐK TCT', format: r => r.regStatusText || String(r.regStatus ?? '') },
                ],
                '',
                'minitvan-danh-sach-nnt'
              ), { inline: true })}
              onError={m => flash(false, m)}
            />
            <button className="btn ghost sm" disabled={rows.length === 0} onClick={() => downloadCsvRows('danh_sach_nnt.csv', rows)}>
              Xuất CSV
            </button>
            <button className="btn sm" onClick={() => setShowCreate(true)}>+ Thêm NNT mới</button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <div className="filter-bar">
          <div className="f-item" style={{ flex: 1, minWidth: 240 }}>
            <label>Tìm kiếm (MST / Tên doanh nghiệp / Email)</label>
            <input value={q} onChange={e => setQ(e.target.value)} onKeyDown={e => e.key === 'Enter' && load(q)} placeholder="Nhập MST hoặc tên..." />
          </div>
          <button className="btn sm" onClick={() => load(q)}>Tìm kiếm</button>
          <button className="btn gray sm" onClick={() => { setQ(''); load('') }}>Làm mới</button>
        </div>

        <div className="table-wrap">
          <table>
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
                <tr key={n.id} className="clickable" onClick={() => setOpenNnt(n)}>
                  <td className="mono"><b>{n.mst}</b></td>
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
                    <div className="row" onClick={e => e.stopPropagation()}>
                      <button className="btn ghost xs" onClick={() => setOpenNnt(n)}>Hồ sơ &amp; CKS</button>
                      {n.regStatus !== 2 && (
                        <button className="btn success xs" onClick={() => doRegister(n.id)}>Đăng ký TCT</button>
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
          onSaved={(text) => { setShowCreate(false); flash(true, text); load() }}
        />
      )}

      {openNnt && (
        <NntDetailModal
          nnt={openNnt}
          onClose={() => setOpenNnt(null)}
          onChanged={(text) => { if (text) flash(true, text); load() }}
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
      await api.createNnt(f)
      onSaved(`Đã thêm Người nộp thuế ${f.mst} thành công!`)
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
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

function NntDetailModal({ nnt, onClose, onChanged }) {
  const [tab, setTab] = useState('profile')
  const [form, setForm] = useState({ ...nnt })
  const [cksList, setCksList] = useState([])
  const [newCks, setNewCks] = useState({ caNumber: '', caOrg: 'VNPT-CA', subject: '', caEffDTimeUtcStart: '2026-01-01', caEffDTimeUtcEnd: '2028-01-01' })
  const [stops, setStops] = useState([])
  const [stopReq, setStopReq] = useState({ serviceStopReason: '1', serviceStopDetails: '' })
  const [msg, setMsg] = useState(null)
  const [saving, setSaving] = useState(false)
  const [pickedSub, setPickedSub] = useState(null)

  const loadSub = async () => {
    try {
      const [c, s] = await Promise.all([
        api.nntCksList(nnt.id),
        api.stopServiceList(nnt.mst),
      ])
      setCksList(c.items)
      setStops(s.items)
    } catch {}
  }

  useEffect(() => { loadSub() }, [nnt.id])

  const saveProfile = async (e) => {
    e.preventDefault(); setSaving(true); setMsg(null)
    try {
      const r = await api.updateNntProfile(nnt.id, form)
      setMsg({ ok: true, text: r.msg })
      onChanged(r.msg)
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
    finally { setSaving(false) }
  }

  const addCks = async (e) => {
    e.preventDefault(); setMsg(null)
    try {
      const r = await api.nntCksAdd(nnt.id, newCks)
      setMsg({ ok: true, text: r.msg })
      setNewCks({ caNumber: '', caOrg: 'VNPT-CA', subject: '', caEffDTimeUtcStart: '2026-01-01', caEffDTimeUtcEnd: '2028-01-01' })
      loadSub()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const delCks = async (cksId) => {
    try {
      const r = await api.nntCksDelete(nnt.id, cksId)
      setMsg({ ok: true, text: r.msg })
      loadSub()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  const submitStop = async (e) => {
    e.preventDefault(); setMsg(null)
    try {
      const r = await api.stopServiceCreate({ mst: nnt.mst, ...stopReq })
      setMsg({ ok: true, text: r.msg })
      loadSub()
    } catch (ex) { setMsg({ ok: false, text: ex.message }) }
  }

  return (
    <Modal title={`Hồ sơ NNT — ${nnt.mst} · ${nnt.name}`} size="xl" onClose={onClose}>
      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="tabs">
        <button className={`tab-btn ${tab === 'profile' ? 'active' : ''}`} onClick={() => setTab('profile')}>Thông tin Doanh nghiệp</button>
        <button className={`tab-btn ${tab === 'cks' ? 'active' : ''}`} onClick={() => setTab('cks')}>Chữ ký số ({cksList.length})</button>
        <button className={`tab-btn ${tab === 'stop' ? 'active' : ''}`} onClick={() => setTab('stop')}>Ngừng dịch vụ ({stops.length})</button>
      </div>

      {tab === 'profile' && (
        <form onSubmit={saveProfile}>
          <div className="form-grid">
            <div><label>MST (khóa định danh)</label><input value={form.mst || ''} readOnly /></div>
            <div><label>Tên đơn vị *</label><input value={form.name || ''} onChange={e => setForm({ ...form, name: e.target.value })} required /></div>
            <div><label>Địa chỉ</label><input value={form.address || ''} onChange={e => setForm({ ...form, address: e.target.value })} /></div>
            <div><label>Email</label><input value={form.email || ''} onChange={e => setForm({ ...form, email: e.target.value })} /></div>
            <PickerField label="Tỉnh / TP" type="province" value={form.provinceCode || ''} onChange={v => setForm({ ...form, provinceCode: v })} />
            <PickerField label="Quận / Huyện" type="district" value={form.districtCode || ''} onChange={v => setForm({ ...form, districtCode: v })} />
            <PickerField label="Cơ quan thuế" type="govTaxId" value={form.govTaxId || ''} onChange={v => setForm({ ...form, govTaxId: v })} />
            <PickerField label="Đại lý" type="dealer" value={form.dlCode || ''} onChange={v => setForm({ ...form, dlCode: v })} />
            <div><label>Người đại diện</label><input value={form.presentBy || ''} onChange={e => setForm({ ...form, presentBy: e.target.value })} /></div>
            <div><label>Kế toán trưởng</label><input value={form.chiefAccountant || ''} onChange={e => setForm({ ...form, chiefAccountant: e.target.value })} /></div>
            <div><label>Số tài khoản</label><input value={form.accNo || ''} onChange={e => setForm({ ...form, accNo: e.target.value })} /></div>
            <div><label>Ngân hàng</label><input value={form.bankName || ''} onChange={e => setForm({ ...form, bankName: e.target.value })} /></div>
          </div>
          <div className="row">
            <button type="submit" className="btn sm" disabled={saving}>{saving ? 'Đang lưu...' : 'Cập nhật hồ sơ NNT'}</button>
            {nnt.regStatus !== 2 && (
              <button type="button" className="btn success sm" onClick={() => api.registerNnt(nnt.id).then(r => { setMsg({ ok: true, text: r.msg }); onChanged(r.msg) })}>
                Đăng ký sử dụng TCT
              </button>
            )}
          </div>
        </form>
      )}

      {tab === 'cks' && (
        <div>
          <form onSubmit={addCks} className="filter-bar">
            <div className="f-item"><label>Serial CA *</label><input value={newCks.caNumber} onChange={e => setNewCks({ ...newCks, caNumber: e.target.value })} required placeholder="5401..." /></div>
            <div className="f-item"><label>Tổ chức cấp</label><input value={newCks.caOrg} onChange={e => setNewCks({ ...newCks, caOrg: e.target.value })} /></div>
            <div className="f-item"><label>Subject</label><input value={newCks.subject} onChange={e => setNewCks({ ...newCks, subject: e.target.value })} /></div>
            <div className="f-item"><label>Từ ngày</label><input type="date" value={newCks.caEffDTimeUtcStart} onChange={e => setNewCks({ ...newCks, caEffDTimeUtcStart: e.target.value })} /></div>
            <div className="f-item"><label>Đến ngày</label><input type="date" value={newCks.caEffDTimeUtcEnd} onChange={e => setNewCks({ ...newCks, caEffDTimeUtcEnd: e.target.value })} /></div>
            <button type="submit" className="btn sm">+ Thêm CKS</button>
          </form>
          <div className="table-wrap">
            <table>
              <thead><tr><th>Serial CA</th><th>Tổ chức cấp</th><th>Subject</th><th>Hiệu lực</th><th>TT</th><th></th></tr></thead>
              <tbody>
                {cksList.length === 0 && <tr><td colSpan={6} className="center muted">Chưa có chứng thư số nào.</td></tr>}
                {cksList.map(c => (
                  <tr key={c.id} className="clickable" onClick={() => setPickedSub({ kind: 'Chữ ký số', item: c })}>
                    <td className="mono">{c.caNumber}</td>
                    <td>{c.caOrg}</td>
                    <td>{c.subject || '—'}</td>
                    <td className="tnum">{c.caEffDTimeUtcStart || '—'} → {c.caEffDTimeUtcEnd || '—'}</td>
                    <td><StatusBadge value={c.flagActive} /></td>
                    <td onClick={e => e.stopPropagation()}><button className="btn danger xs" onClick={() => delCks(c.id)}>Xóa</button></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {tab === 'stop' && (
        <div>
          <form onSubmit={submitStop} className="filter-bar">
            <div className="f-item">
              <label>Lý do ngừng</label>
              <select value={stopReq.serviceStopReason} onChange={e => setStopReq({ ...stopReq, serviceStopReason: e.target.value })}>
                <option value="1">Hết hạn hợp đồng / Chuyển NCC</option>
                <option value="2">Tạm ngừng kinh doanh</option>
                <option value="3">Giải thể / Đóng MST</option>
              </select>
            </div>
            <div className="f-item" style={{ flex: 1 }}>
              <label>Chi tiết lý do *</label>
              <input value={stopReq.serviceStopDetails} onChange={e => setStopReq({ ...stopReq, serviceStopDetails: e.target.value })} required placeholder="Nhập lý do ngừng dịch vụ..." />
            </div>
            <button type="submit" className="btn warning sm">Gửi yêu cầu ngừng DV</button>
          </form>
          <div className="table-wrap">
            <table>
              <thead><tr><th>MST</th><th>Lý do</th><th>Chi tiết</th><th>Ngày gửi</th><th>Trạng thái</th></tr></thead>
              <tbody>
                {stops.length === 0 && <tr><td colSpan={5} className="center muted">Chưa có yêu cầu ngừng dịch vụ.</td></tr>}
                {stops.map(s => (
                  <tr key={s.id} className="clickable" onClick={() => setPickedSub({ kind: 'Yêu cầu ngừng dịch vụ', item: s })}>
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
      )}

      {pickedSub && (
        <Modal title={`Chi tiết ${pickedSub.kind}`} top onClose={() => setPickedSub(null)}>
          <div className="dl">
            {Object.entries(pickedSub.item || {}).filter(([, v]) => v === null || typeof v !== 'object').map(([k, v]) => (
              <div key={k} className="dl-item">
                <span className="k">{k}</span>
                <span className="v">{v === null || v === undefined || v === '' ? '—' : String(v)}</span>
              </div>
            ))}
          </div>
        </Modal>
      )}
    </Modal>
  )
}
