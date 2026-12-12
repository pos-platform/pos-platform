<script setup>
import { ref, watch, onMounted } from 'vue'
import { api, media } from '../api'
import { state, go, money, displayName, variantLabel, setQty, cartCount } from '../store'
import { mainButton, confirm } from '../telegram'
import { ensureLogin } from '../auth'
import BrandFlowers from '../components/BrandFlowers.vue'

const quote = ref(null)
const quoting = ref(false)
let timer = null

async function refreshQuote() {
  if (!state.cart.length) { quote.value = null; return }
  quoting.value = true
  try {
    quote.value = await api.quote({
      branchId: state.branch.id,
      fulfillmentType: state.branch.deliveryEnabled ? 'Delivery' : 'Pickup',
      items: state.cart.map(l => ({ productId: l.productId, quantity: l.quantity }))
    })
    // Server narxi va qoldig'ini savatchaga qaytaramiz.
    for (const line of quote.value.lines) {
      const l = state.cart.find(x => x.productId === line.productId)
      if (!l) continue
      l.price = line.unitPrice
      l.available = Math.floor(line.available)
    }
  } catch {
    quote.value = null
  } finally {
    quoting.value = false
  }
}

watch(() => state.cart.map(l => l.productId + ':' + l.quantity).join(), () => {
  clearTimeout(timer)
  timer = setTimeout(refreshQuote, 300)
})
onMounted(refreshQuote)

function problem(line) {
  const q = quote.value?.lines.find(x => x.productId === line.productId)
  switch (q?.problem) {
    case 'out_of_stock': return 'Sotuvda qolmadi'
    case 'not_enough': return `Faqat ${Math.floor(q.available)} ta bor`
    case 'not_found': return 'Mahsulot sotuvdan olingan'
    default: return null
  }
}

async function remove(line) {
  if (await confirm(`"${displayName(line)}" savatdan olib tashlansinmi?`)) setQty(line.productId, 0)
}

async function checkout() {
  if (await ensureLogin()) go('checkout')
}

watch([cartCount, quote, quoting], () => {
  if (!state.cart.length) return mainButton()
  const blocked = quote.value && (quote.value.minOrderShortfall > 0 || quote.value.lines.some(l => l.problem))
  mainButton({
    text: quote.value?.minOrderShortfall > 0
      ? `Yana ${money(quote.value.minOrderShortfall)} qo'shing`
      : `Rasmiylashtirish · ${money(quote.value?.itemsTotal ?? 0)}`,
    disabled: !!blocked || quoting.value && !quote.value,
    onClick: checkout
  })
}, { immediate: true })
</script>

<template>
  <div class="page">
    <h2 class="title">Savat</h2>

    <div v-if="!state.cart.length" class="empty">
      <BrandFlowers :size="96" style="margin:0 auto" />
      <h3>Savat hozircha bo'sh</h3>
      <p>Yoqqan modelni tanlab, "+" tugmasini bosing.</p>
      <button class="btn soft" style="margin-top:16px" @click="state.stack.splice(1)">Modellarni ko'rish</button>
    </div>

    <template v-else>
      <div class="section list">
        <div v-for="l in state.cart" :key="l.productId" class="line">
          <img v-if="l.imageUrl" :src="media(l.imageUrl)" class="thumb" alt="" />
          <div v-else class="thumb noimg">🛍</div>
          <div class="info">
            <div class="name">{{ displayName(l) }}</div>
            <div v-if="variantLabel(l)" class="muted small">{{ variantLabel(l) }}</div>
            <div v-if="problem(l)" class="warn small">{{ problem(l) }}</div>
            <div class="row" style="margin-top:6px">
              <span class="price">{{ money(l.price * l.quantity) }}</span>
              <span class="spacer" />
              <div class="stepper">
                <button @click="l.quantity <= 1 ? remove(l) : setQty(l.productId, l.quantity - 1)">−</button>
                <span>{{ l.quantity }}</span>
                <button :disabled="l.available && l.quantity >= l.available" @click="setQty(l.productId, l.quantity + 1)">+</button>
              </div>
            </div>
          </div>
        </div>
      </div>

      <div v-if="quote" class="section totals">
        <div class="row"><span>Mahsulotlar</span><span class="spacer" /><b>{{ money(quote.itemsTotal) }}</b></div>
        <div v-if="state.branch.deliveryEnabled" class="row muted small">
          <span>Yetkazish</span><span class="spacer" />
          <span>{{ quote.deliveryFee ? money(quote.deliveryFee) : 'bepul' }}</span>
        </div>
        <div v-if="quote.freeDeliveryRemaining > 0" class="hint small">🚚 Yana {{ money(quote.freeDeliveryRemaining) }} — yetkazish bepul</div>
        <div v-if="quote.minOrderShortfall > 0" class="warn small">Minimal buyurtma: {{ money(quote.minOrderAmount) }}</div>
        <div v-if="quote.message" class="warn small">{{ quote.message }}</div>
      </div>
    </template>
  </div>
</template>

<style scoped>
.list { padding: 4px 14px; }
.line { display: flex; gap: 12px; padding: 12px 0; border-bottom: 1px solid var(--sep); }
.line:last-child { border-bottom: none; }
.thumb { width: 76px; height: 95px; border-radius: 16px; object-fit: cover; flex-shrink: 0; background: var(--bg2); }
.thumb.noimg { display: flex; align-items: center; justify-content: center; font-size: 24px; opacity: .5; }
.info { flex: 1; min-width: 0; }
.name { font-size: 15px; font-weight: 700; line-height: 1.3; }
.warn { color: var(--danger); margin-top: 4px; }
.hint { color: var(--accent); font-weight: 700; margin-top: 8px; padding: 8px 12px; border-radius: 12px; background: var(--accent-soft); }
.totals .row { margin-bottom: 6px; }
</style>
