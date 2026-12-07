import React, { useEffect, useMemo, useState } from 'react'
import { api, buildTableExportPayload } from '../api'
import { ExportActions, Flash } from '../components/UiKit'

export default function ScreensDirectoryPage() {
  const [manifest, setManifest] = useState([])
  const [q, setQ] = useState('')
  const [folder, setFolder] = useState('')
  const [err, setErr] = useState('')

  useEffect(() => {
    fetch('/screens/manifest.json')
      .then(r => r.json())
      .then(d => setManifest(Array.isArray(d?.items) ? d.items : []))
      .catch(e => setErr('Không tải được manifest 124 màn hình: ' + e.message))
  }, [])

  const folders = useMemo(() => {
    const s = new Set(manifest.map(x => x.folder))
    return Array.from(s).sort()
  }, [manifest])

  const filtered = useMemo(() => {
    const kw = q.trim().toLowerCase()
    return manifest.filter(x => {
      if (folder && x.folder !== folder) return false
      if (!kw) return true
      return (
        x.title.toLowerCase().includes(kw) ||
        x.sourceFile.toLowerCase().includes(kw) ||
        x.sourcePath.toLowerCase().includes(kw) ||
        x.folder.toLowerCase().includes(kw)
      )
    })
  }, [manifest, q, folder])

  const exportPayload = () => buildTableExportPayload(
    'Danh mục 124 Màn hình Chuyển đổi 1:1 2018.5.TVAN',
    filtered,
    [
      { key: 'index', label: 'STT' },
      { key: 'folder', label: 'Phân hệ / Thư mục' },
      { key: 'title', label: 'Tên màn hình' },
      { key: 'provenance', label: 'Nguồn gốc 1:1' },
      { key: 'url', label: 'Đường dẫn HTML' },
      { key: 'apiEndpoint', label: 'API kết nối' },
    ],
    `Tổng ${filtered.length} / ${manifest.length} màn hình`,
    'minitvan-124-man-hinh-1-1'
  )

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h2 className="card-title">Kho 124 Màn hình Chuyển đổi 1:1 (wwwroot/screens)</h2>
          <div className="muted">Đầy đủ 124 màn hình tương tác kết nối trực tiếp API thực MiniTVAN, hỗ trợ xuất Excel (.xlsx) &amp; In/Tải PDF</div>
        </div>
        <div className="row">
          <ExportActions
            disabled={filtered.length === 0}
            onExcel={() => api.exportTableExcel(exportPayload())}
            onPdf={() => api.exportTablePdf(exportPayload(), { inline: true })}
            onError={m => setErr(m)}
          />
          <a href="/screens/index.html" target="_blank" rel="noopener noreferrer" className="btn sm">
            Mở Cổng 124 Màn hình
          </a>
        </div>
      </div>

      {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}

      <div className="filter-bar">
        <div className="f-item" style={{ minWidth: 230 }}>
          <label>Thư mục nguồn ({folders.length})</label>
          <select value={folder} onChange={e => setFolder(e.target.value)} style={{ height: 34, borderRadius: 6, border: '1px solid var(--border)', padding: '0 8px' }}>
            <option value="">-- Tất cả ({manifest.length}) --</option>
            {folders.map(f => (
              <option key={f} value={f}>{f}</option>
            ))}
          </select>
        </div>
        <div className="f-item" style={{ flex: 1, minWidth: 240 }}>
          <label>Tìm kiếm tên màn hình / file .cshtml / .aspx</label>
          <input value={q} onChange={e => setQ(e.target.value)} placeholder="VD: 1VAT, CKS, TD400, HoaDonCho, connector..." />
        </div>
      </div>

      <div className="table-wrap">
        <table>
          <thead>
            <tr>
              <th>#</th>
              <th>Thư mục</th>
              <th>Màn hình</th>
              <th>Nguồn gốc 1:1</th>
              <th>API kết nối</th>
              <th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {filtered.map(item => (
              <tr key={item.url}>
                <td className="mono">{item.index}</td>
                <td className="mono">{item.folder}</td>
                <td><b>{item.title}</b></td>
                <td><span className="pill">{item.provenance}</span></td>
                <td className="mono" style={{ fontSize: 11.5 }}>{item.apiEndpoint}</td>
                <td>
                  <a href={item.url} target="_blank" rel="noopener noreferrer" className="btn ghost xs">
                    Mở màn hình ↗
                  </a>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  )
}
