<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import type { BoardGamesDto } from '@/gen/catalog_pb'
import { getCatalogClient } from '@/services/grpcClient'
import { useCatalogStore } from '@/stores/catalog'
import { useUiStore } from '@/stores/ui'
import { formatPrice, getCategoryVisual } from '@/utils/gameVisuals'

const catalogStore = useCatalogStore()
const uiStore = useUiStore()

const tableSearch = ref('')

// --- Statystyki ---
const totalUnitsInStock = computed(() =>
  catalogStore.games.reduce((sum, g) => sum + g.stock, 0),
)

const lowStockCount = computed(
  () => catalogStore.games.filter((g) => g.stock <= 3).length,
)

const filteredAdminGames = computed(() => {
  const q = tableSearch.value.trim().toLowerCase()
  if (!q) return catalogStore.games
  return catalogStore.games.filter(
    (g) =>
      g.title.toLowerCase().includes(q) ||
      g.category.toLowerCase().includes(q) ||
      String(g.id).includes(q),
  )
})

function gamesCountInCategory(categoryId: number): number {
  return catalogStore.games.filter((g) => g.categoryId === categoryId).length
}

// --- Dodawanie / Edycja gry ---
const gameDialogOpen = ref(false)
const gameFormValid = ref(false)
const savingGame = ref(false)
const quickRestockId = ref<number | null>(null)

const gameForm = reactive({
  id: 0,
  title: '',
  categoryId: null as number | null,
  price: 99.99,
  stock: 10,
  imageUrl: '',
  description: '',
})

const requiredTextRule = (v: string) =>
  Boolean(v && v.trim().length > 0) || 'Pole jest wymagane.'
const requiredCategoryRule = (v: number | null) =>
  (v !== null && v > 0) || 'Wybierz kategorię.'
const priceRule = (v: number) =>
  (!Number.isNaN(Number(v)) && Number(v) >= 0) || 'Cena musi być liczbą nieujemną.'
const stockRule = (v: number) =>
  (Number.isInteger(Number(v)) && Number(v) >= 0) || 'Stan musi być liczbą całkowitą >= 0.'

function openCreateGame() {
  gameForm.id = 0
  gameForm.title = ''
  gameForm.categoryId = catalogStore.categories[0]?.id ?? null
  gameForm.price = 129.99
  gameForm.stock = 10
  gameForm.imageUrl = ''
  gameForm.description = ''
  gameDialogOpen.value = true
}

function openEditGame(game: BoardGamesDto) {
  gameForm.id = game.id
  gameForm.title = game.title
  gameForm.categoryId =
    game.categoryId ||
    catalogStore.categories.find((c) => c.name === game.category)?.id ||
    null
  gameForm.price = Number(game.price.toFixed(2))
  gameForm.stock = game.stock
  gameForm.imageUrl = game.imageUrl
  gameForm.description = game.description
  gameDialogOpen.value = true
}

async function submitGameForm() {
  if (!gameFormValid.value || !gameForm.categoryId) {
    return
  }

  savingGame.value = true
  try {
    const res = await getCatalogClient().saveBoardGame({
      id: gameForm.id,
      title: gameForm.title.trim(),
      categoryId: gameForm.categoryId,
      price: Number(gameForm.price),
      stock: Number(gameForm.stock),
      imageUrl: gameForm.imageUrl.trim(),
      description: gameForm.description.trim(),
    })

    if (!res.success) {
      uiStore.notify(res.message || 'Nie udało się zapisać gry.', 'error')
      return
    }

    gameDialogOpen.value = false
    await catalogStore.loadCatalog(true)
    uiStore.notify(res.message || 'Zapisano grę planszową.', 'success')
  } catch (err) {
    const details = err instanceof Error ? err.message : 'Błąd połączenia gRPC-Web'
    uiStore.notify(`Błąd zapisu gry: ${details}`, 'error')
  } finally {
    savingGame.value = false
  }
}

async function quickAddStock(game: BoardGamesDto, delta = 5) {
  quickRestockId.value = game.id
  try {
    const categoryId =
      game.categoryId ||
      catalogStore.categories.find((c) => c.name === game.category)?.id ||
      0

    const res = await getCatalogClient().saveBoardGame({
      id: game.id,
      title: game.title,
      categoryId,
      price: game.price,
      stock: game.stock + delta,
      imageUrl: game.imageUrl,
      description: game.description,
    })

    if (res.success) {
      await catalogStore.loadCatalog(true)
      uiStore.notify(`Uzupełniono stan gry „${game.title}” (+${delta} szt.).`, 'success')
    } else {
      uiStore.notify(res.message || 'Nie udało się zmienić stanu magazynowego.', 'error')
    }
  } catch {
    uiStore.notify('Błąd podczas aktualizacji stanu magazynowego.', 'error')
  } finally {
    quickRestockId.value = null
  }
}

