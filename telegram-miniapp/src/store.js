import { reactive, computed, watch } from 'vue'

// Ilova holati: do'kon, tanlangan filial, savatcha, ekranlar steki.
export const state = reactive({
  store: null,        // ShopStoreAppDto (+ coverImageUrls, storeCategory, botUsername)
  branch: null,       // tanlangan filial (ShopStoreDto)
  user: null,
  cart: [],           // [{ productId, name, modelName, size, color, imageUrl, price, quantity, available }]
  stack: [{ name: 'home' }] // ekranlar: home | product | cart | checkout | orders | order | done
})

export const isClothing = computed(() => state.store?.storeCategory === 'Clothing')
export const screen = computed(() => state.stack[state.stack.length - 1])

export function go(name, params = {}) {
  state.stack.push({ name, ...params })
  window.scrollTo(0, 0)
}
export function back() {
  if (state.stack.length > 1) state.stack.pop()
}
export function resetTo(name, params = {}) {
  state.stack.splice(0, state.stack.length, { name: 'home' })
  if (name !== 'home') state.stack.push({ name, ...params })
  window.scrollTo(0, 0)
}

// ---- Savatcha (do'kon bo'yicha localStorage'da) ----
const cartKey = () => `tg_cart_${state.store?.slug || ''}_${state.branch?.id || ''}`

export function loadCart() {
  try { state.cart = JSON.parse(localStorage.getItem(cartKey())) || [] } catch { state.cart = [] }
}
watch(() => state.cart, (c) => {
  if (state.branch) localStorage.setItem(cartKey(), JSON.stringify(c))
}, { deep: true })

export const cartCount = computed(() => state.cart.reduce((s, l) => s + l.quantity, 0))
export const cartTotal = computed(() => state.cart.reduce((s, l) => s + l.quantity * l.price, 0))

export function cartQty(productId) {
  return state.cart.find(l => l.productId === productId)?.quantity || 0
}

export function addToCart(p, qty = 1) {
  const line = state.cart.find(l => l.productId === p.id)
  const max = Math.max(0, Math.floor(Number(p.available) || 0))
  if (line) {
    line.quantity = Math.min(line.quantity + qty, max || line.quantity + qty)
    line.price = p.price
  } else {
    state.cart.push({
      productId: p.id,
      name: p.name,
      modelName: p.modelName || null,
      size: p.size || null,
      color: p.color || null,
      imageUrl: p.imageUrl || null,
      price: p.price,
      quantity: Math.min(qty, max || qty),
      available: max
    })
  }
}

export function setQty(productId, qty) {
  const i = state.cart.findIndex(l => l.productId === productId)
  if (i < 0) return
  if (qty <= 0) state.cart.splice(i, 1)
  else state.cart[i].quantity = state.cart[i].available ? Math.min(qty, state.cart[i].available) : qty
}

export function clearCart() { state.cart.splice(0) }

// ---- Formatlash ----
export function money(n) {
  return Math.round(Number(n) || 0).toLocaleString('ru-RU').replace(/,/g, ' ') + " so'm"
}
export function displayName(p) {
  return p.modelName || p.name
}
export function variantLabel(l) {
  return [l.size, l.color].filter(Boolean).join(' · ')
}

export const STATUS = {
  New: { text: 'Yangi', tone: 'blue' },
  Accepted: { text: 'Qabul qilindi', tone: 'blue' },
  Picking: { text: "Yig'ilmoqda", tone: 'amber' },
  Ready: { text: 'Tayyor', tone: 'amber' },
  AwaitingTransfer: { text: "To'lov kutilmoqda", tone: 'amber' },
  OnTheWay: { text: "Yo'lda", tone: 'amber' },
  ReadyForPickup: { text: 'Olib ketishga tayyor', tone: 'green' },
  Delivered: { text: 'Yetkazildi', tone: 'green' },
  Rejected: { text: 'Rad etildi', tone: 'red' },
  Cancelled: { text: 'Bekor qilindi', tone: 'red' }
}

// Rasm savat tugmasiga "uchib" boradi (faqat animatsiya).
export function flyToCart(fromEl) {
  try {
    if (!fromEl || window.matchMedia('(prefers-reduced-motion: reduce)').matches) return
    const target = document.querySelector('.tabbar .ti') || document.querySelector('.tabbar')
    if (!target) return
    const a = fromEl.getBoundingClientRect(), b = target.getBoundingClientRect()
    const size = Math.min(a.width, 120)
    const img = document.createElement(fromEl.tagName === 'IMG' ? 'img' : 'div')
    if (fromEl.tagName === 'IMG') img.src = fromEl.currentSrc || fromEl.src
    else img.style.background = 'var(--accent)'
    img.className = 'fly'
    Object.assign(img.style, { left: a.left + a.width / 2 - size / 2 + 'px', top: a.top + a.height / 2 - size / 2 + 'px', width: size + 'px', height: size + 'px' })
    document.body.appendChild(img)
    requestAnimationFrame(() => requestAnimationFrame(() => {
      const dx = b.left + b.width / 2 - (a.left + a.width / 2), dy = b.top + b.height / 2 - (a.top + a.height / 2)
      img.style.transform = `translate(${dx}px, ${dy}px) scale(.15) rotate(-12deg)`
      img.style.opacity = '.3'
    }))
    setTimeout(() => img.remove(), 750)
  } catch { /* animatsiya ixtiyoriy */ }
}
