/**
 * DlqInspectorPage.jsx — Trung tâm Giám sát Webhook CQT/TVAN, Kiểm tra Endpoint, Xác thực HMAC-SHA256 & Phát lại Hàng đợi DLQ.
 * Thành phần: PayloadJsonViewer, WebhookReplayButton, BulkReplayBar, WebhookDeliveryDrawer.
 */
import React, { useCallback, useEffect, useMemo, useState } from 'react'
import {
  Activity,
  CheckCircle2,
  Copy,
  Eye,
  Plus,
  RefreshCw,
  RotateCcw,
  ShieldCheck,
  Zap,
} from 'lucide-react'
import { api, buildTableExportPayload } from '../api'
import { Flash, Modal } from '../components/UiKit'
import {
  VinaAuditDiffDrawer,
  VinaEmptyState,
  VinaFloatingBulkBar,
  VinaKpiStrip,
  VinaListToolbar,
  VinaSavedViewsBar,
  VinaSkeletonTable,
  useVinaPageExport,
} from '../vinacore-ui/index.js'

const APP_CODE = 'MiniTVAN'
const PAGE_SUBTITLE = 'Giám sát callback CQT/TVAN/ERP, kiểm tra Endpoint & độ trễ, xác thực chữ ký HMAC-SHA256 và phát lại hàng đợi lỗi DLQ.'

const STATUS_META = {
  Delivered: { label: 'Thành công', bg: '#dcfce7', color: '#166534', border: '#86efac' },
  Retrying: { label: 'Đang thử lại', bg: '#fef3c7', color: '#92400e', border: '#fcd34d' },
  DLQ_Failed: { label: 'Hàng đợi DLQ', bg: '#fee2e2', color: '#991b1b', border: '#fca5a5' },
}

const EVENT_LABELS = {
  'tct.message.200.sent': 'Thông điệp 200 · Gửi HĐĐT lên CQT',
  'tct.message.202.code_issued': 'Thông điệp 202 · CQT cấp mã',
  'tct.message.204.error': 'Thông điệp 204 · Phản hồi lỗi CQT',
  'tct.message.300.04ss_sent': 'Thông điệp 300 · Mẫu 04/SS-HĐĐT',
  'erp.invoice.callback': 'Callback đồng bộ hóa đơn ERP',
  'tct.webhook.ping': 'Kiểm tra kết nối Endpoint (Ping)',
}

const DIFF_FIELD_LABELS = {
  status: 'Trạng thái giao nhận',
  httpStatusCode: 'Mã phản hồi HTTP',
  retryCount: 'Số lần thử lại',
  latencyMs: 'Độ trễ phản hồi (ms)',
  signatureHeader: 'Chữ ký X-VinaCore-Signature',
  lastError: 'Chi tiết lỗi gần nhất',
  lastAttemptAtUtc: 'Thời điểm thực thi (UTC)',
  responsePayloadJson: 'Nội dung JSON phản hồi',
}

function fmtDateVi(iso) {
  if (!iso) return '—'
  try {
    return new Date(iso).toLocaleString('vi-VN', {
      day: '2-digit',
      month: '2-digit',
      year: 'numeric',
      hour: '2-digit',
      minute: '2-digit',
      second: '2-digit',
    })
  } catch {
    return iso
  }
}

function parseAttempts(jsonStr) {
  try {
    const arr = JSON.parse(jsonStr || '[]')
    return Array.isArray(arr) ? arr : []
  } catch {
    return []
  }
}

function prettyJson(raw) {
  if (!raw) return '{}'
  try {
    return JSON.stringify(JSON.parse(raw), null, 2)
  } catch {
    return raw
  }
}

function buildAuditEntries(row) {
  if (!row) return []
  const attempts = parseAttempts(row.attemptHistoryJson)
  if (attempts.length >= 2) {
    const entries = []
    for (let i = attempts.length - 1; i >= 1; i -= 1) {
      const prev = attempts[i - 1]
      const curr = attempts[i]
      entries.push({
        id: `${row.id}-att-${curr.attemptNo}`,
        actionLabel: `Phát lại lần #${curr.attemptNo} (${prev.status} → ${curr.status})`,
        actor: curr.actor || 'Vận hành TVAN',
        actorRole: 'DLQ Replay',
        timestamp: curr.timestampUtc,
        note: curr.note || '',
        before: {
          status: prev.status,
          httpStatusCode: prev.httpStatusCode,
          retryCount: prev.attemptNo,
          latencyMs: prev.latencyMs,
          signatureHeader: prev.signatureHeader,
          lastError: prev.error || 'Không có lỗi',
          lastAttemptAtUtc: prev.timestampUtc,
          responsePayloadJson: prev.responseBody,
        },
        after: {
          status: curr.status,
          httpStatusCode: curr.httpStatusCode,
          retryCount: curr.attemptNo,
          latencyMs: curr.latencyMs,
          signatureHeader: curr.signatureHeader,
          lastError: curr.error || 'Không có lỗi',
          lastAttemptAtUtc: curr.timestampUtc,
          responsePayloadJson: curr.responseBody,
        },
      })
    }
    return entries
  }
  const first = attempts[0]
  return [
    {
      id: `${row.id}-initial`,
      actionLabel: `Lần gửi #${row.retryCount} (${row.status})`,
      actor: first?.actor || 'TVAN-Dispatcher',
      actorRole: 'Webhook Worker',
      timestamp: row.lastAttemptAtUtc,
      note: row.lastError || first?.note || 'Bản ghi gửi webhook gốc chưa qua phát lại',
      before: {
        status: 'Queued',
        httpStatusCode: 0,
        retryCount: Math.max(0, row.retryCount - 1),
        latencyMs: 0,
        signatureHeader: 'Chưa ký phát lại',
        lastError: '—',
        lastAttemptAtUtc: row.createdAtUtc,
        responsePayloadJson: row.requestPayloadJson,
      },
      after: {
        status: row.status,
        httpStatusCode: row.httpStatusCode,
        retryCount: row.retryCount,
        latencyMs: row.latencyMs,
        signatureHeader: row.signatureHeader,
        lastError: row.lastError || 'Không có lỗi',
        lastAttemptAtUtc: row.lastAttemptAtUtc,
        responsePayloadJson: row.responsePayloadJson,
      },
    },
  ]
}

/**
 * PayloadJsonViewer — Hiển thị JSON Request/Response có nút Copy, chuyển định dạng đẹp/thô và badge HMAC.
 */
