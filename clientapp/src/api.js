const BASE = '/api/v1'

export function qs(params = {}) {
  const sp = new URLSearchParams()
  for (const [k, v] of Object.entries(params)) {
    if (v !== undefined && v !== null && String(v).trim() !== '') {
      sp.set(k, String(v).trim())
    }
  }
  const s = sp.toString()
  return s ? `?${s}` : ''
}

export async function apiFetch(path, opts = {}) {
  const url = path.startsWith('/api/') ? path : BASE + path
  const userRaw = localStorage.getItem('tvan_user')
  let userCode = ''
  try { userCode = userRaw ? JSON.parse(userRaw)?.userCode || '' : '' } catch {}
  const headers = {
    'Content-Type': 'application/json',
    ...(userCode ? { 'X-User': userCode } : {}),
    ...(opts.headers || {})
  }
  const res = await fetch(url, {
    credentials: 'same-origin',
    ...opts,
    headers,
    body: opts.body !== undefined ? JSON.stringify(opts.body) : undefined
  })
  const text = await res.text()
  let data = null
  try { data = text ? JSON.parse(text) : null } catch { data = text }
  if (!res.ok) {
    const code = data?.errorCode ? `[${data.errorCode}] ` : ''
    const msg = data?.error || data?.title || (typeof data === 'string' && data) || `Lỗi HTTP ${res.status}`
    throw new Error(code + msg)
  }
  return data
}

export function extractList(data) {
  if (!data) return { items: [], total: 0, page: 1, pageSize: 20 }
  if (Array.isArray(data)) return { items: data, total: data.length, page: 1, pageSize: data.length || 20 }
  const items = data.items || data.Items || data.data || data.Data || data.rows || data.Rows || data.results || []
  const total = data.total ?? data.Total ?? data.totalCount ?? data.TotalCount ?? data.itemsCount ?? items.length
  const page = data.page ?? data.Page ?? 1
  const pageSize = data.pageSize ?? data.PageSize ?? 20
  return { items: Array.isArray(items) ? items : [], total, page, pageSize, raw: data }
}

export async function downloadBlobFromApi(path, opts = {}) {
  const url = path.startsWith('/api/') ? path : BASE + path
  const userRaw = localStorage.getItem('tvan_user')
  let userCode = ''
  try { userCode = userRaw ? JSON.parse(userRaw)?.userCode || '' : '' } catch {}
  const headers = {
    ...(userCode ? { 'X-User': userCode } : {}),
    ...(opts.body !== undefined ? { 'Content-Type': 'application/json' } : {}),
    ...(opts.headers || {})
  }
  const res = await fetch(url, {
    method: opts.method || 'GET',
    credentials: 'same-origin',
    headers,
    body: opts.body !== undefined ? JSON.stringify(opts.body) : undefined
  })
  if (!res.ok) {
    const text = await res.text()
    let msg = `Lỗi HTTP ${res.status}`
    try {
      const data = text ? JSON.parse(text) : null
      msg = data?.error || data?.title || (typeof data === 'string' && data) || msg
    } catch {
      if (text) msg = text
    }
    throw new Error(msg)
  }
  const blob = await res.blob()
  let fileName = opts.filename || 'minitvan-export'
  const disp = res.headers.get('Content-Disposition') || ''
  const matchUtf8 = disp.match(/filename\*=UTF-8''([^;]+)/i)
  const matchPlain = disp.match(/filename="?([^";]+)"?/i)
  if (matchUtf8?.[1]) fileName = decodeURIComponent(matchUtf8[1])
  else if (matchPlain?.[1]) fileName = matchPlain[1]

  const blobUrl = URL.createObjectURL(blob)
  if (opts.openInNewTab) {
    const win = window.open(blobUrl, '_blank', 'noopener,noreferrer')
    if (win) {
      setTimeout(() => URL.revokeObjectURL(blobUrl), 60000)
      return fileName
    }
  }
  const a = document.createElement('a')
  a.href = blobUrl
  a.download = fileName
  document.body.appendChild(a)
  a.click()
  document.body.removeChild(a)
  setTimeout(() => URL.revokeObjectURL(blobUrl), 1500)
  return fileName
}

