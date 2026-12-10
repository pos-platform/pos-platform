import { initData } from './telegram'

const BASE = (import.meta.env.VITE_API_BASE || '').replace(/\/$/, '')
const TOKEN_KEY = 'tg_shop_auth'

let auth = load()
function load() {
  try { return JSON.parse(localStorage.getItem(TOKEN_KEY)) || null } catch { return null }
}
function save(a) {
  auth = a
  if (a) localStorage.setItem(TOKEN_KEY, JSON.stringify(a))
  else localStorage.removeItem(TOKEN_KEY)
}

export function media(path) {
  if (!path) return ''
  return /^https?:\/\//.test(path) ? path : BASE + path
}

export class ApiError extends Error {
  constructor(message, status) { super(message); this.status = status }
}

async function raw(method, path, body, { authed = false } = {}) {
  const headers = { 'Content-Type': 'application/json' }
  if (authed && auth?.accessToken) headers.Authorization = `Bearer ${auth.accessToken}`
  const res = await fetch(BASE + path, { method, headers, body: body === undefined ? undefined : JSON.stringify(body) })
  if (res.status === 204) return null
  const data = await res.json().catch(() => null)
  if (!res.ok) {
    const msg = data?.error || data?.title || data?.message ||
      (data?.errors ? Object.values(data.errors).flat()[0] : null) || 'Xatolik yuz berdi'
    throw new ApiError(msg, res.status)
  }
  return data
}

// ---- Auth (Telegram initData) ----
let slug = ''
export function setStore(s) { slug = s }
export const isLoggedIn = () => !!auth?.accessToken

/** contact — requestContact javobi (birinchi kirishda). Natija: { needsContact } yoki { user }. */
export async function telegramLogin(contact) {
  const data = await raw('POST', '/api/customer-auth/telegram', { slug, initData: initData(), contact: contact || null })
  if (data?.auth) {
    save(data.auth)
    return { user: data.auth.user }
  }
  return { needsContact: !!data?.needsContact }
}

async function refresh() {
  if (!auth?.refreshToken) return false
  try {
    save(await raw('POST', '/api/customer-auth/refresh', { refreshToken: auth.refreshToken }))
    return true
  } catch {
    // Refresh ishlamadi — initData bilan jim qayta kirish (akkaunt bog'langan bo'lsa).
    save(null)
    try { return !!(await telegramLogin()).user } catch { return false }
  }
}

async function authed(method, path, body) {
  try {
    return await raw(method, path, body, { authed: true })
  } catch (e) {
    if (e.status === 401 && (await refresh())) return raw(method, path, body, { authed: true })
    throw e
  }
}

// ---- Do'kon va katalog (tokensiz) ----
export const api = {
  store: () => raw('GET', `/api/shop/telegram-app/${encodeURIComponent(slug)}`),
  categories: (branchId) => raw('GET', `/api/shop/stores/${branchId}/categories`),
  products: (branchId, params) => {
    const q = new URLSearchParams()
    for (const [k, v] of Object.entries(params || {})) if (v !== undefined && v !== null && v !== '') q.set(k, v)
    return raw('GET', `/api/shop/stores/${branchId}/products?${q}`)
  },
  product: (branchId, id) => raw('GET', `/api/shop/stores/${branchId}/products/${id}`),
  quote: (payload) => (isLoggedIn() ? authed : raw)('POST', '/api/shop/orders/quote', payload),

  // ---- Mijoz (token) ----
  me: () => authed('GET', '/api/me'),
  updateMe: (payload) => authed('PUT', '/api/me', payload),
  addresses: () => authed('GET', '/api/me/addresses'),
  addAddress: (payload) => authed('POST', '/api/me/addresses', payload),
  createOrder: (payload) => authed('POST', '/api/shop/orders', payload),
  orders: (page = 1) => authed('GET', `/api/shop/orders?page=${page}&pageSize=30`),
  order: (id) => authed('GET', `/api/shop/orders/${id}`),
  cancelOrder: (id, reason) => authed('POST', `/api/shop/orders/${id}/cancel`, { reason })
}
