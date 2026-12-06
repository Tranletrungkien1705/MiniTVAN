import React, { useEffect, useState } from 'react'
import { api, fmtDate, fmtMoney, fmtNum } from '../api'
import { Flash, Modal, PickerField, StatusBadge, getPropCI } from '../components/UiKit'

export default function ServiceRegisterPage() {
  const [tab, setTab] = useState('packages')
  const [packages, setPackages] = useState([])
  const [orders, setOrders] = useState([])
  const [networks, setNetworks] = useState([])
  const [hists, setHists] = useState([])
  const [msg, setMsg] = useState(null)
  const [showOrderModal, setShowOrderModal] = useState(false)
  const [showNetModal, setShowNetModal] = useState(false)

  const flash = (ok, text) => { setMsg({ ok, text }); if (ok) setTimeout(() => setMsg(null), 4000) }

  const loadAll = async () => {
    try {
      const [p, o, n, h] = await Promise.all([
        api.packages(),
        api.packageOrders(),
        api.networks(),
        api.histRegisters({ page: 1, pageSize: 30 }),
      ])
      setPackages(p.items)
      setOrders(o.items)
      setNetworks(n.items)
      setHists(h.items)
    } catch (e) { flash(false, e.message) }
  }

  useEffect(() => { loadAll() }, [])

  const actOrder = async (fn, label) => {
    try {
      const r = await fn()
      flash(true, r?.msg || `${label} thành công!`)
      loadAll()
    } catch (e) { flash(false, e.message) }
  }

  return (
    <div className="card">
      <div className="card-header">
        <div>
          <h2 className="card-title">Đăng ký dịch vụ, Mạng lưới &amp; Gói cước Hóa đơn</h2>
          <div className="muted">Quản lý đơn hàng gói cước (Inos_LicOrder), đăng ký mạng lưới T-VAN và lịch sử ký số dịch vụ</div>
        </div>
        <div className="row">
          <button className="btn ghost sm" onClick={() => setShowNetModal(true)}>+ Đăng ký NNT / Mạng lưới</button>
          <button className="btn sm" onClick={() => setShowOrderModal(true)}>+ Mua gói cước hóa đơn</button>
        </div>
      </div>

      <Flash msg={msg} onClose={() => setMsg(null)} />

      <div className="tabs">
        <button className={`tab-btn ${tab === 'packages' ? 'active' : ''}`} onClick={() => setTab('packages')}>Gói cước &amp; Đơn hàng ({orders.length})</button>
        <button className={`tab-btn ${tab === 'networks' ? 'active' : ''}`} onClick={() => setTab('networks')}>Hồ sơ Đăng ký Mạng lưới ({networks.length})</button>
        <button className={`tab-btn ${tab === 'hist' ? 'active' : ''}`} onClick={() => setTab('hist')}>Lịch sử ĐK dịch vụ &amp; Ký số ({hists.length})</button>
      </div>

      {tab === 'packages' && (
        <>
          <div className="kpi-grid">
            {packages.map(p => (
              <div key={p.id} className="kpi" onClick={() => setShowOrderModal(true)}>
                <div className="v" style={{ fontSize: 17, color: 'var(--primary)' }}>{p.packageName}</div>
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
                  <tr key={o.id}>
                    <td className="mono"><b>{o.orderCode}</b></td>
                    <td className="mono">{o.taxCode}</td>
                    <td>{o.packageName} ({o.packageCode})</td>
                    <td className="right">{fmtNum(o.invoiceQuantity)}</td>
                    <td className="right"><b>{fmtMoney(o.totalPrice)}</b></td>
                    <td>{fmtDate(o.orderDate)}</td>
                    <td><StatusBadge value={o.paymentStatus === 1 ? 'PAID' : o.paymentStatus === 2 ? 'CANCELLED' : 'PENDING'} textOverride={o.paymentStatusText} /></td>
                    <td>
                      <div className="row">
                        {o.paymentStatus === 0 && (
                          <>
                            <button className="btn success xs" onClick={() => actOrder(() => api.payPackageOrder(o.id), 'Thanh toán đơn hàng')}>Thanh toán</button>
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
                <tr key={n.id}>
                  <td className="mono"><b>{n.mst}</b></td>
                  <td>{n.orgName}</td>
                  <td><span className="pill">{n.registrationType || 'NETWORK'}</span></td>
                  <td className="mono">{n.dlCode || '—'}</td>
                  <td className="mono">{n.packageIds || '—'}</td>
                  <td className="right">{fmtMoney(n.totalAmountActual || n.totalAmount)}</td>
                  <td><StatusBadge value={n.orderStatus} /></td>
                  <td>{fmtDate(n.createdAt)}</td>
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
                <th>HistID</th>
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
                <tr key={h.histId || idx}>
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
    </div>
  )
}

function OrderModal({ packages, onClose, onSaved }) {
  const [f, setF] = useState({
    taxCode: '0101243150', packageId: packages[0]?.id || '', quantity: 1,
    paymentMethod: 'BANK', payImmediately: true, invoiceBuyerName: ''
  })
  const [saving, setSaving] = useState(false)
  const [err, setErr] = useState('')

  const save = async (e) => {
    e.preventDefault(); setErr(''); setSaving(true)
    try {
      const r = await api.createPackageOrder({ ...f, packageId: Number(f.packageId), quantity: Number(f.quantity) || 1 })
      onSaved(r.msg || 'Đã tạo đơn hàng gói cước!')
    } catch (ex) { setErr(ex.message) }
    finally { setSaving(false) }
  }

  return (
    <Modal title="Đặt mua Gói cước Hóa đơn điện tử" onClose={onClose} footer={<>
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
              {packages.map(p => <option key={p.id} value={p.id}>{p.packageName} ({fmtMoney(p.unitPrice)})</option>)}
            </select>
          </div>
          <div><label>Số lượng gói</label><input type="number" min="1" value={f.quantity} onChange={e => setF({ ...f, quantity: e.target.value })} /></div>
          <div>
            <label>Thanh toán ngay</label>
            <select value={f.payImmediately ? '1' : '0'} onChange={e => setF({ ...f, payImmediately: e.target.value === '1' })}>
              <option value="1">Thanh toán &amp; Kích hoạt ngay</option>
              <option value="0">Tạo đơn chờ thanh toán</option>
            </select>
          </div>
        </div>
      </form>
    </Modal>
  )
}

function NetworkModal({ packages, onClose, onSaved }) {
  const [f, setF] = useState({
    mst: '', name: '', address: '', email: '', dlCode: '', packageIds: packages[0]?.packageCode || 'PKG-300', qtyLicense: 1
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
