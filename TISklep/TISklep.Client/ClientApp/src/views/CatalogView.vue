<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import type { BoardGamesDto } from '@/gen/catalog_pb'
import GameDetailsDialog from '@/components/GameDetailsDialog.vue'
import { useCartStore } from '@/stores/cart'
import { useCatalogStore, type SortOption } from '@/stores/catalog'
import { formatPrice, getCategoryVisual } from '@/utils/gameVisuals'

const catalogStore = useCatalogStore()
const cartStore = useCartStore()
const route = useRoute()
const router = useRouter()

const detailsOpen = ref(false)
const activeGame = ref<BoardGamesDto | null>(null)

const sortItems: Array<{ title: string; value: SortOption }> = [
  { title: 'Nazwa: A – Z', value: 'title-asc' },
  { title: 'Cena: od najniższej', value: 'price-asc' },
  { title: 'Cena: od najwyższej', value: 'price-desc' },
  { title: 'Kategoria: A – Z', value: 'category-asc' },
  { title: 'Kategoria: Z – A', value: 'category-desc' },
]

const activeGameCategoryDescription = computed(() => {
  if (!activeGame.value) return ''
  return (
    catalogStore.categories.find(
      (c) => c.name.toLowerCase() === activeGame.value?.category.toLowerCase(),
    )?.description ?? ''
  )
})

function openDetails(game: BoardGamesDto) {
  activeGame.value = game
  detailsOpen.value = true
}

function chooseCategory(name: string) {
  catalogStore.selectCategory(name)
  router.replace({
    path: '/',
    query: name ? { kategoria: name } : {},
  })
}

watch(
  () => route.query.kategoria,
  (val) => {
    const categoryFromUrl = typeof val === 'string' ? val : ''
    if (categoryFromUrl !== catalogStore.selectedCategory) {
      catalogStore.selectCategory(categoryFromUrl)
    }
  },
  { immediate: true },
)

onMounted(() => {
  catalogStore.loadCatalog()
})
</script>

