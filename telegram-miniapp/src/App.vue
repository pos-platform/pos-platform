<script setup>
import { ref, computed, watch, onMounted } from 'vue'
import { api, setStore, media } from './api'
import { state, screen, back, go, loadCart, cartCount, isClothing } from './store'
import { launchParams, backButton, mainButton, mainState, setHeaderColor, isTelegram } from './telegram'
import BrandFlowers from './components/BrandFlowers.vue'
import Icon from './components/Icon.vue'
import { gate, shareContact, closeGate, silentLogin } from './auth'
import HomeScreen from './screens/HomeScreen.vue'
import ProductScreen from './screens/ProductScreen.vue'
import CartScreen from './screens/CartScreen.vue'
import CheckoutScreen from './screens/CheckoutScreen.vue'
import OrdersScreen from './screens/OrdersScreen.vue'
import OrderScreen from './screens/OrderScreen.vue'

const loading = ref(true)
const fatal = ref('')

const screens = { home: HomeScreen, product: ProductScreen, cart: CartScreen, checkout: CheckoutScreen, orders: OrdersScreen, order: OrderScreen }
const current = computed(() => screens[screen.value.name] || HomeScreen)
const tabs = computed(() => ['home', 'cart', 'orders'].includes(screen.value.name))

// Telegram'ning "orqaga" tugmasi ekranlar steki bilan.
watch(() => state.stack.length, (n) => backButton(n > 1 ? back : null), { immediate: true })
// Ekran almashganda MainButton'ni tozalaymiz — har ekran o'zinikini qo'yadi.
watch(() => screen.value, () => mainButton(), { flush: 'pre' })

// Do'kon rangi: och bo'lsa — tepa banner (--tint), to'q bo'lsa — tugmalar rangi. Sahifa foni doim neytral.
function hexRgb(hex) { const n = parseInt(hex.slice(1), 16); return [n >> 16, (n >> 8) & 255, n & 255] }
function luminance(hex) {
  const [r, g, b] = hexRgb(hex).map(v => { v /= 255; return v <= 0.03928 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4 })
  return 0.2126 * r + 0.7152 * g + 0.0722 * b
}
function mixWhite(hex, amount) {
  return '#' + hexRgb(hex).map(v => Math.round(v * amount + 255 * (1 - amount)).toString(16).padStart(2, '0')).join('')
}
function applyBrand(color) {
  const root = document.documentElement.style
  if (/^#[0-9a-f]{6}$/i.test(color || '')) {
    if (luminance(color) > 0.55) {
      root.setProperty('--tint', color)
    } else {
      root.setProperty('--tint', mixWhite(color, 0.12))
      root.setProperty('--accent', color)
      root.setProperty('--accent-soft', mixWhite(color, 0.14))
    }
  }
  if (isTelegram) setHeaderColor(getComputedStyle(document.documentElement).getPropertyValue('--tint').trim())
}

onMounted(async () => {
  const params = launchParams()
  if (!params.store) {
    fatal.value = "Do'kon havolasi noto'g'ri. Botdagi \"Do'kon\" tugmasi orqali oching."
    loading.value = false
    return
  }
  setStore(params.store)
  try {
    state.store = await api.store()
    state.branch = state.store.branches?.[0] || null
    if (!state.branch) throw new Error("Do'kon vaqtincha ishlamayapti")
    applyBrand(state.store.brandColor)
    document.title = state.store.appName
    loadCart()
    await silentLogin()
    if (params.order) go('order', { id: params.order })
  } catch (e) {
    fatal.value = e.message || "Do'kon vaqtincha ishlamayapti"
  } finally {
    loading.value = false
  }
})

// Savatga qo'shilganda savat belgisi sakraydi.
const bump = ref(false)
watch(cartCount, (n, o) => {
  if (n <= o) return
  bump.value = false
  setTimeout(() => { bump.value = true; setTimeout(() => (bump.value = false), 500) }, 520)
})

function tab(name) {
  if (screen.value.name === name) return
  state.stack.splice(0, state.stack.length, { name: 'home' })
  if (name !== 'home') state.stack.push({ name })
  window.scrollTo(0, 0)
}
</script>

