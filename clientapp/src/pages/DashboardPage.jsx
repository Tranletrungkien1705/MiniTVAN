import React, { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { api, fmtDate, fmtMoney, fmtNum } from '../api'
import { Flash, StatusBadge } from '../components/UiKit'

export default function DashboardPage() {
  const nav = useNavigate()
  const [dash, setDash] = useState(null)
  const [summary, setSummary] = useState(null)
  const [lic, setLic] = useState(null)
  const [recentInvoices, setRecentInvoices] = useState([])
  const [loading, setLoading] = useState(true)
  const [err, setErr] = useState('')

  const load = async () => {
    setLoading(true); setErr('')
    try {
      const [d, s, l, invs] = await Promise.all([
        api.dashboard(),
        api.dashboardSummary().catch(() => null),
        api.dashboardLicense().catch(() => null),
        api.invoicesSearch({ page: 1, pageSize: 8 }).catch(() => ({ items: [] })),
      ])
      setDash(d)
      setSummary(s)
      setLic(l)
      setRecentInvoices(invs.items || [])
    } catch (e) {
      setErr(e.message)
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => { load() }, [])

  return (
    <div>
      <div className="card-header">
        <div>
          <h2 className="card-title">Tổng quan Hệ thống Hóa đơn điện tử MiniTVAN</h2>
          <div className="muted">Dữ liệu thời gian thực từ API · Quản trị truyền nhận CQT, NNT, Bản quyền &amp; Hóa đơn</div>
        </div>
        <div className="row">
          <button className="btn ghost sm" onClick={load}>Làm mới</button>
          <button className="btn sm" onClick={() => nav('/invoices')}>+ Lập Hóa đơn ĐT</button>
        </div>
      </div>

      {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}

      {loading && !dash ? (
        <div className="card muted">Đang tải số liệu tổng quan từ API...</div>
      ) : (
        <>
          <div className="kpi-grid">
            <div className="kpi" onClick={() => nav('/nnts')}>
              <div className="v">{fmtNum(dash?.nnts)}</div>
              <div className="l">Người nộp thuế (NNT)</div>
              <div className="s">{fmtNum(dash?.registered)} NNT đã đăng ký TCT →</div>
            </div>
            <div className="kpi" onClick={() => nav('/invoices')}>
              <div className="v">{fmtNum(dash?.invoices)}</div>
              <div className="l">Tổng số hóa đơn</div>
              <div className="s">{fmtNum(dash?.sent)} hóa đơn đang gửi TCT →</div>
            </div>
            <div className="kpi" onClick={() => nav('/invoices')}>
              <div className="v" style={{ color: 'var(--success)' }}>{fmtNum(dash?.accepted)}</div>
              <div className="l">CQT đã cấp mã / Chấp nhận</div>
              <div className="s">Từ chối: {fmtNum(dash?.rejected)} →</div>
            </div>
            <div className="kpi" onClick={() => nav('/invoices')}>
              <div className="v" style={{ color: 'var(--primary)', fontSize: 19 }}>{fmtMoney(dash?.acceptedValue)}</div>
              <div className="l">Tổng giá trị đã cấp mã CQT</div>
              <div className="s">Xem danh sách hóa đơn →</div>
            </div>
            <div className="kpi" onClick={() => nav('/register-service')}>
              <div className="v" style={{ color: 'var(--warning)' }}>{fmtNum(lic?.totalQtyRemain ?? lic?.license?.qty)}</div>
              <div className="l">Số hóa đơn bản quyền còn lại</div>
              <div className="s">MST: {lic?.mst || '0101243150'} →</div>
            </div>
          </div>

          <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 16, alignItems: 'start' }}>
            <div className="card">
              <div className="card-header">
                <h3 className="card-title">Hóa đơn điện tử mới nhất</h3>
                <button className="btn ghost xs" onClick={() => nav('/invoices')}>Xem tất cả</button>
              </div>
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Ký hiệu / Số</th>
                      <th>Người mua</th>
                      <th className="right">Tổng tiền</th>
                      <th>Trạng thái</th>
                    </tr>
                  </thead>
                  <tbody>
                    {recentInvoices.length === 0 && (
                      <tr><td colSpan={4} className="center muted" style={{ padding: 16 }}>Chưa có hóa đơn.</td></tr>
                    )}
                    {recentInvoices.map(i => (
                      <tr key={i.id} className="clickable" onClick={() => nav('/invoices')}>
                        <td className="mono"><b>{i.symbol}</b> · {i.no || '—'}</td>
                        <td>{i.buyerName}</td>
                        <td className="right"><b>{fmtMoney(i.total)}</b></td>
                        <td><StatusBadge value={i.status} textOverride={i.statusText} cssOverride={i.statusCss} /></td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>

            <div className="card">
              <div className="card-header">
                <h3 className="card-title">Thống kê theo Loại &amp; Bản quyền ({summary?.mst || '0101243150'})</h3>
                <button className="btn ghost xs" onClick={() => nav('/reports')}>Báo cáo chi tiết</button>
              </div>
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Loại báo cáo</th>
                      <th className="right">SL cấp</th>
                      <th className="right">Đã dùng</th>
                      <th className="right">Còn lại</th>
                      <th className="right">Giá trị sau VAT</th>
                    </tr>
                  </thead>
                  <tbody>
                    {(!summary?.rows || summary.rows.length === 0) && (
                      <tr><td colSpan={5} className="center muted" style={{ padding: 16 }}>Chưa có dữ liệu tổng hợp.</td></tr>
                    )}
                    {(summary?.rows || []).map((r, idx) => (
                      <tr key={idx}>
                        <td className="mono"><b>{r.reportType || 'ALL'}</b></td>
                        <td className="right">{fmtNum(r.totalQty)}</td>
                        <td className="right">{fmtNum(r.totalQtyUsed)}</td>
                        <td className="right">{fmtNum(r.qtyRemain)}</td>
                        <td className="right">{fmtMoney(r.totalAmontAfterVAT)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          </div>
        </>
      )}
    </div>
  )
}
