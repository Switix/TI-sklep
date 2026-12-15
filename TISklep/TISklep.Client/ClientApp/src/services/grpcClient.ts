import { createClient, type Client, type Interceptor } from '@connectrpc/connect'
import { createGrpcWebTransport } from '@connectrpc/connect-web'
import { Catalog } from '@/gen/catalog_pb'
import { getRuntimeConfig } from '@/services/runtimeConfig'

export type AuthTokenGetter = () => Promise<string | null> | string | null

let tokenGetter: AuthTokenGetter = () => null
let cachedClient: Client<typeof Catalog> | null = null
let cachedBaseUrl = ''

export function setAuthTokenGetter(getter: AuthTokenGetter) {
  tokenGetter = getter
}

const authInterceptor: Interceptor = (next) => async (req) => {
  const token = await tokenGetter()
  if (token) {
    req.header.set('Authorization', `Bearer ${token}`)
  }
  return await next(req)
}

export function getCatalogClient(): Client<typeof Catalog> {
  const { grpcServiceUrl } = getRuntimeConfig()
  if (!cachedClient || cachedBaseUrl !== grpcServiceUrl) {
    const transport = createGrpcWebTransport({
      baseUrl: grpcServiceUrl,
      interceptors: [authInterceptor],
    })
    cachedClient = createClient(Catalog, transport)
    cachedBaseUrl = grpcServiceUrl
  }
  return cachedClient
}
