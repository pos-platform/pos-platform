<script setup>
import { ref, computed, onMounted, onActivated, onDeactivated, onBeforeUnmount, watch } from 'vue'
import { api, media } from '../api'
import { state, go, isClothing } from '../store'
import { openLink } from '../telegram'
import ProductCard from '../components/ProductCard.vue'
import BrandFlowers from '../components/BrandFlowers.vue'
import Icon from '../components/Icon.vue'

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
const coverIndex = ref(0)
// Bannerlar o'zi aylanadi (foydalanuvchi tegsa — to'xtaydi, keyin davom etadi).
const coversEl = ref(null)
let coverTimer = null, pausedUntil = 0
function startCovers() {
  stopCovers()
  coverTimer = setInterval(() => {
    const el = coversEl.value
    if (!el || covers.value.length < 2 || Date.now() < pausedUntil) return
    const next = (coverIndex.value + 1) % covers.value.length
    const item = el.children[next]
    if (item) el.scrollTo({ left: item.offsetLeft - el.firstElementChild.offsetLeft, behavior: 'smooth' })
  }, 4000)
}
function stopCovers() { clearInterval(coverTimer) }
function pauseCovers() { pausedUntil = Date.now() + 6000 }
onActivated(startCovers)
onDeactivated(stopCovers)
onBeforeUnmount(stopCovers)
function onCoverScroll(e) {
  const el = e.target
  const w = el.firstElementChild?.offsetWidth || el.clientWidth
  coverIndex.value = Math.round(el.scrollLeft / (w + 10))
}
const canContact = computed(() => !!(state.branch?.supportTelegram || state.branch?.supportPhone || state.store?.phone))
const filtered = computed(() => !!(search.value.trim() || categoryId.value))
function clearFilters() { search.value = ''; categoryId.value = null; load() }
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
  startCovers()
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
    <!-- Do'kon sarlavhasi -->
    <div class="blobs" aria-hidden="true"><i /><i /><i /></div>
    <header class="hero">
      <div class="logo-ring">
        <img v-if="state.store.logoUrl" :src="media(state.store.logoUrl)" class="logo" alt="" />
        <BrandFlowers v-else :size="44" />
      </div>
      <div class="hero-text">
        <h1>{{ state.store.appName }}</h1>
        <p v-if="state.store.description">{{ state.store.description }}</p>
      </div>
      <button v-if="canContact" class="contact" aria-label="Do'kon bilan bog'lanish" @click="contact">
        <Icon name="chat" :size="20" />
      </button>
    </header>

    <!-- Do'kon rasmlari -->
    <section v-if="covers.length" class="covers-wrap" aria-label="Do'kon rasmlari">
      <div ref="coversEl" class="covers" @scroll.passive="onCoverScroll" @touchstart.passive="pauseCovers" @pointerdown="pauseCovers">
        <img v-for="(u, i) in covers" :key="u" :src="media(u)" alt="" :class="{ active: i === coverIndex }" />
      </div>
      <div v-if="covers.length > 1" class="dots" aria-hidden="true">
        <span v-for="(u, i) in covers" :key="u" :class="{ on: i === coverIndex }" />
      </div>
    </section>

    <!-- Yetkazish haqida -->
    <div class="perks">
      <span v-if="state.branch.deliveryEnabled" class="perk"><Icon name="truck" :size="17" />Yetkazib berish{{ state.branch.deliveryFee ? '' : ' bepul' }}</span>
      <span v-if="state.branch.pickupEnabled" class="perk"><Icon name="store" :size="17" />Olib ketish</span>
      <span v-if="!state.branch.isOpenNow && state.branch.acceptWhenClosed" class="perk"><Icon name="clock" :size="17" />Oldindan buyurtma</span>
    </div>

    <!-- Qidiruv (yuqorida yopishib turadi) -->
    <div class="search-bar">
      <label class="search">
        <Icon name="search" :size="19" />
        <input v-model="search" type="search" :placeholder="isClothing ? 'Kurtka, ko\'ylak, kostyum...' : 'Mahsulot qidirish'" enterkeyhint="search" aria-label="Qidirish" />
      </label>
    </div>

    <!-- Kategoriyalar -->
    <div v-if="parents.length" class="chips cats">
      <button class="chip rise" :class="{ on: !categoryId }" @click="pickCategory(null)">Hammasi</button>
      <button v-for="(c, i) in parents" :key="c.id" class="chip rise" :style="{ '--i': i + 1 }" :class="{ on: categoryId === c.id }" @click="pickCategory(c.id)">{{ c.name }}</button>
    </div>

    <div v-if="products.length || loading" class="list-head">
      <h2>{{ filtered ? 'Natijalar' : (isClothing ? 'Kolleksiya' : 'Mahsulotlar') }} <Transition name="fade" mode="out-in"><span :key="total">{{ total }}</span></Transition></h2>
      <label class="sort">
        <Icon name="sort" :size="16" />
        <select v-model="sort" aria-label="Saralash">
          <option value="popular">Ommabop</option>
          <option value="price_asc">Arzonroq</option>
          <option value="price_desc">Qimmatroq</option>
          <option value="name">Nomi bo'yicha</option>
        </select>
      </label>
    </div>

    <!-- Mahsulotlar -->
    <div v-if="loading && !products.length" class="grid">
      <div v-for="i in 6" :key="i" class="sk">
        <div class="sk-img skeleton" :class="{ tall: isClothing }" />
        <div class="sk-line skeleton" />
        <div class="sk-line short skeleton" />
      </div>
    </div>
    <div v-else-if="!products.length" class="empty">
      <BrandFlowers :size="96" style="margin:0 auto" />
      <template v-if="filtered">
        <h3>Hech narsa topilmadi</h3>
        <p>Boshqa so'z bilan qidiring yoki boshqa bo'limni tanlang.</p>
        <button class="btn soft" style="margin-top:16px" @click="clearFilters">Hamma modellarni ko'rish</button>
      </template>
      <template v-else>
        <h3>Yangi modellar tez orada</h3>
        <p>Do'kon kolleksiyani tayyorlayapti. Savollaringiz bo'lsa, bizga yozing.</p>
        <button v-if="canContact" class="btn soft" style="margin-top:16px" @click="contact"><Icon name="chat" :size="18" />Do'konga yozish</button>
      </template>
    </div>
    <div v-else class="grid">
      <TransitionGroup name="list">
        <ProductCard v-for="(p, i) in products" :key="p.id" :p="p" :style="{ '--i': Math.min(i % 30, 10) }" @open="go('product', { id: p.id })" />
      </TransitionGroup>
    </div>
    <button v-if="hasMore" class="btn soft block" style="margin-top:16px" :disabled="loading" @click="more">{{ loading ? 'Yuklanmoqda...' : "Yana ko'rsatish" }}</button>
  </div>
