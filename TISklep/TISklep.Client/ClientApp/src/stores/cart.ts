import { computed, ref } from 'vue'
import { defineStore } from 'pinia'
import type { BoardGamesDto } from '@/gen/catalog_pb'
import { useCatalogStore } from '@/stores/catalog'
import { useUiStore } from '@/stores/ui'

export interface CartSessionItem {
  boardGameId: number
  quantity: number
}

export interface CartSessionResponse {
  items: CartSessionItem[]
  totalQuantity: number
}

export interface CartItem {
  boardGameId: number
  title: string
  category: string
  unitPrice: number
  quantity: number
  maxStock: number
  imageUrl: string
  lineTotal: number
}

export const useCartStore = defineStore('cart', () => {
  const catalogStore = useCatalogStore()

  const sessionItems = ref<CartSessionItem[]>([])
  const drawerOpen = ref<boolean>(false)
  const loading = ref<boolean>(false)
  const updatingItemId = ref<number | null>(null)

  const items = computed<CartItem[]>(() =>
    sessionItems.value.map((entry) => {
      const game = catalogStore.games.find((g) => g.id === entry.boardGameId)
      const unitPrice = game?.price ?? 0
      return {
        boardGameId: entry.boardGameId,
        title: game?.title ?? `Gra #${entry.boardGameId}`,
        category: game?.category ?? '',
        unitPrice,
        quantity: entry.quantity,
        maxStock: game?.stock ?? 0,
        imageUrl: game?.imageUrl ?? '',
        lineTotal: unitPrice * entry.quantity,
      }
    }),
  )

  const totalQuantity = computed(() =>
    sessionItems.value.reduce((sum, item) => sum + item.quantity, 0),
  )

  const totalPrice = computed(() =>
    items.value.reduce((sum, item) => sum + item.lineTotal, 0),
  )

  function applySessionResponse(data: CartSessionResponse) {
    sessionItems.value = data.items ?? []
  }

  function quantityInCart(boardGameId: number): number {
    return sessionItems.value.find((i) => i.boardGameId === boardGameId)?.quantity ?? 0
  }

  async function parseErrorMessage(response: Response, fallback: string): Promise<string> {
    try {
      const body = (await response.json()) as { message?: string }
      return body.message || fallback
    } catch {
      return fallback
    }
  }

  async function fetchCart() {
    loading.value = true
    try {
      const response = await fetch('/api/cart', {
        credentials: 'include',
        headers: { Accept: 'application/json' },
      })
      if (response.ok) {
        const data = (await response.json()) as CartSessionResponse
        applySessionResponse(data)
      }
    } catch {
      // Sesja zostanie zainicjowana przy kolejnej interakcji
    } finally {
      loading.value = false
    }
  }

  async function addGame(game: BoardGamesDto, quantity = 1) {
    const uiStore = useUiStore()
    if (game.stock <= 0) {
      uiStore.notify('Ten produkt jest obecnie niedostępny.', 'warning')
      return
    }

    const currentQty = quantityInCart(game.id)
    if (currentQty + quantity > game.stock) {
      uiStore.notify(`Osiągnięto limit dostępności w magazynie (${game.stock} szt.).`, 'warning')
      return
    }

    updatingItemId.value = game.id
    try {
      const response = await fetch('/api/cart/items', {
        method: 'POST',
        credentials: 'include',
        headers: {
          'Content-Type': 'application/json',
          Accept: 'application/json',
        },
        body: JSON.stringify({
          boardGameId: game.id,
          quantity,
        }),
      })

      if (!response.ok) {
        const msg = await parseErrorMessage(response, 'Nie udało się dodać produktu do koszyka.')
        uiStore.notify(msg, 'warning')
        return
      }

      const data = (await response.json()) as CartSessionResponse
      applySessionResponse(data)
      uiStore.notify(`Dodano „${game.title}” do koszyka.`, 'success')
    } catch {
      uiStore.notify('Błąd połączenia z serwerem sesji koszyka.', 'error')
    } finally {
      updatingItemId.value = null
    }
  }

  async function updateQuantity(boardGameId: number, quantity: number) {
    const uiStore = useUiStore()
    const liveGame = catalogStore.games.find((g) => g.id === boardGameId)

    if (quantity > 0 && liveGame && quantity > liveGame.stock) {
      uiStore.notify(`Dostępne w magazynie maksymalnie ${liveGame.stock} szt.`, 'warning')
      return
    }

    updatingItemId.value = boardGameId
    try {
      const response = await fetch(`/api/cart/items/${boardGameId}`, {
        method: 'PUT',
        credentials: 'include',
        headers: {
          'Content-Type': 'application/json',
          Accept: 'application/json',
        },
        body: JSON.stringify({ quantity }),
      })

      if (!response.ok) {
        const msg = await parseErrorMessage(response, 'Nie udało się zmienić ilości produktu.')
        uiStore.notify(msg, 'warning')
        return
      }

      const data = (await response.json()) as CartSessionResponse
      applySessionResponse(data)
    } catch {
      uiStore.notify('Błąd połączenia podczas aktualizacji koszyka.', 'error')
    } finally {
      updatingItemId.value = null
    }
  }

  async function removeItem(boardGameId: number) {
    const uiStore = useUiStore()
    updatingItemId.value = boardGameId
    try {
      const response = await fetch(`/api/cart/items/${boardGameId}`, {
        method: 'DELETE',
        credentials: 'include',
        headers: { Accept: 'application/json' },
      })

      if (response.ok) {
        const data = (await response.json()) as CartSessionResponse
        applySessionResponse(data)
        uiStore.notify('Usunięto pozycję z koszyka.', 'info')
      }
    } catch {
      uiStore.notify('Błąd podczas usuwania pozycji z koszyka.', 'error')
    } finally {
      updatingItemId.value = null
    }
  }

  async function clearCart(silent = false) {
    const uiStore = useUiStore()
    loading.value = true
    try {
      const response = await fetch('/api/cart', {
        method: 'DELETE',
        credentials: 'include',
        headers: { Accept: 'application/json' },
      })

      if (response.ok) {
        const data = (await response.json()) as CartSessionResponse
        applySessionResponse(data)
        if (!silent) {
          uiStore.notify('Wyczyszczono koszyk.', 'info')
        }
      }
    } catch {
      if (!silent) {
        uiStore.notify('Nie udało się wyczyścić koszyka.', 'error')
      }
    } finally {
      loading.value = false
    }
  }

  return {
    items,
    totalQuantity,
    totalPrice,
    drawerOpen,
    loading,
    updatingItemId,
    quantityInCart,
    fetchCart,
    addGame,
    updateQuantity,
    removeItem,
    clearCart,
  }
})
