<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import { getCatalogClient } from '@/services/grpcClient'
import { useAuthStore } from '@/stores/auth'
import { useUiStore } from '@/stores/ui'

const authStore = useAuthStore()
const uiStore = useUiStore()

const activeTab = ref<'profile' | 'password'>('profile')

// --- Formularz profilu ---
const loadingProfile = ref(false)
const savingProfile = ref(false)
const profileValid = ref(false)
const profileStatus = ref<{ type: 'success' | 'error'; text: string } | null>(null)

const profileForm = reactive({
  username: '',
  firstName: '',
  lastName: '',
  email: '',
  phone: '',
  street: '',
  postalCode: '',
  city: '',
})

const emailRules = [
  (v: string) => Boolean(v && v.trim()) || 'Adres e-mail jest wymagany.',
  (v: string) => /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test((v || '').trim()) || 'Podaj poprawny adres e-mail.',
]

const optionalPostalRules = [
  (v: string) =>
    !v || !v.trim() || /^\d{2}-\d{3}$/.test(v.trim()) || 'Kod pocztowy powinien mieć format XX-XXX.',
]

async function loadProfile() {
  loadingProfile.value = true
  profileStatus.value = null
  try {
    const data = await getCatalogClient().getUserProfile({})
    profileForm.username = data.username || authStore.username
    profileForm.firstName = data.firstName
    profileForm.lastName = data.lastName
    profileForm.email = data.email || authStore.email
    profileForm.phone = data.phone
    profileForm.street = data.street
    profileForm.postalCode = data.postalCode
    profileForm.city = data.city
  } catch (err) {
    const details = err instanceof Error ? err.message : 'Błąd połączenia'
    profileStatus.value = {
      type: 'error',
      text: `Nie udało się pobrać danych profilu (${details}).`,
    }
  } finally {
    loadingProfile.value = false
  }
}

async function saveProfile() {
  if (!profileValid.value) {
    return
  }

  savingProfile.value = true
  profileStatus.value = null

  try {
    const res = await getCatalogClient().updateUserProfile({
      firstName: profileForm.firstName.trim(),
      lastName: profileForm.lastName.trim(),
      email: profileForm.email.trim(),
      phone: profileForm.phone.trim(),
      street: profileForm.street.trim(),
      postalCode: profileForm.postalCode.trim(),
      city: profileForm.city.trim(),
    })

    if (!res.success) {
      profileStatus.value = {
        type: 'error',
        text: res.message || 'Nie udało się zapisać zmian profilu.',
      }
      uiStore.notify(profileStatus.value.text, 'error')
      return
    }

    const displayName = `${profileForm.firstName.trim()} ${profileForm.lastName.trim()}`.trim()
    authStore.refreshDisplayProfile(displayName, profileForm.email.trim())

    profileStatus.value = {
      type: 'success',
      text: res.message || 'Dane profilu zostały zaktualizowane.',
    }
    uiStore.notify('Zapisano zmiany w profilu użytkownika.', 'success')
  } catch (err) {
    const details = err instanceof Error ? err.message : 'Błąd komunikacji gRPC-Web'
    profileStatus.value = {
      type: 'error',
      text: `Wystąpił błąd podczas zapisu danych: ${details}`,
    }
    uiStore.notify('Nie udało się zaktualizować profilu.', 'error')
  } finally {
    savingProfile.value = false
  }
}

// --- Formularz zmiany hasła ---
const changingPassword = ref(false)
const passwordValid = ref(false)
const showCurrentPass = ref(false)
const showNewPass = ref(false)
const showConfirmPass = ref(false)
const passwordStatus = ref<{ type: 'success' | 'error'; text: string } | null>(null)

const passwordForm = reactive({
  currentPassword: '',
  newPassword: '',
  confirmPassword: '',
})

const currentPasswordRules = [
  (v: string) => Boolean(v && v.length > 0) || 'Podaj aktualne hasło.',
]

const newPasswordRules = [
  (v: string) => Boolean(v && v.length >= 6) || 'Nowe hasło musi mieć co najmniej 6 znaków.',
  (v: string) =>
    v !== passwordForm.currentPassword || 'Nowe hasło musi różnić się od obecnego.',
]

const confirmPasswordRules = [
  (v: string) => Boolean(v && v.length > 0) || 'Powtórz nowe hasło.',
  (v: string) => v === passwordForm.newPassword || 'Podane hasła nie są identyczne.',
]

