import React, { useEffect, useMemo, useRef, useState } from 'react'
import { useParams } from 'react-router-dom'
import { api, buildTableExportPayload, downloadCsvRows } from '../api'
import { CATALOG_REGISTRY } from '../data/catalogRegistry'
import {
  Flash,
  Modal,
  Pager,
  PickerField,
  StatusBadge,
  TvanInlineMediaBox,
  buildTvanSvgDataUrl,
  getPropCI,
  loadTvanMediaBundle,
  resolveTvanThumb,
  saveTvanMediaBundle,
} from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/index.js'

function isTvanMediaModule(mod) {
  if (!mod) return false
  if (mod.mediaEnabled) return true
  const id = String(mod.id || '').toLowerCase()
  return /product|template|temp|invoice|promo|customer/.test(id)
}

function getTvanMediaScope(mod, row, rowKey = '') {
  const k = rowKey || getPropCI(row, mod?.keyParam) || getPropCI(row, 'specCode') || getPropCI(row, 'templateCode') || getPropCI(row, 'invoiceTGroupCode') || getPropCI(row, 'id') || ''
  return k ? `${mod?.id || 'tvan'}:${String(k)}` : ''
}

function detectPickerType(fieldName = '') {
  const n = fieldName.toLowerCase()
  if (n === 'mst' || n === 'taxcode' || n === 'sellermst') return 'nnt'
  if (n === 'provincecode') return 'province'
  if (n === 'districtcode') return 'district'
  if (n === 'govtaxid') return 'govTaxId'
  if (n === 'dlcode') return 'dealer'
  if (n === 'invoicetgroupcode') return 'tempGroup'
  if (n === 'tinvoicecode') return 'tempInvoice'
  if (n === 'invoicetype') return 'invoiceType'
  if (n === 'speccode') return 'productId'
  if (n === 'usercode') return 'sysUser'
  if (n === 'groupcode') return 'sysGroup'
  return null
}

const HIDDEN_COLS = new Set([
  'id', 'nntId', 'orgId', 'logLuDTimeUtc', 'logLUDTimeUTC', 'logLuBy', 'logLUBy',
  'networkId', 'networkID', 'passwordHash', 'xmlFileSpec', 'XMLFileSpec'
])