<template>
  <div v-if="loading" class="boot">
    <BrandFlowers :size="96" class="boot-flowers" />
  </div>

  <div v-else-if="fatal" class="empty" style="padding-top:28vh">
    <BrandFlowers :size="88" style="margin:0 auto" />
    <h3>Do'kon ochilmadi</h3>
    <p>{{ fatal }}</p>
  </div>

  <template v-else>
    <Transition name="page" mode="out-in">
      <KeepAlive include="HomeScreen">
        <component :is="current" :key="screen.name + (screen.id || '')" v-bind="screen" />
      </KeepAlive>
    </Transition>

    <nav v-if="tabs" class="tabbar" aria-label="Bo'limlar">
      <button :class="{ on: screen.name === 'home' }" :aria-current="screen.name === 'home' ? 'page' : null" @click="tab('home')">
        <Icon :name="isClothing ? 'shop' : 'store'" /><span>Do'kon</span>
      </button>
      <button :class="{ on: screen.name === 'cart' }" :aria-current="screen.name === 'cart' ? 'page' : null" @click="tab('cart')">
        <span class="ti" :class="{ pop: bump }"><Icon name="bag" /><Transition name="fade"><b v-if="cartCount" :key="cartCount" class="dot">{{ cartCount }}</b></Transition></span><span>Savat</span>
      </button>
      <button :class="{ on: screen.name === 'orders' }" :aria-current="screen.name === 'orders' ? 'page' : null" @click="tab('orders')">
        <Icon name="box" /><span>Buyurtmalar</span>
      </button>
    </nav>
  </template>

  <!-- Telegram'dan tashqarida (brauzerda sinash): MainButton o'rniga oddiy tugma -->
  <div v-if="!isTelegram && mainState.text && !fatal" class="fallback-main">
    <button class="btn block" :disabled="mainState.disabled" @click="mainState.onClick?.()">{{ mainState.text }}</button>
  </div>

  <!-- Telefon raqamini so'rash (birinchi buyurtmada) -->
  <Transition name="fade">
    <div v-if="gate.open" class="sheet-backdrop" @click.self="closeGate(false)">
      <div class="sheet">
        <img v-if="state.store?.logoUrl" :src="media(state.store.logoUrl)" class="sheet-logo" alt="" />
        <BrandFlowers v-else :size="72" style="margin:0 auto" />
        <h3>Telefon raqamingiz</h3>
        <p class="muted">Buyurtmani rasmiylashtirish va kuryer siz bilan bog'lanishi uchun raqamingizni yuboring. SMS kod kerak emas.</p>
        <div v-if="gate.error" class="err">{{ gate.error }}</div>
        <button class="btn block" :disabled="gate.busy" @click="shareContact">📱 {{ gate.busy ? 'Kutilmoqda...' : 'Raqamni yuborish' }}</button>
        <button class="btn ghost block" @click="closeGate(false)">Keyinroq</button>
      </div>
    </div>
  </Transition>
</template>

<style scoped>
.boot { min-height: 100vh; display: flex; align-items: center; justify-content: center; }
.boot-flowers { animation: bloom 1.4s ease-in-out infinite; }
.boot::after { content: ''; position: absolute; width: 140px; height: 140px; border-radius: 50%; border: 2px solid var(--tint); animation: ring 1.6s ease-out infinite; }
.boot { position: relative; background: var(--paper); }
@keyframes ring { from { transform: scale(.6); opacity: 1; } to { transform: scale(1.6); opacity: 0; } }
@keyframes bloom { 50% { transform: scale(1.08) rotate(-3deg); } }
.tabbar {
  position: fixed; left: 14px; right: 14px; bottom: calc(12px + var(--safe-bottom)); z-index: 20;
  display: flex; gap: 4px; padding: 6px; border-radius: 26px;
  background: rgba(255, 255, 255, .92); backdrop-filter: blur(14px); -webkit-backdrop-filter: blur(14px);
  box-shadow: 0 10px 30px -10px rgba(75, 35, 64, .35), 0 0 0 1px rgba(75, 35, 64, .05);
}
.tabbar button {
  flex: 1; border: none; background: none; border-radius: 20px; padding: 8px 0 6px; cursor: pointer;
  display: flex; flex-direction: column; align-items: center; gap: 2px;
  font-size: 11.5px; font-weight: 700; color: var(--ink-2); transition: background .2s, color .2s;
}
.tabbar button.on { background: var(--tint); color: var(--ink); }
.tabbar button { transition: background .25s, color .25s, transform .15s; }
.tabbar button:active { transform: scale(.94); }
.tabbar button.on :deep(svg) { animation: tabIcon .4s cubic-bezier(.3, 1.6, .5, 1); }
@keyframes tabIcon { 0% { transform: translateY(0); } 40% { transform: translateY(-4px) scale(1.12); } 100% { transform: none; } }
.tabbar { animation: barIn .5s cubic-bezier(.2, .8, .2, 1) both .15s; }
@keyframes barIn { from { opacity: 0; transform: translateY(30px); } }
.tabbar button.on :deep(svg) { color: var(--accent); }
.ti { position: relative; line-height: 0; }
.dot { position: absolute; top: -6px; right: -11px; min-width: 18px; height: 18px; padding: 0 5px; border-radius: 9px; background: var(--rose); color: #fff; font-size: 11px; font-weight: 800; line-height: 18px; text-align: center; box-shadow: 0 0 0 2px #fff; }
.sheet-backdrop { position: fixed; inset: 0; z-index: 50; background: rgba(75, 35, 64, .4); display: flex; align-items: flex-end; }
.sheet { width: 100%; background: var(--card); border-radius: 28px 28px 0 0; padding: 26px 20px calc(20px + var(--safe-bottom)); text-align: center; }
.sheet h3 { margin: 10px 0 6px; font-size: 20px; }
.sheet p { margin: 0 0 18px; font-size: 14px; color: var(--ink-2); }
.sheet-logo { width: 72px; height: 72px; border-radius: 50%; margin: 0 auto; object-fit: cover; box-shadow: 0 0 0 4px var(--paper); }
.err { color: var(--danger); font-size: 14px; margin-bottom: 10px; }
.fallback-main { position: fixed; left: 0; right: 0; bottom: calc(86px + var(--safe-bottom)); z-index: 30; padding: 8px 14px; }
</style>
