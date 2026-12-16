/**
 * EmailTemplatesPage.jsx — Quản lý Mẫu Email Giao dịch & Nhật ký gửi Email (Bilingual VI/EN).
 * Bao gồm 3 mẫu chuẩn phát hành/xóa/thu hồi hóa đơn cùng trình xem trước biến động & lịch sử gửi.
 */
import React, { useEffect, useState } from 'react'
import { api, buildTableExportPayload, fmtDateTime } from '../api'
import { Flash, Modal, StatusBadge } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/index.js'

/**
 * Trang quản lý Mẫu Email thông báo hóa đơn & Nhật ký gửi.
 */
export default function EmailTemplatesPage() {
  const [tab, setTab] = useState('designs')
  const [designs, setDesigns] = useState([])
  const [logs, setLogs] = useState([])
  const [selected, setSelected] = useState(null)
  const [preview, setPreview] = useState(null)
  const [pickedLog, setPickedLog] = useState(null)
  const [msg, setMsg] = useState(null)
  const [renderParams, setRenderParams] = useState({
    recipientEmail: 'ketoan@khachhang.vn',
    companyName: 'Công ty CP Giải pháp Công nghệ Sao Việt',
    mst: '0106888999',
    formNo: '1',
    symbol: '1C26TAA',
    invoiceNo: '00000012',
    lookupCode: '0026082500000012',
  })

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4500) }

  const loadAll = async () => {
    try {
      const [d, l] = await Promise.all([
        api.emailTemplates(),
        api.sendMailLogs({ page: 1, pageSize: 30 }),
      ])
      setDesigns(d.items)
      setLogs(l.items)
      if (!selected && d.items.length > 0) setSelected(d.items[0])
    } catch (e) {
      flash(false, e.message)
    }
  }

  useEffect(() => { loadAll() }, [])

  const buildEmailExport = () => tab === 'logs'
    ? buildTableExportPayload(
        'Nhật ký Gửi Email Hóa đơn Điện tử',
        logs,
        [
          { key: 'mailLogCode', label: 'Mã thư' },
          { key: 'templateType', label: 'Loại mẫu' },
          { key: 'recipientEmail', label: 'Người nhận' },
          { key: 'subject', label: 'Tiêu đề thư' },
          { key: 'invoiceNo', label: 'Số HĐ' },
          { key: 'lookupCode', label: 'Mã tra cứu CQT' },
          { key: 'status', label: 'Trạng thái' },
        ],
        `Tổng ${logs.length} email đã gửi`,
        'minitvan-nhat-ky-email'
      )
    : buildTableExportPayload(
        'Danh mục Mẫu Email Giao dịch TVAN',
        designs,
        [
          { key: 'templateCode', label: 'Mã mẫu' },
          { key: 'templateName', label: 'Tên mẫu Email' },
          { key: 'category', label: 'Phân loại' },
          { key: 'subject', label: 'Tiêu đề (Subject)' },
          { key: 'flagActive', label: 'Trạng thái' },
        ],
        `Tổng ${designs.length} mẫu email song ngữ VI/EN`,
        'minitvan-mau-email-giao-dich'
      )

  useVinaPageExport({
    label: tab === 'logs' ? 'Nhật ký gửi Email' : 'Mẫu Email Giao dịch',
    onExcel: () => api.exportTableExcel(buildEmailExport()).catch(e => flash(false, e.message)),
    onPdf: () => api.exportTablePdf(buildEmailExport(), { inline: true }).catch(e => flash(false, e.message)),
  }, [tab, designs, logs])

  const runPreview = async (tplCode, dispatchLog = false) => {
    try {
      const r = await api.emailTemplateRender({
        templateCode: tplCode,
        ...renderParams,
        dispatchLog,
      })
      setPreview(r)
      if (dispatchLog) {
        flash(true, r.msg)
        loadAll()
      }
    } catch (e) {
      flash(false, e.message)
    }
  }

  const saveDesign = async (e) => {
    e.preventDefault()
    if (!selected) return
    try {
      const r = await api.emailTemplateUpdate(selected.templateCode, {
        templateName: selected.templateName,
        subject: selected.subject,
        htmlBodyVi: selected.htmlBodyVi,
        htmlBodyEn: selected.htmlBodyEn,
      })
      flash(true, r.msg)
      loadAll()
    } catch (ex) {
      flash(false, ex.message)
    }
  }

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h2 className="card-title">Mẫu Email Thông báo Hóa đơn &amp; Nhật ký gửi</h2>
            <div className="muted">Quản lý mẫu thông báo phát hành, xóa bỏ, thu hồi hóa đơn song ngữ Việt - Anh và lịch sử gửi khách hàng</div>
          </div>
          <button className="btn ghost sm" onClick={loadAll}>Làm mới</button>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <div className="tabs">
          <button type="button" className={`tab-btn ${tab === 'designs' ? 'active' : ''}`} onClick={() => setTab('designs')}>
            Thiết kế Mẫu Email ({designs.length})
          </button>
          <button type="button" className={`tab-btn ${tab === 'logs' ? 'active' : ''}`} onClick={() => setTab('logs')}>
            Nhật ký Email đã gửi ({logs.length})
          </button>
        </div>

        {tab === 'designs' && (
          <div style={{ display: 'grid', gridTemplateColumns: '320px minmax(0, 1fr)', gap: 16, alignItems: 'start' }}>
            <div style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
              {designs.map(d => (
                <div
                  key={d.id}
                  onClick={() => { setSelected(d); setPreview(null) }}
                  style={{
                    padding: '12px 14px',
                    borderRadius: 10,
                    cursor: 'pointer',
                    border: selected?.templateCode === d.templateCode ? '2px solid var(--brand)' : '1px solid var(--border)',
                    background: selected?.templateCode === d.templateCode ? 'var(--brand-soft)' : '#fff',
                  }}
                >
                  <div className="row" style={{ justifyContent: 'space-between', marginBottom: 4 }}>
                    <span className="pill">{d.category}</span>
                    <StatusBadge value={d.flagActive} />
                  </div>
                  <div style={{ fontWeight: 700, fontSize: 13.5 }}>{d.templateName}</div>
                  <div className="muted mono" style={{ fontSize: 11.5, marginTop: 3 }}>{d.templateCode}</div>
                </div>
              ))}
            </div>

            {selected && (
              <div style={{ border: '1px solid var(--border)', borderRadius: 12, padding: 16, background: '#fff' }}>
                <form onSubmit={saveDesign}>
                  <div className="form-grid">
                    <div>
                      <label>Tên mẫu Email</label>
                      <input value={selected.templateName} onChange={e => setSelected({ ...selected, templateName: e.target.value })} />
                    </div>
                    <div>
                      <label>Tiêu đề thư (Subject)</label>
                      <input value={selected.subject} onChange={e => setSelected({ ...selected, subject: e.target.value })} />
                    </div>
                  </div>
                  <div style={{ marginBottom: 10 }}>
                    <label>Nội dung HTML Tiếng Việt (hỗ trợ biến {'{{CompanyName}}'}, {'{{FormNo}}'}, {'{{Symbol}}'}, {'{{InvoiceNo}}'}, {'{{LookupCode}}'})</label>
                    <textarea rows={5} className="mono" value={selected.htmlBodyVi} onChange={e => setSelected({ ...selected, htmlBodyVi: e.target.value })} />
                  </div>
                  <div style={{ marginBottom: 12 }}>
                    <label>Nội dung HTML Tiếng Anh (Song ngữ)</label>
                    <textarea rows={3} className="mono" value={selected.htmlBodyEn} onChange={e => setSelected({ ...selected, htmlBodyEn: e.target.value })} />
                  </div>

                  <div className="section-h">Tham số kết xuất thử &amp; Gửi email</div>
                  <div className="form-grid">
                    <div>
                      <label>Email người nhận thử</label>
                      <input value={renderParams.recipientEmail} onChange={e => setRenderParams({ ...renderParams, recipientEmail: e.target.value })} />
                    </div>
                    <div>
                      <label>Tên doanh nghiệp nhận</label>
                      <input value={renderParams.companyName} onChange={e => setRenderParams({ ...renderParams, companyName: e.target.value })} />
                    </div>
                    <div>
                      <label>Số hóa đơn / Ký hiệu</label>
                      <input value={renderParams.invoiceNo} onChange={e => setRenderParams({ ...renderParams, invoiceNo: e.target.value })} />
                    </div>
                    <div>
                      <label>Mã tra cứu CQT</label>
                      <input value={renderParams.lookupCode} onChange={e => setRenderParams({ ...renderParams, lookupCode: e.target.value })} />
                    </div>
                  </div>

                  <div className="row" style={{ justifyContent: 'flex-end', marginTop: 10 }}>
                    <button type="button" className="btn ghost sm" onClick={() => runPreview(selected.templateCode, false)}>Xem trước HTML</button>
                    <button type="button" className="btn success sm" onClick={() => runPreview(selected.templateCode, true)}>Kết xuất &amp; Gửi thử</button>
                    <button type="submit" className="btn sm">Lưu thay đổi mẫu</button>
                  </div>
                </form>

                {preview && (
                  <div style={{ marginTop: 16 }}>
                    <div className="section-h">Bản xem trước thực tế: {preview.subject}</div>
                    <iframe
                      title={preview.subject || 'Bản xem trước mẫu Email'}
                      srcDoc={preview.html || ''}
                      sandbox=""
                      style={{ width: '100%', minHeight: 320, border: '1px solid var(--border, #e2e8f0)', borderRadius: 10, background: '#fff', display: 'block' }}
                    />
                  </div>
                )}
              </div>
            )}
          </div>
        )}

        {tab === 'logs' && (
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Mã thư</th>
                  <th>Loại mẫu</th>
                  <th>Người nhận</th>
                  <th>Tiêu đề</th>
                  <th>Số HĐ / Mã tra cứu</th>
                  <th>Trạng thái</th>
                  <th>Thời gian gửi</th>
                </tr>
              </thead>
              <tbody>
                {logs.length === 0 && <tr><td colSpan={7} className="center muted">Chưa có nhật ký gửi email.</td></tr>}
                {logs.map(l => (
                  <tr key={l.id} className="clickable" onClick={() => setPickedLog(l)} onDoubleClick={() => setPickedLog(l)} title="Nhấp đúp để xem chi tiết">
                    <td className="mono"><b>{l.mailLogCode}</b></td>
                    <td><span className="pill">{l.templateType}</span></td>
                    <td>{l.recipientEmail}</td>
                    <td>{l.subject}</td>
                    <td className="mono">{l.invoiceNo || '—'} · {l.lookupCode || '—'}</td>
                    <td><StatusBadge value={l.status} /></td>
                    <td className="tnum">{fmtDateTime(l.sentAt || l.createdAt)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      {pickedLog && (
        <Modal title={`Chi tiết Email đã gửi — ${pickedLog.mailLogCode}`} size="wide" onClose={() => setPickedLog(null)}>
          <div className="dl">
            <div className="dl-item"><span className="k">Mã thư</span><span className="v mono">{pickedLog.mailLogCode}</span></div>
            <div className="dl-item"><span className="k">Loại thông báo</span><span className="v">{pickedLog.templateType}</span></div>
            <div className="dl-item"><span className="k">Người nhận</span><span className="v">{pickedLog.recipientEmail}</span></div>
            <div className="dl-item"><span className="k">Trạng thái</span><span className="v"><StatusBadge value={pickedLog.status} /></span></div>
            <div className="dl-item"><span className="k">Số HĐ / Mã tra cứu</span><span className="v mono">{pickedLog.invoiceNo || '—'} · {pickedLog.lookupCode || '—'}</span></div>
            <div className="dl-item"><span className="k">Thời gian gửi</span><span className="v tnum">{fmtDateTime(pickedLog.sentAt || pickedLog.createdAt)}</span></div>
            <div className="dl-item" style={{ gridColumn: '1 / -1' }}><span className="k">Tiêu đề thư</span><span className="v">{pickedLog.subject}</span></div>
          </div>
        </Modal>
      )}
    </div>
  )
}
