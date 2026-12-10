// Resolves the SSO authority dynamically (no hardcoded hosts).
// Order: window config -> sessionStorage cache -> /api/auth/session -> VITE_SSO_AUTHORITY.
const CACHE_KEY = 'vc_sso_authority_v1';
const clean = (v) => String(v || '').trim().replace(/\/+$/, '');
const envAuthority = () =>
  clean(typeof import.meta !== 'undefined' ? (import.meta.env?.VITE_SSO_AUTHORITY || import.meta.env?.VITE_SSO_ORIGIN) : '');

export function getCachedSsoAuthority() {
  try {
    const cfg = clean(window.__VINACORE_CONFIG__?.ssoBaseUrl);
    if (cfg) return cfg;
    const c = clean(window.sessionStorage.getItem(CACHE_KEY));
    if (c) return c;
  } catch {}
  return envAuthority();
}

let pending = null;
export function loadSsoAuthority() {
  const cached = getCachedSsoAuthority();
  if (cached && cached !== envAuthority()) return Promise.resolve(cached);
  if (!pending) {
    pending = fetch('/api/auth/session', { credentials: 'include' })
      .then((r) => (r.ok ? r.json() : null))
      .then((d) => {
        const a = clean(d?.ssoAuthority || d?.authority);
        if (a) { try { window.sessionStorage.setItem(CACHE_KEY, a); } catch {} return a; }
        return envAuthority();
      })
      .catch(() => envAuthority())
      .finally(() => { pending = null; });
  }
  return pending;
}
