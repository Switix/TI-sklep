<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import { getCatalogClient } from '@/services/grpcClient'
import { useAuthStore } from '@/stores/auth'
import { useCartStore } from '@/stores/cart'
import { useCatalogStore } from '@/stores/catalog'
import { useUiStore } from '@/stores/ui'
import { formatPrice, getCategoryVisual } from '@/utils/gameVisuals'

const authStore = useAuthStore()
const cartStore = useCartStore()
const catalogStore = useCatalogStore()
const uiStore = useUiStore()

const formValid = ref(false)
const loadingProfile = ref(false)
const submitting = ref(false)
const errorMessage = ref<string | null>(null)
const confirmedOrderId = ref<number | null>(null)
const confirmedTotal = ref<number>(0)

const shipping = reactive({
  recipientName: '',
  street: '',
  postalCode: '',
  city: '',
  phone: '',
})

const requiredRule = (v: string) => Boolean(v && v.trim().length > 0) || 'Pole jest wymagane.'
const postalRule = (v: string) =>
  /^\d{2}-\d{3}$/.test((v || '').trim()) || 'Podaj kod w formacie XX-XXX.'

async function prefillFromProfile() {
  loadingProfile.value = true
  try {
    const profile = await getCatalogClient().getUserProfile({})
    const fullName = `${profile.firstName} ${profile.lastName}`.trim()
    shipping.recipientName = fullName || authStore.fullName || profile.username || authStore.username
    shipping.street = profile.street || ''
    shipping.postalCode = profile.postalCode || ''
    shipping.city = profile.city || ''
    shipping.phone = profile.phone || ''
  } catch {
    shipping.recipientName = authStore.fullName || authStore.username
  } finally {
    loadingProfile.value = false
  }
}

async function submitOrder() {
  if (!formValid.value || cartStore.items.length === 0) {
    return
  }

  submitting.value = true
  errorMessage.value = null

  try {
    const orderTotalSnapshot = cartStore.totalPrice
    const response = await getCatalogClient().purchaseBoardGames({
      items: cartStore.items.map((item) => ({
        boardGameId: item.boardGameId,
        quantity: item.quantity,
      })),
      recipientName: shipping.recipientName.trim(),
      street: shipping.street.trim(),
      postalCode: shipping.postalCode.trim(),
      city: shipping.city.trim(),
      phone: shipping.phone.trim(),
    })

    if (!response.success) {
      errorMessage.value = response.message || 'Nie udało się złożyć zamówienia.'
      uiStore.notify(errorMessage.value, 'error')
      return
    }

    confirmedOrderId.value = response.orderId
    confirmedTotal.value = orderTotalSnapshot
    await cartStore.clearCart(true)
    void catalogStore.loadCatalog(true)
    uiStore.notify(`Zamówienie #${response.orderId} zostało złożone!`, 'success')
  } catch (err) {
    const details = err instanceof Error ? err.message : 'Błąd komunikacji z serwisem gRPC-Web'
    errorMessage.value = `Nie udało się sfinalizować zakupu: ${details}`
    uiStore.notify('Wystąpił błąd podczas składania zamówienia.', 'error')
  } finally {
    submitting.value = false
  }
}

onMounted(async () => {
  await Promise.all([catalogStore.loadCatalog(), cartStore.fetchCart(), prefillFromProfile()])
})
</script>

