/**
 * InvoiceDetailPage.jsx — Không gian làm việc toàn trang (Full-Page Workspace) cho Hóa đơn Điện tử TT78 (89 trường + InvoiceDtl 30 trường).
 * - /invoices/new : Lập mới hóa đơn đa dòng (NVAT / 1VAT), đa thuế suất (0/5/8/10/KCT/KKKNT), NQ Giảm 20%, DeclareNo, CF1..CF10.
 * - /invoices/:id : 6 tab nghiệp vụ đầy đủ, thay thế hoàn toàn modal 1160px & 4 sub-modal lồng nhau (0 nested modals).
 */
import React, { useEffect, useMemo, useState } from 'react'
import { Link, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import {
  api,
  fmtDate,
  fmtDateTime,
  fmtMoney,
  ISTATUS,
  todayIso,
} from '../api'
import { Icon, WorkflowStepper } from '../components/EnterprisePrimitives'
import {
  Flash,
  PickerField,
  PopupPickerModal,
  StatusBadge,
  getPropCI,
} from '../components/UiKit'
import { openVinaPdfPreview } from '../vinacore-ui/index.js'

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
  invoiceDcf1: '',
  invoiceDcf2: '',
})

function calcLine(l, vatMode, invoiceType = '01GTKT') {
  const qty = Number(l.qty) || 0
  const price = Number(l.unitPrice) || 0
  const discRate = Number(l.discountRate) || 0
  const gross = Math.round(qty * price)
  const valDiscount = Number(l.valDiscount) > 0 ? Number(l.valDiscount) : Math.round(gross * discRate / 100)
  const valInvoice = Math.max(0, gross - valDiscount)
  const vatOpt = VAT_OPTIONS.find(v => v.code === l.vatRateCode) || VAT_OPTIONS[0]
  const isNoTax = ['FEES', 'PHI', 'NOTES'].includes(l.invoiceDtlType) || vatMode === 'HDBH' || invoiceType === '02GTTT'
  const rate = isNoTax ? 0 : vatOpt.rate
  const valTax = Math.round(valInvoice * rate / 100)
  return { ...l, valDiscount, valInvoice, vatRate: rate, valTax, valAfterTax: valInvoice + valTax }
}

async function openInvoicePdfA4(invoiceId, title, fileName) {
  const userRaw = localStorage.getItem('tvan_user')
  let userCode = ''
  try { userCode = userRaw ? JSON.parse(userRaw)?.userCode || '' : '' } catch (err) { console.warn('[VinaCore]', err?.message || err); }
  const res = await fetch(`/api/v1/invoices/${invoiceId}/pdf`, {
    credentials: 'same-origin',
    headers: userCode ? { 'X-User': userCode } : {},
  })
  if (!res.ok) {
    const txt = await res.text()
    throw new Error(txt || `Không tạo được PDF (HTTP ${res.status})`)
  }
  const blob = await res.blob()
  openVinaPdfPreview(blob, title || `Bản thể hiện A4 — HĐ #${invoiceId}`, fileName || `hoa-don-${invoiceId}.pdf`, {
    revokeOnClose: true,
  })
}

export default function InvoiceDetailPage() {
  const { id } = useParams()
  const isNew = !id || id === 'new'
  if (isNew) return <InvoiceCreateWorkspace />
  return <InvoiceViewWorkspace id={Number(id)} />
}

/* ============================================================================
 * 1. FULL-PAGE CREATE WORKSPACE (/invoices/new)
 * ============================================================================ */
