import { computed, ref } from 'vue'
import { defineStore } from 'pinia'
import Keycloak, { type KeycloakTokenParsed } from 'keycloak-js'
import { setAuthTokenGetter } from '@/services/grpcClient'
import { getRuntimeConfig } from '@/services/runtimeConfig'
import { useUiStore } from '@/stores/ui'

interface ExtendedTokenParsed extends KeycloakTokenParsed {
  preferred_username?: string
  email?: string
  given_name?: string
  family_name?: string
  name?: string
}

export const useAuthStore = defineStore('auth', () => {
  const initialized = ref(false)
  const authenticated = ref(false)
  const keycloakReady = ref(false)
  const username = ref('')
  const fullName = ref('')
  const email = ref('')
  const roles = ref<string[]>([])

  let keycloak: Keycloak | null = null
  let initPromise: Promise<void> | null = null
  let refreshTimer: number | null = null

  const isAdmin = computed(() => roles.value.includes('Administrator'))

  const initials = computed(() => {
    const source = fullName.value || username.value || 'U'
    const parts = source.trim().split(/\s+/).filter(Boolean)
    if (parts.length >= 2) {
      return `${parts[0][0]}${parts[1][0]}`.toUpperCase()
    }
    return source.slice(0, 2).toUpperCase()
  })

  function syncFromToken() {
    if (!keycloak || !keycloak.authenticated || !keycloak.tokenParsed) {
      authenticated.value = false
      username.value = ''
      fullName.value = ''
      email.value = ''
      roles.value = []
      return
    }

    const parsed = keycloak.tokenParsed as ExtendedTokenParsed
    authenticated.value = true
    username.value = parsed.preferred_username ?? ''
    const composedName = `${parsed.given_name ?? ''} ${parsed.family_name ?? ''}`.trim()
    fullName.value = parsed.name || composedName || username.value
    email.value = parsed.email ?? ''
    roles.value = parsed.realm_access?.roles ?? []
  }

  function startRefreshLoop() {
    stopRefreshLoop()
    refreshTimer = window.setInterval(async () => {
      if (keycloak && keycloak.authenticated) {
        try {
          const refreshed = await keycloak.updateToken(45)
          if (refreshed) {
            syncFromToken()
          }
        } catch {
          authenticated.value = false
          stopRefreshLoop()
        }
      }
    }, 30_000)
  }

  function stopRefreshLoop() {
    if (refreshTimer !== null) {
      window.clearInterval(refreshTimer)
      refreshTimer = null
    }
  }

  async function getValidToken(): Promise<string | null> {
    if (!keycloak || !keycloak.authenticated) {
      return null
    }

    try {
      await keycloak.updateToken(30)
      syncFromToken()
      return keycloak.token ?? null
    } catch {
      authenticated.value = false
      return null
    }
  }

  async function initAuth(timeoutMs = 5000): Promise<void> {
    if (initialized.value) {
      return
    }
    if (initPromise) {
      return initPromise
    }

    initPromise = (async () => {
      const { keycloak: kcCfg } = getRuntimeConfig()
      // Lekkie wybudzenie instancji Keycloak (np. na Render Free Tier) w tle
      void fetch(`${kcCfg.url}/realms/${kcCfg.realm}`, { mode: 'no-cors' }).catch(() => undefined)

      keycloak = new Keycloak({
        url: kcCfg.url,
        realm: kcCfg.realm,
        clientId: kcCfg.clientId,
      })

      keycloak.onTokenExpired = () => {
        void getValidToken()
      }

      keycloak.onAuthLogout = () => {
        syncFromToken()
        stopRefreshLoop()
      }

      setAuthTokenGetter(() => getValidToken())

      try {
        const timeout = new Promise<boolean>((_, reject) =>
          window.setTimeout(() => reject(new Error('Keycloak init timeout')), timeoutMs),
        )

        const isAuth = await Promise.race([
          keycloak.init({
            onLoad: 'check-sso',
            silentCheckSsoRedirectUri: `${window.location.origin}/silent-check-sso.html`,
            pkceMethod: 'S256',
            checkLoginIframe: false,
          }),
          timeout,
        ])

        keycloakReady.value = true
        if (isAuth) {
          syncFromToken()
          startRefreshLoop()
        }
      } catch {
        keycloakReady.value = false
        authenticated.value = false
      } finally {
        initialized.value = true
      }
    })()

    return initPromise
  }

  function buildAuthRedirectUrl(targetPath?: string): string {
    const path = targetPath && targetPath.startsWith('/') ? targetPath : '/'
    return `${window.location.origin}${path}`
  }

  async function ensureKeycloakInitialized(): Promise<boolean> {
    if (!keycloakReady.value) {
      initialized.value = false
      initPromise = null
      await initAuth(20000)
    }
    return keycloakReady.value && keycloak !== null
  }

  async function login(redirectPath?: string) {
    const uiStore = useUiStore()
    const ready = await ensureKeycloakInitialized()
    if (!ready || !keycloak) {
      uiStore.notify(
        'Serwer uwierzytelniania Keycloak jest niedostępny (sprawdź kontener Docker na porcie 8080).',
        'error',
      )
      return
    }

    await keycloak.login({
      redirectUri: buildAuthRedirectUrl(redirectPath),
    })
  }

  async function register(redirectPath?: string) {
    const uiStore = useUiStore()
    const ready = await ensureKeycloakInitialized()
    if (!ready || !keycloak) {
      uiStore.notify(
        'Serwer uwierzytelniania Keycloak jest niedostępny (sprawdź kontener Docker na porcie 8080).',
        'error',
      )
      return
    }

    await keycloak.register({
      redirectUri: buildAuthRedirectUrl(redirectPath),
    })
  }

  async function logout() {
    stopRefreshLoop()
    if (keycloak && keycloakReady.value) {
      await keycloak.logout({
        redirectUri: `${window.location.origin}/`,
      })
    } else {
      authenticated.value = false
    }
  }

  function refreshDisplayProfile(nextFullName: string, nextEmail: string) {
    if (nextFullName.trim()) {
      fullName.value = nextFullName.trim()
    }
    if (nextEmail.trim()) {
      email.value = nextEmail.trim()
    }
  }

  return {
    initialized,
    authenticated,
    keycloakReady,
    username,
    fullName,
    email,
    roles,
    isAdmin,
    initials,
    initAuth,
    getValidToken,
    login,
    register,
    logout,
    refreshDisplayProfile,
  }
})
