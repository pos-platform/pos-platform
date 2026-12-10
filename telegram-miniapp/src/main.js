import { createApp } from 'vue'
import App from './App.vue'
import './style.css'
import { ready } from './telegram'

ready()
createApp(App).mount('#app')
