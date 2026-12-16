import { createApp } from 'vue'
import { createPinia } from 'pinia'
import App from './App.vue'
import { router } from './router'
import { vuetify } from './plugins/vuetify'
import { loadRuntimeConfig } from './services/runtimeConfig'
import { useAuthStore } from './stores/auth'

async function bootstrap() {
  await loadRuntimeConfig()

  const app = createApp(App)
  const pinia = createPinia()
  app.use(pinia)

  const authStore = useAuthStore(pinia)
  await authStore.initAuth()

  app.use(router)
  app.use(vuetify)
  app.mount('#app')
}

bootstrap()
