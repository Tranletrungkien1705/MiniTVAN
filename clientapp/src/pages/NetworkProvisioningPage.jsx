/**
 * NetworkProvisioningPage.jsx — Trung tâm Cấp phát Network (ToolGenNetWork 11 bước)
 * & Tích hợp Hệ sinh thái TVAN mở rộng (17 controller: Mst_OrgCKS, Log_NKTN, Mst_TVANInteg,
 * OSEFYTVAN, OSHiloTVAN, OSAccounting, ELTSSyncManual, invoiceHub, DynamicComma, SortColumn, MessageTemplate, Mst_Order).
 */
import React, { useEffect, useState } from 'react'
import { api, buildTableExportPayload, fmtDateTime, fmtMoney, fmtNum } from '../api'
import { Icon } from '../components/EnterprisePrimitives'
import { Flash, Modal, Pager, RecordDetailModal, StatusBadge } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/index.js'

const TABS = [
  { key: 'gen', label: 'Cấp phát Network (ToolGenNetWork 11 bước)' },
  { key: 'cks', label: 'Chữ ký số Tập trung (Mst_OrgCKS)' },
  { key: 'logs', label: 'Nhật ký Thuế (Log_NKTN & invoiceHub)' },
  { key: 'integ', label: 'Tích hợp Đối tác (EFY / Hilo / ERP / ELTS)' },
  { key: 'config', label: 'Cấu hình Hóa đơn & Danh mục TVAN' },
]