<template>
  <v-container class="py-8" max-width="1100">
    <!-- Ekran potwierdzenia po złożeniu zamówienia -->
    <v-card
      v-if="confirmedOrderId !== null"
      class="pa-10 text-center mx-auto"
      max-width="640"
      elevation="3"
    >
      <v-avatar color="success" variant="tonal" size="84" class="mb-4">
        <v-icon icon="mdi-check-decagram" size="48" />
      </v-avatar>

      <h1 class="text-h4 font-weight-bold mb-2">Dziękujemy za zamówienie!</h1>
      <p class="text-body-1 text-medium-emphasis mb-6">
        Twoje zamówienie <strong>#{{ confirmedOrderId }}</strong> na kwotę
        <strong>{{ formatPrice(confirmedTotal) }}</strong> zostało zapisane i przekazane do
        realizacji.
      </p>

      <div class="d-flex flex-wrap justify-center ga-3">
        <v-btn
          to="/zamowienia"
          color="primary"
          variant="flat"
          prepend-icon="mdi-receipt-text-clock-outline"
        >
          Zobacz historię zamówień
        </v-btn>
        <v-btn to="/" variant="tonal" color="primary" prepend-icon="mdi-storefront-outline">
          Wróć do sklepu
        </v-btn>
      </div>
    </v-card>

    <!-- Pusty koszyk -->
    <v-card
      v-else-if="!cartStore.loading && cartStore.items.length === 0"
      class="pa-10 text-center"
      variant="tonal"
    >
      <v-icon icon="mdi-cart-outline" size="64" color="primary" class="mb-3" />
      <h2 class="text-h6 font-weight-bold mb-2">Brak produktów do zamówienia</h2>
      <p class="text-body-2 text-medium-emphasis mb-5">
        Dodaj gry planszowe do koszyka przed przejściem do finalizacji zamówienia.
      </p>
      <v-btn to="/" color="primary" variant="flat" prepend-icon="mdi-arrow-left">
        Przejdź do katalogu
      </v-btn>
    </v-card>

    <!-- Formularz dostawy i podsumowanie -->
    <template v-else>
      <div class="mb-6">
        <v-btn
          to="/koszyk"
          variant="text"
          size="small"
          prepend-icon="mdi-arrow-left"
          class="mb-2 px-1"
        >
          Wróć do koszyka
        </v-btn>
        <h1 class="text-h4 font-weight-bold">Finalizacja zamówienia</h1>
        <p class="text-body-2 text-medium-emphasis">
          Sprawdź dane dostawy oraz zawartość zamówienia przed potwierdzeniem zakupu.
        </p>
      </div>

      <v-alert
        v-if="errorMessage"
        type="error"
        variant="tonal"
        class="mb-6"
        closable
        @click:close="errorMessage = null"
      >
        {{ errorMessage }}
      </v-alert>

      <v-form v-model="formValid" @submit.prevent="submitOrder">
        <v-row>
          <v-col cols="12" md="7">
            <v-card class="pa-6" elevation="1" :loading="loadingProfile">
              <div class="d-flex align-center ga-2 mb-4">
                <v-icon icon="mdi-truck-delivery-outline" color="primary" />
                <h2 class="text-h6 font-weight-bold">Dane odbiorcy i adres dostawy</h2>
              </div>

              <v-row dense>
                <v-col cols="12">
                  <v-text-field
                    v-model="shipping.recipientName"
                    label="Imię i nazwisko odbiorcy"
                    prepend-inner-icon="mdi-account-outline"
                    :rules="[requiredRule]"
                    required
                  />
                </v-col>

                <v-col cols="12">
                  <v-text-field
                    v-model="shipping.street"
                    label="Ulica i numer budynku / lokalu"
                    prepend-inner-icon="mdi-home-map-marker"
                    placeholder="np. ul. Planszowa 12/4"
                    :rules="[requiredRule]"
                    required
                  />
                </v-col>

                <v-col cols="12" sm="5">
                  <v-text-field
                    v-model="shipping.postalCode"
                    label="Kod pocztowy"
                    prepend-inner-icon="mdi-mailbox-outline"
                    placeholder="00-001"
                    :rules="[requiredRule, postalRule]"
                    required
                  />
                </v-col>

                <v-col cols="12" sm="7">
                  <v-text-field
                    v-model="shipping.city"
                    label="Miejscowość"
                    prepend-inner-icon="mdi-city-variant-outline"
                    :rules="[requiredRule]"
                    required
                  />
                </v-col>

                <v-col cols="12">
                  <v-text-field
                    v-model="shipping.phone"
                    label="Telefon kontaktowy dla kuriera (opcjonalnie)"
                    prepend-inner-icon="mdi-phone-outline"
                    placeholder="+48 500 600 700"
                  />
                </v-col>
              </v-row>
            </v-card>
          </v-col>

          <v-col cols="12" md="5">
            <v-card class="pa-6" elevation="2">
              <h2 class="text-h6 font-weight-bold mb-4">Podsumowanie zamówienia</h2>

              <v-list density="compact" class="py-0 mb-3 bg-transparent">
                <v-list-item
                  v-for="item in cartStore.items"
                  :key="item.boardGameId"
                  class="px-0 py-2"
                >
                  <template #prepend>
                    <v-avatar
                      v-if="!item.imageUrl"
                      rounded="md"
                      size="38"
                      class="mr-3"
                      :style="{ backgroundColor: getCategoryVisual(item.category).bgColor }"
                    >
                      <v-icon
                        :icon="getCategoryVisual(item.category).icon"
                        size="18"
                        color="white"
                      />
                    </v-avatar>
                    <v-avatar v-else rounded="md" size="38" class="mr-3">
                      <v-img :src="item.imageUrl" cover />
                    </v-avatar>
                  </template>

                  <v-list-item-title class="text-body-2 font-weight-medium">
                    {{ item.title }}
                  </v-list-item-title>
                  <v-list-item-subtitle class="text-caption">
                    {{ item.quantity }} &times; {{ formatPrice(item.unitPrice) }}
                  </v-list-item-subtitle>

                  <template #append>
                    <span class="text-body-2 font-weight-bold">
                      {{ formatPrice(item.lineTotal) }}
                    </span>
                  </template>
                </v-list-item>
              </v-list>

              <v-divider class="mb-3" />

              <div class="d-flex justify-space-between text-body-2 mb-1">
                <span class="text-medium-emphasis">Liczba sztuk:</span>
                <span>{{ cartStore.totalQuantity }} szt.</span>
              </div>
              <div class="d-flex justify-space-between text-body-2 mb-3">
                <span class="text-medium-emphasis">Dostawa kurierska:</span>
                <span class="text-success font-weight-medium">0,00 zł</span>
              </div>

              <v-divider class="mb-4" />

              <div class="d-flex justify-space-between align-center mb-6">
                <span class="text-subtitle-1 font-weight-bold">Do zapłaty:</span>
                <span class="text-h5 font-weight-bold text-primary">
                  {{ formatPrice(cartStore.totalPrice) }}
                </span>
              </div>

              <v-btn
                type="submit"
                color="success"
                variant="flat"
                size="large"
                block
                prepend-icon="mdi-check-circle-outline"
                :disabled="!formValid || cartStore.items.length === 0"
                :loading="submitting"
              >
                Złóż zamówienie
              </v-btn>
            </v-card>
          </v-col>
        </v-row>
      </v-form>
    </template>
  </v-container>
</template>