function InvoiceCreateWorkspace() {
  const navigate = useNavigate()
  const [searchParams] = useSearchParams()
  const initialVatMode = (searchParams.get('mode') || 'NVAT').toUpperCase() === '1VAT' ? '1VAT' : 'NVAT'
  const initialMst = searchParams.get('mst') || ''

  const [form, setForm] = useState({
    sellerMst: initialMst || '0101243150',
    sellerName: '',
    tInvoiceCode: initialVatMode === '1VAT' ? 'MAU_01GTKT_001' : 'MAU_NVAT_001',
    invoiceType: '01GTKT',
    vatMode: initialVatMode,
    formNo: '1',
    symbol: '1C26TAA',
    buyerCode: '',
    buyerName: '',
    customerNntBuyerName: '',
    buyerMst: '',
    buyerAddress: '',
    customerNntPhone: '',
    emailSend: '',
    customerNntAccNo: '',
    customerNntBankName: '',
    paymentMethodCode: 'TMCK',
    currencyCode: 'VND',
    currencyRate: 1,
    flagCKTM: '0',
    flagGiamTru20: false,
    declareNo: '',
    declareDate: '',
    remark: '',
    invoiceCf1: '',
    invoiceCf2: '',
    invoiceCf3: '',
    invoiceCf4: '',
    invoiceCf5: '',
    invoiceCf6: '',
    invoiceCf7: '',
    invoiceCf8: '',
    invoiceCf9: '',
    invoiceCf10: '',
  })
  const [nnts, setNnts] = useState([])
  const [cksList, setCksList] = useState([])
  const [selectedCa, setSelectedCa] = useState('')
  const [lines, setLines] = useState([emptyLine()])
  const [pickerRowIdx, setPickerRowIdx] = useState(null)
  const [apiCalc, setApiCalc] = useState(null)
  const [saving, setSaving] = useState(false)
  const [msg, setMsg] = useState(null)

  const loadCksForNnt = async (nntObj) => {
    if (!nntObj?.id) { setCksList([]); setSelectedCa(''); return }
    try {
      const res = await api.nntCksList(nntObj.id)
      const list = res.items || []
      setCksList(list)
      const preferred = list.find(c => c.flagActive === '1') || list[0]
      setSelectedCa(preferred?.caNumber || nntObj.caNumber || '')
    } catch {
      setCksList([])
      setSelectedCa(nntObj.caNumber || '')
    }
  }

  useEffect(() => {
    api.nnts().then(r => {
      const list = r.items || []
      setNnts(list)
      const chosen = (initialMst && list.find(n => n.mst === initialMst))
        || list.find(n => n.regStatus === 2)
        || list[0]
      if (chosen) {
        setForm(f => ({ ...f, sellerMst: chosen.mst, sellerName: chosen.name }))
        loadCksForNnt(chosen)
      }
    }).catch(ex => setMsg({ ok: false, text: ex?.message || 'Không tải được danh sách NNT.' }))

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
  const computedLines = useMemo(
    () => lines.map(l => calcLine(l, form.vatMode, form.invoiceType)),
    [lines, form.vatMode, form.invoiceType]
  )

  const totals = useMemo(() => {
    const acc = computedLines.reduce((a, l) => {
      const sign = l.invoiceDtlType === 'DISCOUNT' && form.flagCKTM !== '1' ? -1 : 1
      if (l.invoiceDtlType === 'FEES' || l.invoiceDtlType === 'PHI') {
        a.fees += l.valInvoice
      } else if (l.invoiceDtlType !== 'NOTES') {
        a.amount += sign * l.valInvoice
        a.vat += sign * l.valTax
        a.discount += l.valDiscount
      }
      return a
    }, { amount: 0, vat: 0, fees: 0, discount: 0 })
    const giamTru20 = (form.invoiceType === '02GTTT' && form.flagGiamTru20)
      ? Math.round(acc.amount * 0.01 * 0.2)
      : 0
    return {
      ...acc,
      giamTru20,
      grandTotal: acc.amount + acc.vat + acc.fees - giamTru20,
    }
  }, [computedLines, form.flagCKTM, form.flagGiamTru20, form.invoiceType])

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
    currencyRate: form.currencyCode === 'VND' ? 1 : (Number(form.currencyRate) || 1),
    flagCKTM: form.flagCKTM,
    flagGiamTru20: Boolean(form.flagGiamTru20),
    declareNo: form.declareNo.trim() || null,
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
      vatRateCode: form.vatMode === '1VAT' ? (computedLines[0]?.vatRateCode || 'VAT10') : l.vatRateCode,
      valTax: Number(l.valTax) || 0,
      invoiceDcf1: l.invoiceDcf1 || null,
      invoiceDcf2: l.invoiceDcf2 || null,
    })),
  })

  const runPreviewCalc = async () => {
    setMsg(null)
    try {
      const r = await api.nvatCalculate(buildPayload())
      setApiCalc(r.result)
      setMsg({ ok: true, text: r.msg || 'Đã tính toán lại toàn bộ thuế suất chuẩn TT78.' })
    } catch (ex) {
      setMsg({ ok: false, text: ex.message })
    }
  }

  const saveInvoice = async (issueNow) => {
    setMsg(null)
    if (!form.sellerMst.trim()) return setMsg({ ok: false, text: 'Vui lòng chọn Người nộp thuế (người bán).' })
    if (!form.buyerName.trim()) return setMsg({ ok: false, text: 'Vui lòng nhập hoặc chọn Người mua.' })
    if (lines.some(l => !l.specName.trim())) return setMsg({ ok: false, text: 'Vui lòng nhập Tên hàng hóa / dịch vụ cho tất cả các dòng.' })
    if (form.flagCKTM === '1' && (!form.declareNo.trim() || !form.declareDate)) {
      return setMsg({ ok: false, text: 'Hóa đơn Chiết khấu thương mại (CKTM) bắt buộc nhập Số bảng kê và Ngày bảng kê.' })
    }

    setSaving(true)
    try {
      const saved = await api.nvatSave(buildPayload())
      let createdId = null
      if (saved?.invoiceCode) {
        const sr = await api.invoicesSearch({ invoiceCode: saved.invoiceCode, page: 1, pageSize: 5 })
        createdId = sr.items?.[0]?.id || null
      }

      if (createdId) {
        // Lưu bổ sung các trường CF1..CF10 & thông tin mở rộng người mua qua partial PUT anti-wipe
        const extraPatch = {}
        const extraKeys = [
          'customerNntBuyerName', 'customerNntPhone', 'customerNntAccNo', 'customerNntBankName',
          'remark',
          'invoiceCf1', 'invoiceCf2', 'invoiceCf3', 'invoiceCf4', 'invoiceCf5',
          'invoiceCf6', 'invoiceCf7', 'invoiceCf8', 'invoiceCf9', 'invoiceCf10',
        ]
        for (const k of extraKeys) {
          if (String(form[k] || '').trim() !== '') extraPatch[k] = String(form[k]).trim()
        }
        if (Object.keys(extraPatch).length > 0) {
          await api.invoiceUpdatePartial(createdId, extraPatch).catch(() => {})
        }

        if (issueNow) {
          const prov = await api.invoiceProvideNo(createdId)
          if (!prov?.ok && prov?.error) throw new Error(prov.error)
          await api.invoiceSign(createdId, {
            signedDate: todayIso(),
            serialNumberCa: selectedCa.trim() || undefined,
          })
        }
        navigate(`/invoices/${createdId}`, { replace: true })
        return
      }
      navigate('/invoices')
    } catch (ex) {
      setMsg({ ok: false, text: ex.message })
    } finally {
      setSaving(false)
    }
  }

  return (
    <div>
      {/* Workspace Header */}
      <div className="card">
        <div className="card-header" style={{ marginBottom: 12 }}>
          <div>
            <div className="row" style={{ gap: 8, marginBottom: 6 }}>
              <Link to="/invoices" className="btn ghost sm">← Quay lại danh sách</Link>
              <span className="muted">/</span>
              <span className="muted">Hóa đơn Điện tử</span>
              <span className="muted">/</span>
              <b>Lập hóa đơn mới ({form.vatMode})</b>
            </div>
            <h2 className="card-title">Lập Hóa đơn Điện tử Đa dòng chuẩn TT78 (NVAT / 1VAT)</h2>
            <div className="muted">Hỗ trợ đa mức thuế suất (0/5/8/10/KCT/KKKNT), Chiết khấu thương mại (CKTM), Giảm trừ 20% GTGT &amp; 10 trường mở rộng CF1–CF10</div>
          </div>
          <div className="row">
            <button type="button" className="btn ghost sm" onClick={runPreviewCalc} disabled={saving}>Kiểm tra tính thuế</button>
            <button type="button" className="btn warning sm" onClick={() => saveInvoice(false)} disabled={saving}>
              {saving ? 'Đang lưu...' : 'Lưu Nháp'}
            </button>
            <button type="button" className="btn success sm" onClick={() => saveInvoice(true)} disabled={saving}>
              {saving ? 'Đang xử lý...' : 'Lưu, Ký CKS & Phát hành'}
            </button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        {/* 4 KPI Summary Cards */}
        <div className="kpi-grid" style={{ marginBottom: 0 }}>
          <div className="kpi" style={{ cursor: 'default' }}>
            <div className="kpi-label">Tiền hàng chưa VAT</div>
            <div className="kpi-val">{fmtMoney(apiCalc?.totalValInvoice ?? totals.amount)}</div>
            <div className="kpi-sub"><span>{lines.length} dòng hàng hóa</span><span>{form.currencyCode}</span></div>
          </div>
          <div className="kpi" style={{ cursor: 'default' }}>
            <div className="kpi-label">Tổng thuế GTGT</div>
            <div className="kpi-val">{fmtMoney(apiCalc?.totalValVAT ?? totals.vat)}</div>
            <div className="kpi-sub"><span>Chế độ: {form.vatMode}</span><span>{form.invoiceType}</span></div>
          </div>
          <div className="kpi" style={{ cursor: 'default' }}>
            <div className="kpi-label">Chiết khấu / Giảm trừ 20%</div>
            <div className="kpi-val">{fmtMoney((apiCalc?.totalValDiscount ?? totals.discount) + (apiCalc?.totalGiamTru20 ?? totals.giamTru20))}</div>
            <div className="kpi-sub"><span>{form.flagGiamTru20 ? 'Áp dụng NQ giảm 20%' : 'Thuế suất tiêu chuẩn'}</span></div>
          </div>
          <div className="kpi" style={{ cursor: 'default', borderColor: 'var(--brand-border)', background: 'var(--brand-soft)' }}>
            <div className="kpi-label" style={{ color: 'var(--brand)' }}>Tổng cộng thanh toán</div>
            <div className="kpi-val" style={{ color: 'var(--brand)' }}>{fmtMoney(apiCalc?.totalValPmt ?? totals.grandTotal)}</div>
            <div className="kpi-sub"><span>{apiCalc?.amountInWords || 'Tự động đọc bằng chữ khi lưu'}</span></div>
          </div>
        </div>
      </div>

      {/* Section 1: Seller & Template */}
      <div className="card">
        <div className="section-h" style={{ marginTop: 0 }}>1. Đơn vị phát hành (NNT), Mẫu hóa đơn, Tiền tệ &amp; Chứng thư số</div>
        <div className="form-grid">
          <PickerField
            label="Người nộp thuế (MST bán)"
            type="nnt"
            required
            value={form.sellerMst}
            onChange={v => {
              setForm(f => ({ ...f, sellerMst: v }))
              const match = nnts.find(n => n.mst === v)
              if (match) loadCksForNnt(match)
            }}
            onPickRow={row => {
              const mst = getPropCI(row, 'mst') || form.sellerMst
              setForm(f => ({ ...f, sellerMst: mst, sellerName: getPropCI(row, 'name') || f.sellerName }))
              loadCksForNnt({ id: getPropCI(row, 'id'), caNumber: getPropCI(row, 'caNumber') })
            }}
          />
          <div>
            <label>Tên đơn vị bán</label>
            <input value={form.sellerName} readOnly />
          </div>
          <div>
            <label>Chứng thư số ký (CKS của NNT)</label>
            {cksList.length > 0 ? (
              <select value={selectedCa} onChange={e => setSelectedCa(e.target.value)}>
                {cksList.map(c => (
                  <option key={c.id} value={c.caNumber}>
                    {c.caOrg || 'CA'} · {c.caNumber} {c.flagActive === '1' ? '(Hiệu lực)' : '(Ngưng)'}
                  </option>
                ))}
              </select>
            ) : (
              <input value={selectedCa} onChange={e => setSelectedCa(e.target.value)} placeholder="Serial CA (mặc định từ NNT)" />
            )}
          </div>
          <PickerField
            label="Mẫu hóa đơn"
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
            <label>Loại hóa đơn</label>
            <select value={form.invoiceType} onChange={e => setForm(f => ({ ...f, invoiceType: e.target.value }))}>
              <option value="01GTKT">01GTKT — Hóa đơn GTGT</option>
              <option value="02GTTT">02GTTT — Hóa đơn bán hàng (HDBH)</option>
            </select>
          </div>
          <div>
            <label>Mẫu số / Ký hiệu</label>
            <div style={{ display: 'flex', gap: 6 }}>
              <input style={{ width: 64 }} value={form.formNo} onChange={e => setForm(f => ({ ...f, formNo: e.target.value }))} />
              <input value={form.symbol} onChange={e => setForm(f => ({ ...f, symbol: e.target.value }))} />
            </div>
          </div>
          <div>
            <label>Loại tiền / Tỷ giá</label>
            <div style={{ display: 'flex', gap: 6 }}>
              <select style={{ width: 92 }} value={form.currencyCode} onChange={e => setForm(f => ({ ...f, currencyCode: e.target.value, currencyRate: e.target.value === 'VND' ? 1 : f.currencyRate }))}>
                <option value="VND">VND</option>
                <option value="USD">USD</option>
                <option value="EUR">EUR</option>
              </select>
              <input type="number" step="any" value={form.currencyRate} disabled={form.currencyCode === 'VND'} onChange={e => setForm(f => ({ ...f, currencyRate: e.target.value }))} />
            </div>
          </div>
          <div>
            <label>Cờ CKTM (Chiết khấu thương mại)</label>
            <select value={form.flagCKTM} onChange={e => setForm(f => ({ ...f, flagCKTM: e.target.value }))}>
              <option value="0">0 — Hóa đơn thông thường</option>
              <option value="1">1 — Hóa đơn chiết khấu thương mại (CKTM)</option>
            </select>
          </div>
          <div>
            <label>Số bảng kê (DeclareNo)</label>
            <input value={form.declareNo} onChange={e => setForm(f => ({ ...f, declareNo: e.target.value }))} placeholder="VD: BK-2026-001" />
          </div>
          <div>
            <label>Ngày bảng kê (DeclareDate)</label>
            <input type="date" value={form.declareDate} onChange={e => setForm(f => ({ ...f, declareDate: e.target.value }))} />
          </div>
          <div style={{ display: 'flex', alignItems: 'center', paddingTop: 18 }}>
            <label className="row" style={{ margin: 0, cursor: 'pointer', fontWeight: 600 }}>
              <input type="checkbox" checked={form.flagGiamTru20} onChange={e => setForm(f => ({ ...f, flagGiamTru20: e.target.checked }))} />
              <span>Áp dụng Giảm trừ 20% thuế GTGT (FlagGiamTru20)</span>
            </label>
          </div>
        </div>
      </div>

      {/* Section 2: Buyer */}
      <div className="card">
        <div className="section-h" style={{ marginTop: 0 }}>2. Thông tin Khách hàng (Người mua)</div>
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
              customerNntBuyerName: getPropCI(row, 'contactName') || f.customerNntBuyerName,
              buyerMst: getPropCI(row, 'customerMst') || f.buyerMst,
              buyerAddress: getPropCI(row, 'customerNntAddress') || f.buyerAddress,
              emailSend: getPropCI(row, 'customerNntEmail') || f.emailSend,
              customerNntPhone: getPropCI(row, 'customerNntPhone') || f.customerNntPhone,
              customerNntAccNo: getPropCI(row, 'accNo') || f.customerNntAccNo,
              customerNntBankName: getPropCI(row, 'bankName') || f.customerNntBankName,
            }))}
          />
          <div>
            <label>Tên đơn vị / Người mua *</label>
            <input name="buyerName" value={form.buyerName} onChange={e => setForm(f => ({ ...f, buyerName: e.target.value }))} placeholder="Công ty TNHH..." required />
          </div>
          <div>
            <label>Họ tên người mua hàng (Contact)</label>
            <input value={form.customerNntBuyerName} onChange={e => setForm(f => ({ ...f, customerNntBuyerName: e.target.value }))} placeholder="Nguyễn Văn A" />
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
            <label>SĐT khách hàng</label>
            <input value={form.customerNntPhone} onChange={e => setForm(f => ({ ...f, customerNntPhone: e.target.value }))} />
          </div>
          <div>
            <label>Hình thức thanh toán</label>
            <select value={form.paymentMethodCode} onChange={e => setForm(f => ({ ...f, paymentMethodCode: e.target.value }))}>
              <option value="TMCK">TM/CK</option>
              <option value="TM">Tiền mặt</option>
              <option value="CK">Chuyển khoản</option>
            </select>
          </div>
          <div>
            <label>Số tài khoản người mua</label>
            <input value={form.customerNntAccNo} onChange={e => setForm(f => ({ ...f, customerNntAccNo: e.target.value }))} />
          </div>
          <div>
            <label>Ngân hàng người mua</label>
            <input value={form.customerNntBankName} onChange={e => setForm(f => ({ ...f, customerNntBankName: e.target.value }))} />
          </div>
          <div style={{ gridColumn: 'span 2' }}>
            <label>Ghi chú hóa đơn (Remark)</label>
            <input value={form.remark} onChange={e => setForm(f => ({ ...f, remark: e.target.value }))} placeholder="Ghi chú nội bộ / diễn giải..." />
          </div>
        </div>
      </div>

      {/* Section 3: Multi-line InvoiceDtl */}
      <div className="card">
        <div className="section-h" style={{ marginTop: 0 }}>
          <span>3. Chi tiết Hàng hóa / Dịch vụ — InvoiceDtl ({lines.length} dòng)</span>
          <button type="button" className="btn ghost sm" onClick={() => setLines(p => [...p, emptyLine()])}>+ Thêm dòng hàng hóa</button>
        </div>

        <div className="table-wrap" data-no-row-detail="true">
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
                      <input value={l.specName} onChange={e => setLine(idx, { specName: e.target.value })} placeholder="Nhập hoặc chọn hàng hóa..." />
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
                    <button type="button" className="btn danger xs" disabled={lines.length <= 1} onClick={() => setLines(prev => prev.filter((_, i) => i !== idx))}>×</button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        <div className="summary-box">
          <div><span className="muted">Tổng tiền hàng chưa VAT:</span><br /><b>{fmtMoney(apiCalc?.totalValInvoice ?? totals.amount)}</b></div>
          <div><span className="muted">Tổng chiết khấu:</span><br /><b>{fmtMoney(apiCalc?.totalValDiscount ?? totals.discount)}</b></div>
          <div><span className="muted">Tổng thuế GTGT:</span><br /><b>{fmtMoney(apiCalc?.totalValVAT ?? totals.vat)}</b></div>
          <div><span className="muted">Tổng cộng thanh toán:</span><br /><b style={{ color: 'var(--brand)', fontSize: 15 }}>{fmtMoney(apiCalc?.totalValPmt ?? totals.grandTotal)}</b></div>
          {apiCalc?.amountInWords && (
            <div style={{ gridColumn: '1 / -1' }}>
              <span className="muted">Số tiền viết bằng chữ: </span><b>{apiCalc.amountInWords}</b>
            </div>
          )}
        </div>
      </div>

      {/* Section 4: Custom Fields CF1..CF10 */}
      <div className="card">
        <div className="section-h" style={{ marginTop: 0 }}>4. Trường mở rộng hóa đơn (InvoiceCF1 – InvoiceCF10)</div>
        <div className="form-grid">
          {[1, 2, 3, 4, 5, 6, 7, 8, 9, 10].map(n => (
            <div key={n}>
              <label>InvoiceCF{n} {n === 9 ? '(Loại HĐ: 1 Vật tư / 2 Dịch vụ)' : ''}</label>
              <input
                value={form[`invoiceCf${n}`]}
                onChange={e => setForm(f => ({ ...f, [`invoiceCf${n}`]: e.target.value }))}
                placeholder={`Trường mở rộng CF${n}...`}
              />
            </div>
          ))}
        </div>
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
    </div>
  )
}

