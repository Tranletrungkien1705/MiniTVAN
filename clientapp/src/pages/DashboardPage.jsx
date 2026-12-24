/** Trang chủ MiniTVAN: trạm truyền tin tới cơ quan thuế, mỗi chùm sáng là một hàng đợi hóa đơn. */
import React, { useMemo, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { api, fmtDateTime, fmtMoney, fmtNum } from '../api'
import { Modal } from '../components/UiKit'
import { Part, useSources } from '../components/DashPart'
import { VinaScene } from '../scene/VinaScene'
import { VinaWorkflowMap, useVinaPageExport } from '../vinacore-ui/index.js'

const SOURCES = {
  dash: () => api.dashboard(), lic: () => api.dashboardLicense(), stats: () => api.dashboardAnalytics(),
  hilo: () => api.hiloQueue({}), invoices: () => api.invoicesSearch({ page: 1, pageSize: 7 })
}
const QUEUES = [['draft', 'Nháp', '#f2c14e', 0], ['sent', 'Chờ phản hồi', '#5fd4ff', 1], ['accepted', 'Đã cấp mã', '#4fe0a8', 2], ['rejected', 'Bị từ chối', '#ff6b57', 3], ['cancelled', 'Đã hủy', '#a9b8c6', 4]]
const TONE = { 0: 'wait', 1: 'move', 2: 'good', 3: 'bad', 4: 'off' }

export default function DashboardPage() {
  const nav = useNavigate()
  const [of, part] = useSources(SOURCES)
  const [pickedMsg, setPickedMsg] = useState(null)
  const dash = of('dash'); const lic = of('lic'); const stats = of('stats'); const hiloSummary = of('hilo')?.summary
  const st = stats?.statusCounts || {}
  const summaryRemain = lic?.totalQtyRemain ?? lic?.license?.qty

  useVinaPageExport({
    label: 'Tổng quan Điều hành TVAN',
    onExcel: () => api.exportTvanExcel().catch(e => window.alert(e.message)),
    onPdf: () => api.exportTvanPdf('', { inline: true }).catch(e => window.alert(e.message)),
  }, [])

  const workflowSteps = useMemo(() => {
    const quotaRemain = lic?.totalQtyRemain ?? lic?.license?.qty
    const pendingNnt = Math.max(0, (dash?.nnts ?? 0) - (dash?.registered ?? 0))
    const draftCount = st.draft ?? 0
    const hiloTotal = hiloSummary
      ? (hiloSummary.accepted202 ?? 0) + (hiloSummary.accepted203 ?? 0) + (hiloSummary.rejected204 ?? 0)
      : (dash?.sent ?? 0)
    const err204Count = (hiloSummary?.rejected204 ?? dash?.rejected ?? 0) + (hiloSummary?.notice301 ?? 0)
    const retryCount = hiloSummary?.retryPending ?? dash?.rejected ?? 0

    return [
      {
        id: 'tvan-b1',
        stepNo: 1,
        phase: 'input',
        title: 'Khai báo Tổ chức TCGP/TCTN & MST',
        subtitle: 'Quản lý danh sách NNT, chữ ký số & đăng ký TCT',
        role: 'Quản trị',
        count: dash ? dash.nnts : '…',
        pendingCount: dash ? pendingNnt : undefined,
        status: pendingNnt > 0 ? 'warn' : undefined,
        countLabel: dash ? 'NNT' : '',
        to: '/nnts',
      },
      {
        id: 'tvan-b2',
        stepNo: 2,
        phase: 'input',
        title: 'Cấp phép Quota & Dải số',
        subtitle: 'Cấp phát quỹ số hóa đơn, gói bản quyền & VNPay',
        role: 'Vận hành',
        count: lic ? (quotaRemain ?? 0) : '…',
        status: quotaRemain !== undefined && quotaRemain <= 50 ? 'warn' : undefined,
        countLabel: lic ? 'quỹ số' : '',
        to: '/register-service',
        passLabel: 'Tiếp nhận HĐĐT',
        passRoute: '/invoices',
        failLabel: 'Gia hạn Quota / VNPay',
        failRoute: '/register-service',
      },
      {
        id: 'tvan-b3',
        stepNo: 3,
        phase: 'process',
        title: 'Tiếp nhận XML TT78/NĐ70',
        subtitle: 'Tiếp nhận hóa đơn 1VAT / NVAT & ký lô phát hành',
        role: 'Kế toán',
        count: dash ? dash.invoices : '…',
        pendingCount: dash ? draftCount : undefined,
        status: draftCount > 0 ? 'warn' : undefined,
        countLabel: dash ? 'HĐ' : '',
        to: '/invoices',
        passLabel: 'Kiểm định 12 tiêu chí',
        passRoute: '/hilo-inspector',
        failLabel: 'Mẫu HĐ / Sửa Nháp',
        failRoute: '/temp-invoices',
      },
      {
        id: 'tvan-b4',
        stepNo: 4,
        phase: 'approve',
        title: 'Kiểm định 12 tiêu chí & Ký số',
        subtitle: 'Kiểm tra XML TT78 2.1.0 & xác thực chữ ký XAdES-BES',
        role: 'Kiểm soát',
        count: dash ? hiloTotal : '…',
        countLabel: dash ? 'kiểm định' : '',
        to: '/hilo-inspector',
        passLabel: 'Truyền CQT (100→103)',
        passRoute: '/catalog/log-truyen-nhan',
        failLabel: 'Xử lý Mã lỗi 204',
        failRoute: '/hilo-inspector?code=204',
      },
      {
        id: 'tvan-b5',
        stepNo: 5,
        phase: 'process',
        title: 'Truyền nhận CQT (100→102→103) & Hàng đợi Outbox',
        subtitle: 'Theo dõi thông điệp TD400 & nhật ký truyền Tổng cục Thuế',
        role: 'TCTN',
        count: dash ? (dash.accepted ?? 0) : '…',
        pendingCount: dash ? (dash.sent ?? 0) : undefined,
        countLabel: dash ? 'đã cấp' : '',
        to: '/catalog/log-truyen-nhan',
        passLabel: 'Tra cứu Mã CQT',
        passRoute: '/lookup',
        failLabel: 'Phản hồi 204 / 04SS',
        failRoute: '/hilo-inspector?code=204',
      },
      {
        id: 'tvan-b6',
        stepNo: 6,
        phase: 'finance',
        title: 'Xử lý Phản hồi 202/204 & 04/SS',
        subtitle: 'Retry thông điệp lỗi 204 & lập biên bản điều chỉnh/hủy',
        role: 'Thuế',
        count: dash ? err204Count : '…',
        pendingCount: dash ? retryCount : undefined,
        status: retryCount > 0 ? 'danger' : undefined,
        countLabel: dash ? '204/04SS' : '',
        to: '/hilo-inspector?code=204',
        passLabel: 'Báo cáo BC-26/AC',
        passRoute: '/reports',
        failLabel: 'Hàng đợi DLQ & Biên bản',
        failRoute: '/webhook-dlq',
      },
      {
        id: 'tvan-b7',
        stepNo: 7,
        phase: 'done',
        title: 'BC-26/AC, BK-01/GTGT & Nhật ký CQT',
        subtitle: 'Xuất báo cáo sử dụng hóa đơn, bảng kê GTGT & CSV',
        role: 'Quản lý',
        count: 4,
        countLabel: 'báo cáo',
        to: '/reports',
      },
    ]
  }, [dash, lic, st.draft, hiloSummary])

  const scene = useMemo(() => ({ items: stats ? QUEUES.map(([key, label, color]) => ({ label, color, value: stats.statusCounts[key] ?? 0 })) : [] }), [stats])
  const months = stats?.monthly || []
  const top = Math.max(1, ...months.map(m => m.count))
  const jobs = [
    ['hilo', hiloSummary?.rejected204, 'thông điệp lỗi 204 cần sửa', '/hilo-inspector?code=204'],
    ['hilo', hiloSummary?.retryPending, 'thông điệp chờ gửi lại', '/webhook-dlq'],
    ['dash', dash && Math.max(0, dash.nnts - dash.registered), 'người nộp thuế chưa đăng ký', '/nnts'],
    ['lic', summaryRemain, 'số hóa đơn còn trong quỹ', '/register-service'],
  ]

  return (
    <div className="ct" data-dash="chan-troi">
      <section className="ct-sky">
        <VinaScene className="ct-scene" label="Trạm truyền tin, mỗi chùm sáng là một hàng đợi hóa đơn" load={() => import('../scene/satellite.js')} data={scene}
          items={scene.items.map(x => ({ label: x.label, note: `${fmtNum(x.value)} hóa đơn` }))} onPick={i => nav(`/invoices?status=${QUEUES[i][3]}`)} />
        <div className="ct-hero">
          <h2>Bản tin chờ phản hồi</h2>
          <Part {...part('stats')} height={120}><p className="ct-number">{fmtNum(st.sent)}</p></Part>
          <Part {...part('dash')} height={26}><p className="ct-line">{`${fmtNum(dash?.accepted)} trên ${fmtNum(dash?.invoices)} hóa đơn đã có mã, giá trị ${fmtMoney(dash?.acceptedValue)}`}</p></Part>
          <p className="ct-go"><Link to="/invoices/new">Lập hóa đơn</Link><Link to="/catalog/log-truyen-nhan">Nhật ký truyền nhận</Link></p>
        </div>
      </section>

      <div className="ct-land">
        <ul className="ct-jobs">{jobs.map(([src, n, label, to]) => <li key={label}><Part {...part(src)} height={64}><Link to={to}><strong>{fmtNum(n)}</strong>{label}</Link></Part></li>)}</ul>

        <section>
          <header className="ct-head"><h3>Truyền nhận với cơ quan thuế</h3><Link to="/catalog/log-truyen-nhan">Xem tất cả</Link></header>
          <Part {...part('stats')} height={340}>
            {stats?.recentMessages?.length === 0 && <p>Chưa có thông điệp nào.</p>}
            <ol className="ct-log">{(stats?.recentMessages || []).slice(0, 6).map(m => (
              <li key={m.id}><button type="button" onClick={() => setPickedMsg(m)}><time>{fmtDateTime(m.createdAt)}</time><span className={m.dir === 'TCT phản hồi' ? 'in' : 'out'}>{m.dir === 'TCT phản hồi' ? 'Nhận' : 'Gửi'}</span><b>{m.code || '—'}</b><span className="txt">{m.text}</span></button></li>
            ))}</ol>
          </Part>
        </section>

        <section className="ct-two">
          <div>
            <header className="ct-head"><h3>Hóa đơn sáu tháng</h3></header>
            <Part {...part('stats')} height={230}>
              <div className="ct-bars">{months.map(m => <div key={m.key} title={`${m.label}: ${m.count} hóa đơn, ${fmtMoney(m.value)}`}><b>{fmtNum(m.count)}</b><i style={{ height: `${(m.count / top) * 100}%` }}><u style={{ height: `${m.count ? (m.accepted / m.count) * 100 : 0}%` }} /></i><span>{m.label}</span></div>)}</div>
              <p className="ct-key"><i className="a" />đã cấp mã <i className="b" />chưa cấp mã</p>
            </Part>
          </div>
          <div>
            <header className="ct-head"><h3>Hóa đơn mới nhất</h3><Link to="/invoices">Danh sách</Link></header>
            <Part {...part('invoices')} height={300}>
              {of('invoices')?.items?.length === 0 && <p>Chưa có hóa đơn nào.</p>}
              <ul className="ct-inv">{(of('invoices')?.items || []).map(i => <li key={i.id}><Link to={`/invoices/${i.id}`}><span>{i.buyerName || 'Chưa có người mua'}</span><b>{fmtMoney(i.total)}</b><small>{`${i.symbol} ${i.no || 'chưa có số'}`}</small><small className={TONE[i.status] || 'off'}>{i.statusText || (QUEUES[i.status] || [])[1]}</small></Link></li>)}</ul>
            </Part>
          </div>
        </section>

        <VinaWorkflowMap
          title="Quy trình truyền nhận"
          steps={workflowSteps}
          activeStepId="tvan-b3"
          onSelectStep={(step) => {
            const target = step?.route || step?.to
            if (target) nav(target)
          }}
        />
      </div>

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
