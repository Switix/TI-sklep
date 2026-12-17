<script setup lang="ts">
import { computed } from 'vue'
import type { BoardGamesDto } from '@/gen/catalog_pb'
import { useCartStore } from '@/stores/cart'
import { formatPrice, getCategoryVisual } from '@/utils/gameVisuals'

const props = defineProps<{
  modelValue: boolean
  game: BoardGamesDto | null
  categoryDescription?: string
}>()

const emit = defineEmits<{
  'update:modelValue': [value: boolean]
}>()

const cartStore = useCartStore()
const visual = computed(() => getCategoryVisual(props.game?.category ?? ''))

const inCartQty = computed(() =>
  props.game ? cartStore.quantityInCart(props.game.id) : 0,
)

const canAddMore = computed(() => {
  if (!props.game || props.game.stock <= 0) return false
  return inCartQty.value < props.game.stock
})

const stockChip = computed(() => {
  const stock = props.game?.stock ?? 0
  if (stock <= 0) {
    return { text: 'Brak w magazynie', color: 'error', icon: 'mdi-close-circle-outline' }
  }
  if (stock <= 3) {
    return { text: `Ostatnie ${stock} szt.!`, color: 'warning', icon: 'mdi-alert-circle-outline' }
  }
  return { text: `W magazynie: ${stock} szt.`, color: 'success', icon: 'mdi-check-circle-outline' }
})
</script>

<template>
  <v-dialog
    :model-value="modelValue"
    max-width="640"
    @update:model-value="emit('update:modelValue', $event)"
  >
    <v-card v-if="game" class="overflow-hidden">
      <div
        v-if="!game.imageUrl"
        class="d-flex align-center justify-center position-relative"
        :style="{ backgroundColor: visual.bgColor, height: '210px' }"
      >
        <v-icon :icon="visual.icon" size="84" color="white" class="opacity-85" />
        <v-btn
          icon="mdi-close"
          variant="tonal"
          color="white"
          size="small"
          class="position-absolute top-0 right-0 ma-3"
          @click="emit('update:modelValue', false)"
        />
      </div>
      <v-img v-else :src="game.imageUrl" height="240" cover class="position-relative">
        <v-btn
          icon="mdi-close"
          variant="flat"
          size="small"
          class="position-absolute top-0 right-0 ma-3"
          @click="emit('update:modelValue', false)"
        />
      </v-img>

      <v-card-text class="pa-6">
        <div class="d-flex flex-wrap align-center justify-space-between ga-2 mb-3">
          <v-chip :prepend-icon="visual.icon" color="primary" variant="tonal" size="small">
            {{ game.category }}
          </v-chip>
          <v-chip
            :color="stockChip.color"
            :prepend-icon="stockChip.icon"
            variant="tonal"
            size="small"
          >
            {{ stockChip.text }}
          </v-chip>
        </div>

        <h2 class="text-h5 font-weight-bold mb-2">{{ game.title }}</h2>
        <div class="text-h5 font-weight-bold text-primary mb-4">
          {{ formatPrice(game.price) }}
        </div>

        <p class="text-body-1 text-medium-emphasis mb-4">
          {{ game.description || 'Brak dodatkowego opisu dla tej gry planszowej.' }}
        </p>

        <v-alert
          v-if="categoryDescription"
          variant="tonal"
          color="info"
          density="compact"
          icon="mdi-tag-text-outline"
        >
          <strong>Kategoria {{ game.category }}:</strong> {{ categoryDescription }}
        </v-alert>
      </v-card-text>

      <v-divider />

      <v-card-actions class="pa-4 justify-space-between">
        <span v-if="inCartQty > 0" class="text-caption text-medium-emphasis pl-2">
          W Twoim koszyku: <strong>{{ inCartQty }} szt.</strong>
        </span>
        <v-spacer v-else />

        <div class="d-flex ga-2">
          <v-btn variant="text" @click="emit('update:modelValue', false)">Zamknij</v-btn>
          <v-btn
            color="primary"
            variant="flat"
            prepend-icon="mdi-cart-plus"
            :disabled="!canAddMore"
            :loading="cartStore.updatingItemId === game.id"
            @click="cartStore.addGame(game)"
          >
            {{ game.stock <= 0 ? 'Niedostępna' : 'Dodaj do koszyka' }}
          </v-btn>
        </div>
      </v-card-actions>
    </v-card>
  </v-dialog>
</template>
