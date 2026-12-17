<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useTheme } from 'vuetify'
import CartDrawer from '@/components/CartDrawer.vue'
import { useAuthStore } from '@/stores/auth'
import { useCartStore } from '@/stores/cart'
import { useCatalogStore } from '@/stores/catalog'
import { useUiStore } from '@/stores/ui'
import { getCategoryVisual } from '@/utils/gameVisuals'

const theme = useTheme()
const route = useRoute()
const router = useRouter()
const authStore = useAuthStore()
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

        <v-btn
          v-if="authStore.authenticated"
          to="/zamowienia"
          variant="text"
          prepend-icon="mdi-receipt-text-clock-outline"
        >
          Moje zamówienia
        </v-btn>

        <v-btn
          v-if="authStore.isAdmin"
          to="/admin"
          variant="tonal"
          color="secondary"
          prepend-icon="mdi-shield-crown-outline"
        >
          Panel admina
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

        <v-btn
          variant="tonal"
          color="primary"
          class="mx-1"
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

        <!-- Sekcja uwierzytelniania Keycloak -->
        <template v-if="!authStore.authenticated">
          <v-btn
            variant="text"
            prepend-icon="mdi-login"
            class="d-none d-sm-inline-flex"
            @click="authStore.login(route.fullPath)"
          >
            Zaloguj się
          </v-btn>
          <v-btn
            color="primary"
            variant="flat"
            prepend-icon="mdi-account-plus-outline"
            class="d-none d-md-inline-flex"
            @click="authStore.register(route.fullPath)"
          >
            Rejestracja
          </v-btn>
          <v-btn
            icon="mdi-account-circle-outline"
            variant="text"
            class="d-sm-none"
            title="Zaloguj się"
            @click="authStore.login(route.fullPath)"
          />
        </template>

        <v-menu v-else location="bottom end">
          <template #activator="{ props }">
            <v-btn v-bind="props" variant="text" class="px-2">
              <v-avatar color="primary" size="32" class="mr-2">
                <span class="text-caption font-weight-bold">{{ authStore.initials }}</span>
              </v-avatar>
              <span class="d-none d-sm-inline text-body-2 font-weight-medium">
                {{ authStore.fullName || authStore.username }}
              </span>
              <v-chip
                v-if="authStore.isAdmin"
                size="x-small"
                color="secondary"
                variant="flat"
                class="ml-2 d-none d-md-inline-flex"
              >
                Admin
              </v-chip>
              <v-icon icon="mdi-chevron-down" size="18" class="ml-1" />
            </v-btn>
          </template>

          <v-card min-width="250" elevation="4">
            <div class="pa-4">
              <div class="d-flex align-center justify-space-between mb-1">
                <span class="text-subtitle-2 font-weight-bold">
                  {{ authStore.fullName || authStore.username }}
                </span>
                <v-chip
                  size="x-small"
                  :color="authStore.isAdmin ? 'secondary' : 'primary'"
                  variant="tonal"
                >
                  {{ authStore.isAdmin ? 'Administrator' : 'Klient' }}
                </v-chip>
              </div>
              <div class="text-caption text-medium-emphasis">@{{ authStore.username }}</div>
              <div v-if="authStore.email" class="text-caption text-medium-emphasis">
                {{ authStore.email }}
              </div>
            </div>

            <v-divider />

            <v-list density="compact" nav>
              <v-list-item
                v-if="authStore.isAdmin"
                to="/admin"
                prepend-icon="mdi-shield-crown-outline"
                title="Panel administratora"
                base-color="secondary"
              />
              <v-list-item
                to="/profil"
                prepend-icon="mdi-account-cog-outline"
                title="Mój profil i hasło"
              />
              <v-list-item
                to="/zamowienia"
                prepend-icon="mdi-receipt-text-clock-outline"
                title="Moje zamówienia"
              />
              <v-divider class="my-1" />
              <v-list-item
                prepend-icon="mdi-logout"
                title="Wyloguj się"
                base-color="error"
                @click="authStore.logout()"
              />
            </v-list>
          </v-card>
        </v-menu>
      </div>
    </v-app-bar>

    <v-navigation-drawer v-model="mobileDrawer" temporary class="d-md-none">
      <div v-if="authStore.authenticated" class="pa-4 border-b">
        <div class="d-flex align-center ga-3">
          <v-avatar color="primary" size="40">
            <span class="text-subtitle-2 font-weight-bold">{{ authStore.initials }}</span>
          </v-avatar>
          <div class="min-w-0">
            <div class="text-subtitle-2 font-weight-bold text-truncate">
              {{ authStore.fullName || authStore.username }}
            </div>
            <div class="text-caption text-medium-emphasis text-truncate">
              {{ authStore.email || `@${authStore.username}` }}
            </div>
          </div>
        </div>
      </div>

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

        <v-divider class="my-2" />
        <v-list-subheader>Konto użytkownika</v-list-subheader>
        <template v-if="!authStore.authenticated">
          <v-list-item
            prepend-icon="mdi-login"
            title="Zaloguj się"
            @click="authStore.login(route.fullPath)"
          />
          <v-list-item
            prepend-icon="mdi-account-plus-outline"
            title="Załóż konto"
            @click="authStore.register(route.fullPath)"
          />
        </template>
        <template v-else>
          <v-list-item
            v-if="authStore.isAdmin"
            to="/admin"
            prepend-icon="mdi-shield-crown-outline"
            title="Panel administratora"
            base-color="secondary"
            @click="mobileDrawer = false"
          />
          <v-list-item
            to="/profil"
            prepend-icon="mdi-account-cog-outline"
            title="Mój profil i hasło"
            @click="mobileDrawer = false"
          />
          <v-list-item
            to="/zamowienia"
            prepend-icon="mdi-receipt-text-clock-outline"
            title="Moje zamówienia"
            @click="mobileDrawer = false"
          />
          <v-list-item
            prepend-icon="mdi-logout"
            title="Wyloguj się"
            base-color="error"
            @click="authStore.logout()"
          />
        </template>
      </v-list>
    </v-navigation-drawer>

    <CartDrawer />

    <v-main>
      <router-view />
    </v-main>

    <v-footer class="app-footer flex-grow-0 flex-shrink-0 border-t py-3 px-6 text-center d-flex flex-column flex-sm-row justify-space-between ga-2">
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

.app-footer {
  flex: 0 0 auto !important;
}
</style>
