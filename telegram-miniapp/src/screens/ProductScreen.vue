<script setup>
import { ref, computed, onMounted, watch } from 'vue'
import { api, media } from '../api'
import { state, go, money, displayName, addToCart, cartQty, isClothing } from '../store'
import { mainButton, haptic } from '../telegram'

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
const image = computed(() => selected.value?.imageUrl || p.value?.imageUrl)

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
  <div v-if="error" class="empty"><div class="icon">😕</div>{{ error }}</div>
  <div v-else-if="!p" class="pg">
    <div class="photo skeleton" />
  </div>
  <div v-else class="pg">
    <div class="photo" :class="{ tall: isClothing }">
      <img v-if="image" :src="media(image)" alt="" />
      <div v-else class="noimg">🛍</div>
    </div>

    <div class="sheet">
      <h1>{{ displayName(p) }}</h1>
      <div class="price-row">
        <span class="price big">{{ money(selected?.price ?? p.price) }}</span>
        <span v-if="(selected?.oldPrice ?? p.oldPrice)" class="price-old">{{ money(selected?.oldPrice ?? p.oldPrice) }}</span>
      </div>

      <template v-if="sizes.length > 1 || (sizes.length && isClothing)">
        <div class="label">O'lcham <span v-if="size" class="muted">· {{ size }}</span></div>
        <div class="chips wrap">
          <button v-for="s in sizes" :key="s" class="chip" :class="{ on: size === s, off: !sizeAvailable(s) }"
            @click="size = size === s ? null : s; haptic('light')">{{ s }}</button>
        </div>
      </template>

      <template v-if="colors.length > 1 || (colors.length && isClothing)">
        <div class="label">Rang <span v-if="color" class="muted">· {{ color }}</span></div>
        <div class="chips wrap">
          <button v-for="c in colors" :key="c" class="chip" :class="{ on: color === c, off: !colorAvailable(c) }"
            @click="color = color === c ? null : c; haptic('light')">{{ c }}</button>
        </div>
      </template>

      <div v-if="selected && selected.inStock && !added" class="qty-row">
        <span class="muted small">{{ selected.available <= 5 ? `Faqat ${Math.floor(selected.available)} ta qoldi` : 'Sotuvda bor' }}</span>
        <div class="stepper">
          <button :disabled="qty <= 1" @click="qty--">−</button>
          <span>{{ qty }}</span>
          <button :disabled="qty >= maxQty" @click="qty++">+</button>
        </div>
      </div>
      <div v-if="added" class="added">✓ Savatga qo'shildi</div>

      <div v-if="p.description || p.material" class="desc">
        <p v-if="p.description">{{ p.description }}</p>
        <p v-if="p.material" class="muted">🧵 {{ p.material }}</p>
      </div>
      <div v-if="p.categoryName" class="muted small" style="margin-top:8px">Kategoriya: {{ p.categoryName }}</div>
    </div>
  </div>
</template>

<style scoped>
.pg { min-height: 100vh; background: var(--bg); padding-bottom: calc(24px + var(--safe-bottom)); }
.photo { width: 100%; aspect-ratio: 1 / 1; background: var(--bg2); }
.photo.tall { aspect-ratio: 4 / 5; }
.photo img { width: 100%; height: 100%; object-fit: cover; }
.noimg { height: 100%; display: flex; align-items: center; justify-content: center; font-size: 64px; opacity: .3; }
.sheet { position: relative; margin-top: -18px; background: var(--bg); border-radius: 20px 20px 0 0; padding: 18px 16px; }
h1 { font-size: 20px; margin: 0 0 6px; line-height: 1.25; }
.price-row { margin-bottom: 14px; }
.price.big { font-size: 22px; }
.label { font-weight: 600; margin: 14px 0 8px; font-size: 14px; }
.qty-row { display: flex; align-items: center; justify-content: space-between; margin-top: 18px; }
.added { margin-top: 18px; padding: 10px; border-radius: 12px; background: var(--accent-soft); color: var(--accent); text-align: center; font-weight: 600; }
.desc { margin-top: 18px; padding-top: 14px; border-top: 1px solid var(--sep); }
.desc p { margin: 0 0 6px; white-space: pre-line; }
</style>