/* ============================================================================
 * 2. FULL-PAGE DETAIL WORKSPACE (/invoices/:id) — 6 TABS, ZERO NESTED MODALS
 * ============================================================================ */
function InvoiceViewWorkspace({ id }) {
  const navigate = useNavigate()
  const [searchParams, setSearchParams] = useSearchParams()
  const validTabs = ['general', 'tax', 'xml', 'tct', 'ops', 'a4']
  const tabParam = searchParams.get('tab') || 'general'
  const activeTab = validTabs.includes(tabParam) ? tabParam : 'general'

  const setActiveTab = (t) => {
    const next = new URLSearchParams(searchParams)
    next.set('tab', t)
    setSearchParams(next, { replace: true })
  }

  const [data, setData] = useState(null)
  const [loading, setLoading] = useState(true)
  const [cksList, setCksList] = useState([])
  const [selectedCa, setSelectedCa] = useState('')
  const [signedDate, setSignedDate] = useState(todayIso())
  const [msg, setMsg] = useState(null)
  const [busy, setBusy] = useState(false)

  // Inline edit draft (Tab 1)
  const [editMode, setEditMode] = useState(false)
  const [draftForm, setDraftForm] = useState({})
  const [draftLines, setDraftLines] = useState([])
  const [pickerRowIdx, setPickerRowIdx] = useState(null)

  // CF1..CF10 inline form (Tab 2)
  const [cfForm, setCfForm] = useState({})

  // XML Inspect (Tab 3)
  const [xmlData, setXmlData] = useState(null)
  const [xmlLoading, setXmlLoading] = useState(false)
  const [copiedXml, setCopiedXml] = useState(false)

  // Hilo / TvanMessageLog (Tab 4)
  const [hiloItems, setHiloItems] = useState([])

  // 04/SS, Adj/Replace, Email (Tab 5 — inline, zero nested modals)
  const [gthNotices, setGthNotices] = useState([])
  const [err04Form, setErr04Form] = useState({ lhdclQuan: '4', soThongBao: '', ngayThongBao: todayIso(), remark: '' })
  const [ssMode, setSsMode] = useState('INVOICEADJ')
  const [ssForm, setSsForm] = useState({ invoiceAdjType: 'ADJINCREASE', deleteReason: '', buyerName: '', buyerMst: '', buyerAddress: '', emailSend: '' })
  const [ssLines, setSsLines] = useState([])
  const [mailForm, setMailForm] = useState({ recipientEmail: '', companyName: '' })
  const [mailLogs, setMailLogs] = useState([])

  const flash = (ok, text) => {
    setMsg({ ok, text })
    if (ok) setTimeout(() => setMsg(null), 5500)
  }

  const loadInvoice = async () => {
    setLoading(true)
    try {
      const r = await api.invoiceView(id)
      setData(r)
      const inv = r?.invoice
      const dtls = r?.details || inv?.details || []
      if (inv) {
        setDraftForm({
          buyerName: inv.buyerName || '',
          customerNntBuyerName: inv.customerNntBuyerName || '',
          buyerMst: inv.buyerMst || '',
          buyerAddress: inv.buyerAddress || '',
          customerNntPhone: inv.customerNntPhone || '',
          emailSend: inv.emailSend || inv.customerNntEmail || '',
          customerNntAccNo: inv.customerNntAccNo || '',
          customerNntBankName: inv.customerNntBankName || '',
          paymentMethodCode: inv.paymentMethodCode || 'TMCK',
          remark: inv.remark || '',
        })
        setDraftLines(dtls.length > 0 ? dtls.map(d => ({
          invoiceDtlType: d.invoiceDtlType || 'GOODS',
          specCode: d.specCode || '',
          specName: d.specName || '',
          productId: d.productId || '',
          unitName: d.unitName || 'Chiếc',
          qty: d.qty ?? 1,
          unitPrice: d.unitPrice ?? 0,
          discountRate: d.discountRate ?? 0,
          valDiscount: d.valDiscount ?? 0,
          vatRateCode: d.vatRateCode || 'VAT10',
          invoiceDcf1: d.invoiceDcf1 || '',
          invoiceDcf2: d.invoiceDcf2 || '',
        })) : [emptyLine()])

        setCfForm({
          invoiceCf1: inv.invoiceCf1 || '',
          invoiceCf2: inv.invoiceCf2 || '',
          invoiceCf3: inv.invoiceCf3 || '',
          invoiceCf4: inv.invoiceCf4 || '',
          invoiceCf5: inv.invoiceCf5 || '',
          invoiceCf6: inv.invoiceCf6 || '',
          invoiceCf7: inv.invoiceCf7 || '',
          invoiceCf8: inv.invoiceCf8 || '',
          invoiceCf9: inv.invoiceCf9 || '',
          invoiceCf10: inv.invoiceCf10 || '',
        })

        setErr04Form({
          lhdclQuan: '4',
          soThongBao: `04SS-${String(inv.id).padStart(4, '0')}-${Date.now().toString().slice(-4)}`,
          ngayThongBao: todayIso(),
          remark: `Giải trình sai sót hóa đơn ${inv.symbol}-${inv.no || inv.id}`,
        })

        setSsForm({
          invoiceAdjType: 'ADJINCREASE',
          deleteReason: `Điều chỉnh cho hóa đơn ${inv.symbol}-${inv.no || inv.id}`,
          buyerName: inv.buyerName || '',
          buyerMst: inv.buyerMst || '',
          buyerAddress: inv.buyerAddress || '',
          emailSend: inv.emailSend || inv.customerNntEmail || '',
        })
        setSsLines(dtls.length > 0 ? dtls.map(d => ({
          invoiceDtlType: d.invoiceDtlType || 'GOODS',
          specName: d.specName || '',
          unitName: d.unitName || 'Chiếc',
          qty: d.qty ?? 1,
          unitPrice: d.unitPrice ?? 0,
          vatRateCode: d.vatRateCode || 'VAT10',
        })) : [{
          invoiceDtlType: 'GOODS',
          specName: 'Điều chỉnh hàng hóa / dịch vụ',
          unitName: 'Gói',
          qty: 1,
          unitPrice: inv.amount || 1000000,
          vatRateCode: 'VAT10',
        }])

        setMailForm({
          recipientEmail: inv.emailSend || inv.customerNntEmail || '',
          companyName: inv.buyerName || '',
        })

        // Load CKS list for seller NNT
        if (inv.nntId) {
          api.nntCksList(inv.nntId).then(cksRes => {
            const list = cksRes.items || []
            setCksList(list)
            const active = list.find(c => c.flagActive === '1') || list[0]
            setSelectedCa(prev => prev || inv.serialNumberCa || active?.caNumber || r.seller?.caNumber || '')
          }).catch(() => setCksList([]))
        }
      }
    } catch (e) {
      setMsg({ ok: false, text: e.message })
    } finally {
      setLoading(false)
    }
  }

  const loadXmlInspect = async () => {
    setXmlLoading(true)
    try {
      const res = await api.invoiceXmlInspect(id)
      setXmlData(res)
    } catch (e) {
      flash(false, e.message)
    } finally {
      setXmlLoading(false)
    }
  }

  const loadHiloQueue = async () => {
    try {
      const res = await api.hiloQueue()
      const all = res?.items || []
      const inv = data?.invoice
      const filtered = all.filter(x =>
        x.invoiceId === id ||
        (inv?.invoiceCode && x.invoiceCode === inv.invoiceCode) ||
        (inv?.no && x.invoiceNo === inv.no && x.symbol === inv.symbol)
      )
      setHiloItems(filtered.length > 0 ? filtered : all.slice(0, 10))
    } catch (err) { console.warn('[VinaCore]', err?.message || err); }
  }

  const loadOpsData = async () => {
    const inv = data?.invoice
    if (!inv) return
    try {
      const [gth, mails] = await Promise.all([
        api.invoiceGthList({ q: inv.invoiceCode || inv.no || '' }).catch(() => ({ items: [] })),
        api.sendMailLogs({ q: inv.no || inv.tctCode || '' }).catch(() => ({ items: [] })),
      ])
      setGthNotices(gth.items || [])
      setMailLogs(mails.items || [])
    } catch (err) { console.warn('[VinaCore]', err?.message || err); }
  }

  useEffect(() => {
    setEditMode(false)
    setXmlData(null)
    loadInvoice()
  }, [id])

  useEffect(() => {
    if (activeTab === 'xml' && !xmlData && !xmlLoading) loadXmlInspect()
    if (activeTab === 'tct' && data?.invoice) loadHiloQueue()
    if (activeTab === 'ops' && data?.invoice) loadOpsData()
  }, [activeTab, data?.invoice?.id])

  const act = async (fn, label) => {
    setBusy(true); setMsg(null)
    try {
      const r = await fn()
      flash(true, r?.msg || `${label} thành công!`)
      await loadInvoice()
      if (activeTab === 'xml') await loadXmlInspect()
      if (activeTab === 'tct') await loadHiloQueue()
      if (activeTab === 'ops') await loadOpsData()
    } catch (e) {
      flash(false, e.message)
    } finally {
      setBusy(false)
    }
  }

  if (loading && !data) {
    return (
      <div className="card">
        <div className="row" style={{ marginBottom: 12 }}>
          <Link to="/invoices" className="btn ghost sm">← Quay lại danh sách</Link>
        </div>
        <div className="muted" style={{ padding: 24, textAlign: 'center' }}>Đang tải hồ sơ Hóa đơn #{id}...</div>
      </div>
    )
  }

  if (!data?.invoice) {
    return (
      <div className="card">
        <Flash msg={msg || { ok: false, text: `Không tìm thấy hóa đơn #${id}.` }} />
        <Link to="/invoices" className="btn sm">← Quay lại danh sách hóa đơn</Link>
      </div>
    )
  }

  const i = data.invoice
  const tax = data.taxSummary || {}
  const details = data.details || i.details || []
  const msgs = data.messages || []
  const activeCert = cksList.find(c => c.caNumber === (i.serialNumberCa || selectedCa)) || cksList[0]

  const stepIdx = i.status === 2 ? 5
    : i.status === 1 ? 3
    : (i.serialNumberCa || i.signedDate) ? 2
    : i.no ? 1
    : 0

  const handleSaveDraft = async (e) => {
    e.preventDefault()
    if (!draftForm.buyerName?.trim()) return flash(false, 'Tên người mua không được để trống.')
    setBusy(true); setMsg(null)
    try {
      await api.invoiceUpdatePartial(i.id, draftForm)
      const calcDtls = draftLines.map(l => calcLine(l, i.invoiceTGroupCode === 'MAU1VAT' ? '1VAT' : 'NVAT', i.invoiceType))
      if (calcDtls.length > 0 && calcDtls.every(d => d.specName.trim())) {
        await api.invoiceSaveDetails(i.id, {
          flagCktm: i.flagCktm || '0',
          flagGiamTru20: Boolean(i.flagGiamTru20),
          declareNo: i.declareNo,
          declareDate: i.declareDate,
          details: calcDtls.map(d => ({
            invoiceDtlType: d.invoiceDtlType,
            specCode: d.specCode || null,
            specName: d.specName.trim(),
            productId: d.productId || null,
            unitName: d.unitName || 'Chiếc',
            qty: Number(d.qty) || 0,
            unitPrice: Number(d.unitPrice) || 0,
            discountRate: Number(d.discountRate) || 0,
            valDiscount: Number(d.valDiscount) || 0,
            valInvoice: Number(d.valInvoice) || 0,
            vatRateCode: d.vatRateCode || 'VAT10',
            vatRate: Number(d.vatRate) || 0,
            valTax: Number(d.valTax) || 0,
            valAfterTax: Number(d.valAfterTax) || 0,
            invoiceDcf1: d.invoiceDcf1 || null,
            invoiceDcf2: d.invoiceDcf2 || null,
          })),
        })
      }
      setEditMode(false)
      flash(true, 'Đã cập nhật thông tin hóa đơn & danh sách hàng hóa.')
      await loadInvoice()
    } catch (ex) {
      flash(false, ex.message)
    } finally {
      setBusy(false)
    }
  }

  const handleSaveCf = async (e) => {
    e.preventDefault()
    await act(() => api.invoiceUpdatePartial(i.id, cfForm), 'Cập nhật trường mở rộng CF1–CF10')
  }

  const handleSubmit04Ss = async (e) => {
    e.preventDefault()
    await act(() => api.create('/mst-guitonghop/invoice-gth', {
      mst: i.nntMst || '0101243150',
      lkdLieu: 'N',
      kdLieu: todayIso(),
      bslThu: '0',
      invoiceCode: i.invoiceCode || i.tctCode || `INV-${i.id}`,
      sign: i.symbol,
      formNo: i.formNo || '1',
      invoiceNo: i.no,
      invoiceDateUTC: (i.issuedDate || '').slice(0, 10),
      customerNNTBuyerName: i.buyerName,
      customerMST: i.buyerMst,
      totalValInvoice: i.amount || 0,
      totalValVAT: i.vat || 0,
      totalValPmt: i.total || 0,
      tThai: '1',
      lhdclQuan: err04Form.lhdclQuan,
      soThongBao: err04Form.soThongBao,
      ngayThongBao: err04Form.ngayThongBao,
      remark: err04Form.remark,
    }), `Lập Thông báo 04/SS-HĐĐT (${err04Form.soThongBao})`)
  }

  const handleSubmitSs = async (e) => {
    e.preventDefault()
    if (!ssForm.deleteReason.trim()) return flash(false, 'Vui lòng nhập lý do điều chỉnh / thay thế.')
    setBusy(true); setMsg(null)
    try {
      const payload = {
        nntId: i.nntId,
        invoiceType: i.invoiceType || '01GTKT',
        tInvoiceCode: i.tInvoiceCode || 'MAU_NVAT_001',
        formNo: i.formNo || '1',
        symbol: i.symbol || '1C26TAA',
        sourceInvoiceCode: ssMode,
        invoiceAdjType: ssMode === 'INVOICEADJ' ? ssForm.invoiceAdjType : 'NORMAL',
        refNo: i.invoiceCode || i.tctCode,
        invoiceNoRoot: i.no,
        deleteReason: ssForm.deleteReason.trim(),
        buyerName: ssForm.buyerName.trim(),
        buyerMst: ssForm.buyerMst.trim() || null,
        buyerAddress: ssForm.buyerAddress.trim() || null,
        emailSend: ssForm.emailSend.trim() || null,
        paymentMethodCode: i.paymentMethodCode || 'TMCK',
        currencyCode: i.currencyCode || 'VND',
        currencyRate: i.currencyRate || 1,
        details: ssLines.map(l => {
          const valInv = Math.round((Number(l.qty) || 0) * (Number(l.unitPrice) || 0))
          const vatOpt = VAT_OPTIONS.find(v => v.code === l.vatRateCode) || VAT_OPTIONS[0]
          const valTax = Math.round(valInv * vatOpt.rate / 100)
          return {
            invoiceDtlType: l.invoiceDtlType || 'GOODS',
            specName: l.specName,
            unitName: l.unitName || 'Chiếc',
            qty: Number(l.qty) || 0,
            unitPrice: Number(l.unitPrice) || 0,
            valInvoice: valInv,
            vatRateCode: l.vatRateCode,
            vatRate: vatOpt.rate,
            valTax,
            valAfterTax: valInv + valTax,
          }
        }),
      }
      const r = await api.invoiceCreateSs(payload)
      flash(true, r.msg || 'Đã lập hóa đơn điều chỉnh / thay thế thành công!')
      if (r?.id) navigate(`/invoices/${r.id}`)
    } catch (ex) {
      flash(false, ex.message)
    } finally {
      setBusy(false)
    }
  }

  const handleSendEmail = async (e) => {
    e.preventDefault()
    if (!mailForm.recipientEmail.trim()) return flash(false, 'Vui lòng nhập email người nhận.')
    await act(() => api.emailTemplateRender({
      templateCode: 'TPL_ISSUE_INVOICE',
      recipientEmail: mailForm.recipientEmail.trim(),
      companyName: mailForm.companyName.trim(),
      mst: i.nntMst || '0101243150',
      formNo: i.formNo || '1',
      symbol: i.symbol || '1C26TAA',
      invoiceNo: i.no || '',
      lookupCode: i.tctCode || i.invoiceCode || '',
      dispatchLog: true,
    }), `Gửi email hóa đơn tới ${mailForm.recipientEmail}`)
  }

  const handleOpenA4Pdf = async () => {
    try {
      await openInvoicePdfA4(i.id, `Bản thể hiện A4 — ${i.symbol} · Số ${i.no || i.id}`, `hoa-don-${i.symbol}-${i.no || i.id}.pdf`)
    } catch (e) {
      flash(false, e.message)
    }
  }

  const statusMeta = (st) => {
    if (st === 'PASS') return { cls: 'success', text: 'Đạt' }
    if (st === 'WARN') return { cls: 'warning', text: 'Cảnh báo' }
    return { cls: 'danger', text: 'Chưa đạt' }
  }

  return (
    <div>
      {/* Header & Action Bar */}
      <div className="card no-print">
        <div className="card-header" style={{ marginBottom: 12 }}>
          <div>
            <div className="row" style={{ gap: 8, marginBottom: 6 }}>
              <Link to="/invoices" className="btn ghost sm">← Quay lại danh sách</Link>
              <span className="muted">/</span>
              <span className="muted">Hóa đơn Điện tử</span>
              <span className="muted">/</span>
              <b className="mono">{i.symbol} · Số {i.no || 'Chưa cấp'}</b>
            </div>
            <div className="row" style={{ gap: 10, alignItems: 'center' }}>
              <h2 className="card-title">
                Hóa đơn {i.formNo || '1'} / {i.symbol} · Số {i.no || 'CHƯA CẤP'}
              </h2>
              <StatusBadge value={i.status} textOverride={i.statusText} cssOverride={i.statusCss} />
              {i.sourceInvoiceCode && i.sourceInvoiceCode !== 'INVOICEROOT' && (
                <span className="pill">{i.sourceInvoiceCode === 'INVOICEADJ' ? `HĐ Điều chỉnh (${i.invoiceAdjType})` : 'HĐ Thay thế'} · Gốc: {i.refNo || i.invoiceNoRoot}</span>
              )}
              {i.isLocked && <span className="badge dark">Đã khóa</span>}
            </div>
            <div className="muted mono" style={{ marginTop: 4 }}>
              Mã nội bộ: {i.invoiceCode || `#${i.id}`} · Ngày lập: {fmtDate(i.issuedDate)}
              {i.tctCode ? ` · Mã CQT: ${i.tctCode}` : ''}
              {i.serialNumberCa ? ` · CKS: ${i.serialNumberCa}` : ''}
            </div>
          </div>

          <div className="row" style={{ gap: 6 }}>
            {(i.status === 0 || i.status === 3) && (
              <>
                <button type="button" className="btn gray sm" disabled={busy} onClick={() => act(() => api.invoiceProvideNo(i.id), 'Cấp số HĐ')}>
                  Cấp số HĐ
                </button>
                <button
                  type="button"
                  className="btn warning sm"
                  disabled={busy}
                  onClick={() => act(() => api.invoiceSign(i.id, { signedDate, serialNumberCa: selectedCa.trim() || undefined }), 'Ký CKS & Phát hành')}
                >
                  Ký &amp; Phát hành
                </button>
                <button type="button" className="btn success sm" disabled={busy} onClick={() => act(() => api.invoiceTransmit(i.id), 'Gửi CQT')}>
                  Gửi CQT
                </button>
              </>
            )}
            <button type="button" className="btn sm" onClick={handleOpenA4Pdf}>
              <Icon name="printer" size={14} /> Xem &amp; In A4
            </button>
            <button
              type="button"
              className="btn ghost sm"
              onClick={() => api.invoiceXmlDownload(i.id, `invoice-${i.symbol}-${i.no || i.id}.xml`).catch(e => flash(false, e.message))}
            >
              Tải XML TT78
            </button>
            {i.status === 2 && (
              <>
                <button type="button" className="btn ghost sm" disabled={busy} onClick={() => act(() => api.invoiceCopy(i.id).then(r => { if (r?.id) navigate(`/invoices/${r.id}`); return r }), 'Nhân bản HĐ')}>
                  Nhân bản
                </button>
                <button type="button" className="btn danger sm" disabled={busy} onClick={() => act(() => api.invoiceCancel(i.id), 'Hủy HĐ')}>
                  Hủy HĐ
                </button>
              </>
            )}
            <button type="button" className="btn ghost sm" onClick={() => navigate(`/legal-docs?type=bien-ban-dieu-chinh&invoiceId=${i.id}`)}>
              Biên bản ĐC / Hủy
            </button>
            {i.tctCode && (
              <button type="button" className="btn ghost sm" onClick={() => navigate(`/lookup?code=${encodeURIComponent(i.tctCode)}`)}>
                <Icon name="qr" size={14} /> Tra cứu CQT
              </button>
            )}
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />
        <WorkflowStepper steps={['Nháp', 'Cấp số', 'Ký CKS', 'Gửi TCT', 'Cấp mã 202']} currentIdx={stepIdx} />

        {/* 4 KPI Cards */}
        <div className="kpi-grid" style={{ marginBottom: 14 }}>
          <div className="kpi" style={{ cursor: 'default' }}>
            <div className="kpi-label">Tiền hàng chưa VAT</div>
            <div className="kpi-val">{fmtMoney(tax.totalWithoutTax ?? i.amount)}</div>
            <div className="kpi-sub"><span>{details.length} dòng chi tiết</span><span>{i.currencyCode || 'VND'}</span></div>
          </div>
          <div className="kpi" style={{ cursor: 'default' }}>
            <div className="kpi-label">Tổng thuế GTGT</div>
            <div className="kpi-val">{fmtMoney(tax.totalTax ?? i.vat)}</div>
            <div className="kpi-sub"><span>Chiết khấu: {fmtMoney(i.totalValDiscount || 0)}</span><span>Phí: {fmtMoney(i.totalValFees || 0)}</span></div>
          </div>
          <div className="kpi" style={{ cursor: 'default', borderColor: 'var(--brand-border)', background: 'var(--brand-soft)' }}>
            <div className="kpi-label" style={{ color: 'var(--brand)' }}>Tổng cộng thanh toán</div>
            <div className="kpi-val" style={{ color: 'var(--brand)' }}>{fmtMoney(tax.totalPayment ?? i.total)}</div>
            <div className="kpi-sub"><span>HTTT: {i.paymentMethodCode || 'TMCK'}</span><span>{i.invoiceTGroupCode || 'NVAT'}</span></div>
          </div>
          <div className="kpi" style={{ cursor: 'default' }}>
            <div className="kpi-label">Trạng thái CQT &amp; Mã tra cứu</div>
            <div className="kpi-val" style={{ fontSize: 16 }}>{i.statusText || ISTATUS[i.status] || '—'}</div>
            <div className="kpi-sub mono"><span>{i.tctCode || 'Chưa có mã CQT'}</span><span>{msgs.length} TĐ</span></div>
          </div>
        </div>

        {/* 6 Structured Tabs */}
        <div className="tabs" role="tablist" style={{ marginBottom: 0 }}>
          <button type="button" role="tab" aria-selected={activeTab === 'general'} className={`tab-btn ${activeTab === 'general' ? 'active' : ''}`} onClick={() => setActiveTab('general')}>
            1. Chứng từ &amp; Hàng hóa (NVAT/1VAT)
          </button>
          <button type="button" role="tab" aria-selected={activeTab === 'tax'} className={`tab-btn ${activeTab === 'tax' ? 'active' : ''}`} onClick={() => setActiveTab('tax')}>
            2. Phân bổ Thuế &amp; Trường mở rộng (CF1–10)
          </button>
          <button type="button" role="tab" aria-selected={activeTab === 'xml'} className={`tab-btn ${activeTab === 'xml' ? 'active' : ''}`} onClick={() => setActiveTab('xml')}>
            3. Ký CKS &amp; XML TT78
          </button>
          <button type="button" role="tab" aria-selected={activeTab === 'tct'} className={`tab-btn ${activeTab === 'tct' ? 'active' : ''}`} onClick={() => setActiveTab('tct')}>
            4. Nhật ký Truyền nhận TCT ({msgs.length})
          </button>
          <button type="button" role="tab" aria-selected={activeTab === 'ops'} className={`tab-btn ${activeTab === 'ops' ? 'active' : ''}`} onClick={() => setActiveTab('ops')}>
            5. 04/SS, Điều chỉnh / Thay thế &amp; Email
          </button>
          <button type="button" role="tab" aria-selected={activeTab === 'a4'} className={`tab-btn ${activeTab === 'a4' ? 'active' : ''}`} onClick={() => setActiveTab('a4')}>
            6. Bản thể hiện A4
          </button>
        </div>
      </div>

      {/* TAB 1: Chứng từ & Hàng hóa (NVAT/1VAT) */}
      {activeTab === 'general' && (
        <div className="card">
          <div className="section-h" style={{ marginTop: 0 }}>
            <span>Thông tin Người bán &amp; Người mua</span>
            {i.status === 0 && !i.isLocked && (
              <button type="button" className="btn ghost sm" onClick={() => setEditMode(v => !v)}>
                {editMode ? 'Hủy chỉnh sửa' : 'Chỉnh sửa nháp trực tiếp'}
              </button>
            )}
          </div>

          {!editMode ? (
            <>
              <div style={{ display: 'flex', gap: 16, alignItems: 'flex-start', flexWrap: 'wrap' }}>
                <div className="dl" style={{ flex: 1, minWidth: 320 }}>
                  <div className="dl-item">
                    <span className="k">Người bán (NNT)</span>
                    <span className="v">
                      {i.nntId ? (
                        <Link to={`/nnts/${i.nntId}`} style={{ color: 'var(--brand)', textDecoration: 'none' }}>
                          {i.nnt} · MST {i.nntMst}
                        </Link>
                      ) : `${i.nnt} · MST ${i.nntMst}`}
                    </span>
                  </div>
                  <div className="dl-item"><span className="k">Mẫu / Ký hiệu / Loại</span><span className="v mono">{i.formNo || '1'} / {i.symbol} · {i.invoiceType || '01GTKT'} ({i.tInvoiceCode || '—'})</span></div>
                  <div className="dl-item"><span className="k">Đơn vị mua hàng</span><span className="v">{i.buyerName} {i.buyerMst ? `· MST ${i.buyerMst}` : ''}</span></div>
                  <div className="dl-item"><span className="k">Người mua hàng (Contact)</span><span className="v">{i.customerNntBuyerName || '—'} {i.customerNntCode ? `(${i.customerNntCode})` : ''}</span></div>
                  <div className="dl-item"><span className="k">Địa chỉ người mua</span><span className="v">{i.buyerAddress || '—'}</span></div>
                  <div className="dl-item"><span className="k">Email / SĐT nhận HĐ</span><span className="v">{i.emailSend || i.customerNntEmail || '—'} · {i.customerNntPhone || '—'}</span></div>
                  <div className="dl-item"><span className="k">Tài khoản NH người mua</span><span className="v">{i.customerNntAccNo || '—'} {i.customerNntBankName ? `(${i.customerNntBankName})` : ''}</span></div>
                  <div className="dl-item"><span className="k">HTTT / Tiền tệ / Tỷ giá</span><span className="v">{i.paymentMethodCode || 'TMCK'} · {i.currencyCode || 'VND'} (Tỷ giá: {i.currencyRate ?? 1})</span></div>
                  <div className="dl-item"><span className="k">Giấy tờ tùy thân (GovID)</span><span className="v">{i.govIdType || '—'} {i.govId ? `· ${i.govId}` : ''}</span></div>
                  <div className="dl-item"><span className="k">Ghi chú (Remark)</span><span className="v">{i.remark || '—'}</span></div>
                  <div className="dl-item"><span className="k">Người lập / Cập nhật cuối</span><span className="v">{i.createBy || '—'} · {fmtDateTime(i.logLuDTimeUtc || i.createdAt)}</span></div>
                  <div className="dl-item"><span className="k">Thời gian gửi Email</span><span className="v">{fmtDateTime(i.sendEmailDTimeUtc)}</span></div>
                </div>
                {data.qrDataUri && (
                  <div style={{ textAlign: 'center', border: '1px solid var(--border)', borderRadius: 10, padding: 10, background: '#fff' }}>
                    <img src={data.qrDataUri} alt="QR tra cứu CQT" style={{ width: 104, height: 104, display: 'block' }} />
                    <div className="muted" style={{ fontSize: 11, marginTop: 4 }}>QR Tra cứu CQT</div>
                  </div>
                )}
              </div>

              {data.amountInWords && (
                <div style={{ padding: '10px 14px', background: 'var(--brand-soft)', border: '1px solid var(--brand-border)', borderRadius: 8, marginBottom: 16, fontSize: 13 }}>
                  Số tiền viết bằng chữ: <b>{data.amountInWords}</b>
                </div>
              )}

              <div className="section-h">Chi tiết Hàng hóa / Dịch vụ — InvoiceDtl ({details.length} dòng)</div>
              <div className="table-wrap" data-no-row-detail="true">
                <table>
                  <thead>
                    <tr>
                      <th>STT</th>
                      <th>Loại</th>
                      <th>Mã HH / ProductID</th>
                      <th>Tên hàng hóa / dịch vụ</th>
                      <th>ĐVT</th>
                      <th className="right">SL</th>
                      <th className="right">Đơn giá</th>
                      <th className="right">CK</th>
                      <th className="right">Thành tiền</th>
                      <th>Thuế suất</th>
                      <th className="right">Tiền thuế</th>
                      <th className="right">Tổng cộng</th>
                    </tr>
                  </thead>
                  <tbody>
                    {details.length === 0 && <tr><td colSpan={12} className="center muted" style={{ padding: 18 }}>Hóa đơn tổng hợp 1 dòng (không có bảng chi tiết).</td></tr>}
                    {details.map((d, idx) => (
                      <tr key={d.id || idx}>
                        <td className="center tnum">{d.stt || idx + 1}</td>
                        <td><span className="pill">{d.invoiceDtlType}</span></td>
                        <td className="mono">{d.specCode || d.productId || '—'}</td>
                        <td>
                          <b>{d.specName}</b>
                          {(d.invoiceDcf1 || d.invoiceDcf2 || d.remark) && (
                            <div className="muted" style={{ fontSize: 11.5 }}>
                              {[d.invoiceDcf1, d.invoiceDcf2, d.remark].filter(Boolean).join(' · ')}
                            </div>
                          )}
                        </td>
                        <td>{d.unitName || '—'}</td>
                        <td className="right tnum">{d.qty}</td>
                        <td className="right tnum">{fmtMoney(d.unitPrice)}</td>
                        <td className="right tnum">{d.valDiscount ? fmtMoney(d.valDiscount) : (d.discountRate ? `${d.discountRate}%` : '—')}</td>
                        <td className="right tnum">{fmtMoney(d.valInvoice)}</td>
                        <td>{d.vatDesc || d.vatRateCode}</td>
                        <td className="right tnum">{fmtMoney(d.valTax)}</td>
                        <td className="right tnum"><b>{fmtMoney(d.valAfterTax)}</b></td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </>
          ) : (
            <form onSubmit={handleSaveDraft}>
              <div className="form-grid">
                <div><label>Tên người mua *</label><input value={draftForm.buyerName || ''} onChange={e => setDraftForm({ ...draftForm, buyerName: e.target.value })} required /></div>
                <div><label>Họ tên người mua hàng</label><input value={draftForm.customerNntBuyerName || ''} onChange={e => setDraftForm({ ...draftForm, customerNntBuyerName: e.target.value })} /></div>
                <div><label>MST người mua</label><input value={draftForm.buyerMst || ''} onChange={e => setDraftForm({ ...draftForm, buyerMst: e.target.value })} /></div>
                <div><label>Địa chỉ</label><input value={draftForm.buyerAddress || ''} onChange={e => setDraftForm({ ...draftForm, buyerAddress: e.target.value })} /></div>
                <div><label>Email nhận HĐ</label><input value={draftForm.emailSend || ''} onChange={e => setDraftForm({ ...draftForm, emailSend: e.target.value })} /></div>
                <div><label>SĐT người mua</label><input value={draftForm.customerNntPhone || ''} onChange={e => setDraftForm({ ...draftForm, customerNntPhone: e.target.value })} /></div>
                <div><label>Số tài khoản</label><input value={draftForm.customerNntAccNo || ''} onChange={e => setDraftForm({ ...draftForm, customerNntAccNo: e.target.value })} /></div>
                <div><label>Ngân hàng</label><input value={draftForm.customerNntBankName || ''} onChange={e => setDraftForm({ ...draftForm, customerNntBankName: e.target.value })} /></div>
                <div>
                  <label>Hình thức thanh toán</label>
                  <select value={draftForm.paymentMethodCode || 'TMCK'} onChange={e => setDraftForm({ ...draftForm, paymentMethodCode: e.target.value })}>
                    <option value="TMCK">TM/CK</option>
                    <option value="TM">Tiền mặt</option>
                    <option value="CK">Chuyển khoản</option>
                  </select>
                </div>
                <div style={{ gridColumn: 'span 2' }}><label>Ghi chú</label><input value={draftForm.remark || ''} onChange={e => setDraftForm({ ...draftForm, remark: e.target.value })} /></div>
              </div>

              <div className="section-h">
                <span>Chỉnh sửa dòng Hàng hóa / Dịch vụ ({draftLines.length} dòng)</span>
                <button type="button" className="btn ghost sm" onClick={() => setDraftLines(p => [...p, emptyLine()])}>+ Thêm dòng</button>
              </div>
              <div className="table-wrap" data-no-row-detail="true" style={{ marginBottom: 14 }}>
                <table className="lines-tbl">
                  <thead>
                    <tr>
                      <th>#</th>
                      <th>Loại</th>
                      <th style={{ minWidth: 200 }}>Tên hàng hóa / dịch vụ *</th>
                      <th style={{ width: 80 }}>ĐVT</th>
                      <th style={{ width: 75 }}>SL</th>
                      <th style={{ width: 120 }}>Đơn giá</th>
                      <th style={{ width: 95 }}>Thuế suất</th>
                      <th className="right">Thành tiền</th>
                      <th></th>
                    </tr>
                  </thead>
                  <tbody>
                    {draftLines.map((l, idx) => {
                      const c = calcLine(l, i.invoiceTGroupCode === 'MAU1VAT' ? '1VAT' : 'NVAT', i.invoiceType)
                      return (
                        <tr key={idx}>
                          <td className="center">{idx + 1}</td>
                          <td>
                            <select value={l.invoiceDtlType} onChange={e => setDraftLines(prev => prev.map((x, k) => k === idx ? { ...x, invoiceDtlType: e.target.value } : x))}>
                              <option value="GOODS">Hàng hóa</option>
                              <option value="PROMOTION">Khuyến mại</option>
                              <option value="DISCOUNT">Chiết khấu</option>
                              <option value="FEES">Phí</option>
                              <option value="NOTES">Ghi chú</option>
                            </select>
                          </td>
                          <td>
                            <div className="picker-box">
                              <input value={l.specName} onChange={e => setDraftLines(prev => prev.map((x, k) => k === idx ? { ...x, specName: e.target.value } : x))} required />
                              <button type="button" className="btn ghost xs" onClick={() => setPickerRowIdx(idx)}>Chọn</button>
                            </div>
                          </td>
                          <td><input value={l.unitName} onChange={e => setDraftLines(prev => prev.map((x, k) => k === idx ? { ...x, unitName: e.target.value } : x))} /></td>
                          <td><input type="number" step="any" value={l.qty} onChange={e => setDraftLines(prev => prev.map((x, k) => k === idx ? { ...x, qty: e.target.value } : x))} /></td>
                          <td><input type="number" step="any" value={l.unitPrice} onChange={e => setDraftLines(prev => prev.map((x, k) => k === idx ? { ...x, unitPrice: e.target.value } : x))} /></td>
                          <td>
                            <select value={l.vatRateCode} onChange={e => setDraftLines(prev => prev.map((x, k) => k === idx ? { ...x, vatRateCode: e.target.value } : x))}>
                              {VAT_OPTIONS.map(v => <option key={v.code} value={v.code}>{v.label}</option>)}
                            </select>
                          </td>
                          <td className="right mono">{fmtMoney(c.valAfterTax)}</td>
                          <td>
                            <button type="button" className="btn danger xs" disabled={draftLines.length <= 1} onClick={() => setDraftLines(prev => prev.filter((_, k) => k !== idx))}>×</button>
                          </td>
                        </tr>
                      )
                    })}
                  </tbody>
                </table>
              </div>
              <div className="row">
                <button type="submit" className="btn sm" disabled={busy}>{busy ? 'Đang lưu...' : 'Lưu cập nhật hóa đơn nháp'}</button>
                <button type="button" className="btn gray sm" onClick={() => setEditMode(false)}>Hủy</button>
              </div>
            </form>
          )}
        </div>
      )}

      {/* TAB 2: Phân bổ Thuế & Trường mở rộng (CF1–10) */}
      {activeTab === 'tax' && (
        <>
          <div className="card">
            <div className="section-h" style={{ marginTop: 0 }}>Phân bổ tổng hợp theo Mức thuế suất GTGT (TT78)</div>
            <div className="table-wrap" data-no-row-detail="true" style={{ marginBottom: 16 }}>
              <table>
                <thead>
                  <tr>
                    <th>Nhóm thuế suất</th>
                    <th className="right">Tiền hàng chưa thuế</th>
                    <th className="right">Tiền thuế GTGT</th>
                    <th className="right">Tổng cộng nhóm</th>
                  </tr>
                </thead>
                <tbody>
                  <tr>
                    <td><b>Không kê khai nộp thuế (KKKNT)</b></td>
                    <td className="right mono">{fmtMoney(tax.valGoodsNotDeclareTax ?? i.valGoodsNotDeclareTax ?? 0)}</td>
                    <td className="right mono">0 đ</td>
                    <td className="right mono">{fmtMoney(tax.valGoodsNotDeclareTax ?? i.valGoodsNotDeclareTax ?? 0)}</td>
                  </tr>
                  <tr>
                    <td><b>Không chịu thuế GTGT (KCT)</b></td>
                    <td className="right mono">{fmtMoney(tax.valGoodsNotTaxable ?? i.valGoodsNotTaxable ?? 0)}</td>
                    <td className="right mono">0 đ</td>
                    <td className="right mono">{fmtMoney(tax.valGoodsNotTaxable ?? i.valGoodsNotTaxable ?? 0)}</td>
                  </tr>
                  <tr>
                    <td><b>Thuế suất 0%</b></td>
                    <td className="right mono">{fmtMoney(tax.valGoodsNotChargeTax ?? i.valGoodsNotChargeTax ?? 0)}</td>
                    <td className="right mono">0 đ</td>
                    <td className="right mono">{fmtMoney(tax.valGoodsNotChargeTax ?? i.valGoodsNotChargeTax ?? 0)}</td>
                  </tr>
                  <tr>
                    <td><b>Thuế suất 5%</b></td>
                    <td className="right mono">{fmtMoney(tax.valGoodsVat5 ?? i.valGoodsVat5 ?? 0)}</td>
                    <td className="right mono">{fmtMoney(tax.valVat5 ?? i.valVat5 ?? 0)}</td>
                    <td className="right mono">{fmtMoney((tax.valGoodsVat5 ?? i.valGoodsVat5 ?? 0) + (tax.valVat5 ?? i.valVat5 ?? 0))}</td>
                  </tr>
                  <tr>
                    <td><b>Thuế suất 8% (Nghị quyết giảm thuế)</b></td>
                    <td className="right mono">{fmtMoney(tax.valGoodsVat8 ?? i.valGoodsVat8 ?? 0)}</td>
                    <td className="right mono">{fmtMoney(tax.valVat8 ?? i.valVat8 ?? 0)}</td>
                    <td className="right mono">{fmtMoney((tax.valGoodsVat8 ?? i.valGoodsVat8 ?? 0) + (tax.valVat8 ?? i.valVat8 ?? 0))}</td>
                  </tr>
                  <tr>
                    <td><b>Thuế suất 10%</b></td>
                    <td className="right mono">{fmtMoney(tax.valGoodsVat10 ?? i.valGoodsVat10 ?? 0)}</td>
                    <td className="right mono">{fmtMoney(tax.valVat10 ?? i.valVat10 ?? 0)}</td>
                    <td className="right mono">{fmtMoney((tax.valGoodsVat10 ?? i.valGoodsVat10 ?? 0) + (tax.valVat10 ?? i.valVat10 ?? 0))}</td>
                  </tr>
                </tbody>
              </table>
            </div>

            <div className="section-h">Nghị quyết Giảm 20%, Bảng kê CKTM &amp; Trạng thái Tham chiếu</div>
            <div className="dl">
              <div className="dl-item"><span className="k">NQ Giảm 20% (FlagGiamTru20)</span><span className="v">{i.flagGiamTru20 ? `Có · Giảm ${fmtMoney(i.totalGiamTru20)}` : 'Không áp dụng'}</span></div>
              <div className="dl-item"><span className="k">HĐ Chiết khấu TM (FlagCKTM)</span><span className="v">{i.flagCktm === '1' ? 'Có (1)' : 'Không (0)'}</span></div>
              <div className="dl-item"><span className="k">Số bảng kê (DeclareNo)</span><span className="v mono">{i.declareNo || '—'}</span></div>
              <div className="dl-item"><span className="k">Ngày bảng kê (DeclareDate)</span><span className="v tnum">{i.declareDate || '—'}</span></div>
              <div className="dl-item"><span className="k">Nguồn hóa đơn</span><span className="v mono">{i.sourceInvoiceCode || 'INVOICEROOT'} · {i.invoiceAdjType || 'NORMAL'}</span></div>
              <div className="dl-item"><span className="k">Tham chiếu HĐ gốc</span><span className="v mono">{i.refNo || '—'} / Số gốc: {i.invoiceNoRoot || '—'}</span></div>
              <div className="dl-item"><span className="k">Đã bị Điều chỉnh / Thay thế</span><span className="v">ĐC: {i.flagAdjusted === '1' ? 'Có' : 'Không'} · TT: {i.flagReplaced === '1' ? 'Có' : 'Không'}</span></div>
              <div className="dl-item"><span className="k">In chuyển đổi (FlagChange)</span><span className="v">{i.flagChange === '0' ? 'Đã in chuyển đổi (0)' : 'Chưa in chuyển đổi (1)'}</span></div>
            </div>
          </div>

          <div className="card">
            <div className="section-h" style={{ marginTop: 0 }}>Trường mở rộng tùy chỉnh hóa đơn (InvoiceCF1 – InvoiceCF10)</div>
            <form onSubmit={handleSaveCf}>
              <div className="form-grid">
                {[1, 2, 3, 4, 5, 6, 7, 8, 9, 10].map(n => (
                  <div key={n}>
                    <label>InvoiceCF{n} {n === 9 ? '(Loại HĐ)' : ''}</label>
                    <input
                      value={cfForm[`invoiceCf${n}`] ?? ''}
                      onChange={e => setCfForm(prev => ({ ...prev, [`invoiceCf${n}`]: e.target.value }))}
                      placeholder={`Giá trị CF${n}`}
                    />
                  </div>
                ))}
              </div>
              <div className="row">
                <button type="submit" className="btn sm" disabled={busy}>
                  {busy ? 'Đang lưu...' : 'Lưu Trường mở rộng CF1–CF10'}
                </button>
              </div>
            </form>
          </div>
        </>
      )}

      {/* TAB 3: Ký CKS & XML TT78 */}
      {activeTab === 'xml' && (
        <div className="card">
          <div className="section-h" style={{ marginTop: 0 }}>
            <span>Thông tin Chữ ký số (XAdES-BES) &amp; Ký phát hành</span>
            <div className="row">
              <button
                type="button"
                className="btn ghost sm"
                disabled={!xmlData?.xml}
                onClick={async () => {
                  if (!xmlData?.xml) return
                  try { await navigator.clipboard.writeText(xmlData.xml); setCopiedXml(true); setTimeout(() => setCopiedXml(false), 2000) } catch (err) { console.warn('[VinaCore]', err?.message || err); }
                }}
              >
                {copiedXml ? '✓ Đã sao chép XML' : 'Sao chép XML'}
              </button>
              <button
                type="button"
                className="btn ghost sm"
                disabled={busy}
                onClick={() => act(() => api.hiloPush({ invoiceId: i.id, messageType: '200' }), 'Đẩy Hilo CQT UAT (200)')}
              >
                Đẩy Hilo CQT UAT
              </button>
              <button
                type="button"
                className="btn sm"
                onClick={() => api.invoiceXmlDownload(i.id, xmlData?.fileName || `invoice-${i.symbol}-${i.no || i.id}.xml`).catch(e => flash(false, e.message))}
              >
                Tải XML (.xml)
              </button>
            </div>
          </div>

          <div className="dl">
            <div className="dl-item"><span className="k">Serial Chứng thư số (CA)</span><span className="v mono">{i.serialNumberCa || activeCert?.caNumber || 'Chưa gắn CKS'}</span></div>
            <div className="dl-item"><span className="k">Tổ chức cấp CA</span><span className="v">{activeCert?.caOrg || data.seller?.caOrg || '—'}</span></div>
            <div className="dl-item"><span className="k">Chủ thể (Subject)</span><span className="v">{activeCert?.subject || i.nnt || '—'}</span></div>
            <div className="dl-item"><span className="k">Thời điểm ký điện tử</span><span className="v tnum">{i.signedDate ? fmtDateTime(i.signedDate) : 'Chưa ký'}</span></div>
          </div>

          {(i.status === 0 || i.status === 3) && (
            <div className="filter-bar">
              <div className="f-item" style={{ flex: 2, minWidth: 260 }}>
                <label>Chọn Chứng thư số ký điện tử (CKS của {i.nntMst})</label>
                {cksList.length > 0 ? (
                  <select value={selectedCa} onChange={e => setSelectedCa(e.target.value)}>
                    {cksList.map(c => (
                      <option key={c.id} value={c.caNumber}>
                        {c.caOrg || 'CA'} · {c.caNumber} ({c.caEffDTimeUtcStart?.slice(0, 10) || '—'} → {c.caEffDTimeUtcEnd?.slice(0, 10) || '—'})
                      </option>
                    ))}
                  </select>
                ) : (
                  <input value={selectedCa} onChange={e => setSelectedCa(e.target.value)} placeholder="Serial chứng thư số" />
                )}
              </div>
              <div className="f-item" style={{ maxWidth: 180 }}>
                <label>Ngày ký điện tử</label>
                <input type="date" value={signedDate} onChange={e => setSignedDate(e.target.value)} />
              </div>
              <button
                type="button"
                className="btn warning sm"
                disabled={busy}
                onClick={() => act(() => api.invoiceSign(i.id, { signedDate, serialNumberCa: selectedCa.trim() || undefined }), 'Ký CKS & Phát hành')}
              >
                Ký CKS ngay
              </button>
            </div>
          )}

          {xmlLoading && <div className="muted" style={{ padding: 16 }}>Đang phân tích XML hóa đơn theo chuẩn Thông tư 78/2021 (PBan 2.1.0)...</div>}
          {xmlData && (
            <>
              <div className="row" style={{ justifyContent: 'space-between', background: '#f8fafc', padding: '10px 14px', borderRadius: 8, border: '1px solid var(--border)', marginBottom: 14 }}>
                <div className="row">
                  <span className={`badge ${xmlData.xmlWellFormed ? 'success' : 'danger'}`}>
                    {xmlData.xmlWellFormed ? `XML Hợp lệ · PBan ${xmlData.pBanVersion || '2.1.0'}` : 'XML Lỗi cú pháp'}
                  </span>
                  <span className={`badge ${xmlData.signatureValid ? 'success' : 'danger'}`}>
                    {xmlData.signatureValid ? 'XAdES-BES <Signature> Hợp lệ' : 'Chữ ký chưa xác thực'}
                  </span>
                  <span className="pill">
                    Checklist TT78: <b>{xmlData.passedCount}/{xmlData.totalChecks}</b> đạt
                  </span>
                </div>
                <span className="mono muted">{xmlData.fileName}</span>
              </div>

              <div className="section-h">Checklist chuẩn dữ liệu XML Thông tư 78/2021/TT-BTC</div>
              <div className="table-wrap" data-no-row-detail="true" style={{ marginBottom: 16 }}>
                <table>
                  <thead>
                    <tr>
                      <th>Tiêu chí kiểm tra</th>
                      <th>Giá trị trong XML</th>
                      <th style={{ width: 100 }}>Kết quả</th>
                      <th>Ghi chú chuẩn TT78</th>
                    </tr>
                  </thead>
                  <tbody>
                    {(xmlData.checklist || []).map(item => {
                      const meta = statusMeta(item.status)
                      return (
                        <tr key={item.code}>
                          <td><b>{item.label}</b></td>
                          <td className="mono">{item.value || '—'}</td>
                          <td><span className={`badge ${meta.cls}`}>{meta.text}</span></td>
                          <td className="muted">{item.detail}</td>
                        </tr>
                      )
                    })}
                  </tbody>
                </table>
              </div>

              <div className="section-h">Nội dung XML Thông điệp Truyền nhận (&lt;TDiep&gt; — TT78 v2.1.0)</div>
              <pre
                className="mono"
                style={{
                  margin: 0,
                  padding: 14,
                  background: '#0f172a',
                  color: '#e2e8f0',
                  borderRadius: 10,
                  fontSize: 11.8,
                  lineHeight: 1.55,
                  maxHeight: 420,
                  overflow: 'auto',
                  whiteSpace: 'pre-wrap',
                  wordBreak: 'break-word',
                }}
              >
                {xmlData.xml}
              </pre>
            </>
          )}
        </div>
      )}

      {/* TAB 4: Nhật ký Truyền nhận TCT */}
      {activeTab === 'tct' && (
        <>
          <div className="card">
            <div className="section-h" style={{ marginTop: 0 }}>
              <span>Kết quả phản hồi CQT trên Hóa đơn</span>
              <div className="row">
                <button type="button" className="btn ghost sm" disabled={busy} onClick={() => act(() => api.hiloPush({ invoiceId: i.id, messageType: '200' }), 'Gửi thông điệp 200 lên Hilo CQT')}>
                  Gửi TĐ 200 (Hilo CQT)
                </button>
                <button type="button" className="btn sm" disabled={busy} onClick={() => act(() => api.invoiceTransmit(i.id), 'Truyền TCT')}>
                  Truyền lại TCT
                </button>
              </div>
            </div>
            <div className="dl">
              <div className="dl-item"><span className="k">Mã CQT cấp (TctCode)</span><span className="v mono">{i.tctCode || '—'}</span></div>
              <div className="dl-item"><span className="k">Mã tham chiếu (TctRefNo)</span><span className="v mono">{i.tctRefNo || '—'}</span></div>
              <div className="dl-item"><span className="k">CQT Chấp nhận</span><span className="v">{i.tctChapNhan === '1' ? 'Chấp nhận (1)' : (i.tctChapNhan === '0' ? 'Từ chối (0)' : '—')}</span></div>
              <div className="dl-item"><span className="k">Mã lỗi / Lý do CQT</span><span className="v">{i.tctMaLoi || i.rejectReason || i.tctLyDo || 'Không có lỗi'}</span></div>
            </div>

            <div className="section-h">Dòng thời gian Thông điệp Truyền nhận CQT ({msgs.length})</div>
            <div className="table-wrap" data-no-row-detail="true" style={{ marginBottom: 16 }}>
              <table>
                <thead>
                  <tr><th>Thời gian</th><th>Loại TĐ</th><th>Chiều</th><th>Mã TĐ (200/202/204/300/301)</th><th>Nội dung phản hồi</th></tr>
                </thead>
                <tbody>
                  {msgs.length === 0 && <tr><td colSpan={5} className="center muted" style={{ padding: 18 }}>Chưa phát sinh thông điệp CQT.</td></tr>}
                  {msgs.map((m, idx) => (
                    <tr key={idx}>
                      <td className="tnum">{fmtDateTime(m.createdAt)}</td>
                      <td className="mono">{m.type || 'SendInvoice'}</td>
                      <td><span className={`badge ${m.dir === 'TCT phản hồi' ? 'success' : 'info'}`}>{m.dir}</span></td>
                      <td className="mono"><b>{m.code || '200'}</b></td>
                      <td>{m.text}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            <div className="section-h">Hàng đợi TVAN / Hilo CQT (TvanMessageLog · {hiloItems.length})</div>
            <div className="table-wrap" data-no-row-detail="true">
              <table>
                <thead>
                  <tr><th>ID</th><th>Mã TĐ gửi</th><th>Mã phản hồi</th><th>Trạng thái</th><th>Hóa đơn</th><th>Chi tiết phản hồi</th><th>Thao tác</th></tr>
                </thead>
                <tbody>
                  {hiloItems.length === 0 && <tr><td colSpan={7} className="center muted" style={{ padding: 16 }}>Chưa có bản ghi trong hàng đợi Hilo.</td></tr>}
                  {hiloItems.map(h => (
                    <tr key={h.id}>
                      <td className="mono">#{h.id}</td>
                      <td className="mono">{h.messageType || '200'}</td>
                      <td className="mono"><b>{h.responseCode || '—'}</b></td>
                      <td><StatusBadge value={h.status} /></td>
                      <td className="mono">{h.symbol || '—'} / {h.invoiceNo || h.invoiceCode || '—'}</td>
                      <td>{h.responseMessage || h.errorDetail || '—'}</td>
                      <td>
                        <button type="button" className="btn ghost xs" disabled={busy} onClick={() => act(() => api.hiloRetry(h.id), `Retry thông điệp #${h.id}`)}>
                          Retry
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        </>
      )}

      {/* TAB 5: 04/SS, Điều chỉnh / Thay thế & Email (ZERO NESTED MODALS) */}
      {activeTab === 'ops' && (
        <div style={{ display: 'flex', flexDirection: 'column', gap: 16 }}>
          {/* 5A. Thông báo sai sót Mẫu 04/SS-HĐĐT */}
          <div className="card" style={{ marginBottom: 0 }}>
            <div className="section-h" style={{ marginTop: 0 }}>A. Lập &amp; Gửi Thông báo Sai sót Mẫu 04/SS-HĐĐT</div>
            <form onSubmit={handleSubmit04Ss}>
              <div className="form-grid">
                <div><label>Số thông báo *</label><input value={err04Form.soThongBao} onChange={e => setErr04Form({ ...err04Form, soThongBao: e.target.value })} required /></div>
                <div><label>Ngày thông báo *</label><input type="date" value={err04Form.ngayThongBao} onChange={e => setErr04Form({ ...err04Form, ngayThongBao: e.target.value })} required /></div>
                <div>
                  <label>Tính chất xử lý sai sót</label>
                  <select value={err04Form.lhdclQuan} onChange={e => setErr04Form({ ...err04Form, lhdclQuan: e.target.value })}>
                    <option value="1">1 — Hủy hóa đơn điện tử</option>
                    <option value="2">2 — Điều chỉnh hóa đơn</option>
                    <option value="3">3 — Thay thế hóa đơn</option>
                    <option value="4">4 — Giải trình với Cơ quan Thuế</option>
                  </select>
                </div>
                <div><label>Lý do / Diễn giải *</label><input value={err04Form.remark} onChange={e => setErr04Form({ ...err04Form, remark: e.target.value })} required /></div>
              </div>
              <button type="submit" className="btn sm" disabled={busy}>{busy ? 'Đang gửi...' : 'Lập & Gửi TB 04/SS-HĐĐT'}</button>
            </form>

            {gthNotices.length > 0 && (
              <div className="table-wrap" data-no-row-detail="true" style={{ marginTop: 14 }}>
                <table>
                  <thead><tr><th>Số TB</th><th>Ngày TB</th><th>Hóa đơn</th><th>Tính chất</th><th>Diễn giải</th></tr></thead>
                  <tbody>
                    {gthNotices.map(g => (
                      <tr key={g.id}>
                        <td className="mono"><b>{g.soThongBao || '—'}</b></td>
                        <td className="tnum">{g.ngayThongBao || '—'}</td>
                        <td className="mono">{g.sign} / {g.invoiceNo}</td>
                        <td>{g.lhdclQuan || '—'}</td>
                        <td>{g.remark || '—'}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>

          {/* 5B. Lập Hóa đơn Điều chỉnh / Thay thế */}
          <div className="card" style={{ marginBottom: 0 }}>
            <div className="section-h" style={{ marginTop: 0 }}>
              <span>B. Lập Hóa đơn Điều chỉnh / Thay thế cho {i.symbol}-{i.no || i.id}</span>
              <div className="row">
                <button
                  type="button"
                  className={`btn xs ${ssMode === 'INVOICEADJ' ? '' : 'ghost'}`}
                  onClick={() => {
                    setSsMode('INVOICEADJ')
                    setSsForm(f => ({ ...f, deleteReason: `Điều chỉnh cho hóa đơn ${i.symbol}-${i.no || i.id}` }))
                  }}
                >
                  HĐ Điều chỉnh (INVOICEADJ)
                </button>
                <button
                  type="button"
                  className={`btn xs ${ssMode === 'INVOICEREPLACE' ? '' : 'ghost'}`}
                  onClick={() => {
                    setSsMode('INVOICEREPLACE')
                    setSsForm(f => ({ ...f, deleteReason: `Thay thế cho hóa đơn ${i.symbol}-${i.no || i.id}` }))
                  }}
                >
                  HĐ Thay thế (INVOICEREPLACE)
                </button>
              </div>
            </div>
            <form onSubmit={handleSubmitSs}>
              <div className="form-grid">
                {ssMode === 'INVOICEADJ' && (
                  <div>
                    <label>Tính chất điều chỉnh</label>
                    <select value={ssForm.invoiceAdjType} onChange={e => setSsForm({ ...ssForm, invoiceAdjType: e.target.value })}>
                      <option value="ADJINCREASE">Điều chỉnh tăng</option>
                      <option value="ADJDESCREASE">Điều chỉnh giảm</option>
                      <option value="ADJ_INFO">Điều chỉnh thông tin</option>
                    </select>
                  </div>
                )}
                <div><label>Hóa đơn gốc</label><input value={i.invoiceCode || i.tctCode || `#${i.id}`} readOnly /></div>
                <div><label>Tên người mua</label><input value={ssForm.buyerName} onChange={e => setSsForm({ ...ssForm, buyerName: e.target.value })} required /></div>
                <div><label>MST người mua</label><input value={ssForm.buyerMst} onChange={e => setSsForm({ ...ssForm, buyerMst: e.target.value })} /></div>
                <div style={{ gridColumn: '1 / -1' }}><label>Lý do / Biên bản thỏa thuận *</label><input value={ssForm.deleteReason} onChange={e => setSsForm({ ...ssForm, deleteReason: e.target.value })} required /></div>
              </div>
              <div className="table-wrap" data-no-row-detail="true" style={{ marginBottom: 12 }}>
                <table className="lines-tbl">
                  <thead><tr><th>Tên hàng hóa / dịch vụ</th><th style={{ width: 85 }}>SL</th><th style={{ width: 135 }}>Đơn giá</th><th style={{ width: 95 }}>Thuế suất</th></tr></thead>
                  <tbody>
                    {ssLines.map((l, idx) => (
                      <tr key={idx}>
                        <td><input value={l.specName} onChange={e => setSsLines(prev => prev.map((x, k) => k === idx ? { ...x, specName: e.target.value } : x))} required /></td>
                        <td><input type="number" step="any" value={l.qty} onChange={e => setSsLines(prev => prev.map((x, k) => k === idx ? { ...x, qty: e.target.value } : x))} /></td>
                        <td><input type="number" step="any" value={l.unitPrice} onChange={e => setSsLines(prev => prev.map((x, k) => k === idx ? { ...x, unitPrice: e.target.value } : x))} /></td>
                        <td>
                          <select value={l.vatRateCode} onChange={e => setSsLines(prev => prev.map((x, k) => k === idx ? { ...x, vatRateCode: e.target.value } : x))}>
                            {VAT_OPTIONS.map(v => <option key={v.code} value={v.code}>{v.label}</option>)}
                          </select>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
              <button type="submit" className="btn warning sm" disabled={busy}>
                {busy ? 'Đang tạo...' : (ssMode === 'INVOICEADJ' ? 'Tạo Hóa đơn Điều chỉnh' : 'Tạo Hóa đơn Thay thế')}
              </button>
            </form>
          </div>

          {/* 5C. Gửi lại Email Hóa đơn & Nhật ký SendMailTemplateLog */}
          <div className="card" style={{ marginBottom: 0 }}>
            <div className="section-h" style={{ marginTop: 0 }}>C. Gửi lại Email Hóa đơn &amp; Nhật ký gửi (SendMailTemplateLog)</div>
            <form onSubmit={handleSendEmail}>
              <div className="form-grid">
                <div><label>Email người nhận *</label><input type="email" value={mailForm.recipientEmail} onChange={e => setMailForm({ ...mailForm, recipientEmail: e.target.value })} required placeholder="ketoan@khachhang.vn" /></div>
                <div><label>Tên đơn vị nhận</label><input value={mailForm.companyName} onChange={e => setMailForm({ ...mailForm, companyName: e.target.value })} /></div>
                <div><label>Mã tra cứu CQT</label><input value={i.tctCode || i.invoiceCode || ''} readOnly /></div>
              </div>
              <button type="submit" className="btn success sm" disabled={busy}>{busy ? 'Đang gửi...' : 'Gửi Email hóa đơn ngay'}</button>
            </form>

            <div className="table-wrap" data-no-row-detail="true" style={{ marginTop: 14 }}>
              <table>
                <thead><tr><th>Mã Log</th><th>Người nhận</th><th>Tiêu đề</th><th>Số HĐ</th><th>Trạng thái</th><th>Thời điểm gửi</th></tr></thead>
                <tbody>
                  {mailLogs.length === 0 && <tr><td colSpan={6} className="center muted" style={{ padding: 14 }}>Chưa có lịch sử gửi email cho hóa đơn này.</td></tr>}
                  {mailLogs.map(m => (
                    <tr key={m.id || m.mailLogCode}>
                      <td className="mono">{m.mailLogCode}</td>
                      <td>{m.recipientEmail}</td>
                      <td>{m.subject}</td>
                      <td className="mono">{m.invoiceSymbol || ''} {m.invoiceNo || '—'}</td>
                      <td><StatusBadge value={m.status} /></td>
                      <td className="tnum">{m.sentAt || fmtDateTime(m.createdAt)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        </div>
      )}

      {/* TAB 6: Bản thể hiện A4 */}
      {activeTab === 'a4' && (
        <div className="card">
          <div className="section-h no-print" style={{ marginTop: 0 }}>
            <span>Bản thể hiện Hóa đơn Điện tử chuẩn Thông tư 78/2021 (Khổ A4)</span>
            <div className="row">
              <button type="button" className="btn sm" onClick={handleOpenA4Pdf}>
                <Icon name="printer" size={14} /> Xem &amp; In PDF A4
              </button>
              <button type="button" className="btn ghost sm" onClick={() => window.print()}>
                In trực tiếp (Browser Print)
              </button>
            </div>
          </div>

          <div className="print-sheet">
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', borderBottom: '2px solid #1e3a8a', paddingBottom: 12, marginBottom: 14, gap: 12, flexWrap: 'wrap' }}>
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

            <div className="table-wrap" data-no-row-detail="true" style={{ marginBottom: 14 }}>
              <table>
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
            </div>

            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-end', gap: 16, flexWrap: 'wrap' }}>
              <div>
                <div>Tổng tiền hàng chưa thuế: <b>{fmtMoney(tax.totalWithoutTax ?? i.amount)}</b></div>
                <div>Tổng tiền thuế GTGT: <b>{fmtMoney(tax.totalTax ?? i.vat)}</b></div>
                <div style={{ fontSize: 15 }}>Tổng cộng thanh toán: <b style={{ color: '#1d4ed8' }}>{fmtMoney(tax.totalPayment ?? i.total)}</b></div>
                {data.amountInWords && <div>Số tiền viết bằng chữ: <i><b>{data.amountInWords}</b></i></div>}
              </div>
              <div className="print-stamp">
                <div><b>Chữ ký số hợp lệ</b></div>
                <div>Ký bởi: {i.nnt}</div>
                <div>Tổ chức CA: {activeCert?.caOrg || data.seller?.caOrg || 'Chứng thư số Doanh nghiệp'}</div>
                <div>Số serial CKS: <span className="mono">{i.serialNumberCa || activeCert?.caNumber || 'Chưa gắn CKS'}</span></div>
                <div>Ngày ký: {i.signedDate ? fmtDateTime(i.signedDate) : fmtDate(i.issuedDate)}</div>
              </div>
            </div>
          </div>
        </div>
      )}

      {pickerRowIdx !== null && (
        <PopupPickerModal
          type="productId"
          onClose={() => setPickerRowIdx(null)}
          onSelect={(row) => {
            setDraftLines(prev => prev.map((x, k) => k === pickerRowIdx ? {
              ...x,
              productId: getPropCI(row, 'productId') || '',
              specCode: getPropCI(row, 'specCode') || '',
              specName: getPropCI(row, 'msSpecName') || '',
              unitName: getPropCI(row, 'mspUnitName') || 'Chiếc',
            } : x))
            setPickerRowIdx(null)
          }}
        />
      )}
    </div>
  )
}