</template>

<style scoped>
.page::before {
  content: ''; position: absolute; left: 0; right: 0; top: 0; height: 300px; z-index: -1;
  background: linear-gradient(180deg, var(--tint) 0%, var(--tint) 55%, var(--paper) 100%);
}
.page { position: relative; isolation: isolate; }
.hero { display: flex; align-items: center; gap: 14px; padding: 6px 2px 16px; position: relative; }
.hero .logo-ring { animation: logoIn .7s cubic-bezier(.3, 1.5, .5, 1) both; }
.hero-text { animation: rise .6s cubic-bezier(.2, .8, .2, 1) both .12s; }
.contact { animation: logoIn .6s cubic-bezier(.3, 1.5, .5, 1) both .25s; }
@keyframes logoIn { from { opacity: 0; transform: scale(.4) rotate(-20deg); } }
.blobs { position: absolute; left: 0; right: 0; top: 0; height: 300px; overflow: hidden; z-index: -1; pointer-events: none; }
.blobs i { position: absolute; border-radius: 50%; filter: blur(28px); opacity: .55; animation: float 9s ease-in-out infinite; }
.blobs i:nth-child(1) { width: 180px; height: 180px; left: -40px; top: -30px; background: #fff; }
.blobs i:nth-child(2) { width: 140px; height: 140px; right: -30px; top: 40px; background: var(--rose); opacity: .18; animation-duration: 11s; animation-delay: -3s; }
.blobs i:nth-child(3) { width: 120px; height: 120px; left: 40%; top: 150px; background: var(--lilac); opacity: .14; animation-duration: 13s; animation-delay: -6s; }
.covers-wrap { animation: rise .7s cubic-bezier(.2, .8, .2, 1) both .2s; }
.perks { animation: rise .6s cubic-bezier(.2, .8, .2, 1) both .3s; }
.search-bar { animation: rise .6s cubic-bezier(.2, .8, .2, 1) both .36s; }
.list-enter-from { opacity: 0; transform: translateY(16px) scale(.96); }
.list-leave-active { display: none; }
.logo-ring {
  width: 64px; height: 64px; border-radius: 50%; flex-shrink: 0; display: grid; place-items: center;
  background: #fff; box-shadow: 0 0 0 3px #fff, 0 0 0 5px var(--line), 0 10px 20px -12px rgba(75, 35, 64, .5);
}
.logo { width: 64px; height: 64px; border-radius: 50%; object-fit: cover; }
.hero-text { flex: 1; min-width: 0; }
.hero h1 { font-size: 23px; margin: 0; line-height: 1.15; }
.hero p { margin: 3px 0 0; font-size: 14px; color: var(--ink-2); display: -webkit-box; -webkit-line-clamp: 2; -webkit-box-orient: vertical; overflow: hidden; }
.contact {
  width: 44px; height: 44px; border-radius: 50%; border: none; cursor: pointer; flex-shrink: 0;
  display: grid; place-items: center; background: #fff; color: var(--accent); box-shadow: var(--shadow);
}

.covers-wrap { margin: 0 -14px 14px; }
.covers { display: flex; align-items: flex-start; gap: 10px; overflow-x: auto; scroll-snap-type: x mandatory; padding: 0 14px; scrollbar-width: none; }
.covers::-webkit-scrollbar { display: none; }
.covers img {
  flex: 0 0 88%; width: 88%; height: auto; aspect-ratio: 16 / 10; object-fit: cover; border-radius: var(--r-photo);
  scroll-snap-align: center; background: var(--photo-bg); box-shadow: var(--shadow);
  transform: scale(.94); opacity: .75; transition: transform .5s cubic-bezier(.2, .8, .2, 1), opacity .5s;
}
.covers img.active, .covers img:only-child { transform: none; opacity: 1;
}
.covers img:only-child { flex-basis: 100%; }
.dots { display: flex; justify-content: center; gap: 6px; margin-top: 10px; }
.dots span { width: 6px; height: 6px; border-radius: 3px; background: var(--line); transition: width .35s cubic-bezier(.2, .8, .2, 1), background .35s; }
.dots span.on { width: 18px; background: var(--ink); }

.perks { display: flex; gap: 8px; flex-wrap: wrap; margin: 0 0 14px; }
.perk {
  display: inline-flex; align-items: center; gap: 6px; padding: 7px 12px 7px 10px; border-radius: 999px;
  background: #fff; font-size: 13px; font-weight: 700; color: var(--ink); box-shadow: var(--shadow);
}
.perk :deep(svg) { color: var(--accent); }

.search-bar { position: sticky; top: 0; z-index: 10; margin: 0 -14px; padding: 6px 14px 10px; background: color-mix(in srgb, var(--paper) 88%, transparent); backdrop-filter: blur(12px); -webkit-backdrop-filter: blur(12px); }
.search {
  display: flex; align-items: center; gap: 10px; background: #fff; border-radius: 16px; padding: 0 16px;
  color: var(--ink-2); box-shadow: var(--shadow); border: 1px solid var(--line); cursor: text;
}
.search input { flex: 1; min-width: 0; border: none; background: none; outline: none; padding: 14px 0; font-weight: 600; }
.search input::placeholder { color: #A8A2AE; font-weight: 600; }
.search:focus-within { box-shadow: 0 0 0 2px var(--accent), var(--shadow); }

.cats { margin: 2px -14px 6px; padding: 2px 14px; }

.list-head { display: flex; align-items: center; justify-content: space-between; margin: 12px 2px 12px; }
.list-head h2 { font-size: 20px; margin: 0; }
.list-head h2 span { font-size: 14px; font-weight: 700; color: var(--ink-2); margin-left: 4px; }
.sort {
  display: inline-flex; align-items: center; gap: 6px; padding: 7px 12px; border-radius: 999px;
  background: #fff; color: var(--ink); box-shadow: var(--shadow); font-size: 13px; font-weight: 700;
}
.sort select { border: none; background: none; outline: none; font-weight: 700; font-size: 13px; color: var(--ink); appearance: none; -webkit-appearance: none; }

.grid { display: grid; grid-template-columns: 1fr 1fr; gap: 12px 10px; }
.sk { background: var(--card); border-radius: 20px; overflow: hidden; padding-bottom: 12px; box-shadow: var(--shadow); }
.sk .sk-line { margin-left: 12px; margin-right: 12px; }
.sk-img { aspect-ratio: 1 / 1; }
.sk-img.tall { aspect-ratio: 4 / 5; }
.sk-line { height: 12px; border-radius: 6px; margin-top: 10px; }
.sk-line.short { width: 55%; }
</style>
