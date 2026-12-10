import { reactive } from 'vue'
import { telegramLogin, isLoggedIn, api } from './api'
import { requestContact, isTelegram, haptic } from './telegram'
import { state } from './store'

// Kirish: Telegram akkaunti bog'langan bo'lsa — jim; bo'lmasa telefon raqamini bir bosishda so'raymiz.
export const gate = reactive({ open: false, busy: false, error: '', resolve: null })

export async function silentLogin() {
  if (!isTelegram) return false
  try {
    const r = await telegramLogin()
    if (r.user) state.user = r.user
    return !!r.user
  } catch {
    return false
  }
}

/** Buyurtma berish / buyurtmalarni ko'rish oldidan: kirgan bo'lsa true, aks holda raqam so'rash oynasi. */
export async function ensureLogin() {
  if (isLoggedIn()) return true
  if (await silentLogin()) return true
  if (!isTelegram) {
    gate.error = "Do'konni Telegram ichida oching."
  }
  return new Promise((resolve) => {
    gate.open = true
    gate.resolve = resolve
  })
}

export async function shareContact() {
  gate.busy = true
  gate.error = ''
  try {
    const contact = await requestContact()
    if (!contact) { gate.error = 'Raqam yuborilmadi. Buyurtma uchun telefon raqami kerak.'; return }
    const r = await telegramLogin(contact)
    if (!r.user) { gate.error = 'Kirib bo\'lmadi. Qayta urinib ko\'ring.'; return }
    state.user = r.user
    haptic('success')
    closeGate(true)
  } catch (e) {
    gate.error = e.message
  } finally {
    gate.busy = false
  }
}

export function closeGate(ok = false) {
  gate.open = false
  const r = gate.resolve
  gate.resolve = null
  r?.(ok)
}

export async function loadProfile() {
  if (!isLoggedIn()) return
  try { state.user = await api.me() } catch { /* */ }
}
