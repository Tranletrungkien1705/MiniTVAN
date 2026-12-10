import React, { useMemo, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { api, buildTableExportPayload } from '../api'
import { Flash, Pager } from '../components/UiKit'
import { TVAN_SCREENS_MANIFEST } from '../data/screensManifest'
import { useVinaPageExport } from '../vinacore-ui/index.js'

export default function ScreensDirectoryPage() {
  const nav = useNavigate()
  const [q, setQ] = useState('')
  const [folder, setFolder] = useState('')
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(15)
  const [err, setErr] = useState('')

  const totalCount = TVAN_SCREENS_MANIFEST.length

  const folders = useMemo(() => {
    const s = new Set(TVAN_SCREENS_MANIFEST.map(x => x.folder))
    return Array.from(s).sort()
  }, [])

  const filtered = useMemo(() => {
    const kw = q.trim().toLowerCase()
    return TVAN_SCREENS_MANIFEST.filter(x => {
      if (folder && x.folder !== folder) return false
      if (!kw) return true
      return (
        x.title.toLowerCase().includes(kw) ||
        x.sourceFile.toLowerCase().includes(kw) ||
        x.sourcePath.toLowerCase().includes(kw) ||
        x.folder.toLowerCase().includes(kw) ||
        x.reactRoute.toLowerCase().includes(kw) ||
        (x.description || '').toLowerCase().includes(kw) ||
        (x.columns || []).some(c => c.toLowerCase().includes(kw))
      )
    })
  }, [q, folder])

  const totalPages = Math.max(1, Math.ceil(filtered.length / pageSize))
  const safePage = Math.min(page, totalPages)
  const pagedRows = useMemo(() => {
    const start = (safePage - 1) * pageSize
    return filtered.slice(start, start + pageSize)
  }, [filtered, safePage, pageSize])

  const exportPayload = () => buildTableExportPayload(
    `Danh mục ${totalCount} Màn hình Chuyển đổi 1:1 (100% Native React)`,
    filtered.map(x => ({
      ...x,
      columnsText: (x.columns || []).join(', ')
    })),
    [
      { key: 'index', label: 'STT' },
      { key: 'folder', label: 'Phân hệ / Thư mục' },
      { key: 'title', label: 'Tên màn hình' },
      { key: 'description', label: 'Mô tả nghiệp vụ' },
      { key: 'columnsText', label: 'Trường / Cột dữ liệu' },
      { key: 'reactRoute', label: 'Route React SPA' },
      { key: 'apiEndpoint', label: 'API kết nối' },
    ],
    `Tổng ${filtered.length} / ${totalCount} màn hình`,
    'minitvan-man-hinh-react'
  )

  useVinaPageExport({
    label: `Bản đồ ${totalCount} Màn hình React`,
    onExcel: () => api.exportTableExcel(exportPayload()).catch(e => setErr(e.message)),
    onPdf: () => api.exportTablePdf(exportPayload(), { inline: true }).catch(e => setErr(e.message)),
  }, [filtered, totalCount])

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h2 className="card-title">Bản đồ {totalCount} Màn hình Nghiệp vụ (100% Pure React SPA)</h2>
          <div className="muted">Toàn bộ {totalCount} màn hình đối chiếu 1:1 điều hướng trực tiếp sang React SPA native routes — đầy đủ cột nghiệp vụ, phân trang 15/25/50 &amp; xuất Excel/PDF</div>
        </div>
        <div className="row">
          <Link to="/legal-docs" className="btn ghost sm">Biên bản TT78</Link>
          <Link to="/network-provisioning" className="btn ghost sm">Cấp phát Network</Link>
          <Link to="/hilo-inspector" className="btn sm">Kiểm định XML TT78 / Hilo</Link>
        </div>
      </div>

      {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}

      <div className="filter-bar">
        <div className="f-item" style={{ minWidth: 230 }}>
          <label>Phân hệ nguồn ({folders.length})</label>
          <select
            value={folder}
            onChange={e => { setFolder(e.target.value); setPage(1) }}
            style={{ height: 34, borderRadius: 6, border: '1px solid var(--border)', padding: '0 8px' }}
          >
            <option value="">-- Tất cả ({totalCount}) --</option>
            {folders.map(f => (
              <option key={f} value={f}>{f}</option>
            ))}
          </select>
        </div>
        <div className="f-item" style={{ flex: 1, minWidth: 240 }}>
          <label>Tìm kiếm màn hình / trường dữ liệu / route React / API</label>
          <input
            value={q}
            onChange={e => { setQ(e.target.value); setPage(1) }}
            placeholder="VD: Biên bản, ToolGenNetWork, 1VAT, CKS, Log_NKTN, /invoices..."
          />
        </div>
      </div>

      <div className="table-wrap">
        <table>
          <thead>
            <tr>
              <th>#</th>
              <th>Phân hệ</th>
              <th>Màn hình &amp; Mô tả nghiệp vụ</th>
              <th>Trường / Cột nghiệp vụ chính</th>
              <th>Route React</th>
              <th>API kết nối</th>
              <th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {pagedRows.length === 0 && (
              <tr>
                <td colSpan={7} className="center muted" style={{ padding: 20 }}>
                  Không tìm thấy màn hình phù hợp.
                </td>
              </tr>
            )}
            {pagedRows.map(item => (
              <tr key={item.index} className="clickable" onDoubleClick={() => nav(item.reactRoute)} title="Nhấp đúp để mở màn hình">
                <td className="mono">{item.index}</td>
                <td className="mono">{item.folder}</td>
                <td style={{ minWidth: 220 }}>
                  <div><b>{item.title}</b></div>
                  {item.description && <div className="muted" style={{ fontSize: 11.5 }}>{item.description}</div>}
                </td>
                <td style={{ minWidth: 220 }}>
                  <div style={{ display: 'flex', flexWrap: 'wrap', gap: 4 }}>
                    {(item.columns || []).slice(0, 5).map(col => (
                      <span key={col} className="pill" style={{ fontSize: 11 }}>{col}</span>
                    ))}
                  </div>
                </td>
                <td className="mono" style={{ fontSize: 12, color: 'var(--brand)' }}>{item.reactRoute}</td>
                <td className="mono" style={{ fontSize: 11.5 }}>{item.apiEndpoint}</td>
                <td>
                  <Link to={item.reactRoute} className="btn ghost xs">
                    Mở màn hình →
                  </Link>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <Pager
        page={safePage}
        pageSize={pageSize}
        total={filtered.length}
        onPage={setPage}
        onPageSize={(nextSize) => { setPageSize(nextSize); setPage(1) }}
      />
    </div>
  )
}
