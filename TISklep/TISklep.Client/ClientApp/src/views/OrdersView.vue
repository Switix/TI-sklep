<script setup lang="ts">
import { onMounted, ref } from 'vue'
import type { OrderDto } from '@/gen/catalog_pb'
import { getCatalogClient } from '@/services/grpcClient'
import { formatPrice } from '@/utils/gameVisuals'

const orders = ref<OrderDto[]>([])
const loading = ref(false)
const error = ref<string | null>(null)

const dateFormatter = new Intl.DateTimeFormat('pl-PL', {
  dateStyle: 'medium',
  timeStyle: 'short',
})

function formatDate(iso: string): string {
  const parsed = new Date(iso)
  return Number.isNaN(parsed.getTime()) ? iso : dateFormatter.format(parsed)
}

function countOrderItems(order: OrderDto): number {
  return order.items.reduce((acc, item) => acc + item.quantity, 0)
}

async function loadOrders() {
  loading.value = true
  error.value = null
  try {
    const response = await getCatalogClient().getMyOrders({})
    orders.value = response.orders
  } catch (err) {
    const details = err instanceof Error ? err.message : 'Błąd połączenia'
    error.value = `Nie udało się pobrać historii zamówień (${details}).`
  } finally {
    loading.value = false
  }
}

onMounted(() => {
  loadOrders()
})
</script>

<template>
  <v-container class="py-8" max-width="1050">
    <div class="d-flex flex-wrap align-center justify-space-between ga-3 mb-6">
      <div>
        <h1 class="text-h4 font-weight-bold">Moje zamówienia</h1>
        <p class="text-body-2 text-medium-emphasis mb-0">
          Historia Twoich zakupów złożonych w sklepie TI-Sklep.
        </p>
      </div>

      <v-btn
        variant="tonal"
        color="primary"
        prepend-icon="mdi-refresh"
        :loading="loading"
        @click="loadOrders"
      >
        Odśwież
      </v-btn>
    </div>

    <v-alert v-if="error" type="error" variant="tonal" class="mb-6">
      {{ error }}
    </v-alert>

    <div v-if="loading && orders.length === 0">
      <v-skeleton-loader
        v-for="n in 3"
        :key="n"
        type="list-item-two-line"
        class="mb-3 rounded-xl border"
      />
    </div>

    <v-card v-else-if="orders.length === 0" class="pa-12 text-center" variant="tonal">
      <v-icon icon="mdi-package-variant" size="72" color="primary" class="mb-4 opacity-75" />
      <h2 class="text-h6 font-weight-bold mb-2">Brak złożonych zamówień</h2>
      <p class="text-body-2 text-medium-emphasis mb-6">
        Nie złożyłeś jeszcze żadnego zamówienia. Sprawdź nasz katalog gier planszowych!
      </p>
      <v-btn to="/" color="primary" variant="flat" prepend-icon="mdi-storefront-outline">
        Przejdź do sklepu
      </v-btn>
    </v-card>

    <v-expansion-panels v-else variant="accordion">
      <v-expansion-panel
        v-for="(order, index) in orders"
        :key="order.id"
        :value="index"
        class="mb-3 rounded-xl overflow-hidden border"
        elevation="0"
      >
        <v-expansion-panel-title class="py-4">
          <div class="d-flex flex-wrap align-center justify-space-between w-100 pr-4 ga-3">
            <div class="d-flex align-center ga-3">
              <v-avatar color="primary" variant="tonal" size="40">
                <v-icon icon="mdi-package-variant-closed-check" />
              </v-avatar>
              <div>
                <div class="text-subtitle-1 font-weight-bold">
                  Zamówienie #{{ order.id }}
                </div>
                <div class="text-caption text-medium-emphasis">
                  {{ formatDate(order.createdAt) }}
                </div>
              </div>
            </div>

            <div class="d-flex align-center ga-3">
              <v-chip size="small" variant="tonal" color="primary">
                {{ countOrderItems(order) }} szt.
              </v-chip>
              <span class="text-subtitle-1 font-weight-bold text-primary">
                {{ formatPrice(order.totalPrice) }}
              </span>
            </div>
          </div>
        </v-expansion-panel-title>

        <v-expansion-panel-text>
          <div
            v-if="order.shippingSummary"
            class="d-flex align-center ga-2 text-body-2 text-medium-emphasis mb-4 pa-3 rounded-lg bg-surface-light"
          >
            <v-icon icon="mdi-truck-outline" size="18" color="primary" />
            <span><strong>Dostawa:</strong> {{ order.shippingSummary }}</span>
          </div>

          <v-table density="comfortable">
            <thead>
              <tr>
                <th class="text-left">Gra planszowa</th>
                <th class="text-center">Ilość</th>
                <th class="text-right">Cena jedn.</th>
                <th class="text-right">Wartość</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="item in order.items" :key="item.boardGameId">
                <td class="font-weight-medium">{{ item.boardGameTitle }}</td>
                <td class="text-center">{{ item.quantity }} szt.</td>
                <td class="text-right">{{ formatPrice(item.unitPrice) }}</td>
                <td class="text-right font-weight-bold">{{ formatPrice(item.lineTotal) }}</td>
              </tr>
            </tbody>
          </v-table>
        </v-expansion-panel-text>
      </v-expansion-panel>
    </v-expansion-panels>
  </v-container>
</template>
