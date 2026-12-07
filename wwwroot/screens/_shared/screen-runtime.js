(function () {
  function esc(v) {
    if (v === null || v === undefined) return ''
    return String(v)
      .replace(/&/g, '&amp;')
      .replace(/</g, '&lt;')
      .replace(/>/g, '&gt;')
      .replace(/"/g, '&quot;')
  }

  function pickItems(data) {
    if (!data) return []
    if (Array.isArray(data)) return data
    const candidates = [data.items, data.Items, data.data, data.rows, data.results, data.functions, data.objects, data.users, data.groups, data.notifyTypes, data.mappings, data.products]
    for (const c of candidates) {
      if (Array.isArray(c)) return c
    }
    if (typeof data === 'object') return [data]
    return []
  }

  function sanitizeFilename(name) {
    return (name || 'minitvan-screen').replace(/[^a-zA-Z0-9_-]+/g, '-').toLowerCase()
  }

  async function downloadBlob(url, options, fallbackName, openTab) {
    const res = await fetch(url, options)
    if (!res.ok) {
      const txt = await res.text()
      throw new Error(txt || ('HTTP ' + res.status))
    }
    const blob = await res.blob()
    const blobUrl = URL.createObjectURL(blob)
    if (openTab) {
      const w = window.open(blobUrl, '_blank', 'noopener,noreferrer')
      if (w) {
        setTimeout(() => URL.revokeObjectURL(blobUrl), 60000)
        return
      }
    }
    const a = document.createElement('a')
    a.href = blobUrl
    a.download = fallbackName
    document.body.appendChild(a)
    a.click()
    document.body.removeChild(a)
    setTimeout(() => URL.revokeObjectURL(blobUrl), 1500)
  }

  window.initMiniTvanScreen = function (cfg) {
    const root = document.getElementById('app')
    if (!root) return

    let rows = []
    let columns = cfg.columns || []
    let searchQ = ''
    let activeFlash = null

    function setFlash(ok, text) {
      activeFlash = text ? { ok, text } : null
      renderFlash()
    }

    function renderFlash() {
      const el = document.getElementById('flash-slot')
      if (!el) return
      if (!activeFlash) { el.innerHTML = ''; return }
      el.innerHTML = `<div class="flash ${activeFlash.ok ? 'ok' : 'err'}">${esc(activeFlash.text)}</div>`
    }

    function buildExportPayload() {
      const cols = columns.length > 0
        ? columns
        : (rows[0] ? Object.keys(rows[0]).filter(k => rows[0][k] === null || typeof rows[0][k] !== 'object').slice(0, 10).map(k => ({ key: k, label: k })) : [{ key: 'data', label: 'Dữ liệu' }])

      return {
        title: cfg.title,
        subtitle: `${cfg.provenance} | Nguồn: ${cfg.sourcePath}`,
        fileName: sanitizeFilename(cfg.screenSlug),
        columns: cols.map(c => c.label || c.key),
        rows: rows.map(r => cols.map(c => {
          const val = r?.[c.key]
          if (val === undefined || val === null || typeof val === 'object') return ''
          return val
        }))
      }
    }

    async function loadData() {
      const tbody = document.getElementById('grid-body')
      const thead = document.getElementById('grid-head')
      const countEl = document.getElementById('row-count')
      if (tbody) tbody.innerHTML = '<tr><td colspan="12" class="muted">Đang tải dữ liệu từ API thực MiniTVAN...</td></tr>'

      try {
        let url = cfg.apiGet
        if (searchQ) {
          const sep = url.includes('?') ? '&' : '?'
          url += `${sep}q=${encodeURIComponent(searchQ)}`
        }
        const res = await fetch(url)
        const text = await res.text()
        let json = null
        try { json = text ? JSON.parse(text) : null } catch { json = { raw: text } }
        if (!res.ok) throw new Error(json?.error || json?.title || `HTTP ${res.status}`)

        if (Array.isArray(json?.columns) && json.columns.length > 0 && columns.length === 0) {
          columns = json.columns
        }
        rows = pickItems(json)

        if (columns.length === 0 && rows.length > 0) {
          columns = Object.keys(rows[0])
            .filter(k => rows[0][k] === null || typeof rows[0][k] !== 'object')
            .slice(0, 9)
            .map(k => ({ key: k, label: k }))
        }

        if (thead) {
          thead.innerHTML = '<tr>' + columns.map(c => `<th>${esc(c.label || c.key)}</th>`).join('') + (cfg.showXmlInspect ? '<th>XML TT78</th>' : '') + '</tr>'
        }
        if (countEl) countEl.textContent = `${rows.length} bản ghi`

        if (tbody) {
          if (rows.length === 0) {
            tbody.innerHTML = `<tr><td colspan="${Math.max(1, columns.length + (cfg.showXmlInspect ? 1 : 0))}" class="muted">Chưa có dữ liệu khớp bộ lọc.</td></tr>`
          } else {
            tbody.innerHTML = rows.map(r => {
              const cells = columns.map(c => {
                const v = r?.[c.key]
                return `<td>${v === null || v === undefined || v === '' ? '—' : esc(v)}</td>`
              }).join('')
              const xmlBtn = cfg.showXmlInspect && r.id
                ? `<td><button type="button" class="btn ghost" data-xml-id="${esc(r.id)}">Soi XML TT78</button></td>`
                : (cfg.showXmlInspect ? '<td>—</td>' : '')
              return `<tr>${cells}${xmlBtn}</tr>`
            }).join('')

            if (cfg.showXmlInspect) {
              tbody.querySelectorAll('[data-xml-id]').forEach(btn => {
                btn.addEventListener('click', () => inspectXml(btn.getAttribute('data-xml-id')))
              })
            }
          }
        }
      } catch (e) {
        setFlash(false, 'Lỗi tải API: ' + e.message)
        if (tbody) tbody.innerHTML = `<tr><td colspan="12" class="muted">Không tải được dữ liệu (${esc(e.message)}).</td></tr>`
      }
    }

    async function inspectXml(id) {
      const slot = document.getElementById('xml-slot')
      if (!slot) return
      slot.innerHTML = '<div class="card"><div class="muted">Đang kiểm tra XML chuẩn Thông tư 78/2021/TT-BTC...</div></div>'
      try {
        const r = await fetch(`/api/v1/invoices/${encodeURIComponent(id)}/xml-inspect`)
        const d = await r.json()
        if (!r.ok) throw new Error(d?.error || `HTTP ${r.status}`)
        slot.innerHTML = `
          <div class="card">
            <div class="card-head">
              <div>
                <h3 class="card-title">Kiểm tra XML TT78 — HĐ ${esc(d.symbol)} / ${esc(d.no)} (${d.passedCount}/${d.totalChecks} đạt)</h3>
                <div class="muted">${esc(d.fileName)} · Well-formed: ${d.xmlWellFormed ? 'Hợp lệ' : 'Lỗi'}</div>
              </div>
              <button type="button" class="btn gray" id="close-xml">Đóng</button>
            </div>
            <div class="xml-box">${esc(d.xml || '')}</div>
          </div>`
        document.getElementById('close-xml')?.addEventListener('click', () => { slot.innerHTML = '' })
      } catch (e) {
        setFlash(false, 'Lỗi XML TT78: ' + e.message)
      }
    }

    async function submitCreate(e) {
      e.preventDefault()
      if (!cfg.apiPost) return
      const payload = {}
      ;(cfg.formFields || []).forEach(f => {
        const el = document.getElementById('fld_' + f.name)
        if (el) payload[f.name] = f.type === 'number' ? Number(el.value || 0) : el.value
      })
      try {
        const res = await fetch(cfg.apiPost, {
          method: cfg.postMethod || 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify(payload)
        })
        const txt = await res.text()
        let d = null
        try { d = txt ? JSON.parse(txt) : null } catch { d = { raw: txt } }
        if (!res.ok) throw new Error(d?.error || d?.msg || `HTTP ${res.status}`)
        setFlash(true, d?.msg || 'Thực hiện thao tác thành công!')
        await loadData()
      } catch (ex) {
        setFlash(false, 'Lỗi gửi API: ' + ex.message)
      }
    }

    const formHtml = (cfg.formFields && cfg.formFields.length > 0 && cfg.apiPost)
      ? `<div class="card">
          <div class="card-head">
            <div>
              <h3 class="card-title">${esc(cfg.formTitle || 'Thao tác nghiệp vụ trực tiếp')}</h3>
              <div class="muted mono">${esc(cfg.postMethod || 'POST')} ${esc(cfg.apiPost)}</div>
            </div>
          </div>
          <form id="action-form">
            <div class="grid2">
              ${cfg.formFields.map(f => `
                <div class="field">
                  <label for="fld_${esc(f.name)}">${esc(f.label)}${f.required ? ' *' : ''}</label>
                  <input id="fld_${esc(f.name)}" type="${esc(f.type || 'text')}" value="${esc(f.defaultVal ?? '')}" ${f.required ? 'required' : ''} />
                </div>`).join('')}
            </div>
            <div class="row" style="margin-top: 12px;">
              <button type="submit" class="btn">${esc(cfg.submitLabel || 'Gửi dữ liệu lên API')}</button>
            </div>
          </form>
        </div>`
      : ''

    root.innerHTML = `
      <header class="topbar">
        <div class="brand">
          <span>VinaTVAN · ${esc(cfg.folder)}</span>
          <span class="badge-prov">${esc(cfg.provenance)}</span>
        </div>
        <nav>
          <a href="/screens/index.html">← Danh mục 124 Màn hình</a>
          <a href="/">Mở Portal React</a>
          <a href="/swagger" target="_blank" rel="noopener">Swagger API</a>
        </nav>
      </header>
      <div class="wrap">
        <div class="card">
          <div class="card-head">
            <div>
              <h1 class="card-title">${esc(cfg.title)}</h1>
              <div class="muted">
                <span class="pill">${esc(cfg.provenance)}</span>
                &nbsp;· Nguồn legacy: <span class="mono">${esc(cfg.sourcePath)}</span>
                &nbsp;· API: <span class="mono">${esc(cfg.apiGet)}</span>
              </div>
            </div>
            <div class="row">
              <span class="pill" id="row-count">0 bản ghi</span>
              <button type="button" class="btn ghost" id="btn-xlsx">Xuất Excel (.xlsx)</button>
              <button type="button" class="btn ghost" id="btn-pdf">In / Tải PDF</button>
              <button type="button" class="btn" id="btn-refresh">Tải lại</button>
            </div>
          </div>
          <div id="flash-slot"></div>
          <div class="filter-bar">
            <div class="field">
              <label for="search-input">Lọc dữ liệu trực tiếp</label>
              <input id="search-input" placeholder="Nhập từ khóa lọc..." />
            </div>
            <button type="button" class="btn" id="btn-search">Tìm kiếm</button>
          </div>
          <div class="table-wrap">
            <table>
              <thead id="grid-head"></thead>
              <tbody id="grid-body"></tbody>
            </table>
          </div>
        </div>
        <div id="xml-slot"></div>
        ${formHtml}
      </div>`

    document.getElementById('btn-refresh')?.addEventListener('click', loadData)
    document.getElementById('btn-search')?.addEventListener('click', () => {
      searchQ = document.getElementById('search-input')?.value || ''
      loadData()
    })
    document.getElementById('search-input')?.addEventListener('keydown', e => {
      if (e.key === 'Enter') {
        searchQ = e.target.value || ''
        loadData()
      }
    })
    document.getElementById('btn-xlsx')?.addEventListener('click', async () => {
      try {
        const p = buildExportPayload()
        await downloadBlob('/api/v1/export/table.xlsx', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify(p)
        }, `${p.fileName}.xlsx`, false)
        setFlash(true, 'Đã xuất tệp Excel (.xlsx) thành công.')
      } catch (ex) {
        setFlash(false, 'Lỗi xuất Excel: ' + ex.message)
      }
    })
    document.getElementById('btn-pdf')?.addEventListener('click', async () => {
      try {
        const p = buildExportPayload()
        await downloadBlob('/api/v1/export/table.pdf?inline=true', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify(p)
        }, `${p.fileName}.pdf`, true)
      } catch (ex) {
        setFlash(false, 'Lỗi tạo PDF: ' + ex.message)
      }
    })
    document.getElementById('action-form')?.addEventListener('submit', submitCreate)

    loadData()
  }
})()
