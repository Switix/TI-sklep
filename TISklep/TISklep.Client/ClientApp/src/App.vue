<script setup lang="ts">
import { computed, ref } from 'vue'
import { useTheme } from 'vuetify'
import { useUiStore } from '@/stores/ui'

const theme = useTheme()
const uiStore = useUiStore()
const mobileDrawer = ref(false)

const isDark = computed(() => theme.global.current.value.dark)

function toggleTheme() {
  const next = isDark.value ? 'boardLight' : 'boardDark'
  theme.global.name.value = next
  localStorage.setItem('tisklep-theme', next)
}
</script>

<template>
  <v-app>
    <v-app-bar elevation="1" class="px-2">
      <v-app-bar-nav-icon class="d-md-none" @click="mobileDrawer = !mobileDrawer" />

      <router-link to="/" class="d-flex align-center text-decoration-none text-high-emphasis ml-2">
        <v-avatar color="primary" variant="tonal" size="38" class="mr-3">
          <v-icon icon="mdi-dice-multiple" size="22" />
        </v-avatar>
        <div>
          <div class="text-subtitle-1 font-weight-bold lh-1">TI-Sklep</div>
          <div class="text-caption text-medium-emphasis">Gry planszowe</div>
        </div>
      </router-link>

      <div class="d-none d-md-flex align-center ml-8 ga-1">
        <v-btn to="/" variant="text" prepend-icon="mdi-storefront-outline">
          Katalog gier
        </v-btn>
      </div>

      <v-spacer />

      <div class="d-flex align-center ga-1 mr-1">
        <v-btn
          icon
          variant="text"
          :title="isDark ? 'Przełącz na jasny motyw' : 'Przełącz na ciemny motyw'"
          @click="toggleTheme"
        >
          <v-icon :icon="isDark ? 'mdi-weather-sunny' : 'mdi-weather-night'" />
        </v-btn>
      </div>
    </v-app-bar>

    <v-navigation-drawer v-model="mobileDrawer" temporary class="d-md-none">
      <v-list nav>
        <v-list-item
          to="/"
          prepend-icon="mdi-storefront-outline"
          title="Katalog gier"
          @click="mobileDrawer = false"
        />
      </v-list>
    </v-navigation-drawer>

    <v-main>
      <router-view />
    </v-main>

    <v-footer class="border-t py-4 text-center d-flex flex-column flex-sm-row justify-space-between px-6">
      <span class="text-caption text-medium-emphasis">
        &copy; {{ new Date().getFullYear() }} TI-Sklep — Sklep internetowy z grami planszowymi
      </span>
      <span class="text-caption text-medium-emphasis">
        .NET 10 &bull; gRPC-Web &bull; Keycloak &bull; Vue 3 + Vuetify 3
      </span>
    </v-footer>

    <v-snackbar
      v-model="uiStore.snackbarOpen"
      :color="uiStore.snackbarColor"
      location="bottom right"
      timeout="3500"
    >
      {{ uiStore.snackbarText }}
      <template #actions>
        <v-btn variant="text" icon="mdi-close" @click="uiStore.snackbarOpen = false" />
      </template>
    </v-snackbar>
  </v-app>
</template>

<style scoped>
.lh-1 {
  line-height: 1.15;
}
</style>
