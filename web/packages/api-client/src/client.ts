import type { Middleware } from 'openapi-fetch'
import createClient from 'openapi-fetch'
import type { paths } from './schema'

export interface ApiProblemPayload {
  title?: string
  detail?: string
  message?: string
  [key: string]: unknown
}

export interface ApiEnvelope<T> {
  success?: boolean
  message?: string | null
  data?: T | null
}

export class ApiError extends Error {
  readonly status: number
  readonly title?: string
  readonly detail?: string
  readonly payload: unknown

  constructor(
    message: string,
    status: number,
    payload: unknown,
    options?: { title?: string; detail?: string },
  ) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.title = options?.title
    this.detail = options?.detail
    this.payload = payload
  }
}

export interface ApiClientConfiguration {
  baseUrl?: string
  getAccessToken?: () => string | null
  getTokenType?: () => string | null
  refreshSession?: () => Promise<unknown>
}

let config: ApiClientConfiguration = {}

export function configureApiClient(next: ApiClientConfiguration) {
  config = { ...config, ...next }
}

/** Test helper; applications configure auth once at startup. */
export function resetApiClientConfiguration() {
  config = {}
}

function resolveUrl(input: string | URL): string {
  const value = String(input)
  if (/^https?:\/\//i.test(value)) return value
  const base = config.baseUrl?.replace(/\/$/, '') ?? ''
  if (!base) return value
  return `${base}${value.startsWith('/') ? value : `/${value}`}`
}

function authorizationValue(): string | null {
  const token = config.getAccessToken?.()
  if (!token) return null
  const tokenType = config.getTokenType?.() || 'Bearer'
  return `${tokenType} ${token}`
}

function headersFor(init: RequestInit, token: string | null): Headers {
  const headers = new Headers(init.headers)
  if (
    init.body !== undefined &&
    !(init.body instanceof FormData) &&
    !headers.has('Content-Type')
  ) {
    headers.set('Content-Type', 'application/json')
  }
  if (token) headers.set('Authorization', token)
  return headers
}

export async function apiFetch(
  input: string | URL,
  init: RequestInit = {},
): Promise<Response> {
  const url = resolveUrl(input)
  const send = () =>
    fetch(url, {
      ...init,
      headers: headersFor(init, authorizationValue()),
    })

  let response = await send()
  if (
    response.status === 401 &&
    config.getAccessToken?.() &&
    config.refreshSession
  ) {
    try {
      await config.refreshSession()
    } catch {
      return response
    }
    response = await send()
  }
  return response
}

export function problemMessage(payload: unknown, status: number): string {
  const problem = (payload ?? {}) as ApiProblemPayload
  const message = [problem.detail, problem.title, problem.message].find(
    (candidate): candidate is string =>
      typeof candidate === 'string' && candidate.trim().length > 0,
  )
  return message ?? `The request failed with status ${status}.`
}

export async function apiRequest<T>(
  path: string,
  init: RequestInit = {},
): Promise<T> {
  const response = await apiFetch(path, init)
  const hasBody = response.status !== 204 && response.status !== 205
  const payload: unknown = hasBody
    ? await response.json().catch(() => null)
    : undefined

  if (!response.ok) {
    const problem = (payload ?? {}) as ApiProblemPayload
    throw new ApiError(
      problemMessage(payload, response.status),
      response.status,
      payload,
      {
        title: problem.title,
        detail: problem.detail,
      },
    )
  }

  return payload as T
}

export async function apiRequestEnvelope<T>(
  path: string,
  init: RequestInit = {},
): Promise<T> {
  const payload = await apiRequest<ApiEnvelope<T> | null>(path, init)
  if (
    !payload ||
    payload.success === false ||
    payload.data === null ||
    payload.data === undefined
  ) {
    throw new ApiError(
      payload?.message || 'The request did not return any data.',
      200,
      payload,
    )
  }
  return payload.data
}

const authMiddleware: Middleware = {
  onRequest({ request }) {
    const token = authorizationValue()
    if (token) request.headers.set('Authorization', token)
    return request
  },
  async onResponse({ request, response }) {
    if (
      response.status !== 401 ||
      !config.getAccessToken?.() ||
      !config.refreshSession
    ) {
      return response
    }
    try {
      await config.refreshSession()
    } catch {
      return response
    }
    const retry = request.clone()
    const token = authorizationValue()
    if (token) retry.headers.set('Authorization', token)
    return fetch(retry)
  },
}

export function createApiClient(baseUrl?: string) {
  const client = createClient<paths>({
    baseUrl: baseUrl ?? config.baseUrl ?? '',
  })
  client.use(authMiddleware)
  return client
}

export const apiClient = createApiClient()

export type ApiClient = ReturnType<typeof createApiClient>
export type { paths }
