/**
 * EnterprisePrimitives.jsx — Bộ thành phần giao diện thương mại QInvoice TVAN Enterprise.
 * Bao gồm: Icon SVG nét mảnh, Biểu đồ SVG (EnterpriseBarChart, EnterpriseDonutChart),
 * WorkflowStepper, CommandPalette (Ctrl+K), và SkeletonRows.
 */
import React, { useEffect, useMemo, useRef, useState } from 'react'
import {
  LayoutDashboard,
  FileText,
  Car,
  Warehouse,
  CreditCard,
  BarChart3,
  ShieldCheck,
  Users,
  Settings,
  Search,
  Printer,
  Wrench,
  QrCode,
  Layers,
  Mail,
  FolderOpen,
  LayoutGrid,
  Building2,
  ChevronLeft,
  ChevronRight,
  ExternalLink,
  LogOut,
  KeyRound,
  Clock,
  Check,
} from 'lucide-react'

const ICON_MAP = {
  dashboard: LayoutDashboard,
  order: FileText,
  car: Car,
  warehouse: Warehouse,
  finance: CreditCard,
  chart: BarChart3,
  shield: ShieldCheck,
  users: Users,
  settings: Settings,
  search: Search,
  printer: Printer,
  wrench: Wrench,
  qr: QrCode,
  layers: Layers,
  mail: Mail,
  folder: FolderOpen,
  grid: LayoutGrid,
  building: Building2,
  chevronLeft: ChevronLeft,
  chevronRight: ChevronRight,
  external: ExternalLink,
  logout: LogOut,
  key: KeyRound,
}

/**
 * Biểu tượng vector Lucide nét mảnh theo chuẩn VinaCore UI/UX Pro Max.
 * @param {{ name: string, size?: number, strokeWidth?: number }} props
 */
export function Icon({ name, size = 18, strokeWidth = 1.85 }) {
  const Comp = ICON_MAP[name] || Clock
  return <Comp size={size} strokeWidth={strokeWidth} aria-hidden="true" style={{ flexShrink: 0 }} />
}

/**
 * Biểu đồ cột SVG tương tác cho Dashboard doanh nghiệp.
 * @param {{ data: Array<{label: string, value: number, color?: string}>, height?: number, color?: string, valueFmt?: (v: number) => string }} props
 */
export function EnterpriseBarChart({ data = [], height = 210, color = 'var(--brand)', valueFmt = v => v.toLocaleString('vi-VN') }) {
  const max = Math.max(1, ...data.map(d => Number(d.value) || 0))
  const w = 520
  const padL = 42, padB = 28, padT = 18, padR = 12
  const chartW = w - padL - padR
  const chartH = height - padT - padB
  const step = data.length ? chartW / data.length : chartW
  const barW = Math.min(34, step * 0.58)

  return (
    <svg viewBox={`0 0 ${w} ${height}`} style={{ width: '100%', height: 'auto', display: 'block' }}>
      {[0, 0.25, 0.5, 0.75, 1].map((t, i) => {
        const y = padT + chartH * (1 - t)
        return (
          <g key={i}>
            <line x1={padL} y1={y} x2={w - padR} y2={y} stroke="#e2e8f0" strokeDasharray={t === 0 ? undefined : '3 3'} />
            <text x={padL - 6} y={y + 4} textAnchor="end" fontSize="10" fill="#64748b">{Math.round(max * t)}</text>
          </g>
        )
      })}
      {data.map((d, idx) => {
        const val = Number(d.value) || 0
        const h = (val / max) * chartH
        const x = padL + idx * step + (step - barW) / 2
        const y = padT + chartH - h
        return (
          <g key={idx}>
            <title>{`${d.label}: ${valueFmt(val)}`}</title>
            <rect x={x} y={y} width={barW} height={Math.max(2, h)} rx="5" fill={d.color || color} opacity="0.92" />
            <text x={x + barW / 2} y={y - 5} textAnchor="middle" fontSize="10" fontWeight="600" fill="#334155">{val > 0 ? val : ''}</text>
            <text x={x + barW / 2} y={height - 8} textAnchor="middle" fontSize="10.5" fill="#64748b">{d.label}</text>
          </g>
        )
      })}
    </svg>
  )
}

/**
 * Biểu đồ Donut SVG phân bổ tỷ trọng trạng thái hóa đơn & mã CQT.
 * @param {{ slices: Array<{label: string, value: number, color: string}>, size?: number, centerLabel?: string }} props
 */
