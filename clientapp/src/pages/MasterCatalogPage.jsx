import React, { useEffect, useMemo, useState } from 'react'
import { useNavigate, useParams } from 'react-router-dom'
import { api, buildTableExportPayload, downloadCsvRows } from '../api'
import {
  Flash,
  Modal,
  Pager,
  StatusBadge,
  TvanInlineMediaBox,
  buildTvanSvgDataUrl,
  loadTvanMediaBundle,
  resolveTvanThumb,
  saveTvanMediaBundle,
} from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/index.js'

export default function MasterCatalogPage() {
  const { catalogKey } = useParams()
  const navigate = useNavigate()

  const [summary, setSummary] = useState([])
  const [summaryMeta, setSummaryMeta] = useState({ totalCatalogs: 23, totalRecords: 0 })
  const [activeKey, setActiveKey] = useState(catalogKey || 'nnt-list')
  const [meta, setMeta] = useState(null)
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(15)
  const [q, setQ] = useState('')
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)
  const [detailRow, setDetailRow] = useState(null)
  const [editModal, setEditModal] = useState(null)
  const [mediaTick, setMediaTick] = useState(0)

  const flash = (ok, text) => {
    setMsg({ ok, text })
    if (ok) setTimeout(() => setMsg(null), 4000)
  }

  useEffect(() => {
    if (catalogKey) setActiveKey(catalogKey)
  }, [catalogKey])

  const loadSummary = async () => {
    try {
      const r = await api.masterCatalogSummary()
      setSummary(r.items || [])
      setSummaryMeta({ totalCatalogs: r.totalCatalogs || 23, totalRecords: r.totalRecords || 0 })
    } catch (e) {
      flash(false, e?.message || 'Không tải được thống kê danh mục Master.')
    }
  }

  const loadList = async (k = activeKey, p = page, kw = q, ps = pageSize) => {
    setLoading(true)
    try {
      const r = await api.masterCatalogList(k, { q: kw, page: p, pageSize: ps })
      setMeta({
        key: r.key,
        title: r.title,
        legacyFolder: r.legacyFolder,
        sourceFile: r.sourceFile,
        columns: r.columns || [],
        fields: r.fields || [],
      })
      setRows(r.items || [])
      setTotal(r.total || 0)
    } catch (e) {
      flash(false, e.message)
      setRows([])
      setTotal(0)
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => { loadSummary() }, [])

  useEffect(() => {
    setPage(1)
    setQ('')
    setDetailRow(null)
    setEditModal(null)
    loadList(activeKey, 1, '', pageSize)
  }, [activeKey])

  useEffect(() => {
    loadList(activeKey, page, q, pageSize)
  }, [page, pageSize])

  const columns = useMemo(() => meta?.columns || [], [meta])
  const fields = useMemo(() => meta?.fields || [], [meta])

  const exportPayload = () => buildTableExportPayload(
    `Danh mục Master — ${meta?.title || activeKey}`,
    rows,
    columns.map(c => ({ key: c.key, label: c.label })),
    `Nguồn: ${meta?.legacyFolder || ''} (${meta?.sourceFile || ''})`,
    `master-${activeKey}`
  )

  useVinaPageExport({
    label: `Master: ${meta?.title || activeKey}`,
    onExcel: () => api.exportTableExcel(exportPayload()).catch(e => flash(false, e.message)),
    onPdf: () => api.exportTablePdf(exportPayload(), { inline: true }).catch(e => flash(false, e.message)),
  }, [activeKey, meta, rows, columns])

  const openCreate = () => {
    const init = {}
    fields.forEach(f => {
      init[f.name] = f.defaultVal ?? ''
    })
    setEditModal({ mode: 'create', row: init })
  }

  const openEdit = (row) => {
    const init = {}
    fields.forEach(f => {
      init[f.name] = row[f.name] ?? f.defaultVal ?? ''
    })
    setEditModal({ mode: 'edit', id: row.id, row: init })
  }

  const handleDelete = async (row) => {
    try {
      const r = await api.masterCatalogDelete(activeKey, row.id)
      flash(true, r.msg || `Đã xóa bản ghi #${row.id}.`)
      setDetailRow(null)
      loadList(activeKey, page, q, pageSize)
      loadSummary()
    } catch (e) {
      flash(false, e.message)
    }
  }

  return (
    <div>
      {!catalogKey && (
        <div className="card" style={{ marginBottom: 14 }}>
          <div className="card-header">
            <div>
              <h2 className="card-title">Danh mục Master TVAN ({summaryMeta.totalCatalogs} bảng · {summaryMeta.totalRecords} bản ghi)</h2>
              <div className="muted">Chuyển đổi 1:1 toàn bộ Master Data từ 2018.5.TVAN — chọn một danh mục bên dưới để thao tác CRUD, tìm kiếm và xuất Excel/PDF</div>
            </div>
          </div>
          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(235px, 1fr))', gap: 10 }}>
            {summary.map(c => {
              const isAct = c.key === activeKey
              return (
                <button
                  key={c.key}
                  type="button"
                  onClick={() => navigate(`/master-catalog/${c.key}`)}
                  style={{
                    textAlign: 'left',
                    padding: '10px 12px',
                    borderRadius: 8,
                    border: '1px solid',
                    borderColor: isAct ? 'var(--brand)' : 'var(--border)',
                    background: isAct ? 'var(--brand-soft)' : '#fff',
                    cursor: 'pointer',
                  }}
                >
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 6 }}>
                    <span className="mono" style={{ fontSize: 11, fontWeight: 700, color: 'var(--brand)' }}>{c.legacyFolder}</span>
                    <span className="pill">{c.count} dòng</span>
                  </div>
                  <div style={{ fontWeight: 700, fontSize: 13, marginTop: 4, color: 'var(--text)' }}>{c.title}</div>
                  <div className="muted" style={{ fontSize: 11, marginTop: 2, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>{c.sourceFile}</div>
                </button>
              )
            })}
          </div>
        </div>
      )}

      <div className="card">
        <div className="card-header">
          <div>
            <h2 className="card-title">
              {meta?.title || activeKey} <span className="pill">{meta?.legacyFolder || 'Master'}</span>
            </h2>
            <div className="muted">
              Nguồn 1:1: <span className="mono">{meta?.sourceFile || '—'}</span> · Lưu trữ bền vững SQLite / PostgreSQL
            </div>
          </div>
          <div className="row">
            <select
              value={activeKey}
              onChange={e => navigate(`/master-catalog/${e.target.value}`)}
              style={{ height: 32, borderRadius: 6, border: '1px solid var(--border)', padding: '0 8px', fontSize: 12.5 }}
            >
              {summary.length === 0 && <option value="">-- Đang tải danh mục --</option>}
              {summary.map(c => (
                <option key={c.key} value={c.key}>{c.legacyFolder} — {c.title} ({c.count})</option>
              ))}
            </select>
            <button type="button" className="btn ghost sm" disabled={rows.length === 0} onClick={() => downloadCsvRows(`master-${activeKey}.csv`, rows)}>
              Xuất CSV
            </button>
            <button type="button" className="btn sm" onClick={openCreate}>+ Thêm mới</button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <div className="filter-bar">
          <div className="f-item" style={{ flex: 1, minWidth: 260 }}>
            <label>Tìm kiếm nhanh trong {meta?.title || activeKey}</label>
            <input
              value={q}
              onChange={e => setQ(e.target.value)}
              onKeyDown={e => e.key === 'Enter' && (setPage(1), loadList(activeKey, 1, q, pageSize))}
              placeholder="Nhập mã, tên, MST hoặc từ khóa bất kỳ..."
            />
          </div>
          <button type="button" className="btn sm" onClick={() => { setPage(1); loadList(activeKey, 1, q, pageSize) }}>Tìm kiếm</button>
          <button type="button" className="btn gray sm" onClick={() => { setQ(''); setPage(1); loadList(activeKey, 1, '', pageSize) }}>Làm mới</button>
        </div>

        <div className="table-wrap" data-media-tick={mediaTick}>
          <table>
            <thead>
              <tr>
                <th style={{ width: 58 }}>Ảnh</th>
                <th>ID</th>
                {columns.map(c => <th key={c.key}>{c.label}</th>)}
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {loading && (
                <tr><td colSpan={columns.length + 3} className="center muted" style={{ padding: 20 }}>Đang tải dữ liệu...</td></tr>
              )}
              {!loading && rows.length === 0 && (
                <tr><td colSpan={columns.length + 3} className="center muted" style={{ padding: 20 }}>Chưa có dữ liệu phù hợp.</td></tr>
              )}
              {!loading && rows.map(row => {
                const scope = `master:${activeKey}:${row.id}`
                const savedMedia = loadTvanMediaBundle(scope)
                const rowTitle = row.name || row.title || row.nntName || row.tInvoiceName || meta?.title || activeKey
                const rowCode = row.code || row.mst || row.tInvoiceCode || `#${row.id}`
                const thumbSrc = resolveTvanThumb(savedMedia.images || row.filePathThumbnail || '', {
                  title: rowTitle,
                  code: rowCode,
                  subtitle: meta?.legacyFolder || activeKey,
                  kind: /temp/i.test(activeKey) ? 'template' : 'product',
                })
                return (
                <tr key={row.id} className="clickable" onClick={() => setDetailRow(row)} onDoubleClick={() => setDetailRow(row)} title="Nhấp đúp để xem chi tiết">
                  <td>
                    <img
                      src={thumbSrc}
                      alt={rowTitle}
                      style={{ width: 46, height: 32, objectFit: 'cover', borderRadius: 6, border: '1px solid var(--border)', display: 'block', background: '#f8fafc' }}
                      onError={(e) => { e.currentTarget.onerror = null; e.currentTarget.src = buildTvanSvgDataUrl({ title: rowTitle, code: rowCode }) }}
                    />
                  </td>
                  <td className="mono">{row.id}</td>
                  {columns.map(c => {
                    const val = row[c.key]
                    const kLow = c.key.toLowerCase()
                    if (kLow.includes('status') || kLow === 'flagactive' || kLow === 'flagnotify') {
                      return <td key={c.key}><StatusBadge value={val} /></td>
                    }
                    const isMono = kLow.includes('code') || kLow === 'mst' || kLow.includes('id') || kLow.includes('serial') || kLow.includes('number')
                    return (
                      <td key={c.key} className={isMono ? 'mono' : ''}>
                        {val === null || val === undefined || val === '' ? '—' : String(val)}
                      </td>
                    )
                  })}
                  <td>
                    <div className="row" onClick={e => e.stopPropagation()}>
                      <button type="button" className="btn ghost xs" onClick={() => setDetailRow(row)}>Chi tiết</button>
                      <button type="button" className="btn ghost xs" onClick={() => openEdit(row)}>Sửa</button>
                      <button type="button" className="btn danger xs" onClick={() => handleDelete(row)}>Xóa</button>
                    </div>
                  </td>
                </tr>
              )})}
            </tbody>
          </table>
        </div>

        <Pager
          page={page}
          pageSize={pageSize}
          total={total}
          onPage={setPage}
          onPageSize={(nextSize) => { setPageSize(nextSize); setPage(1) }}
        />
      </div>

      {detailRow && (
        <Modal
          title={`Chi tiết — ${meta?.title || activeKey} (#${detailRow.id})`}
          size="wide"
          onClose={() => setDetailRow(null)}
          footer={
            <>
              <button type="button" className="btn sm" onClick={() => { const r = detailRow; setDetailRow(null); openEdit(r) }}>Chỉnh sửa</button>
              <button type="button" className="btn danger sm" onClick={() => handleDelete(detailRow)}>Xóa bản ghi</button>
              <button type="button" className="btn gray sm" onClick={() => setDetailRow(null)}>Đóng</button>
            </>
          }
        >
          <div className="dl">
            {Object.entries(detailRow).map(([k, v]) => {
              const f = fields.find(x => x.name.toLowerCase() === k.toLowerCase()) || columns.find(x => x.key.toLowerCase() === k.toLowerCase())
              const label = f?.label || k
              return (
                <div key={k} className="dl-item">
                  <span className="k">{label}</span>
                  <span className="v">{v === null || v === undefined || v === '' ? '—' : String(v)}</span>
                </div>
              )
            })}
          </div>
          <TvanInlineMediaBox
            title={detailRow.name || detailRow.tInvoiceName || meta?.title || activeKey}
            heading="Ảnh chứng từ / Video hướng dẫn / Tài liệu PDF Master"
            fallbackMeta={{ title: meta?.title || activeKey, code: `#${detailRow.id}`, kind: /temp/i.test(activeKey) ? 'template' : 'product' }}
            bundle={loadTvanMediaBundle(`master:${activeKey}:${detailRow.id}`)}
            onChange={(next) => {
              saveTvanMediaBundle(`master:${activeKey}:${detailRow.id}`, next)
              setMediaTick(t => t + 1)
            }}
          />
        </Modal>
      )}

      {editModal && (
        <MasterEditModal
          title={meta?.title || activeKey}
          fields={fields}
          mode={editModal.mode}
          editId={editModal.id}
          initialRow={editModal.row}
          catalogKey={activeKey}
          onClose={() => setEditModal(null)}
          onSaved={(text) => {
            setEditModal(null)
            flash(true, text)
            loadList(activeKey, page, q, pageSize)
            loadSummary()
          }}
        />
      )}
    </div>
  )
}

