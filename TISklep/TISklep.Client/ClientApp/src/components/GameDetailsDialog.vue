<script setup lang="ts">
import { computed } from 'vue'
import type { BoardGamesDto } from '@/gen/catalog_pb'
import { formatPrice, getCategoryVisual } from '@/utils/gameVisuals'

const props = defineProps<{
  modelValue: boolean
  game: BoardGamesDto | null
  categoryDescription?: string
}>()

const emit = defineEmits<{
  'update:modelValue': [value: boolean]
}>()

const visual = computed(() => getCategoryVisual(props.game?.category ?? ''))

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
        :style="{ background: visual.gradient, height: '210px' }"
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

      <v-card-actions class="pa-4 justify-end">
        <v-btn variant="text" @click="emit('update:modelValue', false)">Zamknij</v-btn>
      </v-card-actions>
    </v-card>
  </v-dialog>
</template>
