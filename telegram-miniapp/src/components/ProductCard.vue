<script setup>
import { computed } from 'vue'
import { media } from '../api'
import { ref } from 'vue'
import { money, displayName, isClothing, addToCart, cartQty, setQty, flyToCart } from '../store'
import { haptic } from '../telegram'
import BrandFlowers from './BrandFlowers.vue'
import Icon from './Icon.vue'

const props = defineProps({ p: { type: Object, required: true } })
const emit = defineEmits(['open'])

const hasVariants = computed(() => !!props.p.variantGroupId)
const price = computed(() => props.p.minPrice ?? props.p.price)
const qty = computed(() => cartQty(props.p.id))

const loaded = ref(false)
const imgEl = ref(null)
const popping = ref(false)
function quickAdd() {
  if (hasVariants.value) return emit('open')
  flyToCart(imgEl.value)
  addToCart(props.p)
  haptic('light')
  popping.value = true
  setTimeout(() => (popping.value = false), 450)
}
</script>

<template>
  <article class="card rise" @click="emit('open')">
    <div class="img" :class="{ tall: isClothing }">
      <img v-if="p.imageUrl" ref="imgEl" :src="media(p.imageUrl)" loading="lazy" alt="" :class="{ loaded }" @load="loaded = true" />
      <div v-if="p.imageUrl && !loaded" class="img-sk skeleton" />
      <div v-else class="noimg"><BrandFlowers :size="56" /></div>
      <span v-if="p.discountPercent" class="disc">−{{ Math.round(p.discountPercent) }}%</span>

      <div v-if="qty && !hasVariants" class="stepper mini" @click.stop>
        <button aria-label="Kamaytirish" @click="setQty(p.id, qty - 1)">−</button><span>{{ qty }}</span><button aria-label="Ko'paytirish" @click="setQty(p.id, qty + 1)">+</button>
      </div>
      <button v-else class="add" :class="{ pop: popping }" :aria-label="hasVariants ? 'O\'lcham tanlash' : 'Savatga qo\'shish'" @click.stop="quickAdd">
        <Icon name="plus" :size="20" />
      </button>
    </div>
    <div class="body">
      <h3 class="name">{{ displayName(p) }}</h3>
      <div class="price-line">
        <span class="price">{{ money(price) }}</span>
        <span v-if="hasVariants && p.sizes?.length > 1" class="from">dan</span>
        <span v-if="p.oldPrice && !hasVariants" class="price-old">{{ money(p.oldPrice) }}</span>
      </div>
      <div v-if="p.sizes?.length" class="sizes">
        <span v-for="s in p.sizes.slice(0, 4)" :key="s">{{ s }}</span>
        <span v-if="p.sizes.length > 4" class="more">+{{ p.sizes.length - 4 }}</span>
      </div>
    </div>
  </article>
</template>

<style scoped>
.card {
  cursor: pointer; display: flex; flex-direction: column; min-width: 0;
  background: var(--card); border-radius: 20px; overflow: hidden; box-shadow: var(--shadow);
  transition: transform .15s ease;
}
.card:active { transform: scale(.98); }
.img { position: relative; aspect-ratio: 1 / 1; overflow: hidden; background: var(--photo-bg); }
.img.tall { aspect-ratio: 4 / 5; }
.img img { width: 100%; height: 100%; object-fit: cover; opacity: 0; transform: scale(1.08); filter: blur(6px);
  transition: opacity .5s ease, transform .7s cubic-bezier(.2, .8, .2, 1), filter .5s ease; }
.img img.loaded { opacity: 1; transform: scale(1); filter: none; }
.card:active .img img.loaded { transform: scale(1.04); }
.img-sk { position: absolute; inset: 0; }
.img::after { content: ''; position: absolute; inset: 0; background: linear-gradient(105deg, transparent 40%, rgba(255, 255, 255, .45) 50%, transparent 60%); transform: translateX(-100%); pointer-events: none; }
.card:hover .img::after { transform: translateX(100%); transition: transform .9s ease; }
.noimg { width: 100%; height: 100%; display: grid; place-items: center; opacity: .55; }
.disc {
  animation: discPulse 2.4s ease-in-out infinite;
  position: absolute; top: 10px; left: 10px; background: var(--rose); color: #fff;
  font-size: 12px; font-weight: 800; padding: 3px 9px; border-radius: 999px;
}
.add {
  position: absolute; right: 8px; bottom: 8px; width: 36px; height: 36px; border-radius: 50%;
  border: none; cursor: pointer; display: grid; place-items: center;
  background: rgba(255, 255, 255, .95); color: var(--accent); box-shadow: 0 4px 12px -4px rgba(0, 0, 0, .35);
}
.add { transition: transform .15s, background .2s, color .2s; }
.add:active { transform: scale(.88); background: var(--accent); color: var(--accent-text); }
@keyframes discPulse { 0%, 100% { transform: scale(1); } 50% { transform: scale(1.08); } }
.stepper.mini {
  position: absolute; right: 8px; bottom: 8px; background: #fff; border-radius: 999px;
  box-shadow: 0 6px 14px -6px rgba(0, 0, 0, .4);
}
.stepper.mini button { width: 32px; height: 34px; font-size: 18px; color: var(--accent); }
.stepper.mini span { min-width: 16px; font-size: 14px; }

.body { padding: 10px 12px 12px; display: flex; flex-direction: column; flex: 1; }
.name {
  font-size: 13.5px; font-weight: 600; color: var(--ink-2); line-height: 1.3; margin: 0; letter-spacing: 0;
  display: -webkit-box; -webkit-line-clamp: 2; -webkit-box-orient: vertical; overflow: hidden;
}
.price-line { display: flex; align-items: baseline; gap: 4px; flex-wrap: wrap; order: -1; margin-bottom: 3px; }
.price { font-size: 17px; color: var(--ink); letter-spacing: -.01em; }
.card:has(.disc) .price { color: var(--rose); }
.from { font-size: 13px; font-weight: 700; color: var(--ink-2); }
.price-line .price-old { margin-left: 2px; }
.sizes { display: flex; gap: 4px; margin-top: auto; padding-top: 8px; overflow: hidden; }
.sizes span {
  font-size: 11px; font-weight: 700; padding: 2px 7px; border-radius: 6px;
  background: var(--paper); color: var(--ink); white-space: nowrap;
}
.sizes .more { background: none; padding-left: 2px; }
</style>
