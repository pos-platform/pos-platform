<script setup>
// Logodagi uchta gul (pushti, binafsha, yashil; o'rtasi sariq) — ilovaning brend belgisi.
defineProps({ size: { type: Number, default: 64 } })
const flowers = [
  { x: 18, y: 26, c: 'var(--rose)' },
  { x: 40, y: 16, c: 'var(--lilac)' },
  { x: 62, y: 26, c: 'var(--leaf)' }
]
const petals = [0, 72, 144, 216, 288]
</script>

<template>
  <svg :width="size" :height="size * 0.55" viewBox="0 0 80 44" aria-hidden="true" class="flowers">
    <g v-for="(f, i) in flowers" :key="i" :transform="`translate(${f.x} ${f.y})`">
      <circle v-for="a in petals" :key="a" :cx="Math.cos((a - 90) * Math.PI / 180) * 6.2" :cy="Math.sin((a - 90) * Math.PI / 180) * 6.2" r="5.6" :style="{ fill: f.c }" />
      <circle r="4.2" :style="{ fill: f.c }" />
      <circle r="3.1" style="fill: var(--sun)" />
    </g>
  </svg>
</template>
