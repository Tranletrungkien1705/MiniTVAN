import React, { useEffect, useState } from 'react'
import { api, downloadCsvRows, fmtDate } from '../api'
import { Flash, Modal, PickerField, StatusBadge, getPropCI } from '../components/UiKit'

export default function TempInvoicesPage() {
  const [rows, setRows] = useState([])
  const [q, setQ] = useState('')
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)
  const [showCreate, setShowCreate] = useState(false)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4000) }

  const load = async (kw = q) => {
    setLoading(true)
    try {
      const r = await api.tempInvoices(kw)
      setRows(r.items)
    } catch (e) { flash(false, e.message) }
    finally { setLoading(false) }
  }

  useEffect(() => { load('') }, [])

  const act = async (fn, label) => {
    try {
      const r = await fn()
      flash(true, r?.msg || `${label} thành công!`)
      load()
    } catch (e) { flash(false, e.message) }
  }

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h2 className="card-title">Quản lý Mẫu hóa đơn &amp; Dải số (Invoice_TempInvoice)</h2>
          <div className="muted">Quản lý ký hiệu, mẫu số, dải số phát hành và trạng thái sử dụng mẫu hóa đơn</div>
        </div>
        <div className="row">
          <button className="btn ghost sm" disabled={rows.length === 0} onClick={() => downloadCsvRows('mau_hoa_don.csv', rows)}>Xuất CSV</button>
          <button className="btn sm" onClick={() => setShowCreate(true)}>+ Tạo mẫu hóa đơn</button>
        </div>
      </div>

      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="filter-bar">
        <div className="f-item" style={{ flex: 1 }}>
          <label>Tìm kiếm (Mã mẫu / Tên mẫu / Ký hiệu / MST)</label>
          <input value={q} onChange={e => setQ(e.target.value)} onKeyDown={e => e.key === 'Enter' && load(q)} placeholder="Tìm mẫu hóa đơn..." />
        </div>
        <button className="btn sm" onClick={() => load(q)}>Tìm kiếm</button>
        <button className="btn gray sm" onClick={() => { setQ(''); load('') }}>Làm mới</button>
      </div>

      <div className="table-wrap">
        <table>
          <thead>
            <tr>
              <th>Mã mẫu</th>
              <th>Tên mẫu hóa đơn</th>
              <th>MST</th>
              <th>Loại / Mẫu / Ký hiệu</th>
              <th className="right">Dải số</th>
              <th className="right">Đã dùng / Còn</th>
              <th>Trạng thái</th>
              <th>Hiệu lực</th>
              <th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {loading && <tr><td colSpan={9} className="center muted" style={{ padding: 20 }}>Đang tải...</td></tr>}
            {!loading && rows.length === 0 && <tr><td colSpan={9} className="center muted" style={{ padding: 20 }}>Chưa có mẫu hóa đơn.</td></tr>}
            {!loading && rows.map(t => (
              <tr key={t.id}>
                <td className="mono"><b>{t.tInvoiceCode}</b></td>
                <td>{t.tInvoiceName}</td>
                <td className="mono">{t.mst || t.nntMst || '—'}</td>
                <td className="mono">{t.invoiceType} · {t.formNo} / <b>{t.symbol}</b></td>
                <td className="right mono">{t.startInvoiceNo} → {t.endInvoiceNo}</td>
                <td className="right mono">{t.qtyUsed} / <b>{t.qtyRemain}</b></td>
                <td><StatusBadge value={t.status} /></td>
                <td>{fmtDate(t.effDateStart)}</td>
                <td>
                  <div className="row">
                    {t.status === 'DRAFT' && (
                      <button className="btn success xs" onClick={() => act(() => api.tempInvoiceIssued(t.id), 'Phát hành mẫu')}>Phát hành</button>
                    )}
                    {t.status === 'ISSUED' && (
                      <button className="btn warning xs" onClick={() => act(() => api.tempInvoiceInactive(t.id, '0'), 'Ngưng dùng')}>Ngưng</button>
                    )}
                    {t.status !== 'CANCELLED' && (
                      <button className="btn danger xs" onClick={() => act(() => api.tempInvoiceCancel(t.id, 'Hủy từ SPA'), 'Hủy mẫu')}>Hủy</button>
                    )}
                  </div>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      {showCreate && (
        <TempInvoiceCreateModal
          onClose={() => setShowCreate(false)}
          onSaved={(text) => { setShowCreate(false); flash(true, text); load() }}
        />
      )}
    </div>
  )
}

function TempInvoiceCreateModal({ onClose, onSaved }) {
  const [f, setF] = useState({
    nntId: '', mst: '0101243150', tInvoiceCode: '', tInvoiceName: '',
    invoiceType: '01GTKT', formNo: '1', symbol: '1C26TAA',
    invoiceTGroupCode: 'INVOICETEMGROUP_CUSTOMIZE', startInvoiceNo: 1, endInvoiceNo: 1000, flagCqtCode: 'C'
  })
  const [saving, setSaving] = useState(false)
  const [err, setErr] = useState('')

  const submit = async (e) => {
    e.preventDefault(); setErr(''); setSaving(true)
    try {
      const payload = {
        ...f,
        nntId: f.nntId ? Number(f.nntId) : null,
        startInvoiceNo: Number(f.startInvoiceNo) || 1,
        endInvoiceNo: Number(f.endInvoiceNo) || 1000,
      }
      const r = await api.tempInvoiceCreate(payload)
      onSaved(r.msg || 'Đã tạo mẫu hóa đơn mới!')
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal
      title="Tạo mới Mẫu hóa đơn (Invoice_TempInvoice)"
      size="wide"
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="submit" form="tpl-create-form" className="btn" disabled={saving}>{saving ? 'Đang lưu...' : 'Lưu mẫu hóa đơn'}</button>
        </>
      }
    >
      <form id="tpl-create-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
        <div className="form-grid">
          <PickerField
            label="Người nộp thuế (MST)"
            type="nnt"
            required
            value={f.mst}
            onChange={v => setF({ ...f, mst: v })}
            onPickRow={row => setF(p => ({ ...p, mst: getPropCI(row, 'mst') || p.mst, nntId: getPropCI(row, 'id') || '' }))}
          />
          <div><label>Mã mẫu hóa đơn *</label><input value={f.tInvoiceCode} onChange={e => setF({ ...f, tInvoiceCode: e.target.value })} placeholder="MAU_2026_01" required /></div>
          <div><label>Tên mẫu hóa đơn *</label><input value={f.tInvoiceName} onChange={e => setF({ ...f, tInvoiceName: e.target.value })} placeholder="Hóa đơn GTGT mẫu chuẩn" required /></div>
          <PickerField label="Loại hóa đơn" type="invoiceType" value={f.invoiceType} onChange={v => setF({ ...f, invoiceType: v })} />
          <PickerField label="Nhóm mẫu thiết kế" type="tempGroup" value={f.invoiceTGroupCode} onChange={v => setF({ ...f, invoiceTGroupCode: v })} />
          <div><label>Mẫu số</label><input value={f.formNo} onChange={e => setF({ ...f, formNo: e.target.value })} /></div>
          <div><label>Ký hiệu *</label><input value={f.symbol} onChange={e => setF({ ...f, symbol: e.target.value })} required /></div>
          <div><label>Từ số</label><input type="number" value={f.startInvoiceNo} onChange={e => setF({ ...f, startInvoiceNo: e.target.value })} /></div>
          <div><label>Đến số</label><input type="number" value={f.endInvoiceNo} onChange={e => setF({ ...f, endInvoiceNo: e.target.value })} /></div>
        </div>
      </form>
    </Modal>
  )
}
