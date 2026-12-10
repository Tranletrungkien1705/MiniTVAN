import React, { useEffect, useRef, useState } from 'react'
import { lookups } from '../api'
import { Icon } from './EnterprisePrimitives'

export function Flash({ msg, onClose }) {
  if (!msg) return null
  return (
    <div className={`flash ${msg.ok ? 'ok' : 'err'}`} role="alert">
      <span>{msg.text}</span>
      {onClose && <button type="button" className="btn xs gray" onClick={onClose}>×</button>}
    </div>
  )
}

export function StatusBadge({ value, textOverride, cssOverride }) {
  if (cssOverride && textOverride) {
    return <span className={`badge ${cssOverride}`}>{textOverride}</span>
  }
  const v = String(value ?? '').trim().toUpperCase()
  const map = {
    '1': ['success', 'Hoạt động (1)'],
    '0': ['danger', 'Ngưng (0)'],
    DRAFT: ['warning', 'Nháp'],
    ISSUED: ['success', 'Đã phát hành'],
    INACTIVE: ['dark', 'Ngưng dùng'],
    CANCELLED: ['dark', 'Đã hủy'],
    PENDING: ['warning', 'Chờ duyệt'],
    APPROVED: ['success', 'Đã duyệt'],
    PAID: ['success', 'Đã thanh toán'],
    SENT: ['info', 'Đã gửi CQT'],
    ACCEPTED: ['success', 'CQT chấp nhận'],
    REJECTED: ['danger', 'CQT từ chối'],
    VERIFIED: ['success', 'Đã xác minh CQT'],
    OPEN: ['info', 'Đang mở'],
    RESOLVED: ['success', 'Đã xử lý'],
    CLOSED: ['dark', 'Đã đóng'],
    NEW: ['warning', 'Mới tạo'],
    APPROVE: ['success', 'Đã duyệt'],
    CANCEL: ['danger', 'Đã hủy'],
  }
  const [css, text] = map[v] || ['secondary', textOverride || (value !== undefined && value !== null && value !== '' ? String(value) : '—')]
  return <span className={`badge ${css}`}>{text}</span>
}

