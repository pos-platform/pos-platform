<script setup>
import { ref, computed, watch, onMounted } from 'vue'
import { api, setStore, media } from './api'
import { state, screen, back, go, loadCart, cartCount, isClothing } from './store'
import { launchParams, backButton, mainButton, mainState, setHeaderColor, isTelegram } from './telegram'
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

function applyBrand(color) {
  const c = /^#[0-9a-f]{6}$/i.test(color || '') ? color : '#E2557F'
  document.documentElement.style.setProperty('--accent', c)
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
    if (isTelegram) setHeaderColor(getComputedStyle(document.documentElement).getPropertyValue('--tg-theme-bg-color') || '#ffffff')
    loadCart()
    await silentLogin()
    if (params.order) go('order', { id: params.order })
  } catch (e) {
    fatal.value = e.message || "Do'kon vaqtincha ishlamayapti"
  } finally {
    loading.value = false
  }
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
    <div class="boot-logo skeleton" />
  </div>

  <div v-else-if="fatal" class="empty" style="padding-top:30vh">
    <div class="icon">🛍</div>
    <div>{{ fatal }}</div>
  </div>

  <template v-else>
    <Transition name="fade" mode="out-in">
      <KeepAlive include="HomeScreen">
        <component :is="current" :key="screen.name + (screen.id || '')" v-bind="screen" />
      </KeepAlive>
    </Transition>

    <nav v-if="tabs" class="tabbar">
      <button :class="{ on: screen.name === 'home' }" @click="tab('home')">
        <span class="ti">{{ isClothing ? '👗' : '🛍' }}</span><span>Do'kon</span>
      </button>
      <button :class="{ on: screen.name === 'cart' }" @click="tab('cart')">
        <span class="ti">🧺<b v-if="cartCount" class="dot">{{ cartCount }}</b></span><span>Savat</span>
      </button>
      <button :class="{ on: screen.name === 'orders' }" @click="tab('orders')">
        <span class="ti">📦</span><span>Buyurtmalar</span>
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
.boot-logo { width: 84px; height: 84px; border-radius: 50%; }
.tabbar {
  position: fixed; left: 0; right: 0; bottom: 0; z-index: 20;
  display: flex; background: var(--section); border-top: 1px solid var(--sep);
  padding: 6px 8px calc(6px + var(--safe-bottom));
}
.tabbar button { flex: 1; border: none; background: none; display: flex; flex-direction: column; align-items: center; gap: 2px; font-size: 11px; color: var(--hint); cursor: pointer; padding: 4px 0; }
.tabbar button.on { color: var(--accent); font-weight: 600; }
.ti { font-size: 22px; position: relative; line-height: 1; }
.dot { position: absolute; top: -6px; right: -12px; min-width: 18px; height: 18px; padding: 0 5px; border-radius: 9px; background: var(--accent); color: var(--accent-text); font-size: 11px; line-height: 18px; text-align: center; }
.sheet-backdrop { position: fixed; inset: 0; z-index: 50; background: rgba(0,0,0,.45); display: flex; align-items: flex-end; }
.sheet { width: 100%; background: var(--section); border-radius: 20px 20px 0 0; padding: 22px 18px calc(18px + var(--safe-bottom)); text-align: center; }
.sheet h3 { margin: 6px 0 6px; }
.sheet p { margin: 0 0 16px; font-size: 14px; }
.sheet-logo { width: 64px; height: 64px; border-radius: 50%; margin: 0 auto; object-fit: cover; }
.err { color: var(--danger); font-size: 14px; margin-bottom: 10px; }
.fallback-main { position: fixed; left: 0; right: 0; bottom: 64px; z-index: 30; padding: 8px 12px; }
</style>
