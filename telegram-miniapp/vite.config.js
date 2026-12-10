import { defineConfig } from 'vite'
import vue from '@vitejs/plugin-vue'

// Mini App backend ichidan /tg/ manzilida beriladi (wwwroot/tg). Dev: http://localhost:5174/tg/?store=slug
export default defineConfig({
  base: '/tg/',
  plugins: [vue()],
  server: { port: 5174 }
})
