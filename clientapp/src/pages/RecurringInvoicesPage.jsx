/**
 * RecurringInvoicesPage.jsx — Quản lý Gói cước Định kỳ & Tự gia hạn TVAN / CA / HĐĐT.
 * Bao gồm: Dải KPI MRR/ARR, Dự báo 12 tháng, BillingCycleBuilder, SubscriptionScheduleModal,
 * PauseResumeSubscription, chạy phát hành 1 chạm (Run Now) và lịch sử kỳ chạy.
 */
import React, { useCallback, useEffect, useMemo, useState } from 'react'
import {
  CalendarClock,
  PauseCircle,
  PlayCircle,
  Plus,
  RefreshCw,
  Zap,
  TrendingUp,
  Edit3,
  Eye,
} from 'lucide-react'
import { api, buildTableExportPayload, fmtDate, fmtDateTime, fmtMoney, fmtNum } from '../api'
import { Flash, Modal, PickerField, StatusBadge, getPropCI } from '../components/UiKit'
import {
  VinaEmptyState,
  VinaKpiStrip,
  VinaListToolbar,
  VinaSkeletonTable,
  useVinaPageExport,
} from '../vinacore-ui/index.js'

const CYCLE_META = {
  MONTHLY: { label: 'Hàng tháng (1T)', months: 1, badge: 'primary' },
  QUARTERLY: { label: 'Hàng quý (3T)', months: 3, badge: 'info' },
  SEMI_ANNUAL: { label: '6 tháng (6T)', months: 6, badge: 'warning' },
  ANNUAL: { label: 'Hàng năm (12T)', months: 12, badge: 'success' },
}

const CATEGORY_META = {
  TVAN: { label: 'Truyền nhận TVAN', cls: 'primary' },
  CA: { label: 'Chữ ký số CA/HSM', cls: 'info' },
  HDDT: { label: 'Hóa đơn Điện tử', cls: 'success' },
  HSM: { label: 'HSM Cloud', cls: 'info' },
  BUNDLE: { label: 'Combo Trọn gói', cls: 'warning' },
}

const STATUS_META = {
  ACTIVE: { label: 'Đang hoạt động', cls: 'success' },
  PAUSED: { label: 'Tạm dừng', cls: 'warning' },
  COMPLETED: { label: 'Hoàn tất chu kỳ', cls: 'info' },
  CANCELLED: { label: 'Đã hủy', cls: 'danger' },
}

function toDateInputValue(iso) {
  if (!iso) return ''
  try {
    return new Date(iso).toISOString().slice(0, 10)
  } catch {
    return ''
  }
}

function addMonthsIso(dateStr, months) {
  try {
    const d = dateStr ? new Date(dateStr) : new Date()
    if (Number.isNaN(d.getTime())) return '—'
    d.setUTCMonth(d.getUTCMonth() + months)
    return d.toLocaleDateString('vi-VN')
  } catch {
    return '—'
  }
}

/**
 * Bộ xây dựng chu kỳ thanh toán & tính toán MRR / VAT / hạn mức hóa đơn theo thời gian thực.
 */
export function BillingCycleBuilder({ value, onChange }) {
  const cycle = value.billingCycle || 'MONTHLY'
  const months = CYCLE_META[cycle]?.months || 1
  const qty = Math.max(1, Number(value.quantity) || 1)
  const unitPrice = Math.max(0, Number(value.unitPrice) || 0)
  const discountPct = Math.min(80, Math.max(0, Number(value.discountPercent) || 0))
  const vatRate = Math.min(20, Math.max(0, Number(value.vatRate) || 0))

  const raw = Math.round(unitPrice * qty)
  const net = Math.round(raw * (1 - discountPct / 100))
  const vat = Math.round((net * vatRate) / 100)
  const gross = net + vat
  const mrrEq = Math.round(gross / months)

  return (
    <div
      style={{
        border: '1px solid var(--border)',
        borderRadius: 10,
        padding: 12,
        background: '#f8fafc',
        marginTop: 10,
      }}
    >
      <div style={{ fontWeight: 700, fontSize: 12.5, marginBottom: 8, color: 'var(--text)' }}>
        Thiết lập Chu kỳ &amp; Dự toán Chi phí (BillingCycleBuilder)
      </div>
      <div style={{ display: 'flex', flexWrap: 'wrap', gap: 6, marginBottom: 10 }}>
        {Object.entries(CYCLE_META).map(([key, meta]) => {
          const active = cycle === key
          return (
            <button
              key={key}
              type="button"
              className={`btn xs ${active ? '' : 'ghost'}`}
              onClick={() => onChange({ ...value, billingCycle: key })}
            >
              {meta.label}
            </button>
          )
        })}
      </div>

      <div className="form-grid" style={{ marginBottom: 8 }}>
        <div>
          <label>Số lượng gói</label>
          <input
            type="number"
            min="1"
            value={value.quantity}
            onChange={(e) => onChange({ ...value, quantity: e.target.value })}
          />
        </div>
        <div>
          <label>Đơn giá chu kỳ (VNĐ)</label>
          <input
            type="number"
            min="1000"
            step="10000"
            value={value.unitPrice}
            onChange={(e) => onChange({ ...value, unitPrice: e.target.value })}
          />
        </div>
        <div>
          <label>Chiết khấu (%)</label>
          <input
            type="number"
            min="0"
            max="80"
            step="0.5"
            value={value.discountPercent}
            onChange={(e) => onChange({ ...value, discountPercent: e.target.value })}
          />
        </div>
        <div>
          <label>Thuế suất VAT (%)</label>
          <select
            value={String(value.vatRate)}
            onChange={(e) => onChange({ ...value, vatRate: Number(e.target.value) })}
          >
            <option value="0">0% (KCT/0%)</option>
            <option value="8">8% (Giảm thuế)</option>
            <option value="10">10% (Chuẩn)</option>
          </select>
        </div>
      </div>

      <div
        style={{
          display: 'grid',
          gridTemplateColumns: 'repeat(auto-fit, minmax(150px, 1fr))',
          gap: 8,
          padding: 10,
          borderRadius: 8,
          background: '#fff',
          border: '1px solid var(--border)',
          fontSize: 12,
        }}
      >
        <div>
          <span className="muted">Tiền sau CK:</span>{' '}
          <strong className="tnum">{fmtMoney(net)}</strong>
        </div>
        <div>
          <span className="muted">Thuế VAT:</span>{' '}
          <strong className="tnum">{fmtMoney(vat)}</strong>
        </div>
        <div>
          <span className="muted">Tổng thu/kỳ:</span>{' '}
          <strong className="tnum" style={{ color: 'var(--brand)' }}>{fmtMoney(gross)}</strong>
        </div>
        <div>
          <span className="muted">Quy đổi MRR:</span>{' '}
          <strong className="tnum">{fmtMoney(mrrEq)}/tháng</strong>
        </div>
        <div>
          <span className="muted">Kỳ +1 / +2:</span>{' '}
          <strong className="tnum">
            {addMonthsIso(value.nextBillingDate, months)} · {addMonthsIso(value.nextBillingDate, months * 2)}
          </strong>
        </div>
      </div>
    </div>
  )
}

