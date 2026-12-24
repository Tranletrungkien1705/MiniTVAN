import React from 'react'
import { createRoot } from 'react-dom/client'
import { HashRouter } from 'react-router-dom'
import App from './App.jsx'
import { VinaI18nProvider } from './vinacore-ui/index.js'
import './vinacore-ui/styles/vinacore-responsive.css'
import './styles.css'
import './dash.css'

if (window.location.pathname.toLowerCase().startsWith('/lookup') && !window.location.hash) {
  const parts = window.location.pathname.split('/').filter(Boolean)
  const code = parts.length > 1 ? `?code=${encodeURIComponent(parts.slice(1).join('/'))}` : window.location.search
  window.location.replace(`/#/lookup${code || ''}`)
}

createRoot(document.getElementById('root')).render(
  <VinaI18nProvider>
    <HashRouter>
      <App />
    </HashRouter>
  </VinaI18nProvider>
)
