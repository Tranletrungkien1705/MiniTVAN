/**
 * InvoiceTemplatesBuilderPage.jsx — Thiết kế Lưới Chi tiết Hàng hóa Hóa đơn (1VAT / NVAT & 11 Ô lưới TD_*).
 * Cho phép tùy chỉnh hiển thị, độ rộng, làm tròn số thập phân và xem trước bản thể hiện lưới dòng hóa đơn.
 */
import React, { useEffect, useState } from 'react'
import { api, buildTableExportPayload } from '../api'
import { Flash, Modal, StatusBadge } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/index.js'

/**
 * Trang cấu hình Ô lưới & Mẫu dòng bảng hàng hóa hóa đơn.
 */
export default function InvoiceTemplatesBuilderPage() {
  const [vatMode, setVatMode] = useState('NVAT')
  const [cells, setCells] = useState([])
  const [blueprint, setBlueprint] = useState(null)
  const [editing, setEditing] = useState(null)
  const [msg, setMsg] = useState(null)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4000) }

  const load = async (mode = vatMode) => {
    try {
      const [c, bp] = await Promise.all([
        api.cellTemplates({ vatMode: mode }),
        api.tbodyBlueprint(mode),
      ])
      setCells(c.items)
      setBlueprint(bp.blueprint)
    } catch (e) {
      flash(false, e.message)
    }
  }

  useEffect(() => { load(vatMode) }, [vatMode])

  const buildCellExport = () => buildTableExportPayload(
    `Cấu hình Ô lưới Chi tiết Hóa đơn (${vatMode})`,
    cells,
    [
      { key: 'templateKey', label: 'Mã thành phần' },
      { key: 'displayName', label: 'Tên hiển thị' },
      { key: 'cssClass', label: 'CSS Class' },
      { key: 'decimalScale', label: 'Số thập phân' },
      { key: 'displayOrder', label: 'Thứ tự' },
      { label: 'Hỗ trợ 1VAT', format: c => c.support1Vat ? 'Có' : 'Không' },
      { label: 'Hỗ trợ NVAT', format: c => c.supportNvat ? 'Có' : 'Không' },
      { key: 'flagActive', label: 'Trạng thái' },
    ],
    `Tổng ${cells.length} ô lưới chi tiết hóa đơn (${vatMode})`,
    `minitvan-cell-templates-${vatMode.toLowerCase()}`
  )

  useVinaPageExport({
    label: `Ô lưới Hóa đơn (${vatMode})`,
    onExcel: () => api.exportTableExcel(buildCellExport()).catch(e => flash(false, e.message)),
    onPdf: () => api.exportTablePdf(buildCellExport(), { inline: true }).catch(e => flash(false, e.message)),
  }, [vatMode, cells])

  const saveEdit = async (e) => {
    e.preventDefault()
    if (!editing) return
    try {
      const r = await api.cellTemplateUpdate(editing.templateKey, {
        displayName: editing.displayName,
        cssClass: editing.cssClass,
        decimalScale: Number(editing.decimalScale) || 0,
        displayOrder: Number(editing.displayOrder) || 1,
        support1Vat: Boolean(editing.support1Vat),
        supportNvat: Boolean(editing.supportNvat),
        flagActive: editing.flagActive,
      })
      flash(true, r.msg)
      setEditing(null)
      load(vatMode)
    } catch (ex) {
      flash(false, ex.message)
    }
  }

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h2 className="card-title">Thiết kế Cột &amp; Ô lưới Chi tiết Hóa đơn (1VAT / NVAT)</h2>
            <div className="muted">Cấu hình 11 thành phần ô lưới hàng hóa (STT, ProductID, SpecName, Thuế suất, Số lượng, Số thực...) và bản mẫu dòng bảng</div>
          </div>
          <div className="row">
            <button className={`btn sm ${vatMode === 'NVAT' ? '' : 'ghost'}`} onClick={() => setVatMode('NVAT')}>Chế độ Nhiều thuế suất (NVAT)</button>
            <button className={`btn sm ${vatMode === '1VAT' ? '' : 'ghost'}`} onClick={() => setVatMode('1VAT')}>Chế độ 1 thuế suất (1VAT)</button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <div className="section-h">
          <span>Xem trước Bản mẫu Dòng Hàng hóa ({vatMode === 'NVAT' ? 'Nhiều thuế suất' : 'Một thuế suất'})</span>
          <span className="pill">{cells.length} cột hoạt động</span>
        </div>
        <div className="table-wrap" style={{ marginBottom: 18 }}>
          <table>
            <thead>
              <tr>
                {cells.map(c => (
                  <th key={c.templateKey}>{c.displayName}</th>
                ))}
              </tr>
            </thead>
            <tbody>
              <tr>
                {cells.map(c => (
                  <td key={c.templateKey} className="mono" style={{ fontSize: 12 }}>
                    {c.templateKey === 'TD_STT' ? '1' :
                     c.templateKey === 'TD_ColumnDelete' ? '×' :
                     c.templateKey === 'TD_InvoiceDtlType' ? 'GOODS' :
                     c.templateKey === 'TD_ProductID' ? 'OTO-SD-2026' :
                     c.templateKey === 'TD_SpecName' || c.templateKey === 'TD_SpecName_ProductID' ? 'Xe ô tô Sedan 1.5AT' :
                     c.templateKey === 'TD_UnitName' ? 'Chiếc' :
                     c.templateKey === 'TD_VATRateCode' ? '10%' :
                     c.templateKey === 'TD_Qty' ? '1.00' :
                     c.templateKey === 'TD_RealNumber' ? '480,000,000' : 'LOT-2026-01'}
                  </td>
                ))}
              </tr>
            </tbody>
          </table>
        </div>

        <div className="section-h">Danh mục Thành phần Ô lưới Chi tiết</div>
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Thứ tự</th>
                <th>Mã thành phần</th>
                <th>Tên hiển thị cột</th>
                <th>Trường dữ liệu</th>
                <th>Điều khiển</th>
                <th>CSS / Độ rộng</th>
                <th>1VAT</th>
                <th>NVAT</th>
                <th>Trạng thái</th>
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {cells.map(c => (
                <tr key={c.id} className="clickable" onClick={() => setEditing({ ...c })} onDoubleClick={() => setEditing({ ...c })} title="Nhấp đúp để xem chi tiết">
                  <td className="center mono">{c.displayOrder}</td>
                  <td className="mono"><b>{c.templateKey}</b></td>
                  <td>
                    <div><b>{c.displayName}</b></div>
                    <div className="muted" style={{ fontSize: 11.5 }}>{c.description}</div>
                  </td>
                  <td className="mono">{c.fieldBinding}</td>
                  <td><span className="pill">{c.controlType}</span></td>
                  <td className="mono">{c.cssClass}</td>
                  <td className="center">{c.support1Vat ? '✓' : '—'}</td>
                  <td className="center">{c.supportNvat ? '✓' : '—'}</td>
                  <td><StatusBadge value={c.flagActive} /></td>
                  <td onClick={e => e.stopPropagation()}>
                    <button className="btn ghost xs" onClick={() => setEditing({ ...c })}>Cấu hình</button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      {editing && (
        <Modal title={`Cấu hình ô lưới: ${editing.templateKey}`} onClose={() => setEditing(null)}>
          <form onSubmit={saveEdit}>
            <div className="form-grid">
              <div>
                <label>Tên hiển thị cột *</label>
                <input value={editing.displayName} onChange={e => setEditing({ ...editing, displayName: e.target.value })} required />
              </div>
              <div>
                <label>Thứ tự hiển thị</label>
                <input type="number" value={editing.displayOrder} onChange={e => setEditing({ ...editing, displayOrder: e.target.value })} />
              </div>
              <div>
                <label>Lớp CSS độ rộng</label>
                <input value={editing.cssClass} onChange={e => setEditing({ ...editing, cssClass: e.target.value })} />
              </div>
              <div>
                <label>Số lẻ thập phân</label>
                <input type="number" min="0" max="6" value={editing.decimalScale} onChange={e => setEditing({ ...editing, decimalScale: e.target.value })} />
              </div>
            </div>
            <div className="row" style={{ gap: 16, marginBottom: 14 }}>
              <label style={{ display: 'flex', alignItems: 'center', gap: 6, margin: 0 }}>
                <input type="checkbox" checked={Boolean(editing.support1Vat)} onChange={e => setEditing({ ...editing, support1Vat: e.target.checked })} />
                Hỗ trợ mẫu 1VAT
              </label>
              <label style={{ display: 'flex', alignItems: 'center', gap: 6, margin: 0 }}>
                <input type="checkbox" checked={Boolean(editing.supportNvat)} onChange={e => setEditing({ ...editing, supportNvat: e.target.checked })} />
                Hỗ trợ mẫu NVAT
              </label>
            </div>
            <div className="row" style={{ justifyContent: 'flex-end' }}>
              <button type="button" className="btn gray" onClick={() => setEditing(null)}>Hủy</button>
              <button type="submit" className="btn">Lưu cấu hình</button>
            </div>
          </form>
        </Modal>
      )}
    </div>
  )
}
