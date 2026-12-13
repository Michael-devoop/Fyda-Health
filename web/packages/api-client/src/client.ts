import createClient from 'openapi-fetch'
import type { paths } from './schema'

export function createApiClient(baseUrl = '/api') {
  return createClient<paths>({ baseUrl })
}

export const apiClient = createApiClient()

export type ApiClient = ReturnType<typeof createApiClient>
export type { paths }
