<script setup>
import { ref, computed, onMounted, watch } from 'vue'
import { api, media } from '../api'
import { state, go, money, displayName, addToCart, cartQty, isClothing, flyToCart } from '../store'
import { mainButton, haptic } from '../telegram'
import BrandFlowers from '../components/BrandFlowers.vue'
import Icon from '../components/Icon.vue'

// Rang nomi → namuna rangi (admin "Model qo'shish"dagi ranglar).
const SWATCHES = {
  oq: '#FFFFFF', qora: '#2B2B2E', pushti: '#F4A3BC', "ko'k": '#6FA3DD', kok: '#6FA3DD', qizil: '#D9474F',
  sariq: '#F5C443', yashil: '#5AA572', kulrang: '#A3A1AA', bej: '#E7D3B5', binafsha: '#9B7BD4',
  jigarrang: '#8B5A3C', moviy: '#8EC5EC', "to'q ko'k": '#2F4F8F', krem: '#F6EBD9', zangori: '#4FB3BF'
}
function swatch(name) {
  return SWATCHES[(name || '').trim().toLowerCase().replace(/[ʻʼ‘’`]/g, "'")] || null
}

const props = defineProps({ id: { type: String, required: true } })

const p = ref(null)
const error = ref('')
const size = ref(null)
const color = ref(null)
const qty = ref(1)
const added = ref(false)

const variants = computed(() => (p.value?.variants?.length ? p.value.variants : p.value ? [p.value] : []))
const sizes = computed(() => [...new Set(variants.value.map(v => v.size).filter(Boolean))])
const colors = computed(() => [...new Set(variants.value.map(v => v.color).filter(Boolean))])

// Tanlangan o'lcham/rangga mos variant.
const selected = computed(() => {
  if (!p.value) return null
  if (variants.value.length <= 1) return variants.value[0]
  return variants.value.find(v =>
    (!sizes.value.length || v.size === size.value) && (!colors.value.length || v.color === color.value)) || null
})
const needsChoice = computed(() => variants.value.length > 1 && !selected.value)
const sizeAvailable = (s) => variants.value.some(v => v.size === s && (!color.value || !colors.value.length || v.color === color.value) && v.inStock)
const colorAvailable = (c) => variants.value.some(v => v.color === c && (!size.value || !sizes.value.length || v.size === size.value) && v.inStock)

const maxQty = computed(() => Math.max(0, Math.floor(Number(selected.value?.available) || 0) - cartQty(selected.value?.id)))
const images = computed(() => {
  const own = selected.value?.images?.length ? selected.value.images : p.value?.images
  if (own?.length) return own
  const one = selected.value?.imageUrl || p.value?.imageUrl
  return one ? [one] : []
})
const slide = ref(0)
const slidesEl = ref(null)
let photoEl = null
function onScroll(e) { slide.value = Math.round(e.target.scrollLeft / e.target.clientWidth) }
const discount = computed(() => Math.round(selected.value?.discountPercent ?? p.value?.discountPercent ?? 0))
const heightSizes = computed(() => sizes.value.length > 0 && sizes.value.every(s => /^\d{2,3}$/.test(s) && +s >= 50))

onMounted(async () => {
  try {
    p.value = await api.product(state.branch.id, props.id)
    // Kartochkada bosilgan variantni oldindan tanlaymiz (bitta o'lcham/rang bo'lsa — avtomatik).
    if (sizes.value.length === 1) size.value = sizes.value[0]
    if (colors.value.length === 1) color.value = colors.value[0]
    if (variants.value.length > 1 && !isClothing.value) { size.value = p.value.size; color.value = p.value.color }
  } catch (e) {
    error.value = e.message
  }
})

watch(selected, () => { qty.value = 1; added.value = false })

function add() {
  if (!selected.value) return
  flyToCart(photoEl)
  addToCart({ ...selected.value, modelName: p.value.modelName || selected.value.modelName }, qty.value)
  haptic('success')
  added.value = true
}

watch([selected, qty, added, maxQty, needsChoice], () => {
  if (!p.value) return
  if (needsChoice.value) return mainButton({ text: sizes.value.length && !size.value ? "O'lchamni tanlang" : 'Rangni tanlang', disabled: true })
  if (!selected.value?.inStock || maxQty.value <= 0 && !added.value) return mainButton({ text: 'Sotuvda yo\'q', disabled: true })
  if (added.value) return mainButton({ text: "🧺 Savatga o'tish", onClick: () => go('cart') })
  mainButton({ text: `Savatga qo'shish · ${money(selected.value.price * qty.value)}`, onClick: add })
}, { immediate: true })
</script>

<template>
  <div v-if="error" class="empty" style="padding-top:24vh">
    <BrandFlowers :size="88" style="margin:0 auto" />
    <h3>Mahsulot ochilmadi</h3>
    <p>{{ error }}</p>
  </div>
  <div v-else-if="!p" class="pg">
    <div class="photo skeleton" :class="{ tall: isClothing }" />
  </div>
  <div v-else class="pg">
    <div class="photo" :class="{ tall: isClothing }">
      <div v-if="images.length" ref="slidesEl" class="slides" @scroll.passive="onScroll">
        <img v-for="(u, i) in images" :key="u" :ref="el => { if (i === slide) photoEl = el }" :src="media(u)" alt="" />
      </div>
      <div v-if="images.length > 1" class="dots"><i v-for="(u, i) in images" :key="u" :class="{ on: i === slide }" /></div>
      <div v-else class="noimg"><BrandFlowers :size="96" /></div>
      <span v-if="discount" class="disc">−{{ discount }}%</span>
    </div>

    <div class="sheet">
      <h1>{{ displayName(p) }}</h1>
      <div class="price-row">
        <span class="price big">{{ money(selected?.price ?? p.price) }}</span>
        <span v-if="(selected?.oldPrice ?? p.oldPrice)" class="price-old">{{ money(selected?.oldPrice ?? p.oldPrice) }}</span>
      </div>

      <section v-if="sizes.length > 1 || (sizes.length && isClothing)" class="opt-group rise" style="--i: 3">
        <div class="label">
          <span>O'lcham<span v-if="heightSizes" class="muted"> (bo'y, sm)</span></span>
          <b v-if="size">{{ size }}</b>
        </div>
        <div class="tiles">
          <button v-for="s in sizes" :key="s" class="tile" :class="{ on: size === s, off: !sizeAvailable(s) }"
            :aria-pressed="size === s" @click="size = size === s ? null : s; haptic('light')">{{ s }}</button>
        </div>
      </section>

      <section v-if="colors.length > 1 || (colors.length && isClothing)" class="opt-group rise" style="--i: 4">
        <div class="label"><span>Rang</span><b v-if="color">{{ color }}</b></div>
        <div class="chips wrap">
          <button v-for="c in colors" :key="c" class="chip" :class="{ on: color === c, off: !colorAvailable(c) }"
            :aria-pressed="color === c" @click="color = color === c ? null : c; haptic('light')">
            <i v-if="swatch(c)" class="swatch" :style="{ background: swatch(c) }" />{{ c }}
          </button>
        </div>
      </section>

      <div v-if="selected && selected.inStock && !added" class="qty-row">
        <span class="stock" :class="{ low: selected.available <= 5 }">
          {{ selected.available <= 5 ? `Faqat ${Math.floor(selected.available)} ta qoldi` : 'Sotuvda bor' }}
        </span>
        <div class="stepper">
          <button :disabled="qty <= 1" aria-label="Kamaytirish" @click="qty--">−</button>
          <span>{{ qty }}</span>
          <button :disabled="qty >= maxQty" aria-label="Ko'paytirish" @click="qty++">+</button>
        </div>
      </div>
      <div v-if="added" class="added pop"><Icon name="check" :size="18" />Savatga qo'shildi</div>

      <div v-if="p.description || p.material" class="desc rise" style="--i: 5">
        <h2>Tavsif</h2>
        <p v-if="p.description">{{ p.description }}</p>
        <p v-if="p.material" class="material"><span class="muted">Mato:</span> {{ p.material }}</p>
      </div>
      <div v-if="p.categoryName" class="muted small" style="margin-top:12px">{{ p.categoryName }}</div>
    </div>
  </div>
</template>

<style scoped>
.pg { min-height: 100vh; background: var(--card); padding-bottom: calc(28px + var(--safe-bottom)); }
.photo { position: relative; width: 100%; aspect-ratio: 1 / 1; background: var(--photo-bg); }
.photo.tall { aspect-ratio: 4 / 5; }
.slides { display: flex; width: 100%; height: 100%; overflow-x: auto; scroll-snap-type: x mandatory; scrollbar-width: none; }
.slides::-webkit-scrollbar { display: none; }
.slides { animation: photoIn .8s cubic-bezier(.2, .8, .2, 1) both; }
@keyframes photoIn { from { transform: scale(1.12); opacity: 0; } }
.sheet { animation: sheetUp .55s cubic-bezier(.2, .8, .2, 1) both .08s; }
@keyframes sheetUp { from { transform: translateY(60px); opacity: 0; } }
.sheet h1, .price-row { animation: rise .5s cubic-bezier(.2, .8, .2, 1) both; }
.sheet h1 { animation-delay: .18s; }
.price-row { animation-delay: .24s; }
.dots i { transition: width .35s cubic-bezier(.2, .8, .2, 1), background .3s; }
.slides img { flex: 0 0 100%; width: 100%; height: 100%; object-fit: cover; scroll-snap-align: start; }
.dots { position: absolute; bottom: 36px; left: 0; right: 0; display: flex; justify-content: center; gap: 6px; pointer-events: none; }
.dots i { width: 7px; height: 7px; border-radius: 50%; background: rgba(255,255,255,.55); }
.dots i.on { background: #fff; width: 18px; border-radius: 4px; }
.noimg { height: 100%; display: grid; place-items: center; opacity: .6; }
.disc { position: absolute; top: 14px; left: 14px; background: var(--rose); color: #fff; font-weight: 800; font-size: 13px; padding: 4px 11px; border-radius: 999px; }
.sheet { position: relative; margin-top: -26px; background: var(--card); border-radius: 28px 28px 0 0; padding: 22px 18px 8px; }
h1 { font-size: 22px; margin: 0 0 6px; line-height: 1.25; }
.price-row { margin-bottom: 6px; }
.price.big { font-size: 24px; color: var(--rose); }

.opt-group { margin-top: 20px; }
.label { display: flex; justify-content: space-between; align-items: baseline; font-weight: 800; margin-bottom: 10px; font-size: 15px; }
.label b { font-size: 14px; color: var(--accent); }
.tiles { display: grid; grid-template-columns: repeat(auto-fill, minmax(58px, 1fr)); gap: 8px; }
.tile {
  height: 48px; border-radius: 14px; border: 1.5px solid var(--line); background: #fff; cursor: pointer;
  font-weight: 800; font-size: 15px; color: var(--ink); transition: background .15s, border-color .15s, color .15s;
}
.tile.on { background: var(--ink); border-color: var(--ink); color: #fff; }
.tile.off { opacity: .35; text-decoration: line-through; }
.swatch { width: 14px; height: 14px; border-radius: 50%; box-shadow: inset 0 0 0 1px rgba(75, 35, 64, .25); flex-shrink: 0; }
.chip.on .swatch { box-shadow: 0 0 0 2px #fff; }

.qty-row { display: flex; align-items: center; justify-content: space-between; margin-top: 22px; }
.stock { font-size: 14px; font-weight: 700; color: var(--accent); }
.stock.low { color: var(--rose); }
.added {
  display: flex; align-items: center; justify-content: center; gap: 8px; margin-top: 22px; padding: 12px;
  border-radius: 16px; background: var(--accent-soft); color: var(--accent); font-weight: 800;
}
.desc { margin-top: 24px; padding-top: 18px; border-top: 1.5px dashed var(--line); }
.desc h2 { font-size: 16px; margin: 0 0 6px; }
.desc p { margin: 0 0 8px; white-space: pre-line; color: var(--ink); }
.material { font-size: 14px; }
</style>