export default function GenericModulePage() {
  const { moduleId } = useParams()
  const mod = useMemo(() => CATALOG_REGISTRY.find(x => x.id === moduleId) || CATALOG_REGISTRY[0], [moduleId])

  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [page, setPage] = useState(1)
  const [filters, setFilters] = useState({})
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)
  const [detailRow, setDetailRow] = useState(null)
  const [editModal, setEditModal] = useState(null)
  const [mediaTick, setMediaTick] = useState(0)
  const hasMediaThumb = useMemo(() => isTvanMediaModule(mod), [mod])

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4000) }

  const prevModIdRef = useRef(null)
  const reqSeqRef = useRef(0)

  const load = async (p = page, f = filters) => {
    if (!mod) return
    const seq = ++reqSeqRef.current
    setLoading(true)
    try {
      const lp = mod.listPath || mod.path
      const r = await api.list(lp, { ...f, page: p, pageSize: 15 })
      if (seq !== reqSeqRef.current) return
      setRows(r.items); setTotal(r.total)
    } catch (e) {
      if (seq !== reqSeqRef.current) return
      flash(false, e.message); setRows([]); setTotal(0)
    }
    finally {
      if (seq === reqSeqRef.current) setLoading(false)
    }
  }

  useEffect(() => {
    if (prevModIdRef.current !== mod?.id) {
      prevModIdRef.current = mod?.id
      setFilters({})
      setRows([])
      setTotal(0)
      setMsg(null)
      setEditModal(null)
      setDetailRow(null)
      if (page !== 1) {
        setPage(1)
      } else {
        load(1, {})
      }
      return
    }
    load(page, filters)
  }, [mod?.id, page])

  const displayRows = useMemo(() => {
    if (rows.length <= 15) return rows
    const start = (page - 1) * 15
    return rows.slice(start, start + 15)
  }, [rows, page])

  const cols = useMemo(() => {
    if (rows.length > 0) {
      const keys = Object.keys(rows[0]).filter(k => {
        const v = rows[0][k]
        if (v !== null && typeof v === 'object') return false
        return !HIDDEN_COLS.has(k)
      })
      return keys.slice(0, 8)
    }
    return mod.fields.slice(0, 7).map(f => f.name)
  }, [rows, mod])

  const fieldLabelMap = useMemo(() => {
    const map = {}
    ;(mod?.fields || []).forEach(f => { map[f.name.toLowerCase()] = f.label })
    return map
  }, [mod])

  useVinaPageExport({
    label: mod?.title || 'Danh mục TVAN',
    onExcel: () => api.exportTableExcel(buildTableExportPayload(
      mod?.title || 'Danh mục TVAN',
      rows,
      cols.map(c => ({ key: c, label: fieldLabelMap[c.toLowerCase()] || c })),
      `Phân hệ ${mod?.group || ''}`,
      `minitvan-${mod?.id || 'catalog'}`
    )).catch(e => flash(false, e.message)),
    onPdf: () => api.exportTablePdf(buildTableExportPayload(
      mod?.title || 'Danh mục TVAN',
      rows,
      cols.map(c => ({ key: c, label: fieldLabelMap[c.toLowerCase()] || c })),
      `Phân hệ ${mod?.group || ''}`,
      `minitvan-${mod?.id || 'catalog'}`
    ), { inline: true }).catch(e => flash(false, e.message)),
  }, [mod?.id, rows, cols, fieldLabelMap])

  if (!mod) return <div className="card">Không tìm thấy phân hệ.</div>

  const getRowKey = (row) => {
    const val = getPropCI(row, mod.keyParam)
    if (val !== undefined && val !== null && val !== '') return String(val)
    const firstKey = Object.keys(row).find(k => k.toLowerCase().endsWith('code') || k.toLowerCase() === 'id')
    return firstKey ? String(row[firstKey]) : ''
  }

  const doDelete = async (row) => {
    const k = getRowKey(row)
    if (!k) return flash(false, 'Không xác định được khóa bản ghi để xóa.')
    try {
      await api.remove(mod.path, k)
      flash(true, `Đã xóa bản ghi ${k}!`)
      setDetailRow(null)
      load(page, filters)
    } catch (e) { flash(false, e.message) }
  }

  const doAction = async (row, act) => {
    const k = getRowKey(row)
    try {
      await api.action(mod.path, k, act, {})
      flash(true, `Đã thực hiện ${act} cho ${k}!`)
      setDetailRow(null)
      load(page, filters)
    } catch (e) { flash(false, e.message) }
  }

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h2 className="card-title">{mod.title}</h2>
          <div className="muted">Phân hệ {mod.group} · Nhấp vào từng dòng để xem chi tiết đầy đủ</div>
        </div>
        <div className="row">
          {mod.hasExport && (
            <button className="btn ghost sm" disabled={rows.length === 0} onClick={() => downloadCsvRows(`${mod.id}.csv`, rows)}>
              Xuất CSV
            </button>
          )}
          {mod.canCreate && (
            <button className="btn sm" onClick={() => {
              const init = {}
              mod.fields.forEach(f => { init[f.name] = f.defaultVal || (f.name.toLowerCase() === 'flagactive' ? '1' : '') })
              setEditModal({ mode: 'create', row: init })
            }}>+ Thêm mới</button>
          )}
        </div>
      </div>

      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="filter-bar">
        {(mod.filters.length > 0 ? mod.filters : [{ name: 'q', label: 'Từ khóa', type: 'text' }]).map(fl => {
          const ptype = detectPickerType(fl.name)
          if (ptype) {
            return (
              <div className="f-item" key={fl.name} style={{ minWidth: 195 }}>
                <PickerField label={fl.label} type={ptype} value={filters[fl.name] || ''}
                  onChange={v => setFilters(prev => ({ ...prev, [fl.name]: v }))} />
              </div>
            )
          }
          return (
            <div className="f-item" key={fl.name}>
              <label>{fl.label}</label>
              <input
                type={fl.type === 'date' ? 'date' : fl.type === 'number' ? 'number' : 'text'}
                value={filters[fl.name] || ''}
                onChange={e => setFilters(prev => ({ ...prev, [fl.name]: e.target.value }))}
                onKeyDown={e => e.key === 'Enter' && (setPage(1), load(1, filters))}
              />
            </div>
          )
        })}
        <button className="btn sm" onClick={() => { setPage(1); load(1, filters) }}>Tìm kiếm</button>
        <button className="btn gray sm" onClick={() => { setFilters({}); setPage(1); load(1, {}) }}>Làm mới</button>
      </div>

      <div className="table-wrap" data-media-tick={mediaTick}>
        <table>
          <thead>
            <tr>
              {hasMediaThumb && <th style={{ width: 60 }}>Ảnh</th>}
              {cols.map(c => <th key={c}>{fieldLabelMap[c.toLowerCase()] || c}</th>)}
              <th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {loading && <tr><td colSpan={cols.length + (hasMediaThumb ? 2 : 1)} className="center muted" style={{ padding: 20 }}>Đang tải...</td></tr>}
            {!loading && displayRows.length === 0 && <tr><td colSpan={cols.length + (hasMediaThumb ? 2 : 1)} className="center muted" style={{ padding: 20 }}>Chưa có dữ liệu.</td></tr>}
            {!loading && displayRows.map((row, idx) => {
              const rKey = getRowKey(row)
              const scope = hasMediaThumb ? getTvanMediaScope(mod, row, rKey) : ''
              const savedMedia = hasMediaThumb ? loadTvanMediaBundle(scope) : null
              const rowTitle = getPropCI(row, 'msSpecName') || getPropCI(row, 'templateName') || getPropCI(row, 'invoiceTGroupName') || getPropCI(row, 'customerNntName') || mod?.title || 'TVAN'
              const rowCode = getPropCI(row, 'specCode') || getPropCI(row, 'templateCode') || getPropCI(row, 'invoiceTGroupCode') || rKey || mod?.code
              const thumbSrc = hasMediaThumb ? resolveTvanThumb(savedMedia?.images || getPropCI(row, 'filePathThumbnail') || '', {
                title: rowTitle,
                code: rowCode,
                subtitle: mod?.title || '',
                kind: mod?.mediaKind || 'product',
              }) : ''
              return (
              <tr key={rKey + '_' + idx} className="clickable" onClick={() => setDetailRow(row)} onDoubleClick={() => setDetailRow(row)} title="Nhấp đúp để xem chi tiết">
                {hasMediaThumb && (
                  <td>
                    <img
                      src={thumbSrc}
                      alt={rowTitle}
                      style={{ width: 46, height: 32, objectFit: 'cover', borderRadius: 6, border: '1px solid var(--border)', display: 'block', background: '#f8fafc' }}
                      onError={(e) => { e.currentTarget.onerror = null; e.currentTarget.src = buildTvanSvgDataUrl({ title: rowTitle, code: rowCode, kind: mod?.mediaKind || 'product' }) }}
                    />
                  </td>
                )}
                {cols.map(c => {
                  const val = row[c]
                  if (c.toLowerCase().includes('status') || c.toLowerCase() === 'flagactive') {
                    return <td key={c}><StatusBadge value={val} /></td>
                  }
                  return <td key={c} className={c.toLowerCase().endsWith('code') || c.toLowerCase().endsWith('no') ? 'mono' : ''}>{val === null || val === undefined || val === '' ? '—' : String(val)}</td>
                })}
                <td>
                  <div className="row" onClick={e => e.stopPropagation()}>
                    <button type="button" className="btn ghost xs" onClick={() => setDetailRow(row)}>Chi tiết</button>
                    {mod.canEdit && (
                      <button type="button" className="btn ghost xs" onClick={() => setEditModal({ mode: 'edit', row, key: rKey })}>Sửa</button>
                    )}
                    {mod.actions.map(act => (
                      <button key={act} type="button" className="btn success xs" onClick={() => doAction(row, act)}>{act}</button>
                    ))}
                    {mod.canDelete && (
                      <button type="button" className="btn danger xs" onClick={() => doDelete(row)}>Xóa</button>
                    )}
                  </div>
                </td>
              </tr>
            )})}
          </tbody>
        </table>
      </div>
      <Pager page={page} pageSize={15} total={total} onPage={setPage} />

      {detailRow && (
        <GenericDetailModal
          mod={mod}
          row={detailRow}
          rowKey={getRowKey(detailRow)}
          fieldLabelMap={fieldLabelMap}
          onClose={() => setDetailRow(null)}
          onEdit={() => {
            const r = detailRow
            setDetailRow(null)
            setEditModal({ mode: 'edit', row: r, key: getRowKey(r) })
          }}
          onAction={(act) => doAction(detailRow, act)}
          onDelete={() => doDelete(detailRow)}
          onMediaChanged={() => setMediaTick(t => t + 1)}
        />
      )}

      {editModal && (
        <GenericEditModal
          mod={mod}
          mode={editModal.mode}
          initialRow={editModal.row}
          editKey={editModal.key}
          onClose={() => setEditModal(null)}
          onSaved={(text) => { setEditModal(null); flash(true, text); load(page, filters) }}
        />
      )}
    </div>
  )
}

