/**
 * LegalDocsPage.jsx — Kết xuất 4 mẫu Biên bản & Quyết định Pháp lý chuẩn TT78 / TT32 / NĐ123 / NĐ70
 * (/api/v1/legal-templates & /api/v1/legal-docs) dưới dạng PDF A4 Unicode (xem trước qua
 * window.__VINACORE_OPEN_PDF_PREVIEW__) & Word OpenXML (.docx).
 */
import React, { useEffect, useMemo, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { api, fmtMoney, qs } from '../api'
import { Icon } from '../components/EnterprisePrimitives'
import { Flash } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/index.js'

const DOC_TEMPLATES_FALLBACK = [
  {
    code: 'MauBienBanDieuChinhHoaDon',
    type: 'bien-ban-dieu-chinh',
    previewType: 'dieu-chinh',
    name: 'Biên bản điều chỉnh Hóa đơn điện tử',
    decreeRef: 'Nghị định 123/2020/NĐ-CP, Nghị định 70/2025/NĐ-CP & Thông tư 78/2021/TT-BTC',
    description: 'Lập biên bản thỏa thuận điều chỉnh sai sót thông tin / số tiền hóa đơn ĐT giữa Bên A & Bên B.',
    needsInvoice: true,
    hasBeforeAfter: true,
  },
  {
    code: 'MauBienBanHuyHoaDon',
    type: 'bien-ban-huy',
    previewType: 'huy',
    name: 'Biên bản thỏa thuận hủy Hóa đơn điện tử',
    decreeRef: 'Nghị định 123/2020/NĐ-CP, Thông tư 78/2021/TT-BTC & Thông tư 32/2025/TT-BTC',
    description: 'Xác nhận thu hồi & hủy bỏ hóa đơn viết sai, kèm bảng chi tiết hàng hóa và tổng tiền bằng chữ.',
    needsInvoice: true,
    hasBeforeAfter: false,
  },
  {
    code: 'MauBienBanThayTheHoaDon',
    type: 'bien-ban-thay-the',
    previewType: 'thay-the',
    name: 'Biên bản thay thế Hóa đơn điện tử',
    decreeRef: 'Nghị định 123/2020/NĐ-CP, Nghị định 70/2025/NĐ-CP & Thông tư 32/2025/TT-BTC',
    description: 'Đối chiếu cặp hóa đơn thu hồi & hóa đơn thay thế chuẩn Nghị định 123/2020 & Nghị định 70/2025.',
    needsInvoice: true,
    hasBeforeAfter: true,
  },
  {
    code: 'QDSuDungHDDT',
    type: 'quyet-dinh-su-dung-hddt',
    previewType: 'quyet-dinh',
    name: 'Quyết định áp dụng Hóa đơn điện tử',
    decreeRef: 'Nghị định 123/2020/NĐ-CP, Thông tư 78/2021/TT-BTC & Thông tư 32/2025/TT-BTC',
    description: 'Quyết định ban hành gồm 5 Điều về hạ tầng kỹ thuật, CKS, dải mẫu hóa đơn và hiệu lực áp dụng.',
    needsInvoice: false,
    hasBeforeAfter: false,
  },
]

const META_BY_CODE = Object.fromEntries(DOC_TEMPLATES_FALLBACK.map(t => [t.code, t]))

export default function LegalDocsPage() {
  const [searchParams] = useSearchParams()
  const initialType = searchParams.get('type') || ''
  const initialCode = searchParams.get('code') || ''
  const initialInvoiceId = searchParams.get('invoiceId') || ''

  const resolveInitialCode = () => {
    if (initialCode && META_BY_CODE[initialCode]) return initialCode
    const byType = DOC_TEMPLATES_FALLBACK.find(t => t.type === initialType)
    return byType ? byType.code : 'MauBienBanDieuChinhHoaDon'
  }

  const [templates, setTemplates] = useState(DOC_TEMPLATES_FALLBACK)
  const [selectedCode, setSelectedCode] = useState(resolveInitialCode)
  const [invoices, setInvoices] = useState([])
  const [nnts, setNnts] = useState([])
  const [invoiceId, setInvoiceId] = useState(initialInvoiceId)
  const [nntId, setNntId] = useState('')

  // Tham số tùy chỉnh trực tiếp cho 4 mẫu pháp lý (/api/v1/legal-templates/{code}/pdf|docx)
  const [sellerName, setSellerName] = useState('')
  const [sellerTaxCode, setSellerTaxCode] = useState('')
  const [buyerName, setBuyerName] = useState('')
  const [buyerTaxCode, setBuyerTaxCode] = useState('')
  const [invoiceSymbol, setInvoiceSymbol] = useState('')
  const [invoiceNo, setInvoiceNo] = useState('')
  const [invoiceDate, setInvoiceDate] = useState('')
  const [decisionNo, setDecisionNo] = useState('')
  const [reason, setReason] = useState('')
  const [beforeContent, setBeforeContent] = useState('')
  const [afterContent, setAfterContent] = useState('')
  const [repA, setRepA] = useState('')
  const [repB, setRepB] = useState('')
  const [regNo, setRegNo] = useState('')
  const [applyDate, setApplyDate] = useState('')
  const [formNo, setFormNo] = useState('')

  const [model, setModel] = useState(null)
  const [loading, setLoading] = useState(false)
  const [busyKey, setBusyKey] = useState('')
  const [msg, setMsg] = useState(null)

  const tpl = useMemo(() => {
    const found = templates.find(t => t.code === selectedCode) || templates[0]
    const fallback = META_BY_CODE[found?.code] || DOC_TEMPLATES_FALLBACK[0]
    return { ...fallback, ...found }
  }, [templates, selectedCode])

  useEffect(() => {
    let cancelled = false
    Promise.all([
      api.legalTemplatesList().catch(() => null),
      api.invoicesSearch({ page: 1, pageSize: 50 }).catch(() => ({ items: [] })),
      api.nnts('').catch(() => ({ items: [] })),
    ]).then(([tplRes, invRes, nntRes]) => {
      if (cancelled) return
      if (tplRes?.items?.length) {
        setTemplates(tplRes.items.map(it => ({ ...(META_BY_CODE[it.code] || {}), ...it })))
      }
      const invList = invRes.items || []
      const nntList = nntRes.items || []
      setInvoices(invList)
      setNnts(nntList)
      if (!initialInvoiceId && invList.length > 0) setInvoiceId(String(invList[0].id))
      if (nntList.length > 0) setNntId(String(nntList[0].id))
    })
    return () => { cancelled = true }
  }, [initialInvoiceId])

  const buildTemplateParams = (codeOverride = selectedCode) => {
    const meta = META_BY_CODE[codeOverride] || tpl
    return {
      invoiceId: meta.needsInvoice && invoiceId ? invoiceId : undefined,
      nntId: !meta.needsInvoice && nntId ? nntId : undefined,
      sellerName,
      sellerTaxCode,
      buyerName: meta.needsInvoice ? buyerName : undefined,
      buyerTaxCode: meta.needsInvoice ? buyerTaxCode : undefined,
      invoiceSymbol,
      invoiceNo: meta.needsInvoice ? invoiceNo : undefined,
      invoiceDate: meta.needsInvoice ? invoiceDate : undefined,
      decisionNo,
      reason: meta.needsInvoice ? reason : undefined,
      beforeContent: meta.hasBeforeAfter ? beforeContent : undefined,
      afterContent: meta.hasBeforeAfter ? afterContent : undefined,
      repA,
      repB: meta.needsInvoice ? repB : undefined,
      regNo: !meta.needsInvoice ? regNo : undefined,
      applyDate: !meta.needsInvoice ? applyDate : undefined,
      formNo,
    }
  }

  const loadPreview = async () => {
    if (tpl.needsInvoice && !invoiceId) return
    setLoading(true)
    try {
      const res = await api.legalDocPreview({
        type: tpl.previewType,
        invoiceId: tpl.needsInvoice ? invoiceId : undefined,
        nntId: !tpl.needsInvoice ? nntId : undefined,
        mst: !tpl.needsInvoice && sellerTaxCode ? sellerTaxCode : undefined,
        reason,
        beforeContent: tpl.hasBeforeAfter ? beforeContent : undefined,
        afterContent: tpl.hasBeforeAfter ? afterContent : undefined,
        repA,
        repB,
        regNo: !tpl.needsInvoice ? regNo : undefined,
        applyDate: !tpl.needsInvoice ? applyDate : undefined,
        formNo: !tpl.needsInvoice ? formNo : undefined,
        symbol: !tpl.needsInvoice ? invoiceSymbol : undefined,
      })
      setModel(res.model)
    } catch (e) {
      setMsg({ ok: false, text: e.message })
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => {
    if ((tpl.needsInvoice && invoiceId) || (!tpl.needsInvoice && (nntId || nnts.length === 0))) {
      loadPreview()
    }
  }, [selectedCode, invoiceId, nntId])

  const openOfficialPdfPreview = async (code = selectedCode, title = tpl.name) => {
    setBusyKey(`pdf:${code}`)
    setMsg(null)
    try {
      const params = buildTemplateParams(code)
      const url = `/api/v1/legal-templates/${encodeURIComponent(code)}/pdf${qs({ ...params, inline: 'true' })}`
      const res = await fetch(url, { credentials: 'same-origin' })
      if (!res.ok) {
        const text = await res.text()
        let errMsg = `Lỗi HTTP ${res.status}`
        try { errMsg = JSON.parse(text)?.error || errMsg } catch (err) { console.warn('[VinaCore]', err?.message || err); }
        throw new Error(errMsg)
      }
      const blob = await res.blob()
      const blobUrl = URL.createObjectURL(blob)
      const fileName = `${code}.pdf`
      if (typeof window !== 'undefined' && typeof window.__VINACORE_OPEN_PDF_PREVIEW__ === 'function') {
        window.__VINACORE_OPEN_PDF_PREVIEW__({
          url: blobUrl,
          title: `${title} (${code})`,
          fileName,
          revokeOnClose: true,
        })
      } else {
        window.open(blobUrl, '_blank', 'noopener,noreferrer')
        setTimeout(() => URL.revokeObjectURL(blobUrl), 60000)
      }
      setMsg({ ok: true, text: `Đang hiển thị xem trước PDF cho mẫu ${title}.` })
    } catch (e) {
      setMsg({ ok: false, text: e.message })
    } finally {
      setBusyKey('')
    }
  }

  const downloadOfficialDocx = async (code = selectedCode, title = tpl.name) => {
    setBusyKey(`docx:${code}`)
    setMsg(null)
    try {
      await api.legalTemplateDownloadDocx(code, buildTemplateParams(code))
      setMsg({ ok: true, text: `Đã tải bản Word (.docx) cho mẫu ${title}.` })
    } catch (e) {
      setMsg({ ok: false, text: e.message })
    } finally {
      setBusyKey('')
    }
  }

  useVinaPageExport({
    label: tpl.name,
    onExcel: () => {
      const payload = {
        title: model?.title || tpl.name,
        subtitle: model?.subtitle || tpl.code,
        fileName: model?.fileSlug || tpl.code,
        columns: ['Mục', 'Nội dung chi tiết'],
        rows: (model?.sections || []).flatMap(s => [
          [s.heading, ''],
          ...(s.lines || []).map((ln, idx) => [`${idx + 1}`, ln])
        ])
      }
      return api.exportTableExcel(payload).catch(e => setMsg({ ok: false, text: e.message }))
    },
    onPdf: () => openOfficialPdfPreview(selectedCode, tpl.name),
  }, [tpl, model, selectedCode, invoiceId, nntId, sellerName, sellerTaxCode, buyerName, buyerTaxCode, invoiceSymbol, invoiceNo, invoiceDate, decisionNo, reason, beforeContent, afterContent, repA, repB, regNo, applyDate, formNo])

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h2 className="card-title">4 Mẫu Văn bản Pháp lý TT78 / TT32 / NĐ123 / NĐ70 (PDF &amp; Word .docx)</h2>
            <div className="muted">
              Kết xuất trực tiếp PDF A4 Unicode (xem trước ngay trên trình duyệt) và bản Word OpenXML (.docx) chuẩn pháp lý từ dữ liệu Hóa đơn / NNT hoặc thông số tùy chỉnh
            </div>
          </div>
          <div className="row">
            <button
              type="button"
              className="btn ghost sm"
              disabled={busyKey === `pdf:${selectedCode}`}
              onClick={() => openOfficialPdfPreview(selectedCode, tpl.name)}
            >
              <Icon name="printer" size={14} /> {busyKey === `pdf:${selectedCode}` ? 'Đang tạo PDF...' : 'Xem trước PDF'}
            </button>
            <button
              type="button"
              className="btn sm"
              disabled={busyKey === `docx:${selectedCode}`}
              onClick={() => downloadOfficialDocx(selectedCode, tpl.name)}
            >
              <Icon name="order" size={14} /> {busyKey === `docx:${selectedCode}` ? 'Đang tạo .docx...' : 'Tải bản Word (.docx)'}
            </button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        {/* 4 Official TT78/TT32 Template Cards */}
        <div className="kpi-grid" style={{ marginBottom: 14 }}>
          {templates.map(item => {
            const active = item.code === selectedCode
            return (
              <div
                key={item.code}
                className="kpi"
                onClick={() => setSelectedCode(item.code)}
                style={{
                  borderColor: active ? 'var(--brand)' : 'var(--border)',
                  background: active ? 'var(--brand-soft)' : 'var(--surface)',
                  display: 'flex',
                  flexDirection: 'column',
                  justifyContent: 'space-between',
                  gap: 8,
                }}
              >
                <div>
                  <div className="kpi-top">
                    <span className="kpi-label mono" style={{ color: active ? 'var(--brand)' : undefined }}>{item.code}</span>
                    {active && <span className="badge primary">Đang chọn</span>}
                  </div>
                  <div style={{ fontWeight: 700, fontSize: 14.5, color: 'var(--text)', marginBottom: 4 }}>{item.name}</div>
                  <div style={{ fontSize: 11.5, color: 'var(--brand)', fontWeight: 600, marginBottom: 4 }}>{item.decreeRef}</div>
                  <div className="muted" style={{ fontSize: 12 }}>{item.description}</div>
                </div>
                <div className="row" style={{ marginTop: 4 }} onClick={e => e.stopPropagation()}>
                  <button
                    type="button"
                    className="btn ghost xs"
                    disabled={busyKey === `pdf:${item.code}`}
                    onClick={() => { setSelectedCode(item.code); openOfficialPdfPreview(item.code, item.name) }}
                  >
                    <Icon name="printer" size={13} /> Xem trước PDF
                  </button>
                  <button
                    type="button"
                    className="btn xs"
                    disabled={busyKey === `docx:${item.code}`}
                    onClick={() => { setSelectedCode(item.code); downloadOfficialDocx(item.code, item.name) }}
                  >
                    Tải bản Word (.docx)
                  </button>
                </div>
              </div>
            )
          })}
        </div>

        <div className="dash-grid-2">
          <div className="card" style={{ marginBottom: 0 }}>
            <div className="section-h" style={{ marginTop: 0 }}>
              <span>Tùy chỉnh thông tin mẫu: {tpl.code}</span>
              <button type="button" className="btn ghost xs" onClick={loadPreview} disabled={loading}>
                {loading ? 'Đang cập nhật...' : 'Cập nhật xem trước'}
              </button>
            </div>

            {tpl.needsInvoice ? (
              <div style={{ marginBottom: 12 }}>
                <label>Chọn Hóa đơn mẫu trong cơ sở dữ liệu (tùy chọn)</label>
                <select value={invoiceId} onChange={e => setInvoiceId(e.target.value)}>
                  {invoices.length === 0 && <option value="">-- Chưa có hóa đơn mẫu --</option>}
                  {invoices.map(inv => (
                    <option key={inv.id} value={inv.id}>
                      #{inv.id} · {inv.symbol} / {inv.no || 'Chưa cấp'} · {inv.buyerName} ({fmtMoney(inv.total)})
                    </option>
                  ))}
                </select>
              </div>
            ) : (
              <div style={{ marginBottom: 12 }}>
                <label>Chọn Người nộp thuế (NNT) ban hành quyết định</label>
                <select value={nntId} onChange={e => setNntId(e.target.value)}>
                  {nnts.length === 0 && <option value="">-- Chưa có NNT --</option>}
                  {nnts.map(n => (
                    <option key={n.id} value={n.id}>
                      {n.mst} — {n.name}
                    </option>
                  ))}
                </select>
              </div>
            )}

            <div className="form-grid">
              <div>
                <label>Tên đơn vị bán / ban hành</label>
                <input value={sellerName} onChange={e => setSellerName(e.target.value)} placeholder="Mặc định theo NNT trong CSDL" />
              </div>
              <div>
                <label>Mã số thuế đơn vị bán</label>
                <input value={sellerTaxCode} onChange={e => setSellerTaxCode(e.target.value)} placeholder="VD: 0101243150" />
              </div>
              {tpl.needsInvoice && (
                <>
                  <div>
                    <label>Tên đơn vị mua (Bên B)</label>
                    <input value={buyerName} onChange={e => setBuyerName(e.target.value)} placeholder="Mặc định theo hóa đơn đã chọn" />
                  </div>
                  <div>
                    <label>Mã số thuế Bên B</label>
                    <input value={buyerTaxCode} onChange={e => setBuyerTaxCode(e.target.value)} placeholder="VD: 0309112233" />
                  </div>
                  <div>
                    <label>Ký hiệu hóa đơn</label>
                    <input value={invoiceSymbol} onChange={e => setInvoiceSymbol(e.target.value)} placeholder="VD: 1C26TAA" />
                  </div>
                  <div>
                    <label>Số hóa đơn</label>
                    <input value={invoiceNo} onChange={e => setInvoiceNo(e.target.value)} placeholder="VD: 00000128" />
                  </div>
                  <div>
                    <label>Ngày lập hóa đơn (dd/MM/yyyy)</label>
                    <input value={invoiceDate} onChange={e => setInvoiceDate(e.target.value)} placeholder="VD: 15/06/2026" />
                  </div>
                  <div>
                    <label>Số biên bản</label>
                    <input value={decisionNo} onChange={e => setDecisionNo(e.target.value)} placeholder="Tự động đánh số" />
                  </div>
                </>
              )}
              <div>
                <label>Đại diện Bên A (Bán / Giám đốc)</label>
                <input value={repA} onChange={e => setRepA(e.target.value)} placeholder="Mặc định theo hồ sơ NNT" />
              </div>
              {tpl.needsInvoice && (
                <div>
                  <label>Đại diện Bên B (Người mua)</label>
                  <input value={repB} onChange={e => setRepB(e.target.value)} placeholder="Mặc định theo tên người mua trên HĐ" />
                </div>
              )}
            </div>

            {tpl.needsInvoice ? (
              <>
                <div style={{ marginBottom: 10 }}>
                  <label>Lý do lập biên bản</label>
                  <textarea rows={2} value={reason} onChange={e => setReason(e.target.value)} placeholder="Để trống sẽ tự điền lý do chuẩn theo dữ liệu hóa đơn..." />
                </div>
                {tpl.hasBeforeAfter && (
                  <>
                    <div style={{ marginBottom: 10 }}>
                      <label>Nội dung trước điều chỉnh / hóa đơn ghi sai</label>
                      <textarea rows={2} value={beforeContent} onChange={e => setBeforeContent(e.target.value)} placeholder="Tự động điền từ hóa đơn gốc nếu bỏ trống" />
                    </div>
                    <div style={{ marginBottom: 10 }}>
                      <label>Nội dung sau điều chỉnh / thay thế đúng</label>
                      <textarea rows={2} value={afterContent} onChange={e => setAfterContent(e.target.value)} placeholder="Tự động đối chiếu từ hóa đơn điều chỉnh/thay thế nếu bỏ trống" />
                    </div>
                  </>
                )}
              </>
            ) : (
              <div className="form-grid">
                <div>
                  <label>Số Quyết định</label>
                  <input value={decisionNo} onChange={e => setDecisionNo(e.target.value)} placeholder="VD: QĐ0601/2026" />
                </div>
                <div>
                  <label>Số Giấy chứng nhận ĐKKD</label>
                  <input value={regNo} onChange={e => setRegNo(e.target.value)} placeholder="Tự động lấy từ Mst_NNT" />
                </div>
                <div>
                  <label>Ngày hiệu lực áp dụng (dd/MM/yyyy)</label>
                  <input value={applyDate} onChange={e => setApplyDate(e.target.value)} placeholder="VD: 01/07/2026" />
                </div>
                <div>
                  <label>Mẫu số hóa đơn</label>
                  <input value={formNo} onChange={e => setFormNo(e.target.value)} placeholder="1" />
                </div>
                <div>
                  <label>Ký hiệu hóa đơn</label>
                  <input value={invoiceSymbol} onChange={e => setInvoiceSymbol(e.target.value)} placeholder="1C26TAA" />
                </div>
              </div>
            )}

            <div className="row" style={{ marginTop: 14 }}>
              <button type="button" className="btn ghost sm" onClick={loadPreview} disabled={loading}>
                Cập nhật bản nháp
              </button>
              <button
                type="button"
                className="btn ghost sm"
                onClick={() => openOfficialPdfPreview(selectedCode, tpl.name)}
                disabled={!!busyKey}
              >
                <Icon name="printer" size={14} /> Xem trước PDF
              </button>
              <button
                type="button"
                className="btn sm"
                onClick={() => downloadOfficialDocx(selectedCode, tpl.name)}
                disabled={!!busyKey}
              >
                Tải bản Word (.docx)
              </button>
            </div>
          </div>

          <div className="print-sheet" style={{ maxHeight: 740, overflowY: 'auto' }}>
            {loading && <div className="muted center" style={{ padding: 28 }}>Đang dựng xem trước văn bản pháp lý...</div>}
            {!loading && !model && (
              <div className="muted center" style={{ padding: 28 }}>
                Chọn mẫu văn bản bên trên hoặc nhấn "Xem trước PDF" để xem tài liệu chuẩn A4.
              </div>
            )}
            {!loading && model && (
              <div>
                <div className="center" style={{ marginBottom: 14 }}>
                  <div style={{ fontWeight: 700, fontSize: 12.5 }}>CỘNG HÒA XÃ HỘI CHỦ NGHĨA VIỆT NAM</div>
                  <div style={{ fontWeight: 600, fontSize: 12, borderBottom: '1px solid #0f172a', display: 'inline-block', paddingBottom: 2, marginBottom: 10 }}>
                    Độc lập - Tự do - Hạnh phúc
                  </div>
                  <div style={{ fontWeight: 800, fontSize: 16, color: '#0f766e', marginTop: 4 }}>{model.title}</div>
                  {model.subtitle && <div style={{ fontWeight: 600, fontSize: 12.5 }}>{model.subtitle}</div>}
                  <div className="muted" style={{ fontSize: 11.5 }}>{model.dateLine}</div>
                </div>

                {(model.legalBases || []).length > 0 && (
                  <div style={{ marginBottom: 12, fontStyle: 'italic', fontSize: 12.5 }}>
                    {model.legalBases.map((b, i) => <div key={i} style={{ marginBottom: 3 }}>- {b}</div>)}
                  </div>
                )}

                {(model.sections || []).map((sec, idx) => (
                  <div key={idx} style={{ marginBottom: 12 }}>
                    <div style={{ fontWeight: 700, color: '#0f766e', borderBottom: '1px solid #e2e8f0', paddingBottom: 3, marginBottom: 6 }}>
                      {sec.heading}
                    </div>
                    {(sec.lines || []).map((ln, li) => (
                      <div key={li} style={{ marginBottom: 3, fontSize: 12.8 }}>{ln}</div>
                    ))}
                    {sec.table && (
                      <div className="table-wrap" style={{ marginTop: 8 }}>
                        <table>
                          <thead>
                            <tr>
                              {(sec.table.headers || []).map((h, hi) => <th key={hi}>{h}</th>)}
                            </tr>
                          </thead>
                          <tbody>
                            {(sec.table.rows || []).map((r, ri) => (
                              <tr key={ri}>
                                {r.map((cell, ci) => <td key={ci}>{cell}</td>)}
                              </tr>
                            ))}
                          </tbody>
                        </table>
                      </div>
                    )}
                  </div>
                ))}

                {(model.closingClauses || []).map((cl, i) => (
                  <div key={i} style={{ marginBottom: 4, fontSize: 12.5 }}>{cl}</div>
                ))}

                <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 16, marginTop: 22, textAlign: 'center' }}>
                  <div>
                    <div style={{ fontWeight: 700 }}>{model.leftSignTitle}</div>
                    <div className="muted" style={{ fontStyle: 'italic', marginBottom: 38 }}>{model.leftSignSub}</div>
                    <div style={{ fontWeight: 600 }}>{model.leftSignName}</div>
                  </div>
                  <div>
                    <div style={{ fontWeight: 700 }}>{model.rightSignTitle}</div>
                    <div className="muted" style={{ fontStyle: 'italic', marginBottom: 38 }}>{model.rightSignSub}</div>
                    <div style={{ fontWeight: 600 }}>{model.rightSignName}</div>
                  </div>
                </div>
              </div>
            )}
          </div>
        </div>
      </div>
    </div>
  )
}
