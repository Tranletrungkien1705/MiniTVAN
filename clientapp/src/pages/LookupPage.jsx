import React, { useEffect, useState } from 'react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import { api, buildTableExportPayload, fmtDate, fmtMoney } from '../api'
import { Icon } from '../components/EnterprisePrimitives'
import {
  Flash,
  StatusBadge,
  TvanInlineMediaBox,
  buildTvanSvgDataUrl,
  loadTvanMediaBundle,
  saveTvanMediaBundle,
} from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/index.js'

export default function LookupPage() {
  const nav = useNavigate()
  const [searchParams] = useSearchParams()
  const [code, setCode] = useState(() => searchParams.get('code') || '')
  const [res, setRes] = useState(null)
  const [list, setList] = useState([])
  const [samples, setSamples] = useState([])
  const [err, setErr] = useState('')
  const [loading, setLoading] = useState(false)
  const lookupMediaScope = `lookup:${res?.tctCode || code || 'public'}`
  const [lookupMedia, setLookupMedia] = useState(() => loadTvanMediaBundle(lookupMediaScope))

  useEffect(() => {
    setLookupMedia(loadTvanMediaBundle(lookupMediaScope))
  }, [lookupMediaScope])

  const doLookup = async (e, overrideCode) => {
    e?.preventDefault()
    const kw = (overrideCode ?? code).trim()
    if (!kw) return setErr('Vui lòng nhập mã CQT hoặc mã tra cứu hóa đơn.')
    setLoading(true); setErr(''); setRes(null); setList([])
    try {
      const r = await api.lookup(kw)
      setRes(r)
    } catch {
      try {
        const sr = await api.invoicesSearch({ q: kw, page: 1, pageSize: 10 })
        if (sr.items && sr.items.length > 0) setList(sr.items)
        else setErr(`Không tìm thấy hóa đơn hợp lệ với mã '${kw}'.`)
      } catch (e2) {
        setErr(e2.message)
      }
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => {
    api.invoicesSearch({ status: 2, page: 1, pageSize: 4 })
      .then(r => setSamples((r.items || []).filter(x => x.tctCode)))
      .catch(() => {})
  }, [])

  useEffect(() => {
    const qCode = searchParams.get('code')
    if (qCode) {
      setCode(qCode)
      doLookup(null, qCode)
    }
  }, [searchParams])

  const buildLookupExport = () => {
    const rows = res ? [res] : (list.length > 0 ? list : samples)
    return buildTableExportPayload(
      'Kết quả Tra cứu Hóa đơn Điện tử Mã CQT (TT78)',
      rows,
      [
        { key: 'tctCode', label: 'Mã CQT' },
        { key: 'symbol', label: 'Ký hiệu' },
        { key: 'no', label: 'Số HĐ' },
        { key: 'sellerMst', label: 'MST Người bán' },
        { key: 'buyerName', label: 'Người mua' },
        { key: 'buyerMst', label: 'MST Người mua' },
        { key: 'amount', label: 'Tiền hàng' },
        { key: 'vat', label: 'Thuế VAT' },
        { key: 'total', label: 'Tổng thanh toán' },
        { key: 'status', label: 'Trạng thái' },
      ],
      code ? `Từ khóa tra cứu: ${code}` : 'Danh sách mẫu mã CQT hợp lệ',
      'minitvan-tra-cuu-cqt'
    )
  }

  useVinaPageExport({
    label: 'Tra cứu Hóa đơn Mã CQT',
    onExcel: () => api.exportTableExcel(buildLookupExport()).catch(e => setErr(e.message)),
    onPdf: () => api.exportTablePdf(buildLookupExport(), { inline: true }).catch(e => setErr(e.message)),
  }, [res, list, samples, code])

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h2 className="card-title">Tra cứu Hóa đơn Điện tử TT78 (Mã CQT)</h2>
          <div className="muted">Kiểm tra xác thực mã cơ quan thuế cấp, chữ ký số và tải XML/PDF gốc</div>
        </div>
        <span className="pill">Cổng Tra cứu Công khai TT78 2.1.0</span>
      </div>

      <form onSubmit={doLookup} className="filter-bar">
        <div className="f-item" style={{ flex: 1, minWidth: 280 }}>
          <label>Mã CQT / Mã tra cứu / Số hóa đơn</label>
          <input
            value={code}
            onChange={e => setCode(e.target.value)}
            placeholder="Nhập mã CQT (VD: 0026082512345678) hoặc mã hóa đơn..."
          />
        </div>
        <button type="submit" className="btn" disabled={loading}>
          {loading ? 'Đang tra cứu...' : 'Tra cứu ngay'}
        </button>
      </form>

      {samples.length > 0 && !res && list.length === 0 && (
        <div style={{ marginBottom: 14 }}>
          <div className="muted" style={{ fontSize: 12, marginBottom: 6, fontWeight: 600 }}>Mẫu mã CQT hợp lệ tra cứu nhanh:</div>
          <div className="row" style={{ gap: 8, flexWrap: 'wrap' }}>
            {samples.map(s => (
              <button
                key={s.id}
                type="button"
                className="btn ghost xs"
                onClick={() => { setCode(s.tctCode); doLookup(null, s.tctCode) }}
              >
                <span className="mono">{s.tctCode}</span> · {s.symbol}-{s.no}
              </button>
            ))}
          </div>
        </div>
      )}

      {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}

      {res && (
        <div className="card" style={{ borderLeft: '5px solid var(--success)' }}>
          <div className="card-header">
            <div style={{ display: 'flex', alignItems: 'center', gap: 12 }}>
              <img
                src={buildTvanSvgDataUrl({ title: `${res.symbol}-${res.no}`, code: res.tctCode || 'CQT', subtitle: res.buyerName || res.seller, kind: 'lookup' })}
                alt={`Tem CQT ${res.tctCode}`}
                style={{ width: 84, height: 54, objectFit: 'cover', borderRadius: 8, border: '1px solid var(--border)', background: '#fff' }}
              />
              <div>
                <h3 className="card-title">{res.symbol} · Số {res.no}</h3>
                <div className="muted">Mã CQT: <b className="mono">{res.tctCode}</b>{res.tctRefNo ? ` · Tham chiếu TCT: ${res.tctRefNo}` : ''}</div>
              </div>
            </div>
            <div className="row">
              <span className="badge success">{res.status}</span>
              {res.id && (
                <>
                  <a className="btn ghost xs" href={`/api/v1/invoices/${res.id}/xml`} target="_blank" rel="noreferrer">Tải XML</a>
                  <a className="btn ghost xs" href={`/api/v1/invoices/${res.id}/pdf`} target="_blank" rel="noreferrer">Tải PDF</a>
                  <button type="button" className="btn xs" onClick={() => nav(`/invoices?id=${res.id}`)}>Mở chi tiết HĐ</button>
                </>
              )}
            </div>
          </div>
          <div className="dl">
            <div className="dl-item"><span className="k">Người bán</span><span className="v">{res.seller} · MST {res.sellerMst}</span></div>
            <div className="dl-item"><span className="k">Người mua</span><span className="v">{res.buyerName} {res.buyerMst ? `· MST ${res.buyerMst}` : ''}</span></div>
            <div className="dl-item"><span className="k">Tiền hàng chưa VAT</span><span className="v tnum">{fmtMoney(res.amount)}</span></div>
            <div className="dl-item"><span className="k">Tiền thuế VAT</span><span className="v tnum">{fmtMoney(res.vat)}</span></div>
            <div className="dl-item"><span className="k">Tổng thanh toán</span><span className="v tnum" style={{ color: 'var(--primary)' }}>{fmtMoney(res.total)}</span></div>
            <div className="dl-item"><span className="k">Chứng thư số (CA)</span><span className="v mono">{res.serialNumberCa || '—'}</span></div>
            <div className="dl-item"><span className="k">Ngày phát hành</span><span className="v tnum">{fmtDate(res.issuedDate)}</span></div>
          </div>
          {res.amountInWords && (
            <div style={{ padding: '8px 12px', background: 'var(--brand-soft)', borderRadius: 8, fontSize: 12.5 }}>
              Số tiền viết bằng chữ: <b>{res.amountInWords}</b>
            </div>
          )}
        </div>
      )}

      {list.length > 0 && (
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Mã HĐ</th>
                <th>Ký hiệu</th>
                <th>Số HĐ</th>
                <th>Người mua</th>
                <th>Mã CQT</th>
                <th className="right">Tổng tiền</th>
                <th>Trạng thái</th>
              </tr>
            </thead>
              <tbody>
                {list.map(i => (
                  <tr key={i.id} className="clickable" onClick={() => nav(`/invoices?id=${i.id}`)} onDoubleClick={() => nav(`/invoices?id=${i.id}`)} title="Nhấp đúp để xem chi tiết">
                    <td className="mono">{i.invoiceCode || '—'}</td>
                    <td>{i.symbol}</td>
                    <td className="mono">{i.no}</td>
                    <td>{i.buyerName}</td>
                    <td className="mono">{i.tctCode || '—'}</td>
                    <td className="right tnum"><b>{fmtMoney(i.total)}</b></td>
                    <td><StatusBadge value={i.status} textOverride={i.statusText} cssOverride={i.statusCss} /></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
      )}
      <TvanInlineMediaBox
        title={res ? `${res.symbol}-${res.no}` : 'Hóa đơn TT78'}
        heading="Hồ sơ Ảnh biên bản / Video đối soát / PDF Hóa đơn tra cứu"
        fallbackMeta={{ title: res ? `${res.symbol}-${res.no}` : 'Tra cứu Mã CQT', code: res?.tctCode || code || 'TT78', subtitle: 'Chứng từ HĐĐT', kind: 'lookup' }}
        bundle={lookupMedia}
        onChange={(next) => {
          setLookupMedia(next)
          saveTvanMediaBundle(lookupMediaScope, next)
        }}
      />
    </div>
  )
}
