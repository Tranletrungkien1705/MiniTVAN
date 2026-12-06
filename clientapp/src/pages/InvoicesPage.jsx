/**
 * InvoicesPage.jsx — Quản lý Hóa đơn Điện tử Đa dòng (1VAT / NVAT).
 * Tích hợp quy trình WorkflowStepper (Nháp -> Cấp số -> Ký số -> Gửi CQT -> Cấp mã),
 * xem trước bản thể hiện A4 chuẩn TT78/2021 và thao tác phát hành CQT.
 */
import React, { useEffect, useState } from 'react'
import { api, downloadCsvRows, fmtDate, fmtDateTime, fmtMoney, ISTATUS } from '../api'
import { Icon, WorkflowStepper } from '../components/EnterprisePrimitives'
import { Flash, Modal, Pager, PickerField, PopupPickerModal, StatusBadge, getPropCI } from '../components/UiKit'

const VAT_OPTIONS = [
  { code: 'VAT10', label: '10%', rate: 10 },
  { code: 'VAT8', label: '8%', rate: 8 },
  { code: 'VAT5', label: '5%', rate: 5 },
  { code: 'VAT0', label: '0%', rate: 0 },
  { code: 'KCT', label: 'KCT', rate: 0 },
  { code: 'KKKNT', label: 'KKKNT', rate: 0 },
]

const emptyLine = () => ({
  invoiceDtlType: 'GOODS',
  specCode: '',
  specName: '',
  productId: '',
  unitName: 'Chiếc',
  qty: 1,
  unitPrice: 1000000,
  discountRate: 0,
  valDiscount: 0,
  vatRateCode: 'VAT10',
})

function calcLine(l, vatMode) {
  const qty = Number(l.qty) || 0
  const price = Number(l.unitPrice) || 0
  const discRate = Number(l.discountRate) || 0
  const gross = Math.round(qty * price)
  const valDiscount = Number(l.valDiscount) > 0 ? Number(l.valDiscount) : Math.round(gross * discRate / 100)
  const valInvoice = Math.max(0, gross - valDiscount)
  const vatOpt = VAT_OPTIONS.find(v => v.code === l.vatRateCode) || VAT_OPTIONS[0]
  const isNoTax = ['FEES', 'PHI', 'NOTES'].includes(l.invoiceDtlType) || vatMode === 'HDBH'
  const rate = isNoTax ? 0 : vatOpt.rate
  const valTax = Math.round(valInvoice * rate / 100)
  return { ...l, valDiscount, valInvoice, vatRate: rate, valTax, valAfterTax: valInvoice + valTax }
}

