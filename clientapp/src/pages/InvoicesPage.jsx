/**
 * InvoicesPage.jsx — Quản lý Hóa đơn Điện tử Đa dòng (1VAT / NVAT).
 * Quy trình end-to-end: Lập HĐ -> Sửa nháp -> Cấp số -> Chọn CKS Mst_OrgCKS & Ký số ->
 * Truyền TCT (202) -> Xem trước bản thể hiện A4 -> Tải XML/PDF -> Tra cứu TT78 -> Điều chỉnh / Thay thế / 04/SS-HĐĐT / Gửi lại Email.
 */
import React, { useEffect, useState } from 'react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import { api, buildTableExportPayload, downloadCsvRows, fmtDate, fmtDateTime, fmtMoney, ISTATUS, todayIso } from '../api'
import { Icon, WorkflowStepper } from '../components/EnterprisePrimitives'
import { Flash, Modal, Pager, PickerField, PopupPickerModal, StatusBadge, getPropCI } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/index.js'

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
  const [searchParams, setSearchParams] = useSearchParams()
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [filter, setFilter] = useState({ q: '', mst: '', customerMst: '', sign: '', status: '', page: 1, pageSize: 12 })
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)
  const [createMode, setCreateMode] = useState(null)
  const [xmlInspectId, setXmlInspectId] = useState(null)
  const [openId, setOpenId] = useState(() => {
    const qid = Number(searchParams.get('id'))
    return qid > 0 ? qid : null
  })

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

  useEffect(() => {
    const qid = Number(searchParams.get('id'))
    if (qid > 0) setOpenId(qid)
  }, [searchParams])

  const closeDetail = () => {
    setOpenId(null)
    if (searchParams.has('id')) {
      searchParams.delete('id')
      setSearchParams(searchParams, { replace: true })
    }
  }

  const buildInvoicesExport = (list = rows, fileName = 'minitvan-hoa-don-dien-tu') => buildTableExportPayload(
    'Danh sách Hóa đơn Điện tử MiniTVAN',
    list,
    [
      { label: 'Mẫu / Ký hiệu', format: r => `${r.formNo || '1'} / ${r.symbol || ''}` },
      { key: 'no', label: 'Số HĐ' },
      { label: 'Ngày lập', format: r => fmtDate(r.issuedDate) },
      { key: 'nntMst', label: 'MST Người bán' },
      { key: 'buyerName', label: 'Người mua' },
      { key: 'buyerMst', label: 'MST Người mua' },
      { key: 'amount', label: 'Tiền hàng' },
      { key: 'vat', label: 'Thuế VAT' },
      { key: 'total', label: 'Tổng thanh toán' },
      { key: 'tctCode', label: 'Mã CQT' },
      { label: 'Trạng thái', format: r => r.statusText || ISTATUS[r.status] || String(r.status ?? '') },
    ],
    filter.mst ? `MST lọc: ${filter.mst}` : 'Toàn bộ hóa đơn điện tử',
    fileName
  )

  useVinaPageExport({
    label: 'Hóa đơn Điện tử (1VAT / NVAT)',
    onExcel: () => api.exportTableExcel(buildInvoicesExport()).catch(e => flash(false, e.message)),
    onPdf: () => api.exportTablePdf(buildInvoicesExport(), { inline: true }).catch(e => flash(false, e.message)),
  }, [rows, filter.mst])

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h2 className="card-title">Quản lý Hóa đơn Điện tử</h2>
            <div className="muted">Lập hóa đơn đa dòng tự tính thuế suất · Chọn CKS thực từ hồ sơ NNT · Ký số, phát hành CQT &amp; xử lý sai sót TT78</div>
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
                <tr key={i.id} className="clickable" onClick={() => setOpenId(i.id)} onDoubleClick={() => setOpenId(i.id)} title="Nhấp đúp để xem chi tiết">
                  <td className="mono">{i.formNo || '1'} / <b>{i.symbol}</b></td>
                  <td className="mono"><b>{i.no || '—'}</b></td>
                  <td className="tnum">{fmtDate(i.issuedDate)}</td>
                  <td className="mono">{i.nntMst || '—'}</td>
                  <td>
                    <div><b>{i.buyerName}</b></div>
                    {i.buyerMst && <div className="muted mono" style={{ fontSize: 11.5 }}>MST: {i.buyerMst}</div>}
                  </td>
                  <td className="right tnum">{fmtMoney(i.amount)}</td>
                  <td className="right tnum">{fmtMoney(i.vat)}</td>
                  <td className="right tnum"><b>{fmtMoney(i.total)}</b></td>
                  <td className="mono">{i.tctCode || '—'}</td>
                  <td><StatusBadge value={i.status} textOverride={i.statusText} cssOverride={i.statusCss} /></td>
                  <td>
                    <div className="row" onClick={e => e.stopPropagation()} style={{ flexWrap: 'nowrap' }}>
                      <button type="button" className="btn ghost xs" onClick={() => setOpenId(i.id)}>Chi tiết / Xử lý</button>
                      <button
                        type="button"
                        className="btn ghost xs"
                        title="Xuất dòng hóa đơn sang Excel (.xlsx)"
                        onClick={() => api.exportTableExcel(buildInvoicesExport([i], `minitvan-hd-${i.symbol || 'hd'}-${i.no || i.id}`)).catch(err => flash(false, err.message))}
                      >
                        .xlsx
                      </button>
                      <button
                        type="button"
                        className="btn ghost xs"
                        title="In / Tải PDF hóa đơn"
                        onClick={() => api.invoicePdfOpen(i.id, `hoa-don-${i.symbol}-${i.no || i.id}.pdf`).catch(err => flash(false, err.message))}
                      >
                        .pdf
                      </button>
                      <button
                        type="button"
                        className="btn ghost xs"
                        title="Xem XML & Kiểm tra tiêu chí TT78"
                        onClick={() => setXmlInspectId(i.id)}
                      >
                        Xem XML / Kiểm tra TT78
                      </button>
                    </div>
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
          onClose={closeDetail}
          onOpenInvoice={(nextId) => setOpenId(nextId)}
          onChanged={(text) => { if (text) flash(true, text); load(filter) }}
        />
      )}

      {xmlInspectId && (
        <InvoiceXmlTt78Modal
          invoiceId={xmlInspectId}
          onClose={() => setXmlInspectId(null)}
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
  const [nnts, setNnts] = useState([])
  const [cksList, setCksList] = useState([])
  const [selectedCa, setSelectedCa] = useState('')
  const [lines, setLines] = useState([emptyLine()])
  const [pickerRowIdx, setPickerRowIdx] = useState(null)
  const [apiCalc, setApiCalc] = useState(null)
  const [saving, setSaving] = useState(false)
  const [err, setErr] = useState('')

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
      const reg = list.find(n => n.regStatus === 2) || list[0]
      if (reg) {
        setForm(f => ({ ...f, sellerMst: reg.mst, sellerName: reg.name }))
        loadCksForNnt(reg)
      }
    }).catch(ex => setErr(ex?.message || 'Không tải được danh sách NNT.'))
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
    }).catch(ex => setErr(ex?.message || 'Không tải được danh sách mẫu hóa đơn.'))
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
        const prov = await api.invoiceProvideNo(createdId)
        if (!prov?.ok && prov?.error) throw new Error(prov.error)
        const signed = await api.invoiceSign(createdId, {
          signedDate: todayIso(),
          serialNumberCa: selectedCa.trim() || undefined,
        })
        onSaved(`${saved.msg} — ${signed.msg}`, createdId)
      } else {
        onSaved(saved.msg || 'Đã lập hóa đơn thành công!', createdId)
      }
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal
      title="Lập Hóa đơn Điện tử Đa dòng (NVAT / 1VAT)"
      size="xl"
      onClose={onClose}
      footer={
        <>
          <span className="muted" style={{ marginRight: 'auto' }}>
            Tiền hàng: <b>{fmtMoney(totals.amount)}</b> · VAT: <b>{fmtMoney(totals.vat)}</b> · Tổng thanh toán: <b style={{ color: 'var(--primary)' }}>{fmtMoney(grandTotal)}</b>
          </span>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="button" className="btn ghost" onClick={runPreviewCalc} disabled={saving}>Kiểm tra tính thuế</button>
          <button type="button" className="btn warning" onClick={() => saveInvoice(false)} disabled={saving}>
            {saving ? 'Đang lưu...' : 'Lưu Nháp'}
          </button>
          <button type="button" className="btn success" onClick={() => saveInvoice(true)} disabled={saving}>
            {saving ? 'Đang xử lý...' : 'Lưu, Ký CKS & Gửi CQT'}
          </button>
        </>
      }
    >
      {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}

      <div className="section-h">1. Đơn vị phát hành, Mẫu hóa đơn &amp; Chứng thư số (CKS)</div>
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
            setForm(f => ({
              ...f,
              sellerMst: mst,
              sellerName: getPropCI(row, 'name') || f.sellerName,
            }))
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
                  {c.caOrg || 'Tổ chức CA'} · {c.caNumber} {c.flagActive === '1' ? '(Đang hiệu lực)' : '(Ngưng)'}
                </option>
              ))}
            </select>
          ) : (
            <input value={selectedCa} onChange={e => setSelectedCa(e.target.value)} placeholder="Tự động lấy từ hồ sơ NNT hoặc nhập Serial CA" />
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
          <label>Mẫu số / Ký hiệu</label>
          <div style={{ display: 'flex', gap: 6 }}>
            <input style={{ width: 64 }} value={form.formNo} onChange={e => setForm(f => ({ ...f, formNo: e.target.value }))} />
            <input value={form.symbol} onChange={e => setForm(f => ({ ...f, symbol: e.target.value }))} />
          </div>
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

function InvoiceDetailModal({ id, onClose, onOpenInvoice, onChanged }) {
  const nav = useNavigate()
  const [data, setData] = useState(null)
  const [cksList, setCksList] = useState([])
  const [selectedCa, setSelectedCa] = useState('')
  const [signedDate, setSignedDate] = useState(todayIso())
  const [msg, setMsg] = useState(null)
  const [busy, setBusy] = useState(false)
  const [viewMode, setViewMode] = useState('detail') // 'detail' | 'print'
  const [subModal, setSubModal] = useState(null) // null | 'edit' | 'adj' | 'replace' | '04ss' | 'email'

  const load = async () => {
    try {
      const r = await api.invoiceView(id)
      setData(r)
      if (r?.invoice?.nntId) {
        try {
          const cksRes = await api.nntCksList(r.invoice.nntId)
          const list = cksRes.items || []
          setCksList(list)
          const active = list.find(c => c.flagActive === '1') || list[0]
          setSelectedCa(prev => prev || r.invoice.serialNumberCa || active?.caNumber || r.seller?.caNumber || '')
        } catch {
          setCksList([])
        }
      }
    } catch (e) {
      setMsg({ ok: false, text: e.message })
    }
  }
  useEffect(() => { setSubModal(null); setViewMode('detail'); load() }, [id])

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

  const activeCert = cksList.find(c => c.caNumber === (i.serialNumberCa || selectedCa)) || cksList[0]

  return (
    <Modal
      title={`Hóa đơn ${i.symbol} · Số ${i.no || 'Chưa cấp'} (${i.invoiceCode || '#' + i.id})`}
      size="xl"
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn ghost sm" onClick={() => setViewMode(m => m === 'print' ? 'detail' : 'print')}>
            <Icon name="printer" size={14} /> {viewMode === 'print' ? 'Thông tin nghiệp vụ' : 'Xem bản thể hiện A4'}
          </button>
          {viewMode === 'print' && (
            <button type="button" className="btn sm" onClick={() => window.print()}>
              <Icon name="printer" size={14} /> In A4
            </button>
          )}
          <a className="btn ghost sm" href={`/api/v1/invoices/${i.id}/xml`} target="_blank" rel="noreferrer">Tải XML</a>
          <a className="btn ghost sm" href={`/api/v1/invoices/${i.id}/pdf`} target="_blank" rel="noreferrer">Tải PDF</a>
          <button type="button" className="btn ghost sm" onClick={() => { onClose(); nav(`/legal-docs?type=bien-ban-dieu-chinh&invoiceId=${i.id}`) }}>
            Biên bản ĐC / Hủy / TT
          </button>
          {i.tctCode && (
            <button type="button" className="btn ghost sm" onClick={() => { onClose(); nav(`/lookup?code=${encodeURIComponent(i.tctCode)}`) }}>
              <Icon name="qr" size={14} /> Tra cứu CQT
            </button>
          )}
          {i.status === 0 && !i.isLocked && (
            <button type="button" className="btn ghost sm" onClick={() => setSubModal('edit')}>Sửa nháp</button>
          )}
          {(i.status === 0 || i.status === 3) && (
            <>
              <button type="button" className="btn gray sm" disabled={busy} onClick={() => act(() => api.invoiceProvideNo(i.id), 'Cấp số HĐ')}>Cấp số HĐ</button>
              <button type="button" className="btn warning sm" disabled={busy} onClick={() => act(() => api.invoiceSign(i.id, { signedDate, serialNumberCa: selectedCa.trim() || undefined }), 'Ký CKS & Phát hành CQT')}>
                Ký CKS &amp; Phát hành
              </button>
              <button type="button" className="btn success sm" disabled={busy} onClick={() => act(() => api.invoiceTransmit(i.id), 'Truyền TCT')}>Gửi TCT</button>
            </>
          )}
          {i.status === 2 && (
            <>
              <button type="button" className="btn ghost sm" disabled={busy} onClick={() => setSubModal('adj')}>Lập HĐ Điều chỉnh</button>
              <button type="button" className="btn ghost sm" disabled={busy} onClick={() => setSubModal('replace')}>Lập HĐ Thay thế</button>
              <button type="button" className="btn ghost sm" disabled={busy} onClick={() => setSubModal('04ss')}>TB 04/SS-HĐĐT</button>
              <button type="button" className="btn ghost sm" disabled={busy} onClick={() => setSubModal('email')}>Gửi lại Email</button>
              <button type="button" className="btn ghost sm" disabled={busy} onClick={() => act(() => api.invoiceCopy(i.id), 'Nhân bản HĐ')}>Nhân bản</button>
              <button type="button" className="btn danger sm" disabled={busy} onClick={() => act(() => api.invoiceCancel(i.id), 'Hủy HĐ')}>Hủy HĐ</button>
            </>
          )}
          {i.status === 3 && (
            <button type="button" className="btn ghost sm" disabled={busy} onClick={() => setSubModal('04ss')}>TB 04/SS-HĐĐT</button>
          )}
          <button type="button" className="btn gray sm" onClick={onClose}>Đóng</button>
        </>
      }
    >
      <div className="no-print">
        <Flash msg={msg} onClose={() => setMsg(null)} />
        <WorkflowStepper steps={['Nháp', 'Cấp số', 'Ký CKS', 'Gửi TCT', 'Cấp mã 202']} currentIdx={stepIdx} />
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
              <div><b>Chữ ký số hợp lệ</b></div>
              <div>Ký bởi: {i.nnt}</div>
              <div>Tổ chức CA: {activeCert?.caOrg || data.seller?.caOrg || 'Chứng thư số Doanh nghiệp'}</div>
              <div>Số serial CKS: <span className="mono">{i.serialNumberCa || activeCert?.caNumber || 'Chưa gắn CKS'}</span></div>
              <div>Ngày ký: {i.signedDate ? fmtDateTime(i.signedDate) : fmtDate(i.issuedDate)}</div>
            </div>
          </div>
        </div>
      ) : (
        <>
          <div className="row" style={{ marginBottom: 12, flexWrap: 'wrap' }}>
            <StatusBadge value={i.status} textOverride={i.statusText} cssOverride={i.statusCss} />
            {i.sourceInvoiceCode && i.sourceInvoiceCode !== 'INVOICEROOT' && (
              <span className="pill">{i.sourceInvoiceCode === 'INVOICEADJ' ? `HĐ Điều chỉnh (${i.invoiceAdjType})` : 'HĐ Thay thế'} · Gốc: {i.refNo || i.invoiceNoRoot}</span>
            )}
            {i.tctCode && <span className="pill mono">Mã CQT: {i.tctCode}</span>}
            {i.serialNumberCa && <span className="pill mono">Serial CKS: {i.serialNumberCa}</span>}
            {i.signedDate && <span className="pill">Ký lúc: {fmtDateTime(i.signedDate)}</span>}
          </div>

          {(i.status === 0 || i.status === 3) && (
            <div className="filter-bar" style={{ marginBottom: 14 }}>
              <div className="f-item" style={{ flex: 2, minWidth: 260 }}>
                <label>Chọn Chứng thư số ký điện tử (CKS của {i.nntMst})</label>
                {cksList.length > 0 ? (
                  <select value={selectedCa} onChange={e => setSelectedCa(e.target.value)}>
                    {cksList.map(c => (
                      <option key={c.id} value={c.caNumber}>
                        {c.caOrg || 'Tổ chức CA'} · {c.caNumber} ({c.caEffDTimeUtcStart?.slice(0, 10) || '—'} → {c.caEffDTimeUtcEnd?.slice(0, 10) || '—'})
                      </option>
                    ))}
                  </select>
                ) : (
                  <input value={selectedCa} onChange={e => setSelectedCa(e.target.value)} placeholder="Serial chứng thư số (lấy từ hồ sơ NNT nếu bỏ trống)" />
                )}
              </div>
              <div className="f-item" style={{ maxWidth: 170 }}>
                <label>Ngày ký điện tử</label>
                <input type="date" value={signedDate} onChange={e => setSignedDate(e.target.value)} />
              </div>
            </div>
          )}

          <div style={{ display: 'flex', gap: 16, alignItems: 'flex-start', flexWrap: 'wrap' }}>
            <div className="dl" style={{ flex: 1, minWidth: 320 }}>
              <div className="dl-item"><span className="k">Người bán (NNT)</span><span className="v">{i.nnt} · MST {i.nntMst}</span></div>
              <div className="dl-item"><span className="k">Người mua</span><span className="v">{i.buyerName} {i.buyerMst ? `· MST ${i.buyerMst}` : ''}</span></div>
              <div className="dl-item"><span className="k">Địa chỉ người mua</span><span className="v">{i.buyerAddress || '—'}</span></div>
              <div className="dl-item"><span className="k">Email / Hình thức TT</span><span className="v">{i.emailSend || '—'} · {i.paymentMethodCode || 'TMCK'}</span></div>
              <div className="dl-item"><span className="k">Tiền hàng chưa VAT</span><span className="v tnum">{fmtMoney(tax.totalWithoutTax ?? i.amount)}</span></div>
              <div className="dl-item"><span className="k">Tổng thuế GTGT</span><span className="v tnum">{fmtMoney(tax.totalTax ?? i.vat)}</span></div>
              <div className="dl-item"><span className="k">Tổng thanh toán</span><span className="v tnum" style={{ color: 'var(--brand)' }}>{fmtMoney(tax.totalPayment ?? i.total)}</span></div>
              <div className="dl-item"><span className="k">Ngày lập</span><span className="v tnum">{fmtDate(i.issuedDate)}</span></div>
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
                    <td className="center tnum">{d.stt || idx + 1}</td>
                    <td><span className="pill">{d.invoiceDtlType}</span></td>
                    <td><b>{d.specName}</b> {d.specCode ? <span className="muted mono">({d.specCode})</span> : ''}</td>
                    <td>{d.unitName || '—'}</td>
                    <td className="right tnum">{d.qty}</td>
                    <td className="right tnum">{fmtMoney(d.unitPrice)}</td>
                    <td className="right tnum">{fmtMoney(d.valInvoice)}</td>
                    <td>{d.vatDesc || d.vatRateCode}</td>
                    <td className="right tnum">{fmtMoney(d.valTax)}</td>
                    <td className="right tnum"><b>{fmtMoney(d.valAfterTax)}</b></td>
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
                    <td className="tnum">{fmtDateTime(m.createdAt)}</td>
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

      {subModal === 'edit' && (
        <InvoiceEditDraftModal
          invoice={i}
          onClose={() => setSubModal(null)}
          onSaved={async (text) => { setSubModal(null); setMsg({ ok: true, text }); await load(); onChanged(text) }}
        />
      )}

      {(subModal === 'adj' || subModal === 'replace') && (
        <InvoiceSsModal
          mode={subModal === 'adj' ? 'INVOICEADJ' : 'INVOICEREPLACE'}
          sourceInvoice={i}
          sourceDetails={details}
          onClose={() => setSubModal(null)}
          onSaved={(text, newId) => {
            setSubModal(null)
            onChanged(text)
            if (newId) onOpenInvoice(newId)
          }}
        />
      )}

      {subModal === '04ss' && (
        <ErrorNotice04Modal
          invoice={i}
          onClose={() => setSubModal(null)}
          onSaved={(text) => { setSubModal(null); setMsg({ ok: true, text }); onChanged(text) }}
        />
      )}

      {subModal === 'email' && (
        <ResendEmailModal
          invoice={i}
          onClose={() => setSubModal(null)}
          onSent={(text) => { setSubModal(null); setMsg({ ok: true, text }); onChanged(text) }}
        />
      )}
    </Modal>
  )
}

