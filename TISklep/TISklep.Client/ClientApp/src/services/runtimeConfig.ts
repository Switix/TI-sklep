export interface KeycloakRuntimeConfig {
  url: string
  realm: string
  clientId: string
}

export interface RuntimeConfig {
  grpcServiceUrl: string
  keycloak: KeycloakRuntimeConfig
}

const defaultConfig: RuntimeConfig = {
  grpcServiceUrl: 'http://localhost:5051',
  keycloak: {
    url: 'http://localhost:8080',
    realm: 'TI-sklep',
    clientId: 'portal',
  },
}

let currentConfig: RuntimeConfig = { ...defaultConfig }

export async function loadRuntimeConfig(): Promise<RuntimeConfig> {
  try {
    const response = await fetch('/api/config', {
      credentials: 'include',
      headers: { Accept: 'application/json' },
    })
    if (response.ok) {
      const data = (await response.json()) as Partial<RuntimeConfig>
      currentConfig = {
        grpcServiceUrl: data.grpcServiceUrl || defaultConfig.grpcServiceUrl,
        keycloak: {
          url: data.keycloak?.url || defaultConfig.keycloak.url,
          realm: data.keycloak?.realm || defaultConfig.keycloak.realm,
          clientId: data.keycloak?.clientId || defaultConfig.keycloak.clientId,
        },
      }
    }
  } catch {
    currentConfig = { ...defaultConfig }
  }
  return currentConfig
}

export function getRuntimeConfig(): RuntimeConfig {
  return currentConfig
}