export function Modal({ title, onClose, size = '', top = false, footer, children }) {
  const downOnBackdrop = useRef(false)
  useEffect(() => {
    const onKey = (e) => {
      if (e.key === 'Escape') onClose?.()
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [onClose])

  return (
    <div
      className={`modal-bg ${top ? 'top' : ''}`}
      onMouseDown={e => { downOnBackdrop.current = e.target === e.currentTarget }}
      onClick={e => {
        if (downOnBackdrop.current && e.target === e.currentTarget) onClose?.()
        downOnBackdrop.current = false
      }}
      role="dialog"
      aria-modal="true"
      aria-label={title}
    >
      <div className={`modal ${size}`} onClick={e => e.stopPropagation()}>
        <div className="modal-head">
          <h2>{title}</h2>
          <button type="button" className="btn gray sm" onClick={onClose}>Đóng</button>
        </div>
        <div className="modal-body">{children}</div>
        {footer && <div className="modal-foot">{footer}</div>}
      </div>
    </div>
  )
}

/** Modal xem chi tiết một bản ghi (chỉ đọc) — dùng cho nhấp đúp hàng bảng. */
export function RecordDetailModal({ title, item, onClose }) {
  return (
    <Modal title={title} size="wide" onClose={onClose}>
      <div className="dl">
        {Object.entries(item || {}).filter(([, v]) => v === null || typeof v !== "object").map(([k, v]) => (
          <div key={k} className="dl-item"><span className="k">{k}</span><span className="v">{v === null || v === undefined || v === "" ? "—" : String(v)}</span></div>
        ))}
      </div>
    </Modal>
  )
}

export function Pager({ page, pageSize, total, onPage, onPageSize }) {
  const ps = pageSize || 15
  const pages = Math.max(1, Math.ceil((total || 0) / ps))
  return (
    <div className="pager">
      <span>Tổng <b>{total}</b> bản ghi · Trang <b>{page}/{pages}</b></span>
      <div className="row" style={{ gap: 8 }}>
        {onPageSize && (
          <label className="row" style={{ margin: 0, gap: 6, fontSize: 12.5, fontWeight: 500, color: 'var(--text-muted)' }}>
            <span>Hiển thị</span>
            <select
              value={ps}
              onChange={e => onPageSize(Number(e.target.value))}
              style={{ height: 30, borderRadius: 6, border: '1px solid var(--border)', padding: '0 6px', fontSize: 12.5 }}
            >
              <option value={15}>15 / trang</option>
              <option value={25}>25 / trang</option>
              <option value={50}>50 / trang</option>
            </select>
          </label>
        )}
        <button type="button" className="btn sm gray" disabled={page <= 1} onClick={() => onPage(page - 1)}>← Trước</button>
        <button type="button" className="btn sm gray" disabled={page >= pages} onClick={() => onPage(page + 1)}>Sau →</button>
      </div>
    </div>
  )
}

export function getPropCI(obj, key) {
  if (!obj || !key) return undefined
  if (obj[key] !== undefined) return obj[key]
  const low = key.toLowerCase()
  for (const k of Object.keys(obj)) {
    if (k.toLowerCase() === low) return obj[k]
  }
  return undefined
}

// Cấu hình toàn bộ Popup Picker dùng chung trong MiniTVAN
export const PICKER_CONFIGS = {
  nnt: {
    title: 'Chọn Người nộp thuế (NNT)',
    fetch: lookups.nnts,
    keyField: 'mst',
    labelField: 'name',
    cols: [
      { k: 'id', l: 'ID' },
      { k: 'mst', l: 'MST' },
      { k: 'name', l: 'Tên đơn vị' },
      { k: 'regStatusText', l: 'Trạng thái ĐK' },
      { k: 'provinceCode', l: 'Tỉnh' },
      { k: 'govTaxId', l: 'CQT' },
    ]
  },
  tempInvoice: {
    title: 'Chọn Mẫu hóa đơn',
    fetch: lookups.tempInvoices,
    keyField: 'tInvoiceCode',
    labelField: 'tInvoiceName',
    cols: [
      { k: 'tInvoiceCode', l: 'Mã mẫu' },
      { k: 'tInvoiceName', l: 'Tên mẫu hóa đơn' },
      { k: 'invoiceType', l: 'Loại HĐ' },
      { k: 'formNo', l: 'Mẫu số' },
      { k: 'symbol', l: 'Ký hiệu' },
      { k: 'status', l: 'Trạng thái' },
    ]
  },
  customer: {
    title: 'Chọn Khách hàng',
    fetch: lookups.customers,
    keyField: 'customerNntCode',
    labelField: 'customerNntName',
    cols: [
      { k: 'customerNntCode', l: 'Mã KH' },
      { k: 'customerMst', l: 'MST KH' },
      { k: 'customerNntName', l: 'Tên khách hàng' },
      { k: 'customerNntAddress', l: 'Địa chỉ' },
      { k: 'customerNntEmail', l: 'Email' },
    ]
  },
  productId: {
    title: 'Chọn Hàng hóa / Dịch vụ',
    fetch: lookups.productIds,
    keyField: 'specCode',
    labelField: 'msSpecName',
    cols: [
      { k: 'productId', l: 'ProductID' },
      { k: 'specCode', l: 'Mã HH' },
      { k: 'msSpecName', l: 'Tên hàng hóa / dịch vụ' },
      { k: 'mspUnitName', l: 'ĐVT' },
      { k: 'flagActive', l: 'TT' },
    ]
  },
  province: {
    title: 'Chọn Tỉnh / Thành phố',
    fetch: lookups.provinces,
    keyField: 'provinceCode',
    labelField: 'provinceName',
    cols: [
      { k: 'provinceCode', l: 'Mã tỉnh' },
      { k: 'provinceName', l: 'Tên tỉnh / thành phố' },
      { k: 'flagActive', l: 'TT' },
    ]
  },
  district: {
    title: 'Chọn Quận / Huyện',
    fetch: lookups.districts,
    keyField: 'districtCode',
    labelField: 'districtName',
    cols: [
      { k: 'districtCode', l: 'Mã huyện' },
      { k: 'districtName', l: 'Tên quận / huyện' },
      { k: 'provinceCode', l: 'Mã tỉnh' },
      { k: 'flagActive', l: 'TT' },
    ]
  },
  govTaxId: {
    title: 'Chọn Cơ quan thuế',
    fetch: lookups.govTaxIds,
    keyField: 'govTaxID',
    labelField: 'govTaxName',
    cols: [
      { k: 'govTaxID', l: 'Mã CQT' },
      { k: 'govTaxName', l: 'Tên Cơ quan thuế' },
      { k: 'provinceCode', l: 'Tỉnh' },
      { k: 'districtCode', l: 'Huyện' },
    ]
  },
  dealer: {
    title: 'Chọn Đại lý / Đối tác',
    fetch: lookups.dealers,
    keyField: 'dlCode',
    labelField: 'dlName',
    cols: [
      { k: 'dlCode', l: 'Mã ĐL' },
      { k: 'dlName', l: 'Tên đại lý' },
      { k: 'provinceCode', l: 'Tỉnh' },
      { k: 'dlPhoneNo', l: 'SĐT' },
    ]
  },
  tempGroup: {
    title: 'Chọn Nhóm mẫu hóa đơn',
    fetch: lookups.tempGroups,
    keyField: 'invoiceTGroupCode',
    labelField: 'invoiceTGroupName',
    cols: [
      { k: 'invoiceTGroupCode', l: 'Mã nhóm mẫu' },
      { k: 'invoiceTGroupName', l: 'Tên nhóm mẫu' },
      { k: 'vatType', l: 'Loại VAT' },
      { k: 'ttType', l: 'Thông tư' },
    ]
  },
  invoiceType: {
    title: 'Chọn Loại hóa đơn',
    fetch: lookups.invoiceTypes,
    keyField: 'invoiceType',
    labelField: 'invoiceTypeName',
    cols: [
      { k: 'invoiceType', l: 'Mã loại' },
      { k: 'invoiceTypeName', l: 'Tên loại hóa đơn' },
      { k: 'ttType', l: 'Thông tư' },
    ]
  },
  sysUser: {
    title: 'Chọn Người dùng hệ thống',
    fetch: lookups.sysUsers,
    keyField: 'userCode',
    labelField: 'userName',
    cols: [
      { k: 'userCode', l: 'UserCode' },
      { k: 'userName', l: 'Họ tên' },
      { k: 'mst', l: 'MST' },
      { k: 'eMail', l: 'Email' },
    ]
  },
  sysGroup: {
    title: 'Chọn Nhóm quyền',
    fetch: lookups.sysGroups,
    keyField: 'groupCode',
    labelField: 'groupName',
    cols: [
      { k: 'groupCode', l: 'Mã nhóm' },
      { k: 'groupName', l: 'Tên nhóm quyền' },
      { k: 'flagActive', l: 'TT' },
    ]
  },
  invoice: {
    title: 'Chọn Hóa đơn gốc',
    fetch: lookups.invoices,
    keyField: 'invoiceCode',
    labelField: 'no',
    cols: [
      { k: 'invoiceCode', l: 'Mã HĐ' },
      { k: 'symbol', l: 'Ký hiệu' },
      { k: 'no', l: 'Số HĐ' },
      { k: 'buyerName', l: 'Người mua' },
      { k: 'tctCode', l: 'Mã CQT' },
    ]
  }
}

export function PopupPickerModal({ type, multi = false, onSelect, onClose, title }) {
  const cfg = PICKER_CONFIGS[type]
  const [q, setQ] = useState('')
  const [allRows, setAllRows] = useState([])
  const [loading, setLoading] = useState(true)
  const [err, setErr] = useState('')
  const [picked, setPicked] = useState({})

  const load = async (kw = q) => {
    if (!cfg) return
    setLoading(true); setErr('')
    try {
      const r = await cfg.fetch(kw)
      setAllRows(r.items || [])
    } catch (e) { setErr(e.message) }
    finally { setLoading(false) }
  }
  useEffect(() => { load('') }, [type])

  const kw = q.trim().toLowerCase()
  const rows = kw
    ? allRows.filter(r => cfg.cols.some(c => String(getPropCI(r, c.k) ?? '').toLowerCase().includes(kw)))
    : allRows

  const toggle = (row) => {
    const k = String(getPropCI(row, cfg.keyField) ?? '')
    setPicked(prev => {
      const next = { ...prev }
      if (next[k]) delete next[k]
      else next[k] = row
      return next
    })
  }

  const confirmMulti = () => {
    const arr = Object.values(picked)
    if (arr.length > 0) onSelect(arr)
    onClose()
  }

  return (
    <Modal
      title={title || cfg?.title || 'Chọn dữ liệu'}
      size="wide"
      top
      onClose={onClose}
      footer={multi ? (
        <>
          <span className="muted" style={{ marginRight: 'auto' }}>Đã chọn: <b>{Object.keys(picked).length}</b> dòng</span>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="button" className="btn" disabled={Object.keys(picked).length === 0} onClick={confirmMulti}>
            Áp dụng ({Object.keys(picked).length})
          </button>
        </>
      ) : null}
    >
      <div className="toolbar">
        <input
          style={{ flex: 1 }}
          placeholder="Nhập mã / tên để lọc nhanh..."
          value={q}
          onChange={e => setQ(e.target.value)}
          onKeyDown={e => e.key === 'Enter' && load(q)}
          autoFocus
        />
        <button type="button" className="btn sm" onClick={() => load(q)}>Tìm kiếm</button>
      </div>
      {err && <Flash msg={{ ok: false, text: err }} />}
      <div className="table-wrap" style={{ maxHeight: 420, overflowY: 'auto' }}>
        <table>
          <thead>
            <tr>
              {multi && <th style={{ width: 34 }}>Chọn</th>}
              {cfg?.cols.map(c => <th key={c.k}>{c.l}</th>)}
              {!multi && <th style={{ width: 76 }}>Thao tác</th>}
            </tr>
          </thead>
          <tbody>
            {loading && <tr><td colSpan={(cfg?.cols.length || 1) + 1} className="muted center" style={{ padding: 18 }}>Đang tải dữ liệu thực từ API...</td></tr>}
            {!loading && rows.length === 0 && <tr><td colSpan={(cfg?.cols.length || 1) + 1} className="muted center" style={{ padding: 18 }}>Không có dữ liệu phù hợp.</td></tr>}
            {!loading && rows.map((row, idx) => {
              const kv = String(getPropCI(row, cfg.keyField) ?? idx)
              const isSel = Boolean(picked[kv])
              return (
                <tr key={kv + '_' + idx} className="clickable" onClick={() => multi ? toggle(row) : (onSelect(row), onClose())}>
                  {multi && <td className="center"><input type="checkbox" checked={isSel} onChange={() => toggle(row)} onClick={e => e.stopPropagation()} /></td>}
                  {cfg.cols.map(c => <td key={c.k} className={c.k === cfg.keyField ? 'mono' : ''}>{String(getPropCI(row, c.k) ?? '—')}</td>)}
                  {!multi && (
                    <td>
                      <button type="button" className="btn xs" onClick={e => { e.stopPropagation(); onSelect(row); onClose() }}>Chọn</button>
                    </td>
                  )}
                </tr>
              )
            })}
          </tbody>
        </table>
      </div>
    </Modal>
  )
}

export function PickerField({ label, type, value, onChange, onPickRow, placeholder, required, readOnly }) {
  const [open, setOpen] = useState(false)
  const cfg = PICKER_CONFIGS[type]
  return (
    <div>
      {label && <label>{label}{required && <span style={{ color: 'var(--danger)' }}> *</span>}</label>}
      <div className="picker-box">
        <input
          value={value ?? ''}
          onChange={e => onChange(e.target.value)}
          placeholder={placeholder || `Nhập hoặc chọn ${label || type}...`}
          readOnly={readOnly}
          required={required}
        />
        <button type="button" className="btn ghost sm" title={`Mở popup chọn ${cfg?.title || type}`} onClick={() => setOpen(true)}>
          Chọn
        </button>
      </div>
      {open && (
        <PopupPickerModal
          type={type}
          onClose={() => setOpen(false)}
          onSelect={(row) => {
            const val = getPropCI(row, cfg.keyField) ?? ''
            onChange(String(val))
            if (onPickRow) onPickRow(row)
          }}
        />
      )}
    </div>
  )
}

export function ExportActions({ onExcel, onPdf, disabled = false, size = 'sm', onError }) {
  const [busy, setBusy] = useState('')

  const run = async (kind, fn) => {
    if (!fn || busy) return
    setBusy(kind)
    try {
      await fn()
    } catch (e) {
      if (onError) onError(e?.message || 'Lỗi xuất tệp')
      else console.error(e)
    } finally {
      setBusy('')
    }
  }

  return (
    <>
      {onExcel && (
        <button
          type="button"
          className={`btn ghost ${size}`}
          disabled={disabled || busy !== ''}
          onClick={() => run('xlsx', onExcel)}
          title="Xuất sổ làm việc Excel (.xlsx)"
        >
          <Icon name="layers" size={14} />
          <span>{busy === 'xlsx' ? 'Đang xuất...' : 'Xuất Excel (.xlsx)'}</span>
        </button>
      )}
      {onPdf && (
        <button
          type="button"
          className={`btn ghost ${size}`}
          disabled={disabled || busy !== ''}
          onClick={() => run('pdf', onPdf)}
          title="Xem bản in / Tải báo cáo PDF"
        >
          <Icon name="printer" size={14} />
          <span>{busy === 'pdf' ? 'Đang tạo PDF...' : 'In / Tải PDF'}</span>
        </button>
      )}
    </>
  )
}
