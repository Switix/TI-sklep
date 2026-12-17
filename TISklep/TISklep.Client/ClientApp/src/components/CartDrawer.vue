<script setup lang="ts">
import { useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { useCartStore } from '@/stores/cart'
import { formatPrice, getCategoryVisual } from '@/utils/gameVisuals'

const authStore = useAuthStore()
const cartStore = useCartStore()
const router = useRouter()

function goToCartPage() {
  cartStore.drawerOpen = false
  router.push('/koszyk')
}

function goToCheckout() {
  cartStore.drawerOpen = false
  if (!authStore.authenticated) {
    void authStore.login('/zamowienie')
    return
  }
  router.push('/zamowienie')
}
</script>

<template>
  <v-navigation-drawer
    v-model="cartStore.drawerOpen"
    location="right"
    temporary
    width="400"
  >
    <div class="d-flex flex-column fill-height">
      <div class="d-flex align-center justify-space-between pa-4 border-b">
        <div class="d-flex align-center ga-2">
          <v-icon icon="mdi-cart-outline" color="primary" />
          <span class="text-h6 font-weight-bold">Twój koszyk</span>
          <v-chip size="x-small" color="primary" variant="tonal">
            {{ cartStore.totalQuantity }} szt.
          </v-chip>
        </div>
        <v-btn icon="mdi-close" variant="text" size="small" @click="cartStore.drawerOpen = false" />
      </div>

      <div v-if="cartStore.items.length === 0" class="flex-grow-1 d-flex flex-column align-center justify-center pa-8 text-center">
        <v-avatar color="primary" variant="tonal" size="72" class="mb-4">
          <v-icon icon="mdi-cart-off" size="36" />
        </v-avatar>
        <div class="text-subtitle-1 font-weight-bold mb-1">Koszyk jest pusty</div>
        <p class="text-body-2 text-medium-emphasis mb-4">
          Dodaj wybrane gry planszowe z katalogu — koszyk zostanie zapisany w sesji serwera.
        </p>
        <v-btn
          color="primary"
          variant="flat"
          prepend-icon="mdi-storefront-outline"
          @click="
            () => {
              cartStore.drawerOpen = false
              router.push('/')
            }
          "
        >
          Przeglądaj gry
        </v-btn>
      </div>

      <div v-else class="flex-grow-1 overflow-y-auto pa-3">
        <v-card
          v-for="item in cartStore.items"
          :key="item.boardGameId"
          variant="outlined"
          class="mb-3 pa-3"
        >
          <div class="d-flex ga-3">
            <v-avatar
              v-if="!item.imageUrl"
              rounded="lg"
              size="54"
              :style="{ backgroundColor: getCategoryVisual(item.category).bgColor }"
            >
              <v-icon :icon="getCategoryVisual(item.category).icon" color="white" />
            </v-avatar>
            <v-avatar v-else rounded="lg" size="54">
              <v-img :src="item.imageUrl" cover />
            </v-avatar>

            <div class="flex-grow-1 min-w-0">
              <div class="d-flex align-start justify-space-between ga-1">
                <div class="text-subtitle-2 font-weight-bold text-truncate">
                  {{ item.title }}
                </div>
                <v-btn
                  icon="mdi-delete-outline"
                  variant="text"
                  color="error"
                  size="x-small"
                  :loading="cartStore.updatingItemId === item.boardGameId"
                  @click="cartStore.removeItem(item.boardGameId)"
                />
              </div>

              <div class="text-caption text-medium-emphasis mb-2">
                {{ formatPrice(item.unitPrice) }} / szt.
              </div>

              <div class="d-flex align-center justify-space-between">
                <div class="d-flex align-center ga-1">
                  <v-btn
                    icon="mdi-minus"
                    size="x-small"
                    variant="tonal"
                    :disabled="cartStore.updatingItemId === item.boardGameId"
                    @click="
                      cartStore.updateQuantity(item.boardGameId, item.quantity - 1, item.maxStock)
                    "
                  />
                  <span class="px-2 text-body-2 font-weight-bold">{{ item.quantity }}</span>
                  <v-btn
                    icon="mdi-plus"
                    size="x-small"
                    variant="tonal"
                    :disabled="
                      cartStore.updatingItemId === item.boardGameId ||
                      (item.maxStock > 0 && item.quantity >= item.maxStock)
                    "
                    @click="
                      cartStore.updateQuantity(item.boardGameId, item.quantity + 1, item.maxStock)
                    "
                  />
                </div>

                <span class="text-subtitle-2 font-weight-bold text-primary">
                  {{ formatPrice(item.lineTotal) }}
                </span>
              </div>
            </div>
          </div>
        </v-card>
      </div>

      <div v-if="cartStore.items.length > 0" class="pa-4 border-t">
        <div class="d-flex justify-space-between text-body-2 text-medium-emphasis mb-1">
          <span>Liczba sztuk:</span>
          <span>{{ cartStore.totalQuantity }}</span>
        </div>
        <div class="d-flex justify-space-between align-center mb-4">
          <span class="text-subtitle-1 font-weight-bold">Razem do zapłaty:</span>
          <span class="text-h6 font-weight-bold text-primary">
            {{ formatPrice(cartStore.totalPrice) }}
          </span>
        </div>

        <v-btn
          color="success"
          variant="flat"
          block
          size="large"
          prepend-icon="mdi-cash-register"
          class="mb-2"
          @click="goToCheckout"
        >
          {{ authStore.authenticated ? 'Przejdź do zamówienia' : 'Zaloguj się i zamów' }}
        </v-btn>

        <v-btn
          color="primary"
          variant="tonal"
          block
          prepend-icon="mdi-cart-arrow-right"
          class="mb-2"
          @click="goToCartPage"
        >
          Zobacz pełny koszyk
        </v-btn>

        <v-btn
          color="error"
          variant="text"
          block
          size="small"
          prepend-icon="mdi-trash-can-outline"
          :loading="cartStore.loading"
          @click="cartStore.clearCart()"
        >
          Wyczyść koszyk
        </v-btn>
      </div>
    </div>
  </v-navigation-drawer>
</template>
