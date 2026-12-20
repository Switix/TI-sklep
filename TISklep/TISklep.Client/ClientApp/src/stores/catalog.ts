import { computed, ref } from 'vue'
import { defineStore } from 'pinia'
import type { BoardGamesDto, CategoryDto } from '@/gen/catalog_pb'
import { getCatalogClient } from '@/services/grpcClient'

export type SortOption =
  | 'title-asc'
  | 'price-asc'
  | 'price-desc'
  | 'category-asc'
  | 'category-desc'

export const useCatalogStore = defineStore('catalog', () => {
  const categories = ref<CategoryDto[]>([])
  const games = ref<BoardGamesDto[]>([])
  const selectedCategory = ref<string>('')
  const searchQuery = ref<string>('')
  const sortBy = ref<SortOption>('title-asc')
  const onlyInStock = ref<boolean>(false)
  const loading = ref<boolean>(false)
  const error = ref<string | null>(null)
  const initialized = ref<boolean>(false)

  const selectedCategoryInfo = computed(() =>
    categories.value.find(
      (c) => c.name.toLowerCase() === selectedCategory.value.trim().toLowerCase(),
    ),
  )

  const filteredGames = computed(() => {
    const query = searchQuery.value.trim().toLowerCase()
    const categoryFilter = selectedCategory.value.trim().toLowerCase()

    const result = games.value.filter((game) => {
      if (categoryFilter && game.category.toLowerCase() !== categoryFilter) {
        return false
      }
      if (onlyInStock.value && game.stock <= 0) {
        return false
      }
      if (query) {
        const matchesTitle = game.title.toLowerCase().includes(query)
        const matchesDesc = game.description.toLowerCase().includes(query)
        const matchesCat = game.category.toLowerCase().includes(query)
        if (!matchesTitle && !matchesDesc && !matchesCat) {
          return false
        }
      }
      return true
    })

    return [...result].sort((a, b) => {
      switch (sortBy.value) {
        case 'price-asc':
          return a.price - b.price
        case 'price-desc':
          return b.price - a.price
        case 'category-asc':
          return a.category.localeCompare(b.category, 'pl') || a.title.localeCompare(b.title, 'pl')
        case 'category-desc':
          return b.category.localeCompare(a.category, 'pl') || a.title.localeCompare(b.title, 'pl')
        case 'title-asc':
        default:
          return a.title.localeCompare(b.title, 'pl')
      }
    })
  })

  async function loadCatalog(force = false) {
    if (loading.value || (initialized.value && !force)) {
      return
    }

    loading.value = true
    error.value = null

    const maxAttempts = 3
    let lastError: unknown = null

    try {
      const client = getCatalogClient()
      for (let attempt = 1; attempt <= maxAttempts; attempt++) {
        try {
          const [categoriesRes, gamesRes] = await Promise.all([
            client.getCategories({}),
            client.getBoardGames({ category: '', sortByCategoryAsc: true }),
          ])

          categories.value = categoriesRes.categories
          games.value = gamesRes.boardGames
          initialized.value = true
          return
        } catch (err) {
          lastError = err
          if (attempt < maxAttempts) {
            await new Promise((resolve) => window.setTimeout(resolve, 2500))
          }
        }
      }

      const details = lastError instanceof Error ? lastError.message : 'Nieznany błąd połączenia'
      error.value = `Nie udało się pobrać katalogu z serwisu gRPC-Web (${details}). Jeśli serwis uruchamia się po uśpieniu, odczekaj chwilę i kliknij „Spróbuj ponownie”.`
    } finally {
      loading.value = false
    }
  }

  function selectCategory(categoryName: string) {
    selectedCategory.value = categoryName
  }

  function resetFilters() {
    selectedCategory.value = ''
    searchQuery.value = ''
    sortBy.value = 'title-asc'
    onlyInStock.value = false
  }

  return {
    categories,
    games,
    selectedCategory,
    selectedCategoryInfo,
    searchQuery,
    sortBy,
    onlyInStock,
    loading,
    error,
    initialized,
    filteredGames,
    loadCatalog,
    selectCategory,
    resetFilters,
  }
})