<template>
  <v-container class="py-6" max-width="1280">
    <!-- Baner nagłówkowy sklepu -->
    <v-card class="pa-6 pa-md-8 mb-6 hero-banner" elevation="2">
      <div class="d-flex flex-column flex-md-row align-md-center justify-space-between ga-4">
        <div>
          <v-chip color="secondary" variant="flat" size="small" prepend-icon="mdi-dice-d20" class="mb-3">
            Sklep z grami planszowymi
          </v-chip>
          <h1 class="text-h4 font-weight-bold mb-2">Odkryj najlepsze gry planszowe</h1>
          <p class="text-body-1 opacity-90 mb-0">
            Wybierz kategorię, porównaj tytuły i znajdź idealną planszówkę na wieczór ze znajomymi lub rodziną.
          </p>
        </div>
        <div class="d-flex ga-4">
          <v-sheet rounded="lg" class="pa-3 text-center stat-box" min-width="110">
            <div class="text-h5 font-weight-bold">{{ catalogStore.games.length }}</div>
            <div class="text-caption">Gier w ofercie</div>
          </v-sheet>
          <v-sheet rounded="lg" class="pa-3 text-center stat-box" min-width="110">
            <div class="text-h5 font-weight-bold">{{ catalogStore.categories.length }}</div>
            <div class="text-caption">Kategorie</div>
          </v-sheet>
        </div>
      </div>
    </v-card>

    <!-- Menu kategorii produktów -->
    <div class="mb-5">
      <div class="d-flex align-center justify-space-between mb-2">
        <span class="text-subtitle-2 text-medium-emphasis text-uppercase font-weight-bold">
          Kategorie produktów
        </span>
        <v-btn
          size="small"
          variant="text"
          prepend-icon="mdi-refresh"
          :loading="catalogStore.loading"
          @click="catalogStore.loadCatalog(true)"
        >
          Odśwież katalog
        </v-btn>
      </div>

      <div class="d-flex flex-wrap ga-2">
        <v-chip
          :color="catalogStore.selectedCategory === '' ? 'primary' : undefined"
          :variant="catalogStore.selectedCategory === '' ? 'flat' : 'tonal'"
          prepend-icon="mdi-apps"
          size="large"
          @click="chooseCategory('')"
        >
          Wszystkie ({{ catalogStore.games.length }})
        </v-chip>

        <v-chip
          v-for="cat in catalogStore.categories"
          :key="cat.id"
          :color="
            catalogStore.selectedCategory.toLowerCase() === cat.name.toLowerCase()
              ? 'primary'
              : undefined
          "
          :variant="
            catalogStore.selectedCategory.toLowerCase() === cat.name.toLowerCase()
              ? 'flat'
              : 'tonal'
          "
          :prepend-icon="getCategoryVisual(cat.name).icon"
          size="large"
          @click="chooseCategory(cat.name)"
        >
          {{ cat.name }}
        </v-chip>
      </div>

      <v-expand-transition>
        <div
          v-if="catalogStore.selectedCategoryInfo?.description"
          class="text-body-2 text-medium-emphasis mt-2 pl-1"
        >
          <v-icon icon="mdi-information-outline" size="16" class="mr-1" />
          {{ catalogStore.selectedCategoryInfo.description }}
        </div>
      </v-expand-transition>
    </div>

    <!-- Pasek wyszukiwania i filtrowania -->
    <v-card class="pa-4 mb-6" variant="outlined">
      <v-row align="center" dense>
        <v-col cols="12" md="6">
          <v-text-field
            v-model="catalogStore.searchQuery"
            placeholder="Szukaj gry po tytule lub opisie..."
            prepend-inner-icon="mdi-magnify"
            clearable
            hide-details
          />
        </v-col>
        <v-col cols="12" sm="7" md="4" class="mt-2 mt-md-0">
          <v-select
            v-model="catalogStore.sortBy"
            :items="sortItems"
            item-title="title"
            item-value="value"
            label="Sortowanie"
            prepend-inner-icon="mdi-sort"
            hide-details
          />
        </v-col>
        <v-col cols="12" sm="5" md="2" class="d-flex justify-sm-end mt-2 mt-md-0">
          <v-switch
            v-model="catalogStore.onlyInStock"
            color="primary"
            label="Tylko dostępne"
            hide-details
            density="compact"
          />
        </v-col>
      </v-row>
    </v-card>

    <!-- Komunikat błędu połączenia gRPC-Web -->
    <v-alert
      v-if="catalogStore.error"
      type="error"
      variant="tonal"
      class="mb-6"
      title="Błąd ładowania katalogu"
    >
      <div class="mb-3">{{ catalogStore.error }}</div>
      <v-btn color="error" variant="flat" size="small" @click="catalogStore.loadCatalog(true)">
        Spróbuj ponownie
      </v-btn>
    </v-alert>

    <!-- Szkielet ładowania -->
    <v-row v-else-if="catalogStore.loading && !catalogStore.initialized">
      <v-col v-for="n in 6" :key="n" cols="12" sm="6" md="4">
        <v-skeleton-loader type="image, article, actions" class="rounded-xl border" />
      </v-col>
    </v-row>

    <!-- Pusty wynik wyszukiwania -->
    <v-card
      v-else-if="catalogStore.filteredGames.length === 0"
      class="pa-10 text-center"
      variant="tonal"
    >
      <v-icon icon="mdi-magnify-close" size="64" color="medium-emphasis" class="mb-3" />
      <h3 class="text-h6 font-weight-bold mb-1">Nie znaleziono pasujących gier</h3>
      <p class="text-body-2 text-medium-emphasis mb-4">
        Zmień kryteria wyszukiwania lub wyczyść aktywne filtry kategorii.
      </p>
      <v-btn
        color="primary"
        variant="flat"
        prepend-icon="mdi-filter-off-outline"
        @click="
          () => {
            catalogStore.resetFilters()
            chooseCategory('')
          }
        "
      >
        Wyczyść filtry
      </v-btn>
    </v-card>

    <!-- Siatka kart produktów -->
    <v-row v-else>
      <v-col
        v-for="game in catalogStore.filteredGames"
        :key="game.id"
        cols="12"
        sm="6"
        md="4"
        class="d-flex"
      >
        <v-card class="d-flex flex-column flex-grow-1 game-card" elevation="2" hover>
          <!-- Okładka produktu lub wizualizacja kategorii -->
          <div
            class="cursor-pointer position-relative"
            @click="openDetails(game)"
          >
            <div
              v-if="!game.imageUrl"
              class="d-flex align-center justify-center"
              :style="{
                background: getCategoryVisual(game.category).gradient,
                height: '165px',
              }"
            >
              <v-icon
                :icon="getCategoryVisual(game.category).icon"
                size="64"
                color="white"
                class="opacity-85"
              />
            </div>
            <v-img v-else :src="game.imageUrl" height="165" cover />

            <v-chip
              size="x-small"
              variant="flat"
              :color="game.stock <= 0 ? 'error' : game.stock <= 3 ? 'warning' : 'success'"
              class="position-absolute top-0 right-0 ma-3 font-weight-bold"
            >
              {{
                game.stock <= 0
                  ? 'Wyprzedane'
                  : game.stock <= 3
                    ? `Ostatnie ${game.stock} szt.`
                    : `Dostępne: ${game.stock} szt.`
              }}
            </v-chip>
          </div>

          <v-card-text class="flex-grow-1 d-flex flex-column pt-4">
            <div class="mb-2">
              <v-chip
                size="x-small"
                color="primary"
                variant="tonal"
                :prepend-icon="getCategoryVisual(game.category).icon"
              >
                {{ game.category }}
              </v-chip>
            </div>

            <h3
              class="text-h6 font-weight-bold mb-1 cursor-pointer"
              @click="openDetails(game)"
            >
              {{ game.title }}
            </h3>

            <p class="text-body-2 text-medium-emphasis desc-clamp mb-4">
              {{ game.description }}
            </p>

            <div class="mt-auto pt-2">
              <div class="d-flex align-center justify-space-between mb-3">
                <span class="text-h6 font-weight-bold text-primary">
                  {{ formatPrice(game.price) }}
                </span>

                <v-chip
                  v-if="cartStore.quantityInCart(game.id) > 0"
                  size="x-small"
                  color="secondary"
                  variant="tonal"
                  prepend-icon="mdi-cart-check"
                >
                  W koszyku: {{ cartStore.quantityInCart(game.id) }}
                </v-chip>
              </div>

              <div class="d-flex ga-2">
                <v-btn
                  variant="tonal"
                  color="primary"
                  size="small"
                  prepend-icon="mdi-eye-outline"
                  @click="openDetails(game)"
                >
                  Szczegóły
                </v-btn>

                <v-btn
                  variant="flat"
                  color="primary"
                  size="small"
                  class="flex-grow-1"
                  prepend-icon="mdi-cart-plus"
                  :disabled="game.stock <= 0 || cartStore.quantityInCart(game.id) >= game.stock"
                  :loading="cartStore.updatingItemId === game.id"
                  @click="cartStore.addGame(game)"
                >
                  {{ game.stock <= 0 ? 'Brak' : 'Do koszyka' }}
                </v-btn>
              </div>
            </div>
          </v-card-text>
        </v-card>
      </v-col>
    </v-row>

    <GameDetailsDialog
      v-model="detailsOpen"
      :game="activeGame"
      :category-description="activeGameCategoryDescription"
    />
  </v-container>
</template>

<style scoped>
.hero-banner {
  background: linear-gradient(125deg, #312e81 0%, #4f46e5 60%, #0d9488 100%);
  color: #ffffff;
}

.stat-box {
  background: rgba(255, 255, 255, 0.14);
  color: #ffffff;
  backdrop-filter: blur(6px);
}

.game-card {
  transition: transform 0.18s ease;
}

.game-card:hover {
  transform: translateY(-3px);
}

.cursor-pointer {
  cursor: pointer;
}

.desc-clamp {
  display: -webkit-box;
  -webkit-line-clamp: 2;
  -webkit-box-orient: vertical;
  overflow: hidden;
}
</style>
