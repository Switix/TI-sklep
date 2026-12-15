import { ref } from 'vue'
import { defineStore } from 'pinia'
import type { BoardGamesDto } from '@/gen/catalog_pb'
import { useUiStore } from '@/stores/ui'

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

export interface CartResponse {
  items: CartItem[]
  totalQuantity: number
  totalPrice: number
}

export const useCartStore = defineStore('cart', () => {
  const items = ref<CartItem[]>([])
  const totalQuantity = ref<number>(0)
  const totalPrice = ref<number>(0)
  const drawerOpen = ref<boolean>(false)
  const loading = ref<boolean>(false)
  const updatingItemId = ref<number | null>(null)

  function applyCartResponse(data: CartResponse) {
    items.value = data.items ?? []
    totalQuantity.value = data.totalQuantity ?? 0
    totalPrice.value = data.totalPrice ?? 0
  }

  function quantityInCart(boardGameId: number): number {
    return items.value.find((i) => i.boardGameId === boardGameId)?.quantity ?? 0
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
        const data = (await response.json()) as CartResponse
        applyCartResponse(data)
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
          title: game.title,
          category: game.category,
          unitPrice: game.price,
          quantity,
          maxStock: game.stock,
          imageUrl: game.imageUrl,
        }),
      })

      if (!response.ok) {
        const msg = await parseErrorMessage(response, 'Nie udało się dodać produktu do koszyka.')
        uiStore.notify(msg, 'warning')
        return
      }

      const data = (await response.json()) as CartResponse
      applyCartResponse(data)
      uiStore.notify(`Dodano „${game.title}” do koszyka.`, 'success')
    } catch {
      uiStore.notify('Błąd połączenia z serwerem sesji koszyka.', 'error')
    } finally {
      updatingItemId.value = null
    }
  }

  async function updateQuantity(boardGameId: number, quantity: number, maxStock = 0) {
    const uiStore = useUiStore()
    updatingItemId.value = boardGameId
    try {
      const response = await fetch(`/api/cart/items/${boardGameId}`, {
        method: 'PUT',
        credentials: 'include',
        headers: {
          'Content-Type': 'application/json',
          Accept: 'application/json',
        },
        body: JSON.stringify({ quantity, maxStock }),
      })

      if (!response.ok) {
        const msg = await parseErrorMessage(response, 'Nie udało się zmienić ilości produktu.')
        uiStore.notify(msg, 'warning')
        return
      }

      const data = (await response.json()) as CartResponse
      applyCartResponse(data)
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
        const data = (await response.json()) as CartResponse
        applyCartResponse(data)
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
        const data = (await response.json()) as CartResponse
        applyCartResponse(data)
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
