<script setup>
import { ref, computed, onMounted, onUnmounted } from 'vue'
import { api } from '../api'
import { state, money, STATUS, resetTo } from '../store'
import { confirm, haptic, openLink } from '../telegram'
import { ensureLogin } from '../auth'
import BrandFlowers from '../components/BrandFlowers.vue'

const props = defineProps({ id: { type: String, required: true }, created: { type: Boolean, default: false } })

const o = ref(null)
const error = ref('')
let timer = null

const steps = computed(() => {
  if (!o.value) return []
  const pickup = o.value.fulfillmentType === 'Pickup'
  const list = [
    { key: 'New', label: 'Qabul qilindi', at: o.value.createdAt },
    { key: 'Accepted', label: 'Tasdiqlandi', at: o.value.acceptedAt },
    { key: 'Ready', label: "Tayyorlandi", at: o.value.readyAt },
    pickup
      ? { key: 'ReadyForPickup', label: 'Olib ketishga tayyor', at: o.value.readyAt && o.value.status === 'ReadyForPickup' ? o.value.readyAt : o.value.deliveredAt }
      : { key: 'OnTheWay', label: "Yo'lda", at: o.value.dispatchedAt },
    { key: 'Delivered', label: pickup ? 'Topshirildi' : 'Yetkazildi', at: o.value.deliveredAt }
  ]
  return list
})
const cancelled = computed(() => ['Cancelled', 'Rejected'].includes(o.value?.status))

async function load() {
  try {
    o.value = await api.order(props.id)
  } catch (e) {
    error.value = e.message
  }
}

onMounted(async () => {
  if (!(await ensureLogin())) { error.value = 'Kirish talab qilinadi'; return }
  await load()
  if (props.created) haptic('success')
  timer = setInterval(() => { if (o.value?.isActive) load() }, 20000)
})
onUnmounted(() => clearInterval(timer))

async function cancel() {
  if (!(await confirm('Buyurtmani bekor qilasizmi?'))) return
  try {
    o.value = await api.cancelOrder(o.value.id, 'Mijoz bekor qildi')
  } catch (e) {
    error.value = e.message
  }
}

const fmt = (d) => d ? new Date(d).toLocaleString('ru-RU', { day: '2-digit', month: '2-digit', hour: '2-digit', minute: '2-digit' }) : ''
const payText = { Cash: 'Naqd', Card: 'Karta (terminal)', Transfer: "Kartaga o'tkazma" }
</script>

<template>
  <div class="page">
    <div v-if="error" class="empty"><div class="icon">😕</div>{{ error }}</div>
    <div v-else-if="!o" class="empty">Yuklanmoqda...</div>
    <template v-else>
      <div v-if="created" class="done">
        <BrandFlowers :size="110" class="done-icon" />
        <h2>Buyurtma qabul qilindi!</h2>
        <p class="muted">Tez orada siz bilan bog'lanamiz. Holat o'zgarishi haqida bot orqali xabar beramiz.</p>
      </div>

      <div class="section">
        <div class="row">
          <h3 style="margin:0">Buyurtma #{{ o.number }}</h3>
          <span class="spacer" />
          <span class="badge" :class="STATUS[o.status]?.tone">{{ STATUS[o.status]?.text || o.status }}</span>
        </div>
        <div class="muted small" style="margin-top:4px">{{ fmt(o.createdAt) }}</div>

        <div v-if="!cancelled" class="steps">
          <div v-for="s in steps" :key="s.key" class="step" :class="{ done: !!s.at }">
            <span class="dot" /><span>{{ s.label }}</span><span class="spacer" /><span class="muted small">{{ fmt(s.at) }}</span>
          </div>
        </div>
        <div v-else class="warn" style="margin-top:10px">Bekor qilindi<span v-if="o.cancelReason">: {{ o.cancelReason }}</span></div>

        <div v-if="o.courierName" class="courier small">🚚 Kuryer: <b>{{ o.courierName }}</b> <a v-if="o.courierPhone" :href="`tel:${o.courierPhone}`">{{ o.courierPhone }}</a></div>
        <div v-if="o.transferCardNumber && o.paymentStatus !== 'Paid'" class="transfer small">
          💳 To'lov uchun karta: <b>{{ o.transferCardNumber }}</b><span v-if="o.transferCardHolder"> ({{ o.transferCardHolder }})</span>
        </div>
      </div>

      <div class="section">
        <div v-for="i in o.items" :key="i.id || i.productId" class="sum-line small">
          <span>{{ i.productName || i.name }} × {{ Number(i.quantity) }}</span>
          <span>{{ money(i.lineTotal) }}</span>
        </div>
        <div v-if="o.deliveryFee" class="sum-line small muted" style="margin-top:6px"><span>Yetkazish</span><span>{{ money(o.deliveryFee) }}</span></div>
        <div class="sum-line total"><span>Jami</span><span>{{ money(o.totalAmount) }}</span></div>
        <div class="muted small" style="margin-top:6px">To'lov: {{ payText[o.paymentMethod] || o.paymentMethod }}</div>
        <div v-if="o.addressLine" class="muted small">📍 {{ o.addressLine }}</div>
      </div>

      <button v-if="o.canCancel" class="btn soft block" style="color:var(--danger);background:color-mix(in srgb,var(--danger) 10%,var(--bg))" @click="cancel">Buyurtmani bekor qilish</button>
      <button class="btn ghost block" style="margin-top:8px" @click="resetTo('home')">Xaridni davom ettirish</button>
      <button v-if="state.branch?.supportTelegram" class="btn ghost block" @click="openLink(`https://t.me/${state.branch.supportTelegram}`)">💬 Do'kon bilan bog'lanish</button>
    </template>
  </div>
</template>

<style scoped>
.done { text-align: center; padding: 16px 12px 8px; }
.done-icon { margin: 0 auto; animation: pop .6s cubic-bezier(.2, 1.4, .4, 1) both; }
@keyframes pop { from { transform: scale(.4); opacity: 0; } }
.done h2 { margin: 6px 0; }
.done p { margin: 0 0 12px; font-size: 14px; }
.steps { margin-top: 14px; }
.step { display: flex; align-items: center; gap: 10px; padding: 7px 0; color: var(--hint); position: relative; }
.step .dot { width: 14px; height: 14px; border-radius: 50%; border: 2.5px solid var(--sep); flex-shrink: 0; }
.step.done { color: var(--text); }
.step.done .dot { background: var(--accent); border-color: var(--accent); }
.courier, .transfer { margin-top: 12px; padding: 10px; border-radius: 12px; background: var(--accent-soft); }
.sum-line { display: flex; justify-content: space-between; gap: 10px; padding: 3px 0; }
.sum-line.total { font-weight: 800; font-size: 18px; border-top: 1.5px dashed var(--sep); margin-top: 10px; padding-top: 12px; }
.warn { color: var(--danger); }
</style>