export function PayloadJsonViewer({ title, jsonString, signatureHeader = '', onVerifyHmac = null }) {
  const [rawMode, setRawMode] = useState(false)
  const [copied, setCopied] = useState(false)
  const displayText = useMemo(
    () => (rawMode ? (jsonString || '') : prettyJson(jsonString)),
    [jsonString, rawMode]
  )

  const copyText = async () => {
    try {
      if (navigator?.clipboard?.writeText) {
        await navigator.clipboard.writeText(displayText)
        setCopied(true)
        setTimeout(() => setCopied(false), 1800)
      }
    } catch {
      setCopied(false)
    }
  }

  return (
    <div style={{ border: '1px solid #cbd5e1', borderRadius: 10, overflow: 'hidden', background: '#0f172a', color: '#e2e8f0' }}>
      <div
        style={{
          display: 'flex',
          flexWrap: 'wrap',
          justifyContent: 'space-between',
          alignItems: 'center',
          gap: 8,
          padding: '8px 12px',
          background: '#1e293b',
          borderBottom: '1px solid #334155',
        }}
      >
        <div style={{ display: 'flex', alignItems: 'center', gap: 8, flexWrap: 'wrap' }}>
          <strong style={{ fontSize: 12, color: '#f8fafc' }}>{title}</strong>
          {signatureHeader && (
            <span
              style={{
                fontSize: 10.5,
                padding: '2px 7px',
                borderRadius: 99,
                background: 'rgba(16, 185, 129, 0.18)',
                color: '#6ee7b7',
                border: '1px solid rgba(16, 185, 129, 0.35)',
                fontFamily: 'monospace',
              }}
            >
              HMAC-SHA256
            </span>
          )}
        </div>
        <div style={{ display: 'flex', gap: 6, alignItems: 'center' }}>
          {typeof onVerifyHmac === 'function' && (
            <button
              type="button"
              className="btn ghost xs"
              style={{ background: '#0f172a', color: '#93c5fd', borderColor: '#334155' }}
              onClick={onVerifyHmac}
            >
              <ShieldCheck size={12} aria-hidden="true" />
              <span>Kiểm tra HMAC</span>
            </button>
          )}
          <button
            type="button"
            className="btn ghost xs"
            style={{ background: '#0f172a', color: '#cbd5e1', borderColor: '#334155' }}
            onClick={() => setRawMode((v) => !v)}
          >
            {rawMode ? 'Định dạng đẹp' : 'Raw'}
          </button>
          <button
            type="button"
            className="btn ghost xs"
            style={{ background: '#0f172a', color: '#cbd5e1', borderColor: '#334155' }}
            onClick={copyText}
          >
            <Copy size={12} aria-hidden="true" />
            <span>{copied ? 'Đã chép' : 'Copy'}</span>
          </button>
        </div>
      </div>
      <pre
        style={{
          margin: 0,
          padding: 12,
          fontSize: 11.5,
          lineHeight: 1.5,
          fontFamily: "'JetBrains Mono', ui-monospace, monospace",
          overflowX: 'auto',
          maxHeight: 240,
          whiteSpace: rawMode ? 'pre-wrap' : 'pre',
          wordBreak: rawMode ? 'break-all' : 'normal',
        }}
      >
        {displayText}
      </pre>
    </div>
  )
}

/**
 * WebhookReplayButton — Nút phát lại Webhook 1 bản ghi kèm trạng thái tải.
 */
export function WebhookReplayButton({ row, busy, onReplay, label = 'Phát lại' }) {
  return (
    <button
      type="button"
      className="btn xs"
      disabled={busy}
      onClick={() => onReplay(row)}
      title={`Phát lại ${row.deliveryCode} kèm chữ ký HMAC-SHA256`}
    >
      <RotateCcw size={12} aria-hidden="true" />
      <span>{busy ? 'Đang phát lại...' : label}</span>
    </button>
  )
}

/**
 * BulkReplayBar — Thanh nổi & thao tác phát lại hàng loạt bản ghi DLQ.
 */
export function BulkReplayBar({
  selectedIds,
  totalCount,
  dlqCount,
  batchBusy,
  onClearSelection,
  onSelectAll,
  onSelectAllDlq,
  onReplayBatch,
}) {
  return (
    <VinaFloatingBulkBar
      selectedCount={selectedIds.length}
      totalCount={totalCount}
      unitLabel="webhook"
      onClearSelection={onClearSelection}
      onSelectAll={onSelectAll}
      actions={[
        {
          key: 'batch-replay',
          label: `Phát lại DLQ hàng loạt (${selectedIds.length})`,
          loadingLabel: 'Đang phát lại...',
          variant: 'primary',
          loading: batchBusy,
          onClick: onReplayBatch,
        },
        {
          key: 'select-dlq',
          label: `Chỉ chọn DLQ (${dlqCount})`,
          onClick: onSelectAllDlq,
        },
      ]}
    />
  )
}

/**
 * WebhookDeliveryDrawer — Ngăn kéo chi tiết 1 webhook delivery: payload JSON, chữ ký HMAC, lịch sử attempts & phát lại.
 */
