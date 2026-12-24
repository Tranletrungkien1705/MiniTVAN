/**
 * ServiceRegisterPage.jsx — Quản lý Gói bản quyền, Đăng ký Mạng lưới, Khuyến mãi & Thanh toán VNPay License.
 * Bao gồm: Gói cước & Đơn hàng, Áp dụng Khuyến mãi (LoadPromotion / Popup chọn SP KM),
 * và Cổng xác nhận kết quả thanh toán VNPay License Add.
 */
import React, { useEffect, useState } from 'react'
import { api, buildTableExportPayload, fmtDate, fmtDateTime, fmtMoney, fmtNum } from '../api'
import { Flash, Modal, PickerField, StatusBadge, getPropCI } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui/index.js'

/**
 * Trang quản lý Đăng ký dịch vụ, Gói cước, Khuyến mãi & Thanh toán VNPay.
 */
export default function ServiceRegisterPage() {
  const [tab, setTab] = useState('packages')
  const [packages, setPackages] = useState([])
  const [orders, setOrders] = useState([])
  const [networks, setNetworks] = useState([])
  const [hists, setHists] = useState([])
  const [promoProducts, setPromoProducts] = useState([])
  const [vnpTxs, setVnpTxs] = useState([])
  const [vnpay, setVnpay] = useState(null)
  useEffect(() => { api.vnpayConfig().then(setVnpay).catch(() => {}) }, [])
  const [msg, setMsg] = useState(null)
  const [showOrderModal, setShowOrderModal] = useState(false)
  const [showNetModal, setShowNetModal] = useState(false)
  const [showPromoPopup, setShowPromoPopup] = useState(false)
  const [pickedRecord, setPickedRecord] = useState(null)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4500) }

  const loadAll = async () => {
    try {
      const [p, o, n, h, pp, vnp] = await Promise.all([
        api.packages(),
        api.packageOrders(),
        api.networks(),
        api.histRegisters({ page: 1, pageSize: 30 }),
        api.promotionProducts().catch(() => ({ items: [] })),
        api.vnpayTransactions().catch(() => ({ items: [] })),
      ])
      setPackages(p.items)
      setOrders(o.items)
      setNetworks(n.items)
      setHists(h.items)
      setPromoProducts(pp.items)
      setVnpTxs(vnp.items)
    } catch (e) { flash(false, e.message) }
  }

  useEffect(() => { loadAll() }, [])

  const buildServiceExport = () => {
    if (tab === 'vnpay') {
      return buildTableExportPayload(
        'Đối soát Giao dịch Thanh toán VNPay License',
        vnpTxs,
        [
          { key: 'vnpTxnRef', label: 'Mã giao dịch' },
          { key: 'vnpBankCode', label: 'Ngân hàng' },
          { key: 'vnpTransactionNo', label: 'Mã GD VNPay' },
          { key: 'vnpResponseCode', label: 'Mã phản hồi' },
          { label: 'Chữ ký', format: t => t.isSignatureValid ? 'Hợp lệ' : 'Không hợp lệ' },
          { key: 'resultMessage', label: 'Kết quả' },
          { label: 'Thời gian', format: t => fmtDateTime(t.createdAt) },
        ],
        `Tổng ${vnpTxs.length} giao dịch VNPay`,
        'minitvan-doi-soat-vnpay'
      )
    }
    if (tab === 'networks') {
      return buildTableExportPayload('Hồ sơ Mạng lưới Đăng ký Dịch vụ TVAN', networks, null, `Tổng ${networks.length} hồ sơ mạng lưới`, 'minitvan-ho-so-mang-luoi')
    }
    if (tab === 'hist') {
      return buildTableExportPayload('Lịch sử Ký số & Đăng ký Dịch vụ TVAN', hists, null, `Tổng ${hists.length} bản ghi`, 'minitvan-lich-su-ky-so-dk')
    }
    return buildTableExportPayload(
      'Đơn hàng Gói bản quyền Hóa đơn Điện tử',
      orders,
      [
        { key: 'orderCode', label: 'Mã đơn hàng' },
        { key: 'taxCode', label: 'MST' },
        { key: 'packageName', label: 'Tên gói cước' },
        { key: 'packageCode', label: 'Mã gói' },
        { key: 'invoiceQuantity', label: 'SL hóa đơn' },
        { key: 'totalPrice', label: 'Tổng tiền' },
        { label: 'Ngày đặt', format: o => fmtDate(o.orderDate) },
        { label: 'Thanh toán', format: o => o.paymentStatusText || String(o.paymentStatus ?? '') },
      ],
      `Tổng ${orders.length} đơn hàng gói cước`,
      'minitvan-goi-ban-quyen-don-hang'
    )
  }

  useVinaPageExport({
    label: `Dịch vụ & VNPay (${tab})`,
    onExcel: () => api.exportTableExcel(buildServiceExport()).catch(e => flash(false, e.message)),
    onPdf: () => api.exportTablePdf(buildServiceExport(), { inline: true }).catch(e => flash(false, e.message)),
  }, [tab, orders, vnpTxs, networks, hists])

  const actOrder = async (fn, label) => {
    try {
      const r = await fn()
      flash(true, r?.msg || `${label} thành công!`)
      loadAll()
    } catch (e) { flash(false, e.message) }
  }

  const settleOrderViaVnPay = async (order) => {
    try {
      const amount100 = String(Math.round(Number(order.totalPrice || 0) * 100))
      const payload = {
        vnpTxnRef: order.orderCode,
        vnpResponseCode: '00',
        vnpAmount: amount100,
        vnpBankCode: 'NCB',
        vnpTransactionNo: 'VNP' + Date.now().toString().slice(-8),
        vnpOrderInfo: `Thanh toan goi ${order.packageCode}`
      }
      const sig = await api.vnpaySign(payload)
      const res = await api.vnpayReturnLicenseAdd({ ...payload, vnpSecureHash: sig.vnp_SecureHash })
      flash(true, `${res.msg} — Quỹ HĐ MST ${order.taxCode}: ${fmtNum(res.license?.qtyRemain)} số còn lại`)
      loadAll()
    } catch (e) {
      flash(false, e.message)
    }
  }

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h2 className="card-title">Gói bản quyền, Khuyến mãi &amp; Thanh toán VNPay</h2>
          <div className="muted">Quản lý đơn hàng gói cước, tính ưu đãi khuyến mãi, đối soát VNPay License và lịch sử đăng ký mạng lưới</div>
        </div>
        <div className="row">
          <button className="btn ghost sm" onClick={() => setShowPromoPopup(true)}>Chọn SP Khuyến mãi</button>
          <button className="btn ghost sm" onClick={() => setShowNetModal(true)}>+ Đăng ký NNT / Mạng lưới</button>
          <button className="btn sm" onClick={() => setShowOrderModal(true)}>+ Mua gói cước hóa đơn</button>
        </div>
      </div>

      {vnpay?.configured === false && <p role="status"><b>Cổng VNPay chưa cấu hình trên máy chủ (thiếu VNP_HASHSECRET), chưa nhận được kết quả thanh toán. Vẫn thu tiền tay bằng nút Thu tiền.</b></p>}
      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="tabs">
        <button className={`tab-btn ${tab === 'packages' ? 'active' : ''}`} onClick={() => setTab('packages')}>Gói cước &amp; Đơn hàng ({orders.length})</button>
        <button className={`tab-btn ${tab === 'vnpay' ? 'active' : ''}`} onClick={() => setTab('vnpay')}>Khuyến mãi &amp; Đối soát VNPay ({vnpTxs.length})</button>
        <button className={`tab-btn ${tab === 'networks' ? 'active' : ''}`} onClick={() => setTab('networks')}>Hồ sơ Mạng lưới ({networks.length})</button>
        <button className={`tab-btn ${tab === 'hist' ? 'active' : ''}`} onClick={() => setTab('hist')}>Lịch sử Ký số ĐK ({hists.length})</button>
      </div>

      {tab === 'packages' && (
        <>
          <div className="kpi-grid">
            {packages.map(p => (
              <div key={p.id} className="kpi" onClick={() => setShowOrderModal(true)}>
                <div className="v" style={{ fontSize: 16.5, color: 'var(--brand)' }}>{p.packageName}</div>
                <div className="l mono">{p.packageCode} · {fmtNum(p.invoiceQuantity)} HĐ / {p.durationMonths} tháng</div>
                <div className="s"><b>{fmtMoney(p.unitPrice)}</b> (VAT {p.vatRate}%)</div>
              </div>
            ))}
          </div>

          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Mã đơn hàng</th>
                  <th>MST</th>
                  <th>Gói cước</th>
                  <th className="right">SL hóa đơn</th>
                  <th className="right">Tổng tiền</th>
                  <th>Ngày đặt</th>
                  <th>Thanh toán</th>
                  <th>Thao tác</th>
                </tr>
              </thead>
              <tbody>
                {orders.length === 0 && <tr><td colSpan={8} className="center muted">Chưa có đơn hàng gói cước.</td></tr>}
                {orders.map(o => (
                  <tr key={o.id} className="clickable" onClick={() => setPickedRecord({ title: `Chi tiết Đơn hàng ${o.orderCode}`, item: o })} onDoubleClick={() => setPickedRecord({ title: `Chi tiết Đơn hàng ${o.orderCode}`, item: o })} title="Nhấp đúp để xem chi tiết">
                    <td className="mono"><b>{o.orderCode}</b></td>
                    <td className="mono">{o.taxCode}</td>
                    <td>{o.packageName} ({o.packageCode})</td>
                    <td className="right tnum">{fmtNum(o.invoiceQuantity)}</td>
                    <td className="right tnum"><b>{fmtMoney(o.totalPrice)}</b></td>
                    <td className="tnum">{fmtDate(o.orderDate)}</td>
                    <td><StatusBadge value={o.paymentStatus === 1 ? 'PAID' : o.paymentStatus === 2 ? 'CANCELLED' : 'PENDING'} textOverride={o.paymentStatusText} /></td>
                    <td>
                      <div className="row" onClick={e => e.stopPropagation()}>
                        <button type="button" className="btn ghost xs" onClick={() => setPickedRecord({ title: `Chi tiết Đơn hàng ${o.orderCode}`, item: o })}>Chi tiết</button>
                        {o.paymentStatus === 0 && (
                          <>
                            {vnpay?.canSimulate && <button className="btn success xs" onClick={() => settleOrderViaVnPay(o)}>VNPay License</button>}
                            <button className="btn ghost xs" onClick={() => actOrder(() => api.payPackageOrder(o.id), 'Thanh toán đơn hàng')}>Thu tiền</button>
                            <button className="btn danger xs" onClick={() => actOrder(() => api.cancelPackageOrder(o.id), 'Hủy đơn hàng')}>Hủy</button>
                          </>
                        )}
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </>
      )}

      {tab === 'vnpay' && (
        <div>
          <div className="section-h">Sản phẩm &amp; Gói Khuyến mãi đang áp dụng ({promoProducts.length})</div>
          <div className="table-wrap" style={{ marginBottom: 16 }}>
            <table>
              <thead>
                <tr>
                  <th>Mã KM</th>
                  <th>Mã SP / Voucher</th>
                  <th>Tên sản phẩm / Ưu đãi</th>
                  <th>ĐVT</th>
                  <th className="right">Đơn giá</th>
                  <th className="right">Mức giảm</th>
                </tr>
              </thead>
              <tbody>
                {promoProducts.length === 0 && <tr><td colSpan={6} className="center muted">Chưa có sản phẩm khuyến mãi.</td></tr>}
                {promoProducts.map((sp, i) => (
                  <tr key={i} className="clickable" onClick={() => setPickedRecord({ title: `Chi tiết Khuyến mãi ${sp.prmCode}`, item: sp })} onDoubleClick={() => setPickedRecord({ title: `Chi tiết Khuyến mãi ${sp.prmCode}`, item: sp })} title="Nhấp đúp để xem chi tiết">
                    <td className="mono"><b>{sp.prmCode}</b></td>
                    <td className="mono">{sp.refCode}</td>
                    <td>{sp.productName}</td>
                    <td>{sp.unitCode}</td>
                    <td className="right tnum">{fmtMoney(sp.valPrice)}</td>
                    <td className="right tnum" style={{ color: 'var(--ok)' }}><b>{fmtMoney(sp.discountValue)}</b></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <div className="section-h">Lịch sử Giao dịch trả về VNPay License ({vnpTxs.length})</div>
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Mã giao dịch</th>
                  <th>Ngân hàng</th>
                  <th>Mã GD VNPay</th>
                  <th>Mã phản hồi</th>
                  <th>Chữ ký</th>
                  <th>Kết quả</th>
                  <th>Thời gian</th>
                </tr>
              </thead>
              <tbody>
                {vnpTxs.length === 0 && <tr><td colSpan={7} className="center muted">Chưa có giao dịch VNPay nào được ghi nhận.</td></tr>}
                {vnpTxs.map(t => (
                  <tr key={t.id} className="clickable" onClick={() => setPickedRecord({ title: `Giao dịch VNPay ${t.vnpTxnRef}`, item: t })} onDoubleClick={() => setPickedRecord({ title: `Giao dịch VNPay ${t.vnpTxnRef}`, item: t })} title="Nhấp đúp để xem chi tiết">
                    <td className="mono"><b>{t.vnpTxnRef}</b></td>
                    <td>{t.vnpBankCode || '—'}</td>
                    <td className="mono">{t.vnpTransactionNo || '—'}</td>
                    <td className="mono">{t.vnpResponseCode}</td>
                    <td><StatusBadge value={t.isSignatureValid ? '1' : '0'} textOverride={t.isSignatureValid ? 'Hợp lệ' : 'Không hợp lệ'} cssOverride={t.isSignatureValid ? 'success' : 'danger'} /></td>
                    <td>{t.resultMessage}</td>
                    <td className="tnum">{fmtDateTime(t.createdAt)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {tab === 'networks' && (
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>MST</th>
                <th>Tên tổ chức / Doanh nghiệp</th>
                <th>Loại ĐK</th>
                <th>Đại lý</th>
                <th>Gói cước</th>
                <th className="right">Tổng tiền</th>
                <th>Trạng thái</th>
                <th>Ngày tạo</th>
              </tr>
            </thead>
            <tbody>
              {networks.length === 0 && <tr><td colSpan={8} className="center muted">Chưa có hồ sơ đăng ký mạng lưới.</td></tr>}
              {networks.map(n => (
                <tr key={n.id} className="clickable" onClick={() => setPickedRecord({ title: `Hồ sơ Mạng lưới ${n.mst}`, item: n })} onDoubleClick={() => setPickedRecord({ title: `Hồ sơ Mạng lưới ${n.mst}`, item: n })} title="Nhấp đúp để xem chi tiết">
                  <td className="mono"><b>{n.mst}</b></td>
                  <td>{n.orgName}</td>
                  <td><span className="pill">{n.registrationType || 'NETWORK'}</span></td>
                  <td className="mono">{n.dlCode || '—'}</td>
                  <td className="mono">{n.packageIds || '—'}</td>
                  <td className="right tnum">{fmtMoney(n.totalAmountActual || n.totalAmount)}</td>
                  <td><StatusBadge value={n.orderStatus} /></td>
                  <td className="tnum">{fmtDate(n.createdAt)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {tab === 'hist' && (
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Mã lịch sử</th>
                <th>MST</th>
                <th>Loại ĐK</th>
                <th>Mẫu / Ký hiệu</th>
                <th>Serial CA</th>
                <th>Trạng thái</th>
              </tr>
            </thead>
            <tbody>
              {hists.length === 0 && <tr><td colSpan={6} className="center muted">Chưa có lịch sử đăng ký dịch vụ.</td></tr>}
              {hists.map((h, idx) => (
                <tr key={h.histId || idx} className="clickable" onClick={() => setPickedRecord({ title: `Lịch sử ĐK Dịch vụ ${h.histId}`, item: h })} onDoubleClick={() => setPickedRecord({ title: `Lịch sử ĐK Dịch vụ ${h.histId}`, item: h })} title="Nhấp đúp để xem chi tiết">
                  <td className="mono">{h.histId}</td>
                  <td className="mono">{h.mst}</td>
                  <td>{h.regType || '—'}</td>
                  <td className="mono">{h.formNo || '—'} / {h.sign || '—'}</td>
                  <td className="mono">{h.serialNumberCa || '—'}</td>
                  <td><StatusBadge value={h.tThai} /></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {showOrderModal && (
        <OrderModal
          packages={packages}
          onClose={() => setShowOrderModal(false)}
          onSaved={(text) => { setShowOrderModal(false); flash(true, text); loadAll() }}
        />
      )}

      {showNetModal && (
        <NetworkModal
          packages={packages}
          onClose={() => setShowNetModal(false)}
          onSaved={(text) => { setShowNetModal(false); flash(true, text); loadAll() }}
        />
      )}

      {showPromoPopup && (
        <PromotionProductPopup
          items={promoProducts}
          onClose={() => setShowPromoPopup(false)}
          onSelect={(sp) => { setShowPromoPopup(false); flash(true, `Đã chọn SP khuyến mãi ${sp.refCode} (${sp.productName})`) }}
        />
      )}

      {pickedRecord && (
        <Modal title={pickedRecord.title} size="wide" onClose={() => setPickedRecord(null)}>
          <div className="dl">
            {Object.entries(pickedRecord.item || {}).filter(([, v]) => v === null || typeof v !== 'object').map(([k, v]) => (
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

/**
 * Popup chọn sản phẩm khuyến mãi (ShowPopupSelectPromotionProduct).
 */
function PromotionProductPopup({ items, onClose, onSelect }) {
  const [kw, setKw] = useState('')
  const filtered = items.filter(x =>
    `${x.prmCode} ${x.refCode} ${x.productName}`.toLowerCase().includes(kw.trim().toLowerCase())
  )
  return (
    <Modal title="Chọn Sản phẩm / Gói Khuyến mãi" size="wide" onClose={onClose}>
      <div style={{ marginBottom: 10 }}>
        <input value={kw} onChange={e => setKw(e.target.value)} placeholder="Tìm theo mã KM, mã sản phẩm, tên sản phẩm..." />
      </div>
      <div className="table-wrap">
        <table>
          <thead><tr><th>Mã KM</th><th>Mã SP</th><th>Tên sản phẩm / Gói</th><th className="right">Đơn giá</th><th className="right">Giảm giá</th><th></th></tr></thead>
          <tbody>
            {filtered.map((sp, i) => (
              <tr key={i}>
                <td className="mono">{sp.prmCode}</td>
                <td className="mono"><b>{sp.refCode}</b></td>
                <td>{sp.productName}</td>
                <td className="right">{fmtMoney(sp.valPrice)}</td>
                <td className="right" style={{ color: 'var(--ok)' }}>{fmtMoney(sp.discountValue)}</td>
                <td><button type="button" className="btn xs" onClick={() => onSelect(sp)}>Áp dụng</button></td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </Modal>
  )
}

function OrderModal({ packages, onClose, onSaved }) {
  const [f, setF] = useState({
    taxCode: '', packageId: packages[0]?.id || '', quantity: 1,
    paymentMethod: 'VNPAY', payImmediately: false, invoiceBuyerName: '', discountCode: ''
  })
  const [promos, setPromos] = useState([])
  const [saving, setSaving] = useState(false)
  const [err, setErr] = useState('')

  const selectedPkg = packages.find(p => String(p.id) === String(f.packageId)) || packages[0]
  const rawTotal = (Number(selectedPkg?.unitPrice || 0) * (Math.max(0, Math.floor(Number(f.quantity) || 0))))

  const checkPromotions = async () => {
    try {
      const r = await api.loadPromotions({
        mst: f.taxCode,
        packageCode: selectedPkg?.packageCode,
        qty: Math.max(0, Math.floor(Number(f.quantity) || 0)),
        orderAmount: rawTotal,
      })
      setPromos(r.items || [])
    } catch (err) { console.warn('[VinaCore]', err?.message || err); }
  }

  useEffect(() => { if (selectedPkg) checkPromotions() }, [f.packageId, f.quantity])

  const save = async (e) => {
    e.preventDefault(); setErr(''); setSaving(true)
    try {
      const r = await api.createPackageOrder({ ...f, packageId: Number(f.packageId), quantity: Math.max(0, Math.floor(Number(f.quantity) || 0)) })
      onSaved(r.msg || 'Đã tạo đơn hàng gói cước!')
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal title="Đặt mua Gói cước Hóa đơn điện tử" size="wide" onClose={onClose} footer={<>
      <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
      <button type="submit" form="pkg-order-form" className="btn" disabled={saving}>{saving ? 'Đang lưu...' : 'Tạo đơn hàng'}</button>
    </>}>
      <form id="pkg-order-form" onSubmit={save}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
        <div className="form-grid">
          <PickerField
            label="MST đơn vị mua"
            type="nnt"
            required
            value={f.taxCode}
            onChange={v => setF({ ...f, taxCode: v })}
            onPickRow={r => setF(p => ({ ...p, taxCode: getPropCI(r, 'mst') || p.taxCode, invoiceBuyerName: getPropCI(r, 'name') || p.invoiceBuyerName }))}
          />
          <div>
            <label>Gói cước *</label>
            <select value={f.packageId} onChange={e => setF({ ...f, packageId: e.target.value })}>
              {packages.length === 0 && <option value="">-- Đang tải gói cước --</option>}
              {packages.map(p => <option key={p.id} value={p.id}>{p.packageName} ({fmtMoney(p.unitPrice)})</option>)}
            </select>
          </div>
          <div><label>Số lượng gói</label><input type="number" min="1" value={f.quantity} onChange={e => setF({ ...f, quantity: e.target.value })} /></div>
          <div>
            <label>Hình thức xử lý</label>
            <select value={f.payImmediately ? '1' : '0'} onChange={e => setF({ ...f, payImmediately: e.target.value === '1' })}>
              <option value="0">Tạo đơn (Thanh toán qua VNPay License)</option>
              <option value="1">Thanh toán &amp; Kích hoạt ngay</option>
            </select>
          </div>
        </div>

        {promos.length > 0 && (
          <div style={{ marginTop: 10, padding: 10, borderRadius: 8, background: 'var(--brand-soft)', border: '1px solid var(--brand-border)' }}>
            <div style={{ fontWeight: 700, fontSize: 12.5, marginBottom: 6 }}>Khuyến mãi áp dụng tự động:</div>
            {promos.map((pr, idx) => (
              <div key={idx} className="row" style={{ justifyContent: 'space-between', fontSize: 12.5, marginBottom: 4 }}>
                <span><b>{pr.prmCode}</b> — {pr.prmName}</span>
                <span>Giảm: <b style={{ color: 'var(--ok)' }}>{fmtMoney(pr.estimatedDiscount)}</b> · Còn: <b>{fmtMoney(pr.finalAmount)}</b></span>
              </div>
            ))}
          </div>
        )}
      </form>
    </Modal>
  )
}

function NetworkModal({ packages, onClose, onSaved }) {
  const [f, setF] = useState({
    mst: '', name: '', address: '', email: '', dlCode: '', packageIds: packages[0]?.packageCode || 'TVAN_300', qtyLicense: 1
  })
  const [saving, setSaving] = useState(false)
  const [err, setErr] = useState('')

  const save = async (e) => {
    e.preventDefault(); setErr(''); setSaving(true)
    try {
      const r = await api.createNetwork({ ...f, qtyLicense: Number(f.qtyLicense) || 1 })
      onSaved(r.msg || 'Đã đăng ký mạng lưới & NNT!')
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal title="Đăng ký NNT &amp; Mạng lưới mới" onClose={onClose} footer={<>
      <button type="button" className="btn gray" onClick={onClose}>Hủy</button>
      <button type="submit" form="net-reg-form" className="btn" disabled={saving}>{saving ? 'Đang lưu...' : 'Đăng ký ngay'}</button>
    </>}>
      <form id="net-reg-form" onSubmit={save}>
        {err && <Flash msg={{ ok: false, text: err }} onClose={() => setErr('')} />}
        <div className="form-grid">
          <div><label>MST *</label><input value={f.mst} onChange={e => setF({ ...f, mst: e.target.value })} required /></div>
          <div><label>Tên doanh nghiệp *</label><input value={f.name} onChange={e => setF({ ...f, name: e.target.value })} required /></div>
          <div><label>Địa chỉ</label><input value={f.address} onChange={e => setF({ ...f, address: e.target.value })} /></div>
          <div><label>Email</label><input value={f.email} onChange={e => setF({ ...f, email: e.target.value })} /></div>
          <PickerField label="Đại lý giới thiệu" type="dealer" value={f.dlCode} onChange={v => setF({ ...f, dlCode: v })} />
          <div><label>Mã gói cước</label><input value={f.packageIds} onChange={e => setF({ ...f, packageIds: e.target.value })} /></div>
        </div>
      </form>
    </Modal>
  )
}