export function EnterpriseDonutChart({ slices = [], size = 168, centerLabel = 'Hóa đơn' }) {
  const total = slices.reduce((s, x) => s + (Number(x.value) || 0), 0) || 1
  const sumRaw = slices.reduce((a, b) => a + (Number(b.value) || 0), 0)
  const r = 58, c = 2 * Math.PI * r
  let offset = 0
  return (
    <div style={{ display: 'flex', alignItems: 'center', gap: 18, flexWrap: 'wrap' }}>
      <svg width={size} height={size} viewBox="0 0 160 160">
        <circle cx="80" cy="80" r={r} fill="none" stroke="#f1f5f9" strokeWidth="20" />
        {slices.map((s, i) => {
          const val = Number(s.value) || 0
          const frac = val / total
          const dash = `${frac * c} ${c}`
          const el = (
            <circle key={i} cx="80" cy="80" r={r} fill="none" stroke={s.color} strokeWidth="20"
              strokeDasharray={dash} strokeDashoffset={-offset} transform="rotate(-90 80 80)">
              <title>{`${s.label}: ${val} (${Math.round(frac * 100)}%)`}</title>
            </circle>
          )
          offset += frac * c
          return el
        })}
        <text x="80" y="76" textAnchor="middle" fontSize="22" fontWeight="800" fill="#0f172a">{sumRaw}</text>
        <text x="80" y="94" textAnchor="middle" fontSize="11" fill="#64748b">{centerLabel}</text>
      </svg>
      <div style={{ display: 'flex', flexDirection: 'column', gap: 7, flex: 1, minWidth: 130 }}>
        {slices.map((s, i) => (
          <div key={i} style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', fontSize: 12.5 }}>
            <span style={{ display: 'inline-flex', alignItems: 'center', gap: 7, color: '#334155' }}>
              <span style={{ width: 9, height: 9, borderRadius: 3, background: s.color }} />
              {s.label}
            </span>
            <b className="tnum">{s.value}</b>
          </div>
        ))}
      </div>
    </div>
  )
}

/**
 * Thanh tiến trình phê duyệt nghiệp vụ hóa đơn (Nháp -> Cấp số -> Ký số -> Gửi CQT -> Cấp mã).
 * @param {{ steps: string[], currentIdx: number }} props
 */
export function WorkflowStepper({ steps = [], currentIdx = 0 }) {
  return (
    <div className="stepper">
      {steps.map((s, i) => {
        const cls = i < currentIdx ? 'done' : i === currentIdx ? 'active' : ''
        return (
          <div key={i} className={`step-node ${cls}`}>
            <div className="step-dot">{i < currentIdx ? <Check size={14} strokeWidth={2.2} aria-hidden="true" /> : i + 1}</div>
            <span className="step-label">{s}</span>
            {i < steps.length - 1 && <div className="step-line" />}
          </div>
        )
      })}
    </div>
  )
}

/**
 * Hộp tìm nhanh toàn cục Ctrl+K (Command Palette).
 * @param {{ open: boolean, onClose: () => void, items: Array<{label: string, group?: string, path: string}>, onNavigate: (path: string) => void }} props
 */
export function CommandPalette({ open, onClose, items = [], onNavigate }) {
  const [q, setQ] = useState('')
  const downOnBackdrop = useRef(false)
  useEffect(() => { if (!open) setQ('') }, [open])
  const filtered = useMemo(() => {
    const k = q.trim().toLowerCase()
    if (!k) return items.slice(0, 14)
    return items.filter(it => `${it.label} ${it.group || ''} ${it.path || ''}`.toLowerCase().includes(k)).slice(0, 18)
  }, [items, q])

  if (!open) return null
  return (
    <div
      className="modal-bg top"
      onMouseDown={e => { downOnBackdrop.current = e.target === e.currentTarget }}
      onClick={e => {
        if (downOnBackdrop.current && e.target === e.currentTarget) onClose?.()
        downOnBackdrop.current = false
      }}
    >
      <div className="modal cmd-modal" onClick={e => e.stopPropagation()}>
        <input autoFocus className="cmd-input" value={q} onChange={e => setQ(e.target.value)}
          placeholder="Tìm nhanh phân hệ, chức năng, báo cáo... (Esc để đóng)" />
        <div className="cmd-list">
          {filtered.length === 0 && <div className="muted center" style={{ padding: 20 }}>Không có kết quả phù hợp.</div>}
          {filtered.map((it, idx) => (
            <button key={idx} type="button" className="cmd-item" onClick={() => { onNavigate(it.path); onClose() }}>
              <span><b>{it.label}</b></span>
              <span className="pill">{it.group || 'Phân hệ'}</span>
            </button>
          ))}
        </div>
      </div>
    </div>
  )
}

/**
 * Bảng hiệu ứng tải dữ liệu mượt (Skeleton).
 * @param {{ cols?: number, rows?: number }} props
 */
export function SkeletonRows({ cols = 6, rows = 5 }) {
  return (
    <>
      {Array.from({ length: rows }).map((_, r) => (
        <tr key={r}>
          {Array.from({ length: cols }).map((__, c) => (
            <td key={c}><div className="skel" style={{ width: c === 0 ? '60%' : '82%' }} /></td>
          ))}
        </tr>
      ))}
    </>
  )
}
