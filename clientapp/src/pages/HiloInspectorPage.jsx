/**
 * HiloInspectorPage.jsx — Trung tâm Kiểm định XML TT78 2.1.0, Chữ ký số XAdES-BES & Hàng đợi Truyền nhận Hilo CQT (202/203/204/301).
 */
import React, { useEffect, useMemo, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { api, buildTableExportPayload, fmtDateTime } from '../api'
import { Icon } from '../components/EnterprisePrimitives'
import { Flash, Pager, RecordDetailModal, StatusBadge } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/index.js'

export default function HiloInspectorPage() {
  const [searchParams] = useSearchParams()
  const initialCode = searchParams.get('code') || ''
  const [invoices, setInvoices] = useState([])
  const [selectedId, setSelectedId] = useState('')
  const [inspectData, setInspectData] = useState(null)
  const [inspectLoading, setInspectLoading] = useState(false)

  const [queue, setQueue] = useState([])
  const [summary, setSummary] = useState({ accepted202: 0, accepted203: 0, rejected204: 0, notice301: 0, retryPending: 0 })
  const [statusFilter, setStatusFilter] = useState('')
  const [codeFilter, setCodeFilter] = useState(initialCode)
  const [msgType, setMsgType] = useState('200')
  // QĐ 1450/QĐ-TCT: mã phản hồi do CQT trả về, người dùng không được tự chọn.
  const MSG_CODES = [
    ['200', 'Thông điệp gửi hóa đơn có mã của CQT'],
    ['202', 'CQT đã cấp mã / tiếp nhận hóa đơn'],
    ['203', 'CQT tiếp nhận hóa đơn không mã'],
    ['204', 'CQT từ chối / thông báo lỗi'],
    ['300', 'Thông điệp gửi thông báo sai sót 04/SS'],
    ['301', 'CQT tiếp nhận thông báo sai sót 04/SS'],
  ]
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(15)

  const [detailRec, setDetailRec] = useState(null)
  const [busy, setBusy] = useState('')
  const [msg, setMsg] = useState(null)

  const flash = (ok, text) => {
    setMsg({ ok, text })
    if (ok) setTimeout(() => setMsg(null), 5000)
  }

  const loadQueue = async (st = statusFilter, rc = codeFilter) => {
    try {
      const r = await api.hiloQueue({ status: st, responseCode: rc })
      setQueue(r.items || [])
      if (r.summary) setSummary(r.summary)
    } catch (e) {
      flash(false, e.message)
    }
  }

  const runValidate = async (id) => {
    if (!id) return
    setInspectLoading(true)
    try {
      const res = await api.invoiceHiloValidate(Number(id))
      setInspectData(res)
    } catch (e) {
      flash(false, e.message)
    } finally {
      setInspectLoading(false)
    }
  }

  useEffect(() => {
    api.invoicesSearch({ page: 1, pageSize: 50 })
      .then(r => {
        const list = r.items || []
        setInvoices(list)
        if (list.length > 0) {
          const firstId = String(list[0].id)
          setSelectedId(firstId)
          runValidate(firstId)
        }
      })
      .catch(e => flash(false, e.message))
    loadQueue('', initialCode)
  }, [])

  useEffect(() => {
    const nextCode = searchParams.get('code') || ''
    if (nextCode !== codeFilter) {
      setCodeFilter(nextCode)
      loadQueue(statusFilter, nextCode)
    }
  }, [searchParams])

  const handlePush = async () => {
    if (!selectedId) return flash(false, 'Vui lòng chọn hóa đơn cần truyền Hilo CQT.')
    setBusy('push')
    try {
      const r = await api.hiloPush({
        invoiceId: Number(selectedId),
        messageType: msgType,
      })
      flash(r.ok !== false, r.msg || 'Đã đẩy thông điệp vào hàng đợi Hilo CQT.')
      await loadQueue(statusFilter, codeFilter)
      await runValidate(selectedId)
    } catch (e) {
      flash(false, e.message)
    } finally {
      setBusy('')
    }
  }

  const handleRetryOne = async (id) => {
    setBusy(`retry-${id}`)
    try {
      const r = await api.hiloRetry(id)
      flash(r.ok, r.msg || 'Đã thực hiện Retry thông điệp.')
      await loadQueue(statusFilter, codeFilter)
    } catch (e) {
      flash(false, e.message)
    } finally {
      setBusy('')
    }
  }

  const handleRetryAll = async () => {
    setBusy('retry-all')
    try {
      const r = await api.hiloRetryAll()
      flash(true, r.msg || `Đã thử lại ${r.retried} thông điệp.`)
      await loadQueue(statusFilter, codeFilter)
    } catch (e) {
      flash(false, e.message)
    } finally {
      setBusy('')
    }
  }

  const totalPages = Math.max(1, Math.ceil(queue.length / pageSize))
  const safePage = Math.min(page, totalPages)
  const pagedQueue = useMemo(() => {
    const start = (safePage - 1) * pageSize
    return queue.slice(start, start + pageSize)
  }, [queue, safePage, pageSize])

  const exportQueuePayload = () => buildTableExportPayload(
    'Hàng đợi Truyền nhận Hilo CQT UAT (202/203/204/301)',
    queue,
    [
      { key: 'mtDiep', label: 'Mã thông điệp' },
      { key: 'messageType', label: 'Loại TĐ' },
      { key: 'responseCode', label: 'Mã KQ CQT' },
      { key: 'symbol', label: 'Ký hiệu' },
      { key: 'invoiceNo', label: 'Số HĐ' },
      { key: 'status', label: 'Trạng thái' },
      { key: 'attemptCount', label: 'Số lần thử' },
      { label: 'Chữ ký XAdES', format: r => r.signatureValid ? 'Hợp lệ' : 'Chưa xác thực' },
      { key: 'responseDetail', label: 'Chi tiết phản hồi' },
    ],
    `Tổng ${queue.length} thông điệp truyền nhận Hilo CQT`,
    'minitvan-hilo-cqt-queue'
  )

  useVinaPageExport({
    label: 'Hàng đợi Hilo CQT (202/203/204/301)',
    onExcel: () => api.exportTableExcel(exportQueuePayload()).catch(e => flash(false, e.message)),
    onPdf: () => api.exportTablePdf(exportQueuePayload(), { inline: true }).catch(e => flash(false, e.message)),
  }, [queue])

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 16 }}>
      <div className="card">
        <div className="card-header">
          <div>
            <h2 className="card-title">
              <Icon name="shield" size={18} />
              XML TT78 2.1.0 · Ký số XAdES-BES &amp; Kiểm định Hilo CQT UAT
            </h2>
            <div className="muted">
              Kiểm tra 12 tiêu chí TT78 PBan 2.1.0, xác thực chữ ký XMLDSig/XAdES-BES và vận hành hàng đợi thử lại thông điệp 202 / 203 / 204 / 301
            </div>
          </div>
          <div className="row">
            {selectedId && (
              <button
                type="button"
                className="btn ghost sm"
                onClick={() => api.invoiceXmlDownload(Number(selectedId), `invoice-${selectedId}-tt78-2.1.0.xml`).catch(e => flash(false, e.message))}
              >
                Tải XML 2.1.0 (.xml)
              </button>
            )}
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <div className="kpi-grid" style={{ marginBottom: 14 }}>
          <div className="kpi">
            <div className="kpi-top"><span className="kpi-label">Cấp mã CQT (202)</span><span className="badge success">202</span></div>
            <div className="kpi-val">{summary.accepted202}</div>
            <div className="kpi-sub"><span>HĐ có mã xác thực</span></div>
          </div>
          <div className="kpi">
            <div className="kpi-top"><span className="kpi-label">Chuyển DL không mã (203)</span><span className="badge info">203</span></div>
            <div className="kpi-val">{summary.accepted203}</div>
            <div className="kpi-sub"><span>Thông điệp 203 đã nhận</span></div>
          </div>
          <div className="kpi">
            <div className="kpi-top"><span className="kpi-label">Từ chối / Lỗi (204)</span><span className="badge danger">204</span></div>
            <div className="kpi-val">{summary.rejected204}</div>
            <div className="kpi-sub"><span>Chờ xử lý / Retry: {summary.retryPending}</span></div>
          </div>
          <div className="kpi">
            <div className="kpi-top"><span className="kpi-label">TB Sai sót 04/SS (301)</span><span className="badge warning">301</span></div>
            <div className="kpi-val">{summary.notice301}</div>
            <div className="kpi-sub"><span>Phản hồi tiếp nhận 301</span></div>
          </div>
        </div>

        <div className="filter-bar">
          <div className="f-item" style={{ minWidth: 260, flex: 1 }}>
            <label>Chọn Hóa đơn kiểm định TT78 2.1.0</label>
            <select
              value={selectedId}
              onChange={e => { setSelectedId(e.target.value); runValidate(e.target.value) }}
            >
              {invoices.length === 0 && <option value="">-- Chưa có hóa đơn --</option>}
              {invoices.map(inv => (
                <option key={inv.id} value={inv.id}>
                  #{inv.id} · {inv.symbol}-{inv.no || 'Chưa cấp'} · {inv.buyerName} ({Number(inv.total || 0).toLocaleString('vi-VN')} đ)
                </option>
              ))}
            </select>
          </div>
          <div className="f-item" style={{ minWidth: 180 }}>
            <label>Loại thông điệp gửi</label>
            <select value={msgType} onChange={e => setMsgType(e.target.value)}>
              <option value="200">200 — HĐ có mã CQT (202)</option>
              <option value="203">203 — HĐ không mã (203)</option>
              <option value="300">300 — TB Sai sót 04/SS (301)</option>
            </select>
          </div>
          <button type="button" className="btn ghost sm" disabled={!selectedId || inspectLoading} onClick={() => runValidate(selectedId)}>
            {inspectLoading ? 'Đang kiểm định...' : 'Kiểm định 12 tiêu chí'}
          </button>
          <button type="button" className="btn sm" disabled={!selectedId || busy === 'push'} onClick={handlePush}>
            {busy === 'push' ? 'Đang truyền...' : 'Đẩy Hilo CQT UAT'}
          </button>
        </div>

        <div className="muted" style={{ fontSize: 12, marginBottom: 8 }}>
          <b>Bảng mã thông điệp theo QĐ 1450/QĐ-TCT:</b>{' '}
          {MSG_CODES.map(([c, d]) => (
            <span key={c} style={{ marginRight: 12 }}><span className="pill">{c}</span> {d}</span>
          ))}
        </div>

        {inspectData && (
          <div style={{ display: 'grid', gridTemplateColumns: 'minmax(0, 1.25fr) minmax(0, 1fr)', gap: 14, marginTop: 12 }}>
            <div>
              <div className="row" style={{ marginBottom: 8, justifyContent: 'space-between' }}>
                <div className="row" style={{ gap: 6 }}>
                  <span className={`badge ${inspectData.readyForHilo ? 'success' : 'warning'}`}>
                    PBan {inspectData.pBanVersion || '2.1.0'}
                  </span>
                  <span className={`badge ${inspectData.signatureValid ? 'success' : 'danger'}`}>
                    {inspectData.signatureValid ? 'XAdES-BES CheckSignature: HỢP LỆ' : 'XAdES-BES: LỖI'}
                  </span>
                  <span className="pill"><b>{inspectData.passedCount}/{inspectData.totalChecks}</b> tiêu chí đạt</span>
                </div>
                <span className="mono muted" style={{ fontSize: 11 }}>{inspectData.hiloUatEndpoint}</span>
              </div>
              <div className="table-wrap" style={{ maxHeight: 340, overflowY: 'auto' }}>
                <table>
                  <thead>
                    <tr>
                      <th>Tiêu chí kiểm định TT78 2.1.0 / Hilo</th>
                      <th>Giá trị</th>
                      <th style={{ width: 90 }}>KQ</th>
                    </tr>
                  </thead>
                  <tbody>
                    {(inspectData.checklist || []).map(item => (
                      <tr key={item.code}>
                        <td>
                          <div><b>{item.label}</b></div>
                          <div className="muted" style={{ fontSize: 11.5 }}>{item.detail}</div>
                        </td>
                        <td className="mono" style={{ fontSize: 11.5, maxWidth: 220, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }} title={item.value}>
                          {item.value || '—'}
                        </td>
                        <td>
                          <span className={`badge ${item.status === 'PASS' ? 'success' : item.status === 'WARN' ? 'warning' : 'danger'}`}>
                            {item.status === 'PASS' ? 'Đạt' : item.status === 'WARN' ? 'Cảnh báo' : 'Không đạt'}
                          </span>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>

            <div>
              <div style={{ fontWeight: 700, fontSize: 12.5, marginBottom: 8 }}>
                XML &lt;TDiep&gt; đã ký XAdES-BES (&lt;Signature xmlns=&quot;xmldsig#&quot;&gt;)
              </div>
              <pre
                className="mono"
                style={{
                  margin: 0,
                  padding: 12,
                  background: '#0f172a',
                  color: '#e2e8f0',
                  borderRadius: 8,
                  fontSize: 11,
                  lineHeight: 1.45,
                  height: 340,
                  overflow: 'auto',
                  whiteSpace: 'pre-wrap',
                  wordBreak: 'break-word'
                }}
              >
                {inspectData.xml}
              </pre>
            </div>
          </div>
        )}
      </div>

      <div className="card">
        <div className="card-header">
          <div>
            <h3 className="card-title">Hàng đợi Truyền nhận &amp; Thử lại Thông điệp (202 / 203 / 204 / 301)</h3>
            <div className="muted">Theo dõi phản hồi Hilo CQT UAT, kiểm tra mã băm SHA-256 &amp; kích hoạt Retry thông điệp lỗi 204</div>
          </div>
          <div className="row">
            <select
              value={statusFilter}
              onChange={e => { setStatusFilter(e.target.value); setPage(1); loadQueue(e.target.value, codeFilter) }}
              style={{ height: 32, borderRadius: 6, border: '1px solid var(--border)', padding: '0 8px' }}
            >
              <option value="">Tất cả trạng thái</option>
              <option value="ACCEPTED">Đã chấp nhận</option>
              <option value="RETRY_SCHEDULED">Chờ thử lại</option>
              <option value="FAILED">Lỗi quá số lần thử</option>
            </select>
            <select
              value={codeFilter}
              onChange={e => { setCodeFilter(e.target.value); setPage(1); loadQueue(statusFilter, e.target.value) }}
              style={{ height: 32, borderRadius: 6, border: '1px solid var(--border)', padding: '0 8px' }}
            >
              <option value="">Tất cả mã KQ</option>
              <option value="202">202 — Cấp mã CQT</option>
              <option value="203">203 — HĐ không mã</option>
              <option value="204">204 — CQT Từ chối</option>
              <option value="301">301 — TB 04/SS</option>
            </select>
            <button type="button" className="btn sm" disabled={busy === 'retry-all'} onClick={handleRetryAll}>
              {busy === 'retry-all' ? 'Đang thử lại...' : 'Thử lại tất cả hàng đợi'}
            </button>
          </div>
        </div>

        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Mã thông điệp</th>
                <th>Loại / KQ</th>
                <th>Hóa đơn</th>
                <th>Trạng thái</th>
                <th>Lần thử</th>
                <th>XAdES-BES</th>
                <th>Chi tiết phản hồi / Lỗi</th>
                <th>Cập nhật</th>
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {pagedQueue.length === 0 && (
                <tr><td colSpan={9} className="center muted" style={{ padding: 20 }}>Chưa có thông điệp truyền nhận.</td></tr>
              )}
              {pagedQueue.map(item => (
                <tr key={item.id} className="clickable" onDoubleClick={() => setDetailRec(item)} title="Nhấp đúp để xem chi tiết">
                  <td className="mono" style={{ fontSize: 11.5 }}>{item.mtDiep}</td>
                  <td>
                    <span className="pill">{item.messageType}</span>{' '}
                    <span className={`badge ${item.responseCode === '204' ? 'danger' : 'success'}`}>{item.responseCode}</span>
                  </td>
                  <td className="mono">{item.symbol}-{item.invoiceNo || item.invoiceCode}</td>
                  <td><StatusBadge value={item.status} /></td>
                  <td className="tnum">{item.attemptCount} / {item.maxAttempts}</td>
                  <td>
                    <span className={`badge ${item.signatureValid ? 'success' : 'danger'}`}>
                      {item.signatureValid ? 'Hợp lệ' : 'Không hợp lệ'}
                    </span>
                  </td>
                  <td style={{ maxWidth: 280 }}>{item.responseDetail || item.lastError || '—'}</td>
                  <td className="tnum">{fmtDateTime(item.lastAttemptAt || item.createdAt)}</td>
                  <td>
                    {item.status !== 'ACCEPTED' ? (
                      <button
                        type="button"
                        className="btn xs"
                        disabled={busy === `retry-${item.id}`}
                        onClick={() => handleRetryOne(item.id)}
                      >
                        {busy === `retry-${item.id}` ? 'Đang gửi...' : 'Thử lại ngay'}
                      </button>
                    ) : (
                      <span className="muted" style={{ fontSize: 12 }}>Hoàn tất</span>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        <Pager
          page={safePage}
          pageSize={pageSize}
          total={queue.length}
          onPage={setPage}
          onPageSize={(nextSize) => { setPageSize(nextSize); setPage(1) }}
        />
      </div>
      {detailRec && <RecordDetailModal title={`Thông điệp ${detailRec.mtDiep || detailRec.id}`} item={detailRec} onClose={() => setDetailRec(null)} />}
    </div>
  )
}
