<script setup lang="ts">
import { useAuthStore } from '@/stores/auth'
import { useCartStore } from '@/stores/cart'
import { formatPrice, getCategoryVisual } from '@/utils/gameVisuals'

const authStore = useAuthStore()
const cartStore = useCartStore()
</script>

<template>
  <v-container class="py-8" max-width="1100">
    <div class="d-flex flex-wrap align-center justify-space-between ga-3 mb-6">
      <div>
        <h1 class="text-h4 font-weight-bold">Koszyk zakupowy</h1>
        <p class="text-body-2 text-medium-emphasis mb-0">
          Zawartość koszyka jest przechowywana po stronie serwera w sesji ASP.NET Core.
        </p>
      </div>

      <v-btn
        v-if="cartStore.items.length > 0"
        color="error"
        variant="tonal"
        prepend-icon="mdi-trash-can-outline"
        :loading="cartStore.loading"
        @click="cartStore.clearCart()"
      >
        Wyczyść koszyk
      </v-btn>
    </div>

    <v-card v-if="cartStore.items.length === 0" class="pa-12 text-center" variant="tonal">
      <v-icon icon="mdi-cart-outline" size="72" color="primary" class="mb-4 opacity-75" />
      <h2 class="text-h6 font-weight-bold mb-2">Twój koszyk jest pusty</h2>
      <p class="text-body-2 text-medium-emphasis mb-6">
        Wróć do katalogu i wybierz planszówki, które chcesz zamówić.
      </p>
      <v-btn to="/" color="primary" variant="flat" prepend-icon="mdi-arrow-left">
        Wróć do katalogu gier
      </v-btn>
    </v-card>

    <v-row v-else>
      <v-col cols="12" md="8">
        <v-card elevation="1">
          <v-list lines="two" class="py-0">
            <template v-for="(item, idx) in cartStore.items" :key="item.boardGameId">
              <v-divider v-if="idx > 0" />
              <v-list-item class="py-4 px-4">
                <template #prepend>
                  <v-avatar
                    v-if="!item.imageUrl"
                    rounded="lg"
                    size="64"
                    class="mr-4"
                    :style="{ background: getCategoryVisual(item.category).gradient }"
                  >
                    <v-icon :icon="getCategoryVisual(item.category).icon" size="30" color="white" />
                  </v-avatar>
                  <v-avatar v-else rounded="lg" size="64" class="mr-4">
                    <v-img :src="item.imageUrl" cover />
                  </v-avatar>
                </template>

                <v-list-item-title class="text-subtitle-1 font-weight-bold mb-1">
                  {{ item.title }}
                </v-list-item-title>
                <v-list-item-subtitle>
                  <v-chip size="x-small" color="primary" variant="tonal" class="mr-2">
                    {{ item.category || 'Gra planszowa' }}
                  </v-chip>
                  <span>Cena jedn.: {{ formatPrice(item.unitPrice) }}</span>
                </v-list-item-subtitle>

                <template #append>
                  <div class="d-flex align-center ga-3">
                    <div class="d-flex align-center ga-1">
                      <v-btn
                        icon="mdi-minus"
                        size="small"
                        variant="tonal"
                        :disabled="cartStore.updatingItemId === item.boardGameId"
                        @click="
                          cartStore.updateQuantity(
                            item.boardGameId,
                            item.quantity - 1,
                            item.maxStock,
                          )
                        "
                      />
                      <span class="px-3 text-body-1 font-weight-bold">{{ item.quantity }}</span>
                      <v-btn
                        icon="mdi-plus"
                        size="small"
                        variant="tonal"
                        :disabled="
                          cartStore.updatingItemId === item.boardGameId ||
                          (item.maxStock > 0 && item.quantity >= item.maxStock)
                        "
                        @click="
                          cartStore.updateQuantity(
                            item.boardGameId,
                            item.quantity + 1,
                            item.maxStock,
                          )
                        "
                      />
                    </div>

                    <div class="text-right" style="min-width: 96px">
                      <div class="text-subtitle-1 font-weight-bold text-primary">
                        {{ formatPrice(item.lineTotal) }}
                      </div>
                      <div v-if="item.maxStock > 0" class="text-caption text-medium-emphasis">
                        maks. {{ item.maxStock }} szt.
                      </div>
                    </div>

                    <v-btn
                      icon="mdi-delete-outline"
                      variant="text"
                      color="error"
                      :loading="cartStore.updatingItemId === item.boardGameId"
                      @click="cartStore.removeItem(item.boardGameId)"
                    />
                  </div>
                </template>
              </v-list-item>
            </template>
          </v-list>
        </v-card>
      </v-col>

      <v-col cols="12" md="4">
        <v-card class="pa-6" elevation="2">
          <h3 class="text-h6 font-weight-bold mb-4">Podsumowanie</h3>

          <div class="d-flex justify-space-between text-body-2 mb-2">
            <span class="text-medium-emphasis">Pozycji w koszyku:</span>
            <span>{{ cartStore.items.length }}</span>
          </div>
          <div class="d-flex justify-space-between text-body-2 mb-4">
            <span class="text-medium-emphasis">Łączna liczba sztuk:</span>
            <span>{{ cartStore.totalQuantity }} szt.</span>
          </div>

          <v-divider class="mb-4" />

          <div class="d-flex justify-space-between align-center mb-5">
            <span class="text-subtitle-1 font-weight-bold">Kwota łączna:</span>
            <span class="text-h5 font-weight-bold text-primary">
              {{ formatPrice(cartStore.totalPrice) }}
            </span>
          </div>

          <v-alert
            v-if="!authStore.authenticated"
            type="info"
            variant="tonal"
            density="compact"
            class="mb-4 text-body-2"
          >
            Zaloguj się kontem sklepu, aby złożyć zamówienie.
          </v-alert>

          <v-btn
            v-if="authStore.authenticated"
            to="/zamowienie"
            color="success"
            variant="flat"
            size="large"
            block
            prepend-icon="mdi-cash-register"
            class="mb-2"
          >
            Przejdź do składania zamówienia
          </v-btn>

          <v-btn
            v-else
            color="primary"
            variant="flat"
            size="large"
            block
            prepend-icon="mdi-login"
            class="mb-2"
            @click="authStore.login('/zamowienie')"
          >
            Zaloguj się, aby zamówić
          </v-btn>

          <v-btn
            to="/"
            variant="tonal"
            color="primary"
            block
            prepend-icon="mdi-arrow-left"
          >
            Kontynuuj zakupy
          </v-btn>
        </v-card>
      </v-col>
    </v-row>
  </v-container>
</template>