/**
 * Điều khiển Tạm dừng / Kích hoạt lại gói định kỳ (PauseResumeSubscription).
 */
export function PauseResumeSubscription({ schedule, busy, onPause, onResume }) {
  if (!schedule) return null
  if (schedule.status === 'ACTIVE') {
    return (
      <button
        type="button"
        className="btn ghost xs"
        disabled={busy}
        onClick={() => onPause(schedule)}
        title="Tạm dừng tự động gia hạn"
      >
        <PauseCircle size={13} aria-hidden="true" />
        <span>Tạm dừng</span>
      </button>
    )
  }
  if (schedule.status === 'PAUSED') {
    return (
      <button
        type="button"
        className="btn success xs"
        disabled={busy}
        onClick={() => onResume(schedule)}
        title="Kích hoạt lại lịch tự động gia hạn"
      >
        <PlayCircle size={13} aria-hidden="true" />
        <span>Kích hoạt</span>
      </button>
    )
  }
  return null
}

/**
 * Modal tạo mới hoặc chỉnh sửa lịch gói cước định kỳ (SubscriptionScheduleModal).
 */
export function SubscriptionScheduleModal({ plans, editing, onClose, onSaved }) {
  const isEdit = Boolean(editing?.id)
  const firstPlan = plans[0] || {}
  const [form, setForm] = useState(() =>
    isEdit
      ? {
          taxCode: editing.taxCode || '',
          customerName: editing.customerName || '',
          planId: editing.planId || '',
          planCode: editing.planCode || '',
          planName: editing.planName || '',
          category: editing.category || 'TVAN',
          billingCycle: editing.billingCycle || 'MONTHLY',
          quantity: editing.quantity || 1,
          unitPrice: editing.unitPrice || 1200000,
          discountPercent: editing.discountPercent || 0,
          vatRate: editing.vatRate ?? 10,
          includedInvoices: editing.includedInvoices ?? 500,
          autoRenew: editing.autoRenew ?? true,
          autoIssueInvoice: editing.autoIssueInvoice ?? true,
          paymentMethod: editing.paymentMethod || 'VNPAY',
          nextBillingDate: toDateInputValue(editing.nextBillingDate) || toDateInputValue(new Date().toISOString()),
          maxCycles: editing.maxCycles || '',
          notes: editing.notes || '',
        }
      : {
          taxCode: '',
          customerName: '',
          planId: firstPlan.id || '',
          planCode: firstPlan.planCode || 'TVAN_PRO_MONTHLY',
          planName: firstPlan.planName || 'Gói Truyền nhận TVAN Pro',
          category: firstPlan.category || 'TVAN',
          billingCycle: firstPlan.billingCycle || 'MONTHLY',
          quantity: 1,
          unitPrice: firstPlan.unitPrice || 1200000,
          discountPercent: 0,
          vatRate: firstPlan.vatRate ?? 10,
          includedInvoices: firstPlan.includedInvoices ?? 500,
          autoRenew: true,
          autoIssueInvoice: true,
          paymentMethod: 'VNPAY',
          nextBillingDate: toDateInputValue(new Date(Date.now() + 7 * 86400000).toISOString()),
          maxCycles: '',
          notes: '',
        }
  )
  const [saving, setSaving] = useState(false)
  const [err, setErr] = useState('')

  const handlePlanChange = (planIdStr) => {
    const picked = plans.find((p) => String(p.id) === String(planIdStr))
    if (!picked) {
      setForm((prev) => ({ ...prev, planId: planIdStr }))
      return
    }
    const qty = Math.max(1, Number(form.quantity) || 1)
    setForm((prev) => ({
      ...prev,
      planId: picked.id,
      planCode: picked.planCode,
      planName: picked.planName,
      category: picked.category,
      billingCycle: picked.billingCycle,
      unitPrice: picked.unitPrice,
      vatRate: picked.vatRate,
      includedInvoices: picked.includedInvoices * qty,
    }))
  }

  const submit = async (e) => {
    e.preventDefault()
    setErr('')
    if (!(Number(form.quantity) >= 1)) { setErr('Số lượng phải từ 1 trở lên.'); return }
    setSaving(true)
    try {
      const payload = {
        taxCode: form.taxCode,
        planId: form.planId ? Number(form.planId) : null,
        planCode: form.planCode,
        planName: form.planName,
        category: form.category,
        billingCycle: form.billingCycle,
        quantity: Number(form.quantity),
        unitPrice: Number(form.unitPrice) || 0,
        discountPercent: Number(form.discountPercent) || 0,
        vatRate: Number(form.vatRate) || 0,
        includedInvoices: Number(form.includedInvoices) || 0,
        autoRenew: Boolean(form.autoRenew),
        autoIssueInvoice: Boolean(form.autoIssueInvoice),
        paymentMethod: form.paymentMethod,
        nextBillingDate: form.nextBillingDate ? `${form.nextBillingDate}T02:00:00Z` : null,
        maxCycles: form.maxCycles ? Number(form.maxCycles) : null,
        notes: form.notes,
      }
      const res = isEdit
        ? await api.recurringScheduleUpdate(editing.id, payload)
        : await api.recurringScheduleCreate(payload)
      onSaved(res?.msg || (isEdit ? 'Đã cập nhật lịch định kỳ.' : 'Đã tạo lịch gói cước định kỳ.'))
    } catch (ex) {
      setErr(ex.message || 'Không thể lưu lịch gói cước định kỳ.')
    } finally {
      setSaving(false)
    }
  }

  return (
    <Modal
      title={isEdit ? `Chỉnh sửa lịch định kỳ · ${editing.scheduleCode}` : 'Tạo Lịch Gói cước Định kỳ & Tự gia hạn'}
      size="wide"
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray" onClick={onClose}>Đóng</button>
          <button type="submit" form="rec-schedule-form" className="btn" disabled={saving}>
            {saving ? 'Đang lưu...' : isEdit ? 'Lưu thay đổi' : 'Tạo lịch định kỳ'}
          </button>
        </>
      }
    >
      <form id="rec-schedule-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
        <div className="form-grid">
          <PickerField
            label="MST Người nộp thuế *"
            type="nnt"
            required
            disabled={isEdit}
            value={form.taxCode}
            onChange={(v) => setForm((p) => ({ ...p, taxCode: v }))}
            onPickRow={(r) =>
              setForm((p) => ({
                ...p,
                taxCode: getPropCI(r, 'mst') || p.taxCode,
                customerName: getPropCI(r, 'name') || p.customerName,
              }))
            }
          />
          <div>
            <label>Gói thuê bao chuẩn</label>
            <select value={form.planId} onChange={(e) => handlePlanChange(e.target.value)}>
              <option value="">-- Tùy chỉnh theo thông số riêng --</option>
              {plans.map((p) => (
                <option key={p.id} value={p.id}>
                  {p.planName} ({fmtMoney(p.unitPrice)})
                </option>
              ))}
            </select>
          </div>
          <div>
            <label>Phân nhóm dịch vụ</label>
            <select value={form.category} onChange={(e) => setForm({ ...form, category: e.target.value })}>
              <option value="TVAN">Truyền nhận TVAN</option>
              <option value="CA">Chữ ký số CA / HSM</option>
              <option value="HDDT">Hóa đơn Điện tử</option>
              <option value="BUNDLE">Combo Trọn gói</option>
            </select>
          </div>
          <div>
            <label>Hạn mức HĐ cấp mỗi kỳ</label>
            <input
              type="number"
              min="0"
              value={form.includedInvoices}
              onChange={(e) => setForm({ ...form, includedInvoices: e.target.value })}
            />
          </div>
          <div>
            <label>Ngày thu cước kế tiếp *</label>
            <input
              type="date"
              required
              value={form.nextBillingDate}
              onChange={(e) => setForm({ ...form, nextBillingDate: e.target.value })}
            />
          </div>
          <div>
            <label>Phương thức thanh toán</label>
            <select value={form.paymentMethod} onChange={(e) => setForm({ ...form, paymentMethod: e.target.value })}>
              <option value="VNPAY">VNPay QR / Cổng thanh toán</option>
              <option value="AUTO_DEBIT">Trích nợ tự động (Auto-Debit)</option>
              <option value="BANK_TRANSFER">Chuyển khoản doanh nghiệp</option>
            </select>
          </div>
          <div>
            <label>Số kỳ tối đa (trống = vô hạn)</label>
            <input
              type="number"
              min="1"
              placeholder="Không giới hạn"
              value={form.maxCycles}
              onChange={(e) => setForm({ ...form, maxCycles: e.target.value })}
            />
          </div>
          <div>
            <label>Tên gói hiển thị trên hóa đơn</label>
            <input
              value={form.planName}
              onChange={(e) => setForm({ ...form, planName: e.target.value })}
              required
            />
          </div>
        </div>

        <BillingCycleBuilder value={form} onChange={setForm} />

        <div className="row" style={{ marginTop: 12, gap: 18 }}>
          <label style={{ display: 'inline-flex', alignItems: 'center', gap: 6, margin: 0, cursor: 'pointer' }}>
            <input
              type="checkbox"
              checked={Boolean(form.autoRenew)}
              onChange={(e) => setForm({ ...form, autoRenew: e.target.checked })}
            />
            <span>Tự động gia hạn khi đến kỳ (AutoRenewalWorker)</span>
          </label>
          <label style={{ display: 'inline-flex', alignItems: 'center', gap: 6, margin: 0, cursor: 'pointer' }}>
            <input
              type="checkbox"
              checked={Boolean(form.autoIssueInvoice)}
              onChange={(e) => setForm({ ...form, autoIssueInvoice: e.target.checked })}
            />
            <span>Tự động phát hành Hóa đơn ĐT &amp; cấp mã CQT</span>
          </label>
        </div>

        <div style={{ marginTop: 10 }}>
          <label>Ghi chú hợp đồng / SLA</label>
          <textarea
            rows={2}
            value={form.notes}
            onChange={(e) => setForm({ ...form, notes: e.target.value })}
            placeholder="Ví dụ: Gia hạn tự động theo hợp đồng nguyên tắc 2026..."
          />
        </div>
      </form>
    </Modal>
  )
}