export default function NetworkProvisioningPage() {
  const [tab, setTab] = useState('gen')
  const [overview, setOverview] = useState(null)
  const [msg, setMsg] = useState(null)
  const [loading, setLoading] = useState(false)

  // Pagination & Search shared helpers
  const [q, setQ] = useState('')
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(15)
  const [total, setTotal] = useState(0)

  // Tab 1: ToolGenNetWork
  const [networks, setNetworks] = useState([])
  const [jobs, setJobs] = useState([])
  const [seqs, setSeqs] = useState([])
  const [licenses, setLicenses] = useState([])
  const [lastSteps, setLastSteps] = useState([])
  const [genForm, setGenForm] = useState({
    mst: '',
    orgName: '',
    email: '',
    solutionCode: 'HDDT',
    packageCode: 'TVAN_PRO_1000',
    licenseQty: 1000,
    networkId: ''
  })
  const [licForm, setLicForm] = useState({ mst: '0101243150', qty: 500, userCode: '' })
  const [detailRec, setDetailRec] = useState(null)
  const [netModal, setNetModal] = useState(null)

  // Tab 2: CKS
  const [cksRows, setCksRows] = useState([])
  const [cksModal, setCksModal] = useState(null)

  // Tab 3: Log_NKTN & invoiceHub
  const [logRows, setLogRows] = useState([])
  const [logFilters, setLogFilters] = useState({ typeCode: '', messageStatus: '', mstSeller: '' })
  const [hubLog, setHubLog] = useState(null)

  // Tab 4: TVANInteg, OSEFYTVAN & Gateways
  const [integRows, setIntegRows] = useState([])
  const [osEfyRows, setOsEfyRows] = useState([])
  const [osEfyModal, setOsEfyModal] = useState(null)
  const [extLogs, setExtLogs] = useState([])
  const [orgs, setOrgs] = useState([])
  const [integModal, setIntegModal] = useState(null)
  const [gwForm, setGwForm] = useState({ mst: '0101243150', invoiceNo: '00000001', networkId: 'NET0001' })

  // Tab 5: Config subtabs
  const [cfgSub, setCfgSub] = useState('message-templates')
  const [cfgRows, setCfgRows] = useState([])
  const [cfgModal, setCfgModal] = useState(null)

  const flash = (ok, text) => {
    setMsg({ ok, text })
    if (ok) setTimeout(() => setMsg(null), 5000)
  }

  const loadOverview = async () => {
    try {
      const r = await api.npOverview()
      setOverview(r.data)
    } catch {}
  }

  const loadTab = async (t = tab, p = page, ps = pageSize, kw = q, sub = cfgSub) => {
    setLoading(true)
    try {
      if (t === 'gen') {
        const [netRes, jobRes, seqRes, licRes] = await Promise.all([
          api.npNetworks({ q: kw, page: p, pageSize: ps }),
          api.npJobs({ q: kw, page: 1, pageSize: 15 }),
          api.npSequences(),
          api.npLicenses({ q: kw, page: 1, pageSize: 15 }),
        ])
        setNetworks(netRes.items || [])
        setTotal(netRes.total || 0)
        setJobs(jobRes.items || [])
        setSeqs(seqRes.items || [])
        setLicenses(licRes.items || [])
      } else if (t === 'cks') {
        const r = await api.tvanExtraCksList({ q: kw, page: p, pageSize: ps })
        setCksRows(r.items || [])
        setTotal(r.total || 0)
      } else if (t === 'logs') {
        const r = await api.tvanExtraLogNktnList({ q: kw, ...logFilters, page: p, pageSize: ps })
        setLogRows(r.items || [])
        setTotal(r.total || 0)
      } else if (t === 'integ') {
        const [iRes, efyRes, lRes, oRes] = await Promise.all([
          api.tvanExtraTvanIntegList({ q: kw, page: p, pageSize: ps }),
          api.tvanExtraOsEfyList({ q: kw, page: 1, pageSize: 25 }),
          api.extExternalLogs({ q: kw, page: 1, pageSize: 15 }),
          api.extOrganizations({ q: kw, page: 1, pageSize: 15 }),
        ])
        setIntegRows(iRes.items || [])
        setOsEfyRows(efyRes.items || [])
        setTotal(iRes.total || 0)
        setExtLogs(lRes.items || [])
        setOrgs(oRes.items || [])
      } else if (t === 'config') {
        let r
        if (sub === 'dynamic-comma') r = await api.extDynamicCommas()
        else if (sub === 'sort-columns') r = await api.extSortColumns({ q: kw, page: p, pageSize: ps })
        else if (sub === 'type-codes') r = await api.extTypeCodes({ q: kw, page: p, pageSize: ps })
        else if (sub === 'payment-methods') r = await api.npPaymentMethods({ q: kw, page: p, pageSize: ps })
        else if (sub === 'solutions') r = await api.npSolutions({ q: kw, page: p, pageSize: ps })
        else if (sub === 'orders') r = await api.extOrders({ q: kw, page: p, pageSize: ps })
        else r = await api.extMsgTemplates({ q: kw, page: p, pageSize: ps })
        setCfgRows(r.items || [])
        setTotal(r.total || (r.items || []).length)
      }
    } catch (e) {
      flash(false, e.message)
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => { loadOverview() }, [])
  useEffect(() => {
    setPage(1)
    loadTab(tab, 1, pageSize, q, cfgSub)
  }, [tab, cfgSub])
  useEffect(() => {
    loadTab(tab, page, pageSize, q, cfgSub)
  }, [page, pageSize])

  const buildCurrentExport = () => {
    if (tab === 'gen') {
      return buildTableExportPayload('Danh sách Network & Tenant ToolGenNetWork', networks, [
        { key: 'networkID', label: 'NetworkID' },
        { key: 'networkName', label: 'Tên đơn vị' },
        { key: 'mst', label: 'MST' },
        { key: 'orgIDSln', label: 'OrgIDSln' },
        { key: 'wsUrlAddr', label: 'WS Endpoint' },
        { key: 'provisionStep', label: 'Bước cấp phát' },
        { key: 'flagActive', label: 'Trạng thái' },
      ], `Tổng ${total} mạng lưới`, 'toolgennetwork-networks')
    }
    if (tab === 'cks') {
      return buildTableExportPayload('Danh sách Chứng thư số (Mst_OrgCKS)', cksRows, [
        { key: 'mst', label: 'MST' },
        { key: 'nntName', label: 'Đơn vị NNT' },
        { key: 'caNumber', label: 'Số Serial CKS' },
        { key: 'caOrg', label: 'Nhà cung cấp CA' },
        { key: 'caEffDTimeUtcStart', label: 'Hiệu lực từ' },
        { key: 'caEffDTimeUtcEnd', label: 'Hiệu lực đến' },
        { key: 'flagActive', label: 'TT' },
      ], `Tổng ${total} chứng thư số`, 'mst-org-cks')
    }
    if (tab === 'logs') {
      return buildTableExportPayload('Nhật ký Truyền nhận Thông điệp Thuế (Log_NKTN)', logRows, [
        { key: 'messageRefCode', label: 'Mã tham chiếu' },
        { key: 'messageAction', label: 'Hành động' },
        { key: 'mstSeller', label: 'MST Bán' },
        { key: 'invoiceCode', label: 'Mã HĐ' },
        { key: 'typeCode', label: 'Loại TĐ' },
        { key: 'messageStatus', label: 'Trạng thái' },
        { key: 'messageResult', label: 'Kết quả TCT' },
      ], `Tổng ${total} bản ghi Log_NKTN`, 'log-nktn')
    }
    if (tab === 'integ') {
      return buildTableExportPayload('Cấu hình Tích hợp TVAN (Mst_TVANInteg)', integRows, [
        { key: 'orgCode', label: 'MST Đơn vị' },
        { key: 'networkID', label: 'NetworkID' },
        { key: 'msttctN_In', label: 'MST TCTN Vào' },
        { key: 'msttctN_Out', label: 'MST TCTN Ra' },
        { key: 'integrationMode', label: 'Chế độ Tích hợp' },
        { key: 'endpointUrl', label: 'Endpoint URL' },
        { key: 'flagActive', label: 'TT' },
      ], `Tổng ${total} cấu hình`, 'mst-tvan-integ')
    }
    return buildTableExportPayload(`Cấu hình TVAN (${cfgSub})`, cfgRows, null, `Tổng ${total} bản ghi`, `tvan-config-${cfgSub}`)
  }

  useVinaPageExport({
    label: `Cấp phát Network (${tab})`,
    onExcel: () => api.exportTableExcel(buildCurrentExport()).catch(e => flash(false, e.message)),
    onPdf: () => api.exportTablePdf(buildCurrentExport(), { inline: true }).catch(e => flash(false, e.message)),
  }, [tab, cfgSub, networks, cksRows, logRows, integRows, cfgRows, total])

  const handleRunGenNetwork = async (e) => {
    e.preventDefault()
    try {
      const r = await api.tvanExtraGenNetworkProvision({
        ...genForm,
        licenseQty: Number(genForm.licenseQty) || 1000
      })
      flash(true, r.msg)
      try {
        setLastSteps(JSON.parse(r.job?.stepLogJson || '[]'))
      } catch { setLastSteps([]) }
      setGenForm({ mst: '', orgName: '', email: '', solutionCode: 'HDDT', packageCode: 'TVAN_PRO_1000', licenseQty: 1000, networkId: '' })
      loadOverview()
      loadTab('gen', 1, pageSize, q, cfgSub)
    } catch (ex) {
      flash(false, ex.message)
    }
  }

  const handleAllocateLicense = async (e) => {
    e.preventDefault()
    try {
      const r = await api.npAllocateLicense({ ...licForm, qty: Number(licForm.qty) || 500 })
      flash(true, r.msg)
      loadOverview()
      loadTab('gen', page, pageSize, q, cfgSub)
    } catch (ex) {
      flash(false, ex.message)
    }
  }

  const runGatewayAction = async (fn, label) => {
    try {
      const r = await fn()
      flash(true, r.msg || `${label} thành công.`)
      loadOverview()
      loadTab(tab, page, pageSize, q, cfgSub)
    } catch (ex) {
      flash(false, ex.message)
    }
  }

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h2 className="card-title">Cấp phát Network (ToolGenNetWork) &amp; Quản trị Hệ sinh thái TVAN</h2>
            <div className="muted">Tích hợp trọn vẹn 14 controller ToolGenNetWork &amp; 17 controller TVAN/WebAdmin mở rộng (Mst_OrgCKS, Log_NKTN, TVANInteg, EFY/Hilo/Accounting/ELTS)</div>
          </div>
          <div className="row">
            <button type="button" className="btn ghost sm" onClick={() => { loadOverview(); loadTab() }}>Làm mới</button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        {overview && (
          <div className="kpi-grid" style={{ marginBottom: 14 }}>
            <div className="kpi" onClick={() => setTab('gen')}>
              <div className="kpi-top"><span className="kpi-label">Mạng lưới Network</span><Icon name="layers" size={16} /></div>
              <div className="kpi-val">{fmtNum(overview.networks)}</div>
              <div className="kpi-sub"><span>{fmtNum(overview.activeNetworks)} đang hoạt động · {fmtNum(overview.provisionJobs)} Job 11/11</span></div>
            </div>
            <div className="kpi" onClick={() => setTab('gen')}>
              <div className="kpi-top"><span className="kpi-label">Hạn mức Hóa đơn còn lại</span><Icon name="finance" size={16} /></div>
              <div className="kpi-val">{fmtNum(overview.remainLicenses)}</div>
              <div className="kpi-sub"><span>Tổng cấp phát: {fmtNum(overview.totalLicenses)} số</span></div>
            </div>
            <div className="kpi" onClick={() => setTab('cks')}>
              <div className="kpi-top"><span className="kpi-label">Chứng thư số (CKS)</span><Icon name="key" size={16} /></div>
              <div className="kpi-val">{fmtNum(overview.activeCks)}</div>
              <div className="kpi-sub"><span>Chữ ký số đang kích hoạt</span></div>
            </div>
            <div className="kpi" onClick={() => setTab('logs')}>
              <div className="kpi-top"><span className="kpi-label">Nhật ký Log_NKTN</span><Icon name="chart" size={16} /></div>
              <div className="kpi-val">{fmtNum(overview.logNktn)}</div>
              <div className="kpi-sub"><span>{fmtNum(overview.tvanIntegs)} tuyến tích hợp TVANInteg</span></div>
            </div>
          </div>
        )}

        <div className="tabs">
          {TABS.map(t => (
            <button
              key={t.key}
              type="button"
              className={`tab-btn ${tab === t.key ? 'active' : ''}`}
              onClick={() => { setTab(t.key); setQ('') }}
            >
              {t.label}
            </button>
          ))}
        </div>

        <div className="filter-bar">
          <div className="f-item" style={{ flex: 2 }}>
            <label>Tìm kiếm nhanh trong phân hệ</label>
            <input
              value={q}
              onChange={e => setQ(e.target.value)}
              onKeyDown={e => e.key === 'Enter' && loadTab(tab, 1, pageSize, e.target.value, cfgSub)}
              placeholder="Nhập MST, NetworkID, Serial CKS, Mã thông điệp..."
            />
          </div>
          {tab === 'logs' && (
            <>
              <div className="f-item">
                <label>Loại thông điệp</label>
                <select value={logFilters.typeCode} onChange={e => setLogFilters({ ...logFilters, typeCode: e.target.value })}>
                  <option value="">Tất cả</option>
                  <option value="100">100 (01/ĐKTĐ)</option>
                  <option value="103">103 (Chấp nhận ĐK)</option>
                  <option value="200">200 (Gửi HĐ)</option>
                  <option value="202">202 (Cấp mã CQT)</option>
                  <option value="301">301 (Phản hồi 04/SS)</option>
                </select>
              </div>
              <div className="f-item">
                <label>Trạng thái</label>
                <select value={logFilters.messageStatus} onChange={e => setLogFilters({ ...logFilters, messageStatus: e.target.value })}>
                  <option value="">Tất cả</option>
                  <option value="ACCEPTED">ACCEPTED</option>
                  <option value="SENT">SENT</option>
                  <option value="REJECTED">REJECTED</option>
                </select>
              </div>
            </>
          )}
          <button type="button" className="btn sm" onClick={() => { setPage(1); loadTab(tab, 1, pageSize, q, cfgSub) }}>
            Tìm kiếm
          </button>
        </div>

        {/* TAB 1: TOOLGENNETWORK */}
        {tab === 'gen' && (
          <div>
            <div className="dash-grid-2" style={{ marginBottom: 16 }}>
              <form className="card" style={{ marginBottom: 0 }} onSubmit={handleRunGenNetwork}>
                <div className="section-h" style={{ marginTop: 0 }}>
                  <span>Khởi tạo &amp; Cấp phát Network Mới (11 Bước Tự Động)</span>
                </div>
                <div className="form-grid">
                  <div>
                    <label>Mã số thuế (MST) *</label>
                    <input required value={genForm.mst} onChange={e => setGenForm({ ...genForm, mst: e.target.value })} placeholder="VD: 0109988776" />
                  </div>
                  <div>
                    <label>Tên Doanh nghiệp *</label>
                    <input required value={genForm.orgName} onChange={e => setGenForm({ ...genForm, orgName: e.target.value })} placeholder="Công ty TNHH Thương mại ABC" />
                  </div>
                  <div>
                    <label>Giải pháp (Sys_Solution)</label>
                    <select value={genForm.solutionCode} onChange={e => setGenForm({ ...genForm, solutionCode: e.target.value })}>
                      <option value="HDDT">HDDT — Hóa đơn ĐT TT78</option>
                      <option value="TVAN">TVAN — Truyền nhận CQT 2.1.0</option>
                      <option value="SIGNGATE">SIGNGATE — Ký số HSM</option>
                    </select>
                  </div>
                  <div>
                    <label>Gói License &amp; Số lượng</label>
                    <div className="row" style={{ gap: 6 }}>
                      <input style={{ flex: 1 }} value={genForm.packageCode} onChange={e => setGenForm({ ...genForm, packageCode: e.target.value })} />
                      <input style={{ width: 90 }} type="number" min="50" value={genForm.licenseQty} onChange={e => setGenForm({ ...genForm, licenseQty: e.target.value })} />
                    </div>
                  </div>
                </div>
                <div className="row">
                  <button type="submit" className="btn sm">Chạy Pipeline 11 Bước ToolGenNetWork</button>
                  <button type="button" className="btn ghost sm" onClick={() => setNetModal({ mode: 'create', row: { networkID: '', networkName: '', mst: '', flagActive: '1' } })}>
                    + Thêm MstSv Network thủ công
                  </button>
                </div>
                {lastSteps.length > 0 && (
                  <div style={{ marginTop: 12, padding: 10, background: 'var(--ok-bg)', border: '1px solid var(--ok-border)', borderRadius: 8, fontSize: 12 }}>
                    <b>Kết quả thực thi ToolGenNetWork:</b>
                    {lastSteps.map((s, idx) => <div key={idx}>{s}</div>)}
                  </div>
                )}
              </form>

              <div className="card" style={{ marginBottom: 0 }}>
                <div className="section-h" style={{ marginTop: 0 }}>
                  <span>Cấp phát License &amp; Kích hoạt MST (SeqController + MstActivate)</span>
                </div>
                <form onSubmit={handleAllocateLicense} className="form-grid">
                  <div>
                    <label>MST cần cấp thêm HĐ / kích hoạt *</label>
                    <input required value={licForm.mst} onChange={e => setLicForm({ ...licForm, mst: e.target.value })} />
                  </div>
                  <div>
                    <label>Số lượng cấp thêm</label>
                    <input type="number" min="1" value={licForm.qty} onChange={e => setLicForm({ ...licForm, qty: e.target.value })} />
                  </div>
                  <div className="row" style={{ gridColumn: '1 / -1' }}>
                    <button type="submit" className="btn sm">+ Cấp thêm License</button>
                    <button type="button" className="btn success sm" onClick={() => runGatewayAction(() => api.npActivateMst(licForm.mst), 'Kích hoạt MST')}>
                      Kích hoạt MST lên TCT
                    </button>
                  </div>
                </form>

                <div className="section-h"><span>Bộ đếm Sequence (SeqController)</span></div>
                <div style={{ display: 'flex', flexWrap: 'wrap', gap: 6 }}>
                  {seqs.map(s => (
                    <button
                      key={s.id}
                      type="button"
                      className="btn ghost xs"
                      onClick={() => runGatewayAction(() => api.npNextSeq(s.seqKey), `Cấp số ${s.seqKey}`)}
                      title="Nhấn để cấp số tiếp theo"
                    >
                      {s.seqKey}: <b className="mono">{s.prefix}{String(s.currentValue).padStart(s.paddingLength, '0')}</b> (+1)
                    </button>
                  ))}
                </div>
              </div>
            </div>

            <div className="section-h"><span>Danh sách Network (MstSv_Mst_Network)</span></div>
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>NetworkID</th>
                    <th>Tên đơn vị</th>
                    <th>MST</th>
                    <th>OrgIDSln</th>
                    <th>WS Endpoint</th>
                    <th>Trạng thái cấp phát</th>
                    <th>TT</th>
                    <th>Thao tác</th>
                  </tr>
                </thead>
                <tbody>
                  {networks.map(n => (
                    <tr key={n.id} className="clickable" onDoubleClick={() => setNetModal({ mode: "edit", row: { ...n } })} title="Nhấp đúp để xem chi tiết">
                      <td className="mono"><b>{n.networkID}</b></td>
                      <td>{n.networkName}</td>
                      <td className="mono">{n.mst}</td>
                      <td className="mono" style={{ fontSize: 11.5 }}>{n.orgIDSln}</td>
                      <td className="mono" style={{ fontSize: 11.5 }}>{n.wsUrlAddr}</td>
                      <td><span className="pill">{n.provisionStep}</span></td>
                      <td><StatusBadge value={n.flagActive} /></td>
                      <td>
                        <div className="row">
                          <button type="button" className="btn ghost xs" onClick={() => setNetModal({ mode: 'edit', row: { ...n } })}>Sửa</button>
                          <button type="button" className="btn danger xs" onClick={() => runGatewayAction(() => api.npDeleteNetwork(n.id), 'Xóa Network')}>Xóa</button>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <Pager page={page} pageSize={pageSize} total={total} onPage={setPage} onPageSize={s => { setPageSize(s); setPage(1) }} />

            <div className="section-h"><span>Lịch sử Job ToolGenNetWork (11 bước) &amp; License</span></div>
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Mã Job</th>
                    <th>NetworkID</th>
                    <th>MST</th>
                    <th>Đơn vị</th>
                    <th>Giải pháp / Gói</th>
                    <th className="right">SL License</th>
                    <th>Tiến độ</th>
                    <th>Thời gian</th>
                  </tr>
                </thead>
                <tbody>
                  {jobs.map(j => (
                    <tr key={j.id} className="clickable" onDoubleClick={() => setDetailRec({ title: `Tiến trình ${j.jobCode}`, item: j })} title="Nhấp đúp để xem chi tiết">
                      <td className="mono"><b>{j.jobCode}</b></td>
                      <td className="mono">{j.networkID}</td>
                      <td className="mono">{j.mst}</td>
                      <td>{j.orgName}</td>
                      <td className="mono">{j.solutionCode} / {j.packageCode}</td>
                      <td className="right mono">{fmtNum(j.licenseQty)}</td>
                      <td><StatusBadge value={j.status} textOverride={`${j.currentStep}/11 ${j.status}`} /></td>
                      <td>{fmtDateTime(j.createdAt)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        )}

        {/* TAB 2: MST_ORGCKS */}
        {tab === 'cks' && (
          <div>
            <div className="toolbar">
              <button type="button" className="btn sm" onClick={() => setCksModal({ mode: 'create', row: { mst: '0101243150', caNumber: '', caOrg: 'VNPT-CA', subject: '', flagActive: '1' } })}>
                + Thêm Chứng thư số (Mst_OrgCKS)
              </button>
            </div>
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>MST</th>
                    <th>Đơn vị NNT</th>
                    <th>Số Serial CKS</th>
                    <th>Nhà cung cấp CA</th>
                    <th>Chủ thể (Subject)</th>
                    <th>Hiệu lực</th>
                    <th>TT</th>
                    <th>Thao tác</th>
                  </tr>
                </thead>
                <tbody>
                  {cksRows.map(c => (
                    <tr key={c.id} className="clickable" onDoubleClick={() => setCksModal({ mode: "edit", row: { ...c } })} title="Nhấp đúp để xem chi tiết">
                      <td className="mono"><b>{c.mst}</b></td>
                      <td>{c.nntName}</td>
                      <td className="mono">{c.caNumber}</td>
                      <td><span className="pill">{c.caOrg}</span></td>
                      <td style={{ fontSize: 12 }}>{c.subject}</td>
                      <td className="mono" style={{ fontSize: 11.5 }}>{(c.caEffDTimeUtcStart || '').slice(0, 10)} → {(c.caEffDTimeUtcEnd || '').slice(0, 10)}</td>
                      <td><StatusBadge value={c.flagActive} /></td>
                      <td>
                        <div className="row">
                          <button type="button" className="btn ghost xs" onClick={() => setCksModal({ mode: 'edit', row: { ...c } })}>Sửa</button>
                          <button type="button" className="btn danger xs" onClick={() => runGatewayAction(() => api.tvanExtraCksDelete(c.id), 'Xóa CKS')}>Xóa</button>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <Pager page={page} pageSize={pageSize} total={total} onPage={setPage} onPageSize={s => { setPageSize(s); setPage(1) }} />
          </div>
        )}

        {/* TAB 3: LOG_NKTN & INVOICEHUB */}
        {tab === 'logs' && (
          <div>
            <div className="toolbar">
              <button
                type="button"
                className="btn sm"
                onClick={() => runGatewayAction(() => api.extHubBroadcast({
                  mstSeller: logFilters.mstSeller || '0101243150',
                  messageStatus: 'ACCEPTED',
                  messageResult: '202 - Đồng bộ trạng thái invoiceHub thành công'
                }), 'Phát sự kiện invoiceHub')}
              >
                Phát sự kiện realtime invoiceHub
              </button>
            </div>
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Mã Thông điệp</th>
                    <th>Hành động</th>
                    <th>MST Bán</th>
                    <th>Mã HĐ</th>
                    <th>Loại TĐ</th>
                    <th>Trạng thái</th>
                    <th>Kết quả CQT</th>
                    <th>Thời gian</th>
                  </tr>
                </thead>
                <tbody>
                  {logRows.map(l => (
                    <tr key={l.id} className="clickable" onClick={() => setHubLog(l)} onDoubleClick={() => setHubLog(l)} title="Nhấp đúp để xem chi tiết">
                      <td className="mono"><b>{l.messageRefCode}</b></td>
                      <td className="mono">{l.messageAction}</td>
                      <td className="mono">{l.mstSeller}</td>
                      <td className="mono">{l.invoiceCode || '—'}</td>
                      <td><span className="pill">{l.typeCode}</span></td>
                      <td><StatusBadge value={l.messageStatus} /></td>
                      <td>{l.messageResult}</td>
                      <td>{fmtDateTime(l.createdAt)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <Pager page={page} pageSize={pageSize} total={total} onPage={setPage} onPageSize={s => { setPageSize(s); setPage(1) }} />
          </div>
        )}

        {/* TAB 4: GATEWAYS & MST_TVANINTEG */}
        {tab === 'integ' && (
          <div>
            <div className="card" style={{ background: 'var(--surface-subtle)' }}>
              <div className="section-h" style={{ marginTop: 0 }}>
                <span>Bảng Điều phối Cổng Đối tác TVAN (OSEFYTVAN, OSHiloTVAN, OSAccounting, ELTSSyncManual, ReportServer)</span>
              </div>
              <div className="form-grid">
                <div>
                  <label>MST đơn vị</label>
                  <input value={gwForm.mst} onChange={e => setGwForm({ ...gwForm, mst: e.target.value })} />
                </div>
                <div>
                  <label>Số hóa đơn</label>
                  <input value={gwForm.invoiceNo} onChange={e => setGwForm({ ...gwForm, invoiceNo: e.target.value })} />
                </div>
                <div>
                  <label>NetworkID</label>
                  <input value={gwForm.networkId} onChange={e => setGwForm({ ...gwForm, networkId: e.target.value })} />
                </div>
              </div>
              <div className="row">
                <button type="button" className="btn sm" onClick={() => runGatewayAction(() => api.extEfySend(gwForm), 'OSEFYTVAN Send')}>EFY Send</button>
                <button type="button" className="btn ghost sm" onClick={() => runGatewayAction(() => api.extEfyReceive(gwForm), 'OSEFYTVAN Receive')}>EFY Receive</button>
                <button type="button" className="btn ghost sm" onClick={() => runGatewayAction(() => api.extEfyLookup(gwForm), 'OSEFYTVAN Lookup')}>EFY Lookup</button>
                <button type="button" className="btn success sm" onClick={() => runGatewayAction(() => api.extHiloSend({ mst: gwForm.mst, messageType: '200' }), 'OSHiloTVAN Send')}>OSHiloTVAN Push 200</button>
                <button type="button" className="btn ghost sm" onClick={() => runGatewayAction(() => api.extAccountingSync(gwForm), 'OSAccounting Sync')}>OSAccounting Sync</button>
                <button type="button" className="btn ghost sm" onClick={() => runGatewayAction(() => api.extEltsSync(gwForm), 'ELTSSyncManual')}>ELTS Sync</button>
                <button type="button" className="btn ghost sm" onClick={() => runGatewayAction(() => api.npReportServerSync(gwForm), 'ReportServer Sync')}>ReportServer Sync</button>
              </div>
            </div>

            <div className="section-h">
              <span>Cấu hình Hệ thống Trung gian TVAN (OSEFYTVAN — {osEfyRows.length})</span>
              <button
                type="button"
                className="btn sm"
                onClick={() => setOsEfyModal({
                  mode: 'create',
                  row: { configCode: '', systemName: '', providerCode: 'OSEFYTVAN', mstTvan: '0108999001', endpointUrl: 'https://tvan-gw.vinatvan.vn/efy/v2/tt78', protocolVersion: 'TT78-2.1.0', timeoutSeconds: 30, retryCount: 3, flagActive: '1', remark: '' }
                })}
              >
                + Thêm cấu hình OSEFYTVAN
              </button>
            </div>
            <div className="table-wrap" style={{ marginBottom: 14 }}>
              <table>
                <thead>
                  <tr>
                    <th>Mã cấu hình</th>
                    <th>Tên hệ thống trung gian</th>
                    <th>Đối tác</th>
                    <th>MST TVAN</th>
                    <th>Endpoint URL</th>
                    <th>Chuẩn / Timeout</th>
                    <th>TT</th>
                    <th>Thao tác</th>
                  </tr>
                </thead>
                <tbody>
                  {osEfyRows.map(cfg => (
                    <tr key={cfg.id} className="clickable" onDoubleClick={() => setOsEfyModal({ mode: 'edit', row: { ...cfg } })} title="Nhấp đúp để chỉnh sửa">
                      <td className="mono"><b>{cfg.configCode}</b></td>
                      <td>{cfg.systemName}</td>
                      <td><span className="pill">{cfg.providerCode}</span></td>
                      <td className="mono">{cfg.mstTvan}</td>
                      <td className="mono" style={{ fontSize: 11.5 }}>{cfg.endpointUrl}</td>
                      <td className="mono" style={{ fontSize: 11.5 }}>{cfg.protocolVersion} · {cfg.timeoutSeconds}s / {cfg.retryCount}x</td>
                      <td><StatusBadge value={cfg.flagActive} /></td>
                      <td>
                        <div className="row">
                          <button type="button" className="btn ghost xs" onClick={() => runGatewayAction(() => api.tvanExtraOsEfyTestSync(cfg.id), `Test ${cfg.configCode}`)}>Test</button>
                          <button type="button" className="btn ghost xs" onClick={() => setOsEfyModal({ mode: 'edit', row: { ...cfg } })}>Sửa</button>
                          <button type="button" className="btn danger xs" onClick={() => runGatewayAction(() => api.tvanExtraOsEfyDelete(cfg.id), 'Xóa OSEFYTVAN')}>Xóa</button>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            <div className="section-h">
              <span>Cấu hình Tuyến Truyền nhận Mst_TVANInteg</span>
              <button type="button" className="btn sm" onClick={() => setIntegModal({ mode: 'create', row: { orgCode: '', networkID: 'NET0001', msttctN_In: '0108999001', msttctN_Out: '0106713804', integrationMode: 'TCT_HILO_2.1.0', endpointUrl: '', flagActive: '1' } })}>
                + Thêm tuyến TVANInteg
              </button>
            </div>
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>MST Đơn vị</th>
                    <th>NetworkID</th>
                    <th>TCTN Đầu vào</th>
                    <th>TCTN Đầu ra</th>
                    <th>Chế độ</th>
                    <th>Endpoint URL</th>
                    <th>TT</th>
                    <th>Thao tác</th>
                  </tr>
                </thead>
                <tbody>
                  {integRows.map(it => (
                    <tr key={it.id} className="clickable" onDoubleClick={() => setDetailRec({ title: `Tích hợp ${it.orgCode}`, item: it })} title="Nhấp đúp để xem chi tiết">
                      <td className="mono"><b>{it.orgCode}</b></td>
                      <td className="mono">{it.networkID}</td>
                      <td className="mono">{it.msttctN_In}</td>
                      <td className="mono">{it.msttctN_Out}</td>
                      <td><span className="pill">{it.integrationMode}</span></td>
                      <td className="mono" style={{ fontSize: 11.5 }}>{it.endpointUrl}</td>
                      <td><StatusBadge value={it.flagActive} /></td>
                      <td>
                        <button type="button" className="btn danger xs" onClick={() => runGatewayAction(() => api.tvanExtraTvanIntegDelete(it.id), 'Xóa TVANInteg')}>Xóa</button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <Pager page={page} pageSize={pageSize} total={total} onPage={setPage} onPageSize={s => { setPageSize(s); setPage(1) }} />

            <div className="section-h"><span>Nhật ký Đồng bộ Đối tác (ExternalTvanSyncLogs) &amp; Mst_Organization ({orgs.length})</span></div>
            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>Đối tác</th>
                    <th>Chiều</th>
                    <th>Mã tham chiếu</th>
                    <th>MST</th>
                    <th>Số HĐ</th>
                    <th>Mã PH</th>
                    <th>Nội dung</th>
                    <th>Thời gian</th>
                  </tr>
                </thead>
                <tbody>
                  {extLogs.map(x => (
                    <tr key={x.id} className="clickable" onDoubleClick={() => setDetailRec({ title: `Nhật ký ${x.refCode}`, item: x })} title="Nhấp đúp để xem chi tiết">
                      <td><span className="pill">{x.provider}</span></td>
                      <td className="mono">{x.direction}</td>
                      <td className="mono">{x.refCode}</td>
                      <td className="mono">{x.mst}</td>
                      <td className="mono">{x.invoiceNo || '—'}</td>
                      <td><StatusBadge value={x.status} textOverride={`${x.responseCode} ${x.status}`} /></td>
                      <td>{x.summary}</td>
                      <td>{fmtDateTime(x.createdAt)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        )}

        {/* TAB 5: CONFIG SUBTABS */}
        {tab === 'config' && (
          <div>
            <div className="toolbar">
              {[
                { id: 'message-templates', label: 'Mst_MessageTemplate' },
                { id: 'dynamic-comma', label: 'Mst_DynamicComma' },
                { id: 'sort-columns', label: 'Mst_SortColumnInvoice' },
                { id: 'type-codes', label: 'Mst_TypeCode' },
                { id: 'payment-methods', label: 'Mst_PaymentMethods' },
                { id: 'solutions', label: 'Sys_Solution' },
                { id: 'orders', label: 'Mst_Order' },
              ].map(s => (
                <button
                  key={s.id}
                  type="button"
                  className={`btn xs ${cfgSub === s.id ? '' : 'ghost'}`}
                  onClick={() => { setCfgSub(s.id); setPage(1) }}
                >
                  {s.label}
                </button>
              ))}
              <div className="sp" />
              <button type="button" className="btn sm" onClick={() => setCfgModal({ sub: cfgSub, row: {} })}>
                + Thêm bản ghi ({cfgSub})
              </button>
            </div>

            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    <th>ID</th>
                    <th>Mã / Định danh</th>
                    <th>Tên / Mô tả</th>
                    <th>Chi tiết / Thuộc tính</th>
                    <th>Trạng thái</th>
                    <th>Thao tác</th>
                  </tr>
                </thead>
                <tbody>
                  {loading && <tr><td colSpan={6} className="center muted">Đang tải dữ liệu...</td></tr>}
                  {!loading && cfgRows.map(r => (
                    <tr key={r.id} className="clickable" onDoubleClick={() => setDetailRec({ title: `Chi tiết #${r.id}`, item: r })} title="Nhấp đúp để xem chi tiết">
                      <td className="mono">{r.id}</td>
                      <td className="mono">
                        <b>{r.messageTplCode || r.orgCode || r.columnCode || r.typeCode || r.paymentMethodCode || r.solutionCode || r.orderNo}</b>
                      </td>
                      <td>
                        {r.messageTplName || r.columnName || r.typeDesc || r.paymentMethodName || r.solutionName || r.productName || `Định dạng dấu '${r.flagStyle === '1' ? '.' : ','}' (${r.decimalPrecision} số lẻ)`}
                      </td>
                      <td className="mono" style={{ fontSize: 11.5 }}>
                        {r.messageTypeCode ? `Type ${r.messageTypeCode} · ${r.networkID}` :
                         r.dbPhysicalType ? `${r.columnType} / ${r.dbPhysicalType} (Idx ${r.idx})` :
                         r.schemaTemplate ? `${r.version} · ${r.schemaTemplate}` :
                         r.amount !== undefined ? `${r.customerName} · ${fmtMoney(r.amount)}` :
                         r.typeGroup || r.remark || r.networkID || '—'}
                      </td>
                      <td><StatusBadge value={r.flagActive || r.status || '1'} /></td>
                      <td>
                        {(cfgSub === 'message-templates' || cfgSub === 'sort-columns' || cfgSub === 'payment-methods' || cfgSub === 'solutions' || cfgSub === 'orders') && (
                          <button
                            type="button"
                            className="btn danger xs"
                            onClick={() => {
                              const delMap = {
                                'message-templates': () => api.extMsgTemplateDelete(r.id),
                                'sort-columns': () => api.extSortColumnDelete(r.id),
                                'payment-methods': () => api.npDeletePaymentMethod(r.id),
                                'solutions': () => api.npDeleteSolution(r.id),
                                'orders': () => api.extOrderDelete(r.id),
                              }
                              runGatewayAction(delMap[cfgSub], 'Xóa cấu hình')
                            }}
                          >
                            Xóa
                          </button>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <Pager page={page} pageSize={pageSize} total={total} onPage={setPage} onPageSize={s => { setPageSize(s); setPage(1) }} />
          </div>
        )}
      </div>

      {/* Modal CRUD Network */}
      {detailRec && <RecordDetailModal title={detailRec.title} item={detailRec.item} onClose={() => setDetailRec(null)} />}
      {netModal && (
        <Modal
          title={netModal.mode === 'create' ? 'Thêm MstSv_Mst_Network' : `Sửa Network ${netModal.row.networkID}`}
          onClose={() => setNetModal(null)}
        >
          <form onSubmit={async (e) => {
            e.preventDefault()
            try {
              const r = netModal.mode === 'create'
                ? await api.npCreateNetwork(netModal.row)
                : await api.npUpdateNetwork(netModal.row.id, netModal.row)
              flash(true, r.msg)
              setNetModal(null)
              loadTab('gen', page, pageSize, q, cfgSub)
            } catch (ex) { flash(false, ex.message) }
          }}>
            <div className="form-grid">
              <div><label>NetworkID *</label><input required disabled={netModal.mode === 'edit'} value={netModal.row.networkID || ''} onChange={e => setNetModal({ ...netModal, row: { ...netModal.row, networkID: e.target.value } })} /></div>
              <div><label>MST *</label><input required value={netModal.row.mst || ''} onChange={e => setNetModal({ ...netModal, row: { ...netModal.row, mst: e.target.value } })} /></div>
              <div style={{ gridColumn: '1 / -1' }}><label>Tên đơn vị *</label><input required value={netModal.row.networkName || ''} onChange={e => setNetModal({ ...netModal, row: { ...netModal.row, networkName: e.target.value } })} /></div>
              <div style={{ gridColumn: '1 / -1' }}><label>WS URL</label><input value={netModal.row.wsUrlAddr || ''} onChange={e => setNetModal({ ...netModal, row: { ...netModal.row, wsUrlAddr: e.target.value } })} /></div>
            </div>
            <div className="row" style={{ justifyContent: 'flex-end' }}>
              <button type="button" className="btn gray" onClick={() => setNetModal(null)}>Hủy</button>
              <button type="submit" className="btn">Lưu</button>
            </div>
          </form>
        </Modal>
      )}

      {/* Modal CRUD CKS */}
      {cksModal && (
        <Modal title={cksModal.mode === 'create' ? 'Thêm Chứng thư số (Mst_OrgCKS)' : `Cập nhật CKS ${cksModal.row.caNumber}`} onClose={() => setCksModal(null)}>
          <form onSubmit={async (e) => {
            e.preventDefault()
            try {
              const r = cksModal.mode === 'create'
                ? await api.tvanExtraCksCreate(cksModal.row)
                : await api.tvanExtraCksUpdate(cksModal.row.id, cksModal.row)
              flash(true, r.msg)
              setCksModal(null)
              loadOverview()
              loadTab('cks', page, pageSize, q, cfgSub)
            } catch (ex) { flash(false, ex.message) }
          }}>
            <div className="form-grid">
              <div><label>MST NNT *</label><input required disabled={cksModal.mode === 'edit'} value={cksModal.row.mst || ''} onChange={e => setCksModal({ ...cksModal, row: { ...cksModal.row, mst: e.target.value } })} /></div>
              <div><label>Số Serial CKS *</label><input required disabled={cksModal.mode === 'edit'} value={cksModal.row.caNumber || ''} onChange={e => setCksModal({ ...cksModal, row: { ...cksModal.row, caNumber: e.target.value } })} /></div>
              <div><label>Tổ chức cấp CA</label><input value={cksModal.row.caOrg || ''} onChange={e => setCksModal({ ...cksModal, row: { ...cksModal.row, caOrg: e.target.value } })} /></div>
              <div><label>Trạng thái (1/0)</label><select value={cksModal.row.flagActive || '1'} onChange={e => setCksModal({ ...cksModal, row: { ...cksModal.row, flagActive: e.target.value } })}><option value="1">1 - Hoạt động</option><option value="0">0 - Ngưng</option></select></div>
              <div style={{ gridColumn: '1 / -1' }}><label>Chủ thể (Subject)</label><input value={cksModal.row.subject || ''} onChange={e => setCksModal({ ...cksModal, row: { ...cksModal.row, subject: e.target.value } })} /></div>
            </div>
            <div className="row" style={{ justifyContent: 'flex-end' }}>
              <button type="button" className="btn gray" onClick={() => setCksModal(null)}>Hủy</button>
              <button type="submit" className="btn">Lưu CKS</button>
            </div>
          </form>
        </Modal>
      )}

      {/* Modal Detail Log_NKTN */}
      {hubLog && (
        <Modal title={`Chi tiết Nhật ký ${hubLog.messageRefCode}`} onClose={() => setHubLog(null)}>
          <div className="dl">
            <div className="dl-item"><span className="k">Mã tham chiếu</span><span className="v mono">{hubLog.messageRefCode}</span></div>
            <div className="dl-item"><span className="k">Hành động</span><span className="v mono">{hubLog.messageAction}</span></div>
            <div className="dl-item"><span className="k">MST Người bán</span><span className="v mono">{hubLog.mstSeller}</span></div>
            <div className="dl-item"><span className="k">Loại Thông điệp</span><span className="v mono">{hubLog.typeCode}</span></div>
            <div className="dl-item" style={{ gridColumn: '1 / -1' }}><span className="k">Kết quả CQT</span><span className="v">{hubLog.messageResult}</span></div>
            <div className="dl-item" style={{ gridColumn: '1 / -1' }}><span className="k">Diễn giải chi tiết</span><span className="v">{hubLog.detailText || '—'}</span></div>
          </div>
        </Modal>
      )}

      {/* Modal CRUD OSEFYTVAN */}
      {osEfyModal && (
        <Modal title={osEfyModal.mode === 'create' ? 'Thêm Cấu hình Hệ thống Trung gian OSEFYTVAN' : `Cập nhật ${osEfyModal.row.configCode}`} onClose={() => setOsEfyModal(null)}>
          <form onSubmit={async (e) => {
            e.preventDefault()
            try {
              const payload = {
                ...osEfyModal.row,
                timeoutSeconds: Number(osEfyModal.row.timeoutSeconds) || 30,
                retryCount: Number(osEfyModal.row.retryCount) || 3,
              }
              const r = osEfyModal.mode === 'create'
                ? await api.tvanExtraOsEfyCreate(payload)
                : await api.tvanExtraOsEfyUpdate(osEfyModal.row.id, payload)
              flash(true, r.msg)
              setOsEfyModal(null)
              loadTab('integ', page, pageSize, q, cfgSub)
            } catch (ex) { flash(false, ex.message) }
          }}>
            <div className="form-grid">
              <div><label>Mã cấu hình *</label><input required disabled={osEfyModal.mode === 'edit'} value={osEfyModal.row.configCode || ''} onChange={e => setOsEfyModal({ ...osEfyModal, row: { ...osEfyModal.row, configCode: e.target.value } })} placeholder="VD: OSEFY_HN_01" /></div>
              <div><label>Đối tác TVAN</label><select value={osEfyModal.row.providerCode || 'OSEFYTVAN'} onChange={e => setOsEfyModal({ ...osEfyModal, row: { ...osEfyModal.row, providerCode: e.target.value } })}><option value="OSEFYTVAN">OSEFYTVAN</option><option value="OSHILOTVAN">OSHILOTVAN</option><option value="VINATVAN">VINATVAN</option></select></div>
              <div style={{ gridColumn: '1 / -1' }}><label>Tên hệ thống trung gian *</label><input required value={osEfyModal.row.systemName || ''} onChange={e => setOsEfyModal({ ...osEfyModal, row: { ...osEfyModal.row, systemName: e.target.value } })} /></div>
              <div><label>MST Tổ chức TVAN</label><input value={osEfyModal.row.mstTvan || ''} onChange={e => setOsEfyModal({ ...osEfyModal, row: { ...osEfyModal.row, mstTvan: e.target.value } })} /></div>
              <div><label>Chuẩn giao thức</label><input value={osEfyModal.row.protocolVersion || 'TT78-2.1.0'} onChange={e => setOsEfyModal({ ...osEfyModal, row: { ...osEfyModal.row, protocolVersion: e.target.value } })} /></div>
              <div style={{ gridColumn: '1 / -1' }}><label>Endpoint URL</label><input value={osEfyModal.row.endpointUrl || ''} onChange={e => setOsEfyModal({ ...osEfyModal, row: { ...osEfyModal.row, endpointUrl: e.target.value } })} /></div>
              <div><label>Timeout (giây)</label><input type="number" min="5" max="300" value={osEfyModal.row.timeoutSeconds ?? 30} onChange={e => setOsEfyModal({ ...osEfyModal, row: { ...osEfyModal.row, timeoutSeconds: e.target.value } })} /></div>
              <div><label>Số lần thử lại (Retry)</label><input type="number" min="0" max="10" value={osEfyModal.row.retryCount ?? 3} onChange={e => setOsEfyModal({ ...osEfyModal, row: { ...osEfyModal.row, retryCount: e.target.value } })} /></div>
            </div>
            <div className="row" style={{ justifyContent: 'flex-end' }}>
              <button type="button" className="btn gray" onClick={() => setOsEfyModal(null)}>Hủy</button>
              <button type="submit" className="btn">Lưu cấu hình</button>
            </div>
          </form>
        </Modal>
      )}

      {/* Modal Create TVANInteg */}
      {integModal && (
        <Modal title="Thêm Tuyến Tích hợp Mst_TVANInteg" onClose={() => setIntegModal(null)}>
          <form onSubmit={async (e) => {
            e.preventDefault()
            try {
              const r = await api.tvanExtraTvanIntegCreate(integModal.row)
              flash(true, r.msg)
              setIntegModal(null)
              loadTab('integ', page, pageSize, q, cfgSub)
            } catch (ex) { flash(false, ex.message) }
          }}>
            <div className="form-grid">
              <div><label>MST Đơn vị (OrgCode) *</label><input required value={integModal.row.orgCode} onChange={e => setIntegModal({ ...integModal, row: { ...integModal.row, orgCode: e.target.value } })} /></div>
              <div><label>NetworkID</label><input value={integModal.row.networkID} onChange={e => setIntegModal({ ...integModal, row: { ...integModal.row, networkID: e.target.value } })} /></div>
              <div><label>MST TCTN Đầu vào</label><input value={integModal.row.msttctN_In} onChange={e => setIntegModal({ ...integModal, row: { ...integModal.row, msttctN_In: e.target.value } })} /></div>
              <div><label>MST TCTN Đầu ra</label><input value={integModal.row.msttctN_Out} onChange={e => setIntegModal({ ...integModal, row: { ...integModal.row, msttctN_Out: e.target.value } })} /></div>
              <div style={{ gridColumn: '1 / -1' }}><label>Endpoint URL</label><input value={integModal.row.endpointUrl} onChange={e => setIntegModal({ ...integModal, row: { ...integModal.row, endpointUrl: e.target.value } })} /></div>
            </div>
            <div className="row" style={{ justifyContent: 'flex-end' }}>
              <button type="button" className="btn gray" onClick={() => setIntegModal(null)}>Hủy</button>
              <button type="submit" className="btn">Lưu tuyến TVAN</button>
            </div>
          </form>
        </Modal>
      )}

      {/* Modal Quick Add Config */}
      {cfgModal && (
        <Modal title={`Thêm cấu hình (${cfgModal.sub})`} onClose={() => setCfgModal(null)}>
          <form onSubmit={async (e) => {
            e.preventDefault()
            try {
              const row = cfgModal.row
              let r
              if (cfgModal.sub === 'dynamic-comma') r = await api.extDynamicCommaSave({ orgCode: row.code, flagStyle: row.extra || '0', decimalPrecision: Number(row.num || 2) })
              else if (cfgModal.sub === 'sort-columns') r = await api.extSortColumnCreate({ columnCode: row.code, columnName: row.name, idx: Number(row.num || 1) })
              else if (cfgModal.sub === 'payment-methods') r = await api.npCreatePaymentMethod({ paymentMethodCode: row.code, paymentMethodName: row.name })
              else if (cfgModal.sub === 'solutions') r = await api.npCreateSolution({ solutionCode: row.code, solutionName: row.name, version: row.extra || 'V22.TT78' })
              else if (cfgModal.sub === 'orders') r = await api.extOrderCreate({ orderNo: row.code, mst: '0101243150', customerName: row.extra || 'Doanh nghiệp', productName: row.name, amount: Number(row.num || 1000000) })
              else r = await api.extMsgTemplateCreate({ messageTplCode: row.code, messageTplName: row.name, messageTypeCode: row.extra || '200', messageTplContent: '<TDiep/>' })
              flash(true, r.msg)
              setCfgModal(null)
              loadTab('config', page, pageSize, q, cfgSub)
            } catch (ex) { flash(false, ex.message) }
          }}>
            <div className="form-grid">
              <div><label>Mã định danh *</label><input required value={cfgModal.row.code || ''} onChange={e => setCfgModal({ ...cfgModal, row: { ...cfgModal.row, code: e.target.value } })} /></div>
              <div><label>Tên / Mô tả</label><input value={cfgModal.row.name || ''} onChange={e => setCfgModal({ ...cfgModal, row: { ...cfgModal.row, name: e.target.value } })} /></div>
              <div><label>Giá trị số (Idx / Tiền / SL)</label><input type="number" value={cfgModal.row.num || ''} onChange={e => setCfgModal({ ...cfgModal, row: { ...cfgModal.row, num: e.target.value } })} /></div>
              <div><label>Thuộc tính phụ</label><input value={cfgModal.row.extra || ''} onChange={e => setCfgModal({ ...cfgModal, row: { ...cfgModal.row, extra: e.target.value } })} /></div>
            </div>
            <div className="row" style={{ justifyContent: 'flex-end' }}>
              <button type="button" className="btn gray" onClick={() => setCfgModal(null)}>Hủy</button>
              <button type="submit" className="btn">Lưu</button>
            </div>
          </form>
        </Modal>
      )}
    </div>
  )
}
