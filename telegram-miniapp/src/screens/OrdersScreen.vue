<script setup>
import { ref, onMounted } from 'vue'
import { api, media, isLoggedIn } from '../api'
import { go, money, STATUS } from '../store'
import { ensureLogin } from '../auth'
import BrandFlowers from '../components/BrandFlowers.vue'

const orders = ref([])
const loading = ref(true)
const needLogin = ref(false)

async function load() {
  loading.value = true
  try {
    if (!isLoggedIn() && !(await ensureLogin())) { needLogin.value = true; return }
    needLogin.value = false
    orders.value = (await api.orders()).items
  } catch {
    orders.value = []
  } finally {
    loading.value = false
  }
}
onMounted(load)

const fmtDate = (d) => new Date(d).toLocaleString('ru-RU', { day: '2-digit', month: '2-digit', hour: '2-digit', minute: '2-digit' })
</script>

<template>
  <div class="page">
    <h2 class="title">Buyurtmalarim</h2>
    <div v-if="loading" class="empty">Yuklanmoqda...</div>
    <div v-else-if="needLogin" class="empty">
      <div class="icon">📱</div>
      <div>Buyurtmalarni ko'rish uchun telefon raqamingizni yuboring</div>
      <button class="btn soft" style="margin-top:14px" @click="load">Raqamni yuborish</button>
    </div>
    <div v-else-if="!orders.length" class="empty">
      <BrandFlowers :size="96" style="margin:0 auto" />
      <h3>Hali buyurtma yo'q</h3>
      <p>Birinchi buyurtmangiz shu yerda ko'rinadi.</p>
    </div>
    <div v-else>
      <div v-for="o in orders" :key="o.id" class="section order" @click="go('order', { id: o.id })">
        <div class="row">
          <b>#{{ o.number }}</b>
          <span class="badge" :class="STATUS[o.status]?.tone">{{ STATUS[o.status]?.text || o.status }}</span>
          <span class="spacer" />
          <span class="muted small">{{ fmtDate(o.createdAt) }}</span>
        </div>
        <div class="row" style="margin-top:10px">
          <div class="previews">
            <img v-for="(src, i) in o.previewImages.filter(Boolean)" :key="i" :src="media(src)" alt="" />
          </div>
          <span class="spacer" />
          <div style="text-align:right">
            <div class="price">{{ money(o.totalAmount) }}</div>
            <div class="muted small">{{ o.itemCount }} ta mahsulot</div>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
.order { cursor: pointer; }
.previews { display: flex; }
.previews img { width: 42px; height: 52px; object-fit: cover; border-radius: 12px; border: 2.5px solid var(--section); margin-right: -12px; }
</style>