export function buildTableExportPayload(title, rows = [], columnsSpec = null, subtitle = '', fileName = '') {
  const safeRows = Array.isArray(rows) ? rows : []
  let specs = []
  if (Array.isArray(columnsSpec) && columnsSpec.length > 0) {
    specs = columnsSpec.map(c => (typeof c === 'string' ? { key: c, label: c } : c))
  } else if (safeRows.length > 0) {
    specs = Object.keys(safeRows[0])
      .filter(k => safeRows[0][k] === null || typeof safeRows[0][k] !== 'object')
      .slice(0, 12)
      .map(k => ({ key: k, label: k }))
  } else {
    specs = [{ key: 'data', label: 'Dữ liệu' }]
  }

  const columns = specs.map(s => s.label || s.key)
  const matrix = safeRows.map(row => specs.map(s => {
    if (typeof s.format === 'function') return s.format(row)
    const val = row?.[s.key]
    if (val === undefined || val === null) return ''
    if (typeof val === 'object') return ''
    return val
  }))

  return {
    title: title || 'Báo cáo dữ liệu MiniTVAN',
    subtitle: subtitle || '',
    fileName: fileName || '',
    columns,
    rows: matrix
  }
}

export function downloadCsvRows(filename, rows = []) {
  if (!rows || rows.length === 0) return
  const keys = Object.keys(rows[0]).filter(k => rows[0][k] === null || typeof rows[0][k] !== 'object')
  const esc = (v) => {
    const s = v === null || v === undefined ? '' : String(v)
    return `"${s.replace(/"/g, '""')}"`
  }
  const lines = [
    keys.map(esc).join(','),
    ...rows.map(r => keys.map(k => esc(r[k])).join(','))
  ]
  const blob = new Blob(['\uFEFF' + lines.join('\r\n')], { type: 'text/csv;charset=utf-8;' })
  const url = URL.createObjectURL(blob)
  const a = document.createElement('a')
  a.href = url
  a.download = filename.endsWith('.csv') ? filename : `${filename}.csv`
  document.body.appendChild(a)
  a.click()
  document.body.removeChild(a)
  URL.revokeObjectURL(url)
}

export function fmtMoney(n) {
  if (n === null || n === undefined || n === '') return '—'
  const v = Number(n)
  return Number.isNaN(v) ? String(n) : v.toLocaleString('vi-VN') + ' đ'
}

export function fmtNum(n) {
  if (n === null || n === undefined || n === '') return '—'
  const v = Number(n)
  return Number.isNaN(v) ? String(n) : v.toLocaleString('vi-VN')
}

export function fmtDate(s) {
  if (!s) return '—'
  const d = new Date(s)
  return Number.isNaN(d.getTime()) ? String(s) : d.toLocaleDateString('vi-VN')
}

export function fmtDateTime(s) {
  if (!s) return '—'
  const d = new Date(s)
  return Number.isNaN(d.getTime()) ? String(s) : d.toLocaleString('vi-VN')
}

export function todayIso() { return new Date().toISOString().slice(0, 10) }
export function monthIso() { return new Date().toISOString().slice(0, 7) }

export const ISTATUS = ['Nháp', 'Đang gửi TCT', 'CQT chấp nhận', 'CQT từ chối', 'Đã hủy']