function GenericDetailModal({ mod, row, rowKey, fieldLabelMap, onClose, onEdit, onAction, onDelete, onMediaChanged }) {
  const entries = Object.entries(row || {}).filter(([k, v]) => {
    if (k === 'passwordHash') return false
    return v === null || typeof v !== 'object'
  })
  const scope = getTvanMediaScope(mod, row, rowKey)
  const [mediaBundle, setMediaBundle] = useState(() => loadTvanMediaBundle(scope))
  useEffect(() => { setMediaBundle(loadTvanMediaBundle(scope)) }, [scope])

  return (
    <Modal
      title={`Chi tiết ${mod.title}${rowKey ? ` — ${rowKey}` : ''}`}
      size="wide"
      onClose={onClose}
      footer={
        <>
          {mod.actions.map(act => (
            <button key={act} type="button" className="btn success sm" onClick={() => onAction(act)}>{act}</button>
          ))}
          {mod.canEdit && (
            <button type="button" className="btn sm" onClick={onEdit}>Chỉnh sửa</button>
          )}
          {mod.canDelete && (
            <button type="button" className="btn danger sm" onClick={onDelete}>Xóa bản ghi</button>
          )}
          <button type="button" className="btn gray sm" onClick={onClose}>Đóng</button>
        </>
      }
    >
      <div className="dl">
        {entries.map(([k, v]) => {
          const lbl = fieldLabelMap[k.toLowerCase()] || k
          const isStatus = k.toLowerCase().includes('status') || k.toLowerCase() === 'flagactive'
          const str = v === null || v === undefined || v === '' ? '—' : String(v)
          return (
            <div key={k} className="dl-item">
              <span className="k">{lbl}</span>
              <span className="v">
                {isStatus ? <StatusBadge value={v} /> : (
                  <span className={k.toLowerCase().endsWith('code') || k.toLowerCase().endsWith('no') ? 'mono' : ''}>
                    {str.length > 180 ? str.slice(0, 180) + '…' : str}
                  </span>
                )}
              </span>
            </div>
          )
        })}
      </div>
      <TvanInlineMediaBox
        title={getPropCI(row, 'msSpecName') || getPropCI(row, 'templateName') || mod.title}
        heading="Ảnh hàng hóa / Video hướng dẫn / Chứng từ PDF"
        fallbackMeta={{ title: mod.title, code: rowKey || mod.code, kind: mod.mediaKind || 'product' }}
        bundle={mediaBundle}
        onChange={(next) => {
          setMediaBundle(next)
          saveTvanMediaBundle(scope, next)
          onMediaChanged?.()
        }}
      />
    </Modal>
  )
}

