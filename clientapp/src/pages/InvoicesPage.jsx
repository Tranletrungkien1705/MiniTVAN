/**
 * InvoicesPage.jsx — Danh sách Hóa đơn Điện tử Đa dòng (1VAT / NVAT).
 * Wave 2 Tier-A Full-Page Conversion:
 * - + Lập HĐ 1VAT / NVAT -> /invoices/new
 * - Click / Double-click / Mã số HĐ / Xem chi tiết -> /invoices/:id
 * - Xem XML / Kiểm tra TT78 -> /invoices/:id?tab=xml
 */
import React, { useEffect, useState } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { api, buildTableExportPayload, downloadCsvRows, fmtDate, fmtMoney, ISTATUS } from '../api'
import { Flash, Pager, PickerField, StatusBadge } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/index.js'

export default function InvoicesPage() {
  const navigate = useNavigate()
  const [searchParams] = useSearchParams()
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [filter, setFilter] = useState({ q: '', mst: '', customerMst: '', sign: '', status: searchParams.get('status') || '', page: 1, pageSize: 12 })
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 5000) }

  // Chuyển tiếp tương thích link cũ /invoices?id=123 sang trang chi tiết toàn màn hình /invoices/123
  useEffect(() => {
    const qid = Number(searchParams.get('id'))
    if (qid > 0) {
      navigate(`/invoices/${qid}`, { replace: true })
    }
  }, [searchParams, navigate])

  const load = async (f = filter) => {
    setLoading(true)
    try {
      const params = { ...f }
      if (params.status === '') delete params.status
      const r = await api.invoicesSearch(params)
      setRows(r.items)
      setTotal(r.total)
    } catch (e) {
      flash(false, e.message)
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => { load(filter) }, [filter.page])

  const buildInvoicesExport = (list = rows, fileName = 'minitvan-hoa-don-dien-tu') => buildTableExportPayload(
    'Danh sách Hóa đơn Điện tử MiniTVAN',
    list,
    [
      { label: 'Mẫu / Ký hiệu', format: r => `${r.formNo || '1'} / ${r.symbol || ''}` },
      { key: 'no', label: 'Số HĐ' },
      { label: 'Ngày lập', format: r => fmtDate(r.issuedDate) },
      { key: 'nntMst', label: 'MST Người bán' },
      { key: 'buyerName', label: 'Người mua' },
      { key: 'buyerMst', label: 'MST Người mua' },
      { key: 'amount', label: 'Tiền hàng' },
      { key: 'vat', label: 'Thuế VAT' },
      { key: 'total', label: 'Tổng thanh toán' },
      { key: 'tctCode', label: 'Mã CQT' },
      { label: 'Trạng thái', format: r => r.statusText || ISTATUS[r.status] || String(r.status ?? '') },
    ],
    filter.mst ? `MST lọc: ${filter.mst}` : 'Toàn bộ hóa đơn điện tử',
    fileName
  )

  useVinaPageExport({
    label: 'Hóa đơn Điện tử (1VAT / NVAT)',
    onExcel: () => api.exportTableExcel(buildInvoicesExport()).catch(e => flash(false, e.message)),
    onPdf: () => api.exportTablePdf(buildInvoicesExport(), { inline: true }).catch(e => flash(false, e.message)),
  }, [rows, filter.mst])

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h2 className="card-title">Quản lý Hóa đơn Điện tử</h2>
            <div className="muted">Lập hóa đơn đa dòng tự tính thuế suất · Chọn CKS thực từ hồ sơ NNT · Ký số, phát hành CQT &amp; xử lý sai sót TT78</div>
          </div>
          <div className="row">
            <button type="button" className="btn ghost sm" disabled={rows.length === 0} onClick={() => downloadCsvRows('hoa_don_dien_tu.csv', rows)}>
              Xuất CSV
            </button>
            <button type="button" className="btn ghost sm" onClick={() => navigate('/invoices/new?mode=1VAT')}>
              + Lập HĐ 1VAT
            </button>
            <button type="button" className="btn sm" onClick={() => navigate('/invoices/new?mode=NVAT')}>
              + Lập hóa đơn
            </button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <div className="filter-bar">
          <div className="f-item" style={{ minWidth: 190 }}>
            <label>Từ khóa (Số / Mã HĐ / Người mua)</label>
            <input
              value={filter.q}
              onChange={e => setFilter({ ...filter, q: e.target.value })}
              onKeyDown={e => e.key === 'Enter' && (setFilter(p => ({ ...p, page: 1 })), load({ ...filter, page: 1 }))}
              placeholder="Tìm số HĐ, tên người mua..."
            />
          </div>
          <div className="f-item" style={{ minWidth: 200 }}>
            <PickerField label="MST người bán (NNT)" type="nnt" value={filter.mst} onChange={v => setFilter({ ...filter, mst: v })} />
          </div>
          <div className="f-item">
            <label>MST người mua</label>
            <input value={filter.customerMst} onChange={e => setFilter({ ...filter, customerMst: e.target.value })} placeholder="MST KH..." />
          </div>
          <div className="f-item">
            <label>Ký hiệu</label>
            <input value={filter.sign} onChange={e => setFilter({ ...filter, sign: e.target.value })} placeholder="1C26TAA" />
          </div>
          <div className="f-item">
            <label>Trạng thái CQT</label>
            <select value={filter.status} onChange={e => setFilter({ ...filter, status: e.target.value })}>
              <option value="">Tất cả</option>
              {ISTATUS.map((s, i) => <option key={i} value={i}>{s}</option>)}
            </select>
          </div>
          <button type="button" className="btn sm" onClick={() => { const nf = { ...filter, page: 1 }; setFilter(nf); load(nf) }}>Tìm kiếm</button>
          <button type="button" className="btn gray sm" onClick={() => { const nf = { q: '', mst: '', customerMst: '', sign: '', status: '', page: 1, pageSize: 12 }; setFilter(nf); load(nf) }}>Làm mới</button>
        </div>

        <div className="table-wrap" data-no-row-detail="true">
          <table data-no-row-detail="true">
            <thead>
              <tr>
                <th>Mẫu / Ký hiệu</th>
                <th>Số HĐ</th>
                <th>Ngày lập</th>
                <th>Người bán (MST)</th>
                <th>Người mua</th>
                <th className="right">Tiền hàng</th>
                <th className="right">Thuế VAT</th>
                <th className="right">Tổng thanh toán</th>
                <th>Mã CQT</th>
                <th>Trạng thái</th>
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {loading && <tr><td colSpan={11} className="center muted" style={{ padding: 20 }}>Đang tải...</td></tr>}
              {!loading && rows.length === 0 && <tr><td colSpan={11} className="center muted" style={{ padding: 20 }}>Chưa có hóa đơn nào.</td></tr>}
              {!loading && rows.map(i => (
                <tr
                  key={i.id}
                  className="clickable"
                  onClick={() => navigate(`/invoices/${i.id}`)}
                  onDoubleClick={() => navigate(`/invoices/${i.id}`)}
                  title="Nhấp hoặc nhấp đúp để mở trang chi tiết hóa đơn"
                >
                  <td className="mono">{i.formNo || '1'} / <b>{i.symbol}</b></td>
                  <td className="mono">
                    <Link
                      to={`/invoices/${i.id}`}
                      onClick={e => e.stopPropagation()}
                      style={{ color: 'var(--brand)', fontWeight: 700, textDecoration: 'none' }}
                    >
                      {i.no || `#${i.id}`}
                    </Link>
                  </td>
                  <td className="tnum">{fmtDate(i.issuedDate)}</td>
                  <td className="mono">{i.nntMst || '—'}</td>
                  <td>
                    <div><b>{i.buyerName}</b></div>
                    {i.buyerMst && <div className="muted mono" style={{ fontSize: 11.5 }}>MST: {i.buyerMst}</div>}
                  </td>
                  <td className="right tnum">{fmtMoney(i.amount)}</td>
                  <td className="right tnum">{fmtMoney(i.vat)}</td>
                  <td className="right tnum"><b>{fmtMoney(i.total)}</b></td>
                  <td className="mono">{i.tctCode || '—'}</td>
                  <td><StatusBadge value={i.status} textOverride={i.statusText} cssOverride={i.statusCss} /></td>
                  <td>
                    <div className="row" onClick={e => e.stopPropagation()} style={{ flexWrap: 'nowrap' }}>
                      <button type="button" className="btn ghost xs" onClick={() => navigate(`/invoices/${i.id}`)}>
                        Xem chi tiết
                      </button>
                      <button
                        type="button"
                        className="btn ghost xs"
                        title="Xuất dòng hóa đơn sang Excel (.xlsx)"
                        onClick={() => api.exportTableExcel(buildInvoicesExport([i], `minitvan-hd-${i.symbol || 'hd'}-${i.no || i.id}`)).catch(err => flash(false, err.message))}
                      >
                        .xlsx
                      </button>
                      <button
                        type="button"
                        className="btn ghost xs"
                        title="In / Tải PDF hóa đơn"
                        onClick={() => api.invoicePdfOpen(i.id, `hoa-don-${i.symbol}-${i.no || i.id}.pdf`).catch(err => flash(false, err.message))}
                      >
                        .pdf
                      </button>
                      <button
                        type="button"
                        className="btn ghost xs"
                        title="Mở tab Ký CKS & XML TT78"
                        onClick={() => navigate(`/invoices/${i.id}?tab=xml`)}
                      >
                        XML TT78
                      </button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        <Pager page={filter.page} pageSize={filter.pageSize} total={total} onPage={p => setFilter({ ...filter, page: p })} />
      </div>
    </div>
  )
}