// Lookups cho PopupPickerModal trên toàn hệ thống MiniTVAN
export const lookups = {
  nnts: (q = '') => apiFetch('/nnts' + qs({ q })).then(extractList),
  tempInvoices: (q = '') => apiFetch('/temp-invoices' + qs({ q })).then(extractList),
  customers: (q = '') => apiFetch('/customers' + qs({ q })).then(extractList),
  productIds: (q = '') => apiFetch('/product-ids' + qs({ q })).then(extractList),
  provinces: (q = '') => apiFetch('/mst-provinces' + qs({ provinceName: q, Page: 1, PageSize: 100 })).then(extractList),
  districts: (q = '') => apiFetch('/mst-districts/list' + qs({ districtName: q, Page: 1, PageSize: 100 })).then(extractList),
  govTaxIds: (q = '') => apiFetch('/mst-govtaxids/list' + qs({ govTaxName: q, Page: 1, PageSize: 100 })).then(extractList),
  dealers: (q = '') => apiFetch('/mst-dealers' + qs({ dlname: q, Page: 1, PageSize: 100 })).then(extractList),
  departments: (q = '') => apiFetch('/mst-departments' + qs({ departmentName: q, Page: 1, PageSize: 100 })).then(extractList),
  countries: (q = '') => apiFetch('/mst-countries' + qs({ countryName: q, Page: 1, PageSize: 100 })).then(extractList),
  nntTypes: (q = '') => apiFetch('/mst-nnttypes' + qs({ nntTypeName: q, Page: 1, PageSize: 100 })).then(extractList),
  customerNntTypes: (q = '') => apiFetch('/mst-customer-nnttypes' + qs({ cusNntTypeName: q, Page: 1, PageSize: 100 })).then(extractList),
  invoiceTypes: (q = '') => apiFetch('/invoice-types' + qs({ all: true, q })).then(extractList),
  tempGroups: (q = '') => apiFetch('/invoice-temp-groups' + qs({ q })).then(extractList),
  packages: () => apiFetch('/packages').then(extractList),
  sysUsers: (q = '') => apiFetch('/sys-users/list' + qs({ username: q, Page: 1, PageSize: 100 })).then(extractList),
  sysGroups: (q = '') => apiFetch('/sys-groups/list' + qs({ groupName: q, Page: 1, PageSize: 100 })).then(extractList),
  invoices: (q = '') => apiFetch('/invoices/search' + qs({ q, page: 1, pageSize: 50 })).then(extractList),
}