// --- Usuwanie gry ---
const deleteDialogOpen = ref(false)
const deletingGame = ref(false)
const gameToDelete = ref<BoardGamesDto | null>(null)

function confirmDeleteGame(game: BoardGamesDto) {
  gameToDelete.value = game
  deleteDialogOpen.value = true
}

async function executeDeleteGame() {
  if (!gameToDelete.value) return

  deletingGame.value = true
  try {
    const res = await getCatalogClient().deleteBoardGame({
      id: gameToDelete.value.id,
    })

    if (!res.success) {
      uiStore.notify(res.message || 'Nie można usunąć tej gry.', 'warning')
      deleteDialogOpen.value = false
      return
    }

    deleteDialogOpen.value = false
    await catalogStore.loadCatalog(true)
    uiStore.notify(res.message || 'Usunięto grę z katalogu.', 'success')
  } catch (err) {
    const details = err instanceof Error ? err.message : 'Błąd połączenia'
    uiStore.notify(`Nie udało się usunąć gry: ${details}`, 'error')
  } finally {
    deletingGame.value = false
  }
}

// --- Dodawanie kategorii ---
const categoryDialogOpen = ref(false)
const categoryFormValid = ref(false)
const savingCategory = ref(false)

const categoryForm = reactive({
  name: '',
  description: '',
})

function openCreateCategory() {
  categoryForm.name = ''
  categoryForm.description = ''
  categoryDialogOpen.value = true
}

async function submitCategoryForm() {
  if (!categoryFormValid.value) return

  savingCategory.value = true
  try {
    const res = await getCatalogClient().createCategory({
      name: categoryForm.name.trim(),
      description: categoryForm.description.trim(),
    })

    if (!res.success) {
      uiStore.notify(res.message || 'Nie udało się dodać kategorii.', 'error')
      return
    }

    categoryDialogOpen.value = false
    await catalogStore.loadCatalog(true)
    uiStore.notify(res.message || 'Dodano nową kategorię.', 'success')
  } catch (err) {
    const details = err instanceof Error ? err.message : 'Błąd połączenia'
    uiStore.notify(`Błąd dodawania kategorii: ${details}`, 'error')
  } finally {
    savingCategory.value = false
  }
}

onMounted(() => {
  catalogStore.loadCatalog(true)
})
</script>