function InvoiceEditDraftModal({ invoice, onClose, onSaved }) {
  const [f, setF] = useState({
    buyerName: invoice.buyerName || '',
    buyerMst: invoice.buyerMst || '',
    buyerAddress: invoice.buyerAddress || '',
    emailSend: invoice.emailSend || invoice.customerNntEmail || '',
    paymentMethodCode: invoice.paymentMethodCode || 'TMCK',
    remark: invoice.remark || '',
  })
  const [saving, setSaving] = useState(false)
  const [err, setErr] = useState('')

  const submit = async (e) => {
    e.preventDefault()
    if (!f.buyerName.trim()) return setErr('Tên người mua không được để trống.')
    setSaving(true); setErr('')
    try {
      const r = await api.invoiceUpdatePartial(invoice.id, f)
      onSaved(r.msg || 'Đã cập nhật thông tin hóa đơn nháp.')
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal
      title={`Sửa thông tin Hóa đơn nháp ${invoice.symbol}-${invoice.no || 'Chưa cấp'}`}
      top
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray sm" onClick={onClose}>Hủy</button>
          <button type="submit" form="edit-draft-form" className="btn sm" disabled={saving}>{saving ? 'Đang lưu...' : 'Lưu cập nhật'}</button>
        </>
      }
    >
      <form id="edit-draft-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
        <div className="form-grid">
          <div><label>Tên người mua *</label><input value={f.buyerName} onChange={e => setF({ ...f, buyerName: e.target.value })} required /></div>
          <div><label>MST người mua</label><input value={f.buyerMst} onChange={e => setF({ ...f, buyerMst: e.target.value })} /></div>
          <div><label>Địa chỉ</label><input value={f.buyerAddress} onChange={e => setF({ ...f, buyerAddress: e.target.value })} /></div>
          <div><label>Email nhận HĐ</label><input value={f.emailSend} onChange={e => setF({ ...f, emailSend: e.target.value })} /></div>
          <div>
            <label>Hình thức TT</label>
            <select value={f.paymentMethodCode} onChange={e => setF({ ...f, paymentMethodCode: e.target.value })}>
              <option value="TMCK">TM/CK</option>
              <option value="TM">Tiền mặt</option>
              <option value="CK">Chuyển khoản</option>
            </select>
          </div>
          <div><label>Ghi chú</label><input value={f.remark} onChange={e => setF({ ...f, remark: e.target.value })} /></div>
        </div>
      </form>
    </Modal>
  )
}