export function WebhookDeliveryDrawer({
  open,
  detail,
  loading,
  busyReplay,
  onClose,
  onReplay,
  onOpenHmac,
  onOpenDiff,
}) {
  if (!open) return null
  const row = detail?.item
  const attempts = Array.isArray(detail?.attempts) ? detail.attempts : []
  const hmac = detail?.hmac
  const st = row ? (STATUS_META[row.status] || { label: row.status, bg: '#f1f5f9', color: '#334155', border: '#cbd5e1' }) : null

  return (
    <div
      role="dialog"
      aria-modal="true"
      aria-label="Chi tiết Webhook Delivery & DLQ"
      onClick={onClose}
      style={{
        position: 'fixed',
        inset: 0,
        background: 'rgba(15, 23, 42, 0.5)',
        zIndex: 1150,
        display: 'flex',
        justifyContent: 'flex-end',
      }}
    >
      <aside
        onClick={(e) => e.stopPropagation()}
        style={{
          width: 'min(640px, 100vw)',
          maxWidth: '100vw',
          height: '100%',
          background: '#fff',
          boxShadow: '-12px 0 32px rgba(15, 23, 42, 0.22)',
          display: 'flex',
          flexDirection: 'column',
          overflow: 'hidden',
        }}
      >
        <div style={{ padding: '14px 18px', borderBottom: '1px solid #e2e8f0', display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 10 }}>
          <div style={{ minWidth: 0 }}>
            <div style={{ fontSize: 11, fontWeight: 700, textTransform: 'uppercase', color: '#00703c' }}>
              Thanh tra Webhook &amp; DLQ
            </div>
            <h3 style={{ margin: '2px 0 0', fontSize: 16 }}>
              {row ? `${row.deliveryCode} · ${row.eventType}` : 'Đang tải chi tiết...'}
            </h3>
            {row && (
              <div className="mono" style={{ fontSize: 11.5, color: '#64748b', wordBreak: 'break-all' }}>
                {row.targetUrl}
              </div>
            )}
          </div>
          <button type="button" className="btn ghost sm" onClick={onClose}>Đóng</button>
        </div>

        <div style={{ padding: 18, overflowY: 'auto', flex: 1, display: 'flex', flexDirection: 'column', gap: 14 }}>
          {loading || !row ? (
            <VinaSkeletonTable rows={4} columns={3} />
          ) : (
            <>
              <div style={{ display: 'flex', flexWrap: 'wrap', gap: 8, alignItems: 'center', justifyContent: 'space-between', padding: 12, borderRadius: 10, background: '#f8fafc', border: '1px solid #e2e8f0' }}>
                <div style={{ display: 'flex', flexWrap: 'wrap', gap: 8, alignItems: 'center' }}>
                  <span style={{ padding: '3px 9px', borderRadius: 999, fontSize: 12, fontWeight: 700, background: st.bg, color: st.color, border: `1px solid ${st.border}` }}>
                    {st.label}
                  </span>
                  <span className={`badge ${row.httpStatusCode === 200 ? 'success' : 'danger'}`}>
                    HTTP {row.httpStatusCode} · {row.latencyMs} ms
                  </span>
                  {hmac && (
                    <span className={`badge ${hmac.valid ? 'success' : 'danger'}`}>
                      <ShieldCheck size={12} aria-hidden="true" />
                      {hmac.valid ? 'HMAC-SHA256 Hợp lệ' : 'HMAC Chưa khớp'}
                    </span>
                  )}
                </div>
                <div className="row" style={{ gap: 6 }}>
                  <button type="button" className="btn ghost xs" onClick={() => onOpenDiff(row)}>
                    So sánh Diff
                  </button>
                  <WebhookReplayButton row={row} busy={busyReplay} onReplay={onReplay} label="Phát lại ngay" />
                </div>
              </div>

              {row.lastError && (
                <div style={{ padding: '10px 12px', borderRadius: 8, background: '#fef2f2', border: '1px solid #fca5a5', color: '#991b1b', fontSize: 12.5 }}>
                  <strong>Lỗi gần nhất:</strong> {row.lastError}
                </div>
              )}

              <div className="dl" style={{ marginBottom: 0 }}>
                <div className="dl-item"><span className="k">Số lần thử</span><span className="v">{row.retryCount} / {row.maxRetries}</span></div>
                <div className="dl-item"><span className="k">Tạo lúc</span><span className="v">{fmtDateVi(row.createdAtUtc)}</span></div>
                <div className="dl-item"><span className="k">Thử gần nhất</span><span className="v">{fmtDateVi(row.lastAttemptAtUtc)}</span></div>
                <div className="dl-item"><span className="k">Phát lại lúc</span><span className="v">{fmtDateVi(row.replayedAtUtc)}</span></div>
              </div>

              <PayloadJsonViewer
                title="Request Payload JSON (Gửi đi)"
                jsonString={row.requestPayloadJson}
                signatureHeader={row.signatureHeader}
                onVerifyHmac={() => onOpenHmac(row)}
              />

              <PayloadJsonViewer
                title="Response Payload JSON (Đối tác trả về)"
                jsonString={row.responsePayloadJson}
              />

              <div>
                <div className="section-h" style={{ marginTop: 4 }}>
                  Lịch sử các lần gửi ({attempts.length})
                </div>
                <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
                  {attempts.length === 0 ? (
                    <div className="muted">Chưa có log chi tiết từng lần thử.</div>
                  ) : (
                    attempts.map((a) => (
                      <div
                        key={a.id}
                        style={{
                          padding: '10px 12px',
                          borderRadius: 8,
                          border: '1px solid #e2e8f0',
                          background: '#f8fafc',
                          fontSize: 12,
                        }}
                      >
                        <div style={{ display: 'flex', justifyContent: 'space-between', flexWrap: 'wrap', gap: 6 }}>
                          <strong>
                            Lần #{a.attemptNo} · HTTP {a.httpStatusCode} ({a.latencyMs} ms)
                          </strong>
                          <span className="muted">{fmtDateVi(a.attemptedAtUtc)} · {a.actor}</span>
                        </div>
                        {a.note && <div style={{ marginTop: 3, color: '#334155' }}>{a.note}</div>}
                        {a.errorMessage && <div style={{ marginTop: 3, color: '#b91c1c' }}>{a.errorMessage}</div>}
                      </div>
                    ))
                  )}
                </div>
              </div>
            </>
          )}
        </div>
      </aside>
    </div>
  )
}

