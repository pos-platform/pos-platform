<script setup>
import { ref, reactive, computed, watch, onMounted } from 'vue'
import { api } from '../api'
import { state, money, resetTo, clearCart, displayName, variantLabel } from '../store'
import { mainButton, haptic, requestWriteAccess, alert } from '../telegram'
import { loadProfile } from '../auth'

const REGIONS = [
  'Toshkent shahri', 'Toshkent viloyati', 'Andijon', 'Buxoro', "Farg'ona", 'Jizzax', 'Xorazm', 'Namangan',
  'Navoiy', 'Qashqadaryo', "Qoraqalpog'iston", 'Samarqand', 'Sirdaryo', 'Surxondaryo'
]

const b = computed(() => state.branch)
const form = reactive({
  name: '',
  fulfillment: b.value.deliveryEnabled ? 'Delivery' : 'Pickup',
  addressId: '',
  region: 'Toshkent shahri',
  addressLine: '',
  landmark: '',
  payment: 'Cash',
  comment: ''
})
const addresses = ref([])
const quote = ref(null)
const submitting = ref(false)
const error = ref('')
const requestId = crypto.randomUUID ? crypto.randomUUID() : String(Date.now())

const payments = computed(() => {
  const list = []
  if (b.value.allowCash) list.push({ id: 'Cash', label: '💵 Naqd (qabul qilganda)' })
  if (b.value.allowCardOnDelivery) list.push({ id: 'Card', label: '💳 Karta (kuryerga terminal orqali)' })
  if (b.value.allowTransfer) list.push({ id: 'Transfer', label: "🔁 Kartaga o'tkazma" })
  if (b.value.allowPayme) list.push({ id: 'Payme', label: '🟦 Payme' })
  if (b.value.allowClick) list.push({ id: 'Click', label: '🟦 Click' })
  return list
})

onMounted(async () => {
  await loadProfile()
  form.name = [state.user?.firstName, state.user?.lastName].filter(Boolean).join(' ')
  if (!payments.value.some(p => p.id === form.payment)) form.payment = payments.value[0]?.id || 'Cash'
  try {
    addresses.value = await api.addresses()
    const def = addresses.value.find(a => a.isDefault) || addresses.value[0]
    if (def) form.addressId = def.id
  } catch { /* */ }
  refreshQuote()
})

async function refreshQuote() {
  try {
    quote.value = await api.quote({
      branchId: b.value.id,
      fulfillmentType: form.fulfillment,
      items: state.cart.map(l => ({ productId: l.productId, quantity: l.quantity })),
      addressId: form.fulfillment === 'Delivery' && form.addressId ? form.addressId : null
    })
  } catch (e) {
    error.value = e.message
  }
}
watch(() => [form.fulfillment, form.addressId], refreshQuote)

async function submit() {
  error.value = ''
  const name = form.name.trim()
  if (name.length < 2) { error.value = 'Ismingizni kiriting'; return }
  if (form.fulfillment === 'Delivery' && !form.addressId && form.addressLine.trim().length < 5) {
    error.value = "Manzilni to'liq yozing (ko'cha, uy)"; return
  }
  submitting.value = true
  try {
    // Ism (buyurtmada mijoz nomi bo'lib chiqadi).
    const [firstName, ...rest] = name.split(/\s+/)
    if (firstName !== state.user?.firstName || (rest.join(' ') || null) !== (state.user?.lastName || null)) {
      state.user = await api.updateMe({ firstName, lastName: rest.join(' ') || null })
    }

    let addressId = null
    if (form.fulfillment === 'Delivery') {
      addressId = form.addressId
      if (!addressId) {
        const a = await api.addAddress({
          label: form.region,
          addressLine: `${form.region}, ${form.addressLine.trim()}`,
          landmark: form.landmark.trim() || null,
          isDefault: true
        })
        addressId = a.id
      }
    }

    const online = form.payment === 'Payme' || form.payment === 'Click'
    const order = await api.createOrder({
      branchId: b.value.id,
      fulfillmentType: form.fulfillment,
      items: state.cart.map(l => ({ productId: l.productId, quantity: l.quantity })),
      addressId,
      paymentMethod: online ? 'Transfer' : form.payment,
      onlinePaymentProvider: online ? form.payment : null,
      comment: form.comment.trim() || null,
      outOfStockPolicy: 'CallMe',
      clientRequestId: requestId,
      channel: 'Telegram'
    })
    haptic('success')
    requestWriteAccess() // bot buyurtma holatini yozishi uchun
    clearCart()
    resetTo('order', { id: order.id, created: true })
  } catch (e) {
    haptic('error')
    error.value = e.message
    alert(e.message)
  } finally {
    submitting.value = false
  }
}

watch([quote, submitting], () => {
  mainButton({
    text: submitting.value ? 'Yuborilmoqda...' : `Buyurtma berish · ${money(quote.value?.totalAmount ?? 0)}`,
    disabled: submitting.value || !quote.value?.canOrder,
    progress: submitting.value,
    onClick: submit
  })
}, { immediate: true })
</script>