function InvoiceSsModal({ mode, sourceInvoice, sourceDetails = [], onClose, onSaved }) {
  const isAdj = mode === 'INVOICEADJ'
  const [f, setF] = useState({
    invoiceAdjType: isAdj ? 'ADJINCREASE' : 'NORMAL',
    deleteReason: isAdj ? `Điều chỉnh cho hóa đơn ${sourceInvoice.symbol}-${sourceInvoice.no}` : `Thay thế cho hóa đơn ${sourceInvoice.symbol}-${sourceInvoice.no}`,
    buyerName: sourceInvoice.buyerName || '',
    buyerMst: sourceInvoice.buyerMst || '',
    buyerAddress: sourceInvoice.buyerAddress || '',
    emailSend: sourceInvoice.emailSend || sourceInvoice.customerNntEmail || '',
  })
  const [lines, setLines] = useState(() =>
    sourceDetails.length > 0
      ? sourceDetails.map(d => ({
          invoiceDtlType: d.invoiceDtlType || 'GOODS',
          specName: d.specName || '',
          unitName: d.unitName || 'Chiếc',
          qty: d.qty ?? 1,
          unitPrice: d.unitPrice ?? 0,
          vatRateCode: d.vatRateCode || 'VAT10',
          vatRate: d.vatRate ?? 10,
        }))
      : [{ invoiceDtlType: 'GOODS', specName: 'Điều chỉnh hàng hóa / dịch vụ', unitName: 'Gói', qty: 1, unitPrice: sourceInvoice.amount || 1000000, vatRateCode: 'VAT10', vatRate: sourceInvoice.vatRate ?? 10 }]
  )
  const [saving, setSaving] = useState(false)
  const [err, setErr] = useState('')

  const setLine = (idx, patch) => setLines(prev => prev.map((l, i) => i === idx ? { ...l, ...patch } : l))

  const submit = async (e) => {
    e.preventDefault()
    if (!f.deleteReason.trim()) return setErr('Vui lòng nhập lý do điều chỉnh / thay thế.')
    setSaving(true); setErr('')
    try {
      const payload = {
        nntId: sourceInvoice.nntId,
        invoiceType: sourceInvoice.invoiceType || '01GTKT',
        tInvoiceCode: sourceInvoice.tInvoiceCode || 'MAU_NVAT_001',
        formNo: sourceInvoice.formNo || '1',
        symbol: sourceInvoice.symbol || '1C26TAA',
        sourceInvoiceCode: mode,
        invoiceAdjType: isAdj ? f.invoiceAdjType : 'NORMAL',
        refNo: sourceInvoice.invoiceCode || sourceInvoice.tctCode,
        invoiceNoRoot: sourceInvoice.no,
        deleteReason: f.deleteReason.trim(),
        buyerName: f.buyerName.trim(),
        buyerMst: f.buyerMst.trim() || null,
        buyerAddress: f.buyerAddress.trim() || null,
        emailSend: f.emailSend.trim() || null,
        paymentMethodCode: sourceInvoice.paymentMethodCode || 'TMCK',
        currencyCode: sourceInvoice.currencyCode || 'VND',
        currencyRate: sourceInvoice.currencyRate || 1,
        details: lines.map(l => {
          const valInv = Math.round((Number(l.qty) || 0) * (Number(l.unitPrice) || 0))
          const vatOpt = VAT_OPTIONS.find(v => v.code === l.vatRateCode) || VAT_OPTIONS[0]
          const valTax = Math.round(valInv * vatOpt.rate / 100)
          return {
            invoiceDtlType: l.invoiceDtlType,
            specName: l.specName,
            unitName: l.unitName,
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
      onSaved(r.msg || 'Đã tạo hóa đơn xử lý sai sót thành công!', r.id)
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal
      title={`${isAdj ? 'Lập Hóa đơn Điều chỉnh' : 'Lập Hóa đơn Thay thế'} cho ${sourceInvoice.symbol}-${sourceInvoice.no}`}
      size="wide"
      top
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray sm" onClick={onClose}>Hủy</button>
          <button type="submit" form="inv-ss-form" className="btn sm" disabled={saving}>
            {saving ? 'Đang tạo...' : (isAdj ? 'Tạo HĐ Điều chỉnh' : 'Tạo HĐ Thay thế')}
          </button>
        </>
      }
    >
      <form id="inv-ss-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
        <div className="form-grid">
          {isAdj && (
            <div>
              <label>Tính chất điều chỉnh</label>
              <select value={f.invoiceAdjType} onChange={e => setF({ ...f, invoiceAdjType: e.target.value })}>
                <option value="ADJINCREASE">Điều chỉnh tăng</option>
                <option value="ADJDESCREASE">Điều chỉnh giảm</option>
                <option value="ADJ_INFO">Điều chỉnh thông tin</option>
              </select>
            </div>
          )}
          <div><label>Hóa đơn gốc (RefNo)</label><input value={sourceInvoice.invoiceCode || sourceInvoice.tctCode || ''} readOnly /></div>
          <div style={{ gridColumn: '1 / -1' }}><label>Lý do / Biên bản thỏa thuận *</label><input value={f.deleteReason} onChange={e => setF({ ...f, deleteReason: e.target.value })} required /></div>
          <div><label>Tên người mua</label><input value={f.buyerName} onChange={e => setF({ ...f, buyerName: e.target.value })} required /></div>
          <div><label>MST người mua</label><input value={f.buyerMst} onChange={e => setF({ ...f, buyerMst: e.target.value })} /></div>
        </div>
        <div className="table-wrap">
          <table className="lines-tbl">
            <thead><tr><th>Tên hàng hóa / dịch vụ</th><th style={{ width: 80 }}>SL</th><th style={{ width: 130 }}>Đơn giá</th><th style={{ width: 90 }}>Thuế suất</th></tr></thead>
            <tbody>
              {lines.map((l, idx) => (
                <tr key={idx}>
                  <td><input value={l.specName} onChange={e => setLine(idx, { specName: e.target.value })} required /></td>
                  <td><input type="number" step="any" value={l.qty} onChange={e => setLine(idx, { qty: e.target.value })} /></td>
                  <td><input type="number" step="any" value={l.unitPrice} onChange={e => setLine(idx, { unitPrice: e.target.value })} /></td>
                  <td>
                    <select value={l.vatRateCode} onChange={e => setLine(idx, { vatRateCode: e.target.value })}>
                      {VAT_OPTIONS.map(v => <option key={v.code} value={v.code}>{v.label}</option>)}
                    </select>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </form>
    </Modal>
  )
}

function ErrorNotice04Modal({ invoice, onClose, onSaved }) {
  const [f, setF] = useState({
    lhdclQuan: '4',
    soThongBao: `04SS-${Date.now().toString().slice(-6)}`,
    ngayThongBao: todayIso(),
    remark: `Giải trình sai sót hóa đơn ${invoice.symbol}-${invoice.no}`,
  })
  const [saving, setSaving] = useState(false)
  const [err, setErr] = useState('')

  const submit = async (e) => {
    e.preventDefault()
    setSaving(true); setErr('')
    try {
      const r = await api.create('/mst-guitonghop/invoice-gth', {
        mst: invoice.nntMst || '0101243150',
        lkdLieu: 'N',
        kdLieu: todayIso(),
        bslThu: '0',
        invoiceCode: invoice.invoiceCode || invoice.tctCode || `INV-${invoice.id}`,
        sign: invoice.symbol,
        formNo: invoice.formNo || '1',
        invoiceNo: invoice.no,
        invoiceDateUTC: (invoice.issuedDate || '').slice(0, 10),
        customerNNTBuyerName: invoice.buyerName,
        customerMST: invoice.buyerMst,
        totalValInvoice: invoice.amount || 0,
        totalValVAT: invoice.vat || 0,
        totalValPmt: invoice.total || 0,
        tThai: '1',
        lhdclQuan: f.lhdclQuan,
        soThongBao: f.soThongBao,
        ngayThongBao: f.ngayThongBao,
        remark: f.remark,
      })
      onSaved(r?.msg || `Đã lập Thông báo sai sót 04/SS-HĐĐT (${f.soThongBao}) thành công!`)
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal
      title={`Lập Thông báo Sai sót Mẫu 04/SS-HĐĐT — ${invoice.symbol}-${invoice.no}`}
      top
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray sm" onClick={onClose}>Hủy</button>
          <button type="submit" form="err04-form" className="btn sm" disabled={saving}>{saving ? 'Đang gửi...' : 'Lập & Gửi TB 04/SS'}</button>
        </>
      }
    >
      <form id="err04-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
        <div className="form-grid">
          <div><label>Số thông báo *</label><input value={f.soThongBao} onChange={e => setF({ ...f, soThongBao: e.target.value })} required /></div>
          <div><label>Ngày thông báo *</label><input type="date" value={f.ngayThongBao} onChange={e => setF({ ...f, ngayThongBao: e.target.value })} required /></div>
          <div>
            <label>Tính chất xử lý sai sót</label>
            <select value={f.lhdclQuan} onChange={e => setF({ ...f, lhdclQuan: e.target.value })}>
              <option value="1">1 — Hủy hóa đơn điện tử</option>
              <option value="2">2 — Điều chỉnh hóa đơn</option>
              <option value="3">3 — Thay thế hóa đơn</option>
              <option value="4">4 — Giải trình với Cơ quan Thuế</option>
            </select>
          </div>
          <div><label>Lý do / Diễn giải *</label><input value={f.remark} onChange={e => setF({ ...f, remark: e.target.value })} required /></div>
        </div>
      </form>
    </Modal>
  )
}

function ResendEmailModal({ invoice, onClose, onSent }) {
  const [f, setF] = useState({
    recipientEmail: invoice.emailSend || invoice.customerNntEmail || '',
    companyName: invoice.buyerName || '',
  })
  const [sending, setSending] = useState(false)
  const [err, setErr] = useState('')

  const submit = async (e) => {
    e.preventDefault()
    if (!f.recipientEmail.trim()) return setErr('Vui lòng nhập email người nhận.')
    setSending(true); setErr('')
    try {
      const r = await api.emailTemplateRender({
        templateCode: 'TPL_ISSUE_INVOICE',
        recipientEmail: f.recipientEmail.trim(),
        companyName: f.companyName.trim(),
        mst: invoice.nntMst || '0101243150',
        formNo: invoice.formNo || '1',
        symbol: invoice.symbol || '1C26TAA',
        invoiceNo: invoice.no || '',
        lookupCode: invoice.tctCode || invoice.invoiceCode || '',
        dispatchLog: true,
      })
      onSent(r.msg || `Đã gửi lại email hóa đơn tới ${f.recipientEmail}!`)
    } catch (ex) { setErr(ex.message) }
    finally { setSending(false) }
  }

  return (
    <Modal
      title={`Gửi lại Email Hóa đơn ${invoice.symbol}-${invoice.no}`}
      top
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn gray sm" onClick={onClose}>Hủy</button>
          <button type="submit" form="resend-mail-form" className="btn success sm" disabled={sending}>{sending ? 'Đang gửi...' : 'Gửi Email ngay'}</button>
        </>
      }
    >
      <form id="resend-mail-form" onSubmit={submit}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
        <div className="form-grid">
          <div><label>Email người nhận *</label><input type="email" value={f.recipientEmail} onChange={e => setF({ ...f, recipientEmail: e.target.value })} required placeholder="ketoan@khachhang.vn" /></div>
          <div><label>Tên đơn vị nhận</label><input value={f.companyName} onChange={e => setF({ ...f, companyName: e.target.value })} /></div>
          <div><label>Mã tra cứu CQT</label><input value={invoice.tctCode || invoice.invoiceCode || ''} readOnly /></div>
        </div>
      </form>
    </Modal>
  )
}

function InvoiceXmlTt78Modal({ invoiceId, onClose }) {
  const [data, setData] = useState(null)
  const [loading, setLoading] = useState(true)
  const [err, setErr] = useState('')
  const [copied, setCopied] = useState(false)
  const [downloading, setDownloading] = useState(false)
  const [pushingHilo, setPushingHilo] = useState(false)
  const [hiloMsg, setHiloMsg] = useState(null)

  useEffect(() => {
    let alive = true
    setLoading(true); setErr(''); setData(null); setHiloMsg(null)
    api.invoiceXmlInspect(invoiceId)
      .then(res => { if (alive) setData(res) })
      .catch(e => { if (alive) setErr(e.message) })
      .finally(() => { if (alive) setLoading(false) })
    return () => { alive = false }
  }, [invoiceId])

  const handlePushHilo = async () => {
    setPushingHilo(true); setErr(''); setHiloMsg(null)
    try {
      const r = await api.hiloPush({ invoiceId, messageType: '200' })
      setHiloMsg({ ok: true, text: r.msg || 'Đã đẩy Hilo CQT UAT thành công!' })
      const fresh = await api.invoiceXmlInspect(invoiceId)
      setData(fresh)
    } catch (e) {
      setErr(e.message)
    } finally {
      setPushingHilo(false)
    }
  }

  const handleCopy = async () => {
    if (!data?.xml) return
    try {
      await navigator.clipboard.writeText(data.xml)
      setCopied(true)
      setTimeout(() => setCopied(false), 2000)
    } catch {}
  }

  const handleDownloadXml = async () => {
    setDownloading(true); setErr('')
    try {
      await api.invoiceXmlDownload(invoiceId, data?.fileName || `invoice-${invoiceId}.xml`)
    } catch (e) {
      setErr(e.message)
    } finally {
      setDownloading(false)
    }
  }

  const statusMeta = (st) => {
    if (st === 'PASS') return { cls: 'success', text: 'Đạt' }
    if (st === 'WARN') return { cls: 'warning', text: 'Cảnh báo' }
    return { cls: 'danger', text: 'Chưa đạt' }
  }

  return (
    <Modal
      title={`Xem XML & Kiểm tra Thông tư 78 — ${data ? `${data.symbol} / ${data.no || '#' + invoiceId}` : '#' + invoiceId}`}
      size="xl"
      onClose={onClose}
      footer={
        <>
          <button type="button" className="btn ghost sm" disabled={!data?.xml} onClick={handleCopy}>
            {copied ? 'Đã sao chép XML' : 'Sao chép XML'}
          </button>
          <button type="button" className="btn ghost sm" disabled={loading || pushingHilo} onClick={handlePushHilo}>
            {pushingHilo ? 'Đang gửi Hilo...' : 'Đẩy Hilo CQT UAT'}
          </button>
          <button type="button" className="btn sm" disabled={loading || downloading} onClick={handleDownloadXml}>
            {downloading ? 'Đang tải...' : 'Tải XML (.xml)'}
          </button>
          <button type="button" className="btn gray sm" onClick={onClose}>Đóng</button>
        </>
      }
    >
      {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
      {hiloMsg && <Flash msg={hiloMsg} onClose={() => setHiloMsg(null)} />}
      {loading && <div className="muted" style={{ padding: 16 }}>Đang phân tích XML hóa đơn theo chuẩn TT78 2.1.0 &amp; XAdES-BES...</div>}
      {data && (
        <div style={{ display: 'flex', flexDirection: 'column', gap: 14 }}>
          <div className="row" style={{ justifyContent: 'space-between', background: '#f8fafc', padding: '10px 14px', borderRadius: 8, border: '1px solid var(--border)', flexWrap: 'wrap', gap: 8 }}>
            <div className="row" style={{ flexWrap: 'wrap', gap: 6 }}>
              <span className={`badge ${data.xmlWellFormed ? 'success' : 'danger'}`}>
                {data.xmlWellFormed ? `XML Hợp lệ · PBan ${data.pBanVersion || '2.1.0'}` : 'XML Lỗi cú pháp'}
              </span>
              <span className={`badge ${data.signatureValid ? 'success' : 'danger'}`}>
                {data.signatureValid ? 'XAdES-BES <Signature> Hợp lệ' : 'Chữ ký chưa xác thực'}
              </span>
              <span className="pill">
                Kiểm tra TT78 / Hilo: <b>{data.passedCount}/{data.totalChecks}</b> tiêu chí đạt
              </span>
              <span className="mono muted" style={{ fontSize: 12 }}>{data.fileName}</span>
            </div>
            <span className="mono" style={{ fontSize: 12 }}>Mã HĐ: <b>{data.invoiceCode}</b></span>
          </div>

          <div>
            <div style={{ fontWeight: 700, marginBottom: 6, fontSize: 13 }}>Checklist chuẩn dữ liệu XML Thông tư 78/2021/TT-BTC</div>
            <div className="table-wrap" style={{ maxHeight: 260, overflowY: 'auto' }}>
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
                  {(data.checklist || []).map(item => {
                    const meta = statusMeta(item.status)
                    return (
                      <tr key={item.code}>
                        <td><b>{item.label}</b></td>
                        <td className="mono" style={{ fontSize: 12 }}>{item.value || '—'}</td>
                        <td><span className={`badge ${meta.cls}`}>{meta.text}</span></td>
                        <td className="muted" style={{ fontSize: 12 }}>{item.detail}</td>
                      </tr>
                    )
                  })}
                </tbody>
              </table>
            </div>
          </div>

          <div>
            <div style={{ fontWeight: 700, marginBottom: 6, fontSize: 13 }}>Nội dung XML Thông điệp Truyền nhận (&lt;TDiep&gt;)</div>
            <pre
              className="mono"
              style={{
                margin: 0,
                padding: 12,
                background: '#0f172a',
                color: '#e2e8f0',
                borderRadius: 8,
                fontSize: 11.5,
                lineHeight: 1.5,
                maxHeight: 300,
                overflow: 'auto',
                whiteSpace: 'pre-wrap',
                wordBreak: 'break-word'
              }}
            >
              {data.xml}
            </pre>
          </div>
        </div>
      )}
    </Modal>
  )
}