async function submitPasswordChange() {
  if (!passwordValid.value) {
    return
  }

  changingPassword.value = true
  passwordStatus.value = null

  try {
    const res = await getCatalogClient().changeUserPassword({
      currentPassword: passwordForm.currentPassword,
      newPassword: passwordForm.newPassword,
    })

    if (!res.success) {
      passwordStatus.value = {
        type: 'error',
        text: res.message || 'Nie udało się zmienić hasła.',
      }
      uiStore.notify(passwordStatus.value.text, 'error')
      return
    }

    passwordForm.currentPassword = ''
    passwordForm.newPassword = ''
    passwordForm.confirmPassword = ''

    passwordStatus.value = {
      type: 'success',
      text: res.message || 'Hasło zostało zmienione.',
    }
    uiStore.notify('Hasło zostało pomyślnie zmienione!', 'success')
  } catch (err) {
    const details = err instanceof Error ? err.message : 'Błąd komunikacji gRPC-Web'
    passwordStatus.value = {
      type: 'error',
      text: `Nie udało się zmienić hasła: ${details}`,
    }
    uiStore.notify('Błąd podczas zmiany hasła.', 'error')
  } finally {
    changingPassword.value = false
  }
}

onMounted(() => {
  loadProfile()
})
</script>

<template>
  <v-container class="py-8" max-width="1050">
    <div class="mb-6">
      <h1 class="text-h4 font-weight-bold">Panel użytkownika</h1>
      <p class="text-body-2 text-medium-emphasis mb-0">
        Zarządzaj swoimi danymi osobowymi, domyślnym adresem dostawy oraz hasłem konta Keycloak.
      </p>
    </div>

    <v-row>
      <!-- Karta wizytówka użytkownika -->
      <v-col cols="12" md="4">
        <v-card class="pa-6 text-center" elevation="1">
          <v-avatar color="primary" size="80" class="mb-3">
            <span class="text-h5 font-weight-bold">{{ authStore.initials }}</span>
          </v-avatar>

          <h2 class="text-h6 font-weight-bold mb-1">
            {{ authStore.fullName || profileForm.username || authStore.username }}
          </h2>
          <div class="text-body-2 text-medium-emphasis mb-3">
            @{{ profileForm.username || authStore.username }}
          </div>

          <v-chip
            size="small"
            :color="authStore.isAdmin ? 'secondary' : 'primary'"
            variant="tonal"
            class="mb-5"
          >
            {{ authStore.isAdmin ? 'Administrator sklepu' : 'Konto klienta' }}
          </v-chip>

          <v-divider class="mb-4" />

          <v-btn
            to="/zamowienia"
            variant="tonal"
            color="primary"
            block
            prepend-icon="mdi-receipt-text-clock-outline"
          >
            Historia zamówień
          </v-btn>
        </v-card>
      </v-col>

      <!-- Zakładki edycji danych i zmiany hasła -->
      <v-col cols="12" md="8">
        <v-card elevation="2" :loading="loadingProfile">
          <v-tabs v-model="activeTab" color="primary" grow>
            <v-tab value="profile" prepend-icon="mdi-account-edit-outline">
              Dane i adres dostawy
            </v-tab>
            <v-tab value="password" prepend-icon="mdi-lock-reset">
              Zmiana hasła
            </v-tab>
          </v-tabs>

          <v-divider />

          <v-tabs-window v-model="activeTab">
            <!-- Zakładka 1: Dane osobowe i adres -->
            <v-tabs-window-item value="profile" class="pa-6">
              <v-alert
                v-if="profileStatus"
                :type="profileStatus.type"
                variant="tonal"
                class="mb-5"
                closable
                @click:close="profileStatus = null"
              >
                {{ profileStatus.text }}
              </v-alert>

              <v-form v-model="profileValid" @submit.prevent="saveProfile">
                <v-row dense>
                  <v-col cols="12" sm="6">
                    <v-text-field
                      :model-value="profileForm.username || authStore.username"
                      label="Login (Keycloak)"
                      prepend-inner-icon="mdi-badge-account-outline"
                      readonly
                      disabled
                    />
                  </v-col>

                  <v-col cols="12" sm="6">
                    <v-text-field
                      v-model="profileForm.email"
                      label="Adres e-mail"
                      type="email"
                      prepend-inner-icon="mdi-email-outline"
                      :rules="emailRules"
                      required
                    />
                  </v-col>

                  <v-col cols="12" sm="6">
                    <v-text-field
                      v-model="profileForm.firstName"
                      label="Imię"
                      prepend-inner-icon="mdi-account-outline"
                    />
                  </v-col>

                  <v-col cols="12" sm="6">
                    <v-text-field
                      v-model="profileForm.lastName"
                      label="Nazwisko"
                      prepend-inner-icon="mdi-account-outline"
                    />
                  </v-col>

                  <v-col cols="12">
                    <v-text-field
                      v-model="profileForm.phone"
                      label="Telefon kontaktowy"
                      prepend-inner-icon="mdi-phone-outline"
                      placeholder="+48 500 600 700"
                    />
                  </v-col>

                  <v-col cols="12">
                    <div class="text-subtitle-2 font-weight-bold text-medium-emphasis mb-2 mt-1">
                      Domyślny adres dostawy (podpowiadany przy zamówieniu)
                    </div>
                  </v-col>

                  <v-col cols="12">
                    <v-text-field
                      v-model="profileForm.street"
                      label="Ulica i numer budynku / lokalu"
                      prepend-inner-icon="mdi-home-map-marker"
                      placeholder="np. ul. Planszowa 12/4"
                    />
                  </v-col>

                  <v-col cols="12" sm="4">
                    <v-text-field
                      v-model="profileForm.postalCode"
                      label="Kod pocztowy"
                      prepend-inner-icon="mdi-mailbox-outline"
                      placeholder="00-001"
                      :rules="optionalPostalRules"
                    />
                  </v-col>

                  <v-col cols="12" sm="8">
                    <v-text-field
                      v-model="profileForm.city"
                      label="Miejscowość"
                      prepend-inner-icon="mdi-city-variant-outline"
                    />
                  </v-col>
                </v-row>

                <div class="d-flex justify-end mt-3">
                  <v-btn
                    type="submit"
                    color="primary"
                    variant="flat"
                    size="large"
                    prepend-icon="mdi-content-save-outline"
                    :disabled="!profileValid"
                    :loading="savingProfile"
                  >
                    Zapisz dane profilu
                  </v-btn>
                </div>
              </v-form>
            </v-tabs-window-item>

            <!-- Zakładka 2: Zmiana hasła w Keycloak -->
            <v-tabs-window-item value="password" class="pa-6">
              <v-alert
                v-if="passwordStatus"
                :type="passwordStatus.type"
                variant="tonal"
                class="mb-5"
                closable
                @click:close="passwordStatus = null"
              >
                {{ passwordStatus.text }}
              </v-alert>

              <p class="text-body-2 text-medium-emphasis mb-5">
                Zmiana hasła wymaga potwierdzenia obecnego hasła i jest wykonywana bezpośrednio na
                Twoim koncie w serwerze uwierzytelniania Keycloak.
              </p>

              <v-form v-model="passwordValid" @submit.prevent="submitPasswordChange">
                <v-text-field
                  v-model="passwordForm.currentPassword"
                  :type="showCurrentPass ? 'text' : 'password'"
                  label="Aktualne hasło"
                  prepend-inner-icon="mdi-lock-outline"
                  :append-inner-icon="showCurrentPass ? 'mdi-eye-off' : 'mdi-eye'"
                  :rules="currentPasswordRules"
                  class="mb-2"
                  @click:append-inner="showCurrentPass = !showCurrentPass"
                />

                <v-text-field
                  v-model="passwordForm.newPassword"
                  :type="showNewPass ? 'text' : 'password'"
                  label="Nowe hasło (min. 6 znaków)"
                  prepend-inner-icon="mdi-lock-plus-outline"
                  :append-inner-icon="showNewPass ? 'mdi-eye-off' : 'mdi-eye'"
                  :rules="newPasswordRules"
                  class="mb-2"
                  @click:append-inner="showNewPass = !showNewPass"
                />

                <v-text-field
                  v-model="passwordForm.confirmPassword"
                  :type="showConfirmPass ? 'text' : 'password'"
                  label="Powtórz nowe hasło"
                  prepend-inner-icon="mdi-lock-check-outline"
                  :append-inner-icon="showConfirmPass ? 'mdi-eye-off' : 'mdi-eye'"
                  :rules="confirmPasswordRules"
                  @click:append-inner="showConfirmPass = !showConfirmPass"
                />

                <div class="d-flex justify-end mt-4">
                  <v-btn
                    type="submit"
                    color="primary"
                    variant="flat"
                    size="large"
                    prepend-icon="mdi-key-change"
                    :disabled="!passwordValid"
                    :loading="changingPassword"
                  >
                    Zmień hasło
                  </v-btn>
                </div>
              </v-form>
            </v-tabs-window-item>
          </v-tabs-window>
        </v-card>
      </v-col>
    </v-row>
  </v-container>
</template>
