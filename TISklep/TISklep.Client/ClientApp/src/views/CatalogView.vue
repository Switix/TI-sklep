<script setup lang="ts">
import { computed } from 'vue'
import { getCatalogClient } from '@/services/grpcClient'
import { getRuntimeConfig } from '@/services/runtimeConfig'

const config = computed(() => getRuntimeConfig())
const grpcReady = computed(() => Boolean(getCatalogClient()))
</script>

<template>
  <v-container class="py-8" max-width="1280">
    <v-card class="pa-8 mb-6" elevation="2">
      <div class="d-flex flex-column flex-md-row align-md-center justify-space-between ga-6">
        <div>
          <div class="d-flex flex-wrap ga-2 mb-3">
            <v-chip color="primary" variant="tonal" prepend-icon="mdi-dice-d20">
              Sklep z grami planszowymi
            </v-chip>
            <v-chip
              :color="grpcReady ? 'success' : 'warning'"
              variant="tonal"
              prepend-icon="mdi-lan-connect"
            >
              Klient gRPC-Web gotowy
            </v-chip>
          </div>
          <h1 class="text-h4 font-weight-bold mb-2">Witaj w TI-Sklep!</h1>
          <p class="text-body-1 text-medium-emphasis">
            Aplikacja Vue 3 + Vuetify 3 hostowana bezpośrednio przez ASP.NET Core (.NET 10) i
            połączona z serwisem gRPC-Web (<code>{{ config.grpcServiceUrl }}</code>).
          </p>
        </div>
        <v-icon icon="mdi-chess-knight" size="88" color="primary" class="opacity-70" />
      </div>
    </v-card>
  </v-container>
</template>
