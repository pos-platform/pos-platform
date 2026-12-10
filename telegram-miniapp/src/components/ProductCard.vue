<script setup>
import { computed } from 'vue'
import { media } from '../api'
import { money, displayName, isClothing, addToCart, cartQty, setQty } from '../store'
import { haptic } from '../telegram'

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
  <div class="card" @click="emit('open')">
    <div class="img" :class="{ tall: isClothing }">
      <img v-if="p.imageUrl" :src="media(p.imageUrl)" loading="lazy" alt="" />
      <div v-else class="noimg">🛍</div>
      <span v-if="p.discountPercent" class="disc">−{{ Math.round(p.discountPercent) }}%</span>
    </div>
    <div class="body">
      <div class="name">{{ displayName(p) }}</div>
      <div v-if="p.sizes?.length" class="sizes">{{ p.sizes.slice(0, 5).join(' · ') }}<span v-if="p.sizes.length > 5"> +{{ p.sizes.length - 5 }}</span></div>
      <div class="foot">
        <div>
          <span class="price">{{ hasVariants && p.sizes?.length > 1 ? 'dan ' : '' }}{{ money(price) }}</span>
          <div v-if="p.oldPrice && !hasVariants" class="price-old" style="margin:0">{{ money(p.oldPrice) }}</div>
        </div>
        <div v-if="qty && !hasVariants" class="stepper mini" @click.stop>
          <button @click="setQty(p.id, qty - 1)">−</button><span>{{ qty }}</span><button @click="setQty(p.id, qty + 1)">+</button>
        </div>
        <button v-else class="add" @click.stop="quickAdd">+</button>
      </div>
    </div>
  </div>
</template>

<style scoped>
.card { background: var(--section); border-radius: var(--radius); overflow: hidden; cursor: pointer; display: flex; flex-direction: column; }
.img { position: relative; aspect-ratio: 1 / 1; background: var(--bg2); }
.img.tall { aspect-ratio: 4 / 5; }
.img img { width: 100%; height: 100%; object-fit: cover; }
.noimg { width: 100%; height: 100%; display: flex; align-items: center; justify-content: center; font-size: 36px; opacity: .4; }
.disc { position: absolute; top: 8px; left: 8px; background: var(--danger); color: #fff; font-size: 12px; font-weight: 700; padding: 2px 7px; border-radius: 8px; }
.body { padding: 9px 10px 10px; display: flex; flex-direction: column; flex: 1; }
.name { font-size: 14px; line-height: 1.3; display: -webkit-box; -webkit-line-clamp: 2; -webkit-box-orient: vertical; overflow: hidden; min-height: 2.6em; }
.sizes { font-size: 12px; color: var(--hint); margin-top: 3px; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
.foot { display: flex; align-items: flex-end; justify-content: space-between; margin-top: auto; padding-top: 6px; gap: 6px; }
.price { font-size: 14px; }
.add { width: 34px; height: 34px; flex-shrink: 0; border-radius: 11px; border: none; background: var(--accent); color: var(--accent-text); font-size: 22px; line-height: 1; cursor: pointer; }
.stepper.mini button { width: 28px; height: 30px; font-size: 18px; }
.stepper.mini span { min-width: 18px; font-size: 14px; }
</style>
