/**
 * LegalDocsPage.jsx — Kết xuất 4 mẫu Biên bản & Quyết định Pháp lý TT78/NĐ123/NĐ70
 * dưới dạng PDF (PdfSharpCore Unicode) & Word (.docx OOXML) kèm xem trước trực tiếp.
 */
import React, { useEffect, useMemo, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { api, fmtMoney } from '../api'
import { Icon } from '../components/EnterprisePrimitives'
import { ExportActions, Flash } from '../components/UiKit'

const DOC_TEMPLATES = [
  {
    type: 'bien-ban-dieu-chinh',
    previewType: 'dieu-chinh',
    title: 'Biên bản Điều chỉnh Hóa đơn',
    source: 'MauBienBanDieuChinhHoaDon.docx',
    desc: 'Lập biên bản thỏa thuận điều chỉnh sai sót thông tin / số tiền hóa đơn ĐT giữa Bên A & Bên B.',
    needsInvoice: true,
    hasBeforeAfter: true,
  },
  {
    type: 'bien-ban-huy',
    previewType: 'huy',
    title: 'Biên bản Hủy Hóa đơn',
    source: 'MauBienBanHuyHoaDon.docx',
    desc: 'Xác nhận thu hồi & hủy bỏ hóa đơn viết sai, kèm bảng chi tiết hàng hóa và tổng tiền bằng chữ.',
    needsInvoice: true,
    hasBeforeAfter: false,
  },
  {
    type: 'bien-ban-thay-the',
    previewType: 'thay-the',
    title: 'Biên bản Thay thế Hóa đơn',
    source: 'MauBienBanThayTheHoaDon.docx',
    desc: 'Đối chiếu cặp hóa đơn thu hồi & hóa đơn thay thế chuẩn Nghị định 123/2020 & Nghị định 70/2025.',
    needsInvoice: true,
    hasBeforeAfter: true,
  },
  {
    type: 'quyet-dinh-su-dung-hddt',
    previewType: 'quyet-dinh',
    title: 'Quyết định Áp dụng HĐĐT',
    source: 'QDSuDungHDDT.docx',
    desc: 'Quyết định ban hành gồm 5 Điều về hạ tầng kỹ thuật, CKS, dải mẫu hóa đơn và hiệu lực áp dụng.',
    needsInvoice: false,
    hasBeforeAfter: false,
  },
]

export default function LegalDocsPage() {
  const [searchParams] = useSearchParams()
  const initialType = searchParams.get('type') || 'bien-ban-dieu-chinh'
  const initialInvoiceId = searchParams.get('invoiceId') || ''

  const [docType, setDocType] = useState(
    DOC_TEMPLATES.some(t => t.type === initialType) ? initialType : 'bien-ban-dieu-chinh'
  )
  const [invoices, setInvoices] = useState([])
  const [nnts, setNnts] = useState([])
  const [invoiceId, setInvoiceId] = useState(initialInvoiceId)
  const [nntId, setNntId] = useState('')

  const [reason, setReason] = useState('')
  const [beforeContent, setBeforeContent] = useState('')
  const [afterContent, setAfterContent] = useState('')
  const [repA, setRepA] = useState('')
  const [repB, setRepB] = useState('')
  const [regNo, setRegNo] = useState('')
  const [applyDate, setApplyDate] = useState('')
  const [formNo, setFormNo] = useState('')
  const [symbol, setSymbol] = useState('')

  const [model, setModel] = useState(null)
  const [loading, setLoading] = useState(false)
  const [downloading, setDownloading] = useState('')
  const [msg, setMsg] = useState(null)

  const tpl = useMemo(() => DOC_TEMPLATES.find(t => t.type === docType) || DOC_TEMPLATES[0], [docType])

  useEffect(() => {
    let cancelled = false
    Promise.all([
      api.invoicesSearch({ page: 1, pageSize: 50 }).catch(() => ({ items: [] })),
      api.nnts('').catch(() => ({ items: [] })),
    ]).then(([invRes, nntRes]) => {
      if (cancelled) return
      const invList = invRes.items || []
      const nntList = nntRes.items || []
      setInvoices(invList)
      setNnts(nntList)
      if (!initialInvoiceId && invList.length > 0) setInvoiceId(String(invList[0].id))
      if (nntList.length > 0) setNntId(String(nntList[0].id))
    })
    return () => { cancelled = true }
  }, [initialInvoiceId])

  const buildQueryParams = () => ({
    type: tpl.previewType,
    invoiceId: tpl.needsInvoice ? invoiceId : undefined,
    nntId: !tpl.needsInvoice ? nntId : undefined,
    reason,
    beforeContent: tpl.hasBeforeAfter ? beforeContent : undefined,
    afterContent: tpl.hasBeforeAfter ? afterContent : undefined,
    repA,
    repB,
    regNo: !tpl.needsInvoice ? regNo : undefined,
    applyDate: !tpl.needsInvoice ? applyDate : undefined,
    formNo: !tpl.needsInvoice ? formNo : undefined,
    symbol: !tpl.needsInvoice ? symbol : undefined,
  })

  const loadPreview = async () => {
    if (tpl.needsInvoice && !invoiceId) return
    setLoading(true)
    try {
      const res = await api.legalDocPreview(buildQueryParams())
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
  }, [docType, invoiceId, nntId])

  const handleDownload = async (format, inline = false) => {
    setDownloading(format)
    setMsg(null)
    try {
      const p = buildQueryParams()
      delete p.type
      await api.legalDocDownload(docType, format, { ...p, invoiceId, inline })
      setMsg({ ok: true, text: `Đã kết xuất ${tpl.title} (.${format}).` })
    } catch (e) {
      setMsg({ ok: false, text: e.message })
    } finally {
      setDownloading('')
    }
  }

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h2 className="card-title">Biên bản &amp; Quyết định Pháp lý TT78 / NĐ123 / NĐ70 (PDF &amp; Word .docx)</h2>
            <div className="muted">Khởi tạo động từ dữ liệu Hóa đơn &amp; Người nộp thuế thật — hỗ trợ xem trước, tải PDF Unicode (PdfSharpCore) và Word (.docx)</div>
          </div>
          <div className="row">
            <ExportActions
              disabled={!model}
              onExcel={() => {
                const payload = {
                  title: model?.title || tpl.title,
                  subtitle: model?.subtitle || tpl.source,
                  fileName: model?.fileSlug || docType,
                  columns: ['Mục', 'Nội dung chi tiết'],
                  rows: (model?.sections || []).flatMap(s => [
                    [s.heading, ''],
                    ...(s.lines || []).map((ln, idx) => [`${idx + 1}`, ln])
                  ])
                }
                return api.exportTableExcel(payload)
              }}
              onPdf={() => handleDownload('pdf', true)}
              onError={m => setMsg({ ok: false, text: m })}
            />
            <button
              type="button"
              className="btn sm"
              disabled={downloading === 'docx' || (tpl.needsInvoice && !invoiceId)}
              onClick={() => handleDownload('docx', false)}
            >
              <Icon name="order" size={14} /> {downloading === 'docx' ? 'Đang tạo .docx...' : 'Tải Word (.docx)'}
            </button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <div className="kpi-grid" style={{ marginBottom: 14 }}>
          {DOC_TEMPLATES.map(item => {
            const active = item.type === docType
            return (
              <div
                key={item.type}
                className="kpi"
                onClick={() => setDocType(item.type)}
                style={{
                  borderColor: active ? 'var(--brand)' : 'var(--border)',
                  background: active ? 'var(--brand-soft)' : 'var(--surface)'
                }}
              >
                <div className="kpi-top">
                  <span className="kpi-label" style={{ color: active ? 'var(--brand)' : undefined }}>{item.source}</span>
                  {active && <span className="badge primary">Đang chọn</span>}
                </div>
                <div style={{ fontWeight: 700, fontSize: 14.5, color: 'var(--text)' }}>{item.title}</div>
                <div className="muted" style={{ fontSize: 12 }}>{item.desc}</div>
              </div>
            )
          })}
        </div>

        <div className="dash-grid-2">
          <div className="card" style={{ marginBottom: 0 }}>
            <div className="section-h" style={{ marginTop: 0 }}>
              <span>Tham số sinh văn bản</span>
              <button type="button" className="btn ghost xs" onClick={loadPreview} disabled={loading}>
                {loading ? 'Đang cập nhật...' : 'Cập nhật xem trước'}
              </button>
            </div>

            {tpl.needsInvoice ? (
              <div style={{ marginBottom: 12 }}>
                <label>Chọn Hóa đơn trong cơ sở dữ liệu *</label>
                <select value={invoiceId} onChange={e => setInvoiceId(e.target.value)}>
                  {invoices.map(inv => (
                    <option key={inv.id} value={inv.id}>
                      #{inv.id} · {inv.symbol} / {inv.no || 'Chưa cấp'} · {inv.buyerName} ({fmtMoney(inv.total)})
                    </option>
                  ))}
                </select>
              </div>
            ) : (
              <div style={{ marginBottom: 12 }}>
                <label>Chọn Người nộp thuế (NNT) ban hành quyết định *</label>
                <select value={nntId} onChange={e => setNntId(e.target.value)}>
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
                <label>Đại diện Bên A (Bán / Ban hành)</label>
                <input value={repA} onChange={e => setRepA(e.target.value)} placeholder="Mặc định theo hồ sơ NNT" />
              </div>
              {tpl.needsInvoice && (
                <div>
                  <label>Đại diện Bên B (Khách hàng mua)</label>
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
                  <label>Số Giấy chứng nhận ĐKKD</label>
                  <input value={regNo} onChange={e => setRegNo(e.target.value)} placeholder="Tự động lấy từ Mst_NNT" />
                </div>
                <div>
                  <label>Ngày hiệu lực áp dụng (dd/MM/yyyy)</label>
                  <input value={applyDate} onChange={e => setApplyDate(e.target.value)} placeholder="VD: 01/01/2026" />
                </div>
                <div>
                  <label>Mẫu số hóa đơn</label>
                  <input value={formNo} onChange={e => setFormNo(e.target.value)} placeholder="1" />
                </div>
                <div>
                  <label>Ký hiệu hóa đơn</label>
                  <input value={symbol} onChange={e => setSymbol(e.target.value)} placeholder="1C26TAA" />
                </div>
              </div>
            )}

            <div className="row" style={{ marginTop: 14 }}>
              <button type="button" className="btn ghost sm" onClick={loadPreview} disabled={loading}>
                Xem trước văn bản
              </button>
              <button type="button" className="btn ghost sm" onClick={() => handleDownload('pdf', true)} disabled={!model || !!downloading}>
                <Icon name="printer" size={14} /> In / Tải PDF
              </button>
              <button type="button" className="btn sm" onClick={() => handleDownload('docx', false)} disabled={!model || !!downloading}>
                Tải Word (.docx)
              </button>
            </div>
          </div>

          <div className="print-sheet" style={{ maxHeight: 740, overflowY: 'auto' }}>
            {loading && <div className="muted center" style={{ padding: 28 }}>Đang dựng xem trước văn bản pháp lý...</div>}
            {!loading && !model && (
              <div className="muted center" style={{ padding: 28 }}>
                Chọn hóa đơn hoặc người nộp thuế bên trái để hiển thị xem trước.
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
