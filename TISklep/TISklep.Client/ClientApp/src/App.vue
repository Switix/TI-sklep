<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { useTheme } from 'vuetify'
import CartDrawer from '@/components/CartDrawer.vue'
import { useCartStore } from '@/stores/cart'
import { useCatalogStore } from '@/stores/catalog'
import { useUiStore } from '@/stores/ui'
import { getCategoryVisual } from '@/utils/gameVisuals'

const theme = useTheme()
const router = useRouter()
const catalogStore = useCatalogStore()
const cartStore = useCartStore()
const uiStore = useUiStore()
const mobileDrawer = ref(false)

const isDark = computed(() => theme.global.current.value.dark)

function toggleTheme() {
  const next = isDark.value ? 'boardLight' : 'boardDark'
  theme.global.name.value = next
  localStorage.setItem('tisklep-theme', next)
}

function goToCategory(categoryName: string) {
  catalogStore.selectCategory(categoryName)
  mobileDrawer.value = false
  router.push({
    path: '/',
    query: categoryName ? { kategoria: categoryName } : {},
  })
}

onMounted(() => {
  catalogStore.loadCatalog()
  cartStore.fetchCart()
})
</script>

<template>
  <v-app>
    <v-app-bar elevation="1" class="px-2">
      <v-app-bar-nav-icon class="d-md-none" @click="mobileDrawer = !mobileDrawer" />

      <router-link
        to="/"
        class="d-flex align-center text-decoration-none text-high-emphasis ml-2"
        @click="catalogStore.selectCategory('')"
      >
        <v-avatar color="primary" variant="tonal" size="38" class="mr-3">
          <v-icon icon="mdi-dice-multiple" size="22" />
        </v-avatar>
        <div>
          <div class="text-subtitle-1 font-weight-bold lh-1">TI-Sklep</div>
          <div class="text-caption text-medium-emphasis">Gry planszowe</div>
        </div>
      </router-link>

      <div class="d-none d-md-flex align-center ml-8 ga-1">
        <v-btn
          variant="text"
          prepend-icon="mdi-storefront-outline"
          @click="goToCategory('')"
        >
          Wszystkie gry
        </v-btn>

        <v-menu open-on-hover>
          <template #activator="{ props }">
            <v-btn
              v-bind="props"
              variant="text"
              prepend-icon="mdi-shape-outline"
              append-icon="mdi-chevron-down"
            >
              Kategorie
            </v-btn>
          </template>
          <v-list density="comfortable" min-width="220">
            <v-list-item
              prepend-icon="mdi-apps"
              title="Wszystkie kategorie"
              :active="catalogStore.selectedCategory === ''"
              @click="goToCategory('')"
            />
            <v-divider v-if="catalogStore.categories.length > 0" class="my-1" />
            <v-list-item
              v-for="cat in catalogStore.categories"
              :key="cat.id"
              :prepend-icon="getCategoryVisual(cat.name).icon"
              :title="cat.name"
              :subtitle="cat.description"
              :active="catalogStore.selectedCategory.toLowerCase() === cat.name.toLowerCase()"
              @click="goToCategory(cat.name)"
            />
          </v-list>
        </v-menu>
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

        <v-btn
          variant="tonal"
          color="primary"
          class="ml-1"
          @click="cartStore.drawerOpen = true"
        >
          <v-badge
            v-if="cartStore.totalQuantity > 0"
            :content="cartStore.totalQuantity"
            color="secondary"
            inline
            class="mr-1"
          >
            <v-icon icon="mdi-cart-outline" />
          </v-badge>
          <v-icon v-else icon="mdi-cart-outline" class="mr-1" />
          <span class="d-none d-sm-inline">Koszyk</span>
        </v-btn>
      </div>
    </v-app-bar>

    <v-navigation-drawer v-model="mobileDrawer" temporary class="d-md-none">
      <v-list nav>
        <v-list-subheader>Menu sklepu</v-list-subheader>
        <v-list-item
          prepend-icon="mdi-storefront-outline"
          title="Wszystkie gry"
          :active="catalogStore.selectedCategory === ''"
          @click="goToCategory('')"
        />
        <v-list-item
          to="/koszyk"
          prepend-icon="mdi-cart-outline"
          :title="`Koszyk (${cartStore.totalQuantity})`"
          @click="mobileDrawer = false"
        />

        <v-list-subheader v-if="catalogStore.categories.length > 0">
          Kategorie produktów
        </v-list-subheader>
        <v-list-item
          v-for="cat in catalogStore.categories"
          :key="cat.id"
          :prepend-icon="getCategoryVisual(cat.name).icon"
          :title="cat.name"
          :active="catalogStore.selectedCategory.toLowerCase() === cat.name.toLowerCase()"
          @click="goToCategory(cat.name)"
        />
      </v-list>
    </v-navigation-drawer>

    <CartDrawer />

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
