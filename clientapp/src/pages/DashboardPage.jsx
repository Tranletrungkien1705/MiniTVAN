/**
 * DashboardPage.jsx — Bảng điều hành Tổng quan VinaTVAN Enterprise.
 * Hiển thị KPI điều hành, Biểu đồ cột phát hành theo tháng/NNT, Biểu đồ Donut trạng thái CQT,
 * và Luồng nhật ký truyền nhận dữ liệu Tổng cục Thuế theo thời gian thực.
 */
import React, { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { api, fmtDateTime, fmtMoney, fmtNum } from '../api'
import { EnterpriseBarChart, EnterpriseDonutChart, Icon } from '../components/EnterprisePrimitives'
import { ExportActions, Flash, Modal, StatusBadge } from '../components/UiKit'

/**
 * Trang tổng quan điều hành TVAN.
 */
export default function DashboardPage() {
  const nav = useNavigate()
  const [dash, setDash] = useState(null)
  const [summary, setSummary] = useState(null)
  const [lic, setLic] = useState(null)
  const [analytics, setAnalytics] = useState(null)
  const [recentInvoices, setRecentInvoices] = useState([])
  const [barMode, setBarMode] = useState('monthly')
  const [loading, setLoading] = useState(true)
  const [err, setErr] = useState('')
  const [pickedMsg, setPickedMsg] = useState(null)

  const load = async () => {
    setLoading(true); setErr('')
    try {
      const [d, s, l, a, invs] = await Promise.all([
        api.dashboard(),
        api.dashboardSummary().catch(() => null),
        api.dashboardLicense().catch(() => null),
        api.dashboardAnalytics().catch(() => null),
        api.invoicesSearch({ page: 1, pageSize: 8 }).catch(() => ({ items: [] })),
      ])
      setDash(d)
      setSummary(s)
      setLic(l)
      setAnalytics(a)
      setRecentInvoices(invs.items || [])
    } catch (e) {
      setErr(e.message)
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => { load() }, [])

  const barData = barMode === 'monthly'
    ? (analytics?.monthly || []).map(m => ({ label: m.label, value: m.count, color: '#1d4ed8' }))
    : (analytics?.byNnt || []).map(n => ({ label: n.label, value: n.count, color: '#0284c7' }))

  const st = analytics?.statusCounts || {}
  const donutSlices = [
    { label: 'CQT đã cấp mã', value: st.accepted ?? dash?.accepted ?? 0, color: '#059669' },
    { label: 'Đang gửi TCT', value: st.sent ?? dash?.sent ?? 0, color: '#0284c7' },
    { label: 'Hóa đơn nháp', value: st.draft ?? 0, color: '#d97706' },
    { label: 'CQT từ chối', value: st.rejected ?? dash?.rejected ?? 0, color: '#dc2626' },
    { label: 'Đã hủy / Thu hồi', value: st.cancelled ?? 0, color: '#64748b' },
  ]

  const recentMsgs = analytics?.recentMessages || []

  return (
    <div>
      <div className="card" style={{ padding: '16px 20px' }}>
        <div style={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', justifyContent: 'space-between', gap: 12 }}>
          <div>
            <h1 className="card-title" style={{ fontSize: 18 }}>Tổng quan Điều hành Truyền nhận &amp; Hóa đơn Điện tử</h1>
            <div className="muted">Giám sát phát hành hóa đơn theo chuẩn Nghị định 123/2020/NĐ-CP &amp; Thông tư 78/2021/TT-BTC</div>
          </div>
          <div className="row">
            <ExportActions
              onExcel={() => api.exportTvanExcel()}
              onPdf={() => api.exportTvanPdf('', { inline: true })}
              onError={m => setErr(m)}
            />
            <button type="button" className="btn ghost sm" onClick={load}>Làm mới số liệu</button>
            <button type="button" className="btn sm" onClick={() => nav('/invoices')}>+ Lập Hóa đơn ĐT</button>
          </div>
        </div>
      </div>

      {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}

      {loading && !dash ? (
        <div className="card muted">Đang tổng hợp số liệu điều hành...</div>
      ) : (
        <>
          <div className="kpi-grid">
            <div className="kpi" onClick={() => nav('/nnts')}>
              <div className="kpi-top">
                <span className="kpi-label">Người nộp thuế (NNT)</span>
                <div className="kpi-icon"><Icon name="building" size={16} /></div>
              </div>
              <div className="kpi-val">{fmtNum(dash?.nnts)}</div>
              <div className="kpi-sub">
                <span>{fmtNum(dash?.registered)} NNT đã đăng ký TCT</span>
                <span className="delta-up">Hoạt động</span>
              </div>
            </div>

            <div className="kpi" onClick={() => nav('/invoices')}>
              <div className="kpi-top">
                <span className="kpi-label">Tổng số Hóa đơn ĐT</span>
                <div className="kpi-icon"><Icon name="order" size={16} /></div>
              </div>
              <div className="kpi-val">{fmtNum(dash?.invoices)}</div>
              <div className="kpi-sub">
                <span>{fmtNum(dash?.sent)} hóa đơn chờ CQT</span>
                <span className="pill">TT78</span>
              </div>
            </div>

            <div className="kpi" onClick={() => nav('/invoices')}>
              <div className="kpi-top">
                <span className="kpi-label">CQT đã cấp mã</span>
                <div className="kpi-icon" style={{ background: 'var(--ok-bg)', color: 'var(--ok)' }}><Icon name="shield" size={16} /></div>
              </div>
              <div className="kpi-val" style={{ color: 'var(--ok)' }}>{fmtNum(dash?.accepted)}</div>
              <div className="kpi-sub">
                <span>Từ chối: {fmtNum(dash?.rejected)}</span>
                <span className="delta-up">Hợp lệ</span>
              </div>
            </div>

            <div className="kpi" onClick={() => nav('/invoices')}>
              <div className="kpi-top">
                <span className="kpi-label">Doanh số đã cấp mã</span>
                <div className="kpi-icon"><Icon name="finance" size={16} /></div>
              </div>
              <div className="kpi-val" style={{ color: 'var(--brand)', fontSize: 19 }}>{fmtMoney(dash?.acceptedValue)}</div>
              <div className="kpi-sub">
                <span>Tổng giá trị thanh toán</span>
                <span>→</span>
              </div>
            </div>

            <div className="kpi" onClick={() => nav('/register-service')}>
              <div className="kpi-top">
                <span className="kpi-label">Quỹ số Hóa đơn còn lại</span>
                <div className="kpi-icon" style={{ background: 'var(--warn-bg)', color: 'var(--warn)' }}><Icon name="layers" size={16} /></div>
              </div>
              <div className="kpi-val" style={{ color: 'var(--warn)' }}>{fmtNum(lic?.totalQtyRemain ?? lic?.license?.qty)}</div>
              <div className="kpi-sub">
                <span className="mono">MST: {lic?.mst || '0101243150'}</span>
                <span>Nạp thêm →</span>
              </div>
            </div>
          </div>

          <div className="charts-grid">
            <div className="card" style={{ marginBottom: 0 }}>
              <div className="card-header">
                <div>
                  <h3 className="card-title">Sản lượng Hóa đơn Phát hành</h3>
                  <div className="muted">Thống kê theo {barMode === 'monthly' ? '6 tháng gần nhất' : 'đơn vị Người nộp thuế (NNT)'}</div>
                </div>
                <div className="row">
                  <button type="button" className={`btn xs ${barMode === 'monthly' ? '' : 'ghost'}`} onClick={() => setBarMode('monthly')}>Theo tháng</button>
                  <button type="button" className={`btn xs ${barMode === 'nnt' ? '' : 'ghost'}`} onClick={() => setBarMode('nnt')}>Theo NNT</button>
                </div>
              </div>
              <EnterpriseBarChart data={barData} height={210} color="#1d4ed8" />
            </div>

            <div className="card" style={{ marginBottom: 0 }}>
              <div className="card-header">
                <div>
                  <h3 className="card-title">Trạng thái Hóa đơn &amp; Mã CQT</h3>
                  <div className="muted">Tỷ trọng xử lý toàn hệ thống</div>
                </div>
              </div>
              <EnterpriseDonutChart slices={donutSlices} centerLabel="Hóa đơn" />
            </div>
          </div>

          <div className="dash-grid-2">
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
                      <tr key={i.id} className="clickable" onClick={() => nav(`/invoices?id=${i.id}`)}>
                        <td className="mono"><b>{i.symbol}</b> · {i.no || '—'}</td>
                        <td>{i.buyerName}</td>
                        <td className="right tnum"><b>{fmtMoney(i.total)}</b></td>
                        <td><StatusBadge value={i.status} textOverride={i.statusText} cssOverride={i.statusCss} /></td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>

            <div className="card">
              <div className="card-header">
                <h3 className="card-title">Luồng Truyền nhận Tổng cục Thuế</h3>
                <button className="btn ghost xs" onClick={() => nav('/catalog/log-truyen-nhan')}>Nhật ký chi tiết</button>
              </div>
              <div className="table-wrap" style={{ marginBottom: 14 }}>
                <table>
                  <thead>
                    <tr>
                      <th>Chiều</th>
                      <th>Mã TĐ</th>
                      <th>Nội dung phản hồi</th>
                      <th>Thời gian</th>
                    </tr>
                  </thead>
                  <tbody>
                    {recentMsgs.length === 0 && (
                      <tr><td colSpan={4} className="center muted" style={{ padding: 14 }}>Chưa có thông điệp TCT.</td></tr>
                    )}
                    {recentMsgs.map((m, idx) => (
                      <tr key={idx} className="clickable" onClick={() => setPickedMsg(m)}>
                        <td><span className={`badge ${m.dir === 'TCT phản hồi' ? 'success' : 'info'}`}>{m.dir}</span></td>
                        <td className="mono"><b>{m.code || '—'}</b></td>
                        <td>{m.text}</td>
                        <td className="muted tnum" style={{ fontSize: 11.5 }}>{fmtDateTime(m.createdAt)}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>

              <div className="section-h">Tổng hợp Bản quyền ({summary?.mst || '0101243150'})</div>
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Loại</th>
                      <th className="right">Đã cấp</th>
                      <th className="right">Đã dùng</th>
                      <th className="right">Còn lại</th>
                    </tr>
                  </thead>
                  <tbody>
                    {(summary?.rows || []).map((r, idx) => (
                      <tr key={idx} className="clickable" onClick={() => nav('/register-service')}>
                        <td className="mono"><b>{r.reportType || 'ALL'}</b></td>
                        <td className="right tnum">{fmtNum(r.totalQty)}</td>
                        <td className="right tnum">{fmtNum(r.totalQtyUsed)}</td>
                        <td className="right tnum"><b>{fmtNum(r.qtyRemain)}</b></td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          </div>
        </>
      )}

      {pickedMsg && (
        <Modal
          title="Chi tiết Thông điệp Truyền nhận CQT"
          onClose={() => setPickedMsg(null)}
          footer={
            <>
              <button type="button" className="btn ghost sm" onClick={() => { setPickedMsg(null); nav('/catalog/log-truyen-nhan') }}>Mở Nhật ký Truyền nhận</button>
              <button type="button" className="btn gray sm" onClick={() => setPickedMsg(null)}>Đóng</button>
            </>
          }
        >
          <div className="dl">
            <div className="dl-item"><span className="k">Chiều truyền</span><span className="v">{pickedMsg.dir}</span></div>
            <div className="dl-item"><span className="k">Mã thông điệp</span><span className="v mono">{pickedMsg.code || '—'}</span></div>
            <div className="dl-item"><span className="k">Thời gian</span><span className="v tnum">{fmtDateTime(pickedMsg.createdAt)}</span></div>
            <div className="dl-item" style={{ gridColumn: '1 / -1' }}><span className="k">Nội dung phản hồi</span><span className="v">{pickedMsg.text}</span></div>
          </div>
        </Modal>
      )}
    </div>
  )
}
