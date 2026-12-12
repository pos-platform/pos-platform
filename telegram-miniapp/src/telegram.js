// Telegram.WebApp ustida yupqa qatlam. Brauzerda (Telegram'siz) ochilsa — xavfsiz "bo'sh" obyekt.
import { reactive } from 'vue'
const tg = window.Telegram?.WebApp

export const webApp = tg
export const isTelegram = !!tg?.initData

export function initData() {
  return tg?.initData || ''
}

export function ready() {
  if (!tg) return
  tg.ready()
  tg.expand()
  try { tg.disableVerticalSwipes?.() } catch { /* eski klient */ }
}

export function haptic(kind = 'light') {
  try {
    if (kind === 'success' || kind === 'error' || kind === 'warning') tg?.HapticFeedback?.notificationOccurred(kind)
    else tg?.HapticFeedback?.impactOccurred(kind)
  } catch { /* */ }
}

export function setHeaderColor(color) {
  try { tg?.setHeaderColor?.(color); tg?.setBackgroundColor?.(color) } catch { /* */ }
  try { tg?.setBottomBarColor?.(color) } catch { /* eski klient */ }
}

const cssVar = (name) => getComputedStyle(document.documentElement).getPropertyValue(name).trim()

// ---- MainButton: bitta faol handler ----
// Telegram'dan tashqarida (brauzerda sinash) shu holat oddiy tugma bo'lib ko'rsatiladi.
export const mainState = reactive({ text: '', disabled: false, onClick: null })
let mainHandler = null
export function mainButton({ text, onClick, color, disabled = false, progress = false } = {}) {
  Object.assign(mainState, { text: text || '', disabled, onClick: onClick || null })
  const b = tg?.MainButton
  if (!b) return
  if (mainHandler) b.offClick(mainHandler)
  mainHandler = null
  if (!text) { b.hide(); return }
  b.setParams({ text, color: color || cssVar('--accent') || undefined, text_color: cssVar('--accent-text') || '#ffffff', is_active: !disabled, is_visible: true })
  if (progress) b.showProgress(false); else b.hideProgress()
  mainHandler = () => { if (!disabled) { haptic('medium'); onClick?.() } }
  b.onClick(mainHandler)
}

// ---- BackButton ----
let backHandler = null
export function backButton(onClick) {
  const b = tg?.BackButton
  if (!b) return
  if (backHandler) b.offClick(backHandler)
  backHandler = null
  if (!onClick) { b.hide(); return }
  backHandler = onClick
  b.onClick(backHandler)
  b.show()
}

// Telefon raqamni so'rash: imzolangan javob satrini qaytaradi (backend tekshiradi) yoki null.
export function requestContact() {
  return new Promise((resolve) => {
    if (!tg?.requestContact) return resolve(null)
    tg.requestContact((sent, event) => {
      if (!sent) return resolve(null)
      resolve(event?.response || null)
    })
  })
}

// Bot mijozga buyurtma holatini yozishi uchun ruxsat.
export function requestWriteAccess() {
  try { tg?.requestWriteAccess?.(() => {}) } catch { /* */ }
}

export function confirm(message) {
  return new Promise((resolve) => {
    if (tg?.showConfirm) tg.showConfirm(message, (ok) => resolve(!!ok))
    else resolve(window.confirm(message))
  })
}

export function alert(message) {
  if (tg?.showAlert) tg.showAlert(message)
  else window.alert(message)
}

export function openLink(url) {
  if (url.startsWith('https://t.me/') && tg?.openTelegramLink) tg.openTelegramLink(url)
  else if (tg?.openLink) tg.openLink(url)
  else window.open(url, '_blank')
}

// Mini App havolasidagi parametrlar: ?store=slug&order=<id> yoki t.me/bot/app?startapp=...
export function launchParams() {
  const q = new URLSearchParams(window.location.search)
  return {
    store: q.get('store') || tg?.initDataUnsafe?.start_param || '',
    order: q.get('order') || ''
  }
}