export default function InvoicesPage() {
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [filter, setFilter] = useState({ q: '', mst: '', customerMst: '', sign: '', status: '', page: 1, pageSize: 12 })
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)
  const [createMode, setCreateMode] = useState(null)
  const [openId, setOpenId] = useState(null)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 5000) }

  const load = async (f = filter) => {
    setLoading(true)
    try {
      const params = { ...f }
      if (params.status === '') delete params.status
      const r = await api.invoicesSearch(params)
      setRows(r.items); setTotal(r.total)
    } catch (e) { flash(false, e.message) }
    finally { setLoading(false) }
  }

  useEffect(() => { load(filter) }, [filter.page])

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h2 className="card-title">Quản lý Hóa đơn điện tử (Invoice_Invoice)</h2>
            <div className="muted">Lập hóa đơn đa dòng tự tính thuế suất · Popup chọn NNT / Mẫu HĐ / Khách hàng / Hàng hóa · Ký số &amp; Phát hành CQT</div>
          </div>
          <div className="row">
            <button className="btn ghost sm" disabled={rows.length === 0} onClick={() => downloadCsvRows('hoa_don_dien_tu.csv', rows)}>
              Xuất CSV
            </button>
            <button className="btn ghost sm" onClick={() => setCreateMode('1VAT')}>+ Lập HĐ 1VAT</button>
            <button className="btn sm" onClick={() => setCreateMode('NVAT')}>+ Lập HĐ NVAT</button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <div className="filter-bar">
          <div className="f-item" style={{ minWidth: 190 }}>
            <label>Từ khóa (Số / Mã HĐ / Người mua)</label>
            <input
              value={filter.q}
              onChange={e => setFilter({ ...filter, q: e.target.value })}
              onKeyDown={e => e.key === 'Enter' && (setFilter(p => ({ ...p, page: 1 })), load({ ...filter, page: 1 }))}
              placeholder="Tìm số HĐ, tên người mua..."
            />
          </div>
          <div className="f-item" style={{ minWidth: 200 }}>
            <PickerField label="MST người bán (NNT)" type="nnt" value={filter.mst} onChange={v => setFilter({ ...filter, mst: v })} />
          </div>
          <div className="f-item">
            <label>MST người mua</label>
            <input value={filter.customerMst} onChange={e => setFilter({ ...filter, customerMst: e.target.value })} placeholder="MST KH..." />
          </div>
          <div className="f-item">
            <label>Ký hiệu</label>
            <input value={filter.sign} onChange={e => setFilter({ ...filter, sign: e.target.value })} placeholder="1C26TAA" />
          </div>
          <div className="f-item">
            <label>Trạng thái CQT</label>
            <select value={filter.status} onChange={e => setFilter({ ...filter, status: e.target.value })}>
              <option value="">Tất cả</option>
              {ISTATUS.map((s, i) => <option key={i} value={i}>{s}</option>)}
            </select>
          </div>
          <button className="btn sm" onClick={() => { const nf = { ...filter, page: 1 }; setFilter(nf); load(nf) }}>Tìm kiếm</button>
          <button className="btn gray sm" onClick={() => { const nf = { q: '', mst: '', customerMst: '', sign: '', status: '', page: 1, pageSize: 12 }; setFilter(nf); load(nf) }}>Làm mới</button>
        </div>

        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Mẫu / Ký hiệu</th>
                <th>Số HĐ</th>
                <th>Ngày lập</th>
                <th>Người bán (MST)</th>
                <th>Người mua</th>
                <th className="right">Tiền hàng</th>
                <th className="right">Thuế VAT</th>
                <th className="right">Tổng thanh toán</th>
                <th>Mã CQT</th>
                <th>Trạng thái</th>
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {loading && <tr><td colSpan={11} className="center muted" style={{ padding: 20 }}>Đang tải...</td></tr>}
              {!loading && rows.length === 0 && <tr><td colSpan={11} className="center muted" style={{ padding: 20 }}>Chưa có hóa đơn nào.</td></tr>}
              {!loading && rows.map(i => (
                <tr key={i.id} className="clickable" onClick={() => setOpenId(i.id)}>
                  <td className="mono">{i.formNo || '1'} / <b>{i.symbol}</b></td>
                  <td className="mono"><b>{i.no || '—'}</b></td>
                  <td>{fmtDate(i.issuedDate)}</td>
                  <td className="mono">{i.nntMst || '—'}</td>
                  <td>
                    <div><b>{i.buyerName}</b></div>
                    {i.buyerMst && <div className="muted mono" style={{ fontSize: 11.5 }}>MST: {i.buyerMst}</div>}
                  </td>
                  <td className="right">{fmtMoney(i.amount)}</td>
                  <td className="right">{fmtMoney(i.vat)}</td>
                  <td className="right"><b>{fmtMoney(i.total)}</b></td>
                  <td className="mono">{i.tctCode || '—'}</td>
                  <td><StatusBadge value={i.status} textOverride={i.statusText} cssOverride={i.statusCss} /></td>
                  <td>
                    <button className="btn ghost xs" onClick={e => { e.stopPropagation(); setOpenId(i.id) }}>Chi tiết / Phát hành</button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        <Pager page={filter.page} pageSize={filter.pageSize} total={total} onPage={p => setFilter({ ...filter, page: p })} />
      </div>

      {createMode && (
        <InvoiceCreateModal
          initialVatMode={createMode}
          onClose={() => setCreateMode(null)}
          onSaved={(text, createdId) => {
            setCreateMode(null)
            flash(true, text)
            load({ ...filter, page: 1 })
            if (createdId) setOpenId(createdId)
          }}
        />
      )}

      {openId && (
        <InvoiceDetailModal
          id={openId}
          onClose={() => setOpenId(null)}
          onChanged={(text) => { if (text) flash(true, text); load(filter) }}
        />
      )}
    </div>
  )
}

function InvoiceCreateModal({ initialVatMode = 'NVAT', onClose, onSaved }) {
  const [form, setForm] = useState({
    sellerMst: '0101243150',
    sellerName: '',
    tInvoiceCode: initialVatMode === '1VAT' ? 'MAU_01GTKT_001' : 'MAU_NVAT_001',
    invoiceType: '01GTKT',
    vatMode: initialVatMode,
    formNo: '1',
    symbol: '1C26TAA',
    buyerCode: '',
    buyerName: '',
    buyerMst: '',
    buyerAddress: '',
    emailSend: '',
    paymentMethodCode: 'TMCK',
    currencyCode: 'VND',
    currencyRate: 1,
    flagCKTM: '0',
    flagGiamTru20: false,
    declareNo: '',
    declareDate: '',
  })
  const [lines, setLines] = useState([emptyLine()])
  const [pickerRowIdx, setPickerRowIdx] = useState(null)
  const [apiCalc, setApiCalc] = useState(null)
  const [saving, setSaving] = useState(false)
  const [err, setErr] = useState('')

  useEffect(() => {
    api.nnts().then(r => {
      const reg = (r.items || []).find(n => n.regStatus === 2) || (r.items || [])[0]
      if (reg) setForm(f => ({ ...f, sellerMst: reg.mst, sellerName: reg.name }))
    }).catch(() => {})
    api.tempInvoices().then(r => {
      const tpl = (r.items || []).find(t => t.status === 'ISSUED') || (r.items || [])[0]
      if (tpl) {
        setForm(f => ({
          ...f,
          tInvoiceCode: tpl.tInvoiceCode || f.tInvoiceCode,
          formNo: tpl.formNo || f.formNo,
          symbol: tpl.symbol || f.symbol,
          invoiceType: tpl.invoiceType || f.invoiceType,
        }))
      }
    }).catch(() => {})
  }, [])

  const setLine = (idx, patch) => setLines(prev => prev.map((l, i) => i === idx ? { ...l, ...patch } : l))
  const computedLines = lines.map(l => calcLine(l, form.vatMode))

  const totals = computedLines.reduce((acc, l) => {
    const sign = l.invoiceDtlType === 'DISCOUNT' && form.flagCKTM !== '1' ? -1 : 1
    if (l.invoiceDtlType === 'FEES' || l.invoiceDtlType === 'PHI') {
      acc.fees += l.valInvoice
    } else if (l.invoiceDtlType !== 'NOTES') {
      acc.amount += sign * l.valInvoice
      acc.vat += sign * l.valTax
      acc.discount += l.valDiscount
    }
    return acc
  }, { amount: 0, vat: 0, fees: 0, discount: 0 })
  const grandTotal = totals.amount + totals.vat + totals.fees

  const buildPayload = () => ({
    sellerMst: form.sellerMst.trim(),
    invoiceType: form.invoiceType,
    tInvoiceCode: form.tInvoiceCode,
    vatMode: form.vatMode,
    formNo: form.formNo,
    symbol: form.symbol,
    buyerName: form.buyerName.trim(),
    buyerMst: form.buyerMst.trim() || null,
    buyerAddress: form.buyerAddress.trim() || null,
    emailSend: form.emailSend.trim() || null,
    paymentMethodCode: form.paymentMethodCode,
    currencyCode: form.currencyCode,
    currencyRate: Number(form.currencyRate) || 1,
    flagCKTM: form.flagCKTM,
    flagGiamTru20: form.flagGiamTru20,
    declareNo: form.declareNo || null,
    declareDate: form.declareDate || null,
    lines: computedLines.map(l => ({
      invoiceDtlType: l.invoiceDtlType,
      specCode: l.specCode || null,
      specName: l.specName.trim(),
      productId: l.productId || null,
      unitName: l.unitName || 'Chiếc',
      qty: Number(l.qty) || 0,
      unitPrice: Number(l.unitPrice) || 0,
      discountRate: Number(l.discountRate) || 0,
      valDiscount: Number(l.valDiscount) || 0,
      valInvoice: Number(l.valInvoice) || 0,
      vatRateCode: form.vatMode === '1VAT' ? computedLines[0]?.vatRateCode || 'VAT10' : l.vatRateCode,
      valTax: Number(l.valTax) || 0,
    }))
  })

  const runPreviewCalc = async () => {
    setErr('')
    try {
      const r = await api.nvatCalculate(buildPayload())
      setApiCalc(r.result)
    } catch (ex) { setErr(ex.message) }
  }

  const saveInvoice = async (issueNow) => {
    setErr('')
    if (!form.sellerMst.trim()) return setErr('Vui lòng chọn Người nộp thuế (người bán).')
    if (!form.buyerName.trim()) return setErr('Vui lòng nhập hoặc chọn Người mua.')
    if (lines.some(l => !l.specName.trim())) return setErr('Vui lòng nhập Tên hàng hóa / dịch vụ cho tất cả các dòng.')
    setSaving(true)
    try {
      const saved = await api.nvatSave(buildPayload())
      let createdId = null
      if (saved?.invoiceCode) {
        const sr = await api.invoicesSearch({ invoiceCode: saved.invoiceCode, page: 1, pageSize: 5 })
        createdId = sr.items?.[0]?.id || null
      }
      if (issueNow && createdId) {
        await api.invoiceProvideNo(createdId).catch(() => {})
        const signed = await api.invoiceSign(createdId, { serialNumberCa: '5401000123456789ABCDEF' })
        onSaved(`${saved.msg} — ${signed.msg}`, createdId)
      } else {
        onSaved(saved.msg || 'Đã lập hóa đơn thành công!', createdId)
      }
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal
      title="Lập Hóa đơn điện tử Đa dòng (NVAT / 1VAT)"
      size="xl"
      onClose={onClose}
      footer={
        <>
          <span className="muted" style={{ marginRight: 'auto' }}>
            Tiền hàng: <b>{fmtMoney(totals.amount)}</b> · VAT: <b>{fmtMoney(totals.vat)}</b> · Tổng thanh toán: <b style={{ color: 'var(--primary)' }}>{fmtMoney(grandTotal)}</b>
          </span>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="button" className="btn ghost" onClick={runPreviewCalc} disabled={saving}>Tính kiểm tra API</button>
          <button type="button" className="btn warning" onClick={() => saveInvoice(false)} disabled={saving}>
            {saving ? 'Đang lưu...' : 'Lưu Nháp'}
          </button>
          <button type="button" className="btn success" onClick={() => saveInvoice(true)} disabled={saving}>
            {saving ? 'Đang xử lý...' : 'Lưu & Phát hành gửi CQT'}
          </button>
        </>
      }
    >
      {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}

      <div className="section-h">1. Đơn vị phát hành (Người bán) &amp; Mẫu hóa đơn</div>
      <div className="form-grid">
        <PickerField
          label="Người nộp thuế (MST bán)"
          type="nnt"
          required
          value={form.sellerMst}
          onChange={v => setForm(f => ({ ...f, sellerMst: v }))}
          onPickRow={row => setForm(f => ({
            ...f,
            sellerMst: getPropCI(row, 'mst') || f.sellerMst,
            sellerName: getPropCI(row, 'name') || f.sellerName,
          }))}
        />
        <div>
          <label>Tên đơn vị bán</label>
          <input value={form.sellerName} readOnly />
        </div>
        <PickerField
          label="Mẫu hóa đơn (TInvoiceCode)"
          type="tempInvoice"
          required
          value={form.tInvoiceCode}
          onChange={v => setForm(f => ({ ...f, tInvoiceCode: v }))}
          onPickRow={row => setForm(f => ({
            ...f,
            tInvoiceCode: getPropCI(row, 'tInvoiceCode') || f.tInvoiceCode,
            formNo: getPropCI(row, 'formNo') || f.formNo,
            symbol: getPropCI(row, 'symbol') || f.symbol,
            invoiceType: getPropCI(row, 'invoiceType') || f.invoiceType,
          }))}
        />
        <div>
          <label>Chế độ thuế suất</label>
          <select value={form.vatMode} onChange={e => setForm(f => ({ ...f, vatMode: e.target.value }))}>
            <option value="NVAT">Nhiều thuế suất (NVAT)</option>
            <option value="1VAT">Một thuế suất (1VAT)</option>
          </select>
        </div>
        <div>
          <label>Mẫu số</label>
          <input value={form.formNo} onChange={e => setForm(f => ({ ...f, formNo: e.target.value }))} />
        </div>
        <div>
          <label>Ký hiệu</label>
          <input value={form.symbol} onChange={e => setForm(f => ({ ...f, symbol: e.target.value }))} />
        </div>
      </div>

      <div className="section-h">2. Thông tin Khách hàng (Người mua)</div>
      <div className="form-grid">
        <PickerField
          label="Chọn từ danh bạ Khách hàng"
          type="customer"
          value={form.buyerCode}
          onChange={v => setForm(f => ({ ...f, buyerCode: v }))}
          onPickRow={row => setForm(f => ({
            ...f,
            buyerCode: getPropCI(row, 'customerNntCode') || '',
            buyerName: getPropCI(row, 'customerNntName') || f.buyerName,
            buyerMst: getPropCI(row, 'customerMst') || f.buyerMst,
            buyerAddress: getPropCI(row, 'customerNntAddress') || f.buyerAddress,
            emailSend: getPropCI(row, 'customerNntEmail') || f.emailSend,
          }))}
        />
        <div>
          <label>Tên người mua / Đơn vị *</label>
          <input name="buyerName" value={form.buyerName} onChange={e => setForm(f => ({ ...f, buyerName: e.target.value }))} placeholder="Công ty TNHH..." required />
        </div>
        <div>
          <label>MST người mua</label>
          <input name="buyerMst" value={form.buyerMst} onChange={e => setForm(f => ({ ...f, buyerMst: e.target.value }))} placeholder="10 hoặc 13 số" />
        </div>
        <div>
          <label>Địa chỉ</label>
          <input name="buyerAddress" value={form.buyerAddress} onChange={e => setForm(f => ({ ...f, buyerAddress: e.target.value }))} />
        </div>
        <div>
          <label>Email nhận hóa đơn</label>
          <input name="emailSend" value={form.emailSend} onChange={e => setForm(f => ({ ...f, emailSend: e.target.value }))} placeholder="ketoan@..." />
        </div>
        <div>
          <label>Hình thức thanh toán</label>
          <select value={form.paymentMethodCode} onChange={e => setForm(f => ({ ...f, paymentMethodCode: e.target.value }))}>
            <option value="TMCK">TM/CK</option>
            <option value="TM">Tiền mặt</option>
            <option value="CK">Chuyển khoản</option>
          </select>
        </div>
      </div>

      <div className="section-h">
        <span>3. Chi tiết Hàng hóa / Dịch vụ ({lines.length} dòng)</span>
        <button type="button" className="btn ghost sm" onClick={() => setLines(p => [...p, emptyLine()])}>+ Thêm dòng hàng hóa</button>
      </div>

      <div className="table-wrap">
        <table className="lines-tbl">
          <thead>
            <tr>
              <th>#</th>
              <th>Loại</th>
              <th style={{ minWidth: 210 }}>Tên hàng hóa / dịch vụ *</th>
              <th style={{ width: 80 }}>ĐVT</th>
              <th style={{ width: 75 }}>SL</th>
              <th style={{ width: 120 }}>Đơn giá</th>
              <th style={{ width: 65 }}>% CK</th>
              <th style={{ width: 100 }}>Thuế suất</th>
              <th className="right">Thành tiền</th>
              <th className="right">Tiền thuế</th>
              <th className="right">Tổng cộng</th>
              <th></th>
            </tr>
          </thead>
          <tbody>
            {computedLines.map((l, idx) => (
              <tr key={idx}>
                <td className="center">{idx + 1}</td>
                <td>
                  <select value={l.invoiceDtlType} onChange={e => setLine(idx, { invoiceDtlType: e.target.value })}>
                    <option value="GOODS">Hàng hóa</option>
                    <option value="PROMOTION">Khuyến mại</option>
                    <option value="DISCOUNT">Chiết khấu</option>
                    <option value="FEES">Phí</option>
                    <option value="NOTES">Ghi chú</option>
                  </select>
                </td>
                <td>
                  <div className="picker-box">
                    <input
                      value={l.specName}
                      onChange={e => setLine(idx, { specName: e.target.value })}
                      placeholder="Nhập hoặc chọn hàng hóa..."
                    />
                    <button type="button" className="btn ghost xs" onClick={() => setPickerRowIdx(idx)}>Chọn</button>
                  </div>
                </td>
                <td><input value={l.unitName} onChange={e => setLine(idx, { unitName: e.target.value })} /></td>
                <td><input type="number" step="any" value={l.qty} onChange={e => setLine(idx, { qty: e.target.value })} /></td>
                <td><input type="number" step="any" value={l.unitPrice} onChange={e => setLine(idx, { unitPrice: e.target.value })} /></td>
                <td><input type="number" step="any" value={l.discountRate} onChange={e => setLine(idx, { discountRate: e.target.value, valDiscount: 0 })} /></td>
                <td>
                  <select value={l.vatRateCode} onChange={e => setLine(idx, { vatRateCode: e.target.value })}>
                    {VAT_OPTIONS.map(v => <option key={v.code} value={v.code}>{v.label}</option>)}
                  </select>
                </td>
                <td className="right mono">{fmtMoney(l.valInvoice)}</td>
                <td className="right mono">{fmtMoney(l.valTax)}</td>
                <td className="right mono"><b>{fmtMoney(l.valAfterTax)}</b></td>
                <td>
                  <button
                    type="button"
                    className="btn danger xs"
                    disabled={lines.length <= 1}
                    onClick={() => setLines(prev => prev.filter((_, i) => i !== idx))}
                  >
                    ×
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <div className="summary-box">
        <div><span className="muted">Tổng tiền hàng (chưa VAT):</span><br /><b>{fmtMoney(apiCalc?.totalValInvoice ?? totals.amount)}</b></div>
        <div><span className="muted">Tổng chiết khấu:</span><br /><b>{fmtMoney(apiCalc?.totalValDiscount ?? totals.discount)}</b></div>
        <div><span className="muted">Tổng tiền thuế GTGT:</span><br /><b>{fmtMoney(apiCalc?.totalValVAT ?? totals.vat)}</b></div>
        <div><span className="muted">Tổng cộng thanh toán:</span><br /><b style={{ color: 'var(--primary)', fontSize: 15 }}>{fmtMoney(apiCalc?.totalValPmt ?? grandTotal)}</b></div>
        {apiCalc?.amountInWords && (
          <div style={{ gridColumn: '1 / -1' }}>
            <span className="muted">Bằng chữ: </span><b>{apiCalc.amountInWords}</b>
          </div>
        )}
      </div>

      {pickerRowIdx !== null && (
        <PopupPickerModal
          type="productId"
          onClose={() => setPickerRowIdx(null)}
          onSelect={(row) => {
            setLine(pickerRowIdx, {
              productId: getPropCI(row, 'productId') || '',
              specCode: getPropCI(row, 'specCode') || '',
              specName: getPropCI(row, 'msSpecName') || '',
              unitName: getPropCI(row, 'mspUnitName') || 'Chiếc',
            })
            setPickerRowIdx(null)
          }}
        />
      )}
    </Modal>
  )
}

function InvoiceDetailModal({ id, onClose, onChanged }) {
  const [data, setData] = useState(null)
  const [msg, setMsg] = useState(null)
  const [busy, setBusy] = useState(false)
  const [viewMode, setViewMode] = useState('detail')

  const load = async () => {
    try {
      const r = await api.invoiceView(id)
      setData(r)
    } catch (e) {
      setMsg({ ok: false, text: e.message })
    }
  }
  useEffect(() => { load() }, [id])

  const act = async (fn, label) => {
    setBusy(true); setMsg(null)
    try {
      const r = await fn()
      const text = r?.msg || `${label} thành công!`
      setMsg({ ok: true, text })
      await load()
      onChanged(text)
    } catch (e) {
      setMsg({ ok: false, text: e.message })
    } finally {
      setBusy(false)
    }
  }

  if (!data) return <Modal title="Chi tiết hóa đơn..." onClose={onClose}><p className="muted">Đang tải dữ liệu...</p></Modal>

  const i = data.invoice
  const tax = data.taxSummary || {}
  const details = data.details || i.details || []
  const msgs = data.messages || []

  const stepIdx = i.status === 2 ? 5
    : i.status === 1 ? 3
    : (i.serialNumberCa || i.signedDate) ? 2
    : i.no ? 1
    : 0

  return (
    <Modal
      title={`Hóa đơn ${i.symbol} · Số ${i.no || 'Chưa cấp'} (${i.invoiceCode || '#' + i.id})`}
      size="xl"
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn ghost sm" onClick={() => setViewMode(m => m === 'print' ? 'detail' : 'print')}>
            <Icon name="printer" size={14} /> {viewMode === 'print' ? 'Xem thông tin nghiệp vụ' : 'Xem bản thể hiện in A4'}
          </button>
          {viewMode === 'print' && (
            <button type="button" className="btn sm" onClick={() => window.print()}>
              <Icon name="printer" size={14} /> In Hóa đơn
            </button>
          )}
          <a className="btn ghost sm" href={`/api/v1/invoices/${i.id}/xml`} target="_blank" rel="noreferrer">Tải XML</a>
          <a className="btn ghost sm" href={`/api/v1/invoices/${i.id}/pdf`} target="_blank" rel="noreferrer">Tải PDF</a>
          {(i.status === 0 || i.status === 3) && (
            <>
              <button className="btn gray sm" disabled={busy} onClick={() => act(() => api.invoiceProvideNo(i.id), 'Cấp số HĐ')}>Cấp số HĐ</button>
              <button className="btn warning sm" disabled={busy} onClick={() => act(() => api.invoiceSign(i.id, { serialNumberCa: '5401000123456789ABCDEF' }), 'Ký & Phát hành CQT')}>Ký &amp; Phát hành</button>
              <button className="btn success sm" disabled={busy} onClick={() => act(() => api.invoiceTransmit(i.id), 'Gửi CQT')}>Gửi trực tiếp CQT</button>
            </>
          )}
          {i.status === 2 && (
            <>
              <button className="btn ghost sm" disabled={busy} onClick={() => act(() => api.invoiceCopy(i.id), 'Nhân bản HĐ')}>Nhân bản HĐ</button>
              <button className="btn danger sm" disabled={busy} onClick={() => act(() => api.invoiceCancel(i.id), 'Hủy HĐ')}>Hủy HĐ</button>
            </>
          )}
          <button className="btn gray sm" onClick={onClose}>Đóng</button>
        </>
      }
    >
      <div className="no-print">
        <Flash msg={msg} onClose={() => setMsg(null)} />
        <WorkflowStepper steps={['Nháp', 'Cấp số', 'Ký số', 'Gửi CQT', 'Cấp mã']} currentIdx={stepIdx} />
      </div>

      {viewMode === 'print' ? (
        <div className="print-sheet">
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', borderBottom: '2px solid #1e3a8a', paddingBottom: 12, marginBottom: 14 }}>
            <div>
              <div style={{ fontWeight: 800, fontSize: 15, color: '#1e3a8a', textTransform: 'uppercase' }}>{i.nnt}</div>
              <div>Mã số thuế: <b className="mono">{i.nntMst}</b></div>
              <div>Mẫu số: <b>{i.formNo || '1'}</b> · Ký hiệu: <b className="mono">{i.symbol}</b> · Số: <b className="mono" style={{ color: '#dc2626', fontSize: 15 }}>{i.no || 'CHƯA CẤP SỐ'}</b></div>
            </div>
            <div style={{ textAlign: 'center' }}>
              <div style={{ fontWeight: 800, fontSize: 17, color: '#1e3a8a' }}>HÓA ĐƠN GIÁ TRỊ GIA TĂNG</div>
              <div className="muted">(Bản thể hiện hóa đơn điện tử chuẩn TT78/2021)</div>
              <div>Ngày {fmtDate(i.issuedDate)}</div>
              {i.tctCode && <div className="mono" style={{ fontSize: 11.5, marginTop: 4 }}>Mã CQT: <b>{i.tctCode}</b></div>}
            </div>
            {data.qrDataUri && <img src={data.qrDataUri} alt="QR CQT" style={{ width: 84, height: 84 }} />}
          </div>

          <div style={{ marginBottom: 12 }}>
            <div>Đơn vị mua hàng: <b>{i.buyerName}</b></div>
            <div>Mã số thuế: <b className="mono">{i.buyerMst || '—'}</b> · Hình thức TT: <b>{i.paymentMethodCode || 'TMCK'}</b></div>
            <div>Địa chỉ: {i.buyerAddress || '—'}</div>
          </div>

          <table style={{ border: '1px solid #cbd5e1', marginBottom: 12 }}>
            <thead>
              <tr>
                <th className="center">STT</th>
                <th>Tên hàng hóa, dịch vụ</th>
                <th className="center">ĐVT</th>
                <th className="right">Số lượng</th>
                <th className="right">Đơn giá</th>
                <th className="right">Thành tiền</th>
                <th className="center">Thuế suất</th>
                <th className="right">Tiền thuế</th>
              </tr>
            </thead>
            <tbody>
              {details.map((d, idx) => (
                <tr key={idx}>
                  <td className="center">{d.stt || idx + 1}</td>
                  <td>{d.specName}</td>
                  <td className="center">{d.unitName || '—'}</td>
                  <td className="right mono">{d.qty}</td>
                  <td className="right mono">{fmtMoney(d.unitPrice)}</td>
                  <td className="right mono">{fmtMoney(d.valInvoice)}</td>
                  <td className="center">{d.vatDesc || d.vatRateCode}</td>
                  <td className="right mono">{fmtMoney(d.valTax)}</td>
                </tr>
              ))}
            </tbody>
          </table>

          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-end', gap: 16, flexWrap: 'wrap' }}>
            <div>
              <div>Tổng tiền hàng chưa thuế: <b>{fmtMoney(tax.totalWithoutTax ?? i.amount)}</b></div>
              <div>Tổng tiền thuế GTGT: <b>{fmtMoney(tax.totalTax ?? i.vat)}</b></div>
              <div style={{ fontSize: 15 }}>Tổng cộng thanh toán: <b style={{ color: '#1d4ed8' }}>{fmtMoney(tax.totalPayment ?? i.total)}</b></div>
              {data.amountInWords && <div>Số tiền viết bằng chữ: <i><b>{data.amountInWords}</b></i></div>}
            </div>
            <div className="print-stamp">
              <div><b>Signature Valid</b></div>
              <div>Ký bởi: {i.nnt}</div>
              <div>CA: {i.serialNumberCa || 'VNPT-CA Enterprise'}</div>
              <div>Ngày ký: {i.signedDate ? fmtDateTime(i.signedDate) : fmtDate(i.issuedDate)}</div>
            </div>
          </div>
        </div>
      ) : (
        <>
          <div className="row" style={{ marginBottom: 12, flexWrap: 'wrap' }}>
            <StatusBadge value={i.status} textOverride={i.statusText} cssOverride={i.statusCss} />
            {i.tctCode && <span className="pill mono">Mã CQT: {i.tctCode}</span>}
            {i.serialNumberCa && <span className="pill mono">CA: {i.serialNumberCa}</span>}
            {i.signedDate && <span className="pill">Ký lúc: {fmtDateTime(i.signedDate)}</span>}
          </div>

          <div style={{ display: 'flex', gap: 16, alignItems: 'flex-start', flexWrap: 'wrap' }}>
            <div className="dl" style={{ flex: 1, minWidth: 320 }}>
              <div className="dl-item"><span className="k">Người bán (NNT)</span><span className="v">{i.nnt} · MST {i.nntMst}</span></div>
              <div className="dl-item"><span className="k">Người mua</span><span className="v">{i.buyerName} {i.buyerMst ? `· MST ${i.buyerMst}` : ''}</span></div>
              <div className="dl-item"><span className="k">Địa chỉ người mua</span><span className="v">{i.buyerAddress || '—'}</span></div>
              <div className="dl-item"><span className="k">Email / Hình thức TT</span><span className="v">{i.emailSend || '—'} · {i.paymentMethodCode || 'TMCK'}</span></div>
              <div className="dl-item"><span className="k">Tiền hàng chưa VAT</span><span className="v">{fmtMoney(tax.totalWithoutTax ?? i.amount)}</span></div>
              <div className="dl-item"><span className="k">Tổng thuế GTGT</span><span className="v">{fmtMoney(tax.totalTax ?? i.vat)}</span></div>
              <div className="dl-item"><span className="k">Tổng thanh toán</span><span className="v" style={{ color: 'var(--brand)' }}>{fmtMoney(tax.totalPayment ?? i.total)}</span></div>
              <div className="dl-item"><span className="k">Ngày lập</span><span className="v">{fmtDate(i.issuedDate)}</span></div>
            </div>
            {data.qrDataUri && (
              <div style={{ textAlign: 'center', border: '1px solid var(--border)', borderRadius: 8, padding: 8, background: '#fff' }}>
                <img src={data.qrDataUri} alt="QR tra cứu CQT" style={{ width: 96, height: 96, display: 'block' }} />
                <div className="muted" style={{ fontSize: 10.5, marginTop: 4 }}>QR Tra cứu CQT</div>
              </div>
            )}
          </div>

          {data.amountInWords && (
            <div style={{ padding: '8px 12px', background: 'var(--brand-soft)', borderRadius: 8, marginBottom: 12, fontSize: 12.5 }}>
              Số tiền viết bằng chữ: <b>{data.amountInWords}</b>
            </div>
          )}

          <div className="section-h">Chi tiết Hàng hóa / Dịch vụ ({details.length} dòng)</div>
          <div className="table-wrap" style={{ marginBottom: 12 }}>
            <table>
              <thead>
                <tr>
                  <th>STT</th>
                  <th>Loại</th>
                  <th>Tên hàng hóa / dịch vụ</th>
                  <th>ĐVT</th>
                  <th className="right">SL</th>
                  <th className="right">Đơn giá</th>
                  <th className="right">Thành tiền</th>
                  <th>Thuế suất</th>
                  <th className="right">Tiền thuế</th>
                  <th className="right">Tổng cộng</th>
                </tr>
              </thead>
              <tbody>
                {details.length === 0 && <tr><td colSpan={10} className="center muted">Hóa đơn 1 dòng tổng hợp (không có bảng chi tiết).</td></tr>}
                {details.map((d, idx) => (
                  <tr key={idx}>
                    <td className="center">{d.stt || idx + 1}</td>
                    <td><span className="pill">{d.invoiceDtlType}</span></td>
                    <td><b>{d.specName}</b> {d.specCode ? <span className="muted mono">({d.specCode})</span> : ''}</td>
                    <td>{d.unitName || '—'}</td>
                    <td className="right">{d.qty}</td>
                    <td className="right">{fmtMoney(d.unitPrice)}</td>
                    <td className="right">{fmtMoney(d.valInvoice)}</td>
                    <td>{d.vatDesc || d.vatRateCode}</td>
                    <td className="right">{fmtMoney(d.valTax)}</td>
                    <td className="right"><b>{fmtMoney(d.valAfterTax)}</b></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <div className="section-h">Nhật ký thông điệp truyền nhận CQT ({msgs.length})</div>
          <div className="table-wrap">
            <table>
              <thead>
                <tr><th>Thời gian</th><th>Chiều</th><th>Mã TĐ</th><th>Nội dung phản hồi</th></tr>
              </thead>
              <tbody>
                {msgs.length === 0 && <tr><td colSpan={4} className="center muted">Chưa phát sinh thông điệp CQT.</td></tr>}
                {msgs.map((m, idx) => (
                  <tr key={idx}>
                    <td>{fmtDateTime(m.createdAt)}</td>
                    <td><span className={`badge ${m.dir === 'TCT phản hồi' ? 'success' : 'info'}`}>{m.dir}</span></td>
                    <td className="mono">{m.code || '—'}</td>
                    <td>{m.text}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </>
      )}
    </Modal>
  )
}
