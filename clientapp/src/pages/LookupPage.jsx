import React, { useState } from 'react'
import { api, fmtDate, fmtMoney } from '../api'
import { Flash, StatusBadge } from '../components/UiKit'

export default function LookupPage() {
  const [code, setCode] = useState('')
  const [res, setRes] = useState(null)
  const [list, setList] = useState([])
  const [err, setErr] = useState('')
  const [loading, setLoading] = useState(false)

  const doLookup = async (e) => {
    e?.preventDefault()
    const kw = code.trim()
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

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h2 className="card-title">Tra cứu Hóa đơn điện tử (Mã CQT / Mã tra cứu)</h2>
          <div className="muted">Tra cứu công khai theo mã cơ quan thuế cấp hoặc mã tra cứu nội bộ</div>
        </div>
      </div>

      <form onSubmit={doLookup} className="filter-bar">
        <div className="f-item" style={{ flex: 1, minWidth: 280 }}>
          <label>Mã CQT / Mã tra cứu / Số hóa đơn</label>
          <input
            value={code}
            onChange={e => setCode(e.target.value)}
            placeholder="Nhập mã CQT (vd: 0026...) hoặc mã hóa đơn..."
          />
        </div>
        <button type="submit" className="btn" disabled={loading}>
          {loading ? 'Đang tra cứu...' : 'Tra cứu ngay'}
        </button>
      </form>

      {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}

      {res && (
        <div className="card" style={{ borderLeft: '5px solid var(--success)' }}>
          <div className="card-header">
            <h3 className="card-title">{res.symbol} · Số {res.no}</h3>
            <span className="badge success">{res.status}</span>
          </div>
          <div className="dl">
            <div className="dl-item"><span className="k">Người bán</span><span className="v">{res.seller} · MST {res.sellerMst}</span></div>
            <div className="dl-item"><span className="k">Người mua</span><span className="v">{res.buyerName} {res.buyerMst ? `· MST ${res.buyerMst}` : ''}</span></div>
            <div className="dl-item"><span className="k">Tiền hàng chưa VAT</span><span className="v">{fmtMoney(res.amount)}</span></div>
            <div className="dl-item"><span className="k">Tiền thuế VAT</span><span className="v">{fmtMoney(res.vat)}</span></div>
            <div className="dl-item"><span className="k">Tổng thanh toán</span><span className="v" style={{ color: 'var(--primary)' }}>{fmtMoney(res.total)}</span></div>
            <div className="dl-item"><span className="k">Mã CQT</span><span className="v mono">{res.tctCode}</span></div>
            <div className="dl-item"><span className="k">Ngày phát hành</span><span className="v">{fmtDate(res.issuedDate)}</span></div>
          </div>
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
                <tr key={i.id}>
                  <td className="mono">{i.invoiceCode || '—'}</td>
                  <td>{i.symbol}</td>
                  <td className="mono">{i.no}</td>
                  <td>{i.buyerName}</td>
                  <td className="mono">{i.tctCode || '—'}</td>
                  <td className="right"><b>{fmtMoney(i.total)}</b></td>
                  <td><StatusBadge value={i.status} textOverride={i.statusText} cssOverride={i.statusCss} /></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  )
}