export default function DlqInspectorPage() {
  const [tab, setTab] = useState('deliveries')
  const [items, setItems] = useState([])
  const [endpoints, setEndpoints] = useState([])
  const [summary, setSummary] = useState({
    total: 0,
    delivered: 0,
    retrying: 0,
    dlqFailed: 0,
    openDeadLetters: 0,
    avgLatencyMs: 0,
    successRatePct: 0,
    activeEndpoints: 0,
    degradedEndpoints: 0,
  })
  const [eventTypes, setEventTypes] = useState([])
  const [defaultSecret, setDefaultSecret] = useState('')
  const [loading, setLoading] = useState(true)
  const [busyId, setBusyId] = useState('')
  const [batchBusy, setBatchBusy] = useState(false)
  const [pingBusyId, setPingBusyId] = useState('')
  const [pingBanner, setPingBanner] = useState(null)
  const [flash, setFlash] = useState(null)

  const [q, setQ] = useState('')
  const [statusFilter, setStatusFilter] = useState('all')
  const [eventFilter, setEventFilter] = useState('all')
  const [endpointFilter, setEndpointFilter] = useState('all')
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(10)
  const [selectedIds, setSelectedIds] = useState([])

  // Drawers & Modals
  const [drawerOpen, setDrawerOpen] = useState(false)
  const [drawerLoading, setDrawerLoading] = useState(false)
  const [drawerDetail, setDrawerDetail] = useState(null)
  const [diffTarget, setDiffTarget] = useState(null)

  const [epModalOpen, setEpModalOpen] = useState(false)
  const [epForm, setEpForm] = useState({ endpointCode: '', name: '', targetUrl: '', eventTypesCsv: 'tct.message.200.sent,erp.invoice.callback' })
  const [epSaving, setEpSaving] = useState(false)

  // Interactive HMAC-SHA256 Verifier state
  const [hmacOpen, setHmacOpen] = useState(false)
  const [hmacRowCode, setHmacRowCode] = useState('')
  const [hmacPayload, setHmacPayload] = useState('')
  const [hmacSecret, setHmacSecret] = useState('')
  const [hmacSignature, setHmacSignature] = useState('')
  const [hmacResult, setHmacResult] = useState(null)
  const [hmacBusy, setHmacBusy] = useState(false)

  const showNotice = useCallback((ok, text) => {
    setFlash({ ok, text })
  }, [])

  const loadData = useCallback(async () => {
    setLoading(true)
    try {
      const data = await api.webhookDeliveries({
        q: q.trim() || undefined,
        status: statusFilter !== 'all' ? statusFilter : undefined,
        eventType: eventFilter !== 'all' ? eventFilter : undefined,
        endpointId: endpointFilter !== 'all' ? endpointFilter : undefined,
      })
      setItems(Array.isArray(data?.items) ? data.items : [])
      setEndpoints(Array.isArray(data?.endpoints) ? data.endpoints : [])
      if (data?.summary) setSummary(data.summary)
      if (Array.isArray(data?.eventTypes)) setEventTypes(data.eventTypes)
      if (data?.defaultSecret) setDefaultSecret(data.defaultSecret)
    } catch (err) {
      showNotice(false, err?.message || 'Không thể tải Sổ Webhook & DLQ.')
    } finally {
      setLoading(false)
    }
  }, [q, statusFilter, eventFilter, endpointFilter, showNotice])

  useEffect(() => {
    loadData()
  }, [loadData])

  useEffect(() => {
    setPage(1)
  }, [q, statusFilter, eventFilter, endpointFilter, pageSize])

  useVinaPageExport({
    label: 'Sổ Webhook & DLQ',
    onExcel: () =>
      api
        .exportTableExcel(
          buildTableExportPayload(
            'Sổ Giám sát Webhook CQT/TVAN & Hàng đợi DLQ',
            items,
            [
              { key: 'deliveryCode', label: 'Mã Webhook' },
              { key: 'eventType', label: 'Sự kiện' },
              { key: 'targetUrl', label: 'URL đích' },
              { key: 'status', label: 'Trạng thái' },
              { key: 'httpStatusCode', label: 'HTTP' },
              { key: 'latencyMs', label: 'Độ trễ (ms)' },
              { key: 'retryCount', label: 'Số lần thử' },
              { key: 'lastError', label: 'Lỗi gần nhất' },
            ],
            `Tổng ${items.length} sự kiện · Thành công ${summary.successRatePct}%`,
            'minitvan-webhook-dlq'
          )
        )
        .catch((e) => showNotice(false, e.message)),
    onPdf: () =>
      api
        .exportTablePdf(
          buildTableExportPayload(
            'Sổ Giám sát Webhook CQT/TVAN & Hàng đợi DLQ',
            items,
            [
              { key: 'deliveryCode', label: 'Mã Webhook' },
              { key: 'eventType', label: 'Sự kiện' },
              { key: 'status', label: 'Trạng thái' },
              { key: 'httpStatusCode', label: 'HTTP' },
              { key: 'latencyMs', label: 'Độ trễ (ms)' },
              { key: 'retryCount', label: 'Thử lại' },
            ],
            `Tổng ${items.length} sự kiện · DLQ ${summary.dlqFailed}`,
            'minitvan-webhook-dlq'
          ),
          { inline: true }
        )
        .catch((e) => showNotice(false, e.message)),
  }, [items, summary, showNotice])

  const totalPages = Math.max(1, Math.ceil(items.length / pageSize))
  const safePage = Math.min(page, totalPages)
  const pagedItems = useMemo(
    () => items.slice((safePage - 1) * pageSize, safePage * pageSize),
    [items, safePage, pageSize]
  )

  const openDeliveryDrawer = async (row) => {
    setDrawerOpen(true)
    setDrawerLoading(true)
    try {
      const detail = await api.webhookDeliveryDetail(row.id)
      setDrawerDetail(detail)
    } catch (err) {
      showNotice(false, err?.message || 'Không tải được chi tiết webhook.')
      setDrawerOpen(false)
    } finally {
      setDrawerLoading(false)
    }
  }

  const openHmacForRow = (row) => {
    setHmacRowCode(row?.deliveryCode || 'Payload tùy chỉnh')
    setHmacPayload(row?.requestPayloadJson || '{"msgType":"200","mst":"0101243150","invoiceNo":"00001842"}')
    setHmacSecret(defaultSecret || 'whsec_vinatvan_cqt_hmac_2026')
    setHmacSignature(row?.signatureHeader || '')
    setHmacResult(null)
    setHmacOpen(true)
  }

  const runVerifyHmac = async (overridePayload, overrideSecret, overrideSig) => {
    setHmacBusy(true)
    try {
      const res = await api.webhookVerifyHmac({
        payload: overridePayload ?? hmacPayload,
        secret: overrideSecret ?? hmacSecret,
        signature: overrideSig ?? hmacSignature,
      })
      setHmacResult(res)
    } catch (err) {
      showNotice(false, err?.message || 'Lỗi kiểm tra chữ ký HMAC-SHA256.')
    } finally {
      setHmacBusy(false)
    }
  }

  const replayOne = async (row) => {
    setBusyId(row.id)
    try {
      const res = await api.webhookDeliveryReplay(row.id, {
        note: `Phát lại từ Sổ Webhook & DLQ (${row.status} → Delivered)`,
      })
      showNotice(true, res?.message || `Đã phát lại thành công ${row.deliveryCode}.`)
      setSelectedIds((prev) => prev.filter((x) => x !== row.id))
      await loadData()
      if (drawerOpen && drawerDetail?.item?.id === row.id) {
        const refreshed = await api.webhookDeliveryDetail(row.id)
        setDrawerDetail(refreshed)
      } else if (res?.item) {
        setDiffTarget(res.item)
      }
    } catch (err) {
      showNotice(false, err?.message || 'Phát lại webhook thất bại.')
    } finally {
      setBusyId('')
    }
  }

  const replayBatch = async (replayAll = false) => {
    if (!replayAll && selectedIds.length === 0) return
    setBatchBusy(true)
    try {
      const res = await api.webhookDlqReplayBatch({
        ids: replayAll ? [] : selectedIds,
        replayAllDlq: replayAll,
        note: replayAll ? 'Phát lại toàn bộ hàng đợi DLQ' : `Phát lại DLQ hàng loạt (${selectedIds.length} bản ghi)`,
      })
      showNotice(true, res?.message || `Đã phát lại thành công ${res?.replayedCount || 0} bản ghi.`)
      setSelectedIds([])
      await loadData()
    } catch (err) {
      showNotice(false, err?.message || 'Phát lại hàng loạt thất bại.')
    } finally {
      setBatchBusy(false)
    }
  }

  const testPingEndpoint = async (ep) => {
    setPingBusyId(ep.id)
    try {
      const res = await api.webhookEndpointTestPing(ep.id, { executeLiveHttp: false })
      setPingBanner({ endpoint: ep, ping: res.ping })
      showNotice(Boolean(res?.ok), res?.ping?.message || `Đã Test Ping ${ep.endpointCode}.`)
      await loadData()
    } catch (err) {
      showNotice(false, err?.message || 'Test Ping endpoint thất bại.')
    } finally {
      setPingBusyId('')
    }
  }

  const createEndpoint = async (e) => {
    e.preventDefault()
    setEpSaving(true)
    try {
      const res = await api.webhookEndpointCreate(epForm)
      showNotice(true, res?.message || 'Đã tạo Webhook Endpoint mới.')
      setEpModalOpen(false)
      setEpForm({ endpointCode: '', name: '', targetUrl: '', eventTypesCsv: 'tct.message.200.sent,erp.invoice.callback' })
      await loadData()
    } catch (err) {
      showNotice(false, err?.message || 'Không thể tạo Endpoint.')
    } finally {
      setEpSaving(false)
    }
  }

  const toggleSelect = (id) => {
    setSelectedIds((prev) => (prev.includes(id) ? prev.filter((x) => x !== id) : [...prev, id]))
  }

  const toggleSelectPage = () => {
    const pageIds = pagedItems.map((x) => x.id)
    const allChecked = pageIds.length > 0 && pageIds.every((id) => selectedIds.includes(id))
    if (allChecked) setSelectedIds((prev) => prev.filter((id) => !pageIds.includes(id)))
    else setSelectedIds((prev) => Array.from(new Set([...prev, ...pageIds])))
  }

  const selectAllDlq = () => {
    const dlqIds = items.filter((x) => x.status === 'DLQ_Failed').map((x) => x.id)
    setSelectedIds(dlqIds)
    if (dlqIds.length === 0) showNotice(true, 'Hiện không có bản ghi nào ở trạng thái Hàng đợi DLQ.')
  }

  const kpiItems = useMemo(
    () => [
      {
        key: 'all',
        label: 'Tổng Webhook',
        value: summary.total,
        tone: 'brand',
        subtext: `Độ trễ TB ${summary.avgLatencyMs} ms`,
      },
      {
        key: 'Delivered',
        label: 'Thành công',
        value: summary.delivered,
        tone: 'ok',
        delta: `${summary.successRatePct}%`,
        deltaType: 'up',
        subtext: 'HTTP 200 OK',
      },
      {
        key: 'Retrying',
        label: 'Đang thử lại',
        value: summary.retrying,
        tone: 'warn',
        subtext: 'HTTP 502 / 504 backoff',
      },
      {
        key: 'DLQ_Failed',
        label: 'Hàng đợi DLQ',
        value: summary.dlqFailed,
        tone: 'danger',
        subtext: `${summary.activeEndpoints} EP khỏe · ${summary.degradedEndpoints} EP lỗi`,
      },
    ],
    [summary]
  )

  const defaultViews = useMemo(
    () => [
      { id: 'dlq-queue', name: 'Hàng đợi DLQ cần xử lý', filters: { status: 'DLQ_Failed', eventType: 'all', q: '' }, count: summary.dlqFailed },
      { id: 'retrying-5xx', name: 'Đang thử lại (502/504)', filters: { status: 'Retrying', eventType: 'all', q: '' }, count: summary.retrying },
      { id: 'delivered-ok', name: 'Đã giao thành công', filters: { status: 'Delivered', eventType: 'all', q: '' }, count: summary.delivered },
      { id: 'tct-204', name: 'Phản hồi lỗi CQT 204', filters: { status: 'all', eventType: 'tct.message.204.error', q: '' } },
    ],
    [summary]
  )

  const currentFilters = useMemo(
    () => ({ status: statusFilter, eventType: eventFilter, q }),
    [statusFilter, eventFilter, q]
  )

  const pageAllChecked = pagedItems.length > 0 && pagedItems.every((x) => selectedIds.includes(x.id))

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 14, maxWidth: '100%', overflowX: 'hidden' }}>
      <div className="card" style={{ padding: '14px 16px', marginBottom: 0 }}>
        <div style={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', justifyContent: 'space-between', gap: 10 }}>
          <div style={{ minWidth: 0 }}>
            <h2 style={{ margin: 0, fontSize: 18, fontWeight: 700 }}>Sổ Webhook CQT/TVAN &amp; Hàng đợi DLQ (HMAC-SHA256)</h2>
            <div className="muted" style={{ fontSize: 13, marginTop: 3 }}>{PAGE_SUBTITLE}</div>
          </div>
          <div style={{ display: 'flex', flexWrap: 'wrap', gap: 8 }}>
            <button type="button" className="btn ghost sm" onClick={selectAllDlq}>
              Chọn DLQ ({summary.dlqFailed})
            </button>
            {summary.dlqFailed > 0 && (
              <button
                type="button"
                className="btn warning sm"
                disabled={batchBusy}
                onClick={() => replayBatch(true)}
              >
                <RotateCcw size={14} aria-hidden="true" />
                <span>{batchBusy ? 'Đang phát lại...' : `Phát lại tất cả DLQ (${summary.dlqFailed})`}</span>
              </button>
            )}
            <button type="button" className="btn sm" onClick={() => openHmacForRow(items[0])}>
              <ShieldCheck size={14} aria-hidden="true" />
              <span>Kiểm tra HMAC-SHA256</span>
            </button>
          </div>
        </div>
      </div>

      <Flash msg={flash} onClose={() => setFlash(null)} />

      <VinaKpiStrip
        items={kpiItems}
        activeKey={statusFilter}
        loading={loading && items.length === 0}
        onSelect={(key) => {
          setTab('deliveries')
          setStatusFilter(String(key))
        }}
      />

      <div className="tabs" style={{ marginBottom: 0 }}>
        <button type="button" className={`tab-btn ${tab === 'deliveries' ? 'active' : ''}`} onClick={() => setTab('deliveries')}>
          Nhật ký Webhook &amp; DLQ ({items.length})
        </button>
        <button type="button" className={`tab-btn ${tab === 'endpoints' ? 'active' : ''}`} onClick={() => setTab('endpoints')}>
          <Activity size={14} style={{ verticalAlign: 'middle', marginRight: 5 }} aria-hidden="true" />
          Webhook Endpoints &amp; Test Ping ({endpoints.length})
        </button>
      </div>

      {tab === 'deliveries' && (
        <>
          <VinaSavedViewsBar
            appCode={APP_CODE}
            screenKey="webhook-dlq"
            apiBaseUrl="/api/v1/saved-views"
            currentFilters={currentFilters}
            defaultViews={defaultViews}
            allLabel="Tất cả sự kiện"
            onApplyView={(f) => {
              setStatusFilter(f?.status || 'all')
              setEventFilter(f?.eventType || 'all')
              setQ(f?.q || '')
            }}
            onResetFilters={() => {
              setStatusFilter('all')
              setEventFilter('all')
              setEndpointFilter('all')
              setQ('')
            }}
          />

          <VinaListToolbar
            searchValue={q}
            onSearchChange={setQ}
            searchPlaceholder="Tìm mã webhook, loại sự kiện, URL đích, nội dung JSON..."
            filters={[
              { key: 'all', label: 'Tất cả', count: summary.total, active: statusFilter === 'all', onClick: () => setStatusFilter('all') },
              { key: 'Delivered', label: 'Thành công', count: summary.delivered, active: statusFilter === 'Delivered', onClick: () => setStatusFilter('Delivered') },
              { key: 'Retrying', label: 'Đang thử lại', count: summary.retrying, active: statusFilter === 'Retrying', onClick: () => setStatusFilter('Retrying') },
              { key: 'DLQ_Failed', label: 'Hàng đợi DLQ', count: summary.dlqFailed, active: statusFilter === 'DLQ_Failed', onClick: () => setStatusFilter('DLQ_Failed') },
            ]}
            extra={
              <div style={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', gap: 8 }}>
                <select
                  aria-label="Lọc theo Endpoint"
                  value={endpointFilter}
                  onChange={(e) => setEndpointFilter(e.target.value)}
                  style={{ width: 'auto', minWidth: 150 }}
                >
                  <option value="all">Tất cả Endpoint</option>
                  {endpoints.map((ep) => (
                    <option key={ep.id} value={ep.id}>{ep.endpointCode}</option>
                  ))}
                </select>
                <select
                  aria-label="Lọc theo loại sự kiện webhook"
                  value={eventFilter}
                  onChange={(e) => setEventFilter(e.target.value)}
                  style={{ width: 'auto', minWidth: 155 }}
                >
                  <option value="all">Tất cả loại sự kiện</option>
                  {eventTypes.map((et) => (
                    <option key={et} value={et}>{et}</option>
                  ))}
                </select>
                <button type="button" className="btn ghost sm" onClick={loadData} disabled={loading}>
                  <RefreshCw size={13} aria-hidden="true" />
                  <span>Làm mới</span>
                </button>
              </div>
            }
          />

          <div className="card" style={{ padding: 0, overflow: 'hidden', marginBottom: 0 }}>
            {loading && items.length === 0 ? (
              <div style={{ padding: 14 }}>
                <VinaSkeletonTable rows={6} columns={7} />
              </div>
            ) : pagedItems.length === 0 ? (
              <VinaEmptyState
                title="Không tìm thấy bản ghi webhook phù hợp"
                description="Thử xóa từ khóa tìm kiếm hoặc chuyển sang chế độ xem Tất cả sự kiện."
                action={{
                  label: 'Đặt lại bộ lọc',
                  onClick: () => {
                    setQ('')
                    setStatusFilter('all')
                    setEventFilter('all')
                    setEndpointFilter('all')
                  },
                }}
              />
            ) : (
              <div className="table-wrap" style={{ border: 'none', borderRadius: 0 }}>
                <table>
                  <thead>
                    <tr>
                      <th style={{ width: 34 }}>
                        <input
                          type="checkbox"
                          aria-label="Chọn tất cả trên trang"
                          checked={pageAllChecked}
                          onChange={toggleSelectPage}
                        />
                      </th>
                      <th>Mã Webhook &amp; Sự kiện</th>
                      <th>Đích nhận &amp; Chữ ký HMAC</th>
                      <th>Trạng thái</th>
                      <th>HTTP / Độ trễ</th>
                      <th>Thử lại</th>
                      <th>Cập nhật</th>
                      <th className="right">Thao tác</th>
                    </tr>
                  </thead>
                  <tbody>
                    {pagedItems.map((row) => {
                      const st = STATUS_META[row.status] || { label: row.status, bg: '#f1f5f9', color: '#334155', border: '#cbd5e1' }
                      const checked = selectedIds.includes(row.id)
                      return (
                        <tr key={row.id} style={{ background: checked ? '#eff6ff' : undefined }}>
                          <td>
                            <input
                              type="checkbox"
                              aria-label={`Chọn ${row.deliveryCode}`}
                              checked={checked}
                              onChange={() => toggleSelect(row.id)}
                            />
                          </td>
                          <td style={{ minWidth: 190 }}>
                            <div className="mono" style={{ fontWeight: 700 }}>{row.deliveryCode}</div>
                            <div style={{ marginTop: 3 }}>
                              <span className="badge info mono" style={{ fontSize: 10.5 }}>{row.eventType}</span>
                            </div>
                            {EVENT_LABELS[row.eventType] && (
                              <div className="muted" style={{ fontSize: 11, marginTop: 2 }}>{EVENT_LABELS[row.eventType]}</div>
                            )}
                          </td>
                          <td style={{ maxWidth: 260 }}>
                            <div className="mono" style={{ fontSize: 11.5, wordBreak: 'break-all' }}>{row.targetUrl}</div>
                            <div className="mono muted" style={{ fontSize: 11, marginTop: 3 }} title={row.signatureHeader}>
                              X-VinaCore-Signature: {String(row.signatureHeader || '').slice(0, 22)}…
                            </div>
                            {row.lastError && (
                              <div style={{ fontSize: 11, color: '#b91c1c', marginTop: 3 }}>{row.lastError}</div>
                            )}
                          </td>
                          <td style={{ whiteSpace: 'nowrap' }}>
                            <span
                              style={{
                                display: 'inline-flex',
                                alignItems: 'center',
                                padding: '3px 9px',
                                borderRadius: 999,
                                fontSize: 11.5,
                                fontWeight: 700,
                                background: st.bg,
                                color: st.color,
                                border: `1px solid ${st.border}`,
                              }}
                            >
                              {st.label}
                            </span>
                          </td>
                          <td className="tnum" style={{ whiteSpace: 'nowrap' }}>
                            <strong style={{ color: row.httpStatusCode === 200 ? '#15803d' : '#b91c1c' }}>
                              HTTP {row.httpStatusCode}
                            </strong>
                            <div>
                              <span className={`badge ${row.latencyMs <= 500 ? 'success' : row.latencyMs <= 3000 ? 'warning' : 'danger'}`} style={{ marginTop: 3 }}>
                                {row.latencyMs} ms
                              </span>
                            </div>
                          </td>
                          <td className="tnum" style={{ whiteSpace: 'nowrap' }}>
                            <strong>{row.retryCount}</strong> / {row.maxRetries}
                          </td>
                          <td className="tnum" style={{ fontSize: 11.5 }}>
                            <div>{fmtDateVi(row.lastAttemptAtUtc)}</div>
                            {row.replayedAtUtc && (
                              <div style={{ color: '#15803d', fontWeight: 600 }}>Đã phát lại</div>
                            )}
                          </td>
                          <td className="right">
                            <div className="row" style={{ justifyContent: 'flex-end', gap: 5 }}>
                              <button
                                type="button"
                                className="btn ghost xs"
                                onClick={() => openDeliveryDrawer(row)}
                                title="Xem JSON Payload & lịch sử lần gửi"
                              >
                                <Eye size={12} aria-hidden="true" />
                                <span>Thanh tra</span>
                              </button>
                              <button
                                type="button"
                                className="btn ghost xs"
                                onClick={() => openHmacForRow(row)}
                                title="Kiểm tra chữ ký HMAC-SHA256"
                              >
                                HMAC
                              </button>
                              <button
                                type="button"
                                className="btn ghost xs"
                                onClick={() => setDiffTarget(row)}
                                title="So sánh Diff Before/After"
                              >
                                Diff
                              </button>
                              <WebhookReplayButton row={row} busy={busyId === row.id} onReplay={replayOne} />
                            </div>
                          </td>
                        </tr>
                      )
                    })}
                  </tbody>
                </table>
              </div>
            )}

            {items.length > 0 && (
              <div className="pager" style={{ padding: '10px 14px', borderTop: '1px solid #e2e8f0', background: '#f8fafc' }}>
                <span>
                  Trang <strong>{safePage}</strong> / <strong>{totalPages}</strong> · Tổng <strong>{items.length}</strong> bản ghi
                </span>
                <div className="row">
                  <select
                    aria-label="Số dòng mỗi trang"
                    value={pageSize}
                    onChange={(e) => setPageSize(Number(e.target.value))}
                    style={{ width: 'auto', padding: '4px 8px' }}
                  >
                    <option value={10}>10 dòng/trang</option>
                    <option value={20}>20 dòng/trang</option>
                    <option value={50}>50 dòng/trang</option>
                  </select>
                  <button type="button" className="btn ghost sm" disabled={safePage <= 1} onClick={() => setPage((p) => Math.max(1, p - 1))}>
                    Trước
                  </button>
                  <button type="button" className="btn ghost sm" disabled={safePage >= totalPages} onClick={() => setPage((p) => Math.min(totalPages, p + 1))}>
                    Sau
                  </button>
                </div>
              </div>
            )}
          </div>
        </>
      )}

      {tab === 'endpoints' && (
        <div className="card" style={{ marginBottom: 0 }}>
          <div className="card-header">
            <div>
              <h3 className="card-title">Danh sách Webhook Endpoints CQT / ERP &amp; Kiểm tra Ping</h3>
              <div className="muted">Kiểm tra chữ ký X-VinaCore-Signature và độ trễ kết nối tới từng điểm nhận callback.</div>
            </div>
            <button type="button" className="btn sm" onClick={() => setEpModalOpen(true)}>
              <Plus size={14} aria-hidden="true" />
              <span>Thêm Endpoint</span>
            </button>
          </div>

          {pingBanner && (
            <div style={{ marginBottom: 14, padding: 12, borderRadius: 10, border: '1px solid #a7f3d0', background: '#ecfdf5' }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 8, marginBottom: 8 }}>
                <strong style={{ color: '#065f46' }}>
                  <CheckCircle2 size={15} style={{ verticalAlign: 'middle', marginRight: 5 }} aria-hidden="true" />
                  Kết quả Test Ping · {pingBanner.endpoint.endpointCode} (HTTP {pingBanner.ping.statusCode} · {pingBanner.ping.latencyMs} ms)
                </strong>
                <button type="button" className="btn ghost xs" onClick={() => setPingBanner(null)}>Đóng</button>
              </div>
              <div className="mono" style={{ fontSize: 11.5, marginBottom: 8, wordBreak: 'break-all' }}>
                X-VinaCore-Signature: {pingBanner.ping.signatureHeader}
              </div>
              <PayloadJsonViewer title="Payload Ping đã ký HMAC-SHA256" jsonString={pingBanner.ping.payloadJson} signatureHeader={pingBanner.ping.signatureHeader} />
            </div>
          )}

          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Mã &amp; Tên Endpoint</th>
                  <th>URL đích &amp; Sự kiện</th>
                  <th>Secret Hint</th>
                  <th>Trạng thái</th>
                  <th>Ping gần nhất</th>
                  <th className="right">Thao tác</th>
                </tr>
              </thead>
              <tbody>
                {endpoints.length === 0 ? (
                  <tr><td colSpan={6} className="center muted">Chưa có Webhook Endpoint nào.</td></tr>
                ) : (
                  endpoints.map((ep) => (
                    <tr key={ep.id}>
                      <td>
                        <div className="mono" style={{ fontWeight: 700 }}>{ep.endpointCode}</div>
                        <div style={{ fontWeight: 600 }}>{ep.name}</div>
                      </td>
                      <td style={{ maxWidth: 300 }}>
                        <div className="mono" style={{ fontSize: 11.5, wordBreak: 'break-all' }}>{ep.targetUrl}</div>
                        <div className="muted" style={{ fontSize: 11, marginTop: 2 }}>{ep.eventTypesCsv}</div>
                      </td>
                      <td className="mono">{ep.signingSecretHint}</td>
                      <td>
                        <span className={`badge ${ep.status === 'ACTIVE' ? 'success' : 'warning'}`}>
                          {ep.status === 'ACTIVE' ? 'Hoạt động tốt' : 'Cảnh báo / Suy giảm'}
                        </span>
                      </td>
                      <td className="tnum">
                        <div>
                          <span className={`badge ${ep.lastPingStatus === 200 ? 'success' : 'danger'}`}>
                            HTTP {ep.lastPingStatus} · {ep.lastPingLatencyMs} ms
                          </span>
                        </div>
                        <div className="muted" style={{ fontSize: 11, marginTop: 3 }}>{fmtDateVi(ep.lastPingAtUtc)}</div>
                      </td>
                      <td className="right">
                        <div className="row" style={{ justifyContent: 'flex-end', gap: 6 }}>
                          <button
                            type="button"
                            className="btn ghost xs"
                            onClick={() => {
                              setEndpointFilter(ep.id)
                              setTab('deliveries')
                            }}
                          >
                            Xem deliveries
                          </button>
                          <button
                            type="button"
                            className="btn xs"
                            disabled={pingBusyId === ep.id}
                            onClick={() => testPingEndpoint(ep)}
                          >
                            <Zap size={12} aria-hidden="true" />
                            <span>{pingBusyId === ep.id ? 'Đang ping...' : 'Test Ping'}</span>
                          </button>
                        </div>
                      </td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>
        </div>
      )}

      <BulkReplayBar
        selectedIds={selectedIds}
        totalCount={items.length}
        dlqCount={summary.dlqFailed}
        batchBusy={batchBusy}
        onClearSelection={() => setSelectedIds([])}
        onSelectAll={() => setSelectedIds(items.map((x) => x.id))}
        onSelectAllDlq={selectAllDlq}
        onReplayBatch={() => replayBatch(false)}
      />

      <WebhookDeliveryDrawer
        open={drawerOpen}
        detail={drawerDetail}
        loading={drawerLoading}
        busyReplay={Boolean(drawerDetail?.item?.id && busyId === drawerDetail.item.id)}
        onClose={() => setDrawerOpen(false)}
        onReplay={replayOne}
        onOpenHmac={(row) => openHmacForRow(row)}
        onOpenDiff={(row) => setDiffTarget(row)}
      />

      <VinaAuditDiffDrawer
        open={Boolean(diffTarget)}
        onClose={() => setDiffTarget(null)}
        title={diffTarget ? `Đối chiếu phát lại · ${diffTarget.deliveryCode}` : 'Đối chiếu phát lại Webhook'}
        subtitle={diffTarget ? `${diffTarget.eventType} → ${diffTarget.targetUrl}` : ''}
        entries={buildAuditEntries(diffTarget)}
        fieldLabels={DIFF_FIELD_LABELS}
        initialChangedOnly={false}
      />

      {epModalOpen && (
        <Modal
          title="Thêm Webhook Endpoint nhận Callback CQT / ERP"
          onClose={() => setEpModalOpen(false)}
          footer={
            <>
              <button type="button" className="btn gray" onClick={() => setEpModalOpen(false)}>Hủy</button>
              <button type="submit" form="add-ep-form" className="btn" disabled={epSaving}>
                {epSaving ? 'Đang lưu...' : 'Tạo Endpoint'}
              </button>
            </>
          }
        >
          <form id="add-ep-form" onSubmit={createEndpoint}>
            <div className="form-grid">
              <div>
                <label>Mã Endpoint</label>
                <input
                  value={epForm.endpointCode}
                  onChange={(e) => setEpForm({ ...epForm, endpointCode: e.target.value })}
                  placeholder="EP_ERP_PARTNER_01"
                />
              </div>
              <div>
                <label>Tên điểm nhận *</label>
                <input
                  required
                  value={epForm.name}
                  onChange={(e) => setEpForm({ ...epForm, name: e.target.value })}
                  placeholder="ERP Kế toán Đối tác"
                />
              </div>
              <div style={{ gridColumn: '1 / -1' }}>
                <label>URL Callback (HTTPS) *</label>
                <input
                  required
                  value={epForm.targetUrl}
                  onChange={(e) => setEpForm({ ...epForm, targetUrl: e.target.value })}
                  placeholder="https://erp.doitac.vn/webhooks/tvan"
                />
              </div>
              <div style={{ gridColumn: '1 / -1' }}>
                <label>Danh sách sự kiện đăng ký</label>
                <input
                  value={epForm.eventTypesCsv}
                  onChange={(e) => setEpForm({ ...epForm, eventTypesCsv: e.target.value })}
                />
              </div>
            </div>
          </form>
        </Modal>
      )}

      {hmacOpen && (
        <div
          role="dialog"
          aria-modal="true"
          aria-label="Bộ kiểm tra chữ ký HMAC-SHA256"
          onClick={() => setHmacOpen(false)}
          style={{
            position: 'fixed',
            inset: 0,
            background: 'rgba(15, 23, 42, 0.48)',
            zIndex: 1200,
            display: 'flex',
            justifyContent: 'flex-end',
          }}
        >
          <aside
            onClick={(e) => e.stopPropagation()}
            style={{
              width: 'min(540px, 100vw)',
              maxWidth: '100vw',
              height: '100%',
              background: '#fff',
              boxShadow: '-12px 0 32px rgba(15, 23, 42, 0.2)',
              display: 'flex',
              flexDirection: 'column',
              overflow: 'hidden',
            }}
          >
            <div style={{ padding: '14px 18px', borderBottom: '1px solid #e2e8f0', display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 10 }}>
              <div>
                <div style={{ fontSize: 11, fontWeight: 700, textTransform: 'uppercase', color: '#2563eb' }}>Xác thực mật mã học</div>
                <h3 style={{ margin: '2px 0 0', fontSize: 16 }}>Bộ kiểm tra chữ ký HMAC-SHA256</h3>
                <div style={{ fontSize: 12, color: '#64748b' }}>Bản ghi: {hmacRowCode}</div>
              </div>
              <button type="button" className="btn ghost sm" onClick={() => setHmacOpen(false)}>Đóng</button>
            </div>

            <div style={{ padding: 18, overflowY: 'auto', flex: 1, display: 'flex', flexDirection: 'column', gap: 12 }}>
              <div>
                <label>Khóa bí mật ký Webhook (Signing Secret)</label>
                <input
                  type="text"
                  value={hmacSecret}
                  onChange={(e) => setHmacSecret(e.target.value)}
                  className="mono"
                />
              </div>

              <div>
                <label>Header chữ ký cần kiểm tra (X-VinaCore-Signature)</label>
                <input
                  type="text"
                  value={hmacSignature}
                  onChange={(e) => setHmacSignature(e.target.value)}
                  placeholder="sha256=..."
                  className="mono"
                />
              </div>

              <div>
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 4 }}>
                  <label style={{ margin: 0 }}>Nội dung JSON Payload gốc (Raw Body)</label>
                  <button
                    type="button"
                    className="btn ghost xs"
                    onClick={() => setHmacPayload((prev) => (prev.endsWith(' ') ? prev.trimEnd() : `${prev} `))}
                    title="Thay đổi 1 byte khoảng trắng để kiểm chứng phát hiện giả mạo"
                  >
                    Thử làm lệch 1 byte
                  </button>
                </div>
                <textarea
                  rows={7}
                  value={hmacPayload}
                  onChange={(e) => setHmacPayload(e.target.value)}
                  className="mono"
                />
              </div>

              <div className="row">
                <button type="button" className="btn sm" disabled={hmacBusy} onClick={() => runVerifyHmac()}>
                  {hmacBusy ? 'Đang tính toán...' : 'Xác thực chữ ký HMAC-SHA256'}
                </button>
                <button type="button" className="btn ghost sm" onClick={() => setHmacPayload(prettyJson(hmacPayload))}>
                  Định dạng JSON
                </button>
              </div>

              {hmacResult && (
                <div
                  role="status"
                  style={{
                    padding: 14,
                    borderRadius: 10,
                    border: `1px solid ${hmacResult.valid ? '#86efac' : '#fca5a5'}`,
                    background: hmacResult.valid ? '#f0fdf4' : '#fef2f2',
                    color: hmacResult.valid ? '#166534' : '#991b1b',
                    display: 'flex',
                    flexDirection: 'column',
                    gap: 8,
                    fontSize: 12,
                  }}
                >
                  <div style={{ fontWeight: 700, fontSize: 14 }}>
                    {hmacResult.valid ? '✓ HỢP LỆ — Chữ ký HMAC-SHA256 khớp tuyệt đối' : '✕ KHÔNG KHỚP — Phát hiện sai lệch chữ ký hoặc payload'}
                  </div>
                  <div>{hmacResult.message}</div>
                  <div className="mono" style={{ wordBreak: 'break-all', background: 'rgba(255,255,255,0.75)', padding: 8, borderRadius: 6, color: '#0f172a' }}>
                    <div><strong>Thuật toán:</strong> {hmacResult.algorithm} ({hmacResult.payloadBytes} bytes)</div>
                    <div style={{ marginTop: 4 }}><strong>Chữ ký tính được:</strong> {hmacResult.computedSignature}</div>
                  </div>
                  {!hmacResult.valid && hmacResult.computedSignature && (
                    <button
                      type="button"
                      className="btn ghost sm"
                      onClick={() => {
                        setHmacSignature(hmacResult.computedSignature)
                        runVerifyHmac(hmacPayload, hmacSecret, hmacResult.computedSignature)
                      }}
                    >
                      Áp dụng chữ ký tính được &amp; kiểm tra lại
                    </button>
                  )}
                </div>
              )}
            </div>
          </aside>
        </div>
      )}
    </div>
  )
}
