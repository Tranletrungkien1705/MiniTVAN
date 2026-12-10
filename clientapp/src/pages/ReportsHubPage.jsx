import React, { useEffect, useState } from 'react'
import { api, buildTableExportPayload, downloadCsvRows } from '../api'
import { Flash, Modal, PickerField } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/index.js'

const REPORTS = [
  { id: 'summary01', code: 'BC-01/TH', title: 'Báo cáo tổng hợp tình hình hóa đơn (Mẫu 01)' },
  { id: 'usage', code: 'BC-26/AC', title: 'Báo cáo tình hình sử dụng hóa đơn' },
  { id: 'dashSummary', code: 'BC-DT/BQ', title: 'Báo cáo tổng hợp doanh thu & bản quyền theo loại HĐ' },
  { id: 'logCqt', code: 'NK-CQT', title: 'Báo cáo nhật ký truyền nhận thông điệp CQT' },
]

export default function ReportsHubPage() {
  const [selected, setSelected] = useState('summary01')
  const [filters, setFilters] = useState({ mst: '0101243150', fromdate: '', todate: '', sign: '' })
  const [rows, setRows] = useState([])
  const [loading, setLoading] = useState(false)
  const [err, setErr] = useState('')
  const [pickedRow, setPickedRow] = useState(null)

  const activeRpt = REPORTS.find(r => r.id === selected) || REPORTS[0]

  const run = async (id = selected, flt = filters) => {
    setLoading(true); setErr('')
    try {
      let data = []
      if (id === 'summary01') {
        const r = await api.reportSummary01({ mst: flt.mst, fromdate: flt.fromdate, todate: flt.todate })
        data = r.items
      } else if (id === 'usage') {
        const r = await api.reportUsage({ mst: flt.mst, sign: flt.sign, fromDate: flt.fromdate, toDate: flt.todate })
        data = r.items
      } else if (id === 'dashSummary') {
        const r = await api.reportDashboardSummary({ mst: flt.mst })
        data = r?.rows || []
      } else if (id === 'logCqt') {
        const r = await api.reportLogTruyenNhan({ orgID: flt.mst })
        data = r.items
      }
      setRows(Array.isArray(data) ? data : [])
    } catch (e) {
      setErr(e.message); setRows([])
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => { run(selected, filters) }, [selected])

  const cols = rows.length > 0
    ? Object.keys(rows[0]).filter(k => rows[0][k] === null || typeof rows[0][k] !== 'object').slice(0, 12)
    : []

  const buildReportExport = () => buildTableExportPayload(
    `${activeRpt.code} — ${activeRpt.title}`,
    rows,
    cols.map(c => ({ key: c, label: c })),
    filters.mst ? `MST: ${filters.mst}` : '',
    `${activeRpt.id}-${filters.mst || 'all'}`
  )

  useVinaPageExport({
    label: `${activeRpt.code} — ${activeRpt.title}`,
    onExcel: () => api.exportTableExcel(buildReportExport()).catch(e => setErr(e.message)),
    onPdf: () => api.exportTablePdf(buildReportExport(), { inline: true }).catch(e => setErr(e.message)),
  }, [selected, activeRpt, rows, cols, filters.mst])

  return (
    <div style={{ display: 'grid', gridTemplateColumns: '290px minmax(0, 1fr)', gap: 16, alignItems: 'start' }}>
      <div className="card" style={{ padding: 12 }}>
        <h3 className="card-title" style={{ marginBottom: 10 }}>Danh mục Báo cáo TVAN ({REPORTS.length})</h3>
        <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
          {REPORTS.map(r => (
            <button
              key={r.id}
              type="button"
              onClick={() => setSelected(r.id)}
              style={{
                textAlign: 'left', padding: '9px 10px', borderRadius: 8, border: '1px solid',
                borderColor: selected === r.id ? 'var(--primary)' : 'var(--border)',
                background: selected === r.id ? '#eff6ff' : '#fff',
                cursor: 'pointer'
              }}
            >
              <div className="mono" style={{ fontWeight: 700, fontSize: 12, color: selected === r.id ? 'var(--primary)' : 'var(--ink)' }}>{r.code}</div>
              <div className="muted" style={{ fontSize: 12 }}>{r.title}</div>
            </button>
          ))}
        </div>
      </div>

      <div className="card">
        <div className="card-header">
          <div>
            <h2 className="card-title">{activeRpt.title} <span className="pill">{activeRpt.code}</span></h2>
            <div className="muted">Dữ liệu tổng hợp theo thời gian thực · Nhấp vào dòng để xem chi tiết · Hỗ trợ xuất CSV UTF-8</div>
          </div>
          <div className="row">
            <button className="btn sm" onClick={() => run(selected, filters)} disabled={loading}>Chạy báo cáo</button>
            <button
              className="btn ghost sm"
              disabled={rows.length === 0}
              onClick={() => downloadCsvRows(`${activeRpt.id}_${filters.mst || 'all'}.csv`, rows)}
            >
              Xuất CSV
            </button>
          </div>
        </div>

        <div className="filter-bar">
          <div className="f-item" style={{ minWidth: 210 }}>
            <PickerField label="MST đơn vị (NNT)" type="nnt" value={filters.mst} onChange={v => setFilters(p => ({ ...p, mst: v }))} />
          </div>
          <div className="f-item">
            <label>Từ ngày</label>
            <input type="date" value={filters.fromdate} onChange={e => setFilters(p => ({ ...p, fromdate: e.target.value }))} />
          </div>
          <div className="f-item">
            <label>Đến ngày</label>
            <input type="date" value={filters.todate} onChange={e => setFilters(p => ({ ...p, todate: e.target.value }))} />
          </div>
          {selected === 'usage' && (
            <div className="f-item">
              <label>Ký hiệu</label>
              <input value={filters.sign} onChange={e => setFilters(p => ({ ...p, sign: e.target.value }))} placeholder="1C26TAA" />
            </div>
          )}
        </div>

        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}

        <div className="muted" style={{ marginBottom: 8 }}>
          {loading ? 'Đang tổng hợp báo cáo...' : `Hiển thị ${rows.length} dòng dữ liệu.`}
        </div>

        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                {cols.length > 0 ? cols.map(c => <th key={c}>{c}</th>) : <th>Dữ liệu</th>}
              </tr>
            </thead>
            <tbody>
              {!loading && rows.length === 0 && (
                <tr><td colSpan={Math.max(1, cols.length)} className="center muted" style={{ padding: 20 }}>Chưa có dữ liệu khớp bộ lọc.</td></tr>
              )}
              {rows.map((r, idx) => (
                <tr key={idx} className="clickable" onClick={() => setPickedRow(r)} onDoubleClick={() => setPickedRow(r)} title="Nhấp đúp để xem chi tiết">
                  {cols.map(c => <td key={c}>{r[c] === null || r[c] === undefined || r[c] === '' ? '—' : String(r[c])}</td>)}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      {pickedRow && (
        <Modal title={`Chi tiết Dòng Báo cáo — ${activeRpt.code}`} size="wide" onClose={() => setPickedRow(null)}>
          <div className="dl">
            {Object.entries(pickedRow).filter(([, v]) => v === null || typeof v !== 'object').map(([k, v]) => (
              <div key={k} className="dl-item">
                <span className="k">{k}</span>
                <span className="v">{v === null || v === undefined || v === '' ? '—' : String(v)}</span>
              </div>
            ))}
          </div>
        </Modal>
      )}
    </div>
  )
}