<template>
  <v-container class="py-8" max-width="1280">
    <div class="d-flex flex-wrap align-center justify-space-between ga-3 mb-6">
      <div>
        <v-chip color="secondary" variant="tonal" size="small" prepend-icon="mdi-shield-crown-outline" class="mb-2">
          Rola Keycloak: Administrator
        </v-chip>
        <h1 class="text-h4 font-weight-bold">Panel administratora</h1>
        <p class="text-body-2 text-medium-emphasis mb-0">
          Zarządzaj katalogiem gier planszowych, kategoriami produktów oraz stanami magazynowymi.
        </p>
      </div>

      <div class="d-flex flex-wrap ga-2">
        <v-btn
          variant="tonal"
          color="primary"
          prepend-icon="mdi-shape-plus"
          @click="openCreateCategory"
        >
          Nowa kategoria
        </v-btn>
        <v-btn
          variant="flat"
          color="primary"
          prepend-icon="mdi-plus"
          @click="openCreateGame"
        >
          Dodaj grę planszową
        </v-btn>
      </div>
    </div>

    <!-- Karty podsumowania -->
    <v-row class="mb-6" dense>
      <v-col cols="6" md="3">
        <v-card class="pa-4" variant="outlined">
          <div class="text-caption text-medium-emphasis">Pozycji w katalogu</div>
          <div class="text-h5 font-weight-bold text-primary">{{ catalogStore.games.length }}</div>
        </v-card>
      </v-col>
      <v-col cols="6" md="3">
        <v-card class="pa-4" variant="outlined">
          <div class="text-caption text-medium-emphasis">Kategorie</div>
          <div class="text-h5 font-weight-bold">{{ catalogStore.categories.length }}</div>
        </v-card>
      </v-col>
      <v-col cols="6" md="3">
        <v-card class="pa-4" variant="outlined">
          <div class="text-caption text-medium-emphasis">Łącznie w magazynie</div>
          <div class="text-h5 font-weight-bold text-success">{{ totalUnitsInStock }} szt.</div>
        </v-card>
      </v-col>
      <v-col cols="6" md="3">
        <v-card class="pa-4" variant="outlined">
          <div class="text-caption text-medium-emphasis">Niski stan (&le; 3 szt.)</div>
          <div
            class="text-h5 font-weight-bold"
            :class="lowStockCount > 0 ? 'text-warning' : 'text-medium-emphasis'"
          >
            {{ lowStockCount }}
          </div>
        </v-card>
      </v-col>
    </v-row>

    <!-- Lista kategorii -->
    <v-card class="pa-5 mb-6" elevation="1">
      <div class="d-flex align-center justify-space-between mb-3">
        <h2 class="text-subtitle-1 font-weight-bold">Kategorie produktów</h2>
        <v-btn size="small" variant="text" color="primary" prepend-icon="mdi-plus" @click="openCreateCategory">
          Dodaj kategorię
        </v-btn>
      </div>
      <div class="d-flex flex-wrap ga-2">
        <v-chip
          v-for="cat in catalogStore.categories"
          :key="cat.id"
          color="primary"
          variant="tonal"
          :prepend-icon="getCategoryVisual(cat.name).icon"
        >
          {{ cat.name }} ({{ gamesCountInCategory(cat.id) }})
        </v-chip>
      </div>
    </v-card>

    <!-- Tabela gier planszowych -->
    <v-card elevation="2">
      <div class="d-flex flex-wrap align-center justify-space-between ga-3 pa-5 border-b">
        <h2 class="text-h6 font-weight-bold">Asortyment gier planszowych</h2>
        <div style="min-width: 280px">
          <v-text-field
            v-model="tableSearch"
            placeholder="Filtruj po nazwie lub kategorii..."
            prepend-inner-icon="mdi-magnify"
            density="compact"
            clearable
            hide-details
          />
        </div>
      </div>

      <v-table hover>
        <thead>
          <tr>
            <th class="text-left">ID</th>
            <th class="text-left">Gra planszowa</th>
            <th class="text-left">Kategoria</th>
            <th class="text-right">Cena</th>
            <th class="text-center">Stan magazynowy</th>
            <th class="text-right">Akcje</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="game in filteredAdminGames" :key="game.id">
            <td class="text-medium-emphasis">#{{ game.id }}</td>
            <td>
              <div class="d-flex align-center ga-3 py-2">
                <v-avatar
                  v-if="!game.imageUrl"
                  rounded="md"
                  size="38"
                  :style="{ backgroundColor: getCategoryVisual(game.category).bgColor }"
                >
                  <v-icon :icon="getCategoryVisual(game.category).icon" size="18" color="white" />
                </v-avatar>
                <v-avatar v-else rounded="md" size="38">
                  <v-img :src="game.imageUrl" cover />
                </v-avatar>
                <div>
                  <div class="font-weight-bold">{{ game.title }}</div>
                  <div class="text-caption text-medium-emphasis text-truncate" style="max-width: 340px">
                    {{ game.description }}
                  </div>
                </div>
              </div>
            </td>
            <td>
              <v-chip size="small" color="primary" variant="tonal">
                {{ game.category }}
              </v-chip>
            </td>
            <td class="text-right font-weight-bold">{{ formatPrice(game.price) }}</td>
            <td class="text-center">
              <div class="d-inline-flex align-center ga-2">
                <v-chip
                  size="small"
                  variant="flat"
                  :color="game.stock <= 0 ? 'error' : game.stock <= 3 ? 'warning' : 'success'"
                >
                  {{ game.stock }} szt.
                </v-chip>
                <v-btn
                  size="x-small"
                  variant="tonal"
                  color="success"
                  title="Szybka dostawa +5 szt."
                  :loading="quickRestockId === game.id"
                  @click="quickAddStock(game, 5)"
                >
                  +5
                </v-btn>
              </div>
            </td>
            <td class="text-right">
              <v-btn
                icon="mdi-pencil-outline"
                size="small"
                variant="text"
                color="primary"
                title="Edytuj grę"
                @click="openEditGame(game)"
              />
              <v-btn
                icon="mdi-delete-outline"
                size="small"
                variant="text"
                color="error"
                title="Usuń grę"
                @click="confirmDeleteGame(game)"
              />
            </td>
          </tr>
          <tr v-if="filteredAdminGames.length === 0">
            <td colspan="6" class="text-center py-8 text-medium-emphasis">
              Brak gier spełniających podane kryteria.
            </td>
          </tr>
        </tbody>
      </v-table>
    </v-card>

    <!-- Modal dodawania / edycji gry -->
    <v-dialog v-model="gameDialogOpen" max-width="620">
      <v-card>
        <v-card-title class="pa-5 font-weight-bold">
          {{ gameForm.id === 0 ? 'Dodaj nową grę planszową' : `Edytuj grę #${gameForm.id}` }}
        </v-card-title>
        <v-divider />

        <v-form v-model="gameFormValid" @submit.prevent="submitGameForm">
          <v-card-text class="pa-5">
            <v-row dense>
              <v-col cols="12">
                <v-text-field
                  v-model="gameForm.title"
                  label="Tytuł gry planszowej"
                  prepend-inner-icon="mdi-dice-multiple-outline"
                  :rules="[requiredTextRule]"
                  required
                />
              </v-col>

              <v-col cols="12" sm="6">
                <v-select
                  v-model="gameForm.categoryId"
                  :items="catalogStore.categories"
                  item-title="name"
                  item-value="id"
                  label="Kategoria"
                  prepend-inner-icon="mdi-shape-outline"
                  :rules="[requiredCategoryRule]"
                  required
                />
              </v-col>

              <v-col cols="6" sm="3">
                <v-text-field
                  v-model.number="gameForm.price"
                  label="Cena (PLN)"
                  type="number"
                  step="0.01"
                  min="0"
                  :rules="[priceRule]"
                  required
                />
              </v-col>

              <v-col cols="6" sm="3">
                <v-text-field
                  v-model.number="gameForm.stock"
                  label="Stan (szt.)"
                  type="number"
                  step="1"
                  min="0"
                  :rules="[stockRule]"
                  required
                />
              </v-col>

              <v-col cols="12">
                <v-text-field
                  v-model="gameForm.imageUrl"
                  label="Adres URL grafiki (opcjonalnie)"
                  prepend-inner-icon="mdi-image-outline"
                  placeholder="https://..."
                />
              </v-col>

              <v-col cols="12">
                <v-textarea
                  v-model="gameForm.description"
                  label="Opis gry"
                  rows="3"
                  auto-grow
                />
              </v-col>
            </v-row>
          </v-card-text>

          <v-divider />
          <v-card-actions class="pa-4 justify-end">
            <v-btn variant="text" @click="gameDialogOpen = false">Anuluj</v-btn>
            <v-btn
              type="submit"
              color="primary"
              variant="flat"
              prepend-icon="mdi-content-save-outline"
              :disabled="!gameFormValid"
              :loading="savingGame"
            >
              {{ gameForm.id === 0 ? 'Dodaj grę' : 'Zapisz zmiany' }}
            </v-btn>
          </v-card-actions>
        </v-form>
      </v-card>
    </v-dialog>

    <!-- Modal potwierdzenia usunięcia gry -->
    <v-dialog v-model="deleteDialogOpen" max-width="440">
      <v-card class="pa-2">
        <v-card-title class="font-weight-bold">Usuń grę z katalogu</v-card-title>
        <v-card-text>
          Czy na pewno chcesz usunąć grę
          <strong>{{ gameToDelete?.title }}</strong> z oferty sklepu?
        </v-card-text>
        <v-card-actions class="justify-end">
          <v-btn variant="text" @click="deleteDialogOpen = false">Anuluj</v-btn>
          <v-btn
            color="error"
            variant="flat"
            prepend-icon="mdi-delete-outline"
            :loading="deletingGame"
            @click="executeDeleteGame"
          >
            Usuń
          </v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Modal dodawania kategorii -->
    <v-dialog v-model="categoryDialogOpen" max-width="480">
      <v-card>
        <v-card-title class="pa-5 font-weight-bold">Nowa kategoria gier</v-card-title>
        <v-divider />
        <v-form v-model="categoryFormValid" @submit.prevent="submitCategoryForm">
          <v-card-text class="pa-5">
            <v-text-field
              v-model="categoryForm.name"
              label="Nazwa kategorii"
              prepend-inner-icon="mdi-tag-outline"
              :rules="[requiredTextRule]"
              class="mb-2"
              required
            />
            <v-textarea
              v-model="categoryForm.description"
              label="Krótki opis kategorii"
              rows="2"
              auto-grow
            />
          </v-card-text>
          <v-divider />
          <v-card-actions class="pa-4 justify-end">
            <v-btn variant="text" @click="categoryDialogOpen = false">Anuluj</v-btn>
            <v-btn
              type="submit"
              color="primary"
              variant="flat"
              prepend-icon="mdi-check"
              :disabled="!categoryFormValid"
              :loading="savingCategory"
            >
              Utwórz kategorię
            </v-btn>
          </v-card-actions>
        </v-form>
      </v-card>
    </v-dialog>
  </v-container>
</template>
