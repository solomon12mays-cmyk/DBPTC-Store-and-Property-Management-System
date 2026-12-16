const API_BASE = (import.meta.env.VITE_API_BASE_URL || '').replace(/\/$/, '')
const STORAGE_KEY = 'dbptc_spms_auth'

export function loadAuthSession() {
  try {
    const raw = sessionStorage.getItem(STORAGE_KEY)
    return raw ? JSON.parse(raw) : null
  } catch {
    return null
  }
}

export function saveAuthSession(session) {
  try {
    localStorage.removeItem(STORAGE_KEY)
  } catch {
    // ignore storage errors
  }
  if (!session) {
    sessionStorage.removeItem(STORAGE_KEY)
    return
  }
  sessionStorage.setItem(STORAGE_KEY, JSON.stringify(session))
}

let refreshPromise = null

async function tryRefreshToken() {
  const session = loadAuthSession()
  if (!session?.refreshToken) return null
  if (refreshPromise) return refreshPromise

  refreshPromise = (async () => {
    try {
      const resp = await fetch(`${API_BASE}/api/auth/refresh`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ refreshToken: session.refreshToken }),
      })
      if (resp.status === 423 && typeof window !== 'undefined') {
    window.dispatchEvent(new CustomEvent('dbptc:system-locked'))
  }

  if (!resp.ok) {
        saveAuthSession(null)
        return null
      }
      const payload = await resp.json()
      const nextSession = payload?.data || null
      saveAuthSession(nextSession)
      return nextSession
    } catch {
      return null
    } finally {
      refreshPromise = null
    }
  })()

  return refreshPromise
}

export class ApiError extends Error {
  constructor(message, status, fieldErrors = null) {
    super(message)
    this.status = status
    this.fieldErrors = fieldErrors
  }
}

async function parseError(resp) {
  let text = ''
  try {
    text = await resp.text()
    const json = text ? JSON.parse(text) : null
    if (json) {
      if (json.message) {
        return new ApiError(json.message, resp.status, json.fieldErrors || null)
      }
      if (json.errors) {
        const flat = Object.entries(json.errors)
          .map(([k, v]) => `${k}: ${Array.isArray(v) ? v.join(', ') : v}`)
          .join(' | ')
        return new ApiError(flat || json.title || `HTTP ${resp.status}`, resp.status, json.errors)
      }
      if (json.title) {
        return new ApiError(json.title, resp.status)
      }
    }
  } catch {
    // non-JSON fallback
  }
  return new ApiError(text || `Request failed with HTTP ${resp.status}`, resp.status)
}

export async function apiRequest(path, options = {}, allowRetry = true) {
  const session = loadAuthSession()
  const headers = new Headers(options.headers || {})
  try {
    const lang = localStorage.getItem('dbptc_spms_lang')
    if (lang && !headers.has('Accept-Language')) {
      headers.set('Accept-Language', lang === 'am' ? 'am-ET,am;q=0.9,en;q=0.8' : 'en-US,en;q=0.9')
    }
  } catch {
    // ignore storage read issues
  }
  if (session?.accessToken && !headers.has('Authorization')) {
    headers.set('Authorization', `Bearer ${session.accessToken}`)
  }
  if (options.body && !(options.body instanceof FormData) && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json')
  }

  const resp = await fetch(`${API_BASE}${path}`, {
    ...options,
    headers,
    body: options.body && typeof options.body !== 'string' && !(options.body instanceof FormData)
      ? JSON.stringify(options.body)
      : options.body,
  })

  const isPublicAuthCall =
    path.startsWith('/api/auth/login') ||
    path.startsWith('/api/auth/refresh') ||
    path.startsWith('/api/auth/password-reset-requests') ||
    path.startsWith('/health')

  if (resp.status === 401 && allowRetry && session?.refreshToken && !isPublicAuthCall) {
    const refreshed = await tryRefreshToken()
    if (refreshed?.accessToken) {
      return apiRequest(path, options, false)
    }
  }

  if (resp.status === 401 && !isPublicAuthCall) {
    saveAuthSession(null)
    if (typeof window !== 'undefined') {
      window.dispatchEvent(new CustomEvent('dbptc:auth-expired'))
    }
  }

  if (resp.status === 423 && typeof window !== 'undefined') {
    window.dispatchEvent(new CustomEvent('dbptc:system-locked'))
  }

  if (!resp.ok) {
    throw await parseError(resp)
  }

  if (options.responseType === 'blob') {
    return resp.blob()
  }

  if (resp.status === 204) return null
  const json = await resp.json()
  if (json && Object.prototype.hasOwnProperty.call(json, 'success') && Object.prototype.hasOwnProperty.call(json, 'data')) {
    return json.data
  }
  return json
}

export function buildQuery(params = {}) {
  const qs = new URLSearchParams()
  Object.entries(params).forEach(([k, v]) => {
    if (v !== undefined && v !== null && v !== '') {
      qs.set(k, String(v))
    }
  })
  const str = qs.toString()
  return str ? `?${str}` : ''
}

export async function downloadPdf(path, filename) {
  const blob = await apiRequest(path, { method: 'GET', responseType: 'blob' })
  const url = URL.createObjectURL(blob)
  const link = document.createElement('a')
  link.href = url
  link.download = filename
  document.body.appendChild(link)
  link.click()
  link.remove()
  URL.revokeObjectURL(url)
}
