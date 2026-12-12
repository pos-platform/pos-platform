<script setup>
// Ilova ichidagi chiziqli ikonkalar (emoji o'rniga — har qurilmada bir xil).
defineProps({ name: { type: String, required: true }, size: { type: Number, default: 22 } })
</script>

<template>
  <svg :width="size" :height="size" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"
    stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
    <template v-if="name === 'shop'">
      <path d="M8.5 3.5 6 5 2.8 7.2l1.9 3.3L7 9.4V20.5h10V9.4l2.3 1.1 1.9-3.3L18 5l-2.5-1.5" />
      <path d="M8.5 3.5a3.5 3.5 0 0 0 7 0" />
    </template>
    <template v-else-if="name === 'bag'">
      <path d="M5 8h14l-1.2 12.1a1.5 1.5 0 0 1-1.5 1.4H7.7a1.5 1.5 0 0 1-1.5-1.4L5 8Z" />
      <path d="M8.5 10V7a3.5 3.5 0 0 1 7 0v3" />
    </template>
    <template v-else-if="name === 'box'">
      <path d="M3.5 7.5 12 3l8.5 4.5v9L12 21l-8.5-4.5v-9Z" />
      <path d="M3.5 7.5 12 12l8.5-4.5M12 12v9" />
    </template>
    <template v-else-if="name === 'search'">
      <circle cx="11" cy="11" r="6.5" /><path d="m20 20-4.2-4.2" />
    </template>
    <template v-else-if="name === 'chat'">
      <path d="M20 12a8 8 0 0 1-11.6 7.1L4 20l1-4.2A8 8 0 1 1 20 12Z" />
    </template>
    <template v-else-if="name === 'truck'">
      <path d="M2.5 6.5h11v9h-11zM13.5 9.5h4l3 3v3h-7" /><circle cx="6.5" cy="17.5" r="1.8" /><circle cx="17" cy="17.5" r="1.8" />
    </template>
    <template v-else-if="name === 'store'">
      <path d="M4 10v10h16V10M3 6.5 5 3h14l2 3.5a3 3 0 0 1-6 .5 3 3 0 0 1-6 0 3 3 0 0 1-6-.5Z" /><path d="M10 20v-5h4v5" />
    </template>
    <template v-else-if="name === 'clock'">
      <circle cx="12" cy="12" r="8.5" /><path d="M12 7.5V12l3 2" />
    </template>
    <template v-else-if="name === 'plus'">
      <path d="M12 5v14M5 12h14" />
    </template>
    <template v-else-if="name === 'check'">
      <path d="m5 12.5 4.5 4.5L19 7.5" />
    </template>
    <template v-else-if="name === 'sort'">
      <path d="M7 4v16M3.5 16.5 7 20l3.5-3.5M17 20V4M13.5 7.5 17 4l3.5 3.5" />
    </template>
    <template v-else-if="name === 'pin'">
      <path d="M12 21s-6.5-5.6-6.5-11a6.5 6.5 0 0 1 13 0c0 5.4-6.5 11-6.5 11Z" /><circle cx="12" cy="10" r="2.3" />
    </template>
    <template v-else-if="name === 'ruler'">
      <path d="M3.5 15.5 15.5 3.5l5 5-12 12-5-5ZM7 12l2 2M10 9l2 2M13 6l2 2" />
    </template>
  </svg>
</template>
