/**
 * TempInvoicesPage.jsx — Quản lý Mẫu hóa đơn, Dải số & Thiết kế Nhóm mẫu hóa đơn (ViewCreate / ViewUpdate).
 */
import React, { useEffect, useState } from 'react'
import { api, buildTableExportPayload, downloadCsvRows, fmtDate } from '../api'
import { Flash, Modal, PickerField, StatusBadge, getPropCI } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/index.js'

/**
 * Trang quản lý Mẫu hóa đơn, Dải số phát hành & Nhóm mẫu hóa đơn.
 */
export default function TempInvoicesPage() {
  const [tab, setTab] = useState('temps')
  const [rows, setRows] = useState([])
  const [groups, setGroups] = useState([])
  const [q, setQ] = useState('')
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)
  const [showCreate, setShowCreate] = useState(false)
  const [pickedTemp, setPickedTemp] = useState(null)
  const [groupModal, setGroupModal] = useState(null) // null | { mode: 'create' | 'update', item? }

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4000) }

  const load = async (kw = q) => {
    setLoading(true)
    try {
      const [r, g] = await Promise.all([
        api.tempInvoices(kw),
        api.list('/invoice-temp-groups', { q: kw }).catch(() => ({ items: [] })),
      ])
      setRows(r.items)
      setGroups(g.items)
    } catch (e) { flash(false, e.message) }
    finally { setLoading(false) }
  }

  useEffect(() => { load('') }, [])

  const buildTempExport = () => tab === 'groups'
    ? buildTableExportPayload(
        'Danh sách Nhóm Mẫu Hóa đơn (InvoiceTempGroup)',
        groups,
        [
          { key: 'invoiceTGroupCode', label: 'Mã nhóm mẫu' },
          { key: 'invoiceTGroupName', label: 'Tên nhóm mẫu' },
          { key: 'mst', label: 'MST' },
          { key: 'vatType', label: 'Loại VAT' },
          { key: 'ttType', label: 'Thông tư' },
          { key: 'specPrdType', label: 'Kiểu hàng hóa' },
          { key: 'flagActive', label: 'Trạng thái' },
        ],
        `Tổng ${groups.length} nhóm mẫu hóa đơn`,
        'minitvan-nhom-mau-hoa-don'
      )
    : buildTableExportPayload(
        'Danh sách Mẫu Hóa đơn & Dải số Phát hành',
        rows,
        [
          { key: 'tInvoiceCode', label: 'Mã mẫu' },
          { key: 'tInvoiceName', label: 'Tên mẫu hóa đơn' },
          { key: 'mst', label: 'MST' },
          { key: 'invoiceType', label: 'Loại HĐ' },
          { key: 'formNo', label: 'Mẫu số' },
          { key: 'symbol', label: 'Ký hiệu' },
          { key: 'startInvoiceNo', label: 'Từ số' },
          { key: 'endInvoiceNo', label: 'Đến số' },
          { key: 'qtyRemain', label: 'Còn lại' },
          { key: 'status', label: 'Trạng thái' },
        ],
        `Tổng ${rows.length} mẫu hóa đơn`,
        'minitvan-mau-hoa-don-dai-so'
      )

  useVinaPageExport({
    label: tab === 'groups' ? 'Nhóm Mẫu Hóa đơn' : 'Mẫu Hóa đơn & Dải số',
    onExcel: () => api.exportTableExcel(buildTempExport()).catch(e => flash(false, e.message)),
    onPdf: () => api.exportTablePdf(buildTempExport(), { inline: true }).catch(e => flash(false, e.message)),
  }, [tab, rows, groups])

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
          <h2 className="card-title">Quản lý Mẫu hóa đơn, Dải số &amp; Nhóm mẫu</h2>
          <div className="muted">Quản lý ký hiệu, dải số phát hành và thiết kế Nhóm mẫu hóa đơn kèm trường tùy chỉnh</div>
        </div>
        <div className="row">
          <button className="btn ghost sm" disabled={rows.length === 0} onClick={() => downloadCsvRows('mau_hoa_don.csv', rows)}>Xuất CSV</button>
          <button className="btn ghost sm" onClick={() => setGroupModal({ mode: 'create' })}>+ Tạo Nhóm mẫu</button>
          <button className="btn sm" onClick={() => setShowCreate(true)}>+ Tạo Mẫu hóa đơn</button>
        </div>
      </div>

      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="tabs">
        <button type="button" className={`tab-btn ${tab === 'temps' ? 'active' : ''}`} onClick={() => setTab('temps')}>Mẫu hóa đơn &amp; Dải số ({rows.length})</button>
        <button type="button" className={`tab-btn ${tab === 'groups' ? 'active' : ''}`} onClick={() => setTab('groups')}>Thiết kế Nhóm mẫu ({groups.length})</button>
      </div>

      <div className="filter-bar">
        <div className="f-item" style={{ flex: 1 }}>
          <label>Tìm kiếm (Mã / Tên mẫu / Ký hiệu / MST)</label>
          <input value={q} onChange={e => setQ(e.target.value)} onKeyDown={e => e.key === 'Enter' && load(q)} placeholder="Tìm mẫu hoặc nhóm mẫu..." />
        </div>
        <button className="btn sm" onClick={() => load(q)}>Tìm kiếm</button>
        <button className="btn gray sm" onClick={() => { setQ(''); load('') }}>Làm mới</button>
      </div>

      {tab === 'temps' && (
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
                <tr key={t.id} className="clickable" onClick={() => setPickedTemp(t)} onDoubleClick={() => setPickedTemp(t)} title="Nhấp đúp để xem chi tiết">
                  <td className="mono"><b>{t.tInvoiceCode}</b></td>
                  <td>{t.tInvoiceName}</td>
                  <td className="mono">{t.mst || t.nntMst || '—'}</td>
                  <td className="mono">{t.invoiceType} · {t.formNo} / <b>{t.symbol}</b></td>
                  <td className="right mono">{t.startInvoiceNo} → {t.endInvoiceNo}</td>
                  <td className="right mono">{t.qtyUsed} / <b>{t.qtyRemain}</b></td>
                  <td><StatusBadge value={t.status} /></td>
                  <td className="tnum">{fmtDate(t.effDateStart)}</td>
                  <td>
                    <div className="row" onClick={e => e.stopPropagation()}>
                      <button type="button" className="btn ghost xs" onClick={() => setPickedTemp(t)}>Chi tiết</button>
                      {t.status === 'DRAFT' && (
                        <button className="btn success xs" onClick={() => act(() => api.tempInvoiceIssued(t.id), 'Phát hành mẫu')}>Phát hành</button>
                      )}
                      {t.status === 'ISSUED' && (
                        <button className="btn warning xs" onClick={() => act(() => api.tempInvoiceInactive(t.id, '0'), 'Ngưng dùng')}>Ngưng</button>
                      )}
                      {t.status !== 'CANCELLED' && (
                        <button className="btn danger xs" onClick={() => act(() => api.tempInvoiceCancel(t.id, 'Hủy từ cổng TVAN'), 'Hủy mẫu')}>Hủy</button>
                      )}
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {tab === 'groups' && (
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Mã nhóm mẫu</th>
                <th>Tên nhóm mẫu hóa đơn</th>
                <th>MST</th>
                <th>Loại VAT</th>
                <th>Thông tư</th>
                <th>Kiểu hàng hóa</th>
                <th>Trạng thái</th>
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {groups.length === 0 && <tr><td colSpan={8} className="center muted">Chưa có nhóm mẫu nào.</td></tr>}
              {groups.map(g => (
                <tr key={g.id || g.invoiceTGroupCode} className="clickable" onClick={() => setGroupModal({ mode: 'update', item: g })} onDoubleClick={() => setGroupModal({ mode: 'update', item: g })} title="Nhấp đúp để xem chi tiết">
                  <td className="mono"><b>{g.invoiceTGroupCode}</b></td>
                  <td>{g.invoiceTGroupName}</td>
                  <td className="mono">{g.mst || '—'}</td>
                  <td><span className="pill">{g.vatType}</span></td>
                  <td>{g.ttType}</td>
                  <td className="mono">{g.specPrdType}</td>
                  <td><StatusBadge value={g.flagActive} /></td>
                  <td onClick={e => e.stopPropagation()}>
                    <button className="btn ghost xs" onClick={() => setGroupModal({ mode: 'update', item: g })}>Thiết kế / Sửa</button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {pickedTemp && (
        <Modal
          title={`Chi tiết Mẫu hóa đơn — ${pickedTemp.tInvoiceCode}`}
          size="wide"
          onClose={() => setPickedTemp(null)}
          footer={
            <>
              {pickedTemp.status === 'DRAFT' && (
                <button className="btn success sm" onClick={() => { act(() => api.tempInvoiceIssued(pickedTemp.id), 'Phát hành mẫu'); setPickedTemp(null) }}>Phát hành mẫu</button>
              )}
              {pickedTemp.status === 'ISSUED' && (
                <button className="btn warning sm" onClick={() => { act(() => api.tempInvoiceInactive(pickedTemp.id, '0'), 'Ngưng dùng'); setPickedTemp(null) }}>Ngưng sử dụng</button>
              )}
              {pickedTemp.status !== 'CANCELLED' && (
                <button className="btn danger sm" onClick={() => { act(() => api.tempInvoiceCancel(pickedTemp.id, 'Hủy từ cổng TVAN'), 'Hủy mẫu'); setPickedTemp(null) }}>Hủy mẫu</button>
              )}
              <button className="btn gray sm" onClick={() => setPickedTemp(null)}>Đóng</button>
            </>
          }
        >
          <div className="dl">
            <div className="dl-item"><span className="k">Mã mẫu hóa đơn</span><span className="v mono">{pickedTemp.tInvoiceCode}</span></div>
            <div className="dl-item"><span className="k">Tên mẫu</span><span className="v">{pickedTemp.tInvoiceName}</span></div>
            <div className="dl-item"><span className="k">MST đơn vị</span><span className="v mono">{pickedTemp.mst || pickedTemp.nntMst || '—'}</span></div>
            <div className="dl-item"><span className="k">Loại / Mẫu / Ký hiệu</span><span className="v mono">{pickedTemp.invoiceType} · {pickedTemp.formNo} / {pickedTemp.symbol}</span></div>
            <div className="dl-item"><span className="k">Dải số phát hành</span><span className="v mono">{pickedTemp.startInvoiceNo} → {pickedTemp.endInvoiceNo}</span></div>
            <div className="dl-item"><span className="k">Đã dùng / Còn lại</span><span className="v tnum">{pickedTemp.qtyUsed} / <b>{pickedTemp.qtyRemain}</b></span></div>
            <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><StatusBadge value={pickedTemp.status} /></span></div>
            <div className="dl-item"><span className="k">Ngày hiệu lực</span><span className="v tnum">{fmtDate(pickedTemp.effDateStart)}</span></div>
          </div>
        </Modal>
      )}

      {showCreate && (
        <TempInvoiceCreateModal
          onClose={() => setShowCreate(false)}
          onSaved={(text) => { setShowCreate(false); flash(true, text); load() }}
        />
      )}

      {groupModal && (
        <TempGroupBuilderModal
          mode={groupModal.mode}
          initial={groupModal.item}
          onClose={() => setGroupModal(null)}
          onSaved={(text) => { setGroupModal(null); flash(true, text); load() }}
        />
      )}
    </div>
  )
}

/**
 * Modal thiết kế Nhóm mẫu hóa đơn kèm chọn trường tùy chỉnh (ViewCreate / ViewUpdate).
 */
function TempGroupBuilderModal({ mode, initial, onClose, onSaved }) {
  const isUpdate = mode === 'update'
  const [f, setF] = useState({
    invoiceTGroupCode: initial?.invoiceTGroupCode || '',
    invoiceTGroupName: initial?.invoiceTGroupName || '',
    mst: initial?.mst || '0101243150',
    vatType: initial?.vatType || '1VAT',
    specPrdType: initial?.specPrdType || 'SPEC',
    filePathThumbnail: initial?.filePathThumbnail || '/uploads/logos/logo-dongdo-auto.png',
    invoiceTGroupBody: initial?.invoiceTGroupBody || '<div class="tpl-header">HÓA ĐƠN GIÁ TRỊ GIA TĂNG</div>',
    flagActive: initial?.flagActive !== '0',
  })
  const [meta, setMeta] = useState({ sellerFields: {}, buyerFields: {}, invoiceCustomFields: [], invoiceDtlCustomFields: [] })
  const [selectedFields, setSelectedFields] = useState(new Set())
  const [saving, setSaving] = useState(false)
  const [err, setErr] = useState('')

  useEffect(() => {
    api.tempGroupMetadata(isUpdate ? initial?.invoiceTGroupCode : '').then(r => {
      const m = r.metadata || {}
      setMeta(m)
      setSelectedFields(new Set(m.selectedFieldNames || []))
    }).catch(() => {})
  }, [isUpdate, initial?.invoiceTGroupCode])

  const toggleField = (name) => {
    setSelectedFields(prev => {
      const n = new Set(prev)
      if (n.has(name)) n.delete(name); else n.add(name)
      return n
    })
  }

  const submit = async (e) => {
    e.preventDefault(); setErr(''); setSaving(true)
    try {
      const fields = Array.from(selectedFields).map(name => ({
        dbFieldName: name,
        tcfType: name.startsWith('InvoiceDCF') ? 'Detail' : 'Master',
      }))
      const payload = { ...f, flagActive: f.flagActive ? '1' : '0', fields }
      const r = isUpdate
        ? await api.tempGroupBuilderUpdate(f.invoiceTGroupCode, payload)
        : await api.tempGroupBuilderCreate(payload)
      onSaved(r.msg)
    } catch (ex) {
      setErr(ex.message)
    } finally {
      setSaving(false)
    }
  }

  return (
    <Modal
      title={isUpdate ? `Cập nhật Nhóm mẫu: ${f.invoiceTGroupCode}` : 'Tạo mới Nhóm mẫu Hóa đơn'}
      size="xl"
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="submit" form="tgroup-builder-form" className="btn" disabled={saving}>{saving ? 'Đang lưu...' : 'Lưu Nhóm mẫu'}</button>
        </>
      }
    >
      <form id="tgroup-builder-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
        <div className="form-grid">
          <div>
            <label>Mã nhóm mẫu *</label>
            <input value={f.invoiceTGroupCode} readOnly={isUpdate} onChange={e => setF({ ...f, invoiceTGroupCode: e.target.value })} placeholder="MAU_DN_2026" required />
          </div>
          <div>
            <label>Tên nhóm mẫu *</label>
            <input value={f.invoiceTGroupName} onChange={e => setF({ ...f, invoiceTGroupName: e.target.value })} placeholder="Mẫu hóa đơn GTGT tùy chỉnh" required />
          </div>
          <PickerField label="MST đơn vị" type="nnt" value={f.mst} onChange={v => setF({ ...f, mst: v })} />
          <div>
            <label>Loại VAT</label>
            <select value={f.vatType} onChange={e => setF({ ...f, vatType: e.target.value })}>
              <option value="1VAT">1VAT</option>
              <option value="nVAT">nVAT</option>
            </select>
          </div>
          <div>
            <label>Kiểu hàng hóa</label>
            <select value={f.specPrdType} onChange={e => setF({ ...f, specPrdType: e.target.value })}>
              <option value="SPEC">SPEC</option>
              <option value="PRODUCT_ID">PRODUCT_ID</option>
            </select>
          </div>
          <div>
            <label>Link ảnh Logo</label>
            <input value={f.filePathThumbnail} onChange={e => setF({ ...f, filePathThumbnail: e.target.value })} />
          </div>
        </div>

        <div className="section-h">Chọn các trường hiển thị trên mẫu hóa đơn ({selectedFields.size} trường)</div>
        <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 12, marginBottom: 12 }}>
          <div style={{ padding: 10, border: '1px solid var(--border)', borderRadius: 8 }}>
            <div style={{ fontWeight: 700, fontSize: 12.5, marginBottom: 6, color: 'var(--brand)' }}>Thông tin Bên bán</div>
            {Object.entries(meta.sellerFields || {}).map(([k, v]) => (
              <label key={k} style={{ display: 'flex', alignItems: 'center', gap: 6, marginBottom: 4, fontWeight: 500 }}>
                <input type="checkbox" checked={selectedFields.has(k)} onChange={() => toggleField(k)} />
                <span>{v} <span className="muted mono">({k})</span></span>
              </label>
            ))}
          </div>
          <div style={{ padding: 10, border: '1px solid var(--border)', borderRadius: 8 }}>
            <div style={{ fontWeight: 700, fontSize: 12.5, marginBottom: 6, color: 'var(--brand)' }}>Thông tin Bên mua</div>
            {Object.entries(meta.buyerFields || {}).map(([k, v]) => (
              <label key={k} style={{ display: 'flex', alignItems: 'center', gap: 6, marginBottom: 4, fontWeight: 500 }}>
                <input type="checkbox" checked={selectedFields.has(k)} onChange={() => toggleField(k)} />
                <span>{v} <span className="muted mono">({k})</span></span>
              </label>
            ))}
          </div>
        </div>

        <div>
          <label>Mã thiết kế HTML mẫu (InvoiceTGroupBody)</label>
          <textarea rows={3} className="mono" value={f.invoiceTGroupBody} onChange={e => setF({ ...f, invoiceTGroupBody: e.target.value })} />
        </div>
      </form>
    </Modal>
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
      title="Tạo mới Mẫu hóa đơn"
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