export default function RecurringInvoicesPage() {
  const [tab, setTab] = useState('schedules')
  const [items, setItems] = useState([])
  const [plans, setPlans] = useState([])
  const [recentRuns, setRecentRuns] = useState([])
  const [forecast, setForecast] = useState(null)
  const [summary, setSummary] = useState({
    total: 0,
    active: 0,
    paused: 0,
    cancelled: 0,
    completed: 0,
    mrr: 0,
    arr: 0,
    dueNext7Days: 0,
    autoRenewCount: 0,
    totalBilledAmount: 0,
    totalQuotaGranted: 0,
  })

  const [q, setQ] = useState('')
  const [statusFilter, setStatusFilter] = useState('all')
  const [cycleFilter, setCycleFilter] = useState('all')
  const [catFilter, setCatFilter] = useState('all')
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(10)

  const [loading, setLoading] = useState(true)
  const [busyId, setBusyId] = useState(0)
  const [flash, setFlash] = useState(null)

  const [modalOpen, setModalOpen] = useState(false)
  const [editingItem, setEditingItem] = useState(null)
  const [pauseTarget, setPauseTarget] = useState(null)
  const [pauseReason, setPauseReason] = useState('')
  const [detailData, setDetailData] = useState(null)

  const notify = useCallback((ok, text) => {
    setFlash({ ok, text })
  }, [])

  const loadAll = useCallback(async () => {
    setLoading(true)
    try {
      const [listRes, forecastRes] = await Promise.all([
        api.recurringSchedules({
          q: q.trim() || undefined,
          status: statusFilter !== 'all' ? statusFilter : undefined,
          cycle: cycleFilter !== 'all' ? cycleFilter : undefined,
          category: catFilter !== 'all' ? catFilter : undefined,
        }),
        api.recurringScheduleForecast(12),
      ])
      setItems(Array.isArray(listRes?.items) ? listRes.items : [])
      setPlans(Array.isArray(listRes?.plans) ? listRes.plans : [])
      setRecentRuns(Array.isArray(listRes?.recentRuns) ? listRes.recentRuns : [])
      if (listRes?.summary) setSummary(listRes.summary)
      setForecast(forecastRes || null)
    } catch (err) {
      notify(false, err?.message || 'Không thể tải danh sách gói cước định kỳ.')
    } finally {
      setLoading(false)
    }
  }, [q, statusFilter, cycleFilter, catFilter, notify])

  useEffect(() => {
    loadAll()
  }, [loadAll])

  useEffect(() => {
    setPage(1)
  }, [q, statusFilter, cycleFilter, catFilter, pageSize])

  const buildExport = useCallback(() => {
    if (tab === 'forecast' && forecast?.months) {
      return buildTableExportPayload(
        'Dự báo Doanh thu Gói Định kỳ TVAN 12 tháng',
        forecast.months,
        [
          { key: 'monthLabel', label: 'Tháng' },
          { key: 'projectedRenewals', label: 'Số gói đến hạn' },
          { key: 'projectedQuotaInvoices', label: 'Hạn mức HĐ cấp' },
          { key: 'projectedNetRevenue', label: 'Doanh thu chưa VAT' },
          { key: 'projectedVatAmount', label: 'Thuế VAT' },
          { key: 'projectedGrossRevenue', label: 'Tổng thu dự kiến' },
        ],
        `MRR: ${fmtMoney(forecast.currentMrr)} · ARR: ${fmtMoney(forecast.currentArr)}`,
        'minitvan-du-bao-mrr-arr'
      )
    }
    if (tab === 'runs') {
      return buildTableExportPayload(
        'Lịch sử Phát hành Hóa đơn Định kỳ TVAN',
        recentRuns,
        [
          { key: 'runCode', label: 'Mã lượt chạy' },
          { key: 'scheduleCode', label: 'Mã lịch' },
          { key: 'billingPeriodLabel', label: 'Kỳ cước' },
          { key: 'invoiceCode', label: 'Mã hóa đơn' },
          { key: 'orderCode', label: 'Mã đơn hàng' },
          { key: 'quotaGranted', label: 'HĐ đã cấp' },
          { key: 'totalAmount', label: 'Tổng thanh toán' },
          { key: 'executedBy', label: 'Người thực hiện' },
        ],
        `Tổng ${recentRuns.length} lượt phát hành gần nhất`,
        'minitvan-lich-su-dinh-ky'
      )
    }
    return buildTableExportPayload(
      'Danh sách Gói cước Định kỳ & Tự gia hạn TVAN',
      items,
      [
        { key: 'scheduleCode', label: 'Mã lịch' },
        { key: 'taxCode', label: 'MST' },
        { key: 'customerName', label: 'Đơn vị NNT' },
        { key: 'planName', label: 'Gói thuê bao' },
        { key: 'billingCycle', label: 'Chu kỳ' },
        { key: 'grossAmount', label: 'Tổng tiền/kỳ' },
        { key: 'includedInvoices', label: 'Quota HĐ/kỳ' },
        { key: 'status', label: 'Trạng thái' },
      ],
      `MRR ${fmtMoney(summary.mrr)} · ARR ${fmtMoney(summary.arr)}`,
      'minitvan-goi-cuoc-dinh-ky'
    )
  }, [tab, items, recentRuns, forecast, summary])

  useVinaPageExport({
    label: 'Gói cước Định kỳ',
    onExcel: () => api.exportTableExcel(buildExport()).catch((e) => notify(false, e.message)),
    onPdf: () => api.exportTablePdf(buildExport(), { inline: true }).catch((e) => notify(false, e.message)),
  }, [buildExport, notify])

  const handleRunNow = async (row) => {
    setBusyId(row.id)
    try {
      const res = await api.recurringScheduleRunNow(row.id)
      notify(true, res?.msg || `Đã phát hành kỳ mới cho ${row.scheduleCode}.`)
      await loadAll()
    } catch (err) {
      notify(false, err?.message || 'Chạy phát hành định kỳ thất bại.')
    } finally {
      setBusyId(0)
    }
  }

  const handleConfirmPause = async (e) => {
    e.preventDefault()
    if (!pauseTarget) return
    setBusyId(pauseTarget.id)
    try {
      const res = await api.recurringSchedulePause(pauseTarget.id, pauseReason)
      notify(true, res?.msg || `Đã tạm dừng ${pauseTarget.scheduleCode}.`)
      setPauseTarget(null)
      setPauseReason('')
      await loadAll()
    } catch (err) {
      notify(false, err?.message || 'Tạm dừng thất bại.')
    } finally {
      setBusyId(0)
    }
  }

  const handleResume = async (row) => {
    setBusyId(row.id)
    try {
      const res = await api.recurringScheduleResume(row.id)
      notify(true, res?.msg || `Đã kích hoạt lại ${row.scheduleCode}.`)
      await loadAll()
    } catch (err) {
      notify(false, err?.message || 'Kích hoạt lại thất bại.')
    } finally {
      setBusyId(0)
    }
  }

  const openDetail = async (row) => {
    try {
      const detail = await api.recurringScheduleDetail(row.id)
      setDetailData(detail)
    } catch (err) {
      notify(false, err?.message || 'Không tải được chi tiết lịch định kỳ.')
    }
  }

  const totalPages = Math.max(1, Math.ceil(items.length / pageSize))
  const safePage = Math.min(page, totalPages)
  const pagedItems = useMemo(
    () => items.slice((safePage - 1) * pageSize, safePage * pageSize),
    [items, safePage, pageSize]
  )

  const kpiItems = useMemo(
    () => [
      {
        key: 'all',
        label: 'MRR (Doanh thu tháng)',
        value: fmtMoney(summary.mrr),
        tone: 'brand',
        delta: `${summary.active} gói Active`,
        deltaType: 'up',
        subtext: `Tự gia hạn: ${summary.autoRenewCount}`,
      },
      {
        key: 'ACTIVE',
        label: 'ARR (Quy đổi năm)',
        value: fmtMoney(summary.arr),
        tone: 'ok',
        subtext: `Đã thu lũy kế: ${fmtMoney(summary.totalBilledAmount)}`,
      },
      {
        key: 'PAUSED',
        label: 'Sắp đến hạn (7 ngày)',
        value: summary.dueNext7Days,
        tone: 'warn',
        subtext: `Đang tạm dừng: ${summary.paused}`,
      },
      {
        key: 'quota',
        label: 'Hạn mức HĐ đã cấp',
        value: fmtNum(summary.totalQuotaGranted),
        tone: 'brand',
        subtext: `Tổng ${summary.total} lịch thuê bao`,
      },
    ],
    [summary]
  )

  const maxForecastGross = useMemo(() => {
    const vals = (forecast?.months || []).map((m) => Number(m.projectedGrossRevenue) || 0)
    return Math.max(1, ...vals)
  }, [forecast])

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 14, maxWidth: '100%', overflowX: 'hidden' }}>
      <div className="card" style={{ padding: '14px 18px', marginBottom: 0 }}>
        <div style={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', justifyContent: 'space-between', gap: 10 }}>
          <div style={{ minWidth: 0 }}>
            <h2 style={{ margin: 0, fontSize: 18, fontWeight: 700 }}>
              Gói cước Định kỳ &amp; Tự gia hạn TVAN / CA / HĐĐT
            </h2>
            <div className="muted" style={{ marginTop: 3 }}>
              Quản lý thuê bao chu kỳ tháng/quý/năm, tự động phát hành hóa đơn định kỳ, cấp hạn mức số HĐ &amp; dự báo MRR/ARR.
            </div>
          </div>
          <div className="row">
            <button type="button" className="btn ghost sm" onClick={loadAll} disabled={loading}>
              <RefreshCw size={14} aria-hidden="true" />
              <span>Làm mới</span>
            </button>
            <button
              type="button"
              className="btn sm"
              onClick={() => {
                setEditingItem(null)
                setModalOpen(true)
              }}
            >
              <Plus size={14} aria-hidden="true" />
              <span>Tạo lịch định kỳ</span>
            </button>
          </div>
        </div>
      </div>

      <Flash msg={flash} onClose={() => setFlash(null)} />

      <VinaKpiStrip
        items={kpiItems}
        activeKey={statusFilter}
        loading={loading && items.length === 0}
        onSelect={(k) => {
          if (k === 'all' || k === 'ACTIVE' || k === 'PAUSED') setStatusFilter(String(k))
        }}
      />

      <div className="tabs" style={{ marginBottom: 0 }}>
        <button type="button" className={`tab-btn ${tab === 'schedules' ? 'active' : ''}`} onClick={() => setTab('schedules')}>
          <CalendarClock size={14} style={{ verticalAlign: 'middle', marginRight: 5 }} aria-hidden="true" />
          Lịch thuê bao định kỳ ({items.length})
        </button>
        <button type="button" className={`tab-btn ${tab === 'forecast' ? 'active' : ''}`} onClick={() => setTab('forecast')}>
          <TrendingUp size={14} style={{ verticalAlign: 'middle', marginRight: 5 }} aria-hidden="true" />
          Dự báo MRR / ARR 12 tháng
        </button>
        <button type="button" className={`tab-btn ${tab === 'runs' ? 'active' : ''}`} onClick={() => setTab('runs')}>
          <Zap size={14} style={{ verticalAlign: 'middle', marginRight: 5 }} aria-hidden="true" />
          Lịch sử chạy kỳ ({recentRuns.length})
        </button>
      </div>

      {tab === 'schedules' && (
        <>
          <VinaListToolbar
            searchValue={q}
            onSearchChange={setQ}
            searchPlaceholder="Tìm mã lịch, MST, tên doanh nghiệp, gói cước..."
            filters={[
              { key: 'all', label: 'Tất cả', count: summary.total, active: statusFilter === 'all', onClick: () => setStatusFilter('all') },
              { key: 'ACTIVE', label: 'Đang chạy', count: summary.active, active: statusFilter === 'ACTIVE', onClick: () => setStatusFilter('ACTIVE') },
              { key: 'PAUSED', label: 'Tạm dừng', count: summary.paused, active: statusFilter === 'PAUSED', onClick: () => setStatusFilter('PAUSED') },
            ]}
            extra={
              <div className="row">
                <select
                  aria-label="Lọc theo chu kỳ"
                  value={cycleFilter}
                  onChange={(e) => setCycleFilter(e.target.value)}
                  style={{ width: 'auto', minWidth: 145 }}
                >
                  <option value="all">Tất cả chu kỳ</option>
                  {Object.entries(CYCLE_META).map(([k, v]) => (
                    <option key={k} value={k}>{v.label}</option>
                  ))}
                </select>
                <select
                  aria-label="Lọc theo nhóm dịch vụ"
                  value={catFilter}
                  onChange={(e) => setCatFilter(e.target.value)}
                  style={{ width: 'auto', minWidth: 145 }}
                >
                  <option value="all">Tất cả dịch vụ</option>
                  {Object.entries(CATEGORY_META).map(([k, v]) => (
                    <option key={k} value={k}>{v.label}</option>
                  ))}
                </select>
              </div>
            }
          />

          <div className="card" style={{ padding: 0, overflow: 'hidden', marginBottom: 0 }}>
            {loading && items.length === 0 ? (
              <div style={{ padding: 14 }}>
                <VinaSkeletonTable rows={5} columns={7} />
              </div>
            ) : pagedItems.length === 0 ? (
              <VinaEmptyState
                title="Chưa có lịch gói cước định kỳ phù hợp"
                description="Tạo lịch mới hoặc xóa bộ lọc để xem toàn bộ thuê bao định kỳ TVAN / CA / HĐĐT."
                action={{
                  label: 'Đặt lại bộ lọc',
                  onClick: () => {
                    setQ('')
                    setStatusFilter('all')
                    setCycleFilter('all')
                    setCatFilter('all')
                  },
                }}
              />
            ) : (
              <div className="table-wrap" style={{ border: 'none', borderRadius: 0 }}>
                <table>
                  <thead>
                    <tr>
                      <th>Mã lịch &amp; Gói thuê bao</th>
                      <th>MST &amp; Đơn vị NNT</th>
                      <th>Chu kỳ &amp; Quota</th>
                      <th className="right">Giá trị / Kỳ</th>
                      <th>Kỳ kế tiếp</th>
                      <th>Trạng thái</th>
                      <th className="right">Thao tác</th>
                    </tr>
                  </thead>
                  <tbody>
                    {pagedItems.map((row) => {
                      const cy = CYCLE_META[row.billingCycle] || { label: row.billingCycle, badge: 'primary' }
                      const cat = CATEGORY_META[row.category] || { label: row.category, cls: 'primary' }
                      const st = STATUS_META[row.status] || { label: row.status, cls: 'dark' }
                      const isBusy = busyId === row.id
                      return (
                        <tr key={row.id}>
                          <td style={{ minWidth: 200 }}>
                            <div className="mono" style={{ fontWeight: 700 }}>{row.scheduleCode}</div>
                            <div style={{ fontWeight: 600, marginTop: 2 }}>{row.planName}</div>
                            <div className="row" style={{ gap: 5, marginTop: 4 }}>
                              <span className={`badge ${cat.cls}`}>{cat.label}</span>
                              {row.autoRenew && <span className="badge success">Tự gia hạn</span>}
                            </div>
                          </td>
                          <td style={{ minWidth: 190 }}>
                            <div className="mono" style={{ fontWeight: 700 }}>MST: {row.taxCode}</div>
                            <div>{row.customerName}</div>
                            <div className="muted">{row.paymentMethod}</div>
                          </td>
                          <td>
                            <span className={`badge ${cy.badge}`}>{cy.label}</span>
                            <div className="tnum" style={{ marginTop: 4, fontSize: 12 }}>
                              +{fmtNum(row.includedInvoices)} HĐ/kỳ
                            </div>
                          </td>
                          <td className="right tnum" style={{ whiteSpace: 'nowrap' }}>
                            <strong style={{ color: 'var(--brand)' }}>{fmtMoney(row.grossAmount)}</strong>
                            <div className="muted">MRR: {fmtMoney(row.mrrContribution)}</div>
                            {row.discountPercent > 0 && (
                              <div style={{ fontSize: 11, color: 'var(--ok)' }}>CK {row.discountPercent}%</div>
                            )}
                          </td>
                          <td className="tnum">
                            <div><strong>{fmtDate(row.nextBillingDate)}</strong></div>
                            <div className="muted">Đã chạy {row.cyclesCompleted} kỳ</div>
                            {row.lastBilledAt && (
                              <div style={{ fontSize: 11, color: 'var(--muted)' }}>Gần nhất: {fmtDate(row.lastBilledAt)}</div>
                            )}
                          </td>
                          <td>
                            <span className={`badge ${st.cls}`}>{st.label}</span>
                            {row.pauseReason && row.status === 'PAUSED' && (
                              <div style={{ fontSize: 11, color: '#92400e', marginTop: 3, maxWidth: 160 }}>
                                {row.pauseReason}
                              </div>
                            )}
                          </td>
                          <td className="right">
                            <div className="row" style={{ justifyContent: 'flex-end', gap: 5 }}>
                              <button
                                type="button"
                                className="btn xs"
                                disabled={isBusy || row.status === 'CANCELLED' || row.status === 'COMPLETED'}
                                onClick={() => handleRunNow(row)}
                                title="Phát hành hóa đơn & cộng quota kỳ mới ngay lập tức"
                              >
                                <Zap size={12} aria-hidden="true" />
                                <span>{isBusy ? 'Đang chạy...' : 'Chạy ngay'}</span>
                              </button>
                              <PauseResumeSubscription
                                schedule={row}
                                busy={isBusy}
                                onPause={(r) => {
                                  setPauseTarget(r)
                                  setPauseReason(r.pauseReason || '')
                                }}
                                onResume={handleResume}
                              />
                              <button
                                type="button"
                                className="btn ghost xs"
                                onClick={() => {
                                  setEditingItem(row)
                                  setModalOpen(true)
                                }}
                                title="Chỉnh sửa lịch định kỳ"
                              >
                                <Edit3 size={12} aria-hidden="true" />
                                <span>Sửa</span>
                              </button>
                              <button
                                type="button"
                                className="btn ghost xs"
                                onClick={() => openDetail(row)}
                                title="Xem lịch sử các kỳ chạy"
                              >
                                <Eye size={12} aria-hidden="true" />
                                <span>Lịch sử</span>
                              </button>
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
              <div className="pager" style={{ padding: '10px 14px', borderTop: '1px solid var(--border)', background: '#f8fafc' }}>
                <span>
                  Trang <strong>{safePage}</strong> / <strong>{totalPages}</strong> · Tổng <strong>{items.length}</strong> lịch định kỳ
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

      {tab === 'forecast' && (
        <div className="card" style={{ marginBottom: 0 }}>
          <div className="card-header">
            <div>
              <h3 className="card-title">Dự báo Doanh thu Gia hạn &amp; Hạn mức Hóa đơn (12 tháng tới)</h3>
              <div className="muted">
                MRR chuẩn hóa: <b>{fmtMoney(forecast?.currentMrr || 0)}</b> · ARR quy đổi năm: <b>{fmtMoney(forecast?.currentArr || 0)}</b> · {forecast?.activeSchedules || 0} lịch đang chạy
              </div>
            </div>
          </div>

          <div className="dash-grid-2" style={{ marginBottom: 16 }}>
            <div style={{ border: '1px solid var(--border)', borderRadius: 10, padding: 14, background: '#f8fafc' }}>
              <div style={{ fontWeight: 700, marginBottom: 10 }}>Cơ cấu MRR theo Nhóm Dịch vụ</div>
              {(forecast?.byCategory || []).length === 0 ? (
                <div className="muted">Chưa có dữ liệu dự báo.</div>
              ) : (
                <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
                  {forecast.byCategory.map((c) => (
                    <div key={c.key} style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 8, padding: '8px 10px', background: '#fff', borderRadius: 8, border: '1px solid var(--border)' }}>
                      <div>
                        <span className={`badge ${CATEGORY_META[c.key]?.cls || 'primary'}`}>
                          {CATEGORY_META[c.key]?.label || c.key}
                        </span>
                        <span className="muted" style={{ marginLeft: 8 }}>{c.activeCount} lịch</span>
                      </div>
                      <div className="right tnum">
                        <strong>{fmtMoney(c.mrr)}/tháng</strong>
                        <div className="muted">ARR: {fmtMoney(c.annualizedRevenue)}</div>
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </div>

            <div style={{ border: '1px solid var(--border)', borderRadius: 10, padding: 14, background: '#f8fafc' }}>
              <div style={{ fontWeight: 700, marginBottom: 10 }}>Cơ cấu MRR theo Chu kỳ Thanh toán</div>
              {(forecast?.byCycle || []).length === 0 ? (
                <div className="muted">Chưa có dữ liệu dự báo.</div>
              ) : (
                <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
                  {forecast.byCycle.map((c) => (
                    <div key={c.key} style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 8, padding: '8px 10px', background: '#fff', borderRadius: 8, border: '1px solid var(--border)' }}>
                      <div>
                        <span className={`badge ${CYCLE_META[c.key]?.badge || 'primary'}`}>
                          {CYCLE_META[c.key]?.label || c.key}
                        </span>
                        <span className="muted" style={{ marginLeft: 8 }}>{c.activeCount} lịch</span>
                      </div>
                      <div className="right tnum">
                        <strong>{fmtMoney(c.mrr)}/tháng</strong>
                        <div className="muted">ARR: {fmtMoney(c.annualizedRevenue)}</div>
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </div>
          </div>

          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Kỳ tháng</th>
                  <th className="right">Gói đến hạn</th>
                  <th className="right">Quota HĐ cấp</th>
                  <th className="right">Doanh thu chưa VAT</th>
                  <th className="right">Thuế VAT</th>
                  <th className="right">Tổng thu dự kiến</th>
                  <th style={{ minWidth: 160 }}>Biểu đồ tỷ trọng</th>
                </tr>
              </thead>
              <tbody>
                {(forecast?.months || []).map((m) => {
                  const pct = Math.round(((Number(m.projectedGrossRevenue) || 0) / maxForecastGross) * 100)
                  return (
                    <tr key={m.monthKey}>
                      <td className="mono"><b>{m.monthLabel}</b></td>
                      <td className="right tnum">{m.projectedRenewals}</td>
                      <td className="right tnum">{fmtNum(m.projectedQuotaInvoices)}</td>
                      <td className="right tnum">{fmtMoney(m.projectedNetRevenue)}</td>
                      <td className="right tnum">{fmtMoney(m.projectedVatAmount)}</td>
                      <td className="right tnum"><strong style={{ color: 'var(--brand)' }}>{fmtMoney(m.projectedGrossRevenue)}</strong></td>
                      <td>
                        <div style={{ width: '100%', height: 8, borderRadius: 99, background: '#e2e8f0', overflow: 'hidden' }}>
                          <div style={{ width: `${pct}%`, height: '100%', background: 'var(--brand)', borderRadius: 99 }} />
                        </div>
                      </td>
                    </tr>
                  )
                })}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {tab === 'runs' && (
        <div className="card" style={{ padding: 0, overflow: 'hidden', marginBottom: 0 }}>
          <div className="table-wrap" style={{ border: 'none', borderRadius: 0 }}>
            <table>
              <thead>
                <tr>
                  <th>Mã lượt chạy</th>
                  <th>Mã lịch</th>
                  <th>Kỳ cước</th>
                  <th>Nguồn chạy</th>
                  <th>Hóa đơn &amp; Đơn hàng</th>
                  <th className="right">Quota HĐ</th>
                  <th className="right">Tổng tiền</th>
                  <th>Thời điểm</th>
                </tr>
              </thead>
              <tbody>
                {recentRuns.length === 0 ? (
                  <tr><td colSpan={8} className="center muted">Chưa có lịch sử chạy kỳ định kỳ.</td></tr>
                ) : (
                  recentRuns.map((r) => (
                    <tr key={r.id}>
                      <td className="mono"><b>{r.runCode}</b></td>
                      <td className="mono">{r.scheduleCode}</td>
                      <td><span className="badge primary">{r.billingPeriodLabel} · Kỳ #{r.cycleNumber}</span></td>
                      <td>
                        <span className={`badge ${r.triggerType === 'AUTO_WORKER' ? 'info' : 'success'}`}>
                          {r.triggerType === 'AUTO_WORKER' ? 'AutoRenewalWorker' : 'Chạy tay (Run Now)'}
                        </span>
                      </td>
                      <td className="mono">
                        <div>{r.invoiceCode || 'Không phát hành HĐ'}</div>
                        <div className="muted">{r.orderCode || '—'}</div>
                      </td>
                      <td className="right tnum">+{fmtNum(r.quotaGranted)}</td>
                      <td className="right tnum"><strong>{fmtMoney(r.totalAmount)}</strong></td>
                      <td className="tnum">
                        <div>{fmtDateTime(r.executedAt)}</div>
                        <div className="muted">{r.executedBy}</div>
                      </td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {modalOpen && (
        <SubscriptionScheduleModal
          plans={plans}
          editing={editingItem}
          onClose={() => {
            setModalOpen(false)
            setEditingItem(null)
          }}
          onSaved={(text) => {
            setModalOpen(false)
            setEditingItem(null)
            notify(true, text)
            loadAll()
          }}
        />
      )}

      {pauseTarget && (
        <Modal
          title={`Tạm dừng tự gia hạn · ${pauseTarget.scheduleCode}`}
          onClose={() => setPauseTarget(null)}
          footer={
            <>
              <button type="button" className="btn gray" onClick={() => setPauseTarget(null)}>Hủy</button>
              <button type="submit" form="pause-rec-form" className="btn warning" disabled={busyId === pauseTarget.id}>
                {busyId === pauseTarget.id ? 'Đang xử lý...' : 'Xác nhận tạm dừng'}
              </button>
            </>
          }
        >
          <form id="pause-rec-form" onSubmit={handleConfirmPause}>
            <div style={{ marginBottom: 10, fontSize: 13 }}>
              Đơn vị: <b>{pauseTarget.customerName}</b> (MST <span className="mono">{pauseTarget.taxCode}</span>)
            </div>
            <label>Lý do tạm dừng</label>
            <textarea
              rows={3}
              value={pauseReason}
              onChange={(e) => setPauseReason(e.target.value)}
              placeholder="Ví dụ: Khách hàng yêu cầu tạm ngưng chờ ký phụ lục gia hạn..."
            />
          </form>
        </Modal>
      )}

      {detailData && (
        <Modal
          title={`Chi tiết Lịch định kỳ · ${detailData.item?.scheduleCode}`}
          size="wide"
          onClose={() => setDetailData(null)}
          footer={
            <button type="button" className="btn gray" onClick={() => setDetailData(null)}>Đóng</button>
          }
        >
          <div className="dl">
            <div className="dl-item"><span className="k">MST / Đơn vị</span><span className="v">{detailData.item?.taxCode} · {detailData.item?.customerName}</span></div>
            <div className="dl-item"><span className="k">Gói thuê bao</span><span className="v">{detailData.item?.planName}</span></div>
            <div className="dl-item"><span className="k">Tổng thu mỗi kỳ</span><span className="v">{fmtMoney(detailData.item?.grossAmount)}</span></div>
            <div className="dl-item"><span className="k">Quota mỗi kỳ</span><span className="v">+{fmtNum(detailData.item?.includedInvoices)} HĐ</span></div>
          </div>

          <div className="section-h">Lịch sử các kỳ đã phát hành ({detailData.runs?.length || 0})</div>
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Mã lượt chạy</th>
                  <th>Kỳ</th>
                  <th>Hóa đơn</th>
                  <th>Đơn hàng</th>
                  <th className="right">Quota</th>
                  <th className="right">Tổng tiền</th>
                  <th>Thời gian</th>
                </tr>
              </thead>
              <tbody>
                {(detailData.runs || []).length === 0 ? (
                  <tr><td colSpan={7} className="center muted">Chưa phát sinh kỳ chạy nào.</td></tr>
                ) : (
                  detailData.runs.map((r) => (
                    <tr key={r.id}>
                      <td className="mono">{r.runCode}</td>
                      <td>{r.billingPeriodLabel} (#{r.cycleNumber})</td>
                      <td className="mono">{r.invoiceCode || '—'}</td>
                      <td className="mono">{r.orderCode || '—'}</td>
                      <td className="right tnum">+{fmtNum(r.quotaGranted)}</td>
                      <td className="right tnum">{fmtMoney(r.totalAmount)}</td>
                      <td className="tnum">{fmtDateTime(r.executedAt)}</td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>
        </Modal>
      )}
    </div>
  )
}