export const api = {
  // Account & Auth
  login: (b) => apiFetch('/account/login', { method: 'POST', body: b }),
  loginLogs: (userCode) => apiFetch('/account/login-logs' + qs({ userCode })).then(extractList),
  forgetPassword: (b) => apiFetch('/account/forget', { method: 'POST', body: b }),
  resetPassword: (b) => apiFetch('/account/reset', { method: 'POST', body: b }),

  // Dashboard & License
  dashboard: () => apiFetch('/dashboard'),
  dashboardSummary: (mst) => apiFetch('/dashboard/summary' + qs({ mst })),
  dashboardLicense: (mst) => apiFetch('/dashboard/license/by-mst' + qs({ mst })),
  increaseLicense: (b) => apiFetch('/dashboard/license/increase', { method: 'POST', body: b }),
  homeAbout: (mst) => apiFetch('/home/about' + qs({ mst })),

  // Mst_NNT & CKS & StopService
  nnts: (q) => apiFetch('/nnts' + qs({ q })).then(extractList),
  nntGet: (id) => apiFetch(`/nnts/${id}`),
  createNnt: (b) => apiFetch('/nnts', { method: 'POST', body: b }),
  updateNntProfile: (id, b) => apiFetch(`/nnts/${id}/profile`, { method: 'PUT', body: b }),
  updateNntAdmin: (id, b) => apiFetch(`/nnts/${id}/admin`, { method: 'PUT', body: b }),
  lockNnt: (id, locked) => apiFetch(`/nnts/${id}/lock`, { method: 'POST', body: { locked } }),
  registerNnt: (id) => apiFetch(`/nnts/${id}/register`, { method: 'POST' }),
  nntCksList: (id) => apiFetch(`/nnts/${id}/cks`).then(extractList),
  nntCksAdd: (id, b) => apiFetch(`/nnts/${id}/cks`, { method: 'POST', body: b }),
  nntCksUpdate: (id, cksId, b) => apiFetch(`/nnts/${id}/cks/${cksId}`, { method: 'PUT', body: b }),
  nntCksDelete: (id, cksId) => apiFetch(`/nnts/${id}/cks/${cksId}`, { method: 'DELETE' }),
  stopServiceList: (mst) => apiFetch('/mst-nnt/stop-service' + qs({ mst })).then(extractList),
  stopServiceCreate: (b) => apiFetch('/mst-nnt/stop-service', { method: 'POST', body: b }),
  stopServiceSign: (b) => apiFetch('/mst-nnt/stop-service/cks-submit', { method: 'POST', body: b }),

  // Invoice_Invoice (Search, View, Create Multi-line NVAT/1VAT/SS/CKTM, ProvideNo, Sign, Transmit, Cancel, Copy)
  invoicesSearch: (f) => apiFetch('/invoices/search' + qs(f)).then(extractList),
  invoices: (f) => apiFetch('/invoices' + qs(f)).then(extractList),
  invoiceGet: (id) => apiFetch(`/invoices/${id}`),
  invoiceView: (id) => apiFetch(`/invoices/${id}/view`),
  invoiceXmlInspect: (id) => apiFetch(`/invoices/${id}/xml-inspect`),
  invoiceHiloValidate: (id) => apiFetch(`/invoices/${id}/hilo-uat-validate`, { method: 'POST' }),
  hiloQueue: (f) => apiFetch('/tvan/hilo-queue' + qs(f)),
  hiloPush: (b) => apiFetch('/tvan/hilo-queue/push', { method: 'POST', body: b }),
  hiloRetry: (id) => apiFetch(`/tvan/hilo-queue/${id}/retry`, { method: 'POST' }),
  hiloRetryAll: () => apiFetch('/tvan/hilo-queue/retry-all', { method: 'POST' }),
  invoiceXmlDownload: (id, filename) => downloadBlobFromApi(`/invoices/${id}/xml`, { filename }),
  invoicePdfOpen: (id, filename) => downloadBlobFromApi(`/invoices/${id}/pdf`, { openInNewTab: true, filename }),
  invoiceUpdatePartial: (id, b) => apiFetch(`/invoices/${id}`, { method: 'PUT', body: b }),
  invoiceDelete: (id) => apiFetch(`/invoices/${id}`, { method: 'DELETE' }),
  invoiceLock: (id, locked) => apiFetch(`/invoices/${id}/lock`, { method: 'POST', body: { locked } }),
  invoiceProvideNo: (id) => apiFetch(`/invoices/${id}/provide-no`, { method: 'POST' }),
  invoiceSign: (id, b = {}) => apiFetch(`/invoices/${id}/sign`, { method: 'POST', body: b }),
  invoiceTransmit: (id) => apiFetch(`/invoices/${id}/transmit`, { method: 'POST' }),
  invoiceCancel: (id) => apiFetch(`/invoices/${id}/cancel`, { method: 'POST' }),
  invoiceCopy: (id, b = null) => apiFetch(`/invoices/${id}/copy`, { method: 'POST', body: b }),
  invoiceCopyCktm: (id, b = null) => apiFetch(`/invoices/${id}/copy-cktm`, { method: 'POST', body: b }),
  invoiceCreateSimple: (b) => apiFetch('/invoices', { method: 'POST', body: b }),
  invoiceCreateSs: (b) => apiFetch('/invoices/ss', { method: 'POST', body: b }),
  invoiceCreateCktm: (b) => apiFetch('/invoices/cktm', { method: 'POST', body: b }),
  invoiceCreate1Vat: (b) => apiFetch('/invoices/1vat', { method: 'POST', body: b }),
  nvatMetadata: () => apiFetch('/invoices/nvat/metadata'),
  nvatCalculate: (b) => apiFetch('/invoices/nvat/calculate', { method: 'POST', body: b }),
  nvatSave: (b) => apiFetch('/invoices/nvat', { method: 'POST', body: b }),
  lookup: (code) => apiFetch(`/lookup/${encodeURIComponent(code)}`),

  // Temp Invoices (Mẫu hóa đơn)
  tempInvoices: (q) => apiFetch('/temp-invoices' + qs({ q })).then(extractList),
  tempInvoiceCreate: (b) => apiFetch('/temp-invoices', { method: 'POST', body: b }),
  tempInvoiceUpdate: (id, b) => apiFetch(`/temp-invoices/${id}`, { method: 'PUT', body: b }),
  tempInvoiceIssued: (id, b = {}) => apiFetch(`/temp-invoices/${id}/issued`, { method: 'POST', body: b }),
  tempInvoiceInactive: (id, flagActive = '0') => apiFetch(`/temp-invoices/${id}/inactive`, { method: 'POST', body: { flagActive } }),
  tempInvoiceCancel: (id, cancelReason = '') => apiFetch(`/temp-invoices/${id}/cancel`, { method: 'POST', body: { cancelReason } }),
  reportbroTemplate: (invoiceTGroupCode, nntId) => apiFetch('/temp-invoices/reportbro-template' + qs({ invoiceTGroupCode, nntId })),

  // Networks, Register, Packages, Hist_RegisterServices
  networks: (q) => apiFetch('/networks' + qs({ q })).then(extractList),
  createNetwork: (b) => apiFetch('/networks', { method: 'POST', body: b }),
  registrations: (q) => apiFetch('/register' + qs({ q })).then(extractList),
  createRegistration: (b) => apiFetch('/register', { method: 'POST', body: b }),
  packages: () => apiFetch('/packages').then(extractList),
  packageOrders: (taxCode) => apiFetch('/packages/orders' + qs({ taxCode })).then(extractList),
  createPackageOrder: (b) => apiFetch('/packages/orders', { method: 'POST', body: b }),
  payPackageOrder: (id, paymentMethod = 'BANK') => apiFetch(`/packages/orders/${id}/pay`, { method: 'POST', body: { paymentMethod } }),
  cancelPackageOrder: (id) => apiFetch(`/packages/orders/${id}/cancel`, { method: 'POST' }),
  histRegisters: (f) => apiFetch('/hist-register-services' + qs(f)).then(extractList),
  createHistRegister: (b, server = false) => apiFetch(server ? '/hist-register-services/esign-server' : '/hist-register-services/esign', { method: 'POST', body: b }),

  // Reports & Export (Excel ClosedXML + PDF QuestPDF)
  reportUsage: (f) => apiFetch('/reports/invoice-usage' + qs(f)).then(extractList),
  reportSummary01: (f) => apiFetch('/report/invoice-summary-01' + qs(f)).then(extractList),
  reportDashboardSummary: (f) => apiFetch('/dashboard/summary' + qs(f)),
  reportLogTruyenNhan: (f) => apiFetch('/mst-guitonghop/log-truyen-nhan' + qs(f)).then(extractList),
  exportTvanExcel: (mst = '') => downloadBlobFromApi('/export/tvan.xlsx' + qs({ mst }), { filename: `minitvan-truyen-nhan-${mst || 'toan-bo'}.xlsx` }),
  exportTvanPdf: (mst = '', { inline = true } = {}) => downloadBlobFromApi('/export/tvan.pdf' + qs({ mst, inline: inline ? 'true' : '' }), { filename: `minitvan-bao-cao-tct-${mst || 'toan-bo'}.pdf`, openInNewTab: inline }),
  exportTableExcel: (payload) => downloadBlobFromApi('/export/table.xlsx', { method: 'POST', body: payload, filename: `${payload?.fileName || 'du-lieu-minitvan'}.xlsx` }),
  exportTablePdf: (payload, { inline = true } = {}) => downloadBlobFromApi('/export/table.pdf' + qs({ inline: inline ? 'true' : '' }), { method: 'POST', body: payload, filename: `${payload?.fileName || 'du-lieu-minitvan'}.pdf`, openInNewTab: inline }),

  // Dashboard Analytics & Wave 9 Enterprise Modules
  dashboardAnalytics: () => apiFetch('/dashboard/analytics'),

  // CKFinder Media Assets (connector, popup, popups, standalone)
  mediaAssets: (f) => apiFetch('/media-assets' + qs(f)),
  mediaCreate: (b) => apiFetch('/media-assets', { method: 'POST', body: b }),
  mediaUpdate: (fileCode, b) => apiFetch(`/media-assets/${encodeURIComponent(fileCode)}`, { method: 'PUT', body: b }),
  mediaDelete: (fileCode) => apiFetch(`/media-assets/${encodeURIComponent(fileCode)}`, { method: 'DELETE' }),

  // Email Templates (Issue, Delete, Revoke)
  emailTemplates: (f) => apiFetch('/email-templates' + qs(f)).then(extractList),
  emailTemplateUpdate: (code, b) => apiFetch(`/email-templates/${encodeURIComponent(code)}`, { method: 'PUT', body: b }),
  emailTemplateCreate: (b) => apiFetch('/email-templates', { method: 'POST', body: b }),
  emailTemplateRender: (b) => apiFetch('/email-templates/render', { method: 'POST', body: b }),
  sendMailLogs: (f) => apiFetch('/register/sendmail' + qs(f)).then(extractList),

  // License Promotions & VNPay License Return
  loadPromotions: (b) => apiFetch('/license/load-promotion', { method: 'POST', body: b }),
  promotionProducts: (f) => apiFetch('/license/promotion-products' + qs(f)).then(extractList),
  vnpaySign: (b) => apiFetch('/register/vnpay-sign', { method: 'POST', body: b }),
  vnpayReturnLicenseAdd: (b) => apiFetch('/license/vnpay-return', { method: 'POST', body: b }),
  vnpayTransactions: (txnRef) => apiFetch('/register/vnpay-transactions' + qs({ txnRef })).then(extractList),

  // Invoice Cell Templates (TD_*, MauDong_*_Tbody_Template) & TempGroup Builder (ViewCreate/ViewUpdate)
  cellTemplates: (f) => apiFetch('/invoice-cell-templates' + qs(f)).then(extractList),
  cellTemplateUpdate: (key, b) => apiFetch(`/invoice-cell-templates/${encodeURIComponent(key)}`, { method: 'PUT', body: b }),
  tbodyBlueprint: (vatMode) => apiFetch(`/invoices/tbody-template/${encodeURIComponent(vatMode)}`),
  tempGroupMetadata: (code) => apiFetch('/invoice-temp-groups/metadata' + qs({ code })),
  tempGroupBuilderCreate: (b) => apiFetch('/invoice-temp-groups/builder', { method: 'POST', body: b }),
  tempGroupBuilderUpdate: (code, b) => apiFetch(`/invoice-temp-groups/builder/${encodeURIComponent(code)}`, { method: 'PUT', body: b }),

  // Master Catalog (23 bảng Danh mục Master TVAN hợp nhất)
  masterCatalogSummary: () => apiFetch('/master-catalog/summary'),
  masterCatalogList: (key, params = {}) => apiFetch(`/master-catalog/${encodeURIComponent(key)}` + qs(params)),
  masterCatalogCreate: (key, body) => apiFetch(`/master-catalog/${encodeURIComponent(key)}`, { method: 'POST', body }),
  masterCatalogUpdate: (key, id, body) => apiFetch(`/master-catalog/${encodeURIComponent(key)}/${id}`, { method: 'PUT', body }),
  masterCatalogDelete: (key, id) => apiFetch(`/master-catalog/${encodeURIComponent(key)}/${id}`, { method: 'DELETE' }),

  // Generic CRUD
  list: (path, params) => apiFetch(path + qs(params)).then(extractList),
  create: (path, body) => apiFetch(path, { method: 'POST', body }),
  update: (path, key, body) => apiFetch(`${path}/${encodeURIComponent(key)}`, { method: 'PUT', body }),
  remove: (path, key) => apiFetch(`${path}/${encodeURIComponent(key)}`, { method: 'DELETE' }),
  action: (path, key, act, body = {}) => apiFetch(`${path}/${encodeURIComponent(key)}/${act}`, { method: 'POST', body }),
}