function GenericEditModal({ mod, mode, initialRow, editKey, onClose, onSaved }) {
  const [form, setForm] = useState(() => {
    const obj = {}
    mod.fields.forEach(f => {
      const existing = getPropCI(initialRow, f.name)
      obj[f.name] = existing !== undefined && existing !== null ? String(existing) : (f.defaultVal || '')
    })
    return obj
  })
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)
  const scope = getTvanMediaScope(mod, initialRow, editKey)
  const [mediaBundle, setMediaBundle] = useState(() => loadTvanMediaBundle(scope))

  const submit = async (e) => {
    e.preventDefault(); setErr(''); setSaving(true)
    try {
      const payload = {}
      mod.fields.forEach(f => {
        const raw = form[f.name]
        if (f.type === 'number') {
          if (raw !== '' && raw !== undefined) payload[f.name] = Number(raw)
        } else if (f.type === 'checkbox') {
          payload[f.name] = raw === 'true' || raw === true
        } else {
          if (raw !== '' || f.required) payload[f.name] = raw ?? ''
        }
      })
      if (mode === 'create') {
        await api.create(mod.createPath || mod.path, payload)
        saveTvanMediaBundle(getTvanMediaScope(mod, payload, editKey), mediaBundle)
        onSaved(`Đã thêm mới ${mod.title} thành công!`)
      } else {
        await api.update(mod.path, editKey, payload)
        saveTvanMediaBundle(scope, mediaBundle)
        onSaved(`Đã cập nhật ${mod.title} (${editKey}) thành công!`)
      }
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal
      title={`${mode === 'create' ? 'Thêm mới' : 'Cập nhật'} — ${mod.title}`}
      size="wide"
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="submit" form="gen-edit-form" className="btn" disabled={saving}>
            {saving ? 'Đang lưu...' : 'Lưu dữ liệu'}
          </button>
        </>
      }
    >
      <form id="gen-edit-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
        <div className="form-grid">
          {mod.fields.map(f => {
            const isKeyEdit = mode === 'edit' && f.name.toLowerCase() === mod.keyParam.toLowerCase()
            const ptype = !isKeyEdit ? detectPickerType(f.name) : null
            if (ptype) {
              return (
                <PickerField
                  key={f.name}
                  label={f.label}
                  type={ptype}
                  required={f.required}
                  value={form[f.name]}
                  onChange={v => setForm(prev => ({ ...prev, [f.name]: v }))}
                />
              )
            }
            if (f.name.toLowerCase() === 'flagactive') {
              return (
                <div key={f.name}>
                  <label>{f.label}</label>
                  <select value={form[f.name] || '1'} onChange={e => setForm(prev => ({ ...prev, [f.name]: e.target.value }))}>
                    <option value="1">Hoạt động (1)</option>
                    <option value="0">Ngưng (0)</option>
                  </select>
                </div>
              )
            }
            return (
              <div key={f.name}>
                <label>{f.label}{f.required && <span style={{ color: 'var(--danger)' }}> *</span>}</label>
                <input
                  type={f.type === 'date' ? 'date' : f.type === 'number' ? 'number' : 'text'}
                  step={f.type === 'number' ? 'any' : undefined}
                  required={f.required}
                  readOnly={isKeyEdit}
                  value={form[f.name] ?? ''}
                  onChange={e => setForm(prev => ({ ...prev, [f.name]: e.target.value }))}
                />
              </div>
            )
          })}
        </div>
        <TvanInlineMediaBox
          title={form.msSpecName || form.templateName || mod.title}
          heading="Ảnh minh họa / Video / Tài liệu PDF đính kèm"
          fallbackMeta={{ title: mod.title, code: editKey || mod.code, kind: mod.mediaKind || 'product' }}
          bundle={mediaBundle}
          onChange={setMediaBundle}
        />
      </form>
    </Modal>
  )
}
