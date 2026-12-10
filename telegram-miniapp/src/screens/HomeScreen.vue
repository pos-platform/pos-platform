<script setup>
import { ref, computed, onMounted, watch } from 'vue'
import { api, media } from '../api'
import { state, go, isClothing } from '../store'
import { openLink } from '../telegram'
import ProductCard from '../components/ProductCard.vue'

defineOptions({ name: 'HomeScreen' })

const categories = ref([])
const products = ref([])
const total = ref(0)
const page = ref(1)
const loading = ref(false)
const categoryId = ref(null)
const search = ref('')
const sort = ref('popular')
let searchTimer = null

const covers = computed(() => state.store?.coverImageUrls || [])
const parents = computed(() => categories.value.filter(c => !c.parentId))
const hasMore = computed(() => products.value.length < total.value)

async function load(reset = true) {
  if (!state.branch) return
  loading.value = true
  if (reset) page.value = 1
  try {
    const r = await api.products(state.branch.id, {
      categoryId: categoryId.value,
      search: search.value.trim(),
      sort: sort.value,
      groupVariants: isClothing.value ? 'true' : '',
      page: page.value,
      pageSize: 30
    })
    products.value = reset ? r.items : [...products.value, ...r.items]
    total.value = r.totalCount
  } catch {
    if (reset) products.value = []
  } finally {
    loading.value = false
  }
}
function more() { page.value++; load(false) }

function pickCategory(id) {
  categoryId.value = categoryId.value === id ? null : id
  load()
}
watch(search, () => {
  clearTimeout(searchTimer)
  searchTimer = setTimeout(load, 350)
})
watch(sort, () => load())

onMounted(async () => {
  load()
  try { categories.value = await api.categories(state.branch.id) } catch { /* */ }
})

function contact() {
  const tgUser = state.branch?.supportTelegram
  const phone = state.branch?.supportPhone || state.store?.phone
  if (tgUser) openLink(`https://t.me/${tgUser}`)
  else if (phone) window.location.href = `tel:${phone}`
}
</script>

<template>
  <div class="page">
    <!-- Sarlavha -->
    <header class="hero">
      <img v-if="state.store.logoUrl" :src="media(state.store.logoUrl)" class="logo" alt="" />
      <div class="hero-text">
        <h1>{{ state.store.appName }}</h1>
        <p v-if="state.store.description" class="muted">{{ state.store.description }}</p>
      </div>
      <button v-if="state.branch?.supportTelegram || state.branch?.supportPhone || state.store.phone" class="contact" title="Bog'lanish" @click="contact">💬</button>
    </header>

    <!-- Do'kon rasmlari -->
    <div v-if="covers.length" class="covers">
      <img v-for="u in covers" :key="u" :src="media(u)" alt="" />
    </div>

    <!-- Yetkazish haqida qisqa -->
    <div class="info-row">
      <span v-if="state.branch.deliveryEnabled">🚚 Yetkazib berish{{ state.branch.deliveryFee ? '' : ' bepul' }}</span>
      <span v-if="state.branch.pickupEnabled">🏪 Olib ketish</span>
      <span v-if="!state.branch.isOpenNow && state.branch.acceptWhenClosed">🕘 Oldindan buyurtma</span>
    </div>

    <!-- Qidiruv -->
    <div class="search">
      <span>🔎</span>
      <input v-model="search" type="search" :placeholder="isClothing ? 'Ko\'ylak, kostyum...' : 'Mahsulot qidirish'" enterkeyhint="search" />
    </div>

    <!-- Kategoriyalar -->
    <div v-if="parents.length" class="chips cats">
      <button class="chip" :class="{ on: !categoryId }" @click="pickCategory(null)">Hammasi</button>
      <button v-for="c in parents" :key="c.id" class="chip" :class="{ on: categoryId === c.id }" @click="pickCategory(c.id)">{{ c.name }}</button>
    </div>

    <div class="sort-row">
      <span class="muted small">{{ total }} ta {{ isClothing ? 'model' : 'mahsulot' }}</span>
      <select v-model="sort" class="sort">
        <option value="popular">Ommabop</option>
        <option value="price_asc">Arzonroq</option>
        <option value="price_desc">Qimmatroq</option>
        <option value="name">Nomi bo'yicha</option>
      </select>
    </div>

    <!-- Mahsulotlar -->
    <div v-if="loading && !products.length" class="grid">
      <div v-for="i in 6" :key="i" class="sk skeleton" :class="{ tall: isClothing }" />
    </div>
    <div v-else-if="!products.length" class="empty">
      <div class="icon">🔍</div>
      <div>Hech narsa topilmadi</div>
    </div>
    <div v-else class="grid">
      <ProductCard v-for="p in products" :key="p.id" :p="p" @open="go('product', { id: p.id })" />
    </div>
    <button v-if="hasMore" class="btn soft block" style="margin-top:12px" :disabled="loading" @click="more">{{ loading ? '...' : "Yana ko'rsatish" }}</button>
  </div>
</template>

<style scoped>
.hero { display: flex; align-items: center; gap: 12px; padding: 6px 4px 12px; }
.logo { width: 56px; height: 56px; border-radius: 50%; object-fit: cover; background: var(--section); flex-shrink: 0; box-shadow: 0 0 0 2px var(--section); }
.hero-text { flex: 1; min-width: 0; }
.hero h1 { font-size: 20px; margin: 0; line-height: 1.2; }
.hero p { margin: 2px 0 0; font-size: 13px; display: -webkit-box; -webkit-line-clamp: 2; -webkit-box-orient: vertical; overflow: hidden; }
.contact { width: 40px; height: 40px; border-radius: 50%; border: none; background: var(--section); font-size: 18px; cursor: pointer; }
.covers { display: flex; gap: 8px; overflow-x: auto; scroll-snap-type: x mandatory; margin: 0 -12px 12px; padding: 0 12px; scrollbar-width: none; }
.covers::-webkit-scrollbar { display: none; }
.covers img { flex: 0 0 86%; height: 170px; object-fit: cover; border-radius: var(--radius); scroll-snap-align: center; }
.covers img:only-child { flex-basis: 100%; }
.info-row { display: flex; gap: 12px; flex-wrap: wrap; font-size: 13px; color: var(--hint); margin: 0 4px 12px; }
.search { display: flex; align-items: center; gap: 8px; background: var(--section); border-radius: 12px; padding: 0 12px; margin-bottom: 10px; }
.search input { flex: 1; border: none; background: none; outline: none; padding: 11px 0; }
.cats { margin-bottom: 8px; }
.sort-row { display: flex; align-items: center; justify-content: space-between; margin: 4px 4px 10px; }
.sort { border: none; background: none; color: var(--link); font-size: 13px; outline: none; }
.grid { display: grid; grid-template-columns: 1fr 1fr; gap: 10px; }
.sk { border-radius: var(--radius); aspect-ratio: 1 / 1.35; }
.sk.tall { aspect-ratio: 1 / 1.6; }
</style>
