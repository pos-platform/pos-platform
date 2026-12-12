<script setup>
import { computed } from 'vue'
import { media } from '../api'
import { money, displayName, isClothing, addToCart, cartQty, setQty } from '../store'
import { haptic } from '../telegram'
import BrandFlowers from './BrandFlowers.vue'
import Icon from './Icon.vue'

const props = defineProps({ p: { type: Object, required: true } })
const emit = defineEmits(['open'])

const hasVariants = computed(() => !!props.p.variantGroupId)
const price = computed(() => props.p.minPrice ?? props.p.price)
const qty = computed(() => cartQty(props.p.id))

function quickAdd() {
  if (hasVariants.value) return emit('open')
  addToCart(props.p)
  haptic('light')
}
</script>

<template>
  <article class="card" @click="emit('open')">
    <div class="img" :class="{ tall: isClothing }">
      <img v-if="p.imageUrl" :src="media(p.imageUrl)" loading="lazy" alt="" />
      <div v-else class="noimg"><BrandFlowers :size="56" /></div>
      <span v-if="p.discountPercent" class="disc">−{{ Math.round(p.discountPercent) }}%</span>

      <div v-if="qty && !hasVariants" class="stepper mini" @click.stop>
        <button aria-label="Kamaytirish" @click="setQty(p.id, qty - 1)">−</button><span>{{ qty }}</span><button aria-label="Ko'paytirish" @click="setQty(p.id, qty + 1)">+</button>
      </div>
      <button v-else class="add" :aria-label="hasVariants ? 'O\'lcham tanlash' : 'Savatga qo\'shish'" @click.stop="quickAdd">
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
.card { cursor: pointer; display: flex; flex-direction: column; min-width: 0; }
.img { position: relative; aspect-ratio: 1 / 1; border-radius: var(--r-photo); overflow: hidden; background: #F8DCE6; }
.img.tall { aspect-ratio: 4 / 5; }
.img img { width: 100%; height: 100%; object-fit: cover; transition: transform .3s ease; }
.card:active .img img { transform: scale(1.03); }
.noimg { width: 100%; height: 100%; display: grid; place-items: center; opacity: .55; }
.disc {
  position: absolute; top: 10px; left: 10px; background: var(--rose); color: #fff;
  font-size: 12px; font-weight: 800; padding: 3px 9px; border-radius: 999px;
}
.add {
  position: absolute; right: 8px; bottom: 8px; width: 38px; height: 38px; border-radius: 50%;
  border: none; cursor: pointer; display: grid; place-items: center;
  background: var(--accent); color: var(--accent-text); box-shadow: 0 6px 14px -6px rgba(0, 0, 0, .45);
}
.add:active { transform: scale(.92); }
.stepper.mini {
  position: absolute; right: 8px; bottom: 8px; background: #fff; border-radius: 999px;
  box-shadow: 0 6px 14px -6px rgba(0, 0, 0, .4);
}
.stepper.mini button { width: 32px; height: 34px; font-size: 18px; color: var(--accent); }
.stepper.mini span { min-width: 16px; font-size: 14px; }

.body { padding: 10px 4px 0; }
.name {
  font-size: 14.5px; font-weight: 700; line-height: 1.3; margin: 0; letter-spacing: 0;
  display: -webkit-box; -webkit-line-clamp: 2; -webkit-box-orient: vertical; overflow: hidden;
}
.price-line { display: flex; align-items: baseline; gap: 4px; flex-wrap: wrap; margin-top: 4px; }
.price { font-size: 15.5px; color: var(--ink); }
.from { font-size: 13px; font-weight: 700; color: var(--ink-2); }
.price-line .price-old { margin-left: 2px; }
.sizes { display: flex; gap: 4px; margin-top: 7px; overflow: hidden; }
.sizes span {
  font-size: 11.5px; font-weight: 700; padding: 2px 7px; border-radius: 7px;
  background: #fff; color: var(--ink-2); white-space: nowrap;
}
.sizes .more { background: none; padding-left: 2px; }
</style>