function MasterEditModal({ title, fields, mode, editId, initialRow, catalogKey, onClose, onSaved }) {
  const [form, setForm] = useState({ ...initialRow })
  const [err, setErr] = useState('')
  const [saving, setSaving] = useState(false)
  const scope = `master:${catalogKey}:${editId || 'new'}`
  const [mediaBundle, setMediaBundle] = useState(() => loadTvanMediaBundle(scope))

  const submit = async (e) => {
    e.preventDefault()
    setSaving(true)
    setErr('')
    try {
      const res = mode === 'create'
        ? await api.masterCatalogCreate(catalogKey, form)
        : await api.masterCatalogUpdate(catalogKey, editId, form)
      saveTvanMediaBundle(scope, mediaBundle)
      onSaved(res?.msg || (mode === 'create' ? 'Tạo mới thành công!' : 'Cập nhật thành công!'))
    } catch (ex) {
      setErr(ex.message)
    } finally {
      setSaving(false)
    }
  }

  return (
    <Modal title={`${mode === 'create' ? 'Thêm mới' : 'Chỉnh sửa'} — ${title}`} size="wide" onClose={onClose}>
      <form onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
        <div className="grid2">
          {fields.map(f => (
            <div className="field" key={f.name}>
              <label>{f.label}{f.required && <span style={{ color: 'var(--danger)' }}> *</span>}</label>
              <input
                type={f.type === 'number' ? 'number' : f.type === 'date' ? 'date' : 'text'}
                value={form[f.name] ?? ''}
                required={f.required && mode === 'create'}
                onChange={e => setForm(prev => ({ ...prev, [f.name]: e.target.value }))}
              />
            </div>
          ))}
        </div>
        <TvanInlineMediaBox
          title={title}
          heading="Ảnh chứng từ / Video / Tài liệu PDF"
          fallbackMeta={{ title, code: String(editId || catalogKey), kind: /temp/i.test(catalogKey) ? 'template' : 'product' }}
          bundle={mediaBundle}
          onChange={setMediaBundle}
        />
        <div className="row" style={{ marginTop: 14, justifyContent: 'flex-end' }}>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="submit" className="btn" disabled={saving}>{saving ? 'Đang lưu...' : 'Lưu dữ liệu'}</button>
        </div>
      </form>
    </Modal>
  )
}
