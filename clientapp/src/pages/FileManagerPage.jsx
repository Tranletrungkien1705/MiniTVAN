/**
 * FileManagerPage.jsx — Kho Tài nguyên & Hình ảnh Thương hiệu Doanh nghiệp.
 * Hỗ trợ quản lý thư mục Logos, Templates, Certificates, Attachments,
 * xem trước thông tin tệp, sao chép URL nhúng vào mẫu hóa đơn và tải lên/xóa tệp.
 */
import React, { useEffect, useState } from 'react'
import { api, buildTableExportPayload, fmtDateTime } from '../api'
import { Icon, SkeletonRows } from '../components/EnterprisePrimitives'
import { Flash, Modal } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/index.js'

const FOLDERS = [
  { id: '', label: 'Tất cả thư mục' },
  { id: 'Logos', label: 'Logo doanh nghiệp' },
  { id: 'Templates', label: 'Phôi & Nền hóa đơn' },
  { id: 'Certificates', label: 'Chứng thư số (.cer/.pfx)' },
  { id: 'Attachments', label: 'Tài liệu đính kèm' },
]

/**
 * Trang quản lý Kho tài nguyên & Logo thương hiệu.
 */
export default function FileManagerPage() {
  const [items, setItems] = useState([])
  const [folders, setFolders] = useState({})
  const [folder, setFolder] = useState('')
  const [q, setQ] = useState('')
  const [loading, setLoading] = useState(true)
  const [msg, setMsg] = useState(null)
  const [showUpload, setShowUpload] = useState(false)
  const [picked, setPicked] = useState(null)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4500) }

  const load = async (f = folder, kw = q) => {
    setLoading(true)
    try {
      const r = await api.mediaAssets({ folder: f, q: kw, page: 1, pageSize: 50 })
      setItems(r.items || [])
      setFolders(r.folders || {})
    } catch (e) {
      flash(false, e.message)
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => { load('', '') }, [])

  const buildFileExport = () => buildTableExportPayload(
    'Kho Tài nguyên, Logo & Phôi Hóa đơn MiniTVAN',
    items,
    [
      { key: 'fileCode', label: 'Mã tài nguyên' },
      { key: 'fileName', label: 'Tên tệp tin' },
      { key: 'folder', label: 'Thư mục' },
      { key: 'contentType', label: 'Định dạng MIME' },
      { label: 'Dung lượng', format: it => `${((Number(it.sizeBytes) || 0) / 1024).toFixed(1)} KB` },
      { key: 'publicUrl', label: 'Đường dẫn Public URL' },
      { label: 'Ngày tải lên', format: it => fmtDateTime(it.createdAt) },
    ],
    folder ? `Thư mục: ${folder} (${items.length} tệp)` : `Tổng ${items.length} tài nguyên`,
    'minitvan-kho-tai-nguyen'
  )

  useVinaPageExport({
    label: 'Kho Tài nguyên & Logo',
    onExcel: () => api.exportTableExcel(buildFileExport()).catch(e => flash(false, e.message)),
    onPdf: () => api.exportTablePdf(buildFileExport(), { inline: true }).catch(e => flash(false, e.message)),
  }, [items, folder])

  const copyUrl = async (url) => {
    try {
      await navigator.clipboard.writeText(url)
      flash(true, `Đã sao chép đường dẫn: ${url}`)
    } catch {
      flash(true, `Đường dẫn tệp: ${url}`)
    }
  }

  const handleDelete = async (fileCode) => {
    try {
      const r = await api.mediaDelete(fileCode)
      flash(true, r.msg)
      load(folder, q)
    } catch (e) {
      flash(false, e.message)
    }
  }

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h2 className="card-title">Kho Tài nguyên, Logo &amp; Phôi Hóa đơn</h2>
            <div className="muted">Quản lý logo doanh nghiệp, hình nền mẫu hóa đơn chuẩn TT78, chứng thư số và tệp đính kèm</div>
          </div>
          <div className="row">
            <button className="btn ghost sm" onClick={() => load(folder, q)}>Làm mới</button>
            <button className="btn sm" onClick={() => setShowUpload(true)}>+ Tải lên tài nguyên</button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <div className="tabs">
          {FOLDERS.map(f => (
            <button
              key={f.id || 'ALL'}
              type="button"
              className={`tab-btn ${folder === f.id ? 'active' : ''}`}
              onClick={() => { setFolder(f.id); load(f.id, q) }}
            >
              {f.label} {f.id && folders[f.id] !== undefined ? `(${folders[f.id]})` : ''}
            </button>
          ))}
        </div>

        <div className="filter-bar">
          <div className="f-item" style={{ flex: 2 }}>
            <label>Tìm kiếm tệp tin (Mã / Tên tệp / Mô tả)</label>
            <input
              value={q}
              onChange={e => setQ(e.target.value)}
              onKeyDown={e => e.key === 'Enter' && load(folder, q)}
              placeholder="Nhập tên logo, mẫu nền..."
            />
          </div>
          <button className="btn sm" onClick={() => load(folder, q)}>Tìm kiếm</button>
          <button className="btn gray sm" onClick={() => { setQ(''); load(folder, '') }}>Đặt lại</button>
        </div>

        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Mã tài nguyên</th>
                <th>Tên tệp tin</th>
                <th>Thư mục</th>
                <th>Định dạng</th>
                <th className="right">Dung lượng</th>
                <th>Đường dẫn sử dụng</th>
                <th>Ngày tải lên</th>
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {loading && <SkeletonRows cols={8} rows={5} />}
              {!loading && items.length === 0 && (
                <tr><td colSpan={8} className="center muted" style={{ padding: 20 }}>Chưa có tệp tin nào trong thư mục này.</td></tr>
              )}
              {!loading && items.map(it => (
                <tr key={it.id} className="clickable" onClick={() => setPicked(it)} onDoubleClick={() => setPicked(it)} title="Nhấp đúp để xem chi tiết">
                  <td className="mono"><b>{it.fileCode}</b></td>
                  <td>
                    <div style={{ display: 'flex', alignItems: 'center', gap: 7 }}>
                      <Icon name="folder" size={14} />
                      <span><b>{it.fileName}</b></span>
                    </div>
                    {it.description && <div className="muted" style={{ fontSize: 11.5 }}>{it.description}</div>}
                  </td>
                  <td><span className="pill">{it.folder}</span></td>
                  <td className="mono">{it.contentType}</td>
                  <td className="right mono">{(it.sizeBytes / 1024).toFixed(1)} KB</td>
                  <td className="mono">{it.publicUrl}</td>
                  <td>{fmtDateTime(it.createdAt)}</td>
                  <td>
                    <div className="row" onClick={e => e.stopPropagation()}>
                      <button className="btn ghost xs" onClick={() => copyUrl(it.publicUrl)}>Chép URL</button>
                      <button className="btn danger xs" onClick={() => handleDelete(it.fileCode)}>Xóa</button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      {picked && (
        <Modal
          title={`Thông tin tệp tin: ${picked.fileName}`}
          onClose={() => setPicked(null)}
          footer={
            <>
              <button className="btn ghost sm" onClick={() => copyUrl(picked.publicUrl)}>Sao chép URL</button>
              <button className="btn gray sm" onClick={() => setPicked(null)}>Đóng</button>
            </>
          }
        >
          <div className="dl">
            <div className="dl-item"><span className="k">Mã tài nguyên</span><span className="v mono">{picked.fileCode}</span></div>
            <div className="dl-item"><span className="k">Thư mục</span><span className="v">{picked.folder}</span></div>
            <div className="dl-item"><span className="k">Loại MIME</span><span className="v mono">{picked.contentType}</span></div>
            <div className="dl-item"><span className="k">Dung lượng</span><span className="v mono">{picked.sizeBytes.toLocaleString('vi-VN')} bytes</span></div>
            <div className="dl-item" style={{ gridColumn: '1 / -1' }}><span className="k">Đường dẫn Public URL</span><span className="v mono">{picked.publicUrl}</span></div>
            <div className="dl-item" style={{ gridColumn: '1 / -1' }}><span className="k">Mô tả</span><span className="v">{picked.description || '—'}</span></div>
          </div>
        </Modal>
      )}

      {showUpload && (
        <UploadMediaModal
          defaultFolder={folder || 'Logos'}
          onClose={() => setShowUpload(false)}
          onSaved={(text) => { setShowUpload(false); flash(true, text); load(folder, q) }}
        />
      )}
    </div>
  )
}

/**
 * Modal đăng ký / tải lên tệp tài nguyên mới vào Kho lưu trữ.
 */
function UploadMediaModal({ defaultFolder, onClose, onSaved }) {
  const [f, setF] = useState({
    fileCode: '',
    fileName: '',
    folder: defaultFolder,
    publicUrl: '',
    sizeBytes: 32768,
    description: ''
  })
  const [saving, setSaving] = useState(false)
  const [err, setErr] = useState('')

  const submit = async (e) => {
    e.preventDefault()
    setSaving(true); setErr('')
    try {
      const r = await api.mediaCreate({
        ...f,
        sizeBytes: Number(f.sizeBytes) || 32768
      })
      onSaved(r.msg)
    } catch (ex) {
      setErr(ex.message)
    } finally {
      setSaving(false)
    }
  }

  return (
    <Modal title="Thêm tài nguyên mới vào Kho lưu trữ" onClose={onClose}>
      {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
      <form onSubmit={submit}>
        <div className="form-grid">
          <div>
            <label>Tên tệp tin *</label>
            <input value={f.fileName} onChange={e => setF({ ...f, fileName: e.target.value })} placeholder="VD: logo-congty.png" required />
          </div>
          <div>
            <label>Thư mục lưu trữ</label>
            <select value={f.folder} onChange={e => setF({ ...f, folder: e.target.value })}>
              <option value="Logos">Logos (Logo doanh nghiệp)</option>
              <option value="Templates">Templates (Phôi &amp; Nền hóa đơn)</option>
              <option value="Certificates">Certificates (Chứng thư số)</option>
              <option value="Attachments">Attachments (Tài liệu đính kèm)</option>
            </select>
          </div>
          <div>
            <label>Mã tài nguyên (tùy chọn)</label>
            <input value={f.fileCode} onChange={e => setF({ ...f, fileCode: e.target.value })} placeholder="Tự động sinh nếu để trống" />
          </div>
          <div>
            <label>Dung lượng (bytes)</label>
            <input type="number" value={f.sizeBytes} onChange={e => setF({ ...f, sizeBytes: e.target.value })} />
          </div>
        </div>
        <div style={{ marginBottom: 12 }}>
          <label>Đường dẫn Public URL (tùy chọn)</label>
          <input value={f.publicUrl} onChange={e => setF({ ...f, publicUrl: e.target.value })} placeholder="/uploads/logos/logo-congty.png" />
        </div>
        <div style={{ marginBottom: 14 }}>
          <label>Mô tả tài nguyên</label>
          <input value={f.description} onChange={e => setF({ ...f, description: e.target.value })} placeholder="Logo hiển thị trên góc trái hóa đơn GTGT..." />
        </div>
        <div className="row" style={{ justifyContent: 'flex-end' }}>
          <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
          <button type="submit" className="btn" disabled={saving}>{saving ? 'Đang lưu...' : 'Lưu tài nguyên'}</button>
        </div>
      </form>
    </Modal>
  )
}