<template>
  <div class="page">
    <h2 class="title">Rasmiylashtirish</h2>

    <div class="section">
      <div class="field">
        <label>Ism familiya</label>
        <input v-model="form.name" class="input" autocomplete="name" placeholder="Ismingiz" />
      </div>
      <div class="muted small">📞 {{ state.user?.phone }}</div>
    </div>

    <div v-if="b.deliveryEnabled && b.pickupEnabled" class="seg">
      <button :class="{ on: form.fulfillment === 'Delivery' }" @click="form.fulfillment = 'Delivery'">🚚 Yetkazib berish</button>
      <button :class="{ on: form.fulfillment === 'Pickup' }" @click="form.fulfillment = 'Pickup'">🏪 Olib ketish</button>
    </div>

    <div v-if="form.fulfillment === 'Delivery'" class="section">
      <div class="section-title" style="margin-left:0">Manzil</div>
      <div v-if="addresses.length" class="addr-list">
        <label v-for="a in addresses" :key="a.id" class="opt">
          <input v-model="form.addressId" type="radio" :value="a.id" />
          <span>{{ a.addressLine }}<span v-if="a.landmark" class="muted"> · {{ a.landmark }}</span></span>
        </label>
        <label class="opt">
          <input v-model="form.addressId" type="radio" value="" />
          <span>+ Yangi manzil</span>
        </label>
      </div>
      <template v-if="!form.addressId">
        <div class="field">
          <label>Hudud</label>
          <select v-model="form.region" class="input">
            <option v-for="r in REGIONS" :key="r" :value="r">{{ r }}</option>
          </select>
        </div>
        <div class="field">
          <label>Tuman, ko'cha, uy, xonadon</label>
          <textarea v-model="form.addressLine" class="input" rows="2" placeholder="Chilonzor t., 9-kvartal, 12-uy, 45-xonadon" />
        </div>
        <div class="field" style="margin-bottom:0">
          <label>Mo'ljal (ixtiyoriy)</label>
          <input v-model="form.landmark" class="input" placeholder="Maktab yonida" />
        </div>
      </template>
      <div v-if="quote?.deliveryMessage" class="warn small" style="margin-top:8px">{{ quote.deliveryMessage }}</div>
    </div>
    <div v-else class="section small">
      🏪 <b>{{ b.branchName }}</b><span v-if="b.address">, {{ b.address }}</span>
    </div>

    <div class="section">
      <div class="section-title" style="margin-left:0">To'lov</div>
      <label v-for="p in payments" :key="p.id" class="opt">
        <input v-model="form.payment" type="radio" :value="p.id" />
        <span>{{ p.label }}</span>
      </label>
      <div v-if="form.payment === 'Transfer' || form.payment === 'Payme' || form.payment === 'Click'" class="muted small" style="margin-top:6px">
        To'lov ma'lumotlari buyurtma tasdiqlangach ko'rsatiladi.
      </div>
    </div>

    <div class="section">
      <div class="field" style="margin-bottom:0">
        <label>Izoh (ixtiyoriy)</label>
        <textarea v-model="form.comment" class="input" rows="2" placeholder="Qo'ng'iroq qilmasdan oldin yozing..." />
      </div>
    </div>

    <div class="section">
      <div v-for="l in state.cart" :key="l.productId" class="sum-line small">
        <span>{{ displayName(l) }}<span v-if="variantLabel(l)" class="muted"> ({{ variantLabel(l) }})</span> × {{ l.quantity }}</span>
        <span>{{ money(l.price * l.quantity) }}</span>
      </div>
      <template v-if="quote">
        <div class="sum-line small muted" style="margin-top:8px"><span>Yetkazish</span><span>{{ quote.deliveryFee ? money(quote.deliveryFee) : (form.fulfillment === 'Delivery' ? 'bepul' : '—') }}</span></div>
        <div class="sum-line total"><span>Jami</span><span>{{ money(quote.totalAmount) }}</span></div>
        <div v-if="quote.message" class="warn small">{{ quote.message }}</div>
      </template>
    </div>

    <div v-if="error" class="warn" style="margin:0 4px 12px">{{ error }}</div>
  </div>
</template>

<style scoped>
.seg { display: flex; background: rgba(255, 255, 255, .6); border-radius: 18px; padding: 5px; margin-bottom: 12px; }
.seg button { flex: 1; border: none; background: none; padding: 11px; border-radius: 14px; cursor: pointer; font-weight: 700; color: var(--ink-2); }
.seg button.on { background: #fff; color: var(--ink); box-shadow: var(--shadow); }
.opt { display: flex; gap: 10px; align-items: flex-start; padding: 11px 0; cursor: pointer; border-bottom: 1px solid var(--sep); font-weight: 600; }
.opt:last-child { border-bottom: none; }
.opt input { accent-color: var(--accent); margin-top: 3px; width: 18px; height: 18px; }
.addr-list { margin-bottom: 8px; }
.sum-line { display: flex; justify-content: space-between; gap: 10px; padding: 3px 0; }
.sum-line.total { font-weight: 800; font-size: 18px; border-top: 1.5px dashed var(--sep); margin-top: 10px; padding-top: 12px; }
.warn { color: var(--danger); }
</style>
